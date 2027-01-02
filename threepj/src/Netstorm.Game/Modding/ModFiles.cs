// 사용자 Mods 폴더의 파일을 잠근 채 읽어 공통 패키지와 같은 내용으로 검증한다. 모드에는 파일 기능을 주지 않는다.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Win32.SafeHandles;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModFiles, FileFailure, Locked 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>모드 폴더와 가져올 파일을 읽는 호스트 기능이다. 링크와 폴더 밖 경로를 거절하고 파일을 바꾸지 않는다.</summary>
/// <remarks>2026-12-25 MOD-3a(2.454)에서 cpppj <c>platform/ModFiles</c>를 옮겼다.</remarks>
public static class ModFiles
{
    /// <summary>모드를 설치하는 사용자 폴더 이름이다.</summary>
    public const string Folder = "Mods";
    /// <summary>모드 폴더 하나가 가질 수 있는 하위 폴더 수의 상한이다.</summary>
    private const int MaxDirectories = 4096;
    /// <summary>모드 폴더 기준 상대 경로의 바이트 상한이다.</summary>
    private const int MaxRelativeBytes = 128;

    /// <summary>파일 단계의 실패를 공통 오류 코드와 함께 전달한다.</summary>
    /// <param name="code">공통 오류 코드다.</param><param name="message">이유다.</param>
    private sealed class FileFailure(string code, string message) : Exception(message)
    {
        /// <summary>공통 오류 코드다.</summary>
        public string Code { get; } = code;
    }

    /// <summary>모드 id가 폴더 이름으로 안전한지 확인한다. 소문자로 시작하고 '.'·'-' 뒤에는 영숫자가 와야 하며 Windows 예약 이름은 거절한다.</summary>
    /// <param name="id">검사할 id다.</param>
    public static bool IdAllowed(string id)
    {
        if (id.Length is 0 or > 64 || id[0] is < 'a' or > 'z' || ReservedName(id)) return false;
        bool separator = false;
        // 구분자가 이어지거나 끝에 오지 않는지 본다.
        foreach (char unit in id)
        {
            if (unit is '.' or '-') { if (separator) return false; separator = true; }
            else if (unit is (>= 'a' and <= 'z') or (>= '0' and <= '9')) separator = false;
            else return false;
        }
        return !separator;
    }

