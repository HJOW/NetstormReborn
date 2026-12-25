using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

namespace Netstorm.Client.Host;

/// <summary>이름 입력 모달을 실제 공통 Gump·문자·글꼴·모달 장치에 조립한다.</summary>
public sealed class HostSaveFortDialog
{
    /// <summary>현재 메뉴와 같은 노드 저장소다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>부분 생성 자식까지 보관하는 창 소유자다.</summary>
    private readonly HostHtmlWindows _windows;
    /// <summary>실제 제목 출력 및 소유 조각 처리기다.</summary>
    private readonly TextGump _title;
    /// <summary>같은 창의 원본 배치·입력 본체다.</summary>
    private readonly SaveFortNameDialog _dialog;
    /// <summary>생성 중 현재 제목의 부모를 찾는 실제 창 목록이다.</summary>
    private readonly HashSet<uint> _roots = [];
    /// <summary>실제 모달의 확인 처리를 소유자가 제공한다.</summary>
    private readonly Func<uint, uint> _accept;
    /// <summary>현재 창의 취소가 불가능할 때 실제 안내를 표시한다.</summary>
    private readonly Action<string> _tell;
    /// <summary>실제 편집 입력의 전체 본문을 읽는 문자 소유자다.</summary>
    private readonly HostTextEntry _entries;
    /// <summary>토큰별 Save as 시나리오·오류 문맥이다. 일반 창은 항목이 없다.</summary>
    private readonly Dictionary<uint, SaveFortDialogContext> _scenarios = [];
    /// <summary>Scenario 다중 줄 Enter의 원문 사건 코드다.</summary>
    private const uint EnterEvent = 0x02000038u;
    /// <summary>같은 화면·문자 편집기·번역 및 확인 장치로 창을 연결한다.</summary>
    public HostSaveFortDialog(HostMainMenu menu, HostHtmlWindows windows, HostHtmlText text, HostTextEntry entry,
        HostStartupScene startup, Screen screen, Func<uint, uint> accept, Action<string> tell)
    {
        _tree = menu.Tree; _windows = windows; _accept = accept; _tell = tell; _entries = entry;
        var palette = screen.Colors();
        string language = startup.Configuration.Configuration.Get("currentLanguage") ?? "english";
        byte[]? bytes = startup.Files.TryReadAllBytes("d/xlat." + language);
        var translation = bytes == null ? null : XlatTable.FromFileBytes(bytes);
        if (!ReferenceEquals(_tree, text.Tree)) throw new ArgumentException("저장 창과 같은 공통 문자 트리 필요", nameof(text));
        _title = text.Single;
        var previousEvent = _tree.EventHooks.Handle; var previousInput = _tree.InputHooks.Handle;
        var hooks = new SaveFortNameDialogHooks
        {
            Node = t => _tree.Node(t) as SaveFortNameDialogNode, Base = _tree.Node, Entry = t => _tree.Node(t) as TextEntryGumpNode,
            Allocate = size => size == 0x110 ? entry.AllocateEntry() : Allocate(size),
            Decoration = (t, w, h) => menu.Decoration.Construct(t, w, h),
            TextEntry = (t, w, h, value) => entry.Entry.Construct(t, w, h, Encoding.Latin1.GetBytes(value), 0, 0, palette.Basic[5]),
            Excluded = (t, value) => entry.Entry.SetExcluded(t, Encoding.Latin1.GetBytes(value)),
            Background = (t, w, h) => _tree.Backgrounds.Construct(t, w, h, 0x03e40000, 1, menu.BackgroundType, 0),
            Title = (t, value) =>
            {
                uint parent = _roots.Single(root => (_tree.Node(root) as SaveFortNameDialogNode)?.Title == t);
                int width = (int)((_tree.Node(parent) ?? throw new InvalidOperationException("제목 부모 없음")).BaseWidth * .8f);
                _title.Construct(t, width, 20, 0, 0); byte[] label = Encoding.Latin1.GetBytes(value);
                _title.AppendText(t, label, [2, 3, palette.Basic[7], 0, 0, 0, 1, 1], label.Length);
            },
            // 시나리오 입력창의 제목이다. 2026-12-19 2.323에서 연결했다(그전에는 시나리오 입력창을 열면 실패했다).
            InputTitle = (t, width, value) =>
            {
                _title.Construct(t, (int)width, 20, 0, 0); byte[] label = Encoding.Latin1.GetBytes(value);
                _title.AppendText(t, label, [2, 3, palette.Basic[7], 0, 0, 0, 1, 1], label.Length);
            },
            Stone = (t, value) => _tree.Stones.Construct(t, 70, 18, Encoding.Latin1.GetBytes(value + '\0'), palette.Named[8].Index),
            FitTitle = t => _title.Fit(t), FitStone = _tree.Stones.FitToText, Push = _tree.Tree.Push,
            Attach = (t, x, y, parent, mode) => _tree.TreeHooks.Attach!(t, x, y, parent, mode),
            Depth = (t, value) => _tree.Tree.AddDepth(t, unchecked((uint)value)), Modal = t => _tree.Modal.SetModal(t, true),
            Kill = _tree.Lifetime.Kill, Accept = AcceptWithScenario,
            Cancel = CancelWithScenario,
            BaseHandle = (t, e, a, b) => previousEvent!(t, e, a, b), Translate = value => DisplayLatin1(translation?.Translate(value) ?? value)
        };
        _dialog = new SaveFortNameDialog(_tree.Create, hooks);
        _tree.EventHooks.Handle = (t, e, a, b) => IsScenarioEnter(t, e) ? 1 : (_tree.Node(t) is SaveFortNameDialogNode ? _dialog.Handle(t, e, a, b) : previousEvent!(t, e, a, b));
        _tree.InputHooks.Handle = (t, e, a, b) => IsScenarioEnter(t, e) ? 1 : (_tree.Node(t) is SaveFortNameDialogNode ? _dialog.Handle(t, e, a, b) : previousInput!(t, e, a, b));
        Action<uint> release = _tree.LifetimeHooks.Release!;
        _tree.LifetimeHooks.Release = t => { release(t); _roots.Remove(t); _scenarios.Remove(t); };
    }
    /// <summary>원본 요청 크기의 부모·제목·테두리·버튼을 공통 저장소에 할당한다.</summary>
    private uint Allocate(int size)
    {
        GumpCreateNode node = size switch { 0xdc or 0xd8 or 0x128 or 0xd4 => new SaveFortNameDialogNode(), 0xa4 => new TextGumpNode(),
            0xb8 => new GumpBackgroundNode(), 0x170 => new StoneButtonGumpNode(), _ => throw new ArgumentOutOfRangeException(nameof(size)) };
        uint token = _tree.AllocateNode(node); _windows.TrackChild(token); if (node is SaveFortNameDialogNode) _roots.Add(token); return token;
    }
    /// <summary>현재 Fort 이름으로 이름 모달을 열고 실제 부모 토큰을 돌려준다.</summary>
    public uint Show(uint mode, uint canCancel, string current) => _dialog.Show(mode, canCancel, current);
    /// <summary>송금 대상을 보유하는 숫자 입력 모달을 열고 실제 부모 토큰을 돌려준다.</summary>
    /// <param name="target">송금 대상 소유자다. 원문처럼 FortMode 자리에 둔다.</param>
    /// <remarks>사용법은 송금 X 입력이 숫자 창을 열 때 호출한다. 확정은 BindScenario으로 묶은 문맥의 송금 분기가 처리한다.</remarks>
    public uint ShowMoney(uint target) => _dialog.ShowMoney(target);

