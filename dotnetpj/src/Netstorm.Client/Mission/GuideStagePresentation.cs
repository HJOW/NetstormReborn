using Netstorm.Core.Simulation;

namespace Netstorm.Client.Mission; // 안내 창과 미션이 소유하는 정지 깊이를 함께 다룬다.

/// <summary>현재 Guide의 단계 표시 결과와 자기 정지 경계다.</summary>
public static class GuideStagePresentation
{
    /// <summary>현재 상태의 원본 단계 Tell을 실행하고 표시 결과를 같은 Runtime에 기록한다.</summary>
    /// <param name="runtime">현재 안내와 공유하는 미션 Runtime이다.</param>
    /// <param name="tell">현재 대본 섹션으로 실제 창을 연다.</param>
    /// <param name="close">창을 연 뒤 현재 일시 팝업을 정리한다.</param>
    /// <param name="paused">현재 시계의 중첩 정지 상태다.</param>
    /// <param name="pause">같은 시계에 미션의 정지 깊이를 추가한다.</param>
    public static void Show(GuideMissionRuntime runtime, Func<string, uint> tell, Action close, Func<bool> paused, Action pause)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        uint shown = runtime.StageShown;
        MissionGuideInput.TellStage(runtime.Gate, ref shown, tell, close, () => PauseForDialog(runtime.Gate, paused, pause));
        runtime.StageShown = shown;
    }

    /// <summary>다른 소유자의 정지와 구별해 미션 자신의 정지 깊이를 한 번 잡는다.</summary>
    /// <param name="gate">같은 미션의 안내 게이트 상태다.</param>
    /// <param name="paused">현재 시계 정지 여부다.</param>
    /// <param name="pause">실제 미션 정지 깊이를 추가한다.</param>
    public static void PauseForDialog(MissionFrameGateState gate, Func<bool> paused, Action pause)
    {
        ArgumentNullException.ThrowIfNull(gate); ArgumentNullException.ThrowIfNull(paused); ArgumentNullException.ThrowIfNull(pause);
        if (!paused() || gate.ScriptPaused == 0) { pause(); gate.ScriptPaused = 1; }
    }
}
