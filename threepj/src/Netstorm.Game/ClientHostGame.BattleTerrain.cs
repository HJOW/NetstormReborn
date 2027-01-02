// 일반 전투 metadata가 실제 중앙섬을 만들 때 사용할 현재 Game 장치를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 Native Session의 지형 준비와 실제 생산 통지/로그를 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>실제 준비된 일반 전투 Runtime에 중앙섬/지형/군도/Graph 장치를 생성한다. 월드 생성은 수신 위치에서 실행한다.</summary>
    public void PrepareNativeGeneralBattleTerrain(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || _missionRuntime is null || _missionRuntime.Released
            || !ReferenceEquals(_missionRuntime.Session, session) || !ReferenceEquals(session.Gameplay, _gameplay)
            || !ReferenceEquals(session.LocalState, _localState) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool))
            throw new ArgumentException("일반 전투 지형의 같은 Game/Session/Runtime 필요", nameof(session));
        session.PrepareGeneralBattleTerrainDevices(_surfaceGlobals, RefreshNativeProduction,
            (level, text) => WriteNativeDiagnosticLog(unchecked((int)level), text));
    }
}
