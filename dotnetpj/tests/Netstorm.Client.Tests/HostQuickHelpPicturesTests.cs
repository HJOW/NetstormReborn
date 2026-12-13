using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

namespace Netstorm.Client.Tests; // 실제 도움말 그림과 공통 출력 수명을 검사한다.

/// <summary>실제 SHP 그림의 생성·출력과 소유자별 반납을 검증한다.</summary>
[Collection("ErrorLogSerial")]
public sealed class HostQuickHelpPicturesTests
{
    /// <summary>도움말 그림은 실제 TYPE 프레임을 공통 픽셀 표면에 그리고 독립 등록을 반납한다.</summary>
    [Fact]
    public void ActualHelpImageDrawsAndReleasesItsRegistration()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        var startup = new HostStartupScene(data); var screen = new Screen(1024, 768);
        Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet)); startup.Draw(screen);
        var menu = new HostMainMenu(startup, screen, new GumpButtonTreeHooks
        { Now = () => 1, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        var windows = new HostHtmlWindows(menu, new InputQueue(), () => 1, _ => { }); windows.BindParser(startup, _ => { });
        var text = new HostHtmlText(menu, windows, screen, _ => default, (_, _) => { }, _ => { }, _ => { }); text.Bind(windows);
        var bodies = new HostQuickHelpBodies(menu, windows, text, screen); var nodes = new HostQuickHelpNodes(menu.Tree, bodies);
        var game = new ClientGameplayGlobals(); var storage = new RawSurfaceStorage(OriginalEdition.Patch1078, game.Authority, game.GameAux);
        var tables = new HostAssetTables(startup, storage); var assets = new MarkupGameAssets(tables.TypeTable, tables.Definitions, new Netstorm.Client.Display.ShapeDatabase(tables.ShapeImage));
        int registrations = menu.Tree.ExternalDrawing.RegistrationCount;
        using var pictures = new HostQuickHelpPictures(nodes, assets, () => (0, new uint[assets.TypeCount]), _ => throw new InvalidOperationException("예상 밖 색표"));
        uint token = nodes.Allocate(0xb4); uint type = 128; uint frame = (uint)tables.Definitions[(int)type - 70].SpecialFrames.DefaultFrame;
        pictures.Construct(token, type, frame, 8); menu.Tree.TreeHooks.Attach!(token, 100, 100, menu.Tree.Create.Entries[0], 0);
        var clip = new GumpDrawState(); GumpDraw.SetGumpDrawClip(clip, new(0, 0, 256, 256));
        byte[] pixels = Enumerable.Repeat((byte)255, 256 * 256).ToArray(); var target = new GumpPixelTarget(pixels, 256, 256, clip);
        Assert.True(menu.Tree.ExternalDrawing.TryDraw(token, target, new GumpGlyphColorState(), null!));
        Assert.Contains(pixels, value => value != 255); Assert.Equal(registrations + 1, menu.Tree.ExternalDrawing.RegistrationCount);
        pictures.Dispose(); Assert.Equal(registrations, menu.Tree.ExternalDrawing.RegistrationCount);
        Assert.False(menu.Tree.ExternalDrawing.TryDraw(token, target, new GumpGlyphColorState(), null!)); nodes.CloseAll();
    }
}
