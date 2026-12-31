using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;

namespace Netstorm.Client.Host; // 실제 메뉴 트리와 입력 큐를 공유하는 HTML 창 소유 영역이다.

/// <summary>HTML 부모·돌 버튼의 실제 공통 등록, 입력, 모달 및 자식 우선 수명을 소유한다.
/// 본문과 전체 배치·파서는 별도 장치이며 설치 전 해당 경로에서 명시 오류를 낸다.
/// 근거: cpppj/src/client/RawMenuHtml.inc의 BindHtml·AllocateHtml·CloseHtml.</summary>
public sealed class HostHtmlWindows
{
    /// <summary>메인 메뉴와 같은 공통 트리.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>할당되었으나 아직 반환되지 않은 HTML 부모와 직접 할당 자식.</summary>
    private readonly HashSet<uint> _owned = [];
    /// <summary>완전 생성된 HTML 부모. 부분 생성 시 소멸자에서 창 개수를 감소시키지 않는다.</summary>
    private readonly HashSet<uint> _constructed = [];
    /// <summary>실제 HTML 파생 처리기가 쓰는 현재 선택 장치.</summary>
    private readonly HtmlWindowGumpHooks _hooks;
    /// <summary>연결된 HTML 전체 가상 배치 처리기.</summary>
    private HtmlWindowFit? _fit;
    /// <summary>전체 창 배치와 같은 메뉴 스택을 연결할 현재 경계.</summary>
    private HtmlWindowFitHooks? _fitHooks;
    /// <summary>현재 HTML 문맥이 빌리는 지도 뷰다. 같은 소유자의 후속 부착도 현재 공급자를 읽는다.</summary>
    private Func<ScreenRect>? _fitMapView;
    /// <summary>부분 생성된 controlled 메뉴를 정리할 실제 스택.</summary>
    private MenuGump? _menus;
    /// <summary>같은 실제 부모의 링크와 파서 전역을 소유하는 장치.</summary>
    private HtmlWindowTextParser? _parser;
    /// <summary>클라이언트 수명의 현재 HTML 창 전역.</summary>
    public HtmlWindowGumpState State { get; } = new();
    /// <summary>같은 실제 등록/입력/소멸 장치를 쓰는 HTML 부모 처리기.</summary>
    public HtmlWindowGump Window { get; }
    /// <summary>연결된 파서. 실제 설정·명령 경계를 설치하기 전에는 null이다.</summary>
    public HtmlWindowTextParser? Parser => _parser;

    /// <summary>메뉴 트리와 실제 큐·벽 시각·링크 실행 경계를 연결한다.</summary>
    /// <param name="menu">같은 공통 트리와 실제 자산을 소유하는 메인 메뉴.</param>
    /// <param name="queue">명령 사건을 받는 실제 입력 큐.</param>
    /// <param name="wallSeconds">현재 단조 벽 시각.</param>
    /// <param name="link">죽음 표시 직후 링크 주소를 소비하는 현재 처리기.</param>
    public HostHtmlWindows(HostMainMenu menu, InputQueue queue, Func<double> wallSeconds, Action<uint> link)
    {
        ArgumentNullException.ThrowIfNull(menu); ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(wallSeconds); ArgumentNullException.ThrowIfNull(link);
        _tree = menu.Tree;
        _hooks = new HtmlWindowGumpHooks
        {
            Node = token => _owned.Contains(token) ? _tree.Node(token) as HtmlWindowGumpNode : null,
            Base = _tree.Node, Button = token => _tree.Node(token) as ButtonGumpNode,
            ConstructDecoration = token => menu.Decoration.Construct(token, 0, 0),
            DestructBase = _tree.Lifetime.DestructBase, Push = _tree.Tree.Push, Kill = _tree.Lifetime.Kill,
            Allocate = AllocateChild,
            ConstructButton = (token, label) => _tree.Stones.Construct(token, 0, 0, Encoding.Latin1.GetBytes(label + '\0')),
            Attach = (token, x, y, parent, mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode),
            Reference = _tree.Reference, WallSeconds = wallSeconds,
            Queue = (code, first, second) => { Submitted?.Invoke(code, first, second); queue.Push(code, unchecked((int)first), unchecked((int)second)); },
            Link = link, BaseHandle = _tree.EventHooks.Handle,
            Release = token => _tree.LifetimeHooks.Release!(token)
        };
        Window = new HtmlWindowGump(State, _hooks);
        HtmlWindowGump.BindHtmlWindow(_tree.EventHooks, _tree.InputHooks, _tree.FrameHooks, _tree.LifetimeHooks,
            token => _constructed.Contains(token) ? Window : null);
        Action<uint> release = _tree.LifetimeHooks.Release!;
        _tree.LifetimeHooks.Release = token => { release(token); _parser?.Forget(token); _owned.Remove(token); _constructed.Remove(token); };
    }

