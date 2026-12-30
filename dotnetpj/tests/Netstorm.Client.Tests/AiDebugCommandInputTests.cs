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

    /// <summary>같은 현재 본문 0xb00 토글의 앞물리 읽기를 보존한다.</summary>
    private static byte[] RowWith(uint token, uint flag)
    {
        var row = new byte[0xb04];
        row[0xb0] = (byte)token; row[0xb1] = (byte)(token >> 8); row[0xb2] = (byte)(token >> 16); row[0xb3] = (byte)(token >> 24);
        row[0xb00] = (byte)flag; row[0xb01] = (byte)(flag >> 8); row[0xb02] = (byte)(flag >> 16); row[0xb03] = (byte)(flag >> 24);
        return row;
    }

    /// <summary>다른 명령은 하위 장치를 읽지 않고 거짓이다.</summary>
    [Fact]
    public void OtherCommandIsNotConsumed()
    {
        var state = new AiDebugInputState { Metamap = () => throw new InvalidOperationException("읽기 금지") };
        Assert.False(AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x0200001bu, 0, 1), state));
    }

    /// <summary>뗌은 소비만 하고 상태를 읽지 않는다.</summary>
    [Fact]
    public void ReleaseIsConsumedWithoutReadingState()
    {
        var state = new AiDebugInputState { Metamap = () => throw new InvalidOperationException("읽기 금지") };
        Assert.True(AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x020000d0u | InputCode.Release, 0, 1), state));
    }

    /// <summary>보고 비영 토큰의 0xb00 DWORD 전체 비트를 뒤집는다.</summary>
    /// <param name="initial">시작 flag 값이다.</param>
    /// <param name="expected">뒤집힌 flag 값이다.</param>
    [Theory]
    [InlineData(0u, 1u)]
    [InlineData(7u, 0u)]
    public void ReportingTogglesWholeDword(uint initial, uint expected)
    {
        var body = RowWith(0, 0);
        var player = RowWith(5, 0);
        var state = new AiDebugInputState { Metamap = () => 0, Player = _ => player, Body = _ => body, ReadDebug = _ => throw new InvalidOperationException("읽기 금지"), WriteDebug = (_, _) => Assert.Fail("쓰기 금지") };
        body[0xb00] = (byte)initial; body[0xb01] = (byte)(initial >> 8); body[0xb02] = (byte)(initial >> 16); body[0xb03] = (byte)(initial >> 24);
        Assert.True(AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x020000d0u, 0, 3), state));
        Assert.Equal(expected, body[0xb00] | ((uint)body[0xb01] << 8) | ((uint)body[0xb02] << 16) | ((uint)body[0xb03] << 24));
    }

    /// <summary>메타맵 비영·y 0·빈 토큰이면 쓰지 않는다.</summary>
    [Fact]
    public void ReportingGuardsSkipWrite()
    {
        var body = RowWith(0, 9);
        // 호출되면 안 되는 읽기를 시험 실패로 만든다.
        byte[] FailRead(uint _)
        {
            Assert.Fail("읽기 금지");
            return null!;
        }

        // 호출되면 안 되는 쓰기를 시험 실패로 만든다.
        void FailWrite(uint _, uint __) => Assert.Fail("쓰기 금지");
        var state = new AiDebugInputState { Metamap = () => 1, Player = FailRead, Body = _ => body, ReadDebug = _ => throw new InvalidOperationException("읽기 금지"), WriteDebug = FailWrite };
        Assert.True(AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x020000d0u, 0, 3), state));
        Assert.True(AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x020000d0u, 0, 0), new AiDebugInputState { Metamap = () => 0, Player = FailRead, Body = FailRead }));
        var empty = RowWith(0, 0);
        Assert.True(AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x020000d0u, 0, 3), new AiDebugInputState { Metamap = () => 0, Player = _ => empty, Body = FailRead }));
    }

    /// <summary>owner 9 이상은 물리 밖으로 거부한다.</summary>
    [Fact]
    public void ReportingOwnerOutOfRangeThrows()
    {
        var state = new AiDebugInputState { Metamap = () => 0, Player = _ => RowWith(1, 0), Body = _ => RowWith(0, 0) };
        Assert.Throws<ArgumentOutOfRangeException>(() => AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x020000d0u, 0, 9), state));
    }

    /// <summary>진단 DWORD 29/99를 뒤집는다.</summary>
    /// <param name="current">현재 값이다.</param>
    /// <param name="expected">기록 값이다.</param>
    [Theory]
    [InlineData(29u, 99u)]
    [InlineData(99u, 29u)]
    [InlineData(7u, 29u)]
    public void DebugSwitchToggles(uint current, uint expected)
    {
        var seen = new List<(uint Address, uint Value)>();
        var state = new AiDebugInputState { ReadDebug = _ => current, WriteDebug = (address, value) => seen.Add((address, value)) };
        Assert.True(AiDebugCommandInput.DispatchAiDebugCommandInput(new InputEvent(0x020000d1u, 0, unchecked((int)0x00540000u)), state));
        Assert.Equal([(0x00540000u, expected)], seen);
    }
}
