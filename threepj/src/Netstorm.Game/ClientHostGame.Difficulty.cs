using Netstorm.Core.Original;

// 미션·스커미시의 난이도 설정과 간헐천 기본 자원량 연결을 담는 Game 부분이다.
namespace Netstorm.Client.Host;

/// <summary>현재 미션 문맥에서만 설정 난이도로 간헐천 기본량을 조정한다.</summary>
/// <remarks>2026-12-22 2.356에서 CPP1493의 UberGump::MissionGeyserCapacity를 옮겼다.
/// 데모·편집/Test Battle·LAN/메타처럼 일반 미션 문맥이 아니면 원래 전투 옵션 값을 유지한다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>전투 옵션의 기본 간헐천 자원량을 현재 설정 난이도와 미션 범위에 맞춰 돌려준다.</summary>
    /// <param name="original">전투 옵션에서 읽은 원래 자원량이다.</param>
    /// <returns>조정된 간헐천 자원량이다.</returns>
    private int NativeDifficultyGeyserCapacity(int original)
    {
        if (_startup is null) return original;
        var runtime = CurrentMissionGuide;
        var script = CurrentMissionScript;
        bool mission = runtime is not null && script is not null && _gameplay.World.MissionPost && _gameplay.World.Editor == 0
            && runtime.Gate.Demo == 0 && runtime.Mode == 0;
        AiDifficultyLevel level = DifficultyRules.CurrentDifficulty(_startup.Configuration);
        return AiDifficulty.DifficultyGeyserCapacity(original, level, mission);
    }

    /// <summary>아주 쉬움·쉬움에서 로컬 플레이어의 시작 스톰파워에 2000·1000을 더한다. 간헐천과 같은 미션 범위와 옵션 난이도를 쓴다.</summary>
    /// <param name="players">대본에서 읽은 참가자 시작 값이다. 로컬 1번만 바꾼다.</param>
    /// <param name="script">현재 미션 대본이다.</param>
    /// <remarks>2026-12-27 AGENTS.md 11차 변경으로 2.487에서 추가했다. 데모·편집·Test Battle·LAN은 그대로 둔다.
    /// 튜토리얼 1~6도 제외한다. 튜토리얼 1은 보유량이 일정 금액을 넘으면 다음 단계로 넘어가므로 더하면 수업이 건너뛰어진다.
    /// 21차 캠페인은 난이도와 관계없이 2000으로 시작하므로 더하지 않는다(2026-12-29 2.495).
    /// 시험용 시작 금액(--test-start-sp)을 지정했으면 그 값을 그대로 쓴다.</remarks>
    private void AddNativeFriendlyStartMoney(MissionPlayers players, Netstorm.Client.Mission.MissionScript script)
    {
        var runtime = CurrentMissionGuide;
        if (_startup is null || _options.TestStartSp.HasValue || runtime is null || !_gameplay.World.MissionPost || _gameplay.World.Editor != 0
            || runtime.Gate.Demo != 0 || runtime.Mode != 0 || DifficultyRules.IsTutorialMission(script.Name) || KeepIslandPlanFor(script) is not null) return;
        players.Players[1].StormPower += AiDifficulty.FriendlyStartBonus(DifficultyRules.CurrentDifficulty(_startup.Configuration));
    }
}
