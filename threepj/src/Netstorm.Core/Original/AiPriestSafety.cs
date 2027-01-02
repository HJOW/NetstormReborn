// 20차 개선 AI: 자기 사제가 위험한 곳으로 채집하거나 건설하러 가지 않게 하는 판단이다. 규칙과 예외는 docs/ai-priest-safety-contract-20261229.md에 있다.
// 사제는 신전 곁이 제자리다. 신전이 공격받아도 다른 곳으로 달아나지 않는다. 회수·제단·희생 의식·미션 대본의 이동에는 관여하지 않는다.
// AiPriestSafety는 세션·난수·벽시각에 의존하지 않는 순수 계산이고, AiPriestGuard는 그 계산을 기존 사제 행동의 채집·건설 요청 앞뒤에 끼워 넣는 연결 계층이다.
// 사용법: AiImprovedDirector가 평가 주기마다 AiPriestPlan의 위협 자료를 채운다. 세션은 건설 후보마다 Candidate, 탐색 뒤 Settle, 이동 요청 자리에서 Build/Collect,
//         프레임마다 사제 행동 앞에서 Watch를 부른다. 기존 전략 AI에는 계획이 없어 모든 호출이 원래 동작을 그대로 한다.
// 근거: cpppj src/o/AiPriestSafety.h/.cpp(CP1592)이며 수치와 판단 순서가 같다. (2026-12-29 신규: DN 2.503 DN-AISAFE-1)
using System.Globalization;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 AiGunArc, AiPriestErrand, AiPriestSafetyWeights 등 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>사격 시설이 쏠 수 있는 방향의 모양이다. 사제 안전 판단만 읽으며 거점 계산은 거리만 본다.</summary>
/// <remarks>2026-12-29 DN 2.503에서 cpppj AiGunArc를 옮겼다.</remarks>
public enum AiGunArc : byte
{
    /// <summary>사거리 안이면 어느 쪽이든 쏜다(윈드 아처가 아닌 아처, 새집).</summary>
    Any,
    /// <summary>동서남북 네 직선으로만 쏜다(방향을 바꾸는 캐논).</summary>
    Cross,
    /// <summary>놓인 방향의 한 직선으로만 쏜다(레인·썬더 캐논).</summary>
    Line,
    /// <summary>보는 방향 둘레의 부채꼴로 쏜다(윈드 아처).</summary>
    Cone,
}

/// <summary>사제가 가려는 까닭이다. 머무는 시간과 감수할 위험이 다르다.</summary>
/// <remarks>2026-12-29 DN 2.503에서 cpppj AiPriestErrand를 옮겼다.</remarks>
public enum AiPriestErrand : byte
{
    /// <summary>허락한 채집이나 건설이 없다. 신전 곁에 있거나 원래 행동이 정한 다른 일을 한다.</summary>
    None,
    /// <summary>건물을 세운다.</summary>
    Build,
    /// <summary>신전이나 워크샾이 하나도 없어 다시 세운다.</summary>
    Rebuild,
    /// <summary>간헐천이나 크리스털을 거둔다.</summary>
    Collect,
}

