using Netstorm.Core.Original;
using Xunit;

// 20차 개선 AI의 사제 안전 판단(DN-AISAFE-1)을 게임 실행 없이 검사한다. 항목과 수치는 cpppj tests/AiPriestSafetyTests.cpp(CP1592)와 같다.
// (2026-12-29 신규: DN 2.503)
namespace Netstorm.Core.Tests;

/// <summary>위험도·경로·허용 기준·피난처와 기존 이동 요청을 감싸는 연결 계층을 확인한다.</summary>
public sealed class AiPriestSafetyTests
{
    /// <summary>시험용 AI 본체 번호다.</summary>
    private const uint Token = 0x1000;
    /// <summary>시험용 사제 번호다.</summary>
    private const uint Priest = 50;
    /// <summary>기본 수치다.</summary>
    private static AiPriestSafetyWeights W => AiPriestSafetyWeights.Default;

    /// <summary>적 시설 하나를 만든다. 기본은 사거리 안이면 어느 쪽이든 쏘는 시설이다.</summary>
    private static AiImprovedUnit Gun(float x, float y, float dps, float range, AiGunArc arc = AiGunArc.Any, int facing = 0) => new() { Sid = 100, Owner = 2, X = x, Y = y, Hp = 500, MaxHp = 500, Dps = dps, Range = range, Kind = AiTargetKind.Gun, Arc = arc, Facing = facing };

    /// <summary>사제 한 명과 이동 경계를 흉내 낸 장면이다. 이동은 직선이고 한 칸에 0.5초가 걸린다. 신전은 (40,40)이다.</summary>
    private sealed class Scene
    {
        /// <summary>게임 시각이다.</summary>
        public double Now = 100;
        /// <summary>개선 AI인지, 움직이면 안 되는지, 갈 수 있는지다.</summary>
        public bool Improved = true, Occupied, Reachable = true;
        /// <summary>사제의 위치다.</summary>
        public float X = 40, Y = 40;
        /// <summary>안전 상태다.</summary>
        public AiPriestPlan Plan = new();
        /// <summary>진행 중인 경로다.</summary>
        public List<AiPriestRoutePoint> Route = [];
        /// <summary>호출 순서다.</summary>
        public List<string> Trace = [];
        /// <summary>목적지까지의 직선 경로를 만든다.</summary>
        private void Walk(float x, float y) { double length = Math.Sqrt((double)(x - X) * (x - X) + (double)(y - Y) * (y - Y)); Route = Reachable ? [new(X, Y, Now), new(x, y, Now + length * 0.5)] : []; }
        /// <summary>현재 장면을 빌린 판단기다.</summary>
        public AiPriestGuard Guard() => new(() => Now, new AiPriestGuardHooks
        {
            Plan = token => Improved && token == Token ? Plan : null, Priest = sid => sid == Priest, Position = _ => new RawPathPoint(X, Y), HitPoints = _ => 100, Occupied = _ => Occupied, Route = _ => Route,
            Stop = _ => { Route = []; Trace.Add("stop"); }, Home = (_, _) => { Trace.Add("home"); if (Math.Sqrt((X - 40) * (X - 40) + (Y - 40) * (Y - 40)) > 3) Walk(40, 40); }, // 신전 곁이면 원래 복귀가 아무 일도 하지 않는다.
        });
        /// <summary>원래 이동 하나를 흉내 낸다.</summary>
        public Action To(float x, float y) => () => { Trace.Add("move"); Walk(x, y); };
    }

