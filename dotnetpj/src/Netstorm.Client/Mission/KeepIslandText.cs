using System.Globalization;
using System.Text;

// 21차 캠페인 "Twisted Tide"의 화면 문구를 언어별 대본의 틀로 만든다.
namespace Netstorm.Client.Mission;

/// <summary>화면 표시에 쓰는 진행 상태다. 값이 같으면 다시 그리지 않는다.</summary>
/// <param name="Phase">현재 단계다.</param>
/// <param name="Wave">1부터 센 웨이브 번호다.</param>
/// <param name="Waves">전체 웨이브 수다. 무한 모드는 0이다.</param>
/// <param name="Countdown">올림한 남은 초다.</param>
/// <param name="Remaining">남은 적의 수다.</param>
public readonly record struct KeepIslandStatus(KeepIslandPhase Phase, int Wave, int Waves, int Countdown, int Remaining);

/// <summary>위쪽 표시 줄, 승패 창의 실적, 스테이지 목록의 무한 모드 행이다.</summary>
/// <remarks>틀은 언어별 목록 대본 KeepIsland.언어에서 읽고 %1·%2를 채운다. 본보기는 webpj의 core/keep-island-text.js다. 2026-12-29 DN 2.495(DN-KYIS-03)에서 추가했다.</remarks>
public static class KeepIslandText
{
    /// <summary>Game 메뉴의 "다음 웨이브 바로 시작"이 보내는 Tell 대상이다.</summary>
    public const string NextWaveTarget = "Patch1101.KeepIslandNextWave";
    /// <summary>Game 메뉴 문구의 키다.</summary>
    public const string NextWaveKey = "textNextWave";

    /// <summary>유닛 메뉴의 업그레이드 행이 보내는 Tell 대상의 이름이다. 뒤에 괄호로 SID를 붙인다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    private const string UpgradeTarget = "Patch1101.KeepIslandUpgrade";

    /// <summary>유닛 메뉴의 업그레이드 행을 만든다. 글은 워크샾의 업그레이드 행과 같은 원본 문구를 메뉴를 여는 쪽이 만든다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    /// <param name="sid">메뉴를 연 유닛이다.</param>
    /// <param name="state">현재 상태다. 대상이 아니면 null이다.</param>
    /// <returns>가격, 돈이 충분한지, Tell 대상이다. 지금 올릴 수 없으면(최대 레벨·진행 중·대상 아님) null이라 행이 없다.</returns>
    public static (int Cost, bool Affordable, string Target)? UpgradeItem(int sid, KeepIslandUpgradeState? state) =>
        state is { Reason: KeepIslandUpgradeReason.Ready or KeepIslandUpgradeReason.Money } current
            ? (current.Cost, current.Reason == KeepIslandUpgradeReason.Ready, UpgradeTarget + "(" + Number(sid) + ")") : null;

