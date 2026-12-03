using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 실제 장기 Surface와 매번 현재 등록된 Gump 장치를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 Rig의 Client 장치 조회와 현재 소유자 검사다.</summary>
public sealed class ClientMetaRigDevicesTests
{
    /// <summary>독립 실제 Gump 등록·수명 트리를 준비한다.</summary>
    private static GumpButtonTree Tree()
    {
        var fixture = new GumpFontFixture("gumptext");
        return new(640, 480, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), fixture.Fonts,
            new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
    }

    /// <summary>장기 현재 Pool·투영·시계와 UI 교체 뒤의 실제 등록 노드를 사용한다.</summary>
    [Fact]
    public void UsesCurrentSurfaceClockAndGumpTree()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var clock = new ClientClockGlobals(local);
        var surface = new ClientSurfaceGlobals(game, clock, new Kernel(), () => 0); var challenge = new ClientChallengeGlobals();
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var view = new MetaProjectionView(renderer, new(0, 0, 640, 480), 1024, 768);
        var first = Tree(); var second = Tree(); GumpButtonTree current = first; int uiReads = 0;
        uint firstToken = first.AllocateNode(new GumpCreateNode()), secondToken = second.AllocateNode(new GumpCreateNode());
        first.Factory.Construct(firstToken, 11, 10, 10, 1); second.Factory.Construct(secondToken, 12, 10, 10, 1);
        uint id = first.Node(firstToken)!.Id; Assert.Equal(id, second.Node(secondToken)!.Id);
        var devices = new ClientMetaRigDevices(surface, challenge, () => view, () => { uiReads++; return current; });
        NativeIslandRigHooks hooks = devices.Hooks(); int sid = surface.Storage.Pool.Allocate(SidAllocation.Client);
        surface.Storage.Pool.AllocatedBytes(sid)[10] = 108; hooks.SetKind((uint)sid, 0x11223344);
        Assert.Equal(0x3344, BinaryPrimitives.ReadUInt16LittleEndian(hooks.Gumps.Raw((uint)sid).Span[12..])); Assert.Equal(0, uiReads);
        Assert.Same(first.Node(firstToken), hooks.Gumps.FindGump(id)); current = second;
        Assert.Same(second.Node(secondToken), hooks.Gumps.FindGump(id)); hooks.Gumps.KillGump(id);
        Assert.Equal(0u, first.Node(firstToken)!.Flags & 0x10000); Assert.NotEqual(0u, second.Node(secondToken)!.Flags & 0x10000);
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Gumps.FindGump(1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => hooks.Gumps.Raw(65536));
        Assert.Throws<InvalidOperationException>(() => hooks.Destroy((uint)sid, 0));
        clock.GameTime.Value = 4.5; game.Player.Special = 9; var globals = devices.Globals();
        Assert.Same(challenge.Projection, globals.Projection); Assert.Same(renderer, globals.View.Renderer);
        Assert.Equal(4.5, globals.Now()); Assert.Equal(9u, globals.Fast()); Assert.Equal((uint)surface.Storage.Pool.Capacity, globals.Capacity);
        clock.GameTime.Value = 8.25; game.Player.Special = 17;
        Assert.Equal(8.25, globals.Now()); Assert.Equal(17u, globals.Fast());
        view = new(renderer, new(1, 2, 300, 200), 800, 600); Assert.Equal(800, devices.Globals().View.Width);
        Assert.Throws<ArgumentOutOfRangeException>(() => devices.Acquire(65536, 0, 0));
    }

    /// <summary>실제 Session 부착이 미연결 메타 표시에서 멈추면 선행된 실제 프로세스를 보존한다.</summary>
    [Fact]
    public void ActualSessionPreservesAttachPrefixWhenMetaRefreshMissing()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 1000,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
        surface.Storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false, Invalidate = (_, _) => { } });
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        _ = HostPostPopRuntimeTests.Build(session, surface.Storage, initializeAssetTables: true); _ = session.BuildPlayerWorldHooks();
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); surface.Storage.OwnerMode.Challenge = true;
        int sid = surface.Storage.CreateAsset(challenge.ParticipantType, 2); Assert.NotEqual(0, sid);
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer); var tree = Tree();
        var devices = new ClientMetaRigDevices(surface, challenge, () => new(renderer, new(0, 0, 640, 480), 1024, 768), () => tree);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            var failure = Assert.Throws<InvalidOperationException>(() => devices.Acquire((uint)sid, 12, 0));
            Assert.Contains("현재 메타 표시의 실제 파생 갱신 장치 미연결", failure.Message);
            var rigs = Enumerable.Range(0, checked((int)surface.Kernel.Capacity() + 1))
                .Select(index => surface.Kernel.Get((uint)index)).OfType<NativeIslandRig>().ToArray();
            var rig = Assert.Single(rigs);
            Assert.Same(rig, surface.Processes.Host().FromForm(rig.Form())); Assert.Equal(sid, rig.Parent());
            Assert.NotEqual(0, surface.Storage.Pool.Slot(sid)[0x28] & 8);
            Assert.Same(rig, devices.Acquire((uint)sid, 12, 0)); surface.Processes.Host().Kill(rig, 0x10);
            Assert.Equal(0, surface.Kernel.Size());
        }
        session.ReleasePlayerRecordViews();
    }
}