/// <summary>사제 안전 수치다. 네 판본(cpppj·dotnetpj·webpj/elecpj)이 같은 값을 쓴다.</summary>
/// <remarks>2026-12-29 DN 2.503에서 cpppj AiPriestSafetyWeights를 옮겼다.</remarks>
public sealed class AiPriestSafetyWeights
{
    /// <summary>네 판본이 공유하는 기본 수치다.</summary>
    public static AiPriestSafetyWeights Default { get; } = new();
    /// <summary>시설의 사거리에 더하는 여유 칸이다.</summary>
    public double RangeMargin { get; init; } = 1.5;
    /// <summary>캐논 사선의 중심에서 양쪽으로 위험하다고 보는 칸 수다.</summary>
    public double LineHalfWidth { get; init; } = 2.5;
    /// <summary>윈드 아처가 보는 방향에서 양쪽으로 위험하다고 보는 각도의 코사인이다(실제 30도에 여유 10도를 더한 40도).</summary>
    public double ConeCosine { get; init; } = 0.766044443118978;
    /// <summary>이동하거나 서 있는 사제를 다시 살피는 간격(게임 초)이다.</summary>
    public double CheckSeconds { get; init; } = 0.5;
    /// <summary>보통 건설 자리에서 견뎌야 한다고 보는 시간이다. 새 건물도 함께 공격받으므로 넉넉히 잡는다.</summary>
    public double BuildSeconds { get; init; } = 12.0;
    /// <summary>도착해 건설을 시작하기까지의 시간이다. 건물은 스스로 완성되므로 사제는 곧 신전으로 돌아간다. 다시 세울 때의 위험은 이 시간으로 본다.</summary>
    public double WorkSeconds { get; init; } = 2.0;
    /// <summary>채집하는 동안 머무는 시간으로 본다.</summary>
    public double CollectSeconds { get; init; } = 4.0;
    /// <summary>예상 피해가 현재 체력의 이 비율을 넘으면 새로 들어가지 않는다.</summary>
    public double EnterRatio { get; init; } = 0.25;
    /// <summary>신전·워크샾을 다시 세울 때의 비율이다.</summary>
    public double UrgentRatio { get; init; } = 0.5;
    /// <summary>이미 가고 있거나 채집 중일 때는 위 비율에 이만큼 더 넘어야 그만둔다(같은 자리를 오가지 않게 한다).</summary>
    public double LeaveMargin { get; init; } = 0.25;
    /// <summary>안전한 건설 자리가 하나도 없고 다시 세워야 할 때 가장 덜 위험한 자리에 허용하는 비율이다.</summary>
    public double LastResortRatio { get; init; } = 0.9;
    /// <summary>위험해서 포기한 자리를 후보에서 빼는 시간이다.</summary>
    public double HoldSeconds { get; init; } = 30.0;
    /// <summary>포기한 자리 둘레에서 함께 빼는 칸 수다.</summary>
    public double HoldRadius { get; init; } = 3.0;
}

/// <summary>사제가 지나갈 경로의 한 점이다.</summary>
/// <param name="X">칸 단위 가로다.</param><param name="Y">칸 단위 세로다.</param>
/// <param name="Time">이 점에 닿는 시각(게임 초)이다. 실제 경로 계산이 정한 값이다.</param>
/// <remarks>2026-12-29 DN 2.503에서 추가했다.</remarks>
public readonly record struct AiPriestRoutePoint(float X, float Y, double Time);

/// <summary>위험해서 잠시 뺀 자리다.</summary>
/// <param name="X">가로다.</param><param name="Y">세로다.</param><param name="Until">이 시각까지 뺀다.</param>
/// <remarks>2026-12-29 DN 2.503에서 추가했다.</remarks>
public readonly record struct AiPriestHold(float X, float Y, double Until);

