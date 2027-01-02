using System.Text;
using Netstorm.Assets;

// 현재 등록 metadata와 같은 raw 고리·실제 rb 열기/닫기만 존재 조회에 공급한다.
namespace Netstorm.Core.Original;

/// <summary>BaseFileSystem::ProbeWithDiskName의 기본 UTF-8/Windows 출처 어댑터다.</summary>
public static class RawBaseFileProbeEnvironment
{
    /// <summary>현재 설치/사용자 루트는 UTF-8이며 원문 BYTE 이름의 ACP 변환과 구별한다.</summary>
    private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
    /// <summary>도달한 디스크 루트만 현재 절대 경로로 읽는다.</summary>
    private static byte[] Root(string path) => Utf8.GetBytes(Path.GetFullPath(path).Replace('/', '\\'));
    /// <summary>같은 FILE 장치로 rb/close만 실행하며 payload·길이·키는 조회하지 않는다.</summary>
    public static uint Probe(GameFileSystem files, ReadOnlyMemory<byte> name, RawBaseFileIOHooks io)
    {
        return RawBaseFileProbe.ProbeBaseFileByPolicy(name, (site, query) =>
        {
            if (site is BaseFileReadSite.PrimaryArchive or BaseFileReadSite.SecondaryArchive)
                return files.ContainsArchiveOnly(query, site == BaseFileReadSite.SecondaryArchive);
            ReadOnlyMemory<byte> raw = site == BaseFileReadSite.DirectDisk ? query : files.FileNameOwner.Format(new FileNamePart[]
            {
                new(-2, Root(site == BaseFileReadSite.PrimaryDisk ? files.BaseDirectory : files.SecondaryDirectory ?? files.BaseDirectory)), new(-3, query),
            });
            string path;
            try { path = Utf8.GetString(raw.Span); } catch (DecoderFallbackException) { return false; }
            // Windows의 같은 드라이브 상대 장치만 가상 게임 CWD로 해석한다.
            if (site == BaseFileReadSite.DirectDisk && OperatingSystem.IsWindows() && path.Length >= 2 && path[1] == ':'
                && (path.Length == 2 || path[2] is not ('\\' or '/')))
            {
                string root = Path.GetFullPath(files.BaseDirectory);
                if (string.Equals(path[..2], Path.GetPathRoot(root)?.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)) path = Path.Combine(root, path[2..]);
            }
            nuint file = (io.Open ?? throw new InvalidOperationException("존재 조회의 실제 rb 장치 미연결"))(Utf8.GetBytes(path), "rb");
            if (file == 0) return false;
            (io.Close ?? throw new InvalidOperationException("존재 조회의 실제 fclose 장치 미연결"))(file); return true;
        }, files.FileNameOwner, FileSpecQuery.DirectoryHooks(files.BaseDirectory));
    }
}
