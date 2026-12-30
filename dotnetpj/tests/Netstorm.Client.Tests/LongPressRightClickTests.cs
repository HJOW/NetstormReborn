using Netstorm.Client.Input;

// 길게 눌러 오른쪽 클릭 순수 판정기의 DN 이식 검사다.
// cpppj/tests/LongPressRightClickTests.cpp와 같은 사례를 DN 순수 검사로 확인한다(2026-12-07 DN-LPRC-2a).
namespace Netstorm.Client.Tests;

/// <summary>설정 정규화·Tell 해석·보류 판정·상태기계의 DN 이식이 CP와 같은 사례를 통과하는지 검증한다.</summary>
public sealed class LongPressRightClickTests
{
    // 일반 월드 좌표의 기본 사실을 만든다.
    private static LongPressFacts WorldFacts()
    {
        // 반환할 기본 사실이다.
        LongPressFacts facts = new();
        facts.Enabled = true; facts.Physical = true; facts.Surface = LongPressSurface.World;
        return facts;
    }

    // 일반 UI 좌표의 기본 사실을 만든다.
    private static LongPressFacts UiFacts()
    {
        // 반환할 기본 사실이다.
        LongPressFacts facts = new();
        facts.Enabled = true; facts.Physical = true; facts.Surface = LongPressSurface.Ui;
        return facts;
    }

    /// <summary>켜짐 값의 누락은 켜짐, 0만 꺼짐, 그 밖은 켜짐이다.</summary>
    [Fact]
    public void NormalizeEnabledKeepsDefaultOn()
    {
        Assert.True(LongPress.NormalizeEnabled(null));
        Assert.True(LongPress.NormalizeEnabled(1));
        Assert.False(LongPress.NormalizeEnabled(0));
        // 잘못된 값이 기능을 조용히 끄지 않는다.
        Assert.True(LongPress.NormalizeEnabled(2) && LongPress.NormalizeEnabled(-1));
    }

    /// <summary>기준 시간은 선택지만 인정하고 누락·범위 밖은 1500이다.</summary>
    [Fact]
    public void NormalizeMsKeepsOnlyChoices()
    {
        // 선택지는 그대로 유지된다.
        foreach (int value in LongPress.MsChoices) Assert.Equal(value, LongPress.NormalizeMs(value));
        Assert.Equal(1500, LongPress.NormalizeMs(null));
        // 범위 밖/500의 배수가 아닌 값이다.
        foreach (int bad in new[] { 0, 500, 999, 1001, 1250, 3500, 3001, -1500, 100000 }) Assert.Equal(1500, LongPress.NormalizeMs(bad));
        Assert.Equal(1000, LongPress.MsChoices[0]);
        Assert.Equal(3000, LongPress.MsChoices[^1]);
        Assert.Equal(1500, LongPress.DefaultMs);
        Assert.Equal(8, LongPress.MoveTolerance);
    }

    /// <summary>실제 Config의 값 변경 반환에 의존하지 않고 0과 잘못된 문자열을 구별한다.</summary>
    [Fact]
    public void ConfigStringParsingDistinguishesZeroFromInvalid()
    {
        Assert.Equal(0, LongPress.ParseConfigInt("0"));
        Assert.False(LongPress.NormalizeEnabled(LongPress.ParseConfigInt("0")));
        Assert.Equal(2500, LongPress.ParseConfigInt("2500"));
        Assert.Equal(2500, LongPress.NormalizeMs(LongPress.ParseConfigInt("2500")));
        // 누락·무효 문자열은 기본값으로 읽는다.
        foreach (string text in new[] { "", "no", "0bad", "1.5", "-1", "+0", " 0", "1500 ", "99999999999999999999999" })
        {
            Assert.Null(LongPress.ParseConfigInt(text));
            Assert.True(LongPress.NormalizeEnabled(LongPress.ParseConfigInt(text)));
            Assert.Equal(1500, LongPress.NormalizeMs(LongPress.ParseConfigInt(text)));
        }
    }

