using System.Buffers.Binary;
using Netstorm.Net;

// 일반 전투의 실제 State7 준비와 Source 게임 모듈 설치 범위를 소유한다.
namespace Netstorm.Client.Host;

/// <summary>캠페인 적재·Editor checkpoint와 구별되는 일반 전투의 무적재 게임 모듈 준비다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 준비 factory가 인계한 동일 State7 요청이며 이 객체를 미션 적재로 바꾸지 않는다.</summary>
    private ClientNativeBattleStartingRequest? _generalBattleRequest;
    /// <summary>게임 모듈의 한 번 진입 래치다. 중간 실패 뒤에도 앞선 생성 효과를 보존한다.</summary>
    private bool _generalBattleModulesStarted;
    /// <summary>현재 같은 모듈 준비 호출 스택 안에서만 Game의 공통 장치를 허용한다.</summary>
    private bool _generalBattleModulesPreparing;
    /// <summary>실제 일반 전투 준비의 동기 범위이며 Editor 완료/로그인 완료를 뜻하지 않는다.</summary>
    public bool GeneralBattleModulesPreparing => _generalBattleModulesPreparing;

    /// <summary>실제 factory의 정리된 State7 요청을 한 번 인계한다. Player/World/상태를 초기화하지 않는다.</summary>
    public void BindGeneralBattleEntry(ClientNativeBattleStartingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Starting is null || _generalBattleRequest is not null || _nativeLoaded || _editorUiEntryBound
            || _editorPrefixUiStarted || _editorCheckpointStarted || _editorUiStarted)
            throw new InvalidOperationException("일반 전투의 실제 준비 요청 한 번 인계 계약");
        RequireGeneralBattleWorld(); _generalBattleRequest = request;
    }

    /// <summary>같은 Native 물리·비미션 전투·현재7만 허용하며 현재 값을 합성하지 않는다.</summary>
    private void RequireGeneralBattleWorld()
    {
        if (PlayerRecordViewsReleased || _surfaceStorage is null || !_surfaceStorage.UsesNativeTransmissionDevices()
            || !OwnerMode.Battle || OwnerMode.Fort || OwnerMode.Challenge || !BridgeState.Battle || BridgeState.Mission
            || WorldGlobals.MissionPost || WorldGlobals.Editor != 0
            || BinaryPrimitives.ReadUInt32LittleEndian(LocalState.State.Current.Span) != 7)
            throw new InvalidOperationException("일반 전투 게임 모듈의 실제 Native State7/비미션 전투 필요");
    }

    /// <summary>같은 동기 State7 모듈 준비 중에만 공통 Game 장치를 호출할 수 있다.</summary>
    public void RequireGeneralBattleModuleScope()
    {
        RequireGeneralBattleWorld();
        if (!_generalBattleModulesPreparing || _generalBattleRequest is null || _nativeLoaded)
            throw new InvalidOperationException("일반 전투의 실제 게임 모듈 준비 범위 필요");
    }

    /// <summary>Building·Motion과 여섯 게임 장치를 원문 순서로 준비한다. 캠페인 RuntimeLoad·Zone·로그인은 실행하지 않는다.</summary>
    /// <param name="hooks">같은 실제 Game의 여덟 모듈이다. RuntimeLoad 필드는 이 분기에서 읽지 않는다.</param>
    public void PrepareGeneralBattleModules(HostSessionLoadHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks); RequireGeneralBattleWorld();
        if (_generalBattleRequest is null || _nativeLoaded || _generalBattleModulesStarted || _editorPrefixUiStarted || _editorCheckpointStarted
            || _campaignTransport is null || _campaignTransport.Transport.Role is not (CompositeTransportRole.LanHost or CompositeTransportRole.LanClient))
            throw new InvalidOperationException("일반 전투 게임 모듈의 준비 요청/실제 LAN 수송/한 번 설치 계약");
        _generalBattleModulesStarted = true; _generalBattleModulesPreparing = true;
        try
        {
            // 선택한 각 위치에서만 장치를 요구해 앞선 실제 생성·등록과 실패 접두를 보존한다.
            NeedLoadStep(hooks.Building)(); NeedLoadStep(hooks.Motion)(); NeedLoadStep(hooks.Devastation)();
            NeedLoadStep(hooks.CarrierDrop)(); NeedLoadStep(hooks.PriestPrayer)(); NeedLoadStep(hooks.Builder)();
            NeedLoadStep(hooks.Placement)(); NeedLoadStep(hooks.Cursor)();
            _nativeLoaded = true;
        }
        finally { _generalBattleModulesPreparing = false; }
    }
}
