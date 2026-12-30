using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 실제 두 PE의 건설 사제 도착 후보·현재 변경·효과 순서를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 입력으로 같은 풀과 finder를 준비하는 독립 관측 검사다.</summary>
public sealed class RawConstructionArrivalTests
{
    /// <summary>현재 행의 풀·해시·전역과 실제 효과 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>양 영역과 예약 꼬리를 포함한 실제 물리 풀이다.</summary>
        public readonly RawSidPool Pool;
        /// <summary>실제 네 단계 공간 해시다.</summary>
        public readonly RawSquidHash Hash = new();
        /// <summary>현재 후보의 발자국과 건설 필요 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types;
        /// <summary>현재 판본 전역과 실제 공유 TYPE 뷰다.</summary>
        public readonly ConstructionArrivalState State = new();
        /// <summary>발생한 하위 효과의 원문 순서다.</summary>
        public readonly List<string> Events = [];
        /// <summary>첫 건설 시작 뒤 바꿀 명시 입력이다.</summary>
        private uint _mutation;
        /// <summary>첫 시작의 변형을 이미 적용했는지다.</summary>
        private bool _mutated;
        /// <summary>판본별 abstract 바이트 위치다.</summary>
        private int Extra => Pool.Edition == OriginalEdition.Patch1078 ? 40 : 35;
        /// <summary>현재 판본의 물리와 TYPE 수를 준비한다.</summary>
        public Scene(OriginalEdition edition)
        {
            Pool = new(32768, true, edition: edition); Types = Enumerable.Range(0, edition == OriginalEdition.Patch1078 ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray();
        }
        /// <summary>입력 raw에 비정렬 DWORD를 기록한다.</summary>
        private static void Put(Span<byte> raw, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[offset..], value);
        /// <summary>원본 기대값과 독립된 현재 입력만 복원한다.</summary>
        public void Prepare(string input, string description)
        {
            uint[] parameters = input.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(6, parameters.Length); Events.Clear(); _mutated = false; _mutation = parameters[5]; Hash.Reset();
            State.Checking.Set(parameters[2]); State.StreakProcessType = parameters[3]; State.SharedStreakProcessType = null; State.Duration = BitConverter.UInt32BitsToSingle(parameters[4]);
            // 행마다 이전 타입 상태와 실제 검사 슬롯을 비운다.
            for (int index = 0; index < Types.Length; index++) Types[index] = new();
            // 이전 행에서 쓴 슬롯들을 비운다.
            foreach (int sid in new[] { 50, 60, Pool.ServerFirstValue - 1, Pool.ServerFirstValue, Pool.ServerFirstValue + 1, Pool.ServerFirstValue + 2 }) Pool.RawSlot(sid).Clear();
            Span<byte> builder = Pool.RawSlot(50); Put(builder, 14, parameters[0]); Put(builder, 18, parameters[1]); if (description == "-") return;
            // fixture의 각 현재 후보를 입력 순서대로 같은 공간 버킷 머리에 연결한다.
            foreach (string entry in description.Split(';'))
            {
                uint[] item = entry.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(10, item.Length); Span<byte> raw = Pool.RawSlot((int)item[0]); raw[10] = (byte)item[1]; raw[11] = (byte)item[2]; raw[Extra] = (byte)item[3]; Put(raw, 14, item[4]); Put(raw, 18, item[5]);
                OriginalTypeRecord type = Types[item[1]]; type.FootX = (int)item[6]; type.FootY = (int)item[7]; type.Flags1 = item[8]; ref ushort head = ref Hash.Bucket((int)item[9], BitConverter.UInt32BitsToSingle(item[4]), BitConverter.UInt32BitsToSingle(item[5])); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)item[0];
            }
        }
        /// <summary>세 원문 하위 효과와 첫 시작 뒤의 현재 상태 변화를 관측한다.</summary>
        public ConstructionArrivalHooks Hooks() => new()
        {
            Start = (sid, duration) =>
            {
                Events.Add($"S:{sid}:{BitConverter.SingleToUInt32Bits(duration)}"); if (_mutated) return; _mutated = true; int first = Pool.ServerFirstValue, target = sid == first + 1 ? first + 2 : first + 1; Span<byte> raw = Pool.RawSlot(target);
                if (_mutation == 1) raw[Extra] = 0;
                else if (_mutation == 2) Types[target == first + 1 ? 100 : 101].Flags1 = 0;
                else if (_mutation == 3) BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid)[4..], 0);
                else if (_mutation == 4) Put(raw, 14, BitConverter.SingleToUInt32Bits(200));
                else if (_mutation == 5) State.Duration = .9f;
            },
            RemoveContained = (sid, type) => Events.Add($"R:{sid}:{type}:0:1"), Destroy = (sid, flags) => Events.Add($"K:{sid}:{flags}"),
        };
    }

    /// <summary>판본별 153행의 실제 반환값과 현재 후보별 하위 효과를 대조한다.</summary>
    [Theory]
    [InlineData("originals", OriginalEdition.Patch1078)]
    [InlineData("originalCD", OriginalEdition.Cd1072)]
    public void MatchesOriginalArrivalAndMutationEvents(string edition, OriginalEdition mode)
    {
        string[][] rows = X86Fixture.Read("constructionarrival").Where(row => row[0] == edition).ToArray(); Assert.Equal(153, rows.Length); var scene = new Scene(mode); var body = new RawConstructionArrival(scene.Pool, scene.Hash, scene.Types, scene.State, scene.Hooks());
        X86Fixture.CheckRows(rows, row => { Assert.Equal(6, row.Length); scene.Prepare(row[1], row[2]); Assert.Equal(X86Fixture.UInt(row[3]), body.Arrive(50)); Assert.Equal(row[5], scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)); return true; });
    }

    /// <summary>선택 시점의 공유 TYPE을 읽고 필수 장치 누락은 첫 효과 전에 거부한다.</summary>
    [Fact]
    public void UsesCurrentSharedTypeAndRequiresActualEffects()
    {
        var scene = new Scene(OriginalEdition.Patch1078); ConstructionArrivalHooks hooks = scene.Hooks(); Assert.Throws<ArgumentException>(() => new RawConstructionArrival(scene.Pool, scene.Hash, scene.Types, scene.State, hooks with { Destroy = null }));
        string[] row = X86Fixture.Read("constructionarrival").First(entry => entry[0] == "originals" && entry[3] == "1002" && entry[5].StartsWith("R:")); scene.Prepare(row[1], row[2]); scene.State.SharedStreakProcessType = new() { Value = 42 };
        var body = new RawConstructionArrival(scene.Pool, scene.Hash, scene.Types, scene.State, hooks); Assert.Equal(1002u, body.Arrive(50)); Assert.Equal("R:50:42:0:1", Assert.Single(scene.Events));
    }
}