    /// <summary>사거리 여유, 죽은 시설, 방향이 제한된 시설을 구별한다.</summary>
    [Fact]
    public void ThreatFollowsRangeAndArc()
    {
        var guns = new List<AiImprovedUnit> { Gun(100, 100, 10, 12) };
        Assert.Equal(10, AiPriestSafety.ThreatAt(guns, 110, 100, W)); Assert.Equal(10, AiPriestSafety.ThreatAt(guns, 113.5, 100, W)); Assert.Equal(0, AiPriestSafety.ThreatAt(guns, 113.6, 100, W));
        guns.Add(Gun(120, 100, 6, 12)); Assert.Equal(16, AiPriestSafety.ThreatAt(guns, 110, 100, W)); guns[1].Hp = 0; Assert.Equal(10, AiPriestSafety.ThreatAt(guns, 110, 100, W));
        AiImprovedUnit cross = Gun(100, 100, 8, 12, AiGunArc.Cross);
        // 십자 사격 범위에 드는 지점과 벗어난 지점을 검사한다.
        foreach ((double x, double y, bool hit) in new[] { (110.0, 101.0, true), (100, 90, true), (90, 98, true), (101, 112, true), (107, 107, false), (114, 100, false) }) Assert.Equal(hit, AiPriestSafety.InFire(cross, x, y, W));
        (double X, double Y)[] front = [(100, 90), (110, 100), (100, 110), (90, 100)];
        // 놓인 방향마다 앞만 위험하고 뒤와 옆은 안전하다.
        // 발사기가 향한 네 방향마다 앞쪽 지점만 사정 범위인지 확인한다.
        for (int side = 0; side < 4; side++) for (int other = 0; other < 4; other++) Assert.Equal(side == other, AiPriestSafety.InFire(Gun(100, 100, 8, 12, AiGunArc.Line, side * 2), front[other].X, front[other].Y, W));
        AiImprovedUnit cone = Gun(100, 100, 8, 12, AiGunArc.Cone, 1);
        Assert.True(AiPriestSafety.InFire(cone, 106, 94, W)); Assert.False(AiPriestSafety.InFire(cone, 94, 106, W)); Assert.False(AiPriestSafety.InFire(cone, 110, 100, W)); Assert.True(AiPriestSafety.InFire(cone, 99, 100, W));
    }

    /// <summary>경로 피해는 위험한 구간에 머무는 시간만 세고, 체력이 낮을수록 엄격하다.</summary>
    [Fact]
    public void RouteDamageAndAcceptance()
    {
        AiImprovedUnit[] guns = [Gun(50, 40, 10, 3.5F)];
        Assert.InRange(AiPriestSafety.RouteDamage(guns, [new(40, 40, 100), new(60, 40, 110)], W), 49, 51); Assert.Equal(0, AiPriestSafety.RouteDamage(guns, [new(40, 60, 100), new(60, 60, 110)], W)); Assert.Equal(0, AiPriestSafety.RouteDamage(guns, [new(50, 40, 100)], W));
        Assert.True(AiPriestSafety.Accepts(25, 100, W.EnterRatio)); Assert.False(AiPriestSafety.Accepts(25, 99, W.EnterRatio)); Assert.False(AiPriestSafety.Accepts(25, 40, W.EnterRatio)); Assert.True(AiPriestSafety.Accepts(0, 1, 0.25)); Assert.False(AiPriestSafety.Accepts(0.1, 1, 0.25));
    }

    /// <summary>건설 후보: 안전한 다른 자리가 남고, 위험한 합법 자리는 가장 덜 위험한 것만 기억한다.</summary>
    [Fact]
    public void CandidatesKeepSafeAlternative()
    {
        // 위치가 합법인지 물은 횟수를 세고 항상 합법이라고 답한다.
        var scene = new Scene(); scene.Plan.Guns = [Gun(100, 100, 20, 10), Gun(104, 100, 5, 40)]; AiPriestGuard guard = scene.Guard(); int asked = 0; bool Legal() { asked++; return true; }
        guard.BeginSearch(Token); Assert.True(guard.Candidate(Token, Priest, 40, 40, Legal)); Assert.Equal(1, asked);
        Assert.False(guard.Candidate(Token, Priest, 100, 95, Legal)); Assert.Equal((2, 25.0), (asked, scene.Plan.FallbackThreat)); Assert.False(guard.Candidate(Token, Priest, 101, 95, Legal)); Assert.Equal(2, asked);
        Assert.False(guard.Candidate(Token, Priest, 120, 100, Legal)); Assert.Equal((3, 5.0), (asked, scene.Plan.FallbackThreat)); Assert.False(guard.Candidate(Token, Priest, 121, 100, () => false)); Assert.Equal(120, scene.Plan.FallbackX);
        Assert.False(guard.Settle(Token, false, out _)); Assert.True(guard.Settle(Token, true, out RawPathPoint spot)); Assert.Equal(120, spot.X); Assert.False(scene.Plan.LastResort); Assert.False(guard.Settle(Token, true, out _));
    }