    /// <summary>확장자와 관계없이 Windows 장치 이름인지 확인한다.</summary>
    private static bool ReservedName(string name)
    {
        string stem = name.Split('.')[0].ToUpperInvariant();
        return stem is "CON" or "PRN" or "AUX" or "NUL" || stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) && stem[3] is >= '1' and <= '9';
    }

    /// <summary>폴더 이름이나 확장자를 뺀 파일 이름이 ASCII 영숫자·'_'·'-'로만 되어 있는지다.</summary>
    private static bool AsciiPart(string name) => name.Length != 0 && !ReservedName(name) && name.All(unit => char.IsAsciiLetterOrDigit(unit) || unit is '_' or '-');

    /// <summary>사용자 루트의 Mods/id 폴더를 읽어 검증한다. 폴더를 만들지 않는다.</summary>
    /// <param name="root">사용자 데이터 루트다.</param><param name="id">모드 id다.</param><param name="validator">패키지 검증기다.</param>
    public static ModPackageResult ReadDirectory(UserDataRoot root, string id, ModPackageValidator validator)
    {
        if (!IdAllowed(id)) return ModPackageResult.Failure("permissionDenied", "모드 디렉터리 id 형식 오류");
        // 폴더 핸들을 끝까지 쥐고 있어 검사와 읽기 사이에 이름이나 링크가 바뀌지 않게 한다.
        var directories = new List<Locked>();
        try
        {
            directories.Add(Locked.Open(root.Root, true));
            string mods = Path.Combine(root.Root, Folder);
            directories.Add(Locked.Open(mods, true, directories[0]));
            if (!Entries(mods).Any(entry => entry.Name == id)) return ModPackageResult.Failure("moduleNotFound", "대소문자까지 일치하는 모드 디렉터리가 없습니다.");
            string packagePath = Path.Combine(mods, id);
            Locked package = Locked.Open(packagePath, true, directories[1]);
            directories.Add(package);
            var pending = new Stack<(string Path, string Relative)>([(packagePath, "")]);
            ModJson modules = ModJson.Object();
            string? manifest = null;
            int total = 0;
            // 남은 폴더를 하나씩 꺼내 모든 항목의 이름을 확인한 뒤에만 연다.
            while (pending.TryPop(out (string Path, string Relative) current))
            {
                // 숨김·시스템 항목도 빠뜨리지 않고 본다.
                foreach (FileSystemInfo entry in Entries(current.Path))
                {
                    string relative = current.Relative + entry.Name;
                    if (Encoding.UTF8.GetByteCount(relative) > MaxRelativeBytes) throw new FileFailure("permissionDenied", "모드 상대 경로 길이 초과");
                    if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) throw new FileFailure("permissionDenied", "모드 링크/재분석 지점 거절");
                    if ((entry.Attributes & FileAttributes.Directory) != 0)
                    {
                        if (!AsciiPart(entry.Name) || directories.Count >= MaxDirectories) throw new FileFailure("permissionDenied", "모드 디렉터리 이름/개수 오류");
                        directories.Add(Locked.Open(entry.FullName, true, package));
                        pending.Push((entry.FullName, relative + "/"));
                        continue;
                    }
                    bool isManifest = relative == "manifest.json";
                    if (!isManifest && (!entry.Name.EndsWith(".js", StringComparison.Ordinal) || !AsciiPart(entry.Name[..^3]))) throw new FileFailure("permissionDenied", "허용되지 않은 모드 파일 이름");
                    if (!isManifest && modules.Members.Count >= ModContract.MaxModules) throw new FileFailure("invalidPackage", "모드 파일 개수 초과");
                    using Locked file = Locked.Open(entry.FullName, false, package);
                    byte[] bytes = file.ReadAll(isManifest ? ModContract.MaxPackageBytes : ModContract.MaxModuleBytes);
                    total += bytes.Length;
                    if (total > ModContract.MaxPackageBytes) throw new FileFailure("invalidPackage", "모드 디렉터리 전체 바이트 한도 초과");
                    string text = ModText.DecodeStrict(bytes) ?? throw new FileFailure("invalidPackage", "모드 파일 UTF-8 오류");
                    if (isManifest) manifest = text;
                    else modules.Set(relative, text);
                }
            }
            if (string.IsNullOrEmpty(manifest)) return ModPackageResult.Failure("moduleNotFound", "모드 manifest.json이 없습니다.");
            // manifest 원문을 그대로 넣어 중복 키 같은 오류도 공통 검증기가 찾게 한다.
            ModPackageResult result = validator.Validate("{\"format\":\"netstorm-mod-package\",\"formatVersion\":1,\"manifest\":" + manifest + ",\"modules\":" + modules.Dump() + "}");
            return result.Succeeded && result.Id != id ? ModPackageResult.Failure("invalidPackage", "모드 선언 id와 디렉터리가 다릅니다.") : result;
        }
        catch (FileFailure error) { return ModPackageResult.Failure(error.Code, error.Message); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return ModPackageResult.Failure("permissionDenied", error.Message); }
        finally
        {
            // 연 순서의 반대로 놓아 부모 폴더를 마지막에 풀어 준다.
            for (int index = directories.Count - 1; index >= 0; index--) directories[index].Dispose();
        }
    }

    /// <summary>사용자가 고른 .nsmod.json 파일을 검증용으로만 읽는다. 설치하거나 실행하지 않는다.</summary>
    /// <param name="path">파일 경로다.</param><param name="validator">패키지 검증기다.</param>
    public static ModPackageResult ReadPackageFile(string path, ModPackageValidator validator)
    {
        try
        {
            if (ReservedName(Path.GetFileName(path))) throw new FileFailure("permissionDenied", "예약된 모드 파일 이름");
            byte[] bytes;
            using (Locked file = Locked.Open(path, false)) bytes = file.ReadAll(ModContract.MaxPackageBytes);
            return validator.Validate(bytes);
        }
        catch (FileFailure error) { return ModPackageResult.Failure(error.Code, error.Message); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return ModPackageResult.Failure("permissionDenied", error.Message); }
    }

    /// <summary>폴더 바로 아래의 모든 항목이다. 숨김과 시스템 항목도 포함한다.</summary>
    private static IEnumerable<FileSystemInfo> Entries(string directory) => new DirectoryInfo(directory).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false, RecurseSubdirectories = false });

    /// <summary>링크를 따라가지 않고 연 파일 또는 폴더다. 닫을 때까지 다른 프로그램의 쓰기와 삭제를 막는다(Windows).</summary>
    /// <param name="handle">Windows 핸들이다. 다른 OS의 폴더는 null이다.</param><param name="finalPath">핸들의 실제 경로다.</param>
    private sealed class Locked(SafeFileHandle? handle, string finalPath) : IDisposable
    {
        /// <summary>파일이나 폴더를 열고 종류·링크·실제 위치를 확인한다.</summary>
        /// <param name="path">열 경로다.</param><param name="directory">폴더여야 하는지다.</param><param name="parent">안에 있어야 하는 폴더다.</param>
        /// <exception cref="FileFailure">없거나 허용되지 않는다.</exception>
        public static Locked Open(string path, bool directory, Locked? parent = null)
        {
            Locked opened = OperatingSystem.IsWindows() ? OpenWindows(path, directory) : OpenPortable(path, directory);
            if (parent is null || opened.Below(parent)) return opened;
            opened.Dispose();
            throw new FileFailure("permissionDenied", "모드 실제 경로가 사용자 루트 밖입니다.");
        }

        /// <summary>Windows에서 재분석 지점 자체를 열고 쓰기·삭제 공유 없이 고정한다.</summary>
        [SupportedOSPlatform("windows")]
        private static Locked OpenWindows(string path, bool directory)
        {
            // Windows 파일 열기에 쓰는 접근·공유·플래그 상수다.
            const uint genericRead = 0x80000000, listAndAttributes = 0x81, shareRead = 1, openExisting = 3, openReparsePoint = 0x00200000, backupSemantics = 0x02000000, sequentialScan = 0x08000000;
            SafeFileHandle handle = CreateFileW(Path.GetFullPath(path), directory ? listAndAttributes : genericRead, shareRead, 0, openExisting, openReparsePoint | (directory ? backupSemantics : sequentialScan), 0);
            if (handle.IsInvalid)
            {
                int error = Marshal.GetLastPInvokeError();
                handle.Dispose();
                throw new FileFailure(error is 2 or 3 ? "moduleNotFound" : "permissionDenied", $"모드 파일 열기 실패: {error} ({new Win32Exception(error).Message})");
            }
            try
            {
                if (GetFileType(handle) != 1) throw new FileFailure("permissionDenied", "모드 파일 메타데이터 조회 실패");
                FileAttributes attributes = File.GetAttributes(handle);
                if ((attributes & FileAttributes.ReparsePoint) != 0) throw new FileFailure("permissionDenied", "모드 링크/재분석 지점 거절");
                if ((attributes & FileAttributes.Directory) != 0 != directory) throw new FileFailure("invalidPackage", "모드 파일/디렉터리 종류 불일치");
                char[] buffer = new char[32768];
                uint length = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Length, 0);
                if (length == 0 || length >= buffer.Length) throw new FileFailure("permissionDenied", "모드 파일의 실제 경로 조회 실패");
                return new Locked(handle, new string(buffer, 0, (int)length));
            }
            catch { handle.Dispose(); throw; }
        }

        /// <summary>Windows가 아닌 OS에서 심볼릭 링크를 거절하고 연다. 폴더는 경로만 기억한다.</summary>
        private static Locked OpenPortable(string path, bool directory)
        {
            string full = Path.GetFullPath(path);
            FileSystemInfo info = directory ? new DirectoryInfo(full) : new FileInfo(full);
            if (!info.Exists) throw new FileFailure("moduleNotFound", "모드 파일이 없습니다.");
            if (info.LinkTarget is not null) throw new FileFailure("permissionDenied", "모드 링크/재분석 지점 거절");
            return new Locked(directory ? null : File.OpenHandle(full, FileMode.Open, FileAccess.Read, FileShare.Read), full);
        }

        /// <summary>실제 경로가 부모 폴더 안인지 구분자까지 맞춰 확인한다.</summary>
        private bool Below(Locked parent) => FinalPath.StartsWith(parent.FinalPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        /// <summary>링크를 모두 푼 실제 경로다.</summary>
        private string FinalPath { get; } = finalPath;

        /// <summary>연 파일의 전체 내용을 읽는다. 한도를 넘거나 읽는 중 크기가 바뀌면 실패다.</summary>
        /// <param name="maximum">바이트 상한이다.</param>
        public byte[] ReadAll(int maximum)
        {
            SafeFileHandle source = handle ?? throw new InvalidOperationException("폴더는 읽을 수 없습니다.");
            long size = RandomAccess.GetLength(source);
            if (size < 0 || size > maximum) throw new FileFailure("invalidPackage", "모드 파일 바이트 한도 초과");
            byte[] bytes = new byte[(int)size];
            int position = 0;
            // 요청보다 적게 읽혀도 끝까지 이어 읽는다.
            while (position < bytes.Length)
            {
                int read = RandomAccess.Read(source, bytes.AsSpan(position), position);
                if (read == 0) throw new FileFailure("permissionDenied", "모드 파일 읽기 실패");
                position += read;
            }
            return RandomAccess.Read(source, stackalloc byte[1], position) == 0 ? bytes : throw new FileFailure("permissionDenied", "모드 파일 읽는 중 크기 변경");
        }

        /// <summary>핸들을 놓아 다른 프로그램이 다시 쓸 수 있게 한다.</summary>
        public void Dispose() => handle?.Dispose();

        /// <summary>링크를 따라가지 않는 열기 플래그를 쓰려고 직접 부른다.</summary>
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);
        /// <summary>핸들이 디스크 파일(1)인지 읽는다.</summary>
        [DllImport("kernel32.dll")]
        private static extern uint GetFileType(SafeFileHandle handle);
        /// <summary>핸들의 정규화한 실제 경로를 읽는다.</summary>
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, [Out] char[] path, uint length, uint flags);
    }
}
