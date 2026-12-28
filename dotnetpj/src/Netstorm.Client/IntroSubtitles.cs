using System.Text.Json;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 네 판본이 함께 쓰는 인트로 번역 자막을 읽고 영상 아래 여백의 줄 위치를 정한다.
namespace Netstorm.Client;

/// <summary>한 대사의 표시 구간과 화면 글꼴용 줄이다.</summary>
/// <param name="StartFrame">자막이 나타나는 첫 영상 프레임이다. 0부터 센다.</param>
/// <param name="EndFrame">자막이 사라지는 프레임이다. 이 프레임에는 표시하지 않는다.</param>
/// <param name="Lines">위에서 아래 순서의 최대 두 줄이다. 글꼴 바이트이며 끝 표시가 없다.</param>
public sealed record IntroSubtitleCue(uint StartFrame, uint EndFrame, IReadOnlyList<byte[]> Lines);

/// <summary>한 줄을 그릴 왼쪽 위 화면 좌표다.</summary>
/// <param name="Text">그릴 글꼴 바이트다.</param>
/// <param name="Position">글자 칸의 왼쪽 위다.</param>
public sealed record IntroSubtitleLine(byte[] Text, ScreenPoint Position);

/// <summary>영어 대체 영상에 붙이는 한 언어의 자막이다.</summary>
/// <remarks>사용법은 <see cref="LanguageFor"/>로 자막이 필요한 언어인지 정하고 <see cref="Load"/>로 읽은 뒤, 화면에 나온 프레임마다 <see cref="At"/>과 <see cref="Layout"/>을 부르는 것이다.
/// 근거: assets/intro-subtitles.json과 elecpj의 intro-movie.js(EL-SUB-02). 2026-12-29 DN 2.494(DN-SUB)에서 추가했다.</remarks>
public sealed class IntroSubtitles
{
    /// <summary>실행 파일 폴더에서 본 공통 자막 파일의 위치다.</summary>
    public const string RelativeFile = "lang/intro-subtitles.json";
    /// <summary>자막을 붙이는 유일한 영상이다. 독일어판과 사용자 영상에는 붙이지 않는다.</summary>
    private const string EnglishMovie = "englishintro2x.smk";
    /// <summary>언어별 영상 이름의 공통 뒷부분이다.</summary>
    private const string MovieSuffix = "intro2x.smk";
    /// <summary>한 대사의 최대 줄 수다. 640×480의 80픽셀 여백에 들어가는 한도다.</summary>
    private const int MaximumLines = 2;
    /// <summary>표시 순서로 늘어놓은 대사다.</summary>
    private readonly IntroSubtitleCue[] _cues;

    /// <summary>읽은 대사를 보관한다.</summary>
    private IntroSubtitles(IntroSubtitleCue[] cues) => _cues = cues;

    /// <summary>모든 대사다. 검사와 진단에서 읽는다.</summary>
    public IReadOnlyList<IntroSubtitleCue> Cues => _cues;

    /// <summary>요청한 언어의 영상이 없어 영어 영상으로 바뀐 경우에만 자막 언어를 돌려준다.</summary>
    /// <param name="requested">설정의 introMovie 경로다.</param>
    /// <param name="selected"><see cref="RawIntroMenu.ResolveIntroMovie"/>가 고른 실제 경로다.</param>
    /// <returns>korean·japanese·french·spanish 가운데 하나이며 자막이 필요 없으면 null이다.</returns>
    public static string? LanguageFor(string requested, string selected)
    {
        ArgumentNullException.ThrowIfNull(requested); ArgumentNullException.ThrowIfNull(selected);
        if (FileName(selected) != EnglishMovie) return null;
        return FileName(requested) switch
        {
            "korean" + MovieSuffix => "korean",
            "japanese" + MovieSuffix => "japanese",
            "french" + MovieSuffix => "french",
            "spanish" + MovieSuffix => "spanish",
            _ => null,
        };
    }