/// <summary>AI 하나의 사제 안전 상태다. 개선 전략 계획과 함께 생기고 사라지며 저장하지 않는다.</summary>
/// <remarks>2026-12-29 DN 2.503에서 cpppj AiPriestPlan을 옮겼다.</remarks>
public sealed class AiPriestPlan
{
    /// <summary>사제를 쏠 수 있는 적 사격 시설이다(번호 오름차순).</summary>
    public List<AiImprovedUnit> Guns { get; set; } = [];
    /// <summary>신전이나 워크샾이 하나도 없으면 참이다.</summary>
    public bool Rebuilding { get; set; }
    /// <summary>잠시 뺀 자리다.</summary>
    public List<AiPriestHold> Holds { get; } = [];
    /// <summary>다음에 사제를 살필 시각이다.</summary>
    public double NextCheck { get; set; }
    /// <summary>지금 하러 간 일이다.</summary>
    public AiPriestErrand Errand { get; set; } = AiPriestErrand.None;
    /// <summary>실제 경로가 끝나는 가로다. 다른 곳으로 가는 중이면 미션 대본이 옮기는 것으로 보고 막지 않는다.</summary>
    public float ErrandX { get; set; }
    /// <summary>이 시각까지는 도착해서 건설을 시작하도록 둔다. 지나면 신전으로 돌아간다.</summary>
    public double WorkUntil { get; set; }
    /// <summary>실제 경로가 끝나는 세로다.</summary>
    public float ErrandY { get; set; }
    /// <summary>이번 건설 탐색에서 위험해서 뺀 후보가 있으면 참이다.</summary>
    public bool FallbackValid { get; set; }
    /// <summary>그 자리가 잠시 뺀 자리면 참이다. 그렇지 않은 후보가 있으면 그쪽을 쓴다.</summary>
    public bool FallbackHeld { get; set; }
    /// <summary>뺀 후보 가운데 가장 낮은 위험도다.</summary>
    public double FallbackThreat { get; set; }
    /// <summary>그 자리의 가로다.</summary>
    public float FallbackX { get; set; }
    /// <summary>그 자리의 세로다.</summary>
    public float FallbackY { get; set; }
    /// <summary>목적지가 가장 덜 위험한 자리로 고른 것이면 참이다.</summary>
    public bool LastResort { get; set; }
    /// <summary>위험해서 기억만 한 건설 후보 수다(관측용).</summary>
    public uint RefusedSpots { get; set; }
    /// <summary>목적지나 경로가 위험해서 보내지 않은 횟수다(관측용).</summary>
    public uint RefusedMoves { get; set; }
    /// <summary>위험해진 자리에서 물러난 횟수다(관측용).</summary>
    public uint Retreats { get; set; }
    /// <summary>안전한 자리가 없어 가장 덜 위험한 자리를 고른 횟수다(관측용).</summary>
    public uint LastResorts { get; set; }
}

/// <summary>사제 위험 판단의 순수 계산이다. 같은 입력이면 항상 같은 결과를 낸다.</summary>
/// <remarks>2026-12-29 DN 2.503에서 cpppj AiPriestSafety.cpp의 자유 함수를 옮겼다.</remarks>
public static class AiPriestSafety
{
    /// <summary>방향 0..7의 가로 걸음이다(0은 위, 시계 방향). 원본 사격 방향 표와 같다.</summary>
    private static readonly int[] StepX = [0, 1, 1, 1, 0, -1, -1, -1];
    /// <summary>방향 0..7의 세로 걸음이다.</summary>
    private static readonly int[] StepY = [-1, -1, 0, 1, 1, 1, 0, -1];
    /// <summary>같은 목적지로 보는 거리(칸)다. 실제 경로는 대상 옆이나 보정한 칸에서 끝난다.</summary>
    internal const double SamePlace = 3.0;
    /// <summary>건설하러 간 사제는 새 건물에 밀려 옆으로 옮겨지므로 이 거리까지 같은 일로 본다.</summary>
    internal const double BuildPlace = 8.0;

    /// <summary>두 점의 직선거리다.</summary>
    internal static double Distance(double ax, double ay, double bx, double by) { double dx = ax - bx, dy = ay - by; return Math.Sqrt(dx * dx + dy * dy); }
    /// <summary>직선 하나의 사선 안인지 본다.</summary>
    /// <param name="along">쏘는 방향으로 나아간 거리다.</param><param name="across">옆으로 벗어난 거리다.</param><param name="reach">사거리다.</param><param name="half">사선 반폭이다.</param>
    private static bool OnLine(double along, double across, double reach, double half) => along >= -half && along <= reach && Math.Abs(across) <= half;

