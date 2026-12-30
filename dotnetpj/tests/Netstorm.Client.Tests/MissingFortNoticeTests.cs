using System.Text;
using Netstorm.Client;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 MissingFortNoticeTests 형식이 있다.
namespace Netstorm.Tests;

/// <summary>맵 파일이 없는 미션을 종료 대신 안내로 바꾸는 판정과 본문을 검사한다. 2026-12-25 DN 2.451에서 추가했다.</summary>
public sealed class MissingFortNoticeTests
{
    /// <summary>대본만 있는 미션, 맵까지 있는 미션, 다른 맵을 쓰는 미션을 가진 가짜 파일로 설정을 연다.</summary>
    private static ConfigInterface Open()
    {
        // 문자열을 Latin1 바이트로 바꿔 돌려준다.
        static byte[] Bytes(string text) => Encoding.Latin1.GetBytes(text);
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["d\\setup.cfg"] = Bytes("DataDir = \"\\D\"\r\ncurrentLanguage=\"english\"\r\n"
                + "missionSpec = \"{DataDir}\\{local.1}.{currentLanguage}\"\r\nfortSpec = \"{DataDir}\\{local.1}.fort\"\r\n"),
            ["\\D\\Temple.english"] = Bytes("[Header]\r\nmissionType=\"Tutorial\"\r\n"),
            ["\\D\\whole.english"] = Bytes("[Header]\r\nmissionType=\"Tutorial\"\r\n"),
            ["\\D\\whole.fort"] = [1],
            ["\\D\\borrowed.english"] = Bytes("[Header]\r\nloadFort=\"whole\"\r\n"),
            ["\\D\\broken.english"] = Bytes("[Header]\r\nloadFort=\"lost\"\r\n"),
        };
        var configuration = new ConfigInterface(path => files.GetValueOrDefault(path));
        configuration.Startup(new ConfigInterface.StartupOptions());
        return configuration;
    }

    /// <summary>대본은 있고 맵이 없을 때만 실제로 찾은 맵 이름을 돌려준다.</summary>
    [Theory]
    [InlineData("Temple", "Temple")]
    [InlineData("broken", "lost")]
    [InlineData("whole", null)]
    [InlineData("borrowed", null)]
    [InlineData("nothing", null)]
    public void FindsOnlyScriptsWithoutTheirFort(string mission, string? expected)
    {
        ConfigInterface configuration = Open();
        int objects = configuration.Registry.Objects.Count;
        Assert.Equal(expected, MissingFortNotice.Find(configuration, mission));
        Assert.Equal(objects, configuration.Registry.Objects.Count);
    }

    /// <summary>진행 중인 미션 대본의 전역 조회를 바꾸지 않는다.</summary>
    [Fact]
    public void KeepsTheRunningMissionScript()
    {
        ConfigInterface configuration = Open();
        using var running = new MissionScript(configuration, "borrowed");
        Assert.Equal("Temple", MissingFortNotice.Find(configuration, "Temple"));
        Assert.Equal("whole", running.FortName());
    }

    /// <summary>여섯 언어 본문이 서로 다르고 맵 이름과 닫기 단추를 가진다.</summary>
    [Fact]
    public void BodyIsLocalizedAndCloses()
    {
        var bodies = new HashSet<string>();
        // 지원하는 여섯 언어를 확인한다.
        foreach (uint language in new uint[] { 0, ProductPresentation.FrenchLanguage, ProductPresentation.GermanLanguage,
            ProductPresentation.SpanishLanguage, ProductPresentation.JapaneseLanguage, ProductPresentation.KoreanLanguage })
        {
            string body = MissingFortNotice.Body(language, "A<b>");
            Assert.True(bodies.Add(body));
            Assert.Contains("A&lt;b&gt;.fort", body);
            Assert.Contains(",Tell,Blank", body);
        }
    }
}
