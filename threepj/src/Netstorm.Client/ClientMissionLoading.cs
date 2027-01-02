using Netstorm.Client.Gump;

// 진행 안내의 현재 HTML serial과 본문 갱신 순서를 원문대로 처리한다.
namespace Netstorm.Client;

/// <summary>MissionLoadingMessage.cpp의 현재 HTML 장치 경계다.</summary>
public sealed class ClientMissionLoadingHooks
{
    /// <summary>기본 버튼을 추가할 때만 현재 Cancel을 번역한다.</summary>
    public Func<string>? CancelText { get; init; }
    /// <summary>현재 serial의 실제 살아 있는 창 토큰을 찾는다.</summary>
    public Func<uint, uint>? FindSerial { get; init; }
    /// <summary>지정 토큰의 현재 전체 HTML 노드를 조회한다.</summary>
    public Func<uint, HtmlWindowGumpNode>? Node { get; init; }
    /// <summary>현재 메타데이터를 처리하고 변경된 같은 본문을 반환한다.</summary>
    public Func<uint, string, string>? Metadata { get; init; }
    /// <summary>현재 전체 HTML 부모의 본문을 설정한다.</summary>
    public Action<uint, string>? Body { get; init; }
    /// <summary>현재 본문·플래그·요청 크기로 창을 생성하고 실제 serial을 반환한다.</summary>
    public Func<string, uint, int, int, uint>? Create { get; init; }
}

/// <summary>진행 안내의 원본 본문·기존 창 갱신·신규 창 생성을 처리한다.</summary>
public static class ClientMissionLoading
{
    /// <summary>선택한 실제 하위 장치만 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("진행 안내의 실제 선택 장치 미연결");
    /// <summary>원문 C 문자열의 첫 NUL 앞 바이트를 읽는다.</summary>
    private static string Text(string value) { ArgumentNullException.ThrowIfNull(value); int end = value.IndexOf('\0'); return end < 0 ? value : value[..end]; }
    /// <summary>실제 임시 버퍼의 끝 NUL을 포함한 1024바이트 한계를 검사한다.</summary>
    private static void Check(string value)
    {
        if (value.Length >= 1024) throw new ArgumentOutOfRangeException(nameof(value), "진행 안내의 실제1024BYTE 범위 초과");
        // 표시 문자열은 바이트 하나당 Latin1 문자 하나로 전달한다.
        foreach (char ch in value) if (ch > 255) throw new ArgumentException("진행 안내의 실제 BYTE 범위 초과", nameof(value));
    }
    /// <summary>현재 창의 갱신 깊이를 올리고 메타·본문 뒤 현재 깊이를 다시 읽어 내린다.</summary>
    private static void Update(uint token, string source, ClientMissionLoadingHooks hooks)
    {
        HtmlWindowGumpNode node = Need(hooks.Node)(token); node.UpdateDepth = unchecked(node.UpdateDepth + 1);
        source = Text(Need(hooks.Metadata)(token, source)); Check(source); Need(hooks.Body)(token, source);
        node = Need(hooks.Node)(token); node.UpdateDepth = unchecked(node.UpdateDepth - 1);
    }

    /// <summary>현재 포맷 본문에 줄바꿈과 필요한 기본 Cancel 버튼을 붙인다.</summary>
    /// <param name="formatted">이미 원문 방식으로 서식화한 BYTE 문자열이다.</param>
    /// <param name="cancelText">기본 버튼 선택 시 현재 Cancel 번역을 읽는다.</param>
    /// <returns>메타데이터를 포함한 같은 임시 본문이다.</returns>
    public static string BuildBody(string formatted, Func<string>? cancelText)
    {
        string body = Text(formatted); Check(body);
        if (body.Length == 0 || body[^1] != '\n') body += '\n'; Check(body);
        if (!body.StartsWith("~.", StringComparison.Ordinal) && !body.Contains("$Button", StringComparison.Ordinal))
        {
            body += "$ButtonInstant="; body += Text(Need(cancelText)()); body += ",LeaveBattle,3"; Check(body);
        }
        return body;
    }

    /// <summary>현재 transient를 갱신하거나 실제 새 창의 반환 serial을 보존한다.</summary>
    /// <param name="state">같은 Client의 실제 HTML 전역이다.</param>
    /// <param name="formatted">현재 진행 메시지의 BYTE 문자열이다.</param>
    /// <param name="hooks">선택한 현재 HTML 하위 장치다.</param>
    /// <returns>갱신 또는 생성한 실제 serial이다.</returns>
    public static uint Show(HtmlWindowGumpState state, string formatted, ClientMissionLoadingHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        string source = BuildBody(formatted, hooks.CancelText); uint existing = Need(hooks.FindSerial)(state.TransientSerial);
        if (existing != 0)
        {
            Update(existing, source, hooks); state.TransientSerial = Need(hooks.Node)(existing).Serial; return state.TransientSerial;
        }
        uint created = Need(hooks.Create)(source, 0, 400, 30); uint current = Need(hooks.FindSerial)(state.CreatedSerial);
        if (current != 0) Update(current, source, hooks);
        state.TransientSerial = created; return created;
    }
}
