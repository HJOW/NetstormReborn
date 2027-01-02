using System.Globalization;
using System.Text;

namespace Netstorm.Client.Gump; // 원문 메시지의 BYTE 단위 CRT 고정 인자 서식 영역이다.

/// <summary>MessageGump.cpp의 문자열/정수 인자와 원문256BYTE 출력 범위를 보존한다.</summary>
public static class MessageTextFormat
{
    /// <summary>직접 UTF-16 문자를 BYTE 서식으로 오해하지 않도록 현재 폰트 바이트 문자열을 확인한다.</summary>
    private static void Bytes(string value)
    {
        // 호스트 문자열은 Latin1로 원문 바이트를 일대일 운반하며 글꼴 인코딩은 호출 경계가 담당한다.
        foreach (char character in value) if (character > 255) throw new ArgumentException("메시지 서식은 실제 폰트 BYTE 문자열이어야 함", nameof(value));
    }
    /// <summary>원문 C 문자열의 첫 NUL 앞만 사용한다.</summary>
    private static string Cut(string value) { int end = value.IndexOf('\0'); return end < 0 ? value : value[..end]; }
    /// <summary>고정 이름 주소의 현재 첫 NUL까지 읽되 실제 필드 밖 조회를 거부한다.</summary>
    public static string CurrentName(ReadOnlyMemory<byte> value)
    {
        int end = value.Span.IndexOf((byte)0);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(value), "메시지 실제 이름 NUL 범위");
        return Encoding.Latin1.GetString(value.Span[..end]);
    }
    /// <summary>원문이 공급한 인자 종류만 허용하며 문자열 주소는 검증 뒤에 읽는다.</summary>
    private static void Validate(string pattern, string expected)
    {
        Bytes(pattern); int consumed = 0;
        // 미공급 가변 폭/추가 인자/%n을 실제 호스트 실행으로 넘기지 않는다.
        for (int index = 0; index < pattern.Length; index++)
        {
            if (pattern[index] != '%') continue;
            if (++index >= pattern.Length) throw new InvalidOperationException("메시지 잘린 서식");
            if (pattern[index] == '%') continue;
            if (pattern[index] == '-') index++;
            // 원문의 고정 폭 숫자와0 패딩 플래그를 읽는다.
            while (index < pattern.Length && pattern[index] is >= '0' and <= '9') index++;
            if (index < pattern.Length && pattern[index] == '.')
            {
                index++;
                // 정밀도는 원문 BYTE 상한이며 UTF-16 글자 수로 바꾸지 않는다.
                while (index < pattern.Length && pattern[index] is >= '0' and <= '9') index++;
            }
            if (index >= pattern.Length || consumed >= expected.Length || (pattern[index] != expected[consumed] && !(expected[consumed] == 'd' && pattern[index] == 'i')))
                throw new InvalidOperationException("메시지 실제 인자 형식/순서 범위");
            consumed++;
        }
    }
    /// <summary>원문 출력 버퍼보다 큰 폭은 할당하지 않고 같은 서식 실패 경계로 분리한다.</summary>
    private static int Number(string pattern, ref int index)
    {
        int value = 0;
        // 현재 폭/정밀도의 십진 숫자만 순서대로 소비한다.
        while (index < pattern.Length && pattern[index] is >= '0' and <= '9')
        {
            value = checked(value * 10 + pattern[index++] - '0');
        }
        return value;
    }
    /// <summary>검증된 실제 인자를 같은 순서로 소비하며 미사용 CRT 인자는 허용한다.</summary>
    private static string Render(string pattern, params object[] arguments)
    {
        var output = new StringBuilder(); int argument = 0;
        // 리터럴과 원문 변환 토큰을 한 번씩 순서대로 처리한다.
        for (int index = 0; index < pattern.Length;)
        {
            if (pattern[index] != '%') output.Append(pattern[index++]);
            else if (pattern[index + 1] == '%') { output.Append('%'); index += 2; }
            else
            {
                index++; bool left = pattern[index] == '-'; if (left) index++;
                bool zero = pattern[index] == '0' && !left; int width = Number(pattern, ref index), precision = -1;
                if (pattern[index] == '.') { index++; precision = Number(pattern, ref index); }
                char kind = pattern[index++]; object value = arguments[argument++]; string text;
                if (width >= 256) throw new ArgumentOutOfRangeException(nameof(pattern), "메시지 원문256BYTE 서식 폭 초과");
                if (kind == 's')
                {
                    text = (string)value; Bytes(text); text = Cut(text);
                    if (precision >= 0 && text.Length > precision) text = text[..precision];
                }
                else
                {
                    if (precision >= 256) throw new ArgumentOutOfRangeException(nameof(pattern), "메시지 원문256BYTE 정수 정밀도 초과");
                    int integer = (int)value; string digits = Math.Abs((long)integer).ToString(CultureInfo.InvariantCulture);
                    if (precision == 0 && integer == 0) digits = "";
                    if (precision > digits.Length) digits = digits.PadLeft(precision, '0');
                    string sign = integer < 0 ? "-" : "";
                    if (zero && precision < 0 && width > sign.Length + digits.Length) digits = digits.PadLeft(width - sign.Length, '0');
                    text = sign + digits;
                }
                output.Append(left ? text.PadRight(width) : text.PadLeft(width));
            }
            if (output.Length >= 256) throw new ArgumentOutOfRangeException(nameof(pattern), "메시지 원문256BYTE 서식 범위 초과");
        }
        return output.ToString();
    }
    /// <summary>NULL/빈 주소/첫 NUL과 한 문자열의 폭·정밀도·리터럴%를 보존한다.</summary>
    public static string Warning(string pattern, ReadOnlyMemory<byte>? source)
    {
        pattern = Cut(pattern); string text = source is { } bytes ? ViewText(bytes) : "(null)";
        Validate(pattern, "s"); return Render(pattern, text);
    }
    /// <summary>길이가 있는 원문 문자열 뷰는 끝 NUL이 없으면 전체 실제 길이만 읽는다.</summary>
    private static string ViewText(ReadOnlyMemory<byte> bytes)
    {
        int end = bytes.Span.IndexOf((byte)0); return Encoding.Latin1.GetString(end < 0 ? bytes.Span : bytes.Span[..end]);
    }
    /// <summary>번역/두 번째 이름 조회 뒤의 현재 두 이름을 같은256BYTE 서식에 전달한다.</summary>
    public static string Allied(string pattern, ReadOnlyMemory<byte> first, ReadOnlyMemory<byte> second)
    {
        Validate(pattern, "ss"); string left = CurrentName(first), right = CurrentName(second);
        return Render(Cut(pattern), left, right);
    }
    /// <summary>송금은 이름/signed 금액, 주기 지급은 signed 금액만 원문 순서로 사용한다.</summary>
    public static string Money(string pattern, ReadOnlyMemory<byte> name, int amount, bool withName)
    {
        pattern = Cut(pattern); Validate(pattern, withName ? "sd" : "d");
        return withName ? Render(pattern, CurrentName(name), amount) : Render(pattern, amount);
    }
    /// <summary>원문 두 signed 정수 인자의 현재 BYTE 서식을 작성한다.</summary>
    public static string TwoIntegers(string pattern, int first, int second)
    {
        pattern = Cut(pattern); Validate(pattern, "dd"); return Render(pattern, first, second);
    }
    /// <summary>원문 signed 정수 한 개의 현재 BYTE 서식을 작성한다.</summary>
    public static string Integer(string pattern, int value)
    {
        pattern = Cut(pattern); Validate(pattern, "d"); return Render(pattern, value);
    }
    /// <summary>원문 IDIV의 signed 시간/분/초 세 인자를 CRT 정수 서식으로 작성한다.</summary>
    public static string Time(string pattern, int hours, int minutes, int seconds)
    {
        pattern = Cut(pattern); Validate(pattern, "ddd"); return Render(pattern, hours, minutes, seconds);
    }
}
