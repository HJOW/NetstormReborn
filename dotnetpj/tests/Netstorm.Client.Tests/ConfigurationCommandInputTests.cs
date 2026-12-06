using Netstorm.Client.Input;

// 원문 설정 세 명령의 이름표와 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/ConfigurationCommandInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class ConfigurationCommandInputTests
{
    /// <summary>실제 세 이름만 ASCII 대소문자를 무시하고 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("changepal", 0x02000029u)]
    [InlineData("ChangePal", 0x02000029u)]
    [InlineData("CHANGEPRIORITY", 0x0200008au)]
    [InlineData("setforttype", 0x020000c7u)]
    [InlineData("SetFortType", 0x020000c7u)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, ConfigurationCommandInput.ConfigurationCommandScriptCode(name));
    }

    /// <summary>상위 플래그를 제외한 전체 명령으로 분류한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x02000029u, true)]
    [InlineData(0x0200008au, true)]
    [InlineData(0x020000c7u, true)]
    [InlineData(0x02000029u | 0x20000000u, true)]
    [InlineData(0x29u, false)]
    [InlineData(0x0200001cu, false)]
    public void ClassificationMasksFlags(uint code, bool expected)
    {
        Assert.Equal(expected, ConfigurationCommandInput.IsConfigurationCommand(code));
    }
}
