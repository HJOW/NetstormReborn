// 20차 개선 AI(CP-AI20): 전략 판본 선택·표적 분류·실제 피해율 관측·중복 화력 감점·핵심 표적 가산·전진 거점 선택·자기 사제 구출·정체 복구·손실 창·전력 열세 관문과
// 세션 연결 계층(AiImprovedDirector)의 수명/경로 전환, 기존 다리 전략의 Foothold 관문을 게임 실행 없이 검사한다.
// 근거: cpppj tests/AiImprovedStrategyTests.cpp의 19건 전부다. 입력과 기대값은 cpppj 시험과 같다.
// (2026-12-24 신규: AGENTS.md 20차 목표의 dotnetpj 이식)
using System.Buffers.Binary;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 AiImprovedStrategyTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>20차 개선 AI의 순수 전략 계산과 연결 계층을 cpppj 시험과 같은 입력·기대값으로 검사한다.</summary>
/// <remarks>2026-12-24 CP-AI20 이식에서 추가했다. 원본 x86 fixture 대조가 아니라 cpppj 시험의 직접 이식이므로 PORT_MAP 상태는 port다.</remarks>
public sealed class AiImprovedStrategyTests
{
    /// <summary>세 판본 공통 기본 가중치다.</summary>
    private static AiImprovedWeights Weights => AiImprovedStrategy.DefaultAiImprovedWeights();

    /// <summary>자기 소유자 1, 주 적 2, 다른 적 3으로 고정한 작은 월드를 만든다. 본진은 (40,128)이고 다리 표본 하나가 (60,128)에 있다.</summary>
    /// <returns>시험용 스냅샷이다.</returns>
    private static AiImprovedWorld BaseWorld()
    {
        var world = new AiImprovedWorld
        {
            Owner = 1, Enemy = 2, HomeX = 40, HomeY = 128, Reach = 20, BridgePeriod = 6, BridgeStock = 4, MapLimit = 256,
            Now = 100, MayAdvance = true, ResourcesReady = true,
        };
        world.Hostile[2] = true;
        world.Hostile[3] = true;
        world.TempleAlive[2] = true;
        world.TempleAlive[3] = true;
        world.Anchors.Add(new RawPathPoint(60.0f, 128.0f));
        return world;
    }

    /// <summary>스냅샷 객체 하나를 번호 순서를 유지하며 넣는다.</summary>
    /// <param name="world">넣을 스냅샷이다.</param><param name="sid">객체 번호다.</param><param name="owner">소유자다.</param><param name="kind">전략적 종류다.</param>
    /// <param name="x">가로 위치다.</param><param name="y">세로 위치다.</param><param name="hp">체력이다.</param><param name="dps">초당 피해다.</param><param name="range">사거리다.</param><param name="holds">자기 사제를 붙잡고 있는지다.</param>
    private static void Add(AiImprovedWorld world, uint sid, uint owner, AiTargetKind kind, float x, float y, int hp, float dps = 0, float range = 0, bool holds = false)
    {
        var unit = new AiImprovedUnit { Sid = sid, Owner = owner, Kind = kind, X = x, Y = y, Hp = hp, MaxHp = hp, Dps = dps, Range = range, HoldsOwnPriest = holds };
        int at = 0;
        // 번호가 더 큰 첫 항목 앞에 넣는다.
        while (at != world.Units.Count && world.Units[at].Sid < sid)
        {
            ++at;
        }

        world.Units.Insert(at, unit);
    }

    /// <summary>개선 전략으로 시작하는 빈 계획이다.</summary>
    /// <returns>소유자 1의 개선 전략 계획이다.</returns>
    private static AiImprovedPlan ImprovedPlan() => new() { Policy = AiPolicy.Improved20, Owner = 1 };

    /// <summary>메모에서 표적을 찾는다. 없으면 시험 실패다.</summary>
    /// <param name="plan">전략 상태다.</param><param name="sid">표적 번호다.</param>
    /// <returns>번호가 같은 첫 메모다.</returns>
    private static AiImprovedTargetNote Note(AiImprovedPlan plan, uint sid) => Assert.Single(plan.Targets, note => note.Sid == sid);

    /// <summary>한 번 평가한다(기본 가중치).</summary>
    /// <param name="plan">전략 상태다.</param><param name="world">현재 스냅샷이다.</param>
    private static void Evaluate(AiImprovedPlan plan, AiImprovedWorld world) => AiImprovedStrategy.EvaluateAiImprovedPlan(plan, world, Weights);

    /// <summary>배치 표적 점수를 보정한다(기본 가중치).</summary>
    /// <param name="plan">전략 상태다.</param><param name="target">표적 번호다.</param><param name="score">원본 점수다.</param>
    /// <returns>보정한 점수다.</returns>
    private static int Adjust(AiImprovedPlan plan, uint target, int score) => AiImprovedStrategy.AdjustAiDropScore(plan, target, score, Weights);

    /// <summary>다리 진행 결과를 기록한다(다리 주기 6초, 재고 4개, 기본 가중치).</summary>
    /// <param name="plan">전략 상태다.</param><param name="status">진행 결과다.</param><param name="valid">다리 끝 좌표가 유효한지다.</param>
    /// <param name="x">다리 끝 가로다.</param><param name="y">다리 끝 세로다.</param><param name="now">게임 논리 시각이다.</param>
    private static void Progress(AiImprovedPlan plan, AiFootholdStatus status, bool valid, double x, double y, double now) =>
        AiImprovedStrategy.NoteAiBridgeProgress(plan, status, valid, x, y, now, 6, 4, Weights);

    /// <summary>난이도 다섯 단계 × 적/아군과 데모·편집·멀티플레이·테스트 아군·명시 지정의 분배를 확인한다. 아주 쉬움(4)을 개선으로 잘못 켜지 않는다.</summary>
    [Fact]
    public void PolicySelection()
    {
        // 일반 미션의 판정이다.
        static AiPolicy Pick(AiDifficultyLevel level, bool enemy) => AiImprovedStrategy.SelectAiPolicy(new AiPolicyQuery { Level = level, EnemyOfLocal = enemy });
        Assert.Equal(AiPolicy.Improved20, Pick(AiDifficultyLevel.Hard, true));
        Assert.Equal(AiPolicy.Improved20, Pick(AiDifficultyLevel.VeryHard, true));
        // 보통 이하와 아주 쉬움은 적이어도 기존 전략이다.
        foreach (AiDifficultyLevel level in new[] { AiDifficultyLevel.Easy, AiDifficultyLevel.Normal, AiDifficultyLevel.VeryEasy })
        {
            Assert.Equal(AiPolicy.Legacy1078, Pick(level, true));
        }

        // 일반 동맹 AI는 아주 쉬움에서만 개선 전략이다(2026-12-27 2.487 AGENTS.md 11차 변경).
        Assert.Equal(AiPolicy.Improved20, Pick(AiDifficultyLevel.VeryEasy, false));
        // 아주 쉬움이 아닌 난이도에서는 동맹 AI가 원본 전략인지 확인한다.
        foreach (AiDifficultyLevel level in new[] { AiDifficultyLevel.Easy, AiDifficultyLevel.Normal, AiDifficultyLevel.Hard, AiDifficultyLevel.VeryHard })
        {
            Assert.Equal(AiPolicy.Legacy1078, Pick(level, false));
        }

        // `>= 3` 비교가 틀리는 이유를 고정한다.
        Assert.Equal(4u, AiDifficulty.ToValue(AiDifficultyLevel.VeryEasy));
        Assert.Equal(3u, AiDifficulty.ToValue(AiDifficultyLevel.Hard));
        var test = new AiPolicyQuery { TestAlly = true, Level = AiDifficultyLevel.VeryEasy };
        Assert.Equal(AiPolicy.Improved20, AiImprovedStrategy.SelectAiPolicy(test)); // 테스트 아군은 지정 난이도와 무관하게 개선이다.
        test.Forced = AiPolicy.Legacy1078;
        Assert.Equal(AiPolicy.Legacy1078, AiImprovedStrategy.SelectAiPolicy(test)); // 비교 시험의 명시 지정이 우선한다.
        var forced = new AiPolicyQuery { EnemyOfLocal = true, Level = AiDifficultyLevel.Easy, Forced = AiPolicy.Improved20 };
        Assert.Equal(AiPolicy.Improved20, AiImprovedStrategy.SelectAiPolicy(forced));
        // 데모·편집·멀티플레이는 어려움 적·테스트 아군·명시 지정이어도 기존 전략이다.
        for (int mode = 0; mode < 3; ++mode)
        {
            var query = new AiPolicyQuery
            {
                EnemyOfLocal = true, Level = AiDifficultyLevel.VeryHard, TestAlly = true, Forced = AiPolicy.Improved20,
                Demo = mode == 0, Editor = mode == 1, Multiplayer = mode == 2,
            };
            Assert.Equal(AiPolicy.Legacy1078, AiImprovedStrategy.SelectAiPolicy(query));
        }

        Assert.Equal("legacy", AiImprovedStrategy.AiPolicyName(AiPolicy.Legacy1078));
        Assert.Equal("improved", AiImprovedStrategy.AiPolicyName(AiPolicy.Improved20));
    }

