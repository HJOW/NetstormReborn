using System.Buffers.Binary;
using Netstorm.Net;

// CPP EditorLocalTransportTests의 독립 입력/효과 순서를 같은 원문 분배기로 대조한다.
namespace Netstorm.Tests;

/// <summary>State1/3 로컬 양끝의 생존·실제 바이트·현재 ID·예외 접두를 검사한다.</summary>
public sealed class EditorLocalTransportTests
{
    /// <summary>CPP와 같은 단일 원시 메시지다.</summary>
    private static readonly byte[] Message = [1, 0x24, 5, 0, 77];
    /// <summary>게임 상태를 성공으로 쓰지 않고 실제 외부 효과만 추적한다.</summary>
    private sealed class Effects
    {
        /// <summary>미사용 Player0과 실제1~8을 포함하는 물리다.</summary>
        public readonly byte[] Players = new byte[1620];
        /// <summary>원문과 같은 별도 시각 조회 순서를 센다.</summary>
        public uint Now = 100;
        /// <summary>현재 서버 권한이며 전송 생성/열기가 바꾸지 않는다.</summary>
        public bool Server;
        /// <summary>실제 수신 기록 수다.</summary>
        public int Records;
        /// <summary>실제 상위 종료 통지 수다.</summary>
        public int Terminations;
        /// <summary>가상 소멸 효과 수다.</summary>
        public int Closes;
        /// <summary>소멸 뒤 저장소 반납 수다.</summary>
        public int Releases;
        /// <summary>방향 관찰·수신·소멸의 실제 순서다.</summary>
        public readonly List<string> Trace = [];
        /// <summary>상위 원문 처리기의 선택된 실제 효과를 제공한다.</summary>
        public PacketDispatchHooks Hooks() => new()
        {
            Now = () => ++Now,
            Record = (node, _, _) => { Records++; Trace.Add("record:" + node.Sender); },
            Terminate = node => { Terminations++; node.Flags |= 0x40; Trace.Add("terminate"); },
            Close = node => { Assert.Equal(0u, node.Depth); Assert.NotEqual(0u, node.Flags & 0x40); Closes++; Trace.Add("close"); },
            Release = _ => { Releases++; Trace.Add("release"); },
        };
        /// <summary>같은 실제 Player와 권한을 빌려 새 독립 전송을 만든다.</summary>
        public EditorLocalTransport Wire(RawConnectionRegistry? registry = null) => new(Players, () => Server, Hooks(), registry);
    }
    /// <summary>같은 고정 version/원시 메시지 처리기를 설치한다.</summary>
    private static void Register(EditorLocalTransport wire, Action<uint, PacketConnection, ReadOnlyMemory<byte>> receive)
    { wire.Dispatch.Version(0x24, 1, 0); wire.Dispatch.Register(0x24, receive); }

