using Netstorm.Client.Host;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ResetAllSettingsTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 15차 Reset All의 파일 범위를 임시 폴더에서 검사한다. 근거: cpppj tests의 netstorm_reset_all_tests 사례. 2026-12-19 2.289에서 추가했다.
public sealed class ResetAllSettingsTests
{
    /// <summary>검사마다 새 임시 Saves 폴더를 만든다.</summary>
    private static string NewSaves()
    {
        string root = Path.Combine(Path.GetTempPath(), "NetstormResetTests", Guid.NewGuid().ToString("N"), "Saves");
        Directory.CreateDirectory(root);
        return root;
    }

    /// <summary>options.cfg는 빈 파일로 남고 명시 파일만 지워지며 다른 파일은 보존된다.</summary>
    [Fact]
    public void EmptiesOptionsAndDeletesOnlyListedFiles()
    {
        string saves = NewSaves();
        File.WriteAllText(Path.Combine(saves, "options.cfg"), "DoneTutorial1 = \"1\"");
        // 명시 삭제 대상 모두를 만든다.
        foreach (string name in ResetAllSettings.DiscardedFileNames) File.WriteAllText(Path.Combine(saves, name), "x");
        File.WriteAllText(Path.Combine(saves, "keep.txt"), "keep");
        ResetAllSettings.Apply(saves);
        Assert.Empty(File.ReadAllBytes(Path.Combine(saves, "options.cfg")));
        // 삭제 대상은 모두 없어야 한다.
        foreach (string name in ResetAllSettings.DiscardedFileNames) Assert.False(File.Exists(Path.Combine(saves, name)));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(saves, "keep.txt")));
    }

    /// <summary>저장 파일이 없어도 빈 options.cfg를 만든다.</summary>
    [Fact]
    public void MissingFilesStillCreateEmptyOptions()
    {
        string saves = NewSaves();
        Directory.Delete(saves);
        ResetAllSettings.Apply(saves);
        Assert.Empty(File.ReadAllBytes(Path.Combine(saves, "options.cfg")));
    }

    /// <summary>대상 자리에 디렉터리가 있으면 아무것도 바꾸지 않고 거부한다.</summary>
    [Fact]
    public void DirectoryTargetRejectsBeforeWriting()
    {
        string saves = NewSaves();
        File.WriteAllText(Path.Combine(saves, "options.cfg"), "keep");
        Directory.CreateDirectory(Path.Combine(saves, "!state.dat"));
        Assert.Throws<IOException>(() => ResetAllSettings.Apply(saves));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(saves, "options.cfg")));
    }
}
