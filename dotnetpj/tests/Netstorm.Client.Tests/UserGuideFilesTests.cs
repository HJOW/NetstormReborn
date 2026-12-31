using System.Text;
using Netstorm.Client.Gump;
using Netstorm.Core.Original;

// 사용자 맵 폴더의 캠페인 안내가 목록에 합쳐지는 규칙을 임시 폴더의 실제 파일로 검사한다. 게임 창은 열지 않는다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj UserGuideFilesTests와 같은 경우를 본다.</summary>
/// <remarks>2026-12-31 2.520에서 추가했다(CM-GUIDE-1).</remarks>
public sealed class UserGuideFilesTests
{
    /// <summary>임시 사용자 폴더, 메모리의 게임 폴더와 실제 목록 부품 한 벌이다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>임시 폴더다.</summary>
        private readonly EditorTempRoot _temp = new();
        /// <summary>게임 폴더의 파일 이름과 제목이다.</summary>
        public SortedDictionary<string, string> Game { get; } = new(StringComparer.Ordinal);
        /// <summary>실제 설정 등록부다.</summary>
        public ConfigInterface Config { get; }
        /// <summary>검사 대상이다.</summary>
        public TellFileMenus Menus { get; }
        /// <summary>한글이 든 CustomMaps 폴더다.</summary>
        public string Root => Path.Combine(_temp.Root, "안내");

        /// <summary>안내를 두는 하위 폴더까지 만들고 목록 부품을 잇는다.</summary>
        public Scene()
        {
            Directory.CreateDirectory(Path.Combine(Root, "D"));
            Config = new ConfigInterface(path => Game.TryGetValue(path, out string? title) ? Encoding.Latin1.GetBytes("title=\"" + title + "\"\n") : null);
            Config.Configuration.Assign("ready=1\nmissionSpec={local.1}\n");
            // 게임 폴더는 그 언어가 없으면 영어 목록을 준다.
            Menus = new TellFileMenus(Config, pattern =>
            {
                string[] files = [.. Game.Keys.Where(path => path.EndsWith(pattern[pattern.LastIndexOf('.')..], StringComparison.Ordinal))];
                return files.Length != 0 ? files : [.. Game.Keys.Where(path => path.EndsWith(".english", StringComparison.Ordinal))];
            }) { UserGuides = new UserGuideFiles(Root) };
        }

        /// <summary>사용자 폴더에 BOM이 있는 UTF-8 안내를 쓴다.</summary>
        public void Put(string name, string title) => File.WriteAllText(Path.Combine(Root, "D", name), "title=\"" + title + "\"\n[Overview]\n" + title + "\n", new UTF8Encoding(true));

        /// <summary>목록을 연 원본 바이트다.</summary>
        public string Html(string language = "english") => Menus.Inline("d/guide*." + language, "Tell", "{cur.file}.overview");

