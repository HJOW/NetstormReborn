using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 공통 자막 자료와 실제 글꼴·영상 표면의 결과를 검사한다. 2026-12-29 DN 2.494(DN-SUB)에서 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>영어 대체 영상의 번역 자막이 구간·위치·언어 규칙을 지키는지 검사한다.</summary>
public sealed class IntroSubtitlesTests
{
    /// <summary>자막이 있는 네 언어다.</summary>
    private static readonly string[] Languages = ["korean", "japanese", "french", "spanish"];

    /// <summary>저장소의 공통 자막 자료를 읽는다.</summary>
    private static IntroSubtitles Shared(string language) => IntroSubtitles.Load(File.ReadAllBytes(Path.Combine(OriginalInputs.Repository, "assets", "intro-subtitles.json")), language);

    /// <summary>제품과 같은 캐시·생성기·확장 글꼴을 쓰는 언어별 글꼴 저장소다.</summary>
    private static FontStore Fonts(string language)
    {
        var files = new HostStartupScene(OriginalInputs.Patch).Files;
        var store = new FontStore(files.TryReadAllBytes, "Arial", WindowsBitmapFont.Generate, WindowsBitmapFont.DrawOutlineGlyph, WindowsBitmapFont.GenerateWestern);
        string fonts = Path.Combine(OriginalInputs.Repository, "fonts");
        if (language == "korean") store.SetExtendedFace(KoreanFontFamily.Name, Path.Combine(fonts, Path.GetFileName(KoreanFontFamily.RegularFile)), Path.Combine(fonts, Path.GetFileName(KoreanFontFamily.BoldFile)), regularWeight: true);
        if (language == "japanese") store.SetExtendedFace(JapaneseFontFamily.Name, Path.Combine(fonts, "NotoSansJP-VariableFont_wght.ttf"), regularWeight: true);
        return store;
    }

    /// <summary>유럽 언어 글자마다 다른 폭을 쓴다. 한국어 Windows의 ANSI 폭 함수는 모두 같은 값을 돌려줘 "maîtrise"가 벌어졌다.</summary>
    [Fact]
    public void WesternLettersKeepTheirOwnWidth()
    {
        if (!OperatingSystem.IsWindows()) return;
        BitmapFont font = Fonts("french").Subtitle();
        // î(0xee)는 i만큼 좁고 é(0xe9)는 e와 폭이 같다.
        Assert.True(font.Measure([0xee]) < font.Measure([0xe9]));
        Assert.Equal(font.Measure("e"u8.ToArray()), font.Measure([0xe9]));
        Assert.InRange(font.Measure([0xee]) - font.Measure("i"u8.ToArray()), 0, 4);
    }

    /// <summary>영어 영상으로 바뀐 네 언어만 자막을 쓴다.</summary>
    [Fact]
    public void OnlyFourReplacedLanguagesUseSubtitles()
    {
        // 폴더와 대소문자에 관계없이 파일 이름만 본다.
        foreach (string language in Languages) Assert.Equal(language, IntroSubtitles.LanguageFor("C:\\NS/MOVIE\\" + language + "Intro2x.SMK\0x", "movie/englishintro2x.smk"));
        Assert.Null(IntroSubtitles.LanguageFor("MOVIE/englishintro2x.smk", "MOVIE/englishintro2x.smk"));
        Assert.Null(IntroSubtitles.LanguageFor("MOVIE/germanintro2x.smk", "MOVIE/germanintro2x.smk"));
        Assert.Null(IntroSubtitles.LanguageFor("MOVIE/koreanintro2x.smk", "MOVIE/koreanintro2x.smk"));
        Assert.Null(IntroSubtitles.LanguageFor("MOVIE/custom.smk", "MOVIE/englishintro2x.smk"));
        Assert.Null(IntroSubtitles.LanguageFor("", ""));
    }

    /// <summary>네 언어의 구간이 같고 시작은 포함, 끝은 제외한다.</summary>
    [Fact]
    public void SharedCuesUseHalfOpenFrameRanges()
    {
        // 언어마다 같은 17개 구간을 확인한다.
        foreach (string language in Languages)
        {
            IntroSubtitles subtitles = Shared(language); Assert.Equal(17, subtitles.Cues.Count);
            Assert.Null(subtitles.At(11)); Assert.Same(subtitles.Cues[0], subtitles.At(12)); Assert.Same(subtitles.Cues[0], subtitles.At(48)); Assert.Null(subtitles.At(49));
            // 끝과 다음 시작이 붙은 자리에서는 빈 프레임 없이 바뀐다.
            Assert.Same(subtitles.Cues[1], subtitles.At(91)); Assert.Same(subtitles.Cues[2], subtitles.At(92));
            Assert.Null(subtitles.At(1889));
        }
        Assert.Equal("다들 피해!", ExtendedText.DecodeDisplayText(Shared("korean").Cues[7].Lines[0]));
    }

    /// <summary>겹친 구간·세 줄·빈 문장은 자료 오류로 거부한다.</summary>
    [Fact]
    public void BrokenDataIsRejected()
    {
        static void Reject(string json) => Assert.Throws<InvalidDataException>(() => IntroSubtitles.Load(Encoding.UTF8.GetBytes(json), "korean"));
        Reject("""[{"startFrame":5,"endFrame":9,"korean":"a"},{"startFrame":8,"endFrame":12,"korean":"b"}]""");
        Reject("""[{"startFrame":5,"endFrame":5,"korean":"a"}]""");
        Reject("""[{"startFrame":5,"endFrame":9,"korean":"a\nb\nc"}]""");
        Reject("""[{"startFrame":5,"endFrame":9,"korean":""}]""");
        Assert.Throws<KeyNotFoundException>(() => IntroSubtitles.Load("""[{"startFrame":5,"endFrame":9,"korean":"a"}]"""u8.ToArray(), "french"));
    }

