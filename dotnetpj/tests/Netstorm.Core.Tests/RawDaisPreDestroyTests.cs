using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Assets;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 다이스 삭제 고유 전처리의 두 판본 원본 경계를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>희생 삭제의 제단 조회·사제 중지·제단 삭제·참여 갱신 순서를 검증한다.</summary>
public sealed class RawDaisPreDestroyTests
{
    /// <summary>원본 전처리 중 제단 24 Form이 없는 두 판본 192행을 같은 검색·Host로 비교한다.</summary>
    [Fact]
    public void MatchesNativeRowsWithoutAltarForms()
    {
        int checkedRows = 0;
        // Form 24 이후의 전체 희생 효과는 다른 몸체이므로 이 단위에서는 제외한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "altarsacrifice-x86.tsv")))
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
            string[] row = line.Split('\t');
            using JsonDocument json = JsonDocument.Parse(row[1]); JsonElement input = json.RootElement;
            if (input.GetProperty("mode").GetString() != "pre" || input.GetProperty("forms").GetUInt32() != 0) continue;
            // JSON 입력에서 지정 키의 부호 없는 정수를 읽는다.
            uint Number(string key) => input.GetProperty(key).GetUInt32();
            bool patch = row[0] == "originals"; var edition = patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            var pool = new RawSidPool(24000, false, edition: edition); var hash = new RawSquidHash(); byte[] spots = new byte[65536];
            int count = patch ? 188 : 171;
            OriginalTypeRecord[] types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray();
            RiftTypeFrames[] frames = Enumerable.Range(0, count).Select(_ => new RiftTypeFrames([])).ToArray();
            // 원본의 네 자산 발자국과 사제 방향 코드를 동일하게 준비한다.
            foreach (int type in new[] { 158, 164, 165, 166 }) types[type].FootX = types[type].FootY = type == 165 ? 3 : 1;
            types[158].Flags2 = 0x210000; types[158].MaxHitPoints = 200; types[158].Flags1 = 16;
            string pattern = "AEKLMNOP" + new string('P', 24);
            frames[158] = new RiftTypeFrames(pattern.Select((side, index) => new RiftFrameCode((byte)side, (byte)'P', (byte)(index + 1), 0)).ToList());
            // 같은 SID를 할당하고 실제 Dais→사제→제단 해시 순서를 구성한다.
            for (int sid = 5; sid <= 11; sid++) { Assert.Equal(sid, pool.Allocate(SidAllocation.Client)); pool.RawSlot(sid).Clear(); }
            // 타입과 고정 좌표를 가진 객체를 슬롯에 만든다.
            void Insert(int sid, byte type)
            {
                Span<byte> raw = pool.RawSlot(sid);
                BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = type;
                BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 40.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 41.25f);
                ref ushort head = ref hash.Bucket(1, 40.75f, 41.25f);
                BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)sid;
                raw[patch ? 33 : 31] = 1;
            }
            Insert(5, 165); Insert(6, 158); Insert(7, 164);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5), patch ? 0x00507950u : 0x00504090u);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7), patch ? 0x005076b8u : 0x00504200u);
            if (patch) { BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5)[36..], Number("daisFrame")); BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7)[36..], Number("altarFrame")); }
            else { pool.RawSlot(5)[34] = (byte)Number("daisFrame"); pool.RawSlot(7)[34] = (byte)Number("altarFrame"); }
            pool.RawSlot(5)[patch ? 34 : 32] = (byte)Number("owner"); pool.RawSlot(6)[patch ? 34 : 32] = 1; pool.RawSlot(7)[patch ? 34 : 32] = 1;
            pool.RawSlot(5)[patch ? 40 : 35] = (byte)Number("extra");
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(7)[12..], (ushort)Number("oldOwner"));
            RawSquidHitPoints.Set(pool, 6, 100);
            uint captured = Number("captured");
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(5)[6..], (ushort)(captured != 0 ? 10 : 0));
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(10), 0x11010000); pool.RawSlot(10)[10] = 6;
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[12..], (ushort)Number("oldOwner"));
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[18..], (ushort)captured);
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[20..], 36);
            var footprint = new RawSquidNeighbors(pool, hash, spots, types, new RiftFrameCodeTables(frames));
            OriginalTypeRecord[] baseTypes = patch ? types : Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            baseTypes[158].MaxHitPoints = 200; baseTypes[158].Flags1 = 16;
            var native = new RawPostPop(pool, baseTypes, new RawPostPopState());
            var rune = new RawRunePostPop(pool, hash, types, new RunePostPopState(), native, new()
            {
                ReserveRegular = () => throw new InvalidOperationException("전처리는 룬 예약을 실행하지 않는다"),
                AddRegular = (_, _, _) => throw new InvalidOperationException("전처리는 룬 예약을 부착하지 않는다"),
                StartConstruction = (_, _) => throw new InvalidOperationException("전처리는 룬 건설을 시작하지 않는다"),
            });
            var unpop = new RawUnpop(pool, hash, spots);
            var host = new SquidProcessHost(pool, types, new Kernel(), new RawSquidDestroy(pool, unpop, baseTypes), new SquidProcessState());
            var store = new RawSpStore(new GameRandom(1), () => 1); store.Initialize();
            var reward = new RawSquidReward(pool, baseTypes, new RawPostPopState(), new SquidRewardState(), store);
            var effects = new List<string>();
            var body = new RawDaisPreDestroy(pool, hash, types, footprint, new()
            {
                FindAltar = sid => rune.AltarAt((ushort)sid),
                FinishForms = (sid, altar) => RawDaisFinishForms.Run(pool, host, sid, altar, () => 46, () => 61,
                    _ => throw new InvalidOperationException("빈 제단에는 희생 완료 Form이 없다")),
                FindPriest = sid => RawTempleRitual.FindStrongOwnedPriestIn(pool, hash, types, footprint, reward, 158, sid),
                StopPriest = sid => RawDaisRegular.StopPriestRitualIn(pool, frames, host, sid, (_, _, _) => throw new InvalidOperationException("관측 사제는 초기 프레임이다")),
                AltarType = () => 164,
                Destroy = (sid, flags) => effects.Add($"destroy:{sid},{flags}"),
                RefreshOwner = owner => effects.Add($"R:{owner}"),
                Pre = (sid, flags) => effects.Add($"B:{sid},{flags}"),
            });
            body.PreDestroy(5, 0x400000);
            Assert.Equal(row[3], string.Join(';', effects));
            string[] images = row[4].Split(';');
            // 마지막 Damageable 경계의 다섯 슬롯에서 원본 VT DWORD 이외를 비교한다.
            foreach ((int sid, int index) in new[] { (5, 0), (6, 1), (7, 2), (8, 3), (10, 4) })
            {
                string actual = Convert.ToHexString(pool.Slot(sid)).ToLowerInvariant();
                Assert.Equal(images[index][8..], actual.Substring(8, images[index].Length - 8));
            }
            checkedRows++;
        }
        Assert.Equal(192, checkedRows);
    }

    /// <summary>희생 선택에서 제단을 먼저 조회하며 완료 장치 누락은 그 선행 효과를 보존한다.</summary>
    [Fact]
    public void MissingFinishKeepsAltarLookupPrefix()
    {
        var pool = new RawSidPool(24000, false); var hash = new RawSquidHash();
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var frames = Enumerable.Range(0, 188).Select(_ => (IReadOnlyList<FrameCode>)new List<FrameCode>()).ToArray();
        var calls = new List<string>();
        var body = new RawDaisPreDestroy(pool, hash, types, new RawSquidNeighbors(pool, hash, new byte[65536], types, frames), new()
        {
            FindAltar = _ => { calls.Add("find"); return 7; },
            Pre = (_, _) => calls.Add("pre"),
        });
        Assert.Throws<InvalidOperationException>(() => body.PreDestroy(5, 0x400000));
        Assert.Equal(new[] { "find" }, calls);
    }

    /// <summary>extra 관문은 최초 한 번만 검사하고 선택 효과 뒤 현재 발자국으로 진행한다.</summary>
    [Fact]
    public void ExtraGateIsNotRepeatedAfterEffects()
    {
        var pool = new RawSidPool(24000, false); var hash = new RawSquidHash();
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[165].FootX = types[165].FootY = 3; pool.RawSlot(5)[10] = 165;
        BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(5)[14..], 40);
        BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(5)[18..], 40);
        var frames = Enumerable.Range(0, 188).Select(_ => (IReadOnlyList<FrameCode>)new List<FrameCode>()).ToArray();
        var calls = new List<string>();
        var body = new RawDaisPreDestroy(pool, hash, types, new RawSquidNeighbors(pool, hash, new byte[65536], types, frames), new()
        {
            FindAltar = _ => { calls.Add("find"); pool.RawSlot(5)[40] = 9; return 7; },
            FinishForms = (_, _) => calls.Add("finish"),
            FindPriest = _ => { calls.Add("priest"); return 0; },
            RefreshOwner = owner => calls.Add($"R:{owner}"), Pre = (_, _) => calls.Add("pre"),
        });
        body.PreDestroy(5, 0x400000);
        Assert.Equal(new[] { "find", "finish", "priest", "R:1", "R:2", "R:3", "R:4", "R:5", "R:6", "R:7", "R:8", "pre" }, calls);
        calls.Clear(); body.PreDestroy(5, 0);
        Assert.Equal(new[] { "pre" }, calls);
    }
}
