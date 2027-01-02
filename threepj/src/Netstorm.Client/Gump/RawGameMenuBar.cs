using Netstorm.Core.Original;
using System.Text;

namespace Netstorm.Client.Gump; // 원본 게임 가로 메뉴의 현재 전역과 공통 작성 경계다.

/// <summary>게임 메뉴가 각 접근 시 다시 읽는 전역 종류다.</summary>
public enum GameMenuBarValue
{
    /// <summary>현재 편집 모드다.</summary>
    Editor,
    /// <summary>현재 전투 모드다.</summary>
    Battle,
    /// <summary>현재 치트 허용 상태다.</summary>
    Cheat,
    /// <summary>현재 미션 모드다.</summary>
    Mission,
    /// <summary>논리 화면 폭이다.</summary>
    Width,
    /// <summary>현재 지도 영역의 왼쪽 좌표다.</summary>
    Left,
    /// <summary>현재 공통 Gump 루트다.</summary>
    Root
}
/// <summary>공통 controlled 스택에 작성하는 하위 메뉴 종류다.</summary>
public enum GameMenuBarChild
{
    /// <summary>게임 동작 하위다.</summary>
    Game,
    /// <summary>편집 동작 하위다.</summary>
    Edit,
    /// <summary>보기 동작 하위다.</summary>
    View,
    /// <summary>옵션 하위다.</summary>
    Options,
    /// <summary>참가자 목록 하위다.</summary>
    Players,
    /// <summary>편집 모드의 치트 하위다.</summary>
    Cheat
}

/// <summary>실제 SP 추적 주소와 메뉴 생성순번을 같은 수명에서 보유한다.</summary>
public sealed class GameMenuBarState
{
    /// <summary>원본 검산과 공유하는 실제 주소다.</summary>
    public IntBox Checksum { get; }
    /// <summary>현재 메뉴의 생성순번이며 등록 슬롯과 구별한다.</summary>
    public uint MenuSerial { get; set; }
    /// <summary>현재 일반 도움말 명령 전역이다.</summary>
    public uint HelpCommand { get; set; } = 0x02000017;
    /// <summary>현재 기술 도움말 명령 전역이다.</summary>
    public uint TechnicalCommand { get; set; } = 0x02000049;
    /// <summary>현재 Tell 명령 전역이다.</summary>
    public uint TellCommand { get; set; } = 0x02000095;
    /// <summary>세션의 같은 SP 추적 상자를 빌린다.</summary>
    public GameMenuBarState(IntBox checksum) => Checksum = checksum ?? throw new ArgumentNullException(nameof(checksum));
}

/// <summary>하위 작성과 실제 UI·전역 조회를 각 호출 시점에 제공한다.</summary>
public sealed class GameMenuBarHooks
{
    /// <summary>현재 게임 메뉴 전역을 읽는다.</summary>
    public Func<GameMenuBarValue, uint>? Read { get; set; }
    /// <summary>현재 플레이어와 검산을 먼저 준비한다.</summary>
    public Action? Prepare { get; set; }
    /// <summary>현재 라벨을 표시 바이트로 번역한다.</summary>
    public Func<string, string>? Translate { get; set; }
    /// <summary>현재 About 제목을 그대로 읽는다.</summary>
    public Func<string>? About { get; set; }
    /// <summary>선택한 하위 메뉴를 실제 controlled 스택에서 만든다.</summary>
    public Func<GameMenuBarChild, uint>? Child { get; set; }
    /// <summary>가로 메뉴를 생성한다.</summary>
    public Func<uint>? Horizontal { get; set; }
    /// <summary>현재 controlled 메뉴를 꺼낸다.</summary>
    public Func<uint>? Take { get; set; }
    /// <summary>기술 도움말 표시 가능 여부를 조회한다.</summary>
    public Func<uint>? TechnicalHelp { get; set; }
    /// <summary>세로 메뉴를 생성한다.</summary>
    public Action? Vertical { get; set; }
    /// <summary>현재 메뉴에 구분선을 작성한다.</summary>
    public Action? Separator { get; set; }
    /// <summary>현재 메뉴에 하위 메뉴를 붙인다.</summary>
    public Action<string, uint>? Submenu { get; set; }
    /// <summary>현재 메뉴에 표시문·명령·문자열 인자·포함 여부를 작성한다.</summary>
    public Action<string, uint, string, uint>? Item { get; set; }
    /// <summary>작성된 루트의 폭을 지정한다.</summary>
    public Action<uint, float>? Width { get; set; }
    /// <summary>현재 루트에 메뉴를 부착한다.</summary>
    public Action<uint, float, float, uint, uint>? Attach { get; set; }
    /// <summary>부착한 노드의 현재 생성순번을 읽는다.</summary>
    public Func<uint, uint>? Serial { get; set; }
}

