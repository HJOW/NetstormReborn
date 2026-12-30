using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// AI 자원 선택(간헐천·포획 운반자·끊긴 목록)을 같은 실제 중심·그래프·내용물에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 실제 본체·TYPE·무효 그래프에 자원 선택 본체를 빌린다.</summary>
    private RawAiResourceChoice? _aiResourceChoice;

    /// <summary>조립한 자원 선택 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiResourceChoice AiResourceChoice => _aiResourceChoice ?? throw new InvalidOperationException("AI 자원 선택 미연결");

    /// <summary>같은 실제 중심·그래프·내용물·로그에 자원 선택 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <remarks>2026-12-10 1.972에서 R6-live4c6 자원 선택 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2966~2969행의 자원 선택 조립이다.
    /// 중심(실제 발 중심)·그래프(실제 그래프)·크리스털(실제 내용물 개수)·포획/끊김 로그(실제 로그)·진단(실제 진단)은 실제 장치에 잇고,
    /// 좌표 이동·귀환은 같은 실제 이동 본체에 잇는다.</remarks>
    private void BuildAiResourceChoiceDevice(IReadOnlyList<OriginalTypeRecord> types)
    {
        if (_aiResourceChoice is not null)
        {
            throw new InvalidOperationException("AI 자원 선택 장치 중복 연결");
        }

        ArgumentNullException.ThrowIfNull(types);
        RawAiGraph graph = _aiGraph ?? throw new InvalidOperationException("AI 자원 선택 그래프 미연결");
        ContainedFinderState contained = _aiFinderState ?? throw new InvalidOperationException("AI 자원 선택 내용물 검색 미연결");
        _aiResourceChoice = new RawAiResourceChoice(AiBrainMemory, Pool, types, () => TerrainBookkeeping.InvalidGraph,
            new AiResourceChoiceHooks
            {
                Center = sid =>
                {
                    float[] point = AiFootCenter(unchecked((int)sid.Value));
                    return new RawPathPoint(point[0], point[1]);
                },
                Graph = sid => graph.GraphFor(sid.Value),
                Crystals = actor => RawContainedFinder.CountContained(Pool, contained, actor.Value, 0x20, GameAux.NuggetTypeBox.Value),
                // 골렘 등 사제가 아닌 운반체와 기존 전략 AI는 그대로 이동한다. 2026-12-29 DN 2.503에서 사제 안전 판단을 끼웠다.
                Target = (token, actor, target) => { float[] center = AiFootCenter(target.Value); _ = PriestGuard.Collect(token, actor.Value, center[0], center[1], () => AiMovement.ToTarget(token, actor, target, 0)); },
                Home = (token, actor) => AiMovement.Home(token, actor),
                Allow = (token, actor, target) => { float[] center = AiFootCenter(target.Value); return PriestGuard.Allows(token, actor.Value, center[0], center[1]); },
                CaptureLog = (token, actor) =>
                {
                    uint owner = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(token).AsSpan(0x260, 4));
                    _aiRuntimeLogs.Add(token + ":resource:capture:" + actor.Value + ":AI" + unchecked((int)owner));
                },
                DisconnectedLog = (token, geyser) =>
                {
                    uint owner = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(token).AsSpan(0x260, 4));
                    _aiRuntimeLogs.Add(token + ":resource:disconnected:" + geyser.Value + ":AI" + unchecked((int)owner));
                },
                Assertion = text => _aiRuntimeDiagnostics.Add("resource:" + text),
            });
    }
}
