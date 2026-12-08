using Netstorm.Client.Audio;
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
    /// 표적 사슬을 먼저 잇고 상태·활성화(1.939)·정기·효과·치유(1.940)·트리즌·Meltdown(1.941)·타격(1.942)·
    /// 비행 기반(1.943)·소환·바람(1.944) 주문을 순서대로 잇는다.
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
    /// 상태·활성화(1.939)·정기·효과·치유(1.940)·트리즌·Meltdown(1.941) 뒤에 잇고, 소환·바람 주문은 비행 후처리 사슬과 함께 다음 묶음에서 잇는다.</remarks>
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

    /// <summary>같은 세션에 원문 순서로 주문 정기·효과·치유 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 자산 정의·효과음 조회·효과음 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.940에서 추가했다. 근거: cpppj `src/client/RawCampaignDevastation.inc`의
    /// `ConnectDevastation` 가운데 정기 본체(130~144행)·효과 본체(145~160행)·치유 본체(93~100행)와
    /// `HostBombStatusLiveTests`·`HostBombStrikeLiveTests`의 Native 장면 결선이다.
    /// 상태·활성화(1.939) 뒤에 잇고, 트리즌·Meltdown(1.941)·소환·바람 주문은 비행 후처리 사슬과 함께 다음 묶음에서 잇는다.</remarks>
    public void BuildMissionFortDevastationEffectDevices(MissionFortDevastationEffectHooks hooks)
    {
        // 묶음 인자가 없으면 정기·효과·치유 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortDevastationEffectHooks actual = hooks;
        IReadOnlyList<RiftTypeDefinition> definitions = actual.Definitions ?? throw new InvalidOperationException("미션 주문 효과 실제 자산 정의 미연결(R6)");
        Func<string, uint> lookupSound = actual.LookupSound ?? throw new InvalidOperationException("미션 주문 효과 실제 효과음 조회 미연결(R6)");
        Action<uint, uint, uint, uint, uint, uint> sound = actual.EffectSound ?? throw new InvalidOperationException("미션 주문 효과 실제 효과음 미연결(R6)");

        // 주문 정기·효과·치유 순서대로 연결한다
        BuildBombRegularWorldDevices();
        BuildBombEffectWorldDevices(definitions, lookupSound, sound);
        BuildBombHealingWorldDevices();
    }

    /// <summary>같은 세션에 원문 순서로 트리즌·Meltdown 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 Meltdown 위치 음향 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.941에서 추가했다. 근거: cpppj `src/client/RawCampaignDevastation.inc`의
    /// `ConnectDevastation` 가운데 트리즌 본체(83~92행)와 `ConnectMeltdown`(162행)이다.
    /// 효과(1.940) 뒤에 잇고, 요청 송신은 실제 LAN 연결이 닿는 R11에서 잇는다.
    /// 타격(1.942)·비행 기반(1.943) 뒤에 잇고, 소환·바람 주문은 비행 후처리 사슬과 함께 다음 묶음에서 잇는다.</remarks>
    public void BuildMissionFortDevastationTailDevices(MissionFortDevastationTailHooks hooks)
    {
        // 묶음 인자가 없으면 트리즌·Meltdown 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortDevastationTailHooks actual = hooks;
        Action<string> sound = actual.MeltdownSound ?? throw new InvalidOperationException("미션 Meltdown 실제 위치 음향 미연결(R6)");
        // 효과 사슬 뒤에만 꼬리를 잇는다
        RequireBombEffectWorld();

        // 트리즌·Meltdown 순서대로 연결한다
        BuildBombTreasonWorldDevices();
        BuildMeltdownWorldDevices(sound);
    }

    /// <summary>같은 세션에 원문 순서로 번개 표시·직접 타격 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 번개 프레임·장치와 직접 타격 위치 음향이다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.942에서 추가했다. 근거: cpppj `src/client/RawCampaignDevastation.inc`의
    /// `ConnectDevastation` 가운데 타격 본체(101~112행)와 `HostBombStrikeLiveTests`의 Native 장면 결선이다.
    /// 꼬리(1.941) 뒤에 잇는다. 원문은 타격을 표적보다 먼저 두지만, DN은 장치 의존(공장·가상98 피해·번개 표시)으로 묶어
    /// 한 줄기 사슬로 잇는다. 비행 기반(1.943) 뒤에 잇고, 소환·바람 주문은 비행 후처리 사슬과 함께 다음 묶음에서 잇는다.</remarks>
    public void BuildMissionFortDevastationStrikeDevices(MissionFortDevastationStrikeHooks hooks)
    {
        // 묶음 인자가 없으면 번개·타격 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortDevastationStrikeHooks actual = hooks;
        LightningFrameState frame = actual.LightningFrame ?? throw new InvalidOperationException("미션 번개 실제 프레임 상태 미연결(R6)");
        LightningSystemHooks devices = actual.LightningDevices ?? throw new InvalidOperationException("미션 번개 실제 표시 장치 미연결(R6)");
        Action<float, float> sound = actual.StrikeSound ?? throw new InvalidOperationException("미션 직접 타격 실제 위치 음향 미연결(R6)");
        // 꼬리 사슬 뒤에만 타격을 잇는다
        RequireMeltdownWorld();

        // 번개 표시·직접 타격 순서대로 연결한다
        BuildLightningWorldDevices(frame, devices);
        BuildBombStrikeWorldDevices(sound);
    }

    /// <summary>같은 세션에 원문 순서로 총 표적·파편 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 자산 정의·파편 프레임·장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.943에서 추가했다. 근거: cpppj `src/client/RawCampaignSession.cpp`의 총 표적 결선과
    /// `RawCampaignParticles.cpp`의 파편 조립, `HostSoundStateLiveTests`의 Native 장면 결선이다.
    /// 타격(1.942)·비행 기반(1.943) 뒤에 잇고, 소환·바람 주문을 여기서 잇는다.</remarks>
    public void BuildMissionFortDevastationFlightDevices(MissionFortDevastationFlightHooks hooks)
    {
        // 묶음 인자가 없으면 총 표적·파편 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortDevastationFlightHooks actual = hooks;
        IReadOnlyList<RiftTypeDefinition> definitions = actual.Definitions ?? throw new InvalidOperationException("미션 총 표적 실제 자산 정의 미연결(R6)");
        FieryTailFrameState frame = actual.ShrapnelFrame ?? throw new InvalidOperationException("미션 파편 실제 프레임 상태 미연결(R6)");
        ShrapnelSystemHooks devices = actual.ShrapnelDevices ?? throw new InvalidOperationException("미션 파편 실제 표시 장치 미연결(R6)");
        // 꼬리 사슬 뒤에만 비행 기반을 잇는다
        RequireMeltdownWorld();

        // 총 표적·파편 순서대로 연결한다
        BuildGunTargetWorldDevices(definitions);
        BuildShrapnelWorldDevices(frame, devices);
    }

    /// <summary>같은 세션에 원문 순서로 비행·후처리·소환 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 이름표·위치음·정지·소리·벽시계 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.944에서 추가했다. 근거: cpppj `src/client/RawCampaignDevastation.inc`의
    /// `ConnectDevastation` 가운데 소환 본체(61~82행)와 `HostWindWorldLiveTests`·`HostSoundStateLiveTests`의 Native 장면 결선이다.
    /// 비행 기반(1.943) 뒤에 잇고, Devastation 사슬은 여기서 끝나 적재 `Load`의 Devastation 몸체를 1.945에서 뒤집는다.</remarks>
    public void BuildMissionFortDevastationSummonDevices(MissionFortDevastationSummonHooks hooks)
    {
        // 묶음 인자가 없으면 비행·후처리·소환 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortDevastationSummonHooks actual = hooks;
        IRawSurfaceAttackSoundNames names = actual.AttackNames ?? throw new InvalidOperationException("미션 소환 실제 이름표 미연결(R6)");
        Action<float, float, uint> attackSound = actual.AttackSound ?? throw new InvalidOperationException("미션 소환 실제 위치 음향 미연결(R6)");
        Func<bool> paused = actual.Paused ?? throw new InvalidOperationException("미션 소환 실제 정지 조회 미연결(R6)");
        SoundProcessHooks soundHooks = actual.SoundHooks ?? throw new InvalidOperationException("미션 소환 실제 소리 효과 미연결(R6)");
        Func<double> wallSeconds = actual.WallSeconds ?? throw new InvalidOperationException("미션 소환 실제 벽시계 미연결(R6)");
        // 비행 기반 뒤에만 소환을 잇는다
        RequireGunTargetWorld();

        // 비행·후처리·소환 순서대로 연결한다
        BuildFlyerWorldDevices(names, attackSound, paused);
        BuildFlyerPostPopWorldDevices(names, new SoundProcessSystem(PlayerProcesses, WorldSoundState, soundHooks));
        BuildBombSummonsWorldDevices(wallSeconds);
    }

    /// <summary>같은 세션에서 조립한 Devastation 본체 여덟 묶음을 확인한다.</summary>
    /// <remarks>2026-12-08 1.945에서 추가했다. 표적·상태·효과·꼬리·타격·비행·소환 본체는
    /// 각 <c>BuildMissionFortDevastation*Devices</c>가 조립하므로,
    /// 여기서는 조립 확인만 하고 본체 적재로 바꾸지 않는다.</remarks>
    private void AssertMissionFortDevastationAssembled()
    {
        // 여덟 묶음 가운데 하나라도 없으면 Devastation 미조립으로 거부한다
        try
        {
            _ = WorldDudeNotice;
            _ = WorldBridgeEvents;
            _ = WorldBombTargets;
            _ = WorldBombBlast;
            _ = WorldFlare;
            _ = WorldBombStatusState;
            _ = WorldBombActivation;
            _ = WorldBombRegularState;
            _ = WorldBombEffect;
            _ = WorldGunTargetState;
            _ = WorldBombTreason;
            _ = WorldMeltdown;
            _ = WorldLightning;
            _ = WorldBombStrike;
            _ = WorldGunTarget;
            _ = WorldShrapnel;
            _ = WorldFlyerFrame;
            _ = WorldFlyerPostPop;
            _ = WorldWindSpell;
            _ = WorldManoSpell;
        }
        catch (InvalidOperationException)
        {
            throw new InvalidOperationException("미션 적재 Devastation 미조립(R6)");
        }
    }
}

