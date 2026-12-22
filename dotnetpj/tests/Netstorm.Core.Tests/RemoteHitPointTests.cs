using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Core.Original;

// 피해 뒤의 부분 HP와 전부 회복의 생략을 실제 송신·수신·표시 경로에서 구별한다. cpppj RemoteHitPointTests.cpp에 대응한다.
namespace Netstorm.Core.Tests;

/// <summary>실제 공통 writer·압축 해제·수신 부모·HP 막대 조회를 한 번씩 이어 HP 값이 그대로 건너가는지 검사한다.</summary>
/// <remarks>2026-12-22 2.372에서 CPP1529의 BYTE HP 상위 값 잔류 수정(DN-CP1529-1)을 왕복 경로로 확인하려고 추가했다.</remarks>
public sealed class RemoteHitPointTests
{
    /// <summary>HP 표시를 가진 훨리베이스 TYPE 번호다.</summary>
    private const int WhirlibaseType = 72;

    /// <summary>실제 훨리베이스 최대 200의 피해·회복 경계는 압축·원문 두 형식 모두 부분 값을 보존한다.</summary>
    [Fact]
    public void WhirlibasePartialAndFullThroughBothFormats()
    {
        // 두 전송 형식을 차례로 검사한다.
        foreach (bool compressed in new[] { false, true })
            // 각 HP 표본은 독립 풀에서 시작한다.
            foreach (int health in new[] { 0, 1, 49, 50, 99, 100, 150, 199, 200 }) RoundTrip(200, health, compressed);
    }

    /// <summary>BYTE/WORD 전환과 부호 확장은 큰 HP 용량에서도 전부 생략 조건과 섞이지 않는다.</summary>
    [Fact]
    public void ByteWordAndSignedBoundariesThroughBothFormats()
    {
        // 두 전송 형식을 차례로 검사한다.
        foreach (bool compressed in new[] { false, true })
            // 원래 signed WORD 전송 범위 안의 값만 사용한다.
            foreach (int health in new[] { -1, 0, 255, 256, 4999, 5000 }) RoundTrip(5000, health, compressed);
    }

    /// <summary>서버 풀의 객체를 실제로 송신하고 원격 풀에 수신한 뒤 HP 막대가 읽는 값까지 확인한다.</summary>
    /// <param name="maximum">TYPE 최대 HP다.</param>
    /// <param name="health">서버 객체의 현재 HP다.</param>
    /// <param name="compressed">압축 전송 형식을 쓸지 여부다.</param>
    private static void RoundTrip(int maximum, int health, bool compressed)
    {
        // 서버와 원격의 물리 저장소를 따로 두고 같은 번호를 각각 할당한다.
        RawSidPool source = new(24000), target = new(24000);
        int sid = source.Allocate(), received = target.Allocate();
        Assert.Equal(sid, received);

        // 서버 객체에는 부분 HP, 원격 객체에는 전부 찬 HP를 미리 넣어 새 값이 실제로 덮는지 본다.
        Span<byte> raw = source.AllocatedBytes(sid);
        BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x509930);
        raw[10] = WhirlibaseType; raw[11] = 0; raw[34] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(14, 4), 120f);
        BinaryPrimitives.WriteSingleLittleEndian(raw.Slice(18, 4), 120f);
        RawSquidHitPoints.Set(source, sid, health);
        RawSquidHitPoints.Set(target, received, maximum);
        target.AllocatedBytes(received)[11] = 0;

        var types = new OriginalTypeRecord[188];
        types[WhirlibaseType] = new OriginalTypeRecord { Flags1 = 0x10, MaxHitPoints = maximum };

        // 실제 writer가 보낸 바이트를 복사해 쓰며 기대 패킷을 합성하지 않는다.
        var sender = new RawSquidTransmissionState { Compress = compressed ? 1 : 0 };
        byte[] packet = [];
        var writer = new RawSquidTransmission(source, sender, new RawSquidTransmissionHooks
        {
            DefaultType = () => 82,
            Type = number => new SquidPopTypeReference(() => types[number]),
            MaxHp = number => types[number].MaxHitPoints,
            Broadcast = bytes => packet = bytes.ToArray(),
        });
        writer.Pop(sid, 0);

        byte[] image;
        if (compressed)
        {
            // 전부 회복했을 때만 HP를 생략하고 BYTE 범위는 0x200, 그 밖은 0x400 필드를 쓴다.
            ushort mask = BinaryPrimitives.ReadUInt16LittleEndian(packet.AsSpan(6, 2));
            Assert.Equal(health == maximum ? 0 : health is >= 0 and <= 255 ? 0x200 : 0x400, mask & 0x600);
            image = RawSquidCompressedReceive.Decode(packet, new RawSquidTransmissionState(), new SquidCompressedReceiveHooks
            {
                DefaultType = () => 82,
                Type = number => types[number],
                MaximumHp = type => type.MaxHitPoints,
            });
        }
        else
        {
            Assert.Equal(35, packet.Length);
            image = packet;
        }
        Assert.Equal(health, BinaryPrimitives.ReadInt16LittleEndian(image.AsSpan(27, 2)));

        // 수신은 HP를 저장한 뒤 실제 배치 경계에 한 번 도달해야 한다.
        int pops = 0;
        var receive = new SquidReceiveHooks
        {
            Take = (type, selected) =>
            {
                Assert.Equal((uint)WhirlibaseType, type);
                Assert.Equal(received, selected);
                target.AllocatedBytes(received)[10] = (byte)type;
                return received;
            },
            Word = (current, word) => BinaryPrimitives.WriteUInt16LittleEndian(target.AllocatedBytes(current).Slice(12, 2), word),
            Owner = (current, owner) => target.AllocatedBytes(current)[34] = (byte)owner,
            Flags1 = type => types[type].Flags1,
            Pop = (current, x, y, flags) =>
            {
                Assert.Equal((received, 120f, 120f, 8u), (current, x, y, flags));
                Assert.Equal(health, BinaryPrimitives.ReadInt32LittleEndian(target.Slot(current).Slice(26, 4)));
                pops++;
            },
        };
        var receiveState = new SquidReceiveState(new UIntBox(), new UIntBox(), new uint[256]);
        RawSquidReceive.Receive(target, image, receiveState, receive);

        // 원격 슬롯의 현재 값으로 HP 막대 표시값과 색을 읽는다.
        SpriteHitPointResult display = SpriteHitPointBar.Read(OriginalEdition.Patch1078, [11, 22, 33],
            () => BinaryPrimitives.ReadInt32LittleEndian(target.Slot(received).Slice(26, 4)), () => maximum);
        Assert.Equal(1, pops);
        Assert.Equal(0u, receiveState.TypeWas.Value);
        Assert.Equal((health, maximum), (display.Current, display.Maximum));
        Assert.Equal(health <= maximum / 4 ? 33u : health <= maximum / 2 ? 22u : 11u, display.Color);
        // 송신은 서버 HP를 바꾸지 않는다.
        Assert.Equal(health, BinaryPrimitives.ReadInt32LittleEndian(source.Slot(sid).Slice(26, 4)));
    }
}
