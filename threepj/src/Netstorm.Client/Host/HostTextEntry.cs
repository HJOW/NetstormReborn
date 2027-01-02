using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostTextEntry 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>실제 공통 Gump 트리에 문자 편집기·버퍼·두 Slider를 조립한다.</summary>
public sealed class HostTextEntry : IDisposable
{
    /// <summary>단추와 글자 창을 만들고 찾는 Gump 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>실제 편집기와 같은 팔레트 문맥이며 재바인딩 때 객체/버퍼를 만들지 않는다.</summary>
    private readonly TextEntryGumpState _paletteState;
    private readonly HostHtmlWindows _windows;
    private readonly TextEntryStorage _storage;
    /// <summary>이미 생성한 같은 편집기에도 실제 Chat 대상/완성 장치를 설치하는 공유 경계다.</summary>
    private readonly TextEntryGumpHooks _hooks;
    private readonly HashSet<uint> _buffers = [];
    private uint _nextBuffer = 0x70000000;
    private GumpTextDraw? _drawText;
    private GumpBackgroundDraw? _drawBackground;
    private GumpPixelTarget? _pixels;
    /// <summary>같은 문자/선택/Slider 본체다.</summary>
    public TextEntryGump Entry { get; }

    /// <summary>호스트의 실제 트리·팔레트·글꼴·시각 및 클립보드 경계를 사용한다.</summary>
    public HostTextEntry(HostMainMenu menu, HostHtmlWindows windows, HostHtmlText text, Screen screen,
        Func<double> now, Action<uint, bool> redraw, TextEntryClipboardRead? clipboardRead = null, TextEntryClipboardWrite? clipboardWrite = null)
    {
        _tree = menu.Tree; _windows = windows; _storage = new(clipboardRead, clipboardWrite);
        var metrics = new GumpText(_tree.Fonts); var slider = text.Slider; var widgets = text.SliderWidgets;
        var palette = screen.Colors();
        var state = _paletteState = new TextEntryGumpState { Brown = palette.Named[9].Index, Black = palette.Basic[0], Yellow = palette.Basic[5] };
        var hooks = new TextEntryGumpHooks
        {
            Node = token => _tree.Node(token) as TextEntryGumpNode, Console = token => _tree.Node(token) as ConsoleGumpNode,
            Base = _tree.Node, Buffer = _storage.Find, Slider = token => _tree.Node(token) as ScrollGumpNode,
            Allocate = Allocate, ReleaseBuffer = token => { _storage.ReleaseBuffer(token); _buffers.Remove(token); },
            ConstructBackground = (token, flags) => _tree.Backgrounds.Construct(token, 0, 0, flags, 1, 0, 0),
            ConstructSlider = (token, width, height, color, edge) => widgets.Construct(token, width, height, color, edge), BaseAttach = _tree.Tree.Attach,
            Attach = (token, x, y, parent, mode) => _tree.TreeHooks.Attach!(token, x, y, parent, mode), Push = _tree.Tree.Push,
            Idle = _tree.Lifetime.SetIdle, Redraw = redraw, Bubble = (token, code, first, second) => _tree.Events.Bubble(token, code, first, second),
            SliderRange = slider.SetRange, SliderPage = slider.SetPage, SliderPosition = slider.SetPosition, Now = now,
            Position = _tree.Collection.Position, AllocateBytes = _storage.Allocate, ReleaseBytes = _storage.Release, Bytes = _storage.Bytes,
            DestructBase = _tree.Lifetime.DestructBase, Assertion = line => throw new InvalidOperationException("TextEntry 원본 진단: " + line)
        };
        _hooks = hooks;
        // 토큰의 문자 입력창 노드를 돌려주며 없으면 예외를 던진다.
        TextEntryGumpNode Node(uint token) => _tree.Node(token) as TextEntryGumpNode ?? throw new InvalidOperationException("문자 입력창 노드 없음");
        hooks.Measure = (uint token, ReadOnlySpan<byte> bytes, int length) => { int width = 0, height = 0; metrics.Measure(bytes, GumpText.DecodeGumpTextContext(Node(token).TextContext), ref width, ref height, length); return (width, height); };
        hooks.DrawBackground = token => (_drawBackground ?? throw new InvalidOperationException("문자 배경 출력 문맥 없음")).Draw(token);
        hooks.DrawText = (uint token, ReadOnlySpan<byte> bytes, ScreenPoint point, uint[]? context) =>
        {
            var glyph = _drawText ?? throw new InvalidOperationException("문자 글리프 출력 문맥 없음");
            if (context == null) glyph.DrawGump(_tree.Collection, token, bytes, point, Node(token).TextContext);
            else { var decoded = GumpText.DecodeGumpTextContext(context); glyph.DrawGump(_tree.Collection, token, bytes, point, Node(token).TextContext, in decoded); }
        };
        hooks.Fill = (rect, color) => (_pixels ?? throw new InvalidOperationException("문자 선택 출력 문맥 없음")).Fill(rect, color);
        Entry = new TextEntryGump(state, hooks);
        var drawHooks = new GumpDrawHooks { Draw = _ => throw new InvalidOperationException("문자 외 Gump 출력 경계") };
        TextEntryGump.BindTextEntryGump(_tree.TreeHooks, _tree.EventHooks, _tree.InputHooks, _tree.FrameHooks, drawHooks,
            _tree.LifetimeHooks, token => _tree.Node(token) is TextEntryGumpNode ? Entry : null, token => _tree.LifetimeHooks.Release!(token));
    }

