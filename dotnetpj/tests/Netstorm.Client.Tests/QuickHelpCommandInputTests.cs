using Netstorm.Client.Input;

// 원문 Help 목록 단일 이름을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/QuickHelpList.cpp의 이름표를 검사한다.</summary>
public sealed class QuickHelpCommandInputTests
{
    /// <summary>원문 543068의 단일 이름 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("createhelplist", 0x0200009cu)]
    [InlineData("CreateHelpList", 0x0200009cu)]
    [InlineData("CREATEHELPLIST", 0x0200009cu)]
    [InlineData("createhelplist\0extra", 0x0200009cu)]
    [InlineData("createhelp", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, QuickHelpCommandInput.CreateHelpListScriptCode(name));
    }
}
