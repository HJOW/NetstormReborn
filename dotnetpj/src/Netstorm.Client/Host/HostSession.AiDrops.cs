using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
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


    /// <summary>같은 세션 배치 송신 서비스의 건설 요청 장치다. 바인딩 전에는 null이며 실제 건설 본체는 R6-G3에서 이었다.</summary>
    /// <remarks>2026-12-13 2.008에서 R6-live4c41 배치 송신 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2889행의 deployment request 조립이다.</remarks>
    private Action<ConstructionConfirmRequest>? _aiDeploySendRequest;

    /// <summary>같은 세션 배치 송신 서비스의 건설 요청기를 빌린다. 바인딩 이후에도 매번 현재 값을 읽는다.</summary>
    /// <param name="send">같은 건설 본체에 확인 요청을 보내는 실제 장치다.</param>
    /// <remarks>2026-12-13 2.008에서 R6-live4c41 배치 송신 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2889행의 deployment request 조립이다. 실제 건설 본체는 2026-12-13 R6-G3에서 이었다.</remarks>
    public void BindAiDeploySendRequest(Action<ConstructionConfirmRequest> send)
    {
        ArgumentNullException.ThrowIfNull(send);
        if (_aiDeploySendRequest is not null)
        {
            throw new InvalidOperationException("AI 배치 송신 요청 장치 중복 연결");
        }

        _aiDeploySendRequest = send;
    }

    /// <summary>같은 세션 배치 송신 서비스로 건설 요청을 송신한다. 바인딩 전에는 명시 오류다.</summary>
    /// <param name="request">보낼 건설 확인 요청이다.</param>
    /// <remarks>2026-12-13 2.008에서 R6-live4c41 배치 송신 결선용으로 추가했다. 근거: cpppj src/client/RawCampaignSession.cpp 2889행의 deployment request 조립이다. 배치 송신 갈고리와 검사가 같은 진입점을 공유하며 실제 건설 본체는 2026-12-13 R6-G3에서 이었다.</remarks>
    public void SendAiDeployRequest(ConstructionConfirmRequest request)
    {
        (_aiDeploySendRequest ?? throw new InvalidOperationException("AI 배치 송신 미연결(R11)"))(request);
    }

    /// <summary>같은 실제 TYPE 프레임과 함께 적재한 자산 정의 사본이다. 에너지 요구 문자열 결선에 쓴다.</summary>
    /// <remarks>2026-12-10 1.963에서 R6-live2 배치 본체 결선용으로 추가했다.
    /// 프레임과 같은 호출에서 같은 목록을 보관하므로 빌린 표의 재설치를 거부한 뒤에도 일치한다.</remarks>
    private IReadOnlyList<RiftTypeDefinition>? _worldTypeDefinitions;

    /// <summary>현재 owner 기술 부모를 같은 Player 기록에서 읽는다. 원문 범위 밖은 거부한다.</summary>
    /// <param name="owner">조회할 소유자 번호다.</param>
    /// <returns>현재 기술 부모 SID 값이다.</returns>
    /// <remarks>2026-12-10 1.963에서 R6-live2 배치 선택·전개 결선용으로 추가했다. R6-live3에서 다리 본체와 공유한다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2886·2923·2933행의 technology 조립이다.</remarks>
    private uint AiDropTechnologyParent(uint owner)
    {
        RawPlayerWorld player = _livePlayerWorld ?? throw new InvalidOperationException("AI 배치 현재 기술부모 화신 미연결");
        return SharedAiTechnologyParent(player, Pool, owner);
    }

    /// <summary>같은 세션 풀·TYPE·기록·finder·프로세스·난수에 배치 선택·스캔·전개·배치 본체를 연결한다.</summary>
    /// <param name="types">같은 실제 TYPE 표다. 지형 Pop 장치와 같은 인스턴스여야 한다.</param>
    /// <param name="strategy">같은 실제 전략 본체다. 생산 조회를 공유한다.</param>
    /// <param name="destroy">같은 실제 파괴 효과다.</param>
    /// <remarks>2026-12-10 1.963에서 R6-live2 배치 본체 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 2985~2998행의 dropScan·dropTargets 제외 선택·스캔·배치 조립이다.
    /// 송신은 2026-12-13 2.008에서 같은 세션 배치 송신 바인딩에 이었다. 로컬 배치는 같은 실제 커서 로컬 건설에 잇는다.
    /// 2026-12-10 1.967에서 R6-live4c 스캔 빈자리 결선으로 빈자리 검사를 실제 배치 탐색에 연결했다.
    /// 2026-12-10 1.968에서 R6-live4c2 스캔 후보 평가 결선으로 후보 승인을 실제 배치 평가에 연결했다.
    /// 2026-12-10 1.969에서 R6-live4c3 가짜 부족 결선으로 가짜 갱신을 실제 가짜 부족 본체에 연결했다.</remarks>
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
                Free = (type, x, y) => AiBuildSearch.FreeFootprint(type, x, y),
                Consider = (uint token, uint type, RawPathPoint point, int direction, ref RawPathPoint best, ref Sid target) => AiDropEvaluation.ConsiderStored(token, type, point, direction, ref best, ref target),
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("dropscan:" + line + ":" + text),
            });
        var selection = new RawAiDropSelection(AiBrainMemory, Pool, types, directional, Game, () => ProcessTime.Value,
            new AiDropSelectionHooks
            {
                Technology = owner => new Sid(unchecked((ushort)AiDropTechnologyParent(owner))),
                Count = parent => RawContainedFinder.CountContained(Pool, finder, parent.Value, 8, 0),
                // 블로커 생산 조각의 genus는 0x4000000이다. 0x400000(다이스)으로 잘못 옮겨져 블로커 우선 선택이 늘 비던 것을 2026-12-24에 고쳤다.
                // 근거: cpppj RawCampaignSession.cpp의 selection.blocker = FindContainedGenus(…, 8, 0x4000000, 0)과 원문 004acb80 호출이다.
                Blocker = parent => AiContainedGenus.Find(Pool, finder, types, parent, 8, 0x4000000u, 0),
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
                // 20차: 개선 전략의 반복 배치 거부다. 기존 전략 AI는 항상 허용이다. (2026-12-24 CP-AI20)
                AllowRepeat = (token, target) => AiImproved.AllowRepeat(token, target),
                Log = (brain, action, type, direction) => _aiRuntimeLogs.Add(brain + ":dropselect:" + action + ":" + type + ":" + direction),
            });
        var deployment = new RawAiDeployment(AiBrainMemory, Pool, types, create,
            new AiDeploymentGlobals
            {
                Authority = () => Gameplay.Authority.Server,
                // 건설 통지는 Client owner의 값을 읽는다. 세션 필드에만 써서 로컬 AI의 건설 운반이 생기지 않던 것을 2026-12-19 2.308에서 고쳤다.
                // 근거: cpppj RawCampaignSession.cpp의 constructionState.notice.moveLocalBuilder를 배치 본체가 직접 쓴다.
                MoveLocalBuilder = value => { if (_worldConstructionFailureOwner is { } constructionOwner) constructionOwner.MoveLocalBuilder = value; },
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
                Request = request => SendAiDeployRequest(request),
                LocalPlace = request => PlaceCursorLocal(request),
                Demo = () => _aiDemo() != 0,
                CanSpend = AiCanSpend, // 배치 직전 지갑을 다시 확인한다(2.450). 데모도 예외가 아니다(2.474, cpppj 1577).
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
                // 원문 004108f0처럼 배치 뒤 다음 생각 기한과 로컬 배치 소리까지 처리한다. 배치만 하면 AI가 쉬지 않고 다음 건설·생산으로 넘어간다.
                // 2026-12-25 2.469에서 배치 본체 직접 호출을 고쳤다. 근거: cpppj RawCampaignSession.cpp 3107행의 drops.deploy.
                Deploy = (token, type, point, argument, direction) => AiCollectors.DeployWithNotice(token, type, point.X, point.Y, argument, direction),
                Fake = token => AiFakeDrySpots.Extend(token),
                Seed = token => AiDrySpots.Seed(token, Game),
                Remove = (brain, index) => scan.Remove(brain, index),
                Assertion = (text, line) => _aiRuntimeDiagnostics.Add("drops:" + line + ":" + text),
                Log = (token, notice) => _aiRuntimeLogs.Add(token + ":drop:" + notice.Action + ":" + notice.Type + ":" + notice.X + "," + notice.Y),
                HasEnergy = (type, point, owner) => EnergySupply.Evaluate(point.X, point.Y, type, owner, out _) != 0,
            });
    }
}
