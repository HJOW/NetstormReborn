using System.Net;
using System.Net.Sockets;

// 멀티플레이 연결과 패킷의 네임스페이스다. 이 파일에는 LocalUdpTransport, Node 형식이 있다.
namespace Netstorm.Net;

// UDP 12번 단일 노드를 같은 실제 연결 표 없이 .NET 소켓으로 둔다.
// 근거: cpppj/src/client/LocalUdpTransport.h·LocalUdpTransport.cpp. (2026-11-10 멀티플레이 사전 구현에서 추가했다)
/// <summary>로컬 LAN UDP 전송이다. 실제 분배·등록 연결은 세션 쪽에서 맡는다.
/// 수신은 와일드카드에 묶고 검색은 로컬망 제한 브로드캐스트로 보낸다.</summary>
public sealed class LocalUdpTransport : IDisposable
{
    /// <summary>실제 소켓과 연결·주소를 같은 수명으로 보관하는 UDP 노드다.</summary>
    private sealed class Node
    {
        /// <summary>같은 실제 UDP 연결이다.</summary>
        public PacketConnection Connection { get; } = new() { Sender = UdpNodeId, Flags = 0x24 };
        /// <summary>현재 OS 소켓이다.</summary>
        public Socket? Socket;
        /// <summary>원문처럼 최초 ff로 채우고 수신 뒤에도 보존하는 현재 물리다.</summary>
        public byte[] Input { get; } = Enumerable.Repeat((byte)0xff, Capacity).ToArray();
        /// <summary>같은 등록표가 발급한 토큰이다.</summary>
        public uint Token;
        /// <summary>실제 반납이 끝났는지다.</summary>
        public bool Retired;
    }

    /// <summary>원본 UDP 12번 단일 노드 번호다.</summary>
    public const int UdpNodeId = 12;

    /// <summary>수신 물리 바이트 상한이다.</summary>
    public const int Capacity = 4096;

    /// <summary>유선 헤더 바이트 수다.</summary>
    public const int HeaderSize = 4;

    /// <summary>폐기 패킷 종류 2종이다.</summary>
    public const byte RetiredType1 = 0x7f;

    /// <summary>폐기 패킷 종류 2종이다.</summary>
    public const byte RetiredType2 = 0x80;

    /// <summary>집합 프레임 종류다.</summary>
    public const byte AggregateType = 4;

    /// <summary>수신 프레임을 같은 등록표에 분배하는 경계다. 세션 연결 때 둔다.</summary>
    private LocalMissionTransport.FrameDispatch? _dispatch;

    /// <summary>현재 Client와 공유하는 실제 연결표다.</summary>
    private RawConnectionRegistry? _registry;
    /// <summary>현재 소켓과 반납 대기 중인 실제 노드다.</summary>
    private readonly HashSet<Node> _nodes = [];
    /// <summary>연결표가 없는 단독 사용의 현재 노드다.</summary>
    private Node? _standalone;
    /// <summary>현재 분배기에 같은 UDP 연결을 넘긴다.</summary>
    private RawPacketDispatch? _receiver;
    /// <summary>가변 송신 관찰기의 현재 패킷 표다.</summary>
    private RawPacketDispatch? _observers;
    /// <summary>현재 Client의 같은 수신 지연 분포다.</summary>
    private PacketDelayGlobals? _delay;
    /// <summary>동기 호출 동안 UDP 장치 자신을 보유한다.</summary>
    private readonly ConnectionDeviceLifetime _lifetime;
    /// <summary>동기 호출에서 전체 메타 소유자를 보유한다.</summary>
    private Func<IDisposable>? _sourcePin;
    /// <summary>현재 Poll의 실제 장치 대여다.</summary>
    private ConnectionDevicePin? _pollPin;
    /// <summary>현재 Poll의 전체 소유자 대여다.</summary>
    private IDisposable? _pollSourcePin;
    /// <summary>원본 수신 시각을 선택하는 현재 시계다.</summary>
    private readonly Func<uint> _now;

    /// <summary>소켓을 열지 않고 현재 시계와 장치 수명만 준비한다.</summary>
    public LocalUdpTransport(Func<uint>? now = null)
    {
        _now = now ?? (() => unchecked((uint)(Environment.TickCount64 / 1000)));
        _lifetime = new(this, static owner => ((LocalUdpTransport)owner).ReleaseDevice());
    }

