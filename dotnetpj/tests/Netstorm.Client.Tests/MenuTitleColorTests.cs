using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;

namespace Netstorm.Client.Tests; // 표시용 RGB가 원문 인덱스/입력을 바꾸지 않는지 검사한다.

/// <summary>실제 배포 자산과 UI 가림/부분 출력/캡처 계약을 검사한다.</summary>
public sealed class MenuTitleColorTests
{
    /// <summary>검사 소스의 저장소 루트에서 실제 제품 BMP를 읽는다.</summary>
    private static byte[] Asset([System.Runtime.CompilerServices.CallerFilePath] string source = "") =>
        File.ReadAllBytes(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "../../../assets/game-data/d/titleMenu2x.bmp")));

    /// <summary>실제 자산의 해상도/색과 손상 입력의 명시 오류를 확인한다.</summary>
    [Fact]
    public void RealAssetAndInvalidBmp()
    {
        byte[] bytes = Asset(); MenuTitleImage image = MenuTitleImage.Decode(bytes); // 실제 배포 바이트다.
        Assert.Equal((1278, 960), (image.Width, image.Height));
        Assert.True(image.Colors.Distinct().Count() > 100000);
        Assert.Throws<InvalidDataException>(() => MenuTitleImage.Decode(bytes.AsSpan(0, 100)));
        bytes[28] = 32; Assert.Throws<InvalidDataException>(() => MenuTitleImage.Decode(bytes));
    }

    /// <summary>같은 번호로 덮는 UI도 RGB를 가리고 투명 픽셀과 행 패딩은 유지한다.</summary>
    [Fact]
    public void SameIndexOpaqueUiAndTransparentGlyph()
    {
        var screen = new Screen(6, 4); screen.SetMode(ScreenMode.BackBufferDib | ScreenMode.ModeSet); screen.SetClip(0, 0, 6, 4); // pitch8의 실제 화면이다.
        byte[] pixels = screen.Lock(); pixels.AsSpan().Fill(7);
        try
        {
            var title = new MenuTitleImage { Width = 3, Height = 2, Colors = Enumerable.Repeat(0xff123456u, 6).ToArray() }; // 팔레트에 없는 색이다.
            screen.TitleLayer.Paint(title, new(0, 0), 4, new(0, 0, 6, 4));
            var state = new GumpDrawState(); GumpDraw.SetGumpDrawClip(state, new(0, 0, 6, 4));
            var target = new GumpPixelTarget(pixels, screen.Pitch, 4, state); // 실제 UI 쓰기 경로다.
            target.Fill(new(1, 1, 2, 2), 7);
            target.Image(new() { Width = 2, Height = 1, Indices = [7, 7], Opacity = [0, 255] }, new(2, 1));
            byte[] rgba = ScreenCapture.ToRgba(screen); // 중첩 잠금/캡처가 같은 계층을 유지해야 한다.
            Assert.Equal(new byte[] { 0x12, 0x34, 0x56, 255 }, rgba[..4]);
            Assert.Equal(new byte[] { 0, 0, 0, 255 }, rgba[(7 * 4)..(8 * 4)]);
            Assert.Equal(new byte[] { 0x12, 0x34, 0x56, 255 }, rgba[(8 * 4)..(9 * 4)]);
            Assert.Equal(new byte[] { 0, 0, 0, 255 }, rgba[(9 * 4)..(10 * 4)]);
            Assert.Equal(rgba, ScreenTextureConverter.ConvertToRgba(screen, new(0, 0, 6, 4)));
            Assert.All(pixels, value => Assert.Equal(7, value));
            screen.FillRect(new(0, 0, 6, 4), 7); Assert.False(screen.TitleLayer.Visible);
        }
        finally { screen.Unlock(); }
        Assert.Null(MenuTitleScope.Active);
    }

    /// <summary>좁은 화면의 양끝 잘림과 부분 업로드 위치가 전체 캡처와 같다.</summary>
    [Fact]
    public void CroppingAndPartialUpload()
    {
        var screen = new Screen(4, 2); screen.Lock();
        try
        {
            var title = new MenuTitleImage { Width = 6, Height = 2, Colors = Enumerable.Range(1, 12).Select(value => 0xff000000u | (uint)value).ToArray() }; // 각 열/행을 구별하는 색이다.
            screen.TitleLayer.Paint(title, new(-1, 0), 2, new(0, 0, 4, 2));
            Assert.Equal(new byte[] { 0, 0, 9, 255, 0, 0, 10, 255 }, ScreenTextureConverter.ConvertToRgba(screen, new(1, 1, 3, 2)));
            byte[] other = new byte[8]; Assert.True(screen.TitleLayer.Mask(other).IsEmpty);
            screen.TitleLayer.Bind(other, 4, 2); Assert.False(screen.TitleLayer.Visible);
        }
        finally { screen.Unlock(); }
    }

    /// <summary>배포 자산 누락 시 파일을 읽거나 기존 GIF 표면을 바꾸지 않는다.</summary>
    [Fact]
    public void MissingEnhancedAssetPreservesGif()
    {
        string? requested = null; int reads = 0; // 선택적 파일의 실제 탐색만 관찰한다.
        Assert.Null(MenuTitleImage.LoadOptional("d/titleMenu.gif", path => { requested = path; return false; }, _ => { reads++; return []; }));
        Assert.Equal("d/titleMenu2x.bmp", requested); Assert.Equal(0, reads);
    }
}
