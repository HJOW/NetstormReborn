using System.Buffers.Binary;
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
        // 인수는 지금 전투 World를 가진 참가자만 할 수 있다(cpppj coldRecoveryRequiresLivePeer).
        bool ownsBattle = session is not null && _nativeBattleLoginState is not null;
        uint remoteSubscriber = 0;
        byte[] before = _localState.State.Current.ToArray();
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
            TakeServer = () =>
            {
                if (!ownsBattle) throw new ColdRecoveryRejected();
                _nativeBattleLoginState!.Run();
            },
            RemoteSelected = subscriber => { remoteSubscriber = subscriber; KeepNativeReconnectName(); },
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
        bool remote;
        try { remote = RawBattleReconnect.Reconnect(reloadFile, globals, hooks); }
        catch (ColdRecoveryRejected)
        {
            // 상대가 살아 있지 않으면 인수하지 않는다. 이미 쓴 현재 15를 되돌리고 저장 파일은 남긴다.
            before.CopyTo(_localState.State.Current);
            BinaryPrimitives.WriteUInt32LittleEndian(_localState.State.Next.Span, 0);
            ShowNativeRecoveryRejected();
            return;
        }

        // 원격 후보면 원문이 작성한 다음 상태 7을 다음 프레임의 전투 설치가 소비한다.
        if (remote) QueueNativeReconnectBattle(remoteSubscriber);
    }

    /// <summary>
    /// 다른 참가자 서버로 다시 들어갈 때 내 이름이 비지 않도록, 저장에서 되살린 내 Player 기록의 이름을 이전 이름으로 둔다.
    /// </summary>
    /// <remarks>
    /// 사용법은 재접속의 원격 서버 선택 직후 한 번 호출한다. 이전 이름이 이미 있으면 바꾸지 않는다.
    /// 저장 reader는 읽기 전에 메모리에 있던 이름을 보존하는데, 시작 검사는 조회 전용 사본으로 읽으므로 재시작 직후에는
    /// 그 이름이 비어 있다. 그대로 두면 이름과 fort.mySubHandle 설정이 빈 값으로 덮인다(2026-12-23 2.398).
    /// </remarks>
    private void KeepNativeReconnectName()
    {
        Span<byte> previous = _localState.PreviousHandle.Span;
        if (previous.IsEmpty || previous[0] != 0) return;
        ReadOnlySpan<byte> name = _gameplay.PlayerRecords.Records.Span.Slice(unchecked((int)_localState.RestoreOwner.Value) * 180 + 0x0c, 30);
        int end = name.IndexOf((byte)0);
        if (end <= 0 || end >= previous.Length) return;
        name[..(end + 1)].CopyTo(previous);
    }

    /// <summary>살아 있는 상대 없이 인수해야 하는 복구를 거절했음을 알린다.</summary>
    /// <remarks>2026-12-23 DN 2.398. 문구는 cpppj LanRecoveryFailureBody와 같다.</remarks>
    private void ShowNativeRecoveryRejected()
    {
        ErrorLog.Note("재접속 거절: 살아 있는 상대 없는 서버 인수");
        string message = ClientSurfaceGlobals.RootLanguageNumber(_startup?.Configuration.Configuration.Get("currentLanguage")) switch
        {
            7 => "저장된 전투 구성으로 복구할 수 없습니다. 로그에서 원인을 확인해 주세요.",
            2 => "Impossible de reprendre cette bataille avec sa configuration enregistrée. Consultez le journal.",
            3 => "Diese Schlacht kann mit der gespeicherten Konfiguration nicht fortgesetzt werden. Siehe Protokoll.",
            4 => "No se puede reanudar esta batalla con la configuración guardada. Consulta el registro.",
            5 => "保存された構成で戦闘を再開できません。ログで原因を確認してください。",
            _ => "This battle cannot be resumed with its saved configuration. Check the log for details.",
        };
        (_htmlFactory ?? throw new InvalidOperationException("복구 거절의 실제 HTML 공장 없음")).Factory.Show(
            "<p>" + message + "\n$Button=OK,DoNothing\n", 0, 0, 0);
        _menuDirty = true;
    }

    /// <summary>살아 있는 상대 없는 인수를 원문 부모 밖으로 알리는 신호다.</summary>
    private sealed class ColdRecoveryRejected : Exception;

    /// <summary>저장 상태 파일을 지운다. DelStateFile 버튼과 재접속 실패가 같이 쓴다. 2026-12-20 2.353에서 추가했다.</summary>
    private void DeleteNativeSavedState()
    {
        var startup = _startup ?? throw new InvalidOperationException("저장 상태 삭제의 시작 설정 없음");
        _ = SavedStateFiles.DeleteSavedStateFile(startup.Files.BaseDirectory, _staticStrings.FileNames(), SavedStatePath());
    }
}