    /// <summary>경로의 마지막 이름만 소문자로 꺼낸다. NUL 뒤는 설정 문자열이 아니다.</summary>
    private static string FileName(string path)
    {
        int nul = path.IndexOf('\0');
        string actual = nul >= 0 ? path[..nul] : path;
        return actual[(actual.LastIndexOfAny(['\\', '/']) + 1)..].ToLowerInvariant();
    }

    /// <summary>공통 JSON에서 한 언어의 대사만 읽는다.</summary>
    /// <param name="json">UTF-8 JSON 배열이다.</param>
    /// <param name="language">읽을 언어 이름이다.</param>
    /// <returns>프레임 순서로 정리된 자막이다.</returns>
    /// <exception cref="InvalidDataException">구간이 겹치거나 비었거나 줄 수가 한도를 넘은 자료다.</exception>
    public static IntroSubtitles Load(ReadOnlyMemory<byte> json, string language)
    {
        ArgumentNullException.ThrowIfNull(language);
        // 편집기가 붙인 UTF-8 표식은 자료가 아니다.
        if (json.Span.StartsWith<byte>([0xef, 0xbb, 0xbf])) json = json[3..];
        using var document = JsonDocument.Parse(json);
        var cues = new List<IntroSubtitleCue>();
        uint previous = 0;
        // 자료의 순서가 곧 표시 순서다. 뒤 대사가 앞 대사를 가리는 자료는 거부한다.
        foreach (JsonElement item in document.RootElement.EnumerateArray())
        {
            uint start = item.GetProperty("startFrame").GetUInt32(), end = item.GetProperty("endFrame").GetUInt32();
            string text = item.GetProperty(language).GetString() ?? string.Empty;
            string[] lines = text.Split('\n');
            if (start < previous || end <= start || text.Length == 0 || lines.Length > MaximumLines) throw new InvalidDataException("인트로 자막 자료 오류: " + start);
            cues.Add(new(start, end, Array.ConvertAll(lines, ExtendedText.EncodeDisplayText)));
            previous = end;
        }
        return new([.. cues]);
    }

    /// <summary>화면에 나온 영상 프레임의 대사를 찾는다.</summary>
    /// <param name="frame">현재 표시 버퍼의 프레임 번호다.</param>
    /// <returns>대사가 없는 프레임이면 null이다.</returns>
    public IntroSubtitleCue? At(uint frame)
    {
        // 17개뿐이라 앞에서부터 찾는다.
        foreach (IntroSubtitleCue cue in _cues) if (cue.StartFrame <= frame && frame < cue.EndFrame) return cue;
        return null;
    }

    /// <summary>영상 바로 아래 검은 여백의 가운데에 줄을 놓는다.</summary>
    /// <param name="cue">표시할 대사다.</param>
    /// <param name="margin">영상 아래쪽 끝부터 화면 끝까지의 여백이다.</param>
    /// <param name="font">그릴 글꼴이다.</param>
    /// <returns>줄마다의 위치다. 여백이 글자보다 낮아 놓을 수 없으면 비어 있다.</returns>
    public static IReadOnlyList<IntroSubtitleLine> Layout(IntroSubtitleCue cue, ScreenRect margin, BitmapFont font)
    {
        ArgumentNullException.ThrowIfNull(cue); ArgumentNullException.ThrowIfNull(font);
        int height = font.Height(), room = margin.Bottom - margin.Top, count = cue.Lines.Count;
        if (height < 1 || room < height * count) return [];
        // 줄 사이를 글자 높이의 1/4만큼 띄우되 좁은 여백에서는 남는 만큼만 쓴다.
        int gap = count > 1 ? Math.Min(height / 4, (room - height * count) / (count - 1)) : 0;
        int top = margin.Top + (room - height * count - gap * (count - 1)) / 2;
        var lines = new List<IntroSubtitleLine>(count);
        // 줄마다 폭을 재서 좌우 가운데에 맞춘다.
        for (int index = 0; index < count; index++)
        {
            byte[] text = cue.Lines[index];
            lines.Add(new(text, new(margin.Left + (margin.Right - margin.Left - font.Measure(text)) / 2, top + index * (height + gap))));
        }
        return lines;
    }
}
