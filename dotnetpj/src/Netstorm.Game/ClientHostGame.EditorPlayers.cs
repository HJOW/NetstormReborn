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

    /// <summary>State3 Tell 뒤 선택된 실제 Editor 분기의 Player 설치 입구다. 미션 Session이 없으면 일반 경로로 대신하지 않고 명시 거부한다.</summary>
    /// <remarks>사용법은 State3의 EditorPlayers continuation에서 실제 Tell 파일명 저장 뒤 호출한다. 원문 `editorPlayers`와 같은 순서(설정 저장 뒤 Session 확인·설치)를 유지한다. 2026-12-02 H-1f2에서 추가됐다.</remarks>
    public void InstallNativeStateEditorPlayers()
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("State3 Tell 뒤 선택된 실제 EditorPlayers의 실제 Session 없음");
        InstallNativeExistingEditorPlayers(session);
    }
}
