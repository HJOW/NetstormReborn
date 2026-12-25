using Netstorm.Client;

// 커서 비용 처리 뒤 같은 현재 Session을 사용자 복구 파일에 기록한다.
namespace Netstorm.Client.Host;

/// <summary>원문의 전투 비용 뒤 복구 저장 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Session과 실제 사용자 경로·파일·Fort·벽시각으로 복구 파일을 기록한다.</summary>
    /// <param name="session">현재 Game이 소유한 Session이다.</param>
    private void WriteNativeCursorSavedState(HostSession session) => WriteNativeSavedState(session);

    /// <summary>커서/로그인이 같은 Session과 현재 사용자 경로 선택·FILE·Fort·벽시각을 실제 저장 관문 뒤에 사용한다.</summary>
    private void WriteNativeSavedState(HostSession session)
    {
        if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased) throw new InvalidOperationException("커서 복구 저장의 Session 반납 또는 교체");
        // 부분 적재 중이나 메타의 빈 Player Core로 정상 Fort 통계를 덮어쓰지 않게 FILE을 열기 전에 미룬다(cpppj 1526, 2026-12-22 2.378).
        if (!SavedStateFileWrite.CheckpointAllowed(session.OwnerMode.Battle, session.HasGeneralBattleLogin, session.ReconnectCheckpointReady))
        {
            WriteNativeDiagnosticLog(0x1d, "Reconnect checkpoint deferred until battle start completes\n");
            return;
        }
        if (_lanRecoveryClosed) return; // 종료하거나 설정을 초기화한 뒤에는 저장하지 않는다. 2026-12-25 DN 2.458(MOD-5b4)
        var startup = _startup ?? throw new InvalidOperationException("커서 복구 저장의 실제 시작 설정 미연결");
        SavedStateFileWrite.WriteSelectedPath(session, _stateResources.FortNames, startup.Files, SavedStatePath, () => new WindowsBaseFileDevice(), _surfaceGlobals.WallSeconds,
            (expression, line) => _surfaceGlobals.Storage.AssertDisplay(expression, @"\Ns\O\State.cpp", line), LanRecoveryLease(session));
    }
}
