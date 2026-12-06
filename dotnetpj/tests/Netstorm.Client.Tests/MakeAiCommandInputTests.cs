using Netstorm.Client.Input;

// 원문 MakeAi 이름표와 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/MakeAiCommandInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class MakeAiCommandInputTests
{
    /// <summary>같은 이름표만 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("makeai", 0x020000b7u)]
    [InlineData("MakeAi", 0x020000b7u)]
    [InlineData("MAKEAI", 0x020000b7u)]
    [InlineData("makeai\0extra", 0x020000b7u)]
    [InlineData("make", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, MakeAiCommandInput.MakeAiCommandScriptCode(name));
    }

    /// <summary>정확한 일반 명령 DWORD만 구별한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x020000b7u, true)]
    [InlineData(0x020000b7u | 0x20000000u, false)]
    [InlineData(0xb7u, false)]
    public void ClassificationIsExact(uint code, bool expected)
    {
        Assert.Equal(expected, MakeAiCommandInput.IsMakeAiCommand(code));
    }
}
