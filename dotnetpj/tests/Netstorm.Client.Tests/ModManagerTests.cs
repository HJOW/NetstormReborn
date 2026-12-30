// 모드 관리 화면의 요청과 본문을 실제 저장소로 확인한다. (2026-12-25 MOD-5a2)
using Netstorm.Client.Host;
using Netstorm.Client.Host.Modding;
using static Netstorm.Client.Tests.ModTestSupport;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ModManagerTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj <c>ClientModManagerTests.cpp</c>의 화면 경우를 옮겼다.</summary>
[Collection("ErrorLogSerial")]
public sealed class ModManagerTests : IDisposable
{
    /// <summary>지원하는 여섯 언어 번호다.</summary>
    private static readonly uint[] Languages = [0, 7, 5, 3, 2, 4];
    /// <summary>시험마다 새로 만드는 폴더다.</summary>
    private readonly string _base = Path.Combine(Path.GetTempPath(), "netstorm-manager-" + Path.GetRandomFileName());
    /// <summary>한글 이름의 사용자 루트다.</summary>
    private UserDataRoot User => new(Path.Combine(_base, "한글 사용자"));
    /// <summary>고를 파일이다.</summary>
    private string Choice => Path.Combine(_base, "선택.nsmod.json");
    /// <summary>다음 미션에 넘어간 모드다.</summary>
    private IReadOnlyList<ModPackageResult> _next = [];
    /// <summary>만든 폴더를 지운다.</summary>
    public void Dispose() { if (Directory.Exists(_base)) Directory.Delete(_base, true); }

    /// <summary>고를 파일을 쓴다.</summary>
    /// <param name="version">버전이다.</param><param name="source">main.js 원문이다.</param>
    private void Write(string version = "1.0.0", string source = "export default ns => {};")
    {
        ModJson package = Package(source);
        package["manifest"].Set("version", version);
        Directory.CreateDirectory(_base); File.WriteAllText(Choice, package.Dump());
    }
    /// <summary>정해진 파일을 고르는 관리자다.</summary>
    private ModManager Open(Func<string?>? picker = null) => new(User, Trusted, (packages, _) => _next = packages, picker ?? (() => Choice));
    /// <summary>다른 창에서 보는 저장소다.</summary>
    private ModStore View() { var store = new ModStore(User, Validator); store.Load(); return store; }

    /// <summary>가져온 모드는 실행하지 않고 꺼진 채 보이며, 켜고 끄면 다음 미션 설정만 바뀐다.</summary>
    [Fact]
    public void ImportThenEnableForTheNextMission()
    {
        Write(source: "throw new Error('must not run at import'); export default () => {};");
        using ModManager manager = Open();
        string detail = manager.Handle("Patch1101.Mods(import)", 7);
        Assert.Contains("$Button=켜기,Tell,Patch1101.Mods(enable,test.mod)\n", detail);
        Assert.DoesNotContain("must not run", detail);
        Assert.Empty(_next);
        Assert.Contains("(disable,test.mod)", manager.Handle("Patch1101.Mods(enable,test.mod)", 7));
        Assert.Single(_next);
        Assert.Contains("$Menu=test.mod (켜짐),Tell,Patch1101.Mods(detail,test.mod)\n", manager.Handle("Patch1101.Mods", 7));
        _ = manager.Handle("Patch1101.Mods(disable,test.mod)", 7); Assert.Empty(_next);
        Assert.Contains("(removeConfirm,test.mod)", manager.Handle("Patch1101.Mods(remove,test.mod)", 7));
        Assert.Single(View().List());
        Assert.Contains("설치한 모드가 없습니다.", manager.Handle("Patch1101.Mods(removeConfirm,test.mod)", 7));
        Assert.Empty(View().List());
    }

    /// <summary>교체는 확인을 거치고, 다른 창을 열었거나 그 사이 목록이 바뀌면 하지 않는다.</summary>
    [Fact]
    public void ReplaceNeedsConfirmation()
    {
        Write();
        using ModManager manager = Open();
        _ = manager.Handle("Patch1101.Mods(import)", 0); Write("2.0.0");
        Assert.Contains("(replaceConfirm,test.mod)", manager.Handle("Patch1101.Mods(import)", 0));
        manager.CancelPending();
        Assert.Contains("confirmation expired", manager.Handle("Patch1101.Mods(replaceConfirm,test.mod)", 0));
        ModStore view = View();
        Assert.Equal("1.0.0", view.List()[0].Package.Package["manifest"]["version"].AsString());
        _ = manager.Handle("Patch1101.Mods(import)", 0); view.SetEnabled("test.mod", true);
        Assert.Contains("Error: ", manager.Handle("Patch1101.Mods(replaceConfirm,test.mod)", 0));
        Assert.True(View().List()[0].Enabled);
        _ = manager.Handle("Patch1101.Mods(refresh)", 0); _ = manager.Handle("Patch1101.Mods(import)", 0); _ = manager.Handle("Patch1101.Mods(replaceConfirm,test.mod)", 0);
        ModStoreEntry entry = Assert.Single(View().List());
        Assert.Equal((false, "2.0.0"), (entry.Enabled, entry.Package.Package["manifest"]["version"].AsString()));
    }

