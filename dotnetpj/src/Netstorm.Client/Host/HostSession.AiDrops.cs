using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host;

// AI 배치 선택·스캔·배치 본체를 실제 세션 장치에 연결한다.
public sealed partial class HostSession
{
    /// <summary>같은 본체·풀·TYPE·난수·현재 전역을 빌리는 실제 배치 본체다.</summary>
    private RawAiDropActions? _aiDrops;

    /// <summary>조립한 배치 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiDropActions AiDrops => _aiDrops ?? throw new InvalidOperationException("AI 배치 미연결");

    /// <summary>같은 본체·TYPE·공용 난수를 빌리는 실제 배치 선택 본체다.</summary>
    private RawAiDropSelection? _aiDropSelection;

    /// <summary>조립한 배치 선택 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiDropSelection AiDropSelection => _aiDropSelection ?? throw new InvalidOperationException("AI 배치 선택 미연결");

    /// <summary>같은 본체·풀·TYPE·프레임·지형을 빌리는 실제 배치 스캔 본체다.</summary>
    private RawAiDropScan? _aiDropScan;

    /// <summary>조립한 배치 스캔 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiDropScan AiDropScan => _aiDropScan ?? throw new InvalidOperationException("AI 배치 스캔 미연결");

    /// <summary>같은 본체·풀·TYPE·내용물 생성을 빌리는 실제 배치 전개 본체다.</summary>
    private RawAiDeployment? _aiDeployment;

    /// <summary>조립한 배치 전개 본체를 빌려준다. 조립 전에는 명시 오류다.</summary>
    public RawAiDeployment AiDeployment => _aiDeployment ?? throw new InvalidOperationException("AI 배치 전개 미연결");

    /// <summary>전개 Regular 확보분을 두는 실제 세션 슬롯이다. 확보·부착 사이에만 값이 있다.</summary>
    private RegularProcess? _aiDeploymentReserved;

    /// <summary>전개가 호출자에게 빌리는 실제 로컬 건설자 이동 플래그다.</summary>
    private bool _aiMoveLocalBuilder;

    /// <summary>같은 실제 TYPE 프레임과 함께 적재한 자산 정의 사본이다. 에너지 요구 문자열 결선에 쓴다.</summary>
    /// <remarks>2026-12-10 1.963에서 R6-live2 배치 본체 결선용으로 추가했다.
    /// 프레임과 같은 호출에서 같은 목록을 보관하므로 빌린 표의 재설치를 거부한 뒤에도 일치한다.</remarks>
    private IReadOnlyList<RiftTypeDefinition>? _worldTypeDefinitions;

    /// <summary>현재 owner 기술 부모를 같은 Player 기록에서 읽는다. 원문 범위 밖은 거부한다.</summary>
    /// <param name="owner">조회할 소유자 번호다.</param>
    /// <returns>현재 기술 부모 SID 값이다.</returns>
    /// <remarks>2026-12-10 1.963에서 R6-live2 배치 선택·전개 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2886·2923·2933행의 technology 조립이다.</remarks>
    private uint AiDropTechnologyParent(uint owner)
    {
        RawPlayerWorld player = _livePlayerWorld ?? throw new InvalidOperationException("AI 배치 현재 기술부모 화신 미연결");
        uint parent = player.Technology(unchecked((int)owner));
        if (parent > 65535 || parent >= (uint)Pool.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "AI 배치 현재 기술부모 SID 범위");
        }

