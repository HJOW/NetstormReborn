using System.Text;
using System.Text.RegularExpressions;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 HelpTopicTranslationTests 형식이 있다.
namespace Netstorm.Assets.Tests;

/// <summary>번역표가 도움말 주제 이름을 바꾸지 않는지 배포 번역본으로 검사한다.</summary>
/// <remarks>
/// 유닛 정보 창은 "종류 이름 + 번역(Type)"으로 도움말 주제를 찾는다. 프랑스어(Tapez)·스페인어(Tipo)·일본어(種類)는 이 말이 번역되어
/// 모든 유닛·건물의 정보 창이 비어 있었다. 2026-12-27 DN 2.486(DN-EXP-H-02)에서 추가했다.
/// </remarks>
public sealed class HelpTopicTranslationTests
{
    /// <summary>다섯 번역의 "Type"은 그대로이고, 사제 주제를 그 이름으로 찾을 수 있다.</summary>
    /// <param name="language">번역 폴더와 확장자 이름이다.</param>
    [Theory]
    [InlineData("korean")]
    [InlineData("japanese")]
    [InlineData("german")]
    [InlineData("french")]
    [InlineData("spanish")]
    public void TypeWordIsNotTranslated(string language)
    {
        string folder = Path.Combine(Root(), "assets", "lang", language);
        string table = Text(Path.Combine(folder, "xlat." + language)), help = Text(Path.Combine(folder, "d", "help." + language));
        Match entry = Regex.Match(table, "\nType\n---\n(.*?)\n===", RegexOptions.Singleline);
        Assert.True(entry.Success, "번역표에 Type 항목이 없음");
        Assert.Equal("Type", entry.Groups[1].Value);
        Assert.Contains("<a name=\"priest" + entry.Groups[1].Value + "\">", help, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>파일을 UTF-8로 읽고 줄바꿈을 하나로 맞춘다.</summary>
    /// <param name="path">읽을 번역 파일이다.</param>
    private static string Text(string path) => Encoding.UTF8.GetString(File.ReadAllBytes(path)).Replace("\r\n", "\n", StringComparison.Ordinal);

    /// <summary>번역 폴더가 있는 저장소 최상위를 시험 위치에서 위로 찾는다.</summary>
    private static string Root()
    {
        // 시험 출력 폴더에서 한 단계씩 올라간다.
        for (DirectoryInfo? at = new(AppContext.BaseDirectory); at is not null; at = at.Parent)
            if (Directory.Exists(Path.Combine(at.FullName, "assets", "lang"))) return at.FullName;
        throw new DirectoryNotFoundException("assets/lang이 있는 저장소를 찾지 못함");
    }
}
