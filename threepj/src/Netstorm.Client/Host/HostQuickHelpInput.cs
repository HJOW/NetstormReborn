using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

namespace Netstorm.Client.Host; // 전용 도움말의 원본 모달·이력·입력을 실제 공통 트리에 연결한다.

/// <summary>도움말 입력이 빌리는 현재 TYPE·문자열·명령 경계다.</summary>
public sealed class HostQuickHelpInputDevices
{
    /// <summary>현재 TYPE 번호의 원본 이름이다.</summary>
    public required Func<uint, string> TypeName { get; init; }
    /// <summary>현재 언어의 원본 표시 바이트 번역이다.</summary>
    public required Func<string, string> Translate { get; init; }
    /// <summary>현재 정적·스크립트·링크 토큰의 실제 문자열이다.</summary>
    public required Func<uint, string> Text { get; init; }
    /// <summary>현재 TYPE 이름의 signed 번호이며 미등록이면 음수다.</summary>
    public required Func<string, int> Lookup { get; init; }
    /// <summary>실제 도움말 내부 링크를 분배한다.</summary>
    public required Action<string> Link { get; init; }
    /// <summary>선택된 실제 기술의 학습 요청이다.</summary>
    public required Action<uint> Learn { get; init; }
    /// <summary>이전 팝업 복귀의 실제 원시 명령 큐다.</summary>
    public required Action<uint, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>> Queue { get; init; }
    /// <summary>현재 일반 전투 모드다.</summary>
    public required Func<bool> Battle { get; init; }
    /// <summary>현재 챌린지 모드다.</summary>
    public required Func<bool> Challenge { get; init; }
    /// <summary>현재 스크립트 복귀 이름이다.</summary>
    public required Func<string> ScriptName { get; init; }
    /// <summary>기존 메뉴 모달의 현재 serial이며 없으면 0이다.</summary>
    public required Func<uint> AlternateSerial { get; init; }
    /// <summary>실제 UI 구조 변경을 화면에 알린다.</summary>
    public required Action Changed { get; init; }
}

/// <summary>QuickHelp 원본 열기·요청·이력과 창 입력을 같은 실제 트리에 결합한다.</summary>
public sealed class HostQuickHelpInput
{
    /// <summary>현재 메뉴와 공통 Gump 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>기존 팝업과 serial 조회를 소유한다.</summary>
    private readonly HostHtmlMenus _menus;
    /// <summary>현재 도움말 창 본체다.</summary>
    private readonly HostQuickHelpWindow _window;
    /// <summary>현재 도움말 창 노드의 실제 소유자다.</summary>
    private readonly HostQuickHelpNodes _nodes;
    /// <summary>현재 본문 스크롤 장치다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>현재 논리 화면 크기다.</summary>
    private readonly Screen _screen;
    /// <summary>도달한 TYPE·파일·링크와 명령 효과다.</summary>
    private readonly HostQuickHelpInputDevices _devices;
    /// <summary>도움말과 다른 팝업이 공유하는 마지막 명령이다.</summary>
    private readonly QuickHelpPopupState _popup;
    /// <summary>기존 파생 처리기를 덮어쓰지 않고 기본 입력에 위임한다.</summary>
    private readonly Func<uint, uint, uint, uint, uint> _previousEvent;
    /// <summary>현재 도움말의 주제 이력이다.</summary>
    public QuickHelpHistory History { get; } = new();

    /// <summary>같은 현재 창과 공통 입력 트리를 연결한다.</summary>
    /// <param name="menus">현재 공통 메뉴다.</param>
    /// <param name="window">같은 트리의 전용 도움말 창이다.</param>
    /// <param name="nodes">같은 창의 실제 노드 소유자다.</param>
    /// <param name="text">같은 트리의 다중 줄 장치다.</param>
    /// <param name="screen">현재 논리 화면이다.</param>
    /// <param name="popup">현재 Client의 공용 팝업 상태다.</param>
    /// <param name="devices">현재 Client가 공급하는 실제 입력 효과다.</param>
    public HostQuickHelpInput(HostHtmlMenus menus, HostQuickHelpWindow window, HostQuickHelpNodes nodes,
        HostHtmlText text, Screen screen, QuickHelpPopupState popup, HostQuickHelpInputDevices devices)
    {
        ArgumentNullException.ThrowIfNull(menus); ArgumentNullException.ThrowIfNull(window); ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(popup); ArgumentNullException.ThrowIfNull(devices);
        _tree = menus.Tree;
        if (!ReferenceEquals(_tree, nodes.Tree) || !ReferenceEquals(_tree, text.Tree) || !ReferenceEquals(_tree, window.Tree))
            throw new ArgumentException("도움말 입력의 공통 트리 불일치");
        _menus = menus; _window = window; _nodes = nodes; _text = text; _screen = screen; _popup = popup; _devices = devices;
        _previousEvent = _tree.EventHooks.Handle ?? throw new InvalidOperationException("도움말 기본 Gump 입력 미연결");
        QuickHelpControl.BindQuickHelpWindow(_tree.EventHooks, _tree.InputHooks, History, popup,
            token => nodes.Owns(token) ? _tree.Node(token) as QuickHelpWindowNode : null, BuildEvents);
    }

