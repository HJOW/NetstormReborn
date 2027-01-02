using System.Text;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 서버 주소의 원문 바이트 판독만 수행하며 통신 장치를 열지 않는다.
namespace Netstorm.Client;

/// <summary>원문 지역80BYTE에서 선택한 host와 별도 DWORD 포트다.</summary>
/// <param name="Host">첫 성공 패턴의 콜론 앞 그룹 또는 원래 C문자열이다.</param>
/// <param name="Port">명시 포트가 비영이면 마지막에 이를 적용한 현재 포트다.</param>
public readonly record struct RootServerEndpoint(string Host, uint Port);

/// <summary>00458e70/004b3ed0의 두 고정 패턴과 현재 출력 물리를 그대로 판독한다.</summary>
public static class RootServerRecords
{
    /// <summary>첫 NUL 뒤의 실제 저장소를 C문자열 입력에 포함하지 않는다.</summary>
    private static ReadOnlySpan<byte> Text(ReadOnlySpan<byte> text)
    {
        int end = text.IndexOf((byte)0);
        return end < 0 ? text : text[..end];
    }

    /// <summary>GetMatch의 최대 count 복사와 마지막 NUL만 현재 목적 span에 쓴다.</summary>
    private static void Copy(Span<byte> target, ReadOnlySpan<byte> source)
    {
        if (target.IsEmpty) return;
        int count = Math.Min(target.Length - 1, source.Length);
        source[..count].CopyTo(target); target[count] = 0;
    }

    /// <summary>유효 행 parser의 출력만0으로 만든 뒤 첫 세미콜론과 선택 subscriber의 원문 atol을 해석한다.</summary>
    public static void Read(ReadOnlySpan<byte> record, Span<byte> endpoint, Span<byte> name, IntBox? subscriber)
    {
        endpoint.Clear(); name.Clear();
        if (subscriber is not null) subscriber.Value = 0;
        record = Text(record);
        int first = record.IndexOf((byte)';');
        if (first < 0) return;
        ReadOnlySpan<byte> tail = record[(first + 1)..];
        int second = tail.IndexOf((byte)';');
        Copy(endpoint, record[..first]); Copy(name, second < 0 ? tail : tail[..second]);
        if (subscriber is not null)
        {
            ReadOnlySpan<byte> suffix = second < 0 ? [] : tail[(second + 1)..];
            int newline = suffix.IndexOf((byte)'\n');
            if (newline >= 0) suffix = suffix[..newline];
            Span<byte> temporary = stackalloc byte[80]; temporary.Clear(); Copy(temporary, suffix);
            subscriber.Value = ConfigNumbers.ParseLong(Encoding.Latin1.GetString(Text(temporary)));
        }
    }

    /// <summary>첫 성공한 콜론/숫자 패턴을 선택하고 매치가 없을 때 현재 기본 포트를 조회한 뒤 명시 포트를 적용한다.</summary>
    public static RootServerEndpoint Resolve(ReadOnlySpan<byte> input, uint port, Func<int>? configuredPort)
    {
        ReadOnlySpan<byte> text = Text(input);
        if (text.Length >= 80) throw new ArgumentOutOfRangeException(nameof(input), "원문 root endpoint 지역80BYTE 물리 부족");
        string host = Encoding.Latin1.GetString(text); uint selected = 0; bool matched = false;
        int begin = 0;
        // 실패한 콜론을 가로질러 host를 합치지 않고 왼쪽부터 첫 성공 패턴만 선택한다.
        for (int colon = text.IndexOf((byte)':'); colon >= 0;)
        {
            if (colon + 1 < text.Length && text[colon + 1] is >= (byte)'0' and <= (byte)'9')
            {
                int end = colon + 1;
                // 연속된 십진 숫자 그룹만 탐욕적으로 소비한다.
                while (end < text.Length && text[end] is >= (byte)'0' and <= (byte)'9') end++;
                host = Encoding.Latin1.GetString(text[begin..colon]);
                selected = unchecked((uint)ConfigNumbers.ParseLong(Encoding.Latin1.GetString(text[(colon + 1)..end])));
                matched = true; break;
            }
            begin = colon + 1;
            int relative = text[begin..].IndexOf((byte)':');
            colon = relative < 0 ? -1 : begin + relative;
        }
        if (!matched) selected = unchecked((uint)(configuredPort ?? throw new InvalidOperationException("현재 rootServerBasePort 조회 미연결"))());
        if (port != 0) selected = port;
        return new(host, selected);
    }

