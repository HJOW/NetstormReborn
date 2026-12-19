using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 임시 작업본과 Config로 기본 English 시나리오의 생성·보존 경계를 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>시나리오 파일 경로·인코딩·삭제 표식의 제품 계약을 검사한다.</summary>
public sealed class EditorScenarioFilesTests
{
    /// <summary>간접 missionSpec과 현재 한국어 설정을 가진 실제 설정을 만든다.</summary>
    private static ConfigInterface Configuration()
    {
        var config = new ConfigInterface(null);
        config.Startup(new());
        config.Set("currentLanguage", "korean");
        config.Set("scenarioFolder", "d");
        config.Set("missionSpec", "{scenarioFolder}/{local.1}.{currentLanguage}");
        return config;
    }

    /// <summary>기본 파일을 작업본에만 만들고 실제 Config 소비자가 시작 값과 브리핑을 읽는다.</summary>
    [Fact]
    public void MissingEnglishCreatesReadableDefaultWithoutChangingConfiguration()
    {
        using var temp = new EditorTempRoot();
        Directory.CreateDirectory(temp.Source);
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var config = Configuration();
        string before = config.Configuration.Text;
        bool changed = config.Configuration.Changed;
        int count = config.Registry.Objects.Count;
        var files = new EditorScenarioFiles(workspace, config);

        EditorScenarioPaths paths = files.ResolvePaths("New Map_1");
        Assert.Equal("d/New Map_1.korean", paths.Requested.Replace('\\', '/'));
        Assert.Equal("d/New Map_1.english", paths.English.Replace('\\', '/'));
        Assert.True(files.EnsureEnglish("New Map_1"));
        byte[] bytes = File.ReadAllBytes(workspace.Resolve(paths.English));
        Assert.Equal(new byte[] { 0xef, 0xbb, 0xbf }, bytes[..3]);
        string text = Encoding.UTF8.GetString(bytes[3..]);
        Assert.DoesNotContain("\n", text.Replace("\r\n", ""));
        Assert.False(File.Exists(Path.Combine(temp.Source, "d", "New Map_1.english")));
        using var parsed = new Config(new ConfigRegistry());
        parsed.LoadBytes(bytes);
        Assert.Equal("Tutorial", parsed.Get("missionType"));
        Assert.Equal("New Map_1", parsed.Get("title"));
        Assert.Equal("5000", parsed.Get("myStartMoney"));
        Assert.Equal("all", parsed.Get("myTech"));
        Assert.Contains("$Button=Go!,DoNothing,0", parsed.Section("A."));
        Assert.Null(parsed.Get("ai2Name"));
        Assert.Equal(before, config.Configuration.Text);
        Assert.Equal(changed, config.Configuration.Changed);
        Assert.Equal(count, config.Registry.Objects.Count);
        Assert.Equal("korean", config.Configuration.Get("currentLanguage"));
    }

    /// <summary>원본 시나리오를 작업본으로 이관한 뒤 삭제하면 재생성하지 않고 원본을 보존한다.</summary>
    [Fact]
    public void ExistingAndDeletedScenarioAreNeverOverwrittenOrResurrected()
    {
        using var temp = new EditorTempRoot();
        byte[] original = [0xef, 0xbb, 0xbf, 0x78];
        string source = temp.Seed("d/KEEP.english", original);
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var files = new EditorScenarioFiles(workspace, Configuration());
        Assert.True(files.EnsureEnglish("KEEP"));
        string work = workspace.Resolve("d/KEEP.english");
        Assert.Equal(original, File.ReadAllBytes(work));
        File.Delete(work);
        Assert.False(files.EnsureEnglish("KEEP"));
        Assert.False(File.Exists(work));
        Assert.Equal(original, File.ReadAllBytes(source));
    }

    /// <summary>경로 탈출과 Config 치환을 맵 이름으로 주입하지 못하게 파일 접근 전에 거부한다.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("../map")]
    [InlineData("MAP.english")]
    [InlineData("{name}")]
    [InlineData("한글")]
    [InlineData("a\nb")]
    public void InvalidMapNamesAreRejected(string map)
    {
        Assert.Throws<ArgumentException>(() => EditorScenarioFiles.CreateDefaultEnglish(map));
    }

    /// <summary>설정 경로가 없으면 파일을 만들지 않고 오류를 반환한다.</summary>
    [Fact]
    public void MissingMissionPathDoesNotCreateFile()
    {
        using var temp = new EditorTempRoot();
        Directory.CreateDirectory(temp.Source);
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var config = new ConfigInterface(null);
        config.Startup(new());
        var files = new EditorScenarioFiles(workspace, config);
        Assert.Throws<InvalidOperationException>(() => files.EnsureEnglish("NEW"));
        Assert.False(Directory.Exists(temp.Work));
    }

    /// <summary>시나리오 경로에 디렉터리가 있으면 읽기 실패로 처리하고 임시 파일도 만들지 않는다.</summary>
    [Fact]
    public void ExistingDirectoryIsNotTreatedAsMissingScenario()
    {
        using var temp = new EditorTempRoot();
        Directory.CreateDirectory(temp.Source);
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        string target = workspace.Resolve("d/BLOCK.english");
        Directory.CreateDirectory(target);
        var files = new EditorScenarioFiles(workspace, Configuration());
        EditorScenarioPaths paths = files.ResolvePaths("BLOCK");
        Assert.Equal(target, workspace.Resolve(paths.English));
        Assert.True(Directory.Exists(target));
        Assert.Null(workspace.Read(paths.English));
        Assert.Throws<IOException>(() => files.EnsureEnglish("BLOCK"));
        Assert.True(Directory.Exists(target));
        Assert.False(File.Exists(target + ".pending"));
    }

    /// <summary>설정된 시나리오 경로가 작업본 밖으로 벗어나면 쓰기 전에 거부한다.</summary>
    [Fact]
    public void ConfiguredPathCannotEscapeWorkspace()
    {
        using var temp = new EditorTempRoot();
        Directory.CreateDirectory(temp.Source);
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var config = Configuration();
        config.Set("missionSpec", "../outside/{local.1}.{currentLanguage}");
        var files = new EditorScenarioFiles(workspace, config);
        Assert.Throws<ArgumentException>(() => files.EnsureEnglish("NEW"));
        Assert.False(Directory.Exists(Path.Combine(temp.Root, "outside")));
    }

    /// <summary>Save as 복사는 새 이름에 같은 내용을 쓰고, 내용이 다른 대상이 있으면 아무것도 덮지 않는다.</summary>
    /// <remarks>2026-12-20 2.327의 편집 Save as 종료 수정과 함께 추가했다.</remarks>
    [Fact]
    public void CopyAsDuplicatesScenarioAndKeepsDifferentTarget()
    {
        using var temp = new EditorTempRoot();
        byte[] original = [0xef, 0xbb, 0xbf, 0x78];
        temp.Seed("d/OLD.english", original);
        temp.Seed("d/TAKEN.english", [0xef, 0xbb, 0xbf, 0x79]);
        using var workspace = new EditorCatalogWorkspace(new GameFileSystem(temp.Source, []), temp.Work);
        var files = new EditorScenarioFiles(workspace, Configuration());

        files.CopyAs("OLD", "NEW");
        Assert.Equal(original, File.ReadAllBytes(workspace.Resolve("d/NEW.english")));
        files.CopyAs("NEW", "new");
        Assert.Throws<IOException>(() => files.CopyAs("OLD", "TAKEN"));
        Assert.Equal(new byte[] { 0xef, 0xbb, 0xbf, 0x79 }, workspace.Read("d/TAKEN.english"));
    }
}
