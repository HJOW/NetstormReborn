using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 시간 안내와 다음 예약이 같은 미션 상태를 쓰는지 확인한다.

/// <summary>사제 상태와 창 생성에 따른 원본 시간 안내 순서를 검사한다.</summary>
public sealed class MissionTellAtTests
{
    /// <summary>실제 미션 게이트·시작 본체와 관측 가능한 경계를 만든다.</summary>
    private static (MissionStartState State, MissionFrameGateState GateState, RawMissionStart Start, MissionFrameGate Gate, MissionTellAtHooks Hooks, List<string> Trace) Create(bool dead, bool shown, uint index = 0)
    {
        var trace = new List<string>(); var state = new MissionStartState { TellAtIndex = index }; var gateState = new MissionFrameGateState();
        var start = new RawMissionStart(OriginalEdition.Patch1078, gateState, state, new(), new() { Get = key => { trace.Add("get:" + key); return "@5;@30;"; } });
        var gate = new MissionFrameGate(gateState, new()
        {
            GameSeconds = () => 0, Paused = () => { trace.Add("paused"); return false; }, CheckOutcome = () => { },
            DialogsClear = () => true, KnowledgeOpen = () => false, GuideOpen = () => false, BlockingGumpOpen = () => false,
            TellStage = () => { }, TellAt = () => { }, EndDemo = () => { }, Tutorial = (_, _) => 0,
            Pause = () => trace.Add("pause"), Resume = () => { }
        });
        var hooks = new MissionTellAtHooks
        {
            LocalOwner = () => { trace.Add("owner"); return 7; }, PriestDead = owner => { trace.Add("dead:" + owner); return dead; },
            List = () => { trace.Add("list"); return "@5;@30;"; }, Tell = item => { trace.Add("tell:" + item); return shown; },
            CloseTransient = () => trace.Add("close")
        };
        return (state, gateState, start, gate, hooks, trace);
    }

    /// <summary>창 생성에 성공한 경우에만 팝업을 닫고 실제 미션 정지를 소유한 뒤 다음 기한을 예약한다.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LivingPriestShowsCurrentItemAndSchedulesNext(bool shown)
    {
        var x = Create(false, shown); MissionTellAt.Run(x.State, x.Start, x.Gate, x.Hooks);
        Assert.Equal(1u, x.State.TellAtIndex); Assert.Equal(30, x.GateState.TellAtSeconds);
        Assert.Equal(shown ? 1u : 0u, x.GateState.ScriptPaused);
        Assert.Equal(shown ? new[] { "owner", "dead:7", "list", "tell:@5", "close", "paused", "pause", "get:tellAtList" } :
            new[] { "owner", "dead:7", "list", "tell:@5", "get:tellAtList" }, x.Trace);
    }

    /// <summary>사제가 죽으면 목록 표시를 생략해도 다음 인덱스와 기한은 갱신한다.</summary>
    [Fact]
    public void DeadPriestStillSchedulesNext()
    {
        var x = Create(true, true); MissionTellAt.Run(x.State, x.Start, x.Gate, x.Hooks);
        Assert.Equal(new[] { "owner", "dead:7", "get:tellAtList" }, x.Trace);
        Assert.Equal(1u, x.State.TellAtIndex); Assert.Equal(30, x.GateState.TellAtSeconds);
    }

    /// <summary>인덱스는 원본 DWORD처럼 순환하고 다음 기한도 순환한 인덱스로 조회한다.</summary>
    [Fact]
    public void IndexWrapsBeforeRefreshing()
    {
        var x = Create(true, false, uint.MaxValue); MissionTellAt.Run(x.State, x.Start, x.Gate, x.Hooks);
        Assert.Equal(0u, x.State.TellAtIndex); Assert.Equal(5, x.GateState.TellAtSeconds);
    }

    /// <summary>창 표시가 실패하면 인덱스와 다음 기한을 먼저 바꾸지 않는다.</summary>
    [Fact]
    public void DisplayExceptionDoesNotAdvance()
    {
        var x = Create(false, false); var hooks = new MissionTellAtHooks
        {
            LocalOwner = x.Hooks.LocalOwner, PriestDead = x.Hooks.PriestDead, List = x.Hooks.List,
            Tell = _ => throw new InvalidOperationException("표시 시험"), CloseTransient = x.Hooks.CloseTransient
        };
        Assert.Throws<InvalidOperationException>(() => MissionTellAt.Run(x.State, x.Start, x.Gate, hooks));
        Assert.Equal(0u, x.State.TellAtIndex); Assert.Equal(0, x.GateState.TellAtSeconds);
    }
}
