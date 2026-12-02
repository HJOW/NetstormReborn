// checkpoint 뒤 실제 커서가 같은 실제 세션의 취득·취소·조회·위치 본체를 사용하도록 준비한다.
namespace Netstorm.Client.Host;

// 기존 Editor의 실제 커서 장치를 준비한다. DI-3 커서 호출자와 같은 장치를 잇는다. 2026-12-02 H-1f1b23에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>정상 완료된 checkpoint의 같은 세션에 실제 커서 본체를 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 Cursor 단계에서 원문 위치(여섯 중 여섯째)에 호출한다. 같은 실제 풀·TYPE·게임 커서로 취득·취소·조회·위치를 연결하며 UI·음향·프로세스 하위와 카메라는 R6 명시 실패로 남긴다. 2026-12-02 H-1f1b23에서 추가됐다.</remarks>
    public void PrepareNativeCursorWorld()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("커서 준비의 실제 Session 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_gameplay.RequireSession(), session)
            || !session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException("커서 준비의 같은 완료 checkpoint와 Runtime 필요");
        session.BuildCursorDevices(_surfaceGlobals.Storage.Types);
    }
}
