using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 파편 본체를 두는 네임스페이스다. 2026-12-08 1.938에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`의 Devastation 본체 가운데 표적 사슬을 잇는 세션 부분이다.</summary>
/// <remarks>2026-12-08 1.938에서 추가했다. 근거: cpppj `src/client/RawCampaignDevastation.inc`의 표적·자격 본체와
/// `HostDudeNoticeLiveTests`의 Native 표면 결선이다.</remarks>
public sealed partial class HostSession
{
    /// <summary>같은 세션에 원문 순서로 주변 반응·다리 사건·충돌·주문 표적 본체를 연결한다.</summary>
    /// <param name="definitions">같은 순서의 실제 자산 정의다. Dude 속도·주문 자격 표를 만든다.</param>
    /// <remarks>2026-12-08 1.938에서 추가했다. Native 전송을 쓰는 표면 저장소에서 동작하며,
    /// 정기·효과·소환·치유·타격·바람 주문과 Meltdown은 전송·음향 장치와 함께 다음 묶음에서 잇는다.
    /// 적재 `Load`의 Devastation 몸체는 전체 사슬 연결 뒤에 잇는다.</remarks>
    public void BuildMissionFortDevastationTargetingDevices(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        // 묶음 인자가 없으면 표적 사슬을 연결하지 않는다
        ArgumentNullException.ThrowIfNull(definitions);
        // Dais 정기·주변 반응·다리 사건·충돌 뒤 주문 표적·폭발을 순서대로 연결한다
        BuildDaisRegularDevices(FixedPacketNeed(_terrainPopTypes));
        BuildDudeNoticeWorldDevices(definitions);
        BuildBridgeEventWorldDevices();
        BuildGunImpactDevices();
        BuildBombTargetWorldDevices();
    }

    /// <summary>같은 세션에 원문 순서로 플레어·상태 주문·활성화 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 펜스 진단·플레어 위치 음향 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.939에서 추가했다. 근거: cpppj `src/client/RawCampaignDevastation.inc`의
    /// `ConnectDevastation` 가운데 상태·활성화 본체와 `HostBombStatusLiveTests`의 Native 장면 결선이다.
    /// 표적 사슬(1.938) 뒤에 잇고, 정기·효과·소환·치유·타격·바람 주문과 Meltdown은 전송·음향 장치와 함께 다음 묶음에서 잇는다.</remarks>
    public void BuildMissionFortDevastationStatusDevices(MissionFortDevastationStatusHooks hooks)
    {
        // 묶음 장치가 없으면 상태·활성화 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortDevastationStatusHooks actual = hooks;
        Action<string, string, uint> assertion = actual.FenceAssertion ?? throw new InvalidOperationException("미션 상태 주문 실제 펜스 진단 미연결(R6)");
        Action<float, float, string, uint> sound = actual.FlareSound ?? throw new InvalidOperationException("미션 플레어 실제 위치 음향 미연결(R6)");

        // 플레어·상태 주문·활성화 순서대로 연결한다
        BuildFlareWorldDevices(sound);
        BuildBombStatusWorldDevices(assertion);
        BuildBombActivationWorldDevices();
    }
}

/// <summary>미션 로그인 체인 뒤 `Load`의 Devastation 본체 가운데 상태·활성화를 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.939에서 R6 SL-9 (d) 적재 Devastation 상태 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignDevastation.inc` 59~60행의 상태 본체와 120~129행의 활성화 본체다.
/// 호출자가 실제 펜스 진단·플레어 위치 음향 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortDevastationStatusHooks
{
    /// <summary>실제 펜스 타입 진단이다. 상태 적용·만료가 원문 파일·행과 함께 부른다.</summary>
    public Action<string, string, uint>? FenceAssertion { get; set; }
    /// <summary>실제 플레어 위치 음향이다. 플레어 생성·상태 효과 통지가 같은 장치를 빌린다.</summary>
    public Action<float, float, string, uint>? FlareSound { get; set; }
}
