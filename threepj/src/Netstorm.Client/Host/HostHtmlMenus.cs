using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using System.Text;

namespace Netstorm.Client.Host; // HTML 창과 같은 실제 트리의 controlled 메뉴 열 소유 영역이다.

/// <summary>HTML 메타의 메뉴 열을 실제 글꼴·스타일·배경·공통 수명에 조립한다.
/// 근거: cpppj/src/client/RawMenuControls.cpp와 RawMenuHtml.inc.</summary>
public sealed class HostHtmlMenus
{
    /// <summary>메뉴와 창이 공유하는 실제 노드 저장소.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>메뉴와 파생 표시가 공유하는 실제 공통 트리다.</summary>
    public GumpButtonTree Tree => _tree;
    /// <summary>생성 전 실패와 미부착 메뉴도 추적하는 HTML 소유자.</summary>
    private readonly HostHtmlWindows _windows;
    /// <summary>객체 Form 종류를 공유하는 실제 메뉴 상태다.</summary>
    private readonly MenuGumpWidgetState _widgetState;
    /// <summary>현재 메뉴가 사용하는 실제 객체 Form 연결이다.</summary>
    private readonly MenuGumpWidgetHooks _widgetHooks;
    /// <summary>실제 controlled 스택과 인스턴스 수.</summary>
    public MenuGumpState State { get; } = new();
    /// <summary>현재 메뉴의 크기와 controlled 스택.</summary>
    public MenuGump Menu { get; }
    /// <summary>같은 실제 메뉴 생성 및 수명.</summary>
    public MenuGumpWidgets Widgets { get; }
    /// <summary>현재 열의 일반·체크 항목 작성기.</summary>
    public MenuGumpControls Controls { get; }
    /// <summary>가장 최근에 실제 루트에 부착한 메뉴 토큰이다.</summary>
    public uint Popup { get; private set; }
    /// <summary>현재 공통 등록표의 실제 루트 토큰이다.</summary>
    public uint MenuRoot => _tree.Create.Entries[0];
    /// <summary>공통 출력기가 같은 항목 측정 장치를 사용한다.</summary>
    internal MenuGumpLayout Layout { get; }
    /// <summary>한 번 연결한 실제 메뉴 입력 처리기.</summary>
    private MenuGumpInput? _input;