    /// <summary>다시 세울 때 안전한 곳이 없으면 가장 덜 위험한 자리로 가되, 쓰러질 만큼 위험하면 가지 않는다.</summary>
    [Theory]
    [InlineData(36.0F, true)]
    [InlineData(37.0F, false)]
    public void RebuildUsesLeastDangerousSpot(float dps, bool goes)
    {
        var scene = new Scene(); scene.Plan.Rebuilding = true; scene.Plan.Guns = [Gun(60, 40, dps, 40)]; AiPriestGuard guard = scene.Guard();
        guard.BeginSearch(Token); Assert.False(guard.Candidate(Token, Priest, 41, 40, () => true)); Assert.True(guard.Settle(Token, false, out RawPathPoint spot)); Assert.True(scene.Plan.LastResort);
        Assert.Equal(goes, guard.Build(Token, Priest, spot.X, spot.Y, scene.To(spot.X, spot.Y))); if (!goes) { Assert.Equal(["move", "stop", "home"], scene.Trace); return; } // 자리의 74는 견디지만 가는 동안의 18.5를 더하면 허용 비율을 넘는다.
        scene.X = 41; scene.Route = []; scene.Now += 1; Assert.False(guard.Watch(Token, Priest)); // 도착한 뒤 곧바로 물러나지 않아 실제로 지을 수 있다.
        scene.X = 44; scene.Plan.ErrandX = 44; scene.Now += 2; Assert.True(guard.Watch(Token, Priest)); Assert.Equal(("home", 0u), (scene.Trace[^1], scene.Plan.Retreats)); // 건설을 시작할 시간이 지나면 신전으로 돌아간다.
    }

    /// <summary>목적지와 경로를 따로 거부해 신전으로 돌려보내고, 거부한 자리는 잠시 뺀다. 채집도 같은 규칙이다.</summary>
    [Fact]
    public void RefusesDangerousSpotAndRoute()
    {
        var scene = new Scene(); scene.Plan.Guns = [Gun(60, 40, 10, 5)]; AiPriestGuard guard = scene.Guard();
        Assert.False(guard.Build(Token, Priest, 62, 40, scene.To(62, 40))); Assert.Equal(["home"], scene.Trace); Assert.Empty(scene.Route); Assert.Equal(1u, scene.Plan.RefusedMoves);
        Assert.False(guard.Build(Token, Priest, 80, 40, scene.To(80, 40))); Assert.Equal(["home", "move", "stop", "home"], scene.Trace); Assert.False(guard.Build(Token, Priest, 81, 40, scene.To(81, 40))); Assert.Equal((5, 2u), (scene.Trace.Count, scene.Plan.RefusedMoves));
        Assert.True(guard.Build(Token, Priest, 40, 80, scene.To(40, 80))); scene.Now += 31; Assert.False(AiPriestSafety.Held(scene.Plan, 80, 40, scene.Now, W));
        var miner = new Scene(); miner.Plan.Guns = [Gun(60, 40, 10, 5)]; AiPriestGuard collect = miner.Guard(); Assert.False(collect.Allows(Token, Priest, 62, 40)); Assert.True(collect.Allows(Token, Priest, 40, 60));
        Assert.False(collect.Collect(Token, Priest, 62, 40, miner.To(62, 40))); Assert.False(collect.Collect(Token, Priest, 80, 40, miner.To(80, 40))); Assert.True(collect.Collect(Token, Priest, 40, 60, miner.To(40, 60))); Assert.Equal(AiPriestErrand.Collect, miner.Plan.Errand);
    }

