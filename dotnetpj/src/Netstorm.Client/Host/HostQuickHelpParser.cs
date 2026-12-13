using System.Text;
using Netstorm.Client.Gump;

namespace Netstorm.Client.Host; // 전용 도움말 파서와 실제 본문·링크 저장소를 함께 유지한다.

/// <summary>QuickHelp 전용 HTML 결과와 링크를 같은 본문 노드의 수명에 연결한다.</summary>
public sealed class HostQuickHelpParser
{
    /// <summary>실제 본문 생성·수명을 소유한다.</summary>
    private readonly HostQuickHelpBodies _bodies;
    /// <summary>같은 본문 노드와 공통 수명이다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>다른 HTML과 공유하는 현재 파서 전역이다.</summary>
    private readonly HtmlTextParserGlobals _globals;
    /// <summary>살아 있는 본문별 실제 링크 바이트와 별칭이다.</summary>
    private readonly Dictionary<uint, HtmlLinkTextState> _links = [];

    /// <summary>현재 공통 트리·본문 및 파서 전역을 빌리고 본문 반환 때 링크도 반납한다.</summary>
    /// <param name="bodies">실제 본문 노드 소유자다.</param>
    /// <param name="tree">본문이 속한 같은 공통 트리다.</param>
    /// <param name="globals">현재 HTML이 공유하는 파서 전역이다.</param>
    public HostQuickHelpParser(HostQuickHelpBodies bodies, GumpButtonTree tree, HtmlTextParserGlobals globals)
    {
        ArgumentNullException.ThrowIfNull(bodies); ArgumentNullException.ThrowIfNull(tree); ArgumentNullException.ThrowIfNull(globals);
        if (!ReferenceEquals(bodies.Tree, tree)) throw new ArgumentException("도움말 본문과 파서의 공통 트리 불일치", nameof(tree));
        _bodies = bodies; _tree = tree; _globals = globals;
        Action<uint> release = _tree.LifetimeHooks.Release ?? throw new InvalidOperationException("도움말 링크의 실제 반납 장치 없음");
        _tree.LifetimeHooks.Release = token => { release(token); _links.Remove(token); };
    }

    /// <summary>현재 살아 있는 같은 도움말 본문만 읽는다.</summary>
    /// <param name="token">도움말 본문 토큰이다.</param>
    /// <returns>같은 실제 본문 노드다.</returns>
    private HtmlBodyGumpNode Node(uint token)
    {
        if (!_bodies.Owns(token) || _tree.Node(token) is not HtmlBodyGumpNode node || (node.Flags & 0x10000u) != 0)
            throw new ArgumentOutOfRangeException(nameof(token), "도움말 HTML의 현재 본문 없음");
        return node;
    }

    /// <summary>원본 전용 파서를 실행하고 결과와 링크를 같은 실제 8192바이트 본문에 기록한다.</summary>
    /// <param name="body">같은 살아 있는 본문 토큰이다.</param>
    /// <param name="type">도움말 대상 TYPE이며 0은 일반 주제다.</param>
    /// <param name="topic">선택할 원본 주제 이름이다.</param>
    /// <param name="stream">실제 파일 스트림을 사용하는지 나타낸다.</param>
    /// <param name="source">실제 도움말 파일의 원본 바이트 문자열이다.</param>
    /// <param name="mode">현재 도움말 창과 공유하는 정보 모드다.</param>
    /// <param name="mana">현재 마나 그림의 타입과 프레임 표다.</param>
    /// <param name="hooks">현재 TYPE·정보 창·번역과 파일 효과다.</param>
    /// <param name="basic">공통 HTML 명령·조건·그림·배경 효과다.</param>
    public void Render(uint body, uint type, string topic, bool stream, string source, QuickHelpHtmlState mode,
        ManaPictureState mana, QuickHelpHtmlHooks hooks, HtmlTextParserHooks basic)
    {
        ArgumentNullException.ThrowIfNull(topic); ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(mode);
        ArgumentNullException.ThrowIfNull(mana); ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(basic);
        HtmlBodyGumpNode node = Node(body);
        if (!_links.TryGetValue(body, out HtmlLinkTextState? links))
        {
            links = new() { Base = _tree.AllocateQuickHelpLinkBase(), Capacity = HtmlBodyGumpNode.Capacity };
            _links.Add(body, links);
        }
        links.Cursor = 0;
        var effects = new HtmlTextParserHooks { Command = basic.Command, Condition = basic.Condition, Picture = basic.Picture, Background = basic.Background };
        HtmlLinkText.BindHtmlLinkText(effects, links);
        var parser = new QuickHelpHtml(new(), _globals, mode, type, topic, stream, mana, hooks, effects, links);
        _bodies.Body.Parse(body, new HtmlBodyParserHooks
        {
            HasOutput = () => false,
            Bind = (_, bytes) => { links.Bytes.Clear(); links.Bytes.AddRange(bytes.ToArray()); },
            Run = () =>
            {
                string result = parser.Parse(source, HtmlBodyGumpNode.Capacity);
                byte[] bytes = Encoding.Latin1.GetBytes(result);
                if (bytes.Length >= node.Body.Length || links.Bytes.Count > node.Links.Length) throw new ArgumentException("도움말 HTML 본문 또는 링크의 실제 범위 초과");
                bytes.CopyTo(node.Body, 0); node.Body[bytes.Length] = 0; links.Bytes.CopyTo(node.Links, 0);
            }
        });
    }

    /// <summary>살아 있는 전용 도움말 본문의 현재 링크 토큰을 해석한다.</summary>
    /// <param name="token">본문 링크 영역에 속한 토큰이다.</param>
    /// <param name="text">일치하면 같은 실제 원본 대상 문자열이다.</param>
    /// <returns>살아 있는 본문이 토큰을 소유하면 참이다.</returns>
    public bool TryResolveLink(uint token, out string text)
    {
        // 각 본문의 원본 8192바이트 범위와 실제 노드 수명을 함께 확인한다.
        foreach (var (body, links) in _links)
        {
            if (token < links.Base || token - links.Base >= HtmlBodyGumpNode.Capacity) continue;
            if (!_bodies.Owns(body) || _tree.Node(body) is not HtmlBodyGumpNode node || (node.Flags & 0x10000u) != 0) break;
            text = HtmlLinkText.ResolveHtmlLink(links, token); return true;
        }
        text = ""; return false;
    }
}
