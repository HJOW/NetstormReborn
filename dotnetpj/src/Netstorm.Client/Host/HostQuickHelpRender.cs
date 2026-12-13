using System.Text;
using System.Globalization;
using Netstorm.Client.Gump;

namespace Netstorm.Client.Host; // 전용 도움말의 현재 TYPE 정보와 정보 창을 실제 본문 파서에 연결한다.

/// <summary>현재 Client가 제공하는 TYPE·번역·파일 효과다.</summary>
public sealed class HostQuickHelpRenderDevices
{
    /// <summary>현재 TYPE의 실제 도움말 정보다.</summary>
    public required Func<uint, QuickHelpTypeInfo> Type { get; init; }
    /// <summary>현재 TYPE의 실제 설명이다.</summary>
    public required Func<uint, string> Description { get; init; }
    /// <summary>현재 TYPE의 실제 최대 체력이다.</summary>
    public required Func<uint, int> HitPoints { get; init; }
    /// <summary>현재 언어의 원본 표시 바이트 번역이다.</summary>
    public required Func<string, string> Translate { get; init; }
    /// <summary>현재 설정의 원본 표시 바이트 값이다.</summary>
    public required Func<string, string> Config { get; init; }
    /// <summary>현재 설정 변수를 원본 표시 바이트에서 치환한다.</summary>
    public required Func<string, string> Substitute { get; init; }
    /// <summary>실제 마나 그림 TYPE 번호다.</summary>
    public required Func<uint> ManaType { get; init; }
    /// <summary>HTML 스크립트 명령을 같은 실제 큐에 넣는다.</summary>
    public required Action<string> Command { get; init; }
    /// <summary>선택된 실제 도움말 목록 스트림에 원본 바이트를 쓴다.</summary>
    public required Action<uint, string> Stream { get; init; }
}

/// <summary>QuickHelpHtml의 공통 HTML·현재 TYPE·정보 pane을 실제 창에 결합한다.</summary>
public sealed class HostQuickHelpRender
{
    /// <summary>본문과 정보 pane이 공유하는 공통 트리다.</summary>
    private readonly GumpButtonTree _tree;
    /// <summary>실제 정보 pane의 다중 줄 처리기다.</summary>
    private readonly HostHtmlText _text;
    /// <summary>같은 실제 본문과 링크 저장소의 파서다.</summary>
    private readonly HostQuickHelpParser _parser;
    /// <summary>현재 도움말 창의 파일 캐시와 정보 모드다.</summary>
    private readonly Func<QuickHelpWindowState> _window;
    /// <summary>현재 TYPE와 실제 외부 효과다.</summary>
    private readonly HostQuickHelpRenderDevices _devices;
    /// <summary>다른 HTML과 공유하는 현재 기본 파서 효과다.</summary>
    private readonly HtmlTextParserHooks _basic;

    /// <summary>동일 트리의 본문·정보 pane과 현재 HTML 전역을 결합한다.</summary>
    /// <param name="bodies">현재 전용 도움말 본문 소유자다.</param>
    /// <param name="text">동일 트리의 실제 다중 줄 장치다.</param>
    /// <param name="startup">현재 설정을 소유하는 시작 장치다.</param>
    /// <param name="globals">다른 HTML과 공유하는 실제 파서 전역이다.</param>
    /// <param name="window">현재 전용 창 상태를 읽는 함수다.</param>
    /// <param name="devices">현재 실제 TYPE·번역·명령·파일 효과다.</param>
    public HostQuickHelpRender(HostQuickHelpBodies bodies, HostHtmlText text, HostStartupScene startup,
        HtmlTextParserGlobals globals, Func<QuickHelpWindowState> window, HostQuickHelpRenderDevices devices)
    {
        ArgumentNullException.ThrowIfNull(bodies); ArgumentNullException.ThrowIfNull(text); ArgumentNullException.ThrowIfNull(startup);
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(window); ArgumentNullException.ThrowIfNull(devices);
        if (!ReferenceEquals(bodies.Tree, text.Tree)) throw new ArgumentException("도움말 출력의 공통 트리 불일치");
        _tree = text.Tree; _text = text; _window = window; _devices = devices;
        _parser = new HostQuickHelpParser(bodies, _tree, globals); _basic = new() { Command = (_, raw) => devices.Command(raw) };
        HtmlConditionEffect.BindHtmlConditionConfig(_basic, startup.Configuration);
        HtmlTextParser.BindHtmlPictureText(_basic); HtmlTextParser.BindHtmlBackground(_basic, globals);
    }