    /// <summary>같은 실제 편집기를 교체하지 않고 현재 Chat 대상 검사와 자동완성 경계를 설치한다.</summary>
    public void BindChatEditing(TextEntryRecipient recipient, TextEntryComplete complete)
    {
        ArgumentNullException.ThrowIfNull(recipient); ArgumentNullException.ThrowIfNull(complete); _hooks.Recipient = recipient; _hooks.Complete = complete;
    }

    /// <summary>크기에 따라 문자 버퍼나 스크롤 노드를 만들고 토큰을 돌려준다.</summary>
    private uint Allocate(int size)
    {
        if (size == 0x28) { if (_nextBuffer == uint.MaxValue) throw new OverflowException("문자 버퍼 토큰 소진"); uint buffer = _nextBuffer++; _storage.Create(buffer); _buffers.Add(buffer); return buffer; }
        if (size != 0xd8) throw new ArgumentOutOfRangeException(nameof(size));
        uint slider = _tree.AllocateNode(new ScrollGumpNode()); _windows.TrackChild(slider); return slider;
    }

    /// <summary>새 파생 노드를 소유하고 원본 문자 입력창 생성기를 호출한다.</summary>
    public uint Create(int width, int height, ReadOnlyMemory<byte>? initial, uint font, uint background, uint color)
    {
        uint token = AllocateEntry();
        return Entry.Construct(token, width, height, initial, font, background, color);
    }

    /// <summary>다른 공통 창 생성기가 생성 순서를 유지하도록 미생성 입력 노드를 할당한다.</summary>
    public uint AllocateEntry()
    {
        uint token = _tree.AllocateNode(new TextEntryGumpNode()); _windows.TrackChild(token); return token;
    }

    /// <summary>현재 공통 생성 범위 소유권으로 미생성 실제 Console을 할당한다.</summary>
    public uint AllocateConsole()
    {
        uint token = _tree.AllocateNode(new ConsoleGumpNode()); _windows.TrackChild(token); return token;
    }
    /// <summary>지금 글자 입력을 받을 수 있는 편집칸이 보이는지 조회한다.</summary>
    /// <returns>열린 대화창(없으면 화면 전체)에 읽기 전용이 아닌 편집칸이 보이면 참이다.</returns>
    /// <remarks>사용법: 화면 전체의 문자 사건이 가는 곳과 같은 범위(현재 대화창 또는 첫 Root의 보이는 자식)만 본다.
    /// 2026-12-25 DN 2.451에서 IME를 붙일 때를 정하려고 추가했다.</remarks>
    public bool AcceptsCharacters()
    {
        uint root = _tree.LifeState.CurrentDialog != 0 ? _tree.LifeState.CurrentDialog : _tree.Create.Entries[0];
        return root != 0 && HasVisibleEntry(root);
    }

