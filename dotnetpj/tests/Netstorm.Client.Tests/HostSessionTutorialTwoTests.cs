using System.Runtime.Versioning;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 튜토리얼 2의 실제 세션 장치를 창 없이 확인한다.

/// <summary>같은 월드의 옵션·제작·금지·화면 효과 연결을 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 세션의 범위·장부·회수 제한을 바꾸고 Player 반납 뒤 판정을 거부한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void TutorialTwoUsesActualSessionOptionsAndTotals()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); var session = scene.Session;
        var state = new MissionFrameGateState { Stage = 'A', LockFrames = 0 };
        var gate = new MissionFrameGate(state, new()
        {
            GameSeconds = () => 10, Paused = () => false, CheckOutcome = () => { }, DialogsClear = () => true,
            KnowledgeOpen = () => false, GuideOpen = () => false, BlockingGumpOpen = () => false,
            TellStage = () => { }, TellAt = () => { }, EndDemo = () => { }, Tutorial = (_, _) => 0, Pause = () => { }, Resume = () => { }
        });
        int reset = 0, clear = 0;
        var body = session.MakeTutorialTwo(gate, new()
        {
            GameSeconds = () => 10, Selected = () => 0, ResetSelection = () => reset++, ClearSelection = () => clear++,
            Tell = _ => false, CloseTransient = () => { }
        });
        scene.Surface.Storage.Types[100].Flags2 |= 0x200; session.TotalMade.LocalSecondaryCounts[100] = 1;
        _ = body.Handle(0); Assert.Equal((int)'B', state.Stage); Assert.Equal(2, session.BattleOptions[2]); Assert.Equal(0, session.BattleOptions[4]);
        Assert.Equal(14f, session.Gameplay.ManaRadius); Assert.Equal(196f, session.EnergyState.RadiusSquared);
        state.LockFrames = 0; scene.Surface.Storage.Types[85].Flags2 |= 0x4000; session.TotalMade.LocalSecondaryCounts[85] = 1;
        session.Gameplay.ProductionRestrictions[85] = 1; _ = body.Handle(0);
        Assert.Equal((int)'C', state.Stage); Assert.Equal(0u, session.Gameplay.ProductionRestrictions[85]); Assert.Equal(1, reset); Assert.Equal(1, clear);
        state.Stage = 'H'; session.Gameplay.DenySalvageBox.Value = 7; _ = body.Handle(0); Assert.Equal(0, session.Gameplay.DenySalvageBox.Value);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => body.Handle(0));
    }
}