    /// <summary>같은 화면·시작 설정·본문 장치를 빌려 메뉴 열을 연결한다.</summary>
    public HostHtmlMenus(HostMainMenu menu, HostHtmlWindows windows, HostHtmlText text, HostStartupScene startup, Screen screen, Action<uint, bool> redraw)
    {
        ArgumentNullException.ThrowIfNull(menu); ArgumentNullException.ThrowIfNull(windows); ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(startup); ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(redraw);
        if (!text.BelongsTo(windows)) throw new ArgumentException("다른 HTML 창의 본문 장치", nameof(text));
        _tree = menu.Tree; _windows = windows;
        // 토큰 노드를 부모 노드의 지정 위치에 붙인다.
        void Attach(uint token, float x, float y, uint parent, uint mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode);
        var hooks = new MenuGumpHooks { Node = token => _tree.Node(token) as MenuGumpNode, BaseNode = _tree.Node,
            Push = _tree.Tree.Push, Pop = token => { var node = _tree.Node(token) ?? throw new InvalidOperationException("메뉴 노드 없음"); Attach(token, node.X, node.Y, 0, 0); },
            Attach = Attach, Redraw = (token, erase) => (_tree.FrameHooks.Redraw ?? throw new InvalidOperationException("메뉴 장식의 실제 redraw 분배 미연결"))(token, erase), BaseRedraw = redraw };
        Menu = new MenuGump(_tree.Create, State, _tree.Lifetime, hooks);
        var layoutHooks = new MenuGumpLayoutHooks { Node = hooks.Node, BaseNode = _tree.Node, Push = _tree.Tree.Push, Attach = Attach };
        MenuGumpLayout.BindMenuLayoutText(layoutHooks, new GumpText(_tree.Fonts));
        StyleText.BindMenuLayoutStyleText(layoutHooks, text.Style); MenuGumpWidgets.BindMenuTitleLayout(layoutHooks, text.Text);
        var layout = Layout = new MenuGumpLayout(_tree.Create, Menu, layoutHooks);
        var palette = screen.Colors();
        var dim = palette.Named.First(color => color.Red == 47 && color.Green == 24 && color.Blue == 17);
        _widgetState = new() { BackgroundType = menu.BackgroundType, BackgroundFrame = 1,
            Foreground = palette.Basic[7], Shadow = dim.Index, ObjectFormType = 3 };
        _widgetHooks = new() { Node = hooks.Node, Base = _tree.Node, Allocate = Allocate, Attach = Attach,
            SelectionNotice = (_, _) => throw new InvalidOperationException("메뉴 선택 통지 미연결") };
        Widgets = new MenuGumpWidgets(_tree.Create, State, _widgetState, _tree.Backgrounds,
            menu.Decoration.CreateDevice(), text.Widgets, layout, text.Style, _tree.Lifetime, _tree.Collection, _tree.Tree,
            _widgetHooks);
        Controls = new MenuGumpControls(_tree.Create, State, Menu, layout, text.Parser,
            new() { Node = hooks.Node, Base = _tree.Node, ReadInt = (string key, ref int value) => { startup.Configuration.ReadInt(key, ref value); } });
        MenuGumpWidgets.BindMenuGumpWidgets(_tree.TreeHooks, _tree.LifetimeHooks, token => _tree.Node(token) is MenuGumpNode ? Widgets : null);
        MenuGump.BindMenuGumpFrame(_tree.FrameHooks, token => _tree.Node(token) is MenuGumpNode ? Menu : null);
        // 객체 곁에 붙는 메뉴(전투 방 참가자·월드 객체 메뉴)의 가상 부착이다. 2026-12-23 RU-3a에서 연결했다.
        MenuGumpWidgets.BindMenuGumpObjectAttach(hooks, token => _tree.Node(token) is MenuGumpNode ? Widgets : null);
        windows.BindMenus(Menu);
    }

    /// <summary>메뉴 객체 참조를 현재 물리의 실제 Form 생성·소유·부착에 연결한다.</summary>
    public void BindObjectForms(RawGumpFormHost forms) => GumpFormBinding.BindMenuGumpForms(_tree.Create, _widgetState, _widgetHooks, forms);

    /// <summary>004c8d90처럼 현재 인자의 serial만 찾아 지연 Kill한 뒤 그 DWORD를0으로 쓰고 변경을 알린다.</summary>
    public void CloseHtmlSerial(UIntBox serial, Action changed)
    {
        uint token = ReferenceLiveSerial(serial.Value); if (token != 0) _tree.Lifetime.Kill(token);
        serial.Value = 0; changed();
    }

    /// <summary>RawMenuControls의 전용 참조처럼 루트 칸0과 죽은 노드를 제외하고 현재 전체 등록표를 조회한다.</summary>
    public uint ReferenceLiveSerial(uint serial)
    {
        if (serial == 0) return 0;
        // 일반 Gump 참조와 달리 같은 serial의 삭제 대기 노드 뒤에 있는 살아 있는 창을 찾는다.
        for (int index = 1; index < _tree.Create.Entries.Length; index++)
        {
            uint token = _tree.Create.Entries[index]; var node = _tree.Node(token);
            if (token != 0 && node is not null && node.Serial == serial && (node.Flags & 0x10000) == 0) return token;
        }
        return 0;
    }

    /// <summary>원본 크기에 맞는 메뉴·장식·제목을 공통 트리에 할당하고 부분 생성 수명도 추적한다.</summary>
    private uint Allocate(int size)
    {
        uint token = _tree.AllocateNode(size switch
        {
            0xb90 => new MenuGumpNode(), 0xc4 => new GumpDecorationNode(), 0xd8 => new ScrollingTextGumpNode(),
            _ => throw new ArgumentOutOfRangeException(nameof(size), "HTML 메뉴 자식 크기 미지원")
        });
        _windows.TrackChild(token); return token;
    }

