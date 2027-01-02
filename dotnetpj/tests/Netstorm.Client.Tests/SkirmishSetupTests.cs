using Netstorm.Client;
using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 SkirmishSetupTests 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>스커미시 설정·Tell 대상·화면 본문·시작 대본을 게임 실행 없이 검사한다.</summary>
/// <remarks>cpppj tests/SkirmishSetupTests.cpp의 입력과 기대값을 옮겼다. 2026-12-19 2.318에서 추가했다.</remarks>
public sealed class SkirmishSetupTests
{
    /// <summary>대상의 종류와 인자를 읽는다.</summary>
    [Fact]
    public void ParsesTargets()
    {
        Assert.Equal(SkirmishScreen.Main, SkirmishSetup.Parse("Patch1101.Skirmish").Kind);
        Assert.Equal(SkirmishScreen.Count, SkirmishSetup.Parse("Patch1101.SkirmishCount").Kind);
        SkirmishTarget ai = SkirmishSetup.Parse("Patch1101.SkirmishAi(3)");
        Assert.Equal(SkirmishScreen.Ai, ai.Kind); Assert.Equal(new[] { "3" }, ai.Args);
        SkirmishTarget set = SkirmishSetup.Parse("Patch1101.SkirmishSet(ban;4;1)");
        Assert.Equal(SkirmishScreen.Set, set.Kind); Assert.Equal(new[] { "ban", "4", "1" }, set.Args);
        Assert.Equal(SkirmishScreen.Start, SkirmishSetup.Parse("Patch1101.SkirmishStart").Kind);
        Assert.Equal(SkirmishScreen.None, SkirmishSetup.Parse("Patch1101.Credits").Kind);
        Assert.Equal(SkirmishScreen.None, SkirmishSetup.Parse("UCampaign").Kind);
    }

    /// <summary>AI 수·난이도·동맹·금지 유닛(최대 5개)을 적용한다.</summary>
    [Fact]
    public void AppliesActions()
    {
        var settings = new SkirmishSettings();
        Assert.Equal("Patch1101.Skirmish", SkirmishSetup.Apply(settings, ["count", "3"])); Assert.Equal(3, settings.AiCount);
        SkirmishSetup.Apply(settings, ["count", "99"]); Assert.Equal(SkirmishSetup.MaxAi, settings.AiCount);
        Assert.Equal("Patch1101.SkirmishAi(3)", SkirmishSetup.Apply(settings, ["diff", "3", "1"])); Assert.Equal(AiDifficultyLevel.Easy, settings.Ai[1].Difficulty);
        Assert.Equal("Patch1101.SkirmishAi(3)", SkirmishSetup.Apply(settings, ["ally", "3", "1"])); Assert.True(settings.Ai[1].Ally);
        // 일곱 번 골라도 다섯 개까지만 받는다.
        for (int index = 0; index < 7; index++) SkirmishSetup.Apply(settings, ["ban", index.ToString(), "0"]);
        Assert.Equal(SkirmishSetup.MaxBans, settings.Bans.Count);
        Assert.Equal("Patch1101.SkirmishBans(0)", SkirmishSetup.Apply(settings, ["ban", "0", "0"])); Assert.Equal(SkirmishSetup.MaxBans - 1, settings.Bans.Count);
        SkirmishSetup.Apply(settings, ["ban", "26", "2"]); Assert.Equal("outpost", settings.Bans[^1]);
        Assert.Equal("Patch1101.SkirmishBans(0)", SkirmishSetup.Apply(settings, ["clearbans"])); Assert.Empty(settings.Bans);
        Assert.Equal("Patch1101.Skirmish", SkirmishSetup.Apply(settings, ["unknown"]));
    }

