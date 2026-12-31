using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 MapListWindowNode, MapListWindowContext, HostMapListWindow 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>맵 목록 창 하나의 자식 토큰과 현재 검색 상태다.</summary>
/// <remarks>2027-01-01 2.522(DN-MAPLIST-1)에서 추가했다.</remarks>
public sealed class MapListWindowNode : GumpDecorationNode
{
    /// <summary>검색 칸, 새 맵 버튼, 취소 버튼, 이전·다음 화살표의 토큰이다.</summary>
    public uint Entry { get; set; }
    /// <summary>새 맵 버튼이다.</summary>
    public uint Create { get; set; }
    /// <summary>취소 버튼이다.</summary>
    public uint Cancel { get; set; }
    /// <summary>이전 페이지 화살표다.</summary>
    public uint PreviousPage { get; set; }
    /// <summary>다음 페이지 화살표다.</summary>
    public uint NextPage { get; set; }
    /// <summary>지금 페이지의 목록 메뉴다. 맞는 맵이 없으면 0이다.</summary>
    public uint List { get; set; }
    /// <summary>맞는 맵이 없다는 글이다. 맵이 있으면 0이다.</summary>
    public uint Empty { get; set; }
    /// <summary>페이지 숫자다.</summary>
    public uint Pager { get; set; }
    /// <summary>한 페이지의 줄 수다. 창을 연 동안 바뀌지 않는다.</summary>
    public int Rows { get; set; }
    /// <summary>지금 목록을 거른 검색어다.</summary>
    public string Query { get; set; } = "";
    /// <summary>지금 보이는 페이지다.</summary>
    public MapListView View { get; set; } = new(0, 1, 0, []);
    /// <summary>창을 연 쪽이 준 행과 동작이다.</summary>
    public MapListWindowContext Context { get; set; } = new();
}

/// <summary>창을 여는 쪽이 주는 자료와 동작이다.</summary>
/// <remarks>창이 열려 있는 동안 파일을 다시 읽지 않는다. 2027-01-01 2.522에서 추가했다.</remarks>
public sealed class MapListWindowContext
{
    /// <summary>전체 맵의 표시 행이다. 원래 목록과 순서가 같다.</summary>
    public IReadOnlyList<SoloMapRow> Maps { get; init; } = [];
    /// <summary>게임 언어의 영어 이름이다. 창의 문구를 고른다.</summary>
    public string Language { get; init; } = "english";
    /// <summary>고른 맵의 이름을 명령 인자로 쓸 문자열 고리에 넣는다.</summary>
    public Func<string, uint> Store { get; init; } = _ => throw new InvalidOperationException("맵 목록의 실제 문자열 고리 없음");
    /// <summary>새 맵 이름 창을 연다. 목록 창은 뒤에 그대로 남는다.</summary>
    public Action CreateMap { get; init; } = () => { };
}

/// <summary>메인 메뉴 Edit의 커스텀 맵 목록 창이다. 한 줄에 맵 하나, 검색 칸, 화살표 페이지 버튼이 있다.</summary>
/// <remarks>
/// 사용법: 메뉴 입력(<see cref="HostHtmlMenus.BindInput"/>)까지 연결한 뒤 하나 만들고 <see cref="Show"/>로 연다.
/// 근거: cpppj client/RawMenuMapList.inc. 창의 규칙은 docs/editor-map-list-contract-20270101.md다. 2027-01-01 2.522에서 추가했다.
/// </remarks>
public sealed class HostMapListWindow
{
    /// <summary>돌 버튼의 누름, 입력 칸의 Enter와 글자 변경 통지, Page Up, Page Down, Esc 코드다.</summary>
    private const uint Pressed = 0x0200002c, Enter = 0x02000038, Changed = 0x020000bf, PageUp = 0x210000, PageDown = 0x220000, Escape = 27;
    /// <summary>돌 버튼의 비활성 비트와, 메뉴가 고른 뒤 스스로 닫는 비트다.</summary>
    private const uint ButtonDisabled = 1, CloseOnSelect = 0x200000;