    /// <summary>HTML <c>$Input</c> 입력창을 열고 확정하면 다음 Tell 섹션을 부른다.</summary>
    /// <param name="mode">1이면 문자, 아니면 숫자 안내다.</param><param name="title">번역할 제목이다.</param>
    /// <param name="section">확정한 글자를 인자로 받을 섹션 이름이다.</param><param name="tell">섹션을 여는 처리다.</param>
    /// <returns>창 토큰이다.</returns>
    /// <remarks>2026-12-25 DN 2.461에서 서버의 길드 메뉴용으로 추가했다.</remarks>
    public uint ShowInput(uint mode, string title, string section, Action<string> tell)
    {
        ArgumentNullException.ThrowIfNull(tell);
        return ShowInput(mode, title, new SaveFortDialogContext { EditorAccept = text => { tell(HtmlZsend.InputSection(section, text)); return true; } });
    }

    /// <summary>같은 <c>$Input</c> 입력창을 직접 준 확정·취소 처리로 연다.</summary>
    /// <param name="mode">1이면 문자, 아니면 숫자 안내다.</param><param name="title">번역할 제목이다.</param>
    /// <param name="context">확정·취소 처리다.</param><returns>창 토큰이다.</returns>
    /// <remarks>cpppj UberGump::OpenMultiplayerInput처럼 플레이어 이름과 LAN 주소를 받을 때 쓴다. 2026-12-25 DN 2.466에서 추가했다.</remarks>
    public uint ShowInput(uint mode, string title, SaveFortDialogContext context)
    {
        uint token = _dialog.ShowInput(mode, title);
        BindScenario(token, context);
        return token;
    }