    /// <summary>일반 조건(설정·입력 출처·다른 버튼·조각·캡처)은 좌표의 대상보다 앞서 즉시 전달로 정한다.</summary>
    [Fact]
    public void GeneralGatesPassThroughBeforeTargets()
    {
        LongPressFacts facts = WorldFacts(); facts.PickedObject = true;
        // 기준: 대상이면 보류다.
        Assert.True(LongPress.Decide(facts).Hold && LongPress.Decide(facts).Reason == LongPressReason.ObjectTarget);
        LongPressFacts off = facts; off.Enabled = false;
        Assert.True(!LongPress.Decide(off).Hold && LongPress.Decide(off).Reason == LongPressReason.Disabled);
        LongPressFacts synthetic = facts; synthetic.Physical = false;
        Assert.True(!LongPress.Decide(synthetic).Hold && LongPress.Decide(synthetic).Reason == LongPressReason.Synthetic);
        LongPressFacts other = facts; other.OtherButtonDown = true;
        Assert.True(!LongPress.Decide(other).Hold && LongPress.Decide(other).Reason == LongPressReason.OtherButton);
        LongPressFacts piece = facts; piece.PieceHeld = true;
        Assert.True(!LongPress.Decide(piece).Hold && LongPress.Decide(piece).Reason == LongPressReason.PieceHeld);
        LongPressFacts captured = facts; captured.Captured = true;
        Assert.True(!LongPress.Decide(captured).Hold && LongPress.Decide(captured).Reason == LongPressReason.Captured);
        // 조각을 든 동안은 UI 위에서도 변환하지 않는다.
        LongPressFacts uiPiece = UiFacts(); uiPiece.UiRightEffect = true; uiPiece.PieceHeld = true;
        Assert.False(LongPress.Decide(uiPiece).Hold);
    }

    /// <summary>월드: 객체 위와 선택 모드에서만 보류하며 빈 땅은 원본처럼 즉시 전달한다.</summary>
    [Fact]
    public void WorldTargetsHoldOnlyOnObjectsAndSelection()
    {
        // 일반 모드의 빈 땅이다.
        LongPressFacts empty = WorldFacts();
        Assert.True(!LongPress.Decide(empty).Hold && LongPress.Decide(empty).Reason == LongPressReason.NotTarget);
        // Ctrl 강제를 반영한 Pick이 객체를 돌려준 경우다.
        LongPressFacts found = WorldFacts(); found.PickedObject = true;
        Assert.True(LongPress.Decide(found).Hold);
        // 선택·이동·편집 취득·항해 위치 모드의 오른쪽은 해제/취소다.
        foreach (uint mode in new uint[] { 1U, 2U, 5U, 6U })
        {
            LongPressFacts selecting = WorldFacts(); selecting.InputMode = mode;
            Assert.True(LongPress.Decide(selecting).Hold && LongPress.Decide(selecting).Reason == LongPressReason.SelectionTarget);
        }
        LongPressFacts paused = WorldFacts(); paused.PickedObject = true; paused.Paused = true;
        Assert.True(!LongPress.Decide(paused).Hold && LongPress.Decide(paused).Reason == LongPressReason.Paused);
        LongPressFacts modal = WorldFacts(); modal.PickedObject = true; modal.Modal = true;
        Assert.True(!LongPress.Decide(modal).Hold && LongPress.Decide(modal).Reason == LongPressReason.Modal);
        // 지도 밖은 Pick 결과가 있어도 대상이 아니다.
        LongPressFacts none = WorldFacts(); none.Surface = LongPressSurface.None; none.PickedObject = true;
        Assert.False(LongPress.Decide(none).Hold);
    }

    /// <summary>편집 모드는 일반 월드와 같은 사실 구조를 쓰며 Ctrl 강제 Pick 결과만 달라진다.</summary>
    [Fact]
    public void EditorUsesWorldFacts()
    {
        // 편집 모드의 빈 땅도 객체가 없으면 즉시 전달이다.
        LongPressFacts editorEmpty = WorldFacts();
        Assert.False(LongPress.Decide(editorEmpty).Hold);
        // Ctrl 강제 Pick이 객체를 돌려준 경우다.
        LongPressFacts editorForced = WorldFacts(); editorForced.PickedObject = true;
        Assert.True(LongPress.Decide(editorForced).Hold);
    }

