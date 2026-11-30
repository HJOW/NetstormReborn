using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 미션 세션의 객체 표시 조회 장치를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 실제 사제·공장·프로세스 호스트를 객체 표시에서 사용한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 다리 표시 전역이 0일 때만 SID와 좌표를 읽지 않고 반환한다.</summary>
    [Fact]
    public void BridgeAdditionalReadsActualSessionLifeNumberGate()
    {
        var (session, _) = Scene();
        session.Gameplay.BridgeLifeNumbers.Value = 0;
        session.DrawBridgeAdditional(-1, int.MinValue, int.MaxValue);
        session.Gameplay.BridgeLifeNumbers.Value = 1;
        Assert.Throws<InvalidOperationException>(() => session.DrawBridgeAdditional(-1, int.MinValue, int.MaxValue));
        session.ReleasePlayerProcesses();
    }

    /// <summary>현재 HP·건설/자원 정기 프로세스와 실제 공간 해시를 조회한다.</summary>
    [Fact]
    public void SpriteRulesUseActualSessionFactoryAndProcesses()
    {
        var (session, types) = Scene();
        int priest = PlacePriest(session, types);
        SpriteDrawHooks rules = session.BuildSpriteWorldRules(session.TerrainPopHash!, types);
        Assert.True(rules.TypeHitPoints!(158) > 0);
        Assert.False(rules.ConstructionActive!(priest));
        Assert.Null(rules.Resource!(priest));
        Assert.Null(rules.Timers!(priest, 31));
        Assert.Single(rules.StatusProcesses!());
        RegularProcess construction = Assert.IsType<RegularProcess>(session.PlayerProcesses.AddRegular(priest, 0x25d, 0));
        Assert.True(rules.ConstructionActive(priest));
        RegularProcess resource = Assert.IsType<RegularProcess>(session.PlayerProcesses.AddRegular(priest, 0x493, 0));
        uint emptyKind = BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(0)[18..]);
        Assert.Equal(new SpriteResourceStatus(emptyKind, 0), rules.Resource(priest));
        ushort previous = BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(priest)[6..]);
        int content = session.Pool.Allocate(SidAllocation.Client);
        Span<byte> child = session.Pool.AllocatedBytes(content);
        child[10] = 6;
        BinaryPrimitives.WriteUInt16LittleEndian(child[4..], previous);
        BinaryPrimitives.WriteUInt16LittleEndian(child[18..], 84);
        BinaryPrimitives.WriteUInt16LittleEndian(child[20..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(priest)[6..], (ushort)content);
        Assert.Equal(new SpriteResourceStatus(84, 0), rules.Resource(priest));
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(priest)[6..], previous);
        session.PlayerProcesses.Kill(resource, 0x40);
        session.PlayerProcesses.Kill(construction, 0x40);
        Assert.False(rules.ConstructionActive(priest));
        Assert.Null(rules.Resource(priest));
        session.ReleasePlayerProcesses();
    }

    /// <summary>실제 커널의 상태57 Form이 다른 프로세스 클래스이면 빈 목록으로 숨기지 않는다.</summary>
    [Fact]
    public void SpriteRulesRejectStatusFormWithWrongActualProcessClass()
    {
        var (session, types) = Scene();
        int priest = PlacePriest(session, types);
        SpriteDrawHooks rules = session.BuildSpriteWorldRules(session.TerrainPopHash!, types);
        SquidProcess status = Assert.IsType<SquidProcess>(session.PlayerProcesses.Attach(new SquidProcess(), 57, priest, 0x50));
        Assert.Throws<InvalidOperationException>(() => rules.StatusProcesses!());
        session.PlayerProcesses.Kill(status, 0x40);
        Assert.Single(rules.StatusProcesses!());
        session.ReleasePlayerProcesses();
    }

    /// <summary>실제 세션 Kernel의 타이머 현재 flags/기한과 같은 멤버 목록을 예약0 뒤에 빌린다.</summary>
    [Fact]
    public void SpriteRulesReadActualTimerMembersFlagsAndDeadline()
    {
        var (session, types) = Scene(); int priest = PlacePriest(session, types); double now = 10;
        var timer = new BombEffectTimerProcess(session.Pool, types, () => now, 7, [(uint)priest], 1, new());
        Assert.Same(timer, session.PlayerProcesses.Attach(timer, 57, priest, 0x50)); SpriteDrawHooks rules = session.BuildSpriteWorldRules(session.TerrainPopHash!, types);
        IReadOnlyList<SpriteStatusProcess> first = rules.StatusProcesses!(); Assert.Equal(2, first.Count); Assert.Equal(0u, first[0].Type); Assert.Equal(57u, first[1].Type);
        Assert.Equal(1u, first[1].Flags); Assert.Equal(17, first[1].EndTime); Assert.Same(timer.Fields.Members, first[1].Members); Assert.Equal(new uint[] { (uint)priest }, first[1].Members);
        timer.Fields.Flags = 2; timer.Fields.EndTime = 99; timer.Fields.Members.Add((uint)priest); Assert.Equal(2, first[1].Members.Count);
        IReadOnlyList<SpriteStatusProcess> second = rules.StatusProcesses!(); Assert.Equal(2u, second[1].Flags); Assert.Equal(99, second[1].EndTime); Assert.Same(timer.Fields.Members, second[1].Members);
        session.PlayerProcesses.Kill(timer, 0x40); Assert.Single(rules.StatusProcesses!()); session.ReleasePlayerProcesses();
    }
}
