using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;

// 독립 원문442입력의 두 정밀도와 실제 네 단계 지점 검색/부분 실패를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>Meltdown의 현재 패킷/전역·저장 폭과 실제 검색 경계다.</summary>
public sealed class RawMeltdownTests
{
    /// <summary>원문 unsignedDWORD와 signed 표기의 같은 하위 비트를 읽는다.</summary>
    private static uint N(string value) => unchecked((uint)long.Parse(value, CultureInfo.InvariantCulture));
    /// <summary>효과 좌표의 실제 float 저장 비트다.</summary>
    private static uint B(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>원문 지정 BYTE/WORD/DWORD만 쓴다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 1) raw[offset] = unchecked((byte)value); else if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], unchecked((ushort)value)); else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>독립 CPP 검사와 같은 기본 입력이며 기대 판단/효과를 포함하지 않는다.</summary>
    private const string BasicInput = "0,512,1,0,0,0,3,3,1112014848,1112014848,1111621632,1111621632,4,2,1,0,1,3,0,50331896,1,0,1";
    /// <summary>원문에 넣은 물리 슬롯/전역과 명시 외부 효과만 공급한다.</summary>
    private sealed class Scene
    {
        /// <summary>모든 피해/현재 슬롯이 공유하는 실제 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000, true);
        /// <summary>실제 지점 검색의 네 단계 해시다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>현재188TYPE 이름/발자국/genus 입력이다.</summary>
        public OriginalTypeRecord[] Types { get; } = new OriginalTypeRecord[188];
        /// <summary>현재 보호 프레임188행이다.</summary>
        public RiftTypeFrames[] Frames { get; } = new RiftTypeFrames[188];
        /// <summary>같은 현재81DWORD 동맹이다.</summary>
        public uint[] Alliances { get; } = new uint[81];
        /// <summary>외부 효과가 바꿀 수 있는 현재 전역/헤더다.</summary>
        public MeltdownState State { get; private set; } = new();
        /// <summary>별명을 통한 효과 중 변경을 허용하는 원문220BYTE다.</summary>
        public byte[] Packet { get; } = new byte[220];
        /// <summary>독립 원문23DWORD 입력이다.</summary>
        public uint[] Input { get; private set; } = [];
        /// <summary>효과마다 조회하는 현재 권한이다.</summary>
        public uint Boss { get; set; }
        /// <summary>배포 뒤 조회하는 현재 로컬owner다.</summary>
        public uint Local { get; set; }
        /// <summary>원문 큰 하위의 순서/인자 기록이다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>첫 시각 효과에만 재진입을 주는 입력 카운터다.</summary>
        private int _visuals;
        /// <summary>모든 현재 행/슬롯과 패킷을 명시 입력으로만 준비한다.</summary>
        public void Prepare(string input = BasicInput)
        {
            Input = input.Split(',').Select(N).ToArray(); Assert.Equal(23, Input.Length); Trace.Clear(); _visuals = 0; Boss = Input[16]; Local = 513; Array.Clear(Alliances);
            State = new() { Boss = () => Boss, LocalOwner = () => Local, Alliances = Alliances, Request = new(0x76, (byte)Input[20], 6), Effect = new(0x75, (byte)Input[20], (ushort)Input[21]) }; Alliances[Input[13] * 9 + Input[14]] = Input[15];
            // 원문 값 초기화와 같은0 발자국/빈 코드이며 대상 행만 아래에서 지정한다.
            for (int i = 0; i < Types.Length; i++) { Types[i] = new() { FootX = 0, FootY = 0 }; Frames[i] = new([]); }
            // 원문이 전체 관찰하는 후보를 같은50BYTE 입력으로 초기화한다.
            for (int sid = 50; sid < 160; sid++)
            {
                Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); Put(raw, 0, 0x12200000); raw[10] = (byte)(sid == 50 ? 75 : 70); raw[11] = sid == 50 ? (byte)0 : (byte)Input[4]; raw[34] = sid == 50 ? (byte)2 : (byte)Input[14]; raw[40] = (byte)Input[5]; Put(raw, 14, Input[8]); Put(raw, 18, Input[9]);
            }
            if (Input[0] == 3) Pool.RawSlot(50)[11] = (byte)Input[4]; Types[75].Flags2 = 0x200; Types[75].FootX = Types[75].FootY = 3; Types[70].Flags2 = Input[1]; Types[70].FootX = unchecked((int)Input[6]); Types[70].FootY = unchecked((int)Input[7]); Frames[70] = new([new(74, 0, 1, (byte)Input[3])]);
            Array.Fill(Packet, (byte)255); Put(Packet, 0, 1, 1); Put(Packet, 1, 0x75, 1); Put(Packet, 2, 4, 2); Put(Packet, 4, Input[10]); Put(Packet, 8, Input[11]); Put(Packet, 12, Input[12], 1); Put(Packet, 13, Input[13], 1); Put(Packet, 14, 50, 2); Put(Packet, 16, Input[17]);
            // 원문의100WORD 목록을 관측한 순서로 준비한다.
            for (int i = 0; i < 100; i++) Put(Packet, 20 + i * 2, 60u + (uint)i, 2);
            if (Input[0] == 3) Put(Packet, 4, 50, 2);
        }
        /// <summary>unsigned 인자의 원문 문자열만 기록한다.</summary>
        public void Event(string name, params uint[] args) => Trace.Add(name + string.Concat(args.Select(value => ":" + value.ToString(CultureInfo.InvariantCulture))));
        /// <summary>원문에 선언된 큰 효과/재진입만 공급한다.</summary>
        public MeltdownHooks Hooks() => new()
        {
            HasHitPoints = sid => { Event("hp", (uint)sid); return Input[2] != 0; }, Assertion = line => Event("assert", line),
            Send = (target, bytes) => Trace.Add(FormattableString.Invariant($"send:{target}:{Convert.ToHexStringLower(bytes.Span)}")),
            Find = (x, y, radius, list) =>
            {
                Event("find", B(x), B(y), unchecked((uint)radius)); Assert.Equal(100, list.Capacity); Assert.Equal(0, list.Count);
                // 검색 판단을 대신하지 않는 독립 원문 검색 경계의 명시 결과다.
                for (int i = 0; i < Input[17]; i++) list.Storage.Span[i] = 15000u + (uint)i;
                list.Count = unchecked((int)Input[17]); if (Input[18] == 1) { Put(Pool.RawSlot(50), 14, B(80.25f)); Pool.RawSlot(50)[34] = 7; } if (Input[18] == 3) State.Effect = new(0x75, 0x83, 6);
            },
            Broadcast = bytes => { Trace.Add("broadcast:" + Convert.ToHexStringLower(bytes.Span)); if (Input[18] == 2) { Local = 769; Put(bytes.Span, 14, 99, 2); } },
            Receive = (owner, connection, bytes) => Trace.Add(FormattableString.Invariant($"receive:{owner}:{connection}:{Convert.ToHexStringLower(bytes.Span)}")),
            Destroy = (sid, flags) => Event("destroy", (uint)sid, flags),
            Damage = (sid, amount, owner, parent) =>
            {
                Event("damage", (uint)sid, unchecked((uint)amount), owner, (uint)parent); if (Input[18] == 1) Put(Pool.RawSlot(60), 14, B(200)); if (Input[18] == 2) Pool.RawSlot(60)[11] = 2;
                if (Input[0] == 4 && Input[18] == 3) { Put(Packet, 16, 1); Put(Packet, 13, 7, 1); }
            },
            Ground = (x, y) => Event("ground", B(x), B(y)), Edge = (sid, x, y) => Event("edge", (uint)sid, B(x), B(y)),
            Visual = (x, y, variant, interval) => { Event("visual", B(x), B(y), variant, B(interval)); if (Input[18] == 1 && ++_visuals == 1) { Put(Packet, 12, 2, 1); Put(Packet, 4, B(100)); } },
            Sound = name => { Trace.Add("sound:" + name + ":0:0:0:0:0"); if (Input[18] == 2) Put(Packet, 16, 1); },
        };
        /// <summary>실제 같은 물리/현재 전역을 빌리는 제품 본체다.</summary>
        public RawMeltdown Body(MeltdownHooks hooks) => new(Pool, Hash, Types, Frames, State, hooks);
    }
    /// <summary>원문442입력의 반환/전체 효과/50BYTE/220BYTE를 두 정밀도 각각과 대조한다.</summary>
    [Fact]
    public void Native442InputsMatchBothPrecisionsAndFullImages()
    {
        var scene = new Scene(); int count = 0;
        // 동결9열의 기대값을 제품 출력으로 다시 만들지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "meltdown-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'); Assert.Equal(9, row.Length); scene.Prepare(row[0]); var body = scene.Body(scene.Hooks()); uint result = 0;
            switch (scene.Input[0])
            {
                case 0: body.Command(50, scene.Input[19], (sid, code) => scene.Event("base", (uint)sid, code)); break;
                case 1: result = body.MayTarget(60) ? 1u : 0; break;
                case 2: body.Apply(BitConverter.UInt32BitsToSingle(scene.Input[10]), BitConverter.UInt32BitsToSingle(scene.Input[11]), unchecked((int)scene.Input[12]), scene.Input[13], 60, 50); break;
                case 3: body.ReceiveRequest(scene.Packet); break;
                case 4: body.ReceiveEffect(scene.Packet); break;
                default: RawMeltdown.FinalizePacket(scene.Packet, scene.Input[22] != 0); break;
            }
            string[] actual = [result.ToString(CultureInfo.InvariantCulture), scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace), Convert.ToHexStringLower(scene.Pool.Slot(60)), Convert.ToHexStringLower(scene.Packet)];
            // 네 전체 결과를 두 원본 정밀도의 각 열과 비교한다.
            for (int field = 0; field < actual.Length; field++) { Assert.Equal(row[1 + field], actual[field]); Assert.Equal(row[5 + field], actual[field]); }
            count++;
        }
        Assert.Equal(442, count);
    }
    /// <summary>실제 탐색기의 엄격 거리·예약/서버SID·abstract/dead·현재 출력 한도를 확인한다.</summary>
    [Fact]
    public void ActualFinderPreservesStrictBoundaryAndCurrentOutputHeader()
    {
        var scene = new Scene(); scene.Prepare(); scene.Types[70].FootX = scene.Types[70].FootY = 2; int[] ids = [1, 4, 5, 14999, 15000, 15001, 15002, 15003]; float[] xs = [50, 50, 50, 50, 53, 52.999996f, 50, 50], ys = [50, 50, 50, 50, 54, 54, 50, 50];
        // 원문의 경계/안쪽 후보를 실제 네 단계 해시에 등록한다.
        for (int i = 0; i < ids.Length; i++)
        {
            Span<byte> raw = scene.Pool.RawSlot(ids[i]); raw.Clear(); raw[10] = 70; Put(raw, 14, B(xs[i] + 1)); Put(raw, 18, B(ys[i] + 1)); if (i == 6) raw[40] = 1; if (i == 7) raw[11] = 2; ref ushort head = ref scene.Hash.Bucket(1, xs[i] + 1, ys[i] + 1); Put(raw, 4, head, 2); head = (ushort)ids[i];
        }
        var hooks = scene.Hooks(); var body = scene.Body(hooks); uint[] storage = new uint[100]; var list = new BombTargetList(storage, 100); body.Find(50, 50, 4, list);
        Assert.Equal(new uint[] { 1, 4, 15001, 15003 }, storage.Take(list.Count).Order().ToArray()); Assert.Same(scene.Pool, body.Pool); list.Capacity = 1; list.Count = 0; body.Find(50, 50, 4, list); Assert.Equal(1, list.Count);
        list.Capacity = 100; list.Count = 0; hooks.HasHitPoints = _ => { list.Capacity = 0; return true; }; body.Find(50, 50, 4, list); Assert.Equal(0, list.Count);
        hooks.HasHitPoints = _ => { list.Count = -1; return true; }; list.Capacity = 100; Assert.Throws<ArgumentOutOfRangeException>(() => body.Find(50, 50, 4, list)); Assert.Equal(-1, list.Count);
    }
    /// <summary>dead/0번 다리의 자연 생략과 송신 뒤 부모 누락·진단 뒤 현재 count 쓰기를 보존한다.</summary>
    [Fact]
    public void SelectedFailuresKeepCommandAndFinalizePrefixes()
    {
        var scene = new Scene(); scene.Prepare(); var hooks = new MeltdownHooks(); var body = scene.Body(hooks); scene.Pool.RawSlot(60)[11] = 2; body.Apply(50, 50, 4, 2, 60, 50); scene.Pool.RawSlot(50)[11] = 2; Put(scene.Packet, 4, 50, 2); body.ReceiveRequest(scene.Packet);
        scene.Types[0].Flags2 = 4; Assert.True(body.MayTarget(0)); Assert.Throws<InvalidOperationException>(() => body.MayTarget(60)); int sends = 0; hooks.Send = (target, bytes) => { Assert.Equal(9, target); Assert.Equal("017606003200", Convert.ToHexStringLower(bytes.Span)); sends++; };
        Assert.Throws<InvalidOperationException>(() => body.Command(50, 0x830000f8, null)); Assert.Equal(1, sends); RawMeltdown.FinalizePacket(Span<byte>.Empty, false);
        Array.Fill(scene.Packet, (byte)0xa5); Put(scene.Packet, 16, uint.MaxValue); byte[] before = scene.Packet.ToArray(); Assert.Throws<InvalidOperationException>(() => RawMeltdown.FinalizePacket(scene.Packet, true)); Assert.Equal(before, scene.Packet);
        RawMeltdown.FinalizePacket(scene.Packet, true, () => Put(scene.Packet, 16, 0x12340002)); Assert.Equal(24, BinaryPrimitives.ReadUInt16LittleEndian(scene.Packet.AsSpan(2))); Assert.Equal(0xa5, scene.Packet[4]); Assert.Equal(0x12340002u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Packet.AsSpan(16)));
    }
    /// <summary>시각/음향 뒤에만 선택한 패킷 폭을 요구하고 HP 조회 전 genus 캡처를 유지한다.</summary>
    [Fact]
    public void EffectsReadSelectedPacketWidthsAfterVisualsAndSound()
    {
        var scene = new Scene(); scene.Prepare(); var hooks = scene.Hooks(); var body = scene.Body(hooks); Assert.Throws<ArgumentOutOfRangeException>(() => body.ReceiveRequest(scene.Packet.AsSpan(0, 5)));
        Assert.Throws<ArgumentOutOfRangeException>(() => body.ReceiveEffect(scene.Packet.AsSpan(0, 20))); Assert.Equal(4, scene.Trace.Count); Assert.StartsWith("sound:", scene.Trace[^1]); scene.Trace.Clear(); Put(scene.Packet, 16, uint.MaxValue); body.ReceiveEffect(scene.Packet.AsSpan(0, 20)); Assert.Equal(4, scene.Trace.Count);
        hooks.HasHitPoints = _ => { scene.Types[70].Flags2 = 0; return true; }; Assert.True(body.MayTarget(60)); scene.Types[70].Flags2 = 4; Put(scene.Pool.RawSlot(60), 36, uint.MaxValue); Assert.Throws<ArgumentOutOfRangeException>(() => body.MayTarget(60));
        scene.Pool.RawSlot(60)[11] = 1; scene.Types[70].Flags2 = 0x200; scene.Alliances[2 * 9 + 1] = 1; body = scene.Body(new()); body.Apply(50, 50, 4, 2, 60, 50); scene.Alliances[2 * 9 + 1] = 0; Assert.Throws<InvalidOperationException>(() => body.Apply(50, 50, 4, 2, 60, 50));
    }
}
