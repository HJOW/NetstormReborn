// 월드 지도 길게 누르기 사실 조회의 순수 판정을 검사한다.
using Netstorm.Client.Display;
using Netstorm.Client.Input;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawWorldLongPressTests 형식이 있다.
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

    /// <summary>오른쪽 클릭과 길게 누르기는 같은 강제 Pick 규칙을 쓴다.</summary>
    /// <remarks>양쪽 cpp 원문(`UserInput.cpp:64~70`·`UberGump.cpp:2001~2003`)의 강제식이 같음을 고정한다. 2026-12-14 R6-G5c3c에서 추가했다.</remarks>
    [Theory]
    [InlineData(InputCode.Control, 1u, 0u, 1u)]
    [InlineData(InputCode.Control, 0u, 1u, 1u)]
    [InlineData(InputCode.Control, 0u, 0u, 0u)]
    [InlineData(0u, 1u, 1u, 0u)]
    public void ForceRuleMatchesRightClick(uint modifiers, uint special, uint editor, uint expected)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        List<uint> longForces = [];
        _ = RawWorldLongPress.QueryWorldLongPressFacts(
            new InputEvent(InputCode.LeftButton | modifiers, 100, 200), view, 0, false, false, false, special, editor,
            (e, force) => { longForces.Add(force); return 5; });
        Assert.Single(longForces);
        Assert.Equal(expected, longForces[0]);
        var calls = new List<string>();
        var hooks = new RawWorldRightClickHooks
        {
            InputMode = () => 0,
            Special = () => special,
            Editor = () => editor,
            Challenge = () => 0,
            PlayerKnown = () => 1,
            Pick = (x, y, force) => { calls.Add($"pick:{x},{y},{force}"); return 5; },
            Highlight = _ => { },
            Select = (_, _, _) => 0,
            Follow = _ => { },
        };
        Assert.Equal(5u, RawWorldRightClick.Dispatch(new(InputCode.RightButton | modifiers, 100, 200), hooks));
        Assert.Contains($"pick:100,200,{expected}", calls);
    }

    /// <summary>대표 대상에서 오른쪽 클릭 SID와 길게 누름 보류가 일치한다.</summary>
    /// <remarks>Pick 자체는 종류를 가리지 않고 SID만 돌려주며, 종류별 메뉴 분배는 c2b1(83행·8갈래)·c2b2·c2b3에서 이미 고정했다. 사제(5)·사원(17)·일반(34)·빈곳(0)으로 공유 경로를 확인한다. 2026-12-14 R6-G5c3c에서 추가했다.</remarks>
    [Theory]
    [InlineData(5u, true)]
    [InlineData(17u, true)]
    [InlineData(34u, true)]
    [InlineData(0u, false)]
    public void PickedSidAgreesWithRightClick(uint sid, bool expectedHold)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = RawWorldLongPress.QueryWorldLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, 0, false, false, false, 0, 0,
            (e, force) => sid);
        facts.Enabled = true;
        facts.Physical = true;
        Assert.Equal(expectedHold, LongPress.Decide(facts).Hold);
        var hooks = new RawWorldRightClickHooks
        {
            InputMode = () => 0,
            Special = () => 0,
            Editor = () => 0,
            Challenge = () => 0,
            PlayerKnown = () => 1,
            Pick = (_, _, _) => sid,
            Highlight = _ => { },
            Select = (_, _, _) => 0,
            Follow = _ => { },
        };
        Assert.Equal(sid, RawWorldRightClick.Dispatch(new(InputCode.RightButton, 100, 200), hooks));
    }
}
