using System.Text;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 새 맵의 기본 시나리오와 편집 중인 설정값 풀기를 확인한다. 맵 파일의 열기와 저장은 EditorMapStoreTests가 맡는다.
namespace Netstorm.Client.Tests;

/// <summary>기본 대본의 바이트와 설정값 풀기가 실제 설정을 바꾸지 않는지 본다.</summary>
/// <remarks>2026-12-31 2.518에서 언어별 파일 정책의 시험을 없애고 남은 두 기능만 본다.</remarks>
public sealed class EditorScenarioFilesTests
{
    /// <summary>기본 대본은 BOM이 붙은 CRLF이고 실제 Config가 시작 값과 브리핑을 읽는다. 허용하지 않은 이름은 거부한다.</summary>
    [Fact]
    public void DefaultScriptIsReadable()
    {
        byte[] bytes = EditorScenarioFiles.CreateDefaultEnglish("New Map_1");
        Assert.Equal(new byte[] { 0xef, 0xbb, 0xbf }, bytes[..3]);
        Assert.DoesNotContain("\n", Encoding.UTF8.GetString(bytes[3..]).Replace("\r\n", ""));
        using var parsed = new Config(new ConfigRegistry());
        parsed.LoadBytes(bytes);
        Assert.Equal(("Tutorial", "New Map_1", "5000", "all"), (parsed.Get("missionType"), parsed.Get("title"), parsed.Get("myStartMoney"), parsed.Get("myTech")));
        Assert.Contains("$Button=Go!,DoNothing,0", parsed.Section("A."));
        Assert.Throws<ArgumentException>(() => EditorScenarioFiles.CreateDefaultEnglish("../x"));
    }

    /// <summary>편집 중인 값은 현재 설정으로 풀리고 실제 설정과 등록부는 그대로다.</summary>
    [Fact]
    public void ResolveFieldKeepsConfiguration()
    {
        var config = new ConfigInterface(null);
        config.Startup(new());
        config.Set("base", "42");
        string before = config.Configuration.Text;
        int count = config.Registry.Objects.Count;
        var files = new EditorScenarioFiles(config);
        ScenarioDocument document = ScenarioDocument.FromText("[Header]\nmyStartMoney={base}\n");
        Assert.Equal("42", files.ResolveField(document, "myStartMoney"));
        document.SetLiteral("myStartMoney", "500");
        Assert.Equal(("500", ""), (files.ResolveField(document, "myStartMoney"), files.ResolveField(document, "none")));
        Assert.Equal((before, count), (config.Configuration.Text, config.Registry.Objects.Count));
    }
}