    /// <summary>메타맵: 객체와 항해 메뉴 위치가 대상이고 항해 메뉴는 메타에서만 인정한다.</summary>
    [Fact]
    public void MetaTargetsIncludeSailMenuOnlyOnMeta()
    {
        LongPressFacts meta = WorldFacts(); meta.Surface = LongPressSurface.Meta;
        Assert.False(LongPress.Decide(meta).Hold);
        meta.PickedObject = true;
        Assert.True(LongPress.Decide(meta).Hold && LongPress.Decide(meta).Reason == LongPressReason.ObjectTarget);
        LongPressFacts sail = WorldFacts(); sail.Surface = LongPressSurface.Meta; sail.MetaSailMenu = true;
        Assert.True(LongPress.Decide(sail).Hold && LongPress.Decide(sail).Reason == LongPressReason.SailTarget);
        // 일반 월드에서는 항해 사실이 의미 없다.
        LongPressFacts world = WorldFacts(); world.MetaSailMenu = true;
        Assert.False(LongPress.Decide(world).Hold);
    }

    /// <summary>UI: 도움말/오른쪽 태그 같은 오른쪽 동작이 있는 대상만 보류하고 끌기·입력 UI는 제외한다.</summary>
    [Fact]
    public void UiTargetsHoldOnlyOnRightEffects()
    {
        // 오른쪽 동작이 없는 UI다.
        LongPressFacts plain = UiFacts();
        Assert.True(!LongPress.Decide(plain).Hold && LongPress.Decide(plain).Reason == LongPressReason.NotTarget);
        LongPressFacts help = UiFacts(); help.UiRightEffect = true;
        Assert.True(LongPress.Decide(help).Hold && LongPress.Decide(help).Reason == LongPressReason.UiTarget);
        LongPressFacts drag = UiFacts(); drag.UiRightEffect = true; drag.UiExcluded = true;
        Assert.True(!LongPress.Decide(drag).Hold && LongPress.Decide(drag).Reason == LongPressReason.ExcludedUi);
        // UI 도움말은 정지 중에도 열린다.
        LongPressFacts paused = UiFacts(); paused.UiRightEffect = true; paused.Paused = true;
        Assert.True(LongPress.Decide(paused).Hold);
        // 모달 안의 UI는 계속 판정한다.
        LongPressFacts modal = UiFacts(); modal.UiRightEffect = true; modal.Modal = true;
        Assert.True(LongPress.Decide(modal).Hold);
    }

    /// <summary>Tell 대상 해석: 정확한 형식만 인정하고 대소문자는 무시하며 선택지 밖·공백·부호·선행 0은 거부한다.</summary>
    [Fact]
    public void ParseTargetsAcceptOnlyExactForms()
    {
        Assert.Equal(0, LongPress.ParseEnabledTarget("Patch1101.SetLongPress(0)"));
        Assert.Equal(1, LongPress.ParseEnabledTarget("patch1101.SETLONGPRESS(1)"));
        // 형식이 조금이라도 다른 길게 누르기 켬/끔 대상 문자열은 거절되는지 확인한다.
        foreach (string bad in new[] { "Patch1101.SetLongPress(2)", "Patch1101.SetLongPress(01)", "Patch1101.SetLongPress( 1)", "Patch1101.SetLongPress(-1)", "Patch1101.SetLongPress()", "Patch1101.SetLongPress(1", "Patch1101.SetLongPressMs(1000)", "Patch1101.SetDifficulty(1)", "SetLongPress(1)" })
            Assert.Null(LongPress.ParseEnabledTarget(bad));
        // 선택 가능한 누름 시간 값은 모두 그대로 해석되는지 확인한다.
        foreach (int ms in LongPress.MsChoices)
            Assert.Equal(ms, LongPress.ParseMsTarget("Patch1101.SetLongPressMs(" + ms.ToString() + ")"));
        // 허용 목록에 없거나 형식이 틀린 누름 시간 대상 문자열은 거절되는지 확인한다.
        foreach (string bad in new[] { "Patch1101.SetLongPressMs(1250)", "Patch1101.SetLongPressMs(500)", "Patch1101.SetLongPressMs(3500)", "Patch1101.SetLongPressMs(01500)", "Patch1101.SetLongPressMs(+1500)", "Patch1101.SetLongPressMs(1500 )", "Patch1101.SetLongPressMs(1500.0)", "Patch1101.SetLongPressMs()", "Patch1101.SetLongPress(1500)", "Patch1101.SetLongPressMs(99999999999)" })
            Assert.Null(LongPress.ParseMsTarget(bad));
    }