    /// <summary>그 까닭으로 목적지에 머무는 시간(초)이다.</summary>
    public static double StaySeconds(AiPriestErrand errand, AiPriestSafetyWeights weights) => errand switch
    {
        AiPriestErrand.Rebuild => weights.WorkSeconds, AiPriestErrand.Collect => weights.CollectSeconds, _ => weights.BuildSeconds,
    };
    /// <summary>그 까닭으로 감수할 피해의 비율이다. 다시 세우기만 더 큰 위험을 허용한다.</summary>
    public static double RiskRatio(AiPriestErrand errand, AiPriestSafetyWeights weights) => errand == AiPriestErrand.Rebuild ? weights.UrgentRatio : weights.EnterRatio;

    /// <summary>이 시설이 (x,y)를 쏠 수 있는지 본다. 사거리에 여유를 더하고, 방향이 제한된 시설은 쏠 수 있는 방향만 인정한다.</summary>
    public static bool InFire(AiImprovedUnit gun, double x, double y, AiPriestSafetyWeights weights)
    {
        double reach = (double)gun.Range + weights.RangeMargin, dx = x - gun.X, dy = y - gun.Y, distance = Math.Sqrt(dx * dx + dy * dy);
        if (gun.Arc == AiGunArc.Any) return distance <= reach;
        if (gun.Arc == AiGunArc.Cross) return OnLine(dx, dy, reach, weights.LineHalfWidth) || OnLine(-dx, dy, reach, weights.LineHalfWidth) || OnLine(dy, dx, reach, weights.LineHalfWidth) || OnLine(-dy, dx, reach, weights.LineHalfWidth);
        int facing = gun.Facing & 7; double stepX = StepX[facing], stepY = StepY[facing], length = Math.Sqrt(stepX * stepX + stepY * stepY);
        double along = (dx * stepX + dy * stepY) / length, across = (dx * stepY - dy * stepX) / length;
        if (gun.Arc == AiGunArc.Line) return OnLine(along, across, reach, weights.LineHalfWidth);
        return distance <= reach && (distance <= weights.RangeMargin || along >= distance * weights.ConeCosine); // 바로 옆은 방향과 관계없이 위험하다고 본다.
    }

    /// <summary>(x,y)를 쏠 수 있는 살아 있는 적 시설의 초당 피해 합이다.</summary>
    public static double ThreatAt(IReadOnlyList<AiImprovedUnit> guns, double x, double y, AiPriestSafetyWeights weights)
    {
        double threat = 0;
        // 번호 순서로 더해 네 판본의 합이 같게 한다.
        foreach (AiImprovedUnit gun in guns) if (gun.Hp > 0 && gun.Dps > 0.0F && InFire(gun, x, y, weights)) threat += gun.Dps;
        return threat;
    }

    /// <summary>경로를 따라가는 동안 받을 피해다. 이웃한 두 점 사이를 한 칸 간격으로 나눠 위험도와 걸리는 시간을 곱해 더한다.</summary>
    public static double RouteDamage(IReadOnlyList<AiImprovedUnit> guns, IReadOnlyList<AiPriestRoutePoint> route, AiPriestSafetyWeights weights)
    {
        double damage = 0;
        // 이웃한 두 점씩 본다.
        for (int index = 1; index < route.Count; index++)
        {
            AiPriestRoutePoint from = route[index - 1], to = route[index]; double seconds = to.Time - from.Time;
            if (!(seconds > 0.0)) continue;
            double length = Distance(from.X, from.Y, to.X, to.Y); int pieces = Math.Max(1, (int)Math.Ceiling(length));
            // 나눈 조각마다 그 가운데의 위험도에 조각의 시간을 곱한다.
            for (int piece = 0; piece < pieces; piece++)
            {
                double part = (piece + 0.5) / pieces;
                damage += ThreatAt(guns, from.X + ((double)to.X - from.X) * part, from.Y + ((double)to.Y - from.Y) * part, weights) * seconds / pieces;
            }
        }
        return damage;
    }

