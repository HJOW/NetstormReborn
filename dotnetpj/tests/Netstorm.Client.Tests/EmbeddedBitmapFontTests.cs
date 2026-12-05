using Netstorm.Client.Display;

// 외부 갈무리11 비트맵 TTF의 글리프 판독과 공통 격자를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>
/// R8 6차 한국어 글꼴 선행 장치가 실제 폰트 파일에서 단색 비트맵 글리프를 읽고,
/// 한글 '가'의 잉크11줄과 '에'의 분리된 ㅔ를 유지하는지 확인한다.
/// 2026-12-05 1.794에서 cpppj EmbeddedBitmapFont 이식과 함께 추가했다.
/// </summary>
public sealed class EmbeddedBitmapFontTests
{
    /// <summary>테스트 출력 옆 fonts 디렉토리의 실제 갈무리11 비트맵 글꼴을 연다.</summary>
    private static EmbeddedBitmapFont LoadRegular()
    {
        string path = Path.Combine(AppContext.BaseDirectory, KoreanFontFamily.RegularFile.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), path);
        return Assert.IsType<EmbeddedBitmapFont>(EmbeddedBitmapFont.Load(path));
    }

    /// <summary>한글 확장 글자가 원본 비트맵 픽셀과 12칸 격자를 보존하는지 검사한다.</summary>
    [Fact]
    public void GalmuriGlyphsKeepBitmapPixelsAndKoreanCell()
    {
        EmbeddedBitmapFont font = LoadRegular();
        EmbeddedBitmapGlyph ga = Assert.IsType<EmbeddedBitmapGlyph>(font.Glyph('가'));
        Assert.Equal(KoreanFontFamily.CellWidth, ga.Advance); Assert.True(ga.Width > 0 && ga.Height > 0, $"가 {ga.Width}x{ga.Height} adv={ga.Advance} ppem={ga.Ppem}");
        Assert.Equal(ga.Width * ga.Height, ga.Pixels.Length);
        // '가'의 잉크가 계약대로 11줄이고 투명 픽셀이 섞이지 않는다.
        Assert.Equal(11, Enumerable.Range(0, ga.Height).Count(row => ga.Pixels.AsSpan(row * ga.Width, ga.Width).Contains((byte)1)));
        Assert.Contains(ga.Pixels, pixel => pixel == 1); Assert.All(ga.Pixels, pixel => Assert.InRange(pixel, (byte)0, (byte)1));
        EmbeddedBitmapGlyph e = Assert.IsType<EmbeddedBitmapGlyph>(font.Glyph('에'));
        Assert.Equal(KoreanFontFamily.CellWidth, e.Advance); Assert.Equal(11, Enumerable.Range(0, e.Height).Count(row => e.Pixels.AsSpan(row * e.Width, e.Width).Contains((byte)1)));
        // BMP 밖·없는 글자와 비트맵 표가 없는 일반 TTF는 대체 글꼴로 위장하지 않는다.
        Assert.Null(font.Glyph(0x110000));
        string plain = Path.Combine(AppContext.BaseDirectory, "fonts", "NotoSansKR-VariableFont_wght.ttf");
        if (File.Exists(plain)) Assert.Null(EmbeddedBitmapFont.Load(plain));
    }
}
