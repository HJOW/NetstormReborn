using Netstorm.Client.Input;

// 실제 10.78 메뉴 명령 주소표와 ESC·F9 잎 장치를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/GameMenuCommands.cpp의 주소표·ESC·F9를 검사한다.</summary>
public sealed class GameMenuCommandsTests
{
    /// <summary>등록된 주소는 같은 명령 ID로 해석한다.</summary>
    /// <param name="address">조회할 원문 전역 주소다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData(0x005429a8u, 0x020000adu)]
    [InlineData(0x005429f8u, 0x020000c1u)]
    [InlineData(0x005428d8u, 0x02000078u)]
    [InlineData(0x005429d0u, 0x020000b7u)]
    [InlineData(0x005427a4u, 0x0200002bu)]
    [InlineData(0x00542760u, 0x0200001au)]
    [InlineData(0x00542b84u, 0x02000132u)]
    [InlineData(0x00542988u, 0x020000a5u)]
    [InlineData(0x00542a54u, 0x020000d8u)]
    [InlineData(0x00542954u, 0x02000098u)]
    [InlineData(0x00542a44u, 0x020000d4u)]
    [InlineData(0x00542974u, 0x020000a0u)]
    [InlineData(0x00542a20u, 0x020000cbu)]
    [InlineData(0x00542b54u, 0x02000123u)]
    public void KnownAddressResolves(uint address, uint expected)
    {
        Assert.Equal(expected, GameMenuCommands.GameMenuCommandValue(address));
    }

    /// <summary>특별 주소 네 개는 표 밖에 있어도 같은 명령으로 해석한다.</summary>
    /// <param name="address">조회할 특별 주소다.</param>
    /// <param name="expected">같은 명령 ID다.</param>
    [Theory]
    [InlineData(0x00542a40u, 0x020000d3u)]
    [InlineData(0x0054279cu, 0x02000029u)]
    [InlineData(0x0054291cu, 0x0200008au)]
    [InlineData(0x00542a10u, 0x020000c7u)]
    public void SpecialAddressResolves(uint address, uint expected)
    {
        Assert.Equal(expected, GameMenuCommands.GameMenuCommandValue(address));
    }

    /// <summary>미등록 주소는 비어 있다.</summary>
    [Fact]
    public void UnknownAddressIsEmpty()
    {
        Assert.Null(GameMenuCommands.GameMenuCommandValue(0x00540000u));
    }

    /// <summary>ESC 누름은 전체 코드와 뗌으로 판정한다.</summary>
    /// <param name="code">입력 코드다.</param>
    /// <param name="expected">ESC 판정 결과다.</param>
    [Theory]
    [InlineData(0x1bu, true)]
    [InlineData(0x1bu | InputCode.Shift, true)]
    [InlineData(0x1bu | InputCode.Release, false)]
    [InlineData(0x0200001bu, false)]
    [InlineData(0x00010000u, false)]
    [InlineData(0x1cu, false)]
    public void EscapePressMasksFullCode(uint code, bool expected)
    {
        Assert.Equal(expected, GameMenuCommands.IsEscapeKeyPress(new InputEvent(code, 0, 0)));
    }

    /// <summary>F9는 Player List 명령을 예약한다.</summary>
    [Fact]
    public void F9QueuesPlayerList()
    {
        var queue = new InputQueue();
        Assert.True(GameMenuCommands.QueuePlayerListKey(new InputEvent(0x78u << InputCode.VirtualKeyShift, 0, 0), queue));
        InputEvent queued = queue.Pop(false);
        Assert.Equal((0x020000f0u & 0x0100ffffu) | InputCode.Command, queued.Code);
    }

    /// <summary>Shift+F9는 정지 명령을 예약한다.</summary>
    [Fact]
    public void ShiftF9QueuesStop()
    {
        var queue = new InputQueue();
        Assert.True(GameMenuCommands.QueuePlayerListKey(new InputEvent((0x78u << InputCode.VirtualKeyShift) | InputCode.Shift, 0, 0), queue));
        InputEvent queued = queue.Pop(false);
        Assert.Equal((0x020000cfu & 0x0100ffffu) | InputCode.Command, queued.Code);
    }

    /// <summary>뗌·Ctrl·다른 키는 예약하지 않는다.</summary>
    /// <param name="code">입력 코드다.</param>
    [Theory]
    [InlineData((0x78u << 16) | InputCode.Release)]
    [InlineData((0x78u << 16) | InputCode.Control)]
    [InlineData(0x79u << 16)]
    [InlineData(0x1bu)]
    public void OtherKeysAreNotQueued(uint code)
    {
        var queue = new InputQueue();
        Assert.False(GameMenuCommands.QueuePlayerListKey(new InputEvent(code, 0, 0), queue));
        Assert.True(queue.Empty);
    }

    /// <summary>실제 메뉴 명령은 허용하고 문자·마우스는 거부한다.</summary>
    /// <param name="code">검사할 명령값이다.</param>
    /// <param name="expected">허용 결과다.</param>
    [Theory]
    [InlineData(0x02000029u, true)]
    [InlineData(0x0200008au, true)]
    [InlineData(0x020000c7u, true)]
    [InlineData(0x0200001cu, true)]
    [InlineData(0x0200005au, true)]
    [InlineData(0x020000adu, true)]
    [InlineData(0x02000001u, true)]
    [InlineData(0x02000049u, true)]
    [InlineData(0x02000002u, true)]
    [InlineData(0x020000e4u, true)]
    [InlineData(0x1bu, false)]
    [InlineData(0x00010000u, false)]
    [InlineData(0x020000ffu, false)]
    public void MenuCommandAllowlist(uint code, bool expected)
    {
        Assert.Equal(expected, GameMenuCommands.IsGameMenuCommand(code));
    }
}
