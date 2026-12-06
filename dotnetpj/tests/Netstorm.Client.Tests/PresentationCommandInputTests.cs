using Netstorm.Client.Input;

// 원문 두 이름의 명령값과 분류를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/PresentationCommandInput.cpp의 이름·분류를 검사한다.</summary>
public sealed class PresentationCommandInputTests
{
    /// <summary>두 원문 이름의 실제 명령값만 조회한다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("changefontface", 0x0200001bu)]
    [InlineData("ChangeFontFace", 0x0200001bu)]
    [InlineData("changesoundquality", 0x020000ddu)]
    [InlineData("ChangeSoundQuality", 0x020000ddu)]
    [InlineData("changefontface\0extra", 0x0200001bu)]
    [InlineData("change", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, PresentationCommandInput.PresentationCommandScriptCode(name));
    }

    /// <summary>정확한 일반 명령 DWORD 두 개를 구별한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <param name="expected">분류 결과다.</param>
    [Theory]
    [InlineData(0x0200001bu, true)]
    [InlineData(0x020000ddu, true)]
    [InlineData(0x0200001bu | 0x20000000u, false)]
    [InlineData(0x1bu, false)]
    [InlineData(0x02000029u, false)]
    public void ClassificationIsExact(uint code, bool expected)
    {
        Assert.Equal(expected, PresentationCommandInput.IsPresentationCommand(code));
    }
}
