using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 공통 트리와 게임 시계에서 비용 표시의 생성·출력·반납을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>실제 자산과 Native Gump Form을 사용하는 비용 표시 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>원본 서식의 실제 그리기·시계 이동과 지연 삭제를 같은 트리에서 검증한다.</summary>
    [Fact]
    public void FloatingCostUsesActualTextFrameDrawingAndDeferredDeletion()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        double now = 1; int changed = 0;
        var menu = new HostMainMenu(startup, screen, new() { Now = () => now, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => changed++, HandleBase = (_, _, _, _) => 0 });
        var tree = menu.Tree; var html = new HostHtmlWindows(menu, new InputQueue(), () => now, _ => { }); html.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, html, screen, _ => default, (_, _) => changed++, _ => { }, _ => { }); text.Bind(html);
        var assets = Assert.IsType<HostAssetTables>(surface.Storage.Source());
        text.BindPictures(new(assets.TypeTable, assets.Definitions, new(assets.ShapeImage)), () => SpriteColorMapBuilder.BuildSpriteColorMaps(screen.LogicalPalette).Shadow, startup.Configuration);
        var menus = new HostHtmlMenus(menu, html, text, startup, screen, (_, _) => changed++);
        using var forms = new HostGumpFormRuntime(surface.Storage, tree, (_, _) => false, () => changed++); menus.BindObjectForms(surface.Storage.GumpForms());
        var drawing = new HostGumpDrawing(menu, text, menus, screen); drawing.Draw(); byte[] before = screen.Lock().ToArray(); screen.Unlock();
        var cost = text.BindFloatingSp(menus, () => now, sid => { ReadOnlySpan<byte> raw = session.Pool.Slot((int)sid); return RawCameraView.Project(session.Gameplay.Camera.Snapshot, BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); }, () => changed++);
        Assert.Throws<InvalidOperationException>(() => text.BindFloatingSp(menus, () => now, _ => default, () => { })); uint token = cost.Show(-350, 70, 90);
        var node = Assert.IsType<FloatingSpGumpNode>(tree.Node(token)); Assert.NotEqual(0u, node.Head); Assert.Equal(tree.Create.Collection.Root, node.Parent);
        Assert.Equal(70, node.X); Assert.Equal(90, node.Y); Assert.Contains(token, tree.LifeState.Idle); drawing.Draw();
        byte[] after = screen.Lock().ToArray(); screen.Unlock(); Assert.NotEqual(before, after);
        now = 2; tree.Frame.Idle(); Assert.Equal(-2f, node.Velocity); Assert.Equal(90f, node.Y);
        now = 3; tree.Frame.Idle(); Assert.Equal(-4f, node.Velocity); Assert.Equal(88f, node.Y);
        node.Y = -1; tree.Frame.Idle(); Assert.DoesNotContain(token, tree.LifeState.Idle); Assert.NotNull(tree.Node(token));
        tree.Lifetime.Cleanup(); Assert.Null(tree.Node(token)); Assert.True(changed > 0);
        html.CloseAll(); session.ReleasePlayerProcesses();
    }

    /// <summary>객체 참조 비용 표시는 같은 Native Form을 생성하고 삭제 시 함께 반납한다.</summary>
    [Fact]
    public void FloatingCostReferenceUsesActualNativeFormLifetime()
    {
        var (session, _, surface) = WorldDeletionRootScene(sharedNative: true);
        var startup = new HostStartupScene(GameDataLocator.FindDataDirectory()!); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new() { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var tree = menu.Tree; var html = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); html.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, html, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(html);
        var assets = Assert.IsType<HostAssetTables>(surface.Storage.Source());
        text.BindPictures(new(assets.TypeTable, assets.Definitions, new(assets.ShapeImage)), () => SpriteColorMapBuilder.BuildSpriteColorMaps(screen.LogicalPalette).Shadow, startup.Configuration);
        var menus = new HostHtmlMenus(menu, html, text, startup, screen, (_, _) => { });
        using var forms = new HostGumpFormRuntime(surface.Storage, tree, (_, _) => false, () => { }); menus.BindObjectForms(surface.Storage.GumpForms());
        int parent = session.BuildPlayerWorldHooks().Create!(85, 2); LightningPosition(session, parent, 50, 60);
        int projections = 0;
        var cost = text.BindFloatingSp(menus, () => 1, sid => { projections++; ReadOnlySpan<byte> raw = session.Pool.Slot((int)sid); return RawCameraView.Project(session.Gameplay.Camera.Snapshot, BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); }, () => { });
        Assert.Throws<InvalidOperationException>(() => tree.BindWorldProjection(_ => default));
        uint token = cost.Show(42, 100, 200, (uint)parent);
        var node = Assert.IsType<FloatingSpGumpNode>(tree.Node(token)); uint form = node.Form;
        Assert.NotEqual(0u, form); Assert.Equal((uint)parent, node.Object); Assert.Equal(0x2040u, node.Flags & 0x2040u);
        Assert.Equal(node.Id, surface.Storage.GumpForms().Owner((int)form)); Assert.Equal(parent, surface.Storage.GumpForms().Parent((int)form));
        int beforeDraw = projections; new HostGumpDrawing(menu, text, menus, screen).Draw(); Assert.True(projections > beforeDraw);
        tree.Lifetime.Kill(token); tree.Lifetime.Cleanup(); Assert.Null(tree.Node(token)); Assert.NotEqual(0, session.Pool.Slot((int)form)[11] & 1);
        html.CloseAll(); session.ReleasePlayerProcesses();
    }
}
