using System.Runtime.InteropServices;

// 실제 Windows 시작 LANGID만 원문 선택 본체로 전달한다.
namespace Netstorm.Client.Host;

/// <summary>최초 설정 적재 전에 OS의 현재 사용자 언어 번호를 감지하는 플랫폼 경계다.</summary>
public static class WindowsLanguageOptions
{
    /// <summary>언어 표/파일/난수를 읽지 않고 같은 GetUserDefaultLangID 결과를 해석한다.</summary>
    public static uint Detect()
    {
        if (!OperatingSystem.IsWindows()) return LanguageOptions.Detect(FromLocale(Environment.GetEnvironmentVariable("LC_ALL") is { Length: > 0 } all ? all
            : Environment.GetEnvironmentVariable("LC_MESSAGES") is { Length: > 0 } messages ? messages : Environment.GetEnvironmentVariable("LANG") ?? ""));
        return LanguageOptions.Detect(GetUserDefaultLangID());
    }
    /// <summary>POSIX 로캘 이름을 원문이 구별하는 LANGID로 바꾼다. 모르는 언어는 미국 영어다.</summary>
    /// <param name="locale">"ko_KR.UTF-8"처럼 언어로 시작하는 이름이다.</param>
    /// <returns>LANGID다.</returns>
    /// <remarks>2026-12-27 R10-10(2.489)에서 Linux용으로 추가했다.</remarks>
    public static ushort FromLocale(string locale) => locale.StartsWith("en_GB", StringComparison.OrdinalIgnoreCase) ? (ushort)0x809
        : (ushort)((locale.Length < 2 ? "" : locale[..2].ToLowerInvariant()) switch { "de" => 0x407, "es" => 0x40a, "fr" => 0x40c, "ja" => 0x411, "ko" => 0x412, "pt" => 0x416, _ => 0x409 });
    /// <summary>원문004de390의 실제 낮은 WORD OS 반환값이다.</summary>
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern ushort GetUserDefaultLangID();
}