    /// <summary>Tell 대상에서 업그레이드할 유닛의 SID를 읽는다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    /// <returns>다른 대상이면 null이다.</returns>
    public static int? UpgradeSid(string target) => target.StartsWith(UpgradeTarget + "(", StringComparison.OrdinalIgnoreCase) && target.EndsWith(')')
        && ushort.TryParse(target.AsSpan(UpgradeTarget.Length + 1, target.Length - UpgradeTarget.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out ushort sid) ? sid : null;

    /// <summary>목록 대본의 머리에서 문구 틀을 읽는다.</summary>
    /// <param name="script">UTF-8 대본이다. null이면 빈 표를 돌려준다.</param>
    /// <returns>키와 따옴표 안의 글이다. 첫 섹션 뒤는 읽지 않는다.</returns>
    public static IReadOnlyDictionary<string, string> Read(byte[]? script)
    {
        var texts = new Dictionary<string, string>(StringComparer.Ordinal); if (script is null) return texts;
        // `키 = "글"` 줄만 모은다.
        foreach (string line in Encoding.UTF8.GetString(script).TrimStart('\ufeff').Split('\n'))
        {
            string text = line.Trim(); if (text.StartsWith('[')) break;
            int equal = text.IndexOf('='); if (equal <= 0) continue;
            texts[text[..equal].TrimEnd()] = text[(equal + 1)..].Trim().Trim('"');
        }
        return texts;
    }

    /// <summary>표시할 두 줄을 만든다.</summary>
    /// <param name="status">현재 상태다.</param>
    /// <param name="text">문구 틀을 키로 읽는 함수다.</param>
    /// <returns>승패가 난 뒤에는 빈 문자열이다.</returns>
    public static string Status(KeepIslandStatus status, Func<string, string> text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (status.Phase is KeepIslandPhase.Won or KeepIslandPhase.Lost) return string.Empty;
        string second = status.Phase == KeepIslandPhase.Countdown ? Fill(text("textCountdown"), KeepIslandWaves.Clock(status.Countdown)) : Fill(text("textEnemies"), Number(status.Remaining));
        if (status.Waves == 0) return Fill(text("textWaveEndless"), Number(status.Wave)) + "\n" + second; // 무한 모드는 전체 수가 없다.
        return Fill(text("textWave"), Number(Math.Min(status.Wave, status.Waves)), Number(status.Waves)) + "\n" + second;
    }

    /// <summary>승패 창 본문에 이번 판의 실적을 넣는다.</summary>
    /// <param name="body">대본의 본문이다.</param>
    /// <param name="waves">이번 판의 진행이다. 없으면 본문을 그대로 돌려준다.</param>
    /// <param name="section">대본의 구역 이름이다. 승리와 패배가 아니면 본문을 그대로 돌려준다.</param>
    /// <param name="text">목록 대본의 문구 틀을 키로 읽는 함수다.</param>
    /// <param name="best">무한 모드의 최고 웨이브다. 무한 모드가 아니면 0이다.</param>
    /// <remarks>승리 창은 플레이 시간과 파괴한 적 수를 채우고 그 아래에 스톰파워를 더한다. 패배 창은 대본에 실적 줄이 없으므로 단추 앞에 시간·적·스톰파워·웨이브를 넣는다.
    /// 여섯 스테이지의 대본은 고치지 않았다. 본보기는 webpj의 fillKeepIslandResult다. 2027-01-01 DN 2.524(DN-KYIS-18)에서 패배 창과 스톰파워를 더했다.</remarks>
    public static string Result(string body, KeepIslandWaves? waves, string section, Func<string, string> text, int best = 0)
    {
        ArgumentNullException.ThrowIfNull(body); ArgumentNullException.ThrowIfNull(section); ArgumentNullException.ThrowIfNull(text);
        if (waves is null) return body;
        string clock = KeepIslandWaves.Clock(waves.Elapsed), money = Fill(text("textMoney"), (waves.Money ?? 0).ToString(CultureInfo.InvariantCulture));
        if (section.Equals("Succeeded", StringComparison.OrdinalIgnoreCase))
            return body.Replace("%KEEP_TIME%", clock, StringComparison.Ordinal).Replace("%KEEP_KILLS%", Number(waves.Kills) + "<br>\n" + money, StringComparison.Ordinal);
        if (!section.Equals("Failed", StringComparison.OrdinalIgnoreCase)) return body;
        int button = body.IndexOf("$Button=", StringComparison.Ordinal); if (button < 0) return body;
        List<string> lines = [Fill(text("textPlayTime"), clock), Fill(text("textKills"), Number(waves.Kills)), money, Fill(text("textReached"), Number(waves.Wave + 1))];
        if (best > 0) lines.Add(Fill(text("textBest"), Number(best)));
        return body.Insert(button, "<p>\n" + string.Join("<br>\n", lines) + "\n");
    }

    /// <summary>스테이지 목록의 마지막 스테이지 아래에 무한 모드 행을 넣는다.</summary>
    /// <param name="body">목록 대본의 본문이다.</param>
    /// <param name="text">목록 대본의 문구 틀을 키로 읽는 함수다.</param>
    /// <param name="open">고를 수 있는지다.</param>
    /// <param name="best">지금까지의 최고 웨이브다. 없으면 0이다.</param>
    /// <returns>목록 행이 없거나 이미 넣었거나 문구가 없으면 본문 그대로다.</returns>
    /// <remarks>승리가 없으므로 완료 표시 대신 최고 웨이브를 이름 옆에 보인다. 본보기는 webpj의 addKeepIslandEndless다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</remarks>
    public static string AddEndless(string body, Func<string, string> text, bool open, int best)
    {
        ArgumentNullException.ThrowIfNull(body); ArgumentNullException.ThrowIfNull(text);
        string entry = ",MissionBegin," + KeepIslandStages.EndlessName + ",", label = best > 0 ? Fill(text("textEndlessBest"), Number(best)) : text("textEndless");
        int last = body.LastIndexOf("$Checked=", StringComparison.Ordinal); if (last < 0 || label.Length == 0 || body.Contains(entry, StringComparison.Ordinal)) return body;
        int end = body.IndexOf('\n', last); string row = "$Checked=" + label + entry + "0," + (open ? "1" : "0") + "\n";
        return end < 0 ? body + "\n" + row : body.Insert(end + 1, row);
    }

    /// <summary>틀의 %1, %2를 차례로 채운다.</summary>
    private static string Fill(string template, params string[] values)
    {
        // 번호마다 같은 자리의 값으로 바꾼다.
        for (int index = 0; index < values.Length; index++) template = template.Replace("%" + Number(index + 1), values[index], StringComparison.Ordinal);
        return template;
    }

    /// <summary>문화권에 관계없이 숫자를 적는다.</summary>
    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
