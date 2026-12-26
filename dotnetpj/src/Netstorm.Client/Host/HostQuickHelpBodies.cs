using Netstorm.Client.Display;
using Netstorm.Client.Gump;

namespace Netstorm.Client.Host; // 전용 도움말 본문이 공통 트리와 독립된 소유 수명을 사용한다.

/// <summary>원본 QuickHelp의 HTML 부모와 다중 줄 자식을 같은 실제 Gump 트리에 연결한다.</summary>
public sealed class HostQuickHelpBodies
{
    /// <summary>다른 창과 공유하는 실제 Gump 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>같은 본문 트리인지 검사할 때만 공통 소유자를 빌린다.</summary>
    internal GumpButtonTree Tree => _tree;
    /// <summary>현재 화면 크기와 색을 읽는 같은 본문 전역이다.</summary>
    private readonly HtmlBodyGumpState _state;
    /// <summary>생성 시점의 실제 화면 크기와 팔레트를 제공한다.</summary>
    private readonly Screen _screen;
    /// <summary>현재 본문 생성·표시·부착을 수행하는 원본 본체다.</summary>
    private readonly HtmlBodyGump _body;
    /// <summary>같은 소유 본문의 원본 파서 입구를 도움말 해석기가 빌린다.</summary>
    internal HtmlBodyGump Body => _body;

    /// <summary>공통 트리와 같은 다중 줄 장치를 빌리고 본문 가상 부착을 연결한다.</summary>
    /// <param name="menu">실제 공통 트리를 소유하는 메뉴다.</param>
    /// <param name="windows">다중 줄 장치가 사용하는 실제 HTML 창 소유자다.</param>
    /// <param name="text">같은 트리의 다중 줄·스크롤 작성기다.</param>
    /// <param name="screen">현재 실제 화면 크기와 팔레트다.</param>
    public HostQuickHelpBodies(HostMainMenu menu, HostHtmlWindows windows, HostHtmlText text, Screen screen)
    {
        ArgumentNullException.ThrowIfNull(menu); ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(screen);
        if (!text.BelongsTo(windows) || !ReferenceEquals(menu.Tree, text.Tree)) throw new ArgumentException("도움말 본문의 공통 트리/텍스트 불일치");
        _tree = menu.Tree; _screen = screen; _state = new() { ScreenWidth = screen.Width, ScreenHeight = screen.Height, Color = BodyColor(screen) };
        var hooks = new HtmlBodyGumpHooks
        {
            Node = token => Owns(token) ? _tree.Node(token) as HtmlBodyGumpNode : null,
            Base = _tree.Node, Allocate = Allocate,
            Push = _tree.Tree.Push, Attach = (token, x, y, parent, mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode),
        };
        HtmlBodyGump.BindHtmlBodyGumpDevices(hooks, _tree.Factory, _tree.Tree, _tree.Lifetime, text.Widgets, text.Text, text.Parser);
        _body = new HtmlBodyGump(_state, hooks);
        HtmlBodyGump.BindHtmlBodyGump(_tree.TreeHooks, token => Owns(token) && _tree.Node(token) is HtmlBodyGumpNode ? _body : null);
    }

    /// <summary>도움말 본문의 기본 글자색을 구한다. 그림 아래 정보 칸과 같은 설명 색(219,213,203)이다.</summary>
    /// <param name="screen">현재 팔레트를 가진 실제 화면이다.</param>
    /// <returns>현재 팔레트의 설명 기본색 번호다.</returns>
    /// <remarks>근거: cpppj RawMenuControls::SetPalette는 helpState.color와 bodyState.color에 같은 색 번호를 넣는다. 앞서 흰색을 써서 본문만 밝게 보이던 차이를 고쳤다. (2026-12-26 2.477)</remarks>
    internal static uint BodyColor(Screen screen) => screen.FindColor(219, 213, 203);

    /// <summary>실제 공통 소유 표에서 이 도움말의 노드인지 확인한다.</summary>
    /// <param name="token">조회할 공통 노드 토큰이다.</param>
    /// <returns>이 소유자의 현재 노드면 참이다.</returns>
    public bool Owns(uint token) => ReferenceEquals(_tree.NodeOwner(token), this);

    /// <summary>본문과 다중 줄에 필요한 원본 크기의 노드만 같은 공통 저장소에 할당한다.</summary>
    /// <param name="bytes">원본 객체의 크기다.</param>
    /// <returns>같은 소유 표에 등록된 새 토큰이다.</returns>
    private uint Allocate(int bytes) => _tree.WithNodeOwner(this, () => _tree.AllocateNode(bytes switch
    {
        0x40a4 => new HtmlBodyGumpNode(), 0xd8 => new ScrollingTextGumpNode(),
        _ => throw new ArgumentOutOfRangeException(nameof(bytes), "도움말 본문 노드 크기 오류")
    }));

    /// <summary>현재 화면 크기의 실제 HTML 본문을 만들고 같은 토큰을 반환한다.</summary>
    /// <returns>생성된 본문 토큰이다.</returns>
    public uint Create()
    {
        _state.ScreenWidth = _screen.Width; _state.ScreenHeight = _screen.Height; _state.Color = BodyColor(_screen);
        return _tree.WithNodeOwner(this, () => _body.Construct(Allocate(0x40a4)));
    }

    /// <summary>실제 본문 문자열을 같은 다중 줄·스크롤 자식으로 출력한다.</summary>
    /// <param name="token">이 소유자가 만든 본문 토큰이다.</param>
    /// <param name="text">원본 표시 바이트 문자열이다.</param>
    public void SetText(uint token, string text) => _tree.WithNodeOwner(this, () => { _body.SetText(token, text); return 0; });

    /// <summary>현재 가상 부착 경로로 본문을 실제 부모에 붙인다.</summary>
    /// <param name="token">이 소유자가 만든 본문 토큰이다.</param>
    /// <param name="x">부모 기준 가로 위치다.</param>
    /// <param name="y">부모 기준 세로 위치다.</param>
    /// <param name="parent">붙일 실제 부모 토큰이다.</param>
    public void Attach(uint token, float x, float y, uint parent)
    {
        if (!Owns(token) || _tree.Node(token) is not HtmlBodyGumpNode) throw new ArgumentException("도움말 본문의 현재 소유 토큰 필요", nameof(token));
        _tree.TreeHooks.Attach!(token, x, y, parent, 0);
    }

    /// <summary>이 소유자의 등록 노드와 미등록 부분 생성 노드를 같은 공통 수명으로 반납한다.</summary>
    public void CloseAll()
    {
        // 자식 우선 삭제와 지연 정리는 공통 Gump 수명에 맡긴다.
        foreach (uint token in _tree.OwnedNodes(this))
            if (_tree.Create.Entries.Contains(token) && _tree.Node(token) is { } node && (node.Flags & 0x10000u) == 0) _tree.Lifetime.Kill(token);
        _tree.Lifetime.Cleanup();
        // 생성 도중 등록되기 전에 실패한 노드만 별도로 반환한다.
        foreach (uint token in _tree.OwnedNodes(this))
        {
            if (_tree.Create.Entries.Contains(token)) throw new InvalidOperationException("도움말 본문 등록 노드 잔류");
            _tree.ReleaseUnregistered(token);
        }
    }
}
