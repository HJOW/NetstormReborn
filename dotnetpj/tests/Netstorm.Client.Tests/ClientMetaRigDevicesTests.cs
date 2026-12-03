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
    private static GumpButtonTree Tree(Action<uint, bool>? redraw = null)
    {
        var fixture = new GumpFontFixture("gumptext");
        return new(640, 480, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), fixture.Fonts,
            new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = redraw ?? ((_, _) => { }), HandleBase = (_, _, _, _) => 0 });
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

    /// <summary>실제 표시 장치로 같은 Session의 Rig가 정상 부착되고 반환되는지 확인한다.</summary>
    [Fact]
    public void ActualSessionAttachesRigWithCurrentMetaRefresh()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 1000,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        _ = HostPostPopRuntimeTests.Build(session, surface.Storage, initializeAssetTables: true); _ = session.BuildPlayerWorldHooks();
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); surface.Storage.OwnerMode.Challenge = true;
        var tree = Tree(); var renderer = new Renderer(640, 480); renderer.ClearDirty();
        RawCameraView.Initialize(game.Camera.Snapshot);
        var refresh = new ClientMetaSpriteRefresh(surface, challenge, () => tree, () => new(0, 0, 640, 480), () => renderer);
        surface.Storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false, Invalidate = (_, _) => { }, MetaRefresh = refresh.Refresh });
        int sid = surface.Storage.CreateAsset(challenge.ParticipantType, 2); Assert.NotEqual(0, sid);
        var devices = new ClientMetaRigDevices(surface, challenge, () => new(game.Camera.Snapshot, new(0, 0, 640, 480), 1024, 768), () => tree);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            NativeIslandRig rig = devices.Acquire((uint)sid, 12, 0);
            Assert.Same(rig, surface.Processes.Host().FromForm(rig.Form())); Assert.Equal(sid, rig.Parent());
            Assert.Same(rig, devices.Acquire((uint)sid, 12, 0)); surface.Processes.Host().Kill(rig, 0x10);
            Assert.Equal(0, surface.Kernel.Size());
        }
        session.ReleasePlayerRecordViews();
    }

    /// <summary>실제 SHP의 signed 기준점과 같은 Pool 슬롯만 일반 Sprite 쓰기에 허용한다.</summary>
    [Fact]
    public void RefreshUsesSignedShapeAndOwnedSprite()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 1000,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        _ = HostPostPopRuntimeTests.Build(session, surface.Storage, initializeAssetTables: true);
        var challenge = new ClientChallengeGlobals(); var renderer = new Renderer(640, 480); renderer.ClearDirty();
        var firstRedraw = new List<uint>(); var secondRedraw = new List<uint>();
        var first = Tree((token, _) => firstRedraw.Add(token)); var second = Tree((token, _) => secondRedraw.Add(token)); GumpButtonTree current = first;
        uint firstToken = first.AllocateNode(new GumpCreateNode()), secondToken = second.AllocateNode(new GumpCreateNode());
        first.Factory.Construct(firstToken, 11, 10, 10, 1); second.Factory.Construct(secondToken, 12, 10, 10, 1);
        uint id = first.Node(firstToken)!.Id; Assert.Equal(id, second.Node(secondToken)!.Id); firstRedraw.Clear(); secondRedraw.Clear();
        RawCameraView.Initialize(game.Camera.Snapshot); SquidDisplayShape shape = surface.Storage.Shapes[161]; shape.Loaded = true; shape.FrameCount = 1;
        shape.Frames.Clear(); shape.Frames.Add(new() { Width = 10, Height = 6, HotspotX = -2, HotspotY = 3 });
        int sid = surface.Storage.Pool.Allocate(SidAllocation.Client); Span<byte> raw = surface.Storage.Pool.AllocatedBytes(sid);
        BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x50cc08); raw[10] = 161;
        BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], BitConverter.SingleToUInt32Bits(2)); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], BitConverter.SingleToUInt32Bits(3));
        int formSid = surface.Storage.Pool.Allocate(SidAllocation.Client); Span<byte> form = surface.Storage.Pool.AllocatedBytes(formSid);
        form[10] = 2; BinaryPrimitives.WriteUInt16LittleEndian(raw[6..], (ushort)formSid); BinaryPrimitives.WriteUInt32LittleEndian(form[18..], id);
        var refresh = new ClientMetaSpriteRefresh(surface, challenge, () => current, () => new(0, 0, 640, 480), () => renderer);
        Assert.Equal(new ScreenRect(34, 30, 45, 37), refresh.Bounds(raw));
        byte[] outside = raw.ToArray(); Assert.Throws<ArgumentException>(() => refresh.Refresh(outside));
        refresh.Refresh(raw); Assert.Equal(0x14, raw[0x23]); Assert.Single(renderer.CameraDirtyEntries);
        Assert.Equal(new ScreenRect(34, 30, 45, 37), renderer.CameraDirtyEntries[0].Rect);
        Assert.Equal(new[] { firstToken }, firstRedraw); Assert.Empty(secondRedraw);
        current = second; refresh.Refresh(raw); Assert.Equal(new[] { secondToken }, secondRedraw);
        surface.Storage.BindDisplayDevices(new() { View = () => new() { Zoom = 65536 }, Suppressed = () => false,
            Invalidate = (_, _) => { }, MetaRefresh = refresh.Refresh });
        var devices = new ClientMetaRigDevices(surface, challenge, () => new(game.Camera.Snapshot, new(0, 0, 640, 480), 640, 480), () => current);
        devices.RefreshObject((uint)sid); Assert.Equal(new[] { secondToken, secondToken }, secondRedraw);
        // 실제 메뉴 파생 갱신은 장식과 메뉴 본체를 이 순서로 처리한다.
        var derivedCalls = new List<string>();
        uint menuToken = first.AllocateNode(new MenuGumpNode()), decoration = first.AllocateNode(new GumpCreateNode());
        first.Factory.Construct(menuToken, 13, 10, 10, 1); first.Factory.Construct(decoration, 14, 10, 10, 1);
        ((MenuGumpNode)first.Node(menuToken)!).Fancy = decoration;
        var menu = new MenuGump(first.Create, new MenuGumpState(), first.Lifetime, new MenuGumpHooks
        {
            Node = token => first.Node(token) as MenuGumpNode, BaseNode = first.Node,
            Redraw = (token, _) => derivedCalls.Add("장식:" + token), BaseRedraw = (token, _) => derivedCalls.Add("메뉴:" + token),
        });
        MenuGump.BindMenuGumpFrame(first.FrameHooks, token => token == menuToken ? menu : null);
        BinaryPrimitives.WriteUInt32LittleEndian(form[18..], first.Node(menuToken)!.Id);
        current = first; refresh.Refresh(raw);
        Assert.Equal(new[] { "장식:" + decoration, "메뉴:" + menuToken }, derivedCalls);
        session.ReleasePlayerRecordViews();
    }

    /// <summary>지정 전투의 실제 Pool kind와 장기 투영을 갱신하고 다른 전투는 유지한다.</summary>
    [Fact]
    public void UpdatesOnlySelectedBattleOnCurrentSurface()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 1000,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals));
        var session = new HostSession(surface.Kernel, new(17), new(23), sharedSurface: surface, sharedTemplates: templates);
        _ = HostPostPopRuntimeTests.Build(session, surface.Storage, initializeAssetTables: true);
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare()); Memory<byte> battle = challenge.Battle(2);
        battle.Span[0] = 1; int sid = surface.Storage.Pool.Allocate(SidAllocation.Client); Span<byte> raw = surface.Storage.Pool.AllocatedBytes(sid);
        raw[10] = (byte)challenge.BattleType; raw[0x0b] = 4; BinaryPrimitives.WriteUInt32LittleEndian(battle.Span[0x20..], (uint)sid);
        BinaryPrimitives.WriteSingleLittleEndian(battle.Span[0x10..], 5); BinaryPrimitives.WriteSingleLittleEndian(battle.Span[0x14..], 3);
        var camera = game.Camera.RendererView; RawCameraView.Initialize(camera); challenge.Projection.Camera.Height = 1;
        var view = new MetaProjectionView(camera, new(0, 0, 640, 480), 1024, 768); var tree = Tree();
        var devices = new ClientMetaRigDevices(surface, challenge, () => view, () => tree);
        devices.UpdateBattle(2, 0); Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(raw[12..])); Assert.Equal(10, raw[0x23]);
        Assert.Equal(0, challenge.Battle(1).Span[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => devices.RefreshObject(65536));
        session.ReleasePlayerRecordViews();
    }
}
