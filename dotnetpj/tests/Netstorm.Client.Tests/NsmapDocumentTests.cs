using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Netstorm.Client.Host;

// 커스텀 맵 새 포맷 nsmap을 공통 표본(shared/nsmap)과 저장소의 원본 맵으로 검사한다. 기대값은 tools/nsmap_check.py가 만든 파일이다.
namespace Netstorm.Client.Tests;

/// <summary>nsmap 문서의 읽기·쓰기·변환과 편집 모델이 cpppj와 같은지 본다.</summary>
/// <remarks>2026-12-31 2.517에서 추가했다. cpppj NsmapDocumentTests·NsmapEditTests와 같은 경우를 본다.</remarks>
public sealed class NsmapDocumentTests
{
    /// <summary>공통 표본 폴더다.</summary>
    private static readonly string Samples = Path.Combine(ModTestSupport.Repository, "shared", "nsmap");

    /// <summary>표본 JSON 하나를 읽는다.</summary>
    private static JsonElement Json(string path) => JsonDocument.Parse(File.ReadAllBytes(path)).RootElement.Clone();

    /// <summary>있는 언어 파일만 LF 대본으로 모은다.</summary>
    private static Dictionary<string, string> Scripts(Func<string, string?> file) =>
        NsmapDocument.KnownLanguages.Where(language => file(language) is not null).ToDictionary(language => language, language => NsmapDocument.LegacyScript(File.ReadAllBytes(file(language)!)));

    /// <summary>열려야 하는 표본의 여섯 언어 대본·저장 검사·저장 바이트가 기대값과 같다.</summary>
    [Fact]
    public void ValidSamplesMatch()
    {
        string[] files = Directory.GetFiles(Path.Combine(Samples, "valid"), "*.nsmap");
        Assert.True(files.Length >= 4);
        // 파일마다 확인한다.
        foreach (string file in files)
        {
            string start = file[..^6];
            JsonElement expected = Json(start + ".expected.json");
            NsmapDocument document = NsmapDocument.Decode(File.ReadAllBytes(file));
            Assert.Equal(expected.GetProperty("default").GetString(), document.DefaultLanguage);
            // 언어마다 푼 대본과 로더에 넘길 바이트를 비교한다.
            foreach (JsonProperty script in expected.GetProperty("scripts").EnumerateObject())
            {
                Assert.Equal(script.Value.GetString(), document.Expand(script.Name));
                Assert.Equal([0xef, 0xbb, 0xbf, .. Encoding.UTF8.GetBytes(script.Value.GetString()!.Replace("\n", "\r\n"))], document.ScriptBytes(script.Name));
            }

            Assert.Equal(expected.GetProperty("issues").EnumerateArray().Select(row => string.Join('|', row.EnumerateArray().Select(value => value.GetString()))),
                document.Inspect().Select(issue => string.Join('|', issue.Error ? "error" : "warning", issue.Code, issue.Language, issue.Where)));
            Assert.Equal(File.ReadAllBytes(start + ".saved.nsmap.txt"), document.Encode());
        }
    }

