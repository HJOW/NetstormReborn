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
    /// <summary>지갑이 모자라면 요청을 보내지 않고, 보낸 뒤 모자라지면 예약을 치우고 다시 시도하며, 충분하면 한 번만 차감하고 완료 때 다시 빼지 않는다.</summary>
    /// <param name="offset">비용에 더한 시작 지갑 차이다.</param>
    /// <param name="spent">요청을 보낸 뒤 수신 전에 다른 곳에 쓴 금액이다.</param>
    /// <remarks>2026-12-24 2.450에서 DN-AIPROD-1로 추가했다. 2026-12-26 2.474에서 cpppj 1577 CampaignSession_AiFunds의
    /// 송신 전 확인·수신 전 재확인·재시도를 더했다.</remarks>
    [Theory, SupportedOSPlatform("windows")]
    [InlineData(-1, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    public void AiFactoryUpgradeReceiveChargesOnceOnlyWhenAffordable(int offset, int spent)
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; int parent = UpgradeFactory(scene);
        int owner = session.Pool.Slot(parent)[34], cost = session.Reward.TypeCostUnits(session.Pool.Slot(parent)[10]); Assert.True(cost > 0);
        session.Gameplay.Authority.Boss = true; session.Sp.Set((uint)owner, BitConverter.SingleToUInt32Bits(cost + offset));
        var table = new PacketRegistrationTable(OriginalEdition.Patch1078); using var wire = ProductionTransport(session, table, []);
        int sent = 0; // 요청 수다. 자금을 쓰지 않는 경우에는 같은 요청을 두 번 실어 중복 수신을 만든다.
        session.BuildFactoryUpgradeCommandWorldDevices(new()
        {
            // 연구 명령을 보낸 횟수를 채워 같은 패킷이 두 번 전달되게 한다.
            Send = (channel, packet) => { sent++; for (int copy = spent; copy < 2; copy++) Assert.True(wire.Send(unchecked((int)channel), packet)); }, Broadcast = _ => { }, Log = (_, _) => { },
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
            session.WorldFactoryUpgradeCommand.Request(parent); session.WorldFactoryUpgradeCommand.Request(parent); Assert.Equal(offset < 0 ? 0 : 1, sent); // 요청 대기 중의 두 번째 요청은 나가지 않는다.
            BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x2d8), cost + offset - spent); wire.Flush();
            while (wire.Poll() != 0) { } // 두 요청을 모두 실제 수신한다.
            int wallet = BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x2d8));
            if (offset - spent < 0)
            {
                Assert.Equal(cost + offset - spent, wallet); Assert.Null(session.PlayerProcesses.FindEvent(parent, 3)); Assert.Null(session.PlayerProcesses.FindEvent(parent, 4));
                Assert.False(session.WorldFactoryUpgrade.IsUpgrading(parent)); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(0x320)));
                // 보낸 요청을 수신에서 거절할 때마다 시설이 생산 처리 목록으로 돌아간다.
                Assert.Equal((uint)sent, BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(0x314)));
                if (sent == 0) return;
                BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x2d8), cost); session.WorldFactoryUpgradeCommand.Request(parent); wire.Flush();
                while (wire.Poll() != 0) { } // 자금이 돌아온 뒤 다시 보낸 요청을 수신한다.
                Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(0x2d8))); Assert.NotNull(session.PlayerProcesses.FindEvent(parent, 3));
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
