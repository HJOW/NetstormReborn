using System.Globalization;
using System.Text;

// 재접속 질문의 두 CRT 서식 결과를 실제 표시 BYTE 문자열로 보유한다.
namespace Netstorm.Client;

/// <summary>UberEditor.inc의 지역256BYTE 버튼과8192BYTE 질문 서식을 현재 번역에 적용한다.</summary>
public static class StartupStateText
{
    /// <summary>원문 C 문자열이 보는 첫 NUL 앞만 소비한다.</summary>
    private static string Text(string value) { int end = value.IndexOf('\0'); return end < 0 ? value : value[..end]; }
    /// <summary>실제 두 문자열 인자만 버튼 서식에 전달한다.</summary>
    public static string FormatButtons(string pattern, string yes, string no) => Format(pattern, null, [Text(yes), Text(no)], 256);
    /// <summary>이미 float32로 저장한 분의 double 승격값과 버튼 문자열을 질문 서식에 전달한다.</summary>
    public static string FormatWarning(string pattern, double minutes, string buttons) => Format(pattern, minutes, [Text(buttons)], 8192);
    /// <summary>원문이 허용한 %%/상수 폭·정밀도의 f,s만 읽고 공급한 두 인자의 순서를 검사한다.</summary>
    private static string Format(string pattern, double? number, string[] strings, int capacity)
    {
        pattern = Text(pattern); var output = new StringBuilder(); int argument = 0, textIndex = 0;
        // 서식 문자열만 해석하며 공급한 인자의 %나 NUL 뒤를 다시 서식으로 읽지 않는다.
        for (int at = 0; at < pattern.Length; at++)
        {
            if (pattern[at] != '%') { output.Append(pattern[at]); continue; }
            if (++at < pattern.Length && pattern[at] == '%') { output.Append('%'); continue; }
            bool left = false, plus = false, space = false, zero = false, alternate = false;
            // CRT 상수 flags의 중복과 조합을 원래 우선순위대로 보관한다.
            while (at < pattern.Length && "-+ 0#".Contains(pattern[at]))
            {
                char flag = pattern[at++]; left |= flag == '-'; plus |= flag == '+'; space |= flag == ' '; zero |= flag == '0'; alternate |= flag == '#';
            }
            int width = 0;
            // 실제 지역 출력 한계를 넘는 상수 폭은 출력 생성 전에 거부한다.
            while (at < pattern.Length && char.IsAsciiDigit(pattern[at])) { width = checked(width * 10 + pattern[at++] - '0'); if (width >= capacity) throw new ArgumentException("재접속 서식 폭의 실제 출력 범위 초과"); }
            int? precision = null;
            if (at < pattern.Length && pattern[at] == '.')
            {
                at++; int value = 0;
                // 동적 폭 인자는 공급하지 않으며 실제 상수 정밀도만 읽는다.
                while (at < pattern.Length && char.IsAsciiDigit(pattern[at])) { value = checked(value * 10 + pattern[at++] - '0'); if (value >= capacity) throw new ArgumentException("재접속 서식 정밀도의 실제 출력 범위 초과"); }
                precision = value;
            }
            if (at == pattern.Length || argument >= 2) throw new ArgumentException("재접속 질문 번역 인자 서식 오류");
            string formatted; bool numeric = number.HasValue && argument == 0;
            if (numeric)
            {
                if (pattern[at] != 'f') throw new ArgumentException("재접속 질문 첫 인자는 실제 double f여야 함");
                int digits = precision ?? 6; formatted = number!.Value.ToString("F" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                if (alternate && digits == 0) formatted += ".";
                if (!formatted.StartsWith('-') && (plus || space)) formatted = (plus ? "+" : " ") + formatted;
            }
            else
            {
                if (pattern[at] != 's' || textIndex == strings.Length) throw new ArgumentException("재접속 질문의 실제 문자열 인자 순서 오류");
                formatted = strings[textIndex++]; if (precision is { } count && formatted.Length > count) formatted = formatted[..count];
            }
            if (formatted.Length < width)
            {
                int padding = width - formatted.Length;
                if (left) formatted += new string(' ', padding);
                else if (numeric && zero && formatted.Length != 0 && formatted[0] is '+' or '-' or ' ') formatted = formatted[0] + new string('0', padding) + formatted[1..];
                else formatted = new string(numeric && zero ? '0' : ' ', padding) + formatted;
            }
            output.Append(formatted); argument++;
        }
        if (argument != 2 || textIndex != strings.Length || output.Length >= capacity) throw new ArgumentException("재접속 서식의 실제 인자 수/지역 출력 범위 오류");
        return output.ToString();
    }
}
