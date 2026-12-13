using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 튜토리얼 공통 입력과 현재 게이트의 실행 순서를 검사한다.

/// <summary>특수 명령과 일반 프레임의 공통 상태·재진입을 검증한다.</summary>
public sealed class MissionTutorialFrameTests
{
    /// <summary>필수 시계·UI 효과를 실제 호출 순서로 기록하는 공통 훅을 만든다.</summary>
    private static MissionFrameGateHooks FrameHooks(List<string> trace, Action? outcome = null) => new()
    {
        GameSeconds = () => 10, Paused = () => false, CheckOutcome = outcome ?? (() => trace.Add("outcome")),
        DialogsClear = () => true, KnowledgeOpen = () => false, GuideOpen = () => false, BlockingGumpOpen = () => false,
        EndDemo = () => trace.Add("demo"), Pause = () => trace.Add("pause"), Resume = () => trace.Add("resume")
    };

    /// <summary>First·다음 단계·시간 안내는 공통 프레임을 추가로 실행하지 않는다.</summary>
    [Fact]
    public void SpecialCommandsUseSameStartAndGateWithoutExtraFrame()
    {
        var trace = new List<string>(); var start = new MissionStartState(); var gate = new MissionFrameGateState { Started = 1, LockFrames = 0, TutorialNumber = 1 };
        var frame = new MissionTutorialFrame(start, gate, new()
        {
            Frame = FrameHooks(trace), ShowStage = () => trace.Add("stage"), TellAt = () => trace.Add("tellAt"),
            Tutorial = (_, _) => { trace.Add("tutorial"); return 0; }
        });
        Assert.Equal(1u, frame.Event(new InputEvent(MissionGuideInput.FirstCommand, 0, 0))); Assert.Equal(1u, start.Flags & 1u);
        start.Sequence = 4; Assert.Equal(1u, frame.Event(new InputEvent(MissionGuideInput.FirstCommand, 0, 0)));
        Assert.Equal(1u, frame.Event(new InputEvent(0x020000d3, 0, 0))); Assert.Equal((int)'B', gate.Stage); Assert.Equal(10, gate.LockFrames);
        Assert.Equal(1u, frame.Event(new InputEvent(0x820000d2, 0, 0))); Assert.Equal(new[] { "stage", "tellAt" }, trace);
        Assert.Same(gate, frame.Gate.State);
    }

    /// <summary>승패 콜백의 중첩 입력 뒤 바깥 사건의 좌표를 복원해 전용 판정에 전달한다.</summary>
    [Fact]
    public void ReentrantFrameRestoresOuterInput()
    {
        var trace = new List<string>(); var start = new MissionStartState(); var gate = new MissionFrameGateState { Started = 1, LockFrames = 0, TutorialNumber = 1 };
        MissionTutorialFrame? frame = null; bool nested = false;
        // 실제 승패 콜백에서 한 번 중첩 입력을 보낸다.
        void Outcome()
        {
            trace.Add("outcome");
            if (!nested) { nested = true; Assert.Equal(9u, frame!.Event(new InputEvent(0x02000111, 33, 44))); }
        }
        frame = new MissionTutorialFrame(start, gate, new()
        {
            Frame = FrameHooks(trace, Outcome), ShowStage = () => { }, TellAt = () => { },
            Tutorial = (number, input) => { trace.Add($"{number}:{input.Code:x8}:{input.X}:{input.Y}"); return 9; }
        });
        Assert.Equal(9u, frame.Event(new InputEvent(0x02000112, 11, 22)));
        Assert.Equal(new[] { "outcome", "outcome", "1:02000111:33:44", "1:02000112:11:22" }, trace);
    }
    /// <summary>중첩 판정 예외를 바깥 콜백이 처리해도 바깥 입력이 다시 복원된다.</summary>
    [Fact]
    public void NestedExceptionRestoresOuterInput()
    {
        var trace = new List<string>(); var start = new MissionStartState(); var gate = new MissionFrameGateState { Started = 1, LockFrames = 0, TutorialNumber = 1 };
        MissionTutorialFrame? frame = null; bool nested = false;
        // 중첩 사건의 실패를 현재 승패 콜백 안에서 처리한다.
        void Outcome()
        {
            if (nested) return; nested = true;
            Assert.Throws<InvalidOperationException>(() => frame!.Event(new InputEvent(0x02000111, 33, 44)));
        }
        frame = new MissionTutorialFrame(start, gate, new()
        {
            Frame = FrameHooks(trace, Outcome), ShowStage = () => { }, TellAt = () => { },
            Tutorial = (_, input) =>
            {
                if (input.Code == 0x02000111) throw new InvalidOperationException("중첩 판정 시험");
                trace.Add($"{input.X}:{input.Y}"); return 7;
            }
        });
        Assert.Equal(7u, frame.Event(new InputEvent(0x02000112, 11, 22)));
        Assert.Equal(new[] { "11:22" }, trace);
    }
}
