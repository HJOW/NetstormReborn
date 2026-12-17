using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 세션의 다이스·제단 최초 배치를 같은 월드 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>의식 생명주기가 실제 Player·프레임·공간·예약을 빌리는 세션 경계다.</summary>
public sealed partial class HostSession
{
    /// <summary>의식과 최초 배치가 공유하는 실제 다이스 상태다.</summary>
    private DaisRegularState? _daisState;
    /// <summary>세션의 같은 현재 가상 Count 분배다.</summary>
    private Func<int, uint>? _daisVirtualCount;
    /// <summary>제단 최초 예약과 후속 정기가 공유할 현재 저항 상태다.</summary>
    private AltarSacrificeState? _altarSacrificeState;
    /// <summary>두 후처리 분배기가 빌리는 같은 다이스·제단 본체다.</summary>
    private RawDaisPostPop? _daisPostPop;
    /// <summary>현재 내용물 가상 부모 분배기가 빌리는 다이스 포획 통지다.</summary>
    private RawDaisContentNotice? _worldDaisContent;

    /// <summary>의식 조립 뒤 실제 월드의 다이스·제단 후처리와 홈 섬 안내를 연결한다.</summary>
    /// <param name="virtualCount">같은 현재 Client의 가상 Count 분배다.</param>
    /// <param name="option">실제 설정의 경고 억제 조회다.</param>
    /// <param name="tell">실제 홈 섬 경고 표시다.</param>
    public void ConnectDaisPostPopWorld(Func<int, uint> virtualCount, Func<string, bool> option, Action<string> tell)
    {
        ArgumentNullException.ThrowIfNull(virtualCount); ArgumentNullException.ThrowIfNull(option); ArgumentNullException.ThrowIfNull(tell);
        if (_daisPostPop is not null) throw new InvalidOperationException("다이스 최초 후처리 중복 연결");
        RawPostPop terrain = _terrainPostPop ?? throw new InvalidOperationException("다이스 지형 후처리 미연결");
        RawPostPop live = _livePostPop ?? throw new InvalidOperationException("다이스 실제 월드 후처리 미연결");
        RawTempleRitual ritual = _templeRitual ?? throw new InvalidOperationException("다이스 의식 미연결");
        RawCarrierPostPop carrier = _vortexAssetCarrier ?? throw new InvalidOperationException("다이스 피해 후처리 미연결");
        DaisRegularState dais = _daisState ?? throw new InvalidOperationException("다이스 현재 상태 미연결");
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes ?? throw new InvalidOperationException("다이스 TYPE 미연결");
        SquidFrame frames = _terrainFrames ?? throw new InvalidOperationException("다이스 프레임 미연결");
        RawSquidHash hash = _terrainHash ?? throw new InvalidOperationException("다이스 지면 해시 미연결");
        RawUnpop unpop = _terrainUnpop ?? throw new InvalidOperationException("다이스 공간 해제 미연결");
        RawSquidFactory factory = _terrainFactory ?? throw new InvalidOperationException("다이스 실제 공장 미연결");
        SquidOwner owner = _islandOwner ?? throw new InvalidOperationException("다이스 실제 소유자 미연결");
        var loading = new CarrierPostPopState { SharedLoadingDepth = () => _worldLoadingDepth };
        var altar = new AltarSacrificeState();
        var state = new DaisPostPopState(loading) { SharedLoginEnd = () => LocalState.LoginEnd.Value, SharedAltar = altar };
        var hooks = new DaisPostPopHooks
        {
            Suppressed = () => WorldGlobals.MissionPost,
            Boss = () => Gameplay.Authority.Boss,
            Count = sid => virtualCount(sid),
            SetFrame = (sid, frame, flags) => frames.Set(sid, frame, flags),
            Unpop = (sid, flags) => unpop.Unpop(sid, types[Pool.Slot(sid)[10]], flags),
            Repop = (sid, flags) =>
            {
                ReadOnlySpan<byte> raw = Pool.Slot(sid);
                TerrainPopObject(sid, BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), flags);
            },
            Create = (type, flags) => factory.Create(type, (SidAllocation)flags),
            SetOwner = (sid, player) => owner.Set(sid, player),
            Pop = (sid, x, y, flags) => TerrainPopObject(sid, x, y, flags),
            ReserveRegular = ReserveRuneRegular,
            AddRegular = AddRuneRegular,
            Surface = (x, y) => RawPathSurface.SurfaceAt(hash, new RawPathPoint { X = x, Y = y }),
            HasIsland = sid => (types[Pool.Slot(sid)[10]].Flags2 & 0x1000002u) == 2u,
            IslandNumber = sid =>
            {
                ReadOnlySpan<byte> raw = Pool.Slot(sid); uint genus = types[raw[10]].Flags2;
                if ((genus & 0x1000006u) == 0) throw new InvalidOperationException("다이스 홈 섬의 현재 지면 분류 오류");
                return (genus & 4u) != 0 ? 127u : BinaryPrimitives.ReadUInt16LittleEndian(raw[8..]);
            },
            Option = option,
            Tell = tell,
        };
        var body = new RawDaisPostPop(Pool, ritual, carrier, dais, state, hooks);
        RawDaisRegular regular = _daisRegular ?? throw new InvalidOperationException("다이스 내용물 통지의 현재 다이스 미연결");
        var notice = new RawDaisContentNotice(Pool, WorldFrames, 0x020000d7, new()
        {
            PriestType = () => GameAux.PriestTypeBox.Value,
            LocalOwner = () => MissionPlayer.BattleOwner,
            BridgeType = () => BridgeState.BridgeType,
            FindAltar = regular.FindAltarAt,
            Unpop = UnpopWorldObject,
            Repop = RepopWorldObject,
            StopVoice = StopDaisVoice,
            NotifySurface = sid => (_fortBuilding ?? throw new InvalidOperationException("다이스 내용물 통지의 표면 미연결")).NotifySurface(sid),
        });
        _daisVirtualCount = virtualCount;
        _altarSacrificeState = altar;
        _daisPostPop = body;
        _worldDaisContent = notice;
        terrain.SetDaisPostPop(body);
        live.SetDaisPostPop(body);
        ConnectAltarRegularWorld(altar, virtualCount);
    }
}
