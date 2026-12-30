using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 다이스 내용물 통지의 원본 PE 관측과 현재 상태 변경 경계를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>두 판본의 제단 조회·원시 필드·선택 음성 요청을 검증한다.</summary>
public sealed class RawDaisContentNoticeTests
{
    /// <summary>1,444개 원본 관측의 슬롯 바이트와 공간 장치 요청을 비교한다.</summary>
    [Fact]
    public void MatchesNativeRows()
    {
        int checkedRows = 0;
        // 각 행은 이전 관측과 독립된 풀과 해시에서 실행한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "daiscontentnotice-x86.tsv")))
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
            string[] row = line.Split('\t');
            using JsonDocument json = JsonDocument.Parse(row[1]); JsonElement input = json.RootElement;
            // JSON 입력에서 지정 키의 부호 없는 정수를 읽는다.
            uint Number(string key) => input.GetProperty(key).GetUInt32();
            bool patch = row[0] == "originals"; var edition = patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            var pool = new RawSidPool(24000, false, edition: edition); var hash = new RawSquidHash();
            int count = patch ? 188 : 171;
            OriginalTypeRecord[] types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray();
            RiftTypeFrames[] frames = Enumerable.Range(0, count).Select(_ => new RiftTypeFrames([])).ToArray();
            // 원본 입력의 할당 슬롯과 해시 삽입 순서를 유지한다.
            for (int sid = 5; sid <= 11; sid++) { Assert.Equal(sid, pool.Allocate(SidAllocation.Client)); pool.RawSlot(sid).Clear(); }
            // 타입과 고정 좌표를 가진 객체를 슬롯에 만든다.
            void Insert(int sid, byte type)
            {
                Span<byte> raw = pool.RawSlot(sid);
                BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = type;
                BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 40.75f); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 41.25f);
                ref ushort head = ref hash.Bucket(1, 40.75f, 41.25f);
                BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)sid;
                raw[patch ? 33 : 31] = 1; raw[patch ? 34 : 32] = 1;
            }
            Insert(5, 165); Insert(6, 158); Insert(7, 164);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5), patch ? 0x00507950u : 0x00504090u);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(7), patch ? 0x005076b8u : 0x00504200u);
            if (patch) { BinaryPrimitives.WriteInt32LittleEndian(pool.RawSlot(5)[36..], 14); BinaryPrimitives.WriteInt32LittleEndian(pool.RawSlot(7)[36..], 13); }
            else { pool.RawSlot(5)[34] = 14; pool.RawSlot(7)[34] = 13; }
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(7)[12..], 2);
            pool.RawSlot(5)[patch ? 34 : 32] = (byte)Number("owner");
            types[165].FootX = types[165].FootY = 3; types[164].FootX = types[164].FootY = 1; types[158].FootX = types[158].FootY = 1;
            if (Number("exists") == 0) hash.Bucket(1, 40.75f, 41.25f) = BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(7)[4..]);
            BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(10), 0x11010000); pool.RawSlot(10)[10] = 6;
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[12..], (ushort)Number("word"));
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[18..], (ushort)Number("kind"));
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[20..], 36);
            string pattern = new string('A', (int)Number("first")) + new string('O', 4) + new string('P', 8);
            frames[164] = new RiftTypeFrames(pattern.Select((side, i) => new RiftFrameCode((byte)side, (byte)'P', (byte)(i + 1), 0)).ToList());
            OriginalTypeRecord[] baseTypes = patch ? types : Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            var native = new RawPostPop(pool, baseTypes, new RawPostPopState());
            var rune = new RawRunePostPop(pool, hash, types, new RunePostPopState(), native, new()
            {
                ReserveRegular = () => throw new InvalidOperationException("통지는 룬 예약을 실행하지 않는다"),
                AddRegular = (_, _, _) => throw new InvalidOperationException("통지는 룬 예약을 부착하지 않는다"),
                StartConstruction = (_, _) => throw new InvalidOperationException("통지는 룬 건설을 실행하지 않는다"),
            });
            var effects = new List<string>();
            var notice = new RawDaisContentNotice(pool, frames, 99, new()
            {
                PriestType = () => 158, LocalOwner = () => Number("local"), BridgeType = () => 82,
                FindAltar = sid => rune.AltarAt((ushort)sid),
                Unpop = (sid, flags) => effects.Add($"unpop:{sid},{flags}"),
                Repop = (sid, flags) => effects.Add($"repop:{sid},{flags}"),
                StopVoice = (cue, a, b) => effects.Add($"V:{cue},{a},{b}"),
                NotifySurface = _ => throw new InvalidOperationException("통지 입력은 다리 타입이 아니다"),
            });
            notice.Notice(5, 10, Number("reason"));
            Assert.Equal(row[2], effects.Count == 0 ? "-" : string.Join(';', effects));
            string[] expected = row[3].Split(';');
            // 원본 가상표 주소를 제외한 각 관측 슬롯 바이트를 모두 비교한다.
            foreach ((int sid, int index) in new[] { (5, 0), (7, 1), (10, 2) })
            {
                string actual = Convert.ToHexString(pool.Slot(sid)).ToLowerInvariant();
                Assert.Equal(expected[index][8..], actual.Substring(8, expected[index].Length - 8));
            }
            checkedRows++;
        }
        Assert.Equal(1444, checkedRows);
    }

    /// <summary>제거 통지는 사제 종류나 제단 장치를 조회하지 않는다.</summary>
    [Fact]
    public void RemovalSkipsFormAndSelectedDevices()
    {
        var pool = new RawSidPool(24000, false);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5), 0x00507950u);
        RiftTypeFrames[] frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        var notice = new RawDaisContentNotice(pool, frames, 99, new());
        notice.Notice(5, 65535, 2);
    }

    /// <summary>Unpop 뒤 제단 TYPE·내용물 WORD와 Repop 뒤 현재 owner를 다시 읽는다.</summary>
    [Fact]
    public void ReadsCurrentFieldsAfterEffects()
    {
        var pool = new RawSidPool(24000, false);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(5), 0x00507950u);
        BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[18..], 158);
        RiftTypeFrames[] frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        frames[165] = new RiftTypeFrames("AAAO".Select((side, index) => new RiftFrameCode((byte)side, (byte)'P', (byte)(index + 1), 0)).ToList());
        var calls = new List<string>();
        var hooks = new DaisContentNoticeHooks
        {
            PriestType = () => 158, LocalOwner = () => 2, BridgeType = () => 165, FindAltar = _ => 7,
            Unpop = (_, _) =>
            {
                calls.Add("unpop"); pool.RawSlot(7)[10] = 165;
                BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[12..], 0x1234);
            },
            NotifySurface = _ => calls.Add("surface"),
            Repop = (_, _) => { calls.Add("repop"); pool.RawSlot(5)[34] = 2; },
            StopVoice = (_, _, _) => calls.Add("voice"),
        };
        var notice = new RawDaisContentNotice(pool, frames, 99, hooks);
        hooks.Unpop = (_, _) => throw new InvalidOperationException("외부 장치 교체");
        notice.Notice(5, 10, 1);
        Assert.Equal(new[] { "unpop", "surface", "repop", "voice" }, calls);
        Assert.Equal(3, BinaryPrimitives.ReadInt32LittleEndian(pool.Slot(7)[36..]));
        Assert.Equal(0x34, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(7)[12..]));
    }
}
