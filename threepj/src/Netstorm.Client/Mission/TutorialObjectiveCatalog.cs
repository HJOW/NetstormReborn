using Netstorm.Core.Simulation;

// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 TutorialObjectiveCatalog, Entry 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>
/// 원문 Early Missions Tutorial1~6의 40단계와 다음 알림/완료 조건의 번역 키를 대응한다.
/// 사용법: <see cref="Find"/>가 현재 미션 번호와 단계 문자에 맞는 영어 키를 돌려주며, 예약/타이머 대기 중에는
/// <see cref="WaitingKey"/>를 쓴다. 이 표는 상태를 읽기만 하며 Advance·SP·입력·완료 판정을 바꾸지 않는다.
/// 2026-12-05 1.791에서 cpppj TutorialObjectiveCatalog.inc(CP1371/1372)의 40행을 DN R8 6차 DN-TUT-1 데이터로 옮겼다.
/// 한국어 키는 기존 <c>assets/lang/korean/xlat.korean</c>에 이미 있고, 일본어 39키는 R8 13차 언어 적용 때 연결한다.
/// </summary>
public static class TutorialObjectiveCatalog
{
    /// <summary>미션 번호·단계 문자·영어 번역 키 한 행이다.</summary>
    /// <param name="Tutorial">공식 Tutorial1~6의 번호다.</param>
    /// <param name="Stage">현재 단계 문자다. 알림/완료 단계도 포함한다.</param>
    /// <param name="Key">다음 단계 조건을 설명하는 영어 번역 키다.</param>
    public readonly record struct Entry(int Tutorial, char Stage, string Key);

    /// <summary>단계 예약/지연 타이머 동안 표시하는 공통 대기 키다.</summary>
    public const string WaitingKey = "Wait for the next tutorial message.";

    /// <summary>40단계 원문 순서 표다. 중복 행(2C/3C, 3G/4E)은 같은 번역 키를 공유한다.</summary>
    public static IReadOnlyList<Entry> Entries { get; } =
    [
        new(1, 'A', "Press F4 to return to your island, or place a bridge."),
        new(1, 'B', "Place a total of 8 bridges."),
        new(1, 'C', "Place a total of 19 bridges."),
        new(1, 'D', "Connect a Geyser to your Temple with bridges."),
        new(1, 'E', "Reach 200 Storm Power."),
        new(1, 'F', "Reach 600 Storm Power."),
        new(2, 'A', "Finish building a Temple."),
        new(2, 'B', "Finish building a Workshop."),
        new(2, 'C', "Put the Sun Disc Thrower into production."),
        new(2, 'D', "Build a total of 1 Sun Disc Thrower."),
        new(2, 'E', "Build a total of 2 Sun Disc Throwers."),
        new(2, 'F', "Select your Temple and wait 4 seconds."),
        new(2, 'G', "Build a total of 4 Sun Disc Throwers."),
        new(2, 'H', "Order a unit to Salvage, then wait 2 seconds."),
        new(3, 'A', "Have a Golem bring a Storm Crystal to your Temple."),
        new(3, 'B', "Connect your island to the enemy island with bridges."),
        new(3, 'C', "Put the Sun Disc Thrower into production."),
        new(3, 'D', "Put a Wind, Rain, or Thunder Generator into production."),
        new(3, 'E', "Extend your energy and build a Sun Disc Thrower on the enemy island."),
        new(3, 'F', "Attack the enemy Priest until his health is below half."),
        new(3, 'G', "Capture the enemy Priest with a Golem."),
        new(4, 'A', "Put the Sun Disc Thrower and Wind Generator into production."),
        new(4, 'B', "Destroy all enemy Sun Cannons."),
        new(4, 'C', "Put the Sun Cannon into production."),
        new(4, 'D', "Destroy all enemy Sun Disc Throwers."),
        new(4, 'E', "Capture the enemy Priest with a Golem."),
        new(4, 'F', "Build an Altar with your Priest."),
        new(4, 'G', "Bring the captured Priest to the center of your Altar."),
        new(4, 'H', "Start the ritual with your Priest and wait for the sacrifice."),
        new(5, 'A', "Build a Stone Tower in the Thunder Cannon line of fire so it takes a hit."),
        new(5, 'B', "Put Sun Disc Throwers, Sun Cannons, Stone Towers, and Wind Generators into production."),
        new(5, 'C', "Select the enemy Whirlibase and wait 5 seconds."),
        new(5, 'D', "Destroy all enemy Thunder Cannons and Whirlibases."),
        new(5, 'E', "Have a Golem learn a spell from an Obelisk."),
        new(5, 'F', "Capture the enemy Priest and sacrifice him at your Altar."),
        new(6, 'A', "Build an Air Ship and a Wind Generator."),
        new(6, 'B', "Have an Air Ship bring a Storm Crystal to your Temple."),
        new(6, 'C', "Put the Crossbow into production."),
        new(6, 'D', "Build a Crossbow."),
        new(6, 'E', "Destroy all enemy Sun Disc Throwers, Whirlibases, and Thunder Cannons."),
    ];

    /// <summary>현재 미션 번호와 단계 문자의 영어 키를 찾는다.</summary>
    /// <param name="tutorial">Tutorial1~6 번호다.</param>
    /// <param name="stage">단계 문자다. ASCII 대소문자를 구분하지 않는다.</param>
    /// <returns>해당 행의 키이며 없는 단계는 null이다.</returns>
    public static string? Find(int tutorial, char stage)
    {
        char key = stage is >= 'a' and <= 'z' ? (char)(stage - 32) : stage;
        // 원문 순서대로 같은 미션/단계를 찾는다.
        foreach (Entry entry in Entries)
            if (entry.Tutorial == tutorial && entry.Stage == key) return entry.Key;
        return null;
    }

    /// <summary>공식 초기 미션의 현재 단계·예약을 읽어 표시할 조건 또는 대기 문구를 선택한다.</summary>
    /// <param name="mission">현재 미션의 실제 이름이다.</param>
    /// <param name="gate">현재 미션이 진행에 사용하는 게이트다.</param>
    /// <param name="editing">원본 미션 편집 모드다.</param>
    /// <returns>현재 번역 키이며 표시 대상이 아니면 null이다.</returns>
    public static string? CurrentKey(string mission, MissionFrameGateState gate, uint editing)
    {
        ArgumentNullException.ThrowIfNull(mission); ArgumentNullException.ThrowIfNull(gate);
        if (editing != 0 || gate.Demo != 0 || gate.Started == 0 || gate.TutorialNumber is < 1 or > 6) return null;
        string expected = "tutorial" + gate.TutorialNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (mission.Length != expected.Length) return null;
        // 원본처럼 ASCII 대문자만 바꿔 공식 미션 이름을 비교한다.
        for (int index = 0; index < mission.Length; index++)
        {
            char value = mission[index];
            if (value is >= 'A' and <= 'Z') value = (char)(value + 32);
            if (value != expected[index]) return null;
        }
        // 실제 단계의 원본 문자만 찾고 조회가 게이트 값을 변경하지 않는다.
        foreach (Entry entry in Entries)
        {
            if (entry.Tutorial != gate.TutorialNumber || entry.Stage != gate.Stage) continue;
            bool timed = gate.TimerSeconds != 0 && ((entry.Tutorial == 2 && (entry.Stage is 'F' or 'H')) || (entry.Tutorial == 5 && entry.Stage == 'C'));
            return gate.LockFrames > 0 || timed ? WaitingKey : entry.Key;
        }
        return null;
    }
}
