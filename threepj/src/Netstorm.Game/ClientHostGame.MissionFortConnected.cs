// 미션 Fort 로그인 상태 13의 제품 UI·서버·Commander·Fort 읽기·갱신·입력·타이머 장치를 같은 Game에 연결한다.
using System.Runtime.InteropServices;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 미션 Fort 로그인 상태 13의 제품 UI·서버·Commander·Fort 읽기·갱신·입력·타이머 결선이다. 2026-12-08 1.949에서 R6 SL-9 (d)용으로 추가했다.
namespace Netstorm.Client.Host;

/// <summary>미션 Fort 로그인 상태 13(Connected)의 제품 UI 3종·서버 1종·Commander 1종·Fort 읽기 1종·갱신 1종·입력 1종·타이머 1종을 같은 Game·세션 장치로 채운다.</summary>
/// <remarks>2026-12-08 1.949에서 R6 SL-9 (d) 상태 13 제품 결선용으로 추가했다.
/// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 173~180행의 <c>StateHooks</c>다.
/// 세션 묶음(<c>HostSession.BuildMissionFortConnectedHooks</c>)은 세션 실제 4종을 들고 오며,
/// 이 채움은 그 묶음의 진행창 해제·UI 모드·Fort 갱신 3종을 제품 장치로 바꾼다.
/// 1.950에서 서버 연결 1종을 같은 세션 수송으로 채운다.
/// 1.951에서 Commander 1종을 같은 Zone 꼬리 시계 보정으로 채운다.
/// 1.952에서 미설치 Fort 읽기 1종을 같은 선택기 다시 선택과 실제 파일 장치로 채운다.
/// 1.953에서 미션 갱신·입력 2종을 같은 세션 Notify·실제 HUD 갱신으로 채운다.
/// 1.954에서 로그인 타이머 1종을 같은 세션 타이머 시작으로 채운다.
/// 사용법: 세션 Zone 설치 뒤 Zone 꼬리 시계 보정을 설치하고 상태 13 실행 전에 같은 묶음에 한 번씩 채우며,
/// 나머지 갈래는 호출자가 대여한다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>미션 Fort 로그인 Zone 꼬리가 설치한 서버 시간 보정이다. 상태 13 Commander 연결과 같은 owner를 쓴다.</summary>
    private RawClockSynchronization? _nativeMissionFortClockSynchronization;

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

    /// <summary>같은 미션 세션 수송에 서버 시간 응답기를 등록하고 상태 13 Commander 연결과 같은 시계 보정을 보관한다.</summary>
    /// <param name="session">수송을 대여한 실제 미션 세션이다.</param>
    /// <remarks>2026-12-08 1.951에서 R6 SL-9 (d) 상태 13 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 166행의 <c>installMapHandlers</c>와 311·343행의 Zone 꼬리다.
    /// 원문은 Zone 설치/해제 때만 서버 시간 응답기를 등록하므로 세션 Zone 설치 뒤에 한 번 부른다.
    /// 같은 Game owner를 재사용하며 수송 미대여 세션에서는 호출 때 수송 경계로 거부한다.</remarks>
    public void InstallNativeMissionFortLoginClockSync(HostSession session)
    {
        // 세션 없이 Zone 꼬리 시계 보정을 설치하지 않는다
        ArgumentNullException.ThrowIfNull(session);
        // 수송 미대여 세션에는 Zone 꼬리 시계 보정을 설치하지 않는다
        var transport = session.CampaignTransport;
        var synchronization = _nativeMissionFortClockSynchronization ??= CreateNativeClockSynchronization();
        synchronization.InitializeServer(transport.Dispatch);
        // 상태 13의 실제 Commander 연결과 같은 시계 보정 owner를 보관한다
        _nativeMissionFortClockSynchronization = synchronization;
    }

    /// <summary>같은 상태 13 묶음의 Commander 연결을 같은 Zone 꼬리 시계 보정으로 채운다.</summary>
    /// <param name="session">수송을 대여한 실제 미션 세션이다.</param>
    /// <param name="hooks">세션 실제 묶음이다. Commander만 제품 장치로 바꾸고 나머지는 그대로 둔다.</param>
    /// <remarks>2026-12-08 1.951에서 R6 SL-9 (d) 상태 13 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 165행의 <c>attachCommander</c>와
    /// 일반 전투의 <c>ClientHostGame.BattleLoginClient.cs</c> 80행 묶음이다.
    /// Zone 꼬리 설치 없이 채운 묶음의 Commander 호출은 시계 보정 경계로 거부한다.</remarks>
    public void FillNativeMissionFortConnectedCommanderHooks(HostSession session, HostSessionMissionFortConnectedHooks hooks)
    {
        // 세션·묶음 없이 제품 Commander 결선을 진행하지 않는다
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(hooks);
        hooks.AttachCommander = token => (_nativeMissionFortClockSynchronization
            ?? throw new InvalidOperationException("미션 상태 13의 실제 Commander 시계 보정 미설치")).Attach(session.CampaignTransport.Dispatch, token);
    }

    /// <summary>같은 미션 세션의 현재 Template owner Fort를 실제 파일 장치로 다시 읽는다.</summary>
    /// <param name="session">다시 선택·읽기할 실제 미션 세션이다.</param>
    /// <remarks>2026-12-08 1.952에서 R6 SL-9d1 미설치 Fort 읽기 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 85~96행의 <c>FileHooks</c>·<c>Reload</c>다.
    /// 첫 읽기와 같은 선택자로 다시 고른 뒤 같은 <c>Templates.LoadFile</c>에 실제 파일·이름·타입·제목 장치를 공급한다.
    /// 기존 같은 파일은 원문 <c>Load</c>가 그대로 두며 빈 이름·범위 밖 owner는 제품 경계로 거부한다.
    /// 사용법: 상태 13의 <c>FortAvailable</c>이 거짓일 때만 <c>LoadCurrentFort</c> 묶음에서 호출한다.</remarks>
    public void ReloadNativeMissionFort(HostSession session)
    {
        // 세션 없이 미션 Fort 다시 읽기를 진행하지 않는다
        ArgumentNullException.ThrowIfNull(session);
        uint owner = session.MissionPlayer.TemplateOwner;
        if (owner >= 9u)
        {
            throw new ArgumentOutOfRangeException(nameof(session), "미션 Fort 다시 읽기의 실제 Template 9슬롯 범위");
        }

        // 첫 읽기와 같은 선택자로 다시 고른다
        var selection = session.MissionFortReloadSelection();
        var hooks = new TemplateFileLoadHooks
        {
            Read = _ => selection.Read() ?? throw new InvalidDataException("미션 Fort 다시 읽기 실패: " + selection.FileName),
            SameName = (first, second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase),
            WrongName = () => WriteNativeDiagnosticLog(29, "Template.cpp 진단 386: 기존 manager 파일 이름 불일치\n"),
            TypeCount = () => session.MissionFortTypeCount(),
            CurrentSlot = () => session.MissionPlayer.TemplateOwner,
            RefreshTitle = RefreshNativeWindowTitle,
        };
        session.Templates.LoadFile(owner, new FortTemplate(), selection.FileName, hooks);
    }

    /// <summary>같은 상태 13 묶음의 미설치 Fort 읽기를 같은 실제 파일 장치로 채운다.</summary>
    /// <param name="session">다시 선택·읽기할 실제 미션 세션이다.</param>
    /// <param name="hooks">세션 실제 묶음이다. 미설치 Fort 읽기만 제품 장치로 바꾸고 나머지는 그대로 둔다.</param>
    /// <remarks>2026-12-08 1.952에서 R6 SL-9d1 미설치 Fort 읽기 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 174행의 <c>loadCurrentFort</c>와
    /// 일반 전투의 <c>ClientHostGame.BattleFort.cs</c> 44행 <c>ReloadNativeGeneralBattleFort</c> 묶음이다.</remarks>
    public void FillNativeMissionFortConnectedFortHooks(HostSession session, HostSessionMissionFortConnectedHooks hooks)
    {
        // 세션·묶음 없이 제품 Fort 읽기 결선을 진행하지 않는다
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(hooks);
        hooks.LoadCurrentFort = () => ReloadNativeMissionFort(session);
    }

    /// <summary>미션 Fort 로그인 Zone 꼬리가 설치한 서버 시간 보정을 미션 세션 수명과 함께 반납한다.</summary>
    /// <remarks>2026-12-08 1.952에서 R6 SL-9d1 Commander owner 반납용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 227행의 Zone 꼬리 시계 보정 수명이다.
    /// 원문은 Zone 설치/해제 때만 서버 시간 응답기를 두므로 미션 Runtime 반납 때 같은 owner를 지운다.
    /// 사용법: 미션 Runtime 반납(<c>RetireNativeMissionRuntimeForState</c>·전투 시작 실패 반납)에서 호출하며,
    /// 반납 뒤 Commander 호출은 시계 보정 경계로 거부된다.</remarks>
    public void ReleaseNativeMissionFortLoginClockSync()
    {
        _nativeMissionFortClockSynchronization = null;
    }

    /// <summary>같은 상태 13 묶음의 미션 갱신을 같은 세션 Template 저장에 반영한다.</summary>
    /// <param name="session">실제 미션 세션이다.</param>
    /// <param name="hooks">세션 실제 묶음이다. 미션 갱신만 제품 장치로 바꾸고 나머지는 그대로 둔다.</param>
    /// <remarks>2026-12-08 1.953에서 R6 SL-9d1 미션 갱신 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 175행의 <c>touchFort</c>(<c>s.templateState-&gt;Changed(owner)</c>)와
    /// 일반 전투의 <c>ClientHostGame.BattleLoginClient.cs</c> 86행 묶음이다.
    /// 미션 세션은 <c>_fortState.Mission=true</c>라 일반 <c>NotifyPlayerTemplateState</c>가 항상 <c>InMissionSave</c> 진단 예외를 던지므로
    /// 같은 세션의 미션 전용 <c>TouchMissionFortTemplateState</c>(원문 표시 후 저장 계속)에 위임한다.</remarks>
    public void FillNativeMissionFortConnectedTouchHooks(HostSession session, HostSessionMissionFortConnectedHooks hooks)
    {
        // 세션·묶음 없이 제품 미션 갱신 결선을 진행하지 않는다
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(hooks);
        hooks.TouchFort = owner => session.TouchMissionFortTemplateState(owner);
    }

    /// <summary>같은 상태 13 묶음의 입력 모드를 실제 HUD 갱신으로 채운다.</summary>
    /// <param name="hooks">세션 실제 묶음이다. 입력 모드만 제품 장치로 바꾸고 나머지는 그대로 둔다.</param>
    /// <remarks>2026-12-08 1.953에서 R6 SL-9d1 입력 제품 결선용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 180행의 <c>inputMode</c>(<c>inputMode=mode; refresh()</c>)와
    /// 일반 전투의 <c>ClientHostGame.BattleLoginClient.cs</c> 95행 묶음이다.
    /// 원문처럼 인자 모드를 저장하지 않고 같은 실제 HUD 다시 그리기(<c>RefreshNativeGeneralBattleLogin</c>)만 수행한다.
    /// 사용법: 상태 13의 닫힌 연결 대기 뒤에도 같은 묶음으로 호출되며, 제품 호출자는 <c>false</c>를 넘긴다.</remarks>
    public void FillNativeMissionFortConnectedInputHooks(HostSessionMissionFortConnectedHooks hooks)
    {
        // 묶음 없이 제품 입력 결선을 진행하지 않는다
        ArgumentNullException.ThrowIfNull(hooks);
        hooks.InputMode = _ => RefreshNativeGeneralBattleLogin();
    }

    /// <summary>같은 미션 세션의 실제 설정·시각·사제·저장·진행 창으로 로그인 타이머 효과를 만든다.</summary>
    /// <param name="session">타이머를 준비할 실제 미션 세션이다.</param>
    /// <returns>같은 세션 수송·사제·저장과 Game 진행·카메라·저장을 빌리는 제품 효과다.</returns>
    /// <remarks>2026-12-09 1.954에서 R6 SL-9d1a 로그인 타이머 조립용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 258~264행의 <c>MissionLoginTimerHooks timing</c>과
    /// 일반 전투의 <c>ClientHostGame.BattleLoginTimer.cs</c> 10행 묶음이다.
    /// 설정값·벽시각·사제 재조회·재접속 저장·진행 창은 원문과 같은 실제 장치를 쓰며 일반 전투 대응을 따른다.
    /// 방송은 같은 Game 장기 전송의 실제 Native 방송이며 미션 세션의 같은 Player 기록을 공유한다.</remarks>
    public MissionLoginTimerHooks CreateNativeMissionFortLoginTimerEffects(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("미션 로그인 타이머의 실제 시작 설정 없음");
        return new()
        {
            ConfigInt = key => { int value = 30; startup.Configuration.ReadInt(key, ref value); return value; },
            WallSeconds = () => _surfaceGlobals.WallSeconds(),
            Clock = WindowsCrtClock.Read,
            Connection = peer => peer == 9 && session.CampaignTransport.Exists(9),
            RemoteStatus = (peer, _, _) => session.Connections.Activity.ReceiveNative(peer),
            Broadcast = packet => _surfaceGlobals.Storage.BroadcastAssetPacket(MemoryMarshal.AsMemory(packet)),
            PriestRefresh = owner => session.RefreshPriestParticipation(owner),
            // 타이머가 일반 시작·사제 갱신·Begin 소비를 마친 경계에서만 이 Session의 복구 저장을 허용한다(2026-12-22 2.378).
            SaveReconnect = () => { session.ReconnectCheckpointReady = true; WriteNativeSavedState(session); },
            CloseProgress = CloseNativeMissionLoading,
            ResetCamera = () => ResetNativeGeneralBattleCamera(session),
            AbortBattle = () => AbortNativeGeneralBattle(session),
            Progress = () => UpdateNativeMissionFortLoginProgress(session),
            ServerAssertion = () => Console.Error.WriteLine("AI 원본 진단: server"),
            Log = (_, text) => WriteNativeDiagnosticLog(29, text),
            InitializeGeneral = () => InitializeNativeGeneralBattleStart(session),
            CreateInitialGeysers = () => session.GenerateWorldGeysers(),
        };
    }

    /// <summary>같은 미션 세션 타이머의 현재 Player·프레임 벽시각으로 일반 진행 UI를 갱신한다.</summary>
    /// <param name="session">진행 문구를 읽을 실제 미션 세션이다.</param>
    /// <remarks>2026-12-09 1.954에서 추가했다. 일반 전투의 <c>UpdateNativeGeneralBattleLoginProgress</c>와 같은 묶음이며
    /// 미션 세션의 같은 타이머(<c>MissionFortLoginTimer.ProgressText</c>)를 읽고 같은 실제 반환 serial을 전역에 쓴다.</remarks>
    public void UpdateNativeMissionFortLoginProgress(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        string body = session.MissionFortLoginTimer.ProgressText(_clientClock.Frame.Value.Wall, TranslateNativeChatText);
        _localState.LoginProgressSerial.Value = ShowNativeLoginWaiting(body);
    }

    /// <summary>같은 상태 13 묶음의 로그인 타이머를 같은 세션 타이머 시작으로 채운다.</summary>
    /// <param name="session">타이머를 준비할 실제 미션 세션이다.</param>
    /// <param name="hooks">세션 실제 묶음이다. 로그인 타이머만 제품 장치로 바꾸고 나머지는 그대로 둔다.</param>
    /// <remarks>2026-12-09 1.954에서 R6 SL-9d1a용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSessionLogin.inc</c> 180행의 <c>loginTimer</c>(<c>timer-&gt;Run(start)</c>)다.
    /// 같은 세션에 제품 효과로 타이머를 한 번 준비한 뒤 원문처럼 시작 인자를 그대로 넘긴다.
    /// 사용법: 상태 13의 다른 제품 채움 뒤에 한 번 부르며 미션 세션 반납 뒤에는 다시 준비해야 한다.</remarks>
    public void FillNativeMissionFortConnectedTimerHooks(HostSession session, HostSessionMissionFortConnectedHooks hooks)
    {
        // 세션·묶음 없이 제품 타이머 결선을 진행하지 않는다
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(hooks);
        MissionLoginTimerHooks effects = CreateNativeMissionFortLoginTimerEffects(session);
        session.PrepareMissionFortLoginTimer(effects, _stateResources.Music.ResultStateBox);
        hooks.LoginTimer = start => session.RunMissionFortLoginTimer(start);
    }

    /// <summary>미션 Fort 로그인 타이머 대여를 미션 세션 수명과 함께 반납한다.</summary>
    /// <param name="session">반납할 실제 미션 세션이다.</param>
    /// <remarks>2026-12-09 1.954에서 추가했다. 미션 Runtime 반납·전투 시작 실패 반납에서 호출하며
    /// 반납 뒤 타이머 호출은 준비 경계로 거부된다.</remarks>
    public void ReleaseNativeMissionFortLoginTimer(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.ReleaseMissionFortLoginTimer();
    }

    /// <summary>원문439ae3의 제품 프레임 위치에서 미션 Fort 로그인 타이머를 한 번 실행한다. 세션·타이머가 없으면 아무 것도 하지 않는다.</summary>
    /// <remarks>2026-12-10 1.955에서 R6 SL-9d1b 프레임 타이머 호출·반납용으로 추가했다.
    /// 근거: cpppj <c>src/client/RawCampaignSession.cpp</c> 4286행의 <c>RunConnectionLoginTimer</c>와
    /// 제품 프레임의 입력 뒤·주변음 앞(원문439ae3)이다.
    /// 같은 세션의 준비된 타이머에만 <c>Run(false)</c>를 보내 진행 창 갱신·시간 초과 갈래를 실행하며,
    /// 미준비·반납 뒤에는 예외 없이 건너뛴다.
    /// 사용법: 제품 프레임이 입력 뒤·주변음 앞에서 매 프레임 한 번 부른다. 미션 세션 반납 뒤에는 세션이 없어 호출해도 아무 것도 하지 않는다.</remarks>
    public void RunNativeMissionFortLoginFrameTimer()
    {
        _missionSession?.RunMissionFortLoginFrameTimer();
    }
}
