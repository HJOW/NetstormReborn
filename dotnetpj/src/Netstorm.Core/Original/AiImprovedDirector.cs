// 20차 개선 AI: AI 본체(token)마다 개선 전략 상태(AiImprovedPlan)를 보관하고 기존 AI의 프레임 순서에 끼워 넣는 연결 계층이다.
// 전략 계산은 AiImprovedStrategy의 순수 함수가 하고, 이 클래스는 수명(등록/삭제)·평가 주기·기존 다리 경로 상태의 전환만 맡는다.
// 사용법: 세션이 AI 생성 직후 Register, 소멸 직전 Forget을 호출한다. 프레임마다 준비 단계 뒤 Update, 다리 단계에서 Bridges를 호출하고
//         Bridges가 참이면 기존 다리 전략(RawAiBridgeStrategies.Update)을 건너뛴다. 기존 전략으로 등록된 AI에는 모든 호출이 아무 일도 하지 않는다.
// 근거: cpppj o/AiImprovedDirector.h/.cpp(CP-AI20)다. 메서드 이름과 순서를 그대로 옮겼다.
// (2026-12-24 신규: AGENTS.md 20차 목표의 dotnetpj 이식)
namespace Netstorm.Core.Original;

/// <summary>현재 다리 끝 좌표(+3d0/+3d4)를 읽는 조회다. 지도 안의 유효한 좌표면 참이다.</summary>
/// <param name="token">AI 본체 토큰이다.</param><param name="x">다리 끝 가로를 받는 곳이다.</param><param name="y">다리 끝 세로를 받는 곳이다.</param>
/// <returns>지도 안의 유효한 좌표면 참이다.</returns>
/// <remarks>2026-12-24 cpppj AiImprovedDirectorHooks::pathPoint의 참조 출력 둘을 out 인자로 옮겼다.</remarks>
public delegate bool AiImprovedPathPoint(uint token, out float x, out float y);

/// <summary>개선 전략이 현재 월드를 읽고 기존 다리 진행을 실행하는 경계다. 모두 세션이 공급한다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedDirectorHooks를 옮겼다. 월드 접근은 모두 이 hook으로 받는다.</remarks>
public sealed class AiImprovedDirectorHooks
{
    /// <summary>token의 AI 시점에서 본 현재 월드 스냅샷이다. 게임 상태·난수를 바꾸지 않는 읽기 전용 조회다.</summary>
    public Func<uint, AiImprovedWorld>? World { get; set; }
    /// <summary>거점 좌표로 기존 다리 진행을 한 번 실행한다(RawAiBridgeStrategies.Foothold).</summary>
    public Func<uint, float, float, AiFootholdStatus>? Advance { get; set; }
    /// <summary>기존 다리 경로 상태(+3cc/+3d0/+3d4/+3d8/+5f0)를 원본 목표 변경 때와 같은 값으로 초기화한다.</summary>
    public Action<uint>? ResetPath { get; set; }
    /// <summary>현재 다리 끝 좌표(+3d0/+3d4)다. 지도 안의 유효한 좌표면 참이다.</summary>
    public AiImprovedPathPoint? PathPoint { get; set; }
    /// <summary>관측용 한 줄 로그다. 비어 있으면 남기지 않는다.</summary>
    public Action<uint, string>? Log { get; set; }
}

