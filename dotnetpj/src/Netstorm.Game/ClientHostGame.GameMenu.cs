using Netstorm.Client.Gump;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host; // 실제 Game·Session·공통 Gump의 메뉴 조립 경계다.

/// <summary>cpppj UberGump.cpp의 게임 메뉴 작성 부모를 실제 세션과 공통 메뉴에 연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 세션과 같은 SP 검산 주소를 빌린 가로 메뉴 상태다.</summary>
    private GameMenuBarState? _nativeGameMenuBar;
    /// <summary>참가자 메뉴를 닫거나 세션을 교체해도 유지할 정적 송금 문자열이다.</summary>
    private readonly PlayerMenuState _nativePlayerMenuState = new();
    /// <summary>현재 게임 메뉴의 마지막 생성순번이며 아직 만들지 않았으면 0이다.</summary>
    public uint NativeGameMenuSerial => _nativeGameMenuBar?.MenuSerial ?? 0;

    /// <summary>현재 적재된 미션·편집 세션의 게임 메뉴를 같은 실제 Gump 루트에 작성한다.</summary>
    /// <param name="playerList">참이면 원본처럼 중앙 참가자 목록을 직접 작성한다.</param>
    /// <returns>부착된 메뉴의 실제 토큰이다.</returns>
    /// <remarks>메뉴 명령 입력과 개별 참가자·치트 하위는 별도 연결이 필요하며 미연결 갈래는 명시 실패한다.</remarks>
    public uint OpenNativeGameMenu(bool playerList = false)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("게임 메뉴의 현재 실제 Session 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("게임 메뉴의 실제 메뉴 장치 없음");
        var startup = _startup ?? throw new InvalidOperationException("게임 메뉴의 실제 시작 설정 없음");
        IntBox tracking = session.GameMenuTrackingOffset();
        if (_nativeGameMenuBar is null || !ReferenceEquals(_nativeGameMenuBar.Checksum, tracking))
            _nativeGameMenuBar = new GameMenuBarState(tracking);
        menus.SetPalette(_driver.Screen.Colors());
        menus.OpenAttached(() =>
        {
            var hooks = new GameMenuGameHooks(); BindNativeGameMenuOuter(hooks);
            GameMenuControlsBinding.Bind(hooks, menus.Widgets, menus.Controls, menus.Menu, _scriptStrings.Store);
            hooks.Node = menus.Tree.Node;
            hooks.PlayerMenu = _ => throw new InvalidOperationException("게임 메뉴의 실제 개별 참가자 하위 미연결");
            session.BindGameMenuSession(hooks);
            if (playerList) return new RawGameMenuPlayers(hooks).Open(true);
            Func<uint, uint> globals = hooks.Global!;
            var bar = new GameMenuBarHooks
            {
                Prepare = session.PrepareGameMenus,
                Translate = hooks.Translate,
                About = () => _localState.HelpWord.Value ?? throw new InvalidOperationException("게임 메뉴의 현재 도움말 문구 미연결"),
                TechnicalHelp = () =>
                {
                    string? executable = startup.Configuration.Configuration.Get("techHelpExe");
                    string? file = startup.Configuration.Configuration.Get("techHelpFile");
                    return !string.IsNullOrEmpty(executable) && !string.IsNullOrEmpty(file)
                        && startup.Files.TryReadAllBytes(executable) is not null && startup.Files.TryReadAllBytes(file) is not null ? 1u : 0u;
                },
                Read = value => value switch
                {
                    GameMenuBarValue.Editor => globals(0x5c85a4),
                    GameMenuBarValue.Battle => globals(0x594fbc),
                    GameMenuBarValue.Mission => globals(0x594fa4),
                    GameMenuBarValue.Cheat => globals(0x5cab30),
                    GameMenuBarValue.Width => unchecked((uint)_driver.Screen.Width),
                    GameMenuBarValue.Left => unchecked((uint)NativeMapView().Left),
                    GameMenuBarValue.Root => menus.MenuRoot,
                    _ => throw new ArgumentOutOfRangeException(nameof(value), "게임 메뉴의 실제 전역 종류 오류")
                },
                Child = child => child switch
                {
                    GameMenuBarChild.Game => new RawGameMenuGame(hooks).Open(),
                    GameMenuBarChild.Edit => new RawGameMenuEdit(hooks).Open(),
                    GameMenuBarChild.View => new RawGameMenuView(hooks).Open(),
                    GameMenuBarChild.Options => new RawGameMenuOptions(hooks).Open(),
                    GameMenuBarChild.Players => new RawGameMenuPlayers(hooks).Open(),
                    GameMenuBarChild.Cheat => throw new InvalidOperationException("게임 메뉴의 실제 치트 하위 미연결"),
                    _ => throw new ArgumentOutOfRangeException(nameof(child), "게임 메뉴의 실제 하위 종류 오류")
                }
            };
            RawGameMenuBar.BindControls(bar, menus.Widgets, menus.Controls, menus.Menu, menus.Tree.Node, _scriptStrings.Store);
            return new RawGameMenuBar(_nativeGameMenuBar!, bar).Open();
        }, () => _menuDirty = true, false);
        return menus.Popup;
    }
}