    /// <summary>가장 좁은 640×480에서도 모든 줄이 실제 글꼴로 좌우와 80픽셀 여백 안에 들어간다.</summary>
    [Fact]
    public void EveryLineFitsSmallestScreenWithRealFonts()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows 글꼴 생성기가 필요하다");
        // 언어마다 실제 자막 글꼴의 폭을 잰다.
        foreach (string language in Languages)
        {
            BitmapFont font = Fonts(language).Subtitle();
            // 대사마다 줄 수·겹침·가운데 정렬을 함께 본다.
            foreach (IntroSubtitleCue cue in Shared(language).Cues)
            {
                var lines = IntroSubtitles.Layout(cue, new(0, 400, 640, 480), font); Assert.Equal(cue.Lines.Count, lines.Count);
                Assert.True(lines[0].Position.Y >= 404 && lines[^1].Position.Y + font.Height() <= 476, language + cue.StartFrame);
                if (lines.Count == 2) Assert.True(lines[1].Position.Y >= lines[0].Position.Y + font.Height());
                // 양쪽 여유가 1픽셀 안에서 같아야 가운데다.
                foreach (IntroSubtitleLine line in lines)
                {
                    int left = line.Position.X, right = 640 - left - font.Measure(line.Text);
                    Assert.True(left >= 16 && right >= 16, language + cue.StartFrame + " " + left + "/" + right); Assert.InRange(right - left, 0, 1);
                }
            }
        }
    }

    /// <summary>실제 영상 표면에서 자막이 구간 안에만 나오고 영상 픽셀을 덮지 않는다.</summary>
    [Fact]
    public void MovieDrawsAndClearsSubtitleBelowPicture()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows 영상 디코더와 글꼴 생성기가 필요하다");
        uint milliseconds = 0; byte[] pixels = new byte[640 * 480];
        var tree = new GumpButtonTree(640, 480, GumpBackgroundTestAssets.Assets(), 82, 0, new(9, 243, 57), Fonts("korean"), new() { Now = () => milliseconds / 1000.0, Poll = _ => default, Sound = () => { }, Redraw = (_, _) => { }, HandleBase = (_, _, _, _) => 0 });
        using var movies = new HostMovieControls(tree, new()
        {
            Now = () => milliseconds / 1000.0, Milliseconds = () => milliseconds, Audio = false, Changed = () => { }, ClearAndPresent = () => { }, Invalidate = (_, _) => { },
            Devices = new()
            {
                CapturePalette = _ => { }, ApplyPalette = _ => { }, ShutdownSound = () => { }, MuteSound = () => { }, UnmuteSound = () => { }, SoundEnabled = () => false,
                PauseUpdates = _ => { }, PauseGame = _ => { }, ShowCursor = _ => { }, RefreshCursor = () => { }, Redraw = _ => { }, Clear = (_, _) => { }, Black = () => 0,
            },
        });
        string media = Path.Combine(OriginalInputs.Repository, "cpppj", "assets", "MOVIE", "englishintro2x.smk");
        Assert.True(movies.Open(media, Shared("korean"))); uint token = movies.Snapshot().Current;
        // 화면 전체를 지우지 않고 같은 표면에 계속 그려 앞 자막이 남는지 본다.
        int Margin(uint frame)
        {
            // 원하는 번호가 표시 버퍼에 올 때까지 실제 디코더를 진행한다.
            while (movies.Snapshot().BufferFrame is not { } shown || shown < frame) { milliseconds += 100; tree.Frame.Idle(); }
            Assert.Equal(frame, movies.Snapshot().BufferFrame);
            var state = new GumpDrawState(); GumpDraw.SetGumpDrawClip(state, new(0, 0, 640, 480));
            Assert.True(tree.ExternalDrawing.TryDraw(token, new GumpPixelTarget(pixels, 640, 480, state), new(), null!));
            // 영상 640×320은 위 80픽셀 아래에서 원래 바이트 그대로다.
            Assert.True(movies.CurrentPixels.Span.SequenceEqual(pixels.AsSpan(80 * 640, 320 * 640)));
            Assert.All(pixels.AsSpan(400 * 640).ToArray().Distinct(), color => Assert.Contains(color, new byte[] { 0, 255 }));
            return pixels.AsSpan(400 * 640).ToArray().Count(color => color == 255);
        }
        Assert.Equal(0, Margin(11)); int first = Margin(12); Assert.True(first > 100); Assert.Single(movies.SubtitleLines); Assert.Equal(first, Margin(48)); Assert.Equal(0, Margin(49)); Assert.Empty(movies.SubtitleLines);
        Assert.True(Margin(92) > 100); Assert.Equal(2, movies.SubtitleLines.Count);
        // 다시 열 때 자막을 주지 않으면 이전 재생의 자막이 따라오지 않는다.
        movies.Close(); Assert.True(movies.Open(media)); token = movies.Snapshot().Current; Assert.Equal(0, Margin(12)); Assert.Empty(movies.SubtitleLines);
    }
}