/// <summary>AI별 개선 전략 상태의 소유자다. 세션 하나에 하나를 두며 세션과 함께 사라진다.</summary>
/// <remarks>2026-12-24 cpppj AiImprovedDirector를 옮겼다. 기존 전략으로 등록된 AI에는 어떤 hook도 호출하지 않는다.</remarks>
public sealed class AiImprovedDirector
{
    /// <summary>AI 하나의 계획과 마지막 스냅샷에서 얻은 다리 보충 정보다.</summary>
    private sealed class Entry
    {
        /// <summary>전략 상태다.</summary>
        public AiImprovedPlan Plan { get; } = new();
        /// <summary>자기 사제의 안전 판단 상태다. 2026-12-29 DN 2.503에서 추가했다.</summary>
        public AiPriestPlan Priest { get; } = new();
        /// <summary>마지막 평가 때의 다리 보충 주기(초)다.</summary>
        public double BridgePeriod { get; set; }
        /// <summary>마지막 평가 때의 다리 재고 목표다.</summary>
        public int BridgeStock { get; set; }
        /// <summary>마지막으로 로그에 남긴 결론이다(같은 결론을 되풀이해 적지 않는다).</summary>
        public AiImprovedReason Logged { get; set; } = AiImprovedReason.None;
        /// <summary>마지막으로 로그에 남긴 거점 번호다.</summary>
        public uint LoggedGeneration { get; set; }
    }

    /// <summary>게임 논리 시각을 읽는 조회다.</summary>
    private readonly Func<double> _now;
    /// <summary>월드 접근 경계다.</summary>
    private readonly AiImprovedDirectorHooks _hooks;
    /// <summary>전략 가중치다.</summary>
    private readonly AiImprovedWeights _weights;
    /// <summary>token별 상태다. 순회 순서가 고정된(token 오름차순) 컨테이너를 쓴다.</summary>
    private readonly SortedDictionary<uint, Entry> _entries = [];

    /// <summary>연결 계층을 만든다. 생성은 게임 상태를 읽거나 바꾸지 않는다.</summary>
    /// <param name="now">게임 논리 시각의 조회다(cpppj의 시각 참조에 해당한다).</param>
    /// <param name="hooks">월드 접근 경계다. World/Advance/ResetPath/PathPoint는 개선 전략 AI가 있으면 반드시 필요하다.</param>
    /// <param name="weights">전략 가중치다. null이면 세 판본 공통 기본값을 쓴다.</param>
    public AiImprovedDirector(Func<double> now, AiImprovedDirectorHooks hooks, AiImprovedWeights? weights = null)
    {
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(hooks);
        _now = now;
        _hooks = hooks;
        _weights = weights ?? AiImprovedStrategy.DefaultAiImprovedWeights();
    }

    /// <summary>개선 전략이 실제로 도달한 경계의 누락을 빈 성공으로 바꾸지 않는다.</summary>
    /// <typeparam name="T">hook 대리자 형식이다.</typeparam>
    /// <param name="function">확인할 hook이다.</param>
    /// <returns>연결된 hook이다.</returns>
    private static T Need<T>(T? function) where T : class => function ?? throw new InvalidOperationException("개선 AI 실제 하위 미연결");

    /// <summary>새 AI 본체를 등록한다. 같은 token이 이미 있으면 새 상태로 바꾼다(이전 계획이 남지 않는다). token 0은 등록하지 않는다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param><param name="owner">소유자 번호다.</param><param name="policy">이 AI의 전략 판본이다.</param>
    public void Register(uint token, uint owner, AiPolicy policy)
    {
        if (token == 0)
        {
            return;
        }

        var entry = new Entry();
        entry.Plan.Policy = policy;
        entry.Plan.Owner = owner;
        entry.Plan.NextEvaluation = _now(); // 첫 Update에서 바로 평가한다.
        _entries[token] = entry;
    }

    /// <summary>AI 본체가 사라질 때 계획·예약·제외 목록을 모두 버린다. 없는 token은 무시한다. 본체가 사라진 AI의 계획이 다음 AI에 붙지 않게 한다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    public void Forget(uint token) => _entries.Remove(token);

    /// <summary>모든 계획을 버린다(미션 전환·정리).</summary>
    public void Clear() => _entries.Clear();

    /// <summary>token의 전략 판본이다. 등록되지 않았으면 기존 전략이다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    /// <returns>전략 판본이다.</returns>
    public AiPolicy Policy(uint token) => _entries.TryGetValue(token, out Entry? found) ? found.Plan.Policy : AiPolicy.Legacy1078;

