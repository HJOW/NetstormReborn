using System.Text;
using System.Text.RegularExpressions;

// 게임 파일을 읽고 해석하는 네임스페이스다. 이 파일에는 RetiredSiteText 형식이 있다.
namespace Netstorm.Assets;

/// <summary>
/// 접속할 수 없게 된 NetstormHQ 안내를 도움말·팁·기술 지원 글에서 걷어 내고 새 지원 주소를 넣는다.
/// </summary>
/// <remarks>
/// 사용법은 <see cref="GameFileSystem"/>이 읽은 도움말·안내 파일 바이트를 <see cref="Apply"/>에 넘기는 것이다. 원본 파일은 바꾸지 않는다.
/// 원문(Windows-1252)과 번역본(UTF-8)을 한 규칙으로 다루려고 바이트를 Latin-1 글자로 1:1 대응시켜 고친 뒤 되돌린다.
/// AGENTS의 NetstormHQ 삭제·기술 지원 주소 요구에 따라 2026-12-23 DN 2.401(DN-HQ-1)에서 추가했다. 팁은 2.510부터 바꾸지 않고 지운다.
/// </remarks>
public static partial class RetiredSiteText
{
    /// <summary>기술 지원과 업데이트를 안내하는 새 주소다.</summary>
    public const string SupportUrl = "https://github.com/HJOW/NetstormReborn";

    /// <summary>좁은 안내 창에서 잘리지 않도록 두 줄로 나눈 새 주소다. 태그를 빼면 <see cref="SupportUrl"/>과 같다.</summary>
    private const string WrappedUrl = "https://github.com/<br>HJOW/NetstormReborn";

    /// <summary>바꿀 대상 파일(도움말·안내·미션 도움말)의 정규화 경로다. 언어는 확장자다.</summary>
    [GeneratedRegex("^d/(?:help|tell|guide[a-z0-9]*)\\.([a-z]+)$", RegexOptions.IgnoreCase)]
    private static partial Regex TargetPath();

