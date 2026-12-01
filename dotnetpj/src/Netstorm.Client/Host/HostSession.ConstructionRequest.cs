using Netstorm.Core.Original;

// 건설 요청의 실제 배치·밀어내기·확정과 실패 정리를 같은 Session에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Client 지형과 건설 owner를 빌리는 서버 요청이다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 전체 요청의 현재 본체다.</summary>
    private RawConstructionRequest? _worldConstructionRequest;
    /// <summary>현재 장기 역할을 읽는 요청 상태다.</summary>
    private ConstructionRequestState? _worldConstructionRequestState;
    /// <summary>준비한 실제 요청 본체다.</summary>
    public RawConstructionRequest WorldConstructionRequest { get { RequireConstructionRequestWorld(); return _worldConstructionRequest!; } }
    /// <summary>현재 전역을 빌리는 요청 상태다.</summary>
    public ConstructionRequestState WorldConstructionRequestState { get { RequireConstructionRequestWorld(); return _worldConstructionRequestState!; } }
    /// <summary>같은 Client 지형·Canon·확정과 현재 World 효과를 조립한다.</summary>
    public void BuildConstructionRequestWorldDevices(ClientConstructionGlobals owner)
    {
        ArgumentNullException.ThrowIfNull(owner); RequireConstructionConfirmWorld(); if (_worldConstructionRequest is not null) throw new InvalidOperationException("실제 건설 요청 중복 설치");
        if (!ReferenceEquals(owner, _worldConstructionConfirmOwner)) throw new ArgumentException("건설 요청의 같은 실제 Client owner 필요", nameof(owner));
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("건설 요청 실제 저장소 미연결"); var world = owner.FailureWorld();
        var state = new ConstructionRequestState
        {
            SharedEditor = () => { RequireConstructionRequestWorld(); return storage.OwnerMode.Fort; },
            SharedLocalPlayer = () => { RequireConstructionRequestWorld(); return MissionPlayer.BattleOwner; },
            SharedDisplaceGenus = GameAux.ConstructionDisplaceGenusBox, SharedIslandTypeRead = () => { RequireConstructionRequestWorld(); return BridgeState.IslandType; }, SharedNoIslandType = BridgeState.NoIslandTypeBox,
            PatternTypesRead = () => { RequireConstructionRequestWorld(); return owner.FailureWorld().PatternTypes; }, DecoderDiagnostics = world.Diagnostics,
        };
        var hooks = new ConstructionRequestHooks
        {
            MayPlace = query => { RequireConstructionRequestWorld(); return owner.MayPlace(query); },
            Displace = (x, y, type, player) => { RequireConstructionRequestWorld(); return DisplaceConstructionUnits(x, y, type, player); },
            Confirm = request => { RequireConstructionRequestWorld(); return ConfirmWorldConstruction(request); },
            Cancel = (x, y, flags, player) => { RequireConstructionRequestWorld(); DropDamageableIsland(x, y, flags, player); },
        };
        var body = new RawConstructionRequest(Pool, storage.Hash, storage.Types, world.Frames, storage.Spots, state, hooks); _worldConstructionRequestState = state; _worldConstructionRequest = body;
    }
    /// <summary>현재 권한·배치·충돌·확정을 원문 순서로 실행한다.</summary>
    public bool RequestWorldConstruction(ConstructionConfirmRequest request) { RequireConstructionRequestWorld(); return _worldConstructionRequest!.Request(request); }
    /// <summary>준비 전과 Session 반납 뒤 요청 본체를 거부한다.</summary>
    private void RequireConstructionRequestWorld() { RequireConstructionConfirmWorld(); if (_worldConstructionRequest is null) throw new InvalidOperationException("실제 건설 요청 미설치"); }
    /// <summary>Host 자식 반납 뒤 해당 Session의 요청 참조만 해제한다.</summary>
    private void ReleaseConstructionRequestWorld() { _worldConstructionRequest = null; _worldConstructionRequestState = null; }
}
