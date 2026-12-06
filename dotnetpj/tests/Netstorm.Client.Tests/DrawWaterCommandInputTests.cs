using Netstorm.Client.Input;

// DrawWater 일반 명령의 원문 이름표를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/DrawWater.cpp의 이름표를 검사한다.</summary>
public sealed class DrawWaterCommandInputTests
{
    /// <summary>실제 원문 이름표의 ASCII 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("drawwater", 0x0200001au)]
    [InlineData("DrawWater", 0x0200001au)]
    [InlineData("DRAWWATER", 0x0200001au)]
    [InlineData("drawwater\0extra", 0x0200001au)]
    [InlineData("draw", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, DrawWaterCommandInput.DrawWaterScriptCode(name));
    }
}