    /// <summary>창의 단추가 입력 큐에 명령을 넣는 순간을 알려 준다. 대본 명령에서 직접 만든 사건과 구별할 때 쓴다.</summary>
    /// <remarks>2026-12-19 2.289에서 Reset All 확정이 확인 창 단추에서 온 것인지 판정하려고 추가했다.</remarks>
    public Action<uint, uint, uint>? Submitted { get; set; }

    /// <summary>같은 시작 설정, HTML 전역 및 실제 명령 큐 경계로 창의 두 번 파서와 링크 수명을 연결한다.</summary>
    /// <param name="startup">현재 Client와 공유하는 설정 소유자.</param>
    /// <param name="command">파서가 만난 원시 스크립트 명령을 현재 큐에 넣는 처리기.</param>
    public void BindParser(HostStartupScene startup, Action<string> command)
    {
        ArgumentNullException.ThrowIfNull(startup); ArgumentNullException.ThrowIfNull(command);
        if (_parser is not null) throw new InvalidOperationException("HTML 파서가 이미 연결되었다");
        // 실제 제품 파서는 한글·일본어 표시 시퀀스를 네 바이트 단위로 보존한다.
        var globals = new HtmlTextParserGlobals { ExtendedText = true };
        var hooks = new HtmlTextParserHooks { Command = (_, raw) => command(raw) };
        HtmlConditionEffect.BindHtmlConditionConfig(hooks, startup.Configuration);
        HtmlTextParser.BindHtmlPictureText(hooks, repairManaPictures: true); HtmlTextParser.BindHtmlBackground(hooks, globals);
        _parser = new HtmlWindowTextParser(token => _constructed.Contains(token) ? _tree.Node(token) as HtmlWindowGumpNode : null, globals, hooks);
    }

    /// <summary>원본 크기별 HTML 소유 버튼 또는 본문 노드를 실제 공통 저장소에 할당한다.</summary>
    private uint AllocateChild(int size)
    {
        GumpCreateNode node = size switch
        {
            0x170 => new StoneButtonGumpNode(),
            0xd8 => new ScrollingTextGumpNode(),
            _ => throw new ArgumentOutOfRangeException(nameof(size), "HTML 자식 원본 크기 미지원")
        };
        uint token = _tree.AllocateNode(node); _owned.Add(token); return token;
    }

    /// <summary>본문 소유자가 공통 트리에 직접 할당한 미부착 자식도 HTML 정리에 포함한다.</summary>
    /// <param name="token">현재 공통 저장소의 새 자식 토큰.</param>
    public void TrackChild(uint token)
    {
        if (token == 0 || _tree.Node(token) is null) throw new ArgumentException("HTML 소유 새 자식 토큰 필요", nameof(token));
        if (_tree.NodeOwner(token) is { } owner && !ReferenceEquals(owner, this)) return;
        if (!_owned.Add(token)) throw new ArgumentException("HTML 소유 새 자식 토큰 필요", nameof(token));
    }

