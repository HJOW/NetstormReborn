using System.Collections.Generic;
using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 MissionScriptTests 형식이 있다.
namespace Netstorm.Tests;

/// <summary>
/// 미션 개체(스크립트·fortSpec·missionType·tellAtList)를 실제 Config와 함께 검사한다.
/// 근거: cpppj/tests/ConfigInterfaceTests.cpp 의 MissionScript_ResolvesScriptFortAndType.
/// Fort reader의 경로·소유 수명도 검사한다. Guide 생성은 미션 실행 조립 때 잇는다. (2026-10-31)
/// </summary>
public sealed class MissionScriptTests
{
    /// <summary>Latin1 바이트로 고정된 가짜 파일 묶음. 경로는 원본 표기 그대로 비교한다.</summary>
    private static Dictionary<string, byte[]> MakeFiles() => new(System.StringComparer.Ordinal)
    {
        ["d\\setup.cfg"] = Latin1("DataDir = \"\\D\"\r\ncurrentLanguage=\"english\"\r\n"
            + "missionSpec = \"{DataDir}\\{local.1}.{currentLanguage}\"\r\nfortSpec = \"{DataDir}\\{local.1}.fort\"\r\n"
            + "banner = \"{mission.title|none}\"\r\n"),
        ["\\D\\first.english"] = Latin1("[Header]\r\nmissionType=\"Tutorial\"\r\ntitle=\"First {DataDir}\"\r\nmyStartMoney=3000 // comment\r\n[@10]\r\nFirst\r\n[@25]\r\nSecond\r\n"),
        ["\\D\\second.english"] = Latin1("missionType=\"Battle\"\r\nloadFort=\"shared\"\r\n"),
    };

    /// <summary>가짜 파일에서 읽는 공급자. 없는 경로는 null.</summary>
    private static Func<string, byte[]?> Reader(Dictionary<string, byte[]> files) =>
        path => files.TryGetValue(path, out byte[]? bytes) ? bytes : null;

    /// <summary>원본 바이트 그대로 두는 Latin1 인코딩.</summary>
    private static byte[] Latin1(string text) => Encoding.Latin1.GetBytes(text);