    /// <summary>하러 가는 길이 위험해지면 신전으로 돌아가고, 신전 쪽이 더 위험해도 계속 돌아간다. 일하는 중에는 끊지 않는다.</summary>
    [Fact]
    public void ReturnsWhenRouteBecomesDangerous()
    {
        var scene = new Scene(); AiPriestGuard guard = scene.Guard(); Assert.True(guard.Build(Token, Priest, 80, 40, scene.To(80, 40))); scene.Trace.Clear(); scene.X = 60; scene.Route = [new(60, 40, 110), new(80, 40, 120)]; scene.Now = 110;
        Assert.False(guard.Watch(Token, Priest)); scene.Plan.Guns = [Gun(80, 40, 10, 8)]; Assert.False(guard.Watch(Token, Priest)); scene.Now += 0.5; Assert.True(guard.Watch(Token, Priest)); Assert.Equal(["stop", "home"], scene.Trace); Assert.Equal((AiPriestErrand.None, 1u), (scene.Plan.Errand, scene.Plan.Retreats));
        scene.Plan.Guns = [Gun(40, 40, 50, 60)]; scene.Now += 0.5; Assert.False(guard.Watch(Token, Priest)); Assert.Equal(2, scene.Trace.Count);
        var busy = new Scene(); AiPriestGuard worker = busy.Guard(); Assert.True(worker.Build(Token, Priest, 80, 40, busy.To(80, 40))); busy.Trace.Clear(); busy.Plan.Guns = [Gun(80, 40, 50, 8)]; busy.Occupied = true; busy.Now += 1; Assert.False(worker.Watch(Token, Priest)); Assert.Empty(busy.Trace);
    }

    /// <summary>신전 곁의 사제는 신전이 공격받아도 떠나지 않고, 건설을 마치면 신전으로 돌아온다. 미션 대본의 이동은 막지 않는다.</summary>
    [Fact]
    public void StaysAtTempleUnderFire()
    {
        var scene = new Scene { X = 42 }; scene.Plan.Guns = [Gun(45, 40, 90, 40)]; AiPriestGuard guard = scene.Guard();
        // 살피는 간격을 여러 번 지나도 움직이지 않는다.
        for (int turn = 0; turn < 5; turn++) { scene.Now += 1; Assert.False(guard.Watch(Token, Priest)); Assert.Empty(scene.Trace); Assert.Empty(scene.Route); }
        var done = new Scene(); AiPriestGuard builder = done.Guard(); Assert.True(builder.Build(Token, Priest, 60, 40, done.To(60, 40))); done.X = 60; done.Route = []; done.Trace.Clear(); done.Now = 111; Assert.False(builder.Watch(Token, Priest)); // 도착은 110초이며 2초 동안 건설을 시작하게 둔다.
        done.Now = 112.5; Assert.True(builder.Watch(Token, Priest)); Assert.Equal(["home"], done.Trace); Assert.Equal((40F, 0u), (done.Route[^1].X, done.Plan.Retreats));
        var pushed = new Scene(); AiPriestGuard mason = pushed.Guard(); Assert.True(mason.Build(Token, Priest, 60, 40, pushed.To(60, 40))); pushed.X = 57; pushed.Y = 44; pushed.Route = []; pushed.Trace.Clear(); pushed.Now = 112.5; Assert.True(mason.Watch(Token, Priest)); Assert.Equal(["home"], pushed.Trace); // 새 건물이 옆으로 밀어낸 자리에서도 돌아온다.
        var scripted = new Scene { Route = [new(40, 40, 100), new(80, 80, 130)] }; scripted.Plan.Guns = [Gun(80, 80, 50, 10)]; Assert.False(scripted.Guard().Watch(Token, Priest)); Assert.Empty(scripted.Trace); Assert.Equal(2, scripted.Route.Count);
        var taken = new Scene(); AiPriestGuard guide = taken.Guard(); Assert.True(guide.Build(Token, Priest, 60, 40, taken.To(60, 40))); taken.Trace.Clear(); taken.Route = [new(50, 40, 105), new(80, 80, 130)]; taken.Now = 105; Assert.False(guide.Watch(Token, Priest)); Assert.Equal(AiPriestErrand.None, taken.Plan.Errand); Assert.Empty(taken.Trace); // 건설하러 가던 중에 옮겨도 막지 않는다.
    }

