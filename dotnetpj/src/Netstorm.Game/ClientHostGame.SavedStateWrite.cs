using Netstorm.Client;

// 커서 비용 처리 뒤 같은 현재 Session을 사용자 복구 파일에 기록한다.
namespace Netstorm.Client.Host;

/// <summary>원문의 전투 비용 뒤 복구 저장 경계다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Session과 실제 사용자 경로·파일·Fort·벽시각으로 복구 파일을 기록한다.</summary>
    /// <param name="session">현재 Game이 소유한 Session이다.</param>
    private void WriteNativeCursorSavedState(HostSession session)
    {
        if (!ReferenceEquals(_missionSession, session) || session.PlayerRecordViewsReleased) throw new InvalidOperationException("커서 복구 저장의 Session 반납 또는 교체");
        var startup = _startup ?? throw new InvalidOperationException("커서 복구 저장의 실제 시작 설정 미연결");
        SavedStateFileWrite.Write(session, _stateResources.FortNames, startup.Files, SavedStatePath(), () => new WindowsBaseFileDevice(), _surfaceGlobals.WallSeconds,
            (expression, line) => _surfaceGlobals.Storage.AssertDisplay(expression, @"\Ns\O\State.cpp", line));
    }
}
