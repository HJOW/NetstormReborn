using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 좌측 하단 "Multiplayer Options" 창이다. 저장 게임·플레이어 이름·서버·프로토콜 행과 Connect!·Cancel 단추를 가진다.
// 근거: cpppj src/client/RawMenuMultiplayer.inc의 배치와 명령 분기다. 2026-12-20 2.334에서 추가했다.
namespace Netstorm.Client.Host;

/// <summary>Multiplayer Options 창의 배경이자 단추 사건을 받는 루트 노드다. 2026-12-20 2.334에서 추가했다.</summary>
public sealed class MultiplayerOptionsFrameNode : GumpDecorationNode;

/// <summary>Multiplayer Options 창의 선택 항목이다. 2026-12-20 2.334에서 추가했다.</summary>
public enum HostMultiplayerChoice
{
    /// <summary>저장 게임(온라인 Fort)을 고른다.</summary>
    ChooseFort,

    /// <summary>플레이어 이름을 바꾼다.</summary>
    ChooseName,

    /// <summary>LAN 주최자 주소를 입력한다. 2026-12-23 DN 2.397에서 추가했다.</summary>
    ChooseServer,

    /// <summary>접속을 시작한다.</summary>
    Connect,

    /// <summary>창을 닫고 메인 메뉴로 돌아간다.</summary>
    Cancel,
}

/// <summary>창이 빌리는 현재 값과 선택 처리다. 표시할 때마다 값을 다시 읽는다. 2026-12-20 2.334에서 추가했다.</summary>
public sealed class HostMultiplayerOptionsDevices
{
    /// <summary>번역 키를 현재 언어 문구로 바꾼다.</summary>
    public required Func<string, string> Translate { get; init; }

    /// <summary>현재 저장 게임 이름을 읽는다.</summary>
    public required Func<string> FortName { get; init; }

    /// <summary>현재 플레이어 이름을 읽는다.</summary>
    public required Func<string> PlayerName { get; init; }

    /// <summary>서버 행에 보일 문구를 읽는다.</summary>
    public required Func<string> ServerName { get; init; }

    /// <summary>선택 항목을 처리한다. Connect·Cancel은 창을 닫은 뒤 호출한다.</summary>
    public required Action<HostMultiplayerChoice> Choose { get; init; }

    /// <summary>창 내용이 바뀌어 다시 그려야 할 때 부른다.</summary>
    public required Action Changed { get; init; }
}

/// <summary>원문 Multiplayer Options 창을 공통 트리에 만들고 닫는다. 2026-12-20 2.334에서 추가했다.</summary>
/// <remarks>사용법: Open으로 띄우고 값이 바뀌면 Refresh, 상태 전환 전에 Close를 부른다.</remarks>
public sealed class HostMultiplayerOptionsWindow
{
    /// <summary>원문 창의 가로 크기다.</summary>
    private const int Width = 250;

    /// <summary>원문 창의 세로 크기다.</summary>
    private const int Height = 145;

    /// <summary>단추가 눌렸을 때 부모가 받는 원문 사건 번호다.</summary>
    private const uint ButtonEvent = 0x0200002cu;

    /// <summary>단추와 글자 창을 만들고 찾는 Gump 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>설정 창을 띄우는 메인 메뉴다.</summary>
    private readonly HostMainMenu _menu;
    /// <summary>설정 창의 글자를 만드는 HTML 본문 장치다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>창 배치의 기준이 되는 화면이다.</summary>
    private readonly Screen _screen;
    /// <summary>선택한 항목을 처리하는 외부 동작 모음이다.</summary>
    private readonly HostMultiplayerOptionsDevices _devices;
    /// <summary>표시 줄 4개의 글자 노드 토큰이다.</summary>
    private readonly uint[] _labels = new uint[4];
    /// <summary>항목을 고르는 화살표 단추 3개의 토큰이다.</summary>
    private readonly uint[] _arrows = new uint[3];
    /// <summary>창과 제목, 접속·취소 단추의 노드 토큰이다.</summary>
    private uint _root, _title, _connect, _cancel;

    /// <summary>창이 열려 있는지다.</summary>
    public bool IsOpen => _root != 0 && _tree.Node(_root) is MultiplayerOptionsFrameNode node && (node.Flags & 0x10000) == 0;

