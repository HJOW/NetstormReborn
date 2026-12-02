using Netstorm.Client.Input;

// 선택 모드의 실제 월드 객체 취득을 공통 입력 분배 뒤에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>공개된 실제 Session의 편집 객체 취득 입력을 처리한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>선택 모드 1의 좌클릭으로 현재 후보를 취득하고 원본 음향·강조 해제 순서를 실행한다.</summary>
    /// <param name="input">공통 GUI와 활성 커서가 소비하지 않은 현재 입력이다.</param>
    /// <returns>해당 월드 입력을 소비했으면 참이다.</returns>
    private bool HandleNativeEditorObjectPickup(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != InputCode.LeftButton || (input.Code & InputCode.Release) != 0) return false;
        HostSession? session = _missionSession;
        if (session is null || !session.NativeLoaded || session.Gameplay.Selection.Mode.Value != 1) return false;
        using var pin = _gameplay.PinCurrentRuntime(session);
        int picked = PickNativeWorldObject(input.X, input.Y);
        if (picked != 0)
        {
            session.TakeWorldObjectCursor(unchecked((uint)picked), 0);
            (_missionAudio ?? throw new InvalidOperationException("편집 객체 취득의 실제 음향 없음")).PlayGlobal("selectTab.wav");
        }
        (_nativeUserHighlight ?? throw new InvalidOperationException("편집 객체 취득의 실제 강조 없음")).Highlight(0);
        return true;
    }
}
