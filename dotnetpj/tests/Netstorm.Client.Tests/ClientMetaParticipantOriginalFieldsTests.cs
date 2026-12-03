using System.Buffers.Binary;
using System.Text;
using Netstorm.Core.Original;

// 메타 참가자 생성의 원본 폭·현재 값과 이름표를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 참가자 생성에서 서로 다른 BYTE·WORD·DWORD와 현재 구독자를 확인한다.</summary>
public sealed class ClientMetaParticipantOriginalFieldsTests
{
    /// <summary>같은 참가자 기록과 실제 생성 순서를 관측하는 검사 장치다.</summary>
    private sealed class Scene
    {
        /// <summary>참가자 기록이다.</summary>
        public readonly byte[] Record = new byte[460];
        /// <summary>객체 기록이다.</summary>
        public readonly byte[] Object = Enumerable.Repeat((byte)0xaa, 50).ToArray();
        /// <summary>현재 구독자 참조다.</summary>
        public readonly UIntBox Subscriber = new() { Value = 0x99 };
        /// <summary>반환 가능한 원본 진단이다.</summary>
        public readonly List<string> Assertions = [];
        /// <summary>입장 시 자기 여부다.</summary>
        public readonly List<bool> Enters = [];
        /// <summary>인트로 호출 수다.</summary>
        public int Intros;
        /// <summary>원본 형식의 참가자 패킷이다.</summary>
        public byte[] Packet()
        {
            byte[] packet = new byte[0x3b]; packet[4] = 3; packet[5] = 0x11;
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(9), 0x1234);
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(0xb), 0x5678);
            Encoding.ASCII.GetBytes("Pilot\0").CopyTo(packet, 0x35); return packet;
        }
        /// <summary>나머지 부작용은 기록하고 장치가 요구하는 실제 물리를 제공한다.</summary>
        public ClientMetaParticipantConstructHooks Hooks()
        {
            Object[0xb] = 4;
            return new()
            {
                GameAux = new RawGameAuxState(), Subscriber = Subscriber,
                Display = new()
                {
                    Assertion = (text, _, _) => Assertions.Add(text), SetKind = (_, _) => { }, Raw = _ => Object,
                    PaintOwner = (_, _) => { }, Move = (_, _, _, _) => { }, ReplaceText = (_, _, _) => { },
                    Gump = _ => 7, Attach = (_, _, _, _, _) => { }, CreateName = () => 8,
                    Selectable = (_, _) => { }, Scrollable = (_, _) => { }, Reference = (_, _) => { }, Root = () => 9,
                },
                Name = new() { Translate = text => text, Weight = _ => 1 },
                GuildChanged = _ => false, Guild = (_, _) => { }, RefreshCore = () => { }, Status = (_, _, _) => { },
                Image = (header, _) => header.Span[5] = 1, ParticipantType = () => 108, Create = (_, _) => 10,
                Enter = (_, self) => Enters.Add(self), Intro = () => Intros++, NoIntro = () => true,
                Tell = _ => { }, Monitor = _ => { },
            };
        }
        /// <summary>이름표의 첫 NUL 앞을 읽는다.</summary>
        public string Label() => Encoding.Latin1.GetString(Record.AsSpan(0xd8)).Split('\0')[0];
    }

    /// <summary>두 WORD는 인접 필드를 덮지 않고 객체 0x1a는 DWORD 전체를 초기화한다.</summary>
    [Fact]
    public void PreservesWordFieldsAndClearsWholeObjectFlags()
    {
        var scene = new Scene(); scene.Record[0xb6] = 0x5a; scene.Record[0xb7] = 0xa5;
        ClientMetaParticipantConstruct.Construct(scene.Record, scene.Packet(), scene.Hooks());
        Assert.Equal(0x1234, BinaryPrimitives.ReadUInt16LittleEndian(scene.Record.AsSpan(0xb4)));
        Assert.Equal(0x5678, BinaryPrimitives.ReadUInt16LittleEndian(scene.Record.AsSpan(0xb2)));
        Assert.Equal(0xa55a, BinaryPrimitives.ReadUInt16LittleEndian(scene.Record.AsSpan(0xb6)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Object.AsSpan(0x1a)));
    }

    /// <summary>shape 주소의 상위 BYTE가 유효하면 원본 DWORD 진단은 실행되지 않는다.</summary>
    [Fact]
    public void ImageShapeChecksTheEntireDword()
    {
        var scene = new Scene(); ClientMetaParticipantConstruct.Construct(scene.Record, scene.Packet(), scene.Hooks());
        Assert.DoesNotContain("image.shape != NULL", scene.Assertions);
    }

    /// <summary>길드가 없으면 이름 자체를 길드 접두어로 재사용하지 않는다.</summary>
    [Fact]
    public void MissingGuildLeavesPrefixEmpty()
    {
        var scene = new Scene(); ClientMetaParticipantConstruct.Construct(scene.Record, scene.Packet(), scene.Hooks());
        Assert.StartsWith("~j~wPilot", scene.Label(), StringComparison.Ordinal);
    }

    /// <summary>선행 장부 갱신이 바꾼 현재 구독자를 상태·입장·인트로가 사용한다.</summary>
    [Fact]
    public void ReadsSubscriberAfterRefresh()
    {
        var scene = new Scene(); var hooks = scene.Hooks(); hooks.RefreshCore = () => scene.Subscriber.Value = 0x11;
        ClientMetaParticipantConstruct.Construct(scene.Record, scene.Packet(), hooks);
        Assert.Equal([true], scene.Enters); Assert.Equal(1, scene.Intros);
    }

    /// <summary>입장 콜백 뒤에도 현재 구독자를 다시 읽어 인트로 여부를 선택한다.</summary>
    [Fact]
    public void ReadsSubscriberAgainAfterEntering()
    {
        var scene = new Scene(); var hooks = scene.Hooks();
        hooks.Enter = (_, self) => { scene.Enters.Add(self); scene.Subscriber.Value = 0x11; };
        ClientMetaParticipantConstruct.Construct(scene.Record, scene.Packet(), hooks);
        Assert.Equal([false], scene.Enters); Assert.Equal(1, scene.Intros);
    }

    /// <summary>길드가 없으면 참가자 이름은 별도 길드 버퍼의 60BYTE로 제한되지 않는다.</summary>
    [Fact]
    public void LongParticipantNameDoesNotFillGuildBuffer()
    {
        var scene = new Scene(); byte[] packet = new byte[0x35 + 101]; packet[4] = 3; packet[5] = 0x11;
        Encoding.ASCII.GetBytes(new string('A', 100)).CopyTo(packet, 0x35);
        ClientMetaParticipantConstruct.Construct(scene.Record, packet, scene.Hooks());
        Assert.StartsWith("~j~w" + new string('A', 100), scene.Label(), StringComparison.Ordinal);
    }

    /// <summary>유효한 이미지 다음 표시 장치가 없으면 객체 생성과 SID 기록까지 남는다.</summary>
    [Fact]
    public void MissingDisplayKeepsTheOriginalCreationPrefix()
    {
        var scene = new Scene(); var hooks = scene.Hooks(); hooks.Display = null;
        Assert.Throws<InvalidOperationException>(() => ClientMetaParticipantConstruct.Construct(scene.Record, scene.Packet(), hooks));
        Assert.Equal(10u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Record.AsSpan(0xb8)));
    }
}
