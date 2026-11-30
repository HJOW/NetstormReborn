using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 실제 NoDamage/MissionPost는 피해 중 외부 효과 뒤 각 원문 소비 위치에서 다시 읽는다.
namespace Netstorm.Core.Tests;

/// <summary>독립 값과 Native 현재 getter의 우선순위/순서가 같은 피격 계약이다.</summary>
public sealed class DamageCurrentStateTests
{
    /// <summary>값 복사한 DWORD 뷰는 원래 뷰 교체와 구별하며 비영 전체 DWORD를 읽는다.</summary>
    [Fact]
    public void NoDamageViewCopiesBindingAndKeepsIndependentFallback()
    {
        uint current = 0; var view = new RawCheckingFlag(() => current); var state = new PriestDamageState { Invulnerable = true, SharedInvulnerable = view }; Assert.False(state.GetInvulnerable()); current = 0x80000000; Assert.True(state.GetInvulnerable()); view.Bind(() => 0u); Assert.True(state.GetInvulnerable()); state.SharedInvulnerable = null; Assert.True(state.GetInvulnerable()); state.Invulnerable = false; Assert.False(state.GetInvulnerable());
    }
    /// <summary>현재 MissionPost getter는 owner0의 자연 반환보다 먼저 읽히며 각 Adjust에서 갱신된다.</summary>
    [Fact]
    public void MissionPostIsReadBeforeOwnerGatesAndEveryAdjustment()
    {
        bool blocked = true; int reads = 0; var state = new PriestDamageState { LevelCorrectionDisabledRead = () => { reads++; return blocked; } }; state.Levels[2] = 5;
        Assert.Equal(10, RawPriestDamage.Adjust(10, 2, 1, state)); blocked = false; Assert.Equal(12, RawPriestDamage.Adjust(10, 2, 1, state)); Assert.Equal(10, RawPriestDamage.Adjust(10, 0, 1, state)); Assert.Equal(3, reads); state.LevelCorrectionDisabledRead = () => throw new IOException("현재 미션 getter"); Assert.Throws<IOException>(() => RawPriestDamage.Adjust(10, 0, 0, state));
    }
    /// <summary>기본 피격은 NoDamage를 방어 전 한 번, MissionPost를 방어 후 실제 보정 위치에서 읽는다.</summary>
    [Fact]
    public void BaseHitSeesPostDefenseMissionFlagWithoutRereadingNoDamage()
    {
        var pool = new RawSidPool(24000); Span<byte> raw = pool.RawSlot(50); raw.Clear(); raw[10] = 131; raw[34] = 1; BinaryPrimitives.WriteInt32LittleEndian(raw[26..], 100); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); uint noDamage = 0; bool mission = false; var levels = new PriestDamageState { SharedInvulnerable = new(() => noDamage), LevelCorrectionDisabledRead = () => mission }; levels.Levels[2] = 5;
        var body = new RawDamageableHit(pool, types, new() { Levels = levels, Server = false }, new() { RejectDamage = (_, _) => { noDamage = uint.MaxValue; mission = true; return false; }, OwnerDamageNotice = (_, _, _) => { } });
        Assert.True(body.BaseHit(50, 10, 2, 60)); Assert.Equal(90, BinaryPrimitives.ReadInt32LittleEndian(pool.Slot(50)[26..])); Assert.True(body.BaseHit(50, 10, 2, 60)); Assert.Equal(90, BinaryPrimitives.ReadInt32LittleEndian(pool.Slot(50)[26..]));
    }
    /// <summary>사제는 회복 조회 앞 NoDamage를 소비하고 조회 중 바뀐 현재 MissionPost로 보정한다.</summary>
    [Fact]
    public void PriestSharesCurrentFlagsAtSeparateOriginalPositions()
    {
        var pool = new RawSidPool(24000); Assert.Equal(5, pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client)); Span<byte> raw = pool.AllocatedBytes(5); raw.Clear(); raw[10] = 158; raw[34] = 1; BinaryPrimitives.WriteInt32LittleEndian(raw[26..], 100); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var frames = Enumerable.Range(0, 188).Select(_ => (IReadOnlyList<FrameCode>)new FrameCode[] { new('A', '\0', 0, 0) }).ToArray(); uint noDamage = 0; bool mission = false; var state = new PriestDamageState { Boss = false, SharedInvulnerable = new(() => noDamage), LevelCorrectionDisabledRead = () => mission }; state.Levels[2] = 5;
        var body = new RawPriestDamage(pool, types, frames, state, new() { HasRegenEvent = _ => { noDamage = uint.MaxValue; mission = true; return false; }, SetHitPoints = (sid, hp) => BinaryPrimitives.WriteInt32LittleEndian(pool.AllocatedBytes(sid)[26..], hp), OwnerDamageNotice = (_, _, _) => { }, DamageableRefresh = _ => { } });
        Assert.True(body.Hit(5, 10, 2, 0)); Assert.Equal(90, BinaryPrimitives.ReadInt32LittleEndian(pool.Slot(5)[26..])); Assert.True(body.Hit(5, 10, 2, 0)); Assert.Equal(90, BinaryPrimitives.ReadInt32LittleEndian(pool.Slot(5)[26..]));
    }
}