        /// <summary>링크의 이름과 제목을 "이름=제목" 꼴로 이어 돌려준다.</summary>
        public string List(string language = "english")
        {
            string html = ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(Html(language)));
            return string.Join('|', System.Text.RegularExpressions.Regex.Matches(html, "cmd:Tell,(.*?)\\.overview\">(.*?)</a>").Select(match => match.Groups[1].Value + "=" + match.Groups[2].Value));
        }

        /// <summary>목록 부품과 임시 폴더를 반납한다.</summary>
        public void Dispose() { Menus.Dispose(); _temp.Dispose(); }
    }

    /// <summary>두 폴더를 이름순으로 합치고, 같은 이름은 사용자 것을 쓰며, 고치거나 지운 것을 다음 목록에 반영한다.</summary>
    [Fact]
    public void JoinsGameListAndWinsByName()
    {
        using var scene = new Scene();
        scene.Game["d/GuideB.english"] = "Game B"; scene.Game["d/GuideD.english"] = "Game D";
        Assert.Equal("GuideB=Game B|GuideD=Game D", scene.List());
        scene.Put("GuideC.english", "나의 캠페인"); scene.Put("guideb.ENGLISH", "My B"); scene.Put("Other.english", "Not a guide");
        Assert.Equal("GuideB=My B|GuideC=나의 캠페인|GuideD=Game D", scene.List());
        Config? item = scene.Config.Registry.FindByName("GuideC");
        Assert.Equal("CustomMaps/D/GuideC.english", item!.GetRaw("path"));
        scene.Put("GuideC.english", "Edited"); File.Delete(Path.Combine(scene.Root, "D", "guideb.ENGLISH"));
        Assert.Equal("GuideB=Game B|GuideC=Edited|GuideD=Game D", scene.List());
        Assert.Same(item, scene.Config.Registry.FindByName("GuideC"));
        Directory.Delete(Path.Combine(scene.Root, "D"), true);
        Assert.Equal("GuideB=Game B|GuideD=Game D", scene.List());
    }

    /// <summary>고른 언어가 하나라도 있으면 그 언어만, 없으면 영어를 보인다.</summary>
    [Fact]
    public void LanguageRuleMatchesElectron()
    {
        using var scene = new Scene();
        scene.Game["d/GuideB.english"] = "Game B"; scene.Game["d/GuideG.german"] = "Deutsch G"; scene.Put("GuideA.english", "Mine");
        Assert.Equal("GuideA=Mine|GuideB=Game B", scene.List("korean"));
        Assert.Equal("GuideG=Deutsch G", scene.List("german"));
        scene.Put("GuideA.korean", "내 것");
        Assert.Equal("GuideA=내 것", scene.List("korean"));
        scene.Config.Configuration.Set("currentLanguage", "english"); scene.Menus.InvalidateLanguageFiles();
        Assert.Equal("Mine", scene.Config.Registry.FindByName("GuideA")!.GetRaw("title"));
    }

    /// <summary>공식 목록과 폴더 밖의 파일에는 손대지 않는다.</summary>
    [Fact]
    public void AnswersOnlyGuidePatternAndNames()
    {
        using var scene = new Scene();
        scene.Put("Guide1.english", "A"); scene.Put("offical1.english", "B"); var files = new UserGuideFiles(scene.Root);
        Assert.Equal(["CustomMaps/D/Guide1.english"], files.Match("D\\Guide*.english"));
        // 다른 패턴에는 답하지 않는다.
        foreach (string pattern in new[] { "d/offical*.english", "d/*.english", "d/guide*.fort", "guide*.english", "d/guide*.klingon", "" }) Assert.Empty(files.Match(pattern));
        // 안내 이름이 아니거나 없는 파일이다.
        foreach (string path in new[] { "d/Guide1.english", "CustomMaps/D/offical1.english", "CustomMaps/D/guide/../../Guide1.english", "CustomMaps/D/Guide9.english", "CustomMaps/D/Guide1" }) Assert.Null(files.Read(path));
        Assert.NotNull(files.Read("CustomMaps/D/Guide1.korean"));
    }

    /// <summary>원본의 80개 한도를 넘어도 목록이 열리고, 본문이 넘치면 게임 폴더의 뒤쪽 줄부터 빠진다.</summary>
    [Fact]
    public void ManyCampaignsStayInsideHtmlBody()
    {
        using var scene = new Scene();
        // 원본 배포본의 개수다.
        for (int index = 0; index < 67; index++) scene.Game["d/GuideGame" + index + ".english"] = "Original campaign " + index;
        // 합쳐서 80개를 넘긴다.
        for (int index = 0; index < 60; index++) scene.Put("GuideMine" + index + ".english", "내 캠페인 " + index);
        string html = scene.Html(), list = scene.List();
        Assert.True(html.Length <= 7168 && html.EndsWith("</a>", StringComparison.Ordinal));
        Assert.Equal(60, list.Split("내 캠페인").Length - 1);
        Assert.Contains("GuideGame0=", list); Assert.DoesNotContain("GuideGame9=", list);
    }
}
