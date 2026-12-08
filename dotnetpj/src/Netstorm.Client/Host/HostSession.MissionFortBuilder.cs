using Netstorm.Client;
using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 건설 운반 본체를 두는 네임스페이스다. 2026-12-08 1.948에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`의 Builder 본체를 잇는 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 세션에 원문 순서로 보상·에너지·취소·배치·건설 운반 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 건설 owner·재정·자산 정의 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.948에서 추가했다. 근거: cpppj `src/client/RawCampaignSession.cpp`의 Load Builder 갈래와
    /// `ClientHostGame.PrepareNativeBuilderWorld`의 세션 연결 순서다. 운반물(1.947) 뒤에 잇는다.
    /// 취소·배치는 운반물과 같은 owner를 확인하며, 에너지·기준점·경로는 실제 장치를 쓴다.</remarks>
    public void BuildMissionFortBuilderDevices(MissionFortBuilderHooks hooks)
    {
        // 묶음 인자가 없으면 건설 운반 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortBuilderHooks actual = hooks;
        ClientConstructionGlobals owner = actual.Owner ?? throw new InvalidOperationException("미션 건설 실제 건설 owner 미연결(R6)");
        ConstructionPlaceHooks financial = actual.Financial ?? throw new InvalidOperationException("미션 건설 실제 재정 장치 미연결(R6)");
        IReadOnlyList<RiftTypeDefinition> definitions = actual.Definitions ?? throw new InvalidOperationException("미션 건설 실제 자산 정의 미연결(R6)");
        // 운동 사슬 뒤에만 건설 운반을 잇는다
        AssertMissionFortMotionAssembled();

        // 보상·에너지·취소·배치·건설 운반 순서대로 연결한다
        BuildGemRewardWorldDevices(owner);
        BuildNativeEnergyWorldDevices(definitions);
        BuildConstructionFailureWorldDevices(owner);
        BuildConstructionPlaceWorldDevices(owner, financial);
        BuildConstructionBuilderWorldDevices(owner, definitions);
    }

    /// <summary>같은 세션에서 조립한 건설 운반 본체를 확인한다.</summary>
    /// <remarks>2026-12-08 1.948에서 추가했다. 에너지·취소·배치·건설 운반 본체는
    /// <c>BuildMissionFortBuilderDevices</c>가 조립하므로,
    /// 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortBuilderAssembled()
    {
        // 보상·에너지·취소·배치·건설 운반 가운데 하나라도 없으면 건설 미조립으로 거부한다
        try
        {
            _ = WorldGemReward;
            _ = EnergySupply;
            _ = WorldConstructionFailure;
            _ = WorldConstructionPlace;
            _ = WorldConstructionBuilder;
        }
        catch (InvalidOperationException)
        {
            throw new InvalidOperationException("미션 적재 Builder 미조립(R6)");
        }
    }
}

/// <summary>미션 로그인 체인 뒤 `Load`의 Builder 본체를 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.948에서 R6 SL-9 (d) 적재 Builder 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignSession.cpp`의 Load Builder 갈래다.
/// 호출자가 실제 건설 owner·재정·자산 정의 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortBuilderHooks
{
    /// <summary>실제 장기 건설 owner다. 취소·배치·건설 운반이 같은 owner를 빌린다.</summary>
    public ClientConstructionGlobals? Owner { get; set; }
    /// <summary>실제 재정 장치다. 배치 환불의 장부·통지를 같은 묶음으로 채운다.</summary>
    public ConstructionPlaceHooks? Financial { get; set; }
    /// <summary>실제 자산 정의 목록이다. 에너지·건설 운반과 같은 순서의 정의를 빌린다.</summary>
    public IReadOnlyList<RiftTypeDefinition>? Definitions { get; set; }
}
