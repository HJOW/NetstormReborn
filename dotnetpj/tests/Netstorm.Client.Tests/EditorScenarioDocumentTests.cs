using System.Text;
using Netstorm.Client.Host;

// 시나리오 편집 문서가 바꾼 값 이외의 원문을 보존하고 잘못된 값을 거부하는지 확인한다. 2026-12-19 2.323에서 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj ScenarioDocument·EditorScenarioModel과 같은 저장 규칙의 검사다.</summary>
public sealed class EditorScenarioDocumentTests
{
    /// <summary>검사 대본이다. 주석·중복 키·섹션을 함께 둔다.</summary>
    private const string Script = "[Header]\r\nmissionType=\"Tutorial\"\r\n// 설명\r\nmystartmoney=0 // 시작\r\n\r\n[A.]\r\n<h2>옛 제목</h2>\r\n$Button=Go!,DoNothing,0\r\n\r\n[ai1templedead]\r\n<p>보존\r\n[END]\r\n";

    /// <summary>바꾸지 않으면 입력 바이트 그대로고, 값 하나를 바꾸면 그 값 구간만 달라진다.</summary>
    [Fact]
    public void SetLiteralChangesOnlyTheValue()
    {
        byte[] bytes = [0xef, 0xbb, 0xbf, .. Encoding.UTF8.GetBytes(Script)];
        ScenarioDocument document = ScenarioDocument.FromBytes(bytes);
        Assert.Equal(bytes, document.Serialize());
        Assert.True(document.SetLiteral("myStartMoney", "7777"));
        Assert.Equal(Script.Replace("mystartmoney=0 // 시작", "mystartmoney=\"7777\" // 시작"), document.Text);
        // 같은 값을 다시 쓰면 바뀌지 않는다.
        Assert.False(document.SetLiteral("myStartMoney", "7777"));
    }

    /// <summary>따옴표·백틱·중괄호는 escape하고 줄바꿈과 잘못된 키는 거부한다. 없는 키는 Header 끝에 넣는다.</summary>
    [Fact]
    public void SetLiteralEscapesAndInsertsInHeader()
    {
        ScenarioDocument document = ScenarioDocument.FromBytes(Encoding.ASCII.GetBytes("[Header]\r\nmissionType=\"Tutorial\"\r\n[A.]\r\nbody\r\n"));
        document.SetLiteral("title", "a\"b{c");
        Assert.Equal("a`\"b`{c", document.Raw("title"));
        Assert.Contains("title=\"a`\"b`{c\"\r\n[A.]", document.Text);
        Assert.Throws<ArgumentException>(() => document.SetLiteral("title", "줄\r\n바꿈"));
        Assert.Throws<ArgumentException>(() => document.SetLiteral("bad key", "1"));
    }

    /// <summary>첫 [A.] 본문만 바꾸고 다른 섹션은 그대로 둔다. 본문에 새 섹션 줄은 넣을 수 없다.</summary>
    [Fact]
    public void SetSectionReplacesOnlyTheBriefing()
    {
        ScenarioDocument document = ScenarioDocument.FromBytes([0xef, 0xbb, 0xbf, .. Encoding.UTF8.GetBytes(Script)]);
        Assert.True(document.SetSection("A.", "<h2>새 제목</h2>\r\n"));
        Assert.Contains("[A.]\r\n<h2>새 제목</h2>\r\n[ai1templedead]\r\n<p>보존\r\n[END]", document.Text);
        Assert.DoesNotContain("옛 제목", document.Text);
        Assert.Throws<ArgumentException>(() => document.SetSection("A.", "x\r\n[END]"));
    }

    /// <summary>모델은 지원하는 키의 범위를 검사하고 빈 값은 상속으로 받는다.</summary>
    [Fact]
    public void ModelValidatesSupportedKeys()
    {
        var model = new EditorScenarioModel(ScenarioDocument.CreateDefault("TEST"), (document, key) => document.Raw(key) ?? "", name => name == "sunWalker");
        Assert.True(model.Set("ai2StartMoney", "100"));
        Assert.True(model.Set("myTech", "sunWalker"));
        Assert.True(model.Set("ai2Name", "바람의 중위"));
        model.Set("ai2StartMoney", "");
        Assert.Throws<ArgumentException>(() => model.Set("myStartMoney", "abc"));
        Assert.Throws<ArgumentException>(() => model.Set("myTech", "missing"));
        Assert.Throws<ArgumentException>(() => model.Set("ai2Color", "pink"));
        Assert.Throws<ArgumentException>(() => model.Set("ai2AllyList", "1;;2"));
        Assert.Throws<ArgumentException>(() => model.Set("unknownKey", "1"));
        Assert.Throws<ArgumentOutOfRangeException>(() => model.Set("ai9Name", "x"));
        // 공통값과 참가자 값이 설정 본문에 적용된다.
        model.Set("aiStartMoney", "300");
        Assert.Equal("300", model.Ai(3)["StartMoney"].Effective);
    }
}
