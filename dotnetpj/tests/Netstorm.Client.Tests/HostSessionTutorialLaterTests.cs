using System.Runtime.Versioning;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 튜토리얼 3~6의 실제 세션 장치를 창 없이 확인한다.

/// <summary>같은 월드의 옵션·제작·선택 경계 연결을 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 세션의 옵션·장부를 바꾸고 Player 반납 뒤 판정을 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void TutorialLaterUsesActualSessionOptionsAndTotals()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareDudeMotion(scene); var session = scene.Session;
        var state = new MissionFrameGateState { Stage = 'A', LockFrames = 0 };
        var gate = new MissionFrameGate(state, new()
        {
            GameSeconds = () => 10, Paused = () => false, CheckOutcome = () => { }, DialogsClear = () => true,
            KnowledgeOpen = () => false, GuideOpen = () => false, BlockingGumpOpen = () => false,
            TellStage = () => { }, TellAt = () => { }, EndDemo = () => { }, Tutorial = (_, _) => 0, Pause = () => { }, Resume = () => { }
        });
        int reset = 0, clear = 0;
        var body = session.MakeTutorialLater(gate, new()
        {
            GameSeconds = () => 10, Selected = () => 0, ResetSelection = () => reset++, ClearSelection = () => clear++,
            Tell = _ => false, CloseTransient = () => { }
        });
        // Capture the Priest A: 사거리 사건에 전진하고 옵션 BYTE2를 쓴다.
        Assert.Equal(0u, body.Handle(3, 0x020000b4, 0, 0));
        Assert.Equal((int)'B', state.Stage); Assert.Equal(2, session.BattleOptions[2]);
        // Capture the Priest B: 살아 있는 사제가 없으면 Graph 비교 없이 전진한다.
        state.LockFrames = 0;
        Assert.Equal(0u, body.Handle(3, 0, 0, 0));
        Assert.Equal((int)'C', state.Stage);
        // Tactical Combat B: 같은 세션 장부의 전역/로컬 비교로 전진한다.
        session.TotalMade.GlobalCounts[128] = 0; session.TotalMade.LocalCounts[128] = 0;
        state.Stage = 'B'; state.LockFrames = 0;
        Assert.Equal(0u, body.Handle(4, 0, 0, 0)); Assert.Equal((int)'C', state.Stage);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => body.Handle(3, 0x020000b4, 0, 0));
    }
}
