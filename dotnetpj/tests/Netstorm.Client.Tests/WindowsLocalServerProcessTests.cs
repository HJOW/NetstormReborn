using Netstorm.Client.Host;

// Windows 로컬 서버 후보의 실제 버전 리소스와 실행 거부를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>로컬 서버 실행 전 식별 경계다.</summary>
public sealed class WindowsLocalServerProcessTests
{
    /// <summary>검사 실행 위치에서 저장소 루트의 실제 경로를 찾는다.</summary>
    private static string? RepositoryRoot()
    {
        // 출력 디렉터리와 작업 디렉터리 각각에서 상위 경로를 확인한다.
        foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            DirectoryInfo? current = new(start);
            // 최대 여덟 상위 경계까지만 저장소 식별자를 찾는다.
            for (int level = 0; current is not null && level < 8; level++, current = current.Parent)
                if (File.Exists(Path.Combine(current.FullName, "AGENTS.md")) && Directory.Exists(Path.Combine(current.FullName, "dotnetpj"))) return current.FullName;
        }
        return null;
    }

    /// <summary>버전 없는 파일은 시작하지 않으며 잘못된 인자는 먼저 거부한다.</summary>
    [Fact]
    public void UnversionedCandidateIsNotExecuted()
    {
        string directory = Path.Combine(Path.GetTempPath(), "netstorm-local-server-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "R.exe"); File.WriteAllBytes(path, [0x4d, 0x5a, 0]);
        try
        {
            Assert.False(WindowsLocalServerProcess.IsRebuilt(path));
            Assert.False(WindowsLocalServerProcess.Start(path, "lan", 0, directory));
            Assert.Throws<ArgumentException>(() => WindowsLocalServerProcess.Start(path, "remote", 0, directory));
            Assert.Throws<ArgumentException>(() => WindowsLocalServerProcess.Start(path, "lan", 1, directory));
        }
        finally { File.Delete(path); Directory.Delete(directory); }
    }

    /// <summary>실제 원본 서버는 거부하고 11.01 재빌드 서버는 한글 경로에서도 식별한다.</summary>
    [Fact]
    public void RebuiltServerAndOriginalHaveDistinctIdentity()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Windows 버전 리소스 검사입니다");
        string? root = RepositoryRoot(); Assert.SkipUnless(root is not null, "저장소 자료가 없습니다");
        string rebuilt = Path.Combine(root, "cpppj", "build", "bin", "Release", "R.exe");
        string original = Path.Combine(root, "originals", "R.exe");
        Assert.SkipUnless(File.Exists(rebuilt) && File.Exists(original), "재빌드 서버 또는 원본 자료가 없습니다");
        Assert.True(WindowsLocalServerProcess.IsRebuilt(rebuilt)); Assert.False(WindowsLocalServerProcess.IsRebuilt(original));
        Assert.True(WindowsLocalServerProcess.IsRebuilt(rebuilt + "\0무시"));
        string directory = Path.Combine(Path.GetTempPath(), "넷스톰 서버 " + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory);
        string copy = Path.Combine(directory, "R.exe");
        try { File.Copy(rebuilt, copy); Assert.True(WindowsLocalServerProcess.IsRebuilt(copy)); }
        finally { File.Delete(copy); Directory.Delete(directory); }
    }
}
