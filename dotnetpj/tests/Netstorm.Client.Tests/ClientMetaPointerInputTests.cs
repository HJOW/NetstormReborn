// 메타 포인터 Poll·모드6 분배가 원문 순서와 FIFO 규격을 지키는지 창 없이 검증한다.
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 ClientMetaPointerInputTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 같은 실제 역투영·FIFO·강조 갈고리를 빌리는 메타 포인터 Poll·모드6 집중 검사다.
public sealed class ClientMetaPointerInputTests
{
    /// <summary>원문 Pack의 기본 포장을 고정한다.</summary>
    [Fact]
    public void PackMetaSail_PacksHighLowWords()
    {
        Assert.Equal(0u, ClientMetaPointerInput.PackMetaSail(0, 0));
        Assert.Equal(unchecked((1u << 16) | 2u), ClientMetaPointerInput.PackMetaSail(1, 2));
    }

    /// <summary>원문 Ftol의 음수·비유한 하위 DWORD를 고정한다.</summary>
    [Fact]
    public void PackMetaSail_NegativeAndNonFinite()
    {
        Assert.Equal(0xffffffffu, ClientMetaPointerInput.PackMetaSail(-1, -1));
        Assert.Equal(0u, ClientMetaPointerInput.PackMetaSail(float.NaN, float.PositiveInfinity));
    }

    /// <summary>원문 Inside의 왼쪽 포함·오른쪽 제외 경계를 고정한다.</summary>
    [Fact]
    public void IsInsideMetaView_UsesLeftClosedRightOpen()
    {
        var view = new ScreenRect(10, 20, 110, 120);
        Assert.True(ClientMetaPointerInput.IsInsideMetaView(view, 10, 20));
        Assert.True(ClientMetaPointerInput.IsInsideMetaView(view, 109, 119));
        Assert.False(ClientMetaPointerInput.IsInsideMetaView(view, 110, 20));
        Assert.False(ClientMetaPointerInput.IsInsideMetaView(view, 10, 120));
        Assert.False(ClientMetaPointerInput.IsInsideMetaView(view, 9, 20));
    }

