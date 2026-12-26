using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 일본어 외부 윤곽선 글꼴과 로딩 문구 글꼴을 검사하는 영역이다.

/// <summary>
/// 일본어 화면의 Noto Sans JP 연결이 cpppj와 같은 규칙(굵기 400, 대표 글자 'あ', 곱셈 기호, 언어 전환)을 지키는지 검사한다.
/// 2026-12-26 DN 2.475(DN-LANG-3, DN-CP1579-1-01)에서 추가했다.
/// </summary>
public sealed class JapaneseOutlineFontTests
{
    /// <summary>시험 폴더에 함께 놓인 글꼴 파일이다. 없으면 배포 목록이 잘못된 것이다.</summary>
    private static string FontFile() => JapaneseFontFamily.FindFile(AppContext.BaseDirectory) ?? throw new InvalidOperationException("fonts에 NotoSansJP 파일이 없습니다.");

    /// <summary>글자의 실제 픽셀 수다.</summary>
    /// <param name="glyph">셀 글자다.</param>
    private static int Ink(FontGlyph? glyph)
    {
        Assert.NotNull(glyph?.Shape);
        return glyph!.Shape!.Decode(0, 0).Opacity.Count(value => value != 0);
    }

    /// <summary>윤곽선 장치에 넘기는 값과 대표 글자·곱셈 기호의 폭이 정한 규칙과 같다.</summary>
    [Fact]
    public void OutlineRequestsUseRegularWeightAndHiraganaAdvance()
    {
        var requests = new List<OutlineGlyphRequest>();
        var store = new FontStore(_ => null, "Arial", (_, _, _, _) => GumpFontFixture.PixelFont(), request =>
        {
            requests.Add(request);
            byte[] pixels = Enumerable.Repeat((byte)32, 20 * 20).ToArray();
            pixels[21] = 100;
            return new(pixels, 20, 16, 18, request.CodePoint == JapaneseFontFamily.RepresentativeCodePoint ? 14 : 9);
        });
        string file = FontFile();
        store.SetExtendedFace(JapaneseFontFamily.Name, file, regularWeight: true);
        BitmapFont font = store.Get(0, FontStyle.Bold);
        Assert.Equal(14, font.ExtendedAdvance());
        Assert.Equal(9, font.Glyph(0xd7).Advance);
        Assert.Equal(9, font.Measure([0xd7]));
        Assert.Equal(new uint[] { 0x3042, 0xd7 }, requests.Select(request => request.CodePoint));
        Assert.All(requests, request =>
        {
            Assert.Equal((JapaneseFontFamily.Name, file, 14, FontStore.RegularWeight), (request.Face, request.File, request.Height, request.Weight));
            Assert.Equal((font.Ascent(), font.Height()), (request.LatinAscent, request.LatinHeight));
        });
        // 한국어로 바꾸면 보관한 일본어 글자를 버리고 갈무리11 폭으로 돌아온다.
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: true);
        Assert.Equal(KoreanFontFamily.CellWidth, store.Get(0, FontStyle.Bold).ExtendedAdvance());
        Assert.Equal(2, requests.Count);
    }

    /// <summary>실제 GDI에서 굵기 400이 가변 글꼴의 기본 모양(가장 가는 Thin)과 다르게 나오고 가나·한자가 모두 그려진다.</summary>
    /// <remarks>GDI는 "Noto Sans JP" 이름에 100을 요청해도 400 판본을 고른다. 가는 판본은 이름이 따로라 그 이름으로 견준다.</remarks>
    [Fact]
    public void WindowsDrawsWeight400DifferentFromThinDefault()
    {
        if (!OperatingSystem.IsWindows()) return;
        // 굵기 판본만 다른 두 글꼴을 같은 높이로 만든다.
        BitmapFont Create(string face, int weight)
        {
            BitmapFont font = GumpFontFixture.PixelFont();
            font.ConfigureExtended(face, FontFile(), 48, weight, false, false, false, outline: WindowsBitmapFont.DrawOutlineGlyph);
            return font;
        }
        BitmapFont regular = Create(JapaneseFontFamily.Name, FontStore.RegularWeight), thin = Create(JapaneseFontFamily.Name + " Thin", 100);
        // 가나와 로딩 문구의 한자를 하나씩 본다.
        foreach (char character in "あ読込待")
        {
            Assert.True(Ink(regular.ExtendedGlyph(character)) > Ink(thin.ExtendedGlyph(character)), $"{character} 굵기 400이 100보다 굵지 않다");
            Assert.Equal(regular.ExtendedAdvance(), regular.ExtendedGlyph(character)!.Advance);
        }
    }

    /// <summary>글꼴 파일이나 그리기 장치가 없으면 예외 없이 글자 없음으로 끝난다.</summary>
    [Fact]
    public void MissingFileOrDeviceGivesNoGlyph()
    {
        string empty = Path.Combine(Path.GetTempPath(), "netstorm-no-fonts");
        Assert.Null(JapaneseFontFamily.FindFile(empty));
        Assert.False(WindowsBitmapFont.RegisterPrivateFile(Path.Combine(empty, "NotoSansJP.ttf")));
        BitmapFont font = GumpFontFixture.PixelFont();
        font.ConfigureExtended(JapaneseFontFamily.Name, FontFile(), 14, FontStore.RegularWeight, false, false, false);
        Assert.Null(font.ExtendedGlyph(0x3042));
        Assert.Equal(0, font.ExtendedAdvance());
    }

    /// <summary>한국어 로딩 문구가 갈무리11의 정수 배율로 만들어지고, 없는 글자가 있으면 줄 전체를 포기한다.</summary>
    [Fact]
    public void KoreanLoadingLineUsesIntegerScaledGalmuri()
    {
        EmbeddedBitmapFont font = EmbeddedBitmapFont.Load(Path.Combine(AppContext.BaseDirectory, KoreanFontFamily.RegularFile.Replace('/', Path.DirectorySeparatorChar)))!;
        EmbeddedBitmapGlyph glyph = font.Glyph('불')!.Value;
        int scale = (27 + glyph.Ppem / 2) / glyph.Ppem;
        LoadingBitmapLine line = LoadingBitmapLine.Create(font, "불불", 27)!;
        Assert.Equal((glyph.Advance * scale * 2, glyph.Ppem * scale), (line.Width, line.Height));
        Assert.Equal(glyph.Pixels.Count(value => value != 0) * 2, line.Ink.Count);
        Assert.All(line.Ink, ink => Assert.Equal(scale, ink.Size));
        Assert.Null(LoadingBitmapLine.Create(font, "불\uE123", 27));
    }
}
