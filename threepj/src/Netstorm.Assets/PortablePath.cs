// 게임 파일을 읽고 해석하는 네임스페이스다. 이 파일에는 PortablePath 형식이 있다.
namespace Netstorm.Assets;

/// <summary>원본의 역슬래시·대소문자 무시 경로를 대소문자를 구분하는 파일 시스템에서 실제 경로로 바꾼다.</summary>
/// <remarks>2026-12-27 R10-10(2.489)에서 Linux 실행용으로 추가했다. Windows에서는 입력을 그대로 돌려준다.</remarks>
public static class PortablePath
{
    /// <summary>경로 조각마다 정확한 이름을 먼저 찾고, 없으면 대소문자만 다른 이름을 찾는다.</summary>
    /// <param name="path">절대 또는 상대 경로다. '\'와 '/'를 모두 받는다.</param>
    /// <returns>찾은 실제 경로다. 없는 조각부터는 받은 이름을 그대로 붙이므로 새 파일을 만들 때도 쓸 수 있다.</returns>
    public static string Resolve(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (OperatingSystem.IsWindows()) return path;
        string slashed = path.Replace('\\', '/');
        if (slashed.Length == 0 || File.Exists(slashed) || Directory.Exists(slashed)) return slashed;
        string current = slashed[0] == '/' ? "/" : "";
        bool missing = false; // 한 조각이 없으면 그 아래는 찾지 않는다.
        // 앞에서부터 한 조각씩 실제 이름으로 바꾼다.
        foreach (string part in slashed.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            string next = Path.Combine(current, part);
            if (!missing && !File.Exists(next) && !Directory.Exists(next))
            {
                if (FindName(current, part) is { } name) next = Path.Combine(current, name);
                else missing = true;
            }
            current = next;
        }
        return current;
    }

    /// <summary>Windows가 아닌 곳의 실제 절대 경로인지 본다. Windows에서는 언제나 거짓이다.</summary>
    /// <param name="name">경로 바이트다. 첫 NUL까지만 본다.</param>
    /// <returns>'/'나 '\'로 시작하고 맨 위 폴더가 실제로 있으면 참이다. "\D\파일"처럼 게임 자료를 가리키는 이름은 거짓이다.</returns>
    /// <remarks>원문은 드라이브 문자나 UNC만 절대 경로로 보므로 그 판정에 더해서 쓴다.</remarks>
    public static bool IsNativeAbsolute(ReadOnlySpan<byte> name)
    {
        if (OperatingSystem.IsWindows() || name.IsEmpty || name[0] is not ((byte)'/' or (byte)'\\')) return false;
        int end = name.IndexOf((byte)0); string path = System.Text.Encoding.UTF8.GetString(end < 0 ? name : name[..end]).Replace('\\', '/');
        int slash = path.IndexOf('/', 1); return slash > 1 && Directory.Exists(path[..slash]);
    }

    /// <summary>운영체제의 전체 경로인지 본다. Windows가 아니면 "/d/파일"처럼 게임 자료를 가리키는 이름은 뺀다.</summary>
    /// <param name="path">볼 경로다.</param>
    /// <returns>전체 경로면 참이다. 거짓이면 게임 폴더 기준 이름으로 다룬다.</returns>
    public static bool IsFullyQualified(string path) => Path.IsPathFullyQualified(path) && (OperatingSystem.IsWindows() || IsNativeAbsolute(System.Text.Encoding.UTF8.GetBytes(path)));

    /// <summary>한 폴더에서 대소문자만 다른 이름을 찾는다. 여럿이면 코드 순서가 가장 앞선 이름이다.</summary>
    /// <param name="directory">찾을 폴더다. 빈 문자열은 현재 폴더다.</param>
    /// <param name="part">찾을 이름이다.</param>
    /// <returns>실제 이름 또는 null이다.</returns>
    private static string? FindName(string directory, string part)
    {
        try
        {
            return Directory.EnumerateFileSystemEntries(directory.Length == 0 ? "." : directory).Select(entry => Path.GetFileName(entry))
                .Where(name => string.Equals(name, part, StringComparison.OrdinalIgnoreCase)).OrderBy(name => name, StringComparer.Ordinal).FirstOrDefault();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>마지막 조각에만 와일드카드가 있는 패턴의 이름을 Windows 검색과 같은 규칙·순서로 돌려준다.</summary>
    /// <param name="pattern">폴더와 마스크다.</param>
    /// <returns>경로 없는 이름이다. 폴더가 없으면 비어 있다. "."과 ".."도 Windows처럼 포함한다.</returns>
    public static IReadOnlyList<string> Find(string pattern)
    {
        string slashed = pattern.Replace('\\', '/');
        int slash = slashed.LastIndexOf('/');
        string folder = slash < 0 ? "." : slash == 0 ? "/" : Resolve(slashed[..slash]), mask = slashed[(slash + 1)..];
        if (mask.Length == 0 || !Directory.Exists(folder)) return [];
        var options = new EnumerationOptions { MatchType = MatchType.Win32, MatchCasing = MatchCasing.CaseInsensitive, AttributesToSkip = 0, ReturnSpecialDirectories = true };
        try
        {
            return [.. Directory.EnumerateFileSystemEntries(folder, mask, options).Select(entry => Path.GetFileName(entry)).OrderBy(name => name, StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return []; }
    }
}