/// <summary>미션 로그인 체인 뒤 `Load`의 Devastation 본체 가운데 비행·소환을 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.944에서 R6 SL-9 (d) 적재 Devastation 소환 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignDevastation.inc`의 소환 본체다.
/// 호출자가 실제 이름표·위치음·정지·소리·벽시계 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortDevastationSummonHooks
{
    /// <summary>실제 공격 이름표다. 발화음·효과음을 토큰으로 바꾼다.</summary>
    public IRawSurfaceAttackSoundNames? AttackNames { get; set; }
    /// <summary>실제 공격 위치 음향이다. 비행 이름표 재결합에서 같은 장치를 빌린다.</summary>
    public Action<float, float, uint>? AttackSound { get; set; }
    /// <summary>실제 정지 조회다. 썬 훨리베이스 프레임을 같은 값으로 멈춘다.</summary>
    public Func<bool>? Paused { get; set; }
    /// <summary>실제 소리 효과다. 비행 후처리의 Sound47 예약을 같은 Host에 붙인다.</summary>
    public SoundProcessHooks? SoundHooks { get; set; }
    /// <summary>실제 벽시계다. 맨 오 워 주문 생성을 같은 시각에 둔다.</summary>
    public Func<double>? WallSeconds { get; set; }
}
/// <summary>미션 로그인 체인 뒤 `Load`의 Devastation 본체 가운데 총 표적·파편을 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.943에서 R6 SL-9 (d) 적재 Devastation 비행 기반용으로 추가했다.
/// 근거: cpppj의 총 표적·파편 본체다.
/// 호출자가 실제 자산 정의·파편 프레임·장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortDevastationFlightHooks
{
    /// <summary>실제 자산 정의 목록이다. 총 표적 보충표와 같은 순서의 정의를 빌린다.</summary>
    public IReadOnlyList<RiftTypeDefinition>? Definitions { get; set; }
    /// <summary>실제 파편 프레임 상태다. 표시는 세션 공통 배율로 맞춘다.</summary>
    public FieryTailFrameState? ShrapnelFrame { get; set; }
    /// <summary>실제 파편 표시 장치다. 수명·프레임·반납·쌍 삭제를 빌린다.</summary>
    public ShrapnelSystemHooks? ShrapnelDevices { get; set; }
}
/// <summary>미션 로그인 체인 뒤 `Load`의 Devastation 본체 가운데 번개·직접 타격을 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.942에서 R6 SL-9 (d) 적재 Devastation 타격 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignDevastation.inc`의 타격 본체다.
/// 호출자가 실제 번개 프레임·장치와 직접 타격 위치 음향 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortDevastationStrikeHooks
{
    /// <summary>실제 번개 프레임 상태다. 표시는 세션 공통 배율로 맞춘다.</summary>
    public LightningFrameState? LightningFrame { get; set; }
    /// <summary>실제 번개 표시 장치다. 수명·프레임·반납·중심 조회를 빌린다.</summary>
    public LightningSystemHooks? LightningDevices { get; set; }
    /// <summary>실제 직접 타격 위치 음향이다. 네 주문이 같은 위치에서 낸다.</summary>
    public Action<float, float>? StrikeSound { get; set; }
}
/// <summary>미션 로그인 체인 뒤 `Load`의 Devastation 본체 가운데 트리즌·Meltdown을 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.941에서 R6 SL-9 (d) 적재 Devastation 꼬리 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignDevastation.inc`의 트리즌·Meltdown 본체다.
/// 호출자가 실제 Meltdown 위치 음향 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.
/// 요청 송신은 실제 LAN 연결이 닿는 R11에서 잇는다.</remarks>
public sealed class MissionFortDevastationTailHooks
{
    /// <summary>실제 Meltdown 위치 음향이다. 효과 발화 위치에서 같은 장치를 빌린다.</summary>
    public Action<string>? MeltdownSound { get; set; }
}
/// <summary>미션 로그인 체인 뒤 `Load`의 Devastation 본체 가운데 주문 정기·효과·치유를 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.940에서 R6 SL-9 (d) 적재 Devastation 효과 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignDevastation.inc`의 효과·치유 본체다.
/// 호출자가 실제 자산 정의·효과음 조회·효과음 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortDevastationEffectHooks
{
    /// <summary>실제 자산 정의 목록이다. 효과음 이름과 같은 순서의 정의를 빌린다.</summary>
    public IReadOnlyList<RiftTypeDefinition>? Definitions { get; set; }
    /// <summary>실제 효과음 조회다. 자산의 발화음 이름을 소리 토큰으로 바꾼다.</summary>
    public Func<string, uint>? LookupSound { get; set; }
    /// <summary>실제 효과음이다. 여섯 값(토큰·반복·음량·균형·우선·제한)으로 효과를 낸다.</summary>
    public Action<uint, uint, uint, uint, uint, uint>? EffectSound { get; set; }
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