    /// <summary>같은 현재 본문의 살아 있는 링크 토큰을 해석한다.</summary>
    /// <param name="token">본문에서 발급한 원본 링크 토큰이다.</param>
    /// <param name="text">일치한 현재 원본 주제 문자열이다.</param>
    /// <returns>살아 있는 본문이 소유한 토큰이면 참이다.</returns>
    public bool TryResolveLink(uint token, out string text) => _parser.TryResolveLink(token, out text);

    /// <summary>원본 도움말의 문자열·정수 서식을 이미 번역된 인자로 작성한다.</summary>
    /// <param name="pattern">현재 원문 서식이다.</param>
    /// <param name="values">원문 순서의 문자열 또는 정수 인자다.</param>
    /// <returns>추가 번역 없이 작성한 표시 바이트다.</returns>
    private static string Format(string pattern, IReadOnlyList<PriestMenuArgument> values)
    {
        var result = new StringBuilder(); int argument = 0;
        // 현재 서식의 %s·%d·%%만 원문 순서대로 소비한다.
        for (int index = 0; index < pattern.Length; index++)
        {
            if (pattern[index] != '%') { result.Append(pattern[index]); continue; }
            if (++index >= pattern.Length) throw new InvalidOperationException("도움말 서식 끝 오류");
            if (pattern[index] == '%') { result.Append('%'); continue; }
            if (argument >= values.Count) throw new InvalidOperationException("도움말 서식 인자 부족");
            PriestMenuArgument value = values[argument++];
            if (pattern[index] == 's' && value.IsText) result.Append(value.Text);
            else if (pattern[index] == 'd' && !value.IsText) result.Append(value.Number.ToString(CultureInfo.InvariantCulture));
            else throw new InvalidOperationException("도움말 서식 또는 인자 오류");
        }
        if (argument != values.Count) throw new InvalidOperationException("도움말 서식 남은 인자");
        return result.ToString();
    }

    /// <summary>실제 본문과 정보 pane에 선택된 주제·현재 TYPE을 해석한다.</summary>
    /// <param name="body">현재 도움말 본문 토큰이다.</param>
    /// <param name="type">현재 TYPE이며 0은 일반 주제다.</param>
    /// <param name="topic">현재 원본 주제 이름이다.</param>
    /// <param name="pane">현재 실제 정보 다중 줄 토큰이다.</param>
    /// <param name="stream">실제 파일 스트림 토큰이며 0은 파일 출력을 하지 않는다.</param>
    public void Render(uint body, uint type, string topic, uint pane, uint stream)
    {
        QuickHelpWindowState state = _window() ?? throw new InvalidOperationException("도움말 현재 창 상태 없음");
        var hooks = new QuickHelpHtmlHooks
        {
            Type = () => _devices.Type(type), Description = () => _devices.Description(type), HitPoints = () => _devices.HitPoints(type),
            Translate = _devices.Translate, Config = _devices.Config, Substitute = _devices.Substitute, Print = Format,
            Stream = value => _devices.Stream(stream, value), Pane = () => _tree.Node(pane),
            PaneText = value => _text.Parser.Parse(pane, Encoding.Latin1.GetBytes(value)),
            PaneScroll = value => _text.Text.RequestScroll(pane, value), PanePush = () => _tree.Tree.Push(pane),
            PaneAttach = () => { var node = _tree.Node(pane) ?? throw new InvalidOperationException("도움말 정보 pane 없음"); _tree.TreeHooks.Attach!(pane, node.X, node.Y, 0, 0); }
        };
        _parser.Render(body, type, topic, stream != 0, state.HelpData ?? throw new InvalidOperationException("도움말 실제 파일 캐시 없음"),
            state.HtmlMode, new ManaPictureState { Type = _devices.ManaType() }, hooks, _basic);
    }
}