    /// <summary>현재 소유된 전용 창과 같은 실제 노드를 조회한다.</summary>
    /// <param name="token">조회할 창 토큰이다.</param>
    /// <returns>현재 살아 있는 전용 창 노드다.</returns>
    private QuickHelpContentNode Node(uint token)
    {
        if (!_nodes.Owns(token) || _tree.Node(token) is not QuickHelpContentNode node || (node.Flags & 0x10000u) != 0)
            throw new ArgumentOutOfRangeException(nameof(token), "도움말 입력의 현재 창 없음");
        return node;
    }

    /// <summary>현재 창의 다중 줄 자식을 재조회한다.</summary>
    /// <param name="token">현재 전용 창 토큰이다.</param>
    /// <returns>살아 있는 실제 다중 줄 토큰이다.</returns>
    private uint TextNode(uint token)
    {
        var body = _tree.Node(Node(token).Body) as HtmlBodyGumpNode ?? throw new InvalidOperationException("도움말 스크롤의 실제 본문 없음");
        if (body.Text == 0 || _tree.Node(body.Text) is not ScrollingTextGumpNode) throw new InvalidOperationException("도움말 스크롤의 실제 다중 줄 없음");
        return body.Text;
    }

    /// <summary>같은 창의 원본 주제 조회·이력·표시·재부착을 수행한다.</summary>
    /// <param name="token">현재 창 토큰이다.</param>
    /// <param name="type">직접 선택한 TYPE이며 0은 주제 조회다.</param>
    /// <param name="topic">현재 원본 주제 문자열이다.</param>
    private void Request(uint token, uint type, string topic)
    {
        var hooks = new QuickHelpRequestHooks
        {
            Lookup = _devices.Lookup,
            Print = (pattern, value) =>
            {
                int position = pattern.IndexOf("%s", StringComparison.Ordinal);
                if (position < 0) throw new ArgumentException("도움말 TYPE 조회 서식 오류", nameof(pattern));
                return pattern[..position] + value + pattern[(position + 2)..];
            },
            History = History.Push, Show = (number, value) => _window.Show(token, number, value), Push = () => _tree.Tree.Push(token),
            Attach = (x, y, parent, mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode),
        };
        new QuickHelpRequest(Node(token), hooks).Open(type, topic);
    }

    /// <summary>현재 창의 좌표·본문·이력·명령을 원본 입력 본체에 공급한다.</summary>
    /// <param name="token">현재 전용 창 토큰이다.</param>
    /// <returns>같은 창과 Client 장치의 실제 입력 갈고리다.</returns>
    private QuickHelpEventHooks BuildEvents(uint token)
    {
        var hooks = new QuickHelpEventHooks
        {
            Node = _tree.Node, TypeName = _devices.TypeName, Translate = _devices.Translate, Text = _devices.Text,
            Request = (type, topic) => Request(token, type, topic),
            PageHeight = () => (_tree.Node(TextNode(token)) ?? throw new InvalidOperationException("도움말 현재 다중 줄 없음")).BaseHeight,
            Scroll = delta => _text.Text.RequestRelativeScroll(TextNode(token), delta), Link = _devices.Link, Learn = _devices.Learn, Queue = _devices.Queue,
            Base = input => _previousEvent(token, input.Code, unchecked((uint)input.X), unchecked((uint)input.Y)),
        };
        QuickHelpControl.BindQuickHelpDevices(hooks, token, _tree.Collection, _tree.Lifetime);
        hooks.Kill = () => { _tree.Lifetime.Kill(token); _devices.Changed(); };
        return hooks;
    }

    /// <summary>현재 모달 관문을 거쳐 같은 전용 도움말 창을 열거나 재사용한다.</summary>
    /// <param name="topic">TYPE 번호 또는 현재 문자열 토큰이다.</param>
    /// <param name="mode">0은 요청, 비영은 도움말 입력이다.</param>
    /// <param name="learnType">0이면 일반 창이며 비영이면 기술 선택 창이다.</param>
    /// <returns>현재 열리거나 재사용된 창 토큰이며 관문 차단 시 기존 조회값이다.</returns>
    public uint Open(uint topic, int mode, uint learnType)
    {
        _window.State.Battle = _devices.Battle(); _window.State.Challenge = _devices.Challenge(); _window.State.ScriptName = _devices.ScriptName();
        var state = new QuickHelpOpenState { HelpId = _window.State.Id, AlternateId = _devices.AlternateSerial(), Root = _tree.Create.Entries[0], AreaLeft = 0, AreaWidth = _screen.Width };
        var hooks = new QuickHelpOpenHooks
        {
            ClosePopups = () => _menus.RequestClosePopups(_devices.Changed), Lookup = _menus.ReferenceLiveSerial,
            NoModal = () => _tree.LifeState.CurrentDialog == 0, CurrentModal = () => _tree.LifeState.CurrentDialog,
            Construct = _window.Construct, Node = _tree.Node,
            Attach = (token, x, y, parent, flags) => _tree.TreeHooks.Attach!(token, x, y, parent, flags),
            AddDepth = _tree.Tree.AddDepth, Modal = (token, enabled) => _tree.Modal.SetModal(token, enabled != 0),
            Handle = (token, code, first, second) => (_tree.EventHooks.Handle ?? throw new InvalidOperationException("도움말 실제 입력 미연결"))(token, code, first, second),
        };
        return QuickHelpControl.OpenQuickHelpWindow(state, hooks, topic, mode, learnType);
    }
}