    /// <summary>메뉴·창과 같은 노드 저장소다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>만드는 도중의 자식까지 정리하는 창 소유자다.</summary>
    private readonly HostHtmlWindows _windows;
    /// <summary>한 줄 글자와 화살표 버튼 장치다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>검색 칸 장치다.</summary>
    private readonly HostTextEntry _entries;
    /// <summary>목록 메뉴 장치다.</summary>
    private readonly HostHtmlMenus _menus;
    /// <summary>창의 장식과 배경 타입을 가진 메인 메뉴다.</summary>
    private readonly HostMainMenu _menu;
    /// <summary>지금 화면의 색을 가진 실제 화면이다.</summary>
    private readonly Screen _screen;
    /// <summary>화면을 다시 그리게 하는 알림이다.</summary>
    private readonly Action _changed;
    /// <summary>지금 떠 있는 창의 토큰이다. 없으면 0이다.</summary>
    private uint _open;

    /// <summary>같은 화면·글자·메뉴 장치를 빌리고 이 창의 입력을 연결한다.</summary>
    public HostMapListWindow(HostMainMenu menu, HostHtmlWindows windows, HostHtmlText text, HostTextEntry entries, HostHtmlMenus menus, Screen screen, Action changed)
    {
        _menu = menu; _tree = menu.Tree; _windows = windows; _text = text; _entries = entries; _menus = menus; _screen = screen; _changed = changed;
        if (!ReferenceEquals(_tree, text.Tree)) throw new ArgumentException("맵 목록 창과 같은 공통 문자 트리 필요", nameof(text));
        var previousEvent = _tree.EventHooks.Handle!; var previousInput = _tree.InputHooks.Handle!;
        _tree.EventHooks.Handle = (token, code, first, second) => _tree.Node(token) is MapListWindowNode node ? Handle(node, token, code, first, second, previousEvent) : previousEvent(token, code, first, second);
        _tree.InputHooks.Handle = (token, code, first, second) => _tree.Node(token) is MapListWindowNode node ? Handle(node, token, code, first, second, previousInput) : previousInput(token, code, first, second);
    }

    /// <summary>창이 떠 있는지다. 위에 다른 창이 겹쳐 있어도 참이다.</summary>
    public bool IsOpen => _open != 0 && _tree.Node(_open) is MapListWindowNode node && (node.Flags & 0x10000) == 0;

    /// <summary>떠 있는 창을 닫는다. 없으면 아무것도 하지 않는다.</summary>
    /// <returns>닫았으면 참이다.</returns>
    public bool Close()
    {
        if (!IsOpen) return false;
        _tree.Lifetime.Kill(_open); _open = 0; _changed(); return true;
    }

    /// <summary>새 자식 노드를 창 소유자에 등록한다.</summary>
    /// <param name="node">아직 만들지 않은 노드다.</param>
    private uint Allocate(GumpCreateNode node) { uint token = _tree.AllocateNode(node); _windows.TrackChild(token); return token; }

    /// <summary>같은 가상 부착이다.</summary>
    private void Attach(uint token, float x, float y, uint parent) => _tree.TreeHooks.Attach!(token, x, y, parent, 0);

    /// <summary>기본 노드를 준다.</summary>
    private GumpCreateNode Base(uint token) => _tree.Node(token) ?? throw new InvalidOperationException("맵 목록 창의 자식 노드 없음");

    /// <summary>문구나 행 글자를 게임 글꼴의 표시 바이트로 바꾼다.</summary>
    /// <param name="text">화면 글자다.</param>
    private static byte[] Bytes(string text) => ExtendedText.EncodeDisplayText(text);

    /// <summary>한 줄 글자를 만들어 크기를 맞춘다.</summary>
    /// <param name="text">화면 글자다.</param><param name="width">최대 너비다.</param><param name="font">게임 글꼴 번호다.</param>
    private uint Label(string text, float width, uint font)
    {
        uint token = Allocate(new TextGumpNode()); byte[] bytes = Bytes(text);
        _text.Single.Construct(token, (int)width, 20, 0, 0); _text.Single.AppendText(token, bytes, [2, font, _screen.Colors().Basic[7], 0, 0, 0, 1, 1], bytes.Length); _text.Single.Fit(token); return token;
    }

    /// <summary>움푹한 배경 상자를 만든다.</summary>
    private uint Box(float width, float height) { uint token = Allocate(new GumpBackgroundNode()); _tree.Backgrounds.Construct(token, width, height, 0x03e40000, 1, _menu.BackgroundType, 0); return token; }

    /// <summary>스크롤 막대의 화살표 버튼을 따로 만든다.</summary>
    /// <param name="direction">1은 오른쪽, 3은 왼쪽이다.</param>
    private uint Arrow(uint direction) => _text.SliderWidgets.ConstructArrow(Allocate(new ScrollGumpArrowNode()), 32, 20, direction, 0, _screen.Colors().Basic[0]);

