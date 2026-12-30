// 메타 사건 전체 분배가 우회·가드·모드·챌린지·일반 선택 순서로 잇는지 창 없이 검증한다.
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 MetaEventDispatchTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 같은 실제 장치 묶음을 빌리는 메타 사건 조립 집중 검사다.
public sealed class MetaEventDispatchTests
{
    /// <summary>분기마다 덮어쓰는 실제 장치 묶음의 기본값이다.</summary>
    private static MetaEventHooks BaseHooks() => new()
    {
        ReadConfig = _ => 0, WriteSnap = _ => { }, WriteFlags = _ => { },
        Drop = () => { }, RotateCursor = _ => { }, Cancel = () => { }, ClosePopups = () => { },
        Production = new() { Command = () => 0, Queue = (command, slot, zero) => { }, RepeatCommand = () => 0 },
        SelectionKeys = new() { Paused = () => false },
        Pick = (e, force) => 0, Valid = _ => false, Select = (sid, force, activate) => 0, Highlight = _ => { },
        Follow = _ => { }, Open = (sid, e) => { }, Project = (x, y) => (0f, 0f), OpenSail = (value, e) => { },
        ReadType = _ => 0u, ReadWord = _ => 0u, ReadZoneRecord = _ => 0u,
        PushCommand = (code, x, y) => { }, Extend = (sid, force) => { }, MoveMultiple = (x, y, move) => { }, Commit = (sid, point) => { },
        Take = (sid, flags) => { }, Play = (name, loop, volume, pan, priority, limit) => { },
        Trace = new(), Edit = new() { Editor = () => 0 },
        Tell = _ => { }, View = new ScreenRect(0, 0, 0, 0),
    };

    /// <summary>뗌·정지는 마우스 여부만 돌려준다.</summary>
    [Theory]
    [InlineData(InputCode.LeftButton | InputCode.Release, false, true)]
    [InlineData(0x00000042u | InputCode.Release, false, false)]
    [InlineData(InputCode.LeftButton, true, true)]
    public void DispatchMetaEvent_BypassReturnsMouse(uint code, bool paused, bool expected)
    {
        Assert.Equal(expected, MetaEventDispatch.DispatchMetaEvent(new InputEvent(code, 0, 0), BaseHooks() with { Paused = paused }));
    }