    /// <summary>줄바꿈까지 포함한 팁 한 줄이다. 1번은 머리말, 2번은 번호, 3번은 본문, 4번은 줄바꿈이다.</summary>
    /// <remarks>2026-12-30 DN 2.510에서 옛 사이트를 말하는 팁만 고르던 것을 모든 팁으로 넓혔다. 뒤 번호를 당겨야 하기 때문이다.</remarks>
    [GeneratedRegex("^(tip)([0-9]{1,4})=\"([^\r\n]*)\"[ \t]*(\r?\n|\\z)", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex Tip();

    /// <summary>패치 제작자 사이트 목록 한 줄과 바로 뒤의 줄바꿈 태그다.</summary>
    [GeneratedRegex("^[ \t]*<a href=\"http://te\\.netstormhq\\.com[^\"]*\">[^\r\n]*</a>[ \t]*\r?\n(?:<br>[ \t]*\r?\n)?", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex PatchSiteItem();

    /// <summary>도움말 목차의 옛 사이트 항목(글이 *로 시작)이다.</summary>
    [GeneratedRegex("<a href=\"http://(?:www\\.)?netstormhq\\.com[^\"]*\">\\*[^\r\n]*?</a>", RegexOptions.IgnoreCase)]
    private static partial Regex SiteItem();

    /// <summary>문장 안의 옛 사이트 링크다. 1번 묶음이 보이는 글이다.</summary>
    [GeneratedRegex("<a href=\"http://(?:[a-z]+\\.)?netstormhq\\.com[^\"]*\">(.*?)</a>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex SiteLink();

    /// <summary>안내 파일의 [TechSupport] 절이다. 1번은 머리와 제목 줄, 2번은 다음 절 앞이나 파일 끝까지의 본문이다.</summary>
    /// <remarks>2026-12-26 DN 2.475(DN-CP1579-1-02)에서 cpppj 1579처럼 뒤에 다른 절이 없는 경우도 바꾸도록 고쳤다.</remarks>
    [GeneratedRegex("(^\\[TechSupport\\][ \t]*\r?\n<h2>[^\r\n]*\r?\n)((?:(?!\\[)[^\n]*\n)*(?:(?!\\[)[^\n]+\\z)?)", RegexOptions.Multiline)]
    private static partial Regex TechSupport();

    /// <summary>도움말·안내 파일이면 옛 사이트 안내를 바꾼 바이트를, 아니면 받은 바이트를 그대로 돌려준다.</summary>
    /// <param name="path">정규화한 논리 경로다(예: d/help.english).</param>
    /// <param name="data">읽은 파일 바이트다.</param>
    /// <returns>바뀐 것이 없으면 <paramref name="data"/> 그대로다.</returns>
    public static byte[] Apply(string path, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(data);
        Match target = TargetPath().Match(path);
        if (!target.Success) return data;
        string text = Encoding.Latin1.GetString(data);
        string language = target.Groups[1].Value.ToLowerInvariant();
        string changed = Rewrite(text, language);
        return ReferenceEquals(changed, text) || changed == text ? data : Encoding.Latin1.GetBytes(changed);
    }

    /// <summary>Latin-1로 펼친 본문에 팁·목차·링크·기술 지원 순서의 바꾸기를 적용한다.</summary>
    /// <param name="text">바이트를 1:1 글자로 펼친 본문이다.</param>
    /// <param name="language">파일 확장자인 언어 이름이다.</param>
    private static string Rewrite(string text, string language)
    {
        if (text.Contains("netstormhq", StringComparison.OrdinalIgnoreCase))
        {
            text = RemoveSiteTips(text);
            text = PatchSiteItem().Replace(text, "");
            text = SiteItem().Replace(text, "<a href=\"" + SupportUrl + "\">* NetstormReborn (" + SupportUrl + ")</a>");
            text = SiteLink().Replace(text, match => LinkText(match.Groups[1].Value));
        }

        if (text.Contains("[TechSupport]", StringComparison.Ordinal))
        {
            string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            text = TechSupport().Replace(text, match => match.Groups[1].Value
                + "<p>{Text}" + newline + Latin1(SupportSentence(language)) + newline + "<p>" + newline + newline + newline);
        }

        return text;
    }

    /// <summary>링크의 보이는 글이 옛 주소면 지우고, 옛 사이트 이름이면 새 주소로, 그 밖의 말이면 말만 남긴다.</summary>
    /// <param name="shown">링크 안의 글이다.</param>
    private static string LinkText(string shown)
    {
        if (shown.Contains("netstormhq.com", StringComparison.OrdinalIgnoreCase)) return "";
        return shown.Contains("netstorm", StringComparison.OrdinalIgnoreCase) ? SupportUrl : shown;
    }

    /// <summary>옛 사이트 방문을 권하던 팁을 줄째 지우고 뒤 번호를 하나씩 당긴다.</summary>
    /// <param name="text">Latin-1로 펼친 안내 본문이다.</param>
    /// <returns>지울 팁이 없으면 받은 본문과 같다. 이미 고친 본문에 다시 써도 바뀌지 않는다.</returns>
    /// <remarks>
    /// 번호 0이 비면 첫 실행부터 "더 이상 팁이 없습니다!"가 나오므로 뒤 팁을 당긴다. 번호를 처음으로 되돌리는 마지막 팁은 옛 번호에도 남긴다.
    /// 이전 판본이 저장한 그 번호로 시작해도 되돌리기가 실행되게 하기 위해서다. 근거: cpppj RetiredSiteText.cpp의 RemoveSiteTips(CP1593).
    /// 2026-12-30 DN 2.510(DN-TIP-1)에서 업데이트·기술 지원 팁을 지워 달라는 사용자 요청으로 추가했다. 그 전에는 새 지원 주소 문장으로 바꿨다.
    /// </remarks>
    private static string RemoveSiteTips(string text)
    {
        int removed = 0; // 지금까지 지운 팁 수다.
        return Tip().Replace(text, match =>
        {
            string body = match.Groups[3].Value, ending = match.Groups[4].Value;
            int number = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            bool site = body.Contains("netstormhq", StringComparison.OrdinalIgnoreCase), command = body.Contains("<$", StringComparison.Ordinal);
            if (site && !command) { removed++; return ""; }
            if (!site && removed == 0) return match.Value; // 바뀌지 않는 줄은 원래 글자를 지킨다.
            if (site) body = LastTipText(body);
            // 팁 번호 value와 본문, 줄 끝을 합쳐 팁 한 줄을 다시 만든다.
            string Write(int value) => match.Groups[1].Value + value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "=\"" + body + "\"" + ending;
            return Write(number - removed) + (removed != 0 && command ? (ending.Length == 0 ? "\n" : "") + Write(number) : "");
        });
    }

    /// <summary>마지막 팁(번호를 0으로 되돌리는 팁)에서 옛 사이트 안내를 지우고 첫 느낌표까지와 명령만 남긴다.</summary>
    /// <param name="body">되돌리기 명령이 든 원래 팁 본문이다.</param>
    private static string LastTipText(string body)
    {
        int command = body.IndexOf("<$", StringComparison.Ordinal);
        // 일본어는 전각 느낌표(UTF-8 3바이트)를 쓴다.
        string wide = Latin1("！");
        int half = body.IndexOf('!', StringComparison.Ordinal), full = body.IndexOf(wide, StringComparison.Ordinal);
        int end = half >= 0 && (full < 0 || half < full) ? half + 1 : full >= 0 ? full + wide.Length : 0;
        return body[..end] + body[command..];
    }

    /// <summary>언어별 기술 지원 안내 한 문장이다. 모르는 언어는 영어다.</summary>
    /// <param name="language">파일 확장자인 언어 이름이다.</param>
    public static string SupportSentence(string language) => language switch
    {
        "korean" => "업데이트와 기술 지원:<br>" + WrappedUrl,
        "japanese" => "アップデートとサポート:<br>" + WrappedUrl,
        "german" => "Updates und Unterstützung:<br>" + WrappedUrl,
        "french" => "Mises à jour et assistance :<br>" + WrappedUrl,
        "spanish" => "Actualizaciones y asistencia:<br>" + WrappedUrl,
        _ => "For updates and technical support:<br>" + WrappedUrl,
    };

    /// <summary>삽입할 문장을 UTF-8 바이트의 Latin-1 표현으로 바꾼다. 영어 문장은 그대로다.</summary>
    /// <param name="value">삽입할 문장이다.</param>
    private static string Latin1(string value) => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(value));
}