    /// <summary>글자 크기에 맞춘 돌 버튼을 만든다. 짧은 글의 버튼도 누르기 쉽게 최소 너비를 둔다.</summary>
    /// <param name="text">버튼 글자다.</param>
    private uint Stone(string text)
    {
        uint token = Allocate(new StoneButtonGumpNode()); _tree.Stones.Construct(token, 70, 18, [.. Bytes(text), 0], _screen.Colors().Named[8].Index); _tree.Stones.FitToText(token);
        GumpCreateNode node = Base(token); node.BaseWidth = Math.Max(node.BaseWidth, 70); node.Width = node.BaseWidth; return token;
    }

    /// <summary>화살표 버튼을 켜거나 끈다. 꺼진 버튼은 흐리게 그리고 누를 수 없다.</summary>
    private void Enable(uint token, bool enabled)
    {
        var node = (ScrollGumpArrowNode)Base(token); var palette = _screen.Colors(); node.ButtonFlags = enabled ? node.ButtonFlags & ~ButtonDisabled : node.ButtonFlags | ButtonDisabled;
        node.TextContext[2] = enabled ? palette.Basic[7] : palette.Named.First(color => color.Red == 47 && color.Green == 24 && color.Blue == 17).Index; // 꺼진 색은 누를 수 없는 메뉴 줄과 같다.
    }

    /// <summary>창을 만들어 화면 가운데에 놓고 첫 페이지를 보인다. 크기와 버튼 자리는 닫을 때까지 바뀌지 않는다.</summary>
    /// <param name="context">행과 동작이다.</param>
    /// <returns>창 토큰이다.</returns>
    public uint Show(MapListWindowContext context)
    {
        ArgumentNullException.ThrowIfNull(context); Close();
        string Say(MapListText text) => MapListModel.Phrase(text, context.Language); // 이 언어의 문구다.
        int rows = MapListModel.PageRows(_tree.Create.ScreenHeight); float width = Math.Clamp(_tree.Create.ScreenWidth - 40, 240, 380), listHeight = rows * MapListModel.RowHeight, pagerY = 70 + listHeight + 9;
        var root = new MapListWindowNode { Context = context, Rows = rows }; uint token = Allocate(root);
        _menu.Decoration.Construct(token, width, listHeight + 154); root.Command = 68;
        uint title = Label(Say(MapListText.Title), width - 40, 3); Attach(title, (width - Base(title).BaseWidth) * .5f, 11, token);
        uint search = Label(Say(MapListText.Search), 120, 0); Attach(search, 20, 42 + (18 - Base(search).BaseHeight) * .5f, token);
        float entryX = 20 + Base(search).BaseWidth + 12; // 이름표 길이에 맞춰 검색 칸을 남은 너비로 채운다.
        root.Entry = _entries.AllocateEntry(); _entries.Entry.Construct(root.Entry, (int)(width - 24 - entryX), 18, Array.Empty<byte>(), 0, 0, _screen.Colors().Basic[5]);
        var entry = (TextEntryGumpNode)Base(root.Entry); entry.MaxLength = 0x29; entry.Multiline = 0; entry.ChangeNotice = 1; // 글자가 바뀐 것을 창이 받는다. 칸이 쓰지 않는 Page Up/Down과 Esc는 원래 부모 창으로 올라온다.
        Attach(root.Entry, entryX, 42, token); Attach(Box(entry.BaseWidth + 8, entry.BaseHeight + 4), entryX - 4, 40, token);
        uint box = Box(width - 36, listHeight + 4); Base(box).SecondaryDepth = uint.MaxValue; Attach(box, 18, 68, token); // 줄이 적은 페이지에서도 목록 자리가 그대로 보이게 한다.
        root.PreviousPage = Arrow(3); root.NextPage = Arrow(1); Attach(root.PreviousPage, width * .5f - 82, pagerY, token); Attach(root.NextPage, width * .5f + 50, pagerY, token);
        root.Create = Stone(Say(MapListText.Create)); root.Cancel = Stone(Say(MapListText.Cancel)); float first = Base(root.Create).BaseWidth, left = (width - first - Base(root.Cancel).BaseWidth - 15) * .5f;
        Attach(root.Create, left, pagerY + 32, token); Attach(root.Cancel, left + first + 15, pagerY + 32, token);
        Fill(root, token, 0);
        Attach(token, (_tree.Create.ScreenWidth - width) * .5f, (_tree.Create.ScreenHeight - root.BaseHeight) * .5f, _tree.Create.Entries[0]); _tree.Tree.AddDepth(token, unchecked((uint)-76)); _tree.Modal.SetModal(token, true);
        _open = token; _changed(); return token;
    }

