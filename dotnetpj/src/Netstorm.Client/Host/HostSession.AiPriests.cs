using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// AI 사제 행동을 같은 실제 본체/풀/현재 전역에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 본체/풀과 실제 하위를 빌리는 사제 행동 본체다.</summary>
    private RawAiPriestActions? _aiPriests;

    /// <summary>조립된 사제 행동 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiPriestActions AiPriests => _aiPriests ?? throw new InvalidOperationException("AI 사제 미연결");

    /// <summary>같은 HP/수집자/예약/의식 장치를 사제 하위 열일곱 갈고리에 연결한다.</summary>
    /// <param name="processes">같은 실제 장기 프로세스 Host다. 전략 조립과 같은 저장소를 빌린다.</param>
    /// <remarks>2026-11-25 R4-5b 사제 호출자용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 3005~3008행의 priest 갈고리 조립과 2939행의 frameHooks다.
    /// 2026-12-10 1.970에서 R6-live4c4 사제 탐색 결선으로 탐색·초기화를 실제 배치 탐색에 연결했다.
    /// 2026-12-10 1.971에서 R6-live4c5 건설 선택 결선으로 건설 선택·적 자금 조회를 실제 건설 선택에 연결했다.
    /// 2026-12-10 1.972에서 R6-live4c6 자원 선택 결선으로 수집을 실제 자원 선택에 연결했다.
    /// 2026-12-10 1.974에서 R6-live4c7 거리 결선으로 거리를 실제 이웃 발자국에 연결했다.
    /// 2026-12-10 1.975에서 R6-live4c8 이동 결선으로 경로 조회·귀환을 실제 이동에 연결했다. 제단·회수 명령의 실제 하위는 R6에서 잇는다.
    /// 2026-12-10 1.980에서 R6-live4c13 이동 결선으로 제단 조회·대상 이동·좌표 이동을 실제 제단 찾기와 이동 본체에 연결했다. 회수 명령의 실제 하위는 R6에서 잇는다.
    /// 2026-12-10 1.984에서 R6-live4c17 회수 결선으로 회수 요청을 실제 회수 명령에 연결했다. 사제 행동 경로의 회수 도달은 이동 대상 본체 결선 뒤에 잇는다.</remarks>
    private void BuildAiPriestDevice(SquidProcessHost processes)
    {
        if (_aiPriests is not null)
        {
            throw new InvalidOperationException("AI 사제 장치 중복 연결");
        }

        RawSquidReward hp = _fortHp ?? throw new InvalidOperationException("AI 사제 HP 미연결");
        _aiPriests = new RawAiPriestActions(AiBrainMemory, Pool,
            new AiPriestActionGlobals
            {
                Now = () => ProcessTime.Value,
                // 지도 상한은 독립 입력 기본값 256을 쓴다. 전략 조립과 같은 값이며 공유 Client 주소 연결은 R6에서 잇는다.
                MapLimit = () => 256,
                DaisType = () => GameAux.DaisTypeBox.Value,
            },
            new AiPriestActionHooks
            {
                Scan = ScanAiPriestSites,
                Vulnerable = sid => AiCollectors.Vulnerable(sid.Value),
                Busy = actor => processes.FindEvent(actor.Value, 0x493) is not null,
                Path = actor => AiMovement.MovementForm(actor),
                MaxHitPoints = sid => hp.MaxHitPoints(sid.Value),
                Ritual = sid => AiPriestPoints.InRitual(Pool, WorldFrames, sid),
                AltarEnemy = (enemy, dais) => AiPriestPoints.AltarContainsEnemy(Pool, dais, enemy, GameAux.AltarTypeBox.Value, (x, y, type) => new Sid(unchecked((ushort)FindWorldTypeAt(x, y, type)))),
                Target = (token, actor, target, sacrifice) => AiMovement.ToTarget(token, actor, target, sacrifice),
                Distance = (point, dais) => RawAiMovement.AiDistanceToFootprint(point, (_islandNeighbors ?? throw new InvalidOperationException("AI 사제 거리 이웃 미연결")).Footprint(dais.Value)),
                Select = token => AiBuildChoice.Select(token),
                Home = (token, actor) => AiMovement.Home(token, actor),
                Collect = (token, actor) => AiResourceChoice.CollectOrHome(token, actor),
                Deploy = (token, type, point) => AiCollectors.DeployWithNotice(token, type, point.X, point.Y, 0, 0),
                Begin = (token, request) => { PriestGuard.BeginSearch(token); AiBuildSearch.Initialize(token, request.Type, request.Bounds, request.Avoid, request.Owner); },
                Point = SendAiPriestToSite,
                EnemyLowFunds = token => AiBuildChoice.EnemyLowFunds(token),
                Salvage = target => RequestWorldSalvage(target.Value),
            });
    }

    /// <summary>현재 owner1..8의 실제 brain에서 사제 행동을 수행한다. brain이 없으면 거짓이다.</summary>
    /// <param name="owner">사제를 부릴 AI 소유자다.</param>
    /// <param name="priest">행동할 사제 SID 값이다. 0이면 빈 손으로 둔다.</param>
    /// <returns>brain이 있어 행동을 실행하면 참이다.</returns>
    /// <remarks>근거: cpppj RawCampaignSession.cpp 4940행의 ManageAiPriest다. SID 범위 검사는 런타임 갈고리에서 원문 순서로 하며 매 프레임 호출은 R4-5e 틱 결선에서 잇는다.</remarks>
    public bool ManageAiPriest(uint owner, ushort priest)
    {
        if (owner < 1 || owner > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "AI 사제 소유자는 1..8이어야 합니다.");
        }

        if (!AiBrains.TryGetValue(owner, out uint brain))
        {
            return false;
        }

        if (!PriestGuard.Watch(brain, priest)) AiPriests.Act(brain, new Sid(priest)); // 자동 프레임과 같이 개선 AI의 안전 확인을 먼저 한다. 2026-12-29 DN 2.503
        return true;
    }
}
