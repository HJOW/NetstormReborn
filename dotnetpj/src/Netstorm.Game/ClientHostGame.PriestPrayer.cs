// checkpoint 뒤 사제 기도가 같은 실제 Game Session의 기도/이동/내용물을 사용하도록 준비한다.
namespace Netstorm.Client.Host;

// 기존 Editor의 실제 사제 기도 장치를 준비한다. 2026-12-02 H-1f1b21e에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>정상 완료된 checkpoint의 같은 세션에 실제 기도 장치를 설치한다.</summary>
    /// <remarks>사용법은 Editor 설치 UI의 PriestPrayer 단계에서 원문 위치(여섯 중 셋째)에 호출한다. 188 TYPE 중 70번대 블록에 원문 기도 속성을 보충하며 panic 이동 7종은 R6 명시 실패로 남긴다. 2026-12-02 H-1f1b21e에서 추가됐다.</remarks>
    public void PrepareNativePriestPrayerWorld()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("기도 준비의 실제 Session 미설치");
        if (_missionRuntime is null || !ReferenceEquals(_gameplay.RequireSession(), session)
            || !session.EditorCheckpointReady || session.EditorCheckpointRunning || !session.EditorWorldLoaded)
            throw new InvalidOperationException("기도 준비의 같은 완료 checkpoint와 Runtime 필요");
        session.InstallNativePriestPrayerDevices(AssetTables.Definitions, _surfaceGlobals.Construction);
    }
}
