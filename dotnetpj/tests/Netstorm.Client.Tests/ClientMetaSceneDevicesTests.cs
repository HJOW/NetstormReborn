using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 실제 Client의 메타 장면 수명·소유자 관문을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 Session·구역·난수·화면의 장면 조립 검사다.</summary>
public sealed class ClientMetaSceneDevicesTests
{
    /// <summary>PlayerKnown이 없으면 실제 장치에 접근하지 않고, 있는 경우 현재 Session과 소유자를 요구한다.</summary>
    [Fact]
    public void PreservesEarlyReturnAndRejectsDifferentCurrentOwners()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new()); var templates = new CampaignTemplateStorage();
        var cloud = new ClientKencloudGlobals();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals), worldRedraw: cloud.WorldRedrawBox);
        var challenge = new ClientChallengeGlobals(); var ns = new ClientNsInfoGlobals(); var gameRandom = new GameRandom(17);
        var random = new ClientRandomGlobals(gameRandom, new(), new(), new());
        var labels = new ClientMetaSceneLabelDevices(surface, () => throw new InvalidOperationException("트리 조회 금지"),
            () => throw new InvalidOperationException("문자 조회 금지"), () => throw new InvalidOperationException("메뉴 조회 금지"), value => value);
        var view = new MetaProjectionView(game.Camera.RendererView, new(0, 0, 640, 480), 640, 480);
        // 선택한 소유자만 바꿔 동일한 현재 장면 장치를 만든다.
        ClientMetaSceneDevices Device(ClientLocalStateGlobals selected, ClientKencloudGlobals currentCloud, ClientRandomGlobals currentRandom) =>
            new(surface, challenge, selected, ns, currentCloud, currentRandom, labels, () => throw new InvalidOperationException("트리 조회 금지"),
                () => throw new InvalidOperationException("문자 조회 금지"), () => throw new InvalidOperationException("화면 조회 금지"), () => view,
                () => throw new InvalidOperationException("렌더러 조회 금지"), value => value, () => throw new InvalidOperationException("카메라 초기화 금지"));
        var otherSurface = new ClientSurfaceGlobals(game, new(local), new(), () => 0);
        var wrongLabels = new ClientMetaSceneLabelDevices(otherSurface, () => throw new InvalidOperationException(),
            () => throw new InvalidOperationException(), () => throw new InvalidOperationException(), value => value);
        Assert.Throws<ArgumentException>(() => new ClientMetaSceneDevices(surface, challenge, local, ns, cloud, random, wrongLabels,
            () => throw new InvalidOperationException(), () => throw new InvalidOperationException(), () => throw new InvalidOperationException(),
            () => view, () => throw new InvalidOperationException(), value => value, () => { }));
        var devices = Device(local, cloud, random); devices.BuildCurrent();
        game.Player.PlayerKnown = 1; Assert.Throws<InvalidOperationException>(() => devices.BuildCurrent());
        Assert.Throws<ArgumentException>(() => Device(new ClientLocalStateGlobals(game, new()), cloud, random));
        var session = new HostSession(surface.Kernel, gameRandom, new CrtRandom(23), sharedSurface: surface, sharedTemplates: templates);
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            game.Player.PlayerKnown = 1;
            var otherRandom = new ClientRandomGlobals(new GameRandom(17), new(), new(), new());
            Assert.Throws<InvalidOperationException>(() => Device(local, cloud, otherRandom).BuildCurrent());
            Assert.Throws<InvalidOperationException>(() => Device(local, new ClientKencloudGlobals(), random).BuildCurrent());
        }
        session.ReleasePlayerRecordViews();
    }

    /// <summary>실제 저장소와 표시 장치를 준비한 뒤 카메라 예약까지 같은 Runtime에서 소비한다.</summary>
    [Fact]
    public void BuildsCurrentSceneAndConsumesCameraWhilePinned()
    {
        var game = new ClientGameplayGlobals(); var local = new ClientLocalStateGlobals(game, new());
        var cloud = new ClientKencloudGlobals(); var templates = new CampaignTemplateStorage();
        var surface = new ClientSurfaceGlobals(game, new(local), new(), () => 0,
            installDevices: owner => owner.Storage.BindSerializationGlobals(templates.SerializationGlobals), worldRedraw: cloud.WorldRedrawBox);
        var types = Enumerable.Range(0, 162).Select(_ => new OriginalTypeRecord()).ToArray();
        var frames = Enumerable.Range(0, 162).Select(_ => new RiftTypeFrames([])).ToArray();
        var shapes = Enumerable.Range(0, 162).Select(_ => new SquidDisplayShape()).ToArray();
        shapes[161].Loaded = true; shapes[161].FrameCount = 1;
        shapes[161].Frames.Add(new SquidDisplayFrame { Width = 160, Height = 121 });
        surface.Storage.InitializeAssetTables(types, frames, shapes);
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        var ns = new ClientNsInfoGlobals(); ns.Zone.Value = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(local.MetaZoneRecords.Span.Slice(144, 4), 1);
        var gameRandom = new GameRandom(17); var random = new ClientRandomGlobals(gameRandom, new(), new(), new());
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(640, 480);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var renderer = new Renderer(640, 480); var map = new ScreenRect(0, 0, 640, 480);
        RawCameraView.Initialize(game.Camera.Snapshot); RawCameraView.Initialize(game.Camera.RendererView);
        new ClientRendererDevices(game, surface, cloud, () => renderer, () => map).BindSurfaceDisplay();
        var labels = new ClientMetaSceneLabelDevices(surface, () => throw new InvalidOperationException("트리 조회 금지"),
            () => throw new InvalidOperationException("문자 조회 금지"), () => throw new InvalidOperationException("메뉴 조회 금지"), value => value);
        var session = new HostSession(surface.Kernel, gameRandom, new CrtRandom(23), sharedSurface: surface, sharedTemplates: templates);
        int resets = 0;
        var devices = new ClientMetaSceneDevices(surface, challenge, local, ns, cloud, random, labels,
            () => throw new InvalidOperationException("트리 조회 금지"), () => throw new InvalidOperationException("문자 조회 금지"),
            () => screen, () => new(game.Camera.RendererView, map, 640, 480), () => renderer, value => value,
            () => { Assert.True(game.RuntimeCallActive(session)); Assert.Equal(1u, local.MetaPending.Value); resets++; });
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            game.Player.PlayerKnown = 1; local.MetaPending.Value = 1;
            devices.BuildCurrent();
            Assert.Equal(1, resets); Assert.Equal(0u, local.MetaPending.Value);
            Assert.Equal(15, game.Camera.Denominator.Current);
            surface.Storage.OwnerMode.Challenge = true; local.MetaRefresh.Value = 1; local.MetaPending.Value = 1;
            int finalRefresh = 0;
            var state = new RawLocalMissionState(OriginalEdition.Patch1078, local.State,
                CampaignMissionStarting.BindGlobals(surface, new byte[80]),
                new() { MetaSecond = devices.BuildCurrent, MetaThird = () => finalRefresh++ });
            state.Poll();
            Assert.Equal(2, resets); Assert.Equal(1, finalRefresh);
            Assert.Equal(0u, local.MetaPending.Value); Assert.Equal(0u, local.MetaRefresh.Value);
        }
        session.ReleasePlayerRecordViews();
    }

}
