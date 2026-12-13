namespace Netstorm.Client.Host; // 원본 가로 게임 메뉴의 실제 serial 수명을 관리한다.

/// <summary>cpppj UberGump.cpp의 GameMenuOpen·ToggleGameMenu에 대응한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 등록표에서 마지막 메뉴 serial의 살아 있는 토큰을 찾는다.</summary>
    private uint CurrentNativeGameMenuToken()
    {
        if (_nativeGameMenuBar is not { MenuSerial: not 0 } state) return 0;
        return (_htmlMenus ?? throw new InvalidOperationException("게임 메뉴의 실제 Gump 장치 없음")).ReferenceLiveSerial(state.MenuSerial);
    }

    /// <summary>저장된 serial이 현재 살아 있는 메뉴를 가리키는지 확인한다.</summary>
    public bool NativeGameMenuOpen() => CurrentNativeGameMenuToken() != 0;

    /// <summary>현재 실제 세션에서 메뉴를 열거나 지연 삭제하고 같은 팝업을 정리한다.</summary>
    /// <remarks>입력 분배는 별도 단계이며 세션이 없으면 아무 작업도 하지 않는다.</remarks>
    public void ToggleNativeGameMenu()
    {
        if (_missionSession is null) return;
        uint token = CurrentNativeGameMenuToken();
        if (token == 0) { _ = OpenNativeGameMenu(); return; }
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("게임 메뉴의 실제 Gump 장치 없음");
        menus.Tree.Lifetime.Kill(token); _nativeGameMenuBar!.MenuSerial = 0;
        menus.RequestClosePopups(() => _menuDirty = true); _menuDirty = true;
    }
}
