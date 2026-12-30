using System.Buffers.Binary;
using Netstorm.Core.Display;
using Netstorm.Core.Original;
using Netstorm.Net;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientPacketDispatchParentTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

// 공통 패킷 분배 부모의 41h·로그인·Native gameplay·Carrier/Construction·장기 CS 설치를 검사하는 클래스다. 2026-11-23 0.897에서 R4-6 전송·수신 묶음용으로 추가하고 0.899에서 Native gameplay 묶음을, 0.964에서 Carrier/Construction 묶음을, 0.966에서 장기 CS 묶음(0x7b·0x7c)을 이었다.
// 근거: R4-6 남음의 "공통 41h가 Root.ReceiveNativePacketChat을 부르는 전송 설치"와 "NativeLoginPacketReceivers의 실제 MonoGame Root 설치 호출"이다. 0.969에서 연결 종료 2번을, 0.970에서 전투 시작 1a/1b를 이었다.
public sealed class ClientPacketDispatchParentTests
{
    /// <summary>같은 실제 두 구독자 DWORD다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 두 구독자 DWORD다.</summary>
        public readonly ClientSubscriberGlobals Subscribers = new();
        /// <summary>같은 실제 Player/권한/현재 세션 소유자다.</summary>
        public readonly ClientGameplayGlobals Game;
        /// <summary>같은 실제 State/동기화 장기 주소다.</summary>
        public readonly ClientLocalStateGlobals Local;
        /// <summary>같은 실제 연결 Registry/Source 장부다.</summary>
        public readonly ClientConnectionGlobals Connections;
        /// <summary>같은 실제 표면/시계/커널이다.</summary>
        public readonly ClientSurfaceGlobals Surface;
        /// <summary>창이 없어도 존재하는 실제 마스크/현재 UI 슬롯이다.</summary>
        public readonly ClientChatWindowGlobals Chat = new();
        /// <summary>같은 Client 수명으로 유지하는 실제 CS 슬롯·할당 owner다.</summary>
        public readonly ClientChallengeGlobals Challenge = new();
        /// <summary>외부 표시 진단의 실제 선택 줄 번호다.</summary>
        public readonly List<uint> Assertions = [];
        /// <summary>실제 공통 소유자만 만들고 창/소리/네트워크는 열지 않는다.</summary>
        public Scene(bool native = false)
        {
            Game = new(Subscribers); Local = new(Game, new()); Connections = new(Local); Surface = new(Game, new(Local), new Kernel(), () => 1000, native ? new() { Broadcast = _ => { }, Connected = _ => false, Send = (_, _) => { } } : null); Surface.BindDisplayDiagnostics((_, _, line) => Assertions.Add(line));
        }
    }
    /// <summary>실제 현재 물리의 DWORD/WORD/BYTE만 기록한다.</summary>
    /// <param name="bytes">대상 슬롯 바이트다.</param>
    /// <param name="at">쓰기 시작 위치다.</param>
    /// <param name="value">쓸 값이다.</param>
    /// <param name="width">쓸 폭이다.</param>
    private static void Put(Span<byte> bytes, int at, uint value, int width = 4)
    {
        // 원문 비정렬 필드 폭만 낮은 BYTE부터 기록한다.
        for (int index = 0; index < width; index++) bytes[at + index] = (byte)(value >> (8 * index));
    }
    /// <summary>실제 시계/기록/종료 장치를 빈 몸체로 둔다.</summary>
    private static PacketDispatchHooks DispatchHooks() => new() { Now = () => 100, Record = (_, _, _) => { }, Terminate = _ => { }, Close = _ => { }, Release = _ => { } };
    /// <summary>실제 장기 연결 활성을 고정 값으로 둔다.</summary>
    private static ConnectionActivityHooks ActivityHooks() => new() { WallSeconds = () => 100.0, FrameNumber = () => 100, Server = () => true, EraseStatus = (_, _) => { } };
    /// <summary>같은 장기 Client 장치로 실제 분배기를 묶는다.</summary>
    private static RawPacketDispatch Build(Scene scene, Action<Memory<byte>> receive, Func<uint>? recordRequested = null, Action<string>? openRecord = null,
        Func<string, int>? config = null, Action<uint, string>? diagnosticLog = null, Action<string>? tell = null,
        ClientNsInfoGlobals? nsInfo = null, Action? saveServers = null, Action<uint>? refreshMetaObject = null, Action<uint>? updateMetaBattle = null, Action<uint, uint>? updateMetaParticipant = null, Action? refreshMetaInfo = null, Func<string, string>? translateMetaSail = null, Action? metaGuySound = null, ClientMetaMoveAudioHooks? metaMoveAudio = null) => ClientPacketDispatch.Build(
        DispatchHooks(), scene.Game, scene.Connections, scene.Surface, scene.Chat, receive,
        (expression, file, line) => scene.Assertions.Add(line), ActivityHooks(), scene.Challenge, recordRequested, openRecord, config, diagnosticLog, tell, nsInfo, saveServers, refreshMetaObject, updateMetaBattle, updateMetaParticipant, refreshMetaInfo, translateMetaSail: translateMetaSail, metaGuySound: metaGuySound, metaMoveAudio: metaMoveAudio);
    /// <summary>같은 장부로 실제 수송을 만들고 소유 중인 현재 연결을 돌려준다. Source 선택·복제·연결 효과가 같은 실제 장치를 쓰는지 대조한다.</summary>
    private static CompositeMissionTransport MakeOwnedConnection(Scene scene, out PacketConnection connection)
    {
        // 수송 생성·listener·연결·재배치는 같은 실제 owner 묶음으로 수행한다.
        scene.Game.Authority.Server = true;
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        var transport = ClientCampaignTransport.Make(scene.Game, scene.Connections, scene.Surface, scene.Chat, _ => { }, (_, _, _) => { },
            new() { WallSeconds = () => 100.0, FrameNumber = () => 100, Server = () => scene.Game.Authority.Server, EraseStatus = (_, _) => { } },
            scene.Challenge, CompositeTransportRole.InternalMission, new OriginalGameClock(0), () => 100u,
            (_, _, _, _) => { }, null);
        transport.InternalTransport.RegisterLogin((_, _, _) => { });
        transport.Serve(6799);
        transport.Connect(new byte[20], 6799);
        Assert.Equal(0, transport.Poll());
        transport.Assign(-1, 1);
        connection = transport.Connection(1) ?? throw new InvalidOperationException("소유 중인 현재 연결 누락");
        return transport;
    }
    /// <summary>원문 1a 입력 패킷을 조립한다. 길이는 개수×71+15의 실제 선언 길이를 따른다.</summary>
    private static byte[] ZonePacket(byte clients, uint address)
    {
        // 종류·개수·주소를 같은 위치에 두고 나머지는 0으로 둔다.
        byte[] packet = new byte[clients * 71 + 15];
        packet[1] = 0x1a;
        packet[14] = clients;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(10, 4), address);
        return packet;
    }
    /// <summary>원문 1b 38BYTE 입력 패킷을 조립한다.</summary>
    private static byte[] PeerPacket(uint address, string text)
    {
        // 주소와 NUL 끝 문자열을 같은 위치에 둔다.
        byte[] packet = new byte[38];
        packet[1] = 0x1b;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), address);
        byte[] body = System.Text.Encoding.ASCII.GetBytes(text);
        body.CopyTo(packet.AsSpan(8, System.Math.Min(body.Length, 30)));
        return packet;
    }
    /// <summary>부모는 41h 실제 F와 로그인 묶음을 같은 분배기에 설치한다.</summary>
    [Fact]
    public void ParentInstallsChatAndLoginEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.NotNull(dispatch.SnapshotReceiver(0x27));
        Assert.NotNull(dispatch.SnapshotReceiver(0x2b));
        Assert.Empty(scene.Assertions);
    }
    /// <summary>부모는 설정·버전·기술 묶음을 같은 분배기에 설치한다. 가변 묶음은 기존 관찰기 검사가 대조한다.</summary>
    [Fact]
    public void ParentInstallsSettingsVersionAndTechEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        Assert.Equal(0x0044dc20u, dispatch.SnapshotReceiver(0x32)!.NativeEntry);
        Assert.Equal(0x004b3af0u, dispatch.SnapshotReceiver(0x0b)!.NativeEntry);
        Assert.Equal(0x004b49e0u, dispatch.SnapshotReceiver(0x69)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>부모는 Native gameplay 6종 묶음을 같은 분배기에 설치한다.</summary>
    [Fact]
    public void ParentInstallsNativeGameplayEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        Assert.Equal(0x0045e4f0u, dispatch.SnapshotReceiver(0x74)!.NativeEntry);
        Assert.Equal(0x0045e410u, dispatch.SnapshotReceiver(0x38)!.NativeEntry);
        Assert.Equal(0x0045e5d0u, dispatch.SnapshotReceiver(0x73)!.NativeEntry);
        Assert.Equal(0x0046a0c0u, dispatch.SnapshotReceiver(0x3a)!.NativeEntry);
        Assert.Equal(0x0045e2b0u, dispatch.SnapshotReceiver(0x39)!.NativeEntry);
        Assert.Equal(0x00426490u, dispatch.SnapshotReceiver(0x86)!.NativeEntry);
        Assert.Equal(0x00466d30u, dispatch.SnapshotReceiver(0x3b)!.NativeEntry);
        Assert.Equal(0x00466b60u, dispatch.SnapshotReceiver(0x3c)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>부모는 장기 기본 18행을 같은 분배기에 설치한다. C3 수신·버전·길이·관찰기 행을 대조한다. 0.934에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsBasic18Entries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        uint[] c3 = [0x0c, 0x42, 0x4d, 0x55, 0x56, 0x57, 0x5a];
        uint[] mutable = [0x0c, 0x55, 0x56, 0x57, 0x16, 0x1c, 0x85];
        // 지정한 패킷 종류의 수신 함수가 원본 주소인지 확인한다.
        foreach (uint type in c3)
        {
            Assert.Equal(0x004437f0u, dispatch.SnapshotReceiver(type)!.NativeEntry);
        }
        Assert.Equal(1, dispatch.Registration(0x0c).Version);
        Assert.Equal(0, dispatch.Registration(0x0c).Mismatch);
        Assert.Equal(ushort.MaxValue, dispatch.Registration(0x0c).Length);
        Assert.Equal(12, dispatch.Registration(0x42).Length);
        Assert.Equal(5, dispatch.Registration(0x5a).Length);
        Assert.Equal(274, dispatch.Registration(0x87).Length);
        Assert.NotNull(dispatch.Registration(0x0c).PacketObserver);
        Assert.NotNull(dispatch.Registration(0x42).Observer);
        Assert.Null(dispatch.Registration(0x42).PacketObserver);
        Assert.NotNull(dispatch.Registration(0x16).PacketObserver);
        // 같은 묶음의 기존 설치가 기본 행에 밀리지 않는다.
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Equal(0x0044dc20u, dispatch.SnapshotReceiver(0x32)!.NativeEntry);
        Assert.Equal(0x0045e4f0u, dispatch.SnapshotReceiver(0x74)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>실제 Native 전송 부모는 26행을 고정 본문으로 설치하고 기존 설정 수신은 보존한다.</summary>
    [Fact]
    public void ParentInstallsFullGameplayOnlyForNativeSurface()
    {
        var scene = new Scene(native: true);
        var dispatch = Build(scene, _ => { });
        Assert.Equal(0x00433c30u, dispatch.SnapshotReceiver(0x2c)!.NativeEntry);
        Assert.Equal(0x004a71c0u, dispatch.SnapshotReceiver(0x33)!.NativeEntry);
        Assert.Equal(0x00433120u, dispatch.SnapshotReceiver(0x62)!.NativeEntry);
        Assert.Equal(0x00434080u, dispatch.SnapshotReceiver(0x7a)!.NativeEntry);
        Assert.Equal(0x0044dc20u, dispatch.SnapshotReceiver(0x32)!.NativeEntry);
        Assert.NotNull(dispatch.Registration(0x62).PacketObserver); Assert.Equal(35, dispatch.Registration(0x2c).Length);
    }
    /// <summary>부모는 네 미션 송신 관찰기를 같은 분배기에 설치한다. 순수 관찰기만 두고 수신 F는 바꾸지 않는다. 0.935에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsMissionSendObservers()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        // 송신 종류에 패킷 관찰자만 설치되었는지 확인한다.
        foreach (uint type in new uint[] { 0x2a, 0x2b, 0x67, 0x81 })
        {
            Assert.NotNull(dispatch.Registration(type).PacketObserver);
            Assert.Null(dispatch.Registration(type).Observer);
        }
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>부모는 버전 응답과 가변 길이 관찰기를 같은 분배기에 설치한다. 0.935에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsVersionReplyAndVariableObservers()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        Assert.NotNull(dispatch.Registration(0x0b).PacketObserver);
        Assert.Equal(1, dispatch.Registration(0x0b).Version);
        Assert.Equal(ushort.MaxValue, dispatch.Registration(0x0b).Length);
        Assert.Equal(0x004b3af0u, dispatch.SnapshotReceiver(0x0b)!.NativeEntry);
        // 가변 길이 종류의 관찰자와 버전 등록을 확인한다.
        foreach (uint type in new uint[] { 0x3f, 0x30, 0x7a, 0x5f, 0x7d })
        {
            Assert.NotNull(dispatch.Registration(type).PacketObserver);
            Assert.Null(dispatch.Registration(type).Observer);
            Assert.Equal(1, dispatch.Registration(type).Version);
            Assert.Equal(ushort.MaxValue, dispatch.Registration(type).Length);
        }
        Assert.Empty(scene.Assertions);
    }
    /// <summary>부모는 Carrier 15행·건설/연구 8행 고정 F를 같은 분배기에 설치한다. 0.964에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsCarrierAndConstructionEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        Assert.Equal(0x0048f7f0u, dispatch.SnapshotReceiver(0x77)!.NativeEntry);
        Assert.Equal(6, dispatch.Registration(0x77).Length);
        Assert.NotNull(dispatch.Registration(0x77).Observer);
        Assert.Null(dispatch.Registration(0x77).PacketObserver);
        Assert.Equal(0x00420bf0u, dispatch.SnapshotReceiver(0x5f)!.NativeEntry);
        Assert.Equal(0xffff, dispatch.Registration(0x5f).Length);
        Assert.NotNull(dispatch.Registration(0x5f).PacketObserver);
        Assert.Equal(0x004205f0u, dispatch.SnapshotReceiver(0x75)!.NativeEntry);
        Assert.Equal(0x00444af0u, dispatch.SnapshotReceiver(0x3e)!.NativeEntry);
        Assert.Equal(25, dispatch.Registration(0x3e).Length);
        Assert.NotNull(dispatch.Registration(0x3e).Observer);
        Assert.Equal(0x004441b0u, dispatch.SnapshotReceiver(0x3f)!.NativeEntry);
        Assert.NotNull(dispatch.Registration(0x3f).PacketObserver);
        Assert.Null(dispatch.Registration(0x37).Observer);
        Assert.Null(dispatch.Registration(0x37).PacketObserver);
        Assert.Equal(0x004427b0u, dispatch.SnapshotReceiver(0x37)!.NativeEntry);
        // 같은 묶음의 기존 설치가 Carrier/Construction 행에 밀리지 않는다.
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Equal(0x0045e4f0u, dispatch.SnapshotReceiver(0x74)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>부모 설치 뒤 BindSession·대여·반납하면 C3/관찰기/metadata가 부모 기준으로 복구된다. 0.964에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallPrecedesBindSessionAndLeaseRestoresBaseline()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        // 호출자의 BindSession보다 먼저 부모가 같은 기본 표를 채운다.
        using (var lease = dispatch.Registrations.BindSession(scene.Game))
        {
            NativeCarrierPacketReceivers.Bind(dispatch, 0x77);
            NativeConstructionPacketReceivers.BindReceiver(dispatch, 0x3e);
        }

        using (var lease = dispatch.Registrations.BindSession(scene.Game))
        {
            dispatch.RegisterCanonicalDirect(0x77, 0x9999, static (_, _, _) => { });
            dispatch.Version(0x77, 9, 9);
            dispatch.RegisterCanonicalDirect(0x3e, 0x9999, static (_, _, _) => { });
            dispatch.Observe(0x3e, null);
            lease.Detach();
            // 임대 반납 뒤 고정 F·관찰기·metadata가 부모 설치 기준으로 복구된다.
            Assert.Equal(0x0048f7f0u, dispatch.SnapshotReceiver(0x77)!.NativeEntry);
            Assert.Equal(1, dispatch.Registration(0x77).Version);
            Assert.Equal(0, dispatch.Registration(0x77).Mismatch);
            Assert.Equal(6, dispatch.Registration(0x77).Length);
            Assert.NotNull(dispatch.Registration(0x77).Observer);
            Assert.Null(dispatch.Registration(0x77).PacketObserver);
            Assert.Equal(0x00444af0u, dispatch.SnapshotReceiver(0x3e)!.NativeEntry);
            Assert.Equal(1, dispatch.Registration(0x3e).Version);
            Assert.Equal(25, dispatch.Registration(0x3e).Length);
            Assert.NotNull(dispatch.Registration(0x3e).Observer);
        }
    }
    /// <summary>부모는 장기 CS 묶음(0x7b·0x7c)을 같은 분배기에 설치한다. 0.966에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsChallengeEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var peer = dispatch.Registration(0x7b);
        Assert.Equal(1, peer.Version);
        Assert.Equal(0, peer.Mismatch);
        Assert.Equal(ushort.MaxValue, peer.Length);
        Assert.Null(peer.Observer);
        Assert.NotNull(peer.PacketObserver);
        Assert.Equal(0x004b4790u, dispatch.SnapshotReceiver(0x7b)!.NativeEntry);
        var login = dispatch.Registration(0x7c);
        Assert.Equal(1, login.Version);
        Assert.Equal(0, login.Mismatch);
        Assert.Equal(28, login.Length);
        Assert.NotNull(login.Observer);
        Assert.Null(login.PacketObserver);
        Assert.Equal(0x004b2cc0u, dispatch.SnapshotReceiver(0x7c)!.NativeEntry);
        // 같은 묶음의 기존 설치가 장기 CS 행에 밀리지 않는다.
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Equal(0x0048f7f0u, dispatch.SnapshotReceiver(0x77)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>CS0이면 0x7b는 버퍼도 읽지 않고 조용히 돌아간다. 0.966에서 추가됐다.</summary>
    [Fact]
    public void ParentChallengeDefaultsIgnoresCsZero()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        byte[] packet = [1, 0x7b, 9, 0, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff];
        dispatch.InvokeDirect(0x7b, 3, null, packet);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>같은 구독자면 0x7b는 참가자 주소 꼬리에 NUL까지 BYTE별 저장한다. 0.966에서 추가됐다.</summary>
    [Fact]
    public void ParentChallengeDefaultsCopiesPeerAddress()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(0).Span.Slice(4, 4), 0x111);
        var dispatch = Build(scene, _ => { });
        byte[] packet = [1, 0x7b, 12, 0, 0, 0, 0, 0, 0, 0, (byte)'A', 0];
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5, 4), 0x111);
        dispatch.InvokeDirect(0x7b, 3, null, packet);
        Assert.Equal((byte)'A', scene.Challenge.Participant(0).Span[0x1a0]);
        Assert.Equal(0, scene.Challenge.Participant(0).Span[0x1a1]);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>상태 2이면 0x7c는 캐시한 DWORD만 쓰고 송신·연결을 건드리지 않는다. 0.966에서 추가됐다.</summary>
    [Fact]
    public void ParentMetaGameLoginClearsCachedPeerOnly()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        byte[] packet = new byte[28];
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), 2);
        dispatch.InvokeDirect(0x7c, 7, null, packet);
        Assert.Equal(0xffffffffu, scene.Local.CachedPeerIndex.Value);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>상태 1에서 master가 없으면 0x7c는 그대로 돌아간다. 0.966에서 추가됐다.</summary>
    [Fact]
    public void ParentMetaGameLoginStatus1MasterMissingReturns()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        var dispatch = Build(scene, _ => { });
        byte[] packet = new byte[28];
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), 0x5555);
        dispatch.InvokeDirect(0x7c, 7, null, packet);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>부모가 묶은 41h는 실제 Chat UI 입구로 전달한다.</summary>
    [Fact]
    public void ParentRelaysChatToReceive()
    {
        var scene = new Scene(); scene.Game.PlayerRecords.Initialize((_, _) => { }); scene.Subscribers.MySubscriber.Value = 100;
        scene.Surface.Storage.OwnerMode.Battle = true; scene.Game.Authority.Server = true; scene.Chat.Current.Value = 1;
        Put(scene.Game.PlayerRecords.Records.Span, 2 * 180 + 44, 200); scene.Game.PlayerRecords.Records.Span[2 * 180 + 0x50] = 1;
        int receives = 0;
        var dispatch = Build(scene, incoming => { receives++; Assert.Equal(100u, BinaryPrimitives.ReadUInt32LittleEndian(incoming.Span.Slice(20, 4))); });
        byte[] packet = new byte[64]; packet[0] = 3; packet[1] = 0x41; Put(packet, 2, 4, 2); Put(packet, 10, 0, 2); Put(packet, 12, 5, 2); packet[14] = 2; "005x\n"u8.CopyTo(packet.AsSpan(15)); Put(packet, 20, 200); Put(packet, 24, 100);
        dispatch.InvokeDirect(0x41, 9, null, packet);
        Assert.Equal(1, receives);
    }
    /// <summary>빈 장치는 묶지 않고 실제 소유자 불일치는 거부한다.</summary>
    [Fact]
    public void ParentRejectsNullDevicesAndMismatchedOwners()
    {
        var scene = new Scene();
        Assert.Throws<ArgumentNullException>(() => ClientPacketDispatch.Build(null!, scene.Game, scene.Connections, scene.Surface, scene.Chat, _ => { }, (_, _, _) => { }, ActivityHooks(), scene.Challenge));
        Assert.Throws<ArgumentNullException>(() => ClientPacketDispatch.Build(DispatchHooks(), scene.Game, scene.Connections, scene.Surface, scene.Chat, _ => { }, (_, _, _) => { }, ActivityHooks(), null!));
        var other = new Scene();
        Assert.Throws<ArgumentException>(() => ClientPacketDispatch.Build(DispatchHooks(), scene.Game, other.Connections, scene.Surface, scene.Chat, _ => { }, (_, _, _) => { }, ActivityHooks(), scene.Challenge));
    }
    /// <summary>부모는 연결 종료 2번 고정 F를 같은 분배기에 설치한다. observer/version/length 표는 바꾸지 않는다. 0.969에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsConnectionEndedEntry()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        Assert.Equal(0x004b6660u, dispatch.SnapshotReceiver(2)!.NativeEntry);
        Assert.Null(dispatch.Registration(2).Observer);
        Assert.Null(dispatch.Registration(2).PacketObserver);
        // 같은 묶음의 기존 설치가 2번 행에 밀리지 않는다.
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Equal(0x0048f7f0u, dispatch.SnapshotReceiver(0x77)!.NativeEntry);
        Assert.Equal(0x004b4790u, dispatch.SnapshotReceiver(0x7b)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>서버가 아니면 2번은 실제 세션 없이 성공으로 꾸미지 않는다. 0.969에서 추가됐다.</summary>
    [Fact]
    public void ParentConnectionEndedNonServerRequiresSession()
    {
        var scene = new Scene();
        scene.Game.Authority.Server = false;
        var dispatch = Build(scene, _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(2, 9, null, new byte[4]));
        Assert.Contains("Runtime", error.Message);
    }
    /// <summary>서버이면 2번 소유자 방송도 실제 세션 없이 성공으로 꾸미지 않는다. 0.969에서 추가됐다.</summary>
    [Fact]
    public void ParentConnectionEndedServerRequiresSession()
    {
        var scene = new Scene();
        scene.Game.Authority.Server = true;
        scene.Game.PlayerRecords.Initialize((_, _) => { });
        scene.Connections.Activity.Frames[5] = 7;
        var dispatch = Build(scene, _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(2, 5, null, new byte[4]));
        Assert.Contains("Runtime", error.Message);
    }
    /// <summary>부모는 전투 시작 1a/1b 고정 F를 같은 분배기에 설치한다. observer·버전·길이 표를 공유한다. 0.970에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsBattleStartEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var zone = dispatch.Registration(0x1a);
        Assert.Equal(1, zone.Version);
        Assert.Equal(0, zone.Mismatch);
        Assert.Equal(ushort.MaxValue, zone.Length);
        Assert.NotNull(zone.PacketObserver);
        Assert.Null(zone.Observer);
        Assert.Equal(0x004b4df0u, dispatch.SnapshotReceiver(0x1a)!.NativeEntry);
        var peer = dispatch.Registration(0x1b);
        Assert.Equal(1, peer.Version);
        Assert.Equal(0, peer.Mismatch);
        Assert.Equal(38, peer.Length);
        Assert.NotNull(peer.Observer);
        Assert.Null(peer.PacketObserver);
        Assert.Equal(0x004b8b20u, dispatch.SnapshotReceiver(0x1b)!.NativeEntry);
        // 같은 묶음의 기존 설치가 1a/1b 행에 밀리지 않는다.
        Assert.Equal(0x004b6660u, dispatch.SnapshotReceiver(2)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>1a는 next·7/포트·복제를 쓰고 10/11을 닫은 뒤 실제 UI State 부모 없이 성공으로 꾸미지 않는다. 요청이 없으면 기록을 열지 않는다. 0.970에서 추가됐다.</summary>
    [Fact]
    public void ParentBattleStartZoneWritesNextWithoutRecord()
    {
        var scene = new Scene();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Local.State.Phase.Span.Slice(0, 4), 29);
        using var transport = MakeOwnedConnection(scene, out PacketConnection connection);
        scene.Game.Authority.Server = false;
        var dispatch = Build(scene, _ => { });
        // 원문 순서대로 next7 인계 앞에서 실제 UI State 부모 요구로 멈춘다.
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x1a, 9, connection, ZonePacket(1, 0x10)));
        Assert.Contains("UI State", error.Message);
        Assert.Equal(1u, scene.Local.ZonePending.Value);
        Assert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Next.Span.Slice(0, 4)));
        Assert.Equal(6799u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Next.Span.Slice(0x7c, 4)));
        Assert.NotEqual(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Next.Span.Slice(0x80, 4)));
        Assert.Empty(scene.Assertions);
    }
    /// <summary>1a는 요청이 있으면 packet+10과 구독자로 기록을 연다. Root 기록 갈래를 대조한다. 0.970에서 추가됐다.</summary>
    [Fact]
    public void ParentBattleStartZoneOpensRecordWhenRequested()
    {
        var scene = new Scene();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Local.State.Phase.Span.Slice(0, 4), 33);
        scene.Subscribers.MySubscriber.Value = 0x1234;
        using var transport = MakeOwnedConnection(scene, out PacketConnection connection);
        scene.Game.Authority.Server = false;
        var names = new List<string>();
        var dispatch = Build(scene, _ => { }, () => 1u, names.Add);
        // 기록을 연 뒤 next7 인계 앞에서 실제 UI State 부모 요구로 멈춘다.
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x1a, 9, connection, ZonePacket(1, 0x00ABCDEF)));
        Assert.Contains("UI State", error.Message);
        Assert.Equal(["00ABCDEF.1234.c.dat"], names);
    }
    /// <summary>1b는 실제 Source까지 닿은 뒤 실제 UI State 부모 없이 성공으로 꾸미지 않는다. 0.970에서 추가됐다.</summary>
    [Fact]
    public void ParentBattleStartPeerRequiresMenu()
    {
        var scene = new Scene();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Local.State.Phase.Span.Slice(0, 4), 29);
        using var transport = MakeOwnedConnection(scene, out PacketConnection connection);
        scene.Game.Authority.Server = false;
        var dispatch = Build(scene, _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x1b, 9, connection, PeerPacket(0x20, "x\0")));
        Assert.Contains("UI State", error.Message);
    }
    /// <summary>원문 0x66 12BYTE 입력 패킷을 조립한다.</summary>
    private static byte[] DiscoveryPacket(uint command, uint value)
    {
        // 명령과 값을 같은 위치에 둔다.
        byte[] packet = new byte[12];
        packet[1] = 0x66;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), command);
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), value);
        return packet;
    }
    /// <summary>부모는 로컬 서버 발견 0x66·메타 geometry 0x26 고정 F를 같은 분배기에 설치한다. 0.971에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsDiscoveryAndGeometryEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var discovery = dispatch.Registration(0x66);
        Assert.Equal(1, discovery.Version);
        Assert.Equal(0, discovery.Mismatch);
        Assert.Equal(12, discovery.Length);
        Assert.NotNull(discovery.Observer);
        Assert.Null(discovery.PacketObserver);
        Assert.Equal(0x004b8a10u, dispatch.SnapshotReceiver(0x66)!.NativeEntry);
        var geometry = dispatch.Registration(0x26);
        Assert.Equal(1, geometry.Version);
        Assert.Equal(0, geometry.Mismatch);
        Assert.Equal(ushort.MaxValue, geometry.Length);
        Assert.NotNull(geometry.PacketObserver);
        Assert.Null(geometry.Observer);
        Assert.Equal(0x004b45a0u, dispatch.SnapshotReceiver(0x26)!.NativeEntry);
        // 같은 묶음의 기존 설치가 0x66·0x26 행에 밀리지 않는다.
        Assert.Equal(0x004b4df0u, dispatch.SnapshotReceiver(0x1a)!.NativeEntry);
        Assert.Equal(0x004b6660u, dispatch.SnapshotReceiver(2)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x66 명령 0은 값이 토큰보다 signed로 작을 때만 실제 기한을 12초 연장한다. 메뉴를 요구하지 않는다. 0.971에서 추가됐다.</summary>
    [Fact]
    public void ParentDiscoveryExtendsSearchOnlyWhenTokenGreater()
    {
        var scene = new Scene();
        scene.Local.LocalServerToken.Value = 200;
        var dispatch = Build(scene, _ => { });
        dispatch.InvokeDirect(0x66, 9, null, DiscoveryPacket(0, 100));
        Assert.Equal(112.0, scene.Local.LocalServerSearchEnd.Value);
        var later = new Scene();
        later.Local.LocalServerToken.Value = 50;
        var next = Build(later, _ => { });
        next.InvokeDirect(0x66, 9, null, DiscoveryPacket(0, 100));
        Assert.Equal(0.0, later.Local.LocalServerSearchEnd.Value);
    }
    /// <summary>0x66 명령 1은 현재 36·주소·포트를 쓴 뒤 실제 UI State 부모 없이 성공으로 꾸미지 않는다. 0.971에서 추가됐다.</summary>
    [Fact]
    public void ParentDiscoveryCommandRequiresMenu()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var registry = scene.Connections.Registry; using var source = new MetaConnectionTransport(new LocalTcpTransport(), new LocalUdpTransport(), registry);
        source.Udp.BindNativeRegistry(registry); scene.Connections.PacketSources.Publish(source); Assert.True(source.Udp.Open(0));
        try
        {
            var connection = Assert.IsType<PacketConnection>(source.Udp.Connection(12)); byte[] address = [2, 0, 0x12, 0x34, 192, 168, 0, 5];
            address.CopyTo(connection.Address, 0);
            var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x66, 12, connection, DiscoveryPacket(1, 0x4444)));
            Assert.Contains("UI State", error.Message);
            Assert.Equal(36u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Current.Span.Slice(0, 4)));
            Assert.Equal("192.168.0.5:4660", System.Text.Encoding.Latin1.GetString(scene.Local.State.Current.Span.Slice(8, 16)));
            Assert.Equal(0, scene.Local.State.Current.Span[24]);
            Assert.Equal(0x4444u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Current.Span.Slice(0x30, 4)));
        }
        finally { source.Udp.Close(); }
    }
    /// <summary>주소 서식은 와일드카드와 지원하지 않는 SPX를 원문 전송 경계처럼 구별한다.</summary>
    [Fact]
    public void DiscoveryAddressFormatterHandlesWildcardAndRejectsSpx()
    {
        byte[] address = new byte[20]; address[0] = 2; address[2] = 0x1a; address[3] = 0x90;
        Assert.Equal("*:6800", CampaignTransportServices.FormatPeerAddress(address));
        address[0] = 6; Assert.Throws<NotSupportedException>(() => CampaignTransportServices.FormatPeerAddress(address));
        Assert.Throws<ArgumentOutOfRangeException>(() => CampaignTransportServices.FormatPeerAddress(new byte[19]));
    }
    /// <summary>0x26은 화면 한계 앞에서 실제 화면 장치 없이 성공으로 꾸미지 않는다. 0.971에서 추가됐다.</summary>
    [Fact]
    public void ParentGeometryRequiresScreen()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        byte[] packet = new byte[16];
        packet[1] = 0x26;
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x26, 9, null, packet));
        Assert.Contains("화면 한계", error.Message);
    }
    /// <summary>원문 0x1d 13BYTE 입력 패킷을 조립한다.</summary>
    private static byte[] ReplyPacket(uint major, uint minor, uint subscriber, byte code)
    {
        // 종류·버전·구독자·응답코드를 같은 위치에 둔다.
        byte[] packet = new byte[13];
        packet[1] = 0x1d;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), unchecked((ushort)major));
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6, 2), unchecked((ushort)minor));
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(8, 4), subscriber);
        packet[12] = code;
        return packet;
    }
    /// <summary>부모는 챌린지 로그인 응답 0x1d 고정 F를 같은 분배기에 설치한다. 0.973에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsChallengeReplyEntry()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var reply = dispatch.Registration(0x1d);
        Assert.Equal(1, reply.Version);
        Assert.Equal(0, reply.Mismatch);
        Assert.Equal(13, reply.Length);
        Assert.NotNull(reply.Observer);
        Assert.Null(reply.PacketObserver);
        Assert.Equal(0x004b8ac0u, dispatch.SnapshotReceiver(0x1d)!.NativeEntry);
        // 같은 묶음의 기존 설치가 0x1d 행에 밀리지 않는다.
        Assert.Equal(0x004b8a10u, dispatch.SnapshotReceiver(0x66)!.NativeEntry);
        Assert.Equal(0x004b45a0u, dispatch.SnapshotReceiver(0x26)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x1d 일치 버전은 구독자·28을 쓰고 동기 Run 앞에서 실제 UI State 부모 요구로 멈춘다. 0.973에서 추가됐다.</summary>
    [Fact]
    public void ParentChallengeReplyWritesStateOnMatchingVersion()
    {
        var scene = new Scene();
        var logs = new List<(uint Code, string Text)>();
        var tells = new List<string>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: tells.Add);
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x1d, 9, null, ReplyPacket(10, 78, 0x4444, 3)));
        Assert.Contains("UI State", error.Message);
        Assert.Equal(0x4444u, scene.Subscribers.MySubscriber.Value);
        Assert.Equal(28u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Current.Span.Slice(0, 4)));
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Current.Span.Slice(0x38, 4)));
        Assert.Contains(logs, e => e.Code == 0x1d && e.Text.Contains("ZChalLoginReply"));
        Assert.Empty(tells);
    }
    /// <summary>0x1d 주 버전 불일치는 12·0을 쓰고 Tell 뒤 동기 Run 앞에서 멈춘다. 0.973에서 추가됐다.</summary>
    [Fact]
    public void ParentChallengeReplyTellsOnMajorMismatch()
    {
        var scene = new Scene();
        var logs = new List<(uint Code, string Text)>();
        var tells = new List<string>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: tells.Add);
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x1d, 9, null, ReplyPacket(11, 0, 0x5555, 7)));
        Assert.Contains("UI State", error.Message);
        Assert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Current.Span.Slice(0, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Current.Span.Slice(0x38, 4)));
        Assert.Contains(logs, e => e.Code == 0x1d && e.Text.Contains("VERSION DIFFERENCE"));
        Assert.Equal(["MetaVerDiff(11.0)"], tells);
    }
    /// <summary>0x1d은 진단 로그·설정·Tell 없이 성공으로 꾸미지 않는다. 0.973에서 추가됐다.</summary>
    [Fact]
    public void ParentChallengeReplyRequiresOwners()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x1d, 9, null, ReplyPacket(10, 78, 0x4444, 3)));
        Assert.Contains("진단 로그", error.Message);
        var logged = new List<(uint Code, string Text)>();
        var configured = Build(scene, _ => { }, diagnosticLog: (code, text) => logged.Add((code, text)));
        var configError = Assert.Throws<InvalidOperationException>(() => configured.InvokeDirect(0x1d, 9, null, ReplyPacket(11, 0, 0x5555, 7)));
        Assert.Contains("설정", configError.Message);
        var untold = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logged.Add((code, text)));
        var tellError = Assert.Throws<InvalidOperationException>(() => untold.InvokeDirect(0x1d, 9, null, ReplyPacket(11, 0, 0x5555, 7)));
        Assert.Contains("Tell", tellError.Message);
    }
    /// <summary>원문 0x0f 입력 패킷을 조립한다. 버전 필드까지만 둔다.</summary>
    private static byte[] RootReplyPacket(uint major, uint minor)
    {
        // 종류·버전을 같은 위치에 두고 나머지는 0으로 둔다.
        byte[] packet = new byte[24];
        packet[1] = 0x0f;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(4, 2), unchecked((ushort)major));
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6, 2), unchecked((ushort)minor));
        return packet;
    }
    /// <summary>부모는 Root 로그인 응답 0x0f 고정 F를 같은 분배기에 설치한다. 0.974에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsRootReplyEntry()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var reply = dispatch.Registration(0x0f);
        Assert.Equal(1, reply.Version);
        Assert.Equal(0, reply.Mismatch);
        Assert.Equal(ushort.MaxValue, reply.Length);
        Assert.NotNull(reply.PacketObserver);
        Assert.Null(reply.Observer);
        Assert.Equal(0x004b4250u, dispatch.SnapshotReceiver(0x0f)!.NativeEntry);
        // 같은 묶음의 기존 설치가 0x0f 행에 밀리지 않는다.
        Assert.Equal(0x004b8ac0u, dispatch.SnapshotReceiver(0x1d)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x0f 주 버전 불일치는 Tell 뒤 next12·+50 0만 쓰고 목록·존을 건드리지 않는다. 0.974에서 추가됐다.</summary>
    [Fact]
    public void ParentRootReplyRejectsMajorMismatch()
    {
        var scene = new Scene();
        var logs = new List<(uint Code, string Text)>();
        var tells = new List<string>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: tells.Add);
        dispatch.InvokeDirect(0x0f, 9, null, RootReplyPacket(9, 0));
        Assert.Equal(12u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Next.Span.Slice(0, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Local.State.Next.Span.Slice(0x50, 4)));
        Assert.Contains(logs, e => e.Code == 0x1d && e.Text.Contains("VERSION DIFFERENCE"));
        Assert.Equal(["MetaVerDiff(9.0)"], tells);
    }
    /// <summary>0x0f 일치 버전은 구역을 정리한 뒤 실제 서버 값 없이 성공으로 꾸미지 않는다. 0.974에서 추가됐다.</summary>
    [Fact]
    public void ParentRootReplyClearsZonesBeforeServerValue()
    {
        var scene = new Scene();
        scene.Local.MetaZoneRecords.Span.Slice(0, 8).Fill(0xFF);
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x0f, 9, null, RootReplyPacket(10, 78)));
        Assert.Contains("NSInfo", error.Message);
        Assert.Equal(0u, scene.Local.MetaFirstReset.Value);
        Assert.Equal(new byte[8], scene.Local.MetaZoneRecords.Span.Slice(0, 8).ToArray());
    }
    /// <summary>0x0f 주 버전 불일치는 Tell 없이 성공으로 꾸미지 않는다. 0.974에서 추가됐다.</summary>
    [Fact]
    public void ParentRootReplyRequiresTellOnMajorMismatch()
    {
        var scene = new Scene();
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x0f, 9, null, RootReplyPacket(11, 0)));
        Assert.Contains("Tell", error.Message);
    }
    /// <summary>0x0f 일치 버전은 서버 값을 갱신하고 목록을 저장한다. NSInfo 갈래는 실제 장기 장치를 쓴다. 0.981에서 추가됐다.</summary>
    [Fact]
    public void ParentRootReplyWritesServerValueAndSaves()
    {
        var scene = new Scene();
        var servers = new ClientNsInfoGlobals();
        servers.Servers.Add("e;d;1");
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Local.State.Phase.Span.Slice(0x44, 4), 0);
        scene.Local.MetaZoneRecords.Span.Slice(0, 8).Fill(0xFF);
        var saves = 0;
        var dispatch = Build(scene, _ => { }, nsInfo: servers, saveServers: () => saves++);
        dispatch.InvokeDirect(0x0f, 9, null, RootReplyPacket(10, 78));
        Assert.Equal("e;d;0", servers.Servers[0]);
        Assert.Equal(1, saves);
        Assert.Equal(0u, scene.Local.MetaFirstReset.Value);
        Assert.Equal(new byte[8], scene.Local.MetaZoneRecords.Span.Slice(0, 8).ToArray());
        Assert.Equal(1u, scene.Local.MetaRefresh.Value);
    }
    /// <summary>0x0f 빈 목록에도 행을 추가하고 저장한다. 0.981에서 추가됐다.</summary>
    [Fact]
    public void ParentRootReplyUpsertsServerRowAndSaves()
    {
        var scene = new Scene();
        var servers = new ClientNsInfoGlobals();
        var saves = 0;
        var dispatch = Build(scene, _ => { }, nsInfo: servers, saveServers: () => saves++);
        byte[] packet = RootReplyPacket(10, 78);
        byte[] wide = new byte[40];
        packet.CopyTo(wide, 0);
        wide[12] = 40;
        wide[20] = 0;
        wide[21] = 1;
        wide[22] = 0;
        wide[23] = 6;
        wide[24] = (byte)'s';
        wide[25] = (byte)'v';
        wide[26] = (byte)'1';
        dispatch.InvokeDirect(0x0f, 9, null, wide);
        Assert.Single(servers.Servers);
        Assert.Equal(1, saves);
    }
    /// <summary>0x0f 저장 장치 없이 성공으로 꾸미지 않는다. 0.981에서 추가됐다.</summary>
    [Fact]
    public void ParentRootReplyRequiresSaveServers()
    {
        var scene = new Scene();
        var servers = new ClientNsInfoGlobals();
        var dispatch = Build(scene, _ => { }, nsInfo: servers);
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x0f, 9, null, RootReplyPacket(10, 78)));
        Assert.Contains("저장", error.Message);
    }
    /// <summary>원문 0x71 설명 패킷을 조립한다. 길이에 종단 NUL을 포함한다.</summary>
    private static byte[] DescriptionPacket(uint battle, string text)
    {
        // 종류·전투·길이·이름을 같은 위치에 둔다.
        byte[] nameBytes = System.Text.Encoding.Latin1.GetBytes(text + "\0");
        byte[] packet = new byte[10 + nameBytes.Length];
        packet[1] = 0x71;
        packet[4] = (byte)battle;
        packet[9] = (byte)nameBytes.Length;
        nameBytes.CopyTo(packet, 10);
        return packet;
    }
    /// <summary>원문 0x21 입력 패킷을 조립한다.</summary>
    private static byte[] RemovePacket(params byte[] ids)
    {
        // 종류·개수·참가자 번호를 같은 위치에 둔다.
        byte[] packet = new byte[5 + ids.Length];
        packet[1] = 0x21;
        packet[4] = (byte)ids.Length;
        ids.CopyTo(packet, 5);
        return packet;
    }
    /// <summary>부모는 전투 설명 0x71·참가자 제거 0x21 고정 F를 같은 분배기에 설치한다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsDescriptionAndRemoveEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var description = dispatch.Registration(0x71);
        Assert.Equal(1, description.Version);
        Assert.Equal(0, description.Mismatch);
        Assert.Equal(ushort.MaxValue, description.Length);
        Assert.NotNull(description.PacketObserver);
        Assert.Null(description.Observer);
        Assert.Equal(0x004b49c0u, dispatch.SnapshotReceiver(0x71)!.NativeEntry);
        var remove = dispatch.Registration(0x21);
        Assert.Equal(1, remove.Version);
        Assert.Equal(0, remove.Mismatch);
        Assert.Equal(ushort.MaxValue, remove.Length);
        Assert.NotNull(remove.PacketObserver);
        Assert.Null(remove.Observer);
        Assert.Equal(0x004b46d0u, dispatch.SnapshotReceiver(0x21)!.NativeEntry);
        // 같은 묶음의 기존 설치가 0x71·0x21 행에 밀리지 않는다.
        Assert.Equal(0x004b4250u, dispatch.SnapshotReceiver(0x0f)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x71은 CS0이면 버퍼·연결을 요구하지 않고 자식을 부르지 않는다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentDescriptionSkipsWhenCurrentZero()
    {
        var scene = new Scene();
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        Assert.Equal(0u, scene.Challenge.Current);
        dispatch.InvokeDirect(0x71, 7, null, DescriptionPacket(3, "ab"));
        Assert.Empty(logs);
    }
    /// <summary>0x71 무효 전투는 로그만 쓰고 표시를 건드리지 않는다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentDescriptionLogsInvalidBattleOnly()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        dispatch.InvokeDirect(0x71, 7, null, DescriptionPacket(3, "ab"));
        Assert.Contains(logs, e => e.Code == 9 && e.Text.Contains("battle 3 is not valid"));
    }
    /// <summary>0x71 초과 길이는 로그 뒤 전투 번호 갱신 앞에서 멈춘다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentDescriptionOverlongStopsAtUpdateBattle()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        scene.Challenge.Battle(2).Span[0] = 1;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x71, 7, null, DescriptionPacket(2, new('x', 42))));
        Assert.Contains("전투 번호 갱신", error.Message);
        Assert.Contains(logs, e => e.Code == 9 && e.Text.Contains("desc too long"));
    }
    /// <summary>0x71 유효 설명은 복사·정제 뒤 표시 갱신 앞에서 멈춘다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentDescriptionCopiesBeforeRefreshObject()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        scene.Challenge.Battle(2).Span[0] = 1;
        scene.Challenge.Battle(2).Span[0x20] = 7;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x71, 7, null, DescriptionPacket(2, "A\tB")));
        Assert.Contains("표시 갱신", error.Message);
        Assert.Empty(logs);
        System.Span<byte> span = scene.Challenge.Battle(2).Span;
        Assert.Equal((byte)'A', span[0xf9]);
        Assert.Equal((byte)' ', span[0xfa]);
        Assert.Equal((byte)'B', span[0xfb]);
    }
    /// <summary>0x71은 실제 설치된 표시와 지정 전투를 복사·정제 뒤 원문 순서로 호출한다.</summary>
    [Fact]
    public void ParentDescriptionUsesInstalledCurrentDisplayDevices()
    {
        var scene = new Scene(); scene.Challenge.Prepare(); Memory<byte> battle = scene.Challenge.Battle(2);
        battle.Span[0] = 1; battle.Span[0x20] = 7; var events = new List<string>();
        var dispatch = Build(scene, _ => { }, refreshMetaObject: sid =>
        {
            Assert.Equal((byte)' ', battle.Span[0xfa]); events.Add("object:" + sid);
        }, updateMetaBattle: id => events.Add("battle:" + id));
        dispatch.InvokeDirect(0x71, 7, null, DescriptionPacket(2, "A\tB"));
        Assert.Equal(new[] { "object:7", "battle:2" }, events);
    }
    /// <summary>0x21의 빈 제거 목록도 현재 설치된 NSInfo를 마지막에 갱신한다.</summary>
    [Fact]
    public void ParentRemoveEmptyRefreshesInstalledInfo()
    {
        var scene = new Scene(); Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        int refreshes = 0; var dispatch = Build(scene, _ => { }, refreshMetaInfo: () => refreshes++);
        dispatch.InvokeDirect(0x21, 7, null, RemovePacket()); Assert.Equal(1, refreshes);
        scene.Surface.Storage.OwnerMode.Challenge = false; dispatch.InvokeDirect(0x21, 7, null, RemovePacket()); Assert.Equal(1, refreshes);
    }
    /// <summary>0x21은 메타맵 모드가 거짓이면 버퍼·CS를 요구하지 않고 조용히 돌아간다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentRemoveSkipsWhenOwnerModeOff()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = false;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        dispatch.InvokeDirect(0x21, 9, null, RemovePacket(5));
        Assert.Empty(logs);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x21 범위 밖 번호는 진단·로그 뒤 NSInfo 갱신 앞에서 멈춘다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentRemoveRejectsIllegalIdBeforeRefreshInfo()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x21, 9, null, RemovePacket(99)));
        Assert.Contains("NSInfo 갱신", error.Message);
        Assert.Contains(logs, e => e.Code == 9 && e.Text.Contains("Cannot delete illegal player number 99"));
        Assert.Contains(0x499u, scene.Assertions);
    }
    /// <summary>0x21 유효 제거는 좌석을 지우고 버전 경계를 세운 뒤 전투 표시 앞에서 멈춘다. 0.975에서 추가됐다.</summary>
    [Fact]
    public void ParentRemoveClearsSeatBeforeBattleDisplay()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        System.Memory<byte> record = scene.Challenge.Participant(5);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(4, 4), 0x4444);
        record.Span[0x64] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(0xa4, 4), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(0xa8, 4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(0xb8, 4), 0x300);
        System.Memory<byte> battle = scene.Challenge.Battle(2);
        battle.Span[0] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(battle.Span.Slice(0x38 + 3 * 4, 4), 5);
        BinaryPrimitives.WriteUInt32LittleEndian(battle.Span.Slice(4, 4), 0x202);
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x21, 9, null, RemovePacket(5)));
        Assert.Contains("전투 표시", error.Message);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Challenge.Battle(2).Span.Slice(0x38 + 3 * 4, 4)));
    }
    /// <summary>원문 0x88 이름 패킷을 조립한다. 이름 끝에 NUL을 둔다.</summary>
    private static byte[] NamePacket(uint subscriber, string name)
    {
        // 종류·구독자·이름을 같은 위치에 둔다.
        byte[] nameBytes = System.Text.Encoding.Latin1.GetBytes(name + "\0");
        byte[] packet = new byte[8 + nameBytes.Length];
        packet[1] = 0x88;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(4, 4), subscriber);
        nameBytes.CopyTo(packet, 8);
        return packet;
    }
    /// <summary>원문 0x67 전투 옵션 패킷을 조립한다. 바깥 복사가 읽는 전체 길이를 둔다.</summary>
    private static byte[] OptionsPacket(uint battle, ushort length)
    {
        // 종류·전투·길이를 같은 위치에 두고 복사 원본을 길이만큼 둔다.
        byte[] packet = new byte[7 + length];
        packet[1] = 0x67;
        packet[4] = (byte)battle;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(5, 2), length);
        return packet;
    }
    /// <summary>부모는 참가자 이름 0x88·전투 옵션 0x67 고정 F를 같은 분배기에 설치한다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsNameAndOptionsEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var name = dispatch.Registration(0x88);
        Assert.Equal(1, name.Version);
        Assert.Equal(0, name.Mismatch);
        Assert.Equal(98, name.Length);
        Assert.NotNull(name.Observer);
        Assert.Null(name.PacketObserver);
        Assert.Equal(0x004b4680u, dispatch.SnapshotReceiver(0x88)!.NativeEntry);
        var options = dispatch.Registration(0x67);
        Assert.Equal(1, options.Version);
        Assert.Equal(0, options.Mismatch);
        Assert.Equal(ushort.MaxValue, options.Length);
        Assert.NotNull(options.PacketObserver);
        Assert.Null(options.Observer);
        Assert.Equal(0x004b4900u, dispatch.SnapshotReceiver(0x67)!.NativeEntry);
        // 같은 묶음의 기존 설치가 0x88·0x67 행에 밀리지 않는다.
        Assert.Equal(0x004b46d0u, dispatch.SnapshotReceiver(0x21)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x88 미발견 구독자는 호스트 오류로 표시하고 조용히 넘기지 않는다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentNameRejectsUnknownSubscriber()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x88, 9, null, NamePacket(0x9999, "Ab")));
        Assert.Contains("참가자 없음", error.Message);
        Assert.Empty(logs);
    }
    /// <summary>0x88 비활성 참가자는 입력 이름·장치를 읽지 않고 조용히 돌아간다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentNameSkipsInactiveParticipant()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        System.Memory<byte> record = scene.Challenge.Participant(2);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(4, 4), 0x1234);
        record.Span[0x64] = 0;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        dispatch.InvokeDirect(0x88, 9, null, NamePacket(0x1234, "Ab"));
        Assert.Empty(logs);
        Assert.Equal(0, record.Span[8]);
    }
    /// <summary>0x88 유효 이름은 복사 뒤 번역 앞에서 멈춘다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentNameCopiesBeforeTranslate()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        System.Memory<byte> record = scene.Challenge.Participant(2);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(4, 4), 0x1234);
        record.Span[0x64] = 1;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x88, 9, null, NamePacket(0x1234, "Ab")));
        Assert.Contains("번역", error.Message);
        Assert.Equal((byte)'A', record.Span[8]);
        Assert.Equal((byte)'b', record.Span[9]);
        Assert.Equal(0, record.Span[10]);
    }
    /// <summary>0x88은 같은 현재 TYPE의 기술 합계와 번역으로 이름표를 만든 뒤 참가자와 NSInfo를 순서대로 갱신한다.</summary>
    [Fact]
    public void ParentNameUsesCurrentTranslationAndTypeWeight()
    {
        var scene = new Scene(); Assert.True(scene.Challenge.Prepare());
        scene.Surface.Storage.Types.AddRange([new OriginalTypeRecord { TechBitIndex = 2, Level = 7 }]);
        Memory<byte> record = scene.Challenge.Participant(2);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span, 2);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span[4..], 0x1234);
        record.Span[0x64] = 1; record.Span[0x58] = 4; record.Span[0x59] = 3; record.Span[0x5a] = 4;
        System.Text.Encoding.Latin1.GetBytes("Pilot").CopyTo(record.Span[0x26..]);
        var calls = new List<string>();
        var dispatch = Build(scene, _ => { }, updateMetaParticipant: (id, mask) => calls.Add($"참가자:{id}:{mask}"),
            refreshMetaInfo: () => calls.Add("정보"), translateMetaSail: text => { calls.Add("번역"); return text; });
        dispatch.InvokeDirect(0x88, 9, null, NamePacket(0x1234, "Ab"));
        int end = record.Span[0xd8..].IndexOf((byte)0);
        Assert.Equal("~j~aAb:~wPilot\n~yLevel ~w11 ~yRank ~w5\n", System.Text.Encoding.Latin1.GetString(record.Span.Slice(0xd8, end)));
        Assert.Equal(new[] { "번역", "참가자:2:255", "정보" }, calls);
        // TYPE 변경 뒤 고정 수신기가 같은 현재 표를 다시 읽는다.
        scene.Surface.Storage.Types[0].Level = 1; calls.Clear();
        dispatch.InvokeDirect(0x88, 9, null, NamePacket(0x1234, "Ab"));
        end = record.Span[0xd8..].IndexOf((byte)0);
        Assert.Contains("Level ~w5", System.Text.Encoding.Latin1.GetString(record.Span.Slice(0xd8, end)));
        Assert.Equal(new[] { "번역", "참가자:2:255", "정보" }, calls);
    }

    /// <summary>0x67 무효 전투는 로그만 남기고 저장 관문 앞에서 멈춘다. 바깥 복사는 먼저 수행된다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentOptionsLogsInvalidBattleOnly()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        scene.Challenge.Battle(3).Span[0] = 0;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: _ => { });
        byte[] packet = OptionsPacket(3, 8);
        packet[7] = 0xAA;
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x67, 9, null, packet));
        Assert.Contains("비용 TYPE", error.Message);
        Assert.Contains(logs, e => e.Code == 9 && e.Text.Contains("is not valid"));
        Assert.Equal((byte)0xAA, scene.Game.BattleOptions[0]);
    }
    /// <summary>0x67 초과 길이는 바깥 복사 범위 앞에서 멈춘다. 안쪽 길이 안내는 도달하지 않는다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentOptionsRejectsOverlongBeforeCopy()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        scene.Challenge.Battle(2).Span[0] = 1;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: _ => { });
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x67, 9, null, OptionsPacket(2, 161)));
        Assert.Contains("물리 범위", error.Message);
        Assert.Contains(0xd51u, scene.Assertions);
        Assert.Empty(logs);
    }
    /// <summary>0x67은 CS0이어도 공급 반경을 세우고 저장 관문 앞에서 멈춘다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentOptionsRangesWithoutChallenge()
    {
        var scene = new Scene();
        Assert.Equal(0u, scene.Challenge.Current);
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: _ => { });
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x67, 9, null, OptionsPacket(2, 8)));
        Assert.Contains("비용 TYPE", error.Message);
        Assert.Equal(14f, scene.Game.ManaRadius);
        Assert.Empty(logs);
    }
    /// <summary>0x67 자기 master는 조용히 넘기고 저장 관문 앞에서 멈춘다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentOptionsSkipsOwnMaster()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        scene.Game.Player.BattleOwner = 5;
        System.Memory<byte> own = scene.Challenge.Participant(5);
        BinaryPrimitives.WriteUInt32LittleEndian(own.Span.Slice(0xa4, 4), 2);
        own.Span[0x64] = 0x05;
        scene.Challenge.Battle(2).Span[0] = 1;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: _ => { });
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x67, 9, null, OptionsPacket(2, 8)));
        Assert.Contains("비용 TYPE", error.Message);
        Assert.Empty(logs);
    }
    /// <summary>0x67 일반 경로는 음향 앞에서 멈춘다. 0.977에서 추가됐다.</summary>
    [Fact]
    public void ParentOptionsStopsAtGuySound()
    {
        var scene = new Scene();
        scene.Challenge.Prepare();
        scene.Challenge.Battle(2).Span[0] = 1;
        scene.Game.Player.BattleOwner = 7;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (code, text) => logs.Add((code, text)), tell: _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x67, 9, null, OptionsPacket(2, 8)));
        Assert.Contains("음향", error.Message);
        Assert.Empty(logs);
    }
    /// <summary>0x67은 같은 전투 기록을 쓰기 전에 현재 확인 음향을 내고 복사 뒤 NSInfo를 갱신한다.</summary>
    [Fact]
    public void ParentOptionsUsesCurrentSoundBeforeCopyAndRefresh()
    {
        var scene = new Scene(); Assert.True(scene.Challenge.Prepare()); scene.Game.Player.BattleOwner = 7;
        Memory<byte> battle = scene.Challenge.Battle(2); battle.Span[0] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(7).Span[0xa4..], 2);
        var calls = new List<string>();
        var dispatch = Build(scene, _ => { }, config: _ => 0, diagnosticLog: (_, _) => { }, tell: _ => { },
            metaGuySound: () => { Assert.Equal(0, battle.Span[0x58]); calls.Add("음향"); },
            refreshMetaInfo: () => { Assert.Equal(8, battle.Span[0x58]); calls.Add("정보"); });
        Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x67, 9, null, OptionsPacket(2, 8)));
        Assert.Equal(new[] { "음향", "정보" }, calls);
    }

    /// <summary>원문 0x20 참가자 추가 패킷을 조립한다. Chat 이름은 생성 뒤에 읽는다.</summary>
    private static byte[] AddPacket(uint index, byte subscriber)
    {
        // 종류·번호·구독자를 같은 위치에 둔다.
        byte[] packet = new byte[64];
        packet[1] = 0x20;
        packet[4] = (byte)index;
        packet[5] = subscriber;
        return packet;
    }
    /// <summary>원문 0x22 참가자 이동 패킷을 조립한다. 고정 길이 17을 둔다.</summary>
    private static byte[] MovePacket(uint index, byte subscriber, byte battle, byte slot)
    {
        // 종류·번호·표식·전투·좌석을 같은 위치에 둔다.
        byte[] packet = new byte[17];
        packet[1] = 0x22;
        packet[4] = (byte)index;
        packet[5] = subscriber;
        packet[0xf] = battle;
        packet[0x10] = slot;
        return packet;
    }
    /// <summary>부모는 참가자 추가 0x20·참가자 이동 0x22 고정 F를 같은 분배기에 설치한다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsAddAndMoveEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var add = dispatch.Registration(0x20);
        Assert.Equal(1, add.Version);
        Assert.Equal(0, add.Mismatch);
        Assert.Equal(ushort.MaxValue, add.Length);
        Assert.NotNull(add.PacketObserver);
        Assert.Null(add.Observer);
        Assert.Equal(0x004b4710u, dispatch.SnapshotReceiver(0x20)!.NativeEntry);
        var move = dispatch.Registration(0x22);
        Assert.Equal(1, move.Version);
        Assert.Equal(0, move.Mismatch);
        Assert.Equal(17, move.Length);
        Assert.NotNull(move.Observer);
        Assert.Null(move.PacketObserver);
        Assert.Equal(0x004b4820u, dispatch.SnapshotReceiver(0x22)!.NativeEntry);
        // 같은 묶음의 기존 설치가 0x20·0x22 행에 밀리지 않는다.
        Assert.Equal(0x004b4680u, dispatch.SnapshotReceiver(0x88)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x20은 메타맵 모드가 거짓이면 버퍼·CS를 요구하지 않고 조용히 돌아간다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void ParentAddSkipsWhenOwnerModeOff()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = false;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        dispatch.InvokeDirect(0x20, 9, null, AddPacket(5, 0x77));
        Assert.Empty(logs);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x20 무효 기록은 생성 앞에서 멈춘다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void ParentAddInvalidStopsAtConstruct()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        System.Memory<byte> record = scene.Challenge.Participant(5);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(4, 4), 0x1234);
        record.Span[0x64] = 0;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x20, 9, null, AddPacket(5, 0x77)));
        Assert.Contains("생성", error.Message);
        Assert.Empty(logs);
    }
    /// <summary>0x20 유효 기록은 진단 뒤 생성 앞에서 멈춘다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void ParentAddValidAssertsBeforeConstruct()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        System.Memory<byte> record = scene.Challenge.Participant(5);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(4, 4), 0x1234);
        record.Span[0x64] = 1;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x20, 9, null, AddPacket(5, 0x77)));
        Assert.Contains("생성", error.Message);
        Assert.Contains(0x5b4u, scene.Assertions);
    }
    /// <summary>0x20 일치 구독자는 CoreData·예약을 실제로 묶은 뒤 생성 앞에서 멈춘다. 0.982에서 추가됐다.</summary>
    [Fact]
    public void ParentAddMatchesSubscriberBeforeConstruct()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        scene.Subscribers.MySubscriber.Value = 0x77;
        System.Memory<byte> record = scene.Challenge.Participant(5);
        BinaryPrimitives.WriteUInt32LittleEndian(record.Span.Slice(4, 4), 0x1234);
        record.Span[0x64] = 1;
        var dispatch = Build(scene, _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x20, 9, null, AddPacket(5, 0x77)));
        Assert.Contains("생성", error.Message);
        Assert.Equal(1u, scene.Local.MetaPending.Value);
        Assert.Equal(1u, scene.Local.MetaRefresh.Value);
        Assert.Contains(0x5b4u, scene.Assertions);
    }
    /// <summary>0x22는 메타맵 모드가 거짓이면 버퍼·CS를 요구하지 않고 조용히 돌아간다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void ParentMoveSkipsWhenOwnerModeOff()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = false;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        dispatch.InvokeDirect(0x22, 9, null, MovePacket(5, 0, 0, 0));
        Assert.Empty(logs);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x22 범위 밖 번호·소유자는 실제 범위를 거부한다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void ParentMoveRejectsOutOfRangeIdAndOwner()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        var dispatch = Build(scene, _ => { });
        Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x22, 9, null, MovePacket(99, 0, 0, 0)));
        scene.Game.Player.BattleOwner = 99;
        Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x22, 9, null, MovePacket(5, 0, 0, 0)));
    }
    /// <summary>0x22 최소 이동은 참가자 표시 앞에서 멈춘다. 0.978에서 추가됐다.</summary>
    [Fact]
    public void ParentMoveStopsAtUpdateWithoutChange()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        scene.Game.Player.BattleOwner = 0;
        scene.Challenge.Participant(0).Span[0xa4] = 0;
        var dispatch = Build(scene, _ => { });
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x22, 9, null, MovePacket(5, 0, 0, 0)));
        Assert.Contains("표시", error.Message);
    }
    /// <summary>같은 전투의 떨굼 변경은 좌석 계산 전에 원문 이름과 우선순위의 전역음을 고른다.</summary>
    [Fact]
    public void ParentMoveChoosesDropSoundBeforeSeat()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true; scene.Challenge.Prepare();
        scene.Game.Player.BattleOwner = 0; BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(0).Span.Slice(0xa4), 3);
        scene.Challenge.Battle(3).Span[0] = 1;
        var calls = new List<(string Name, uint Priority)>();
        var dispatch = Build(scene, _ => { }, metaMoveAudio: new() { Sound = (name, priority) => { calls.Add((name, priority)); throw new InvalidOperationException("떨굼음 뒤 검사 중지"); } });
        byte[] packet = MovePacket(0, 2, 3, 0);
        Assert.Equal("떨굼음 뒤 검사 중지", Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x22, 0, null, packet)).Message);
        Assert.Equal(new[] { ("dropPiece.wav", 0u) }, calls);
    }

    /// <summary>새 전투 입장은 현재 좌표의 번개음 뒤 실제 장면 음악 이름을 요청한다.</summary>
    [Fact]
    public void ParentMoveChoosesThunderThenAnticipationMusic()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true; scene.Challenge.Prepare();
        scene.Game.Player.BattleOwner = 0; scene.Game.Player.PlayerKnown = 1;
        scene.Challenge.Battle(3).Span[0] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(scene.Challenge.Participant(0).Span.Slice(0x9c), 12.5f);
        BinaryPrimitives.WriteSingleLittleEndian(scene.Challenge.Participant(0).Span.Slice(0xa0), -3f);
        var calls = new List<string>();
        var dispatch = Build(scene, _ => { }, updateMetaBattle: _ => calls.Add("전투"), metaMoveAudio: new()
        {
            SoundAt = (x, y, name) => { Assert.Equal(12.5f, x); Assert.Equal(-3f, y); calls.Add(name); },
            Music = name => { calls.Add(name); throw new InvalidOperationException("음악 뒤 검사 중지"); },
        });
        Assert.Equal("음악 뒤 검사 중지", Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x22, 0, null, MovePacket(0, 0, 3, 0))).Message);
        Assert.Equal(new[] { "전투", "thundercrack.wav", "anticipation.mus" }, calls);
    }
    /// <summary>0x22의 마지막 효과는 현재 Core 장부를 갱신한 뒤 같은 이름표 장치를 실행한다.</summary>
    [Fact]
    public void ParentMoveRefreshesCurrentCoreBeforeRebuildingName()
    {
        var scene = new Scene(); Assert.True(scene.Challenge.Prepare()); scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Game.Player.BattleOwner = 1; scene.Game.Player.PlayerKnown = 1; scene.Game.World.MissionPost = false;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(1).Span[0xa4..], 1);
        Memory<byte> peer = scene.Challenge.Participant(3); peer.Span[0x64] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(peer.Span[4..], 0x333); BinaryPrimitives.WriteUInt32LittleEndian(peer.Span[0xa4..], 1);
        peer.Span[0x54] = 0x4a;
        Memory<byte> moved = scene.Challenge.Participant(2); moved.Span[0x64] = 1;
        System.Text.Encoding.Latin1.GetBytes("Guild").CopyTo(moved.Span[8..]);
        System.Text.Encoding.Latin1.GetBytes("Pilot").CopyTo(moved.Span[0x26..]);
        var calls = new List<string>();
        var dispatch = Build(scene, _ => { }, updateMetaParticipant: (id, mask) => calls.Add($"참가자:{id}:{mask}"),
            translateMetaSail: text =>
            {
                Assert.Equal(0x333u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Game.CoreData.Records().AsSpan(16)));
                Assert.Equal(0x4a, scene.Game.CoreData.Records()[20]); calls.Add("번역"); return text;
            });
        dispatch.InvokeDirect(0x22, 9, null, MovePacket(2, 1, 0, 0));
        int end = moved.Span[0xd8..].IndexOf((byte)0);
        Assert.Contains("Guild", System.Text.Encoding.Latin1.GetString(moved.Span.Slice(0xd8, end)));
        Assert.Equal(new[] { "참가자:2:255", "번역" }, calls);
    }

    /// <summary>원문 0x23 전투 생성 패킷을 조립한다. 고정 길이 20을 둔다.</summary>
    private static byte[] CreatePacket(byte battle)
    {
        // 종류·전투를 같은 위치에 두고 나머지는 0으로 둔다.
        byte[] packet = new byte[20];
        packet[1] = 0x23;
        packet[4] = battle;
        return packet;
    }
    /// <summary>원문 0x24 전투 삭제 패킷을 조립한다. 고정 길이 5를 둔다.</summary>
    private static byte[] RemoveBattlePacket(byte battle)
    {
        // 종류·전투를 같은 위치에 둔다.
        byte[] packet = new byte[5];
        packet[1] = 0x24;
        packet[4] = battle;
        return packet;
    }
    /// <summary>원문 0x25 항해 오류 패킷을 조립한다. 고정 길이 8을 둔다.</summary>
    private static byte[] SailPacket(ushort code)
    {
        // 종류·오류 코드를 같은 위치에 둔다.
        byte[] packet = new byte[8];
        packet[1] = 0x25;
        BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(6, 2), code);
        return packet;
    }
    /// <summary>부모는 전투 생성 0x23·전투 삭제 0x24·항해 오류 0x25 고정 F를 같은 분배기에 설치한다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentInstallsCreateRemoveAndSailEntries()
    {
        var scene = new Scene();
        var dispatch = Build(scene, _ => { });
        var create = dispatch.Registration(0x23);
        Assert.Equal(1, create.Version);
        Assert.Equal(0, create.Mismatch);
        Assert.Equal(20, create.Length);
        Assert.NotNull(create.Observer);
        Assert.Null(create.PacketObserver);
        Assert.Equal(0x004b4640u, dispatch.SnapshotReceiver(0x23)!.NativeEntry);
        var remove = dispatch.Registration(0x24);
        Assert.Equal(1, remove.Version);
        Assert.Equal(0, remove.Mismatch);
        Assert.Equal(5, remove.Length);
        Assert.NotNull(remove.Observer);
        Assert.Null(remove.PacketObserver);
        Assert.Equal(0x004b4600u, dispatch.SnapshotReceiver(0x24)!.NativeEntry);
        var sail = dispatch.Registration(0x25);
        Assert.Equal(1, sail.Version);
        Assert.Equal(0, sail.Mismatch);
        Assert.Equal(8, sail.Length);
        Assert.NotNull(sail.Observer);
        Assert.Null(sail.PacketObserver);
        Assert.Equal(0x004b47e0u, dispatch.SnapshotReceiver(0x25)!.NativeEntry);
        // 같은 묶음의 기존 설치가 0x23·0x24·0x25 행에 밀리지 않는다.
        Assert.Equal(0x004b4710u, dispatch.SnapshotReceiver(0x20)!.NativeEntry);
        Assert.Equal(0x0042dc90u, dispatch.SnapshotReceiver(0x41)!.NativeEntry);
        Assert.Empty(scene.Assertions);
    }
    /// <summary>0x23 기존 전투는 로그만 남기고 조용히 돌아간다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentCreateLogsExistingBattleOnly()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        scene.Challenge.Battle(2).Span[0] = 1;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        dispatch.InvokeDirect(0x23, 9, null, CreatePacket(2));
        Assert.Contains(logs, e => e.Code == 9 && e.Text.Contains("already exists"));
    }
    /// <summary>0x23 신규 전투는 기록을 쓰고 전투 TYPE 앞에서 멈춘다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentCreateWritesRecordBeforeBattleType()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        scene.Challenge.Battle(3).Span[0] = 0;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x23, 9, null, CreatePacket(3)));
        Assert.Contains("TYPE", error.Message);
        Assert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Challenge.Battle(3).Span.Slice(4, 4)));
        Assert.Empty(logs);
    }
    /// <summary>메타맵이 아니면 CS와 패킷 본문을 읽지 않고 그대로 돌아간다.</summary>
    [Fact]
    public void ParentCreateSkipsOutsideMetamap()
    {
        var scene = new Scene(); var dispatch = Build(scene, _ => { });
        dispatch.InvokeDirect(0x23, 9, null, CreatePacket(3));
        Assert.Empty(scene.Assertions); Assert.Equal(0u, scene.Challenge.Current);
    }

    /// <summary>메타맵에서는 빠진 CS를 원본 위치에서 진단하고 가짜 기록을 만들지 않는다.</summary>
    [Fact]
    public void ParentCreateDiagnosesMissingCurrentChallenge()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true;
        var dispatch = Build(scene, _ => { });
        Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x23, 9, null, CreatePacket(3)));
        Assert.Equal(new uint[] { 0xce6 }, scene.Assertions); Assert.Equal(0u, scene.Challenge.Current);
    }

    /// <summary>메타맵 밖에서는 CS와 삭제 기록을 읽지 않는다.</summary>
    [Fact]
    public void ParentRemoveSkipsOutsideMetamap()
    {
        var scene = new Scene(); var dispatch = Build(scene, _ => { });
        dispatch.InvokeDirect(0x24, 9, null, RemoveBattlePacket(2));
        Assert.Empty(scene.Assertions); Assert.Equal(0u, scene.Challenge.Current);
    }

    /// <summary>현재 CS가 없으면 원본 삭제 수신 위치를 진단한다.</summary>
    [Fact]
    public void ParentRemoveDiagnosesMissingCurrentChallenge()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true;
        var dispatch = Build(scene, _ => { });
        Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x24, 9, null, RemoveBattlePacket(2)));
        Assert.Equal(new uint[] { 0xcdd }, scene.Assertions); Assert.Equal(0u, scene.Challenge.Current);
    }

    /// <summary>0x24 없는 전투는 로그만 남기고 조용히 돌아간다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentRemoveLogsMissingBattleOnly()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        scene.Challenge.Battle(4).Span[0] = 0;
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        dispatch.InvokeDirect(0x24, 9, null, RemoveBattlePacket(4));
        Assert.Contains(logs, e => e.Code == 9 && e.Text.Contains("doesn't exist"));
    }
    /// <summary>0x24 유효 전투는 하차 앞에서 멈춘다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentRemoveStopsAtLeaveWhenValid()
    {
        var scene = new Scene();
        scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        scene.Challenge.Battle(2).Span[0] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Battle(2).Span.Slice(0x20, 4), 0x300);
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x24, 9, null, RemoveBattlePacket(2)));
        Assert.Contains("하차", error.Message);
        Assert.Empty(logs);
    }
    /// <summary>메타맵 밖에서는 CS와 항해 오류 본문을 읽지 않는다.</summary>
    [Fact]
    public void ParentSailSkipsOutsideMetamap()
    {
        var scene = new Scene(); var dispatch = Build(scene, _ => { });
        dispatch.InvokeDirect(0x25, 9, null, SailPacket(1));
        Assert.Empty(scene.Assertions); Assert.Equal(0u, scene.Challenge.Current);
    }

    /// <summary>현재 CS가 없으면 원본 항해 오류 수신 위치를 진단한다.</summary>
    [Fact]
    public void ParentSailDiagnosesMissingCurrentChallenge()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true;
        var dispatch = Build(scene, _ => { });
        Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x25, 9, null, SailPacket(1)));
        Assert.Equal(new uint[] { 0xd33 }, scene.Assertions); Assert.Equal(0u, scene.Challenge.Current);
    }

    /// <summary>0x25 미발견 구독자는 빈 기록 읽기를 거부한다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentSailRejectsUnknownSubscriber()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        Assert.Throws<ArgumentOutOfRangeException>(() => dispatch.InvokeDirect(0x25, 9, null, SailPacket(0)));
        Assert.Empty(logs);
    }
    /// <summary>0x25 오류 1은 번역 앞에서 멈춘다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentSailStopsAtTranslate()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(2).Span.Slice(4, 4), 0x1234);
        var logs = new List<(uint Code, string Text)>();
        var dispatch = Build(scene, _ => { }, diagnosticLog: (code, text) => logs.Add((code, text)));
        scene.Subscribers.MySubscriber.Value = 0x1234;
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x25, 9, null, SailPacket(1)));
        Assert.Contains("번역", error.Message);
        Assert.Empty(logs);
    }
    /// <summary>0x25 오류 5는 Tell 없이 성공으로 꾸미지 않는다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentSailRequiresTellOnSection()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(2).Span.Slice(4, 4), 0x1234);
        var dispatch = Build(scene, _ => { });
        scene.Subscribers.MySubscriber.Value = 0x1234;
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x25, 9, null, SailPacket(5)));
        Assert.Contains("Tell", error.Message);
    }
    /// <summary>0x25 오류 5는 Tell 뒤 표시 앞에서 멈춘다. 0.979에서 추가됐다.</summary>
    [Fact]
    public void ParentSailTellsBeforeUpdate()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true;
        scene.Challenge.Prepare();
        BinaryPrimitives.WriteUInt32LittleEndian(scene.Challenge.Participant(2).Span.Slice(4, 4), 0x1234);
        var tells = new List<string>();
        var dispatch = Build(scene, _ => { }, tell: tells.Add);
        scene.Subscribers.MySubscriber.Value = 0x1234;
        var error = Assert.Throws<InvalidOperationException>(() => dispatch.InvokeDirect(0x25, 9, null, SailPacket(5)));
        Assert.Contains("표시", error.Message);
        Assert.Equal(["TooManyPirates"], tells);
    }
    /// <summary>항해 오류의 안내 뒤 현재 자기 참가자와 ff 마스크를 실제 설치 장치에 전달한다.</summary>
    [Fact]
    public void ParentSailUsesInstalledParticipantAfterTell()
    {
        var scene = new Scene(); scene.Surface.Storage.OwnerMode.Challenge = true; Assert.True(scene.Challenge.Prepare()); Memory<byte> participant = scene.Challenge.Participant(2);
        BinaryPrimitives.WriteUInt32LittleEndian(participant.Span, 2); BinaryPrimitives.WriteUInt32LittleEndian(participant.Span[4..], 0x1234);
        scene.Subscribers.MySubscriber.Value = 0x1234; var events = new List<string>();
        var dispatch = Build(scene, _ => { }, tell: text => events.Add("tell:" + text),
            updateMetaParticipant: (id, mask) => events.Add($"participant:{id}:{mask}"));
        dispatch.InvokeDirect(0x25, 9, null, SailPacket(5));
        Assert.Equal(new[] { "tell:TooManyPirates", "participant:2:255" }, events);
    }
}
