using Netstorm.Client;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 운반물 본체를 두는 네임스페이스다. 2026-12-08 1.947에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`의 CarrierDrop 본체를 잇는 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 세션에 원문 순서로 보상·취소·배치·집기·Drop 좌표·Drop 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 건설 owner·재정·입력 큐·Drop 표시 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.947에서 추가했다. 근거: cpppj `src/client/RawCampaignSession.cpp`의 Load CarrierDrop 갈래와
    /// `ClientHostGame.PrepareNativeCarrierDropWorld`의 세션 연결 순서다. 생산(1.946) 뒤에 잇는다.
    /// 마나·사정거리·동맹·확정·요청·간헐천 장치는 커서·동맹·건설·간헐천 본체에서 잇고 여기서는 두지 않는다.</remarks>
    public void BuildMissionFortCarrierDropDevices(MissionFortCarrierDropHooks hooks)
    {
        // 묶음 인자가 없으면 운반물 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortCarrierDropHooks actual = hooks;
        ClientConstructionGlobals owner = actual.Owner ?? throw new InvalidOperationException("미션 운반물 실제 건설 owner 미연결(R6)");
        ConstructionPlaceHooks financial = actual.Financial ?? throw new InvalidOperationException("미션 운반물 실제 재정 장치 미연결(R6)");
        InputQueue input = actual.PickupInput ?? throw new InvalidOperationException("미션 운반물 실제 입력 큐 미연결(R6)");
        CarrierDropPresentation presentation = actual.Presentation ?? throw new InvalidOperationException("미션 운반물 실제 표시 묶음 미연결(R6)");
        // 생산 본체 뒤에만 운반물을 잇는다
        _ = WorldProduction;

        // 보상·취소·배치·집기·Drop 좌표·Drop 순서대로 연결한다
        BuildGemRewardWorldDevices(owner);
        BuildConstructionFailureWorldDevices(owner);
        BuildConstructionPlaceWorldDevices(owner, financial);
        BuildCarrierPickupWorldDevices(owner, input);
        BuildCarrierDropPointWorldDevices(owner);
        BuildCarrierDropWorldDevices(presentation);
    }

    /// <summary>같은 세션에서 조립한 운반물 본체를 확인한다.</summary>
    /// <remarks>2026-12-08 1.947에서 추가했다. 보상·취소·배치·집기·Drop 좌표·Drop 본체는
    /// <c>BuildMissionFortCarrierDropDevices</c>가 조립하므로,
    /// 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortCarrierDropAssembled()
    {
        // 보상·취소·배치·집기·Drop 좌표·Drop 가운데 하나라도 없으면 운반물 미조립으로 거부한다
        try
        {
            _ = WorldGemReward;
            _ = WorldConstructionFailure;
            _ = WorldConstructionPlace;
            _ = WorldCarrierPickup;
            _ = WorldCarrierDropPoint;
            _ = WorldCarrierDrop;
        }
        catch (InvalidOperationException)
        {
            throw new InvalidOperationException("미션 적재 CarrierDrop 미조립(R6)");
        }
    }
}

/// <summary>미션 로그인 체인 뒤 `Load`의 CarrierDrop 본체를 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.947에서 R6 SL-9 (d) 적재 CarrierDrop 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignSession.cpp`의 Load CarrierDrop 갈래다.
/// 호출자가 실제 건설 owner·재정·입력 큐·Drop 표시 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortCarrierDropHooks
{
    /// <summary>실제 장기 건설 owner다. 보상·취소·배치·집기·Drop 좌표가 같은 owner를 빌린다.</summary>
    public ClientConstructionGlobals? Owner { get; set; }
    /// <summary>실제 재정 장치다. 배치 환불의 장부·통지를 같은 묶음으로 채운다.</summary>
    public ConstructionPlaceHooks? Financial { get; set; }
    /// <summary>실제 입력 큐다. 운반체 집기 요청을 같은 큐에 넣는다.</summary>
    public InputQueue? PickupInput { get; set; }
    /// <summary>실제 Drop 표시 묶음이다. 비용 창·입력 큐·선택·회피를 같은 묶음으로 채운다.</summary>
    public CarrierDropPresentation? Presentation { get; set; }
}
