using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host; // 현재 세션의 판정과 미션 안내를 같은 프레임에 조립한다.

/// <summary>튜토리얼 프레임이 실제 화면에서 빌리는 시계와 안내 경계다.</summary>
public sealed class HostTutorialFrameHooks
{
    /// <summary>현재 시계·화면·정지 조회와 효과다. 승패 판정은 현재 세션이 제공한다.</summary>
    public required MissionFrameGateHooks Frame { get; init; }
    /// <summary>현재 미션의 단계 또는 시간 안내를 표시한다.</summary>
    public required Func<string, bool> GuideTell { get; init; }
    /// <summary>현재 미션의 승패 사건 안내를 표시한다.</summary>
    public required Func<string, bool> OutcomeTell { get; init; }
    /// <summary>현재 승패 안내의 차단 여부다.</summary>
    public required Func<uint> OutcomeBlocked { get; init; }
    /// <summary>안내 표시 뒤 현재 일시 팝업을 닫는다.</summary>
    public required Action CloseTransient { get; init; }
    /// <summary>튜토리얼 2가 읽는 현재 선택 SID다.</summary>
    public Func<uint>? Selected { get; init; }
    /// <summary>튜토리얼 2의 원본 선택 초기화다.</summary>
    public Action? ResetSelection { get; init; }
    /// <summary>튜토리얼 2의 원본 후속 선택 해제다.</summary>
    public Action? ClearSelection { get; init; }
}

/// <summary>현재 미션과 세션의 실제 공통 프레임 장치를 묶는다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 미션 상태·대본·세션과 외부 화면을 연결해 공통 프레임을 만든다.</summary>
    /// <param name="runtime">현재 미션의 단계와 시작 상태다.</param>
    /// <param name="script">같은 시작 본체가 읽는 현재 미션 대본이다.</param>
    /// <param name="hooks">실제 현재 화면과 시계다.</param>
    public MissionTutorialFrame MakeTutorialFrame(GuideMissionRuntime runtime, MissionScript script, HostTutorialFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(runtime); ArgumentNullException.ThrowIfNull(script); ArgumentNullException.ThrowIfNull(hooks);
        if (!runtime.Guided || !script.Loaded || runtime.StartBody is null || !ReferenceEquals(runtime.StartScript, script) || hooks.Frame is null || hooks.GuideTell is null ||
            hooks.OutcomeTell is null || hooks.OutcomeBlocked is null || hooks.CloseTransient is null)
            throw new InvalidOperationException("튜토리얼 프레임의 현재 미션·화면 미연결");
        MissionFrameGateHooks source = hooks.Frame;
        MissionTutorialFrame? frame = null; TutorialOne? tutorial = null; TutorialTwo? tutorialTwo = null; TutorialLater? tutorialLater = null;
        // 콜백은 생성 중 실행되지 않으므로 생성 뒤 같은 게이트를 빌릴 수 있다.
        MissionFrameGate CurrentGate() => (frame ?? throw new InvalidOperationException("튜토리얼 공통 게이트 미연결")).Gate;
        frame = new MissionTutorialFrame(runtime.State, runtime.Gate, new()
        {
            Frame = new()
            {
                GameSeconds = source.GameSeconds, Paused = source.Paused, CheckOutcome = CheckMissionOutcome,
                DialogsClear = source.DialogsClear, KnowledgeOpen = source.KnowledgeOpen, GuideOpen = source.GuideOpen,
                BlockingGumpOpen = source.BlockingGumpOpen, EndDemo = source.EndDemo, Pause = source.Pause, Resume = source.Resume
            },
            ShowStage = () =>
            {
                uint shown = runtime.StageShown;
                MissionGuideInput.TellStage(runtime.Gate, ref shown, name => hooks.GuideTell(name) ? 1u : 0u, hooks.CloseTransient, () => CurrentGate().PauseForDialog());
                runtime.StageShown = shown;
            },
            TellAt = () => MissionTellAt.Run(runtime.State, runtime.StartBody, CurrentGate(), new()
            {
                LocalOwner = () => MissionPlayer.BattleOwner, PriestDead = MissionPriestDead,
                List = () => script.Get("tellAtList") ?? "", Tell = hooks.GuideTell, CloseTransient = hooks.CloseTransient
            }),
            Tutorial = (number, input) => number switch
            {
                1 when tutorial is not null => tutorial.Handle(input.Code),
                2 when tutorialTwo is not null => tutorialTwo.Handle(input.Code),
                3 or 4 or 5 or 6 when tutorialLater is not null => tutorialLater.Handle(number, input.Code, unchecked((uint)input.X), unchecked((uint)input.Y)),
                _ => throw new InvalidOperationException("현재 튜토리얼 전용 판정 미연결")
            }
        });
        if (runtime.Gate.Demo == 0 && runtime.Gate.TutorialNumber == 1) tutorial = MakeTutorialOne(frame.Gate);
        else if (runtime.Gate.Demo == 0 && runtime.Gate.TutorialNumber == 2)
        {
            if (source.GameSeconds is null || hooks.Selected is null || hooks.ResetSelection is null || hooks.ClearSelection is null)
                throw new InvalidOperationException("튜토리얼 2의 실제 선택·시계 미연결");
            tutorialTwo = MakeTutorialTwo(frame.Gate, new()
            {
                GameSeconds = source.GameSeconds, Selected = hooks.Selected, ResetSelection = hooks.ResetSelection,
                ClearSelection = hooks.ClearSelection, Tell = hooks.GuideTell, CloseTransient = hooks.CloseTransient
            });
        }
        else if (runtime.Gate.Demo == 0 && runtime.Gate.TutorialNumber is >= 3 and <= 6)
        {
            if (source.GameSeconds is null || hooks.Selected is null || hooks.ResetSelection is null || hooks.ClearSelection is null)
                throw new InvalidOperationException("튜토리얼 3~6의 실제 선택·시계 미연결");
            tutorialLater = MakeTutorialLater(frame.Gate, new()
            {
                GameSeconds = source.GameSeconds, Selected = hooks.Selected, ResetSelection = hooks.ResetSelection,
                ClearSelection = hooks.ClearSelection, Tell = hooks.GuideTell, CloseTransient = hooks.CloseTransient
            });
        }
        BindMissionOutcome(new()
        {
            Demo = () => runtime.Gate.Demo, TellBlocked = hooks.OutcomeBlocked, Section = hooks.OutcomeTell,
            CloseTransient = hooks.CloseTransient, OnSection = () => CurrentGate().PauseForDialog()
        });
        return frame;
    }
}
