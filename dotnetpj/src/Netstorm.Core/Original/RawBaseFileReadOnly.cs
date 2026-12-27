using System.Text;
using Netstorm.Assets;

// BaseFileSystem::ReadOnly의 실제 검색·FILE 열기·stat 판정을 같은 파일명 고리에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>원문0041af80의 장치/기본 disk·TAFF/보조 disk·TAFF와 쓰기 비트 판정이다.</summary>
public static class RawBaseFileReadOnly
{
    /// <summary>설치·사용자 경로를 치환 없이 읽는 현재 UTF-8 경계다.</summary>
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    /// <summary>원문 rb 열기/즉시 닫기만 실행하며 길이·내용·키를 읽지 않는다.</summary>
    private static bool Opens(string path)
    {
        try { using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return false; }
    }

    /// <summary>Windows 원문 경로를 호스트 구분자로 바꾸고 같은 드라이브 상대 장치만 가상 게임 CWD에서 해석한다.</summary>
    private static string Native(string value, bool device, string primary)
    {
        string path = value.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
        if (device && OperatingSystem.IsWindows() && path.Length >= 2 && path[1] == ':' && (path.Length == 2 || path[2] is not ('\\' or '/'))
            && string.Equals(path[..2], Path.GetPathRoot(primary)?.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
            path = Path.Combine(primary, path[2..]);
        return PortablePath.Resolve(path);
    }

    /// <summary>첫 NUL까지의 파일명으로 같은 실제 VFS 목록·버퍼 고리·OS 쓰기 비트를 조회한다. 보호 파일은 변경하지 않는다.</summary>
    public static bool Read(GameFileSystem files, string name)
    {
        ArgumentNullException.ThrowIfNull(files); ArgumentNullException.ThrowIfNull(name);
        int end = name.IndexOf('\0'); if (end >= 0) name = name[..end];
        if (name.Length == 0) throw new InvalidOperationException("원본 Basefile.cpp 진단1152: fileName && *fileName");
        string primary = Path.GetFullPath(files.BaseDirectory).Replace('/', '\\');
        string secondary = Path.GetFullPath(files.SecondaryDirectory ?? files.BaseDirectory).Replace('/', '\\');
        var names = files.FileNameOwner;
        string spec = name.IndexOfAny(['\\', ':']) < 0 ? ".\\" + name : name;
        bool device = !names.Device(Utf8.GetBytes(spec.Replace('/', '\\'))).IsEmpty || PortablePath.IsNativeAbsolute(Utf8.GetBytes(name));
        // 같은 formatter 고리의 실제 바이트를 작성한 뒤에만 플랫폼 경로로 해석한다.
        string Join(string root) => Utf8.GetString(names.Format([new(-2, Utf8.GetBytes(root)), new(-3, Utf8.GetBytes(name))]).Span);
        string resolved;
        if (device) resolved = name;
        else
        {
            resolved = Join(primary);
            if (!Opens(Native(resolved, false, primary)))
            {
                if (files.FindArchiveOpen(Utf8.GetBytes(name)) is not null) return true;
                resolved = Join(secondary);
                if (!Opens(Native(resolved, false, primary)))
                {
                    if (files.FindArchiveOpen(Utf8.GetBytes(name), secondary: true) is not null) return true;
                    throw new InvalidOperationException("원본 Basefile.cpp 진단1156: trueFileName");
                }
            }
        }
        string selected = Native(resolved, device, primary);
        try
        {
            // 원문 stat의 쓰기 비트만 읽으며 ACL 쓰기 성공을 판정하지 않는다.
            if (OperatingSystem.IsWindows()) return (File.GetAttributes(selected) & FileAttributes.ReadOnly) != 0;
            return (File.GetUnixFileMode(selected) & UnixFileMode.UserWrite) == 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new InvalidOperationException("원본 Basefile.cpp 진단1166: !result", error);
        }
    }
}
