using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Assets;
using Netstorm.Core.Original;

// 실제 사제 코드표와 독립 원본 관측으로 604 처리의 순서와 바이트를 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>사제 604의 프레임·사건·음향 경계를 검증한다.</summary>
public sealed class RawPriestRitualFrameTests
{
    /// <summary>보호된 패치 자료에서 사제 코드표를 읽기 전용으로 얻는다.</summary>
    private static RiftTypeFrames PriestFrames()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        // 원본 자료가 위치한 저장소 루트를 찾으며 원본 파일을 수정하지 않는다.
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md"))) directory = directory.Parent;
        Assert.NotNull(directory);
        var files = GameFileSystem.Open(Path.Combine(directory!.FullName, "originals"));
        string name = RiftTypeLoadOrder.Get(OriginalEdition.Patch1078)[158 - 70];
        byte[] data = files.ReadAllBytes("d/" + name + ".type");
        return RiftTypeDefinition.Parse(OriginalText.DecodeWindows1252(data)).FrameTable();
    }

    /// <summary>패치 원본의 1050행에서 반환 비트·효과 순서·전체 슬롯을 대조한다.</summary>
    [Fact]
    public void MatchesNativeFrameAndMutationRows()
    {
        RiftTypeFrames original = PriestFrames();
        var pool = new RawSidPool(24000, false, edition: OriginalEdition.Patch1078);
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        int count = 0;
        Span<byte> resultBytes = stackalloc byte[4];
        // 원본에서 관측한 현재 프레임과 훅 변경 입력을 각각 재생한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "priest-ritual-frame-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] row = line.Split('\t');
            Assert.Equal(4, row.Length);
            uint[] input = row[0].Split(',').Select(value => uint.Parse(value, CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(5, input.Length);
            RiftTypeFrames table = input[0] == 0 ? original : new RiftTypeFrames([new((byte)input[2], (byte)'P', 1, 0)]);
            frames[158] = table; frames[133] = table;
            Span<byte> raw = pool.RawSlot(50);
            raw.Fill(0xa5); raw[10] = 158;
            BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], 0x41a40000);
            BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], 0x41ac0000);
            BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], input[1]);
            var trace = new List<string>();
            var body = new RawPriestRitualFrame(pool, frames, new()
            {
                SetFrame = (sid, frame, flags) =>
                {
                    trace.Add($"F:{sid}:{unchecked((uint)frame)}:{flags}");
                    BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(sid)[36..], unchecked((uint)frame));
                },
                EventExists = (sid, ev) =>
                {
                    trace.Add($"E:{sid}:{ev}");
                    if (input[4] == 1)
                    {
                        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(sid)[14..], 0x41b20000);
                        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(sid)[18..], 0xc18c0000);
                        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(sid)[36..], 99);
                    }
                    return input[3] != 0;
                },
                PlayAt = (x, y, name, flags) =>
                {
                    trace.Add($"S:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}:{name}:{flags}");
                    if (input[4] == 2)
                    {
                        pool.RawSlot(50)[10] = 133;
                        BinaryPrimitives.WriteUInt32LittleEndian(pool.RawSlot(50)[36..], 77);
                    }
                },
            });
            float result = body.Tick(50);
            BinaryPrimitives.WriteSingleLittleEndian(resultBytes, result);
            Assert.Equal(row[1], Convert.ToHexString(resultBytes).ToLowerInvariant());
            Assert.Equal(row[2], trace.Count == 0 ? "-" : string.Join(';', trace));
            Assert.Equal(row[3], Convert.ToHexString(pool.Slot(50)).ToLowerInvariant());
            count++;
        }
        Assert.Equal(1050, count);
    }

    /// <summary>미관측 CD와 빠진 장치를 거부하고 생성 뒤 외부 훅 교체를 격리한다.</summary>
    [Fact]
    public void RequiresPatchAndSnapshotsHooks()
    {
        var frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        frames[158] = new RiftTypeFrames([new((byte)'K', (byte)'P', 1, 0)]);
        var patch = new RawSidPool(24000, false, edition: OriginalEdition.Patch1078);
        var cd = new RawSidPool(24000, false, edition: OriginalEdition.Cd1072);
        int calls = 0;
        var hooks = new PriestRitualFrameHooks { SetFrame = (_, _, _) => calls++, EventExists = (_, _) => false, PlayAt = (_, _, _, _) => { } };
        Assert.Throws<ArgumentException>(() => new RawPriestRitualFrame(cd, frames, hooks));
        Assert.Throws<ArgumentException>(() => new RawPriestRitualFrame(patch, frames, new()));
        var body = new RawPriestRitualFrame(patch, frames, hooks);
        hooks.SetFrame = (_, _, _) => throw new InvalidOperationException("나중 훅 교체는 기존 본체에 닿지 않는다");
        patch.RawSlot(50).Clear(); patch.RawSlot(50)[10] = 158;
        Assert.Equal(.08f, body.Tick(50));
        Assert.Equal(1, calls);
    }
}