    /// <summary>공통 트리의 사건 처리 앞에 창의 단추 분기를 붙인다.</summary>
    /// <param name="menu">공통 트리와 장식 생성기를 가진 메인 메뉴다.</param>
    /// <param name="text">문자 노드 생성·색 문자 해석 장치다.</param>
    /// <param name="screen">현재 화면 크기와 색이다.</param>
    /// <param name="devices">현재 값과 선택 처리다.</param>
    public HostMultiplayerOptionsWindow(HostMainMenu menu, HostHtmlText text, Screen screen, HostMultiplayerOptionsDevices devices)
    {
        ArgumentNullException.ThrowIfNull(menu); ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(screen); ArgumentNullException.ThrowIfNull(devices);
        _menu = menu; _tree = menu.Tree; _text = text; _screen = screen; _devices = devices;
        var previousEvent = _tree.EventHooks.Handle ?? throw new InvalidOperationException("Multiplayer Options의 기본 사건 처리 없음");
        var previousInput = _tree.InputHooks.Handle ?? throw new InvalidOperationException("Multiplayer Options의 기본 입력 처리 없음");
        _tree.EventHooks.Handle = (t, e, a, b) => TryButton(t, e, a) ? 1u : previousEvent(t, e, a, b);
        _tree.InputHooks.Handle = (t, e, a, b) => TryButton(t, e, a) ? 1u : previousInput(t, e, a, b);
    }

    /// <summary>창을 화면 좌측 하단에 만든다. 이미 열려 있으면 값만 새로 읽는다.</summary>
    public void Open()
    {
        if (IsOpen)
        {
            Refresh();
            return;
        }

        var palette = _screen.Colors();
        var attach = _tree.TreeHooks.Attach ?? throw new InvalidOperationException("Multiplayer Options의 실제 부착 미연결");
        uint parent = _tree.Create.Entries[0];
        _tree.WithNodeOwner(this, () =>
        {
            _root = _tree.AllocateNode(new MultiplayerOptionsFrameNode());
            _menu.Decoration.Construct(_root, Width, Height);
            attach(_root, 0, _screen.Height - Height, parent, 0);

            _title = Text(_devices.Translate("~w~3~EMultiplayer Options"), 0, 0);
            attach(_title, (Width - (int)_tree.Node(_title)!.Width) / 2, 5, _root, 0);

            // 원문 네 행은 30에서 시작해 앞 행의 높이 뒤 3픽셀 간격으로 놓인다.
            string[] rows = Rows();
            int y = 30;
            // 표시 줄마다 글자 노드를 만들어 위에서 아래로 배치한다.
            for (int index = 0; index < _labels.Length; index++)
            {
                _labels[index] = Text(rows[index], 200, 17);
                attach(_labels[index], 10, y, _root, 0);
                y += (int)_tree.Node(_labels[index])!.BaseHeight + 3;
            }

            // 저장 게임·플레이어 이름·서버 행에 선택 화살표를 둔다(서버 행은 2.397에서 LAN 대기실과 함께 열었다).
            for (int index = 0; index < _arrows.Length; index++)
            {
                _arrows[index] = Button(">", palette.Named[8].Index);
                attach(_arrows[index], 220, 30 + index * ((int)_tree.Node(_labels[0])!.BaseHeight + 3) - 4, _root, 0);
            }

            _connect = Button(_devices.Translate("Connect!"), palette.Named[8].Index);
            _cancel = Button(_devices.Translate("Cancel"), palette.Named[8].Index);
            // 두 단추의 폭을 넓은 쪽에 맞춘다.
            float width = (int)Math.Max(_tree.Node(_connect)!.BaseWidth, _tree.Node(_cancel)!.BaseWidth);
            // 접속과 취소 단추의 폭을 같게 맞춘다.
            foreach (uint token in new[] { _connect, _cancel })
            {
                GumpCreateNode button = _tree.Node(token)!;
                button.BaseWidth = width;
                button.Width = width * button.Scale;
            }

            attach(_connect, 10, Height - (int)_tree.Node(_connect)!.BaseHeight - 10, _root, 0);
            attach(_cancel, 20 + (int)width, Height - (int)_tree.Node(_cancel)!.BaseHeight - 10, _root, 0);
            return 0;
        });
        _tree.Tree.AddDepth(_root, unchecked(_tree.Node(_root)!.Depth - 80u));
        // 원본처럼 모달로 등록한다. 창이 떠 있는 동안 뒤의 Fort와 게임 메뉴 줄은 입력을 받지 않는다. (2026-12-25 DN 2.466)
        _tree.Modal.SetModal(_root, true);
        _devices.Changed();
    }

