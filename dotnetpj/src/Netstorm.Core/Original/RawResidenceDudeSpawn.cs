// 거주 구역 정기 사건 2(주민 Dude 생성, 00450a90)의 Fort·인구·공급원 관문과 생성·작업 예약 순서를 옮긴다.
namespace Netstorm.Core.Original;

/// <summary>
/// cpppj/src/o/RawResidenceRegular.cpp의 <c>ResidenceDudeHooks</c>다. 00450a90이 선택하는 기존 진입점·생성·작업 예약 본문이다.
/// </summary>
/// <remarks>2026-12-24 DN 2.414에서 R6-04(거주 구역 주민 생성 미연결)를 잇기 위해 추가했다.</remarks>
public sealed class ResidenceDudeHooks
{
    /// <summary>거주 구역 입구 좌표(실제 004505a0)다.</summary>
    public Func<int, (float X, float Y)>? Entrance { get; init; }
    /// <summary>Dude 생성(실제 00450a20)이다. 만들지 못하면 0이다.</summary>
    public Func<float, float, uint, int>? Spawn { get; init; }
    /// <summary>Dude 작업 예약(실제 00450670)이다. 인자는 Dude SID·사건 번호·지연이다.</summary>
    public Action<int, uint, float>? Task { get; init; }
    /// <summary>원본 srcSid 진단이다. 진단 뒤에도 원문처럼 정상 복귀한다.</summary>
    public Action? Assertion { get; init; }
}

/// <summary>cpppj <c>RunResidenceDudeSpawn</c>(00450a90)이다.</summary>
/// <remarks>
/// 사용법: 거주 구역 정기 사건 2(<see cref="RawAssetRegular"/>의 <c>ResidenceEvent2</c>)에서 현재 풀·Fort 모드·Dude 목록·공급원 목록과 함께 부른다.
/// Fort가 아니거나 Dude 수가 공급원 수 이상이면 아무 효과도 없다. 그 밖에는 입구에서 거주 구역 소유자의 Dude를 만들고, 만든 Dude가 놓인 상태(플래그 1·2 없음)면 작업 0x5102를 지연 0으로 예약한다.
/// 2026-12-24 DN 2.414에서 추가했다(R6-04). 그전에는 이 사건이 "Dais 자산 주민 생성 미연결(R6)" 예외였다.
/// </remarks>
public static class RawResidenceDudeSpawn
{
    /// <summary>새 주민 Dude에 원문이 예약하는 작업 사건 번호다.</summary>
    public const uint DudeTaskCode = 0x5102;
    /// <summary>슬롯의 소유자 BYTE 위치다.</summary>
    private const int OwnerOffset = 34;

    /// <summary>선택된 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("거주 구역 Dude 생성의 실제 장치 미연결");

    /// <summary>원문 순서대로 관문을 보고 주민을 만든다.</summary>
    /// <param name="pool">현재 SID 풀(10.78 패치판만)이다.</param>
    /// <param name="fort">현재 Fort 모드다.</param>
    /// <param name="population">현재 Dude 목록이다. 개수를 먼저 읽는다.</param>
    /// <param name="providers">현재 공급원 목록이다. 개수를 다음에 읽는다.</param>
    /// <param name="source">사건을 낸 거주 구역 SID다.</param>
    /// <param name="hooks">입구·생성·작업·진단 장치다.</param>
    public static void Run(RawSidPool pool, bool fort, RawPostPopList population, RawPostPopList providers, int source, ResidenceDudeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(population); ArgumentNullException.ThrowIfNull(providers); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("거주 구역 00450a90은 패치판 본문입니다");
        if (!fort) return;
        // 원문처럼 Dude 수를 먼저, 공급원 수를 다음에 읽고 signed로 비교한다.
        int dudes = unchecked((int)population.Count), providerCount = unchecked((int)providers.Count);
        if (dudes >= providerCount) return;
        if (source == 0) Need(hooks.Assertion)();
        if ((pool.Slot(source)[11] & 1) != 0) return;
        var (x, y) = Need(hooks.Entrance)(source);
        int born = Need(hooks.Spawn)(x, y, pool.Slot(source)[OwnerOffset]);
        if (born != 0 && (pool.Slot(born)[11] & 3) == 0) Need(hooks.Task)(born, DudeTaskCode, 0.0f);
    }
}