    /// <summary>한 노드와 보이는 자식에서 쓸 수 있는 편집칸을 찾는다.</summary>
    /// <param name="token">검사할 노드다.</param>
    private bool HasVisibleEntry(uint token)
    {
        if (_tree.Node(token) is not { } node) return false;
        if (node is TextEntryGumpNode { ReadOnly: 0 }) return true;
        // 숨은 가지는 문자 사건을 받지 않으므로 내려가지 않는다.
        for (uint child = node.Child; child != 0;)
        {
            if (_tree.Node(child) is not { } current) return false;
            if ((current.Flags & 1) != 0 && HasVisibleEntry(child)) return true;
            child = current.Next;
        }
        return false;
    }

    /// <summary>같은 실제 Console+108이 참조하는 편집 버퍼를 복사 없이 조회한다.</summary>
    public TextEntryBuffer? FindBuffer(uint token) => _storage.Find(token);

    /// <summary>실제 편집 입력의 전체 버퍼 본문을 Latin1 문자열로 읽는다.</summary>
    /// <param name="entryToken">문자 입력 Gump 토큰이다.</param>
    /// <returns>Latin1 해독 본문이다.</returns>
    /// <exception cref="InvalidOperationException">편집 노드·문자 저장소가 없으면 cpp와 같은 Scenario 확정 진단이다.</exception>
    /// <remarks>2026-11-11 0.365에서 cpppj HEAD의 S1 Scenario 확정(버퍼 Text 직접 읽기)을 반영했다.</remarks>
    public string ReadEntryText(uint entryToken)
    {
        var node = _tree.Node(entryToken) as TextEntryGumpNode ?? throw new InvalidOperationException("Scenario 확정의 실제 편집 노드 없음");
        var buffer = _storage.Find(node.Buffer) ?? throw new InvalidOperationException("Scenario 확정의 실제 문자 저장소 없음");
        return Encoding.Latin1.GetString(buffer.Text());
    }

    /// <summary>공통 수집·정렬 중 현재 출력 장치를 잠시 빌려 같은 순서로 그린다.</summary>
    public void Draw(uint token, GumpTextDraw text, GumpBackgroundDraw background, GumpPixelTarget pixels)
    {
        if (_drawText != null) throw new InvalidOperationException("문자 출력 재진입");
        _drawText = text; _drawBackground = background; _pixels = pixels;
        try { Entry.Draw(token); } finally { _drawText = null; _drawBackground = null; _pixels = null; }
    }

    /// <summary>생성 도중 연결되지 않은 잔여 문자 버퍼를 반납한다.</summary>
    public void Dispose()
    {
        // 남은 문자 버퍼를 모두 파괴하고 반납한다.
        foreach (uint token in _buffers.ToArray()) { var buffer = _storage.Find(token) ?? throw new InvalidOperationException("문자 버퍼 소유권 불일치"); buffer.Destroy(); _storage.ReleaseBuffer(token); _buffers.Remove(token); }
    }
    /// <summary>같은 실제 TextEntry본체의 현재 선택/화살표/배경 색만 교체한다. 편집 버퍼와 선택구간은 유지한다.</summary>
    public void SetPalette(PaletteColorTable palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        _paletteState.Brown = palette.Named[9].Index; _paletteState.Black = palette.Basic[0]; _paletteState.Yellow = palette.Basic[5];
    }
}
