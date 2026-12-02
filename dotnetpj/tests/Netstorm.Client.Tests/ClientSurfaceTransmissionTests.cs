using System.Runtime.InteropServices;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 실제 장기 Root 전송의 현재 Player 관문·공유 버퍼·Source 수명을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>ClientMain의 첫 Squid 송신/선택 장치를 실제 내부 전송과 결합한 검사다.</summary>
public sealed class ClientSurfaceTransmissionTests
{
    /// <summary>게임 실행 없이 같은 Client 물리와 실제 내부 Source를 준비한다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>현재 Player·선택 값을 소유하는 장기 전역이다.</summary>
        public ClientGameplayGlobals Game { get; } = new();
        /// <summary>같은 Template 로딩 깊이 owner다.</summary>
        public CampaignTemplateStorage Templates { get; } = new();
        /// <summary>현재 실제 Registry와 약한 Source 장부다.</summary>
        public ClientConnectionGlobals Connections { get; }
        /// <summary>제품과 같은 최초 설치 경로의 Surface다.</summary>
        public ClientSurfaceGlobals Surface { get; }
        /// <summary>실제 선택 해제의 선택된 위치만 관찰한다.</summary>
        public Action Clear { get; set; } = () => throw new IOException("미선택 선택 해제");
        /// <summary>실제 송신 장치가 받은 선언 길이 바이트다.</summary>
        public List<byte[]> Sent { get; } = [];
        /// <summary>열린 같은 내부 Source이며 종료 때 현재 노드를 먼저 반납한다.</summary>
        private CompositeMissionTransport? _source;

        /// <summary>장치 설치 중 상태를 조회하지 않고 Process 생성 앞에 전송/선택 함수를 연결한다.</summary>
        public Scene(bool initializePlayers = true)
        {
            var local = new ClientLocalStateGlobals(Game, new()); Connections = new(local);
            Surface = new(Game, new(local), new(), () => throw new IOException("설치 중 시각 조회"), installDevices: surface =>
            {
                surface.Storage.BindSerializationGlobals(Templates.SerializationGlobals);
                surface.BindDisplayDiagnostics((_, _, _) => throw new IOException("미선택 원본 진단"));
                surface.BindNativeTransmission(Connections, () => Clear());
            });
            if (initializePlayers) Game.PlayerRecords.Initialize((_, _) => { });
        }

        /// <summary>첫 자산 표를 설치해 실제 Squid writer와 공장을 사용할 수 있게 한다.</summary>
        public int Squid()
        {
            var types = Enumerable.Range(0, 188).Select(index => new OriginalTypeRecord { ConstructorAddress = OriginalConstructors.Address(index), FootX = 1, FootY = 1 }).ToArray();
            Surface.Storage.InitializeAssetTables(types, Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(), Enumerable.Range(0, 188).Select(_ => new SquidDisplayShape()).ToArray());
            Game.GameAux.SquidTransmission.Compress = 0; Game.GameAux.SquidTransmission.ClientSidAllowed = 1;
            return Surface.Storage.FactoryExecutor().Create(74);
        }

        /// <summary>Player2와 Client9의 실제 내부 양끝을 열며 observer만 주입한다.</summary>
        public CompositeMissionTransport Open(Action<Memory<byte>, uint>? observe = null)
        {
            Game.Authority.Server = true;
            _source = new(CompositeTransportRole.InternalMission, Game.PlayerRecords.Records, () => Game.Authority.Server,
                new() { Now = () => 100, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { }, Players = () => Game.PlayerRecords.Records, Sent = (_, packet, length) => Sent.Add(packet.Span[..length].ToArray()) }, Connections.Registry, Game);
            Connections.PacketSources.Publish(_source);
            _source.InternalTransport.RegisterLogin((_, _, _) => throw new IOException("미선택 로그인"));
            _source.Serve(6799); _source.Connect(new byte[20], 6799); Assert.Equal(0, _source.Poll()); _source.Assign(-1, 2);
            if (observe is not null) { _source.Dispatch.ObservePacket(0x24, observe); _source.Dispatch.ObservePacket(0x2c, observe); }
            return _source;
        }

