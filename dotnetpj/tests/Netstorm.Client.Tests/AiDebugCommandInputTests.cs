using Netstorm.Client.Input;

// 원문 두 진단 명령의 이름표와 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/AiDebugCommandInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class AiDebugCommandInputTests
{
    /// <summary>실제 등록 두 이름만 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("togglereporting", 0x020000d0u)]
    [InlineData("ToggleReporting", 0x020000d0u)]
    [InlineData("toggledebug", 0x020000d1u)]
    [InlineData("ToggleDebug", 0x020000d1u)]
    [InlineData("toggledebug\0extra", 0x020000d1u)]
    [InlineData("toggle", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, AiDebugCommandInput.AiDebugCommandScriptCode(name));
    }

    /// <summary>최상위 수식·뗌 비트만 제거하고 분류한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x020000d0u, true)]
    [InlineData(0x020000d1u, true)]
    [InlineData(0x020000d0u | 0x20000000u, true)]
    [InlineData(0xd0u, false)]
    [InlineData(0x0200001au, false)]
    public void ClassificationMasksFlags(uint code, bool expected)
    {
        Assert.Equal(expected, AiDebugCommandInput.IsAiDebugCommand(code));
    }
}
