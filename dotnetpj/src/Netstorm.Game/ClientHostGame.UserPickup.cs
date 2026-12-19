using Netstorm.Client.Input;
using Netstorm.Client.Display;
using Netstorm.Core.Display;
using Netstorm.Core.Original;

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

    /// <summary>월드 좌클릭을 편집 취득 또는 플레이의 유닛 선택·이동으로 나눈다.</summary>
    /// <param name="input">공통 GUI와 활성 커서가 소비하지 않은 현재 입력이다.</param>
    /// <returns>해당 월드 입력을 소비했으면 참이다.</returns>
    /// <remarks>2026-12-19 2.305에서 추가했다. 편집 취득만 이어져 있어 미션에서 사제·골렘을 좌클릭으로 고르거나 보낼 수 없었다.
    /// 근거: cpppj src/client/UserInput.cpp의 kLeftButton 분기와 GameWorld.cpp의 SelectFromPointer·ExtendSelection·MoveSelected다.</remarks>
    private bool HandleNativeWorldPrimaryClick(InputEvent input)
    {
        if ((input.Code & 0x03ffffffu) != InputCode.LeftButton || (input.Code & InputCode.Release) != 0) return false;
        HostSession? session = _missionSession;
        if (session is null) return false;
        if (session.Gameplay.World.Editor != 0) return HandleNativeEditorObjectPickup(input);
        if (session.PlayerRecordViewsReleased || session.OwnerMode.Challenge || _nativeLoadingActive || _clientClock.Clock.IsPaused()) return false;
        if (_missionRuntime is null || _missionRuntime.Released || !ReferenceEquals(_missionRuntime.Session, session)) return false;
        uint mode = session.Gameplay.Selection.Mode.Value;
        // 모드 6은 메타맵 항해 전용이다.
        if (mode == 6) return false;
        ScreenRect view = NativeMapView();
        if (input.X < view.Left || input.Y < view.Top || input.X >= view.Right || input.Y >= view.Bottom) return false;
        EnsureNativeMissionCursor(session);
        using var pin = _gameplay.PinCurrentRuntime(session);
        var storage = _surfaceGlobals.Storage;
        if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, storage.Types, storage);
        RawUserSelection selection = NativeUserSelection;
        if (mode is 2 or 5)
        {
            EnsureNativeCarrierInput(session);
            _ = ClientMetaPointerInput.DispatchMetaMoveMode(input, session.Gameplay.Player.Special, session.Gameplay.Selection.Selected.Value,
                (x, y) => RawCameraView.ScreenToWorld(session.Gameplay.Camera.Snapshot, x, y),
                (evt, force) => unchecked((uint)PickNativeMissionWorldObject(evt.X, evt.Y, force)),
                (sid, force) => selection.ExtendSelection(sid, force),
                (code, x, y) => _driver.Input.PushCommand(code, x, y),
                (x, y, move) => selection.MoveMultiple(x, y, move),
                (sid, point) => session.WorldCarrierInput.Commit(sid, point));
            return true;
        }
        uint special = session.Gameplay.Player.Special;
        uint forceSelect = (input.Code & InputCode.Control) != 0 && special != 0 ? 1u : 0u;
        _ = session.SelectViaActiveSelection(unchecked((uint)PickNativeMissionWorldObject(input.X, input.Y, forceSelect)), forceSelect, 1);
        return true;
    }
}