    /// <summary>원본 Cheat 하위를 controlled 스택에 넣지 않고 실제 단일 명령 메뉴로 생성한다.</summary>
    /// <param name="translate">현재 언어의 표시 바이트 번역이다.</param>
    /// <param name="command">현재 원본 SP 가산 명령을 읽는다.</param>
    /// <returns>공통 수명에 속한 실제 하위 메뉴 토큰이다.</returns>
    public uint CreateCheatMenu(Func<string, string> translate, Func<uint> command)
    {
        ArgumentNullException.ThrowIfNull(translate); ArgumentNullException.ThrowIfNull(command);
        uint token = Allocate(0xb90); string label = translate("Get 10,000");
        var entry = new MenuGumpConstructionEntry(new MenuGumpConstructionText(Encoding.Latin1.GetBytes(label)), 0x10181u, command(), 10000u, 1u);
        return Widgets.Construct(token, [entry], 0x80000u);
    }

    /// <summary>HTML 메타의 일반·체크 열 작성이 이 소유자의 같은 controlled 스택을 사용하게 한다.</summary>
    public void BindMetadata(HtmlWindowMetadataHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        HtmlWindowMetadata.BindHtmlWindowMetadataMenus(hooks, Widgets, Controls);
    }

    /// <summary>같은 공통 사건·프레임과 큐, 이름 소리 및 재그리기에 메뉴 선택을 연결한다.</summary>
    public void BindInput(InputQueue queue, Action<string> sound, Action<uint, bool> redraw)
    {
        ArgumentNullException.ThrowIfNull(queue); ArgumentNullException.ThrowIfNull(sound); ArgumentNullException.ThrowIfNull(redraw);
        if (_input is not null) throw new InvalidOperationException("메뉴 입력이 이미 연결되었다");
        var hooks = new MenuGumpInputHooks
        {
            Node = token => _tree.Node(token) as MenuGumpNode, Base = _tree.Node,
            Broadcast = (token, code, first, second) => _tree.FrameHooks.Broadcast!(token, code, first, second),
            Handle = (token, code, first, second) => _tree.EventHooks.Handle!(token, code, first, second),
            Push = _tree.Tree.Push, Attach = (token, x, y, parent, mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode),
            Redraw = redraw, Command = (code, id, parameter) => queue.PushCommand(code, unchecked((int)id), unchecked((int)parameter)),
            Sound = sound, Invalidate = _ => redraw(_tree.Create.Entries[0], false)
        };
        _input = new MenuGumpInput(_tree.Create, new() { RequestEvent = 0x0200000d, ClosedEvent = 0x020000be },
            Menu, _tree.Collection, _tree.Events, _tree.Lifetime, _tree.Tree, hooks);
        MenuGumpInput.BindMenuGumpInput(_tree.EventHooks, _tree.InputHooks, _tree.FrameHooks,
            token => _tree.Node(token) is MenuGumpNode ? _input : null);
    }

    /// <summary>루트에 붙어 아직 살아 있는 sticky 팝업(옵션·도움말 메뉴)이 있는지 조회한다.</summary>
    /// <returns>하나라도 열려 있으면 참이다.</returns>
    /// <remarks>ClosePopups와 같은 형제 순회·플래그 조건을 쓴다. 2026-12-22 2.370에서 메인 메뉴 ESC 때문에 추가했다.</remarks>
    public bool HasOpenPopup()
    {
        var siblings = new HashSet<uint>();
        // 루트의 직계 자식만 보며 순환 링크는 한 번만 방문한다.
        for (uint token = _tree.Node(MenuRoot)!.Child; token != 0 && siblings.Add(token); token = _tree.Node(token)!.Next)
            if ((_tree.Node(token)!.Flags & 0x4000) != 0 && (_tree.Node(token)!.Flags & 0x10000) == 0) return true;
        return false;
    }

    /// <summary>Source RequestClosePopups의 실제 sticky 메뉴 정리 뒤 같은 UI 구조 변경을 통지한다.</summary>
    public void RequestClosePopups(Action changed)
    {
        ArgumentNullException.ThrowIfNull(changed); (_input ?? throw new InvalidOperationException("현재 공통 메뉴 입력 미연결")).ClosePopups(); changed();
    }

