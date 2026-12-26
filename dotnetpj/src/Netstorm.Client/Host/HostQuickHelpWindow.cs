using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

namespace Netstorm.Client.Host; // 전용 QuickHelp 창의 원본 생성·배치를 공통 UI에 연결한다.

/// <summary>도움말 창의 실제 파일·번역·파서와 그림 경계다.</summary>
public sealed class HostQuickHelpWindowDevices
{
    /// <summary>현재 언어의 원본 표시 바이트를 번역한다.</summary>
    public required Func<string, string> Translate { get; init; }
    /// <summary>현재 설정의 도움말 파일 경로를 읽는다.</summary>
    public required Func<string, string> Config { get; init; }
    /// <summary>현재 본문의 설정 변수를 치환한다.</summary>
    public required Func<string, string> Substitute { get; init; }
    /// <summary>현재 실제 도움말 파일을 읽고 실패는 null로 반환한다.</summary>
    public required Func<string, string?> Load { get; init; }
    /// <summary>파일을 읽지 못한 원본 진단을 기록한다.</summary>
    public required Action<string> LoadError { get; init; }
    /// <summary>현재 스크립트 내부에서 열린 창인지 확인한다.</summary>
    public required Func<bool> Scripted { get; init; }
    /// <summary>실제 본문과 정보 창에 전용 HTML을 해석한다.</summary>
    public required Action<uint, uint, string, uint, uint> Render { get; init; }
    /// <summary>현재 TYPE의 도움말 그림 프레임을 조회한다.</summary>
    public required Func<uint, int?> HelpFrame { get; init; }
    /// <summary>실제 ImageGump 자산으로 그림 노드를 생성한다.</summary>
    public required Action<uint, uint, uint, uint> Picture { get; init; }
}

/// <summary>QuickHelpWindow 본체를 실제 공통 트리·본문·버튼·다중 줄에 연결한다.</summary>
public sealed class HostQuickHelpWindow
{
    /// <summary>입력 장치와 공유하는 현재 공통 트리다.</summary>
    internal GumpButtonTree Tree => _tree;
    /// <summary>창이 사용하는 실제 공통 Gump 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>창의 실제 파생 노드 소유자다.</summary>
    private readonly HostQuickHelpNodes _nodes;
    /// <summary>같은 저장소와 자식 장치로 실행하는 원본 전용 창 본체다.</summary>
    private readonly QuickHelpWindow _window;
    /// <summary>캐시·등록 serial과 HTML 정보 모드를 소유한다.</summary>
    public QuickHelpWindowState State { get; }