    /// <summary>예상 피해를 받아들일지 돌려준다. 체력이 1 이하면 피해가 0일 때만 참이다.</summary>
    public static bool Accepts(double damage, int hp, double ratio) => damage <= 0.0 || (hp > 1 && damage <= (double)hp * ratio);

    /// <summary>(x,y)가 잠시 뺀 자리 근처인지 본다.</summary>
    public static bool Held(AiPriestPlan plan, double x, double y, double now, AiPriestSafetyWeights weights)
    {
        // 하나라도 가까우면 뺀 자리다.
        foreach (AiPriestHold hold in plan.Holds) if (now < hold.Until && Distance(x, y, hold.X, hold.Y) <= weights.HoldRadius) return true;
        return false;
    }

    /// <summary>(x,y)를 잠시 뺀다. 기한이 지난 항목은 함께 지우고, 같은 자리를 다시 빼면 기한만 늘린다.</summary>
    public static void Hold(AiPriestPlan plan, double x, double y, double now, AiPriestSafetyWeights weights)
    {
        plan.Holds.RemoveAll(hold => !(now < hold.Until) || Distance(x, y, hold.X, hold.Y) < 0.5); plan.Holds.Add(new((float)x, (float)y, now + weights.HoldSeconds));
    }

    /// <summary>평가 주기의 스냅샷에서 사제 판단에 쓰는 자료만 옮긴다. 잠시 뺀 자리와 이동 상태는 그대로 둔다.</summary>
    public static void Update(AiPriestPlan plan, AiImprovedWorld world)
    {
        ArgumentNullException.ThrowIfNull(plan); ArgumentNullException.ThrowIfNull(world);
        // 땅을 쏠 수 있는 적의 살아 있는 사격 시설만 스냅샷의 번호 순서로 남긴다.
        plan.Guns = [.. world.Units.Where(unit => unit.Kind == AiTargetKind.Gun && unit.Owner < world.Hostile.Length && world.Hostile[unit.Owner] && unit.HitsGround && unit.Hp > 0 && unit.Dps > 0.0F)];
        plan.Rebuilding = !world.TempleAlive[world.Owner] || world.OwnWorkshops == 0;
    }

    /// <summary>관측용 한 줄이다(뺀 후보·거부한 이동·물러남·마지막 선택 횟수). cpppj와 형식이 같다.</summary>
    public static string Describe(AiPriestPlan plan) => string.Create(CultureInfo.InvariantCulture, $"priest spots={plan.RefusedSpots} moves={plan.RefusedMoves} retreats={plan.Retreats} last={plan.LastResorts}");
}

/// <summary>연결 계층이 현재 사제를 읽고 원래 이동을 실행하는 경계다. 모두 세션이 공급한다.</summary>
/// <remarks>2026-12-29 DN 2.503에서 cpppj AiPriestGuardHooks를 옮겼다.</remarks>
public sealed class AiPriestGuardHooks
{
    /// <summary>token의 사제 상태다. 기존 전략 AI면 null이다.</summary>
    public required Func<uint, AiPriestPlan?> Plan { get; init; }
    /// <summary>이 객체가 사제면 참이다. 골렘 등 다른 운반체는 검사하지 않는다.</summary>
    public required Func<uint, bool> Priest { get; init; }
    /// <summary>객체의 현재 위치다.</summary>
    public required Func<uint, RawPathPoint> Position { get; init; }
    /// <summary>객체의 현재 체력이다.</summary>
    public required Func<uint, int> HitPoints { get; init; }
    /// <summary>의식 중이거나 건설 예약이 있어 움직이면 안 되면 참이다.</summary>
    public required Func<uint, bool> Occupied { get; init; }
    /// <summary>지금 자리부터 남은 경로다. 멈춰 있으면 비어 있다.</summary>
    public required Func<uint, IReadOnlyList<AiPriestRoutePoint>> Route { get; init; }
    /// <summary>진행 중인 이동을 없앤다.</summary>
    public required Action<uint> Stop { get; init; }
    /// <summary>(token, 사제) 원래 신전 복귀다. 이미 신전 곁이거나 신전이 없으면 아무 일도 하지 않는다.</summary>
    public required Action<uint, uint> Home { get; init; }
    /// <summary>관측용 한 줄이다. 없으면 남기지 않는다.</summary>
    public Action<uint, string>? Log { get; init; }
}

