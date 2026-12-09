using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host;

// AI 다리 후보·검색·계획·전략 본체를 실제 세션 장치에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 본체·풀·TYPE·프레임·지형을 빌리는 실제 다리 후보 본체다.</summary>
    private RawAiBridgeCandidates? _aiBridgeCandidates;

    /// <summary>조립한 다리 후보 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiBridgeCandidates AiBridgeCandidates => _aiBridgeCandidates ?? throw new InvalidOperationException("AI 다리 후보 미연결");

    /// <summary>같은 본체·프레임·지형·난수를 빌리는 실제 다리 검색 본체다.</summary>
    private RawAiBridgeSearch? _aiBridgeSearch;

    /// <summary>조립한 다리 검색 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiBridgeSearch AiBridgeSearch => _aiBridgeSearch ?? throw new InvalidOperationException("AI 다리 검색 미연결");

    /// <summary>같은 후보·난수·시각·그래프를 빌리는 실제 다리 계획 본체다.</summary>
    private RawAiBridgePlanning? _aiBridgePlanning;

    /// <summary>조립한 다리 계획 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiBridgePlanning AiBridgePlanning => _aiBridgePlanning ?? throw new InvalidOperationException("AI 다리 계획 미연결");

    /// <summary>같은 본체·풀·TYPE·난수를 빌리는 실제 다리 전략 본체다.</summary>
    private RawAiBridgeStrategies? _aiBridgeStrategies;

    /// <summary>조립한 다리 전략 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiBridgeStrategies AiBridgeStrategies => _aiBridgeStrategies ?? throw new InvalidOperationException("AI 다리 전략 미연결");

    /// <summary>현재 owner 기술 부모를 같은 Player 기록에서 읽는다. 원문 범위 밖은 거부한다.</summary>
    /// <param name="player">같은 실제 화신 부모다.</param>
    /// <param name="pool">같은 실제 월드 정체성이다.</param>
    /// <param name="owner">조회할 소유자 번호다.</param>
    /// <returns>현재 기술 부모 SID 값이다.</returns>
    /// <remarks>2026-12-10 1.963에서 R6-live3 다리 본체 결선용으로 추가했다. 배치 선택·전개와 같은 조립(cpppj
    /// <c>src/client/RawCampaignSession.cpp</c> 2886·2923·2933행)을 공유한다.</remarks>
    private static uint SharedAiTechnologyParent(RawPlayerWorld player, RawSidPool pool, uint owner)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(pool);
        uint parent = player.Technology(unchecked((int)owner));
        if (parent > 65535 || parent >= (uint)pool.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "AI 현재 기술부모 SID 범위");
        }

        return parent;
    }

    /// <summary>같은 세션 풀·TYPE·프레임·지형·기록·finder·프로세스·난수·그래프에 다리 후보·검색·계획·전략 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="strategy">같은 실제 전략 본체다. 다리 갱신을 공유한다.</param>
    /// <param name="graph">같은 실제 그래프 조회다.</param>
    /// <remarks>2026-12-10 1.963에서 R6-live3 다리 본체 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2898~2899·2918·2920·2932~2942행의 후보·검색·계획·전략 조립이다.
    /// 2026-12-10 1.977에서 R6-live4c10 자원 선택 결선으로 귀환·재분류·선택을 실제 자원 선택에 연결했다. 경로 전진·연장은 R6에서 잇는다.</remarks>
    private void BuildAiBridgesDevice(IReadOnlyList<OriginalTypeRecord> types, RawAiStrategySetup strategy, Func<Sid, uint> graph)
    {
        if (_aiBridgeStrategies is not null)
        {
            throw new InvalidOperationException("AI 다리 장치 중복 연결");
        }

        RawPlayerWorld player = _livePlayerWorld ?? throw new InvalidOperationException("AI 다리 화신 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("AI 다리 지형 해시 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("AI 다리 지형 spots 미연결");
        var candidates = new RawAiBridgeCandidates(AiBrainMemory, Pool, types, WorldFrames, hash.BorrowEntries(0), spots,
            new AiBridgeCandidateTypes
            {
                Bridge = () => BridgeState.BridgeType,
                Fencemark = () => _fenceMarkerType.Value,
                WindArcher = () => unchecked((uint)FindTypeByName(types, "windArcher")),
            });
        var search = new RawAiBridgeSearch(AiBrainMemory, WorldFrames, spots, () => BridgeState.BridgeType, Game);
        var planning = new RawAiBridgePlanning(candidates, Game, () => ProcessTime.Value, graph);
        var strategies = new RawAiBridgeStrategies(AiBrainMemory, Pool, types, Game,
            new AiBridgeStrategyGlobals
            {
                Now = () => ProcessTime.Value,
                MapLimit = () => 256,
                InvalidGraph = () => TerrainBookkeeping.InvalidGraph,
                Checking = () => AiChecking.Read() != 0,
                Disabled = () => false,
                GeyserLog = () => Gameplay.AiDebug.Word(0x52f3dc),
            },
            new AiBridgeStrategyHooks
            {
                Technology = owner => new Sid(unchecked((ushort)SharedAiTechnologyParent(player, Pool, owner))),
                Refresh = (token, parent) => strategy.RefreshBridges(token, unchecked((int)parent.Value)),
                Graph = graph,
                Center = sid =>
                {
                    float[] point = AiFootCenter(unchecked((int)sid.Value));
                    return new RawPathPoint(point[0], point[1]);
                },
                Connected = (token, sid) => planning.Connected(token, sid),
                Delay = token => planning.DelayRetry(token),
                Home = token => AiResourceChoice.HomeCenter(token),
                Reclassify = token => AiResourceChoice.ReclassifyDisconnected(token),
                Select = (token, point, excluded, required) => AiResourceChoice.Select(token, 0x348, point, excluded, required),
                RandomStart = (token, bounds) => planning.RandomStart(token, bounds),
                Advance = (_, _) => throw new InvalidOperationException("AI 다리 경로 전진 미연결(R6)"),
                Extend = (_, _, _) => throw new InvalidOperationException("AI 다리 경로 연장 미연결(R6)"),
                Rectangle = (left, top, right, bottom) => planning.RectangleFree(left, top, right, bottom),
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("bridges:" + line + ":" + text),
                Log = (token, kind, action, sid) =>
                {
                    uint owner = BinaryPrimitives.ReadUInt32LittleEndian(AiBrainMemory.Bytes(token).AsSpan(0x260, 4));
                    string text = action switch
                    {
                        AiBridgeStrategyLog.Requeued => $"Put given-up-on geyser {sid} back into the yetToConnect list.",
                        AiBridgeStrategyLog.Abandoned => $"Gave up on geyser {sid}.",
                        _ => $"Trying geyser {sid}.",
                    };
                    _aiRuntimeLogs.Add(kind + ":AI" + unchecked((int)owner) + ": " + text);
                },
            });
        _aiBridgeCandidates = candidates;
        _aiBridgeSearch = search;
        _aiBridgePlanning = planning;
        _aiBridgeStrategies = strategies;
    }
}