    /// <summary>메타맵 전투 설명 입력창을 열고 확정한 글을 넘긴다.</summary>
    /// <param name="initial">처음 채울 표시 바이트다. 없으면 안내 글을 쓴다.</param>
    /// <param name="accept">첫 줄만 남긴 확정 글의 처리다. 창은 결과와 관계없이 닫힌다.</param><returns>창 토큰이다.</returns>
    /// <remarks>2026-12-25 DN 2.471에서 추가했다. 근거: cpppj RawMenuSaveFort.inc의 battleDescription 확정 분기다.</remarks>
    public uint ShowDescription(byte[]? initial, Action<string> accept)
    {
        ArgumentNullException.ThrowIfNull(accept);
        uint token = _dialog.ShowDescription(initial is null ? null : Encoding.Latin1.GetString(initial));
        BindScenario(token, new SaveFortDialogContext
        {
            EditorAccept = text => { accept(NativeMetaBattleDescription.Confirm(text.PadRight(256, '\0').AsSpan(0, 256))); return true; },
        });
        return token;
    }

    /// <summary>토큰에 시나리오·오류 문맥을 묶는다. R7 Edit 조립에서 Scenario 입력창 생성 뒤 호출한다.</summary>
    /// <param name="token">이름 모달 부모 토큰이다.</param>
    /// <param name="context">시나리오 확정·취소·오류 문맥이다.</param>
    /// <summary>
    /// 번역한 제목·단추 글자를 창의 Latin-1 표시 바이트 문자열로 만든다. 0xFF를 넘는 문자(한글·가나 등)가 있을 때만 글꼴 바이트로 인코딩하고,
    /// 이미 표시 바이트인 문자열(모든 문자 0xFF 이하, 예: 시나리오 편집이 FontBytes로 넘긴 제목)은 그대로 둔다(이중 인코딩 방지).
    /// </summary>
    /// <param name="text">번역 결과 또는 이미 표시 바이트인 문자열이다.</param>
    /// <returns>Latin1.GetBytes로 그대로 글꼴 바이트가 되는 문자열이다.</returns>
    /// <remarks>
    /// 한국어·일본어에서 Multiplayer 이름·LAN 서버 주소·직접 서버 주소 입력창의 제목과 OK/Cancel이 "????"로 나오던 문제를 고친다
    /// (cpppj는 같은 자리에서 FontBytes(Translate)를 쓴다). 2026-12-24 DN 2.439 DN-MPIP-1 실행 확인 중 발견해 추가했다.
    /// </remarks>
    public static string DisplayLatin1(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        // 0xFF를 넘는 문자가 하나라도 있으면 아직 표시 바이트가 아닌 번역문이다.
        foreach (char value in text)
            if (value > 0xff) return Encoding.Latin1.GetString(Netstorm.Core.Original.ExtendedText.EncodeDisplayText(text));
        return text;
    }

