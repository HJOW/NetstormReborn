using System.Text;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

// AI 배치 표적·평가를 같은 실제 본체·TYPE·공급·부족 좌표에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 본체·TYPE·실제 검색 하위로 점수를 매기는 배치 표적 본체다.</summary>
    private RawAiDropTargets? _aiDropTargets;

    /// <summary>조립한 배치 표적 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiDropTargets AiDropTargets => _aiDropTargets ?? throw new InvalidOperationException("AI 배치 표적 미연결");

    /// <summary>같은 본체·표적·공급·부족 좌표로 후보를 승인하는 배치 평가 본체다.</summary>
    private RawAiDropEvaluation? _aiDropEvaluation;

    /// <summary>조립한 배치 평가 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiDropEvaluation AiDropEvaluation => _aiDropEvaluation ?? throw new InvalidOperationException("AI 배치 평가 미연결");

    /// <summary>같은 실제 공급·부족 좌표·배치 검사에 배치 표적·평가 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <remarks>2026-12-10 1.968에서 R6-live4c2 스캔 후보 평가 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2981~2984행의 표적·평가 조립이다.
    /// 공급 경로(Collect·Energy·Dry·MayPlace·Unsupported·DryLog)는 실제 장치에 잇고,
    /// Gun·Ground·Blockers 총 검색은 실제 총 검색 월드에 잇는다.</remarks>
    private void BuildAiDropEvaluationDevice(IReadOnlyList<OriginalTypeRecord> types)
    {
        if (_aiDropTargets is not null || _aiDropEvaluation is not null)
        {
            throw new InvalidOperationException("AI 배치 평가 장치 중복 연결");
        }

        ArgumentNullException.ThrowIfNull(types);
        RawSquidReward hp = _fortHp ?? throw new InvalidOperationException("AI 배치 평가 HP 미연결");
        ContainedFinderState finder = _aiFinderState ?? throw new InvalidOperationException("AI 배치 평가 내용물 검색 미연결");
        var targets = new RawAiDropTargets(AiBrainMemory, Pool, types,
            new AiDropTargetGlobals
            {
                AltarType = () => GameAux.AltarTypeBox.Value,
                DirectionalType = () => GameAux.WindBlockerTypeBox.Value,
            },
            new AiDropTargetHooks
            {
                Captive = target => AiContainedGenus.Find(Pool, finder, types, target, 0x20, 0x200000, 0),
                Rate = target => types[Pool.Slot(target.Value)[RawSidPool.TypeOffset]].DamagePerSecond,
                MaxHitPoints = target => hp.MaxHitPoints(target.Value),
                Gun = (x, y, type, direction, owner) => new Sid(WorldGunTarget.FindTarget(x, y, type, direction, owner)),
                Ground = (x, y, type, owner) => AiGroundTarget.Find(x, y, type, owner),
                // 20차: 개선 전략의 점수 보정이다. 기존 전략 AI에는 입력 그대로 돌려준다. (2026-12-24 CP-AI20)
                Adjust = (token, target, score) => AiImproved.AdjustScore(token, target.Value, score),
                Blockers = (owner, point, capacity) => AiGunBlocker.Collect(owner, point, capacity),
                Center = target =>
                {
                    float[] point = AiFootCenter(unchecked((int)target.Value));
                    return new RawPathPoint(point[0], point[1]);
                },
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("droptarget:" + line + ":" + text),
            });
        var evaluation = new RawAiDropEvaluation(AiBrainMemory, Pool, types, targets,
            new AiDropEvaluationGlobals
            {
                ManaRadius = () => Gameplay.ManaRadius,
                ProbeType = () => 71u,
            },
            new AiDropEvaluationHooks
            {
                Collect = (text, x, y, type, owner, theme) => text.Append(CollectEnergy(x, y, type, owner, theme)),
                MayPlace = query => MayPlaceMissionFortGameplay(query),
                Energy = (text, x, y, type, owner) =>
                {
                    uint result = EnergySupply.Evaluate(x, y, type, owner, out string output);
                    text.Append(output);
                    return result;
                },
                Dry = (token, x, y, type) => AiDrySpots.Add(token, x, y, type),
                Unsupported = (token, type) =>
                {
                    uint owner = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(token).AsSpan(0x260, 4));
                    _aiRuntimeLogs.Add(token + ":dropeval:unsupported:" + type + ":AI" + unchecked((int)owner) + ": " + types[(int)type].Name);
                },
                DryLog = (token, x, y) =>
                {
                    uint owner = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(token).AsSpan(0x260, 4));
                    _aiRuntimeLogs.Add(token + ":dropeval:dry:" + x + "," + y + ":AI" + unchecked((int)owner));
                },
            });
        _aiDropTargets = targets;
        _aiDropEvaluation = evaluation;
    }
}