    /// <summary>실제 다중 줄 생성·파싱과 스크롤 소유자를 연결한다. 각 콜백은 같은 공통 저장소를 사용해야 한다.</summary>
    public void BindBody(Action<uint> construct, Action<uint, string> parse, Action<uint, int> scrollable)
    {
        ArgumentNullException.ThrowIfNull(construct); ArgumentNullException.ThrowIfNull(parse); ArgumentNullException.ThrowIfNull(scrollable);
        _hooks.ConstructBody = construct; _hooks.ParseBody = parse; _hooks.Scrollable = scrollable;
    }

    /// <summary>실제 화면·뷰와 같은 본문/버튼을 HTML 전체 가상 부착에 연결한다.</summary>
    /// <param name="text">같은 창 소유자의 다중 줄 장치.</param>
    /// <param name="screen">현재 논리 화면.</param>
    /// <param name="mapView">현재 맵 또는 메뉴의 논리 뷰. 호출 때마다 다시 읽는다.</param>
    public void BindFit(HostHtmlText text, Screen screen, Func<ScreenRect> mapView)
    {
        ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(mapView);
        if (_fit is not null) throw new InvalidOperationException("HTML 전체 배치가 이미 연결되었다");
        if (!text.BelongsTo(this)) throw new ArgumentException("다른 HTML 소유자의 본문", nameof(text));
        _fitMapView = mapView;
        // 설치된 지도 영역을 바탕으로 화면 맞춤에 쓰는 원본 전역 값을 돌려준다.
        uint Read(uint address)
        {
            ScreenRect view = (_fitMapView ?? throw new InvalidOperationException("HTML 현재 지도 영역 미설치"))();
            return address switch
            {
                0x531860 or 0x5c78f0 => unchecked((uint)screen.Width),
                0x531864 or 0x5c78f4 => unchecked((uint)screen.Height),
                0x5ca9b4 => unchecked((uint)(view.Right - view.Left)),
                0x5ca9cc => unchecked((uint)view.Left), 0x5ca9d0 => unchecked((uint)view.Top),
                0x5ca9d4 => unchecked((uint)view.Right), 0x5ca9d8 => unchecked((uint)view.Bottom),
                _ => throw new ArgumentOutOfRangeException(nameof(address), "HTML 배치 화면 전역 미연결")
            };
        }
        var hooks = new HtmlWindowFitHooks
        {
            Node = token => _constructed.Contains(token) ? _tree.Node(token) as HtmlWindowGumpNode : null,
            Base = _tree.Node, Attach = (token, x, y, parent, mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode),
            Reference = _tree.Reference, Read = Read
        };
        HtmlWindowFit.BindHtmlWindowFitDevices(hooks, _tree.Stones, _tree.Tree, text.Text, text.Widgets);
        _fitHooks = hooks;
        _fit = new HtmlWindowFit(hooks);
        HtmlWindowFit.BindHtmlWindowFit(_tree.TreeHooks, token => _constructed.Contains(token) ? _fit : null);
    }

    /// <summary>LoadingHtmlContext처럼 현재 지도 문맥을 교체한다. 이미 만든 창의 후속 부착도 같은 현재 영역을 읽는다.</summary>
    public void SetMapView(Func<ScreenRect> mapView)
    {
        ArgumentNullException.ThrowIfNull(mapView);
        if (_fit is null) throw new InvalidOperationException("HTML 실제 배치 미설치");
        _fitMapView = mapView;
    }

    /// <summary>HTML 열 배치와 실패 중인 메뉴 정리가 같은 controlled 메뉴 스택을 사용하게 한다.</summary>
    public void BindMenus(MenuGump menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (_fitHooks is null || _menus is not null) throw new InvalidOperationException("HTML 배치 선행 또는 메뉴 중복 연결 오류");
        _menus = menu; HtmlWindowFit.BindHtmlWindowFitMenus(_fitHooks, menu);
    }

