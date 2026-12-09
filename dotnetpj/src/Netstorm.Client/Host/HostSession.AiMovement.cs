using Netstorm.Client.Mission;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// AI 이동(경로 조회·정지)을 같은 실제 본체·TYPE·이웃·내용물에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 본체·풀·권한·기하·헤더에 이동 본체를 빌린다.</summary>
    private RawAiMovement? _aiMovement;

    /// <summary>조립한 이동 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiMovement AiMovement => _aiMovement ?? throw new InvalidOperationException("AI 이동 미연결");

    /// <summary>같은 실제 이동 TYPE·종속 조회·발자국·거리·로그에 이동 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="destroy">같은 실제 월드 파괴다. 전략 조립과 같은 대리자를 빌린다.</param>
    /// <remarks>2026-12-10 1.975에서 R6-live4c8 이동 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2960~2965행의 이동 조립이다.
    /// 이동 TYPE(실제 사제 월드 선택과 같은 GameAux 공유 상자)·종속 조회(실제 내용물 조회)·발자국(실제 이웃)·거리(실제 발자국 거리)·로그(실제 로그)는 실제 장치에 잇고,
    /// 송신(R11 수송)·의식·접근·시작·이름의 실제 월드 하위는 R6 이동 후속에서 잇는다.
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
        var board = new RawBoardTarget(new BoardTargetState());
        var packet = new CarrierMoveState();
        _aiMovement = new RawAiMovement(AiBrainMemory, Pool, () => Gameplay.Authority.Boss, board, packet,
            new AiMovementHooks
            {
                Movement = type => RawMovementProcessTypes.Select(Pool.Edition, types, movementTypes, type),
                Lookup = (actor, type, index, remove) => new Sid(unchecked((ushort)new RawContainedLookup(Pool, (sid, flags) => destroy(sid, flags)).Find(actor.Value, type, index, remove))),
                Footprint = sid => neighbors.Footprint(sid.Value),
                Send = (_, _) => throw new InvalidOperationException("AI 이동 송신 미연결(R11): 수송 요청"),
                Sacrifice = (_, _) => throw new InvalidOperationException("AI 이동 의식 미연결(R6): 희생 월드"),
                Target = (_, _, _, _) => throw new InvalidOperationException("AI 이동 대상 미연결(R6): 접근 월드"),
                Start = _ => throw new InvalidOperationException("AI 이동 시작 미연결(R6): 경로 월드"),
                Name = _ => throw new InvalidOperationException("AI 이동 이름 미연결(R6): 객체 이름"),
                LogTarget = (token, source, target) => _aiRuntimeLogs.Add(token + ":move:" + source + "->" + target),
                LogPoint = (token, name, x, y) => _aiRuntimeLogs.Add(token + ":move:" + name + ":" + x + "," + y),
                Distance = (point, target) => RawAiMovement.AiDistanceToFootprint(point, neighbors.Footprint(target.Value)),
            });
    }
}
