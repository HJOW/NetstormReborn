using Netstorm.Core.Original;

// cpppj UberGump::RequestBattleReconnect의 조립이다. 연결 감시가 서버 장애를 저장한 뒤 수신 callback 밖에서 부른다.
namespace Netstorm.Client.Host;

/// <summary>서버 재접속 결선이다. 2026-12-20 2.352에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>다음 서버를 고른다. 자기 차례면 상태 15로 서버를 인수한다.</summary>
    /// <param name="session">현재 전투 Session이다. 다시 띄운 직후의 메인 메뉴에서는 없다.</param>
    /// <param name="reloadFile">저장 상태 파일로 되살리는 수동 복구면 참이다.</param>
    private void RequestNativeBattleReconnect(HostSession? session, bool reloadFile)
    {
        var startup = _startup ?? throw new InvalidOperationException("재접속의 시작 설정 없음");
        var globals = new BattleReconnectGlobals
        {
            State = _localState.State, AbortPending = _localState.AbortPending, ScriptBreak = _localState.ScriptBreak,
            SourceType = _localState.SourceType,
            MySubscriber = _gameplay.Subscribers?.MySubscriber ?? throw new InvalidOperationException("재접속의 구독자 미연결"),
            RestoreOwner = _localState.RestoreOwner, RestoreSubscriber = _localState.RestoreSubscriber,
            NoRestartSerial = _localState.NoRestartSerial, PreviousHandle = _localState.PreviousHandle, Handle = _subscriberGlobals.Handle,
            Players = () => _gameplay.PlayerRecords.Records,
        };
        var hooks = new BattleReconnectHooks
        {
            BattleFinished = () => session?.BattleFinished() ?? false,
            Checking = () => _gameplay.AiDebug.Checking.Value != 0,
            CloseAll = () => session?.CampaignTransport.Registry.CloseAll(),
            ReadSaved = () => _ = ReadNativeSavedState(),
            TakeServer = () => (_nativeBattleLoginState ?? throw new InvalidOperationException("서버 인수의 로그인 분배기 없음")).Run(),
            DeleteSaved = DeleteNativeSavedState,
            SetHandle = name => _ = startup.Configuration.Set("fort.mySubHandle", name),
            Log = text => WriteNativeDiagnosticLog(0x1d, text),
            GamePort = () => _gameplay.GameServerPort.Value,
            LocalSp = () => session?.SavedStateLocalSp() ?? 0f,
            Assertion = (expression, line) => _surfaceGlobals.Storage.AssertDisplay(expression, ".\\State.cpp", line),
            // 안내 창의 생존 조회는 번호가 있으면 살아 있는 것으로 본다. 같은 전투에서 안내를 되풀이하지 않는다.
            SerialAlive = serial => serial != 0,
            TellNotRestart = () => { _ = _menuInput?.TryShowTell("NotRestart"); return 1u; },
        };
        // 원격 후보면 다음 상태 7이 남으며 상태 분배기가 이어서 처리한다.
        if (RawBattleReconnect.Reconnect(reloadFile, globals, hooks)) ErrorLog.Note("새 서버로 재접속을 예약했다.");
    }

    /// <summary>저장 상태 파일을 지운다. DelStateFile 버튼과 재접속 실패가 같이 쓴다. 2026-12-20 2.353에서 추가했다.</summary>
    private void DeleteNativeSavedState()
    {
        var startup = _startup ?? throw new InvalidOperationException("저장 상태 삭제의 시작 설정 없음");
        _ = SavedStateFiles.DeleteSavedStateFile(startup.Files.BaseDirectory, _staticStrings.FileNames(), SavedStatePath());
    }
}
