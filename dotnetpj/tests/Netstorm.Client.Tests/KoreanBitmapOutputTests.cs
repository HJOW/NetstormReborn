using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

namespace Netstorm.Tests; // 갈무리11 비트맵 확장을 8비트 출력에 연결하는 영역이다.

/// <summary>
/// 원본 1252 글자는 기존 .chfnt, 확장 글자만 갈무리11로 측정·출력하는지 확인한다.
/// 2026-12-14 2.154에서 cpppj 1322·5a2cd047의 확장 경로를 DN에 옮기며 추가했다.
/// </summary>
public sealed class KoreanBitmapOutputTests
{
    /// <summary>실제 .chfnt와 외부 갈무리11로 확장 측정·글리프를 준비한다.</summary>
    private static BitmapFont LoadExtendedSlotZero()
    {
        string? directory = Netstorm.Assets.GameDataLocator.FindDataDirectory(); Assert.NotNull(directory);
        string path = Path.Combine(directory!, "d", "!Arial.normal.14.700.chfnt");
        // 실제 캐시가 없으면 픽셀 글꼴로 대체하지 않고 건너뛴다.
        Assert.True(File.Exists(path), path);
        var font = new BitmapFont(File.ReadAllBytes(path));
        font.ConfigureExtended(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, 14, 700, false, false, false, KoreanFontFamily.BoldFile);
        return font;
    }

    /// <summary>확장 전진 폭이 12칸이며 대표 한글 글리프가 실제 픽셀을 가지는지 검사한다.</summary>
    [Fact]
    public void ExtendedAdvanceAndGlyphUseBitmapPixels()
    {
        BitmapFont font = LoadExtendedSlotZero();
        Assert.True(font.HasExtended());
        Assert.Equal(KoreanFontFamily.CellWidth, font.ExtendedAdvance());
        FontGlyph? ga = font.ExtendedGlyph('가');
        Assert.NotNull(ga); Assert.Equal(12, ga!.Advance); Assert.Equal(12, ga.DrawAdvance);
        Assert.NotNull(ga.Shape); Assert.False(ga.Shape!.Blocks()[0].Frames[0].IsSpecial());
        // 잉크가 실제 존재한다.
        IndexedImage image = ga.Shape!.Decode(0, 0);
        Assert.Contains((byte)100, image.Indices);
        // 없는 문자는 대체 글꼴로 위장하지 않는다.
        Assert.Null(font.ExtendedGlyph(0x10ffffu));
    }

    /// <summary>원본 바이트와 확장 4바이트가 같은 전진 폭 규칙으로 합산되는지 검사한다.</summary>
    [Fact]
    public void MeasureMixesOriginalAndExtended()
    {
        BitmapFont font = LoadExtendedSlotZero();
        byte[] ascii = [(byte)'A'];
        byte[] korean = ExtendedText.EncodeDisplayText("가");
        Assert.Equal(4, korean.Length);
        int single = font.Measure(korean);
        Assert.Equal(KoreanFontFamily.CellWidth, single);
        // 영문+한글 혼합은 각 폭의 합이다.
        byte[] mixed = [.. ascii, .. korean, .. ascii];
        int expected = font.Glyph((byte)'A').Advance + KoreanFontFamily.CellWidth + font.Glyph((byte)'A').Advance;
        Assert.Equal(expected, font.Measure(mixed));
        // 설정 없으면 확장 lead도 원본 4글자로 읽는다.
        string? directory = Netstorm.Assets.GameDataLocator.FindDataDirectory(); Assert.NotNull(directory);
        var plain = new BitmapFont(File.ReadAllBytes(Path.Combine(directory!, "d", "!Arial.normal.14.700.chfnt")));
        Assert.False(plain.HasExtended());
        Assert.Equal(plain.Glyph(korean[0]).Advance + plain.Glyph(korean[1]).Advance + plain.Glyph(korean[2]).Advance + plain.Glyph(korean[3]).Advance, plain.Measure(korean));
    }

