using Netstorm.Client.Input;

// 보호 PE 이름표 네 개를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/VortexCommandInput.cpp의 이름표를 검사한다.</summary>
public sealed class VortexCommandInputTests
{
    /// <summary>원문 네 이름 이외에는 공통 조회를 계속한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("wipeout", 0x0300006fu)]
    [InlineData("WipeOut", 0x0300006fu)]
    [InlineData("ascend", 0x0300007cu)]
    [InlineData("ASCEND", 0x0300007cu)]
    [InlineData("descend", 0x030000a7u)]
    [InlineData("viewmeta", 0x02000013u)]
    [InlineData("ViewMeta", 0x02000013u)]
    [InlineData("wipeout\0extra", 0x0300006fu)]
    [InlineData("wipe", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, VortexCommandInput.VortexCommandScriptCode(name));
    }
}
