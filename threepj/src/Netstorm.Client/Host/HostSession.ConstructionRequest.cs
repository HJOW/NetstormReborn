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
    /// <summary>원문 PrepareConstruction의 요청 행을 현재 여덟 역할로 새로고침한다.</summary>
    /// <remarks>2026-12-13 R6-G3 배치 건설 본체용으로 추가했다.
    /// 근거: cpppj src/client/RawCampaignSession.cpp 2714~2726행의 PrepareConstruction과 2889행의 deployment request 조립이다.
    /// 원문은 배치 직전에 확정 패턴 4종을 현재 piece/다리/island/noIsland로 두고 clear·place·request에 복사한다.
    /// DN은 배치·확정·통지의 나머지 행을 실제 조회기(공유 상자·FailureWorld·장기 owner)로 살리므로 요청 상태의 정적 여덟 역할만 같은 현재 FailureWorld로 맞춘다.
    /// 커서 로컬 예측은 같은 복사를 호출 위치에서 수행한다(HostSession.Cursor.cs). 설치 전에는 요청 본체와 같은 명시 실패를 유지한다.</remarks>
    public void PrepareWorldConstructionRequest()
    {
        RequireConstructionRequestWorld();
        ConstructionFailureWorld world = _worldConstructionFailureOwner!.FailureWorld();
        world.PatternTypes.Span.CopyTo(_worldConstructionRequestState!.PatternTypes);
    }
    /// <summary>준비 전과 Session 반납 뒤 요청 본체를 거부한다.</summary>
    private void RequireConstructionRequestWorld() { RequireConstructionConfirmWorld(); if (_worldConstructionRequest is null) throw new InvalidOperationException("실제 건설 요청 미설치"); }
    /// <summary>Host 자식 반납 뒤 해당 Session의 요청 참조만 해제한다.</summary>
    private void ReleaseConstructionRequestWorld() { _worldConstructionRequest = null; _worldConstructionRequestState = null; }
}
