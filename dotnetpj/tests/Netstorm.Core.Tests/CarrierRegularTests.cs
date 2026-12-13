using System.Buffers.Binary;
using Netstorm.Core.Original;

namespace Netstorm.Core.Tests; // 운반체 정기의 독립 원본 관측을 재생한다.

/// <summary>실제 원본의 호출 순서·반환 비트와 여섯 물리 슬롯을 대조한다.</summary>
public sealed class CarrierRegularTests
{
    /// <summary>한 입력의 같은 실제 풀과 원본 하위 호출 경계다.</summary>
    private sealed class Scene
    {
        /// <summary>원본에서 관측한 물리 슬롯 번호다.</summary>
        private static readonly int[] Watch = [0, 50, 80, 81, 90, 91];
        /// <summary>부모와 내용물이 공유하는 실제 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, true);
        /// <summary>현재 내용물 타입 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>독립 원본의 현재 입력이다.</summary>
        public uint[] Row = [];
        /// <summary>호출 순서와 인자를 보관한다.</summary>
        public readonly List<string> Trace = [];
        /// <summary>생성 경계에서 발급할 다음 물리 번호다.</summary>
        private int _created;
        /// <summary>현재 같은 슬롯의 가변 물리를 빌린다.</summary>
        private Span<byte> Raw(int sid) => Pool.PhysicalMemory.Span.Slice(sid * RawSidPool.Stride, RawSidPool.Stride);
        /// <summary>실제 선택된 하위 호출을 원본 형식으로 기록한다.</summary>
        private void Event(string name, params uint[] values) => Trace.Add(name + string.Concat(values.Select(v => ":" + v)));
        /// <summary>관측 슬롯과 타입을 입력으로 독립 초기화한다.</summary>
        public void Prepare(uint[] row)
        {
            Row = row; Trace.Clear(); _created = 0;
            // 관측하지 않은 바이트도 a5로 채워 부분 쓰기 폭을 대조한다.
            foreach (int sid in Watch) Raw(sid).Fill(0xa5);
            BinaryPrimitives.WriteUInt16LittleEndian(Raw(0)[18..], 102);
            Span<byte> parent = Raw(50); BinaryPrimitives.WriteUInt32LittleEndian(parent, 0x20000800); parent[10] = 158; parent[34] = 1; parent[35] = 0;
            uint[][] points = [[0x41280000, 0x41a20000], [0x7fc01234, 0xc1200000], [0x7f800000, 0x437fe666], [0xc0a00000, 0x7fc01234]];
            BinaryPrimitives.WriteUInt32LittleEndian(parent[14..], points[row[7]][0]); BinaryPrimitives.WriteUInt32LittleEndian(parent[18..], points[row[7]][1]);
            // 두 내용물의 워드와 타입만 원본 입력대로 쓴다.
            for (int index = 0; index < 2; index++)
            {
                Span<byte> raw = Raw(80 + index); raw[10] = 3;
                BinaryPrimitives.WriteUInt16LittleEndian(raw[18..], (ushort)(100 + index));
                BinaryPrimitives.WriteUInt16LittleEndian(raw[12..], index == 0 ? (ushort)0xa123 : (ushort)0x8001);
            }
            // 생성 결과 타입을 바꾸는 경계까지 현재 표를 준비한다.
            for (int kind = 100; kind < 104; kind++) Types[kind].Flags2 = row[kind == 100 ? 4 : 5];
        }
        /// <summary>원본과 같은 외부 경계만 제공하고 제품 본체가 분기하도록 둔다.</summary>
        public CarrierRegularHooks Hooks() => new()
        {
            Find = (parent, mask, kind, index) => { Event("F", (uint)parent, mask, kind, index); if (Row[13] == 5) Raw(50)[35] = 17; return mask == 0x20 && (Row[3] & 1) != 0 ? 80 : mask == 1 && (Row[3] & 2) != 0 ? 81 : 0; },
            Create = (kind, flags) => { int sid = 90 + _created++; Event("C", kind, flags, (uint)sid); Span<byte> raw = Raw(sid); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x20000900); raw[10] = (byte)(kind + (Row[13] == 1 ? 2u : 0u)); raw[11] = 4; if (Row[13] == 1) Raw(50)[35] = 5; return sid; },
            SetWord = (sid, value) => { Event("W", (uint)sid, value); BinaryPrimitives.WriteUInt16LittleEndian(Raw(sid)[12..], (ushort)value); if (Row[13] == 2) Raw(50)[34] = 7; },
            SetOwner = (sid, owner) => { Event("O", (uint)sid, owner); Raw(sid)[34] = (byte)owner; if (Row[13] == 3) { BinaryPrimitives.WriteSingleLittleEndian(Raw(50)[14..], 30.5f); BinaryPrimitives.WriteSingleLittleEndian(Raw(50)[18..], 40.75f); BinaryPrimitives.WriteUInt32LittleEndian(Raw(sid), 0x20000a00); } },
            Pop = (sid, x, y, flags) => { Event(BinaryPrimitives.ReadUInt32LittleEndian(Raw(sid)) == 0x20000a00 ? "X" : "P", (uint)sid, BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), flags); BinaryPrimitives.WriteSingleLittleEndian(Raw(sid)[14..], x); BinaryPrimitives.WriteSingleLittleEndian(Raw(sid)[18..], y); if (Row[13] == 4) Types[101].Flags2 = 0; },
            AllocateTimer = () => { Event("A", 24); return Row[8] != 0; },
            ConstructTimer = (sid, value) => Event("T", (uint)sid, BitConverter.SingleToUInt32Bits(value)),
            Refresh = sid => { Event("R", (uint)sid); if (Row[13] == 6) Raw(50)[40] = 0x12; },
            NeedsEscape = (x, y) => { Event("E", BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y)); return Row[10] != 0; },
            MovementType = type => { Event("M", type, 0, 0); return Row[11]; },
            HasPath = (sid, type) => { Event("H", (uint)sid, type); return Row[12] != 0; },
            Escape = (sid, delay, code) => Event("V", (uint)sid, BitConverter.SingleToUInt32Bits(delay), code),
            DefaultFrame = type => unchecked((int)type - 93), CastTime = _ => unchecked((int)Row[6]),
            Damageable = (sid, code, count, value) => { Event("D", (uint)sid, code, count, BitConverter.SingleToUInt32Bits(value)); if (Row[13] == 7) Raw(50)[40] = 0x33; return BitConverter.UInt32BitsToSingle(Row[14]); },
            Falling = (sid, count) => { Event("B", (uint)sid, count); if (Row[13] == 7) Raw(50)[40] = 0x33; return BitConverter.UInt32BitsToSingle(Row[15]); }
        };
        /// <summary>여섯 슬롯을 원본 관측 순서의 16진 문자열로 돌려준다.</summary>
        public string Image() => string.Concat(Watch.Select(sid => Convert.ToHexString(Pool.Slot(sid)))).ToLowerInvariant();
    }

    /// <summary>독립 원본 837행의 효과·반환·물리 바이트를 그대로 대조한다.</summary>
    [Fact]
    public void MatchesIndependentNativeRows()
    {
        var scene = new Scene(); int count = 0;
        // 기대값은 원본 출력 열에서만 읽고 제품 로직으로 생성하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "carrier-regular-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] fields = line.Split('\t'); uint[] row = fields[0].Split(',').Select(uint.Parse).ToArray(); scene.Prepare(row);
            var logic = new RawCarrierRegular(scene.Pool, scene.Types, () => row[9] != 0, scene.Hooks());
            float result = logic.Handle(50, row[0], row[1], BitConverter.UInt32BitsToSingle(row[2]));
            Assert.Equal(uint.Parse(fields[1]), BitConverter.SingleToUInt32Bits(result));
            Assert.Equal(fields[2], scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace));
            Assert.Equal(fields[3], scene.Image()); count++;
        }
        Assert.Equal(837, count);
    }

    /// <summary>직접 본체를 갖는 여섯 가상 표만 원본 83표와 비교한다.</summary>
    [Fact]
    public void HandlesOnlyNativeCarrierVtables()
    {
        var scene = new Scene(); var logic = new RawCarrierRegular(scene.Pool, scene.Types, () => false, new()); int count = 0;
        // 보호 PE 표를 현재 슬롯에 넣어 제품 분배와 대조한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "carrier-regular-vtables.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] fields = line.Split('\t');
            BinaryPrimitives.WriteUInt32LittleEndian(scene.Pool.PhysicalMemory.Span.Slice(50 * RawSidPool.Stride), uint.Parse(fields[0]));
            Assert.Equal(uint.Parse(fields[1]) == 0x42a750, logic.Handles(50)); count++;
        }
        Assert.Equal(83, count);
    }
}
