using System.Buffers.Binary;
using System.Text.Json;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 사제 해방의 원본 효과와 현재 상태를 다시 읽는 순서를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>두 판본의 사제 해방 본체를 독립 장치와 같은 풀로 검증한다.</summary>
public sealed class RawAltarPriestReleaseTests
{
    /// <summary>원본 관측에서 사제 해방 16행의 장치 효과와 생성 바이트를 비교한다.</summary>
    [Fact]
    public void MatchesNativeFreeRows()
    {
        int count = 0;
        // 원본 fixture의 해방 외 사건은 다른 몸체의 검사 범위다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "altarsacrifice-x86.tsv")))
        {
            if (string.IsNullOrWhiteSpace(line) || line[0] == '#') continue;
            string[] row = line.Split('\t');
            using JsonDocument document = JsonDocument.Parse(row[1]); JsonElement input = document.RootElement;
            if (input.GetProperty("mode").GetString() != "free") continue;
            bool patch = row[0] == "originals";
            var pool = new RawSidPool(24000, false, edition: patch ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072);
            // 원본과 동일한 슬롯을 미리 확보하고 포획 WORD를 구성한다.
            for (int sid = 5; sid <= 11; sid++) { Assert.Equal(sid, pool.Allocate(SidAllocation.Client)); pool.RawSlot(sid).Clear(); }
            pool.RawSlot(5)[patch ? 34 : 32] = input.GetProperty("owner").GetByte();
            BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[12..], input.GetProperty("oldOwner").GetUInt16());
            uint captured = input.GetProperty("captured").GetUInt32();
            var effects = new List<string>();
            var hooks = new AltarPriestReleaseHooks
            {
                FindAltar = _ => 7, Boss = () => true, CapturedPriest = _ => captured != 0 ? 10 : 0,
                PriestType = () => 158, BridgeType = () => 20,
                Create = (type, flags) =>
                {
                    effects.Add($"C:{type},{flags},8");
                    pool.RawSlot(8).Clear(); pool.RawSlot(8)[10] = 158; pool.RawSlot(8)[11] = 4;
                    return 8;
                },
                SetOwner = (sid, owner) => { effects.Add($"owner:{sid},{owner}"); pool.RawSlot(sid)[patch ? 34 : 32] = (byte)owner; },
                Center = _ => [39.25f, 39.75f],
                Pop = (sid, x, y, flags) =>
                {
                    effects.Add($"P:{sid},{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)},{flags}");
                    BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(sid)[14..], x);
                    BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(sid)[18..], y);
                },
                EscapeEffect = (sid, seconds, flags) => effects.Add($"E:{sid},{BitConverter.SingleToUInt32Bits(seconds)},{flags}"),
                Destroy = (sid, flags) => effects.Add($"destroy:{sid},{flags}"),
                PlayGlobal = (name, a, b, c, d, e) => effects.Add($"G:{name},{a},{b},{c},{d},{e}"),
                LocalOwner = () => input.GetProperty("local").GetUInt32(),
                FindStrongOwnedPriest = _ => 0,
            };
            RawAltarPriestRelease.Run(pool, 5, new RawCheckingFlag(), hooks);
            Assert.Equal(row[3], string.Join(';', effects));
            string expected = row[4].Split(';')[3];
            string actual = Convert.ToHexString(pool.Slot(8)).ToLowerInvariant();
            Assert.Equal(expected[8..], actual.Substring(8, expected.Length - 8));
            count++;
        }
        Assert.Equal(16, count);
    }

    /// <summary>진단 복귀 뒤 현재 권한과 두 중심 조회를 사용하며 실패 접두를 보존한다.</summary>
    [Fact]
    public void CurrentStateAndPartialEffectsArePreserved()
    {
        var pool = new RawSidPool(24000, false, edition: OriginalEdition.Patch1078);
        // 필요한 SID 범위를 실제로 확보한다.
        for (int sid = 5; sid <= 10; sid++) Assert.Equal(sid, pool.Allocate(SidAllocation.Client));
        BinaryPrimitives.WriteUInt16LittleEndian(pool.RawSlot(10)[12..], 7);
        pool.RawSlot(8)[10] = 158;
        uint checking = 1; int directions = 0, centers = 0; bool boss = false;
        var flag = new RawCheckingFlag(); flag.Bind(() => checking);
        var calls = new List<string>();
        var hooks = new AltarPriestReleaseHooks
        {
            FindAltar = _ => 7,
            Direction = _ => { directions++; checking = 0; return directions == 1 ? 0 : 11; },
            Assertion = (expression, _, _) => { calls.Add(expression); boss = true; },
            Boss = () => boss, CapturedPriest = _ => 10, PriestType = () => 158, BridgeType = () => 20,
            Create = (_, _) => 8, SetOwner = (_, _) => calls.Add("owner"),
            Center = _ => { centers++; return centers == 1 ? [1f, 2f] : [3f, 4f]; },
            Pop = (_, x, y, _) => calls.Add(FormattableString.Invariant($"pop:{x}:{y}")),
            EscapeEffect = (_, _, _) => calls.Add("escape"),
            Destroy = (_, _) => throw new InvalidOperationException("삭제 중단"),
            PlayGlobal = (_, _, _, _, _, _) => calls.Add("sound"),
            FindStrongOwnedPriest = _ => 0,
        };
        Assert.Throws<InvalidOperationException>(() => RawAltarPriestRelease.Run(pool, 5, flag, hooks));
        Assert.Equal(2, directions); Assert.Equal(2, centers);
        Assert.Equal(new[] { "!altar.isInvisibleFrame() && !altar.isSacrifice()", "owner", "pop:3.5:2", "escape" }, calls);
        Assert.Equal(7, BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(8)[12..]));
    }

    /// <summary>진단 복귀와 음향 뒤의 실제 검색 결과를 사용하며 강한 사제만 중단한다.</summary>
    [Fact]
    public void DiagnosticsReturnAndSoundCanChangePriestLookup()
    {
        var pool = new RawSidPool(24000, false, edition: OriginalEdition.Patch1078);
        var calls = new List<string>(); int priest = 0;
        var hooks = new AltarPriestReleaseHooks
        {
            FindAltar = _ => 0, Boss = () => false, CapturedPriest = _ => 0,
            Assertion = (expression, _, _) => calls.Add(expression),
            PlayGlobal = (_, _, _, _, _, _) => { calls.Add("sound"); priest = 9; },
            FindStrongOwnedPriest = _ => priest,
            StopPriestRitual = sid => calls.Add($"stop:{sid}"),
        };
        RawAltarPriestRelease.Run(pool, 5, new RawCheckingFlag(), hooks);
        Assert.Equal(new[] { "altar.isValid()", "boss", "sound", "stop:9" }, calls);
    }
}
