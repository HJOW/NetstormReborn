using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Rules;

// 소프트웨어 커서 캐시의 현재 모양·팔레트 수명을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>현재 팔레트에 묶인 원본 커서 그림을 검증한다.</summary>
public sealed class SoftwareCursorCacheTests
{
    /// <summary>같은 모양과 색은 재사용하고 색이나 모양이 바뀌면 실제 리소스를 다시 캡처한다.</summary>
    [Fact]
    public void CursorCacheTracksCurrentShapeAndMutatedPalette()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows GDI 커서 캡처 검사입니다");
        string data = GameDataLocator.FindDataDirectory() ?? throw new InvalidOperationException("원본 커서 검사 자산 없음"); int loads = 0;
        var cache = new SoftwareCursorCache(kind => { loads++; return File.ReadAllBytes(Path.Combine(data, "cursors", $"RT_CURSOR_{GameCursors.ImageResource(kind)}.bin")); });
        var palette = new ScreenColor[256];
        // 현재 화면의 실제 256색을 검사 입력으로 채운다.
        for (int i = 0; i < palette.Length; i++) palette[i] = new((byte)i, (byte)i, (byte)i, 0);
        var first = cache.Get(GameCursor.Arrow, palette); var again = cache.Get(GameCursor.Arrow, palette);
        Assert.Same(first.Image, again.Image); Assert.Equal(first.Hotspot, again.Hotspot); Assert.Equal(1, loads);
        palette[10] = new(1, 2, 3, 0); var changed = cache.Get(GameCursor.Arrow, palette);
        Assert.NotSame(first.Image, changed.Image); Assert.Equal(2, loads);
        var second = cache.Get(GameCursor.Place, palette); Assert.NotSame(changed.Image, second.Image); Assert.Equal(3, loads);
        Assert.Same(changed.Image, cache.Get(GameCursor.Arrow, palette).Image);
        Assert.Throws<ArgumentException>(() => cache.Get(GameCursor.Arrow, new ScreenColor[255]));
        Assert.Throws<ArgumentOutOfRangeException>(() => cache.Get((GameCursor)99, palette)); Assert.Equal(3, loads);
    }
}
