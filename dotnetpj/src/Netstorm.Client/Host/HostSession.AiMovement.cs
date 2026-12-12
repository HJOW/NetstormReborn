using Netstorm.Client.Mission;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// AI 이동(경로 조회·정지)을 같은 실제 본체·TYPE·이웃·내용물에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 본체·풀·권한·기하·헤더에 이동 본체를 빌린다.</summary>
    private RawAiMovement? _aiMovement;

    /// <summary>같은 실제 이동 TYPE 선택을 통지·운반 목표 조회와 공유한다. 조립 전에는 null이다.</summary>
    private RawMovementProcessTypes? _aiMovementTypes;
    /// <summary>같은 실제 접근점 기하를 이동 본체와 운반 대상 본체가 공유한다. 이동 장치 조립 전에는 null이다.</summary>
    private RawBoardTarget? _aiMovementBoard;
    /// <summary>같은 실제 발자국/경로 시작에 운반 대상 본체를 연결한다. 이동 장치 조립 전에는 null이다.</summary>
    private RawCarrierTarget? _aiCarrierTarget;
    /// <summary>같은 실제 Dais 의식에 희생 요청 본체를 연결한다. 이동 장치 조립 전에는 null이다.</summary>
    private RawPriestSacrificeRequest? _aiSacrificeRequest;
    /// <summary>같은 실제 Dais 의식의 희생 음악 요청 장치다. 바인딩 전에는 null이며 장면 음악은 Game 계층에서 잇는다.</summary>
    /// <remarks>2026-12-10 2.002에서 R6-live4c35 의식 음악 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 160행의 request music 조립이다.</remarks>
    private Action<string>? _aiSacrificeMusic;
    /// <summary>같은 세션 수송 서비스의 이동 요청 송신 장치다. 바인딩 전에는 null이며 실제 R11 수송 본체는 후속에서 잇는다.</summary>
    /// <remarks>2026-12-13 2.007에서 R6-live4c40 이동 송신 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다.</remarks>
    private Action<int, byte[]>? _aiMoveSendRequest;
    /// <summary>같은 실제 귀환·간헐천 목록과 경로 시각에 귀환 선택 본체를 연결한다. 이동 장치 조립 전에는 null이다.</summary>
    private RawCarrierChoice? _aiCarrierChoice;
    /// <summary>귀환 선택의 현재 탐색 설정/타입/임시 metric을 이동 장치와 공유한다.</summary>
    private readonly CarrierChoiceState _aiCarrierChoiceState = new();

    /// <summary>조립한 이동 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiMovement AiMovement => _aiMovement ?? throw new InvalidOperationException("AI 이동 미연결");
    /// <summary>같은 실제 이동 장치에 조립한 운반 대상 본체를 빌려준다. 이동 장치 조립 전에는 명시 오류다.</summary>
    public RawCarrierTarget AiCarrierTarget => _aiCarrierTarget ?? throw new InvalidOperationException("AI 운반 대상 미연결");
    /// <summary>같은 실제 이동 장치에 조립한 희생 요청 본체를 빌려준다. 이동 장치 조립 전에는 명시 오류다.</summary>
    public RawPriestSacrificeRequest AiSacrificeRequest => _aiSacrificeRequest ?? throw new InvalidOperationException("AI 희생 요청 미연결");
    /// <summary>같은 실제 이동 장치에 조립한 귀환 선택 본체를 빌려준다. 이동 장치 조립 전에는 명시 오류다.</summary>
    public RawCarrierChoice AiCarrierChoice => _aiCarrierChoice ?? throw new InvalidOperationException("AI 귀환 선택 미연결");

    /// <summary>같은 현재 경로 TargetA/B를 행동과 공유한다. 없으면 0/0이다.</summary>
    /// <param name="sid">조회할 운반자 SID 값이다.</param>
    /// <returns>현재 이동 프로세스의 두 대상이며 없으면 0/0이다.</returns>
    /// <remarks>2026-12-10 1.981에서 R6-live4c14 통지·운반 목표 조회 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2958행의 AiCarrierTargets다.
    /// 같은 공유 사제 선택·내용물 조회·프로세스 Host를 쓰며 원본처럼 2원소로 돌려준다.</remarks>
    private uint[] AiCarrierTargets(int sid)
    {
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("AI 이동 목표 조회 TYPE 미연결");
        uint kind = RawMovementProcessTypes.Select(Pool.Edition, types, _aiMovementTypes ?? throw new InvalidOperationException("AI 이동 목표 조회 이동 선택 미연결"), Pool.Slot(sid)[RawSidPool.TypeOffset]);
        int form = new RawContainedLookup(Pool, DestroyWorldObject).Find(sid, kind);
        if (form == 0)
        {
            return new uint[] { 0u, 0u };
        }

        var path = PlayerProcesses.FromForm(form) as RawPathProcess ?? throw new InvalidOperationException("AI 현재 이동 프로세스 미연결");
        return new uint[] { path.Runtime.TargetA, path.Runtime.TargetB };
    }

    /// <summary>같은 실제 Dais 의식의 희생 음악 요청기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="music">같은 장면 음악에 같은 이름으로 요청하는 실제 장치다.</param>
    /// <remarks>2026-12-10 2.002에서 R6-live4c35 의식 음악 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignRitual.inc 160행의 request music 조립이다. 장면 음악 본체 연결은 Game 계층 후속에서 잇는다.</remarks>
    public void BindAiSacrificeMusicRequest(Action<string> music)
    {
        ArgumentNullException.ThrowIfNull(music);
        if (_aiSacrificeMusic is not null)
        {
            throw new InvalidOperationException("AI 희생 음악 요청 장치 중복 연결");
        }

        _aiSacrificeMusic = music;
    }

    /// <summary>같은 세션 수송 서비스의 이동 요청 송신기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="send">같은 수송에 대상과 패킷을 보내는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.007에서 R6-live4c40 이동 송신 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다. 실제 R11 수송 본체 연결은 후속에서 잇는다.</remarks>
    public void BindAiMoveSendRequest(Action<int, byte[]> send)
    {
        ArgumentNullException.ThrowIfNull(send);
        if (_aiMoveSendRequest is not null)
        {
            throw new InvalidOperationException("AI 이동 송신 요청 장치 중복 연결");
        }

        _aiMoveSendRequest = send;
    }

    /// <summary>같은 세션 수송 서비스로 이동 요청을 송신한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="target">보낼 대상 값이다. 원본 이동 송신은 9를 쓴다.</param>
    /// <param name="packet">보낼 18바이트 이동 패킷이다.</param>
    /// <remarks>2026-12-13 2.007에서 R6-live4c40 이동 송신 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2963행의 hooks send 조립이다. 이동 송신 갈고리와 검사가 같은 진입점을 공유하며 실제 R11 수송 본체 연결은 후속에서 잇는다.</remarks>
    public void SendAiMoveRequest(int target, byte[] packet)
    {
        ArgumentNullException.ThrowIfNull(packet);
        (_aiMoveSendRequest ?? throw new InvalidOperationException("AI 이동 송신 미연결(R11): 수송 요청"))(target, packet);
    }

    /// <summary>같은 실제 이동 TYPE·종속 조회·발자국·거리·로그에 이동 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="destroy">같은 실제 월드 파괴다. 전략 조립과 같은 대리자를 빌린다.</param>
    /// <remarks>2026-12-10 1.975에서 R6-live4c8 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2960~2965행의 이동 조립이다.
    /// 이동 TYPE(실제 사제 월드 선택과 같은 GameAux 공유 상자)·종속 조회(실제 내용물 조회)·발자국(실제 이웃)·거리(실제 발자국 거리)·로그(실제 로그)는 실제 장치에 잇고,
    /// 대상 접근·희생·경로 시작·이름은 같은 실제 운반 대상·희생 요청·경로 시작·객체 이름 장치에 잇는다. 송신은 2026-12-13 2.007에서 같은 세션 수송 바인딩에 이었고 실제 R11 수송 본체는 후속에서 잇는다.
    /// 보드·헤더는 호출 경로(ToPoint/ToTarget/Home)에서만 쓰므로 최소값으로 둔다.</remarks>
    private void BuildAiMovementDevice(IReadOnlyList<OriginalTypeRecord> types, Action<int, uint> destroy)
    {
        if (_aiMovement is not null)
        {
            throw new InvalidOperationException("AI 이동 장치 중복 연결");
        }

        ArgumentNullException.ThrowIfNull(types);
        RawSquidNeighbors neighbors = _islandNeighbors ?? throw new InvalidOperationException("AI 이동 이웃 미연결");
        var movementTypes = new RawMovementProcessTypes(GameAux.PriestTypeBox, GameAux);
        _aiMovementTypes = movementTypes;
        var board = new RawBoardTarget(new BoardTargetState());
        _aiMovementBoard = board;
        var packet = new CarrierMoveState();
        _aiMovement = new RawAiMovement(AiBrainMemory, Pool, () => Gameplay.Authority.Boss, board, packet,
            new AiMovementHooks
            {
                Movement = type => RawMovementProcessTypes.Select(Pool.Edition, types, movementTypes, type),
                Lookup = (actor, type, index, remove) => new Sid(unchecked((ushort)new RawContainedLookup(Pool, (sid, flags) => destroy(sid, flags)).Find(actor.Value, type, index, remove))),
                Footprint = sid => neighbors.Footprint(sid.Value),
                Send = (target, packet) => SendAiMoveRequest(target, packet),
                Sacrifice = (actor, target) => AiSacrificeRequest.Begin(actor, target),
                Target = (actor, target, replace, helper) => AiCarrierTarget.StartTarget(actor, target, replace, helper),
                Start = request => StartAiMotionPath(request),
                Name = parent => System.Text.Encoding.Latin1.GetString(FixedPacketNeed(_squidPacketNames).Name(parent.Value)),
                LogTarget = (token, source, target) => _aiRuntimeLogs.Add(token + ":move:" + source + "->" + target),
                LogPoint = (token, name, x, y) => _aiRuntimeLogs.Add(token + ":move:" + name + ":" + x + "," + y),
                Distance = (point, target) => RawAiMovement.AiDistanceToFootprint(point, neighbors.Footprint(target.Value)),
            });
        _aiCarrierTarget = BuildAiCarrierTargetDevice(types, neighbors, board);
        _aiSacrificeRequest = BuildAiSacrificeRequestDevice(destroy);
        _aiCarrierChoice = BuildAiCarrierChoiceDevice(types, neighbors, board);
    }
    /// <summary>사용자 이동/대상 접근/AI가 같은 489080 종류별 실제 BFS/Host 시작을 공유한다.</summary>
    /// <param name="request">시작할 경로 요청이다.</param>
    /// <returns>시작한 경로의 Form 값이며 실패하면 0이다.</returns>
    /// <remarks>2026-12-10 1.990에서 R6-live4c23 이동 시작 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3019~3024행의 StartMotion이다.
    /// 사제/운반 일곱 종류/건설 종류를 같은 실제 starters에 잇고 새 경로 종류는 원문처럼 거부한다.</remarks>
    private ulong StartAiMotionPath(RawPathStartRequest request)
    {
        uint kind = Pool.Slot(request.Parent)[RawSidPool.TypeOffset];
        RawPathStartState start = PathStartState;
        RawPathProcess? path;
        if (kind == start.PriestType) path = StartPriestPath(request);
        else if (kind is 133 or 111 or 141 or 146 or 135 or 137 or 156) path = StartCarrierPath(request);
        else if (kind == start.TeleportType || kind == start.ManaBoltType) path = StartConstructionPath(request);
        else throw new InvalidOperationException("다른 실제 운반 경로 미복원 경계");
        return path is null ? 0ul : (ulong)path.Form();
    }
    /// <summary>같은 실제 이동 장치에 운반 대상 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="neighbors">같은 실제 이웃 발자국이다.</param>
    /// <param name="board">이동 본체와 공유하는 실제 접근점 기하다.</param>
    /// <returns>조립한 운반 대상 본체다.</returns>
    /// <remarks>2026-12-10 1.990에서 R6-live4c23 이동 대상 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3870~3876행의 운반 대상 조립이다.
    /// 발자국은 같은 실제 이웃에 잇고 시작은 같은 종류별 실제 시작에 잇는다. 귀환 선택은 같은 실제 귀환 선택 본체에 잇는다.</remarks>
    private RawCarrierTarget BuildAiCarrierTargetDevice(IReadOnlyList<OriginalTypeRecord> types, RawSquidNeighbors neighbors, RawBoardTarget board)
    {
        var hooks = new CarrierTargetHooks
        {
            Footprint = sid => neighbors.Footprint(sid.Value),
            Start = request => StartAiMotionPath(request),
            ChooseReturn = parent => AiCarrierChoice.ChooseReturn(parent),
        };
        return new RawCarrierTarget(Pool, types, PlayerRecords, () => Gameplay.Authority.Boss, board, hooks);
    }
    /// <summary>같은 실제 이동 장치에 희생 요청 본체를 연결한다.</summary>
    /// <param name="destroy">같은 실제 가상 삭제다.</param>
    /// <returns>조립한 희생 요청 본체다.</returns>
    /// <remarks>2026-12-10 1.990에서 R6-live4c23 이동 의식 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignRitual.inc</c> 148~160행의 희생 요청 조립이다.
    /// 자격·의식 명령은 같은 실제 Dais 정기 본체에 잇고 내용물 제거는 같은 실제 종속 체인을 읽는다.
    /// 음악은 같은 세션 음악 요청 장치에 잇는다(2026-12-10 2.002 R6-live4c35 의식 음악 결선, 장면 음악 본체 연결은 Game 후속).</remarks>
    private RawPriestSacrificeRequest BuildAiSacrificeRequestDevice(Action<int, uint> destroy)
    {
        var hooks = new PriestSacrificeRequestHooks
        {
            Allowed = (dais, priest) => SessionDaisRegular.CanBridge(dais.Value, priest.Value),
            Remove = (parent, type, index, remove) => RemoveAiSacrificeContained(parent, type, index, remove, destroy),
            Command = (dais, priest, current) => SessionDaisRegular.BridgeCommand(dais.Value, priest.Value, current),
            Music = name => (_aiSacrificeMusic ?? throw new InvalidOperationException("AI 희생 의식 음악 미연결(R6): 장면 음악"))(name),
        };
        return new RawPriestSacrificeRequest(Pool, () => GameAux.NuggetTypeBox.Value, () => MissionPlayer.BattleOwner, hooks);
    }
    /// <summary>같은 실제 이동 장치에 귀환 선택 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다.</param>
    /// <param name="neighbors">같은 실제 이웃 발자국이다.</param>
    /// <param name="board">이동 본체와 공유하는 실제 접근점 기하다.</param>
    /// <returns>조립한 귀환 선택 본체다.</returns>
    /// <remarks>2026-12-10 1.994에서 R6-live4c27 접근 귀환 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3860~3866행의 귀환 선택 조립이다.
    /// 목록은 같은 실제 별도 신전·아웃포스트·간헐천 목록에 잇고 시각·진단은 같은 실제 장치를 읽는다.
    /// 이동 속도·발자국·임시 탐색·유효성·그래프는 같은 실제 경로·이웃·도착·배치 앵커에 잇는다.</remarks>
    private RawCarrierChoice BuildAiCarrierChoiceDevice(IReadOnlyList<OriginalTypeRecord> types, RawSquidNeighbors neighbors, RawBoardTarget board)
    {
        var hooks = new CarrierChoiceHooks
        {
            Movement = sid =>
            {
                RawPathStartType metadata = FixedPacketNeed(_pathEffects?.Metadata)(sid.Value);
                return new RawPathPoint(metadata.Speed, metadata.TurningSpeed);
            },
            Footprint = sid => neighbors.Footprint(sid.Value),
            Search = (temporary, mover, start, destination, flags) => { _ = SearchPathCandidate(temporary, mover.Value, start, destination, flags); },
            ValidReturn = (parent, target) => PathCarrierArrival.ValidReturn(parent.Value, target.Value),
            ValidGeyser = (parent, target) => PathCarrierArrival.ValidGeyser(parent.Value, target.Value),
            GraphFor = sid => (_motionAnchor ?? throw new InvalidOperationException("AI 귀환 후보 그래프 미연결")).GraphFor(sid.Value),
            Assertion = line => _aiRuntimeDiagnostics.Add("carrierchoice:" + line),
        };
        return new RawCarrierChoice(Pool, types, PlayerRecords, SidLists.Outposts, SidLists.Geysers, () => ProcessTime.Value, new RawCheckingFlag(() => AiChecking.Read()), board, _aiCarrierChoiceState, hooks);
    }

    /// <summary>같은 세션의 실제 Dais 정기 본체를 빌려준다. Dais 정기 장치 연결 전에는 명시 오류다.</summary>
    private RawDaisRegular SessionDaisRegular => _daisRegular ?? throw new InvalidOperationException("실제 세션 Dais 정기 미연결");
    /// <summary>원문 4b26f0처럼 부모 종속 체인에서 WORD18 종류가 같은 항목을 순서대로 세어 제거한다.</summary>
    /// <param name="parent">살필 부모 SID다.</param>
    /// <param name="type">고를 WORD18 종류다.</param>
    /// <param name="index">앞에서 건너뛸 일치 개수다.</param>
    /// <param name="remove">찾은 항목을 삭제할지다. 0이면 두지 않고 0이 아니면 삭제한다.</param>
    /// <param name="destroy">같은 실제 가상 삭제다.</param>
    /// <remarks>2026-12-10 1.990에서 R6-live4c23 이동 의식 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignRitual.inc</c> 150~157행의 remove 조립이다. 다음 링크를 먼저 저장하므로 호출자의 삭제에도 순서가 유지된다.</remarks>
    private void RemoveAiSacrificeContained(Sid parent, uint type, uint index, uint remove, Action<int, uint> destroy)
    {
        int current = Pool.Slot(parent.Value)[6] | (Pool.Slot(parent.Value)[7] << 8);
        var visited = new HashSet<int>();
        // 삭제가 슬롯을 반납하거나 next를 바꾸므로 다음 링크는 효과 전에 읽는다.
        while (current != 0)
        {
            if (current >= Pool.Capacity || !visited.Add(current)) throw new InvalidOperationException("AI 희생 내용물 종속 체인 손상");
            ReadOnlySpan<byte> raw = Pool.Slot(current);
            int next = raw[4] | (raw[5] << 8);
            if ((uint)(raw[18] | (raw[19] << 8)) == type)
            {
                if (index == 0)
                {
                    if (remove == 0) return;
                    if (Pool.IsServer || (current > 4 && current < RawSidPool.ServerFirst)) destroy(current, 0);
                }

                index--;
            }

            current = next;
        }
    }
}
