using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Assets;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 제단 전처리의 두 판본 관측과 선택 장치 경계를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>제단 삭제 전처리가 다이스·룬·공통 부모를 원본 순서로 요청하는지 검사한다.</summary>
public sealed class RawDaisDeletionTests
{
    /// <summary>기존 수명 관측의 제단 전처리 96행을 동일 풀·해시에서 비교한다.</summary>
    [Fact]
    public void AltarPreMatchesNativeRows()
    {
        int checkedRows = 0;
        // 최초 Pop과 다른 삭제 모드는 이 검사에서 선택하지 않는다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "daislifecycle-x86.tsv")))
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
            string[] row = line.Split('\t');
            using JsonDocument json = JsonDocument.Parse(row[1]); JsonElement input = json.RootElement;
            if (input.GetProperty("mode").GetString() != "apre") continue;
            // JSON 입력에서 지정 키의 부호 없는 정수를 읽는다.
            uint Number(string key) => input.GetProperty(key).GetUInt32();
            bool patch = row[0] == "originals"; var edition = patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            var pool = new RawSidPool(24000, false, edition: edition); var hash = new RawSquidHash();
            int count = patch ? 188 : 171;
            OriginalTypeRecord[] types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray();
            types[165].FootX = types[165].FootY = 3;
            types[164].FootX = types[164].FootY = 1;
            types[158].FootX = types[158].FootY = 1; types[158].Flags2 = 0x210000;
            IReadOnlyList<FrameCode>[] frames = Enumerable.Range(0, count).Select(_ => (IReadOnlyList<FrameCode>)new List<FrameCode>()).ToArray();
            byte[] spots = new byte[65536];
            // 실제 슬롯을 원본 입력처럼 할당하고 Dais→사제→제단을 같은 버킷에 넣는다.
            for (int sid = 5; sid <= 11; sid++) { Assert.Equal(sid, pool.Allocate(SidAllocation.Client)); pool.RawSlot(sid).Clear(); }
            // 타입과 고정 좌표를 가진 객체를 슬롯에 만든다.
            void Insert(int sid, byte type)
            {
                Span<byte> raw = pool.RawSlot(sid);
                BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = type;
                BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 40.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 41.25f);
                ref ushort head = ref hash.Bucket(1, 40.75f, 41.25f);
                BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)sid;
            }
            Insert(5, 165); Insert(6, 158); Insert(7, 164);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5), patch ? 0x00507950u : 0x00504090u);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7), patch ? 0x005076b8u : 0x00504200u);
            if (patch) { BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5)[36..], Number("frame")); BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7)[36..], 3); }
            else { pool.RawSlot(5)[34] = (byte)Number("frame"); pool.RawSlot(7)[34] = 3; }
            // 세 객체의 크기/owner와 제단의 원래 owner를 원본과 같이 지정한다.
            foreach (int sid in new[] { 5, 6, 7 }) { pool.RawSlot(sid)[patch ? 33 : 31] = 1; pool.RawSlot(sid)[patch ? 34 : 32] = 1; }
            pool.RawSlot(5)[patch ? 34 : 32] = (byte)Number("owner");
            pool.RawSlot(5)[11] = Number("dead") != 0 ? (byte)2 : (byte)0;
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(7)[12..], 2);
            Insert(9, 166); pool.RawSlot(9)[patch ? 40 : 35] = (byte)Number("runeExtra");
            var footprint = new RawSquidNeighbors(pool, hash, spots, types, frames);
            var effects = new List<string>();
            var body = new RawDaisDeletion(pool, hash, types, footprint, new()
            {
                FindDais = altar =>
                {
                    ReadOnlySpan<byte> raw = pool.Slot(altar);
                    int x = (int)BinaryPrimitives.ReadSingleLittleEndian(raw[14..]);
                    int y = (int)BinaryPrimitives.ReadSingleLittleEndian(raw[18..]);
                    var finder = new RawSquidFinder(pool, hash, types);
                    // 다이스 typed 검색의 첫 후보와 일반 버킷 순서를 그대로 사용한다.
                    for (int current = finder.Begin(new(x, y, x, y), 1); current != 0; current = finder.Next())
                        if (pool.Slot(current)[10] == 165) return current;
                    return 0;
                },
                RuneType = () => 166, Boss = () => Number("boss") != 0,
                Destroy = (sid, flags) => effects.Add($"destroy:{sid},{flags}"),
                Pre = (sid, flags) => effects.Add($"B:{sid},{flags}"),
            });
            body.AltarPre(7, Number("flags"));
            Assert.Equal(row[2], string.Join(';', effects));
            string[] expected = row[3].Split(';');
            // 원본 가상표 DWORD를 제외한 각 경계 슬롯 바이트를 비교한다.
            foreach ((int sid, int index) in new[] { (5, 0), (7, 1), (8, 2), (9, 3) })
            {
                string actual = Convert.ToHexString(pool.Slot(sid)).ToLowerInvariant();
                Assert.Equal(expected[index][8..], actual.Substring(8, expected[index].Length - 8));
            }
            checkedRows++;
        }
        Assert.Equal(96, checkedRows);
    }

    /// <summary>다이스 삭제 뒤 현재 룬 TYPE을 읽으며 룬 삭제 실패의 선행 효과를 보존한다.</summary>
    [Fact]
    public void AltarPreUsesCurrentRuneAfterDaisDeletion()
    {
        var pool = new RawSidPool(24000, false); var hash = new RawSquidHash();
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[164].FootX = types[164].FootY = 1; types[167].FootX = types[167].FootY = 1;
        var frames = Enumerable.Range(0, 188).Select(_ => (IReadOnlyList<FrameCode>)new List<FrameCode>()).ToArray();
        // 제단과 추상 룬을 동일한 현재 해시에 넣는다.
        foreach (int sid in new[] { 5, 6, 7 }) Assert.Equal(sid, pool.Allocate(SidAllocation.Client));
        pool.RawSlot(5).Clear(); pool.RawSlot(6).Clear(); pool.RawSlot(7).Clear();
        pool.RawSlot(5)[10] = 165; pool.RawSlot(6)[10] = 164; pool.RawSlot(7)[10] = 167; pool.RawSlot(7)[40] = 1;
        // 버킷과 발자국 좌표를 명시 입력한다.
        foreach (int sid in new[] { 6, 7 })
        {
            BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(sid)[14..], 40.75f);
            BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(sid)[18..], 41.25f);
        }
        hash.Bucket(1, 40.75f, 41.25f) = 7;
        uint rune = 166; var calls = new List<string>();
        var body = new RawDaisDeletion(pool, hash, types, new RawSquidNeighbors(pool, hash, new byte[65536], types, frames), new()
        {
            FindDais = _ => 5, Boss = () => false, RuneType = () => rune,
            Destroy = (sid, _) =>
            {
                calls.Add($"destroy:{sid}");
                if (sid == 5) rune = 167;
                else throw new InvalidOperationException("룬 삭제 중단");
            },
            Pre = (_, _) => calls.Add("pre"),
        });
        Assert.Throws<InvalidOperationException>(() => body.AltarPre(6, 0));
        Assert.Equal(new[] { "destroy:5", "destroy:7" }, calls);
    }
}