        return parent;
    }

    /// <summary>같은 세션 풀·TYPE·기록·finder·프로세스·난수에 배치 선택·스캔·전개·배치 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="strategy">같은 실제 전략 본체다. 생산 조회를 공유한다.</param>
    /// <param name="destroy">같은 실제 파괴 효과다.</param>
    /// <remarks>2026-12-10 1.963에서 R6-live2 배치 본체 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2985~2998행의 dropScan·dropTargets 제외 선택·스캔·배치 조립이다.
    /// 송신·로컬 배치는 각각 R11·R6에서 잇고, 가짜 부족은 후속 live 묶음에서 잇는다. 스캔 빈자리·후보 평가는 R6 후속에서 잇는다.</remarks>
    private void BuildAiDropsDevice(IReadOnlyList<OriginalTypeRecord> types, RawAiStrategySetup strategy, Action<int, uint> destroy)
    {
        if (_aiDrops is not null)
        {
            throw new InvalidOperationException("AI 배치 장치 중복 연결");
        }

        RawPlayerWorld player = _livePlayerWorld ?? throw new InvalidOperationException("AI 배치 화신 미연결");
        _ = player;
        SquidProcessHost processes = PlayerProcesses ?? throw new InvalidOperationException("AI 배치 프로세스 미연결");
        RawContainedCreate create = _fortContained ?? throw new InvalidOperationException("AI 배치 내용물 생성 미연결");
        ContainedFinderState finder = _aiFinderState ?? throw new InvalidOperationException("AI 배치 내용물 조회 미연결");
        byte[] spots = _terrainSpots ?? throw new InvalidOperationException("AI 배치 스캔 지형 spots 미연결");
        ushort[] surfaces = (_terrainHash ?? throw new InvalidOperationException("AI 배치 스캔 지형 해시 미연결")).BorrowEntries(0);
        IReadOnlyList<RiftTypeDefinition> definitions = _worldTypeDefinitions ?? throw new InvalidOperationException("AI 배치 에너지 자산 정의 미연결");
        if (_energySupply is null && (_surfaceStorage is null || !_surfaceStorage.UsesNativeTransmissionDevices()))
        {
            BuildEnergyDevices(types, AiTypeRequiredEnergy.BindAiTypeRequiredEnergy(types, definitions));
        }

        uint[] directional =
        [
            GameAux.ThunderCannonTypeBox.Value,
            GameAux.RainCannonTypeBox.Value,
            GameAux.WindArcherTypeBox.Value,
            GameAux.WindBlockerTypeBox.Value,
        ];
        var scan = new RawAiDropScan(AiBrainMemory, Pool, types, WorldFrames, spots, surfaces, Alliances, Game,
            new AiDropScanGlobals { BridgeType = () => BridgeState.BridgeType, Bounds = () => new AiBuildSearchBounds(10, 10, 246, 246) },
            new AiDropScanHooks
            {
                Free = (_, _, _) => throw new InvalidOperationException("AI 배치 스캔 빈자리 미연결(R6)"),
                Consider = (uint token, uint type, RawPathPoint point, int direction, ref RawPathPoint best, ref Sid target) => throw new InvalidOperationException("AI 배치 스캔 후보 평가 미연결(R6)"),
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("dropscan:" + line + ":" + text),
            });
        var selection = new RawAiDropSelection(AiBrainMemory, Pool, types, directional, Game, () => ProcessTime.Value,
            new AiDropSelectionHooks
            {
                Technology = owner => new Sid(unchecked((ushort)AiDropTechnologyParent(owner))),
                Count = parent => RawContainedFinder.CountContained(Pool, finder, parent.Value, 8, 0),
                Blocker = parent => AiContainedGenus.Find(Pool, finder, types, parent, 8, 0x400000u, 0),
                Nth = (parent, index) =>
                {
                    Sid found = AiContainedGenus.Find(Pool, finder, types, parent, 8, 0, index);
                    if (found.Value == 0)
                    {
                        return 0u;
                    }

                    ReadOnlySpan<byte> raw = Pool.Slot(found.Value);
                    return (uint)raw[18] | ((uint)raw[19] << 8);
                },
                MayPlace = query => MayPlaceMissionFortGameplay(query),
                Remove = (brain, index) => scan.Remove(brain, index),
                Log = (brain, action, type, direction) => _aiRuntimeLogs.Add(brain + ":dropselect:" + action + ":" + type + ":" + direction),
            });
        var deployment = new RawAiDeployment(AiBrainMemory, Pool, types, create,
            new AiDeploymentGlobals
            {
                Authority = () => Gameplay.Authority.Server,
                MoveLocalBuilder = value => _aiMoveLocalBuilder = value,
                Now = () => ProcessTime.Value,
            },
            new AiDeploymentHooks
            {
                Product = strategy.FindProduct,
                Technology = AiDropTechnologyParent,
                Destroy = destroy,
                ReserveRegular = () =>
                {
                    try
                    {
                        _aiDeploymentReserved = new RegularProcess(0, 0);
                        return true;
                    }
                    catch (OutOfMemoryException)
                    {
                        return false;
                    }
                },
                AddRegular = (parent, duration) =>
                {
                    RegularProcess reserved = _aiDeploymentReserved ?? throw new InvalidOperationException("AI 배치 실제 Regular 확보 누락");
                    _aiDeploymentReserved = null;
                    reserved.InitializeReserved(0u, duration);
                    RegularProcess attached = processes.AttachRegular(reserved, parent, false) ?? throw new InvalidOperationException("AI 배치 실제 Regular 부착 실패");
                    attached.ResetTask(0u, ProcessTime.Value);
                    GC.KeepAlive(reserved);
                },
                Request = _ => throw new InvalidOperationException("AI 배치 송신 미연결(R11)"),
                LocalPlace = _ => throw new InvalidOperationException("AI 배치 로컬 배치 미연결(R6)"),
                Demo = () => _aiDemo() != 0,
                Assertion = text => _aiRuntimeDiagnostics.Add("deployment:" + text),
            });
        _aiDropScan = scan;
        _aiDropSelection = selection;
        _aiDeployment = deployment;
        _aiDrops = new RawAiDropActions(AiBrainMemory, Pool, types, Game,
            new AiDropActionGlobals
            {
                Now = () => ProcessTime.Value,
                MapLimit = () => 256,
                Checking = new RawCheckingFlag(() => AiChecking.Read()),
            },
            new AiDropActionHooks
            {
                Product = (token, type) => new Sid(unchecked((ushort)strategy.FindProduct(token, type))),
                Select = token => selection.Select(token),
                Scan = (token, type, direction) => scan.Scan(token, type, direction),
                CanAfford = (token, type) => deployment.CanAfford(token, type),
                MayPlace = query => MayPlaceMissionFortGameplay(query),
                Deploy = (token, type, point, argument, direction) => deployment.Place(token, type, point.X, point.Y, argument, direction),
                Fake = _ => throw new InvalidOperationException("AI 배치 가짜 부족 미연결(R6)"),
                Seed = token => AiDrySpots.Seed(token, Game),
                Remove = (brain, index) => scan.Remove(brain, index),
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("drops:" + line + ":" + text),
                Log = (token, notice) => _aiRuntimeLogs.Add(token + ":drop:" + notice.Action + ":" + notice.Type + ":" + notice.X + "," + notice.Y),
                HasEnergy = (type, point, owner) => EnergySupply.Evaluate(point.X, point.Y, type, owner, out _) != 0,
            });
    }
}