    /// <summary>미션 개체·추가 설정·loadFort·missionType·fortSpec 경로가 원본과 같이 동작한다.</summary>
    [Fact]
    public void MissionScript_ResolvesScriptFortAndType()
    {
        var files = MakeFiles();
        var config = new ConfigInterface(Reader(files));
        config.Startup(new ConfigInterface.StartupOptions());
        Assert.Equal("none", config.Configuration.Get("banner"));
        using (var first = new MissionScript(config, "first"))
        {
            Assert.True(first.Loaded);
            Assert.Equal("\\D\\first.english", first.ScriptPath);
            Assert.Equal("Tutorial", first.MissionType());
            Assert.Equal("first", first.FortName());
            Assert.Equal("\\D\\first.fort", first.FortPath());
            Assert.Equal("First \\D", first.Get("title"));
            Assert.Null(first.Get("nokey"));
            // 미션 객체가 살아 있는 동안 전역 설정에서 `{mission.??}`가 스크립트 값을 읽는다.
            Assert.Equal("First \\D", config.Configuration.Get("banner"));
            Assert.Equal(5, config.Registry.Objects.Count);
            Assert.Equal("@10;@25;", first.SectionNames("@"));
            Assert.False(first.Set("tellAtList", "@10;@25;"));
            Assert.Equal("@10;@25;", first.Get("tellAtList"));
            Assert.Equal("@10;@25;", config.PathSpec("mission.tellAtList"));
            // 현재 미션 범위가 전역 설정에 직접 키를 만들지는 않는다.
            Assert.Null(config.Configuration.GetRaw("tellAtList"));
            Assert.True(first.Set("title", "Changed {DataDir}"));
            Assert.Equal("Changed \\D", config.Configuration.Get("banner"));
        }
        Assert.Equal(4, config.Registry.Objects.Count);
        Assert.Equal("none", config.Configuration.Get("banner"));
        // loadFort가 없으면 extra가 먼저 들어가고 추가 설정 글이 스크립트보다 먼저 읽힌다.
        using (var second = new MissionScript(config, "second", "missionType=\"Override\";extra=1"))
        {
            Assert.Equal("shared", second.FortName());
            Assert.Equal("\\D\\shared.fort", second.FortPath());
            Assert.Equal("Override", second.MissionType());
            Assert.Equal("1", second.Get("extra"));
        }
        // 스크립트가 없으면 미션 이름이 새 파일 이름이 된다.
        using (var missing = new MissionScript(config, "nofile"))
        {
            Assert.False(missing.Loaded);
            Assert.Equal("", missing.MissionType());
            Assert.Equal("\\D\\nofile.fort", missing.FortPath());
        }
    }
    /// <summary>
    /// 사제 훈련 첫 두 단계의 성공 섹션에 공식 완료 명령이 앞에 붙고 다른 섹션·미션은 그대로인지 검사한다.
    /// 2026-12-05 1.784에서 cpppj Mission.cpp의 PriestTrainingProgressBody(11.01 결함 수정1433)를 옮기며 추가했다.
    /// </summary>
    [Fact]
    public void PriestTrainingSuccessSectionsAppendOfficialDoneCommand()
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["bc1"] = Latin1("missionType=\"Battle\"\n[AI1PriestCaptured]\nOne.\n[AI2PriestCaptured]\nTwo.\n[AI7PriestCaptured]\nSeven.\n[AI8PriestCaptured]\nEight.\n"),
            ["bc2"] = Latin1("[AI2PriestCaptured]\nTwo.\n[Succeeded]\nDone.\n[Failed]\nNo.\n"),
        };
        var config = new ConfigInterface(Reader(files)); config.Configuration.Assign("missionSpec=bc1\n");
        using (var mission = new MissionScript(config, "bc1menu76"))
        {
            Assert.StartsWith("<$Config,Donebc1menu76=1>Two.", mission.Section("AI2PriestCaptured"));
            Assert.StartsWith("<$Config,Donebc1menu76=1>Seven.", mission.Section("AI7PriestCaptured"));
            // AI1·AI8·없는 섹션은 바꾸지 않고, 조회만으로 설정을 쓰지 않는다.
            Assert.StartsWith("One.", mission.Section("AI1PriestCaptured")); Assert.StartsWith("Eight.", mission.Section("AI8PriestCaptured"));
            Assert.DoesNotContain("$Config", mission.Section("AI1PriestCaptured")); Assert.DoesNotContain("$Config", mission.Section("AI8PriestCaptured"));
            Assert.Null(mission.Section("Missing")); Assert.Null(config.Configuration.GetRaw("Donebc1menu76"));
        }
        // 구판 이름도 대소문자와 무관하게 같은 공식 완료 키를 쓴다.
        using (var alias = new MissionScript(config, "BC1Menu"))
            Assert.StartsWith("<$Config,Donebc1menu76=1>Two.", alias.Section("ai2priestcaptured"));
        var second = new ConfigInterface(Reader(files)); second.Configuration.Assign("missionSpec=bc2\n");
        using (var bridging = new MissionScript(second, "bc2bridging76"))
        {
            Assert.StartsWith("<$Config,Donebc2bridging76=1>Two.", bridging.Section("AI2PriestCaptured"));
            Assert.StartsWith("<$Config,Donebc2bridging76=1>Done.", bridging.Section("Succeeded"));
            Assert.StartsWith("No.", bridging.Section("Failed")); Assert.DoesNotContain("$Config", bridging.Section("Failed"));
            Assert.Null(second.Configuration.GetRaw("Donebc2bridging76"));
        }
    }
    /// <summary>선택된 파일 경계와 현재 경로 설정이 미션 반납 뒤에도 유지되고 부재를 다른 reader로 우회하지 않는다.</summary>
    [Fact]
    public void FortReaders_PreserveSourceAndResolveCurrentPathAfterDisposal()
    {
        var files = MakeFiles();
        files["\\D\\shared.fort"] = [1, 2];
        var config = new ConfigInterface(Reader(files));
        config.Startup(new ConfigInterface.StartupOptions());
        var selected = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["\\D\\shared.fort"] = [3, 4],
            ["\\Other\\shared.fort"] = [5, 6],
        };
        Func<string, byte[]?> source = Reader(selected);
        Func<string, byte[]> reader;
        MissionFortFileReader fileReader;
        using (var mission = new MissionScript(config, "second", source: source))
        {
            Assert.Same(source, mission.FileSource());
            Assert.Equal(new byte[] { 3, 4 }, mission.ReadFortImage("shared"));
            reader = mission.FortReader();
            fileReader = mission.FortFileReader(path => "mapped:" + path);
        }
        config.Set("DataDir", "\\Other");
        Assert.Equal(new byte[] { 5, 6 }, reader("shared"));
        MissionFortSourceImage result = fileReader("shared");
        Assert.Equal(new byte[] { 5, 6 }, result.Image);
        Assert.Equal("mapped:\\Other\\shared.fort", result.FileName);
        config.Set("DataDir", "\\D");
        selected.Remove("\\D\\shared.fort");
        Assert.Throws<InvalidOperationException>(() => reader("shared"));
        using var defaultMission = new MissionScript(config, "second");
        Assert.Null(defaultMission.FileSource());
        Assert.Equal(new byte[] { 1, 2 }, defaultMission.ReadFortImage("shared"));
    }

    /// <summary>선택은 파일을 열지 않으며 설정 변경과 미션 반납 뒤에도 선택한 경로를 읽는다.</summary>
    [Fact]
    public void FortSelector_CapturesPathAndDefersRead()
    {
        var files = MakeFiles();
        var config = new ConfigInterface(Reader(files));
        config.Startup(new ConfigInterface.StartupOptions());
        int reads = 0;
        Func<string, byte[]?> source = path =>
        {
            reads++;
            return path == "\\D\\shared.fort" ? [7, 8] : null;
        };
        MissionFortFileSelection selected;
        using (var mission = new MissionScript(config, "second", source: source))
        {
            reads = 0;
            selected = mission.FortFileSelector(path => "mapped:" + path)("shared");
            Assert.Equal(0, reads);
            Assert.Equal("mapped:\\D\\shared.fort", selected.FileName);
        }
        config.Set("DataDir", "\\Other");
        Assert.Equal(new byte[] { 7, 8 }, selected.Read());
        Assert.Equal(1, reads);
    }

    /// <summary>즉시 reader도 파일 읽기보다 먼저 매퍼를 호출해 I/O의 설정 변경과 예외 순서를 보존한다.</summary>
    [Fact]
    public void FortFileReader_MapsBeforeReading()
    {
        var config = new ConfigInterface(Reader(MakeFiles()));
        config.Startup(new ConfigInterface.StartupOptions());
        var calls = new List<string>();
        Func<string, byte[]?> source = path =>
        {
            calls.Add("read:" + path);
            config.Set("DataDir", "\\Other");
            return [9];
        };
        using var mission = new MissionScript(config, "first", source: source);
        config.Set("DataDir", "\\D");
        calls.Clear();
        MissionFortSourceImage result = mission.FortFileReader(path =>
        {
            calls.Add("map:" + path);
            return config.PathSpec("fortSpec", "mapped");
        })("shared");
        Assert.Equal(new[] { "map:\\D\\shared.fort", "read:\\D\\shared.fort" }, calls);
        Assert.Equal("\\D\\mapped.fort", result.FileName);
        Assert.Equal(new byte[] { 9 }, result.Image);
    }

}
