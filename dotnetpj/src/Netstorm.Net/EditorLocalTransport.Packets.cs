using System.Buffers.Binary;

// 실제 observer/원문 버퍼/현재 노드를 보존하는 Editor 송수신과 전역 ID 폴링이다.
namespace Netstorm.Net;

/// <summary>로그인 없는 State1/3의 unbuffered 송신과 필요 시 선택되는 buffered 인계다.</summary>
public sealed partial class EditorLocalTransport
{
    /// <summary>현재 원문을 복사하기 전에 실제 송신 관문/observer를 수행한다.</summary>
    public bool Send(int destination, ReadOnlyMemory<byte> packet) => SendPacket(destination, packet, null);
    /// <summary>길이를 변경하는 observer에 같은 작성 버퍼를 넘긴다.</summary>
    public bool SendMutable(int destination, Memory<byte> packet) => SendPacket(destination, packet, packet);
    /// <summary>번호와 고정 가상 this를 구별하고 observer 뒤 현재 노드/선언 길이를 다시 읽는다.</summary>
    private bool SendPacket(int destination, ReadOnlyMemory<byte> packet, Memory<byte>? writable, PacketConnection? direct = null)
    {
        using var owner = Pin();
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (direct is null && (destination < -32 || destination > 21)) throw new ArgumentOutOfRangeException(nameof(destination), "Editor 현재 연결 번호 범위");
        if (direct is null && destination is >= 1 and < 9 && !RawPacketDispatch.PlayerActive(Players, _hooks.Players, (uint)destination)) return false;
        bool client = direct is not null ? ReferenceEquals(direct, Client) : destination == 9;
        bool pending = PendingAlive && (direct is not null ? ReferenceEquals(direct, Pending) : destination == unchecked((int)Pending.Sender));
        if ((!client && !pending) || !(client ? ClientAlive : PendingAlive)) return false;
        PacketConnection node = client ? Client : Pending;
        if ((node.Flags & Closed) != 0) return false;
        if (packet.Length < HeaderSize) throw new ArgumentException("Editor 송신 실제 헤더4BYTE 부족", nameof(packet));
        PacketRegistration registration = Dispatch.Registration(packet.Span[1]).Snapshot(); using IDisposable? pin = registration.Pin();
        if (registration.PacketObserver is not null && (writable is null || writable.Value.IsEmpty))
            throw new InvalidOperationException("Editor 송신의 실제 mutable observer this 없음");
        registration.NotifyObserver(writable ?? Memory<byte>.Empty, 1);
        if ((direct is null && !ReferenceEquals(Connection(destination), node)) || !Alive(node) || (node.Flags & Closed) != 0) return false;
        if (PeerLost(node)) { Terminated(node); return false; }
        ushort length = BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[2..]);
        if (length < HeaderSize || length > packet.Length) throw new ArgumentOutOfRangeException(nameof(packet), "Editor 송신 선언 길이의 실제 버퍼 부족");
        if ((node.Flags & Buffered) != 0)
        {
            List<byte> output = client ? _clientOutput : _pendingOutput;
            if (output.Count + length > 65531) throw new ArgumentOutOfRangeException(nameof(packet), "Editor buffered 송신65535BYTE 물리 범위");
            output.AddRange(packet.Span[..length]);
        }
        else (client ? _toPending : _toClient).Enqueue(packet.Span[..length].ToArray());
        _hooks.Sent?.Invoke(node, packet, BinaryPrimitives.ReadUInt16LittleEndian(packet.Span[2..]));
        return true;
    }
    /// <summary>현재 정상 ID에서 선택한 자기 끝의 실제 미flush 출력만 확정한다.</summary>
    public void FlushOne(int id)
    {
        using var owner = Pin();
        if (id < 0 || id >= 22) throw new ArgumentOutOfRangeException(nameof(id), "Editor Source flush 정상 ID 범위");
        if (Connection(id) is { } node) FlushNode(node);
    }
    /// <summary>같은 고정 this의 출력을 type4 집합으로 반대 큐에 넣고 동기 수신하지 않는다.</summary>
    private void FlushNode(PacketConnection node)
    {
        if ((node.Flags & Closed) != 0) return;
        bool client = ReferenceEquals(node, Client);
        if (!client && !ReferenceEquals(node, Pending)) throw new InvalidOperationException("Editor flush의 실제 끝 주소 불일치");
        List<byte> output = client ? _clientOutput : _pendingOutput; if (output.Count == 0) return;
        byte[] frame = new byte[output.Count + HeaderSize]; Array.Fill(frame, (byte)0xff); frame[1] = 4;
        BinaryPrimitives.WriteUInt16LittleEndian(frame.AsSpan(2), checked((ushort)frame.Length)); output.CopyTo(frame, HeaderSize);
        output.Clear(); (client ? _toPending : _toClient).Enqueue(frame);
    }
    /// <summary>현재 수신 원문을 복사하지 않고 빌린다. 합성 통지도 같은 헤더를 덮는다.</summary>
    private byte[] ReceiveBuffer(PacketConnection node) => ReferenceEquals(node, Client) ? _clientReceive
        : ReferenceEquals(node, Pending) ? _pendingReceive : throw new InvalidOperationException("Editor 다른 수신버퍼 조회");
    /// <summary>listener가 열려 있고 현재 표가 허용할 때만 실제 첫 수락 끝을 만든다.</summary>
    private void Accept()
    {
        if (!ListenerAlive || !ClientAlive || _accepted || !Registry.CanAccept()) return;
        _accepted = PendingAlive = true; Initialize(Pending, 0); _pendingToken = Track(Pending); _ = Registry.Accept(_pendingToken);
    }
    /// <summary>connecting을 먼저 끄고 선택된 type1 수신을 socket observer 없이 분배한다.</summary>
    private void Connected(PacketConnection node)
    {
        if ((node.Flags & Connecting) == 0 || PeerLost(node)) return;
        node.Flags &= ~Connecting;
        if (Dispatch.Registration(1).Receive is not null)
        {
            byte[] packet = ReceiveBuffer(node); packet[1] = 1; packet[2] = HeaderSize; packet[3] = 0;
            _ = RawPacketFrame.Dispatch(Dispatch, node, packet.AsMemory(0, HeaderSize), WrappedHooks());
        }
    }
    /// <summary>현재 protocol BYTE를 보존해 반대 socket 소멸을 한 번만 상위 type2에 통지한다.</summary>
    private void Terminated(PacketConnection node)
    {
        if ((node.Flags & 0x10) != 0 || Dispatch.Registration(2).Receive is null) return;
        node.Flags |= 0x10; byte[] packet = ReceiveBuffer(node); packet[1] = 2; packet[2] = HeaderSize; packet[3] = 0;
        _ = RawPacketFrame.Dispatch(Dispatch, node, packet.AsMemory(0, HeaderSize), WrappedHooks());
    }
    /// <summary>현재 실제 끝에서 한 프레임을 소비하며 Validate/관찰/분배 sentinel을 유지한다.</summary>
    private TransportPollResult Receive(bool pending)
    {
        PacketConnection node = pending ? Pending : Client; if (!Alive(node)) return default;
        if ((node.Flags & Closed) != 0) { if (node.Depth == 0) Retire(node); return default; }
        Connected(node); if (!Alive(node) || (node.Flags & Closed) != 0) return default;
        if (PeerLost(node)) { Terminated(node); return default; }
        Queue<byte[]> queue = pending ? _toPending : _toClient; if (queue.Count == 0) return default;
        byte[] packet = queue.Dequeue(); if (pending) _pendingReceive = packet; else _clientReceive = packet;
        if (!Dispatch.Validate(packet)) return new(true, false);
        PacketRegistration registration = Dispatch.Registration(packet[1]).Snapshot(); using IDisposable? pin = registration.Pin();
        if (packet[1] != 4) registration.NotifyObserver(packet, 0);
        return new(true, RawPacketFrame.Dispatch(Dispatch, node, packet, WrappedHooks()));
    }
    /// <summary>현재 자기 주소의 직접 수신도 전체 Poll과 같은 guard를 유지한다.</summary>
    private TransportPollResult ReceiveNode(PacketConnection node)
    {
        using var owner = Pin();
        if (!ReferenceEquals(node, Client) && !ReferenceEquals(node, Pending)) throw new InvalidOperationException("Editor 직접 수신의 실제 끝 주소 불일치");
        bool entered = !_polling; _polling = true;
        try { return Receive(ReferenceEquals(node, Pending)); } finally { if (entered) _polling = false; }
    }
    /// <summary>최외곽으로 돌아온 실제 끝만 소멸 뒤 저장소 반납 순서로 정리한다.</summary>
    private void Retire(PacketConnection node)
    {
        if (!Alive(node) || node.Depth != 0) return; EndNode(node, false); EndNode(node, true);
    }
    /// <summary>전역 coordinator와 단독 Poll이 같은 실제 backend의 중첩 수신을 막는다.</summary>
    public void BeginPoll()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_polling) throw new InvalidOperationException("Editor 수신 callback 안의 중첩 폴링 금지");
        _pollPin = Pin(); _polling = true;
    }
    /// <summary>현재 Poll 대여 안에서만 listener/client의 첫 수락을 실행한다.</summary>
    public void AcceptPending() { if (!_polling) throw new InvalidOperationException("Editor accept의 Poll 대여 누락"); Accept(); }
    /// <summary>전역 순회가 고른 현재 ID의 자기 끝에서 한 프레임만 수신한다.</summary>
    public TransportPollResult ReceiveOne(int id)
    {
        if (!_polling) throw new InvalidOperationException("Editor per-ID 수신의 Poll 대여 누락");
        return Connection(id) is { } node ? ReceiveNode(node) : default;
    }
    /// <summary>정상/예외 복귀 모두 이번 backend의 폴링 대여만 끝낸다.</summary>
    public void EndPoll()
    {
        _polling = false; ConnectionDevicePin? owner = _pollPin; _pollPin = null; owner?.Dispose();
    }
    /// <summary>음수는 각 한 번, 정상0~21은 sentinel까지 같은 현재 표를 조회한다.</summary>
    public int Poll()
    {
        BeginPoll(); int count = 0;
        try
        {
            AcceptPending();
            // 원문 pending 순서는 -1부터 -31까지며 각 끝은 한 프레임만 받는다.
            for (int id = -1; id > -32; id--) { TransportPollResult result = ReceiveOne(id); if (result.Consumed) count++; }
            // 정상 번호는 매 수신 뒤 현재 별칭을 다시 선택하여 끝 sentinel까지 반복한다.
            // 연결 번호마다 더 받을 것이 없을 때까지 수신한다.
            for (int id = 0; id < 22; id++) while (true) { TransportPollResult result = ReceiveOne(id); if (result.Consumed) count++; if (!result.Again) break; }
            return count;
        }
        finally { EndPoll(); }
    }
}
