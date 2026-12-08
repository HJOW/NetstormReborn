using Netstorm.Core.Display;
using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 건설 본체를 두는 네임스페이스다. 2026-12-08 1.935에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`의 Building 본체가 쓰는 실제 장치 묶음이다.</summary>
/// <remarks>2026-12-08 1.935에서 R6 SL-9 (d) 적재 Building 본체용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 3675~3776행의 <c>ConnectBuilding</c>이다.
/// 호출자가 실제 화면·음향 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.
/// 캡처 전용 색표·원격 전송·낙하 표시는 다음 묶음에서 잇는다.</remarks>
public sealed class MissionFortBuildingHooks
{
    /// <summary>실제 연소 프레임 상태다.</summary>
    public BurningFrameState? BurningFrame { get; set; }
    /// <summary>실제 연소 색 표다.</summary>
    public BurningDrawPalette? BurningPalette { get; set; }
    /// <summary>실제 연소 프레임 번호 조회다.</summary>
    public Func<uint>? BurningFrameNumber { get; set; }
    /// <summary>실제 연소 표시·프레임 장치다.</summary>
    public BurningSystemHooks? BurningHooks { get; set; }
    /// <summary>실제 피해 소유자 통지 기록이다.</summary>
    public Action<int, string>? DamageLog { get; set; }
    /// <summary>실제 벽시계 조회다.</summary>
    public Func<double>? WallSeconds { get; set; }
    /// <summary>실제 경고 제거다.</summary>
    public Action? RemoveWarning { get; set; }
    /// <summary>실제 경고음이다.</summary>
    public Action? WarningSound { get; set; }
    /// <summary>실제 경고문이다.</summary>
    public Action? WarningText { get; set; }
    /// <summary>실제 건설 표시 프레임 상태다.</summary>
    public ConstructionFrameState? ConstructionFrame { get; set; }
    /// <summary>실제 건설 표시 팔레트다.</summary>
    public ConstructionFramePalette? ConstructionPalette { get; set; }
    /// <summary>실제 건설 표시 시각 장치다.</summary>
    public ConstructionVisualHooks? ConstructionVisual { get; set; }
    /// <summary>실제 건설 표시 프레임 장치다.</summary>
    public ConstructionFrameHooks? ConstructionHooks { get; set; }
    /// <summary>실제 건설 진행 장치다. 위치 음향 갈고리는 호출자가 공급한다.</summary>
    public ConstructionProcessHooks? ProgressDevices { get; set; }
}

/// <summary>미션 로그인 체인 뒤 게임 모듈 적재의 건설 본체를 잇는 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 세션에 원문 순서로 건설 진행·피해·표시 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 화면·음향 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.935에서 추가했다. 사제 월드→연소→피해 소유자→감시→사제 피해→건설 표시→건설 진행→일반 피해→공통 명령 순서는
    /// DN 장치 사이의 실제 의존 순서이며, 원문 `ConnectBuilding`의 캡처·효과·프로세스·자료 순서와 같다.
    /// 적재 `Load`의 Building 몸체는 이 연결 뒤에 잇는다.</remarks>
    public void BuildMissionFortBuildingDevices(MissionFortBuildingHooks hooks)
    {
        // 묶음 장치가 없으면 건설 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortBuildingHooks actual = hooks;
        BurningFrameState frame = actual.BurningFrame ?? throw new InvalidOperationException("미션 건설 연소 실제 장치 미연결(R6)");
        BurningDrawPalette palette = actual.BurningPalette ?? throw new InvalidOperationException("미션 건설 연소 실제 장치 미연결(R6)");
        Func<uint> frameNumber = actual.BurningFrameNumber ?? throw new InvalidOperationException("미션 건설 연소 실제 장치 미연결(R6)");
        BurningSystemHooks burning = actual.BurningHooks ?? throw new InvalidOperationException("미션 건설 연소 실제 장치 미연결(R6)");
        Action<int, string> log = actual.DamageLog ?? throw new InvalidOperationException("미션 건설 피해 실제 장치 미연결(R6)");
        Func<double> wallSeconds = actual.WallSeconds ?? throw new InvalidOperationException("미션 건설 피해 실제 장치 미연결(R6)");
        Action removeWarning = actual.RemoveWarning ?? throw new InvalidOperationException("미션 건설 피해 실제 장치 미연결(R6)");
        Action warningSound = actual.WarningSound ?? throw new InvalidOperationException("미션 건설 피해 실제 장치 미연결(R6)");
        Action warningText = actual.WarningText ?? throw new InvalidOperationException("미션 건설 피해 실제 장치 미연결(R6)");
        ConstructionFrameState constructionFrame = actual.ConstructionFrame ?? throw new InvalidOperationException("미션 건설 표시 실제 장치 미연결(R6)");
        ConstructionFramePalette constructionPalette = actual.ConstructionPalette ?? throw new InvalidOperationException("미션 건설 표시 실제 장치 미연결(R6)");
        ConstructionVisualHooks constructionVisual = actual.ConstructionVisual ?? throw new InvalidOperationException("미션 건설 표시 실제 장치 미연결(R6)");
        ConstructionFrameHooks constructionHooks = actual.ConstructionHooks ?? throw new InvalidOperationException("미션 건설 표시 실제 장치 미연결(R6)");
        ConstructionProcessHooks progress = actual.ProgressDevices ?? throw new InvalidOperationException("미션 건설 진행 실제 장치 미연결(R6)");

        // 사제 월드·연소·피해 소유자·감시·사제 피해를 순서대로 연결한다
        BuildPriestWorldDevices();
        BuildBurningWorldDevices(frame, palette, frameNumber, burning);
        BuildDamageOwnerWorldDevices(log);
        BuildDependencyWorldDevices();
        BuildPriestDamageWorldDevices();
        // 건설 표시·진행 뒤 일반 피해·공통 명령을 같은 본체에 합성한다
        BuildConstructionWorldDevices(constructionFrame, constructionPalette, constructionVisual, constructionHooks);
        BuildConstructionProgressWorldDevices(progress);
        BuildGeneralDamageWorldDevices(wallSeconds, removeWarning, warningSound, warningText);
        BuildObjectCommandWorldDevices();
    }
}