    /// <summary>같은 공통 트리에 HTML 파생 부모를 생성하고 토큰을 돌려준다.</summary>
    /// <param name="width">원본 요청 폭.</param><param name="height">원본 요청 높이.</param>
    public uint Create(uint width, uint height)
    {
        uint token = _tree.AllocateNode(new HtmlWindowGumpNode()); _owned.Add(token);
        uint result = Window.Construct(token, width, height); _constructed.Add(token); return result;
    }

    /// <summary>아직 닫기를 예약하지 않은 HTML 안내 창이 있는지 조회한다. 팝업 메뉴 열은 세지 않는다.</summary>
    /// <remarks>2026-12-25 DN 2.466에서 게임 중 ESC가 닫을 창이 있는지 보려고 추가했다.</remarks>
    public bool AnyOpen
    {
        get
        {
            // 등록표에서 이 소유자가 만든 창만 본다.
            foreach (uint token in _tree.Create.Entries)
                if (token != 0 && _constructed.Contains(token) && _tree.Node(token) is HtmlWindowGumpNode node && (node.Flags & 0x10000) == 0) return true;
            return false;
        }
    }

    /// <summary>안내 창만 닫을 때 남길 창인지 본다. 남길 창의 자식도 함께 남는다. 없으면 모두 닫는다.</summary>
    /// <remarks>맵 목록 창 위의 안내를 닫아도 목록이 남게 하는 데 쓴다. 2027-01-01 2.522에서 추가했다.</remarks>
    public Func<GumpCreateNode, bool>? KeepOnBlank { get; set; }

    /// <summary>노드나 그 조상이 남길 창인지다.</summary>
    /// <param name="token">볼 노드다.</param>
    private bool Kept(uint token)
    {
        // 부모를 따라 올라가며 남길 창을 찾는다.
        for (int depth = 0; token != 0 && depth < 64 && _tree.Node(token) is { } node; token = node.Parent, depth++) if (KeepOnBlank!(node)) return true;
        return false;
    }

    /// <summary>소유한 등록 노드에 삭제를 예약한다. 실제 반납은 공통 Cleanup 단계에 맡긴다.</summary>
    /// <param name="blank">안내를 닫는 <c>Tell Blank</c>와 Esc이면 참이다. 이때만 <see cref="KeepOnBlank"/>의 창을 남긴다.</param>
    public void RequestCloseAll(bool blank = false)
    {
        // 메타 처리 중 부착하지 못한 소유 메뉴를 먼저 스택에서 제거한다.
        while (_menus is not null && _menus.Current() is uint currentMenu && currentMenu != 0 && _owned.Contains(currentMenu)) _menus.TakeCurrent();
        // 먼저 공통 등록표 순서로 살아 있는 소유 루트와 미부착 자식을 삭제한다.
        foreach (uint token in _tree.Create.Entries.ToArray())
            if (token != 0 && _owned.Contains(token) && _tree.Node(token) is { } node && (node.Flags & 0x10000) == 0 && !(blank && KeepOnBlank is not null && Kept(token)))
                _tree.Lifetime.Kill(token);
    }

    /// <summary>등록된 소유 노드의 삭제와 공통 Cleanup을 수행하고 부분 생성 객체도 반환한다.</summary>
    public void CloseAll()
    {
        RequestCloseAll();
        _tree.Lifetime.Cleanup();
        // 기본 생성 전에 실패한 객체만 남을 수 있다. 생성된 미등록 객체는 조용히 버리지 않는다.
        foreach (uint token in _owned.ToArray())
        {
            if (_tree.Create.Entries.Contains(token)) throw new InvalidOperationException("HTML 정리 후 등록 노드 잔류");
            _tree.ReleaseUnregistered(token); _parser?.Forget(token); _owned.Remove(token); _constructed.Remove(token);
        }
    }
}
