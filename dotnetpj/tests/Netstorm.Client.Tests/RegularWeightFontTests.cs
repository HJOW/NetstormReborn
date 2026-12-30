using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Tests;

namespace Netstorm.Client.Tests; // 한국어·일본어 일반 굵기 글꼴 캐시와 확장 글리프 선택을 검사하는 영역이다.

/// <summary>
/// cpppj 1494~1495의 한국어·일본어 일반 굵기 계약을 DN FontStore에 적용한 결과를 검사한다.
/// 한일 일반체는 모든 슬롯·굵은 스타일에서 GDI 굵기 400과 별도 캐시 이름을 쓰고, 원본/다른 언어 글꼴은 전환 뒤에도 보존된다.
/// 2026-12-22 DN-FONT-1에서 추가했다.
/// </summary>
public sealed class RegularWeightFontTests
{
    /// <summary>셰이프 안의 실제 글자 픽셀 수를 센다. 투명 칸은 세지 않는다.</summary>
    private static int Ink(ShapeDatabase shape) => shape.Decode(0, 0).Opacity.Count(value => value != 0);

    /// <summary>확장 글리프의 실제 글자 픽셀 수를 센다.</summary>
    private static int Ink(FontGlyph? glyph)
    {
        Assert.NotNull(glyph);
        Assert.NotNull(glyph!.Shape);
        return Ink(glyph.Shape!);
    }

    /// <summary>대표 라틴 글자의 실제 글자 픽셀 수를 센다.</summary>
    private static int Ink(BitmapFont font, byte code)
    {
        FontGlyph glyph = font.Glyph(code);
        Assert.NotNull(glyph.Shape);
        return Ink(glyph.Shape!);
    }

