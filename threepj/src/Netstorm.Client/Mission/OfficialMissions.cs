// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 OfficialMissions 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>게임에 들어 있는 튜토리얼·캠페인·데모 미션의 이름이다. 같은 이름의 사용자 nsmap이 공식 미션을 대신하지 못하게 할 때 쓴다.</summary>
/// <remarks>2026-12-31 2.518에서 추가했다. cpppj IsOfficialMissionName과 같은 목록이다.</remarks>
public static class OfficialMissions
{
    /// <summary>공식 번역 대본이 있는 미션 이름이다.</summary>
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "tutorial1", "tutorial2", "tutorial3", "tutorial4", "tutorial5", "tutorial6",
        "bc1menu76", "bc2bridging76", "bc3acid_bar76", "bc4bow_rush76", "bc5walkers76", "bc6mows76",
        "bc7sun_bars76", "bc8fury76", "bc9ssun_bars76", "thewarbegins", "masterofwhirligigs", "savetheisland",
        "fragilefortune", "thunderingpower", "dissolvedalliance", "thenoose", "rainvsrain", "runforit",
        "guardmyback", "surrounded", "breakingthrough", "totherescue", "vicious", "enemyterritory",
        "finalconfrontation", "demostormrages",
    };

    /// <summary>공식 미션인지 대소문자를 무시하고 본다. "Twisted Tide" 스테이지도 공식 미션이다.</summary>
    /// <param name="name">미션 이름이다.</param>
    /// <returns>공식 미션이면 참이다.</returns>
    public static bool Contains(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Names.Contains(name) || name.StartsWith("keepisland", StringComparison.OrdinalIgnoreCase);
    }
}