    /// <summary>초반 커서 입력은 소비한다.</summary>
    [Fact]
    public void DispatchMetaEvent_EarlyCursorConsumes()
    {
        int drops = 0;
        MetaEventHooks hooks = BaseHooks() with { LockDepth = 0, Drop = () => drops++ };
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(InputCode.LeftButton, 0, 0), hooks));
        Assert.Equal(1, drops);
    }

    /// <summary>키·문자는 소비하지 않는다.</summary>
    [Fact]
    public void DispatchMetaEvent_NonMousePassesThrough()
    {
        MetaEventHooks hooks = BaseHooks() with { LockDepth = 1 };
        Assert.False(MetaEventDispatch.DispatchMetaEvent(new InputEvent(0x00000042u, 0, 0), hooks));
    }

    /// <summary>우클릭 빈 곳은 선택을 끈다.</summary>
    [Fact]
    public void DispatchMetaEvent_RightClearsSelection()
    {
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        MetaEventHooks hooks = BaseHooks() with { LockDepth = 1, Select = (sid, force, activate) => { selects.Add((sid, force, activate)); return 0; } };
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(InputCode.RightButton, 0, 0), hooks));
        Assert.Equal([(0u, 0u, 0u)], selects);
    }

    /// <summary>모드2 클릭은 목적지를 예약한다.</summary>
    [Fact]
    public void DispatchMetaEvent_ModeTwoQueuesDestination()
    {
        List<(uint Code, int X, int Y)> queued = [];
        List<(uint Sid, RawPathPoint Point)> commits = [];
        MetaEventHooks hooks = BaseHooks() with
        {
            LockDepth = 1, Mode = 2, Selected = 9,
            Project = (x, y) => (200f, 222f),
            Pick = (e, force) => 7,
            PushCommand = (code, x, y) => queued.Add((code, x, y)),
            MoveMultiple = (x, y, move) => { },
            Commit = (sid, point) => commits.Add((sid, point)),
        };
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(InputCode.LeftButton, 50, 60), hooks));
        Assert.Equal([(0x02000044u, 200, 222)], queued);
        Assert.Equal([(9u, new RawPathPoint(200f, 222f))], commits);
    }

    /// <summary>모드1 빈 곳은 강조만 끈다.</summary>
    [Fact]
    public void DispatchMetaEvent_ModeOneClearsHighlight()
    {
        List<uint> highlights = [];
        MetaEventHooks hooks = BaseHooks() with { LockDepth = 1, Mode = 1, Highlight = highlights.Add };
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(InputCode.LeftButton, 0, 0), hooks));
        Assert.Equal([0u], highlights);
    }

    /// <summary>모드6 영역 안은 항해를 예약한다.</summary>
    [Fact]
    public void DispatchMetaEvent_ModeSixQueuesSail()
    {
        List<(uint Code, int X, int Y)> queued = [];
        MetaEventHooks hooks = BaseHooks() with
        {
            LockDepth = 1, Mode = 6, View = new ScreenRect(0, 0, 1024, 768), MouseX = 100, MouseY = 200,
            Project = (x, y) => (10f, 20f),
            PushCommand = (code, x, y) => queued.Add((code, x, y)),
        };
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(InputCode.LeftButton, 100, 200), hooks));
        Assert.Equal([(0x0200006cu, 0, unchecked((int)ClientMetaPointerInput.PackMetaSail(10, 20)))], queued);
    }

    /// <summary>챌린지 전투 섬은 메뉴를 연다.</summary>
    [Fact]
    public void DispatchMetaEvent_ChallengeBattleOpens()
    {
        List<(uint Sid, InputEvent Event)> opens = [];
        int sails = 0;
        MetaEventHooks hooks = BaseHooks() with
        {
            LockDepth = 1, Challenge = true, BattleType = 90, ZoneType = 91,
            Pick = (e, force) => 5, Valid = _ => true, ReadType = _ => 90,
            Open = (sid, e) => opens.Add((sid, e)),
            OpenSail = (value, e) => sails++,
        };
        var evt = new InputEvent(InputCode.LeftButton, 0, 0);
        Assert.True(MetaEventDispatch.DispatchMetaEvent(evt, hooks));
        Assert.Equal([(5u, evt)], opens);
        Assert.Equal(0, sails);
    }

    /// <summary>챌린지 빈 바다는 항해 뒤 일반 선택으로 잇는다.</summary>
    [Fact]
    public void DispatchMetaEvent_ChallengeSailFallsThroughToPrimary()
    {
        List<(uint Code, int X, int Y)> queued = [];
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        MetaEventHooks hooks = BaseHooks() with
        {
            LockDepth = 1, Challenge = true, PlayerKnown = true, OwnBattleFlag = 0,
            View = new ScreenRect(0, 0, 1024, 768), MouseX = 1, MouseY = 2,
            Pick = (e, force) => 0, Valid = _ => false,
            Project = (x, y) => (10f, 20f),
            PushCommand = (code, x, y) => queued.Add((code, x, y)),
            Select = (sid, force, activate) => { selects.Add((sid, force, activate)); return 0; },
        };
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(InputCode.LeftButton, 100, 200), hooks));
        Assert.Equal([(0x0200006cu, 0, unchecked((int)ClientMetaPointerInput.PackMetaSail(10, 20)))], queued);
        Assert.Equal([(0u, 0u, 1u)], selects);
    }

    /// <summary>일반 좌클릭은 선택한다.</summary>
    [Fact]
    public void DispatchMetaEvent_PrimarySelects()
    {
        List<(uint Sid, uint Force, uint Activate)> selects = [];
        MetaEventHooks hooks = BaseHooks() with
        {
            LockDepth = 1,
            Pick = (e, force) => { Assert.Equal(0u, force); return 7; },
            Select = (sid, force, activate) => { selects.Add((sid, force, activate)); return 0; },
        };
        Assert.True(MetaEventDispatch.DispatchMetaEvent(new InputEvent(InputCode.LeftButton, 0, 0), hooks));
        Assert.Equal([(7u, 0u, 1u)], selects);
    }
}
