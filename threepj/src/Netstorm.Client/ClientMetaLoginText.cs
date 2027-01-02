using System.Text;

// 메타 로그인 실패의 지역 256바이트 CRT 문자열 서식을 해석한다.
namespace Netstorm.Client;

/// <summary>NativeMetaConnectedState.cpp의 한 문자열 인자 snprintf 경계다.</summary>
public static class ClientMetaLoginText
{
    /// <summary>원문 C 문자열의 첫 NUL 앞을 읽으며 실제 바이트 표현을 요구한다.</summary>
    private static string Bytes(string value)
    {
        ArgumentNullException.ThrowIfNull(value); int end = value.IndexOf('\0'); string text = end < 0 ? value : value[..end];
        // 표시 문자열은 원문과 같은 Latin1 바이트를 담고 있어야 한다.
        foreach (char ch in text) if (ch > 255) throw new ArgumentException("메타 로그인 서식의 실제 BYTE 범위 초과", nameof(value));
        return text;
    }

    /// <summary>문자열 한 인자와 리터럴 백분율의 CRT 상수 폭·정밀도를 지역 256바이트에 적용한다.</summary>
    /// <param name="pattern">현재 번역의 실제 BYTE 서식이다.</param>
    /// <param name="value">현재 이유의 실제 BYTE 문자열이다.</param>
    /// <returns>NUL을 제외하고 255바이트 이하인 결과다.</returns>
    public static string Format(string pattern, string value)
    {
        pattern = Bytes(pattern); var output = new StringBuilder(); bool consumed = false;
        // 원문 서식 바이트만 순서대로 해석하며 이유 문자열은 다시 해석하지 않는다.
        for (int at = 0; at < pattern.Length; at++)
        {
            if (pattern[at] != '%') { output.Append(pattern[at]); continue; }
            if (++at < pattern.Length && pattern[at] == '%') { output.Append('%'); continue; }
            bool left = false;
            // 문자열에 적용되는 왼쪽 정렬과 허용된 나머지 CRT 상수 플래그를 읽는다.
            while (at < pattern.Length && "-+ 0#".Contains(pattern[at])) { left |= pattern[at] == '-'; at++; }
            int width = 0;
            // 실제 지역 출력의 상한보다 큰 폭은 해당 위치에서 거부한다.
            while (at < pattern.Length && char.IsAsciiDigit(pattern[at])) { width = checked(width * 10 + pattern[at++] - '0'); if (width >= 256) throw new ArgumentOutOfRangeException(nameof(pattern), "메타 로그인 서식 폭 초과"); }
            int? precision = null;
            if (at < pattern.Length && pattern[at] == '.')
            {
                at++; int count = 0;
                // 현재 상수 정밀도만 읽으며 제공하지 않은 동적 인자는 요구하지 않는다.
                while (at < pattern.Length && char.IsAsciiDigit(pattern[at])) count = checked(count * 10 + pattern[at++] - '0');
                precision = count;
            }
            if (at >= pattern.Length || pattern[at] != 's' || consumed) throw new ArgumentException("메타 로그인 단일 문자열 외 CRT 서식 미연결", nameof(pattern));
            consumed = true; value = Bytes(value); string text = precision is { } limit && value.Length > limit ? value[..limit] : value;
            if (text.Length < width) text = left ? text.PadRight(width) : text.PadLeft(width);
            output.Append(text);
        }
        if (output.Length >= 256) throw new ArgumentOutOfRangeException(nameof(pattern), "메타 로그인 지역256BYTE 출력 초과");
        return output.ToString();
    }
}
