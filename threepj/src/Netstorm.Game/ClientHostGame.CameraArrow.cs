using Netstorm.Client.Gump;
using Netstorm.Client.Input;

namespace Netstorm.Client.Host; // 현재 세계 방향키와 입력 UI의 우선순위를 연결한다.

/// <summary>cpppj UberGump.cpp의 방향키 UI 관문을 실제 Game 소유자에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 표시되고 살아 있는 빠른 도움말 창이 있는지 조회한다.</summary>
    private bool NativeArrowHelpOpen()
    {
        var tree = (_mainMenu ?? throw new InvalidOperationException("방향키의 실제 Gump 트리 없음")).Tree;
        // 등록표의 같은 실제 노드만 조회하며 죽은 창은 열린 도움말로 세지 않는다.
        foreach (uint token in tree.Create.Entries)
        {
            if (token != 0 && tree.Node(token) is QuickHelpWindowNode node
                && (node.Flags & 0x10001u) == 1u && node.Parent != 0) return true;
        }
        return false;
    }

    /// <summary>현재 미션 방향키를 UI에만 보내거나 같은 월드의 카메라에 전달한다.</summary>
    /// <param name="input">Guide 뒤 같은 실제 입력 사건이다.</param>
    /// <returns>기존 분배, 세계 처리, UI 전용 중 하나다.</returns>
    public CameraArrowRouting DispatchNativeCameraArrow(InputEvent input)
    {
        HostSession? session = _missionSession;
        if (!CameraArrowInput.IsArrow(input) || _nativeLoadingActive || session is null
            || session.PlayerRecordViewsReleased || session.OwnerMode.Challenge)
            return CameraArrowRouting.Unrelated;
        // 직접 미션 월드도 완료된 같은 Runtime을 공개하지만 Native 전체 Load 표식은 쓰지 않는다.
        if (!session.NativeLoaded && (_missionRuntime is null || _missionRuntime.Released || !ReferenceEquals(_missionRuntime.Session, session)))
            return CameraArrowRouting.Unrelated;
        var tree = (_mainMenu ?? throw new InvalidOperationException("방향키의 실제 Gump 트리 없음")).Tree;
        var menus = _htmlMenus ?? throw new InvalidOperationException("방향키의 실제 메뉴 장치 없음");
        if (tree.LifeState.CurrentDialog != 0 || tree.LifeState.Focus != 0 || menus.State.Instances != 0
            || NativeArrowHelpOpen() || (_nativeChatGeometry?.InputVisible() ?? 0) != 0)
            return CameraArrowRouting.UiOnly;
        _ = CameraArrowInput.Dispatch(input, () => _clientClock.Clock.IsPaused(), session.TryRotateCursor,
            (dx, dy) => { (dx, dy) = TurnCameraDelta(dx, dy); session.RequestCameraKeyDelta(dx, dy, _driver.Screen.Height); });
        return CameraArrowRouting.WorldHandled;
    }
}