    /// <summary>실제 TYPE flags2 값으로 표적 종류를 확인한다. 이름 문자열이나 언어를 쓰지 않는다.</summary>
    [Fact]
    public void ClassifiesRealTypeFlags()
    {
        Assert.Equal(AiTargetKind.Gun, AiImprovedStrategy.ClassifyAiTarget(0x08040010u));      // sunCannon/sunArcher
        Assert.Equal(AiTargetKind.Gun, AiImprovedStrategy.ClassifyAiTarget(0x20040010u));      // sunFence
        Assert.Equal(AiTargetKind.Workshop, AiImprovedStrategy.ClassifyAiTarget(0x00004030u)); // sunFactory/outpost
        Assert.Equal(AiTargetKind.Temple, AiImprovedStrategy.ClassifyAiTarget(0x00000230u));   // windVortex(신전)
        Assert.Equal(AiTargetKind.Priest, AiImprovedStrategy.ClassifyAiTarget(0x00210000u));   // priest는 walker 비트도 가진다.
        Assert.Equal(AiTargetKind.Altar, AiImprovedStrategy.ClassifyAiTarget(0x80000000u));
        Assert.Equal(AiTargetKind.Carrier, AiImprovedStrategy.ClassifyAiTarget(0x00010000u));  // 걷는 유닛
        Assert.Equal(AiTargetKind.Carrier, AiImprovedStrategy.ClassifyAiTarget(0x00020000u));  // 벌룬
        Assert.Equal(AiTargetKind.Supply, AiImprovedStrategy.ClassifyAiTarget(0x00040810u));   // 윈드 배터리
        Assert.Equal(AiTargetKind.Blocker, AiImprovedStrategy.ClassifyAiTarget(0x04040010u));  // 썬 블로커
        Assert.Equal(AiTargetKind.Generic, AiImprovedStrategy.ClassifyAiTarget(0x00040010u));
        Assert.Equal(AiTargetKind.Gun, AiImprovedStrategy.ClassifyAiTarget(0x00040010u, 3));   // sunAviary: group 3(aviary)을 알면 사격 시설이다.
        // 새집만 화력 대용값을 쓴다.
        Assert.Equal(8.0f, AiImprovedStrategy.AiUnitDps(3, 0.0f));
        Assert.Equal(12.0f, AiImprovedStrategy.AiUnitDps(3, 12.0f));
        Assert.Equal(16.0f, AiImprovedStrategy.AiUnitDps(1, 16.0f));
        Assert.Equal(0.0f, AiImprovedStrategy.AiUnitDps(-1, 0.0f));
        // 다리·섬·간헐천·다이스·비행체·수정·가짜 객체·거주 구역·나무는 표적이 아니다.
        foreach (uint flags in new[] { 0x00000004u, 0x00000002u, 0x01000002u, 0x10000010u, 0x00400000u, 0x00100000u, 0x00008000u, 0x02000000u, 0x40000010u, 0x00000030u, 0x00000100u })
        {
            Assert.Equal(AiTargetKind.Ignored, AiImprovedStrategy.ClassifyAiTarget(flags));
        }

        Assert.True(AiImprovedStrategy.IsAiCoreTarget(AiTargetKind.Workshop));
        Assert.True(AiImprovedStrategy.IsAiCoreTarget(AiTargetKind.Temple));
        Assert.True(AiImprovedStrategy.IsAiCoreTarget(AiTargetKind.Priest));
        Assert.False(AiImprovedStrategy.IsAiCoreTarget(AiTargetKind.Gun));
        Assert.False(AiImprovedStrategy.IsAiCoreTarget(AiTargetKind.Altar));
    }

