// 실제 Game의 장기 TYPE 변환표를 일반 전투 참가자 섬 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 Native Runtime의 실제 섬/Template/객체 장치 조립 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>준비된 일반 전투의 실제 객체 로더와 참가자 섬/특수 중앙섬 장치를 한 번 만든다.</summary>
    public void PrepareNativeGeneralBattleIslands(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(_missionSession, session) || _missionRuntime is null || _missionRuntime.Released
            || !ReferenceEquals(_missionRuntime.Session, session) || !ReferenceEquals(session.Gameplay, _gameplay)
            || !ReferenceEquals(session.LocalState, _localState) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool))
            throw new ArgumentException("일반 전투 섬의 같은 Game/Session/Runtime 필요", nameof(session));
        session.PrepareGeneralBattleIslandDevices(_surfaceGlobals, _stateResources.FortTypeConversion,
            (level, text) => WriteNativeDiagnosticLog(unchecked((int)level), text));
    }
}
