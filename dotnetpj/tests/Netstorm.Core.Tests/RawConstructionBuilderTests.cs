using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 건설 사제의 세 PE 관측에서 생성 raw와 효과·목록 소비를 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>독립 원문 입력으로만 장면을 준비하고 관측 결과를 대조한다.</summary>
public sealed class RawConstructionBuilderTests
{
    /// <summary>관측 입력과 효과의 공유 물리 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>원문과 같은 현재 풀이다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>판본별 현재 TYPE 입력이다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>현재 속도와 프레임 입력이다.</summary>
        public ConstructionBuilderType[] Metadata { get; }
        /// <summary>현재 전역과 공급원 목록이다.</summary>
        public ConstructionBuilderState State { get; } = new();
        /// <summary>첫 이동이 빌리는 현재 경로다.</summary>
        public ConstructionBuilderPath Path { get; } = new();
        /// <summary>현재 행의 원문 입력 DWORD다.</summary>
        public uint[] Input { get; private set; } = [];
        /// <summary>실제 외부 경계 사건 순서다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>현재 행에서 생성한 객체 개수다.</summary>
        public int Born { get; private set; }
        /// <summary>판본별 소유자 위치다.</summary>
        private int OwnerOffset => Pool.Edition == OriginalEdition.Patch1078 ? 34 : 32;
        /// <summary>실제 슬롯을 미리 확보해 생성 경계가 같은 SID를 반환하게 한다.</summary>
        public Scene(OriginalEdition edition)
        {
            Pool = new(24000, false, edition: edition); int count = edition == OriginalEdition.Patch1078 ? 188 : 171;
            Types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray(); Metadata = Enumerable.Range(0, count).Select(_ => new ConstructionBuilderType()).ToArray();
            // 입력과 생성 슬롯의 실제 할당 상태를 매 행에서 유지한다.
            for (int sid = 5; sid <= 127; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
        }
        /// <summary>단정도 값을 원문 DWORD 사건으로 기록한다.</summary>
        private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
        /// <summary>두 DWORD를 손실 없이 double로 조합한다.</summary>
        private static double Time(uint low, uint high) => BitConverter.UInt64BitsToDouble(((ulong)high << 32) | low);
        /// <summary>입력에 지정된 네 공급원만 반환한다.</summary>
        private static uint[] Sources(uint profile) => profile switch { 0 => [0, 0, 0, 0], 1 => [70, 0, 0, 0], 2 => [0, 70, 71, 70], 3 => [71, 0, 70, 0], _ => throw new ArgumentOutOfRangeException(nameof(profile)) };
        /// <summary>원문 사건의 문자와 부호 없는 인자 순서를 저장한다.</summary>
        private void Emit(string name, params uint[] args) => Events.Add(name + ":" + string.Join(':', args));
        /// <summary>입력 슬롯의 TYPE·소유자와 좌표만 채운다.</summary>
        private void Node(int sid, uint type, float x, float y)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid); raw.Clear(); raw[10] = (byte)type; raw[OwnerOffset] = (byte)Input[2]; Put(raw, 14, Bits(x)); Put(raw, 18, Bits(y));
        }
        /// <summary>기대 결과 없이 현재 행의 입력 상태만 초기화한다.</summary>
        public void Prepare(string value)
        {
            Input = value.Split(',').Select(U).ToArray(); Assert.Equal(21, Input.Length); Events.Clear(); Born = 0; Path.CurrentStep = 0; Path.ArrivalTimes = [10, 12.5];
            State.BuilderType = 134; State.CarrierType = 105; State.BridgeType = Input[19]; State.ApproachMask = Input[3]; State.TimerPayload = BitConverter.UInt32BitsToSingle(0x25b); State.Now = Time(Input[11], Input[12]); State.Sources.Entries = Sources(Input[15]); State.Sources.Count = Input[20];
            // 현재 TYPE와 그 메타를 행마다 원문 입력으로 바꾼다.
            foreach (uint type in new uint[] { 100, 83, 84, 85, 134, 105, 106 })
            {
                Types[type] = new() { Flags2 = Input[4], FootX = type == 100 ? (int)Input[7] : type is >= 83 and <= 85 ? 3 : 1, FootY = type == 100 ? (int)Input[8] : type is >= 83 and <= 85 ? 2 : 1 };
                ConstructionBuilderType meta = Metadata[type]; meta.Speed = BitConverter.UInt32BitsToSingle(Input[14]); meta.SourceFrameIndex = type == 84 ? 1u : type == 85 ? 2u : 0u;
                // 운반체 종류별16칸 프레임의 입력 비트를 보존한다.
                for (uint index = 0; index < meta.FirstFrames.Length; index++) meta.FirstFrames[index] = unchecked((int)(Input[17] + index + (type == 106 ? 256u : 0u)));
            }
            Node(50, 100, BitConverter.UInt32BitsToSingle(Input[5]), BitConverter.UInt32BitsToSingle(Input[6])); Node(60, 83, 10.25f, 11.5f); Node(70, 84, 30.25f, 31.5f); Node(71, 85, 40.5f, 41.75f);
        }
        /// <summary>알려진 가상 경계의 응답만 공급하고 결과 사건을 기록한다.</summary>
        public ConstructionBuilderHooks Hooks() => new()
        {
            Anchor = (player, type, x, y) => { Emit("A", player, type, Bits(x), Bits(y)); return Input[1]; },
            Create = (type, flags) =>
            {
                int sid = 100 + Born++; Span<byte> raw = Pool.AllocatedBytes(sid);
                // 원문 실행기의 생성 raw 전체를 같은 패턴으로 채운다.
                for (int index = 0; index < raw.Length; index++) raw[index] = unchecked((byte)(index * 37 + 11));
                Put(raw, 0, 0x11010000); raw[10] = (byte)(Input[18] == 6 && Born > 1 ? 106 : type); raw[11] = 4; Emit("C", type, flags, (uint)sid); return sid;
            },
            SetOwner = (sid, owner) => { Emit("O", (uint)sid, owner); Pool.AllocatedBytes(sid)[OwnerOffset] = (byte)owner; if (Input[18] == 3 && sid == 100) { Put(Pool.AllocatedBytes(50), 14, Bits(22.5f)); Put(Pool.AllocatedBytes(50), 18, Bits(24.5f)); } },
            Approach = (r, x, y, flags) => { Emit("P", Bits(x), Bits(y), flags, Bits(r[0]), Bits(r[1]), Bits(r[2]), Bits(r[3])); return new(10.25f, 11.5f); },
            Pop = (sid, x, y, flags) => Emit("B", (uint)sid, Bits(x), Bits(y), flags),
            Move = (sid, x, y) => { if (Pool.Edition == OriginalEdition.Patch1078) Emit("M", (uint)sid, Bits(x), Bits(y), 0, 0, 0, 0, 0); else Emit("M", (uint)sid, Bits(x), Bits(y), 0, 0, 0, 0); if (Input[18] == 2 && sid != 100) Path.CurrentStep = 1; return sid == 100 && Input[13] != 0 ? Path : null; },
            Speed = (path, speed, flags) => { Assert.Same(Path, path); Emit("V", Bits(speed), flags); if (Input[18] == 1) Path.CurrentStep = 1; },
            ChooseSources = (x, y, type, owner) => { Emit("Q", Bits(x), Bits(y), type, owner); State.Sources.Entries = Sources(Input[15]); if (Input[18] == 4) { Put(Pool.AllocatedBytes(50), 14, Bits(25.5f)); Put(Pool.AllocatedBytes(50), 18, Bits(26.5f)); Pool.AllocatedBytes(60)[OwnerOffset] = 8; } },
            SortSources = (x, y) => { Emit("S", Bits(x), Bits(y)); if (Input[18] == 7) { State.Sources.Entries = [71, 70, 0, 0]; State.CarrierType = 106; } if (Input[18] == 8) { Put(Pool.AllocatedBytes(70), 14, Bits(32.75f)); Put(Pool.AllocatedBytes(70), 18, Bits(33.25f)); } },
            NotifySurface = sid => Emit("N", (uint)sid), ReserveTimer = () => { Emit("L", 40); if (Input[18] == 5) State.TimerPayload = BitConverter.UInt32BitsToSingle(0x12345678); return Input[16] != 0; },
            AddTimer = (sid, ev, payload) => Emit("T", ev, (uint)sid, Bits(payload)),
        };
        /// <summary>생성한 raw 전체를 원문 소문자 16진으로 기록한다.</summary>
        public string Raws() => Born == 0 ? "-" : string.Join(';', Enumerable.Range(100, Born).Select(sid => Convert.ToHexString(Pool.Slot(sid)[..(Pool.Edition == OriginalEdition.Patch1078 ? RawSidPool.Stride : RawSidPool.CdStride)]).ToLowerInvariant()));
    }

    /// <summary>판본별 370건의 반환 비트·사건·전체 raw와 현재 공급원을 비교한다.</summary>
    [Theory, InlineData("originals"), InlineData("originalCD"), InlineData("original1037")]
    public void MatchesOriginalBuilderObservations(string edition)
    {
        var scene = new Scene(Edition(edition)); var body = new RawConstructionBuilder(scene.Pool, scene.Types, scene.Metadata, scene.State, scene.Hooks()); int count = 0;
        // 원본 입력만 준비하고 실행 후 독립 관측과 비교한다.
        foreach (string[] row in Rows("constructionbuilder-x86.tsv").Where(row => row[0] == edition))
        {
            scene.Prepare(row[2]); string result;
            if (row[1] == "Move") result = Convert.ToHexString(BitConverter.GetBytes(body.Move(scene.Input[0], 50, scene.Input[9], scene.Input[10]))).ToLowerInvariant();
            else { uint sid = body.TakeSource(); result = $"{(sid != 0 ? 1 : 0)}:{sid}"; }
            Assert.Equal(row[3], scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)); Assert.Equal(row[4], result); Assert.Equal(row[5], scene.Raws()); Assert.Equal(row[6], string.Join(',', scene.State.Sources.Entries)); Assert.Equal(scene.Input[20], scene.State.Sources.Count); count++;
        }
        Assert.Equal(370, count);
    }
}
