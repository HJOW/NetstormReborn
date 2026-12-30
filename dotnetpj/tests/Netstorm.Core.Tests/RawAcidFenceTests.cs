using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using System.Buffers.Binary;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawAcidFenceTests 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>애시드 장벽 정기(cpp RawAcidFence)의 이웃 연결·적 포획·애니메이션을 고정한다. 2026-12-20 2.338에서 추가했다.</summary>
public sealed class RawAcidFenceTests
{
    /// <summary>장벽 두 개가 가로로 3칸 떨어진 장면과 방송한 패킷 목록을 만든다.</summary>
    private static (RawAcidFence Body, Sid Parent, Sid Victim, List<byte[]> Packets, List<(uint Sid, uint Event)> Regulars) Build(byte victimOwner)
    {
        var pool = new RawSidPool(24000, false, null, OriginalEdition.Patch1078);
        var types = new OriginalTypeRecord[188];
        var frames = new List<RiftTypeFrames>(188);
        // 모든 타입에 빈 기록과 프레임 3개를 둔다.
        for (int i = 0; i < types.Length; ++i)
        {
            types[i] = new OriginalTypeRecord();
            frames.Add(new RiftTypeFrames([new((byte)'A', (byte)'0', 0, 0), new((byte)'A', (byte)'0', 1, 0), new((byte)'A', (byte)'0', 2, 0)]));
        }

        // 시험에 쓰는 펜스 타입과 적 타입 번호다.
        const byte FenceType = 145, EnemyType = 90;
        types[EnemyType].Flags2 = 0x100;
        var spots = new byte[65536];

        // 지정 타입과 소유자의 객체를 좌표에 만든다.
        Sid Make(byte type, byte owner, float x, float y)
        {
            int sid = pool.Allocate(SidAllocation.Client);
            Span<byte> raw = pool.AllocatedBytes(sid);
            raw.Fill(0);
            raw[RawSidPool.TypeOffset] = type;
            raw[34] = owner;
            BinaryPrimitives.WriteSingleLittleEndian(raw[14..], x);
            BinaryPrimitives.WriteSingleLittleEndian(raw[18..], y);
            return new Sid(unchecked((ushort)sid));
        }

        Sid parent = Make(FenceType, 1, 10, 10), other = Make(FenceType, 1, 13, 10), victim = Make(EnemyType, victimOwner, 11, 10);
        spots[10 * 256 + 13] = 1;
        var alliances = new uint[81];
        alliances[1 * 9 + 1] = 1;
        var packets = new List<byte[]>();
        var regulars = new List<(uint, uint)>();
        var zap = new RawAcidZap(pool, types, new AcidZapState(), new FormPacketHeader(0x61, 1, 11), new AcidZapHooks
        {
            Sound = (_, _, _, _) => { },
            Dissolve = (_, _, _, _) => { },
            Destroy = (_, _) => { },
        });
        var body = new RawAcidFence(pool, types, frames, spots, alliances, () => true, new UIntBox { Value = 0 }, () => 0, () => 1,
            new AcidFenceTypes { RainFlyer = () => 144, SunFlyer = () => 73, WindFlyer = () => 138 }, zap, new AcidFenceHooks
            {
                Range = _ => 5,
                Find = (x, y, type) => type == FenceType && x == 13 && y == 10 ? other : default,
                Iterate = (_, consume) => consume(victim),
                ReserveRegular = () => true,
                Regular = (sid, ev, _) => regulars.Add((sid.Value, ev)),
                Damage = (_, _, _, _) => throw new InvalidOperationException("사제가 아닌 대상"),
                Broadcast = packet => packets.Add(packet),
                SetFrame = (_, _) => { },
            });
        return (body, parent, victim, packets, regulars);
    }

    /// <summary>같은 소유의 장벽 사이에 있는 적은 13영역 검색에 걸려 포획 패킷이 나가고 두 장벽에 애니메이션이 예약된다.</summary>
    [Fact]
    public void EnemyBetweenAlliedFencesIsCaptured()
    {
        var (body, parent, victim, packets, regulars) = Build(2);
        Assert.Equal(0.3f, body.Handle(parent, 0, 0, 0.3f));
        Assert.NotEmpty(packets);
        Assert.Equal(victim.Value, BinaryPrimitives.ReadUInt16LittleEndian(packets[0].AsSpan(4)));
        Assert.Equal(parent.Value, BinaryPrimitives.ReadUInt16LittleEndian(packets[0].AsSpan(6)));
        Assert.Equal(1, unchecked((sbyte)packets[0][10]));
        Assert.Contains(((uint)parent.Value, 1u), regulars);
    }

    /// <summary>같은 소유의 객체는 친군 사격이 꺼져 있으면 포획하지 않는다. 애니메이션 사건은 마지막 프레임 뒤 0을 돌려준다.</summary>
    [Fact]
    public void AlliedObjectIsIgnoredAndAnimationEnds()
    {
        var (body, parent, _, packets, _) = Build(1);
        body.Handle(parent, 0, 0, 0.3f);
        Assert.Empty(packets);
        Assert.Equal(0.2f, body.Handle(parent, 1, 0, 0.2f));
        Assert.Equal(0f, body.Handle(parent, 1, 2, 0.2f));
    }
}