    /// <summary>저장과 읽기가 왕복하며 잘못된 저장 값은 정리한다.</summary>
    [Fact]
    public void SavesAndLoads()
    {
        var values = new Dictionary<string, string>();
        var settings = new SkirmishSettings { AiCount = 4 };
        settings.Ai[0] = new(AiDifficultyLevel.Hard, true); settings.Ai[2] = new(AiDifficultyLevel.Easy, false);
        settings.Bans.AddRange(["outpost", "sunCannon"]);
        SkirmishSetup.Save((key, value) => values[key] = value, settings);
        SkirmishSettings loaded = SkirmishSetup.Load(key => values.GetValueOrDefault(key));
        Assert.Equal(4, loaded.AiCount); Assert.Equal(settings.Ai, loaded.Ai); Assert.Equal(settings.Bans, loaded.Bans);
        var bad = new Dictionary<string, string> { ["skirmishAiCount"] = "99", ["skirmishBans"] = "outpost,notAType,sunCannon,sunCannon,windBattery,rainBattery,thunderBattery,bulf" };
        SkirmishSettings cleaned = SkirmishSetup.Load(key => bad.GetValueOrDefault(key));
        Assert.Equal(SkirmishSetup.MaxAi, cleaned.AiCount); Assert.Equal(SkirmishSetup.MaxBans, cleaned.Bans.Count);
        Assert.Equal(1, SkirmishSetup.Load(_ => null).AiCount);
    }

    /// <summary>시작 대본은 AI 수·동맹·금지 설정을 따르고 섬은 서로 다르다.</summary>
    [Fact]
    public void BuildsLaunchScript()
    {
        Assert.True(SkirmishStartIslands.Pool.Length >= SkirmishSetup.MaxAi + 1);
        // 신전과 워크샾 세 기를 놓을 자리가 없어 인공지능이 멈추던 영역이 되돌아오지 않게 한다. (2027-01-02 2.529)
        (string, int)[] small = [("FWOS9", 3), ("Imp3", 5), ("Thundere", 1), ("Thundere", 2), ("school5", 0), ("school5", 1), ("school5", 2), ("sw_m2", 2), ("tnron42", 5)];
        Assert.Empty(SkirmishStartIslands.Pool.Intersect(small));
        var settings = new SkirmishSettings { AiCount = 3 };
        settings.Ai[0] = settings.Ai[0] with { Ally = true };
        settings.Bans.AddRange(["outpost", "sunCannon"]);
        SkirmishLaunch launch = SkirmishSetup.BuildLaunch(settings, 7);
        Assert.Equal(4, launch.Islands.Count); Assert.Equal(4, launch.Islands.Distinct().Count());
        Assert.Equal(2, launch.MapSize); Assert.Equal(0, launch.Central[2]); Assert.True((launch.Central[0] & 63) < 68);
        string script = launch.Script;
        Assert.Contains("ai2Name=", script); Assert.Contains("ai4Name=", script); Assert.DoesNotContain("ai5Name=", script);
        Assert.Contains("myAllyList=\"2\"", script);
        Assert.Contains("ai2AllyList=\"1;2\"", script); Assert.Contains("ai3AllyList=\"3;4\"", script); Assert.Contains("ai4AllyList=\"3;4\"", script);
        Assert.Contains("techAllowed=\"deny;outpost;sunCannon\"", script); Assert.Contains("randGeysers=1", script);
        Assert.Contains("[Succeeded][BadTeamDead]", script); Assert.Contains("[Failed][GoodTeamDead]", script);
        Assert.Equal(script, SkirmishSetup.BuildLaunch(settings, 7).Script);
        Assert.DoesNotContain("techAllowed", SkirmishSetup.BuildLaunch(new SkirmishSettings(), 0).Script);
        var size = new SkirmishSettings { AiCount = 1 };
        Assert.Equal(1, SkirmishSetup.BuildLaunch(size, 1).MapSize); Assert.Equal(2, SkirmishSetup.BuildLaunch(size, 1).Islands.Count);
        size.AiCount = 7;
        Assert.Equal(3, SkirmishSetup.BuildLaunch(size, 1).MapSize); Assert.Equal(8, SkirmishSetup.BuildLaunch(size, 1).Islands.Count);
    }