        /// <summary>같은 장기 Player의 활성 BYTE만 검사 입력으로 바꾼다.</summary>
        public void Active(int owner, bool active) => Game.PlayerRecords.Records.Span[owner * 180 + 0x50] = active ? (byte)1 : (byte)0;
        /// <summary>같은2048BYTE 버퍼의 앞5BYTE만 테스트 메시지로 쓴다.</summary>
        public void Broadcast()
        {
            byte[] buffer = Game.GameAux.SquidTransmission.Buffer;
            new byte[] { 1, 0x24, 5, 0, 77 }.CopyTo(buffer, 0);
            Surface.Storage.BroadcastProcessForm(5);
        }
        /// <summary>검사용 별칭을 해제한 뒤 실제 노드와 Source의 외부 수명을 반납한다.</summary>
        public void Dispose()
        {
            Connections.Registry.Cleanup().Transceivers[3] = 0;
            if (_source is { Released: false } source) { source.CloseRoom(); source.Dispose(); }
        }
    }

    /// <summary>첫 설치는 미초기화 Player·시계·선택을 읽지 않으며 조회는 현재 전체 DWORD를 보존한다.</summary>
    [Fact]
    public void FirstInstallationPreservesUninitializedPlayersAndCurrentSelection()
    {
        using var scene = new Scene(false);
        Assert.True(scene.Surface.Storage.UsesNativeTransmissionDevices()); Assert.True(scene.Surface.Processes.HasDevices());
        Assert.False(scene.Game.PlayerRecords.Initialized); Assert.False(scene.Game.Borrowed());
        scene.Game.Selection.Selected.Value = 0xfedcba98; Assert.Equal(0xfedcba98u, scene.Surface.Storage.CurrentProcessSelection());
        scene.Game.Selection.Selected.Value = 7; Assert.Equal(7u, scene.Surface.Storage.CurrentProcessSelection());
        Assert.Throws<ArgumentOutOfRangeException>(scene.Broadcast);
    }

    /// <summary>같은 현재 Gump TYPE과 실제 명령 큐로 종속 UI 갱신을 전달한다.</summary>
    [Fact]
    public void ContentNoticeUsesCurrentGumpTypeAndActualInputQueue()
    {
        using var scene = new Scene(); var storage = scene.Surface.Storage; var input = new Input.InputQueue();
        scene.Surface.BindNativeContentCommand(input); int parent = storage.Pool.Allocate(); int form = storage.Pool.Allocate();
        Span<byte> head = storage.Pool.AllocatedBytes(parent); head.Clear(); head[6] = (byte)form; head[7] = (byte)(form >> 8);
        Span<byte> child = storage.Pool.AllocatedBytes(form); child.Clear(); child[10] = 4;
        var terminal = storage.ContainedUnpopExecutor(); scene.Game.GumpFormTypeBox.Value = 4; terminal.NotifyUi(parent);
        Assert.Equal(new Input.InputEvent(0x02000039, parent, 0), input.Pop(false));
        scene.Game.GumpFormTypeBox.Value = 3; terminal.NotifyUi(parent); Assert.True(input.Empty);
        child[10] = 3; terminal.NotifyUi(parent); Assert.Equal(new Input.InputEvent(0x02000039, parent, 0), input.Pop(false));
    }

    /// <summary>내용물 수명과 기존 커서·Player 소비자가 같은 현재 DWORD를 양방향으로 읽는다.</summary>
    [Fact]
    public void ContentOwnersShareActualCursorAndBattlePlayerValues()
    {
        using var scene = new Scene(); var cursor = scene.Game.Cursor; var player = scene.Game.Player;
        Assert.Equal(0u, cursor.PreviewBox.Value); Assert.Equal(1u, player.BattleOwnerBox.Value);
        cursor.Preview = 0x12345678; player.BattleOwner = 7;
        Assert.Equal(0x12345678u, cursor.PreviewBox.Value); Assert.Equal(7u, player.BattleOwnerBox.Value);
        cursor.PreviewBox.Value = 0xfedcba98; player.BattleOwnerBox.Value = 3;
        Assert.Equal(0xfedcba98u, cursor.Preview); Assert.Equal(3u, player.BattleOwner);
        cursor.Reset(); Assert.Equal(0u, cursor.PreviewBox.Value); Assert.Equal(3u, player.BattleOwnerBox.Value);
    }

    /// <summary>현재 수입 헤더를 실제 내부 연결로 보내고 비활성·NULL 대상을 건너뛴다.</summary>
    [Fact]
    public void ContentIncomeUsesCurrentHeaderAndActualConnection()
    {
        using var scene = new Scene(); scene.Active(2, true);
        ClientContentIncomeSender.Send(scene.Game, scene.Surface, scene.Connections, 2); Assert.Empty(scene.Sent);
        var source = scene.Open(); int observed = 0;
        source.Dispatch.ObservePacket(0x5a, (packet, _) => { Assert.Equal(8, packet.Length); observed++; });
        ClientContentIncomeSender.Send(scene.Game, scene.Surface, scene.Connections, 2);
        byte[] sent = Assert.Single(scene.Sent); Assert.Equal(5, sent.Length); Assert.Equal(new byte[] { 1, 0x5a, 5, 0 }, sent[..4]); Assert.Equal(1, observed);
        scene.Game.GameAux.ContentIncomeHeader = new(0x5a, 0x81, 6);
        ClientContentIncomeSender.Send(scene.Game, scene.Surface, scene.Connections, 2);
        Assert.Equal(2, observed); Assert.Equal(6, scene.Sent[1].Length); Assert.Equal(new byte[] { 1, 0x5a, 6, 0 }, scene.Sent[1][..4]);
        scene.Active(2, false); ClientContentIncomeSender.Send(scene.Game, scene.Surface, scene.Connections, 2); Assert.Equal(2, scene.Sent.Count);
    }

    /// <summary>건설 환불과 취소는 현재 연결·활성 관문과 실제 송신 관찰기를 사용한다.</summary>
    [Fact]
    public void ConstructionFailurePacketsUseCurrentConnectionAndObserver()
    {
        using var scene = new Scene(); scene.Active(2, true);
        var money = new ConstructionMoneyNotice { Player = 2, Source = 2, Kind = 1, Amount = 37 };
        var reject = new ConstructionRejectNotice { X = 4, Y = 5, Type = 100, Argument = 3, Direction = 1 };
        ClientConstructionPacketSender.SendMoney(scene.Game, scene.Surface, scene.Connections, 2, money); Assert.Empty(scene.Sent);
        var source = scene.Open(); int observed = 0;
        source.Dispatch.ObservePacket(0x6c, (packet, sending) => { Assert.Equal(1u, sending); Assert.Equal(11, packet.Length); packet.Span[7]++; observed++; });
        source.Dispatch.ObservePacket(0x2f, (packet, sending) => { Assert.Equal(1u, sending); Assert.Equal(15, packet.Length); observed++; });
        ClientConstructionPacketSender.SendMoney(scene.Game, scene.Surface, scene.Connections, 2, money);
        ClientConstructionPacketSender.SendReject(scene.Game, scene.Surface, scene.Connections, 2, reject);
        byte[] expectedMoney = RawConstructionFailurePackets.WriteMoney(money); expectedMoney[7]++;
        Assert.Equal(expectedMoney, scene.Sent[0]); Assert.Equal(RawConstructionFailurePackets.WriteReject(reject), scene.Sent[1]); Assert.Equal(2, observed);
        scene.Active(2, false); ClientConstructionPacketSender.SendReject(scene.Game, scene.Surface, scene.Connections, 2, reject);
        Assert.Equal(2, observed); Assert.Equal(2, scene.Sent.Count);
    }

    /// <summary>다른 Player에 보내는 Tell은 실제 70h 관찰기와 같은 가변 버퍼를 순서대로 사용한다.</summary>
    [Fact]
    public void ConstructionTellReusesPacketAcrossCurrentRecipients()
    {
        using var scene = new Scene(); scene.Active(2, true); scene.Active(3, true);
        var source = scene.Open(); NativeGameplayPacketReceivers.InstallTell(scene.Game, scene.Surface.Storage, source.Dispatch);
        scene.Connections.Registry.Cleanup().Transceivers[3] = scene.Connections.Registry.TokenFor(source.InternalTransport.Client);
        var observer = source.Dispatch.Registration(0x70).PacketObserver!; byte[]? first = null; int calls = 0;
        source.Dispatch.ObservePacket(0x70, (packet, sending) =>
        {
            Assert.True(MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)packet, out var segment));
            if (first is null) first = segment.Array; else Assert.Same(first, segment.Array);
            observer(packet, sending); packet.Span[8]++; calls++;
        });
        ClientConstructionPacketSender.SendTell(scene.Game, scene.Surface, scene.Connections, 1, "Alice"u8.ToArray(), true);
        Assert.Equal(2, calls); Assert.Equal(2, scene.Sent.Count);
        Assert.Equal("Blice\0"u8.ToArray(), scene.Sent[0][8..]); Assert.Equal("Clice\0"u8.ToArray(), scene.Sent[1][8..]);
        Assert.All(scene.Sent, packet => Assert.Equal(14, packet.Length));
        scene.Active(2, false); scene.Active(3, false);
        ClientConstructionPacketSender.SendTell(scene.Game, scene.Surface, scene.Connections, 2, "x"u8.ToArray(), false);
        Assert.Equal(2, calls);
    }

    /// <summary>활성 Player의 NULL 연결도 Source나 Runtime을 요구하지 않고 자연 반환한다.</summary>
    [Fact]
    public void NullConnectionsAndInactiveTargetsNeedNoSourceOrRuntime()
    {
        using var scene = new Scene(); scene.Active(2, true); scene.Broadcast();
        int sid = scene.Squid(); var writer = scene.Surface.Storage.TransmissionExecutor();
        writer.SendTo(sid, 2, 0); writer.SendTo(sid, 0, 0); writer.SendTo(sid, 9, 0);
        Assert.Empty(scene.Sent); Assert.False(scene.Game.Borrowed());
    }

    /// <summary>같은 전체 버퍼를 전달하며 방송 도중 바뀐 로컬 owner와 다음 Player flag를 다시 읽는다.</summary>
    [Theory]
    [InlineData(true)] [InlineData(false)]
    public void BroadcastRereadsCurrentOwnerAndNextPlayerAfterObserver(bool changeLocalOwner)
    {
        using var scene = new Scene(); scene.Active(2, true); scene.Active(3, true); scene.Game.Player.BattleOwner = 1;
        byte[] buffer = scene.Game.GameAux.SquidTransmission.Buffer; buffer[2047] = 0xa5; int observed = 0;
        var source = scene.Open((packet, sending) =>
        {
            Assert.Equal(1u, sending); Assert.Equal(2048, packet.Length);
            Assert.True(MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)packet, out var segment)); Assert.Same(buffer, segment.Array);
            Assert.Equal(0xa5, packet.Span[2047]); packet.Span[4]++; observed++;
            if (changeLocalOwner) scene.Game.Player.BattleOwner = 3; else scene.Active(3, false);
        });
        scene.Connections.Registry.Cleanup().Transceivers[3] = scene.Connections.Registry.TokenFor(source.InternalTransport.Client);
        scene.Broadcast(); Assert.Equal(1, observed); Assert.Equal(new byte[] { 1, 0x24, 5, 0, 78 }, Assert.Single(scene.Sent));
        Assert.Equal(0xa5, buffer[2047]); Assert.False(scene.Game.Borrowed());
    }

    /// <summary>방송의 이미 고른 가상+4는 로컬 번호와 활성 관문을 중복 적용하지 않는다.</summary>
    [Fact]
    public void BroadcastPassesSameBufferAcrossBothActualEndpoints()
    {
        using var scene = new Scene(); scene.Active(2, true); scene.Active(3, true); scene.Game.Player.BattleOwner = 1;
        int observed = 0; var source = scene.Open((packet, _) => { packet.Span[4]++; observed++; });
        scene.Connections.Registry.Cleanup().Transceivers[3] = scene.Connections.Registry.TokenFor(source.InternalTransport.Client);
        scene.Broadcast(); Assert.Equal(2, observed); Assert.Equal(new byte[] { 78, 79 }, scene.Sent.Select(packet => packet[4]).ToArray());
    }

    /// <summary>대상 writer는 현재 활성 상태와 실제 Source를 사용하고 observer 예외 뒤에도 수명을 반납한다.</summary>
    [Fact]
    public void TargetUsesActualSourceAndObserverExceptionReleasesPins()
    {
        using var scene = new Scene(); int sid = scene.Squid(); int observed = 0;
        var failure = new IOException("선택된 observer 실패"); bool fail = true;
        var source = scene.Open((packet, _) => { Assert.Equal(2048, packet.Length); packet.Span[2] = 35; observed++; if (fail) throw failure; });
        var writer = scene.Surface.Storage.TransmissionExecutor();
        writer.SendTo(sid, 2, 0); Assert.Equal(0, observed);
        scene.Active(2, true); Assert.Same(failure, Assert.Throws<IOException>(() => writer.SendTo(sid, 2, 0)));
        fail = false; writer.SendTo(sid, 2, 0); Assert.Equal(2, observed); Assert.Equal(35, Assert.Single(scene.Sent).Length);
        source.CloseRoom(); source.Dispose(); Assert.True(source.Released);
    }

    /// <summary>빈 메뉴 선택 정리는 World를 만들지 않으며 실제 Session이 있으면 전체 Runtime을 호출 끝까지 고정한다.</summary>
    [Fact]
    public void ClearSelectionPinsOnlyActualBorrowedRuntime()
    {
        using var scene = new Scene(); int calls = 0;
        scene.Clear = () => { calls++; Assert.False(scene.Game.Borrowed()); };
        var clear = new SquidDestroyEvent(SquidDestroyEffect.ClearSelection, 5, 0, 0);
        scene.Surface.Storage.DefaultProcessAssetHooks().Emit!(clear); Assert.Equal(1, calls);
        var session = new HostSession(scene.Surface.Kernel, new(17), new(23), sharedSurface: scene.Surface, sharedTemplates: scene.Templates);
        var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        scene.Clear = () =>
        {
            calls++; Assert.True(scene.Game.RuntimeCallActive(session)); runtime.Dispose(); Assert.False(runtime.Released);
            Assert.Throws<InvalidOperationException>(session.ReleasePlayerRecordViews);
        };
        scene.Surface.Storage.DefaultProcessAssetHooks().Emit!(clear); Assert.Equal(2, calls); Assert.True(runtime.Released);
        session.ReleasePlayerRecordViews(); Assert.False(scene.Game.Borrowed());
    }

    /// <summary>다른 Client 연결표는 최초 장치 쓰기 전에 거부한다.</summary>
    [Fact]
    public void RejectsDifferentClientBeforeInstallingTransmission()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var other = new ClientConnectionGlobals(new(new(), new()));
        RawSurfaceStorage? prefix = null;
        Assert.Throws<ArgumentException>(() => new ClientSurfaceGlobals(game, new(local), new(), () => 0, installDevices: surface =>
        {
            prefix = surface.Storage; surface.BindNativeTransmission(other, () => throw new IOException("거부 중 선택 금지"));
        }));
        Assert.NotNull(prefix); Assert.False(prefix.UsesNativeTransmissionDevices());
    }
    /// <summary>현재 실제 내부 서버 채널9에 건설 요청을 보내고 같은 패킷을 수신한다.</summary>
    [Fact]
    public void ConstructionRequestUsesActualServerChannel()
    {
        using var scene = new Scene(); var source = scene.Open(); var received = new List<byte[]>();
        source.Dispatch.RegisterCanonicalDirect(0x3e, 0x9999, (_, _, packet) => received.Add(packet.ToArray()));
        byte[] packet = new byte[25]; RawConstructionCommand.Write(new(100, 50, 60, 3, 2, 1), packet);
        ClientConstructionPacketSender.SendRequest(scene.Game, scene.Surface, scene.Connections, 9, packet);
        source.Flush(); source.Poll(); Assert.Equal(packet, Assert.Single(received));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientConstructionPacketSender.SendRequest(scene.Game, scene.Surface, scene.Connections, 2, packet));
    }
}
