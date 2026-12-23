using System.Text;

namespace Netstorm.Assets.Tests;

/// <summary>NetstormHQ 안내를 걷어 내는 읽기 거름을 원본 영어 자료와 번역본으로 검사한다. 2026-12-23 DN 2.401.</summary>
public sealed class RetiredSiteTextTests
{
    /// <summary>원본 도움말·안내를 파일 시스템으로 읽으면 옛 사이트가 없고 새 지원 주소가 있다.</summary>
    [Theory]
    [InlineData("d/help.english")]
    [InlineData("d/tell.english")]
    public void OriginalEnglishText_HasNoRetiredSite(string path)
    {
        GameFileSystem files = GameFileSystem.Open(OriginalData.RequireDirectory());
        string text = OriginalText.Decode(files.ReadAllBytes(path));
        Assert.DoesNotContain("netstormhq", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Netstorm:HQ", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(RetiredSiteText.SupportUrl, text.Replace("<br>", "", StringComparison.Ordinal));
    }

    /// <summary>배포하는 번역본도 같은 규칙으로 옛 사이트가 사라지고 팁 수는 그대로다.</summary>
    [Theory]
    [InlineData("korean")]
    [InlineData("japanese")]
    [InlineData("german")]
    [InlineData("french")]
    [InlineData("spanish")]
    public void TranslatedText_HasNoRetiredSite(string language)
    {
        foreach (string name in new[] { "help", "tell" })
        {
            byte[] source = File.ReadAllBytes(Path.Combine(RepositoryRoot(), "assets", "lang", language, "d", name + "." + language));
            byte[] changed = RetiredSiteText.Apply("d/" + name + "." + language, source);
            string text = Encoding.UTF8.GetString(changed);
            Assert.DoesNotContain("netstormhq", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(RetiredSiteText.SupportUrl, text.Replace("<br>", "", StringComparison.Ordinal));
            Assert.Equal(Lines(Encoding.UTF8.GetString(source), "tip"), Lines(text, "tip"));
            // 마지막 팁은 번호를 0으로 되돌리는 명령을 남긴다.
            if (name == "tell") Assert.Contains("tipNumber=0", text);
        }
    }

    /// <summary>기술 지원 절은 메일 대신 새 주소를 안내하고, 대상이 아닌 파일은 손대지 않는다.</summary>
    [Fact]
    public void TechSupportSectionAndOtherFiles()
    {
        GameFileSystem files = GameFileSystem.Open(OriginalData.RequireDirectory());
        string tell = OriginalText.Decode(files.ReadAllBytes("d/tell.english"));
        int start = tell.IndexOf("[TechSupport]", StringComparison.Ordinal);
        string section = tell[start..tell.IndexOf("\n[", start + 1, StringComparison.Ordinal)];
        Assert.DoesNotContain("mailto:", section);
        Assert.Contains(RetiredSiteText.SupportSentence("english"), section);
        byte[] other = Encoding.ASCII.GetBytes("<a href=\"http://www.netstormhq.com\">NetstormHQ</a>");
        Assert.Same(other, RetiredSiteText.Apply("d/readme.txt", other));
    }

    /// <summary>지정한 말로 시작하는 줄 수다.</summary>
    /// <param name="text">검사할 본문이다.</param>
    /// <param name="prefix">줄 머리다.</param>
    private static int Lines(string text, string prefix) =>
        text.Split('\n').Count(line => line.StartsWith(prefix, StringComparison.Ordinal));

    /// <summary>assets 폴더가 있는 저장소 최상위 경로를 실행 폴더에서 위로 찾는다.</summary>
    private static string RepositoryRoot()
    {
        // 시험 실행 폴더는 dotnetpj 아래 어디든 될 수 있어 위로 올라가며 찾는다.
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (Directory.Exists(Path.Combine(folder.FullName, "assets", "lang"))) return folder.FullName;
        }

        throw new InvalidOperationException("저장소의 assets/lang을 찾지 못했습니다.");
    }
}
