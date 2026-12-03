using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Gump;
using System.Text;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 Game 수송이 자기 참가자의 상태와 카메라 Rig를 생성하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NativeMetaParticipantCreate.cpp의 자기 참가자 생성을 실제 수송으로 검사한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientCampaignTransportSelfWireGameTests
{
    /// <summary>자기 참가자의 수송 패킷이 상태 표시와 두 실제 Rig까지 전달된다.</summary>
    [Fact]
    public void ProductTransportCreatesActualSelfParticipant()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var input = new InputQueue(); using var game = new ClientHostGame(new HostFrameDriver(screen, input), HostOptions.Parse([]), startup);
        // 같은 Game의 장기 소유자와 실제 시작 장치만 사용한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 현재 Game의 실제 초기화 장치를 선택해 한 번 실행한다.
        void Initialize(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Initialize("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        typeof(ClientHostGame).GetField("_mainMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, menu);
        game.BindNativeMapView(() => menu.CurrentMapView); Initialize("PrepareNativeRenderer"); Initialize("InitializeNativeGumpForms");
        var windows = new HostHtmlWindows(menu, input, () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        // 실제 Game이 선택할 같은 트리의 문자·Form 소유자를 연결한다.
        typeof(ClientHostGame).GetField("_htmlWindows", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, windows);
        typeof(ClientHostGame).GetField("_htmlText", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, text);
        typeof(ClientHostGame).GetField("_htmlMenus", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, menus);
        Initialize("InitializeNativeWarningMessages"); startup.Configuration.Configuration.Set("noShowChalIntro", "1");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals"); var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var local = Field<ClientLocalStateGlobals>("_localState"); var connections = Field<ClientConnectionGlobals>("_connections");
        var templates = Field<ClientStateResources>("_stateResources").Templates; var challenge = Field<ClientChallengeGlobals>("_challenge");
        var session = new HostSession(surface.Kernel, Field<GameRandom>("_gameRandom"), Field<CrtRandom>("_crtRandom"),
            sharedSp: Field<ClientSpGlobals>("_spGlobals").Store, sharedCrtBox: Field<UIntBox>("_spCrtBox"),
            sharedGameplay: gameplay, sharedLocal: local, sharedConnections: connections, sharedTemplates: templates,
            sharedProcessTime: surface.Clock.GameTime, sharedPlayerProcesses: surface.Processes,
            sharedWorldFrames: game.AssetTables.Frames, sharedSurface: surface);
        menus.BindObjectForms(surface.Storage.GumpForms());
        var types = surface.Storage.Types; var shapes = surface.Storage.Shapes;
        session.BuildTerrainPopDevices(types, shapes, surface.Storage.FactoryExecutor(), surface.Storage.Hash, surface.Storage.Spots);
        session.BuildFortObjectDevices(types, session.WorldFrames); session.BuildWorldGraphDevices(types);
        session.BuildIslandPostPopDevices(types, session.WorldFrames); session.BuildPriestWorldDevices(); _ = session.BuildWorldDeletionRootDevices();
        session.BuildTerrainBinding(types, session.TerrainDiagnostics, new() { SetResidenceOwner = session.SetFortObjectOwner,
            Assertion = reason => throw new InvalidOperationException($"참가자 지형 진단:{reason}") });
        using var runtime = HostMissionRuntime.Create(session, surface.Storage, []); var transport = game.BindNativeCampaignTransport(session, runtime);
        gameplay.Authority.Server = true; surface.Storage.OwnerMode.Challenge = true; Assert.True(challenge.Prepare());
        game.SubscriberGlobals.MySubscriber.Value = 0x12345678; gameplay.Player.PlayerKnown = 1; gameplay.Player.BattleOwner = 2;
        local.MonitorTime.Alert = 0; local.MonitorTime.Monitor = 0;
        transport.InternalTransport.RegisterLogin((_, _, _) => { }); transport.Serve(6799); transport.Connect(new byte[20], 6799);
        Assert.Equal(0, transport.Poll()); transport.Assign(-1, 1); gameplay.Authority.Server = false;
        byte[] packet = new byte[0x3b]; packet[0] = 1; packet[1] = 0x20; packet[2] = (byte)packet.Length; packet[4] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(5), 0x12345678); packet[0x14] = 1; packet[0x15] = 0x11; packet[0x16] = 37; packet[0x23] = 0x01;
        BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(0x27), 10); BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(0x2b), 20);
        Encoding.ASCII.GetBytes("Pilot\0").CopyTo(packet, 0x35);
        try
        {
            Assert.True(transport.Send(9, packet)); transport.Flush(); Assert.Equal(1, transport.Poll());
            Memory<byte> participant = challenge.Participant(2); uint sid = BinaryPrimitives.ReadUInt32LittleEndian(participant.Span[0xb8..]);
            Assert.NotEqual(0u, sid); Assert.Equal(challenge.ParticipantType, session.Pool.Slot((int)sid)[10]);
            Assert.NotEqual(0u, BinaryPrimitives.ReadUInt32LittleEndian(participant.Span[0xc0..]));
            Assert.NotEqual(0u, BinaryPrimitives.ReadUInt32LittleEndian(participant.Span[0xd4..])); Assert.False(gameplay.RuntimeCallActive(session));
            Assert.Equal(1u, challenge.Projection.Camera.Animating);
            var processes = Enumerable.Range(1, checked((int)session.Kernel.Capacity())).Select(index => session.Kernel.Get((uint)index)).ToArray();
            var island = processes.OfType<NativeIslandRig>().Single(); var camera = processes.OfType<NativeCameraRig>().Single();
            Assert.Equal((int)sid, island.Parent()); Assert.Equal((int)sid, camera.Parent());
            var board = (MessageBoardState)typeof(HostWarningMessages).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game.NativeWarnings)!;
            Assert.Contains(board.Serials, serial => serial != 0);
            game.NativeWarnings.Close(); Initialize("ReleaseNativeMetaSceneLabels");
            surface.Processes.Host().Kill(camera, 0x10); surface.Processes.Host().Kill(island, 0x10); session.DestroyWorldObject((int)sid, 0);
        }
        finally { transport.CloseRoom(); session.ReleasePlayerRecordViews(); transport.Dispose(); }
    }
}
