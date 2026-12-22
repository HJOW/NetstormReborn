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
}
