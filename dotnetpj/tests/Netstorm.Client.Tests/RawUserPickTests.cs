using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 화면 후보 우선순위와 현재 슬롯 재조회 경계를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>원본 화면 후보 선택의 순서·필터·근접 보정을 확인한다.</summary>
public sealed class RawUserPickTests
{
    /// <summary>같은 실제 풀과 테스트의 검색 장치다.</summary>
    private sealed class Scene
    {
        /// <summary>후보가 사용하는 원본 물리 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);
        /// <summary>실제 후보가 참조하는 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 256).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 검색 순서다.</summary>
        public readonly Queue<uint> Candidates = new();
        /// <summary>실제로 픽셀을 검사한 순서다.</summary>
        public readonly List<int> Hits = [];
        /// <summary>현재 소유자 값이다.</summary>
        public uint Owner = 1;
        /// <summary>현재 건물 숨김 값이다.</summary>
        public uint Hidden;
        /// <summary>픽셀에 닿는 후보다.</summary>
        public HashSet<int> HitIds = [];
        /// <summary>후보의 중심점이다.</summary>
        public readonly Dictionary<int, RawPathPoint> Centers = [];
        /// <summary>메타맵 관문에서 전달된 두 검색 반경이다.</summary>
        public (int X, int Y) Radius;
        /// <summary>필요한 SID를 원래 풀에 확보한다.</summary>
        public Scene()
        {
            // 앞의 클라이언트 번호부터 후보를 순서대로 확보한다.
            for (int sid = 5; sid <= 12; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
        }
        /// <summary>현재 슬롯에 타입·소유자·깊이와 실수 위치를 기록한다.</summary>
        public void Put(int sid, byte type, byte owner, sbyte depth, float x, float y)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid); raw[10] = type; raw[34] = owner; raw[35] = unchecked((byte)depth);
            BinaryPrimitives.WriteInt32LittleEndian(raw.Slice(14, 4), BitConverter.SingleToInt32Bits(x));
            BinaryPrimitives.WriteInt32LittleEndian(raw.Slice(18, 4), BitConverter.SingleToInt32Bits(y));
        }
        /// <summary>실제 후보 순서와 현재 전역을 조회하는 선택기를 만든다.</summary>
        public RawUserPick Picker(bool meta = false) => new(Pool, Types, new()
        {
            Paused = () => 0, LocalOwner = () => Owner, Metamap = () => meta ? 1u : 0u, HideBuildings = () => Hidden,
            Project = (_, _) => new(10, 20), Begin = (_, x, y) => { Radius = (x, y); return Candidates.Dequeue(); },
            Next = () => Candidates.Count == 0 ? 0 : Candidates.Dequeue(), Center = sid => Centers[sid],
            Hit = (sid, _, _) => { Hits.Add(sid); return HitIds.Contains(sid); },
        });
    }

    /// <summary>원본 실행 1,092행의 선택값·픽셀 호출 순서·풀 불변성을 대조한다.</summary>
    [Fact]
    public void PickMatchesOriginal1092Rows()
    {
        string[][] rows = X86Fixture.Read("user-pick"); Assert.Equal(1092, rows.Length);
        var pool = new RawSidPool(24000, false); int allocated = 0;
        // 원본 관측에 쓰인 번호까지 실제 풀에서 확보한다.
        while (allocated < 57) allocated = pool.Allocate(SidAllocation.Client);
        var hash = new RawSquidHash(); byte[] spots = new byte[65536];
        IReadOnlyList<IReadOnlyList<FrameCode>> frames = Enumerable.Range(0, 188).Select(_ => (IReadOnlyList<FrameCode>)Array.Empty<FrameCode>()).ToArray();
        // 각 원본 입력은 같은 물리 풀의 대상 슬롯과 새 TYPE 표를 준비한다.
        foreach (string[] row in rows)
        {
            string[] header = row[0].Split(','); string[][] objects = row[1].Split(';').Select(value => value.Split(',')).ToArray();
            var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            var ids = new List<uint>(); var hits = new Dictionary<int, bool>();
            // TYPE별 원문 속성과 현재 SLOT 원문을 기록한다.
            foreach (string[] item in objects)
            {
                int sid = int.Parse(item[0]), type = int.Parse(item[1]); ids.Add((uint)sid); hits[sid] = item[9] != "0";
                types[type].Flags1 = uint.Parse(item[2]); types[type].Flags2 = uint.Parse(item[3]); types[type].FootX = int.Parse(item[10]); types[type].FootY = int.Parse(item[11]);
                Span<byte> raw = pool.AllocatedBytes(sid); raw.Clear(); raw[10] = (byte)type; raw[34] = byte.Parse(item[4]); raw[35] = unchecked((byte)sbyte.Parse(item[5])); raw[40] = byte.Parse(item[8]);
                BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(14, 4), uint.Parse(item[6])); BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(18, 4), uint.Parse(item[7]));
            }
            byte[] before = pool.Bytes.ToArray(); var neighbors = new RawSquidNeighbors(pool, hash, spots, types, frames);
            int cursor = 0; var trace = new List<string>(); RawPathPoint point = new(X86Fixture.FloatBits(header[5]), X86Fixture.FloatBits(header[6]));
            var picker = new RawUserPick(pool, types, new()
            {
                Paused = () => { trace.Add("paused"); return uint.Parse(header[0]); }, LocalOwner = () => uint.Parse(header[1]),
                Metamap = () => uint.Parse(header[2]), HideBuildings = () => uint.Parse(header[3]),
                Project = (x, y) => { Assert.Equal((480, 330), (x, y)); trace.Add("project"); return point; },
                Begin = (_, x, y) => { trace.Add($"begin:{x},{y}"); cursor = 0; return ids[0]; },
                Next = () => ++cursor < ids.Count ? ids[cursor] : 0,
                Center = sid => { float[] center = neighbors.Center(sid); return new(center[0], center[1]); },
                Hit = (sid, x, y) => { Assert.Equal((480, 330), (x, y)); trace.Add($"hit:{sid}"); return hits[sid]; },
            });
            Assert.Equal(int.Parse(row[2]), picker.Pick(480, 330, uint.Parse(header[4])));
            Assert.Equal(row[3], string.Join(';', trace)); Assert.True(before.AsSpan().SequenceEqual(pool.Bytes));
        }
    }

    /// <summary>정지 중이면 투영이나 검색 장치를 요구하지 않는다.</summary>
    [Fact]
    public void PausedSkipsAllOtherDevices()
    {
        var scene = new Scene(); var picker = new RawUserPick(scene.Pool, scene.Types, new() { Paused = () => 1 });
        Assert.Equal(0, picker.Pick(4, 9));
    }

    /// <summary>자기 소유 후보가 다른 소유자의 앞선 픽셀보다 우선하며 메타맵 반경을 전달한다.</summary>
    [Fact]
    public void OwnedCandidateOverridesEnemyAndUsesMetaRadius()
    {
        var scene = new Scene(); scene.Put(5, 1, 2, -5, 1, 1); scene.Put(6, 1, 1, 7, 0, 0);
        scene.Candidates.Enqueue(5); scene.Candidates.Enqueue(6); scene.HitIds.UnionWith([5, 6]);
        Assert.Equal(6, scene.Picker(true).Pick(11, 12)); Assert.Equal((8, 8), scene.Radius); Assert.Equal(new[] { 5, 6 }, scene.Hits);
    }

    /// <summary>자기 이동 후보가 자기 고정 후보보다 우선하고 뒤의 고정 후보는 픽셀 판정을 생략한다.</summary>
    [Fact]
    public void OwnedMobileHasPriorityAndRejectedRankSkipsHit()
    {
        var scene = new Scene(); scene.Types[2].Flags2 = 0x10000; scene.Put(5, 1, 1, 0, 0, 0); scene.Put(6, 2, 1, 3, 0, 0); scene.Put(7, 1, 1, -9, 0, 0);
        scene.Centers[6] = new(20, 20); scene.Candidates.Enqueue(5); scene.Candidates.Enqueue(6); scene.Candidates.Enqueue(7); scene.HitIds.UnionWith([5, 6, 7]);
        Assert.Equal(6, scene.Picker().Pick(0, 0)); Assert.Equal((4, 7), scene.Radius); Assert.Equal(new[] { 5, 6 }, scene.Hits);
    }

    /// <summary>표면 픽셀보다 실제 중심 거리가 1.6 미만인 이동 객체를 나중에 고른다.</summary>
    [Fact]
    public void NearbyMobileOverridesSurfaceEvenWhenItsPixelMisses()
    {
        var scene = new Scene(); scene.Types[1].Flags2 = 0x2; scene.Types[2].Flags2 = 0x10000;
        scene.Put(5, 1, 1, 0, 0, 0); scene.Put(6, 2, 2, 0, 0, 0); scene.Centers[6] = new(11, 20);
        scene.Candidates.Enqueue(5); scene.Candidates.Enqueue(6); scene.HitIds.Add(5);
        Assert.Equal(6, scene.Picker().Pick(0, 0));
    }

    /// <summary>숨김은 강제 선택으로도 우회하지 않지만 비선택 비트는 우회한다.</summary>
    [Fact]
    public void ForceBypassesSelectableFilterButNotHiddenBuildings()
    {
        var scene = new Scene(); scene.Hidden = 1; scene.Types[1].Flags2 = 2421574144u; scene.Types[2].Flags2 = 0x2000000;
        scene.Put(5, 1, 1, 0, 0, 0); scene.Put(6, 2, 1, 0, 0, 0); scene.Candidates.Enqueue(5); scene.Candidates.Enqueue(6); scene.HitIds.UnionWith([5, 6]);
        Assert.Equal(6, scene.Picker().Pick(0, 0, 1)); Assert.Equal(new[] { 6 }, scene.Hits);
    }

    /// <summary>같은 소유·종류에서 깊이와 현재 Y·X의 원문 우선순위를 적용한다.</summary>
    [Fact]
    public void SameRankUsesDepthThenCoordinates()
    {
        var scene = new Scene(); scene.Put(5, 1, 1, 0, 0, 0); scene.Put(6, 1, 1, 0, 1, 0); scene.Put(7, 1, 1, -1, -5, -5);
        scene.Candidates.Enqueue(5); scene.Candidates.Enqueue(6); scene.Candidates.Enqueue(7); scene.HitIds.UnionWith([5, 6, 7]);
        Assert.Equal(7, scene.Picker().Pick(0, 0)); Assert.Equal(new[] { 5, 6, 7 }, scene.Hits);
    }
}