    /// <summary>고르기를 취소하거나 고르는 동안 게임이 끝나면 아무것도 설치하지 않는다.</summary>
    [Fact]
    public void CancelledPickInstallsNothing()
    {
        Write();
        int picks = 0; ModManager? current = null;
        using ModManager manager = Open(() => { if (++picks == 1) return null; current!.Dispose(); return Choice; });
        current = manager;
        Assert.NotEqual("", manager.Handle("Patch1101.Mods(import)", 0));
        Assert.Equal("", manager.Handle("Patch1101.Mods(import)", 0));
        Assert.False(File.Exists(ModStore.StatePath(User)));
    }

    /// <summary>잘못된 파일·요청·손상된 목록은 이유를 보이고 게임을 멈추지 않는다.</summary>
    [Fact]
    public void ErrorsAreShown()
    {
        using ModManager manager = Open();
        Directory.CreateDirectory(_base); File.WriteAllText(Choice, "{bad");
        // 깨진 파일, 없는 동작, 폴더 밖 id다.
        foreach (string target in new[] { "Patch1101.Mods(import)", "Patch1101.Mods(run)", "Patch1101.Mods(enable,../x)", "Patch1101.Mods(" }) Assert.Contains("오류: ", manager.Handle(target, 7));
        Directory.CreateDirectory(User.Saves()); File.WriteAllText(ModStore.StatePath(User), "broken");
        Assert.Contains("오류: ", manager.Handle("Patch1101.Mods(refresh)", 7));
        ModStore.ResetAll(User);
        Assert.DoesNotContain("오류: ", manager.Handle("Patch1101.Mods(refresh)", 7));
    }

    /// <summary>모드가 정한 이름과 설명은 여섯 언어 어디에서도 게임 명령이 되지 않는다.</summary>
    [Fact]
    public void MetadataCannotCreateCommands()
    {
        ModJson package = Package();
        package["manifest"].Set("name", "<h2>bad</h2>\n$Button=HACK,Tell,Quit~X{param.1}").Set("description", "<$Quit,1>\n$Menu=Injected,Tell,Quit\n{global.money}~[B]");
        using (ModStore store = View()) store.Install(package.Dump());
        using ModManager manager = Open();
        foreach (uint language in Languages) // 문구가 달라도 바꾸는 규칙은 같다.
        {
            string body = manager.Handle("Patch1101.Mods(detail,test.mod)", language);
            // 명령으로 해석될 수 있는 문자열이 상세 화면에 남지 않는지 확인한다.
            foreach (string bad in new[] { "$Button=HACK", "$Menu=", "<$Quit", "{global.money}", "~[B]" }) Assert.DoesNotContain(bad, body);
            Assert.Contains("[U+0024]", body);
            Assert.StartsWith($"<h2>{ModManagementPage.Label(language)}</h2>\n", body);
            Assert.Equal(4, body.Split("$Button=").Length - 1);
        }
    }

    /// <summary>긴 안내는 단어 사이에서 줄을 바꾸고 글자 수를 제한한다.</summary>
    [Fact]
    public void LongTextWrapsBetweenWords()
    {
        using ModManager manager = Open();
        Assert.Contains("nächsten<br>Mission.", manager.Handle("Patch1101.Mods", 3));
        Assert.Contains("la<br>siguiente misión.", manager.Handle("Patch1101.Mods", 4));
        Assert.Equal(string.Concat(Enumerable.Repeat("가", 36)) + "<br>가가가가...", ModManagementPage.Literal(new string('가', 41), 40));
        Assert.Equal("a?🌩", ModManagementPage.Literal("a\ud83c🌩"));
    }

    /// <summary>설정 초기화 확인 창이 모드도 지운다고 단추 앞에서 알린다.</summary>
    [Fact]
    public void ResetAllMentionsMods()
    {
        string[] notices = [.. Languages.Select(language => ProductPresentation.TellBody("Patch1101.ResetAll", ProductPresentation.ResetAllBody, language))];
        Assert.Equal(6, notices.Distinct().Count());
        Assert.All(notices, body => { int notice = body.LastIndexOf("<p>", StringComparison.Ordinal); Assert.True(notice > 0 && notice < body.IndexOf("$Button=", StringComparison.Ordinal)); });
        Assert.Contains("모드 원문", notices[1]);
    }
}
