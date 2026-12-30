using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 X86RawVortexAscendTests, Scene 형식이 있다.
namespace Netstorm.Core.Tests;

/// <summary>
/// 신전 Ascend의 후보 판정·반경 삭제·다른 섬 계수를 원본 x86 기대값(vortexascend-x86.tsv)에 대조한다.
/// 장면 구성은 cpppj/tests/VortexAscendTests.cpp의 VortexAscendScene과 같다. 2026-12-23 DN 2.400에서 추가했다.
/// </summary>
public sealed class X86RawVortexAscendTests
{
    /// <summary>원본 관찰의 신전 SID다.</summary>
    private const int Source = 50;

    /// <summary>값을 리틀 엔디언으로 슬롯에 쓴다.</summary>
    private static void Put(Span<byte> bytes, int offset, uint value, int width = 4)
    {
        // 낮은 바이트부터 지정 폭만 쓴다.
        for (int index = 0; index < width; index++) bytes[offset + index] = (byte)(value >> (index * 8));
    }

    /// <summary>fixture 한 판본의 모든 행을 대조할 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 풀이다.</summary>
        public readonly RawSidPool Pool;

        /// <summary>공간 해시다.</summary>
        public readonly RawSquidHash Hash = new();

        /// <summary>spot 비트 지도다.</summary>
        public readonly byte[] Spots = new byte[65536];

        /// <summary>TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types;

        /// <summary>섬 존재/소유자 입력이다.</summary>
        public readonly VortexAscendIsland[] Islands = new VortexAscendIsland[6];

        /// <summary>게임 난수다.</summary>
        public readonly GameRandom Random = new();

        /// <summary>외부 효과 순서다.</summary>
        public readonly List<string> Events = [];

        /// <summary>패치판 배치인지다.</summary>
        public readonly bool Patch;

        /// <summary>대상 본체다.</summary>
        public RawVortexAscend Ascend = null!;

        /// <summary>현재 행의 숫자 입력이다.</summary>
        public uint[] Input = [];

        /// <summary>현재 행의 진입점 이름이다.</summary>
        public string Kind = "";

        /// <summary>마지막 버퍼 확보 결과다.</summary>
        private bool _allocated;

        /// <summary>섬 조회가 돌려주는 값이다.</summary>
        private int _island = 9;