    /// <summary>개선 전략으로 등록된 항목만 돌려주어 기존 전략 AI에는 이후 동작이 없게 한다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    /// <returns>개선 전략 항목 또는 null이다.</returns>
    private Entry? Find(uint token) =>
        !_entries.TryGetValue(token, out Entry? found) || found.Plan.Policy != AiPolicy.Improved20 ? null : found;

    /// <summary>결론이나 거점이 바뀌었을 때만 한 줄 남긴다. 같은 결론·같은 거점을 프레임마다 되풀이해 적지 않는다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param><param name="entry">그 AI의 항목이다.</param>
    private void Log(uint token, Entry entry)
    {
        if (_hooks.Log is null || (entry.Logged == entry.Plan.Reason && entry.LoggedGeneration == entry.Plan.Generation))
        {
            return;
        }

        entry.Logged = entry.Plan.Reason;
        entry.LoggedGeneration = entry.Plan.Generation;
        _hooks.Log(token, "Improved " + AiImprovedStrategy.DescribeAiImprovedPlan(entry.Plan));
    }

    /// <summary>평가 주기가 되었으면 스냅샷을 받아 전략을 다시 평가한다. 기존 AI의 준비 단계 뒤에 호출한다. 주기가 되기 전에는 스냅샷도 만들지 않는다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    public void Update(uint token)
    {
        Entry? entry = Find(token);
        if (entry is null || !(_now() >= entry.Plan.NextEvaluation))
        {
            return;
        }

        AiImprovedWorld world = Need(_hooks.World)(token);
        entry.BridgePeriod = (double)world.BridgePeriod;
        entry.BridgeStock = world.BridgeStock;
        AiPriestSafety.Update(entry.Priest, world);
        AiImprovedStrategy.EvaluateAiImprovedPlan(entry.Plan, world, _weights);
        entry.Plan.NextEvaluation = _now() + _weights.EvaluationSeconds;
        Log(token, entry);
    }

    /// <summary>거점이 있으면 기존 다리 경로 상태를 거점용으로 전환해 한 번 진행하고 참을 돌려준다. 거점이 없으면 경로 상태를 원본 목표용으로 되돌리고 거짓을 돌려준다.</summary>
    /// <remarks>거점이 생기거나 바뀌거나 없어질 때만 기존 다리 경로 상태를 초기화한다(원본의 목표 변경 때와 같은 초기화).</remarks>
    /// <param name="token">AI 본체 토큰이다.</param>
    /// <returns>거점용 다리 진행을 실행했으면 참이다. 참이면 호출자는 기존 다리 전략을 건너뛴다.</returns>
    public bool Bridges(uint token)
    {
        Entry? entry = Find(token);
        if (entry is null)
        {
            return false;
        }

        AiImprovedPlan plan = entry.Plan;
        if (!plan.Foothold.Valid)
        {
            if (plan.Overriding)
            {
                // 원본 목표가 깨끗한 경로 상태에서 다시 시작한다.
                Need(_hooks.ResetPath)(token);
                plan.Overriding = false;
            }

            return false;
        }

        if (!plan.Overriding || plan.PathGeneration != plan.Generation)
        {
            Need(_hooks.ResetPath)(token);
            plan.Overriding = true;
            plan.PathGeneration = plan.Generation;
        }

        AiFootholdStatus status = Need(_hooks.Advance)(token, plan.Foothold.WayX, plan.Foothold.WayY); // 우회 중이면 경유점, 아니면 거점 자체다.
        bool valid = Need(_hooks.PathPoint)(token, out float x, out float y);
        AiImprovedStrategy.NoteAiBridgeProgress(plan, status, valid, x, y, _now(), entry.BridgePeriod, entry.BridgeStock, _weights);
        if (!plan.Foothold.Valid)
        {
            // 도달/실패 뒤에는 다음 프레임부터 원본 목표가 이어받는다.
            Need(_hooks.ResetPath)(token);
            plan.Overriding = false;
            Log(token, entry);
        }

        return true;
    }

