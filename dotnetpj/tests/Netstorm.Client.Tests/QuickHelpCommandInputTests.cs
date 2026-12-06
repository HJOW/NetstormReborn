using Netstorm.Client.Input;

// 원문 Help 목록 단일 이름을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/QuickHelpList.cpp의 이름표를 검사한다.</summary>
public sealed class QuickHelpCommandInputTests
{
    /// <summary>원문 543068의 단일 이름 비교다.</summary>
    /// <param name="name">조회할 이름이다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData("createhelplist", 0x0200009cu)]
    [InlineData("CreateHelpList", 0x0200009cu)]
    [InlineData("CREATEHELPLIST", 0x0200009cu)]
    [InlineData("createhelplist\0extra", 0x0200009cu)]
    [InlineData("createhelp", 0xffffffffu)]
    [InlineData("unknown", 0xffffffffu)]
    public void ScriptCodeResolves(string name, uint expected)
    {
        Assert.Equal(expected, QuickHelpCommandInput.CreateHelpListScriptCode(name));
    }

    /// <summary>다른 명령은 생성 부모를 요구하지 않고 거짓이다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        Assert.False(QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200001bu, 0, 0), () => Assert.Fail("호출 금지")));
    }

    /// <summary>뗌은 소비만 하고 생성하지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutCreating()
    {
        Assert.True(QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200009cu | InputCode.Release, 0, 0), () => Assert.Fail("호출 금지")));
    }

    /// <summary>누름이면 생성 부모를 한 번 호출한다.</summary>
    [Fact]
    public void PressCreatesOnce()
    {
        int calls = 0;
        Assert.True(QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200009cu, 0, 0), () => calls++));
        Assert.Equal(1, calls);
    }

    /// <summary>미연결 생성 부모는 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingCreateThrows()
    {
        Assert.Throws<InvalidOperationException>(() => QuickHelpCommandInput.DispatchCreateHelpList(new InputEvent(0x0200009cu, 0, 0), null));
    }
}