        /// <summary>원본 관찰과 같은 SID 5..127을 확보한다.</summary>
        public Scene(OriginalEdition edition)
        {
            Patch = edition == OriginalEdition.Patch1078;
            Pool = new RawSidPool(24000, false, null, edition);
            // 원본 입력이 읽는 번호를 모두 확보한다.
            for (int sid = 5; sid <= 127; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            Types = new OriginalTypeRecord[Patch ? 188 : 171];
            // 모든 번호에 빈 기록을 둔다.
            for (int index = 0; index < Types.Length; index++) Types[index] = new OriginalTypeRecord();
        }

        /// <summary>판본의 소유자 위치다.</summary>
        public int Owner => Patch ? 34 : 32;

        /// <summary>좌표/타입/소유자를 넣고 1단계 버킷 머리에 연결한다.</summary>
        private void Add(int sid, byte type, byte owner)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid);
            raw[10] = type;
            raw[Owner] = owner;
            Put(raw, 0, 0x11018000);
            Put(raw, 14, BitConverter.SingleToUInt32Bits(50.75f));
            Put(raw, 18, BitConverter.SingleToUInt32Bits(52.5f));
            ref ushort bucket = ref Hash.Bucket(1, 50.75f, 52.5f);
            Put(raw, 4, bucket, 2);
            bucket = (ushort)sid;
        }

        /// <summary>fixture 입력만 구성한다. 결과는 본체와 난수가 정한다.</summary>
        public void Prepare(string[] row)
        {
            Events.Clear();
            Hash.Reset();
            Array.Clear(Spots);
            Kind = row[1];
            _island = 9;
            Random.SetState(0);
            _allocated = false;
            Input = row[2].Split(',').Select(X86Fixture.UInt).ToArray();
            // 원본의 재사용 메모리처럼 case마다 슬롯을 0으로 만든다.
            for (int sid = 5; sid <= 127; sid++) Pool.AllocatedBytes(sid).Clear();
            // 발자국 1x1과 빈 genus로 초기화한다.
            foreach (int type in new[] { 89, 94, 124, 157 }) Types[type] = new OriginalTypeRecord { FootX = 1, FootY = 1 };
            if (Kind == "Candidate")
            {
                Add(60, 89, (byte)Input[5]);
                Types[89].Flags2 = Input[0];
                Types[89].Flags1 = Input[1];
                Spots[52 * 256 + 50] = (byte)Input[2];
                if (Input[3] != 0)
                {
                    Hash.Cell(0, 50, 52) = 127;
                    Pool.AllocatedBytes(127)[10] = (byte)Input[3];
                }

                _island = unchecked((int)Input[4]);
            }
            else if (Kind == "Tick")
            {
                // 원본 입력과 같은 역순 머리 삽입이다.
                for (uint index = Input[1]; index > 0; index--) Add((int)(59 + index), 89, 2);
                Add(Source, 124, (byte)Input[3]);
                Types[89].Flags1 = 0x200000;
                Random.SetState(Input[2]);
            }
            else
            {
                uint[] owners = [0, 1, 2, 8, 0xffffffff, 1];
                int variant = (int)Input[1];
                // 섬 항목의 존재와 소유자만 입력한다.
                for (int index = 0; index < Islands.Length; index++)
                {
                    Islands[index] = new VortexAscendIsland((index + variant) % 3 != 0 ? 1u : 0u, owners[(index + variant) % owners.Length]);
                }
            }

            Ascend = new RawVortexAscend(Pool, Hash, Spots, Types, Islands, Random, () => 157u, new VortexAscendHooks
            {
                IslandNumber = (x, y) =>
                {
                    Events.Add($"I:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}");
                    if (Kind == "Candidate")
                    {
                        if (Input[7] == 1) Pool.AllocatedBytes(60)[Owner] = 1;
                        if (Input[7] == 2) Types[89].Flags1 = 0;
                        if (Input[7] == 3) Spots[52 * 256 + 50] = 2;
                    }

                    return _island;
                },
                ReserveCandidateBuffer = () =>
                {
                    Events.Add("N:80");
                    _allocated = Input[4] != 0;
                    if (Input[5] == 1) Pool.AllocatedBytes(Source)[Owner] = 2;
                    if (Input[5] == 2) Pool.AllocatedBytes(60)[Patch ? 40 : 35] = 8;
                    return _allocated;
                },
                ReleaseCandidateBuffer = () => Events.Add(_allocated ? "F:1" : "F:0"),
                Destroy = (sid, flags) =>
                {
                    Events.Add($"D:{sid.Value}:{flags}");
                    Pool.AllocatedBytes(sid.Value)[11] |= 2;
                },
            });
        }

        /// <summary>한 행의 반환·난수·효과 순서·상태·신전 소유자가 같은지 확인한다.</summary>
        public bool Matches(string[] row)
        {
            Prepare(row);
            uint result = Kind switch
            {
                "Candidate" => Ascend.Candidate(new Sid(60), 9, Input[6]) ? 1u : 0u,
                "Tick" => Ascend.Tick(new Sid(Source), Input[0]) ? 1u : 0u,
                _ => Ascend.CountForeignOwnedIslands(Input[0]),
            };
            string events = Events.Count == 0 ? "-" : string.Join(';', Events);
            string states = string.Join(',', Enumerable.Range(60, 40).Select(sid => Pool.Slot(sid)[11]));
            return result == X86Fixture.UInt(row[3]) && Random.State() == X86Fixture.UInt(row[4]) && events == row[5]
                && states == row[6] && Pool.Slot(Source)[Owner] == X86Fixture.UInt(row[7]);
        }
    }

    /// <summary>두 판본의 저장된 원본 결과를 전수 대조한다.</summary>
    [Theory]
    [InlineData("originals", OriginalEdition.Patch1078)]
    [InlineData("originalCD", OriginalEdition.Cd1072)]
    public void ReplaysOriginalResults(string edition, OriginalEdition profile)
    {
        string[][] rows = X86Fixture.Read("vortexascend", edition);
        Assert.True(rows.Length > 700);
        var scene = new Scene(profile);
        X86Fixture.CheckRows(rows, scene.Matches);
    }
}
