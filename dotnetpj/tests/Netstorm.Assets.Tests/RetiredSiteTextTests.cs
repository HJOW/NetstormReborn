using System.Text;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RetiredSiteTextTests 형식이 있다.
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

    /// <summary>배포하는 번역본도 같은 규칙으로 옛 사이트가 사라진다.</summary>
    [Theory]
    [InlineData("korean")]
    [InlineData("japanese")]
    [InlineData("german")]
    [InlineData("french")]
    [InlineData("spanish")]
    public void TranslatedText_HasNoRetiredSite(string language)
    {
        // 도움말과 안내 파일을 차례로 읽어 폐쇄된 사이트 문구가 지워지는지 확인한다.
        foreach (string name in new[] { "help", "tell" })
        {
            byte[] source = File.ReadAllBytes(Path.Combine(RepositoryRoot(), "assets", "lang", language, "d", name + "." + language));
            byte[] changed = RetiredSiteText.Apply("d/" + name + "." + language, source);
            string text = Encoding.UTF8.GetString(changed);
            Assert.DoesNotContain("netstormhq", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(RetiredSiteText.SupportUrl, text.Replace("<br>", "", StringComparison.Ordinal));
        }
    }

    /// <summary>여섯 언어에서 업데이트·기술 지원 팁이 없어지고 번호가 0부터 39까지 이어지며 마지막 팁만 두 번 나온다.</summary>
    /// <param name="language">언어 이름이다. 영어는 원본 파일을 쓴다.</param>
    /// <remarks>2026-12-30 DN 2.510(DN-TIP-1)에서 추가했다. cpppj CP1593·webpj E3072와 같은 결과여야 한다.</remarks>
    [Theory]
    [InlineData("english")]
    [InlineData("korean")]
    [InlineData("japanese")]
    [InlineData("german")]
    [InlineData("french")]
    [InlineData("spanish")]
    public void SupportTipIsRemovedAndNumbersShift(string language)
    {
        byte[] source = language == "english" ? ArchivedTell()
            : File.ReadAllBytes(Path.Combine(RepositoryRoot(), "assets", "lang", language, "d", "tell." + language));
        // 줄바꿈 두 종류에서 같은 결과를 확인한다.
        foreach (string newline in new[] { "\n", "\r\n" })
        {
            byte[] input = Encoding.Latin1.GetBytes(Encoding.Latin1.GetString(source).Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", newline, StringComparison.Ordinal));
            List<string> before = Tips(input), after = Tips(RetiredSiteText.Apply("d/tell." + language, input));
            Assert.Equal(40, before.Count); Assert.Equal(40, after.Count);
            Assert.Equal(before[1..39], after[..38]); // 옛 1~38번이 하나씩 당겨진다.
            Assert.Equal(after[38], after[39]); Assert.Contains("tipNumber=0", after[38]); Assert.DoesNotContain(after[..38], tip => tip.Contains("tipNumber=0", StringComparison.Ordinal));
            Assert.Equal(39, after.Distinct().Count()); Assert.Contains("F2", after[0]);
            Assert.DoesNotContain(after, tip => tip.Contains("HJOW", StringComparison.OrdinalIgnoreCase) || tip.Contains("netstormhq", StringComparison.OrdinalIgnoreCase));
            byte[] once = RetiredSiteText.Apply("d/tell." + language, input); Assert.Equal(once, RetiredSiteText.Apply("d/tell." + language, once)); // 다시 적용해도 같다.
        }
    }

    /// <summary>자료 묶음에서 고치기 전의 영어 안내 파일을 읽는다. 파일 시스템으로 읽으면 이미 고친 내용이 나온다.</summary>
    private static byte[] ArchivedTell()
    {
        TaffArchive archive = TaffArchive.Open(OriginalData.RequireFile("netstorm.tarc"));
        Assert.True(archive.TryFind("d/tell.english", out TaffEntry entry)); return archive.Read(entry);
    }

    /// <summary>파일이 마지막 팁에서 줄바꿈 없이 끝나도 옛 번호의 팁을 새 줄에 쓰고, 지울 팁이 없으면 바이트를 그대로 둔다.</summary>
    [Fact]
    public void LastTipWithoutNewlineAndUntouchedTips()
    {
        // 영어 안내 파일로 보고 사이트 문구 제거를 적용한다.
        static string Run(string source) => Encoding.Latin1.GetString(RetiredSiteText.Apply("d/tell.english", Encoding.Latin1.GetBytes(source)));
        Assert.Equal("[TipList]\nTip0=\"One\"\nTip1=\"Done!<$Config,tipNumber=0>\"\nTip2=\"Done!<$Config,tipNumber=0>\"",
            Run("[TipList]\nTip0=\"Visit NetstormHQ\"\nTip1=\"One\"\nTip2=\"Done! See netstormhq.<$Config,tipNumber=0>\""));
        // 바뀌지 않아야 하는 팁 본문이다.
        const string kept = "tip0=\"One\" \r\ntip1=\"Done!<$Config,tipNumber=0>\"\r\n";
        Assert.Equal(kept, Run(kept));
    }

    /// <summary>번호가 이어지는 팁 본문을 순서대로 읽는다. 번호가 건너뛰면 실패한다.</summary>
    /// <param name="data">안내 파일 바이트다.</param>
    private static List<string> Tips(byte[] data)
    {
        var tips = new List<string>();
        // 한 줄에 팁 하나씩 들어 있다.
        foreach (string line in Encoding.UTF8.GetString(data).Split('\n'))
        {
            string head = "tip" + tips.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "=\"";
            if (!line.StartsWith("tip", StringComparison.OrdinalIgnoreCase) || !line.Contains("=\"", StringComparison.Ordinal)) continue;
            Assert.StartsWith(head, line, StringComparison.OrdinalIgnoreCase); tips.Add(line[head.Length..].TrimEnd());
        }
        return tips;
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

    /// <summary>기술 지원 절이 파일의 마지막이거나 본문이 비어도 새 문장으로 바뀌고, 다음 절은 그대로 남는다.</summary>
    /// <param name="body">제목 줄 뒤의 본문이다.</param>
    /// <param name="next">뒤따르는 절이다. 비면 파일이 거기서 끝난다.</param>
    /// <remarks>2026-12-26 DN 2.475(DN-CP1579-1-02)에서 cpppj 1579의 경계와 맞춰 추가했다.</remarks>
    [Theory]
    [InlineData("", "")]
    [InlineData("old text", "")]
    [InlineData("old text\n<p>more\n", "")]
    [InlineData("", "[Next]\nkeep\n")]
    [InlineData("old text\n", "[Next]\nkeep\n")]
    public void TechSupportSectionAtEndOrEmpty(string body, string next)
    {
        // LF와 CRLF 파일을 모두 본다.
        foreach (string newline in new[] { "\n", "\r\n" })
        {
            string source = ("[First]\nstay\n[TechSupport]\n<h2>Support\n" + body + next).Replace("\n", newline, StringComparison.Ordinal);
            string text = Encoding.UTF8.GetString(RetiredSiteText.Apply("d/tell.english", Encoding.ASCII.GetBytes(source)));
            string tail = next.Replace("\n", newline, StringComparison.Ordinal);
            string head = "[First]\nstay\n[TechSupport]\n<h2>Support\n<p>{Text}\n".Replace("\n", newline, StringComparison.Ordinal);
            Assert.StartsWith(head + RetiredSiteText.SupportSentence("english"), text);
            Assert.DoesNotContain("old text", text);
            Assert.DoesNotContain("more", text);
            Assert.EndsWith(tail, text);
        }
    }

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
