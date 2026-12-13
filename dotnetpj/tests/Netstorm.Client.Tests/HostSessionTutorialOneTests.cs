using System.Runtime.Versioning;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 실제 Native 세션과 튜토리얼 1 판정기의 공유를 검사한다.

/// <summary>현재 장부·SP·Player와 미션 게이트를 같은 세션에 연결한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 장부와 현재 소유자의 SP를 읽고 반납된 세션을 다시 사용하지 않는다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void TutorialOneUsesCurrentNativeSession()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareDudeMotion(scene); var session = scene.Session;
        var state = new MissionFrameGateState { Stage = 'A', LockFrames = 0 };
        var gate = new MissionFrameGate(state, new()
        {
            GameSeconds = () => 10, Paused = () => false, CheckOutcome = () => { }, DialogsClear = () => true,
            KnowledgeOpen = () => false, GuideOpen = () => false, BlockingGumpOpen = () => false,
            TellStage = () => { }, TellAt = () => { }, EndDemo = () => { }, Tutorial = (_, _) => 0,
            Pause = () => { }, Resume = () => { }
        });
        var judge = session.MakeTutorialOne(gate);
        scene.Surface.Storage.Types[100].Flags2 |= 4; session.TotalMade.LocalSecondaryCounts[100] = 1;
        _ = judge.Handle(0); Assert.Equal((int)'B', state.Stage); Assert.Equal(10, state.LockFrames);
        state.Stage = 'E'; state.LockFrames = 0; session.MissionPlayer.BattleOwner = 2; session.MissionPlayer.PlayerKnown = 1;
        session.Sp.Set(2, BitConverter.SingleToUInt32Bits(200)); _ = judge.Handle(0); Assert.Equal((int)'F', state.Stage);
        state.Stage = 'E'; state.LockFrames = 0; session.MissionPlayer.BattleOwner = 3;
        session.Sp.Set(3, BitConverter.SingleToUInt32Bits(199)); _ = judge.Handle(0); Assert.Equal((int)'E', state.Stage);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => judge.Handle(0));
    }
}
