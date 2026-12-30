using Netstorm.Client.Input;
using Netstorm.Core.Original;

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

    /// <summary>다른 명령은 가상 입력을 요구하지 않고 거짓이다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        // 호출되면 안 되는 장치가 불렸을 때 시험을 실패시킨다.
        uint Fail(Sid _, uint __)
        {
            Assert.Fail("호출 금지");
            return 0;
        }

        Assert.False(ScenarioObjectInput.DispatchScenarioObjectInput(new InputEvent(0x02000049u, 0, 9), Fail));
    }

    /// <summary>뗌은 소비만 하고 가상 입력을 읽지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutInput()
    {
        // 호출되면 안 되는 장치가 불렸을 때 시험을 실패시킨다.
        uint Fail(Sid _, uint __)
        {
            Assert.Fail("호출 금지");
            return 0;
        }

        Assert.True(ScenarioObjectInput.DispatchScenarioObjectInput(new InputEvent(0x030000afu | InputCode.Release, 0, 9), Fail));
    }

    /// <summary>낮은 WORD SID와 전체 사건 코드를 그대로 전달한다.</summary>
    [Fact]
    public void PressForwardsLowWordAndFullCode()
    {
        var seen = new List<(ushort Sid, uint Code)>();
        uint code = 0x030000afu | InputCode.Shift;
        int y = unchecked((int)0x12340005u);
        Assert.True(ScenarioObjectInput.DispatchScenarioObjectInput(new InputEvent(code, 0, y), (sid, full) => { seen.Add((sid.Value, full)); return 0; }));
        Assert.Equal([(5, code)], seen);
    }

    /// <summary>SID 0이면 가상 입력을 호출하지 않는다.</summary>
    [Fact]
    public void ZeroTargetSkipsInput()
    {
        // 호출되면 안 되는 장치가 불렸을 때 시험을 실패시킨다.
        uint Fail(Sid _, uint __)
        {
            Assert.Fail("호출 금지");
            return 0;
        }

        Assert.True(ScenarioObjectInput.DispatchScenarioObjectInput(new InputEvent(0x030000afu, 0, 0), Fail));
    }

    /// <summary>미연결 가상 입력은 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingInputThrows()
    {
        Assert.Throws<InvalidOperationException>(() => ScenarioObjectInput.DispatchScenarioObjectInput(new InputEvent(0x030000afu, 0, 9), null));
    }
}