    /// <summary>열린 창의 네 행을 현재 값으로 다시 쓴다.</summary>
    public void Refresh()
    {
        if (!IsOpen) return;
        string[] rows = Rows();
        // 행 노드는 그대로 두고 글자만 바꾼다.
        for (int index = 0; index < _labels.Length; index++)
        {
            _text.Single.Clear(_labels[index]);
            Write(_labels[index], rows[index]);
        }

        _devices.Changed();
    }

    /// <summary>창과 자식을 공통 지연 삭제로 반납한다.</summary>
    public void Close()
    {
        if (_root == 0) return;
        // 이미 상태 전환에서 반납한 노드는 건너뛴다.
        foreach (uint token in new[] { _arrows[0], _arrows[1], _connect, _cancel, _labels[0], _labels[1], _labels[2], _labels[3], _title, _root })
            if (token != 0 && _tree.Node(token) is { } node && ReferenceEquals(_tree.NodeOwner(token), this) && (node.Flags & 0x10000) == 0) _tree.Lifetime.Kill(token);
        // 단추 사건 처리 중에 부르므로 즉시 정리하지 않고 공통 지연 삭제에 맡긴다.
        _root = _title = _connect = _cancel = 0;
        Array.Clear(_labels);
        Array.Clear(_arrows);
        _devices.Changed();
    }

    /// <summary>현재 값을 원문 색 문자가 든 네 행으로 만든다.</summary>
    private string[] Rows() =>
    [
        Row("~ySave Game: ~w%s", _devices.FortName()),
        Row("~yPlayer Name: ~w%s", _devices.PlayerName()),
        Row("~yServer: ~w%s", _devices.ServerName()),
        Row("~yProtocol: ~w%s", "TCP/IP"),
    ];

    /// <summary>번역한 서식의 값 자리를 채운다.</summary>
    private string Row(string pattern, string value) => _devices.Translate(pattern).Replace("%s", value, StringComparison.Ordinal);

    /// <summary>문자 노드를 만들고 글자를 쓴다. 폭이 0이면 글자에 맞춘다.</summary>
    private uint Text(string value, int width, int height)
    {
        uint token = _tree.AllocateNode(new TextGumpNode());
        _text.Single.Construct(token, width, height, 0, 0);
        Write(token, value);
        if (width == 0) _text.Single.Fit(token);
        return token;
    }

    /// <summary>색·크기 제어 문자를 해석해 문자 노드에 붙인다.</summary>
    private void Write(uint token, string value)
    {
        var node = (TextGumpNode)_tree.Node(token)!;
        _text.Style.Parse(ref node.Head, ExtendedText.EncodeDisplayText(value), node.TextContext);
    }

    /// <summary>돌 단추를 만들고 글자에 맞춘다.</summary>
    private uint Button(string label, uint color)
    {
        uint token = _tree.AllocateNode(new StoneButtonGumpNode());
        _tree.Stones.Construct(token, 0, 0, [.. ExtendedText.EncodeDisplayText(label), 0], color);
        _tree.Stones.FitToText(token);
        return token;
    }

    /// <summary>창 루트가 받은 단추 사건이면 해당 선택을 처리하고 참을 돌려준다.</summary>
    private bool TryButton(uint token, uint code, uint serial)
    {
        if (token == 0 || token != _root || (code & 0x03ffffffu) != ButtonEvent || !IsOpen) return false;
        // 자식 노드의 일련번호를 돌려주며 노드가 없으면 0이다.
        uint Serial(uint child) => _tree.Node(child)?.Serial ?? 0;
        if (serial == Serial(_arrows[0])) _devices.Choose(HostMultiplayerChoice.ChooseFort);
        else if (serial == Serial(_arrows[1])) _devices.Choose(HostMultiplayerChoice.ChooseName);
        else if (serial == Serial(_arrows[2])) _devices.Choose(HostMultiplayerChoice.ChooseServer);
        else if (serial == Serial(_connect)) { Close(); _devices.Choose(HostMultiplayerChoice.Connect); }
        else if (serial == Serial(_cancel)) { Close(); _devices.Choose(HostMultiplayerChoice.Cancel); }
        else return false;
        return true;
    }
}
