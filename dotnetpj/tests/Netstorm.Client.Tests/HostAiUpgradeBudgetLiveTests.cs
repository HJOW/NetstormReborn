using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;
using Netstorm.Net;

// 창 없이 AI 시설 업그레이드의 실제 수신 예산을 검사하는 네임스페이스다.
namespace Netstorm.Client.Tests;

/// <summary>제품과 같은 시설·SP·공유 정기에 AI 본체를 연결한 예산 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>지갑 부족은 예약을 치우고 다시 기다리며, 충분하면 한 번만 차감하고 완료 때 다시 빼지 않는다.</summary>
    /// <param name="offset">비용에 더한 시작 지갑 차이다.</param>
    /// <remarks>2026-12-24 2.450에서 DN-AIPROD-1로 추가했다. 웹 E2850과 같은 계약이다.</remarks>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void AiFactoryUpgradeReceiveChargesOnceOnlyWhenAffordable(int offset)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; int parent = UpgradeFactory(scene);
        int owner = session.Pool.Slot(parent)[34], cost = session.Reward.TypeCostUnits(session.Pool.Slot(parent)[10]); Assert.True(cost > 0);
        session.Gameplay.Authority.Boss = true; session.Sp.Set((uint)owner, BitConverter.SingleToUInt32Bits(cost + offset));
        var table = new PacketRegistrationTable(OriginalEdition.Patch1078); using var wire = ProductionTransport(session, table, []);
        session.BuildFactoryUpgradeCommandWorldDevices(new()
        {
            Send = (channel, packet) => Assert.True(wire.Send(unchecked((int)channel), packet)), Broadcast = _ => { }, Log = (_, _) => { },
        });
        session.BuildProductionWorldDevices(ProductionDevices()); using PacketRegistrationLease lease = table.BindSession(session);
        session.RegisterFactoryResearchCommands(wire.Dispatch);
        uint brain = session.AiBrainMemory.Allocate(RawAiBrainConstructor.BytesCount), ready = session.AiBrainMemory.Allocate(16), waiting = session.AiBrainMemory.Allocate(16);
        Span<byte> record = session.PlayerRecords.AsSpan(owner * 0xb4 + 0xb0, 4);
        try
        {
            byte[] raw = session.AiBrainMemory.Bytes(brain); raw.AsSpan().Clear();
            // 업그레이드가 읽는 소유자·지갑·두 대기열만 채운다.
            foreach ((int at, uint value) in new (int, uint)[] { (0x260, (uint)owner), (0x2d8, (uint)(cost + offset)), (0x30c, ready), (0x310, 4), (0x318, waiting), (0x31c, 4) })
                BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(at), value);
            BinaryPrimitives.WriteUInt32LittleEndian(record, brain);
            session.WorldFactoryUpgradeCommand.Request(parent); session.WorldFactoryUpgradeCommand.Request(parent); wire.Flush();
            while (wire.Poll() != 0) { } // 두 요청을 모두 실제 수신한다.
            int wallet = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x2d8));
            if (offset < 0)
            {
                Assert.Equal(cost + offset, wallet); Assert.Null(session.PlayerProcesses.FindEvent(parent, 3)); Assert.Null(session.PlayerProcesses.FindEvent(parent, 4));
                Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(0x320))); Assert.False(session.WorldFactoryUpgrade.IsUpgrading(parent));
                return;
            }
            Assert.Equal(offset, wallet); Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 3));
            Assert.Equal((float)offset, BitConverter.UInt32BitsToSingle(session.Sp.Get((uint)owner)));
            double start = session.ProcessTime.Value; session.Kernel.RunFrame(); scene.Visuals.PrepareFrame(start + 15.1, 2); session.AdvanceMissionFrame(15.1);
            Assert.Equal(1, session.Pool.Slot(parent)[11] >> 5); Assert.Equal(offset, BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x2d8)));
            Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(0x314)));
        }
        finally { BinaryPrimitives.WriteUInt32LittleEndian(session.PlayerRecords.AsSpan(owner * 0xb4 + 0xb0, 4), 0); session.AiBrainMemory.Free(waiting); session.AiBrainMemory.Free(ready); session.AiBrainMemory.Free(brain); lease.Detach(); session.ReleasePlayerProcesses(); }
    }
}
