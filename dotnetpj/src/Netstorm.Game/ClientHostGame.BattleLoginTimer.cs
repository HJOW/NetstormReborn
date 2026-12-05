using Netstorm.Core.Original;

// 일반 로그인 타이머의 실제 진행 창/현재 serial과 같은 사용자 저장 부모를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>CampaignClientServices.cpp의 진행·파일·일반 초기화/간헐천 효과이며 나머지 큰 효과는 상위 Game 조립에서 결합한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 값/시각/파일을 읽지 않고 선택된 같은 Game/Session의 UI·저장·진단 장치만 만든다.</summary>
    public MissionLoginTimerHooks CreateNativeGeneralBattleLoginTimerEffects(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        return new()
        {
            Progress = () => UpdateNativeGeneralBattleLoginProgress(session),
            CloseProgress = () => CloseNativeGeneralBattleLoginProgress(session),
            SaveReconnect = () => WriteNativeSavedState(session),
            InitializeGeneral = () => InitializeNativeGeneralBattleStart(session),
            CreateInitialGeysers = () => { RequireNativeGeneralBattleFortSession(session); session.GenerateWorldGeysers(); },
            Log = (_, text) => WriteNativeDiagnosticLog(29, text),
        };
    }
    /// <summary>추가 벽시각을 조회하지 않고 현재 Frame.wall/번역으로 서식화한 뒤 실제 반환 serial을 같은 전역에 쓴다.</summary>
    public void UpdateNativeGeneralBattleLoginProgress(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        string body = session.GeneralBattleLogin.Timer.ProgressText(_clientClock.Frame.Value.Wall, TranslateNativeChatText);
        _localState.LoginProgressSerial.Value = ShowNativeLoginWaiting(body);
    }
    /// <summary>현재 LoginProgressSerial의 창만 닫고 그 DWORD를0으로 만들며 다른 transient serial은 덮지 않는다.</summary>
    public void CloseNativeGeneralBattleLoginProgress(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        (_htmlMenus ?? throw new InvalidOperationException("일반 로그인 종료의 실제 HTML 메뉴 없음"))
            .CloseHtmlSerial(_localState.LoginProgressSerial, () => _menuDirty = true);
    }
}