/// <summary>기존 사제 행동의 이동 요청을 감싸는 판단이다. 상태는 계획에만 두고 자신은 갖지 않는다.</summary>
/// <remarks>2026-12-29 DN 2.503에서 cpppj AiPriestGuard를 옮겼다.</remarks>
public sealed class AiPriestGuard
{
    /// <summary>게임 논리 시각을 읽는 장치다.</summary>
    private readonly Func<double> _now;
    /// <summary>세션 경계다.</summary>
    private readonly AiPriestGuardHooks _hooks;
    /// <summary>안전 수치다.</summary>
    private readonly AiPriestSafetyWeights _weights;

    /// <summary>시각과 세션 경계로 판단기를 만든다.</summary>
    /// <param name="now">게임 논리 시각이다.</param><param name="hooks">세션 경계다.</param><param name="weights">안전 수치다. 없으면 기본값이다.</param>
    public AiPriestGuard(Func<double> now, AiPriestGuardHooks hooks, AiPriestSafetyWeights? weights = null) { ArgumentNullException.ThrowIfNull(now); ArgumentNullException.ThrowIfNull(hooks); _now = now; _hooks = hooks; _weights = weights ?? AiPriestSafetyWeights.Default; }

    /// <summary>이 객체가 개선 AI의 사제면 계획을, 아니면 null을 돌려준다.</summary>
    private AiPriestPlan? Find(uint token, uint priest) => _hooks.Plan(token) is { } plan && priest != 0 && _hooks.Priest(priest) ? plan : null;

    /// <summary>건설 탐색을 시작할 때 이번 탐색의 가장 덜 위험한 후보를 비운다.</summary>
    public void BeginSearch(uint token) { if (_hooks.Plan(token) is { } plan) { plan.FallbackValid = false; plan.FallbackHeld = false; plan.LastResort = false; } }

    /// <summary>건설 후보 하나를 받아들일지 돌려준다. 안전한 자리는 원래 판정만 따르고, 위험한 합법 자리는 가장 덜 위험한 것을 기억한다.</summary>
    /// <param name="token">AI 본체다.</param><param name="priest">그 AI의 사제다.</param><param name="x">가로다.</param><param name="y">세로다.</param><param name="legal">원래 배치 판정이다. 필요할 때만 부른다.</param>
    public bool Candidate(uint token, uint priest, float x, float y, Func<bool> legal)
    {
        ArgumentNullException.ThrowIfNull(legal); if (Find(token, priest) is not { } plan) return legal();
        double threat = AiPriestSafety.ThreatAt(plan.Guns, x, y, _weights); bool held = AiPriestSafety.Held(plan, x, y, _now(), _weights);
        if (!held && AiPriestSafety.Accepts(threat * _weights.BuildSeconds, _hooks.HitPoints(priest), AiPriestSafety.RiskRatio(AiPriestErrand.Build, _weights))) return legal(); // 다시 세울 때도 안전한 자리를 먼저 찾는다.
        if (plan.FallbackValid && ((held && !plan.FallbackHeld) || (held == plan.FallbackHeld && threat >= plan.FallbackThreat))) return false;
        if (!legal()) return false;
        plan.FallbackValid = true; plan.FallbackHeld = held; plan.FallbackThreat = threat; plan.FallbackX = x; plan.FallbackY = y; plan.RefusedSpots++; return false;
    }