/// <summary>원본 004cc210의 게임 메뉴 작성 순서와 공유 검산을 구현한다.</summary>
public sealed class RawGameMenuBar
{
    /// <summary>같은 SP 주소와 메뉴 생성순번이다.</summary>
    private readonly GameMenuBarState _state;
    /// <summary>도달한 실제 UI와 현재 게임 전역 장치다.</summary>
    private readonly GameMenuBarHooks _hooks;
    /// <summary>선택된 장치만 요구하고 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("게임 메뉴 실제 장치 미연결");
    /// <summary>상태와 실제 장치를 빌려 메뉴 작성기를 만든다.</summary>
    public RawGameMenuBar(GameMenuBarState state, GameMenuBarHooks hooks)
    { _state = state ?? throw new ArgumentNullException(nameof(state)); _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks)); }

    /// <summary>현재 전역과 하위 메뉴를 순서대로 읽고 작성한 가로 루트 토큰을 반환한다.</summary>
    public uint Open()
    {
        Need(_hooks.Prepare)();
        uint root = Need(_hooks.Horizontal)();
        // 라벨을 먼저 번역한 뒤 실제 하위를 만들고 현재 부모에 붙인다.
        void Submenu(string name, GameMenuBarChild kind)
        {
            string label = Need(_hooks.Translate)(name);
            uint child = Need(_hooks.Child)(kind);
            Need(_hooks.Submenu)(label, child);
        }
        Submenu("Game", GameMenuBarChild.Game);
        if (Need(_hooks.Read)(GameMenuBarValue.Editor) != 0) Submenu("Edit", GameMenuBarChild.Edit);
        Submenu("View", GameMenuBarChild.View);
        Submenu("Options", GameMenuBarChild.Options);
        _state.Checksum.Value = unchecked(_state.Checksum.Value + 3);
        if (_state.Checksum.Value > 9600) _state.Checksum.Value = unchecked(_state.Checksum.Value - 9600);
        if (Need(_hooks.Read)(GameMenuBarValue.Battle) != 0) Submenu("Players", GameMenuBarChild.Players);
        Need(_hooks.Vertical)();
        string label = Need(_hooks.Translate)("General Help - ~iF1~.");
        Need(_hooks.Item)(label, _state.HelpCommand, "F1Help", 1);
        label = Need(_hooks.Translate)("Technical Help");
        uint technical = Need(_hooks.TechnicalHelp)();
        Need(_hooks.Item)(label, _state.TechnicalCommand, "", technical);
        Need(_hooks.Separator)();
        label = Need(_hooks.Translate)("Version");
        Need(_hooks.Item)(label, _state.TellCommand, "About", 1);
        uint child = Need(_hooks.Take)();
        string about = Need(_hooks.About)();
        Need(_hooks.Submenu)(about, child);
        if (Need(_hooks.Read)(GameMenuBarValue.Cheat) != 0 && Need(_hooks.Read)(GameMenuBarValue.Mission) != 0)
        {
            child = Need(_hooks.Child)(GameMenuBarChild.Cheat);
            label = Need(_hooks.Translate)("Cheat");
            Need(_hooks.Submenu)(label, child);
        }
        _ = Need(_hooks.Take)();
        uint left = Need(_hooks.Read)(GameMenuBarValue.Left), width = Need(_hooks.Read)(GameMenuBarValue.Width);
        Need(_hooks.Width)(root, unchecked((int)(width - left)));
        float x = unchecked((int)Need(_hooks.Read)(GameMenuBarValue.Left));
        uint parent = Need(_hooks.Read)(GameMenuBarValue.Root);
        Need(_hooks.Attach)(root, x, 0, parent, 1);
        _state.MenuSerial = Need(_hooks.Serial)(root);
        return root;
    }

    /// <summary>공유 메뉴 작성기와 노드·문자열 고리를 실제 장치에 연결한다.</summary>
    public static void BindControls(GameMenuBarHooks hooks, MenuGumpWidgets widgets, MenuGumpControls controls,
        MenuGump menus, Func<uint, GumpCreateNode?> node, Func<string, uint> storeText)
    {
        ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(widgets);
        ArgumentNullException.ThrowIfNull(controls); ArgumentNullException.ThrowIfNull(menus);
        ArgumentNullException.ThrowIfNull(node); ArgumentNullException.ThrowIfNull(storeText);
        hooks.Horizontal = widgets.BeginHorizontal;
        hooks.Vertical = () => _ = widgets.BeginVertical();
        hooks.Take = menus.TakeCurrent; hooks.Separator = controls.AddSeparator;
        hooks.Submenu = (text, child) => controls.AddSubmenu(Encoding.Latin1.GetBytes(text), child, true, false);
        hooks.Item = (text, command, parameter, include) =>
            controls.AddText(Encoding.Latin1.GetBytes(text), command, parameter.Length == 0 ? 0u : storeText(parameter), include != 0, true, false);
        hooks.Width = menus.SetWidth; hooks.Attach = widgets.Attach;
        hooks.Serial = token => (node(token) ?? throw new InvalidOperationException("게임 메뉴의 현재 노드 소멸")).Serial;
    }
}