    /// <summary>메뉴 문구는 영어 번역 키 형식이다.</summary>
    [Fact]
    public void TimeLabelsUseEnglishKeys()
    {
        Assert.Equal("1.0 sec", LongPress.TimeLabel(1000));
        Assert.Equal("1.5 sec", LongPress.TimeLabel(1500));
        Assert.Equal("2.0 sec", LongPress.TimeLabel(2000));
        Assert.Equal("2.5 sec", LongPress.TimeLabel(2500));
        Assert.Equal("3.0 sec", LongPress.TimeLabel(3000));
    }

    /// <summary>기능을 끄면 누름 시점·좌표·수정 키·뗌 사건열을 지연 없이 보존한다.</summary>
    [Fact]
    public void TrackerDisabledSequencePassesThrough()
    {
        var tracker = new LongPressTracker();
        LongPressEmit[] down = tracker.LeftDown(10, 20, InputCode.Control, 5, new LongPressDecision(false, LongPressReason.Disabled), 1.5);
        Assert.Single(down);
        Assert.Equal(InputCode.LeftButton | InputCode.Control, down[0].Code);
        Assert.Equal(10, down[0].X);
        Assert.Equal(20, down[0].Y);
        Assert.False(tracker.Active());
        Assert.Empty(tracker.Tick(100));
        Assert.Empty(tracker.Move(200, 300));
        LongPressEmit[] up = tracker.LeftUp(200, 300, InputCode.Shift);
        Assert.Single(up);
        Assert.Equal(InputCode.LeftButton | InputCode.Release | InputCode.Shift, up[0].Code);
        Assert.Equal(200, up[0].X);
        Assert.Equal(300, up[0].Y);
    }

    /// <summary>짧은 클릭도 원래 누름 좌표와 수정 키를 복원한다.</summary>
    [Fact]
    public void TrackerShortClickRestoresDown()
    {
        var tracker = new LongPressTracker();
        Assert.Empty(tracker.LeftDown(10, 20, InputCode.Control, 10, new LongPressDecision(true, LongPressReason.ObjectTarget), 1.5));
        Assert.True(tracker.Pending() && tracker.Tick(11.499).Length == 0);
        // 정확히 허용치만큼 이동한 경우다.
        Assert.Empty(tracker.Move(18, 12));
        LongPressEmit[] up = tracker.LeftUp(18, 12, 0);
        Assert.Equal(2, up.Length);
        Assert.Equal(InputCode.LeftButton | InputCode.Control, up[0].Code);
        Assert.Equal(10, up[0].X);
        Assert.Equal(20, up[0].Y);
        Assert.Equal(InputCode.LeftButton | InputCode.Release, up[1].Code);
        Assert.Equal(18, up[1].X);
        Assert.Equal(12, up[1].Y);
        Assert.False(tracker.Active());
    }

    /// <summary>선택한 다섯 기한마다 바로 전에는 보류하고 경계에 정확히 한 번만 오른쪽 클릭을 낸다.</summary>
    [Fact]
    public void TrackerTimeBoundariesFireOnce()
    {
        // 모든 Options 기한을 같은 상태기계로 확인한다.
        foreach (int milliseconds in LongPress.MsChoices)
        {
            var tracker = new LongPressTracker();
            double seconds = milliseconds / 1000.0;
            Assert.Empty(tracker.LeftDown(11, 22, InputCode.Alt | InputCode.Shift, 0, new LongPressDecision(true, LongPressReason.UiTarget), seconds));
            Assert.Empty(tracker.Tick(seconds - 0.000001));
            LongPressEmit[] click = tracker.Tick(seconds);
            Assert.Equal(2, click.Length);
            Assert.Equal(InputCode.RightButton | InputCode.Alt | InputCode.Shift, click[0].Code);
            Assert.Equal(click[0].Code | InputCode.Release, click[1].Code);
            Assert.Equal(11, click[0].X);
            Assert.Equal(22, click[1].Y);
            Assert.True(tracker.HidesLeft() && !tracker.Pending() && tracker.Tick(seconds + 100).Length == 0);
            Assert.Empty(tracker.Move(100, 200));
            Assert.Empty(tracker.Cancel());
            Assert.Empty(tracker.LeftUp(100, 200, 0));
            Assert.False(tracker.Active());
        }
    }

