using Netstorm.Client.Input;

// 일반 CreateAt 이름표를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/CreateAtInput.cpp의 이름표를 검사한다.</summary>
public sealed class CreateAtInputTests
{
    /// <summary>원문 이름표의 ASCII 대소문자 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("createat", 0x020000e0u)]
    [InlineData("CreateAt", 0x020000e0u)]
    [InlineData("CREATEAT", 0x020000e0u)]
    [InlineData("createat\0extra", 0x020000e0u)]
    [InlineData("create", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, CreateAtInput.CreateAtScriptCode(name));
    }
}