    /// <summary>잘못된 표본은 정해 둔 오류 코드로 거부한다.</summary>
    [Fact]
    public void InvalidSamplesAreRefused()
    {
        JsonElement cases = Json(Path.Combine(Samples, "invalid", "cases.json"));
        string[] files = Directory.GetFiles(Path.Combine(Samples, "invalid"), "*.nsmap");
        Assert.Equal(cases.EnumerateObject().Count(), files.Length);
        // 파일마다 코드까지 확인한다.
        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            var error = Record.Exception(() => { _ = NsmapDocument.Decode(File.ReadAllBytes(file)); });
            Assert.True(error is NsmapException, name + ": " + error);
            Assert.Equal(name + " " + cases.GetProperty(name).GetString(), name + " " + ((NsmapException)error).Code);
        }
    }

    /// <summary>기존 언어별 파일을 합친 결과와 합치지 못한 구역이 기대값과 같다.</summary>
    [Fact]
    public void ConversionSamplesMatch()
    {
        // 변환 표본 폴더마다 확인한다.
        foreach (string folder in Directory.GetDirectories(Path.Combine(Samples, "convert")))
        {
            string At(string name) => Path.Combine(folder, name);
            NsmapConversion result = NsmapDocument.Merge(File.ReadAllBytes(At("map.fort")), Scripts(language => File.Exists(At("map." + language)) ? At("map." + language) : null));
            Assert.Equal(File.ReadAllBytes(At("expected.nsmap")), result.Document.Encode());
            Assert.Equal(Json(At("expected.issues.json")).EnumerateArray().Select(row => string.Join('|', row.EnumerateArray().Select(value => value.ToString()))),
                result.Issues.Select(issue => $"{issue.Language}|{issue.Section}|{issue.Occurrence}|{issue.Reason}"));
        }
    }

    /// <summary>저장소의 원본 맵 전체가 기준 도구와 같은 바이트로 바뀌고, 다시 풀면 원래 대본이 된다.</summary>
    [Fact]
    public void OriginalMapsMatch()
    {
        var prints = Json(Path.Combine(Samples, "originals.json")).EnumerateObject().ToDictionary(item => item.Name, item => item.Value.GetString()!, StringComparer.OrdinalIgnoreCase);
        var files = Directory.GetFiles(Path.Combine(ModTestSupport.Repository, "assets", "game-data", "d")).ToDictionary(path => Path.GetFileName(path)!, path => path, StringComparer.OrdinalIgnoreCase);
        int maps = 0, compared = 0, pairs = 0, whole = 0;
        // 지도가 있는 이름마다 바꾼다. 대본이 없는 5개는 편집기처럼 기본 대본을 붙인다.
        foreach (string fort in files.Keys.Where(name => name.EndsWith(".fort", StringComparison.OrdinalIgnoreCase)))
        {
            string stem = fort[..^5];
            Dictionary<string, string> scripts = Scripts(language => files.GetValueOrDefault(stem + "." + language));
            bool scripted = scripts.Count != 0;
            if (!scripted) scripts["english"] = NsmapDocument.LegacyScript(EditorScenarioFiles.CreateDefaultEnglish(stem));
            byte[] map = File.ReadAllBytes(files[fort]);
            NsmapDocument.CheckFort(map);
            NsmapConversion result = NsmapDocument.Merge(map, scripts);
            byte[] bytes = result.Document.Encode();
            NsmapDocument again = NsmapDocument.Decode(bytes);
            Assert.Equal(map, again.Fort);
            Assert.DoesNotContain(again.Inspect(), issue => issue.Error); // 원본 맵은 모두 저장할 수 있어야 한다.
            maps++;
            if (scripts.Count > 1) { pairs++; whole += result.Issues.Count == 0 ? 1 : 0; }
            if (!scripted) continue;
            Assert.Equal(stem + " " + (prints.GetValueOrDefault(stem) ?? prints.GetValueOrDefault(fort)), stem + " " + Convert.ToHexStringLower(SHA256.HashData(bytes))[..16]);
            Assert.Equal(scripts.First().Value, NsmapDocument.Decode(bytes).Expand(scripts.First().Key));
            compared++;
        }

        Assert.Equal((433, prints.Count, 64, 54), (maps, compared, pairs, whole)); // cpppj 시험과 같은 수다.
    }

    /// <summary>모르는 항목은 정수 자릿수와 실수 표기, 이름 순서까지 cpppj와 같게 남는다.</summary>
    [Fact]
    public void UnknownValuesKeepTheirNotation()
    {
        string fort = Convert.ToBase64String(NsmapDocument.DamagedFort());
        byte[] Source(string value) => Encoding.UTF8.GetBytes("{\"format\":\"netstorm-map\",\"formatVersion\":1.0,\"defaultLanguage\":\"english\",\"map\":{\"encoding\":\"base64\",\"data\":\"" + fort + "\"},\"scenario\":[\"a\"],\"texts\":{\"english\":{}},\"z\":" + value + "}");
        string Saved(string value) { string text = Encoding.UTF8.GetString(NsmapDocument.Decode(Source(value)).Encode()); return text[(text.IndexOf("\"z\": ", StringComparison.Ordinal) + 5)..^3]; } // 저장한 파일에서 z 값만 꺼낸다.
        // 원래 표기 → 저장 표기다.
        foreach (var (value, expected) in new[] { ("9007199254740993", "9007199254740993"), ("-0", "0"), ("5.0", "5"), ("1e5", "1e+05"), ("0.0001", "1e-04"), ("0.25", "0.25"), ("-12.5", "-12.5"), ("1.5e300", "1.5e+300"), ("123456.789", "123456.789") })
            Assert.Equal(expected, Saved(value));
        Assert.Equal("{\n    \"1\": 4,\n    \"\uffee\": 3,\n    \"\U0001f600\": 2\n  }", Saved("{\"\\ud83d\\ude00\":2,\"\\uffee\":3,\"1\":4}"));
        // 너무 큰 수, 짝 없는 대리 문자, 지나친 깊이다.
        foreach (string bad in new[] { "1e999", "\"\\ud800\"", new string('[', 70) + new string(']', 70) })
            Assert.Equal("badJson", Assert.Throws<NsmapException>(() => { _ = NsmapDocument.Decode(Source(bad)); }).Code);
    }

    /// <summary>검사에 쓰는 작은 문서다. 영어가 기본이고 한국어는 일부만 번역했다.</summary>
    private static NsmapDocument Sample() => new()
    {
        Fort = [0x46, 0, 2, 0],
        Scenario = "[Header]\ntitle={t:title}\nmyStartMoney=5000 // keep\n[A.]\n{t:a.body1}\n$Button={t:a.button1},DoNothing,0\n$Timeout=30,DoNothing,0\n\n[Failed][GoodTeamDead]\n{t:failed-goodteamdead.body1}\n[END]\n",
        Texts = new() { ["english"] = new() { ["title"] = "Map", ["a.body1"] = "Hello", ["a.button1"] = "Go!", ["failed-goodteamdead.body1"] = "Lost" }, ["korean"] = new() { ["title"] = "지도" } },
    };

    /// <summary>동작이 거부되고 문서가 그대로인지 본다.</summary>
    private static void Refused(NsmapEdit edit, Action action)
    {
        byte[] before = edit.Document.Encode();
        Assert.ThrowsAny<ArgumentException>(action);
        Assert.Equal(before, edit.Document.Encode());
    }

    /// <summary>설정은 공통 대본에, 이름은 그 언어의 문구로 들어가고 다른 줄은 그대로다.</summary>
    [Fact]
    public void EditsSettingsAndNames()
    {
        var edit = new NsmapEdit(Sample());
        Assert.False(edit.Changed);
        edit.SetSetting("myStartMoney", "9000", "korean");
        Assert.True(edit.Changed);
        Assert.Contains("myStartMoney=\"9000\" // keep\n", edit.Document.Scenario);
        edit.SetSetting("title", "섬 // \"하나\"", "korean");
        Assert.Equal("섬 // `\"하나`\"", edit.Own("title", "korean"));
        Assert.Equal("Map", edit.Own("title", "english"));
        Assert.Contains("title=\"{t:title}\"\n", edit.Document.Scenario);
        edit.SetSetting("ai2Name", "바람", "korean");
        Assert.Equal("바람", edit.Text("ai2.name", "english"));
        edit.SetSetting("ai2Name", "Wind", "english");
        Assert.Equal(("바람", "Wind"), (edit.Text("ai2.name", "korean"), edit.Text("ai2.name", "english")));
        edit.SetSetting("ai2Name", "", "korean");
        Assert.Null(edit.Own("ai2.name", "english"));
        Assert.Contains("ai2Name=\"\"", edit.Document.Scenario);
        edit.Accept();
        Assert.False(edit.Changed);
        Refused(edit, () => edit.SetSetting("title", "a\nb", "english"));
    }

    /// <summary>번역을 넣고 지우고 기본 언어를 바꿔도 빠지는 문구가 없다.</summary>
    [Fact]
    public void EditsTranslations()
    {
        var edit = new NsmapEdit(Sample());
        Assert.Equal([3, 0, 4], new[] { "korean", "english", "german" }.Select(edit.Missing));
        edit.SetText("a.body1", "korean", "안녕\r\n하세요");
        Assert.Equal("안녕\n하세요", edit.Text("a.body1", "korean"));
        edit.SetText("a.body1", "korean", "");
        Assert.Equal("Hello", edit.Text("a.body1", "korean"));
        // 대본의 구조를 바꾸거나 버퍼를 넘는 문구다.
        foreach (var (id, language, value) in new[] { ("a.body1", "english", ""), ("a.button1", "korean", "네, 갑니다"), ("a.button1", "korean", new string('가', 20)), ("a.body1", "korean", "[Header]\nmyStartMoney=1"), ("a.body1", "korean", "$Button=X,MissionAbort,1"), ("a.body1", "korean", "{t:title}") })
            Refused(edit, () => edit.SetText(id, language, value));
        Refused(edit, () => edit.RemoveLanguage("english"));
        edit.SetDefaultLanguage("korean");
        Assert.Equal((0, "지도", "Hello"), (edit.Missing("korean"), edit.Text("title", "korean"), edit.Text("a.body1", "korean")));
        edit.RemoveLanguage("english");
        Assert.Equal(["korean"], edit.Document.Languages());
        Refused(edit, () => edit.SetDefaultLanguage("klingon"));
    }

    /// <summary>메시지와 버튼을 더하고 지우면 처음 문서로 돌아오고, 나머지 줄은 바뀌지 않는다.</summary>
    [Fact]
    public void EditsMessagesAndButtons()
    {
        var edit = new NsmapEdit(Sample());
        byte[] before = edit.Document.Encode();
        Assert.Equal(["[a.]", "[failed][goodteamdead]"], edit.Messages().Select(message => message.Key));
        Assert.Equal(["|a.body1|", "Button|a.button1|DoNothing,0", "Timeout||30,DoNothing,0"], edit.Messages()[0].Items.Select(item => item.Command + "|" + item.Id + "|" + item.Argument));
        int index = edit.AddMessage(["Succeeded", "BadTeamDead"], "korean", "<h2>승리</h2>", "나가기", "MissionAbort", "1");
        Assert.Equal(2, index);
        Assert.EndsWith("[Succeeded][BadTeamDead]\n{t:succeeded-badteamdead.body1}\n$Button={t:succeeded-badteamdead.button1},MissionAbort,1\n\n[END]\n", edit.Document.Scenario);
        Assert.Equal("<h2>승리</h2>", edit.Text("succeeded-badteamdead.body1", "english"));
        // 이미 있거나 쓸 수 없는 조건이다.
        foreach (string[] name in new[] { new[] { "succeeded", "badteamdead" }, ["Header"], ["a]b"], ["한글"] }) Refused(edit, () => edit.AddMessage(name, "english", "x", "y", "DoNothing", "0"));
        Assert.DoesNotContain(edit.Document.Inspect(), issue => issue.Error);
        edit.RemoveMessage(index);
        Assert.Equal(before, edit.Document.Encode());
        Refused(edit, () => edit.RemoveMessage(0));
        edit.AddButton(1, "english", "Leave", "MissionAbort", "0");
        Assert.EndsWith("{t:failed-goodteamdead.body1}\n$Button={t:failed-goodteamdead.button1},MissionAbort,0\n[END]\n", edit.Document.Scenario);
        edit.RemoveItem(1, 1);
        Assert.Equal(before, edit.Document.Encode());
        edit.RemoveItem(1, 0);
        Assert.Empty(edit.Messages()[1].Items);
        edit.AddBody(1, "korean", "졌습니다");
        Assert.Equal(Sample().Scenario, edit.Document.Scenario);
        Refused(edit, () => edit.AddBody(1, "korean", "또"));
        Refused(edit, () => edit.AddButton(0, "english", "Next", "MissionBegin", "two words"));
        Refused(edit, () => edit.AddButton(0, "english", "a,b", "DoNothing", "0"));
    }
}
