using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 기존 직접 Deck582행을 제외한 원문 보상/변환668행과 선택 경계를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>같은 원문1250입력 중 보상/변환의 모든 반환·효과·난수·물리 슬롯을 검사한다.</summary>
public sealed class RawGemRewardTests
{
    /// <summary>지정 폭의 원문 WORD/DWORD만 기록한다.</summary>
    private static void Put(Span<byte> raw, int offset, uint value, int width = 4)
    {
        if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[offset..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
    }
    /// <summary>기대값과 별개인 원문14DWORD·현재 TYPE/슬롯/제외 목록과 외부 효과 입력이다.</summary>
    private sealed class Scene
    {
        /// <summary>원문이 보존한 두50BYTE 슬롯을 포함하는 실제 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>현재188TYPE의 genus/수준 입력이다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>기대값이 아닌 원본 입력14DWORD다.</summary>
        public uint[] Row { get; }
        /// <summary>현재 원문 난수 상태다.</summary>
        public GameRandom Random { get; }
        /// <summary>현재 수준 진단 뒤 바뀔 수 있는 원문 전역이다.</summary>
        public GemRewardState State { get; } = new();
        /// <summary>활성 BYTE 항목이 있는 실제 제외 목록이다.</summary>
        public RawPostPopList Excluded { get; } = new();
        /// <summary>정상 복귀 재진입의 같은 임시 Deck 예약이다.</summary>
        private Memory<byte> _currentDeck;
        /// <summary>원문에 선언된 실제 외부 호출 순서다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>기대 결과를 계산하지 않고 같은 수준/genus·제외 항목·두 슬롯 입력만 설치한다.</summary>
        public Scene(string input)
        {
            Row = input.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(14, Row.Length); Assert.NotEqual(2u, Row[0]); Random = new(Row[3]); State.TypeCount = Row[1] == 5 ? 73 : 188; List<uint> excluded = []; int[] levels = [0, 1, 2, 3, 98, 99];
            // 원문 여섯 TYPE의 선언된 입력만 구성한다.
            for (int index = 0; index < levels.Length; index++) { Types[70 + index].Flags2 = Row[1] == 1 ? 0u : 0x100u; Types[70 + index].Level = levels[index]; if ((Row[2] & (1u << index)) != 0) excluded.Add((uint)(70 + index)); }
            if ((Row[2] & 64) != 0) excluded.Add(0); Excluded.Entries = excluded.ToArray(); Excluded.Count = (uint)excluded.Count;
            if (Row[1] == 2) Types[70].Level = -1; if (Row[1] == 3) { Types[0].Flags2 = 0x100; Types[0].Level = 3; } if (Row[1] == 4) Types[70].Flags2 = 0x2100;
            // 전체50BYTE를 원문 미정 입력으로 채우고 의미 있는 원문 필드만 쓴다.
            foreach (int sid in new[] { 50, 61 }) { Span<byte> raw = Pool.RawSlot(sid); raw.Fill(0xa5); Put(raw, 0, 0x12200000); raw[10] = (byte)(sid == 50 ? Row[7] : 70); raw[11] = (byte)(sid == 50 ? Row[8] : 0); Put(raw, 12, Row[6], 2); Put(raw, 14, BitConverter.SingleToUInt32Bits(98)); Put(raw, 18, BitConverter.SingleToUInt32Bits(122)); }
        }
        /// <summary>외부 경계의 unsigned DWORD 비트와 순서를 기록한다.</summary>
        private void Event(string name, params uint[] values) => Trace.Add(name + string.Concat(values.Select(value => ":" + value)));
        /// <summary>원문에 선언된 정상 복귀 진단의 명시 재진입만 실행한다.</summary>
        private void Assertion(uint line)
        {
            Event("I", line); if (Row[9] == 1 && line == 0xf6) { State.TypeCount = 72; Types[71].Level = 3; } if (Row[9] == 6 && line == 0x10a) { Pool.RawSlot(50)[10] = 112; Put(Pool.RawSlot(50), 12, 70, 2); }
        }
        /// <summary>실제 계산을 대신하지 않고 원문 시각/진단·생성/Pop/삭제 입력만 공급한다.</summary>
        public GemRewardHooks Hooks() => new()
        {
            Fill = raw => { raw.Span.Fill(0xa5); _currentDeck = raw; }, Assertion = Assertion,
            DeckAssertion = _ => throw new InvalidOperationException("보상 원문에서 미선택 항목 진단"),
            Deck = new()
            {
                WallSeconds = () => { Event("W", Row[4], Row[5]); if (Row[9] == 3) _currentDeck.Span[2] = 0; return BitConverter.UInt64BitsToDouble(Row[4] | ((ulong)Row[5] << 32)); },
                Assertion = Assertion, IsProduct = type => type is >= 70 and <= 73,
                Mismatch = (stored, sum) => { Event("M", stored, sum); if (Row[9] == 2) { Put(_currentDeck.Span, 0x14c, 0); Put(_currentDeck.Span, 0x150, 999); } },
            },
            Create = (type, flags) => { Event("C", type, flags); Pool.RawSlot(61)[10] = (byte)type; if (Row[9] == 4) { Put(Pool.RawSlot(50), 14, BitConverter.SingleToUInt32Bits(101.5f)); Put(Pool.RawSlot(50), 18, BitConverter.SingleToUInt32Bits(-4.25f)); } return 61; },
            Pop = (sid, x, y, flags) => { Event("P", (uint)sid, BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), flags); if (Row[9] == 5) Put(Pool.RawSlot(50), 0, 0x12200100); },
            Destroy = (sid, flags) => { Event(BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) == 0x12200000 ? "D" : "E", (uint)sid, flags); Pool.RawSlot(sid)[11] = 1; },
        };
    }
    /// <summary>보상/변환668입력의 원문 결과와 두 x87 정밀도를 대조해 기존 직접582행과1250행을 완성한다.</summary>
    [Fact]
    public void OriginalRewardAndReveal668MatchBothPrecisions()
    {
        int count = 0, faults = 0;
        // 같은 단일 fixture의 보상/변환 행만 소비하며 기존 직접 Deck 검사를 반복하지 않는다.
        foreach (string[] fields in X86Fixture.Read("gem-reward"))
        {
            if (fields[0].StartsWith("2,", StringComparison.Ordinal)) continue; Assert.Equal(15, fields.Length); var scene = new Scene(fields[0]); var body = new RawGemReward(scene.Pool, scene.Types, scene.Random, scene.Excluded, scene.State, scene.Hooks()); Assert.Same(scene.Pool, body.Pool); string result;
            try { result = (scene.Row[0] == 0 ? body.Choose() : (uint)body.Reveal(50)).ToString(); }
            catch (ArgumentOutOfRangeException) { Assert.Equal(1u, scene.Row[0]); Assert.Equal(65535u, scene.Row[6]); result = "fault"; faults++; }
            Assert.Equal(fields[1], result); Assert.Equal(fields[2], scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace)); Assert.Equal(X86Fixture.UInt(fields[3]), scene.Random.State()); Assert.Equal(fields[5], Convert.ToHexStringLower(scene.Pool.Slot(50)) + "," + Convert.ToHexStringLower(scene.Pool.Slot(61))); Assert.Equal("1431655765", fields[6]); Assert.Equal(X86Fixture.UInt(fields[7]), (uint)scene.State.TypeCount);
            // 원문 모든 관측 열은 두 정밀도에서 동일해야 한다.
            for (int column = 1; column <= 7; column++) Assert.Equal(fields[column], fields[column + 7]); count++;
        }
        Assert.Equal(668, count); Assert.Equal(32, faults);
    }
    /// <summary>유효 QA는99수준/제외 상태에서도 추첨 없이 사용하고 실제 생성 뒤 좌표/가상 삭제를 재조회한다.</summary>
    [Fact]
    public void ValidQaSkipsDrawAndRereadsPositionAfterCreate()
    {
        var pool = new RawSidPool(24000); var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[70].Flags2 = 0x100; types[70].Level = 99; pool.RawSlot(50).Clear(); pool.RawSlot(50)[10] = 112; pool.RawSlot(50)[11] = 2; Put(pool.RawSlot(50), 12, 70, 2); var random = new GameRandom(123); List<string> trace = [];
        var body = new RawGemReward(pool, types, random, new() { Entries = [70], Count = 1 }, new(), new()
        {
            Create = (type, flags) => { Assert.Equal(70u, type); Assert.Equal(0u, flags); Put(pool.RawSlot(50), 14, BitConverter.SingleToUInt32Bits(99.5f)); Put(pool.RawSlot(50), 18, BitConverter.SingleToUInt32Bits(-2.25f)); trace.Add("create"); return 61; },
            Pop = (sid, x, y, flags) => { Assert.Equal(61, sid); Assert.Equal(99.5f, x); Assert.Equal(-2.25f, y); Assert.Equal(0u, flags); trace.Add("pop"); }, Destroy = (sid, flags) => { Assert.Equal(50, sid); Assert.Equal(0u, flags); trace.Add("destroy"); },
        });
        Assert.Equal(61, body.Reveal(50)); Assert.Equal(new[] { "create", "pop", "destroy" }, trace); Assert.Equal(123u, random.State());
    }
    /// <summary>제외 저장 항목은 낮은BYTE이며 다음 추첨은 같은 현재 목록의 변경을 다시 읽는다.</summary>
    [Fact]
    public void ExcludedByteEntriesAndCurrentListAreUsedWithoutSnapshot()
    {
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[70].Flags2 = types[71].Flags2 = 0x100; types[70].Level = 0; types[71].Level = 1; var excluded = new RawPostPopList { Entries = [0x1000046], Count = 1 };
        var body = new RawGemReward(new(24000), types, new(1), excluded, new(), new() { Fill = raw => raw.Span.Clear(), Deck = new() { WallSeconds = () => 0 } });
        Assert.Equal(71u, body.Choose(0xffffffff)); excluded.Entries[0] = 0x1000047; Assert.Equal(70u, body.Choose(0));
    }
}