    /// <summary>모드6 영역 안은 사건 좌표를 포장해 x=0·y=값으로 예약하고 강조를 끈다.</summary>
    [Fact]
    public void DispatchMetaModeSix_InsideQueuesSailAndClearsHighlight()
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        var evt = new InputEvent(0x00010000u, 100, 200);
        List<(uint Code, int X, int Y)> queued = [];
        List<uint> highlights = [];
        bool handled = ClientMetaPointerInput.DispatchMetaModeSix(evt, view, 100, 200, (x, y) => ((float)x, (float)y), (code, x, y) => queued.Add((code, x, y)), highlights.Add);
        Assert.True(handled);
        uint expected = ClientMetaPointerInput.PackMetaSail(100, 200);
        Assert.Single(queued);
        Assert.Equal(ClientMetaPointerInput.MetaSailPositionCommand, queued[0].Code);
        Assert.Equal(0, queued[0].X);
        Assert.Equal(unchecked((int)expected), queued[0].Y);
        Assert.Equal([0u], highlights);
    }

    /// <summary>모드6 영역 밖은 예약·강조 없이 소비만 한다.</summary>
    [Fact]
    public void DispatchMetaModeSix_OutsideSkipsQueueButConsumes()
    {
        var view = new ScreenRect(0, 0, 100, 100);
        var evt = new InputEvent(0x00010000u, 500, 500);
        List<(uint Code, int X, int Y)> queued = [];
        List<uint> highlights = [];
        bool handled = ClientMetaPointerInput.DispatchMetaModeSix(evt, view, 500, 500, (x, y) => ((float)x, (float)y), (code, x, y) => queued.Add((code, x, y)), highlights.Add);
        Assert.True(handled);
        Assert.Empty(queued);
        Assert.Empty(highlights);
    }

    /// <summary>Poll 창 밖은 커서·강조를 건드리지 않는다.</summary>
    [Fact]
    public void PollMetaPointer_OutsideDoesNothing()
    {
        int updates = 0;
        int highlights = 0;
        ClientMetaPointerInput.PollMetaPointer(new InputEvent(InputCode.Outside, 10, 20), 1, 2, 7, 10, 20, (x, y) => updates++, (x, y) => ((float)x, (float)y), (sid, point, force) => highlights++);
        Assert.Equal(0, updates);
        Assert.Equal(0, highlights);
    }

    /// <summary>Poll 잠금 해제는 포인터 좌표로 커서만 갱신한다.</summary>
    [Fact]
    public void PollMetaPointer_UnlockedUpdatesCursorOnly()
    {
        List<(int X, int Y)> updates = [];
        int highlights = 0;
        ClientMetaPointerInput.PollMetaPointer(new InputEvent(0u, 30, 40), 0, 2, 7, 0, 0, (x, y) => updates.Add((x, y)), (x, y) => ((float)x, (float)y), (sid, point, force) => highlights++);
        Assert.Equal([(30, 40)], updates);
        Assert.Equal(0, highlights);
    }

    /// <summary>Poll 모드2·5는 폴링 좌표를 절삭해 같은 선택 강조를 호출한다.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void PollMetaPointer_LockedSelectionModeHighlightsTruncatedPoint(int mode)
    {
        List<(uint Sid, RawPathPoint Point, uint Force)> highlights = [];
        int updates = 0;
        ClientMetaPointerInput.PollMetaPointer(new InputEvent(0u, 0, 0), 1, mode, 9, 100, 111, (x, y) => updates++, (x, y) => ((float)x * 2, (float)y * 2), (sid, point, force) => highlights.Add((sid, point, force)));
        Assert.Equal(0, updates);
        Assert.Single(highlights);
        Assert.Equal(9u, highlights[0].Sid);
        Assert.Equal(0u, highlights[0].Force);
        (float expectedX, float expectedY) = RawCursorPosition.TruncatePoint(200, 222);
        Assert.Equal(expectedX, highlights[0].Point.X);
        Assert.Equal(expectedY, highlights[0].Point.Y);
    }

    /// <summary>Poll 잠금 중 모드1은 강조하지 않는다.</summary>
    [Fact]
    public void PollMetaPointer_LockedOtherModeDoesNothing()
    {
        int updates = 0;
        int highlights = 0;
        ClientMetaPointerInput.PollMetaPointer(new InputEvent(0u, 0, 0), 1, 1, 9, 100, 111, (x, y) => updates++, (x, y) => ((float)x, (float)y), (sid, point, force) => highlights++);
        Assert.Equal(0, updates);
        Assert.Equal(0, highlights);
    }

    /// <summary>모드2·5 Shift는 확장만 수행한다.</summary>
    [Fact]
    public void DispatchMetaMoveMode_ShiftExtendsOnly()
    {
        var evt = new InputEvent(InputCode.Shift, 100, 200);
        List<(uint Sid, uint Force)> picks = [];
        List<(uint Sid, uint Force)> extends = [];
        List<(uint Code, int X, int Y)> queued = [];
        int moves = 0;
        int commits = 0;
        bool handled = ClientMetaPointerInput.DispatchMetaMoveMode(evt, 0, 9, (x, y) => ((float)x, (float)y), (e, force) => { picks.Add((7, force)); return 7; }, (sid, force) => extends.Add((sid, force)), (code, x, y) => queued.Add((code, x, y)), (x, y, move) => moves++, (sid, point) => commits++);
        Assert.True(handled);
        Assert.Equal([(7u, 0u)], picks);
        Assert.Equal([(7u, 0u)], extends);
        Assert.Empty(queued);
        Assert.Equal(0, moves);
        Assert.Equal(0, commits);
    }

    /// <summary>모드2·5 일반 클릭은 목적지 통지·다중 전송·현재 선택 이동을 순서대로 수행한다.</summary>
    [Fact]
    public void DispatchMetaMoveMode_ClickPushesMovesAndCommits()
    {
        var evt = new InputEvent(InputCode.LeftButton | InputCode.Control, 50, 60);
        List<(InputEvent Event, uint Force)> picks = [];
        List<(uint Code, int X, int Y)> queued = [];
        List<(uint Number, RawPathPoint Point)> commits = [];
        uint seenX = 0;
        uint seenY = 0;
        bool handled = ClientMetaPointerInput.DispatchMetaMoveMode(evt, 3, 9, (x, y) => (200f, 222f), (e, force) => { picks.Add((e, force)); return 7; }, (sid, force) => Assert.Fail("Shift가 아닌데 확장이 호출됐다"), (code, x, y) => queued.Add((code, x, y)), (x, y, move) => { seenX = x; seenY = y; move(11, x, y); move(13, x, y); }, (sid, point) => commits.Add((sid, point)));
        Assert.True(handled);
        Assert.Equal([(evt, 1u)], picks);
        Assert.Single(queued);
        Assert.Equal(ClientMetaPointerInput.MetaWorldDestinationCommand, queued[0].Code);
        Assert.Equal(200, queued[0].X);
        Assert.Equal(222, queued[0].Y);
        Assert.Equal(BitConverter.SingleToUInt32Bits(200f), seenX);
        Assert.Equal(BitConverter.SingleToUInt32Bits(222f), seenY);
        Assert.Equal(3, commits.Count);
        Assert.Equal(11u, commits[0].Number);
        Assert.Equal(13u, commits[1].Number);
        Assert.Equal(9u, commits[2].Number);
        // 확정된 이동 지점이 모두 같은 좌표인지 확인한다.
        foreach ((uint _, RawPathPoint point) in commits)
        {
            Assert.Equal(200f, point.X);
            Assert.Equal(222f, point.Y);
        }
    }

    /// <summary>모드2·5 Ctrl 없이 특수만으로는 강제하지 않는다.</summary>
    [Fact]
    public void DispatchMetaMoveMode_NoControlPassesZeroForce()
    {
        var evt = new InputEvent(InputCode.Shift, 10, 20);
        List<uint> forces = [];
        ClientMetaPointerInput.DispatchMetaMoveMode(evt, 5, 9, (x, y) => ((float)x, (float)y), (e, force) => { forces.Add(force); return 0; }, (sid, force) => { }, (code, x, y) => { }, (x, y, move) => { }, (sid, point) => { });
        Assert.Equal([0u], forces);
    }

    /// <summary>모드1 객체 있음은 취득·선택 음향 뒤 강조를 끈다.</summary>
    [Fact]
    public void DispatchMetaModeOne_PicksTakesPlaysAndClearsHighlight()
    {
        var evt = new InputEvent(0x00010000u, 100, 200);
        List<(uint Sid, uint Flags)> takes = [];
        List<(string Name, uint Loop, int Volume, int Pan, uint Priority, int Limit)> plays = [];
        List<uint> highlights = [];
        bool handled = ClientMetaPointerInput.DispatchMetaModeOne(evt, e => { Assert.Equal(evt, e); return 12; }, (sid, flags) => takes.Add((sid, flags)), (name, loop, volume, pan, priority, limit) => plays.Add((name, loop, volume, pan, priority, limit)), highlights.Add);
        Assert.True(handled);
        Assert.Equal([(12u, 0u)], takes);
        Assert.Single(plays);
        Assert.Equal("selectTab.wav", plays[0].Name);
        Assert.Equal(0u, plays[0].Loop);
        Assert.Equal(0, plays[0].Volume);
        Assert.Equal(0, plays[0].Pan);
        Assert.Equal(0u, plays[0].Priority);
        Assert.Equal(0, plays[0].Limit);
        Assert.Equal([0u], highlights);
    }

    /// <summary>모드1 빈 곳은 강조만 끈다.</summary>
    [Fact]
    public void DispatchMetaModeOne_EmptySkipsTakeAndPlay()
    {
        var evt = new InputEvent(0x00010000u, 10, 20);
        int takes = 0;
        int plays = 0;
        List<uint> highlights = [];
        bool handled = ClientMetaPointerInput.DispatchMetaModeOne(evt, _ => 0, (sid, flags) => takes++, (name, loop, volume, pan, priority, limit) => plays++, highlights.Add);
        Assert.True(handled);
        Assert.Equal(0, takes);
        Assert.Equal(0, plays);
        Assert.Equal([0u], highlights);
    }

    /// <summary>챌린지 전투 섬은 메뉴를 열고 소비한다.</summary>
    [Fact]
    public void DispatchMetaChallengeObject_BattleOpens()
    {
        var evt = new InputEvent(InputCode.LeftButton, 100, 200);
        List<(uint Sid, InputEvent Event)> opens = [];
        List<(uint Code, int X, int Y)> queued = [];
        bool handled = ClientMetaPointerInput.DispatchMetaChallengeObject(evt, 0, 0, (e, force) => { Assert.Equal(0u, force); return 5; }, sid => sid == 5, _ => 90, 90, 91, (sid, e) => opens.Add((sid, e)), _ => { Assert.Fail("구역 읽기가 호출되면 안 된다"); return 0; }, _ => { Assert.Fail("구역 읽기가 호출되면 안 된다"); return 0; }, (code, x, y) => queued.Add((code, x, y)));
        Assert.True(handled);
        Assert.Equal([(5u, evt)], opens);
        Assert.Empty(queued);
    }

    /// <summary>챌린지 구역 표식은 기록을 읽어 0x020000e8을 예약한다.</summary>
    [Fact]
    public void DispatchMetaChallengeObject_ZoneQueuesRecord()
    {
        var evt = new InputEvent(InputCode.LeftButton | InputCode.Control, 100, 200);
        List<(uint Code, int X, int Y)> queued = [];
        int opens = 0;
        bool handled = ClientMetaPointerInput.DispatchMetaChallengeObject(evt, 1, 0, (e, force) => { Assert.Equal(1u, force); return 6; }, _ => true, _ => 91, 90, 91, (sid, e) => opens++, _ => 3, at => { Assert.Equal(432u, at); return 0x12345678; }, (code, x, y) => queued.Add((code, x, y)));
        Assert.True(handled);
        Assert.Equal(0, opens);
        Assert.Single(queued);
        Assert.Equal(ClientMetaPointerInput.MetaDescendCommand, queued[0].Code);
        Assert.Equal(0, queued[0].X);
        Assert.Equal(unchecked((int)0x12345678), queued[0].Y);
    }

    /// <summary>챌린지 일반 객체·무효 선택은 넘긴다.</summary>
    [Theory]
    [InlineData(0u, 92u)]
    [InlineData(7u, 92u)]
    public void DispatchMetaChallengeObject_OtherFallsThrough(uint sid, uint type)
    {
        var evt = new InputEvent(0x00010000u, 10, 20);
        int opens = 0;
        int queued = 0;
        bool handled = ClientMetaPointerInput.DispatchMetaChallengeObject(evt, 0, 0, (e, force) => sid, id => id != 0, _ => type, 90, 91, (id, e) => opens++, _ => 0, _ => 0, (code, x, y) => queued++);
        Assert.False(handled);
        Assert.Equal(0, opens);
        Assert.Equal(0, queued);
    }

    /// <summary>항해 영역 밖·미인식은 아무것도 예약하지 않는다.</summary>
    [Theory]
    [InlineData(false, true, 0u)]
    [InlineData(true, false, 0u)]
    [InlineData(false, false, 1u)]
    public void DispatchMetaSail_OutsideOrUnknownDoesNothing(bool inside, bool known, uint flag)
    {
        var evt = new InputEvent(0x00010000u, 100, 200);
        int queued = 0;
        int tells = 0;
        ClientMetaPointerInput.DispatchMetaSail(evt, inside, known, flag, (x, y) => ((float)x, (float)y), (code, x, y) => queued++, _ => tells++);
        Assert.Equal(0, queued);
        Assert.Equal(0, tells);
    }

    /// <summary>항해 평시는 0x0200006c를 x=0·y=값으로 예약한다.</summary>
    [Fact]
    public void DispatchMetaSail_IdleQueuesSail()
    {
        var evt = new InputEvent(0x00010000u, 100, 200);
        List<(uint Code, int X, int Y)> queued = [];
        int tells = 0;
        ClientMetaPointerInput.DispatchMetaSail(evt, true, true, 0, (x, y) => (10f, 20f), (code, x, y) => queued.Add((code, x, y)), _ => tells++);
        Assert.Equal([(ClientMetaPointerInput.MetaSailPositionCommand, 0, unchecked((int)ClientMetaPointerInput.PackMetaSail(10, 20)))], queued);
        Assert.Equal(0, tells);
    }

    /// <summary>항해 전투 중은 QueryLeaveChalBattle(값)을 알린다.</summary>
    [Fact]
    public void DispatchMetaSail_BattleTellsLeave()
    {
        var evt = new InputEvent(0x00010000u, 100, 200);
        int queued = 0;
        List<string> tells = [];
        ClientMetaPointerInput.DispatchMetaSail(evt, true, true, 7, (x, y) => (10f, 20f), (code, x, y) => queued++, tells.Add);
        Assert.Equal(0, queued);
        uint packed = ClientMetaPointerInput.PackMetaSail(10, 20);
        Assert.Equal(["QueryLeaveChalBattle(" + unchecked((int)packed).ToString(System.Globalization.CultureInfo.InvariantCulture) + ")"], tells);
    }

    /// <summary>우클릭 모드 있음은 강조·선택을 끈다.</summary>
    [Fact]
    public void DispatchMetaRightClick_ModeClearsSelection()
    {
        var evt = new InputEvent(0x00020000u, 10, 20);
        List<uint> highlights = [];
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        int picks = 0;
        bool handled = ClientMetaPointerInput.DispatchMetaRightClick(evt, 2, 0, 0, true, true, 0, (e, force) => { picks++; return 0; }, _ => false, (sid, force, activate) => { selects.Add((sid, force, activate)); return 0; }, highlights.Add, _ => Assert.Fail("따라가기가 호출되면 안 된다"), (sid, e) => Assert.Fail("열기가 호출되면 안 된다"), (x, y) => ((float)x, (float)y), (value, e) => Assert.Fail("항해가 호출되면 안 된다"));
        Assert.True(handled);
        Assert.Equal([0u], highlights);
        Assert.Equal([(0u, 0u, 0u)], selects);
        Assert.Equal(0, picks);
    }

    /// <summary>우클릭 유효 객체는 메뉴를 연다.</summary>
    [Fact]
    public void DispatchMetaRightClick_ValidOpens()
    {
        var evt = new InputEvent(0x00020000u, 30, 40);
        List<(uint Sid, InputEvent Event)> opens = [];
        bool handled = ClientMetaPointerInput.DispatchMetaRightClick(evt, 0, 0, 0, true, true, 0, (e, force) => { Assert.Equal(0u, force); return 9; }, sid => sid == 9, (sid, force, activate) => 0, _ => Assert.Fail("강조가 호출되면 안 된다"), _ => Assert.Fail("따라가기가 호출되면 안 된다"), (sid, e) => opens.Add((sid, e)), (x, y) => ((float)x, (float)y), (value, e) => Assert.Fail("항해가 호출되면 안 된다"));
        Assert.True(handled);
        Assert.Equal([(9u, evt)], opens);
    }

    /// <summary>우클릭 편집 유효 객체는 선택·따라가기 뒤 메뉴를 연다.</summary>
    [Fact]
    public void DispatchMetaRightClick_EditorFollowsBeforeOpen()
    {
        var evt = new InputEvent(0x00020000u | InputCode.Control, 30, 40);
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        List<uint> follows = [];
        List<uint> opens = [];
        bool handled = ClientMetaPointerInput.DispatchMetaRightClick(evt, 0, 0, 1, false, false, 0, (e, force) => { Assert.Equal(1u, force); return 9; }, _ => true, (sid, force, activate) => { selects.Add((sid, force, activate)); return 0; }, _ => Assert.Fail("강조가 호출되면 안 된다"), follows.Add, (sid, e) => opens.Add(sid), (x, y) => ((float)x, (float)y), (value, e) => Assert.Fail("항해가 호출되면 안 된다"));
        Assert.True(handled);
        Assert.Equal([(9u, 0u, 0u)], selects);
        Assert.Equal([9u], follows);
        Assert.Equal([9u], opens);
    }

    /// <summary>우클릭 빈 곳 비챌린지는 선택을 끈다.</summary>
    [Fact]
    public void DispatchMetaRightClick_EmptyNonChallengeClears()
    {
        var evt = new InputEvent(0x00020000u, 10, 20);
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        bool handled = ClientMetaPointerInput.DispatchMetaRightClick(evt, 0, 0, 0, false, true, 0, (e, force) => 0, _ => false, (sid, force, activate) => { selects.Add((sid, force, activate)); return 0; }, _ => Assert.Fail("강조가 호출되면 안 된다"), _ => Assert.Fail("따라가기가 호출되면 안 된다"), (sid, e) => Assert.Fail("열기가 호출되면 안 된다"), (x, y) => ((float)x, (float)y), (value, e) => Assert.Fail("항해가 호출되면 안 된다"));
        Assert.True(handled);
        Assert.Equal([(0u, 0u, 0u)], selects);
    }

    /// <summary>우클릭 빈 바다 항해 가능은 항해 메뉴를 연다.</summary>
    [Fact]
    public void DispatchMetaRightClick_EmptySailableOpensSail()
    {
        var evt = new InputEvent(0x00020000u, 100, 200);
        List<(uint Value, InputEvent Event)> sails = [];
        int selects = 0;
        bool handled = ClientMetaPointerInput.DispatchMetaRightClick(evt, 0, 0, 0, true, true, 0, (e, force) => 0, _ => false, (sid, force, activate) => { selects++; return 0; }, _ => Assert.Fail("강조가 호출되면 안 된다"), _ => Assert.Fail("따라가기가 호출되면 안 된다"), (sid, e) => Assert.Fail("열기가 호출되면 안 된다"), (x, y) => (10f, 20f), (value, e) => sails.Add((value, e)));
        Assert.True(handled);
        Assert.Equal(0, selects);
        uint expected = ClientMetaPointerInput.PackMetaSail(10, 20);
        Assert.Equal([(expected, evt)], sails);
    }

    /// <summary>우클릭 전투 중 빈 바다는 아무것도 하지 않는다.</summary>
    [Fact]
    public void DispatchMetaRightClick_EmptyBattleDoesNothing()
    {
        var evt = new InputEvent(0x00020000u, 100, 200);
        int selects = 0;
        int sails = 0;
        bool handled = ClientMetaPointerInput.DispatchMetaRightClick(evt, 0, 0, 0, true, true, 5, (e, force) => 0, _ => false, (sid, force, activate) => { selects++; return 0; }, _ => Assert.Fail("강조가 호출되면 안 된다"), _ => Assert.Fail("따라가기가 호출되면 안 된다"), (sid, e) => Assert.Fail("열기가 호출되면 안 된다"), (x, y) => ((float)x, (float)y), (value, e) => sails++);
        Assert.True(handled);
        Assert.Equal(0, selects);
        Assert.Equal(0, sails);
    }

    /// <summary>일반 선택은 선택·지점 진단·편집 후처리 순서로 실행한다.</summary>
    [Fact]
    public void DispatchMetaPrimary_RunsSelectTraceFinishInOrder()
    {
        var evt = new InputEvent(0x00010000u, 50, 60);
        List<string> calls = [];
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        ObjectOwnerCommands.EditorPrimarySelectionHooks edit = new() { Editor = () => { calls.Add("edit"); return 0; } };
        SpecialPointerTraceHooks trace = new()
        {
            Project = (x, y) => { calls.Add("project"); return new RawPathPoint(x, y); },
            Begin = point => { calls.Add("begin"); return 0; },
            Trace = _ => Assert.Fail("후보가 없는데 진단이 호출됐다"),
            Next = () => { calls.Add("next"); return 0; },
        };
        ClientMetaPointerInput.DispatchMetaPrimary(7, 1, true, 0, evt, (sid, force, activate) => { calls.Add("select"); selects.Add((sid, force, activate)); return sid; }, trace, edit);
        Assert.Equal([(7u, 1u, 1u)], selects);
        Assert.Equal(["select", "edit"], calls);
    }

    /// <summary>일반 선택 Ctrl+특수는 지점 진단을 실행한다.</summary>
    [Fact]
    public void DispatchMetaPrimary_ControlSpecialTracesBeforeFinish()
    {
        var evt = new InputEvent(0x00010000u | InputCode.Control, 50, 60);
        List<string> calls = [];
        List<uint> traces = [];
        ObjectOwnerCommands.EditorPrimarySelectionHooks edit = new() { Editor = () => { calls.Add("edit"); return 0; } };
        SpecialPointerTraceHooks trace = new()
        {
            Project = (x, y) => { calls.Add("project"); return new RawPathPoint(x, y); },
            Begin = point => { calls.Add("begin"); Assert.Equal(50f, point.X); Assert.Equal(60f, point.Y); return 11; },
            Trace = sid => { calls.Add("trace"); traces.Add(sid); },
            Next = () => { calls.Add("next"); return 0; },
        };
        ClientMetaPointerInput.DispatchMetaPrimary(7, 1, true, 4, evt, (sid, force, activate) => { calls.Add("select"); return sid; }, trace, edit);
        Assert.Equal([11u], traces);
        Assert.Equal(["select", "project", "begin", "trace", "next", "edit"], calls);
    }

    /// <summary>메뉴 열기는 열기 음향을 재생한다.</summary>
    [Fact]
    public void DispatchMetaOpen_OpenedPlaysSound()
    {
        var evt = new InputEvent(0x00010000u, 10, 20);
        List<(uint Sid, InputEvent Event)> opens = [];
        List<(string Name, uint Loop, int Volume, int Pan, uint Priority, int Limit)> plays = [];
        bool opened = ClientMetaPointerInput.DispatchMetaOpen(9, evt, (sid, e) => { opens.Add((sid, e)); return true; }, (name, loop, volume, pan, priority, limit) => plays.Add((name, loop, volume, pan, priority, limit)));
        Assert.True(opened);
        Assert.Equal([(9u, evt)], opens);
        Assert.Single(plays);
        Assert.Equal("opengump.wav", plays[0].Name);
        Assert.Equal(0u, plays[0].Loop);
        Assert.Equal(0, plays[0].Volume);
        Assert.Equal(0, plays[0].Pan);
        Assert.Equal(0u, plays[0].Priority);
        Assert.Equal(0, plays[0].Limit);
    }

    /// <summary>메뉴를 열지 않으면 음향 없이 거짓이다.</summary>
    [Fact]
    public void DispatchMetaOpen_ClosedSkipsSound()
    {
        var evt = new InputEvent(0x00010000u, 10, 20);
        int plays = 0;
        bool opened = ClientMetaPointerInput.DispatchMetaOpen(9, evt, (sid, e) => false, (name, loop, volume, pan, priority, limit) => plays++);
        Assert.False(opened);
        Assert.Equal(0, plays);
    }

    /// <summary>진입 마우스 판정은 좌·우 버튼만 고른다.</summary>
    [Theory]
    [InlineData(InputCode.LeftButton, true)]
    [InlineData(InputCode.RightButton, true)]
    [InlineData(InputCode.LeftButton | InputCode.Shift, true)]
    [InlineData(InputCode.RightButton | InputCode.Control, true)]
    [InlineData(0u, false)]
    [InlineData(InputCode.MiddleButton, false)]
    [InlineData(0x00000041u, false)]
    public void IsMetaPointerButton_DetectsMouseButtons(uint code, bool expected)
    {
        Assert.Equal(expected, ClientMetaPointerInput.IsMetaPointerButton(code));
    }

    /// <summary>뗌·정지는 우회한다.</summary>
    [Theory]
    [InlineData(InputCode.LeftButton | InputCode.Release, false, true)]
    [InlineData(0u, true, true)]
    [InlineData(InputCode.LeftButton, false, false)]
    [InlineData(0u, false, false)]
    public void ShouldBypassMetaEvent_CoversReleaseAndPause(uint code, bool paused, bool expected)
    {
        Assert.Equal(expected, ClientMetaPointerInput.ShouldBypassMetaEvent(code, paused));
    }

    /// <summary>선택 해제는 Select(0,0,0) 한 번이다.</summary>
    [Fact]
    public void DispatchMetaResetSelection_SelectsZero()
    {
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        ClientMetaPointerInput.DispatchMetaResetSelection((sid, force, activate) => { selects.Add((sid, force, activate)); return 0; });
        Assert.Equal([(0u, 0u, 0u)], selects);
    }

    /// <summary>초반 가드는 설정을 읽어 쓴다.</summary>
    [Fact]
    public void DispatchMetaEarlyGuards_AppliesConfig()
    {
        var evt = new InputEvent(0x00010000u, 0, 0);
        List<uint> snaps = [];
        List<uint> flags = [];
        ProductionShortcutHooks production = new() { Command = () => 0, Queue = (command, slot, zero) => Assert.Fail("예약되면 안 된다"), RepeatCommand = () => 0 };
        SelectionKeyInputHooks selection = new() { Paused = () => false };
        bool consumed = ClientMetaPointerInput.DispatchMetaEarlyGuards(evt, false, key => key == "cursorSnapToGrid" ? 1 : 0, snaps.Add, flags.Add, 1, 0, () => Assert.Fail("내려놓기가 호출되면 안 된다"), _ => Assert.Fail("회전이 호출되면 안 된다"), () => Assert.Fail("취소가 호출되면 안 된다"), () => Assert.Fail("팝업 닫기가 호출되면 안 된다"), production, selection);
        Assert.False(consumed);
        Assert.Equal([1u], snaps);
        Assert.Equal([0u], flags);
    }

    /// <summary>초반 가드 순서는 커서·생산·선택이다.</summary>
    [Fact]
    public void DispatchMetaEarlyGuards_CursorFirst()
    {
        var evt = new InputEvent(InputCode.LeftButton, 0, 0);
        ProductionShortcutHooks production = new() { Command = () => 0, Queue = (command, slot, zero) => Assert.Fail("예약되면 안 된다"), RepeatCommand = () => 0 };
        SelectionKeyInputHooks selection = new() { Paused = () => false };
        bool consumed = ClientMetaPointerInput.DispatchMetaEarlyGuards(evt, false, _ => 0, _ => { }, _ => { }, 0, 0, () => { }, _ => Assert.Fail("회전이 호출되면 안 된다"), () => Assert.Fail("취소가 호출되면 안 된다"), () => Assert.Fail("팝업 닫기가 호출되면 안 된다"), production, selection);
        Assert.True(consumed);
    }

    /// <summary>초반 가드 생산 단축은 예약을 소비한다.</summary>
    [Fact]
    public void DispatchMetaEarlyGuards_ProductionConsumes()
    {
        var evt = new InputEvent((uint)'q', 0, 0);
        List<(uint Command, int Slot, int Zero)> queued = [];
        ProductionShortcutHooks production = new() { Command = () => ProductionShortcuts.BridgeCommand, Queue = (command, slot, zero) => queued.Add((command, slot, zero)), RepeatCommand = () => ProductionShortcuts.RepeatCommand };
        SelectionKeyInputHooks selection = new() { Paused = () => false };
        bool consumed = ClientMetaPointerInput.DispatchMetaEarlyGuards(evt, false, _ => 0, _ => { }, _ => { }, 1, 0, () => Assert.Fail("내려놓기가 호출되면 안 된다"), _ => Assert.Fail("회전이 호출되면 안 된다"), () => Assert.Fail("취소가 호출되면 안 된다"), () => Assert.Fail("팝업 닫기가 호출되면 안 된다"), production, selection);
        Assert.True(consumed);
        Assert.Equal([(ProductionShortcuts.BridgeCommand, 0, 0)], queued);
    }

    /// <summary>초반 가드 선택 키는 예약을 소비한다.</summary>
    [Fact]
    public void DispatchMetaEarlyGuards_SelectionKeyConsumes()
    {
        var evt = new InputEvent((uint)'H', 0, 0);
        List<(uint Command, uint First, uint Second)> queued = [];
        ProductionShortcutHooks production = new() { Command = () => 0, Queue = (command, slot, zero) => Assert.Fail("예약되면 안 된다"), RepeatCommand = () => 0 };
        SelectionKeyInputHooks selection = new() { Paused = () => false, Command = _ => 0x02000044u, Queue = (command, first, second) => queued.Add((command, first, second)), LocalOwner = () => 0, Next = _ => Assert.Fail("다음 호출이 아니면 안 된다"), Priest = () => Assert.Fail("사제 호출이 아니면 안 된다") };
        bool consumed = ClientMetaPointerInput.DispatchMetaEarlyGuards(evt, false, _ => 0, _ => { }, _ => { }, 1, 0, () => Assert.Fail("내려놓기가 호출되면 안 된다"), _ => Assert.Fail("회전이 호출되면 안 된다"), () => Assert.Fail("취소가 호출되면 안 된다"), () => Assert.Fail("팝업 닫기가 호출되면 안 된다"), production, selection);
        Assert.True(consumed);
        Assert.Equal([(0x02000044u, 0u, 0u)], queued);
    }

    /// <summary>초반 가드 미소비는 거짓이다.</summary>
    [Fact]
    public void DispatchMetaEarlyGuards_PassesThrough()
    {
        var evt = new InputEvent(InputCode.LeftButton, 10, 20);
        ProductionShortcutHooks production = new() { Command = () => 0, Queue = (command, slot, zero) => Assert.Fail("예약되면 안 된다"), RepeatCommand = () => 0 };
        SelectionKeyInputHooks selection = new() { Paused = () => false };
        bool consumed = ClientMetaPointerInput.DispatchMetaEarlyGuards(evt, false, _ => 0, _ => { }, _ => { }, 1, 0, () => Assert.Fail("내려놓기가 호출되면 안 된다"), _ => Assert.Fail("회전이 호출되면 안 된다"), () => Assert.Fail("취소가 호출되면 안 된다"), () => Assert.Fail("팝업 닫기가 호출되면 안 된다"), production, selection);
        Assert.False(consumed);
    }

    /// <summary>원문 LongPressAt의 영역 밖은 빈 사실을 돌린다.</summary>
    [Fact]
    public void QueryMetaLongPressFacts_OutsideViewReturnsEmpty()
    {
        var view = new ScreenRect(10, 20, 110, 120);
        LongPressFacts facts = ClientMetaPointerInput.QueryMetaLongPressFacts(
            new InputEvent(InputCode.LeftButton, 0, 0), view, 0, false, 0, 0, false, false, 0, 1, 0,
            (e, force) => { Assert.Fail("영역 밖 Pick이 호출되면 안 된다"); return 0; },
            _ => { Assert.Fail("영역 밖 Valid가 호출되면 안 된다"); return false; });
        Assert.Equal(LongPressSurface.None, facts.Surface);
        Assert.False(facts.PickedObject);
        Assert.False(facts.MetaSailMenu);
    }

    /// <summary>원문 LongPressAt의 정지·모드는 Pick 없이 사실만 돌린다.</summary>
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 2)]
    public void QueryMetaLongPressFacts_PausedOrModeSkipsPick(bool paused, int mode)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = ClientMetaPointerInput.QueryMetaLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, mode, paused, 0, 0, true, true, 0, 1, 0,
            (e, force) => { Assert.Fail("관문 뒤 Pick이 호출되면 안 된다"); return 0; },
            _ => { Assert.Fail("관문 뒤 Valid가 호출되면 안 된다"); return false; });
        Assert.Equal(LongPressSurface.Meta, facts.Surface);
        Assert.Equal(unchecked((uint)mode), facts.InputMode);
        Assert.False(facts.PickedObject);
        Assert.False(facts.MetaSailMenu);
    }

    /// <summary>원문 LongPressAt의 조각 보유는 잠금 해제 미리보기로만 판정한다.</summary>
    [Theory]
    [InlineData(0u, 5u, true)]
    [InlineData(1u, 5u, false)]
    [InlineData(0u, 0u, false)]
    public void QueryMetaLongPressFacts_PieceHeldNeedsUnlockedPreview(uint lockDepth, uint preview, bool expected)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = ClientMetaPointerInput.QueryMetaLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, 2, false, 0, 0, false, false, 0, lockDepth, preview,
            (e, force) => { Assert.Fail("모드 뒤 Pick이 호출되면 안 된다"); return 0; },
            _ => { Assert.Fail("모드 뒤 Valid가 호출되면 안 된다"); return false; });
        Assert.Equal(expected, facts.PieceHeld);
    }

    /// <summary>원문 LongPressAt의 일반 조회는 Pick·항해 관문만 읽는다.</summary>
    [Fact]
    public void QueryMetaLongPressFacts_ReadsOnlyPickAndSailGates()
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        var evt = new InputEvent(InputCode.LeftButton | InputCode.Control, 100, 200);
        List<(InputEvent Event, uint Force)> picks = [];
        LongPressFacts facts = ClientMetaPointerInput.QueryMetaLongPressFacts(
            evt, view, 0, false, 1, 0, true, true, 0, 1, 0,
            (e, force) => { picks.Add((e, force)); return 9; },
            sid => sid == 9);
        Assert.Equal(LongPressSurface.Meta, facts.Surface);
        Assert.Equal(0u, facts.InputMode);
        Assert.False(facts.PieceHeld);
        Assert.Single(picks);
        Assert.Equal(1u, picks[0].Force);
        Assert.True(facts.PickedObject);
        Assert.True(facts.MetaSailMenu);
    }

    /// <summary>원문 LongPressAt의 항해 관문은 세 조건이 모두 참일 때만 선다.</summary>
    [Theory]
    [InlineData(true, true, 0u, true)]
    [InlineData(false, true, 0u, false)]
    [InlineData(true, false, 0u, false)]
    [InlineData(true, true, 5u, false)]
    public void QueryMetaLongPressFacts_SailGateNeedsAllConditions(bool challenge, bool known, uint flag, bool expected)
    {
        var view = new ScreenRect(0, 0, 1024, 768);
        LongPressFacts facts = ClientMetaPointerInput.QueryMetaLongPressFacts(
            new InputEvent(InputCode.LeftButton, 100, 200), view, 0, false, 0, 0, challenge, known, flag, 1, 0,
            (e, force) => { Assert.Equal(0u, force); return 0; },
            _ => false);
        Assert.Equal(expected, facts.MetaSailMenu);
        Assert.False(facts.PickedObject);
    }
}