    /// <summary>두 별도 초기 시각과 음수 수락/합성 연결 순서가 로그인·Player 쓰기를 추가하지 않는다.</summary>
    [Fact]
    public void ListenerAndClientPrecedeNegativePendingWithoutLogin()
    {
        var effects = new Effects(); using var wire = effects.Wire(); byte[] before = effects.Players.ToArray();
        Assert.False(wire.ListenerAlive || wire.ClientAlive || wire.PendingAlive); wire.Open(6799);
        Assert.True(wire.ListenerAlive && wire.ClientAlive); Assert.False(wire.PendingAlive); Assert.Equal(104u, effects.Now);
        Assert.Equal(9u, wire.Client.Sender); Assert.Equal(0x24u, wire.Client.Flags);
        Assert.Equal(103u, wire.Client.Received); Assert.Equal(104u, wire.Client.Heartbeat);
        Assert.Equal(101u, wire.Listener.Received); Assert.Equal(102u, wire.Listener.Heartbeat);
        Assert.Equal(6799u, wire.Port); Assert.Equal(new byte[] { 20, 0, 26, 143 }, wire.Client.Address[..4]);
        var connected = new List<uint>();
        wire.Dispatch.Register(1, (sender, node, packet) =>
        {
            Assert.Equal(1u, node.Depth); Assert.Equal(0u, node.Flags & 0x20); Assert.Equal(0xff, packet.Span[0]); connected.Add(sender);
        });
        Assert.Equal(0, wire.Poll()); Assert.True(wire.PendingAlive); Assert.Equal(108u, effects.Now);
        Assert.Equal(new uint[] { uint.MaxValue, 9 }, connected); Assert.Equal(4u, wire.Pending.Flags); Assert.Equal(4u, wire.Client.Flags);
        Assert.Equal(107u, wire.Pending.Received); Assert.Equal(106u, wire.Pending.Heartbeat);
        Assert.Equal(before, effects.Players); Assert.False(effects.Server); Assert.Equal(0, effects.Records);
        Assert.Equal(0, wire.Poll()); Assert.Equal(2, connected.Count);
    }
    /// <summary>unbuffered 송신은 복사만 하고 pending은 한 번·client 응답은 같은 Poll에서 소비한다.</summary>
    [Fact]
    public void QueuedRequestReplyPreservesPendingPollOrderAndOwnedBytes()
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6801); int requests = 0, replies = 0;
        wire.Dispatch.Observe(0x24, sending => effects.Trace.Add(sending != 0 ? "send" : "socket"));
        Register(wire, (sender, node, packet) =>
        {
            Assert.Equal(1u, node.Depth); Assert.Equal(77, packet.Span[4]);
            if (sender == uint.MaxValue) { requests++; effects.Trace.Add("request"); Assert.True(wire.Send(-1, Message)); }
            else { Assert.Equal(9u, sender); replies++; effects.Trace.Add("reply"); }
        });
        Assert.False(wire.Send(-1, Message)); Assert.False(wire.Send(1, Message));
        byte[] first = Message.ToArray(); Assert.True(wire.Send(9, first)); first[4] = 12; Assert.True(wire.Send(9, Message));
        Assert.Equal(2, wire.QueuedFrames); Assert.Equal(0, requests + replies);
        Assert.Equal(2, wire.Poll()); Assert.Equal(1, requests); Assert.Equal(1, replies); Assert.Equal(1, wire.QueuedFrames);
        Assert.Equal(new[] { "send", "send", "socket", "record:4294967295", "request", "send", "socket", "record:9", "reply" }, effects.Trace);
        Assert.Equal(2, wire.Poll()); Assert.Equal(2, requests); Assert.Equal(2, replies); Assert.Equal(0, wire.QueuedFrames);
        Assert.Equal(4, effects.Records); Assert.Equal(uint.MaxValue, wire.Pending.Sender); Assert.Equal(0u, wire.Pending.Depth);
    }
    /// <summary>수신 중 종료는 깊이를 보존하고 최외곽 복귀에서 한 번 반납하며 중첩 Poll은 거부한다.</summary>
    [Fact]
    public void CloseDuringReceiveDefersReleaseAndRejectsReentrantPoll()
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6799);
        Register(wire, (sender, node, _) =>
        {
            Assert.Equal(uint.MaxValue, sender); Assert.Equal(1u, node.Depth);
            Assert.Throws<InvalidOperationException>(() => wire.Poll()); wire.Disconnect(-1);
            Assert.True(wire.PendingAlive); Assert.Equal(0, effects.Closes); Assert.NotEqual(0u, node.Flags & 0x40);
        });
        Assert.True(wire.Send(9, Message)); Assert.Equal(1, wire.Poll()); Assert.False(wire.PendingAlive); Assert.True(wire.ClientAlive);
        Assert.Equal(1, effects.Closes); Assert.Equal(1, effects.Releases); Assert.False(wire.Send(-1, Message));
        wire.Disconnect(-1); wire.Disconnect(9); wire.CloseListener(); Assert.Equal(3, effects.Closes); Assert.Equal(3, effects.Releases);
        Assert.False(wire.ListenerAlive || wire.ClientAlive); Assert.Equal(0, wire.Poll());
        wire.Open(6799); Assert.True(wire.ClientAlive); Assert.False(wire.PendingAlive); Assert.Equal(0, wire.Poll()); Assert.True(wire.PendingAlive);
    }
    /// <summary>기존 분배기의 버전 종료 정책은 기록/수신을 추가하지 않고 다음 가상 수신에서 반납한다.</summary>
    [Fact]
    public void VersionTerminationUsesOriginalDispatcherAndNextPollRetirement()
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6799); int receives = 0;
        Register(wire, (_, _, _) => receives++); wire.Dispatch.Version(0x24, 2, 8);
        Assert.True(wire.Send(9, Message)); Assert.Equal(1, wire.Poll()); Assert.Equal(1, effects.Terminations);
        Assert.Equal(0, effects.Records); Assert.Equal(0, receives); Assert.True(wire.PendingAlive); Assert.NotEqual(0u, wire.Pending.Flags & 0x40);
        Assert.Equal(0, wire.Poll()); Assert.False(wire.PendingAlive); Assert.Equal(1, effects.Closes); Assert.Equal(1, effects.Releases);
    }
    /// <summary>상위 실패 뒤 이미 소비한 요청과 송신한 응답을 되돌리지 않고 Poll guard만 반납한다.</summary>
    [Fact]
    public void HandlerFailurePreservesPartialQueueAndReturnsPollingGuard()
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6799);
        Register(wire, (_, node, _) => { Assert.Equal(1u, node.Depth); Assert.True(wire.Send(-1, Message)); throw new InvalidOperationException("명시 상위 실패"); });
        Assert.True(wire.Send(9, Message)); Assert.Throws<InvalidOperationException>(() => wire.Poll());
        Assert.True(wire.PendingAlive && wire.ClientAlive); Assert.Equal(0u, wire.Pending.Depth); Assert.Equal(1, wire.QueuedFrames); Assert.Equal(1, effects.Records);
        int replies = 0; Register(wire, (sender, _, _) => { Assert.Equal(9u, sender); replies++; });
        Assert.Equal(1, wire.Poll()); Assert.Equal(1, replies); Assert.Equal(0, wire.QueuedFrames);
    }
    /// <summary>현재 음수 칸을 다른 Source와 공유하고 자기 별칭/리스너만 정리한다.</summary>
    [Fact]
    public void SharedRegistryKeepsForeignPendingAndNormalNodes()
    {
        var registry = new RawConnectionRegistry(); var effects = new Effects();
        var foreign = new PacketConnection(); uint token = registry.Track(foreign, () => { }, () => { });
        Assert.Equal(-1, registry.Accept(token)); registry.Register(12, token);
        using var wire = effects.Wire(registry); wire.Open(6799); Assert.Equal(0, wire.Poll()); Assert.Equal(unchecked((uint)-2), wire.Pending.Sender);
        Assert.Same(wire.Pending, wire.Connection(-2)); Assert.Null(wire.Connection(-1)); Assert.Null(wire.Connection(12));
        wire.CloseOwnedConnections(); Assert.False(wire.ClientAlive || wire.PendingAlive || wire.ListenerAlive);
        Assert.True(registry.Owns(token)); Assert.Same(foreign, registry.Node(token)); Assert.Equal(token, registry.Cleanup().Transceivers[12]);
        registry.Forget(token);
    }
    /// <summary>실제 재배치 뒤 Player 관문과 buffered type4를 사용하고 명시 flush 전에는 수신하지 않는다.</summary>
    [Fact]
    public void AssignedOwnerUsesLivePlayerGateAndBufferedFrames()
    {
        var effects = new Effects { Server = true }; using var wire = effects.Wire(); wire.Open(6799); wire.Poll();
        wire.AssignConnection(-1, 3); Assert.Same(wire.Pending, wire.Connection(3)); Assert.Null(wire.Connection(-1)); Assert.Equal(3u, wire.Pending.Sender);
        Assert.False(wire.Send(3, Message)); BinaryPrimitives.WriteUInt32LittleEndian(effects.Players.AsSpan(3 * 180 + 0x50), 1);
        int receives = 0; Register(wire, (sender, _, packet) => { Assert.Equal(9u, sender); Assert.Equal(77, packet.Span[4]); receives++; });
        Assert.True(wire.Send(3, Message)); Assert.Equal(0, wire.QueuedFrames); Assert.Equal(0, wire.Poll());
        wire.FlushOne(3); Assert.Equal(1, wire.QueuedFrames); Assert.Equal(1, wire.Poll()); Assert.Equal(1, receives);
    }
    /// <summary>송신 observer는 실제 작성 버퍼를 바꾸며 복사 뒤 방향1 기록도 같은 현재 선언 길이를 읽는다.</summary>
    [Fact]
    public void MutableObserverChangesOriginalBytesBeforeQueueCopy()
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6799); byte[] packet = [1, 0x24, 4, 0, 8];
        wire.Dispatch.ObservePacket(0x24, (memory, sending) => { if (sending == 1) { memory.Span[2] = 5; memory.Span[4] = 99; } });
        Assert.Throws<InvalidOperationException>(() => wire.Send(9, packet));
        int receives = 0; Register(wire, (_, _, bytes) => { Assert.Equal(99, bytes.Span[4]); receives++; });
        Assert.True(wire.SendMutable(9, packet)); Assert.Equal(5, packet[2]); packet[4] = 7;
        Assert.Equal(1, wire.Poll()); Assert.Equal(1, receives);
    }

    /// <summary>client의 무효 프레임 sentinel은 같은 끝의 다음 정상 프레임을 다음 Poll까지 남긴다.</summary>
    [Fact]
    public void InvalidClientFrameStopsCurrentEndpointWithoutConsumingItsSuccessor()
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6799); wire.Poll();
        int receives = 0, observers = 0; Register(wire, (sender, _, _) => { Assert.Equal(9u, sender); receives++; });
        wire.Dispatch.RequireLength(0x24, 5); wire.Dispatch.Observe(0x24, sending => { if (sending == 0) observers++; });
        Assert.True(wire.Send(-1, new byte[] { 1, 0x24, 4, 0 })); Assert.True(wire.Send(-1, Message));
        Assert.Equal(1, wire.Poll()); Assert.Equal(1, wire.QueuedFrames); Assert.Equal(0, receives + observers + effects.Records);
        Assert.Equal(1, wire.Poll()); Assert.Equal(1, receives); Assert.Equal(1, observers); Assert.Equal(1, effects.Records);
    }

    /// <summary>양끝의 마지막 수신 protocol을 보존해 합성 종료를 한 번만 분배한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PeerTerminationPreservesCurrentReceiveProtocol(bool receivingClient)
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6799); wire.Poll();
        uint expected = receivingClient ? 9u : uint.MaxValue; int received = 0, notices = 0;
        Register(wire, (sender, _, bytes) => { Assert.Equal(expected, sender); Assert.Equal(1, bytes.Span[0]); received++; });
        wire.Dispatch.Version(2, 1, 4);
        wire.Dispatch.Register(2, (sender, node, bytes) =>
        {
            Assert.Equal(expected, sender); Assert.Equal(1u, node.Depth); Assert.Equal(new byte[] { 1, 2, 4, 0 }, bytes.ToArray()); notices++;
        });
        Assert.True(wire.Send(receivingClient ? -1 : 9, Message)); Assert.Equal(1, wire.Poll()); Assert.Equal(1, received);
        wire.Disconnect(receivingClient ? -1 : 9); Assert.Equal(0, wire.Poll()); Assert.Equal(1, notices); Assert.Equal(0, effects.Terminations);
        Assert.Equal(0, wire.Poll()); Assert.Equal(1, notices); Assert.Equal(1, effects.Records);
        Assert.False(wire.Send(receivingClient ? 9 : -1, Message)); Assert.Equal(1, notices);
    }

    /// <summary>부재 ID와 음수 하한 자연 반환은 살아 있는 양끝/큐/flags를 변경하지 않는다.</summary>
    [Fact]
    public void NativeNegativeDisconnectBoundsPreserveLiveEnds()
    {
        var effects = new Effects(); using var wire = effects.Wire(); wire.Open(6799); wire.Poll(); Assert.True(wire.Send(9, Message));
        uint clientFlags = wire.Client.Flags, pendingFlags = wire.Pending.Flags; int queued = wire.QueuedFrames;
        // 원문 -32 이하와 실제 부재 정상 번호를 같은 현재 표에서 확인한다.
        foreach (int id in new[] { int.MinValue, -33, -32, -31, 0, 1, 8, 21 }) wire.Disconnect(id);
        Assert.True(wire.ClientAlive && wire.PendingAlive && wire.ListenerAlive);
        Assert.Equal(clientFlags, wire.Client.Flags); Assert.Equal(pendingFlags, wire.Pending.Flags); Assert.Equal(queued, wire.QueuedFrames);
        Assert.Equal(0, effects.Closes + effects.Releases);
    }

    /// <summary>실제 소멸 효과가 depth를 바꿔도 진입 때0을 캡처한 원문 부모의 free는 계속한다.</summary>
    [Fact]
    public void NativeDeferredCloseKeepsCapturedDepthAcrossExternalEffect()
    {
        var effects = new Effects(); PacketDispatchHooks hooks = effects.Hooks(); var close = hooks.Close!;
        hooks.Close = node => { close(node); node.Depth = 7; };
        using var wire = new EditorLocalTransport(effects.Players, () => effects.Server, hooks);
        wire.Open(6799); wire.Disconnect(9);
        Assert.False(wire.ClientAlive); Assert.True(wire.ListenerAlive); Assert.Equal(7u, wire.Client.Depth);
        Assert.Equal(1, effects.Closes); Assert.Equal(1, effects.Releases); Assert.Equal(new[] { "close", "release" }, effects.Trace);
    }

    /// <summary>실제 포트/새 수명/헤더/선언 길이와 필수 hooks의 선택 계약을 확인한다.</summary>
    [Fact]
    public void SelectedContractsRejectInvalidPhysicalInputs()
    {
        var effects = new Effects(); using var wire = effects.Wire();
        Assert.Throws<InvalidOperationException>(() => wire.Open(0)); Assert.Throws<InvalidOperationException>(() => wire.Open(65536));
        Assert.False(wire.ListenerAlive || wire.ClientAlive); wire.Open(6799);
        Assert.Throws<InvalidOperationException>(() => wire.Open(6799)); Assert.Throws<ArgumentOutOfRangeException>(() => wire.Send(-33, Message));
        Assert.Throws<ArgumentException>(() => wire.Send(9, new byte[3]));
        Assert.Throws<ArgumentOutOfRangeException>(() => wire.Send(9, new byte[] { 1, 0x24, 6, 0, 77 }));
        Assert.Equal(0, wire.QueuedFrames); Assert.Throws<InvalidOperationException>(() => wire.AcceptPending());
        Assert.Throws<InvalidOperationException>(() => wire.ReceiveOne(9)); Assert.Throws<ArgumentOutOfRangeException>(() => wire.FlushOne(-1));
        PacketDispatchHooks missing = effects.Hooks(); missing.Now = null;
        Assert.Throws<ArgumentException>(() => new EditorLocalTransport(effects.Players, () => effects.Server, missing));
    }
}
