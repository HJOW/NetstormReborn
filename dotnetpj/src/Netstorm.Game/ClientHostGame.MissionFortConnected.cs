// 미션 Fort 로그인 상태 13의 제품 UI·서버 장치를 같은 Game에 연결한다.
using Netstorm.Client.Host;

// 미션 Fort 로그인 상태 13의 제품 UI·서버 결선이다. 2026-12-08 1.949에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 Fort 로그인 상태 13(Connected)의 제품 UI 3종·서버 1종을 같은 Game·세션 장치로 채운다.</summary>
/// <remarks>2026-12-08 1.949에서 R6 SL-9 (d) 상태 13 제품 결선용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 173~180행의 <c>StateHooks</c>다.
/// 세션 묶음(<c>HostSession.BuildMissionFortConnectedHooks</c>)은 세션 실제 4종을 들고 오며,
/// 이 채움은 그 묶음의 진행창 해제·UI 모드·Fort 갱신 3종을 제품 장치로 바꾼다.
/// 1.950에서 서버 연결 1종을 같은 세션 수송으로 채운다.
/// Commander·미설치 Fort 읽기·미션 갱신·타이머·입력은 다음 묶음(R6 후속·R11)에서 잇는다.
/// 사용법: 상태 13 실행 전에 같은 묶음에 한 번 채우고, 나머지 갈래는 호출자가 대여한다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>같은 상태 13 묶음의 진행창·UI 모드·Fort 갱신을 제품 장치로 채운다.</summary>
    /// <param name="hooks">세션 실제 묶음이다. 3종을 제품 장치로 바꾸고 나머지는 그대로 둔다.</param>
    /// <remarks>2026-12-08 1.949에서 추가했다.
    /// 진행창 해제는 선택 로딩 UI의 실제 닫기, UI 모드는 실제 HUD 모드 라우팅,
    /// Fort 갱신은 실제 창 제목 갱신이며 모두 일반 전투 로그인 묶음과 같은 장치다.</remarks>
    public void FillNativeMissionFortConnectedUiHooks(HostSessionMissionFortConnectedHooks hooks)
    {
        // 묶음 없이 제품 UI 결선을 진행하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        hooks.CloseProgress = CloseNativeMissionLoading;
        hooks.UiMode = ApplyNativeHudMode;
        hooks.RefreshFort = RefreshNativeWindowTitle;
    }

    /// <summary>같은 상태 13 묶음의 서버 연결을 같은 세션 수송으로 채운다.</summary>
    /// <param name="session">수송을 대여한 실제 미션 세션이다.</param>
    /// <param name="hooks">세션 실제 묶음이다. 서버 연결만 제품 장치로 바꾸고 나머지는 그대로 둔다.</param>
    /// <remarks>2026-12-08 1.950에서 R6 SL-9 (d) 상태 13 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 165행의 <c>serverConnection</c>과
    /// 일반 전투의 <c>ClientHostGame.BattleLoginClient.cs</c> 79행 묶음이다.
    /// 같은 Registry 정리의 9번 송수신기를 읽으며, 수송 미대여 세션에서는 호출 때 수송 경계로 거부한다.</remarks>
    public void FillNativeMissionFortConnectedServerHooks(HostSession session, HostSessionMissionFortConnectedHooks hooks)
    {
        // 세션·묶음 없이 제품 서버 결선을 진행하지 않는다
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(hooks);
        hooks.ServerConnection = () => session.CampaignTransport.Registry.Cleanup().Transceivers[9];
    }
}
