using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 22차 편집 맵 저장소와 시나리오 화면을 임시 폴더의 실제 파일로 검사한다. 게임 창은 열지 않는다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj EditorMapStoreTests와 같은 경우를 본다.</summary>
/// <remarks>2026-12-31 2.518·2.519에서 추가했다.</remarks>
public sealed class EditorMapStoreTests
{
    /// <summary>기존 영어 대본과, 자금이 다른 독일어 대본이다.</summary>
    private const string English = "[Header]\r\ntitle=\"Old\"\r\nmyStartMoney=100\r\n[A.]\r\nHello\r\n$Button=Go!,DoNothing,0\r\n[END]\r\n", German = "[Header]\r\ntitle=\"Alt\"\r\nmyStartMoney=999\r\n[A.]\r\nHallo\r\n$Button=Los!,DoNothing,0\r\n[END]\r\n";

    /// <summary>구역 35개가 있는 작은 지도다. 4번 지도 구역과 10번 자금 구역만 바꿀 수 있다.</summary>
    private static byte[] Fort(byte chaff, byte money = 0)
    {
        var result = new List<byte> { 0x46, 0 };
        // 구역마다 길이와 본문을 붙인다.
        for (int index = 0; index < 35; index++)
        {
            byte[] body = index switch { 4 => [chaff], 10 => [money, 0, 0, 0], _ => [] };
            result.AddRange([(byte)(body.Length + 2), 0, .. body]);
        }

        return [.. result];
    }

    /// <summary>게임 폴더와 사용자 폴더가 있는 한 벌의 저장소다.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>임시 폴더다.</summary>
        private readonly EditorTempRoot _temp = new();
        /// <summary>사용자 맵 폴더의 장치다.</summary>
        public EditorCatalogWorkspace Workspace { get; }
        /// <summary>검사 대상이다.</summary>
        public EditorMapStore Store { get; }
        /// <summary>편집 화면인지 흉내 낸다.</summary>
        public bool Editing { get; set; } = true;
        /// <summary>합치지 못한 알림과 목록 갱신 횟수다.</summary>
        public int Merged, Changed;

        /// <summary>경로 설정만 넣은 저장소를 만든다.</summary>
        public Scene(string language = "korean")
        {
            Directory.CreateDirectory(Path.Combine(_temp.Source, "d"));
            Workspace = new EditorCatalogWorkspace(new GameFileSystem(_temp.Source, []), _temp.Work);
            var config = new ConfigInterface(null);
            config.Startup(new());
            config.Set("fortSpec", "\\D\\{local.1}.fort");
            config.Set("missionSpec", "\\D\\{local.1}." + language);
            Store = new EditorMapStore(Workspace, config) { Editing = () => Editing, Merged = _ => Merged++, Changed = () => Changed++ };
        }

