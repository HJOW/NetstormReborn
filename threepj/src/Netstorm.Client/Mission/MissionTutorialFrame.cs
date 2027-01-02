using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Mission; // 튜토리얼의 현재 입력과 공통 프레임을 같은 게이트로 분배한다.

/// <summary>튜토리얼 공통 부모가 실제 미션·화면에서 빌리는 장치다.</summary>
public sealed class MissionTutorialFrameHooks
{
    /// <summary>현재 시계·UI·승패·정지의 실제 공통 프레임 장치다.</summary>
    public required MissionFrameGateHooks Frame { get; init; }
    /// <summary>현재 미션 단계의 실제 안내 창을 다시 연다.</summary>
    public required Action ShowStage { get; init; }
    /// <summary>현재 시간 안내 항목과 다음 기한을 처리한다.</summary>
    public required Action TellAt { get; init; }
    /// <summary>현재 튜토리얼 번호와 입력 세 DWORD를 전용 판정기에 전달한다.</summary>
    public required Func<uint, InputEvent, uint> Tutorial { get; init; }
}

/// <summary>원본 Tutorial 형식 미션의 공통 프레임·특수 명령 부모다.</summary>
public sealed class MissionTutorialFrame
{
    /// <summary>원본의 다음 단계 명령이다.</summary>
    private const uint NextStage = 0x020000d3;
    /// <summary>원본의 다음 시간 안내 명령이다.</summary>
    private const uint NextTellAt = 0x020000d2;
    /// <summary>현재 단계와 First가 공유하는 실제 미션 시작 상태다.</summary>
    private readonly MissionStartState _start;
    /// <summary>현재 외부 안내·전용 판정 장치다.</summary>
    private readonly MissionTutorialFrameHooks _hooks;
    /// <summary>미션과 같은 상태를 가진 원본 공통 프레임 게이트다.</summary>
    private readonly MissionFrameGate _gate;
    /// <summary>중첩 실행 동안만 보관하는 현재 입력 세 DWORD다.</summary>
    private InputEvent _current;

    /// <summary>공통 게이트와 외부 장치를 연결하며 생성 중에는 프레임을 실행하지 않는다.</summary>
    public MissionTutorialFrame(MissionStartState start, MissionFrameGateState state, MissionTutorialFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(start); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Frame is null || hooks.ShowStage is null || hooks.TellAt is null || hooks.Tutorial is null) throw new ArgumentException("튜토리얼 실제 프레임 장치 누락", nameof(hooks));
        _start = start; _hooks = hooks; MissionFrameGateHooks frame = hooks.Frame;
        _gate = new MissionFrameGate(state, new()
        {
            GameSeconds = frame.GameSeconds, Paused = frame.Paused, CheckOutcome = frame.CheckOutcome,
            DialogsClear = frame.DialogsClear, KnowledgeOpen = frame.KnowledgeOpen, GuideOpen = frame.GuideOpen,
            BlockingGumpOpen = frame.BlockingGumpOpen, TellStage = hooks.ShowStage, TellAt = hooks.TellAt,
            EndDemo = frame.EndDemo, Pause = frame.Pause, Resume = frame.Resume,
            Tutorial = (number, code) => hooks.Tutorial(number, new InputEvent(code, _current.X, _current.Y))
        });
    }

    /// <summary>같은 현재 미션 게이트를 실제 안내·전용 판정에 빌려준다.</summary>
    public MissionFrameGate Gate => _gate;

    /// <summary>현재 입력의 세 DWORD를 빌려 한 프레임을 실행하고 중첩 호출 전 입력을 복원한다.</summary>
    private uint Run(InputEvent input)
    {
        InputEvent previous = _current; _current = input;
        try { return _gate.RunFrame(input.Code); }
        finally { _current = previous; }
    }

    /// <summary>입력 없는 화면 프레임의 공통 판정을 한 번 실행한다.</summary>
    public void Frame() => _ = Run(default);

    /// <summary>First·단계 전진·시간 안내를 우선 소비하고 나머지 입력은 공통 프레임으로 전달한다.</summary>
    /// <param name="input">현재 원본 큐의 입력 사건이다.</param>
    /// <returns>원본 처리 결과 DWORD다.</returns>
    public uint Event(InputEvent input)
    {
        if (MissionGuideInput.DispatchFirst(input, () => MissionGuideInput.MissionFirst(_start, _hooks.ShowStage))) return 1;
        uint code = input.Code & 0x03ffffffu;
        if (code == NextStage) { _ = _gate.Advance(); return 1; }
        if (code == NextTellAt) { _hooks.TellAt(); return 1; }
        return Run(input);
    }
}
