using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 Game 수송이 메타 전투를 제거하고 같은 객체의 Rig로 하차시키는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>내부 수송을 통한 실제 Game 메타 전투 제거 검사다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ClientCampaignTransportBattleRemoveWireGameTests
{
    /// <summary>전투 제거 패킷이 내부 큐와 실제 하차 Rig까지 전달된다.</summary>
    [Fact]
    public void ProductTransportRemovesActualMetaBattle()
    {
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        using var game = new ClientHostGame(new HostFrameDriver(screen, new InputQueue()), HostOptions.Parse([]), startup);
        // 같은 Game의 장기 소유자와 실제 시작 장치만 사용한다.
        T Field<T>(string name) where T : class => (T)typeof(ClientHostGame).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(game)!;
        // 현재 Game의 실제 초기화 장치를 선택해 한 번 실행한다.
        void Initialize(string name) => typeof(ClientHostGame).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(game, null);
        Initialize("PrepareNativeAssetTables");
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        typeof(ClientHostGame).GetField("_mainMenu", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(game, menu);
        game.BindNativeMapView(() => menu.CurrentMapView); Initialize("PrepareNativeRenderer");
        var surface = Field<ClientSurfaceGlobals>("_surfaceGlobals"); var gameplay = Field<ClientGameplayGlobals>("_gameplay");
        var local = Field<ClientLocalStateGlobals>("_localState"); var connections = Field<ClientConnectionGlobals>("_connections");
        var templates = Field<ClientStateResources>("_stateResources").Templates; var challenge = Field<ClientChallengeGlobals>("_challenge");
        var session = new HostSession(surface.Kernel, Field<GameRandom>("_gameRandom"), Field<CrtRandom>("_crtRandom"),
            sharedSp: Field<ClientSpGlobals>("_spGlobals").Store, sharedCrtBox: Field<UIntBox>("_spCrtBox"),
            sharedGameplay: gameplay, sharedLocal: local, sharedConnections: connections, sharedTemplates: templates,
            sharedProcessTime: surface.Clock.GameTime, sharedPlayerProcesses: surface.Processes,
            sharedWorldFrames: game.AssetTables.Frames, sharedSurface: surface);
        var types = surface.Storage.Types; var shapes = surface.Storage.Shapes;
        session.BuildTerrainPopDevices(types, shapes, surface.Storage.FactoryExecutor(), surface.Storage.Hash, surface.Storage.Spots);
        session.BuildFortObjectDevices(types, session.WorldFrames); session.BuildWorldGraphDevices(types);
        session.BuildIslandPostPopDevices(types, session.WorldFrames); session.BuildPriestWorldDevices(); _ = session.BuildWorldDeletionRootDevices();
        using var runtime = HostMissionRuntime.Create(session, surface.Storage, []); var transport = game.BindNativeCampaignTransport(session, runtime);
        gameplay.Authority.Server = true; surface.Storage.OwnerMode.Challenge = true; Assert.True(challenge.Prepare());
        transport.InternalTransport.RegisterLogin((_, _, _) => { }); transport.Serve(6799); transport.Connect(new byte[20], 6799);
        Assert.Equal(0, transport.Poll()); transport.Assign(-1, 1); gameplay.Authority.Server = false;
        byte[] packet = new byte[20]; packet[0] = 1; packet[1] = 0x23; packet[2] = 20; packet[4] = 2; packet[5] = 2;
        BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(12), 10); BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(16), 20);
        try
        {
            Assert.True(transport.Send(9, packet)); transport.Flush(); Assert.Equal(1, transport.Poll());
            uint sid = BinaryPrimitives.ReadUInt32LittleEndian(challenge.Battle(2).Span[0x20..]);
            Assert.NotEqual(0u, sid); Assert.Equal(challenge.BattleType, session.Pool.Slot((int)sid)[10]);
            Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot((int)sid)[12..]));
            Assert.False(gameplay.RuntimeCallActive(session));
            byte[] remove = [1, 0x24, 5, 0, 2];
            Assert.True(transport.Send(9, remove)); transport.Flush(); Assert.Equal(1, transport.Poll());
            Memory<byte> battle = challenge.Battle(2); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(battle.Span));
            Assert.Equal(0xffffffffu, BinaryPrimitives.ReadUInt32LittleEndian(battle.Span[0x18..]));
            Assert.Equal(0x100u, BinaryPrimitives.ReadUInt32LittleEndian(battle.Span[0x1c..]));
            var rig = Enumerable.Range(1, checked((int)session.Kernel.Capacity())).Select(index => session.Kernel.Get((uint)index)).OfType<NativeIslandRig>().Single();
            Assert.Equal((int)sid, rig.Parent()); Assert.Equal(12f, BinaryPrimitives.ReadSingleLittleEndian(rig.Fields.Span[0x18..]));
            Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(rig.Fields.Span[0x74..]) & 1u);
            surface.Processes.Host().Kill(rig, 0x10); session.DestroyWorldObject((int)sid, 0);
        }
        finally { transport.CloseRoom(); session.ReleasePlayerRecordViews(); transport.Dispose(); }
    }
}