    /// <summary>같은 트리의 창·본문·표시 장치와 파일 경계를 연결한다.</summary>
    /// <param name="menu">공통 트리와 장식 자산의 실제 소유자다.</param>
    /// <param name="text">같은 트리의 다중 줄과 스크롤 장치다.</param>
    /// <param name="screen">현재 화면 팔레트다.</param>
    /// <param name="nodes">전용 창 노드 소유자다.</param>
    /// <param name="bodies">같은 트리의 실제 HTML 본문 소유자다.</param>
    /// <param name="popup">현재 도움말과 메뉴가 공유하는 팝업 상태다.</param>
    /// <param name="devices">실제 번역·파일·전용 파서·그림 효과다.</param>
    public HostQuickHelpWindow(HostMainMenu menu, HostHtmlText text, Screen screen, HostQuickHelpNodes nodes,
        HostQuickHelpBodies bodies, QuickHelpPopupState popup, HostQuickHelpWindowDevices devices)
    {
        ArgumentNullException.ThrowIfNull(menu); ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(nodes); ArgumentNullException.ThrowIfNull(bodies); ArgumentNullException.ThrowIfNull(popup); ArgumentNullException.ThrowIfNull(devices);
        if (!ReferenceEquals(menu.Tree, text.Tree) || !ReferenceEquals(menu.Tree, bodies.Tree) || !ReferenceEquals(nodes.Tree, menu.Tree))
            throw new ArgumentException("도움말 창의 공통 트리 불일치");
        _tree = menu.Tree; _nodes = nodes;
        // 그림·본문 칸의 테두리 질감은 바깥 틀과 같은 프레임 0이다. 근거: cpppj RawMenuControls.cpp의 helpState.backgroundFrame=0. 앞서 단추 질감(1)을 써서 테두리만 밝던 차이를 고쳤다. (2026-12-26 2.477)
        State = new() { BackgroundType = menu.BackgroundType, BackgroundFrame = 0, NoPictureA = 109, NoPictureB = 161,
            Color = screen.FindColor(219, 213, 203), ButtonUnused = screen.Colors().Named[9].Index };
        var hooks = new QuickHelpWindowHooks
        {
            Node = token => nodes.Owns(token) ? _tree.Node(token) as QuickHelpContentNode : null,
            Base = _tree.Node, Html = token => bodies.Owns(token) ? _tree.Node(token) as HtmlBodyGumpNode : null,
            Allocate = nodes.Allocate, Translate = devices.Translate, Config = devices.Config, Substitute = devices.Substitute,
            Load = devices.Load, LoadError = devices.LoadError, Scripted = devices.Scripted, NearestColor = screen.FindColor,
            ConstructDecoration = (token, width, height) => menu.Decoration.Construct(token, width, height),
            ConstructBackground = (token, width, height, flags, style, type, frame) => _tree.Backgrounds.Construct(token, width, height, flags, style, type, frame),
            ConstructButton = (token, width, height, label, unused, context) =>
            {
                if (context != 0) throw new ArgumentException("도움말 돌 버튼 문맥 토큰은 0이어야 한다", nameof(context));
                _tree.Stones.Construct(token, width, height, Encoding.Latin1.GetBytes(label + '\0'), unused);
            },
            FitButton = _tree.Stones.FitToText,
            ConstructInformation = (token, width, height, font, color) => text.Widgets.Construct(token, width, height, font, color),
            ConstructPicture = devices.Picture, Push = _tree.Tree.Push,
            Attach = (token, x, y, parent, mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode),
            Lines = token => text.Buffers.Binding((_tree.Node(token) as ScrollingTextGumpNode ?? throw new InvalidOperationException("도움말 정보 다중 줄 없음")).Buffer).State.LineCount,
            Render = devices.Render, HelpFrame = devices.HelpFrame,
        };
        QuickHelpWindow.BindQuickHelpWindowDevices(hooks, _tree.Factory, _tree.Tree, _tree.Lifetime, bodies.Body);
        hooks.BodyText = bodies.SetText;
        _window = new QuickHelpWindow(State, popup, hooks);
        QuickHelpWindow.BindQuickHelpWindow(_tree.TreeHooks, token => nodes.Owns(token) && _tree.Node(token) is QuickHelpContentNode ? _window : null);
    }

    /// <summary>같은 소유자 범위에서 원본 창과 실제 자식을 생성한다.</summary>
    /// <param name="learnType">0이면 일반 도움말이고 비영이면 해당 기술 선택 창이다.</param>
    /// <returns>등록된 전용 도움말 창 토큰이다.</returns>
    public uint Construct(uint learnType) => _tree.WithNodeOwner(_nodes, () => _window.Construct(_nodes.Allocate(0xd0), learnType));

    /// <summary>현재 전용 창에 원본 주제와 선택 TYPE의 실제 본문을 표시한다.</summary>
    /// <param name="token">현재 전용 창 토큰이다.</param>
    /// <param name="type">대상 TYPE이며 0은 일반 주제다.</param>
    /// <param name="topic">표시할 원본 주제 이름이다.</param>
    public void Show(uint token, uint type, string topic) => _tree.WithNodeOwner(_nodes, () => { _window.Show(token, type, topic); return 0; });

    /// <summary>언어가 바뀌면 이전 도움말 파일 캐시만 반납한다.</summary>
    public void InvalidateCache() => _window.InvalidateCache();

    /// <summary>현재 전용 창을 실제 부모에 붙이고 원본 자식 배치를 수행한다.</summary>
    /// <param name="token">현재 전용 창 토큰이다.</param>
    /// <param name="x">부모 기준 가로 위치다.</param>
    /// <param name="y">부모 기준 세로 위치다.</param>
    /// <param name="parent">같은 트리의 실제 부모다.</param>
    public void Attach(uint token, float x, float y, uint parent)
    {
        if (!_nodes.Owns(token) || _tree.Node(token) is not QuickHelpContentNode) throw new ArgumentException("도움말 창의 현재 소유 토큰 필요", nameof(token));
        _tree.TreeHooks.Attach!(token, x, y, parent, 0);
    }
}