    /// <summary>탐색이 자리를 찾지 못했을 때 대신 쓸 가장 덜 위험한 자리다.</summary>
    /// <param name="token">AI 본체다.</param><param name="required">자리가 없으면 자기 건물을 파는 다이스면 참이다. 자리만 돌려주고 판단은 Build에 맡긴다.</param><param name="spot">그 자리다.</param>
    /// <returns>다시 세워야 하거나 required이고 기억한 자리가 있으면 참이다.</returns>
    public bool Settle(uint token, bool required, out RawPathPoint spot)
    {
        spot = default; if (_hooks.Plan(token) is not { FallbackValid: true } plan || (!plan.Rebuilding && !required)) return false;
        spot = new(plan.FallbackX, plan.FallbackY); plan.FallbackValid = false; plan.LastResort = plan.Rebuilding; if (plan.LastResort) plan.LastResorts++; return true;
    }

    /// <summary>목적지를 먼저 보고, 이동을 시작한 뒤 실제 경로까지 더해 다시 본다. 위험하면 멈추고 자리를 잠시 뺀다.</summary>
    private bool Move(uint token, AiPriestPlan plan, uint priest, float x, float y, AiPriestErrand errand, double ratio, Action move)
    {
        double stay = AiPriestSafety.StaySeconds(errand, _weights); int hp = _hooks.HitPoints(priest);
        // 보내지 않을 때 자리를 빼고 이유를 남긴다.
        bool Refuse(string reason) { AiPriestSafety.Hold(plan, x, y, _now(), _weights); plan.RefusedMoves++; SendHome(token, plan, priest); _hooks.Log?.Invoke(token, string.Create(CultureInfo.InvariantCulture, $"Priest refused {reason} ({(int)x},{(int)y})")); return false; }
        if (!AiPriestSafety.Accepts(AiPriestSafety.ThreatAt(plan.Guns, x, y, _weights) * stay, hp, ratio)) return Refuse("spot");
        move(); IReadOnlyList<AiPriestRoutePoint> route = _hooks.Route(priest);
        if (route.Count == 0) { plan.Errand = errand; plan.ErrandX = x; plan.ErrandY = y; plan.WorkUntil = _now() + _weights.WorkSeconds; return true; } // 이미 도착했거나 원래 이동이 시작되지 않았다.
        AiPriestRoutePoint last = route[^1];
        if (!AiPriestSafety.Accepts(AiPriestSafety.RouteDamage(plan.Guns, route, _weights) + AiPriestSafety.ThreatAt(plan.Guns, last.X, last.Y, _weights) * stay, hp, ratio)) { _hooks.Stop(priest); return Refuse("route"); }
        plan.Errand = errand; plan.ErrandX = last.X; plan.ErrandY = last.Y; plan.WorkUntil = last.Time + _weights.WorkSeconds; plan.NextCheck = _now() + _weights.CheckSeconds; return true;
    }

    /// <summary>하던 일을 그만두고 신전으로 돌려보낸다. 신전이 위험해도 돌아간다.</summary>
    private void SendHome(uint token, AiPriestPlan plan, uint priest) { plan.Errand = AiPriestErrand.None; _hooks.Home(token, priest); }

    /// <summary>건설 자리로 보낸다. 위험하면 보내지 않고 신전으로 돌려보낸 뒤 거짓을 돌려준다. 가장 덜 위험한 자리로 고른 목적지는 더 큰 비율을 쓴다.</summary>
    public bool Build(uint token, uint priest, float x, float y, Action move)
    {
        ArgumentNullException.ThrowIfNull(move); if (Find(token, priest) is not { } plan) { move(); return true; }
        AiPriestErrand errand = plan.Rebuilding ? AiPriestErrand.Rebuild : AiPriestErrand.Build;
        if (!plan.LastResort && AiPriestSafety.Held(plan, x, y, _now(), _weights)) { SendHome(token, plan, priest); return false; }
        return Move(token, plan, priest, x, y, errand, plan.LastResort ? _weights.LastResortRatio : AiPriestSafety.RiskRatio(errand, _weights), move);
    }

