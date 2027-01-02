using Netstorm.Core.Original;

namespace Netstorm.Client.Gump; // 원본 도움말 링크의 내부 주제·명령·외부 경계를 구별한다.

/// <summary>원본 토큰 규칙으로 읽은 프로토콜과 남은 본문이다.</summary>
/// <param name="Protocol">콜론을 포함하는 원본 프로토콜이며 없으면 빈 문자열이다.</param>
/// <param name="Body">토큰과 구분자를 소비한 뒤의 현재 본문이다.</param>
public readonly record struct HelpLinkAddress(string Protocol, string Body);

/// <summary>도움말 링크가 실제 선택한 소비자다.</summary>
public sealed class HelpLinkHooks
{
    /// <summary>원본 cmd 링크를 실제 스크립트 큐에 전달한다.</summary>
    public Action<string>? Script { get; set; }
    /// <summary>현재 창에서 내부 주제를 다시 연다.</summary>
    public Action<string, uint, uint>? Help { get; set; }
    /// <summary>외부 링크의 전체 원문·프로토콜·본문을 실제 외부 경계에 전달한다.</summary>
    public Action<string, string, string>? External { get; set; }
}

/// <summary>cpppj HelpLinkPolicy의 10.78 링크 해석과 분배다.</summary>
public static class HelpLinkPolicy
{
    /// <summary>선택된 실제 소비자가 없을 때만 실패한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("도움말 링크의 선택된 실제 장치 미연결");
    /// <summary>원본 C 문자열의 첫 NUL 앞만 읽는다.</summary>
    private static string Text(string value) { int end = value.IndexOf('\0'); return end < 0 ? value : value[..end]; }

    /// <summary>인용과 최대 78입력 바이트를 보존해 프로토콜과 본문을 나눈다.</summary>
    /// <param name="value">원본 표시 바이트 문자열이다.</param>
    /// <returns>원본 80·256바이트 버퍼에 들어가는 링크다.</returns>
    public static HelpLinkAddress Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value); value = Text(value); string protocol = "", body = value;
        if (value.Contains(':')) { var token = RawTextToken.Read(value, 0, ":"); protocol = token.Text + ':'; body = value[token.Next..]; }
        if (protocol.Length >= 80 || body.Length >= 256) throw new ArgumentOutOfRangeException(nameof(value), "도움말 링크의 원본 80/256바이트 범위 초과");
        return new(protocol, body);
    }

    /// <summary>실제 판본에서 cmd·내부 주제·외부 링크를 원본 순서로 분배한다.</summary>
    /// <param name="edition">현재 실제 원본 판본이다.</param>
    /// <param name="value">첫 NUL 앞의 원본 링크다.</param>
    /// <param name="hooks">선택된 실제 소비자다.</param>
    public static void Dispatch(OriginalEdition edition, string value, HelpLinkHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(value); ArgumentNullException.ThrowIfNull(hooks);
        if (edition != OriginalEdition.Patch1078) throw new ArgumentException("도움말 링크는 실제 10.78 판본 필요", nameof(edition));
        value = Text(value); var address = Parse(value);
        if (address.Protocol.StartsWith("cmd:", StringComparison.OrdinalIgnoreCase)) Need(hooks.Script)(address.Body);
        else if (address.Protocol.Length == 0 || address.Body.StartsWith('#')) Need(hooks.Help)(address.Body, 1, 0);
        else Need(hooks.External)(value, address.Protocol, address.Body);
    }
}
