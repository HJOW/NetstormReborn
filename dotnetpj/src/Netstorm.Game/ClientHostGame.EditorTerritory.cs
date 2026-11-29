// 기존 Editor의 회복 로그를 실제 Game 진단 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 현재 Game/Session/Template에서만 원문 지역 회복을 실행한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 owner를 확인하고 원문 채널 비트를 유지해 현재 로그에 전달한다. World 적재/완료는 실행하지 않는다.</summary>
    public void RecoverNativeEditorTerritory(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session.Gameplay, _gameplay) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool)
            || !ReferenceEquals(session.Game, _gameRandom) || !ReferenceEquals(session.Kernel, _kernel)
            || !ReferenceEquals(session.Templates, _stateResources.Templates))
            throw new ArgumentException("Editor 지역 회복의 같은 실제 Game/Session/Template 필요", nameof(session));
        session.RecoverEditorTerritory((level, text) => WriteNativeDiagnosticLog(unchecked((int)level), text));
    }
}
