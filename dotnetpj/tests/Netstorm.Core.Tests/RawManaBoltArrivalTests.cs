using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 PE의 마나 볼트 대상·도착 분기와 효과 순서를 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>독립 입력과 원본 효과 관측을 같은 현재 풀·해시로 재생한다.</summary>
public sealed class RawManaBoltArrivalTests
{
    /// <summary>각 관측의 현재 입력과 동일한 물리 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>볼트와 대상의 실제 공통 풀이다.</summary>
        public readonly RawSidPool Pool = new(32768, true);
        /// <summary>현재 후보가 연결되는 실제 공간 해시다.</summary>
        public readonly RawSquidHash Hash = new();
        /// <summary>현재 후보의 발자국을 제공한다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 제거 TYPE과 예약 간격이다.</summary>
        public readonly ManaBoltArrivalState State = new();
        /// <summary>현재 행의 실제 효과 순서다.</summary>
        public readonly List<string> Events = [];
        /// <summary>현재 행의 확보 성공 입력이다.</summary>
        public bool Reserve;
        /// <summary>기대 결과와 별개로 원문 입력만 설치한다.</summary>
        public void Prepare(string[] row)
        {
            Assert.Equal(8, row.Length); Events.Clear(); Hash.Reset(); Span<byte> bolt = Pool.RawSlot(50), candidate = Pool.RawSlot(60); bolt.Clear(); candidate.Clear();
            BinaryPrimitives.WriteUInt32LittleEndian(bolt[14..], 1101398016); BinaryPrimitives.WriteUInt32LittleEndian(bolt[18..], 1102000947); bolt[34] = 1; Reserve = X86Fixture.UInt(row[3]) != 0;
            if (X86Fixture.UInt(row[4]) == 0) return; candidate[10] = 100; candidate[11] = (byte)X86Fixture.UInt(row[1]); candidate[40] = (byte)X86Fixture.UInt(row[0]); candidate[34] = (byte)X86Fixture.UInt(row[2]);
            BinaryPrimitives.WriteUInt32LittleEndian(candidate[14..], 1101266944); BinaryPrimitives.WriteUInt32LittleEndian(candidate[18..], 1101791232); Types[100].FootX = Types[100].FootY = 1;
            ref ushort head = ref Hash.Bucket(1, BitConverter.UInt32BitsToSingle(1101266944), BitConverter.UInt32BitsToSingle(1101791232)); BinaryPrimitives.WriteUInt16LittleEndian(candidate[4..], head); head = 60;
        }
        /// <summary>원문 음향과 선택된 현재 효과를 같은 사건 문자열로 기록한다.</summary>
        public ManaBoltArrivalHooks Hooks() => new()
        {
            Sound = (x, y, name) => { Assert.Equal("sunCannonRaiseLower5.wav", name); Events.Add($"S:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}"); },
            RemoveProcesses = (sid, type) => Events.Add($"R:{sid}:{type}"), ReserveRegular = () => { Events.Add($"N:{(Reserve ? 1 : 0)}"); return Reserve; },
            AddRegular = (sid, ev, delay) => Events.Add($"A:{ev}:{sid}:{BitConverter.SingleToUInt32Bits(delay)}"), Destroy = (sid, flags) => Events.Add($"K:{sid}:{flags}"),
        };
    }

    /// <summary>101행의 실제 대상과 반환·음향·제거·예약·삭제 순서를 대조한다.</summary>
    [Fact]
    public void MatchesOriginalTargetAndArrivalEvents()
    {
        string[][] rows = X86Fixture.Read("mana-bolt-arrival"); Assert.Equal(101, rows.Length); var scene = new Scene(); var body = new RawManaBoltArrival(scene.Pool, scene.Hash, scene.Types, scene.State, scene.Hooks());
        X86Fixture.CheckRows(rows, row => { scene.Prepare(row); Assert.Equal((int)X86Fixture.UInt(row[5]), body.Target(50)); Assert.Equal(X86Fixture.UInt(row[6]), body.Arrive(50)); Assert.Equal(row[7], string.Join(';', scene.Events)); return true; });
    }

    /// <summary>선행 효과가 바꾼 공유 TYPE과 간격을 각 선택 위치에서 다시 읽는다.</summary>
    [Fact]
    public void ReadsSharedValuesAfterPriorEffectsAndRejectsMissingBoundary()
    {
        var scene = new Scene(); string[] row = X86Fixture.Read("mana-bolt-arrival").First(item => item[3] == "1" && item[5] == "60"); scene.Prepare(row);
        scene.State.CurrentRegularType = new() { Value = 46 }; scene.State.CurrentSharedRegularType = new() { Value = 61 }; scene.State.CurrentDelay = new() { Value = .05f };
        ManaBoltArrivalHooks hooks = scene.Hooks() with
        {
            RemoveProcesses = (sid, type) => { scene.Events.Add($"R:{sid}:{type}"); scene.State.CurrentSharedRegularType.Value = 77; },
            ReserveRegular = () => { scene.Events.Add("N:1"); scene.State.CurrentDelay.Value = .25f; return true; },
        };
        var body = new RawManaBoltArrival(scene.Pool, scene.Hash, scene.Types, scene.State, hooks); Assert.Equal(1000u, body.Arrive(50)); Assert.Equal(new[] { "S:1101398016:1102000947", "R:50:46", "R:50:77", "N:1", $"A:1:50:{BitConverter.SingleToUInt32Bits(.25f)}" }, scene.Events);
        scene.Prepare(["0", "0", "0", "0", "0", "0", "1001", "-"]); body = new(scene.Pool, scene.Hash, scene.Types, scene.State, new() { Sound = (_, _, _) => { } }); Assert.Throws<InvalidOperationException>(() => body.Arrive(50));
    }
}
