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

    /// <summary>다른 명령은 false로 돌린다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        var hooks = new MakeAiCommandHooks { Editor = () => 1, MissionPost = () => 1, MakeAi = _ => Assert.Fail("호출 금지") };
        Assert.False(MakeAiCommandInput.DispatchMakeAiCommandInput(new InputEvent(0x020000e0u, 0, 9), hooks));
    }

    /// <summary>뗌은 소비만 하고 모드를 읽지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutReadingModes()
    {
        var hooks = new MakeAiCommandHooks { Editor = () => throw new InvalidOperationException("읽기 금지"), MissionPost = () => throw new InvalidOperationException("읽기 금지"), MakeAi = _ => Assert.Fail("호출 금지") };
        Assert.True(MakeAiCommandInput.DispatchMakeAiCommandInput(new InputEvent(0x020000b7u | InputCode.Release, 0, 9), hooks));
    }

    /// <summary>Editor 비영이면 missionPost를 읽지 않고 전체 DWORD를 전달한다.</summary>
    [Fact]
    public void EditorShortCircuitsMissionPost()
    {
        var calls = new List<string>();
        var hooks = new MakeAiCommandHooks { Editor = () => { calls.Add("editor"); return 1; }, MissionPost = () => { calls.Add("mission"); return 0; }, MakeAi = value => calls.Add($"makeai:{value}") };
        Assert.True(MakeAiCommandInput.DispatchMakeAiCommandInput(new InputEvent(0x020000b7u, 0, 9), hooks));
        Assert.Equal(["editor", "makeai:9"], calls);
    }

    /// <summary>Editor가 영이면 missionPost를 읽는다.</summary>
    [Fact]
    public void MissionPostIsReadWhenEditorIsZero()
    {
        var calls = new List<string>();
        var hooks = new MakeAiCommandHooks { Editor = () => { calls.Add("editor"); return 0; }, MissionPost = () => { calls.Add("mission"); return 1; }, MakeAi = value => calls.Add($"makeai:{value}") };
        Assert.True(MakeAiCommandInput.DispatchMakeAiCommandInput(new InputEvent(0x020000b7u, 0, 7), hooks));
        Assert.Equal(["editor", "mission", "makeai:7"], calls);
    }

    /// <summary>둘 다 영이면 효과 없이 소비한다.</summary>
    [Fact]
    public void NoModeConsumesWithoutEffect()
    {
        var calls = new List<string>();
        var hooks = new MakeAiCommandHooks { Editor = () => 0, MissionPost = () => 0, MakeAi = _ => calls.Add("makeai") };
        Assert.True(MakeAiCommandInput.DispatchMakeAiCommandInput(new InputEvent(0x020000b7u, 0, 9), hooks));
        Assert.Empty(calls);
    }

    /// <summary>미연결 부모는 요구 시점에 거부한다.</summary>
    [Fact]
    public void MissingHookThrows()
    {
        Assert.Throws<InvalidOperationException>(() => MakeAiCommandInput.DispatchMakeAiCommandInput(new InputEvent(0x020000b7u, 0, 9), new MakeAiCommandHooks()));
    }
}
