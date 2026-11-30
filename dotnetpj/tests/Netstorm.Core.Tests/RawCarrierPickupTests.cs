using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문2657입력의 일반 집기/Discard·전체 효과/전역/9개 슬롯/패킷을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>기대값과 구별한 입력/큰 경계만 제공하고 실제 finder·임시dead·순서는 제품이 수행한다.</summary>
public sealed class RawCarrierPickupTests
{
    /// <summary>원문이 관측한 같은 아홉 물리 슬롯의 순서다.</summary>
    private static readonly int[] Slots = [50, 51, 52, 60, 61, 70, 80, 81, 82];
    /// <summary>지정 WORD/DWORD 폭의 입력만 기록한다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4) { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value)); else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value); }
    /// <summary>현재 DWORD를 문화권과 구별해 원문 순서로 직렬화한다.</summary>
    private static string Csv(params uint[] values) => string.Join(',', values.Select(value => value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    /// <summary>동일 풀·현재 TYPE/finder·29DWORD와 외부 효과의 독립 입력이다.</summary>
    private sealed class Scene
    {
        /// <summary>반복 입력에서도 같은 실제50BYTE 물리를 사용한다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>현재 genus를 입력으로만 구성하는188행이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>실제 제품의 종속 finder와 같은 현재 권한/타입이다.</summary>
        public ContainedFinderState Contained { get; } = new();
        /// <summary>현재 단독 미션 모드이며 Editor와 구별한다.</summary>
        public bool Single { get; private set; }
        /// <summary>효과 뒤 현재 명령/헤더/특정 타입을 읽는다.</summary>
        public CarrierPickupState State { get; private set; } = new();
        /// <summary>기대 출력과 별개인 원문29DWORD 입력이다.</summary>
        public uint[] Row { get; private set; } = [];
        /// <summary>실제로 관측한 큰 효과 인수의 순서다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>실제로 전송한 요청이며 미송신은 원문 '-'다.</summary>
        public string Packet { get; private set; } = "-";
        /// <summary>변환/입력 큐 효과가 관측할 현재 대상이다.</summary>
        private int _target = 60;
        /// <summary>외부 효과가 바꾸는 호출자 소유 수신 버퍼다.</summary>
        public byte[] CurrentPacket { get; set; } = [];
        /// <summary>입력/효과가 현재 전체 물리 슬롯을 바꾸는 별명이다.</summary>
        private Span<byte> Raw(int sid) => Pool.RawSlot(sid);
        /// <summary>원문 관측처럼 실제 인수의 unsigned DWORD 비트를 기록한다.</summary>
        private void Event(string name, params uint[] values) => Trace.Add(name + string.Concat(values.Select(value => ":" + value.ToString(System.Globalization.CultureInfo.InvariantCulture))));
        /// <summary>원문이 명시한 외부 효과 변경만 재생하며 분기/예상 출력은 계산하지 않는다.</summary>
        private void Mutate(string where, int sid = 0)
        {
            uint mutation = Row[17];
            if (mutation == 1 && where == "candidate") Contained.Boss = false;
            if (mutation == 2 && where == "candidate") { Single = false; Raw(60)[10] = 155; }
            if (mutation == 3 && where == "assertion") Contained.Boss = true;
            if (mutation == 4 && where == "reveal") { Put(CurrentPacket, 4, 51, 2); State.Command = uint.MaxValue; }
            if (mutation == 5 && where == "queue") { Raw(_target)[10] = 155; Put(Raw(_target), 12, 0x2222, 2); }
            if (mutation == 6 && where == "find") State.SilentType = 169;
            if (mutation == 7 && where == "destroy-old") State.SilentType = Row[13];
            if (mutation == 8 && where == "after-discard") { Raw(_target)[10] = 133; Put(Raw(_target), 12, 0x3333, 2); }
            if (mutation == 9 && where == "create") Raw(_target)[11] = 0x0f;
            if (mutation == 10 && where == "create") Put(Raw(_target), 12, 0x4444, 2);
            if (mutation == 11 && where == "detach" && sid == 80) Put(Raw(82), 4, 0, 2);
            if (mutation == 12 && where == "detach" && sid == 80) Raw(82)[10] = 7;
            if (mutation == 13 && where == "attach") Raw(_target)[10] = 70;
            if (mutation == 14 && where == "create") Contained.ContainedType = 3;
            if (mutation == 15 && where == "destroy-old") Types[Raw(_target)[10]].Flags2 = 0x100;
            if (mutation == 16 && where == "reveal") Contained.Boss = false;
            if (mutation == 17 && where == "queue") Put(CurrentPacket, 4, 51, 2);
            if (mutation == 18 && where == "create") Raw(_target)[10] = 70;
            if (mutation == 19 && where == "send") State.Request = new(0x55, 0xff, 3);
        }
        /// <summary>현재 원문 입력·전체 물리/next 체인·genus와 상태만 준비한다.</summary>
        public void Prepare(string input)
        {
            Row = input.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(29, Row.Length); Contained.Boss = Row[1] != 0; Single = Row[2] != 0; Contained.ContainedType = Row[22]; Contained.CheckingDead = new(Row[23] != 0); State = new() { Request = new(unchecked((byte)Row[19]), unchecked((byte)Row[18]), unchecked((ushort)Row[20])), Command = Row[15], SilentType = Row[14] }; Trace.Clear(); Packet = "-"; _target = 60;
            // 미사용 바이트도 같은A5 패턴으로 채우고 실제 원문 필드만 덮어쓴다.
            foreach (int sid in Slots)
            {
                Span<byte> raw = Raw(sid); raw.Fill(0xa5); Put(raw, 0, 0x12200000); raw[10] = unchecked((byte)(sid == 60 ? Row[4] : sid == 61 ? Row[10] : sid is 50 or 51 ? 133u : sid == 81 ? 3u : 6u)); raw[11] = unchecked((byte)(sid == 50 ? Row[6] : sid == 60 ? Row[7] : sid >= 80 ? 8u : 0u)); raw[40] = 0; Put(raw, 14, Row[26]); Put(raw, 18, Row[27]); Put(raw, 4, 0, 2); Put(raw, 6, 0, 2);
            }
            Put(Raw(52), 18, Row[13], 2); Put(Raw(50), 6, Row[12], 2); int[] chain = Row[16] == 0 ? [] : Row[16] == 1 ? [80, 82] : Row[16] == 2 ? [80, 81, 82] : [81, 80, 82];
            // 오벨리스크 전/후 두 대상은 같은 명시 종속 입력을 가진다.
            foreach (int sid in new[] { 60, 61 }) { Put(Raw(sid), 6, chain.Length == 0 ? 0u : (uint)chain[0], 2); Put(Raw(sid), 12, Row[21], 2); }
            // 실제 제품 finder가 현재 next를 읽게 구성한다.
            for (int index = 0; index < chain.Length; index++) Put(Raw(chain[index]), 4, index + 1 < chain.Length ? (uint)chain[index + 1] : 0, 2);
            // 현재 TYPE의 genus만 초기화하고 선택 결과는 따로 공급하지 않는다.
            foreach (OriginalTypeRecord type in Types) type.Flags2 = 0;
            Types[Row[4]].Flags2 = Row[8]; Types[Row[10]].Flags2 = Row[11]; Types[155].Flags2 = 0x2100; Types[133].Flags2 = 0x100;
        }
        /// <summary>선택된 실제 큰 하위의 인수를 기록하고 명시된 현재 변경만 실행한다.</summary>
        public CarrierPickupHooks Hooks() => new()
        {
            Candidate = (sid, x, y) => { Event("P", (uint)sid, BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y)); Mutate("candidate"); return (unchecked((ushort)Row[3]), Row[25] != 0); },
            Send = (owner, bytes) => { Packet = Convert.ToHexStringLower(bytes.Span); Trace.Add($"S:{owner}:{Packet}"); Mutate("send"); }, Assertion = line => { Event("I", line); Mutate("assertion"); },
            Reveal = sid => { Event("V", (uint)sid); _target = unchecked((ushort)Row[9]); Mutate("reveal"); return _target; }, Queue = (command, sid, parent) => { _target = unchecked((ushort)sid); Event("Q", command, unchecked((uint)sid), unchecked((uint)parent)); Mutate("queue"); },
            Find = (sid, mask, kind, index) => { Event("F", (uint)sid, mask, kind, index); Mutate("find"); return unchecked((ushort)Row[12]); }, AfterDiscard = () => { Event("B"); Mutate("after-discard"); },
            Create = (parent, kind, argument, flags, attachFlags, quality) => { Event("C", (uint)parent, kind, argument, flags, attachFlags, quality, Raw(_target)[11]); Mutate("create"); return unchecked((ushort)Row[28]); },
            Destroy = (sid, flags) => { Event("D", (uint)sid, flags, Raw(sid)[11], Raw(sid)[10]); Mutate(sid == 52 ? "destroy-old" : "destroy-target", sid); }, Detach = (sid, flags) => { Event("U", (uint)sid, flags); Mutate("detach", sid); }, Attach = (sid, parent, flags) => { Event("A", (uint)sid, (uint)parent, flags); Mutate("attach", sid); },
        };
        /// <summary>현재 bool/헤더/특정 타입·명령/finder 타입을 원문DWORD 순서로 읽는다.</summary>
        public string Snapshot() => Csv(Contained.Boss ? 1u : 0, Single ? 1u : 0, State.SilentType, State.Command, Contained.ContainedType, State.Request.Protocol, State.Request.Message, State.Request.Length);
    }
    /// <summary>2657입력의 두 정밀도 전체 효과·현재 전역·9개50BYTE·패킷을 전수 대조한다.</summary>
    [Fact]
    public void Original2657InputsMatchBothPrecisionsAndAllNineSlots()
    {
        var scene = new Scene(); int count = 0;
        // 이전 출력을 새 입력으로 사용하지 않고 각 독립 원문 입력을 실제 본체에 전달한다.
        foreach (string[] row in X86Fixture.Read("carrier-pickup"))
        {
            Assert.Equal(9, row.Length); scene.Prepare(row[0]); var body = new RawCarrierPickup(scene.Pool, scene.Types, scene.Contained, () => scene.Contained.Boss, () => scene.Single, scene.State, scene.Hooks());
            if (scene.Row[0] == 0) body.Request(50); else if (scene.Row[0] == 2) body.Discard(50);
            else { byte[] packet = [(byte)(scene.Row[18] & 0x7f), unchecked((byte)scene.Row[19]), 0, 0, 50, 0, 60, 0, unchecked((byte)scene.Row[5])]; Put(packet, 2, scene.Row[20], 2); scene.CurrentPacket = packet; body.Receive(scene.Row[24], 0, packet); }
            Assert.Equal(row[1], scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace)); Assert.Equal(row[2], scene.Snapshot()); Assert.Equal(row[3], string.Join(',', Slots.Select(sid => Convert.ToHexStringLower(scene.Pool.Slot(sid))))); Assert.Equal(row[4], scene.Packet);
            // 원문 두 정밀도의 독립 관측도 동일함을 대조한다.
            for (int column = 1; column <= 4; column++) Assert.Equal(row[column], row[column + 4]); count++;
        }
        Assert.Equal(2657, count);
    }
    /// <summary>미선택 경계는 요구하지 않고 짧은 수신/선택된 Discard 하위 누락만 거부한다.</summary>
    [Fact]
    public void LazyBoundariesAndPacketBoundsArePreserved()
    {
        var scene = new Scene(); var body = new RawCarrierPickup(scene.Pool, scene.Types, scene.Contained, () => false, () => false, scene.State, new() { Candidate = (_, _, _) => (0, false) }); body.Request(50); Assert.Same(scene.Pool, body.Pool); Assert.Throws<ArgumentException>(() => body.Receive(uint.MaxValue, uint.MaxValue, new byte[8]));
        var missing = new RawCarrierPickup(scene.Pool, scene.Types, scene.Contained, () => true, () => false, scene.State, new()); Assert.Throws<InvalidOperationException>(() => missing.Discard(50));
    }
    /// <summary>내용물 생성의 실제 외부 예외는 원문 임시dead 접두를 되돌리지 않는다.</summary>
    [Fact]
    public void CreateFailureKeepsOriginalDeadPrefixAndFirstException()
    {
        var scene = new Scene(); scene.Pool.RawSlot(50).Clear(); scene.Pool.RawSlot(60).Clear(); scene.Pool.RawSlot(60)[10] = 154; scene.Pool.RawSlot(60)[11] = 8; bool queued = false, destroyed = false; var failure = new IOException("내용물 생성 중단");
        var body = new RawCarrierPickup(scene.Pool, scene.Types, scene.Contained, () => true, () => false, scene.State, new() { Queue = (_, _, _) => queued = true, Create = (_, _, _, _, _, _) => { Assert.Equal(10, scene.Pool.Slot(60)[11]); throw failure; }, Destroy = (_, _) => destroyed = true });
        Assert.Same(failure, Assert.Throws<IOException>(() => body.Receive(9, 0, new byte[] { 1, 0x4f, 9, 0, 50, 0, 60, 0, 154 }))); Assert.True(queued); Assert.False(destroyed); Assert.Equal(10, scene.Pool.Slot(60)[11]);
    }
    /// <summary>원문 기본false를 유지하고 NB18을 켠 경우 운반물 보유 사제 집기를 요청/수신 모두 거부한다.</summary>
    [Fact]
    public void HeldPriestProductSwitchLeavesOriginalDefaultAndChecksOnlyCargoMask()
    {
        var scene = new Scene(); scene.Pool.RawSlot(50).Clear(); scene.Pool.RawSlot(60).Clear(); scene.Pool.RawSlot(60)[10] = 158; scene.Types[158].Flags2 = 0x200000; bool cargo = true; int sent = 0, queued = 0; var masks = new List<uint>();
        var body = new RawCarrierPickup(scene.Pool, scene.Types, scene.Contained, () => true, () => true, scene.State, new() { Candidate = (_, _, _) => (60, false), Send = (_, _) => sent++, Queue = (_, _, _) => queued++, Find = (_, mask, _, _) => { masks.Add(mask); return mask == 0x20 && cargo || mask == 1 ? 52 : 0; } });
        Assert.False(scene.State.RefuseHeldPriest); body.Request(50); Assert.Equal(1, sent); Assert.Empty(masks); scene.State.RefuseHeldPriest = true; body.Request(50); body.Receive(9, 0, new byte[] { 1, 0x4f, 9, 0, 50, 0, 60, 0, 158 }); Assert.Equal(1, sent); Assert.Equal(0, queued); cargo = false; body.Request(50); Assert.Equal(2, sent); Assert.Equal(new uint[] { 0x20, 0x20, 0x20 }, masks);
    }
}