    /// <summary>작성기가 직접 루트에 부착한 메뉴를 현재 팝업으로 기록한다.</summary>
    /// <param name="builder">현재 메뉴 장치를 사용해 부착하고 루트 토큰을 반환한다.</param>
    /// <param name="changed">실제 메뉴 구조 변경을 알린다.</param>
    /// <param name="closeExisting">참이면 기존 sticky 팝업을 먼저 닫고 정리한다.</param>
    /// <remarks>cpppj RawMenuControls::OpenAttached처럼 부착을 두 번 수행하지 않는다.</remarks>
    public void OpenAttached(Func<uint> builder, Action changed, bool closeExisting = true)
    {
        ArgumentNullException.ThrowIfNull(changed);
        if (closeExisting)
        {
            (_input ?? throw new InvalidOperationException("현재 공통 메뉴 입력 미연결")).ClosePopups();
            _tree.Lifetime.Cleanup(); changed();
        }
        ArgumentNullException.ThrowIfNull(builder);
        if (State.Index != 0) throw new InvalidOperationException("객체 메뉴 controlled 스택이 비어 있지 않다");
        uint root = builder();
        if (State.Index != 0) throw new InvalidOperationException("객체 메뉴 부착 뒤 controlled 스택이 남았다");
        if (root != 0 && (_tree.Node(root) is not MenuGumpNode node || node.Parent != _tree.Create.Collection.Root))
            throw new InvalidOperationException("객체 메뉴가 실제 루트에 부착되지 않았다");
        Popup = root; changed();
    }
    /// <summary>객체·좌표 부착(<see cref="MenuGump.AttachObjectCurrent"/>)으로 controlled 스택을 반납한 메뉴를 현재 팝업으로 기록한다.</summary>
    /// <param name="token">부착을 마친 메뉴의 실제 토큰이다.</param>
    /// <param name="changed">실제 메뉴 구조 변경을 알린다.</param>
    /// <param name="checkStack">참이면 부착 뒤 controlled 스택 잔류를 명시 실패한다. cpppj NSInfo attachMenu처럼 원문이 검사하지 않는 곳은 거짓이다.</param>
    /// <remarks>사용법은 메타 항해·객체·참가자 메뉴처럼 직접 부착한 뒤 호출한다. cpppj RawMenuControls의 <c>popup=token; common.changed()</c>와 같으며,
    /// 부착 뒤 controlled 스택이 남았으면 cpppj처럼 명시 실패한다. 2026-12-24 DN 2.416에서 추가했다(그전에는 팝업이 기록되지 않아 열린 메뉴에서 ESC가 게임 메뉴 열기 예외로 종료했다).</remarks>
    public void AdoptPopup(uint token, Action changed, bool checkStack = true)
    {
        ArgumentNullException.ThrowIfNull(changed);
        if (checkStack && State.Index != 0) throw new InvalidOperationException("객체 메뉴 부착 뒤 controlled 스택이 남았다");
        Popup = token; changed();
    }

