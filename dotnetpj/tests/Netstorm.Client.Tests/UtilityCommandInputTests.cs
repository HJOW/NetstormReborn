using Netstorm.Client.Input;

// 원문 유틸리티 다섯 명령의 이름표와 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/UtilityCommandInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class UtilityCommandInputTests
{
    /// <summary>실제 다섯 이름만 ASCII 대소문자를 무시하고 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("takescreenshot", 0x0200001cu)]
    [InlineData("TakeScreenshot", 0x0200001cu)]
    [InlineData("urlalias", 0x0200005au)]
    [InlineData("RUN", 0x020000dau)]
    [InlineData("moveisland", 0x02000006u)]
    [InlineData("lookatsid", 0x020000aau)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, UtilityCommandInput.UtilityCommandScriptCode(name));
    }

    /// <summary>상위 표시만 제외하고 명령 번호 전체를 비교한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x0200001cu, true)]
    [InlineData(0x0200005au, true)]
    [InlineData(0x020000dau, true)]
    [InlineData(0x02000006u, true)]
    [InlineData(0x020000aau, true)]
    [InlineData(0x02000006u | 0x20000000u, true)]
    [InlineData(0x06u, false)]
    [InlineData(0x02000029u, false)]
    public void ClassificationMasksFlags(uint code, bool expected)
    {
        Assert.Equal(expected, UtilityCommandInput.IsUtilityCommand(code));
    }
}