    /// <summary>지금 검색어와 페이지로 목록, 페이지 숫자, 화살표를 다시 만든다. 창과 검색 칸은 그대로 둔다.</summary>
    private void Fill(MapListWindowNode root, uint token, int page)
    {
        root.View = MapListModel.View([.. root.Context.Maps.Select(map => map.Name)], root.Query, page, root.Rows); float width = root.BaseWidth - 40, height = root.Rows * MapListModel.RowHeight; // 표시 글이 아니라 파일 이름으로 찾는다.
        // 이전 페이지의 글과 목록을 닫는다.
        foreach (uint old in (uint[])[root.List, root.Empty, root.Pager]) if (old != 0) _tree.Lifetime.Kill(old);
        root.List = root.Empty = 0;
        if (root.View.Rows.Count != 0)
        {
            _ = _menus.Widgets.BeginVertical(0x40000);
            // 한 줄에 맵 하나다. 고른 맵은 원래 목록과 같은 명령으로 연다.
            foreach (int index in root.View.Rows) { SoloMapRow map = root.Context.Maps[index]; _menus.Controls.AddChecked(map.Checked, Encoding.Latin1.GetBytes(map.Label), FortSelection.ReadFort, root.Context.Store(map.Name), true, map.Enabled); }
            root.List = _menus.Menu.TakeCurrent(); var list = (MenuGumpNode)Base(root.List); list.MenuFlags &= ~CloseOnSelect; // 열 수 없는 맵을 눌러도 목록이 남게 한다.
            list.TargetWidth = list.ItemWidth = width; _menus.Menu.SetWidth(root.List, width); Attach(root.List, 20, 70, token); // 이름 길이와 관계없이 줄의 너비를 같게 한다.
        }
        else { root.Empty = Label(MapListModel.Phrase(MapListText.Empty, root.Context.Language), width, 0); Attach(root.Empty, 20 + (width - Base(root.Empty).BaseWidth) * .5f, 70 + height * .5f - 10, token); }

        root.Pager = Label($"{root.View.Page + 1} / {root.View.Pages}", 120, 0); Attach(root.Pager, (root.BaseWidth - Base(root.Pager).BaseWidth) * .5f, 79 + height + (20 - Base(root.Pager).BaseHeight) * .5f, token);
        Enable(root.PreviousPage, root.View.Page > 0); Enable(root.NextPage, root.View.Page + 1 < root.View.Pages); _changed();
    }

    /// <summary>버튼, 글자 변경, 페이지 키를 처리한다. 나머지는 창의 기본 동작에 맡긴다.</summary>
    /// <remarks>키를 뗀 사건은 구분해서, 한 번 누르면 한 페이지만 움직인다.</remarks>
    private uint Handle(MapListWindowNode root, uint token, uint raw, uint first, uint second, Func<uint, uint, uint, uint, uint> previous)
    {
        uint code = raw & (InputCode.Release | 0x03ffffff);
        bool Click(uint button) => code == Pressed && first == Base(button).Serial; // 그 버튼을 눌렀는지다.
        if (Click(root.Cancel) || code == Escape) { _tree.Lifetime.Kill(token); if (_open == token) _open = 0; _changed(); return 1; }
        if (Click(root.Create)) { root.Context.CreateMap(); return 1; }
        if (Click(root.PreviousPage) || code == PageUp) { if (root.View.Page > 0) Fill(root, token, root.View.Page - 1); return 1; }
        if (Click(root.NextPage) || code == PageDown) { if (root.View.Page + 1 < root.View.Pages) Fill(root, token, root.View.Page + 1); return 1; }
        if (code == Changed)
        {
            string text = _entries.ReadEntryText(root.Entry);
            if (text != root.Query) { root.Query = text; Fill(root, token, 0); } // 커서만 움직인 통지에서는 목록을 다시 만들지 않는다.
            return 1;
        }

        return code == Enter ? 1 : previous(token, raw, first, second); // Enter로는 아무것도 열지 않는다.
    }
}
