using Netstorm.Client.Input;

// 원본 기술 이름표 다섯 개를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/RawKnowledgeMenu.cpp의 이름표를 검사한다.</summary>
public sealed class KnowledgeMenuScriptTests
{
    /// <summary>원본 이름 표의 다섯 이름을 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("showtecsidemenu", 0x02000132u)]
    [InlineData("ShowTecSideMenu", 0x02000132u)]
    [InlineData("showtecmenu2", 0x02000133u)]
    [InlineData("gettechnology", 0x0200009fu)]
    [InlineData("GetTechnology", 0x0200009fu)]
    [InlineData("showtechnology", 0x020000a0u)]
    [InlineData("cheatalltechnology", 0x02000028u)]
    [InlineData("CheatAllTechnology", 0x02000028u)]
    [InlineData("showtec", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, KnowledgeMenuScript.KnowledgeScriptCode(name));
    }
}
