using System.Text;

// 실제 Game의 현재 번역과 장기 StaticStrings 고리를 Editor Player 설치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 Game/Session의 원문 번역·정수 서식과 전체 EditorPlayers 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 번역의 표시BYTE/NUL과 기존 예약30 정수 서식을 빌려 같은 실제 Session의 Player 설치를 실행한다.</summary>
    public void InstallNativeExistingEditorPlayers(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session.Gameplay, _gameplay) || !ReferenceEquals(session.Pool, _surfaceGlobals.Storage.Pool)
            || !ReferenceEquals(session.Game, _gameRandom) || !ReferenceEquals(session.Kernel, _kernel)
            || !ReferenceEquals(session.Templates, _stateResources.Templates))
            throw new ArgumentException("EditorPlayers의 같은 실제 Game/Session/Template 필요", nameof(session));
        session.InstallExistingEditorPlayers(text => Encoding.Latin1.GetBytes(TranslateNativeChatText(text) + '\0'),
            _staticStrings.FormatInteger);
    }
}
