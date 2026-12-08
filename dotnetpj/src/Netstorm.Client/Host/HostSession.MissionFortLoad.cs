// 미션 Fort 로그인 뒤 게임 모듈 9단계의 호출자 공급 본체를 두는 모듈이다.

// 미션 Fort 로그인 뒤 게임 모듈 9단계의 호출자 공급 본체를 두는 네임스페이스다. 2026-12-08 1.923에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`가 실행하는 아홉 모듈의 실제 장치 묶음이다.</summary>
/// <remarks>2026-12-08 1.923에서 R6 SL-9 (d) `Load` 하위 본체용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 4352~4358행의 `RawCampaignSession::Load` 순서다.
/// 세션 빌드에서 끝난 런타임 조립과 1.932 배치 파이프라인·1.934 커서·1.935 건설·1.936 운동·1.937 기도·1.945 Devastation·1.946 생산·1.947 운반물 조립만 잇고, 게임·전송 장치가 필요한 나머지 본체는 호출자 공급으로 남긴다.
/// 본체가 붙으면 같은 이름의 명시 실패를 실제 연결로 바꾼다.</remarks>
public sealed partial class HostSession
{
    /// <summary>같은 세션의 런타임·배치·커서·건설·운동·기도·Devastation·생산·운반물 조립을 확인하고 나머지 본체는 명시 실패로 둔다.</summary>
    /// <returns>원문 순서의 아홉 모듈 훅이다.</returns>
    /// <remarks>2026-12-08 1.923에서 추가했다. 1.933에서 Placement 확인을, 1.934에서 Cursor 연결을, 1.935에서 Building 확인을, 1.936에서 Motion 확인을, 1.937에서 Prayer 확인을, 1.945에서 Devastation 확인을, 1.947에서 CarrierDrop 확인을 이었다. 일반 전투·Editor와 같은 호출자 공급 패턴이며,
    /// 미션 제품 흐름(ClientHostGame 미션 조립)이 나머지 본체를 공급하면 <c>Load</c>가 그대로 실행한다.
    /// 런타임 조립(지형 바인딩·요새 적재기)은 세션 빌드에서 끝나므로 여기서는 확인만 한다.
    /// 배치 파이프라인·커서·건설·운동·기도·Devastation·생산·운반물 장치는 각 조립 뒤에 잇는다.</remarks>
    public HostSessionLoadHooks BuildMissionFortLoadHooks()
    {
        return new HostSessionLoadHooks
        {
            Building = AssertMissionFortBuildingAssembled,
            Motion = AssertMissionFortMotionAssembled,
            RuntimeLoad = AssertMissionFortRuntimeAssembled,
            Devastation = AssertMissionFortDevastationAssembled,
            CarrierDrop = AssertMissionFortCarrierDropAssembled,
            PriestPrayer = AssertMissionFortPrayerAssembled,
            Builder = () => throw new InvalidOperationException("미션 적재 Builder 본체 미연결(R6)"),
            Placement = AssertMissionFortPlacementAssembled,
            Cursor = () => BuildMissionFortCursorDevices(),
        };
    }

    /// <summary>세션 빌드에서 끝난 런타임 조립(지형 바인딩·요새 적재기)을 확인한다.</summary>
    /// <remarks>2026-12-08 1.923에서 추가했다. 원문 runtime.Load의 BeginLoad·적재 깊이·그래프 재구성은 DN 세션 빌드가
    /// 장치 조립에서 수행하므로, 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortRuntimeAssembled()
    {
        // 지형 바인딩·요새 적재기가 없으면 런타임 미조립으로 거부한다
        if (TerrainBinding is null || _fortLoader is null)
        {
            throw new InvalidOperationException("미션 적재 런타임 미조립(R6)");
        }
    }

    /// <summary>같은 세션에서 조립한 게임 배치 파이프라인을 확인한다.</summary>
    /// <remarks>2026-12-08 1.933에서 추가했다. 파이프라인 본체는 <c>BuildMissionFortPlacementDevices</c>가 조립하므로,
    /// 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortPlacementAssembled()
    {
        // 게임 배치 파이프라인이 없으면 배치 미조립으로 거부한다
        _ = MissionFortPlacementPipeline;
    }

    /// <summary>같은 세션에서 조립한 건설 본체를 확인한다.</summary>
    /// <remarks>2026-12-08 1.935에서 추가했다. 건설 본체는 <c>BuildMissionFortBuildingDevices</c>가 조립하므로,
    /// 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortBuildingAssembled()
    {
        // 건설 진행·일반 피해·공통 명령이 없으면 건설 미조립으로 거부한다
        if (_constructionProgress is null || _worldGeneralDamage is null || _worldObjectCommand is null)
        {
            throw new InvalidOperationException("미션 적재 Building 미조립(R6)");
        }
    }
}
