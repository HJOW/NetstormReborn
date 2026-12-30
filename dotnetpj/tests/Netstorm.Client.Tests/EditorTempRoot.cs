using System.Diagnostics;
using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 EditorTempRoot 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>
/// 편집 작업본 검사 전용 임시 루트다. 검사마다 새 디렉터리를 만들고 끝나면 읽기 전용 속성을 풀어 지우므로
/// 실제 자산 폴더 옆에 <c>-editor</c> 작업본이 생기지 않는다. 지우기 전 임시 상위 경계를 확인한다.
/// </summary>
internal sealed class EditorTempRoot : IDisposable
{
    /// <summary>모든 검사 루트를 모으는 임시 상위 폴더다.</summary>
    private static readonly string Parent = Path.Combine(Path.GetTempPath(), "NetstormEditorWorkspaceTests");

    /// <summary>이 검사만의 새 루트다.</summary>
    public string Root { get; } = Path.Combine(Parent, Guid.NewGuid().ToString("N"));

    /// <summary>원본 역할을 하는 자산 폴더 경로이며 만들지는 않는다.</summary>
    public string Source => Path.Combine(Root, "source");

    /// <summary>쓰기 가능한 작업본 경로이며 만들지는 않는다.</summary>
    public string Work => Path.Combine(Root, "work");

    /// <summary>이전에 설정된 격리 사용자 루트다. 격리를 쓰지 않으면 비어 있다.</summary>
    private readonly string? _previousUserRoot;

    /// <summary>이 임시 루트가 격리한 사용자 데이터 폴더다. 격리를 쓰지 않으면 비어 있다.</summary>
    private readonly string _isolatedUserRoot = "";

    /// <summary>이 임시 루트가 사용자 데이터 환경 변수를 격리하는지 여부다.</summary>
    private readonly bool _isolatesUserData;

    /// <summary>루트 디렉터리를 만든다.</summary>
    /// <param name="isolateUserData">참이면 사용자 데이터 환경 변수를 이 임시 루트 아래로 격리한다. 실제 사용자 폴더 쓰기를 막는 검사 격리용이며 직렬 모음에서만 쓴다.</param>
    /// <remarks>2026-12-16 DN-ISO-1a에서 추가했다. 실제 사용자 폴더에 !state.dat를 쓰던 세 하네스의 원인을 격리하기 위한 것이며 병렬 검사와 함께 쓰지 않는다.</remarks>
    public EditorTempRoot(bool isolateUserData = false)
    {
        // 임시 루트를 먼저 만든다.
        Directory.CreateDirectory(Root);
        _isolatesUserData = isolateUserData;
        if (!isolateUserData)
        {
            return;
        }

        // 같은 검사가 끝날 때까지 실제 사용자 폴더 대신 임시 폴더를 쓰게 한다.
        _isolatedUserRoot = Path.Combine(Root, "user");
        Directory.CreateDirectory(_isolatedUserRoot);
        _previousUserRoot = Environment.GetEnvironmentVariable(UserDataRoot.OverrideVariable);
        Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, _isolatedUserRoot);
    }

    /// <summary>원본 쪽에 검사용 파일을 만든다. 부모 폴더도 만든다.</summary>
    public string Seed(string relative, byte[] bytes)
    {
        string path = Path.Combine(Source, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllBytes(path, bytes); return path;
    }

    /// <summary>NTFS 디렉터리 접합(권한 상승이 필요 없음)으로 링크를 만든다.</summary>
    public static void Junction(string link, string target)
    {
        if (!OperatingSystem.IsWindows()) { Directory.CreateSymbolicLink(link, target); return; }
        var start = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        using var process = Process.Start(start)!; process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException("검사용 디렉터리 접합 생성 실패");
    }

    /// <summary>접합은 대상을 지우지 않고 링크만 제거한 뒤 임시 루트 전체를 삭제한다.</summary>
    public void Dispose()
    {
        try
        {
            // 격리한 환경 변수를 먼저 되돌린다. 임시 폴더 삭제보다 먼저 해야 다음 검사가 영향을 받지 않는다.
            if (_isolatesUserData)
            {
                Environment.SetEnvironmentVariable(UserDataRoot.OverrideVariable, _previousUserRoot);
            }
        }
        finally
        {
            string target = Path.GetFullPath(Root); string boundary = Path.GetFullPath(Parent) + Path.DirectorySeparatorChar;
            if (!target.StartsWith(boundary, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("검사 디렉터리 경계 오류");
            if (Directory.Exists(target))
            {
                // 접합은 먼저 링크로만 지운다.
                foreach (string directory in Directory.EnumerateDirectories(target, "*", SearchOption.AllDirectories).ToArray())
                    if (Directory.Exists(directory) && (new DirectoryInfo(directory).Attributes & FileAttributes.ReparsePoint) != 0) Directory.Delete(directory);
                // 읽기 전용으로 복사된 파일도 지울 수 있게 속성을 푼다.
                foreach (string file in Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(target, true);
            }
        }
    }
}