    /// <summary>초기값을 채운 시나리오 입력창을 연다.</summary>
    /// <param name="title">표시 바이트를 Latin-1로 담은 제목이다.</param>
    /// <param name="initial">입력란에 먼저 넣을 글자다.</param>
    /// <param name="maximum">바이트 상한이다.</param>
    /// <param name="multiline">여러 줄 입력인지다.</param>
    /// <param name="context">확정·취소 처리다.</param>
    /// <returns>창 토큰이다.</returns>
    /// <remarks>2026-12-19 2.323에서 9차 시나리오 편집용으로 추가했다.</remarks>
    public uint ShowScenarioInput(string title, string initial, int maximum, bool multiline, SaveFortDialogContext context)
    {
        ArgumentNullException.ThrowIfNull(initial);
        uint token = _dialog.ShowScenarioInput(title, maximum, multiline);
        var root = _tree.Node(token) as SaveFortNameDialogNode ?? throw new InvalidOperationException("시나리오 입력창 없음");
        // 편집 버퍼는 NUL로 끝나는 C 문자열을 받는다.
        _entries.Entry.SetText(root.Entry, [.. Netstorm.Core.Original.ExtendedText.EncodeDisplayText(initial), 0]);
        // cpppj는 가로 막대도 켠다. DN에서는 막대 조각이 화면 왼쪽까지 그려져 끈다(커서를 따라 스크롤은 된다).
        _entries.Entry.SetHorizontal(root.Entry, 0);
        BindScenario(token, context);
        return token;
    }

    public void BindScenario(uint token, SaveFortDialogContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _scenarios[token] = context;
    }

    /// <summary>Scenario 다중 줄 Enter인지 판정한다. 줄바꿈만 하며 실제 OK 버튼에서 확정한다.</summary>
    /// <param name="token">사건 대상 토큰이다.</param>
    /// <param name="code">원문 사건 코드다.</param>
    /// <returns>삼켜야 하는 Scenario Enter이면 참이다.</returns>
    private bool IsScenarioEnter(uint token, uint code)
    {
        return _tree.Node(token) is SaveFortNameDialogNode
            && _scenarios.TryGetValue(token, out SaveFortDialogContext? scenario)
            && scenario.EditorAccept != null
            && scenario.EditorMultiline
            && (code & 0x03ffffffu) == EnterEvent;
    }

    /// <summary>현재 창의 시나리오 확정 또는 일반 확인을 실행한다.</summary>
    /// <param name="token">이름 모달 부모 토큰이다.</param>
    /// <returns>원문 확정 결과다.</returns>
    private uint AcceptWithScenario(uint token)
    {
        // 시나리오 전용 확정이 있으면 실제 버퍼 본문으로 확정한다.
        if (_scenarios.TryGetValue(token, out SaveFortDialogContext? scenario) && scenario.EditorAccept != null)
        {
            var root = _tree.Node(token) as SaveFortNameDialogNode ?? throw new InvalidOperationException("Fort 이름 창 없음");
            string text = _entries.ReadEntryText(root.Entry);
            return scenario.EditorAccept(text) ? 1u : 0u;
        }

        // 송금 숫자 확정이 있으면 같은 편집 본문으로 송금하고 1을 돌려준다.
        // 근거: cpppj RawMenuSaveFort.inc 24행의 sendMoney 분기다. 숫자 창 식별은 생성 때 적은 money Vtable로 한다.
        var moneyRoot = _tree.Node(token) as SaveFortNameDialogNode ?? throw new InvalidOperationException("Fort 이름 창 없음");
        if (moneyRoot.Vtable == 0x00517ca0u && SaveFortDialogContext.TryAcceptSendMoney(_scenarios.GetValueOrDefault(token), _entries.ReadEntryText(moneyRoot.Entry), out uint sent))
        {
            return sent;
        }

        // 일반 확인은 파일 실패 안내가 있으면 같은 창에 띄우고 0을 돌려준다.
        return SaveFortDialogContext.AcceptWithReport(scenario, () => _accept(token));
    }

    /// <summary>현재 창의 시나리오 취소 또는 일반 취소를 실행한다.</summary>
    /// <param name="token">이름 모달 부모 토큰이다.</param>
    /// <returns>원문 취소 결과다.</returns>
    private uint CancelWithScenario(uint token)
    {
        // 시나리오 취소는 보류 문서를 버리지 않고 현재 필드만 취소한다.
        if (SaveFortDialogContext.TryCancelScenario(_scenarios.GetValueOrDefault(token), out uint cancelled))
        {
            return cancelled;
        }

        var root = (SaveFortNameDialogNode)_tree.Node(token)!;
        return SaveFortName.Cancel(root.CanCancel, _tell);
    }
}
