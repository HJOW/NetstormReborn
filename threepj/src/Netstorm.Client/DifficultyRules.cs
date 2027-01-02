using Netstorm.Core.Original;

// 게임 클라이언트(세션·메뉴·대전)의 네임스페이스다. 이 파일에는 DifficultyRules 형식이 있다.
namespace Netstorm.Client;

/// <summary>난이도 설정 해금 상태와 메뉴 표기·Tell 해석·결과 저장을 공유하는 클라이언트 규칙이다.</summary>
/// <remarks>2026-12-22 2.356에서 cpppj client/DifficultyUnlockPersistence.cpp의 계약을 옮겼다.
/// 게임 규칙 계산은 <see cref="AiDifficulty"/>에 두고 이 클래스는 설정 파일과 UI 문자열만 다룬다.</remarks>
public static class DifficultyRules
{
    /// <summary>메인 옵션 난이도 명령의 고정 접두이다.</summary>
    private const string DifficultyTargetPrefix = "patch1101.setdifficulty(";

    /// <summary>대본 이름이 원본 튜토리얼 Tutorial1~Tutorial6인지 본다. 대소문자는 가리지 않는다.</summary>
    /// <param name="name">미션 대본 이름이다. null이면 거짓이다.</param>
    /// <returns>튜토리얼이면 참이다.</returns>
    /// <remarks>2026-12-27 2.487에서 시작 스톰파워 가산을 튜토리얼에서 빼려고 추가했다.
    /// 미션 종류 값(missionType)은 스커미시와 사용자 맵도 "Tutorial"이라 이름으로 가린다.</remarks>
    public static bool IsTutorialMission(string? name) =>
        name is { Length: 9 } && name.StartsWith("tutorial", StringComparison.OrdinalIgnoreCase) && name[8] is >= '1' and <= '6';

    /// <summary>현재 설정에서 두 난이도 해금 키를 읽는다. 키가 없거나 0이면 잠금이다.</summary>
    /// <param name="config">현재 설정 인터페이스다.</param>
    /// <returns>아주 쉬움·아주 어려움 해금 상태다.</returns>
    /// <remarks>2026-12-22 CPP1493의 ReadDifficultyUnlocks 이식이다.</remarks>
    public static DifficultyUnlocks ReadUnlocks(ConfigInterface config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new(config.GetInt(AiDifficulty.VeryEasyUnlockedKey) != 0, config.GetInt(AiDifficulty.VeryHardUnlockedKey) != 0);
    }

    /// <summary>현재 설정의 난이도 값을 잠긴 양끝을 보통으로 해석한 단계로 돌려준다.</summary>
    /// <param name="config">현재 설정 인터페이스다.</param>
    /// <returns>현재 선택된 유효 난이도다.</returns>
    /// <remarks>2026-12-22 CPP1493의 AvailableDifficulty 연결이다.</remarks>
    public static AiDifficultyLevel CurrentDifficulty(ConfigInterface config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return AiDifficulty.AvailableDifficulty(AiDifficulty.FromValue(unchecked((uint)config.GetInt(AiDifficulty.DifficultyConfigKey))), ReadUnlocks(config));
    }

    /// <summary>현재 설정의 난이도 저장값을 해금 상태에 맞춰 돌려준다. 미션이 시작될 때 고정할 값이다.</summary>
    /// <param name="config">현재 설정 인터페이스다.</param>
    /// <returns>유효한 난이도 저장 정수다.</returns>
    /// <remarks>2026-12-22 CPP1493의 AvailableDifficultyValue 연결이다.</remarks>
    public static uint CurrentDifficultyValue(ConfigInterface config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return AiDifficulty.AvailableDifficultyValue(unchecked((uint)config.GetInt(AiDifficulty.DifficultyConfigKey)), ReadUnlocks(config));
    }

    /// <summary>양끝 난이도의 현재 언어 표시 문구를 돌려준다. 그 외 단계는 빈 문자열이다.</summary>
    /// <param name="level">난이도 단계다.</param>
    /// <param name="language">원문 언어 번호다.</param>
    /// <returns>표시 문구 또는 빈 문자열이다.</returns>
    /// <remarks>2026-12-22 CPP1493의 ExtremeDifficultyLabel을 여섯 언어로 옮겼다.</remarks>
    public static string ExtremeDifficultyLabel(AiDifficultyLevel level, uint language)
    {
        if (level is not (AiDifficultyLevel.VeryEasy or AiDifficultyLevel.VeryHard)) return "";
        bool easy = level == AiDifficultyLevel.VeryEasy;
        return language switch
        {
            2 => easy ? "Très facile" : "Très difficile",
            3 => easy ? "Sehr leicht" : "Sehr schwer",
            4 => easy ? "Muy fácil" : "Muy difícil",
            5 => easy ? "とても易しい" : "とても難しい",
            7 => easy ? "아주 쉬움" : "아주 어려움",
            _ => easy ? "Very Easy" : "Very Hard",
        };
    }

