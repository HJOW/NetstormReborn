// JavaScript 문자열과 C# 문자열 사이의 UTF-8 변환을 맡는다. 짝 없는 UTF-16 코드 단위를 잃지 않는다.
using System.Globalization;
using System.Text;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModText 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>모드 경계의 문자열 변환 도우미다. QuickJS가 돌려주는 WTF-8(서로게이트를 그대로 3바이트로 쓴 UTF-8)도 읽는다.</summary>
/// <remarks>2026-12-25 MOD-2a(2.454)에서 추가했다. cpppj <c>platform/ScriptJson</c>의 문자열 규칙에 대응한다.</remarks>
public static class ModText
{
    /// <summary>잘못된 바이트를 대체 문자로 바꾸지 않고 예외로 알리는 UTF-8 변환기다.</summary>
    private static readonly UTF8Encoding Strict = new(false, true);

    /// <summary>사용자 파일의 UTF-8을 엄격하게 읽는다. 필요보다 긴 부호화·서로게이트·잘린 바이트가 있으면 null이다. BOM은 지우지 않는다.</summary>
    /// <param name="bytes">원문 바이트다.</param>
    /// <returns>올바르면 문자열, 아니면 null이다.</returns>
    public static string? DecodeStrict(ReadOnlySpan<byte> bytes)
    {
        try { return Strict.GetString(bytes); }
        catch (DecoderFallbackException) { return null; }
    }

    /// <summary>엔진이 돌려준 바이트를 문자열로 바꾼다. ED A0..BF xx 세 바이트는 같은 값의 단독 코드 단위로 되살린다.</summary>
    /// <param name="bytes">엔진 출력이다.</param>
    /// <returns>코드 단위를 보존한 문자열이다.</returns>
    public static string DecodeScript(ReadOnlySpan<byte> bytes)
    {
        string? plain = DecodeStrict(bytes);
        if (plain is not null) return plain;
        var text = new StringBuilder(bytes.Length);
        int start = 0;
        // 서로게이트 세 바이트가 나올 때까지는 일반 UTF-8로 한 번에 옮긴다.
        for (int index = 0; index < bytes.Length; index++)
        {
            if (bytes[index] != 0xed || index + 2 >= bytes.Length || bytes[index + 1] is < 0xa0 or > 0xbf || bytes[index + 2] is < 0x80 or > 0xbf) continue;
            text.Append(Encoding.UTF8.GetString(bytes[start..index]));
            text.Append((char)(0xd000 | ((bytes[index + 1] & 63) << 6) | (bytes[index + 2] & 63)));
            index += 2; start = index + 1;
        }
        return text.Append(Encoding.UTF8.GetString(bytes[start..])).ToString();
    }

    /// <summary>짝 없는 서로게이트만 <c>\uXXXX</c> 표기로 바꾼다. 로그와 화면에 올릴 수 있는 문자열이 된다.</summary>
    /// <param name="text">바꿀 문자열이다.</param>
    /// <returns>항상 올바른 UTF-8로 쓸 수 있는 문자열이다.</returns>
    public static string EscapeSurrogates(string text)
    {
        StringBuilder? output = null;
        // 짝이 맞는 두 단위는 함께 건너뛰고 나머지 단독 단위만 표기한다.
        for (int index = 0; index < text.Length; index++)
        {
            char unit = text[index];
            bool pair = char.IsHighSurrogate(unit) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1]);
            if (char.IsSurrogate(unit) && !pair)
            {
                output ??= new StringBuilder(text, 0, index, text.Length + 16);
                AppendEscape(output, unit);
                continue;
            }
            output?.Append(unit);
            if (!pair) continue;
            index++;
            output?.Append(text[index]);
        }
        return output?.ToString() ?? text;
    }

    /// <summary>코드 단위 하나를 소문자 16진수 <c>\uXXXX</c>로 덧붙인다.</summary>
    /// <param name="output">덧붙일 곳이다.</param><param name="unit">코드 단위다.</param>
    public static void AppendEscape(StringBuilder output, char unit) => output.Append("\\u").Append(((int)unit).ToString("x4", CultureInfo.InvariantCulture));
}
