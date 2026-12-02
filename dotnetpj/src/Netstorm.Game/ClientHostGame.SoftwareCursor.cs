using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 실제 게임 프레임과 같은 커서 모양·화면·입력의 소프트웨어 출력을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>원본 소프트웨어 커서의 Game 프레임 수명이다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>이전 커서 아래 픽셀과 타이틀 마스크를 보존한다.</summary>
    private readonly SoftwareCursorOverlay _softwareCursorOverlay = new();
    /// <summary>타이틀·영상이 요청한 논리 커서 표시 상태다.</summary>
    private bool _nativeCursorVisible = true;

    /// <summary>실제 표시 요청을 보관하고 선택한 방식에 맞춰 시스템 커서의 노출을 조정한다.</summary>
    /// <param name="visible">타이틀 또는 영상이 요청한 표시 여부다.</param>
    private void SetNativeCursorVisible(bool visible)
    {
        _nativeCursorVisible = visible;
        if (!visible) _softwareCursorOverlay.Remove();
        IsMouseVisible = visible && (_driver.Screen.Flags & ScreenMode.SoftwareMouse) == 0;
    }

    /// <summary>새 프레임의 모든 화면 변경 전에 이전 커서 픽셀을 복원한다.</summary>
    private void BeginNativeSoftwareCursorFrame()
    {
        _softwareCursorOverlay.Remove(); SetNativeCursorVisible(_nativeCursorVisible);
    }

    /// <summary>현재 활성·포인터·표시 요청으로 프레임 마지막에 소프트웨어 커서를 합성한다.</summary>
    private void EndNativeSoftwareCursorFrame() { SetNativeCursorVisible(_nativeCursorVisible); PresentNativeSoftwareCursor(Poll(0), IsActive); }

    /// <summary>현재 논리 포인터와 활성 상태로 커서 그림을 UI 위에 합성한다.</summary>
    /// <param name="pointer">현재 폴링한 원시 포인터다.</param>
    /// <param name="active">현재 창 활성 여부다.</param>
    private void PresentNativeSoftwareCursor(InputEvent pointer, bool active)
    {
        if ((_driver.Screen.Flags & ScreenMode.SoftwareMouse) == 0 || !_nativeCursorVisible || !active || (pointer.Code & InputCode.Outside) != 0 || _cursor is null) return;
        var (image, hotspot) = _cursor.Software(_driver.Screen.Palette);
        _softwareCursorOverlay.Draw(_driver.Screen, image, new ScreenPoint(unchecked(pointer.X - hotspot.X), unchecked(pointer.Y - hotspot.Y)));
    }
}
