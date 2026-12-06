using Netstorm.Client.Input;

// 원문 다섯 이름의 명령값과 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/ScenarioObjectInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class ScenarioObjectInputTests
{
    /// <summary>원문 이름 다섯 개를 같은 번호로 변환한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("makemine", 0x030000afu)]
    [InlineData("MakeMine", 0x030000afu)]
    [InlineData("inflictdamage", 0x030000e2u)]
    [InlineData("destroypiece", 0x03000015u)]
    [InlineData("turntoobelisk", 0x030000ceu)]
    [InlineData("meltdown", 0x030000f8u)]
    [InlineData("MELTDOWN", 0x030000f8u)]
    [InlineData("meltdown\0extra", 0x030000f8u)]
    [InlineData("make", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, ScenarioObjectInput.ScenarioObjectScriptCode(name));
    }

    /// <summary>입력 플래그를 제외하고 다섯 명령을 분류한다.</summary>
    /// <param name="command">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x030000afu, true)]
    [InlineData(0x030000e2u, true)]
    [InlineData(0x03000015u, true)]
    [InlineData(0x030000ceu, true)]
    [InlineData(0x030000f8u, true)]
    [InlineData(0x030000afu | 0x20000000u, true)]
    [InlineData(0xafu, false)]
    [InlineData(0x02000049u, false)]
    public void ClassificationMasksFlags(uint command, bool expected)
    {
        Assert.Equal(expected, ScenarioObjectInput.IsScenarioObjectCommand(command));
    }
}
