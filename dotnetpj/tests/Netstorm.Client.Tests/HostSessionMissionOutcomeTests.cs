using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 세션이 가진 Player·사제·표면을 실제 승패 본체에 연결한다.

/// <summary>미션 승패의 같은 세션 저장소와 안내 장치 결합을 검사한다.</summary>
public sealed class HostSessionMissionOutcomeTests
{
    /// <summary>현재 세션의 체력·지면·사제와 Player 변경이 같은 판정기에 반영된다.</summary>
    [Fact]
    public void OutcomeSharesCurrentSessionAndItsRealRegionOwner()
    {
        var session = new HostSession(new Kernel(), new GameRandom(1u), new CrtRandom());
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord { Flags1 = OriginalTypeRecord.HasHitPoints, MaxHitPoints = 100 }).ToArray();
        var reward = new RawSquidReward(session.Pool, types, new RawPostPopState(), new SquidRewardState(), session.Sp);
        // 준비된 세션의 같은 체력 장치를 시험용 세션에 설치한다.
        typeof(HostSession).GetField("_fortHp", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, reward);
        session.Gameplay.Player.BattleOwner = 1; session.PlayerRecords[180 + 0x50] = 0x22; session.Alliances[10] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(180 + 0x7c, 4), 20);
        Memory<byte> temple = session.Pool.PhysicalMemory.Slice(20 * session.Pool.SlotStride, session.Pool.SlotStride);
        temple.Span[10] = 100; temple.Span[11] = 0; BinaryPrimitives.WriteInt32LittleEndian(temple.Span.Slice(26, 4), 40);
        Memory<byte> priest = session.Pool.PhysicalMemory.Slice(21 * session.Pool.SlotStride, session.Pool.SlotStride);
        priest.Span[11] = 0; priest.Span[34] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(priest.Span.Slice(14, 4), BitConverter.SingleToUInt32Bits(10));
        BinaryPrimitives.WriteUInt32LittleEndian(priest.Span.Slice(18, 4), BitConverter.SingleToUInt32Bits(20));
        var list = session.PriestState.Priests.GetPriests(); list.Entries = [21]; list.Count = 1;
        Memory<byte> surface = session.Pool.PhysicalMemory.Slice(22 * session.Pool.SlotStride, session.Pool.SlotStride);
        surface.Span[10] = 97; surface.Span[34] = 1; session.IslandHash.BorrowEntries(0)[20 * 256 + 10] = 22;
        var sections = new List<string>(); uint blocked = 1, demo = 0;
        session.BindMissionOutcome(new() { Demo = () => demo, TellBlocked = () => blocked, Section = name => { sections.Add(name); return false; }, CloseTransient = () => { }, OnSection = () => { } });
        session.CheckMissionOutcome(); Assert.Empty(sections); Assert.Equal(0u, session.MissionOutcomeState.Latches[1].TempleHalfDead.Value);
        blocked = 0; session.CheckMissionOutcome();
        Assert.Contains("ai1TempleHalfDead", sections); Assert.Contains("ai1PriestSaved", sections); Assert.DoesNotContain("ai1PriestCaptured", sections);
        Assert.False(session.MissionPriestDead(1));
        sections.Clear(); demo = 1; session.PriestState.Priests.GetOwnerState()[1] = 1; session.CheckMissionOutcome();
        Assert.Contains("Demoai1PriestCaptured", sections); Assert.DoesNotContain("ai1TempleHalfDead", sections);
        Assert.Throws<InvalidOperationException>(() => session.BindMissionOutcome(new() { Demo = () => 0, TellBlocked = () => 0, Section = _ => false, CloseTransient = () => { }, OnSection = () => { } }));
        // 반납된 Player 뷰에 이전 배열 참조로 재진입하지 않는다.
        typeof(HostSession).GetField("_playerRecordsReleased", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, true);
        Assert.Throws<ObjectDisposedException>(() => session.CheckMissionOutcome());
        Assert.Throws<ObjectDisposedException>(() => session.MissionOutcomeState);
    }
}