    /// <summary>채집을 그만두는 기준은 시작하는 기준보다 느슨하다.</summary>
    [Fact]
    public void LeavingNeedsMoreDangerThanEntering()
    {
        var scene = new Scene(); AiPriestGuard guard = scene.Guard(); Assert.True(guard.Collect(Token, Priest, 70, 40, scene.To(70, 40))); scene.X = 70; scene.Route = []; scene.Trace.Clear(); scene.Now = 130; scene.Plan.Guns = [Gun(72, 40, 10, 10)];
        Assert.False(guard.Allows(Token, Priest, 70, 40)); Assert.False(guard.Watch(Token, Priest)); scene.Now += 1; scene.Plan.Guns[0].Dps = 15; Assert.True(guard.Watch(Token, Priest)); Assert.Equal(["home"], scene.Trace);
    }

    /// <summary>기존 전략 AI와 사제가 아닌 운반체는 원래 이동만 하고 아무것도 묻지 않는다.</summary>
    [Theory]
    [InlineData(true, 77u)]
    [InlineData(false, Priest)]
    public void LegacyAndCarriersAreUntouched(bool improved, uint actor)
    {
        var scene = new Scene { Improved = improved }; scene.Plan.Guns = [Gun(40, 40, 90, 90)]; AiPriestGuard guard = scene.Guard(); int legal = 0;
        Assert.True(guard.Build(Token, actor, 60, 40, scene.To(60, 40))); Assert.True(guard.Collect(Token, actor, 60, 40, scene.To(60, 40))); Assert.Equal(["move", "move"], scene.Trace);
        Assert.True(guard.Allows(Token, actor, 60, 40)); Assert.True(guard.Candidate(Token, actor, 60, 40, () => { legal++; return true; })); Assert.False(guard.Watch(Token, actor)); Assert.Equal(1, legal); Assert.Empty(scene.Plan.Holds);
    }

    /// <summary>스냅샷에서는 땅을 쏠 수 있는 적의 살아 있는 시설만 옮기고, 신전이나 워크샾이 없으면 다시 세우는 중으로 본다.</summary>
    [Fact]
    public void PlanUpdateFromSnapshot()
    {
        var world = new AiImprovedWorld { Owner = 1, OwnWorkshops = 1 }; world.Hostile[2] = true; world.TempleAlive[1] = true;
        AiImprovedUnit own = Gun(10, 10, 5, 5), ally = Gun(11, 10, 5, 5), dead = Gun(12, 10, 5, 5), wall = Gun(13, 10, 0, 0), tower = Gun(14, 10, 35, 15); own.Owner = 1; ally.Owner = 3; dead.Hp = 0; wall.Kind = AiTargetKind.Blocker; tower.HitsGround = false; world.Units.AddRange([own, Gun(9, 10, 5, 5), ally, dead, wall, tower]);
        var plan = new AiPriestPlan(); plan.Holds.Add(new(1, 2, 500)); AiPriestSafety.Update(plan, world); Assert.Equal(9, Assert.Single(plan.Guns).X); Assert.False(plan.Rebuilding); Assert.Single(plan.Holds);
        world.OwnWorkshops = 0; AiPriestSafety.Update(plan, world); Assert.True(plan.Rebuilding); world.OwnWorkshops = 2; world.TempleAlive[1] = false; AiPriestSafety.Update(plan, world); Assert.True(plan.Rebuilding);
    }
}