    /// <summary>허용치를 넘으면 즉시 원래 누름을 내고 이후 이동/기한에서 다시 변환하지 않는다.</summary>
    [Fact]
    public void TrackerMovementCancelsHold()
    {
        // 가로/세로와 양방향 모두 같은 경계를 따른다.
        foreach (int delta in new[] { -9, 9 })
        {
            // 가로 이동과 세로 이동 각각에서 누름이 취소되는지 확인한다.
            foreach (bool vertical in new[] { false, true })
            {
                var tracker = new LongPressTracker();
                tracker.LeftDown(0, 0, 0, 0, new LongPressDecision(true, LongPressReason.ObjectTarget), 1.5);
                LongPressEmit[] moved = tracker.Move(vertical ? 0 : delta, vertical ? delta : 0);
                Assert.Single(moved);
                Assert.Equal(InputCode.LeftButton, moved[0].Code);
                Assert.Equal(0, moved[0].X);
                Assert.Equal(0, moved[0].Y);
                Assert.False(tracker.HidesLeft());
                Assert.Empty(tracker.Tick(10));
                Assert.Single(tracker.LeftUp(0, 0, 0));
            }
        }
        // 차이 계산 넘침 회귀다.
        var extreme = new LongPressTracker();
        extreme.LeftDown(int.MinValue, 0, 0, 0, new LongPressDecision(true, LongPressReason.ObjectTarget), 1.5);
        Assert.Single(extreme.Move(int.MaxValue, 0));
    }

    /// <summary>다른 버튼/포커스/문맥 취소는 원래 누름을 한 번 내고 물리 뗌을 유지한다.</summary>
    [Fact]
    public void TrackerCancellationKeepsPhysicalUp()
    {
        var tracker = new LongPressTracker();
        tracker.LeftDown(10, 20, InputCode.Shift, 0, new LongPressDecision(true, LongPressReason.UiTarget), 1.5);
        LongPressEmit[] cancelled = tracker.Cancel();
        Assert.Single(cancelled);
        Assert.Equal(InputCode.LeftButton | InputCode.Shift, cancelled[0].Code);
        Assert.Empty(tracker.Cancel());
        Assert.Empty(tracker.Tick(10));
        Assert.Single(tracker.LeftUp(30, 40, 0));
        Assert.Empty(tracker.LeftDown(30, 40, 0, 20, new LongPressDecision(true, LongPressReason.UiTarget), 1.5));
        Assert.True(tracker.Pending());
    }

    /// <summary>보류/우클릭 변환 중에만 왼쪽 폴링의 누름/지난 누름 비트를 숨기며 다른 키는 보존한다.</summary>
    [Fact]
    public void TrackerPollingAgreementHidesOnlyLeft()
    {
        uint physical = InputCode.LeftButton | InputCode.PressedSince | InputCode.Outside;
        var tracker = new LongPressTracker();
        Assert.Equal(physical, tracker.FilterPoll(physical));
        tracker.LeftDown(0, 0, 0, 0, new LongPressDecision(true, LongPressReason.ObjectTarget), 1.5);
        Assert.Equal(InputCode.LeftButton | InputCode.Release | InputCode.Outside, tracker.FilterPoll(physical));
        Assert.Equal(InputCode.RightButton | InputCode.PressedSince, tracker.FilterPoll(InputCode.RightButton | InputCode.PressedSince));
        tracker.Tick(1.5);
        Assert.NotEqual(0u, tracker.FilterPoll(physical) & InputCode.Release);
        tracker.LeftUp(0, 0, 0);
        Assert.Equal(physical, tracker.FilterPoll(physical));
    }

    /// <summary>대상 판정이 거절한 합성 입력/조각/빈 땅은 즉시 왼쪽 클릭으로 전달한다.</summary>
    [Fact]
    public void TrackerRejectedTargetsDeliverImmediately()
    {
        // 변환 제외마다 사건 시점이 같다.
        foreach (LongPressReason reason in new[] { LongPressReason.Synthetic, LongPressReason.PieceHeld, LongPressReason.NotTarget, LongPressReason.ExcludedUi })
        {
            var tracker = new LongPressTracker();
            LongPressEmit[] down = tracker.LeftDown(1, 2, 0, 0, new LongPressDecision(false, reason), 1.5);
            Assert.Single(down);
            Assert.Equal(InputCode.LeftButton, down[0].Code);
            Assert.False(tracker.Active());
            Assert.Empty(tracker.Tick(10));
        }
    }
}