    /// <summary>마지막 OS 실패 코드다.</summary>
    private int _lastError;

    /// <summary>Poll 진행 중인지다. 재진입을 거부한다.</summary>
    private bool _polling;

    /// <summary>이미 닫혔는지다.</summary>
    private bool _disposed;

    /// <summary>물리 헤더가 있는 현재 패킷의 비정렬 선언 WORD를 읽는다.</summary>
    /// <param name="packet">읽을 패킷이다.</param>
    private static int Length(ReadOnlySpan<byte> packet)
    {
        if (packet.Length < HeaderSize)
            throw new ArgumentOutOfRangeException(nameof(packet), "UDP 실제 헤더 부족");
        return packet[2] | (packet[3] << 8);
    }

    /// <summary>폐기·집합 송신을 모두 봐서 실제 유선 이전에 제외한다.</summary>
    /// <param name="packet">검사할 패킷이다.</param>
    private static bool Retired(ReadOnlySpan<byte> packet)
    {
        if (packet[1] == RetiredType1 || packet[1] == RetiredType2)
            return true;
        if (packet[1] != AggregateType)
            return false;
        int total = Length(packet);
        if (total < HeaderSize || total > packet.Length)
            throw new ArgumentOutOfRangeException(nameof(packet), "UDP 집합 물리 부족");
        // 단일 집합 안의 내부 패킷 경계만 확인하며 중첩 집합은 원본처럼 거부한다.
        for (int at = HeaderSize; at < total;)
        {
            if (total - at < HeaderSize)
                throw new ArgumentOutOfRangeException(nameof(packet), "UDP 개별 헤더 부족");
            int length = packet[at + 2] | (packet[at + 3] << 8);
            if (length < HeaderSize || length > total - at)
                throw new ArgumentOutOfRangeException(nameof(packet), "UDP 개별 길이 오류");
            if (packet[at + 1] == RetiredType1 || packet[at + 1] == RetiredType2)
                return true;
            if (packet[at + 1] == AggregateType)
                throw new InvalidOperationException("UDP 중첩 집합 미지원");
            at += length;
        }
        return false;
    }

    /// <summary>소켓 끝점의 IP·포트를 원문 20바이트 주소로 만든다. 마지막 프로토콜 코드는 원문처럼 둔다.</summary>
    /// <param name="endpoint">바꿀 끝점이다.</param>
    private static byte[] AddressBytes(EndPoint endpoint)
    {
        var result = new byte[20];
        if (endpoint is IPEndPoint inet && inet.AddressFamily == AddressFamily.InterNetwork)
        {
            result[0] = 2;
            result[2] = unchecked((byte)(inet.Port >> 8));
            result[3] = unchecked((byte)inet.Port);
            byte[] raw = inet.Address.MapToIPv4().GetAddressBytes();
            Array.Copy(raw, 0, result, 4, 4);
        }
        return result;
    }

    /// <summary>수신 프레임을 같은 등록표에 분배하는 경계를 둔다. 세션 연결 때 부른다.</summary>
    /// <param name="dispatch">수신 프레임을 분배하는 경계다.</param>
    public void RegisterDispatch(LocalMissionTransport.FrameDispatch dispatch)
    {
        _dispatch = dispatch ?? throw new ArgumentNullException(nameof(dispatch));
    }

