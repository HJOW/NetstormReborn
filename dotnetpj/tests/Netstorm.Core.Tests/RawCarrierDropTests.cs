using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문413입력의 요청/메뉴/수신과 두 정밀도의 효과·패킷·7개 전체 슬롯을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>예상 출력과 독립인 원문 입력·큰 효과만 제공하는 Cast/Drop 검사다.</summary>
public sealed class RawCarrierDropTests
{
    /// <summary>지정 폭의 원문 WORD/DWORD만 기록한다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value)); else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>현재 입력의 실제 풀·TYPE·외부 효과와 원문 관측 순서다.</summary>
    private sealed class Scene
    {
        /// <summary>원문7개50BYTE 슬롯을 반복 입력에서도 같은 물리에 유지한다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>현재 genus를 매 입력 초기화하는188행이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>실제 제품 finder가 쓰는 동일 현재 상태다.</summary>
        public ContainedFinderState Contained { get; } = new();
        /// <summary>현재 헤더/소유자/서버/진단과 TYPE 개수다.</summary>
        public CarrierDropState State { get; private set; } = new();
        /// <summary>기대 출력과 구별한 원문 정수 입력이다.</summary>
        private Dictionary<string, uint> _input = [];
        /// <summary>효과 중 변경될 수 있는 현재 복호화 비용이다.</summary>
        private readonly Dictionary<uint, int> _costs = [];
        /// <summary>실제로 관측한 효과 순서다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>실제 요청 전송 패킷이며 미전송은 원문 '-'다.</summary>
        public string Packet { get; private set; } = "-";
        /// <summary>외부 효과가 바꾸는 호출자 소유 수신 버퍼다.</summary>
        public byte[] ReceivePacket { get; set; } = [];
        /// <summary>선언된 원문 정수 입력만 읽는다.</summary>
        public uint Input(string key) => _input[key];
        /// <summary>현재 전체 물리 슬롯의 가변 별명을 빌린다.</summary>
        private Span<byte> Raw(int sid) => Pool.RawSlot(sid);
        /// <summary>실제 인수의 unsigned DWORD 비트와 순서만 기록한다.</summary>
        private void Event(string name, params uint[] values) => Trace.Add(name + string.Concat(values.Select(value => ":" + value.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        /// <summary>실제 전송 바이트를 원문 관측 형식으로 기록한다.</summary>
        private void Blob(string name, uint target, ReadOnlyMemory<byte> bytes, bool includeTarget) => Trace.Add(name + (includeTarget ? ":" + target : "") + ":" + Convert.ToHexStringLower(bytes.Span));
        /// <summary>출력을 공급하지 않고 원문 입력 필드·전체 슬롯·실제 next 체인만 초기화한다.</summary>
        public void Prepare(string text)
        {
            using JsonDocument document = JsonDocument.Parse(text); _input = document.RootElement.EnumerateObject().ToDictionary(property => property.Name, property => unchecked((uint)property.Value.GetInt64())); Trace.Clear(); Packet = "-"; _costs.Clear(); State = new() { LocalOwner = Input("local"), Server = Input("server"), Checking = new(Input("checking")), NumTypes = Input("count"), Request = new(unchecked((byte)Input("message")), unchecked((byte)Input("protocol")), unchecked((ushort)Input("length"))) };
            // 미사용 바이트도 포함하는 같은7개 물리를 원문 입력으로 채운다.
            foreach (int sid in new[] { 50, 60, 61, 62, 70, 80, 81 })
            {
                Span<byte> raw = Raw(sid); raw.Clear(); Put(raw, 0, 0x12200000); raw[10] = unchecked((byte)(sid == 50 ? 133u : sid is >= 60 and <= 62 ? Input("contentType") : sid == 80 ? 51u : 52u)); raw[11] = unchecked((byte)(sid == 50 ? Input("parentFlags") : sid == 60 ? Input("contentFlags") : 0)); raw[34] = unchecked((byte)Input("owner")); raw[40] = unchecked((byte)Input("extra")); Put(raw, 14, Input("x")); Put(raw, 18, Input("y"));
                if (sid is >= 60 and <= 62) { Put(raw, 18, sid == 60 ? Input("kind") : 169, 2); raw[22] = unchecked((byte)Input("flag")); raw[20] = unchecked((byte)(sid == 60 ? Input("mark") : 1)); }
            }
            Raw(50).CopyTo(Raw(51)); uint count = Input("chain"); Put(Raw(50), 6, count != 0 ? 60u : 0, 2);
            // 제품 finder가 실제 현재 next를 따라가도록만 구성한다.
            for (uint index = 0; index < count; index++) Put(Raw((int)(60 + index)), 4, index + 1 < count ? 61 + index : 0, 2);
            // 현재188TYPE의 genus만 원문 입력으로 초기화한다.
            foreach (OriginalTypeRecord type in Types) type.Flags2 = 0;
            Types[133].Flags2 = Input("carrierGenus"); Types[168].Flags2 = Input("genus");
            // 효과가 변경하는 네 비용 입력을 별도 현재 사전에 둔다.
            foreach (uint kind in new uint[] { 0, 168, 169, 188 }) _costs[kind] = unchecked((int)Input("cost"));
        }
        /// <summary>원문이 선언한 큰 외부 효과만 동일 입력·인수로 재생한다.</summary>
        public CarrierDropHooks Hooks() => new()
        {
            Immobile = parent => { Event("immobile", (uint)parent); return Input("immobile") != 0; }, Cost = type => _costs[type],
            Afford = value => { Event("afford", BitConverter.SingleToUInt32Bits(value)); if (Input("mutation") == 1) _costs[Input("kind")] = 77; return Input("afford") != 0; },
            Subtract = (owner, value) => { Event("subtract", owner, BitConverter.SingleToUInt32Bits(value)); if (Input("mutation") == 2) Put(Raw(60), 18, 169, 2); },
            Project = point => { Event("project", BitConverter.SingleToUInt32Bits(point.X), BitConverter.SingleToUInt32Bits(point.Y)); return (321, 234); },
            Popup = (cost, point, flags) => Event("popup", unchecked((uint)cost), (uint)point.X, (uint)point.Y, flags), Regular = (parent, delay) => Event("regular", (uint)parent, BitConverter.SingleToUInt32Bits(delay)),
            Attached = (parent, visit) => { Event("attached", (uint)parent); if (Input("attached") != 0) { visit(80); visit(81); } }, Notify = (process, message, first, second) => { Event("process", (uint)process); Event("notify", message, first, second); },
            Select = (sid, force, active) => Event("select", sid, force, active), Send = (target, bytes) => { Packet = Convert.ToHexStringLower(bytes.Span); Blob("send", unchecked((uint)target), bytes, true); },
            Pickup = parent => Event("pickup", (uint)parent), BaseMenu = (parent, _, _) => { Event("base-menu", (uint)parent); return 7; }, Assertion = line => Event("assert", line),
            DropPoint = (parent, kind) => { Event("point", (uint)parent, kind); return Input("point") != 0 ? (BitConverter.UInt32BitsToSingle(Input("x")), BitConverter.UInt32BitsToSingle(Input("y"))) : (-10000, -10000); },
            Queue = (command, kind, zero) => { Event("queue", command, kind, zero); if (Input("mutation") == 3) Raw(50)[34] = 2; if (Input("mutation") == 4) Put(ReceivePacket, 4, 51, 2); }, BadOwner = (kind, sender) => Event("bad-owner", kind, sender),
            Money = owner => { Event("money", owner); return BitConverter.UInt32BitsToSingle(Input("money")); }, Refund = (kind, owner, point, argument, flags) => Event("refund", kind, owner, BitConverter.SingleToUInt32Bits(point.X), BitConverter.SingleToUInt32Bits(point.Y), argument, flags),
            Movement = type => { Event("movement", type); return 10; }, RemoveMovement = (parent, type, first, second) => { Event("remove-path", (uint)parent, type, first, second); if (Input("mutation") == 5) Raw(50)[34] = 2; },
            Detach = (parent, flags) => Event("detach", (uint)parent, flags), Unpop = (parent, flags) => Event("unpop", (uint)parent, flags),
            Create = (kind, flags) => { Event("create", kind, flags); Raw(70)[10] = unchecked((byte)kind); if (Input("mutation") == 6) Put(ReceivePacket, 4, 51, 2); return 70; }, Owner = (sid, owner) => { Event("owner", (uint)sid, owner); Raw(sid)[34] = unchecked((byte)owner); }, Argument = (sid, argument) => Put(Raw(sid), 12, argument, 2),
            Pop = (sid, point, flags) => Event("pop", (uint)sid, BitConverter.SingleToUInt32Bits(point.X), BitConverter.SingleToUInt32Bits(point.Y), flags), Activate = (owner, flags, bytes) => { Assert.Equal(0u, flags); Blob("local-send", owner, bytes, true); }, Broadcast = bytes => Blob("broadcast", 0, bytes, false),
            Place = (kind, point, owner, argument, first, second, amount, flags) => { ulong wide = BitConverter.DoubleToUInt64Bits(amount); Event("place", kind, BitConverter.SingleToUInt32Bits(point.X), BitConverter.SingleToUInt32Bits(point.Y), owner, argument, first, second, (uint)wide, (uint)(wide >> 32), flags); return Input("create") != 0; },
            Destroy = (content, flags) => Event("destroy", (uint)content, flags, Raw(content)[22]), Standing = parent => { Event("standing", (uint)parent); return Input("standing") != 0; }, Escape = (parent, delay, direction) => Event("escape", (uint)parent, BitConverter.SingleToUInt32Bits(delay), unchecked((uint)direction)),
        };
        /// <summary>미사용 바이트까지 원문7개 전체 물리를 같은 순서로 직렬화한다.</summary>
        public string Raws() => string.Join(',', new[] { 50, 60, 61, 62, 70, 80, 81 }.Select(sid => Convert.ToHexStringLower(Pool.Slot(sid))));
    }
    /// <summary>원문413입력의 두 정밀도·효과 순서·패킷·350BYTE 물리를 전수 대조한다.</summary>
    [Fact]
    public void Original413InputsMatchBothPrecisionsAndAllSevenSlots()
    {
        var scene = new Scene(); int count = 0;
        // 기대 열을 계산에 공급하지 않고 각 독립 원문 입력을 제품 본체로 실행한다.
        foreach (string[] row in X86Fixture.Read("carrier-drop"))
        {
            Assert.Equal(7, row.Length); scene.Prepare(row[0]); var body = new RawCarrierDrop(scene.Pool, scene.Types, scene.Contained, scene.State, scene.Hooks());
            if (scene.Input("op") == 0) body.Request(50, unchecked((ushort)scene.Input("chosen")));
            else if (scene.Input("op") == 1) Assert.Equal(1u, body.Command(50, 0x0300011a, 50));
            else { byte[] packet = [1, 0x50, 9, 0, 50, 0, 0, 0, 0]; Put(packet, 6, scene.Input("chosen"), 2); packet[8] = unchecked((byte)scene.Input("flag")); scene.ReceivePacket = packet; body.Receive(scene.Input("sender"), packet); }
            Assert.Equal(row[1], scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace)); Assert.Equal(row[2], scene.Packet); Assert.Equal(row[3], scene.Raws());
            // 같은 입력의 두 x87 정밀도에서 독립 관측한 원문 출력도 함께 확인한다.
            for (int index = 1; index <= 3; index++) Assert.Equal(row[index], row[index + 3]); count++;
        }
        Assert.Equal(413, count);
    }
    /// <summary>짧은 패킷은 먼저 거부하고 죽은 부모·내용물 부재의 미선택 효과는 요구하지 않는다.</summary>
    [Fact]
    public void LazyBoundariesAndShortPacketArePreserved()
    {
        var scene = new Scene(); var body = new RawCarrierDrop(scene.Pool, scene.Types, scene.Contained, scene.State, new()); Assert.Same(scene.Pool, body.Pool); Assert.Throws<ArgumentException>(() => body.Receive(1, new byte[8])); byte[] packet = [1, 0x50, 9, 0, 50, 0, 0, 0, 0]; scene.Pool.RawSlot(50)[11] = 2; body.Receive(1, packet); scene.Pool.RawSlot(50)[11] = 0; body.Request(50); Assert.Throws<InvalidOperationException>(() => body.Command(50, 0x0300011a, 50));
    }
}
