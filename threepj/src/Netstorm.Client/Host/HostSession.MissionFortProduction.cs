using Netstorm.Core.Original;

// 미션 Fort 로그인 뒤 게임 모듈 적재의 생산 본체를 두는 네임스페이스다. 2026-12-08 1.946에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 로그인 체인 뒤 `Load`의 생산 본체를 잇는 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 세션에 원문 순서로 내용물·Deck·연구 본체를 연결한다.</summary>
    /// <param name="hooks">같은 실제 설정·UI·입력·로그·송신 장치다. 호출자가 실제 Game 장치를 공급한다.</param>
    /// <remarks>2026-12-08 1.946에서 추가했다. 근거: cpppj `src/client/RawCampaignSession.cpp`의 생산 조립과
    /// `HostSoundStateLiveTests`의 Native 장면 결선이다. Devastation(1.945) 뒤에 잇고, 운반물 집기·입력의 내용물 부모로 쓴다.</remarks>
    public void BuildMissionFortProductionDevices(MissionFortProductionHooks hooks)
    {
        // 묶음 인자가 없으면 생산 본체를 연결하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        MissionFortProductionHooks actual = hooks;
        Func<string, int> config = actual.ConfigInt ?? throw new InvalidOperationException("미션 생산 실제 설정 조회 미연결(R6)");
        Func<uint, uint> gump = actual.Gump ?? throw new InvalidOperationException("미션 생산 실제 Gump 조회 미연결(R6)");
        Action<uint, uint, uint, uint> handle = actual.Handle ?? throw new InvalidOperationException("미션 생산 실제 Gump 호출 미연결(R6)");
        Action<uint, uint, uint> command = actual.Command ?? throw new InvalidOperationException("미션 생산 실제 입력 명령 미연결(R6)");
        Action<uint, string> log = actual.Log ?? throw new InvalidOperationException("미션 생산 실제 로그 미연결(R6)");
        // Devastation 사슬 뒤에만 생산을 잇는다
        AssertMissionFortDevastationAssembled();

        // 내용물·Deck·연구 순서대로 연결한다
        BuildProductionWorldDevices(new CampaignProductionDevices
        {
            ConfigInt = config,
            Gump = gump,
            Handle = handle,
            Command = command,
            Log = log,
            Send = actual.Send,
            ResearchHelp = actual.ResearchHelp,
            CarrierContent = actual.CarrierContent,
            PriestTaken = actual.PriestTaken,
            CancelCursor = actual.CancelCursor,
        });
    }
}

/// <summary>미션 로그인 체인 뒤 `Load`의 생산 본체를 잇는 호출자 묶음이다.</summary>
/// <remarks>2026-12-08 1.946에서 R6 SL-9 (d) 적재 생산 본체용으로 추가했다.
/// 근거: cpppj `src/client/RawCampaignSession.cpp`의 생산 조립이다.
/// 호출자가 실제 설정·UI·입력·로그·송신 장치를 공급하며, 세션은 원문 순서로 실제 본체를 연결한다.</remarks>
public sealed class MissionFortProductionHooks
{
    /// <summary>실제 설정 조회다. 텔레포트 무료 기술 값을 같은 키로 읽는다.</summary>
    public Func<string, int>? ConfigInt { get; set; }
    /// <summary>실제 Gump 조회다. 등록 ID의 Gump를 같은 표에서 찾는다.</summary>
    public Func<uint, uint>? Gump { get; set; }
    /// <summary>실제 Gump 호출이다. 선택된 가상+28을 같은 장치로 부른다.</summary>
    public Action<uint, uint, uint, uint>? Handle { get; set; }
    /// <summary>실제 입력 명령이다. 종속 해제를 원문 입력 큐에 넣는다.</summary>
    public Action<uint, uint, uint>? Command { get; set; }
    /// <summary>실제 로그다. 종류·문장을 보존한다.</summary>
    public Action<uint, string>? Log { get; set; }
    /// <summary>실제 채널 운반이다. 연구 요청을 같은 채널로 보낸다. 미설치면 입력 위치에서 거부한다.</summary>
    public Action<uint, ReadOnlyMemory<byte>>? Send { get; set; }
    /// <summary>실제 도움말 UI다. 연구 절의 모드별 도움말을 잇는다.</summary>
    public Action<string, uint>? ResearchHelp { get; set; }
    /// <summary>실제 Carrier 내용물 장치다. 번개·음향·예약·공간을 같은 묶음으로 빌린다.</summary>
    public CarrierContentNoticeHooks? CarrierContent { get; set; }
    /// <summary>사제 포획 안내의 실제 시계·이름·음향·Tell 장치다.</summary>
    public PriestTakenNoticeHooks? PriestTaken { get; set; }
    /// <summary>실제 커서 취소다. 같은 Session 커서 부모의 Cancel을 빌린다.</summary>
    public Action? CancelCursor { get; set; }
}