    /// <summary>
    /// 사용자가 입력한 멀티플레이어 서버 주소 <c>IPv4[:포트]</c>를 DNS 조회 없이 검사·정규화한다. 앞뒤 수평 공백만 허용하고,
    /// 네 개의 십진 옥텟(0..255, 첫 옥텟 1..223 유니캐스트)과 선택 포트(1..65535, 생략 시 <paramref name="defaultPort"/>)만 받는다.
    /// </summary>
    /// <param name="text">입력 문자열이다.</param>
    /// <param name="defaultPort">포트 생략 시 쓸 현재 <c>rootServerBasePort</c>다.</param>
    /// <returns>정규화한 host(앞자리 0 제거)와 포트다.</returns>
    /// <exception cref="ArgumentException">형식·범위가 맞지 않으면 던진다(호출자는 값을 저장하거나 소켓에 넘기지 않는다).</exception>
    /// <remarks>근거: cpppj client/RootServerEndpoint.cpp ParseMultiplayerServerAddress(CP1561, AGENTS 3차 `3ab4e9c36`). 2026-12-24 DN 2.439 DN-MPIP-1에서 추가했다.</remarks>
    public static RootServerEndpoint ParseMultiplayerServerAddress(string text, int defaultPort)
    {
        ArgumentNullException.ThrowIfNull(text);
        string value = text.Trim(' ', '\t');
        if (value.Length == 0 || value.Length >= 80 || value.Contains('\0')) throw new ArgumentException("멀티플레이 서버 주소는 IPv4[:포트] 형식이어야 합니다", nameof(text));
        int colon = value.IndexOf(':');
        string host = colon < 0 ? value : value[..colon];
        var normalized = new StringBuilder();
        int begin = 0; uint first = 0;
        // 정확히 네 개의 십진 옥텟 전체를 소비한다.
        for (int index = 0; index < 4; index++)
        {
            int end = index == 3 ? host.Length : host.IndexOf('.', begin);
            if (end < 0 || end <= begin) throw new ArgumentException("멀티플레이 서버 IPv4 필드가 부족합니다", nameof(text));
            uint octet = Digits(host, begin, end, 255) ?? throw new ArgumentException("멀티플레이 서버 IPv4 필드 범위 오류", nameof(text));
            if (index == 0) first = octet;
            if (index != 0) normalized.Append('.');
            normalized.Append(octet.ToString(System.Globalization.CultureInfo.InvariantCulture));
            begin = end + 1;
        }
        if (first == 0 || first >= 224) throw new ArgumentException("멀티플레이 서버에는 유니캐스트 IPv4 주소를 입력해야 합니다", nameof(text));
        uint port;
        if (colon < 0)
        {
            if (defaultPort is < 1 or > 65535) throw new ArgumentException("멀티플레이 서버 기본 포트 범위 오류", nameof(defaultPort));
            port = (uint)defaultPort;
        }
        else
        {
            uint? parsed = Digits(value, colon + 1, value.Length, 65535);
            if (parsed is null or 0) throw new ArgumentException("멀티플레이 서버 포트는 1..65535 범위여야 합니다", nameof(text));
            port = parsed.Value;
        }
        return new RootServerEndpoint(normalized.ToString(), port);
    }

    /// <summary>[begin,end) 구간이 비어 있지 않은 십진 숫자만으로 되어 있고 maximum 이하이면 값을, 아니면 null을 돌려준다(부호·공백 불가).</summary>
    private static uint? Digits(string text, int begin, int end, uint maximum)
    {
        if (end <= begin) return null;
        ulong value = 0;
        // 숫자만 허용하며 범위를 넘으면 곧바로 실패한다.
        for (int i = begin; i < end; i++)
        {
            char c = text[i];
            if (c is < '0' or > '9') return null;
            value = value * 10 + (uint)(c - '0');
            if (value > maximum) return null;
        }
        return (uint)value;
    }
}
