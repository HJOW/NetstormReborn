using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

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
        session.Sp.Set(1, BitConverter.SingleToUInt32Bits(100)); 
        // 지갑은 2.450부터 값형 사본이 아니라 실제 AI 본체(+0x2d8)다.
        uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount); byte[] body = session.AiBrainMemory.Bytes(brain); body.AsSpan().Clear();
        BinaryPrimitives.WriteInt32LittleEndian(body.AsSpan(0x2d8), 50); BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(0xb4 + 0xb0), brain);
        var hooks = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        hooks.AddLocalSp!(-10); Assert.Equal(90f, BitConverter.UInt32BitsToSingle(session.Sp.Get(1))); Assert.Equal(40, BinaryPrimitives.ReadInt32LittleEndian(body.AsSpan(0x2d8)));
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(0xb4 + 0xb0), 0); session.AiBrainMemory.Free(brain);
        session.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(() => hooks.AddLocalSp!(-10)); session.ReleasePlayerRecordViews();
    }
}