    /// <summary>Gump 측정도 lead=전진·숫자=0으로 4바이트를 한 글자로 세는지 검사한다.</summary>
    [Fact]
    public void GumpMeasureCountsExtendedSequenceAsOne()
    {
        string? directory = Netstorm.Assets.GameDataLocator.FindDataDirectory(); Assert.NotNull(directory);
        var store = new FontStore(path => { string? actual = Netstorm.Assets.GameDataLocator.FindFile(directory!, path); return actual is null ? null : File.ReadAllBytes(actual); }, "Arial", (_, _, _, _) => throw new InvalidOperationException("실제 캐시 누락"));
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        var text = new GumpText(store);
        byte[] korean = [.. ExtendedText.EncodeDisplayText("가"), 0];
        int width = 0, height = 0;
        text.Measure(korean, new(), ref width, ref height);
        Assert.Equal(KoreanFontFamily.CellWidth, width);
        // 영문 SP 표시는 영어 화면과 같다.
        byte[] sp = [.. System.Text.Encoding.ASCII.GetBytes("100"), 0];
        int spWidth = 0, spHeight = 0;
        text.Measure(sp, new(), ref spWidth, ref spHeight);
        BitmapFont font = store.Get(0, FontStyle.Normal);
        Assert.Equal(font.Glyph((byte)'1').Advance + font.Glyph((byte)'0').Advance + font.Glyph((byte)'0').Advance, spWidth);
    }

    /// <summary>확장 시퀀스가 포인터 선택에서 제외되는 표시 전용 경로와 같이 입력에 닿지 않고 그려지는지 검사한다.</summary>
    [Fact]
    public void DrawUsesExtendedHookAndAdvancesOneCell()
    {
        BitmapFont font = LoadExtendedSlotZero();
        byte[] line = [.. ExtendedText.EncodeDisplayText("가나"), 0];
        int extendedCalls = 0, originalCalls = 0;
        var hooks = new GumpGlyphHooks
        {
            Color = _ => { },
            Glyph = (_, _, _) => originalCalls++,
            ExtendedGlyph = (_, _) => extendedCalls++,
        };
        GumpTextDraw.DrawBitmapGlyphText(line, font, new(0, 0), new(0, 0, 7, 0, 0, 0, 0, 0), hooks);
        Assert.Equal(2, extendedCalls); Assert.Equal(0, originalCalls);
        // 같은 줄의 측정 폭과 그리기 전진이 일치한다.
        Assert.Equal(2 * KoreanFontFamily.CellWidth, font.Measure(line.AsSpan(0, line.Length - 1)));
    }

    /// <summary>FontStore의 굵은 파일 선택과 Rebuild 뒤 재설정을 확인한다.</summary>
    [Fact]
    public void StoreSelectsBoldFileAndRebuildKeepsExtended()
    {
        string? directory = Netstorm.Assets.GameDataLocator.FindDataDirectory(); Assert.NotNull(directory);
        var store = new FontStore(path => { string? actual = Netstorm.Assets.GameDataLocator.FindFile(directory!, path); return actual is null ? null : File.ReadAllBytes(actual); }, "Arial", (_, _, _, _) => throw new InvalidOperationException("실제 캐시 누락"));
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        BitmapFont normal = store.Get(0, FontStyle.Normal);
        Assert.True(normal.HasExtended());
        // Rebuild 뒤에도 확장이 유지된다.
        store.Rebuild("Arial");
        BitmapFont rebuilt = store.Get(0, FontStyle.Normal);
        Assert.True(rebuilt.HasExtended()); Assert.Equal(KoreanFontFamily.CellWidth, rebuilt.ExtendedAdvance());
        // 확장을 끄면 원본만 남는다.
        store.SetExtendedFace(string.Empty, string.Empty);
        Assert.False(store.Get(0, FontStyle.Normal).HasExtended());
    }
}
