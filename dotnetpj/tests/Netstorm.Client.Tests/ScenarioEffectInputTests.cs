using Netstorm.Client.Input;

// 원문 네 이름의 명령값과 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/ScenarioEffectInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class ScenarioEffectInputTests
{
    /// <summary>원문 등록 철자 네 개를 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("startsmoke", 0x02000035u)]
    [InlineData("StartSmoke", 0x02000035u)]
    [InlineData("lightning", 0x020000b6u)]
    [InlineData("LIGHTNING", 0x020000b6u)]
    [InlineData("createrandomguns", 0x020000f6u)]
    [InlineData("dumpsquids", 0x0200011bu)]
    [InlineData("DumpSquids", 0x0200011bu)]
    [InlineData("smoke", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, ScenarioEffectInput.ScenarioEffectScriptCode(name));
    }

    /// <summary>플래그를 제외하고 네 코드를 분류한다.</summary>
    /// <param name="command">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x02000035u, true)]
    [InlineData(0x020000b6u, true)]
    [InlineData(0x020000f6u, true)]
    [InlineData(0x0200011bu, true)]
    [InlineData(0x02000035u | 0x20000000u, true)]
    [InlineData(0x35u, false)]
    [InlineData(0x02000049u, false)]
    public void ClassificationMasksFlags(uint command, bool expected)
    {
        Assert.Equal(expected, ScenarioEffectInput.IsScenarioEffectCommand(command));
    }
}