    /// <summary>현재 세션 지식 카드를 공통 Gump 트리에 작성하고 같은 팝업 수명에 부착한다.</summary>
    /// <param name="session">현재 Player·내용물·덱을 소유한 실제 세션이다.</param>
    /// <param name="state">현재 화면 크기와 언어다.</param>
    /// <param name="definitions">실제 TYPE의 자산 정의다.</param>
    /// <param name="excluded">같은 건설 소유자의 금지 타입 목록이다.</param>
    /// <param name="kind">Storm·World·측면 카드 종류다.</param>
    /// <param name="translate">원본 표시 바이트로 번역하는 함수다.</param>
    /// <param name="description">현재 TYPE의 번역된 표시 바이트 설명이다.</param>
    /// <param name="themeHelp">화면 수명 동안 유지되는 정적 themeHelp 문자열 토큰이다.</param>
    /// <param name="mark">같은 실제 마지막 팝업 명령을 기록한다.</param>
    /// <param name="changed">같은 화면의 메뉴 변경을 알린다.</param>
    /// <returns>생성해 루트에 붙인 실제 카드 토큰들이다.</returns>
    public IReadOnlyList<uint> OpenKnowledge(HostSession session, KnowledgeMenuState state, IReadOnlyList<RiftTypeDefinition> definitions,
        RawPostPopList excluded, KnowledgeMenuKind kind, Func<string, string> translate, Func<uint, string> description,
        uint themeHelp, Action<uint> mark, Action changed)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(excluded); ArgumentNullException.ThrowIfNull(translate); ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(mark); ArgumentNullException.ThrowIfNull(changed);
        if (session.MissionPlayer.PlayerKnown == 0 || session.OwnerMode.Challenge) return [];
        return AttachKnowledge(display => session.ShowKnowledge(state, display, definitions, excluded, kind), translate, description, themeHelp, mark, changed);
    }

    /// <summary>메인 메뉴에서 미션 없이 같은 Storm 지식 카드를 연다. 보유 정보가 없으므로 모든 유닛을 활성으로 표시한다.</summary>
    /// <param name="types">시작 때 만든 장기 TYPE 표다.</param>
    /// <param name="state">현재 화면 크기·언어·신전 기본 생산 타입이다.</param>
    /// <param name="definitions">실제 TYPE의 자산 정의다.</param>
    /// <param name="translate">원본 표시 바이트로 번역하는 함수다.</param>
    /// <param name="description">현재 TYPE의 번역된 표시 바이트 설명이다.</param>
    /// <param name="themeHelp">화면 수명 동안 유지되는 정적 themeHelp 문자열 토큰이다.</param>
    /// <param name="mark">같은 실제 마지막 팝업 명령을 기록한다. 도움말의 뒤로 가기가 이 창으로 돌아오는 데 쓴다.</param>
    /// <param name="changed">같은 화면의 메뉴 변경을 알린다.</param>
    /// <returns>생성해 루트에 붙인 실제 카드 토큰들이다.</returns>
    /// <remarks>
    /// 근거: cpppj RawMenuControls::OpenMainMenuKnowledge(CP1593). cpppj는 메인 메뉴의 부모가 모달이라 첫 카드를 모달로 만들지만,
    /// dotnetpj의 메인 메뉴 팝업은 모달이 아니므로 카드를 F6처럼 루트에 두고 바깥 누름은 Game의 입력 관문이 막는다.
    /// 2026-12-30 DN 2.510(DN-KNOW-1)에서 추가했다.
    /// </remarks>
    public IReadOnlyList<uint> OpenMainMenuKnowledge(IReadOnlyList<OriginalTypeRecord> types, KnowledgeMenuState state, IReadOnlyList<RiftTypeDefinition> definitions,
        Func<string, string> translate, Func<uint, string> description, uint themeHelp, Action<uint> mark, Action changed)
    {
        ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(translate); ArgumentNullException.ThrowIfNull(description); ArgumentNullException.ThrowIfNull(mark); ArgumentNullException.ThrowIfNull(changed);
        Func<uint, string> energy = Mission.AiTypeRequiredEnergy.BindAiTypeRequiredEnergy(types, definitions);
        IReadOnlyList<uint> cards = AttachKnowledge(display => RawKnowledgeMenu.ShowKnowledgeMenu(types, state, new KnowledgeMenuHooks
        {
            // 월드와 Player가 없으므로 모두 보유, 금지·생산 중 없음으로 답한다. 들고 있는 조각도 없다.
            Blocked = () => false, Cancel = () => { }, CurrentTechnology = () => 0, Owns = (_, _) => true, Mana = energy, InProduction = _ => false, Excluded = _ => false,
            Description = display.Description, Translate = display.Translate, Begin = display.Begin, Node = display.Node, Title = display.Title, Separator = display.Separator, Item = display.Item,
            Attach = display.Attach, Push = display.Push, Pop = display.Pop, Width = display.Width, Height = display.Height, Position = display.Position, Mark = display.Mark,
        }), translate, description, themeHelp, mark, changed);
        // 도움말 팝업과 같은 깊이 계약으로 메인 메뉴 버튼보다 앞에 그리고 먼저 입력받게 한다.
        foreach (uint token in cards) _tree.Tree.AddDepth(token, unchecked((uint)-90 - _tree.Node(token)!.Depth));
        if (cards.Count != 0) changed();
        return cards;
    }

    /// <summary>살아 있는 지식 카드 가운데 하나라도 좌표를 포함하는지 본다.</summary>
    /// <param name="cards">지식 화면을 열 때 받은 카드 토큰이다.</param>
    /// <param name="x">논리 화면 가로 좌표다.</param>
    /// <param name="y">논리 화면 세로 좌표다.</param>
    /// <returns>열린 카드가 없으면 null, 있으면 좌표가 카드 안인지다.</returns>
    /// <remarks>2026-12-30 DN 2.510에서 메인 메뉴 지식 창의 바깥 누름을 가리려고 추가했다.</remarks>
    public bool? KnowledgeContains(IReadOnlyList<uint> cards, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(cards); bool open = false;
        // 닫히는 중이거나 이미 반납한 카드는 세지 않는다.
        foreach (uint token in cards)
        {
            if (_tree.Node(token) is not MenuGumpNode node || node.Parent != MenuRoot || (node.Flags & 0x10000) != 0) continue;
            open = true; Netstorm.Client.Display.ScreenRect rect = _tree.Collection.Bounds(token);
            if (x >= rect.Left && x < rect.Right && y >= rect.Top && y < rect.Bottom) return true;
        }
        return open ? false : null;
    }

    /// <summary>미션(F6)과 메인 메뉴가 함께 쓰는 카드 작성 장치를 만들고 완성한 첫 카드를 현재 팝업으로 기록한다.</summary>
    /// <param name="build">작성 장치로 카드를 모두 만들어 토큰을 돌려주는 함수다.</param>
    /// <param name="translate">원본 표시 바이트로 번역하는 함수다.</param>
    /// <param name="description">현재 TYPE의 번역된 표시 바이트 설명이다.</param>
    /// <param name="themeHelp">정적 themeHelp 문자열 토큰이다.</param>
    /// <param name="mark">마지막 팝업 명령을 기록한다.</param>
    /// <param name="changed">메뉴 변경을 알린다.</param>
    /// <returns>생성한 카드 토큰들이다.</returns>
    /// <remarks>2026-12-30 DN 2.510에서 <see cref="OpenKnowledge"/>로부터 분리했다. 동작은 바꾸지 않았다.</remarks>
    private IReadOnlyList<uint> AttachKnowledge(Func<KnowledgeMenuHooks, List<uint>> build, Func<string, string> translate, Func<uint, string> description,
        uint themeHelp, Action<uint> mark, Action changed)
    {
        List<uint> cards = []; int created = 0;
        OpenAttached(() =>
        {
            var display = new KnowledgeMenuHooks
            {
                Translate = translate, Description = description,
                Begin = () =>
                {
                    if (created++ == 0) { RequestClosePopups(changed); _tree.Lifetime.Cleanup(); }
                    return Widgets.BeginVertical(0);
                },
                Node = token => _tree.Node(token) as MenuGumpNode ?? throw new InvalidOperationException("지식 화면의 실제 메뉴 노드 없음"),
                Title = value => Controls.AddTitle(Encoding.Latin1.GetBytes(value)), Separator = Controls.AddSeparator,
                Item = (text, command, parameter, enabled) => Controls.AddText(Encoding.Latin1.GetBytes(text), command,
                    parameter.IsNumber ? parameter.Number : parameter.Text == "themeHelp" ? themeHelp : throw new InvalidOperationException("지식 화면 정적 도움말 토큰 오류"), true, enabled, false),
                Attach = (x, y) => Menu.AttachCurrent(x, y, MenuRoot), Push = _tree.Tree.Push,
                Pop = token => { var node = _tree.Node(token) ?? throw new InvalidOperationException("지식 화면 크기 노드 없음"); _tree.TreeHooks.Attach!(token, node.X, node.Y, 0, 0); },
                Width = Menu.SetWidth, Height = Menu.SetHeight, Position = _tree.Collection.Position, Mark = mark,
            };
            cards = build(display);
            return cards.Count == 0 ? 0 : cards[0];
        }, changed, closeExisting: false);
        return cards;
    }
    /// <summary>같은 현재 메뉴 생성문맥의 흰글씨/음영만 교체한다. Form/항목/노드/스타일 조각은 보존한다.</summary>
    public void SetPalette(PaletteColorTable palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var dim = palette.Named.First(color => color.Red == 47 && color.Green == 24 && color.Blue == 17);
        _widgetState.Foreground = palette.Basic[7]; _widgetState.Shadow = dim.Index;
    }
}
