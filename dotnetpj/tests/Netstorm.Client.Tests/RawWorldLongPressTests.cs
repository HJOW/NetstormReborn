// 월드 지도 길게 누르기 사실 조회의 순수 판정을 검사한다.
using Netstorm.Client.Display;
using Netstorm.Client.Input;

namespace Netstorm.Client.Tests;

// cpppj UberGump::LongPressAt의 월드 갈래(2001~2003행)를 DN 순수 조회로 옮긴다.
public sealed class RawWorldLongPressTests
{
    /// <summary>원문 영역 밖은 빈 사실을 돌린다.</summary>
    [Fact]
    public void OutsideViewReturnsEmpty()
    {
        var view = new ScreenRect(10, 20, 110, 120);
        LongPressFacts facts = RawWorldLongPress.QueryWorldLongPressFacts(
            new InputEvent(InputCode.LeftButton, 0, 0), view, 0, false, false, false, 0, 0,
            (e, force) => { Assert.Fail("영역 밖 Pick이 호출되면 안 된다"); return 0; });
        Assert.Equal(LongPressSurface.None, facts.Surface);
        Assert.False(facts.PickedObject);
    }

    /// <summary>원문 정지·모달은 Pick 없이 사실만 돌린다.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void PausedOrModalSkipsPick(bool paused, bool modal)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = RawWorldLongPress.QueryWorldLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, 0, paused, modal, false, 0, 0,
            (e, force) => { Assert.Fail("관문 뒤 Pick이 호출되면 안 된다"); return 0; });
        Assert.Equal(LongPressSurface.World, facts.Surface);
        Assert.Equal(paused, facts.Paused);
        Assert.Equal(modal, facts.Modal);
        Assert.False(facts.PickedObject);
    }

    /// <summary>원문 선택 모드·조각 보유는 Pick 없이 사실만 돌린다.</summary>
    [Theory]
    [InlineData(2u, false)]
    [InlineData(0u, true)]
    public void ModeOrPieceSkipsPick(uint mode, bool piece)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = RawWorldLongPress.QueryWorldLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, mode, false, false, piece, 0, 0,
            (e, force) => { Assert.Fail("관문 뒤 Pick이 호출되면 안 된다"); return 0; });
        Assert.Equal(LongPressSurface.World, facts.Surface);
        Assert.Equal(mode, facts.InputMode);
        Assert.Equal(piece, facts.PieceHeld);
        Assert.False(facts.PickedObject);
    }

    /// <summary>원문 Ctrl 강제는 특수·편집이 있을 때만 1이다.</summary>
    [Theory]
    [InlineData(1u, 0u, 1u)]
    [InlineData(0u, 1u, 1u)]
    [InlineData(0u, 0u, 0u)]
    public void ControlForceNeedsSpecialOrEditor(uint special, uint editor, uint expected)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        var evt = new InputEvent(InputCode.LeftButton | InputCode.Control, 100, 200);
        List<uint> forces = [];
        LongPressFacts facts = RawWorldLongPress.QueryWorldLongPressFacts(
            evt, view, 0, false, false, false, special, editor,
            (e, force) => { forces.Add(force); Assert.Equal(evt, e); return 9; });
        Assert.Single(forces);
        Assert.Equal(expected, forces[0]);
        Assert.True(facts.PickedObject);
    }

    /// <summary>원문 Pick이 0이면 대상 없음이며 보류하지 않는다.</summary>
    [Fact]
    public void EmptyPickMeansNoTarget()
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = RawWorldLongPress.QueryWorldLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, 0, false, false, false, 0, 0,
            (e, force) => 0);
        Assert.Equal(LongPressSurface.World, facts.Surface);
        Assert.False(facts.PickedObject);
        facts.Enabled = true;
        facts.Physical = true;
        Assert.False(LongPress.Decide(facts).Hold);
    }

    /// <summary>원문 객체·선택 위치는 보류하며 같은 오른쪽 클릭 경로로 바뀐다.</summary>
    [Theory]
    [InlineData(0u, true, LongPressReason.ObjectTarget)]
    [InlineData(2u, false, LongPressReason.SelectionTarget)]
    public void TargetHoldsForRightClick(uint mode, bool picked, LongPressReason expected)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = RawWorldLongPress.QueryWorldLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, mode, false, false, false, 0, 0,
            (e, force) => picked ? 5u : 0u);
        facts.Enabled = true;
        facts.Physical = true;
        LongPressDecision decision = LongPress.Decide(facts);
        Assert.True(decision.Hold);
        Assert.Equal(expected, decision.Reason);
    }
}