    /// <summary>시작 브리핑의 제목·참가자 수·시작 단추는 설정 화면과 같은 언어 문구이고, 비영어 대본만 UTF-8 BOM으로 만든다(CPP1554, 2.408).</summary>
    [Fact]
    public void LaunchBriefingFollowsLanguageAndKeepsLayout()
    {
        var settings = new SkirmishSettings { AiCount = 2 };
        string english = SkirmishSetup.BuildLaunch(settings, 5).Script;
        Assert.Contains("title=\"Skirmish\"", english); Assert.Contains("[A.]\n<h2>Skirmish</h2>\n<i>AI players: 2</i>\n\n$Button=Start,DoNothing,0", english);
        string korean = SkirmishSetup.BuildLaunch(settings, 5, 7).Script;
        Assert.Contains("title=\"스커미시\"", korean); Assert.Contains("<h2>스커미시</h2>\n<i>인공지능 수: 2</i>", korean);
        // 언어는 표시 문구에만 쓰고 섬·중앙섬 난수 배치와 AI 설정은 같다.
        Assert.Equal(SkirmishSetup.BuildLaunch(settings, 5).Islands, SkirmishSetup.BuildLaunch(settings, 5, 7).Islands);
        Assert.Equal(english[..english.IndexOf("title=", StringComparison.Ordinal)], korean[..korean.IndexOf("title=", StringComparison.Ordinal)]);
        Assert.Equal(english[english.IndexOf("[Succeeded]", StringComparison.Ordinal)..], korean[korean.IndexOf("[Succeeded]", StringComparison.Ordinal)..]);
        // 여섯 언어 모두 명령(DoNothing) 줄을 보존하고, 영어(0·1)는 1252 바이트, 그 밖은 BOM+UTF-8이며 원래 글자로 되읽힌다.
        foreach (uint language in new uint[] { 0, 1, 2, 3, 4, 5, 7 })
        {
            string script = SkirmishSetup.BuildLaunch(settings, 5, language).Script;
            Assert.Contains(",DoNothing,0\n", script);
            byte[] bytes = SkirmishSetup.EncodeScript(script, language);
            bool bomExpected = language is not (0 or 1);
            Assert.Equal(bomExpected, bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]));
            Assert.Equal(script, Netstorm.Assets.OriginalText.Decode(bytes));
        }
    }

    /// <summary>빈 월드 fort는 섹션 35개를 유지하고 Chaff·영역 표·Terr만 비운다.</summary>
    [Fact]
    public void MakesEmptyWorldFort()
    {
        var source = new List<byte> { (byte)'F', 0 };
        // 길이가 서로 다른 섹션 35개를 만든다.
        for (int index = 0; index < 35; index++)
        {
            byte[] body = Enumerable.Repeat((byte)(index + 1), index == 6 ? 120 : index % 5 + 3).ToArray();
            source.Add((byte)(body.Length + 2)); source.Add((byte)((body.Length + 2) >> 8)); source.AddRange(body);
        }
        byte[] world = SkirmishSetup.MakeEmptyWorldFort(source.ToArray());
        Assert.Equal((byte)'F', world[0]);
        var sections = new List<byte[]>();
        int position = 2;
        // 결과를 다시 섹션으로 읽는다.
        while (sections.Count < 35 && position + 2 <= world.Length)
        {
            int length = world[position] | (world[position + 1] << 8);
            sections.Add(world[(position + 2)..(position + length)]);
            position += length;
        }
        Assert.Equal(35, sections.Count); Assert.Equal(world.Length, position);
        Assert.Equal(new byte[] { 1, 1, 1 }, sections[0]);
        Assert.Equal(1 + 256 * 3, sections[4].Length); Assert.Equal(new byte[] { 2, 99, 0, 0 }, sections[4][..4]);
        Assert.Equal(new byte[120], sections[6]);
        // Terr 섹션은 버전만 남는다.
        for (int index = 15; index < 35; index++) Assert.Equal(new byte[] { 2 }, sections[index]);
        Assert.Empty(SkirmishSetup.MakeEmptyWorldFort([]));
        Assert.Empty(SkirmishSetup.MakeEmptyWorldFort(source.ToArray().AsSpan(0, source.Count - 1)));
        source[0] = (byte)'X';
        Assert.Empty(SkirmishSetup.MakeEmptyWorldFort(source.ToArray()));
    }

    /// <summary>화면 본문은 현재 값·선택 표시·쪽 이동·언어별 문구를 담는다.</summary>
    [Fact]
    public void BuildsScreenBodies()
    {
        var settings = new SkirmishSettings { AiCount = 2 };
        settings.Ai[0] = new(AiDifficultyLevel.Hard, true); settings.Bans.Add("windBattery");
        // 대상 문자열로 스커미시 설정 화면 본문을 만든다.
        string Screen(string target, uint language = 0, Func<string, string>? translate = null) =>
            SkirmishSetup.Build(SkirmishSetup.Parse(target), settings, language, translate);
        string main = Screen("Patch1101.Skirmish");
        Assert.Contains("AI players: 2", main); Assert.Contains("AI 1: Hard / Ally", main); Assert.Contains("AI 2: Normal / Enemy", main);
        Assert.DoesNotContain("AI 3:", main); Assert.Contains("Banned units: 1/5", main);
        Assert.Contains("$Button=Start,Tell,Patch1101.SkirmishStart", main); Assert.Contains("$Button=Cancel,Tell,UCampaign", main);
        Assert.Contains("인공지능 수: 2", Screen("Patch1101.Skirmish", 7)); Assert.Contains("어려움 / 동맹", Screen("Patch1101.Skirmish", 7));
        Assert.Contains("スカーミッシュ", Screen("Patch1101.Skirmish", 5));
        // 유럽어는 공통 자료의 문구를 쓰고 명령은 같다.
        foreach (uint language in new uint[] { 2, 3, 4 })
        {
            Assert.DoesNotContain("AI players:", Screen("Patch1101.Skirmish", language));
            Assert.Contains("Tell,Patch1101.SkirmishStart", Screen("Patch1101.Skirmish", language));
        }
        string count = Screen("Patch1101.SkirmishCount");
        Assert.Contains("$Checked=2,Tell,Patch1101.SkirmishSet(count;2),1,1", count); Assert.Contains("$Checked=7,Tell,Patch1101.SkirmishSet(count;7),0,1", count);
        string ai = Screen("Patch1101.SkirmishAi(2)");
        Assert.Contains("$Checked=Hard,Tell,Patch1101.SkirmishSet(diff;2;3),1,1", ai); Assert.Contains("$Checked=Ally,Tell,Patch1101.SkirmishSet(ally;2;1),1,1", ai);
        string bans = Screen("Patch1101.SkirmishBans(0)", translate: text => text + "!");
        Assert.Contains("$Checked=Wind Generator! - windBattery,Tell,Patch1101.SkirmishSet(ban;0;0),1,1", bans);
        Assert.Contains("$Checked=Rain Generator! - rainBattery,Tell,Patch1101.SkirmishSet(ban;1;0),0,1", bans);
        Assert.Contains("Patch1101.SkirmishBans(1)", bans); Assert.DoesNotContain("Previous page", bans);
        string last = Screen("Patch1101.SkirmishBans(2)", translate: text => text + "!");
        Assert.Contains("Outpost!", last); Assert.Contains("$Checked=Previous page,", last);
        settings.Bans.Clear(); settings.Bans.AddRange(["windBattery", "rainBattery", "thunderBattery", "sunArcher", "windArcher"]);
        Assert.Contains("Five units are banned", Screen("Patch1101.SkirmishBans(0)"));
    }

    /// <summary>금지 유닛의 이름이 TYPE 자료의 description과 같다. 표를 손으로 적어 네 이름이 틀렸던 일이 있어 모두 견준다. 2027-01-01 DN 2.525(CM-SKIRMISH-NAMES)에서 추가했다.</summary>
    [Fact]
    public void BannableNamesMatchTypeData()
    {
        string data = GameDataLocator.FindDataDirectory() ?? throw new InvalidOperationException("게임 자료 없음");
        RiftTypeTable table = MissionFortLoad.LoadTypeTable(new HostStartupScene(data).Files);
        Assert.Equal(27, SkirmishSetup.Bannable.Length);
        Assert.All(SkirmishSetup.Bannable, unit => Assert.Equal(table.Types[table.Find(unit.Type)].Description, unit.Label));
    }
}