    /// <summary>채집 대상으로 보낸다. 위험하면 보내지 않고 신전으로 돌려보낸 뒤 거짓을 돌려준다. 잠시 뺀 대상은 다시 묻지 않는다.</summary>
    public bool Collect(uint token, uint priest, float x, float y, Action move)
    {
        ArgumentNullException.ThrowIfNull(move); if (Find(token, priest) is not { } plan) { move(); return true; }
        if (AiPriestSafety.Held(plan, x, y, _now(), _weights)) { SendHome(token, plan, priest); return false; }
        return Move(token, plan, priest, x, y, AiPriestErrand.Collect, _weights.EnterRatio, move);
    }

    /// <summary>채집 후보로 받아들일지 돌려준다. 목적지만 보며 경로는 실제로 보낼 때 본다.</summary>
    public bool Allows(uint token, uint priest, float x, float y) => Find(token, priest) is not { } plan
        || (!AiPriestSafety.Held(plan, x, y, _now(), _weights) && AiPriestSafety.Accepts(AiPriestSafety.ThreatAt(plan.Guns, x, y, _weights) * _weights.CollectSeconds, _hooks.HitPoints(priest), _weights.EnterRatio));

    /// <summary>채집이나 건설을 하러 간 사제를 정해진 간격으로 살핀다. 하러 간 일이 없으면 신전이 위험해도 건드리지 않는다. 의식과 건설 예약은 끊지 않는다.</summary>
    /// <returns>신전으로 돌려보냈으면 참이며 이번 프레임의 사제 행동을 건너뛴다.</returns>
    public bool Watch(uint token, uint priest)
    {
        if (Find(token, priest) is not { } plan || plan.Errand == AiPriestErrand.None || _now() < plan.NextCheck) return false;
        plan.NextCheck = _now() + _weights.CheckSeconds; if (_hooks.Occupied(priest)) return false;
        RawPathPoint at = _hooks.Position(priest); IReadOnlyList<AiPriestRoutePoint> route = _hooks.Route(priest); bool moving = route.Count != 0, collecting = plan.Errand == AiPriestErrand.Collect;
        double endX = moving ? route[^1].X : at.X, endY = moving ? route[^1].Y : at.Y;
        if (AiPriestSafety.Distance(endX, endY, plan.ErrandX, plan.ErrandY) > (collecting ? AiPriestSafety.SamePlace : AiPriestSafety.BuildPlace)) { plan.Errand = AiPriestErrand.None; return false; } // 원래 행동이나 미션 대본이 다른 곳으로 옮겼다. 하러 간 일은 끝난 것으로 본다.
        if (!moving && !collecting)
        {
            // 건설을 시작할 시간이 지나면 위험하지 않아도 신전으로 돌아간다.
            if (_now() <= plan.WorkUntil) return false;
            SendHome(token, plan, priest); return _hooks.Route(priest).Count != 0;
        }

        double damage = AiPriestSafety.RouteDamage(plan.Guns, route, _weights) + AiPriestSafety.ThreatAt(plan.Guns, endX, endY, _weights) * AiPriestSafety.StaySeconds(plan.Errand, _weights);
        double ratio = !collecting && plan.LastResort ? _weights.LastResortRatio : AiPriestSafety.RiskRatio(plan.Errand, _weights);
        if (AiPriestSafety.Accepts(damage, _hooks.HitPoints(priest), ratio + _weights.LeaveMargin)) return false;
        AiPriestSafety.Hold(plan, endX, endY, _now(), _weights); plan.Retreats++; if (moving) _hooks.Stop(priest);
        _hooks.Log?.Invoke(token, string.Create(CultureInfo.InvariantCulture, $"Priest returns to temple from ({(int)endX},{(int)endY})"));
        SendHome(token, plan, priest); return true;
    }
}
