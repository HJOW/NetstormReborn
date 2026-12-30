using System.Text;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 KoreanMissionBodyTests 형식이 있다.
namespace Netstorm.Assets.Tests;

/// <summary>배포된 한국어 공식 임무 본문·Tell·번역표의 로더 결선을 검사한다.</summary>
/// <remarks>근거: DN-KO-1a. Game 빌드에 외부 파일로 들어간 assets/lang/korean 본문을 한국어 설정 로더가 읽는다. 2026-12-15 R6-G5a1d 다음 단위에서 추가했다.</remarks>
public sealed class KoreanMissionBodyTests
{
    /// <summary>저장소의 한국어 언어 폴더를 찾는다.</summary>
    /// <returns>assets/lang/korean 절대 경로.</returns>
    private static string RequireKoreanDirectory()
    {
        string? data = GameDataLocator.FindDataDirectory();
        Assert.NotNull(data);
        string korean = Path.Combine(Path.GetDirectoryName(data)!, "lang", "korean");
        Assert.True(Directory.Exists(korean), "저장소에 assets/lang/korean 폴더가 없음");
        return korean;
    }

    /// <summary>배포된 한국어 임무 본문을 한국어 설정으로 읽는다.</summary>
    [Fact]
    public void DeployedKoreanMissionBody_LoadsWithKoreanLanguage()
    {
        var files = GameFileSystem.Open(RequireKoreanDirectory());
        var resources = new GameResources(files, "korean");

        LoadedMission mission = Assert.IsType<LoadedMission>(resources.TryLoadMission("thewarbegins"));
        Assert.Equal("korean", mission.Language);
        // 섹션·링크·치환자·대본 명령 구조가 보존된다.
        Assert.Contains("전쟁의 시작!", mission.Script.GetSection("A."));
        Assert.NotEmpty(mission.Script.GetSection("Succeeded"));
        Assert.NotEmpty(mission.Script.GetSection("Failed"));
    }

    /// <summary>배포된 한국어 Tell의 묻기 창 단추와 치환자를 보존한다.</summary>
    [Fact]
    public void DeployedKoreanTell_PreservesAskButtonsAndPlaceholders()
    {
        var files = GameFileSystem.Open(RequireKoreanDirectory());
        var resources = new GameResources(files, "korean");

        LoadedMission tell = Assert.IsType<LoadedMission>(resources.TryLoadMission("tell"));
        Assert.Equal("korean", tell.Language);
        string asksend = tell.Script.GetSection("asksend");
        Assert.Contains("$Button=예,SendAllBucks,{param.1}", asksend);
        Assert.Contains("$Button=아니오,DoNothing,0", asksend);
        Assert.Contains("{h2}", asksend);
        Assert.Contains("{Text}", asksend);
    }

    /// <summary>배포된 한국어 번역표가 취소 키를 번역하고 없는 키는 영어를 둔다.</summary>
    [Fact]
    public void DeployedKoreanXlat_TranslatesCancel()
    {
        var files = GameFileSystem.Open(RequireKoreanDirectory());
        byte[]? data = files.TryReadAllBytes("xlat.korean");
        Assert.NotNull(data);
        var table = XlatTable.FromFileBytes(data);

        Assert.Equal("취소", table.Translate("Cancel"));
        Assert.Equal("NoSuchKey", table.Translate("NoSuchKey"));
    }

    /// <summary>한국어 본문이 없으면 영어 대체가 보존된다.</summary>
    [Fact]
    public void KoreanMissing_FallsBackToEnglish()
    {
        string root = Path.Combine(Path.GetTempPath(), "ns-korean-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "d"));
            File.WriteAllText(Path.Combine(root, "d", "thewarbegins.english"), "[Header]\nname = The War Begins\n");
            var resources = new GameResources(GameFileSystem.Open(root), "korean");

            LoadedMission mission = Assert.IsType<LoadedMission>(resources.TryLoadMission("thewarbegins"));
            Assert.Equal("english", mission.Language);
            Assert.Equal("The War Begins", mission.Script.GetHeader("name"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