    /// <summary>소켓을 열기 전에 같은 실제 연결표를 한 번 연결한다.</summary>
    public void BindNativeRegistry(RawConnectionRegistry registry)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); ArgumentNullException.ThrowIfNull(registry);
        if (_registry is not null || _nodes.Count != 0 || _polling) throw new InvalidOperationException("UDP 실제 Registry는 소켓 전에 한 번만 연결한다");
        _registry = registry;
    }

    /// <summary>동기 호출에서 같은 전체 메타 Source를 보유한다.</summary>
    internal void BindSourcePin(Func<IDisposable> pin)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); ArgumentNullException.ThrowIfNull(pin);
        if (_sourcePin is not null || _polling) throw new InvalidOperationException("UDP의 실제 Source 수명 중복 연결");
        _sourcePin = pin;
    }

    /// <summary>현재12번의 토큰으로 같은 실제 UDP 노드만 선택한다.</summary>
    private Node? CurrentNode()
    {
        if (_registry is not { } registry) return _standalone is { Retired: false } node ? node : null;
        uint token = RawTransportPolling.CurrentTransportToken(registry, UdpNodeId);
        if (token == 0) return null;
        // 현재 토큰에 일치하는 생존 물리만 선택한다.
        foreach (Node node in _nodes) if (!node.Retired && node.Token == token) return node;
        return null;
    }

    /// <summary>지연 FIFO에 같은 현재 Client 시계와 난수를 제공한다.</summary>
    public void BindPacketDelay(PacketDelayGlobals delay)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); _delay = delay ?? throw new ArgumentNullException(nameof(delay));
    }

    /// <summary>공통 등록표와 UDP의 실제 종료·닫기·반납을 연결한다.</summary>
    public void BindPacketReceiver(RawPacketDispatch dispatch)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); ArgumentNullException.ThrowIfNull(dispatch);
        _observers = dispatch;
        _receiver = dispatch.WithConnectionHooks(connection => Fail(RequireConnection(connection), 0),
            connection => CompletePacketConnection(connection, false), connection => CompletePacketConnection(connection, true));
    }

    /// <summary>현재 실제 데이터그램 분배기의 같은 등록표다. 아직 미결합이면 null이다.</summary>
    public PacketRegistrationTable? PacketRegistrations => _observers?.Registrations;

    /// <summary>인계할 같은 실제 Native Registry이며 미결합이면 null이다.</summary>
    public RawConnectionRegistry? NativeRegistry => _registry;

    /// <summary>동일 물리 연결을 소유한 생존 UDP 노드만 얻는다.</summary>
    private Node RequireConnection(PacketConnection connection)
    {
        // 닫힘 대기 노드도 소유 중이면 같은 물리로 찾는다.
        foreach (Node node in _nodes) if (!node.Retired && ReferenceEquals(node.Connection, connection)) return node;
        throw new InvalidOperationException("UDP의 실제 연결 노드 없음");
    }

    /// <summary>실제 연결 소유 여부를 번호 대신 물리 주소로 확인한다.</summary>
    public bool OwnsConnection(PacketConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        // 반납 대기 물리도 외곽 수거 전에는 같은 소유자다.
        foreach (Node node in _nodes) if (ReferenceEquals(node.Connection, connection)) return true;
        return false;
    }

    /// <summary>현재 UDP 연결을 잠깐 빌린다.</summary>
    public PacketConnection? Connection(int id) => id == UdpNodeId ? CurrentNode()?.Connection : null;

    /// <summary>Source 종료 시 현재 표의 어느 슬롯에도 없는 자기 UDP 노드만 정리한다.</summary>
    internal void CloseUnpublished()
    {
        if (_registry is not { } registry) return;
        // 반납 중 callback이 새 노드를 만들 수 있으므로 원래 소유 목록만 선택한다.
        foreach (Node node in _nodes.ToArray())
        {
            if (node.Retired || !registry.Owns(node.Token)) continue;
            ConnectionCleanupGlobals table = registry.Cleanup();
            if (table.Transceivers.Contains(node.Token) || table.Pending.Contains(node.Token)) continue;
            node.Connection.Flags |= 0x40; CloseReady(node);
        }
    }

    /// <summary>단일 UDP 12번을 모든 로컬 IPv4 인터페이스에 열고 브로드캐스트를 허용한다.</summary>
    /// <param name="port">묶을 포트다.</param>
    public bool Open(uint port)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (port > 65535u)
            throw new ArgumentOutOfRangeException(nameof(port), "UDP 포트 물리 범위 오류");
        Socket socket;
        try { socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp); }
        catch (SocketException exception)
        {
            _lastError = exception.ErrorCode;
            if (_registry is { } registry) registry.Cleanup().Transceivers[UdpNodeId] = 0; else _standalone = null;
            return false;
        }
        try
        {
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, true);
            socket.Bind(new IPEndPoint(IPAddress.Any, (int)port));
            socket.Blocking = false;
        }
        catch (SocketException exception)
        {
            _lastError = exception.ErrorCode;
            socket.Dispose();
            if (_registry is { } registry) registry.Cleanup().Transceivers[UdpNodeId] = 0;
            else _standalone = null;
            return false;
        }
        var node = new Node { Socket = socket };
        try { node.Connection.Received = _now(); node.Connection.Heartbeat = _now(); }
        catch { socket.Dispose(); throw; }
        _nodes.Add(node);
        try
        {
            if (_registry is { } registry)
            {
                node.Token = registry.Track(node.Connection, () => CloseSocket(node), () => ReleaseNode(node),
                    send: packet => SendNode(node, packet, null, true), readiness: () => 0,
                    buffered: () => node.Connection.Flags |= 2, receive: () => ReceiveSelected(node));
                registry.PublishConnect(UdpNodeId, node.Token);
            }
            else _standalone = node;
        }
        catch
        {
            if (_registry is { } registry && node.Token != 0 && registry.Owns(node.Token)) registry.Forget(node.Token);
            _nodes.Remove(node); socket.Dispose(); throw;
        }
        return true;
    }

    /// <summary>현재12번의 연결만 닫으며 수신 깊이가 있으면 실제 반납을 늦춘다.</summary>
    public void Close()
    {
        if (_registry is { } registry) { registry.Disconnect(UdpNodeId); return; }
        if (CurrentNode() is not { } node) return;
        node.Connection.Flags |= 0x40; CloseReady(node);
    }

    /// <summary>닫힘과 깊이0을 확인해 실제 소켓과 연결을 순서대로 반납한다.</summary>
    private void CloseReady(Node node)
    {
        if (node.Retired || (node.Connection.Flags & 0x40) == 0 || node.Connection.Depth != 0) return;
        if (_registry is { } registry && registry.Owns(node.Token)) { registry.Destroy(node.Token); registry.Release(node.Token); }
        else { CloseSocket(node); ReleaseNode(node); }
    }

    /// <summary>선택된 실제 OS 소켓만 닫고 실패 원시 호출을 보존한다.</summary>
    private void CloseSocket(Node node)
    {
        Socket? socket = node.Socket;
        node.Socket = null;
        if (socket is null)
            return;
        try
        {
            socket.Close();
        }
        catch (SocketException exception)
        {
            _lastError = exception.ErrorCode;
            throw new InvalidOperationException("UDP close 실패:" + _lastError, exception);
        }
    }

    /// <summary>닫힌 실제 노드를 수신 복귀 뒤 반납한다.</summary>
    private void ReleaseNode(Node node)
    {
        if (node.Socket is not null || node.Connection.Depth != 0) throw new InvalidOperationException("UDP 소켓 닫기와 수신 복귀 전에 노드 반납 금지");
        node.Connection.DelayQueue = null; node.Connection.DelayPump = null; node.Connection.Delayed = false; node.Retired = true;
    }

    /// <summary>공통 분배가 이미 반납한 물리는 건너뛰고 같은 실제 노드만 정리한다.</summary>
    private void CompletePacketConnection(PacketConnection connection, bool release)
    {
        Node? node = null;
        // 반납 직후에도 외곽 수거 전인 노드를 식별한다.
        foreach (Node candidate in _nodes) if (ReferenceEquals(candidate.Connection, connection)) { node = candidate; break; }
        if (node is null) throw new InvalidOperationException("UDP 분배의 실제 연결 노드 없음");
        if (node.Retired) return;
        if (_registry is { } registry && registry.Owns(node.Token))
        { if (release) registry.Release(node.Token); else registry.Destroy(node.Token); }
        else if (release) ReleaseNode(node); else CloseSocket(node);
    }

    /// <summary>같은 패킷을 로컬망 제한 브로드캐스트 주소로 보낸다.</summary>
    /// <param name="packet">선언 길이만큼 보낼 패킷이다.</param>
    /// <param name="port">브로드캐스트 목적지 포트다.</param>
    public bool Broadcast(ReadOnlySpan<byte> packet, uint port)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (port > 65535u)
            throw new ArgumentOutOfRangeException(nameof(port), "UDP 송신 포트 물리 범위 오류");
        return CurrentNode() is { } node && SendNode(node, packet.ToArray(), new IPEndPoint(IPAddress.Broadcast, (int)port), false);
    }

    /// <summary>변경 가능한 실제 검색 패킷에 송신 관찰기를 적용하고 브로드캐스트한다.</summary>
    public bool Broadcast(byte[] packet, uint port)
    {
        ArgumentNullException.ThrowIfNull(packet); ObjectDisposedException.ThrowIf(_disposed, this);
        if (port > 65535u) throw new ArgumentOutOfRangeException(nameof(port));
        return CurrentNode() is { } node && SendNode(node, packet, new IPEndPoint(IPAddress.Broadcast, (int)port), true);
    }

    /// <summary>현재 단일 12번의 일반 가변 송신을 하고 가변 경계에서만 observer1을 수행한다.</summary>
    /// <param name="packet">선언 길이만큼 보낼 패킷이다.</param>
    public bool Send(ReadOnlySpan<byte> packet)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return CurrentNode() is { } node && SendNode(node, packet.ToArray(), null, false);
    }

    /// <summary>같은 this의 observer를 한 번 수행하는 가변 송신을 한다.</summary>
    /// <param name="packet">선언 길이만큼 보낼 패킷이다.</param>
    public bool SendMutable(ReadOnlySpan<byte> packet)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return CurrentNode() is { } node && SendNode(node, packet.ToArray(), null, true);
    }

    /// <summary>실제 변경 가능한 버퍼를 송신 관찰기에 직접 전달한다.</summary>
    public bool SendMutable(byte[] packet)
    {
        ArgumentNullException.ThrowIfNull(packet); ObjectDisposedException.ThrowIf(_disposed, this);
        return CurrentNode() is { } node && SendNode(node, packet, null, true);
    }

    /// <summary>호출자의 같은 가변 예약과 시작 위치를 복사 없이 관찰기에 전달하고 현재 선언 길이만 실제 UDP로 보낸다.</summary>
    public bool SendMutable(Memory<byte> packet)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return CurrentNode() is { } node && SendNode(node, packet, null, true);
    }

    /// <summary>선택한 같은 노드의 관찰기 뒤 현재 길이를 읽어 실제 소켓에 보낸다.</summary>
    /// <param name="packet">선언 길이만큼 보낼 패킷이다.</param>
    /// <param name="target">보낼 끝점이다. 없으면 마지막 수신 상대다.</param>
    private bool SendNode(Node node, Memory<byte> packet, EndPoint? target, bool mutable)
    {
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        if (packet.Length < HeaderSize)
            throw new ArgumentOutOfRangeException(nameof(packet), "UDP 송신 물리 헤더 부족");
        if (Retired(packet.Span))
            return false;
        if (node.Retired || node.Socket is null || (node.Connection.Flags & 0x40) != 0)
            return false;
        if (mutable && _observers is { } observers) observers.Registration(packet.Span[1]).NotifyObserver(packet, 1);
        if (node.Retired || node.Socket is not { } socket || (node.Connection.Flags & 0x40) != 0 || Retired(packet.Span)) return false;
        int length = Length(packet.Span);
        if (length > packet.Length)
            throw new ArgumentOutOfRangeException(nameof(packet), "UDP 송신 선언 길이 물리 초과");
        bool complete;
        try
        {
            int sent = target is null ? socket.Send(packet.Span[..length]) : socket.SendTo(packet.Span[..length], SocketFlags.None, target);
            complete = sent == length;
            if (!complete) Fail(node, 0);
        }
        catch (SocketException exception)
        {
            Fail(node, exception.ErrorCode);
            complete = false;
        }
        _observers?.RecordSent(node.Connection, packet, unchecked((ushort)Length(packet.Span)));
        return complete;
    }

    /// <summary>2번 수신 무리가 있을 때만 실제 수신 물리 4바이트로 종류를 둔다.</summary>
    /// <param name="error">기록할 OS 실패 코드다.</param>
    private void Fail(Node node, int error)
    {
        if (error != 0)
            _lastError = error;
        if (node.Retired)
            return;
        bool hasReceiver = _receiver is null ? _dispatch is not null : _receiver.Registration(2).Receive is not null;
        if (hasReceiver && (node.Connection.Flags & 0x10) == 0)
        {
            node.Connection.Flags |= 0x10; byte[] frame = [node.Input[0], 2, 4, 0]; _ = DispatchFrame(node, frame);
        }
        CloseReady(node);
    }

    /// <summary>실제 연결과 현재 공통 분배기 또는 단독 콜백에 프레임을 넘긴다.</summary>
    private bool DispatchFrame(Node node, byte[] frame) => _receiver is { } receiver
        ? receiver.DispatchFrame(node.Connection, frame) : _dispatch?.Invoke(frame) == true;

    /// <summary>유선 검증과 단일 수신 관찰기 뒤 같은 연결에 프레임을 분배한다.</summary>
    private bool DispatchReceivedFrame(Node node, byte[] frame)
    {
        if (_receiver is not { } receiver) return DispatchFrame(node, frame);
        if (!receiver.Validate(frame)) return false;
        PacketRegistration registration = receiver.Registration(frame[1]).Snapshot();
        using IDisposable? pin = registration.Pin();
        if (frame[1] != AggregateType) registration.NotifyObserver(frame, 0);
        if (node.Retired || (node.Connection.Flags & 0x40) != 0) { CloseReady(node); return false; }
        return receiver.DispatchFrame(node.Connection, frame);
    }

    /// <summary>단일 12번만 받고 callback 없이 바로 반환하며 다음 조회에서 현재 값을 다시 센다.</summary>
    public void BeginPoll()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_polling)
            throw new InvalidOperationException("UDP 중복 진입 금지");
        _pollSourcePin = _sourcePin?.Invoke();
        try { _pollPin = _lifetime.Pin(); }
        catch { IDisposable? source = _pollSourcePin; _pollSourcePin = null; source?.Dispose(); throw; }
        _polling = true;
        try
        {
            // 각 생존 노드의 닫힘 대기를 수신보다 먼저 정리한다.
            foreach (Node node in _nodes.ToArray()) CloseReady(node);
        }
        catch
        {
            _polling = false; ConnectionDevicePin? pin = _pollPin; _pollPin = null;
            IDisposable? source = _pollSourcePin; _pollSourcePin = null;
            try { pin?.Dispose(); } finally { source?.Dispose(); }
            throw;
        }
    }

    /// <summary>현재 12번의 데이터그램 하나·4096 상한·검증을 현재 본체로 처리한다.</summary>
    /// <param name="id">받을 번호다. 12번만 받는다.</param>
    /// <returns>소비한 프레임 수와 계속 여부다.</returns>
    public (int Consumed, bool Again) ReceiveOne(int id)
    {
        if (!_polling)
            throw new InvalidOperationException("UDP per-ID 수신은 Poll 대기 필요");
        if (id != UdpNodeId)
            return (0, false);
        Node? node = CurrentNode();
        if (node is null) return (0, false);
        TransportPollResult result = ReceiveNode(node);
        return (result.Consumed ? 1 : 0, result.Again);
    }

    /// <summary>Registry가 고른 실제 노드의 수신을 독립 대여로 실행한다.</summary>
    private TransportPollResult ReceiveSelected(Node node)
    {
        using IDisposable? source = _sourcePin?.Invoke(); using var owner = _lifetime.Pin();
        return ReceiveNode(node);
    }

    /// <summary>같은 노드의 지연 배송 뒤 데이터그램 하나와 원본 주소를 처리한다.</summary>
    private TransportPollResult ReceiveNode(Node node)
    {
        if (node.Retired) return default;
        RawPacketDelay.Prepare(node.Connection, _delay);
        if (node.Connection.DelayPump is { } pump) _ = pump(node.Connection);
        CloseReady(node);
        if (node.Retired || node.Socket is not { } socket || (node.Connection.Flags & 0x40) != 0) return default;
        byte[] buffer = node.Input;
        EndPoint remote = new IPEndPoint(IPAddress.Any, 0);
        int count;
        try
        {
            count = socket.ReceiveFrom(buffer, ref remote);
        }
        catch (SocketException exception) when (exception.SocketErrorCode == SocketError.WouldBlock)
        {
            return default;
        }
        catch (SocketException exception)
        {
            Fail(node, exception.ErrorCode);
            return default;
        }
        AddressBytes(remote).CopyTo(node.Connection.Address, 0);
        if (count < HeaderSize)
            return new(count > 0, false);
        byte[] frame = buffer[..count];
        int length = Length(frame);
        if (length == 0 || length >= Capacity || length != count)
        {
            Fail(node, 0);
            return new(true, false);
        }
        if (frame[1] == RetiredType1 || frame[1] == RetiredType2)
            return new(true, true);
        if (!DispatchReceivedFrame(node, frame))
            return new(true, false);
        if (node.Retired || (node.Connection.Flags & 0x40) != 0)
        {
            CloseReady(node);
            return new(true, false);
        }
        return new(true, true);
    }

    /// <summary>전체 조회가 보통 polling 끝에만 반납 노드를 실제 물리 제거한다.</summary>
    public void EndPoll()
    {
        if (!_polling)
            throw new InvalidOperationException("UDP Poll 대기가 아니다");
        _polling = false; ConnectionDevicePin? pin = _pollPin; _pollPin = null;
        IDisposable? source = _pollSourcePin; _pollSourcePin = null;
        try { _nodes.RemoveWhere(node => node.Retired); }
        finally { try { pin?.Dispose(); } finally { source?.Dispose(); } }
    }

    /// <summary>단독 메뉴와 같은 per-ID 본체를 반복해 위치·주소를 새로 만들지 않는다.</summary>
    public int Poll()
    {
        BeginPoll();
        int count = 0;
        try
        {
            // UDP로 더 받을 것이 없을 때까지 반복해 수신한다.
            for (; ; )
            {
                (int consumed, bool again) = ReceiveOne(UdpNodeId);
                count += consumed;
                if (!again)
                    break;
            }
        }
        catch
        {
            EndPoll();
            throw;
        }
        EndPoll();
        return count;
    }

    /// <summary>같은 지정 실제 노드의 직접 지참이며 다른 ID는 UDP로 해석하지 않는다.</summary>
    /// <param name="id">확인할 번호다. 12번만 유효하다.</param>
    public bool IsOpen(int id) =>
        id == UdpNodeId && CurrentNode() is { Socket: not null } node && (node.Connection.Flags & 0x40) == 0;

    /// <summary>현재 소켓이 실제로 묶은 UDP 포트이며 닫혔으면 0이다.</summary>
    public uint ListeningPort() => CurrentNode()?.Socket?.LocalEndPoint is IPEndPoint endpoint ? (uint)endpoint.Port : 0;

    /// <summary>원문 UDP 가상 준비 조회는 현재 노드 유무와 관계없이 0이다.</summary>
    /// <param name="id">조회할 번호다. 12번만 유효하다.</param>
    public int Status(int id)
    {
        _ = id; return 0;
    }

    /// <summary>원본처럼 자기 호스트명 첫 IPv4를 단일 프로필 주소로 둔다. 실패 시 family 0을 보존한다.</summary>
    public byte[] LocalAddress()
    {
        var result = new byte[20];
        try
        {
            string name = Dns.GetHostName();
            // 호스트 이름에 등록된 주소 중 IPv4 주소를 찾는다.
            foreach (IPAddress candidate in Dns.GetHostAddresses(name))
            {
                if (candidate.AddressFamily != AddressFamily.InterNetwork)
                    continue;
                byte[] raw = candidate.MapToIPv4().GetAddressBytes();
                Array.Copy(raw, 0, result, 4, 4);
                if (result[4] != 0 || result[5] != 0 || result[6] != 0 || result[7] != 0)
                    result[0] = 2;
                return result;
            }
        }
        catch (SocketException exception)
        {
            _lastError = exception.ErrorCode;
        }
        return result;
    }

    /// <summary>OS 실패를 직접 노출하지 않고 호출만 전달한다.</summary>
    public int LastError() => _lastError;

    /// <summary>현재 호스트 수명에서 없어지는 자기 소켓을 반납한다.</summary>
    public void Dispose()
    {
        if (_disposed) return; _disposed = true; _lifetime.Dispose();
    }

    /// <summary>마지막 대여 복귀 뒤 이 소유자의 노드와 소켓만 반납한다.</summary>
    private void ReleaseDevice()
    {
        // 각 토큰을 먼저 분리하고 같은 소켓만 닫는다.
        foreach (Node node in _nodes)
        {
            _registry?.Forget(node.Token); node.Socket?.Dispose(); node.Socket = null; node.Retired = true;
        }
        _nodes.Clear(); _standalone = null;
    }
}
