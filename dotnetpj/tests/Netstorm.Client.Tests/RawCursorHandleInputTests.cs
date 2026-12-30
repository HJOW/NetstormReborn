// 활성 커서 입력 분기가 잠금·뗌·버튼·키를 원문 순서로 소비하는지 창 없이 검증한다.
using Netstorm.Client.Input;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawCursorHandleInputTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 같은 실제 내려놓기·회전·취소 갈고리를 빌리는 커서 입력 집중 검사다.
public sealed class RawCursorHandleInputTests
{
    /// <summary>잠금·뗌은 아무것도 호출하지 않고 거짓이다.</summary>
    [Theory]
    [InlineData(1u, 0x00010000u)]
    [InlineData(0u, 0x00010000u | InputCode.Release)]
    public void DispatchCursorHandleInput_LockedOrReleasedPassesThrough(uint lockDepth, uint code)
    {
        int calls = 0;
        bool consumed = RawCursorHandleInput.DispatchCursorHandleInput(new InputEvent(code, 0, 0), lockDepth, 0, () => calls++, _ => calls++, () => calls++, () => calls++);
        Assert.False(consumed);
        Assert.Equal(0, calls);
    }

    /// <summary>좌클릭은 내려놓기만 호출한다.</summary>
    [Fact]
    public void DispatchCursorHandleInput_LeftDrops()
    {
        int drops = 0;
        int others = 0;
        bool consumed = RawCursorHandleInput.DispatchCursorHandleInput(new InputEvent(InputCode.LeftButton, 0, 0), 0, 0, () => drops++, _ => others++, () => others++, () => others++);
        Assert.True(consumed);
        Assert.Equal(1, drops);
        Assert.Equal(0, others);
    }

    /// <summary>우클릭 회전 방향은 모드를 따른다.</summary>
    [Theory]
    [InlineData(0u, 2)]
    [InlineData(7u, -2)]
    public void DispatchCursorHandleInput_RightRotatesByMode(uint mode, int expected)
    {
        List<int> steps = [];
        bool consumed = RawCursorHandleInput.DispatchCursorHandleInput(new InputEvent(InputCode.RightButton, 0, 0), 0, mode, () => Assert.Fail("내려놓기가 호출되면 안 된다"), steps.Add, () => Assert.Fail("취소가 호출되면 안 된다"), () => Assert.Fail("팝업 닫기가 호출되면 안 된다"));
        Assert.True(consumed);
        Assert.Equal([expected], steps);
    }

    /// <summary>좌우 화살표는 고정 방향으로 돈다.</summary>
    [Theory]
    [InlineData(RawCursorHandleInput.LeftArrowCommand, -2)]
    [InlineData(RawCursorHandleInput.RightArrowCommand, 2)]
    public void DispatchCursorHandleInput_ArrowsRotate(uint code, int expected)
    {
        List<int> steps = [];
        bool consumed = RawCursorHandleInput.DispatchCursorHandleInput(new InputEvent(code, 0, 0), 0, 9, () => Assert.Fail("내려놓기가 호출되면 안 된다"), steps.Add, () => Assert.Fail("취소가 호출되면 안 된다"), () => Assert.Fail("팝업 닫기가 호출되면 안 된다"));
        Assert.True(consumed);
        Assert.Equal([expected], steps);
    }

    /// <summary>ESC는 취소 뒤 팝업을 닫는다.</summary>
    [Fact]
    public void DispatchCursorHandleInput_EscapeCancelsAndClosesPopups()
    {
        List<string> calls = [];
        bool consumed = RawCursorHandleInput.DispatchCursorHandleInput(new InputEvent(RawCursorHandleInput.EscapeCharacter, 0, 0), 0, 0, () => Assert.Fail("내려놓기가 호출되면 안 된다"), _ => Assert.Fail("회전이 호출되면 안 된다"), () => calls.Add("cancel"), () => calls.Add("close"));
        Assert.True(consumed);
        Assert.Equal(["cancel", "close"], calls);
    }

    /// <summary>그 밖의 코드는 소비하지 않는다.</summary>
    [Fact]
    public void DispatchCursorHandleInput_OtherPassesThrough()
    {
        int calls = 0;
        bool consumed = RawCursorHandleInput.DispatchCursorHandleInput(new InputEvent(0x00000041u, 0, 0), 0, 0, () => calls++, _ => calls++, () => calls++, () => calls++);
        Assert.False(consumed);
        Assert.Equal(0, calls);
    }
}