    /// <summary>한일 일반체 모드의 모든 유효 슬롯·스타일이 별도 캐시 이름과 굵기 400을 요청하는지 검사한다.</summary>
    [Fact]
    public void RegularModeUsesSeparateCacheAndWeight400ForEverySlotAndStyle()
    {
        var generated = new List<(string Face, int Height, int Weight, FontStyle Style)>();
        var store = new FontStore(_ => null, "Arial", (face, height, weight, style) =>
        {
            generated.Add((face, height, weight, style));
            return GumpFontFixture.PixelFont();
        });
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: true);
        Assert.Equal("d/!1101-regular-Arial.normal.14.400.chfnt", store.CachePath(0));
        Assert.Equal("d/!1101-regular-Courier New.normal.13.400.chfnt", store.CachePath(1));
        Assert.Equal("d/!1101-regular-Arial.bold.14.400.chfnt", store.CachePath(0, FontStyle.Bold));
        Assert.Equal("d/!1101-regular-Arial.normal.20.400.chfnt", store.CachePath(3));
        var expected = new List<(string Face, int Height, int Weight, FontStyle Style)>();
        // 원본과 같은 순서로 18개 유효 조합을 모두 만든다.
        foreach (int slot in new[] { 0, 1, 2, 3, 4, 5, 6 })
        {
            // 글꼴 스타일마다 보통 굵기로 글꼴을 만들어 생성 요청을 기록한다.
            foreach (FontStyle style in new[] { FontStyle.Normal, FontStyle.Italic, FontStyle.Bold, FontStyle.Underline, FontStyle.Strikeout })
            {
                if (!FontStore.Available(slot, style)) continue;
                _ = store.Get(slot, style);
                expected.Add((slot == 1 ? "Courier New" : "Arial", FontStore.LogicalHeight(slot), FontStore.RegularWeight, style));
            }
        }
        Assert.Equal(18, generated.Count);
        Assert.Equal(expected, generated);
        Assert.All(generated, item => Assert.Equal(400, item.Weight));
        // 일반 모드로 돌리면 원래 캐시 이름이 복원된다.
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: false);
        Assert.Equal("d/!Arial.normal.14.700.chfnt", store.CachePath(0));
        Assert.Equal("d/!Arial.bold.14.700.chfnt", store.CachePath(0, FontStyle.Bold));
    }

    /// <summary>한일 일반체가 원본/다른 언어 메모리 글꼴과 분리되고 전환 뒤 원래 확장 글리프가 복원되는지 검사한다.</summary>
    [Fact]
    public void RegularModeKeepsOriginalFontAndRestoresBoldExtension()
    {
        var generatedWeights = new List<int>();
        var store = new FontStore(_ => null, "Arial", (_, _, weight, _) =>
        {
            generatedWeights.Add(weight);
            return GumpFontFixture.PixelFont();
        });
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        BitmapFont originalNormal = store.Get(5, FontStyle.Normal);
        BitmapFont originalBold = store.Get(5, FontStyle.Bold);
        Assert.Equal(new[] { 0, 700 }, generatedWeights);
        int originalNormalInk = Ink(originalNormal.ExtendedGlyph('가'));
        int originalBoldInk = Ink(originalBold.ExtendedGlyph('가'));
        Assert.True(originalNormalInk > 0);
        // 슬롯5의 굵은 스타일은 굵은 갈무리11 파일을 써서 일반 파일과 다른 픽셀을 가진다.
        Assert.NotEqual(originalNormalInk, originalBoldInk);
        // 한일 일반체로 전환하면 별도 표에서 굵기 400 글꼴을 만든다.
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: true);
        BitmapFont koreanNormal = store.Get(5, FontStyle.Normal);
        BitmapFont koreanBold = store.Get(5, FontStyle.Bold);
        Assert.NotSame(originalNormal, koreanNormal);
        Assert.NotSame(originalBold, koreanBold);
        Assert.Equal(new[] { 0, 700, 400, 400 }, generatedWeights);
        BitmapFont expected = GumpFontFixture.PixelFont();
        expected.ConfigureExtended(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, 14, FontStore.RegularWeight, false, false, false, KoreanFontFamily.BoldFile);
        int regularInk = Ink(expected.ExtendedGlyph('가'));
        // 굵은 스타일도 weight 400이라 일반 스타일과 같은 일반 갈무리11 글자를 쓴다.
        Assert.Equal(regularInk, Ink(koreanNormal.ExtendedGlyph('가')));
        Assert.Equal(regularInk, Ink(koreanBold.ExtendedGlyph('가')));
        Assert.NotEqual(originalBoldInk, Ink(koreanBold.ExtendedGlyph('가')));
        // 일본어 대표 글자도 일반 파일에서 12칸 글리프로 나온다.
        FontGlyph? japanese = koreanBold.ExtendedGlyph('あ');
        Assert.NotNull(japanese);
        Assert.Equal(KoreanFontFamily.CellWidth, japanese!.Advance);
        Assert.True(Ink(japanese) > 0);
        // 다시 다른 언어로 돌리면 같은 원본 글꼴 객체를 재사용하고 굵은 확장 글리프를 복원한다.
        int beforeRestore = generatedWeights.Count;
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        BitmapFont restored = store.Get(5, FontStyle.Bold);
        Assert.Same(originalBold, restored);
        Assert.Equal(beforeRestore, generatedWeights.Count);
        Assert.Equal(originalBoldInk, Ink(restored.ExtendedGlyph('가')));
    }

    /// <summary>한일 일반체 캐시는 원본 캐시 경로와 다른 경로를 읽고 원본은 메모리에서 되살아나는지 검사한다.</summary>
    [Fact]
    public void RegularCachePathIsReadSeparatelyAndOriginalReadIsKept()
    {
        string? directory = Netstorm.Assets.GameDataLocator.FindDataDirectory(); Assert.NotNull(directory);
        byte[] originalBytes = File.ReadAllBytes(Path.Combine(directory!, "d", "!Arial.normal.14.0.chfnt"));
        var reads = new List<string>();
        int generated = 0;
        var store = new FontStore(path =>
        {
            reads.Add(path);
            return path == "d/!Arial.normal.14.0.chfnt" ? originalBytes : null;
        }, "Arial", (_, _, _, _) =>
        {
            generated++;
            return GumpFontFixture.PixelFont();
        });
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        BitmapFont original = store.Get(5, FontStyle.Normal);
        Assert.Equal(new[] { "d/!Arial.normal.14.0.chfnt" }, reads);
        // 한일 일반체 경로에는 설치 캐시가 없으므로 별도 이름을 찾은 뒤 GDI 생성으로 내려간다.
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: true);
        BitmapFont regular = store.Get(5, FontStyle.Normal);
        Assert.Equal(new[] { "d/!Arial.normal.14.0.chfnt", "d/!1101-regular-Arial.normal.14.400.chfnt" }, reads);
        Assert.NotSame(original, regular);
        Assert.Equal(1, generated);
        // 원본으로 돌아가면 다시 읽거나 만들지 않고 보존한 원본 글꼴을 그대로 돌려준다.
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        Assert.Same(original, store.Get(5, FontStyle.Normal));
        Assert.Equal(2, reads.Count);
        Assert.Equal(1, generated);
    }

    /// <summary>스톰파워 슬롯은 한일 일반 굵기에서도 원래 제목 글꼴을 쓰고, 제목 슬롯 자체는 일반 굵기로 남는지 검사한다. 2026-12-27 DN 2.481.</summary>
    [Fact]
    public void StormPowerSlotKeepsTitleWeightInRegularLanguages()
    {
        var generated = new List<(int Height, int Weight)>();
        var store = new FontStore(_ => null, "Arial", (_, height, weight, _) => { generated.Add((height, weight)); return GumpFontFixture.PixelFont(); });
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: true);
        BitmapFont title = store.Get(3), money = store.Get(FontStore.StormPowerSlot);
        Assert.Equal(new[] { (20, FontStore.RegularWeight), (20, 700) }, generated);
        Assert.NotSame(title, money);
        Assert.Equal("d/!Arial.normal.20.700.chfnt", store.CachePath(FontStore.StormPowerSlot));
        Assert.Equal("d/!1101-regular-Arial.normal.20.400.chfnt", store.CachePath(3));
        Assert.Equal(FontStore.LogicalHeight(3), FontStore.LogicalHeight(FontStore.StormPowerSlot));
        Assert.False(FontStore.Available(FontStore.StormPowerSlot, FontStyle.Bold));
        // 다른 언어에서는 제목 슬롯과 같은 객체라 화면이 달라지지 않는다.
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        Assert.Same(money, store.Get(3)); Assert.Same(money, store.Get(FontStore.StormPowerSlot));
    }

    /// <summary>한일 일반체로 글꼴을 다시 만들 때 두 캐시 표를 모두 비우고 현재 일반 굵기로 18개를 다시 만드는지 검사한다.</summary>
    [Fact]
    public void RebuildClearsBothTablesAndRecreatesRegularWeight()
    {
        var generated = new List<(string Face, int Height, int Weight, FontStyle Style)>();
        var store = new FontStore(_ => null, "Arial", (face, height, weight, style) =>
        {
            generated.Add((face, height, weight, style));
            return GumpFontFixture.PixelFont();
        });
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        BitmapFont original = store.Get(0, FontStyle.Normal);
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: true);
        _ = store.Get(0, FontStyle.Normal);
        int before = generated.Count;
        store.Rebuild("Galmuri");
        List<(string Face, int Height, int Weight, FontStyle Style)> rebuilt = generated.Skip(before).ToList();
        Assert.Equal(18, rebuilt.Count);
        Assert.All(rebuilt, item => Assert.Equal(FontStore.RegularWeight, item.Weight));
        Assert.Equal(1, rebuilt.Count(item => item.Face == "Courier New"));
        Assert.Equal(17, rebuilt.Count(item => item.Face == "Galmuri"));
        Assert.Equal("d/!1101-regular-Galmuri.normal.14.400.chfnt", store.CachePath(0));
        Assert.Equal("Galmuri", store.CurrentFace);
        // 원본 표도 함께 비웠으므로 일반 모드로 돌아가면 원본 글꼴을 새로 만든다.
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile);
        int beforeRestore = generated.Count;
        BitmapFont restored = store.Get(0, FontStyle.Normal);
        Assert.Equal(beforeRestore + 1, generated.Count);
        Assert.NotSame(original, restored);
        Assert.Equal(700, generated[^1].Weight);
    }

    /// <summary>외부 일반 갈무리11 파일은 굵은 파일보다 가늘고 일본어 'あ' 글리프를 가진다.</summary>
    [Fact]
    public void GalmuriRegularFileHasJapaneseGlyphAndDiffersFromBoldFile()
    {
        string regularPath = Path.Combine(AppContext.BaseDirectory, KoreanFontFamily.RegularFile.Replace('/', Path.DirectorySeparatorChar));
        string boldPath = Path.Combine(AppContext.BaseDirectory, KoreanFontFamily.BoldFile.Replace('/', Path.DirectorySeparatorChar));
        EmbeddedBitmapFont regular = Assert.IsType<EmbeddedBitmapFont>(EmbeddedBitmapFont.Load(regularPath));
        EmbeddedBitmapFont bold = Assert.IsType<EmbeddedBitmapFont>(EmbeddedBitmapFont.Load(boldPath));
        EmbeddedBitmapGlyph gaRegular = Assert.IsType<EmbeddedBitmapGlyph>(regular.Glyph('가'));
        EmbeddedBitmapGlyph gaBold = Assert.IsType<EmbeddedBitmapGlyph>(bold.Glyph('가'));
        int regularInk = gaRegular.Pixels.Count(pixel => pixel != 0);
        int boldInk = gaBold.Pixels.Count(pixel => pixel != 0);
        Assert.True(regularInk > 0);
        Assert.True(boldInk > regularInk, $"일반 {regularInk}픽셀, 굵은 {boldInk}픽셀");
        EmbeddedBitmapGlyph japanese = Assert.IsType<EmbeddedBitmapGlyph>(regular.Glyph('あ'));
        Assert.Equal(KoreanFontFamily.CellWidth, japanese.Advance);
        Assert.True(japanese.Pixels.Count(pixel => pixel != 0) > 0);
    }

    /// <summary>실제 Windows GDI에서 weight 400이 굵은 글꼴과 다른 라틴 글자를 만들고 FontStore가 400을 요청하는지 검사한다.</summary>
    [Fact]
    public void WindowsGdiRegularWeightIsUsedByRegularStore()
    {
        if (!OperatingSystem.IsWindows()) return;
        BitmapFont regular = WindowsBitmapFont.Generate("Arial", 14, FontStore.RegularWeight, FontStyle.Normal);
        BitmapFont bold = WindowsBitmapFont.Generate("Arial", 14, 700, FontStyle.Normal);
        Assert.True(regular.Measure("NetStorm"u8) > 0);
        Assert.True(bold.Measure("NetStorm"u8) > 0);
        int regularInk = Ink(regular, (byte)'A');
        int boldInk = Ink(bold, (byte)'A');
        Assert.True(regularInk > 0);
        Assert.True(regularInk < boldInk, $"GDI 일반 {regularInk}픽셀, 굵은 {boldInk}픽셀");
        // FontStore 일반 모드의 라틴 글꼴이 실제 GDI 400 결과와 같은 셰이프를 가진다.
        var store = new FontStore(_ => null, "Arial", WindowsBitmapFont.Generate);
        store.SetExtendedFace(KoreanFontFamily.Name, KoreanFontFamily.RegularFile, KoreanFontFamily.BoldFile, regularWeight: true);
        BitmapFont selected = store.Get(0, FontStyle.Bold);
        Assert.Equal(regular.Height(), selected.Height());
        Assert.Equal(regular.Ascent(), selected.Ascent());
        Assert.Equal(regular.Glyph((byte)'A').Shape!.Decode(0, 0).Indices, selected.Glyph((byte)'A').Shape!.Decode(0, 0).Indices);
        Assert.Equal(regular.Glyph((byte)'g').Shape!.Decode(0, 0).Indices, selected.Glyph((byte)'g').Shape!.Decode(0, 0).Indices);
        Assert.NotNull(selected.ExtendedGlyph('한'));
    }
}
