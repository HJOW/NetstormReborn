using Netstorm.Client.Display;

// 논리 화면의 커서 합성과 배경·타이틀 마스크 복원을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>프레임 사이 소프트웨어 커서 영역의 수명을 검증한다.</summary>
public sealed class SoftwareCursorOverlayTests
{
    /// <summary>불투명 픽셀을 합성하고 원래 표면·타이틀 마스크·클립을 복원한다.</summary>
    [Fact]
    public void CursorOverlayRestoresPixelsTitleMaskAndClip()
    {
        var screen = new Screen(8, 8); Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        byte[] pixels = screen.Lock(); Array.Fill(pixels, (byte)9);
        screen.TitleLayer.Paint(new MenuTitleImage { Width = 1, Height = 1, Colors = [0xff123456] }, new(2, 2), 1, new(0, 0, 8, 8));
        byte[] original = pixels.ToArray(); byte[] maskBefore = screen.TitleLayer.Mask(pixels).ToArray(); screen.Unlock();
        screen.SetClip(1, 1, 7, 7); var clip = screen.Clip;
        var image = new IndexedImage { Width = 2, Height = 2, Indices = [21, 22, 23, 24], Opacity = [255, 0, 255, 0] };
        var overlay = new SoftwareCursorOverlay(); overlay.Draw(screen, image, new(2, 2));
        pixels = screen.Lock(); Assert.Equal(21, pixels[2 + 2 * screen.Pitch]); Assert.Equal(0, screen.TitleLayer.Mask(pixels)[2 + 2 * screen.Pitch]); screen.Unlock();
        Assert.Equal(clip, screen.Clip); Assert.Throws<InvalidOperationException>(() => overlay.Draw(screen, image, new(0, 0)));
        overlay.Remove(); pixels = screen.Lock(); Assert.Equal(original, pixels); Assert.Equal(maskBefore, screen.TitleLayer.Mask(pixels).ToArray()); screen.Unlock(); Assert.Equal(clip, screen.Clip);
        overlay.Remove();
    }

    /// <summary>화면 밖을 자르고 화면 밖 전체·손상된 이미지에서는 이전 픽셀을 유지한다.</summary>
    [Fact]
    public void CursorOverlayClipsAndRejectsInvalidImages()
    {
        var screen = new Screen(4, 4); Assert.True(screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet));
        byte[] pixels = screen.Lock(); Array.Fill(pixels, (byte)7); byte[] original = pixels.ToArray(); screen.Unlock();
        var image = new IndexedImage { Width = 2, Height = 2, Indices = [1, 2, 3, 4], Opacity = [255, 255, 255, 255] }; var overlay = new SoftwareCursorOverlay();
        overlay.Draw(screen, image, new(-1, -1)); Assert.Equal(4, screen.Pixels[0]); overlay.Remove(); Assert.Equal(original, screen.Pixels.ToArray());
        overlay.Draw(screen, image, new(int.MaxValue, int.MaxValue)); overlay.Draw(screen, image, new(int.MinValue, int.MinValue)); Assert.Equal(original, screen.Pixels.ToArray());
        Assert.Throws<ArgumentException>(() => overlay.Draw(screen, new IndexedImage { Width = 1, Height = 1 }, new(0, 0))); Assert.Equal(original, screen.Pixels.ToArray());
    }
}
