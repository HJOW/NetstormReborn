using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 내용물 삭제의 지급 억제가 원래 삭제 패킷을 거쳐 원격 풀의 SP에도 같게 적용되는지 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>서버·원격 두 풀을 실제 공장·내용물 부착·삭제 writer·삭제 수신기·내용물 수명으로 잇는다. cpppj 1522의 통합 검사에 대응한다.</summary>
/// <remarks>2026-12-22 2.376에서 DN-CP1522-1로 추가했다.</remarks>
public sealed class ContentDeletionReplicationTests
{
    /// <summary>한쪽 끝의 풀·부모·내용물·SP 저장소다.</summary>
    private sealed class Peer
    {
        /// <summary>객체 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768);
        /// <summary>플레이어별 SP 저장소다.</summary>
        public readonly RawSpStore Store = new(new GameRandom(7), () => 42u);
        /// <summary>실제 내용물 삭제 본체다.</summary>
        public readonly RawContentLifetime Lifetime;
        /// <summary>부모에 담긴 내용물 번호다.</summary>
        public readonly int Content;

        /// <summary>타입 90 부모(소유자 1)에 결정 내용물을 담고 SP 1000에서 시작한다.</summary>
        public Peer()
        {
            var types = new OriginalTypeRecord[OriginalConstructors.TypeCount];
            // 타입 표는 값 객체 레코드로 채운다.
            for (int index = 0; index < types.Length; index++) types[index] = new OriginalTypeRecord();
            types[6].ConstructorAddress = OriginalConstructors.Address(6);
            types[154].Cost = 50.75f; types[90].FootX = 3; types[90].FootY = 5;
            var factory = new RawSquidFactory(Pool, types);
            var destroy = new RawSquidDestroy(Pool, new RawUnpop(Pool, new RawSquidHash(), new byte[65536]), types);
            Store.Initialize(); Store.Set(1, BitConverter.SingleToUInt32Bits(1000f));
            var bookkeeping = new RawPostPopState { LocalOwner = 1 };
            var reward = new RawSquidReward(Pool, types, bookkeeping, new SquidRewardState(), Store, new SquidRewardHooks { RefreshSp = () => { } });
            int parent = factory.Create(90, SidAllocation.Client);
            Pool.AllocatedBytes(parent)[34] = 1;
            var forms = new RawContentFormHost(Pool, types, (_, _, _) => { });
            Content = factory.CreateContained(2);
            BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(Content).Slice(18, 2), 154);
            BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(Content).Slice(20, 2), 0x20);
            forms.Attach(Content, parent, 0x10);
            Lifetime = new RawContentLifetime(Pool, types, forms, destroy, new ContentLifetimeState(),
                new ContentLifetimeHooks { LocalNotice = _ => { }, Sound = (_, _) => { } }, null, reward);
        }

        /// <summary>현재 소유자 1의 SP다.</summary>
        public float Sp => BitConverter.UInt32BitsToSingle(Store.Get(1));
    }

    /// <summary>서버가 억제한 삭제는 원격에서도 지급하지 않고, 정상 반납은 양쪽 모두 지급한다.</summary>
    /// <param name="paid">서버 내용물의 선지급 억제 표시다.</param>
    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)1)]
    public void SuppressedDropKeepsRemoteSpEqualToServer(byte paid)
    {
        Peer server = new(), remote = new();
        Assert.Equal(server.Content, remote.Content);
        server.Pool.AllocatedBytes(server.Content)[22] = paid;

        uint flags = ContentDeletionReplication.DeletionFlags(server.Pool, server.Content, 0x10);
        byte[] packet = new byte[8];
        new RawFormPacket(server.Pool, new FormPacketHeaders(), new FormDeletionStamp()).WriteDeletion(server.Content, flags, packet, (_, _, _) => { });
        server.Lifetime.Destroy(server.Content, flags);

        // 패킷의 상위 WORD에 억제 비트가 실리고 길이·SID는 원래와 같다.
        Assert.Equal(paid != 0 ? 0x4000 : 0, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(6, 2)) & 0x4000);
        Assert.Equal((ushort)server.Content, BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(4, 2)));

        RawSquidMutationReceive.ReceiveDeleted(remote.Pool, packet, new SquidMutationHooks
        {
            Boss = () => false, TypeName = _ => "Nugget", Log = (_, _) => { }, AuditSp = () => { },
            Destroy = (sid, received) =>
            {
                ContentDeletionReplication.RestorePaid(remote.Pool, sid, received);
                remote.Lifetime.Destroy(sid, received);
            },
        });

        Assert.Equal(server.Sp, remote.Sp);
        if (paid != 0) Assert.Equal(1000f, remote.Sp);
        else Assert.True(remote.Sp > 1000f, "정상 반납은 원격에서도 SP를 지급해야 합니다.");
    }

    /// <summary>내용물이 아닌 객체의 같은 위치는 지급 표시로 읽거나 쓰지 않는다.</summary>
    [Fact]
    public void NonContentObjectIsLeftUntouched()
    {
        var pool = new RawSidPool(32768);
        int sid = pool.Allocate();
        Span<byte> raw = pool.AllocatedBytes(sid);
        BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x509930);
        raw[22] = 1;
        Assert.Equal(0x10u, ContentDeletionReplication.DeletionFlags(pool, sid, 0x10));
        raw[22] = 0;
        ContentDeletionReplication.RestorePaid(pool, sid, ContentDeletionReplication.ContentPaidDeletion);
        Assert.Equal(0, pool.Slot(sid)[22]);
    }
}
