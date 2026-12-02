using System.Reflection;
using Netstorm.Client.Input;

// 실제 커서 비용이 같은 Session의 SP와 AI 지갑을 갱신하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>부호 있는 커서 비용의 실제 보상 장치 결선이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>음수 delta는 SP와 연결된 AI 지갑에서 함께 차감한다.</summary>
    [Fact]
    public void CursorCostUsesSignedRewardDeltaAndWallet()
    {
        var (session, _) = CursorDeviceScene(); session.MissionPlayer.BattleOwner = 1;
        session.Sp.Set(1, BitConverter.SingleToUInt32Bits(100)); session.TerrainBookkeeping.AiAttached[1] = true; session.RewardState.AiWallet[1] = 50;
        var hooks = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        hooks.AddLocalSp!(-10); Assert.Equal(90f, BitConverter.UInt32BitsToSingle(session.Sp.Get(1))); Assert.Equal(40, session.RewardState.AiWallet[1]);
        session.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(() => hooks.AddLocalSp!(-10)); session.ReleasePlayerRecordViews();
    }
}
