using System.Security.Cryptography;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;

// Windows 원본 GDI 캡처의 픽셀과 투명도를 독립 캡처 결과에 대조한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 소프트웨어 커서 그림의 실제 캡처를 검증한다.</summary>
public sealed class WindowsSoftwareCursorCaptureTests
{
    /// <summary>18개 원본 자산과 두 팔레트의 전체 픽셀·투명도를 Windows GDI 독립 결과와 비교한다.</summary>
    [Fact]
    public void CapturesOriginalCursorResourcesWithCurrentPalette()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows GDI 커서 캡처 검사입니다");
        string data = GameDataLocator.FindDataDirectory() ?? throw new InvalidOperationException("원본 커서 검사 자산 없음");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // 독립 GDI 도구와 같은 두 팔레트를 순서대로 만든다.
        for (int pattern = 0; pattern < 2; pattern++)
        {
            var palette = new ScreenColor[256];
            // 두 번째 팔레트는 흑백에 의존하지 않는 현재 색 배치다.
            for (int i = 0; i < 256; i++) palette[i] = pattern == 0 ? new((byte)i, (byte)i, (byte)i, 0) : new(unchecked((byte)(i * 37 + 13)), unchecked((byte)(i * 71 + 29)), unchecked((byte)(i * 113 + 41)), 0);
            // RT_CURSOR 번호를 원본 자산 순서로 각각 읽는다.
            for (int resource = 3; resource <= 20; resource++)
            {
                byte[] source = File.ReadAllBytes(Path.Combine(data, "cursors", $"RT_CURSOR_{resource}.bin"));
                var (image, hotspot) = WindowsSoftwareCursorCapture.Capture(source, palette); var parsed = CursorBitmap.Parse(source);
                Assert.Equal((32, 32), (image.Width, image.Height)); Assert.Equal(new ScreenPoint(parsed.HotX, parsed.HotY), hotspot);
                hash.AppendData(image.Indices); hash.AppendData(image.Opacity);
            }
        }
        Assert.Equal("f7b18066485d333e7f76e61e0baf9296402064ea61b1b742101d6f214f4a0891", Convert.ToHexStringLower(hash.GetHashAndReset()));
    }

    /// <summary>잘못된 팔레트와 잘린 리소스를 실제 캡처 전에 거부한다.</summary>
    [Fact]
    public void RejectsInvalidPaletteAndResource()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows GDI 커서 캡처 검사입니다");
        Assert.Throws<ArgumentException>(() => WindowsSoftwareCursorCapture.Capture([], new ScreenColor[255]));
        Assert.Throws<InvalidDataException>(() => WindowsSoftwareCursorCapture.Capture([], new ScreenColor[256]));
    }
}