        /// <summary>게임 폴더에 파일을 둔다.</summary>
        public string Game(string name, byte[] bytes) => _temp.Seed("d/" + name, bytes);
        /// <summary>게임 폴더에 글자 파일을 둔다.</summary>
        public void Game(string name, string text) => Game(name, Encoding.ASCII.GetBytes(text));
        /// <summary>사용자 폴더의 파일 경로다.</summary>
        public string User(string name) => Path.Combine(_temp.Work, "D", name);
        /// <summary>사용자 폴더에 파일을 둔다.</summary>
        public void Put(string name, byte[] bytes) { Directory.CreateDirectory(Path.GetDirectoryName(User(name))!); File.WriteAllBytes(User(name), bytes); }
        /// <summary>편집 코드의 지도 저장이다.</summary>
        public void Write(string name, byte[] bytes) { Workspace.Files.EnsureDirectory("D"); Workspace.Files.Writer().Write(User(name), bytes); }
        /// <summary>사용자 맵 폴더의 파일 이름이다.</summary>
        public string[] Files => Directory.Exists(User("")) ? Directory.GetFiles(User("")).Select(path => Path.GetFileName(path)!).Order(StringComparer.Ordinal).ToArray() : [];
        /// <summary>저장된 nsmap을 읽는다.</summary>
        public NsmapDocument Saved(string name) => NsmapDocument.Decode(File.ReadAllBytes(User(name)));
        /// <summary>잠금을 반납하고 임시 폴더를 지운다.</summary>
        public void Dispose() { Workspace.Dispose(); _temp.Dispose(); }
    }

    /// <summary>거부하면서 준 오류 이름이다.</summary>
    private static string Refusal(Action action) => Assert.Throws<NsmapException>(action).Code;

    /// <summary>기존 맵은 열기만 해서는 파일이 생기지 않고, 지도가 바뀌거나 저장할 때 nsmap이 생긴다. 원래 파일은 그대로다.</summary>
    [Fact]
    public void LegacyMapConvertsOnlyWhenSaved()
    {
        using var scene = new Scene();
        string original = scene.Game("OLD.fort", Fort(1));
        scene.Game("OLD.english", English);
        scene.Game("OLD.german", German);
        EditorMapStore store = scene.Store;
        store.Open("OLD");
        Assert.True(!store.Stored && store.Document.Texts.ContainsKey("german"));
        scene.Write("OLD.fort", Fort(1, 7));
        store.FinishOpening();
        scene.Write("OLD.fort", Fort(1, 9));
        store.ThrowFailure();
        Assert.Empty(scene.Files);
        scene.Write("OLD.fort", Fort(2, 9));
        store.ThrowFailure();
        Assert.Equal(["OLD.nsmap"], scene.Files);
        Assert.Equal((1, 1), (scene.Merged, scene.Changed));
        NsmapDocument saved = scene.Saved("OLD.nsmap");
        Assert.Equal(Fort(2, 9), saved.Fort);
        Assert.Contains("Hallo", saved.Expand("german"));
        Assert.Contains("myStartMoney=100", saved.Expand("german"));
        Assert.Equal(Fort(1), File.ReadAllBytes(original));
        scene.Write("OLD.fort", Fort(3));
        Assert.Equal(Fort(3), scene.Saved("OLD.nsmap").Fort);
        Assert.Equal(1, scene.Merged);
        store.Close();
        File.Delete(scene.User("OLD.nsmap"));
        store.Open("OLD"); // 지우면 기존 맵이 다시 열린다.
        Assert.False(store.Stored);
        Assert.Equal(Fort(1), store.Document.Fort);
        store.FinishOpening();
        store.Save();
        Assert.Equal(Fort(1), scene.Saved("OLD.nsmap").Fort);
    }

    /// <summary>새 맵은 여는 순간 기본 시나리오가 든 파일 하나만 생긴다. 대본이 없는 기존 맵도 같은 기본 시나리오로 시작한다.</summary>
    [Fact]
    public void NewMapIsOneFile()
    {
        using var scene = new Scene();
        scene.Store.Open("NEW");
        scene.Write("NEW.fort", Fort(1));
        Assert.Empty(scene.Files);
        scene.Store.FinishOpening();
        Assert.Equal(["NEW.nsmap"], scene.Files);
        NsmapDocument saved = scene.Saved("NEW.nsmap");
        Assert.Equal("NEW", saved.Texts["english"]["title"]);
        Assert.Contains("myStartMoney=5000", saved.Expand("korean"));
        scene.Game("BARE.fort", Fort(1));
        scene.Store.Open("BARE");
        Assert.Equal("BARE", scene.Store.Document.Texts["english"]["title"]);
    }

    /// <summary>같은 이름은 목록에 한 번만 나오고 nsmap의 지도를 읽는다. 손상되거나 새 버전이면 기존 맵을 대신 열지 않는다.</summary>
    [Fact]
    public void ListPrefersNsmapAndKeepsDamagedRows()
    {
        using var scene = new Scene();
        foreach (string name in new[] { "AAA", "MMM", "ZZZ" }) scene.Game(name + ".fort", Fort(1)); // 기존 맵 세 개다.
        var document = new NsmapDocument { Fort = Fort(5), Scenario = "[A.]", Texts = new() { ["english"] = [] } };
        byte[] bytes = document.Encode();
        scene.Put("mmm.nsmap", bytes);
        scene.Put("NEW.nsmap", bytes);
        scene.Put("ZZZ.nsmap", "{broken"u8.ToArray());
        document.Fort = [0x46, 0, 2, 0];
        scene.Put("SHORT.nsmap", document.Encode());
        Assert.Equal(["AAA", "MMM", "NEW", "SHORT", "ZZZ"], scene.Store.Enumerate("\\D\\*.fort").Select(path => Path.GetFileNameWithoutExtension(path)!).Where(name => name.Trim('.').Length != 0).Select(name => name.ToUpperInvariant()));
        Assert.Equal(Fort(5), scene.Store.ReadForList("\\D\\MMM.fort"));
        Assert.Equal(Fort(1), scene.Store.ReadForList("\\D\\AAA.fort"));
        Assert.Equal(NsmapDocument.DamagedFort(), scene.Store.ReadForList("\\D\\ZZZ.fort"));
        Assert.Equal(NsmapDocument.DamagedFort(), scene.Store.ReadForList("\\D\\SHORT.fort")); // 구역이 모자란 지도도 손상된 맵이다.
        Assert.Equal(("badJson", "badMap", "badJson"), (Refusal(() => scene.Store.Check("ZZZ")), Refusal(() => scene.Store.Check("SHORT")), Refusal(() => scene.Store.Open("ZZZ"))));
        Assert.False(scene.Store.Active);
        scene.Put("NEW.nsmap", Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("\"formatVersion\": 1", "\"formatVersion\": 2")));
        Assert.Equal("newerVersion", Refusal(() => scene.Store.Check("NEW")));
        scene.Store.Check("AAA");
        Assert.True(scene.Store.Taken("aaa") && scene.Store.Taken("NEW") && !scene.Store.Taken("FREE"));
    }

    /// <summary>다른 이름으로 저장하면 새 파일만 생기고 원래 맵은 그대로다.</summary>
    [Fact]
    public void SaveAsKeepsOriginal()
    {
        using var scene = new Scene();
        EditorMapStore store = scene.Store;
        store.Open("ONE");
        scene.Write("ONE.fort", Fort(1));
        store.FinishOpening();
        byte[] before = File.ReadAllBytes(scene.User("ONE.nsmap"));
        void Rename() { scene.Write("ONE.fort", Fort(8)); scene.Write("TWO.fort", Fort(8)); scene.Workspace.Files.Delete(scene.User("ONE.fort")); }
        Assert.Equal("nameTaken", Refusal(() => store.SaveAs("one", null, Rename)));
        Assert.Throws<InvalidOperationException>(() => store.SaveAs("TWO", null, () => throw new InvalidOperationException("이름 변경 실패")));
        Assert.Equal("ONE", store.Name); // 이름을 바꾸지 못하면 원래 맵으로 돌아온다.
        store.SaveAs("TWO", null, Rename);
        Assert.Equal("TWO", store.Name);
        Assert.Equal(Fort(8), scene.Saved("TWO.nsmap").Fort);
        Assert.Equal(before, File.ReadAllBytes(scene.User("ONE.nsmap")));
        Assert.Equal(["ONE.nsmap", "TWO.nsmap"], scene.Files);
    }

    /// <summary>Test Battle의 지도는 저장하지 않고, 다른 프로그램이 바꾼 파일은 덮어쓰지 않으며, 편집을 끝내면 기존 방식으로 쓴다.</summary>
    [Fact]
    public void StoredFileIsProtected()
    {
        using var scene = new Scene();
        EditorMapStore store = scene.Store;
        EditorFiles files = scene.Workspace.Files;
        string path = scene.User("MAP.fort");
        store.Open("MAP");
        scene.Write("MAP.fort", Fort(1));
        store.FinishOpening();
        scene.Editing = false;
        scene.Write("MAP.fort", Fort(4));
        Assert.Equal(Fort(1), scene.Saved("MAP.nsmap").Fort);
        scene.Editing = true;
        Assert.Equal(Fort(1), files.TryRead(path));
        Assert.Equal((5, false), (files.Exists(path), files.ReadOnly(path)));
        files.MakeWritable(path, 0x180);
        files.Delete(path);
        Assert.True(File.Exists(scene.User("MAP.nsmap")));
        NsmapDocument other = scene.Saved("MAP.nsmap");
        other.Texts["english"]["title"] = "Changed";
        scene.Put("MAP.nsmap", other.Encode());
        scene.Write("MAP.fort", Fort(6));
        Assert.Equal(("changedOutside", "changedOutside"), (Refusal(store.ThrowFailure), Refusal(store.Save)));
        Assert.Equal(other.Encode(), File.ReadAllBytes(scene.User("MAP.nsmap")));
        store.Close();
        scene.Write("MAP.fort", Fort(7)); // 멀티플레이 요새의 저장이다.
        Assert.Equal(Fort(7), File.ReadAllBytes(path));
    }

    /// <summary>미션은 지도와 대본을 같은 파일에서 읽고, 도중에 파일이 바뀌어도 처음 내용을 쓴다.</summary>
    [Fact]
    public void MissionReadsOneFile()
    {
        using var scene = new Scene();
        scene.Game("OLD.fort", Fort(1));
        scene.Game("OLD.english", English);
        EditorMapStore store = scene.Store;
        store.Open("MAP");
        scene.Write("MAP.fort", Fort(2));
        store.FinishOpening();
        var read = store.TestReader();
        Assert.Equal(Fort(2), read("\\D\\MAP.fort"));
        Assert.Equal("MAP", ScenarioDocument.FromBytes(read("d/map.korean")!).Raw("title"));
        scene.Write("MAP.fort", Fort(3));
        Assert.Equal(Fort(2), read("\\D\\MAP.fort"));
        Assert.Equal(Fort(3), store.TestReader()("\\D\\MAP.fort"));
        Assert.Equal(Fort(1), read("\\D\\OLD.fort"));
        Assert.Equal("Old", ScenarioDocument.FromBytes(read("\\D\\OLD.korean")!).Raw("title"));
        Assert.Null(read("\\D\\NONE.fort"));
        int asked = 0;
        var mission = store.MissionReader(_ => { asked++; return null; });
        Assert.NotNull(mission("\\D\\MAP.german"));
        Assert.Equal(0, asked);
        Assert.Null(mission("\\D\\MAP.gif"));
        Assert.Null(mission("\\D\\OLD.fort"));
        Assert.Equal(2, asked);
        Assert.True(store.HasMission("map") && !store.HasMission("OLD"));
        Assert.True(OfficialMissions.Contains("TheWarBegins") && OfficialMissions.Contains("tutorial1") && OfficialMissions.Contains("KeepIsland3") && !OfficialMissions.Contains("MAP") && !OfficialMissions.Contains("tell"));
    }

    /// <summary>새 맵 MAP을 연 화면을 만든다.</summary>
    private static EditorScenarioController Screen(Scene scene, string language)
    {
        if (!scene.Store.Active) { scene.Store.Open("MAP"); scene.Write("MAP.fort", Fort(1)); scene.Store.FinishOpening(); }
        return new EditorScenarioController(scene.Store, (document, key) => document.Raw(key[(key.IndexOf('.') + 1)..]) ?? "", name => name == "Priest", 1, language);
    }

    /// <summary>화면에 보이는 글자로 행을 고른다.</summary>
    private static EditorScenarioRow Find(EditorScenarioController screen, uint page, string label) => screen.Page(page, _ => false).First(row => row.Label.StartsWith(label, StringComparison.Ordinal));

    /// <summary>여섯 언어의 모든 페이지가 40행 안에 들고 게임 글꼴로 나타낼 수 있다.</summary>
    [Fact]
    public void PagesFitInEveryLanguage()
    {
        using var scene = new Scene();
        // 언어마다 모든 종류의 페이지를 만들어 본다.
        foreach (string language in NsmapDocument.KnownLanguages)
            foreach (uint page in new uint[] { 0, 1, 2, 4, 10, 12, 0x1000000, 0x2000000, 0x3000000, 0x3000001, 0x4000000, 0x4000002, 0x5000000 })
            {
                IReadOnlyList<EditorScenarioRow> rows = Screen(scene, language).Page(page, _ => false);
                Assert.InRange(rows.Count, 1, 40);
                Assert.All(rows, row => Assert.NotEmpty(ExtendedText.EncodeDisplayText(row.Label)));
            }

        Assert.All(Enum.GetValues<ScenarioText>(), text => Assert.All(NsmapDocument.KnownLanguages, language => Assert.NotEmpty(EditorScenarioText.Say(text, language))));
        Assert.Throws<ArgumentOutOfRangeException>(() => Screen(scene, "korean").Page(3, _ => false));
    }

    /// <summary>만든 승리 메시지와 번역이 저장된 파일에 남고, 입력으로 만든 메시지는 그 화면으로 이어지며, 거부 이유는 화면 언어로 나온다.</summary>
    [Fact]
    public void ScreenEditsMessagesAndTranslations()
    {
        using var scene = new Scene();
        EditorScenarioController screen = Screen(scene, "korean");
        Assert.Equal(EditorScenarioController.Stay, screen.Apply(4, "9000"));
        Assert.Equal(EditorScenarioController.Stay, screen.Apply(0, "첫 섬"));
        Assert.True(screen.Dirty);
        uint message = screen.Act(Find(screen, 0x4000000, "승리").Parameter);
        Assert.Equal(0x2000000u | 1u << 8, message);
        Assert.False(Find(screen, 0x4000000, "승리").Enabled);
        uint item = Find(screen, message, "본문").Parameter;
        Assert.Equal(item, screen.Apply(Find(screen, item, "문구 편집").Parameter, "<h2>이겼습니다</h2>"));
        screen.Act(Find(screen, 4, "편집: English").Parameter);
        Assert.Equal("english", screen.Language);
        screen.Apply(Find(screen, item, "문구 편집").Parameter, "<h2>You win</h2>");
        uint button = Find(screen, message, "버튼").Parameter;
        string Reason(Action action) => Assert.ThrowsAny<ArgumentException>(action).Message;
        Assert.Equal(EditorScenarioText.Say(ScenarioText.Rejected, "korean"), Reason(() => screen.Apply(Find(screen, button, "문구 편집").Parameter, "a,b")));
        Assert.Equal(EditorScenarioText.Say(ScenarioText.Invalid, "korean"), Reason(() => screen.Apply(5, "Nothing")));
        Assert.Equal(EditorScenarioText.Say(ScenarioText.TooLong, "korean"), Reason(() => screen.Apply(64, new string('x', 40))));
        Assert.Equal(message, screen.Act(Find(screen, 0x5000001, "지식 보기").Parameter));
        screen.Save();
        Assert.False(screen.Dirty);
        NsmapDocument saved = scene.Saved("MAP.nsmap");
        string korean = saved.Expand("korean"), english = saved.Expand("english");
        Assert.Contains("[Succeeded][BadTeamDead]\n<h2>이겼습니다</h2>\n$Button=미션 나가기,MissionAbort,1\n$Button=Review Knowledge,ShowTechnology,55\n", korean);
        Assert.Contains("title=\"첫 섬\"", korean);
        Assert.Contains("myStartMoney=\"9000\"", korean);
        Assert.Contains("<h2>You win</h2>", english);
        Assert.Contains("title=\"MAP\"", english);
        uint timed = screen.Apply(Find(screen, 0x4000000, "시작하고 몇 초 뒤").Parameter, "090");
        Assert.Contains("90", screen.Page(timed, _ => false)[0].Label);
        Assert.Contains("[@90]\n", screen.Document.Scenario);
        Assert.Equal(0x1000000u, screen.Act(Find(screen, message, "모든 언어에서 삭제").Parameter));
        screen.Save();
        Assert.DoesNotContain("Succeeded", scene.Saved("MAP.nsmap").Expand("korean"));
    }
}
