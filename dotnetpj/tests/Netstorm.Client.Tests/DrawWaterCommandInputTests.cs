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

    /// <summary>다른 명령은 false로 돌린다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        uint enabled = 3, redraw = 5;
        Assert.False(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x020000b7u, 0, 0), ref enabled, ref redraw));
        Assert.Equal(3u, enabled);
        Assert.Equal(5u, redraw);
    }

    /// <summary>뗌은 소비만 하고 뒤집지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutToggling()
    {
        uint enabled = 0, redraw = 0;
        Assert.True(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x0200001au | InputCode.Release, 0, 0), ref enabled, ref redraw));
        Assert.Equal(0u, enabled);
        Assert.Equal(0u, redraw);
    }

    /// <summary>현재 비영 전체 DWORD를 0으로 만들고 redraw를 먼저 쓴다.</summary>
    /// <param name="initial">시작 flag 값이다.</param>
    /// <param name="expected">뒤집힌 flag 값이다.</param>
    [Theory]
    [InlineData(0u, 1u)]
    [InlineData(1u, 0u)]
    [InlineData(7u, 0u)]
    public void PressTogglesAndMarksRedraw(uint initial, uint expected)
    {
        uint enabled = initial, redraw = 0;
        Assert.True(DrawWaterCommandInput.DispatchDrawWater(new InputEvent(0x0200001au, 0, 0), ref enabled, ref redraw));
        Assert.Equal(expected, enabled);
        Assert.Equal(1u, redraw);
    }
}
