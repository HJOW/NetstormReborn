using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 자산과 Session의 원격 메타 구역 생성·반납을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 장면 조립과 객체·이름표 실제 수명 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 Pool의 원격 표식과 세 Form을 만들고 전체 정리한다.</summary>
    [Fact]
    public void MetaSceneCreatesAndReleasesRemoteGlyphAndLabels()
    {
        var cloud = new ClientKencloudGlobals();
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true, bindPackets: false, actualTransmission: true, cloud: cloud);
        var game = surface.Gameplay; var local = surface.Clock.LocalState; game.Authority.Server = false;
        var challenge = new ClientChallengeGlobals(); Assert.True(challenge.Prepare());
        surface.Storage.OwnerMode.Challenge = true;
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!);
        var screen = new Screen(1024, 768); Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var tree = menu.Tree;
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var menus = new HostHtmlMenus(menu, windows, text, startup, screen, (_, _) => { });
        menus.BindObjectForms(surface.Storage.GumpForms());
        GumpFormBinding.BindGumpFormLifetime(tree.LifetimeHooks, surface.Storage.GumpForms());
        tree.BindWorldProjection(sid => GumpFormBinding.ProjectGumpObject(session.Pool, game.Camera.RendererView, sid));
        var renderer = new Renderer(1024, 768); ScreenRect map = new(0, 0, 1024, 768);
        RawCameraView.Initialize(game.Camera.RendererView); RawCameraView.Initialize(game.Camera.Snapshot);
        var meta = new ClientMetaSpriteRefresh(surface, challenge, () => tree, () => map, () => renderer);
        new ClientRendererDevices(game, surface, cloud, () => renderer, () => map).BindSurfaceDisplay(meta.Refresh);
        var view = new MetaProjectionView(game.Camera.RendererView, map, 1024, 768);
        NativeMetaProjection.Calibrate(challenge.Projection, view, (_, _) => throw new InvalidOperationException("투영 진단"));
        _ = session.BuildWorldDeletionRootDevices();
        var ns = new ClientNsInfoGlobals(); ns.Zone.Value = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(local.MetaZoneRecords.Span.Slice(144, 4), 1);
        var remote = local.MetaZoneRecords.Slice(2 * 144, 144);
        BinaryPrimitives.WriteUInt32LittleEndian(remote.Span, 2); Encoding.Latin1.GetBytes("Rain\0").CopyTo(remote.Span[0x5c..]);
        var labels = new ClientMetaSceneLabelDevices(surface, () => tree, () => text, () => menus, value => value);
        var random = new ClientRandomGlobals(session.Game, new(), new(), new());
        var devices = new ClientMetaSceneDevices(surface, challenge, local, ns, cloud, random, labels,
            () => tree, () => text, () => screen, () => view, () => renderer, value => value, () => { });
        using (var runtime = HostMissionRuntime.Create(session, surface.Storage, []))
        {
            game.Player.PlayerKnown = 1; devices.BuildCurrent();
            uint sid = BinaryPrimitives.ReadUInt32LittleEndian(remote.Span[0x4c..]);
            Assert.NotEqual(0u, sid); Assert.Equal(challenge.ZoneGlyphType, session.Pool.Slot((int)sid)[10]);
            uint[] tokens = tree.OwnedNodes(labels); Assert.Equal(3, tokens.Length);
            uint[] forms = tokens.Select(token => tree.Node(token)!.Form).ToArray();
            Assert.All(forms, form => Assert.NotEqual(0u, form));
            labels.Close(); Assert.Empty(tree.OwnedNodes(labels));
            // 표시 노드의 Form만 반환하고 구역 표식은 메타 이탈이 지운다.
            foreach (uint form in forms) Assert.NotEqual(0, session.Pool.Slot((int)form)[11] & RawSidPool.FreeBit);
            NativeMetaDisplayCleanup.LeaveCurrent(challenge, surface, local);
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(remote.Span[0x4c..]));
            Assert.NotEqual(0, session.Pool.Slot((int)sid)[11] & RawSidPool.FreeBit);
        }
        windows.CloseAll(); session.ReleasePlayerRecordViews();
    }
}