    /// <summary>배치 표적 점수 보정이다(RawAiDropTargets의 Adjust hook). 기존 전략이면 입력 그대로다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param><param name="target">표적 번호다.</param><param name="score">원본 점수다.</param>
    /// <returns>보정한 점수다.</returns>
    public int AdjustScore(uint token, uint target, int score)
    {
        Entry? entry = Find(token);
        return entry is not null ? AiImprovedStrategy.AdjustAiDropScore(entry.Plan, target, score, _weights) : score;
    }

    /// <summary>반복 배치 허용 여부다(RawAiDropSelection의 AllowRepeat hook). 기존 전략이면 항상 허용이다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param><param name="target">지난 배치의 표적 번호다.</param>
    /// <returns>허용하면 참이다.</returns>
    public bool AllowRepeat(uint token, uint target)
    {
        Entry? entry = Find(token);
        return entry is not null ? AiImprovedStrategy.AllowAiRepeat(entry.Plan, target) : true;
    }

    /// <summary>방금 성공한 배치의 예정 화력을 기록한다. 기존 전략이면 기록하지 않는다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param><param name="target">표적 번호다.</param><param name="dps">예정 초당 피해다.</param>
    public void NoteDeployment(uint token, uint target, float dps)
    {
        if (Find(token) is { } entry)
        {
            AiImprovedStrategy.NoteAiDeployment(entry.Plan, target, dps, _now(), _weights);
        }
    }

    /// <summary>관측용 조회다. 등록되지 않았으면 null이다. 기존 전략 항목도 돌려준다(관측에서 정책 이름을 적기 위해서다).</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    /// <returns>전략 상태 또는 null이다.</returns>
    public AiImprovedPlan? Plan(uint token) => _entries.TryGetValue(token, out Entry? found) ? found.Plan : null;

    /// <summary>token의 사제 안전 상태다. 기존 전략이거나 등록되지 않았으면 null이다.</summary>
    /// <param name="token">AI 본체 토큰이다.</param>
    /// <remarks>2026-12-29 DN 2.503에서 cpppj AiImprovedDirector::Priest를 옮겼다.</remarks>
    public AiPriestPlan? Priest(uint token) => Find(token)?.Priest;

    /// <summary>소유자 번호로 찾는 사제 안전 관측이다. 기존 전략이거나 없으면 null이다.</summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <remarks>2026-12-29 DN 2.503에서 cpppj PriestOfOwner를 옮겼다.</remarks>
    public AiPriestPlan? PriestOfOwner(uint owner)
    {
        // token 오름차순으로 찾는다. 한 소유자에는 AI 본체가 하나뿐이다.
        foreach (Entry entry in _entries.Values) if (entry.Plan.Owner == owner && entry.Plan.Policy == AiPolicy.Improved20) return entry.Priest;
        return null;
    }

    /// <summary>소유자 번호로 찾는 관측용 조회다. 없으면 null이다. 소유자 번호가 같은 첫 항목을 돌려준다.</summary>
    /// <param name="owner">소유자 번호다.</param>
    /// <returns>전략 상태 또는 null이다.</returns>
    public AiImprovedPlan? PlanOfOwner(uint owner)
    {
        // token 오름차순으로 찾는다. 한 소유자에는 AI 본체가 하나뿐이다.
        foreach (KeyValuePair<uint, Entry> pair in _entries)
        {
            if (pair.Value.Plan.Owner == owner)
            {
                return pair.Value.Plan;
            }
        }

        return null;
    }

    /// <summary>등록된 AI 수다(검사용).</summary>
    /// <returns>등록 수다.</returns>
    public int Size() => _entries.Count;
}