    /// <summary>메인 메뉴가 보내는 난이도 Tell을 정확한 형식과 1~5 값만 허용해 해석한다.</summary>
    /// <param name="target">Tell 대상 문자열이다.</param>
    /// <returns>유효한 난이도이면 그 단계, 아니면 null이다.</returns>
    /// <remarks>2026-12-22 CPP1493의 ParseDifficultyTarget 이식이다.
    /// 대소문자 무시 접두와 정확히 한 자리 숫자·닫는 괄호만 받는다.</remarks>
    public static AiDifficultyLevel? ParseDifficultyTarget(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.Length != DifficultyTargetPrefix.Length + 2 || !target.StartsWith(DifficultyTargetPrefix, StringComparison.OrdinalIgnoreCase)
            || target[^1] != ')') return null;
        char digit = target[DifficultyTargetPrefix.Length];
        return digit is >= '1' and <= '5' ? AiDifficulty.FromValue((uint)(digit - '0')) : null;
    }

    /// <summary>결과 섹션 이름을 확정 승패 분류로 바꾼다.</summary>
    /// <param name="section">미션 결과 섹션 이름이다.</param>
    /// <returns>확정 승리·패배 또는 그 밖의 결과다.</returns>
    /// <remarks>2026-12-22 CPP1493의 RecordDifficultyMissionResult 분류와 같다.
    /// 팀 전멸 창이 개인 사망 창보다 먼저 열릴 수 있어 둘 다 패배로 본다.</remarks>
    public static DifficultyMissionResult ClassifyResult(string section)
    {
        ArgumentNullException.ThrowIfNull(section);
        if (section.Equals("failed", StringComparison.OrdinalIgnoreCase) || section.Equals("goodteamdead", StringComparison.OrdinalIgnoreCase))
            return DifficultyMissionResult.Defeat;
        if (section.Equals("badteamdead", StringComparison.OrdinalIgnoreCase)) return DifficultyMissionResult.Victory;
        return DifficultyMissionResult.Other;
    }

    /// <summary>표시된 공식 캠페인 결과를 해금 설정에 반영한다.</summary>
    /// <param name="config">현재 설정 인터페이스다.</param>
    /// <param name="mission">실제 미션 식별자다.</param>
    /// <param name="startingDifficulty">미션 시작 때 고정한 난이도 저장값이다.</param>
    /// <param name="section">표시된 결과 섹션 이름이다.</param>
    /// <param name="shown">실제 결과 창이 만들어졌는지 여부다.</param>
    /// <param name="officialCampaign">공식 캠페인 결과인지 여부다.</param>
    /// <returns>새 해금 키를 하나 이상 저장했으면 참이다.</returns>
    /// <remarks>2026-12-22 CPP1493의 RecordDifficultyMissionResult 이식이다.
    /// 결과 창이 표시되지 않았거나 공식 캠페인이 아니면 아무것도 바꾸지 않는다.</remarks>
    public static bool RecordMissionResult(ConfigInterface config, string mission, uint startingDifficulty, string section,
        bool shown, bool officialCampaign)
    {
        ArgumentNullException.ThrowIfNull(config); ArgumentNullException.ThrowIfNull(mission); ArgumentNullException.ThrowIfNull(section);
        if (!shown || !officialCampaign) return false;
        DifficultyUnlocks before = ReadUnlocks(config);
        DifficultyMissionResult result = ClassifyResult(section);
        DifficultyUnlocks after = AiDifficulty.UpdateDifficultyUnlocks(before, mission, AiDifficulty.FromValue(startingDifficulty), result, true);
        if (!before.VeryEasy && after.VeryEasy) config.SetInt(AiDifficulty.VeryEasyUnlockedKey, 1);
        if (!before.VeryHard && after.VeryHard) config.SetInt(AiDifficulty.VeryHardUnlockedKey, 1);
        return before != after;
    }
}
