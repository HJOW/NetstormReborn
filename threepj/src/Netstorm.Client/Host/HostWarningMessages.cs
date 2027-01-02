using System.Text;
using Netstorm.Client.Gump;

namespace Netstorm.Client.Host; // 같은 공통 Gump 트리의 메시지 생성·검색·Idle·반납 소유 영역이다.

/// <summary>WarningMessages.cpp처럼 기존 TextGump/StyleText와 같은20칸·현재 루트만 사용한다.</summary>
public sealed class HostWarningMessages : IDisposable
{
    /// <summary>같은 원문 노드에 부분 생성/관측 정보만 덧붙인다.</summary>
    private sealed class WarningNode : MessageGumpNode
    {
        /// <summary>Text 생성 완료와 등록 전 할당만의 단계를 구별한다.</summary>
        public bool TextConstructed { get; set; }
        /// <summary>실제 StyleText 제출 문장이며 별도 표시/측정 저장소가 아니다.</summary>
        public string Source { get; set; } = "";
    }
    /// <summary>같은 Client의 실제 등록/노드/루트/지연 삭제 표다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>같은 글꼴/StyleText/한 줄 Text 본체다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>매 Idle에서 읽는 실제 벽 시각이다.</summary>
    private readonly Func<double> _now;
    /// <summary>실제 삭제/생성으로 화면이 달라졌음을 알린다.</summary>
    private readonly Action _changed;
    /// <summary>루트 교체/정리에도 초기화하지 않는 같은20칸이다.</summary>
    private readonly MessageBoardState _state = new();
    /// <summary>현재 serial 검색/생성과 같은 장기 표의 분배기다.</summary>
    private readonly MessageBoard _board;
    /// <summary>같은 공통 Text에 메시지 필드/서식/기한을 작성한다.</summary>
    private readonly MessageGump _message;
    /// <summary>호스트 소유 노드와 장치 대여가 반납되었는지다.</summary>
    private bool _disposed;
    /// <summary>현재 owner의 같은 실제 메시지만 빌린다.</summary>
    public MessageGumpNode? Node(uint token) => ReferenceEquals(_tree.NodeOwner(token), this) ? _tree.Node(token) as MessageGumpNode : null;
    /// <summary>실제 StyleText 제출 문장을 관측한다.</summary>
    public string Source(uint token) => Node(token) is WarningNode node ? node.Source : throw new ArgumentOutOfRangeException(nameof(token));
    /// <summary>실제 상태 관측용20칸이며 별도 사본을 만들지 않는다.</summary>
    public ReadOnlySpan<uint> Serials => _state.Serials;
    /// <summary>기존 같은 트리/본문과 현재 이름/모드/번역을 연결하며 노드를 미리 만들지 않는다.</summary>
    public HostWarningMessages(GumpButtonTree tree, HostHtmlText text, Func<double> now, Action sound,
        MessageGumpHooks context, Func<bool> suppressed, Action changed)
    {
        ArgumentNullException.ThrowIfNull(tree); ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(sound); ArgumentNullException.ThrowIfNull(context); ArgumentNullException.ThrowIfNull(suppressed); ArgumentNullException.ThrowIfNull(changed);
        if (!ReferenceEquals(tree, text.Tree)) throw new ArgumentException("메시지와 실제 공통 Text 트리 불일치", nameof(text));
        _tree = tree; _text = text; _now = now; _changed = changed;
        _message = new(tree.Create, new()
        {
            Node = Node, ConstructText = token => { text.Single.Construct(token, 0, 0, 0, 0); ((WarningNode)Node(token)!).TextConstructed = true; },
            Challenge = context.Challenge, PlayerName = context.PlayerName, ChallengePlayerName = context.ChallengePlayerName,
            PlayerText = context.PlayerText, ChallengePlayerText = context.ChallengePlayerText, Translate = context.Translate,
            Battle = context.Battle, GameTimeSeconds = context.GameTimeSeconds, Style = Style,
            WarningSound = sound, WallSeconds = now, Idle = tree.Lifetime.SetIdle, Fit = text.Single.Fit,
        });
        _board = new(_state, new()
        {
            Suppressed = suppressed, Lookup = Lookup, Kill = token => { tree.Lifetime.Kill(token); changed(); },
            CreateText = Create, Width = token => Width(Node(token)!.BaseWidth),
            Attach = (token, x, y) => tree.Tree.Attach(token, x, y, tree.Create.Entries[0], 0),
        });
        Action<uint>? priorIdle = tree.FrameHooks.Idle; var weak = new WeakReference<HostWarningMessages>(this);
        tree.FrameHooks.Idle = token =>
        {
            if (weak.TryGetTarget(out var owner) && !owner._disposed && owner.Node(token) is not null) owner.Idle(token);
            else (priorIdle ?? throw new InvalidOperationException("메시지 외 실제 Gump Idle 미연결"))(token);
        };
    }
    /// <summary>원문 ftol 폭이 int 물리 밖이면 부착 전에 실패한다.</summary>
    private static int Width(float value) => float.IsFinite(value) && value >= 0 && (double)value <= int.MaxValue
        ? (int)value : throw new ArgumentOutOfRangeException(nameof(value), "메시지 원문 ftol 폭 범위");
    /// <summary>같은 실제 StyleText 체인에 현재 BYTE 문장을 작성한다.</summary>
    private void Style(uint token, string value)
    {
        var node = (WarningNode)(Node(token) ?? throw new InvalidOperationException("메시지 현재 Text 없음"));
        node.Source = value; _text.Style.Parse(ref node.Head, Encoding.Latin1.GetBytes(HostSaveFortDialog.DisplayLatin1(value)), node.TextContext);
    }
    /// <summary>같은 파생 할당/생성/예외 반납만 수행하며 표가 serial/부착을 담당한다.</summary>
    private MessageBoardRecord Create(int kind, int player, int parameter, string? source)
    {
        uint token = _tree.WithNodeOwner(this, () => _tree.AllocateNode(new WarningNode()));
        // 배열의 암시 변환이 원문 NULL을 빈 ReadOnlyMemory로 바꾸지 않도록 nullable을 명시한다.
        ReadOnlyMemory<byte>? actualSource = null;
        if (source is not null) actualSource = Encoding.Latin1.GetBytes(source);
        try { _message.Construct(token, kind, player, parameter, actualSource); }
        catch
        {
            if (Node(token) is WarningNode { TextConstructed: true }) _tree.Lifetime.Destroy(token);
            else _tree.ReleaseUnregistered(token);
            throw;
        }
        MessageGumpNode node = Node(token)!; return new(token, node.Serial, kind, player, parameter);
    }
    /// <summary>현재 루트의 비dead 직계 자식만 따라가며 다른 UI를 메시지로 해석하지 않는다.</summary>
    public MessageBoardRecord? Lookup(uint serial)
    {
        uint root = _tree.Create.Entries[0]; if (root == 0) return null; int visited = 0;
        // 같은 형제 링크를 매번 읽고 공통1000칸보다 긴 순환은 명시 거부한다.
        for (uint token = _tree.Node(root)!.Child; token != 0; token = _tree.Node(token)!.Next)
        {
            if (++visited > GumpCreateState.RegistryCapacity) throw new InvalidOperationException("메시지 직계 자식 순환");
            GumpCreateNode node = _tree.Node(token)!;
            if (node.Serial == serial && (node.Flags & 0x10000) == 0 && Node(token) is { } message)
                return new(token, serial, message.Kind, message.Player, message.Parameter);
        }
        return null;
    }
    /// <summary>현재 폭만 갱신하고 같은20칸/기존 루트 메시지는 보존한다.</summary>
    public void ShowText(int kind, int player, bool enabled, int parameter, string? source)
    {
        ObjectDisposedException.ThrowIf(_disposed, this); _state.ScreenWidth = _tree.Create.ScreenWidth;
        _board.ShowText(kind, player, enabled, parameter, source);
    }
    /// <summary>원문 Script Warning의 종류17/플레이어0/표시1이다.</summary>
    public void Add(string source) => ShowText(17, 0, true, 0, source);
    /// <summary>원문 NULL 경고 주소를 유효한 빈 문자열과 구별한다.</summary>
    public void AddNull() => ShowText(17, 0, true, 0, null);
    /// <summary>정지 안내는 종류11/플레이어0의 같은 표시/제거다.</summary>
    public void PauseStatus(bool enabled) => ShowText(11, 0, enabled, 0, "");
    /// <summary>게임 시계 안내는 종류16/플레이어1의 같은 표시다.</summary>
    public void GameTimeStatus() => ShowText(16, 1, true, 0, "");
    /// <summary>전투/접속 안내의 같은 실제 종류/Player/parameter다.</summary>
    public void BattleStatus(int kind, int player, int parameter) => ShowText(kind, player, true, parameter, "");
    /// <summary>섬 경고12를 포함해 같은 키의 실제 지연 Kill을 요청한다.</summary>
    public void Remove(int kind, int player, int parameter) => ShowText(kind, player, false, parameter, "");
    /// <summary>기한0은 시계도 읽지 않고 나머지는 현재 기한과 벽시각을 비교한다.</summary>
    private void Idle(uint token)
    {
        double deadline = Node(token)!.Deadline;
        if (deadline != 0 && MessageBoard.WarningExpired(deadline, _now())) { _tree.Lifetime.Kill(token); _changed(); }
    }
    /// <summary>다른 UI를 보존하고 자기 노드만 공통 수명으로 반납하며 serial은 stale로 남긴다.</summary>
    public void Close()
    {
        // 부분 생성/미부착 노드도 같은 할당 owner 표에서 찾는다.
        foreach (uint token in _tree.OwnedNodes(this)) if (Node(token) is { } node && (node.Flags & 0x10000) == 0) _tree.Lifetime.Kill(token);
        _tree.Lifetime.Cleanup();
        // 등록 전 생성 실패의 실제 할당만 별도로 반납한다.
        foreach (uint token in _tree.OwnedNodes(this)) _tree.ReleaseUnregistered(token);
    }
    /// <summary>실제 노드를 정리한 뒤 약한 Idle 대여를 비활성화한다.</summary>
    public void Dispose() { if (_disposed) return; Close(); _disposed = true; }
}