    /// <summary>덮임은 "어느 시설이 누구를 쏠 것인가"의 추정이 아니라 표적 체력의 실제 감소율로 잰다. 자기 시설이 사거리 안에 있어도 체력이 줄지 않으면 덮임은 0이다.</summary>
    [Fact]
    public void ObservesActualDamageRate()
    {
        var sample = new AiImprovedDamageSample(20, 1000, 100.0, 1000, 100.0);
        Assert.Equal(0.0, AiImprovedStrategy.ObserveAiDamage(ref sample, 1000, 100.0, Weights));
        // 2초에 40: 초당 20이다. 창(6초) 전에는 표본을 유지한다.
        Assert.Equal(20.0, AiImprovedStrategy.ObserveAiDamage(ref sample, 960, 102.0, Weights));
        Assert.Equal(100.0, sample.RecentTime);
        // 6초가 지나면 최근 표본을 갱신한다.
        Assert.Equal(20.0, AiImprovedStrategy.ObserveAiDamage(ref sample, 880, 106.0, Weights));
        Assert.Equal(100.0, sample.OlderTime);
        Assert.Equal(106.0, sample.RecentTime);
        Assert.Equal(880, sample.RecentHp);
        // 12초 창의 평균이며 창을 한 칸 민다.
        Assert.Equal(10.0, AiImprovedStrategy.ObserveAiDamage(ref sample, 880, 112.0, Weights));
        Assert.Equal(106.0, sample.OlderTime);
        Assert.Equal(880, sample.OlderHp);
        Assert.Equal(112.0, sample.RecentTime);
        Assert.Equal(0.0, AiImprovedStrategy.ObserveAiDamage(ref sample, 880, 114.0, Weights));  // 더는 줄지 않으면 0이다.
        Assert.Equal(0.0, AiImprovedStrategy.ObserveAiDamage(ref sample, 2000, 116.0, Weights)); // 체력이 늘었으면(회복·번호 재사용) 음수가 아니라 0이다.
        // 두 번째는 이미 기한이 지났다.
        AiImprovedReservation[] reservations = [new(20, 15.0f, 120.0), new(20, 15.0f, 90.0), new(21, 5.0f, 130.0)];
        Assert.Equal(15.0, AiImprovedStrategy.AiReservedDps(reservations, 20, 100.0));
        Assert.Equal(5.0, AiImprovedStrategy.AiReservedDps(reservations, 21, 100.0));
        Assert.Equal(0.0, AiImprovedStrategy.AiReservedDps(reservations, 22, 100.0));
        Assert.InRange(AiImprovedStrategy.AiCoverage(600, 16.0, 25.0), 0.66, 0.67);
        Assert.NotEqual(0.66, AiImprovedStrategy.AiCoverage(600, 16.0, 25.0));
        Assert.NotEqual(0.67, AiImprovedStrategy.AiCoverage(600, 16.0, 25.0));
        Assert.Equal(1.0, AiImprovedStrategy.AiCoverage(200, 16.0, 25.0));
        Assert.Equal(0.0, AiImprovedStrategy.AiCoverage(100, 0.0, 25.0));
        Assert.Equal(1.0, AiImprovedStrategy.AiCoverage(0, 1.0, 25.0));
        // 자기 캐논이 사거리 안에 있어도 표적 체력이 그대로면 덮였다고 보지 않는다(실제로는 다른 것을 쏘고 있을 수 있다).
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 10, 1, AiTargetKind.Gun, 60, 128, 600, 16, 20);
        Add(world, 20, 2, AiTargetKind.Generic, 70, 128, 200);
        Add(world, 21, 2, AiTargetKind.Workshop, 75, 128, 3000);
        Evaluate(plan, world);
        world.Now += 6;
        Evaluate(plan, world);
        Assert.Equal(0.0, Note(plan, 20).Coverage);
        Assert.Equal(0.0, Note(plan, 21).Coverage);
        Assert.Equal(new uint[] { 20, 21 }, plan.Samples.Select(item => item.Sid).ToArray());
        // 사라진 표적의 표본은 버린다.
        world.Units.RemoveAt(world.Units.Count - 1);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.Single(plan.Samples);
    }

    /// <summary>회귀 2·3: 이미 충분한 피해를 받는 표적의 배치 점수는 크게 낮추고(과잉이면 최소), 부족하면 일부만 낮추며, 방금 배치한 시설의 예정 화력도 덮임에 반영한다.</summary>
    [Fact]
    public void RedundantFirepowerIsPenalized()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 20, 2, AiTargetKind.Generic, 70, 128, 1000);   // 곧 맞기 시작하는 표적
        Add(world, 21, 2, AiTargetKind.Generic, 200, 128, 1000);  // 아무도 쏘지 않는 표적
        Add(world, 22, 2, AiTargetKind.Generic, 200, 140, 10000); // 조금씩만 맞는 큰 표적
        Evaluate(plan, world);
        // 아직 관측이 없으면 원본 점수 그대로다.
        Assert.Equal(0.0, Note(plan, 20).Coverage);
        Assert.Equal(40, Adjust(plan, 20, 40));
        world.Now += 2;
        world.Units[0].Hp = 900;
        world.Units[2].Hp = 9900;
        Evaluate(plan, world);
        // 초당 50: 25초에 1250 ≥ 900.
        Assert.Equal(1.0, Note(plan, 20).Coverage);
        Assert.False(Note(plan, 20).Saturated);
        Assert.Equal(0.0, Note(plan, 21).Coverage);
        Assert.True(Note(plan, 22).Coverage > 0.12 && Note(plan, 22).Coverage < 0.13);
        // 충분하면 1/4, 부족하면 1 − 0.6×덮임 배다.
        Assert.Equal(10, Adjust(plan, 20, 40));
        Assert.Equal(40, Adjust(plan, 21, 40));
        Assert.Equal(36, Adjust(plan, 22, 40));
        // 충분히 맞고 있는 표적의 반복 배치만 막는다.
        Assert.False(AiImprovedStrategy.AllowAiRepeat(plan, 20));
        Assert.True(AiImprovedStrategy.AllowAiRepeat(plan, 21));
        Assert.True(AiImprovedStrategy.AllowAiRepeat(plan, 22));
        Assert.True(AiImprovedStrategy.AllowAiRepeat(plan, 999));
        Assert.Equal(1u, plan.Counters.Covered);
        Assert.Equal(1u, plan.Counters.VetoedRepeats);
        // 과잉 피해: 초당 75면 25초에 1875로 체력 700의 2배를 넘는다. 이 표적을 노리는 추가 배치는 최소 점수 1이다.
        world.Now += 2;
        world.Units[0].Hp = 700;
        Evaluate(plan, world);
        Assert.True(Note(plan, 20).Saturated);
        Assert.Equal(1, Adjust(plan, 20, 40));
        Assert.Equal(2u, plan.Counters.Covered);
        // 예정 화력: 방금 배치한 시설의 400을 더하면 큰 표적도 충분해지고, 기한(20초)이 지나면 실제 피해율만 남는다.
        AiImprovedStrategy.NoteAiDeployment(plan, 22, 400.0f, world.Now, Weights);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.Equal(1.0, Note(plan, 22).Coverage);
        Assert.False(Note(plan, 22).Saturated);
        Assert.Equal(10, Adjust(plan, 22, 40));
        Assert.Equal(1u, plan.Counters.Deployments);
        world.Now += 21;
        Evaluate(plan, world);
        Assert.True(Note(plan, 22).Coverage < 0.05);
        Assert.Empty(plan.Reservations);
        // 기존 전략 계획과 0 이하 점수, 메모에 없는 표적은 그대로다.
        var legacy = new AiImprovedPlan();
        legacy.Targets.AddRange(plan.Targets);
        legacy.Targets[0] = legacy.Targets[0] with { Coverage = 1.0 };
        Assert.Equal(40, Adjust(legacy, 20, 40));
        Assert.True(AiImprovedStrategy.AllowAiRepeat(legacy, 20));
        Assert.Equal(0, Adjust(plan, 20, 0));
        Assert.Equal(40, Adjust(plan, 999, 40));
        AiImprovedStrategy.NoteAiDeployment(legacy, 20, 16.0f, world.Now, Weights);
        Assert.Empty(legacy.Reservations);
    }

    /// <summary>회귀 4: 같은 원본 점수면 워크샾·신전·취약한 사제를 일반 유닛보다 높게 평가한다. 신전이 살아 있는 사제는 가산하지 않는다.</summary>
    [Fact]
    public void CoreTargetsGetFiniteBonus()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 20, 2, AiTargetKind.Generic, 200, 100, 500);
        Add(world, 21, 2, AiTargetKind.Workshop, 200, 110, 3000);
        Add(world, 22, 2, AiTargetKind.Temple, 200, 120, 5000);
        Add(world, 23, 2, AiTargetKind.Priest, 200, 130, 100); // 소유자 2의 신전이 살아 있다.
        Add(world, 24, 3, AiTargetKind.Priest, 200, 140, 100);
        world.TempleAlive[3] = false; // 소유자 3은 신전을 잃어 사제가 취약하다.
        Evaluate(plan, world);
        Assert.Equal(30, Adjust(plan, 20, 30));
        Assert.Equal(70, Adjust(plan, 21, 30));
        Assert.Equal(70, Adjust(plan, 22, 30));
        Assert.Equal(30, Adjust(plan, 23, 30));
        Assert.Equal(80, Adjust(plan, 24, 30));
        Assert.True(AiImprovedStrategy.AiTargetValue(world, world.Units[1], Weights) > AiImprovedStrategy.AiTargetValue(world, world.Units[0], Weights));
        Assert.True(AiImprovedStrategy.AiTargetValue(world, world.Units[2], Weights) > AiImprovedStrategy.AiTargetValue(world, world.Units[0], Weights));
        Assert.Equal(Weights.ShieldedPriestValue, AiImprovedStrategy.AiTargetValue(world, world.Units[3], Weights));
        Assert.Equal(Weights.PriestValue / 2, AiImprovedStrategy.AiTargetValue(world, world.Units[4], Weights)); // 주 적이 아닌 소유자는 절반이다.
    }

    /// <summary>회귀 1: 이미 공격 중인 일반 미끼가 있어도, 화력이 닿지 않는 워크샾 쪽으로 새 거점을 고른다. 미끼만 있으면 다리를 더 놓지 않는다.</summary>
    [Fact]
    public void AdvancesPastCoveredDecoy()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 20, 2, AiTargetKind.Generic, 72, 128, 1000); // 자기 다리에서 12칸: 이미 사격 위치의 미끼다.
        Evaluate(plan, world);
        // 닿는 표적에는 다리 대신 배치가 맡는다.
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.InPosition, plan.Reason);
        world.Now += 2;
        world.Units[0].Hp = 900;
        Evaluate(plan, world);
        // 미끼가 충분히 맞고 있으면 무조건 확장하지 않는다.
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.AllCovered, plan.Reason);
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        world.Now += 2;
        world.Units[0].Hp = 800;
        Evaluate(plan, world);
        // 미끼를 계속 쏘면서 워크샾 쪽으로 전진한다.
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(21u, plan.Foothold.Target);
        Assert.Equal(AiImprovedReason.Selected, plan.Reason);
        Assert.Equal(1u, plan.Generation);
        // 정면: 워크샾(150)에서 자기 다리 쪽으로 18칸(대표 사거리 20 − 여유 2) 물러난 곳이다. 더 안쪽(16·14칸) 후보보다 다리가 짧아 점수가 높다.
        Assert.Equal(132.0f, plan.Foothold.X);
        Assert.Equal(128.0f, plan.Foothold.Y);
        world.Now += 2;
        world.Units[0].Hp = 700;
        Evaluate(plan, world);
        // 같은 거점을 다시 고르지 않고 유지한다.
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Kept, plan.Reason);
        Assert.Equal(1u, plan.Generation);
        Assert.Equal(1u, plan.Counters.Selections);
    }

    /// <summary>회귀 5: 강한 적 화력 뒤의 핵심 표적은 정면 대신 안전한 측면을 고르고, 모든 방향이 위험하면 포기한다.</summary>
    [Fact]
    public void AvoidsHeavyFireAndFlanks()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        // 정면(서쪽) 거점 (132~136,128)을 모두 덮는 적 캐논 셋이다. 40*3=120 > 핵심 상한 70.
        for (uint index = 0; index < 3; ++index)
        {
            Add(world, 30 + index, 2, AiTargetKind.Gun, 137, 122.0f + index * 6, 1000, 40, 9);
        }

        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        double threat = 0;
        // 고른 거점을 사거리에 둔 적 화력을 다시 센다.
        foreach (AiImprovedUnit unit in world.Units)
        {
            if (unit.Kind == AiTargetKind.Gun && unit.Owner == 2)
            {
                double dx = plan.Foothold.X - unit.X, dy = plan.Foothold.Y - unit.Y;
                if (Math.Sqrt(dx * dx + dy * dy) <= unit.Range + 1.0)
                {
                    threat += unit.Dps;
                }
            }
        }

        // 정면(y=128)이 아닌 덜 위험한 측면 지점이다.
        Assert.True(threat <= Weights.CoreThreatBudget);
        Assert.NotEqual(128.0f, plan.Foothold.Y);
        // 사거리가 아주 긴 포대가 표적 전체를 감싸면 어느 방향도 통과하지 못한다.
        AiImprovedWorld guarded = BaseWorld();
        AiImprovedPlan second = ImprovedPlan();
        Add(guarded, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        Add(guarded, 30, 2, AiTargetKind.Gun, 150, 130, 1000, 80, 42);
        Evaluate(second, guarded);
        // 포대 자체는 본진 밖이고 위험해서 접근하지 않으며, 워크샾도 포기한다.
        Assert.False(second.Foothold.Valid);
        Assert.Equal(AiImprovedReason.TooDangerous, second.Reason);
    }

    /// <summary>회귀 6: 이미 자기 지면에서 닿는 표적은 다리 대신 배치에 맡긴다(같은 위치에 다리를 더 놓지 않는다).</summary>
    [Fact]
    public void NoBridgeWhenAlreadyInPosition()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 75, 128, 3000); // 다리 표본 (60,128)에서 15칸: 사거리 여유(18칸) 안이라 이미 사격 위치다.
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.InPosition, plan.Reason);
        Assert.Equal(0.0, Note(plan, 21).Coverage);
        // 다리가 사거리 안에 닿으면 유지하던 거점도 도달로 끝낸다(거점 좌표까지 가지 못해도 된다).
        AiImprovedWorld far = BaseWorld();
        AiImprovedPlan mover = ImprovedPlan();
        Add(far, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        Evaluate(mover, far);
        Assert.True(mover.Foothold.Valid);
        // (131,120)은 거점 (132,128)에서 8칸 떨어져 있지만 워크샾까지 20.6칸이라 아직이다.
        far.Anchors.Add(new RawPathPoint(131.0f, 120.0f));
        far.Now += 2;
        Evaluate(mover, far);
        Assert.True(mover.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Kept, mover.Reason);
        // (135,120)은 워크샾까지 17칸이다.
        far.Anchors.Add(new RawPathPoint(135.0f, 120.0f));
        far.Now += 2;
        Evaluate(mover, far);
        Assert.False(mover.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Reached, mover.Reason);
        Assert.Equal(1u, mover.Counters.Reached);
    }

    /// <summary>거점은 열린 하늘에만 둔다: 섬·시설에 막힌 칸(둘레 한 칸 포함)은 후보에서 빼고, 열린 후보가 없으면 그 표적으로 다리를 보내지 않는다.</summary>
    [Fact]
    public void FootholdNeedsOpenSky()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        world.Cell = static (x, _) => x >= 100 ? AiCell.Foreign : AiCell.Open; // 적 섬이 x=100부터 지도 끝까지 덮고 있다: 사거리 안의 모든 후보가 섬 위다.
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Blocked, plan.Reason);
        world.Cell = static (x, _) => x >= 134 ? AiCell.Foreign : AiCell.Open; // 섬 가장자리가 x=134다: 정면 18칸 지점 (132,128)과 그 둘레(131~133)는 열려 있다.
        world.Now += 2;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(132.0f, plan.Foothold.X);
        Assert.Equal(128.0f, plan.Foothold.Y);
        world.Cell = static (x, y) => x >= 133 && y >= 120 ? AiCell.Foreign : AiCell.Open; // 정면의 둘레 칸이 막히면 열려 있는 측면(북서 (137,115))으로 간다.
        AiImprovedPlan flank = ImprovedPlan();
        Evaluate(flank, world);
        Assert.True(flank.Foothold.Valid);
        Assert.Equal(137.0f, flank.Foothold.X);
        Assert.Equal(115.0f, flank.Foothold.Y);
        // 직선 경로: 자기 다리 (60,128)와 정면 지점 사이를 남의 섬(x 90~95, 모든 y)이 가로막으면 그 너머의 지점은 고르지 않는다. 자기 칸은 지나갈 수 있다.
        AiImprovedWorld wall = BaseWorld();
        AiImprovedPlan walled = ImprovedPlan();
        Add(wall, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        wall.Cell = static (x, _) => x >= 90 && x <= 95 ? AiCell.Foreign : AiCell.Open;
        Evaluate(walled, wall);
        Assert.False(walled.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Blocked, walled.Reason);
        wall.Cell = static (x, _) => x >= 90 && x <= 95 ? AiCell.Own : AiCell.Open;
        wall.Now += 2;
        Evaluate(walled, wall);
        Assert.True(walled.Foothold.Valid);
        Assert.Equal(132.0f, walled.Foothold.X);
    }

    /// <summary>우회(CP-AI20-T1): 직선이 남의 섬에 막혀도 거친 격자(4칸 블록)로 돌아가는 길이 있으면 거점을 고르고, 그 길 위에서 지금 직선으로 닿는 가장 먼 블록을 경유점으로 삼아 한 구간씩 나아간다.</summary>
    [Fact]
    public void DetoursAroundBlockedLine()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        world.Cell = static (x, y) => x >= 90 && x <= 95 && y >= 100 ? AiCell.Foreign : AiCell.Open; // 남의 섬이 x 90~95를 y 100부터 아래로 막고 위쪽(y < 100)만 열려 있다.
        AiRouteField field = AiImprovedStrategy.BuildAiRouteField(world);
        // 블록 번호다.
        static int At(int bx, int by) => by * AiRouteField.Size + bx;
        // 자기 다리 (60,128)와 본진 (40,128)의 블록이 출발점이다.
        Assert.Equal(0, field.Steps[At(15, 32)]);
        Assert.Equal(0, field.Steps[At(10, 32)]);
        Assert.Equal(-1, field.Parent[At(15, 32)]);
        // 벽 블록은 못 지나고, 틈(by 24)을 돌아 (137,115) 블록까지 31걸음이다.
        Assert.Equal(-1, field.Steps[At(22, 30)]);
        Assert.Equal(-1, field.Steps[At(23, 25)]);
        Assert.Equal(15, field.Steps[At(22, 24)]);
        Assert.Equal(31, field.Steps[At(34, 28)]);
        Evaluate(plan, world);
        // 우회 걸음이 가장 짧은 북서 후보다.
        Assert.True(plan.Foothold.Valid);
        Assert.True(plan.Foothold.Detour);
        Assert.Equal(21u, plan.Foothold.Target);
        Assert.Equal(137.0f, plan.Foothold.X);
        Assert.Equal(115.0f, plan.Foothold.Y);
        // 벽 위쪽 모퉁이 블록 (22,24)의 중심: 자기 다리에서 직선으로 닿는 가장 먼 경로 블록이다.
        Assert.Equal(90.0f, plan.Foothold.WayX);
        Assert.Equal(98.0f, plan.Foothold.WayY);
        // 다리가 경유점 근처까지 가면(자기 다리 표본이 생기면) 경유점이 벽 너머로 옮겨 가고, 그 변화가 진척으로 기록된다.
        double before = plan.LastProgress;
        world.Anchors.Add(new RawPathPoint(90.0f, 98.0f));
        world.Now += 10;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Kept, plan.Reason);
        Assert.Equal(world.Now, plan.LastProgress);
        Assert.True(plan.LastProgress > before);
        // 모퉁이에서 거점 (137,115)까지의 직선은 아직 벽 끝 칸 (95,100)에 걸리지만, 거점이 속한 블록의 중심 (138,114)까지는 열려 있어 그곳이 경유점이 된다.
        Assert.True(plan.Foothold.Detour);
        Assert.Equal(138.0f, plan.Foothold.WayX);
        Assert.Equal(114.0f, plan.Foothold.WayY);
        // 벽을 넘어서면 거점까지 직선이 열려 우회가 끝난다.
        world.Anchors.Add(new RawPathPoint(98.0f, 98.0f));
        world.Now += 10;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.False(plan.Foothold.Detour);
        Assert.Equal(137.0f, plan.Foothold.WayX);
        Assert.Equal(115.0f, plan.Foothold.WayY);
        Assert.Equal(world.Now, plan.LastProgress);
        // 우회 걸음 한도(60걸음)를 넘는 먼 길은 고르지 않는다: 틈을 지도 위쪽 끝(y < 16)에만 두면 왕복이 너무 길다.
        AiImprovedWorld far = BaseWorld();
        AiImprovedPlan giveUp = ImprovedPlan();
        Add(far, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        far.Cell = static (x, y) => x >= 90 && x <= 95 && y >= 16 ? AiCell.Foreign : AiCell.Open;
        Evaluate(giveUp, far);
        Assert.False(giveUp.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Blocked, giveUp.Reason);
        // 점유 조회가 없으면 모든 블록이 열려 있고 격자는 출발 블록에서의 맨해튼 걸음이다. 같은 입력은 같은 격자를 낸다.
        AiImprovedWorld open = BaseWorld();
        AiRouteField first = AiImprovedStrategy.BuildAiRouteField(open), second = AiImprovedStrategy.BuildAiRouteField(open);
        Assert.Equal(first.Steps, second.Steps);
        Assert.Equal(first.Parent, second.Parent);
        Assert.Equal(5, first.Steps[At(20, 32)]);
        Assert.Equal(8, first.Steps[At(15, 40)]);
        Assert.Equal(42, first.Steps[At(0, 0)]);
    }

    /// <summary>자원 연결이 먼저이고, 미션이 다리/접근 기능을 끄면 전진하지 않는다. 자원 다리가 오래 할 일이 없으면 공격 거점에 쓴다.</summary>
    [Fact]
    public void GatesEconomyAndAbilities()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        world.ResourcesReady = false;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.EconomyFirst, plan.Reason);
        world.GeyserIdle = true;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid); // 방금 한가해졌을 뿐이다.
        world.Now += Weights.GeyserIdleSeconds - 1;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        world.Now += 1;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(21u, plan.Foothold.Target);
        Assert.Equal(world.Now + Weights.IdleSliceSeconds, plan.IdleGrantUntil);
        // 거점용으로 경로 상태를 쓰는 동안(Overriding)에는 간헐천 관측을 읽지 않고, 내준 시간(90초)이 끝나면 자원 다리에 차례를 돌려준다.
        plan.Overriding = true;
        world.GeyserIdle = false;
        world.Now += Weights.IdleSliceSeconds - 1;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Kept, plan.Reason);
        world.Now += 1;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.EconomyFirst, plan.Reason);
        Assert.True(plan.GeyserIdleSince < 0.0);
        // 자원 다리가 다시 20초 동안 한가하면 또 내주고, 시도할 간헐천이 생기면 내주지 않는다.
        plan.Overriding = false;
        world.GeyserIdle = true;
        world.Now += 2;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        world.Now += Weights.GeyserIdleSeconds;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        AiImprovedWorld busy = BaseWorld();
        AiImprovedPlan waiter = ImprovedPlan();
        Add(busy, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        busy.ResourcesReady = false;
        busy.GeyserIdle = true;
        Evaluate(waiter, busy);
        busy.GeyserIdle = false;
        busy.Now += 30;
        Evaluate(waiter, busy);
        busy.GeyserIdle = true;
        busy.Now += 19;
        Evaluate(waiter, busy);
        // 중간에 할 일이 생겼으므로 한가한 시간을 처음부터 다시 잰다.
        Assert.False(waiter.Foothold.Valid);
        Assert.Equal(AiImprovedReason.EconomyFirst, waiter.Reason);
        world.ResourcesReady = true;
        world.GeyserIdle = false;
        world.Now += 2;
        Evaluate(plan, world);
        world.ResourcesReady = true;
        world.MayAdvance = false;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.AbilityOff, plan.Reason);
        world.MayAdvance = true;
        world.Enemy = 0;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.NoEnemy, plan.Reason);
        // 자원 연결이 덜 끝났어도 지갑이 기준 비용+1200을 넘으면 공격 거점을 열고, 거점이 있는 동안은 기준 비용을 넘는 한 유지한다(경계 진동 방지).
        AiImprovedWorld rich = BaseWorld();
        AiImprovedPlan spender = ImprovedPlan();
        Add(rich, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        rich.ResourcesReady = false;
        rich.BaseCost = 400;
        rich.Wallet = 1600;
        Evaluate(spender, rich);
        Assert.False(spender.Foothold.Valid);
        Assert.Equal(AiImprovedReason.EconomyFirst, spender.Reason);
        rich.Wallet = 1601;
        rich.Now += 2;
        Evaluate(spender, rich);
        Assert.True(spender.Foothold.Valid);
        Assert.Equal(21u, spender.Foothold.Target);
        rich.Wallet = 401;
        rich.Now += 2;
        Evaluate(spender, rich);
        Assert.True(spender.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Kept, spender.Reason);
        rich.Wallet = 400;
        rich.Now += 2;
        Evaluate(spender, rich);
        Assert.False(spender.Foothold.Valid);
        Assert.Equal(AiImprovedReason.EconomyFirst, spender.Reason);
        AiImprovedWorld empty = BaseWorld();
        AiImprovedPlan none = ImprovedPlan();
        Evaluate(none, empty);
        Assert.False(none.Foothold.Valid);
        Assert.Equal(AiImprovedReason.NoTarget, none.Reason);
    }

    /// <summary>회귀 10~13: 자기 사제를 붙잡은 운반체/제단만 구출 표적이 되고, 일반 공격·자원 관문보다 우선하며, 해방되면 가산과 거점이 사라진다.</summary>
    [Fact]
    public void RescuesOwnPriest()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        Add(world, 40, 3, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true); // 자기 사제를 싣고 있는 다른 적(3)의 운반체
        Add(world, 41, 2, AiTargetKind.Carrier, 150, 60, 100);             // 다른 것을 싣고 있거나 빈 운반체
        world.PriestCaptured = true;
        world.ResourcesReady = false; // 자원이 부족해도 구출은 평가한다.
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(40u, plan.Foothold.Target);
        Assert.True(plan.Foothold.Rescue);
        Assert.True(Note(plan, 40).Rescue);
        Assert.False(Note(plan, 41).Rescue);
        Assert.Equal(Weights.CarrierValue + Weights.RescueValue, Note(plan, 40).Value);
        Assert.Equal(Weights.CarrierValue, Note(plan, 41).Value);
        // 다른 운반체에는 구출 가산이 없다.
        Assert.Equal(620, Adjust(plan, 40, 20));
        Assert.Equal(20, Adjust(plan, 41, 20));
        // 지금 받는 피해가 구출 시한(8초) 안에 처리하기에 충분하면 덮였다고 보되, 구출 표적은 중복 감점과 반복 금지를 받지 않는다.
        world.Now += 2;
        world.Units[1].Hp = 60; // 운반체가 초당 20씩 맞고 있다: 8초에 160 ≥ 60.
        Evaluate(plan, world);
        Assert.Equal(1.0, Note(plan, 40).Coverage);
        Assert.Equal(620, Adjust(plan, 40, 20));
        Assert.True(AiImprovedStrategy.AllowAiRepeat(plan, 40));
        // 이미 충분한 화력이 있으면 구출용 다리를 더 놓지 않고, 자원이 먼저라 통상 표적(워크샾)으로도 가지 않는다.
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.AllCovered, plan.Reason);
        // 운반체가 사제를 제단에 넘기면 표적을 제단으로 바꾼다.
        AiImprovedWorld altar = BaseWorld();
        AiImprovedPlan second = ImprovedPlan();
        altar.PriestCaptured = true;
        Add(altar, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        Add(altar, 40, 3, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true);
        Evaluate(second, altar);
        Assert.Equal(40u, second.Foothold.Target);
        Assert.True(second.Foothold.Rescue);
        altar.Units[1].HoldsOwnPriest = false;
        Add(altar, 50, 2, AiTargetKind.Altar, 180, 200, 800, 0, 0, true);
        altar.Now += 2;
        Evaluate(second, altar);
        Assert.True(second.Foothold.Valid);
        Assert.Equal(50u, second.Foothold.Target);
        Assert.True(second.Foothold.Rescue);
        Assert.Equal(2u, second.Generation);
        // 해방(또는 사망)되어 붙잡은 객체가 없으면 구출 거점을 버리고 통상 표적으로 돌아간다.
        altar.Units[^1].HoldsOwnPriest = false;
        altar.PriestCaptured = false;
        altar.Now += 2;
        Evaluate(second, altar);
        Assert.True(second.Foothold.Valid);
        Assert.Equal(21u, second.Foothold.Target);
        Assert.False(second.Foothold.Rescue);
        Assert.Equal(20, Adjust(second, 50, 20));
        // 구출도 손실 상한은 있다: 붙잡은 운반체가 압도적인 화력 안에 있으면 구출 거점을 만들지 않는다.
        AiImprovedWorld deadly = BaseWorld();
        AiImprovedPlan third = ImprovedPlan();
        deadly.PriestCaptured = true;
        Add(deadly, 40, 2, AiTargetKind.Carrier, 150, 128, 100, 0, 0, true);
        Add(deadly, 30, 2, AiTargetKind.Gun, 150, 130, 1000, 200, 42);
        Evaluate(third, deadly);
        Assert.False(third.Foothold.Valid);
        Assert.Equal(AiImprovedReason.TooDangerous, third.Reason);
    }

    /// <summary>회귀 7·8: 도달·실패·정체·손실·표적 소멸에서 거점을 해제하고 표적을 잠시 제외한 뒤 다른 표적을 고른다. 기다리는 동안은 정체로 보지 않는다.</summary>
    [Fact]
    public void ProgressStallAndReplan()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        Add(world, 22, 2, AiTargetKind.Temple, 150, 40, 5000);
        Evaluate(plan, world);
        Assert.Equal(21u, plan.Foothold.Target);
        float fx = plan.Foothold.X, fy = plan.Foothold.Y;
        // 시작점이 아직 없는 진행과 기한 대기는 진척이 아니지만 실패도 아니다.
        Progress(plan, AiFootholdStatus.Advanced, false, -10000, -10000, world.Now + 1);
        Progress(plan, AiFootholdStatus.Waiting, false, 0, 0, world.Now + 2);
        Progress(plan, AiFootholdStatus.Gated, false, 0, 0, world.Now + 3);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(1u, plan.Counters.BridgeTicks);
        Assert.Equal(world.Now, plan.LastProgress);
        // 다리 끝이 가까워지면 진척이다.
        Progress(plan, AiFootholdStatus.Advanced, true, fx - 40, fy, world.Now + 30);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(world.Now + 30, plan.LastProgress);
        Assert.Equal(40.0, plan.BestDistance);
        // 같은 자리에서 멈춰 있어도 재고 보충 기한(45 + 4*6*4 = 141초) 안에는 유지한다.
        Progress(plan, AiFootholdStatus.Advanced, true, fx - 40, fy, world.Now + 30 + 141);
        Assert.True(plan.Foothold.Valid);
        Progress(plan, AiFootholdStatus.Advanced, true, fx - 40, fy, world.Now + 30 + 142);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Failed, plan.Reason);
        Assert.Equal(1u, plan.Counters.Failed);
        // 실패한 표적은 120초 동안 빼고 다른 표적(신전)을 고른다.
        world.Now += 200;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(22u, plan.Foothold.Target);
        Assert.Equal(2u, plan.Generation);
        // 도달: 다리 끝이 4칸 안에 오면 해제하고 45초 동안 그 표적을 뺀다.
        Progress(plan, AiFootholdStatus.Advanced, true, plan.Foothold.X + 3, plan.Foothold.Y, world.Now + 1);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Reached, plan.Reason);
        Assert.Equal(1u, plan.Counters.Reached);
        // 기존 다리 탐색의 실패는 두 번까지 다시 시도하고(진척이 있으면 횟수를 지운다) 세 번 연속이면 포기한다.
        world.Now += 130;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        uint target = plan.Foothold.Target;
        Progress(plan, AiFootholdStatus.Failed, false, 0, 0, world.Now + 1);
        Progress(plan, AiFootholdStatus.Failed, false, 0, 0, world.Now + 2);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(2, plan.SearchFailures);
        Progress(plan, AiFootholdStatus.Advanced, true, plan.Foothold.X - 30, plan.Foothold.Y, world.Now + 3);
        Assert.Equal(0, plan.SearchFailures);
        // 연속 세 번 실패한다.
        for (int index = 0; index < 3; ++index)
        {
            Progress(plan, AiFootholdStatus.Failed, false, 0, 0, world.Now + 4 + index);
        }

        Assert.False(plan.Foothold.Valid);
        Assert.Equal(2u, plan.Counters.Failed);
        Assert.Equal(AiImprovedReason.Failed, plan.Reason);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.True(!plan.Foothold.Valid || plan.Foothold.Target != target);
        // 표적이 파괴되면 거점을 버리고 남은 표적으로 다시 계획한다.
        AiImprovedWorld second = BaseWorld();
        AiImprovedPlan other = ImprovedPlan();
        Add(second, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        Add(second, 22, 2, AiTargetKind.Temple, 150, 40, 5000);
        Evaluate(other, second);
        Assert.Equal(21u, other.Foothold.Target);
        second.Units.RemoveAt(0);
        second.Now += 2;
        Evaluate(other, second);
        Assert.True(other.Foothold.Valid);
        Assert.Equal(22u, other.Foothold.Target);
        Assert.Equal(2u, other.Generation);
        // 손실 한도: 120초 창 안에 자기 사격 시설을 셋 잃으면 거점을 포기하고 180초 동안 새 거점을 열지 않는다. 거점을 바꿔도 손실 기록은 이어진다.
        AiImprovedWorld losing = BaseWorld();
        AiImprovedPlan third = ImprovedPlan();
        Add(losing, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        // 표적과 무관한 곳의 자기 시설 다섯이다.
        for (uint index = 0; index < 5; ++index)
        {
            Add(losing, 10 + index, 1, AiTargetKind.Gun, 40, 100.0f + index, 600, 16, 9);
        }

        Evaluate(third, losing);
        Assert.True(third.Foothold.Valid);
        Assert.Equal(5, third.LastGuns);
        losing.Units.RemoveAt(0);
        losing.Now += 2;
        Evaluate(third, losing);
        Assert.True(third.Foothold.Valid);
        Assert.Single(third.LossTimes);
        // 첫 손실은 창(120초)을 벗어났다.
        losing.Units.RemoveAt(0);
        losing.Now += 130;
        Evaluate(third, losing);
        Assert.True(third.Foothold.Valid);
        Assert.Single(third.LossTimes);
        // 시설 둘을 더 지운다: 창 안의 손실이 셋이 된다.
        for (int index = 0; index < 2; ++index)
        {
            losing.Units.RemoveAt(0);
        }

        losing.Now += 2;
        Evaluate(third, losing);
        Assert.False(third.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Losses, third.Reason);
        Assert.Equal(1u, third.Counters.Losses);
        Assert.Equal(losing.Now + Weights.RetreatSeconds, third.RetreatUntil);
        Assert.Empty(third.LossTimes);
        losing.Now += Weights.RetreatSeconds - 1;
        Evaluate(third, losing);
        Assert.False(third.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Losses, third.Reason);
        // 후퇴 시간과 표적 제외(120초)가 모두 끝나면 다시 계획한다.
        losing.Now += 121;
        Evaluate(third, losing);
        Assert.True(third.Foothold.Valid);
        Assert.Equal(1u, third.Counters.Losses);
    }

    /// <summary>전력 비교: 적 사격 시설의 화력 합이 자기 화력의 1.5배(와 하한 150)를 넘으면 전진하지 않는다. 구출 표적은 예외이고, 작은 적 방어는 자기 화력이 없어도 막지 않는다.</summary>
    [Fact]
    public void DoesNotAdvanceWhenOutgunned()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        // 표적에서 멀리 떨어진 적 아처 열한 기다(화력 합 165). 거점 후보는 그 사거리 밖이다.
        for (uint index = 0; index < 11; ++index)
        {
            Add(world, 30 + index, 2, AiTargetKind.Gun, 200, 40.0f + index, 300, 15, 9);
        }

        Evaluate(plan, world);
        // 자기 화력 0: 165 > max(150, 0)
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Outgunned, plan.Reason);
        Assert.Equal("outgunned", AiImprovedStrategy.AiImprovedReasonName(plan.Reason));
        // 자기 캐논 일곱 기(112)면 165 ≤ 168이라 전진한다.
        for (uint index = 0; index < 7; ++index)
        {
            Add(world, 10 + index, 1, AiTargetKind.Gun, 40, 100.0f + index, 600, 16, 20);
        }

        world.Now += 2;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.Equal(21u, plan.Foothold.Target);
        // 캐논 하나를 잃으면(96 → 144 < 165) 다시 열세라 거점을 버린다.
        world.Units.RemoveAt(0);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Outgunned, plan.Reason);
        // 적 화력이 하한(150) 이하면 자기 화력이 없어도 다리부터 보낸다.
        AiImprovedWorld small = BaseWorld();
        AiImprovedPlan opener = ImprovedPlan();
        Add(small, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        // 아처 열 기(150)다.
        for (uint index = 0; index < 10; ++index)
        {
            Add(small, 30 + index, 2, AiTargetKind.Gun, 200, 40.0f + index, 300, 15, 9);
        }

        Evaluate(opener, small);
        Assert.True(opener.Foothold.Valid);
        // 열세여도 자기 사제 구출은 평가한다.
        AiImprovedWorld rescue = BaseWorld();
        AiImprovedPlan saver = ImprovedPlan();
        rescue.PriestCaptured = true;
        Add(rescue, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        Add(rescue, 40, 2, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true);
        // 멀리 있는 아처 스무 기(300)다.
        for (uint index = 0; index < 20; ++index)
        {
            Add(rescue, 60 + index, 2, AiTargetKind.Gun, 220, 200.0f + index, 300, 15, 9);
        }

        Evaluate(saver, rescue);
        Assert.True(saver.Foothold.Valid);
        Assert.Equal(40u, saver.Foothold.Target);
        Assert.True(saver.Foothold.Rescue);
    }

    /// <summary>마무리(연결 거점): 우세할 때는 통상 거점보다 먼저 적 신전(없으면 사제) 쪽으로 다리를 직접 잇고, 지면이 이어지면 끝낸다. 열세이거나 사격 시설이 없으면 잇지 않는다.</summary>
    [Fact]
    public void LinksToEnemyIslandWhenSuperior()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 100, 3000);
        Add(world, 22, 2, AiTargetKind.Temple, 160, 128, 5000);
        world.LinkTarget = 22;
        world.LinkX = 160;
        world.LinkY = 128;
        Evaluate(plan, world);
        // 자기 사격 시설이 없으면 통상 거점(워크샾)이다.
        Assert.True(plan.Foothold.Valid);
        Assert.False(plan.Foothold.Link);
        Assert.Equal(21u, plan.Foothold.Target);
        Add(world, 10, 1, AiTargetKind.Gun, 40, 120, 600, 16, 20);
        Add(world, 11, 1, AiTargetKind.Gun, 40, 124, 600, 16, 20);
        world.Now += 2;
        Evaluate(plan, world);
        // 우세(32 ≥ 0)하면 유지 시간과 무관하게 신전 중심으로 바로 갈아탄다.
        Assert.True(plan.Foothold.Valid);
        Assert.True(plan.Foothold.Link);
        Assert.Equal(22u, plan.Foothold.Target);
        Assert.Equal(160.0f, plan.Foothold.X);
        Assert.Equal(128.0f, plan.Foothold.Y);
        Assert.Equal(160.0f, plan.Foothold.WayX);
        Assert.False(plan.Foothold.Detour);
        Assert.Equal(2u, plan.Generation);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Link);
        Assert.Equal(AiImprovedReason.Kept, plan.Reason);
        Assert.Equal(2u, plan.Generation);
        // 적 화력(40)이 자기 화력(32)을 넘으면 연결을 그만두고 통상 거점으로 돌아간다.
        Add(world, 30, 2, AiTargetKind.Gun, 220, 220, 600, 40, 9);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.False(plan.Foothold.Link);
        world.Units.RemoveAt(world.Units.Count - 1);
        world.Now += 30;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Link);
        Assert.Equal(22u, plan.Foothold.Target);
        // 지면이 이어지면 도달로 끝내고 그 표적을 잠시 뺀 뒤 통상 거점을 본다.
        world.Linked = true;
        world.Now += 2;
        Evaluate(plan, world);
        Assert.False(plan.Foothold.Valid);
        Assert.Equal(AiImprovedReason.Reached, plan.Reason);
        Assert.Equal(1u, plan.Counters.Reached);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.True(plan.Foothold.Valid);
        Assert.False(plan.Foothold.Link);
        Assert.Equal(21u, plan.Foothold.Target);
        // 구출 표적이 있으면 연결보다 구출이 먼저다. 자원이 먼저인 동안(구출만 허용)에도 연결하지 않는다.
        AiImprovedWorld rescue = BaseWorld();
        AiImprovedPlan saver = ImprovedPlan();
        rescue.PriestCaptured = true;
        rescue.LinkTarget = 22;
        rescue.LinkX = 160;
        rescue.LinkY = 128;
        Add(rescue, 10, 1, AiTargetKind.Gun, 40, 120, 600, 16, 20);
        Add(rescue, 22, 2, AiTargetKind.Temple, 160, 128, 5000);
        Add(rescue, 40, 2, AiTargetKind.Carrier, 120, 60, 100, 0, 0, true);
        Evaluate(saver, rescue);
        Assert.True(saver.Foothold.Valid);
        Assert.True(saver.Foothold.Rescue);
        Assert.False(saver.Foothold.Link);
        Assert.Equal(40u, saver.Foothold.Target);
        AiImprovedWorld poor = BaseWorld();
        AiImprovedPlan waiter = ImprovedPlan();
        poor.ResourcesReady = false;
        poor.LinkTarget = 22;
        poor.LinkX = 160;
        poor.LinkY = 128;
        Add(poor, 10, 1, AiTargetKind.Gun, 40, 120, 600, 16, 20);
        Add(poor, 22, 2, AiTargetKind.Temple, 160, 128, 5000);
        Evaluate(waiter, poor);
        Assert.False(waiter.Foothold.Valid);
        Assert.Equal(AiImprovedReason.EconomyFirst, waiter.Reason);
    }

    /// <summary>거점 진동 방지: 유지 시간 안에는 더 좋은 후보가 생겨도 갈아타지 않고, 그 뒤에도 충분히 더 좋아야 갈아탄다.</summary>
    [Fact]
    public void Hysteresis()
    {
        AiImprovedWorld world = BaseWorld();
        AiImprovedPlan plan = ImprovedPlan();
        Add(world, 22, 2, AiTargetKind.Supply, 150, 128, 700);
        Evaluate(plan, world);
        Assert.Equal(22u, plan.Foothold.Target);
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 120, 3000); // 훨씬 가치 높은 표적이 나타난다.
        world.Now += Weights.MinimumHoldSeconds - 1;
        Evaluate(plan, world);
        Assert.Equal(22u, plan.Foothold.Target);
        Assert.Equal(AiImprovedReason.Kept, plan.Reason);
        world.Now += 2;
        Evaluate(plan, world);
        Assert.Equal(21u, plan.Foothold.Target);
        Assert.Equal(2u, plan.Generation);
        // 비슷한 가치의 표적은 유지 시간이 지나도 갈아타지 않는다.
        Add(world, 23, 2, AiTargetKind.Workshop, 150, 136, 3000);
        world.Now += Weights.MinimumHoldSeconds + 5;
        Evaluate(plan, world);
        Assert.Equal(21u, plan.Foothold.Target);
        Assert.Equal(2u, plan.Generation);
    }

    /// <summary>같은 입력은 같은 결과를 낸다(난수·벽시각을 쓰지 않는다). 관측 문자열의 형식도 고정한다.</summary>
    [Fact]
    public void DeterministicAndDescribed()
    {
        // 같은 순서의 입력으로 계획을 진행한다.
        static string Run()
        {
            AiImprovedWorld world = BaseWorld();
            AiImprovedPlan plan = ImprovedPlan();
            Add(world, 10, 1, AiTargetKind.Gun, 60, 128, 600, 16, 20);
            Add(world, 20, 2, AiTargetKind.Generic, 72, 128, 200);
            Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
            Add(world, 22, 3, AiTargetKind.Temple, 100, 200, 5000);
            // 평가와 다리 진척을 번갈아 다섯 번 적용한다.
            for (int step = 0; step < 5; ++step)
            {
                Evaluate(plan, world);
                if (plan.Foothold.Valid)
                {
                    Progress(plan, AiFootholdStatus.Advanced, true, 70.0 + step * 10, 128, world.Now);
                }

                world.Now += 2;
            }

            return AiImprovedStrategy.DescribeAiImprovedPlan(plan);
        }

        string first = Run();
        Assert.Equal(first, Run());
        Assert.StartsWith("improved\t", first, StringComparison.Ordinal);
        // 탭 수로 열 수(20칸)를 확인한다.
        Assert.Equal(19, first.Count(character => character == '\t'));
        Assert.StartsWith("legacy\tnone\t0\t0", AiImprovedStrategy.DescribeAiImprovedPlan(new AiImprovedPlan()), StringComparison.Ordinal);
    }

    /// <summary>연결 계층: 등록/삭제 수명, 기존 전략 AI에는 hook을 부르지 않는 것, 평가 주기, 거점 전환 때의 경로 초기화를 확인한다.</summary>
    [Fact]
    public void DirectorLifetimeAndPathSwitch()
    {
        double now = 100;
        int worlds = 0, resets = 0, advances = 0;
        AiFootholdStatus status = AiFootholdStatus.Advanced;
        float pathX = -10000, pathY = -10000;
        bool pathValid = false;
        AiImprovedWorld world = BaseWorld();
        Add(world, 21, 2, AiTargetKind.Workshop, 150, 128, 3000);
        var logs = new List<string>();
        float lastX = 0, lastY = 0;
        var hooks = new AiImprovedDirectorHooks
        {
            World = _ => { ++worlds; world.Now = now; return world; },
            Advance = (_, x, y) => { ++advances; lastX = x; lastY = y; return status; },
            ResetPath = _ => ++resets,
            PathPoint = (uint _, out float x, out float y) => { x = pathX; y = pathY; return pathValid; },
            Log = (_, text) => logs.Add(text),
        };
        var director = new AiImprovedDirector(() => now, hooks);
        director.Register(0x1000, 1, AiPolicy.Legacy1078);
        director.Register(0x2000, 2, AiPolicy.Improved20);
        Assert.Equal(2, director.Size());
        Assert.Equal(AiPolicy.Legacy1078, director.Policy(0x1000));
        Assert.Equal(AiPolicy.Improved20, director.Policy(0x2000));
        Assert.Equal(AiPolicy.Legacy1078, director.Policy(0x3000));
        // 기존 전략 AI: 어떤 hook도 부르지 않고 입력을 그대로 돌려준다.
        director.Update(0x1000);
        Assert.False(director.Bridges(0x1000));
        Assert.Equal(30, director.AdjustScore(0x1000, 21, 30));
        Assert.True(director.AllowRepeat(0x1000, 21));
        director.NoteDeployment(0x1000, 21, 16.0f);
        Assert.Equal(0, worlds);
        Assert.Equal(0, resets);
        Assert.Equal(0, advances);
        Assert.Empty(Assert.IsType<AiImprovedPlan>(director.Plan(0x1000)).Reservations);
        // 개선 전략 AI: 첫 Update에서 평가하고 주기(2초) 전에는 다시 평가하지 않는다.
        director.Update(0x2000);
        director.Update(0x2000);
        AiImprovedPlan plan = Assert.IsType<AiImprovedPlan>(director.Plan(0x2000));
        Assert.Equal(1, worlds);
        Assert.True(plan.Foothold.Valid);
        Assert.Single(logs);
        now += 1.9;
        director.Update(0x2000);
        Assert.Equal(1, worlds);
        now += 0.2;
        director.Update(0x2000);
        // 결론이 selected에서 kept로 바뀔 때만 한 줄 더 남긴다.
        Assert.Equal(2, worlds);
        Assert.Equal(2, logs.Count);
        Assert.Equal(70, director.AdjustScore(0x2000, 21, 30));
        Assert.Same(plan, director.PlanOfOwner(2));
        Assert.Null(director.PlanOfOwner(7));
        // 거점이 생기면 경로 상태를 한 번 초기화하고 그 좌표로 기존 다리 진행을 부른다.
        Assert.True(director.Bridges(0x2000));
        Assert.Equal(1, resets);
        Assert.Equal(1, advances);
        Assert.Equal(plan.Foothold.X, lastX);
        Assert.Equal(plan.Foothold.Y, lastY);
        // 직선으로 닿는 거점이면 경유점은 거점 자체다(디렉터는 경유점으로 진행한다).
        Assert.Equal(plan.Foothold.WayX, lastX);
        Assert.Equal(plan.Foothold.WayY, lastY);
        Assert.False(plan.Foothold.Detour);
        Assert.True(director.Bridges(0x2000));
        Assert.Equal(1, resets);
        Assert.Equal(2, advances);
        Assert.True(plan.Overriding);
        // 도달하면 경로 상태를 다시 초기화하고 다음 프레임부터 기존 다리 전략에 넘긴다.
        pathValid = true;
        pathX = lastX + 1;
        pathY = lastY;
        Assert.True(director.Bridges(0x2000));
        Assert.Equal(2, resets);
        Assert.False(plan.Foothold.Valid);
        Assert.False(plan.Overriding);
        Assert.False(director.Bridges(0x2000));
        Assert.Equal(2, resets);
        Assert.Equal(3, advances);
        // 삭제하면 계획이 사라지고, 같은 token을 다시 등록해도 이전 계획이 붙지 않는다.
        director.NoteDeployment(0x2000, 21, 16.0f);
        Assert.Single(plan.Reservations);
        director.Forget(0x2000);
        Assert.Null(director.Plan(0x2000));
        Assert.Equal(1, director.Size());
        Assert.Equal(30, director.AdjustScore(0x2000, 21, 30));
        director.Register(0x2000, 2, AiPolicy.Improved20);
        AiImprovedPlan fresh = Assert.IsType<AiImprovedPlan>(director.Plan(0x2000));
        Assert.Empty(fresh.Reservations);
        Assert.Empty(fresh.Holds);
        Assert.Equal(0u, fresh.Counters.Evaluations);
        Assert.False(fresh.Foothold.Valid);
        director.Register(0, 3, AiPolicy.Improved20);
        Assert.Equal(2, director.Size()); // 0 token은 등록하지 않는다.
        director.Clear();
        Assert.Equal(0, director.Size());
    }

    /// <summary>개선 전략 AI가 있는데 필요한 hook이 비어 있으면 빈 성공으로 넘어가지 않고 명시 실패한다. 기존 전략 AI만 있으면 hook 없이도 아무 일도 하지 않는다.</summary>
    /// <remarks>2026-12-24 DN 추가 시험이다(cpppj AiImprovedDirector.cpp의 Need 계약).</remarks>
    [Fact]
    public void DirectorWithoutHooksOnlyServesLegacy()
    {
        var director = new AiImprovedDirector(() => 0.0, new AiImprovedDirectorHooks());
        director.Register(0x1000, 1, AiPolicy.Legacy1078);
        director.Update(0x1000);
        Assert.False(director.Bridges(0x1000));
        director.Register(0x2000, 2, AiPolicy.Improved20);
        Assert.Throws<InvalidOperationException>(() => director.Update(0x2000));
    }

    /// <summary>기존 다리 전략의 Foothold: Update와 같은 관문(신전·그래프·BUILD_BRIDGES·디버그 금지)과 재고 갱신·기한(+5b0)을 거친 뒤에만 지정 좌표로 기존 Advance를 부르고, 본체는 스스로 쓰지 않는다.</summary>
    [Fact]
    public void BridgeFootholdUsesNativeGatesAndAdvance()
    {
        var memory = new RawAiBrainMemory(0x54000000u, bytes => bytes.Fill(0));
        uint token = memory.Allocate(RawAiBrainConstructor.BytesCount);
        var pool = new RawSidPool(32768);
        OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var random = new GameRandom(1u);
        double now = 100;
        bool checking = false, disabled = false, advanced = true;
        var trace = new List<string>();
        var hooks = new AiBridgeStrategyHooks
        {
            Technology = owner => { trace.Add("technology:" + owner); return new Sid(7); },
            Refresh = (_, parent) => trace.Add("refresh:" + parent.Value),
            Advance = (_, point) => { trace.Add("advance:" + (int)point.X + "," + (int)point.Y); return advanced; },
        };
        var strategies = new RawAiBridgeStrategies(memory, pool, types, random, new AiBridgeStrategyGlobals
        {
            Now = () => now,
            MapLimit = () => 256,
            InvalidGraph = () => 255u,
            Checking = () => checking,
            Disabled = () => disabled,
            GeyserLog = () => 29u,
        }, hooks);
        // 본체의 지정 DWORD만 쓴다.
        void Field(int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(memory.Bytes(token).AsSpan(at, 4), value);
        // 다음 행동 기한(+5b0 QWORD)이다.
        void Deadline(double value)
        {
            ulong bits = BitConverter.DoubleToUInt64Bits(value);
            Field(0x5b0, (uint)bits);
            Field(0x5b4, (uint)(bits >> 32));
        }

        var point = new RawPathPoint(150, 120);
        // 원본 목표·다리 표적·명시 좌표의 표식이다.
        Field(0x260, 1);
        Field(0x2d4, 2);
        Field(0x3cc, 77);
        Field(0xaf0, 0x41200000u);
        Assert.Equal(AiFootholdStatus.Gated, strategies.Foothold(token, point)); // 신전(+294)이 없다.
        Assert.Empty(trace);
        Field(0x294, 9);
        Field(0x298, 255);
        Assert.Equal(AiFootholdStatus.Gated, strategies.Foothold(token, point)); // 그래프가 무효다.
        Field(0x298, 3);
        Assert.Equal(AiFootholdStatus.Gated, strategies.Foothold(token, point)); // BUILD_BRIDGES(0x1000)가 꺼져 있다.
        Field(0x248, 0x1000);
        checking = disabled = true;
        Assert.Equal(AiFootholdStatus.Gated, strategies.Foothold(token, point)); // 디버그 다리 금지다.
        Assert.Empty(trace);
        disabled = false;
        Deadline(200);
        Assert.Equal(AiFootholdStatus.Waiting, strategies.Foothold(token, point)); // 재고는 갱신하되 기한 전에는 진행하지 않는다.
        Assert.Equal(["technology:1", "refresh:7"], trace);
        Deadline(100);
        trace.Clear();
        Assert.Equal(AiFootholdStatus.Failed, strategies.Foothold(token, new RawPathPoint(0, 120))); // 지도 밖 좌표로는 Advance를 부르지 않는다.
        Assert.Equal(2, trace.Count);
        byte[] before = memory.Bytes(token).ToArray();
        trace.Clear();
        Assert.Equal(AiFootholdStatus.Advanced, strategies.Foothold(token, point));
        Assert.Equal(["technology:1", "refresh:7", "advance:150,120"], trace);
        advanced = false;
        Assert.Equal(AiFootholdStatus.Failed, strategies.Foothold(token, point)); // 기존 Advance의 시간 초과다.
        Assert.Equal(before, memory.Bytes(token)); // 원본 목표(+2d4)·+af0/+af4를 포함해 본체를 스스로 바꾸지 않는다.
    }

    /// <summary>Foothold를 부르지 않는 기존 Update 경로는 같은 본체·같은 hook에서 Foothold 추가 전과 같은 순서로만 하위를 부른다(목표 2의 재고 갱신까지).</summary>
    /// <remarks>2026-12-24 DN 추가 시험이다. Foothold는 새 공개 메서드일 뿐 Update의 분기를 바꾸지 않았음을 고정한다.</remarks>
    [Fact]
    public void BridgeUpdateIsUntouchedByFoothold()
    {
        var memory = new RawAiBrainMemory(0x55000000u, bytes => bytes.Fill(0));
        uint token = memory.Allocate(RawAiBrainConstructor.BytesCount);
        var trace = new List<string>();
        var strategies = new RawAiBridgeStrategies(memory, new RawSidPool(32768), Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(), new GameRandom(1u),
            new AiBridgeStrategyGlobals { Now = () => 100.0, MapLimit = () => 256, InvalidGraph = () => 255u, Checking = () => false, Disabled = () => false, GeyserLog = () => 29u },
            new AiBridgeStrategyHooks
            {
                Technology = owner => { trace.Add("technology:" + owner); return new Sid(7); },
                Refresh = (_, parent) => trace.Add("refresh:" + parent.Value),
                Advance = (_, _) => { trace.Add("advance"); return true; },
            });
        Span<byte> raw = memory.Bytes(token);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(0x260, 4), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(0x294, 4), 9);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(0x298, 4), 3);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(0x248, 4), 0x1000);
        byte[] before = memory.Bytes(token).ToArray();
        // 목표(+2d4)가 0이면 원본 Update는 재고 갱신만 하고 어떤 전략도 실행하지 않는다.
        strategies.Update(token);
        Assert.Equal(["technology:1", "refresh:7"], trace);
        Assert.Equal(before, memory.Bytes(token));
    }
}
