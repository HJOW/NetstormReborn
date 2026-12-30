using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Display;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

// 원본 관측의 독립 입력과 실제 커서 미리보기 본체를 비교한다.
namespace Netstorm.Client.Tests;

/// <summary>생성·재사용·연결 보정과 실제 위치 사슬을 원본 522행으로 대조한다.</summary>
public sealed partial class CursorPreviewTests
{
    /// <summary>원문 DWORD를 부호 비트까지 유지해 읽는다.</summary>
    private static uint[] Numbers(string value) => value.Split(',').Select(cell => unchecked((uint)long.Parse(cell, CultureInfo.InvariantCulture))).ToArray();
    /// <summary>원문 DWORD를 단정도 비트로 읽는다.</summary>
    private static float Float(uint value) => BitConverter.UInt32BitsToSingle(value);
    /// <summary>독립 입력의 다리 프레임 코드와 품질 변형이다.</summary>
    private static RiftTypeFrames Frames(uint profile)
    {
        RiftFrameCode[] plain = [new(65, 49, 0, 0), new(66, 50, 1, 0), new(67, 51, 2, 0)];
        RiftFrameCode[] special = [new(193, 192, 0, 128), new(127, 49, 1, 255), new(65, 255, 2, 16)];
        var result = new List<RiftFrameCode>();
        // 원문 순서로 기본·약화·강화 코드를 이어 붙인다.
        foreach (int mask in new[] { 0, 32, 64 })
            // 프레임 코드에 강조 비트를 더해 결과 목록에 담는다.
            foreach (var code in profile != 0 ? special : plain) result.Add(code with { Flags = unchecked((byte)(code.Flags | mask)) });
        return new(result);
    }
    /// <summary>외부 decoder가 입력으로 제공하는 상대 칸이다.</summary>
    private static CursorCanonCell[] Cells(uint profile) => profile switch
    {
        0 => [], 1 => [new(0, 0, 0)], _ => [new(0, 0, 0), new(1, 1.25f, -0.5f), new(2, -2.75f, 3.5f)],
    };

    /// <summary>같은 풀과 커서 상태를 한 행의 반복 호출까지 보관한다.</summary>
    private sealed class Scene
    {
        /// <summary>실제 10.78 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);
        /// <summary>현재 188개 타입이다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>같은 커서 내려놓기 상태다.</summary>
        public readonly CursorDropState Drop = new();
        /// <summary>같은 커서 수명 상태다.</summary>
        public readonly CursorLifecycleState Life = new();
        /// <summary>같은 커서 위치 판정 상태다.</summary>
        public readonly CursorPlacementState Placement = new();
        /// <summary>현재 다리·섬 타입이다.</summary>
        public readonly BridgeConnectState Surfaces = new();
        /// <summary>현재 프레임 코드다.</summary>
        public RiftTypeFrames FrameTable = new([]);
        /// <summary>현재 행의 14개 독립 입력이다.</summary>
        public uint[] Input = [];
        /// <summary>현재 행에서 접근한 원문 슬롯이다.</summary>
        public readonly SortedSet<int> Touched = [];
        /// <summary>실제 외부 효과의 원문 순서다.</summary>
        public readonly List<string> Events = [];
        /// <summary>독립 공장이 사용할 다음 객체 번호다.</summary>
        private int _nextMain;
        /// <summary>독립 연결기가 사용할 다음 번호다.</summary>
        private int _nextConnector;
        /// <summary>첫 소유자 효과의 재진입을 구분한다.</summary>
        private int _ownerCalls;

        /// <summary>비교에 필요한 풀 슬롯을 실제 client 할당으로 확보한다.</summary>
        public Scene()
        {
            // 서로 다른 테스트 행에서 같은 슬롯을 다시 초기화한다.
            for (int sid = 5; sid < 230; sid++) Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
        }
        /// <summary>현재 효과의 원래 DWORD 인자를 기록한다.</summary>
        public void Event(string name, params uint[] values) => Events.Add(name + (values.Length == 0 ? "" : ":" + string.Join(':', values)));
        /// <summary>한 슬롯의 독립 입력 50바이트를 초기화한다.</summary>
        private void Raw(int sid, uint type = 100)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid); raw.Fill(0xa5); BinaryPrimitives.WriteUInt32LittleEndian(raw, 1);
            raw[10] = unchecked((byte)type); raw[11] = 0; raw[34] = 7; BinaryPrimitives.WriteUInt32LittleEndian(raw[26..], 99999); Touched.Add(sid);
        }
        /// <summary>한 행의 입력만 초기화하며 행 내부 반복 결과는 보존한다.</summary>
        public void Prepare(uint[] values)
        {
            Input = values; Drop.Reset(); Life.Reset(); Placement.Reset(); Events.Clear(); Touched.Clear(); _nextMain = 100; _nextConnector = 200; _ownerCalls = 0;
            // 관측에 포함되는 기존 객체만 입력 바이트로 재설정한다.
            foreach (int sid in new[] { 50, 51, 100, 101, 102, 103, 104 }) Raw(sid);
            Pool.AllocatedBytes(50)[30] = unchecked((byte)values[1]); Pool.AllocatedBytes(51)[30] = 3;
            // 첫 SID와 현재 개수는 서로 독립된 생성/재사용 입력이다.
            for (int index = 0; index < 5; index++) Life.Previews[index] = values[4] != 0 ? unchecked((uint)(100 + index)) : 0;
            Life.PreviewCount = values[4] != 0 ? 5 : unchecked((int)values[12]); Life.AbstractType = Drop.Type = 100; Drop.Argument = 7; Drop.Direction = 3; Drop.Preview = 50; Drop.LocalPlayer = 1;
            Drop.X = Float(values[8]); Drop.Y = Float(values[9]); Drop.CostFlags = values[13] != 0 ? 0x40u : 0; Drop.ScreenX = -3; Drop.ScreenY = 47;
            Life.WarningWidth = 35; Life.WarningHeight = 17; Drop.CursorWidth = 49; Life.CostHeight = 23; Placement.ScreenOriginX = -17; Placement.ScreenOriginY = 31;
            Surfaces.BridgeType = 99; Surfaces.IslandType = 91; Surfaces.StalagType = 92;
            // 콜백이 현재 타입을 교체해도 같은 입력 테이블을 읽는다.
            foreach (int type in new[] { 100, 101, 102 }) { Types[type].Flags1 = values[2]; Types[type].Flags2 = values[3]; Types[type].FootX = 2; Types[type].FootY = 3; }
            FrameTable = Frames(values[7]);
        }
        /// <summary>Query 외부 경계에서만 선택된 현재 전역을 변경한다.</summary>
        private void QueryMutation()
        {
            if (Input[10] == 1) { Life.AbstractType = Drop.Type = 101; Drop.Argument = 99; Drop.LocalPlayer = 2; Drop.X = -3.25f; Drop.Y = 4.75f; }
            if (Input[10] == 4)
            {
                // 변경된 첫 SID와 개수는 생성 여부 판정 전에 읽혀야 한다.
                for (int index = 0; index < 5; index++) Life.Previews[index] = unchecked((uint)(100 + index));
                Life.PreviewCount = 5;
            }
        }
        /// <summary>계산을 대신하지 않는 독립 가상 효과를 공급한다.</summary>
        public CursorPreviewHooks Hooks()
        {
            return new()
            {
                QueryCursor = () => { Event("Q"); QueryMutation(); }, PrepareCursor = () => Event("P"),
                Walk = (query, visit) =>
                {
                    Event("W", query.Type, unchecked((uint)query.Argument), unchecked((uint)query.Direction), BitConverter.SingleToUInt32Bits(query.X), BitConverter.SingleToUInt32Bits(query.Y), query.ExplicitFrame ? 1u : 0u);
                    // 방문자가 false이면 다음 칸과 진행 사건을 생략한다.
                    foreach (var cell in Cells(Input[0])) { if (!visit(new(cell.Frame, cell.X + query.X, cell.Y + query.Y))) return; Event("N"); }
                },
                Create = (type, flags) =>
                {
                    int sid = _nextMain++; Event("C", type, flags, (uint)sid); Raw(sid, type);
                    if (Input[10] == 2 && _nextMain == 101) { Drop.Type = 102; Drop.Argument = 0xface9999; Drop.LocalPlayer = 2; Drop.X = -7.75f; Drop.Y = 6.5f; }
                    return sid;
                },
                SetWord = (sid, value) => { Event("S", (uint)sid, value); BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(sid)[12..], unchecked((ushort)value)); },
                SetOwner = (sid, owner) =>
                {
                    Event("O", (uint)sid, owner); Pool.AllocatedBytes(sid)[34] = unchecked((byte)owner); _ownerCalls++;
                    if (Input[10] == 3 && _ownerCalls == 1) { Types[100].Flags2 = 4; Drop.Preview = 51; }
                },
                HasHitPoints = sid => { Event("H", (uint)sid); return Input[6] != 0; },
                SetHitPoints = (sid, value) => { Event("Z", (uint)sid, unchecked((uint)value)); BinaryPrimitives.WriteUInt32LittleEndian(Pool.AllocatedBytes(sid)[26..], unchecked((uint)value)); },
                Frames = type => { Event("F", type); return FrameTable; },
                Connect = (int sid, Memory<uint> output) =>
                {
                    ReadOnlySpan<byte> raw = Pool.Slot(sid); uint xb = BinaryPrimitives.ReadUInt32LittleEndian(raw[14..]), yb = BinaryPrimitives.ReadUInt32LittleEndian(raw[18..]);
                    float x = Float(xb), y = Float(yb); Event("B", (uint)sid, xb, yb, BinaryPrimitives.ReadUInt16LittleEndian(raw[22..]), BinaryPrimitives.ReadUInt16LittleEndian(raw[24..]), BinaryPrimitives.ReadUInt32LittleEndian(raw[36..]), unchecked((uint)Life.PreviewCount));
                    // 연결기의 입력 SID와 위치만 공급하며 제품 보정을 대신하지 않는다.
                    for (uint index = 0; index < Input[5]; index++)
                    {
                        int target = _nextConnector++; Raw(target, 90); Span<byte> data = Pool.AllocatedBytes(target);
                        BinaryPrimitives.WriteUInt32LittleEndian(data[14..], BitConverter.SingleToUInt32Bits(x + ((int)(index % 2) * 2 - 1)));
                        BinaryPrimitives.WriteUInt32LittleEndian(data[18..], BitConverter.SingleToUInt32Bits(y + ((int)(index % 3) - 1))); output.Span[(int)index] = (uint)target;
                    }
                    return unchecked((int)Input[5]);
                },
            };
        }
        /// <summary>실제 Query·Prepare가 호출할 독립 바깥 장치다.</summary>
        public CursorPlacementHooks PlacementHooks(CursorPreviewHooks previews) => new()
        {
            Walk = previews.Walk,
            Describe = (ref string text, float x, float y, uint type, uint owner) => { Event("D", BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), type, owner); text = "Cursor"; return 1; },
            Image = (type, frame) => { Event("I", type, 0, unchecked((uint)frame)); return new(1, 31, 23, 8, 17); },
            GumpAt = (x, y) => { Event("G", unchecked((uint)x), unchecked((uint)y)); return 0; },
            MayPlace = query => { Event("M", query.Type, query.Argument, BitConverter.SingleToUInt32Bits(query.X), BitConverter.SingleToUInt32Bits(query.Y), query.Flags, query.Owner, query.Mode); return 1; },
            Project = (x, y) => { Event("J", BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y)); return new ScreenPoint(501, 603); },
            Invalidate = (rect, flags) => Event("V", unchecked((uint)rect.Left), unchecked((uint)rect.Top), unchecked((uint)rect.Right), unchecked((uint)rect.Bottom), flags),
        };
        /// <summary>원문 52DWORD를 같은 순서로 만든다.</summary>
        public uint[] Snapshot()
        {
            var values = new List<uint> { unchecked((uint)Life.PreviewCount), Drop.Type, Drop.Argument, Drop.LocalPlayer, BitConverter.SingleToUInt32Bits(Drop.X), BitConverter.SingleToUInt32Bits(Drop.Y), Drop.Legal, Placement.PlacementAllowed, Placement.DescriptionAllowed, Placement.SpaceAllowed, Placement.SourceAllowed };
            values.AddRange(Placement.Bounds.Select(value => unchecked((uint)value)));
            values.AddRange([unchecked((uint)Placement.HotspotX), unchecked((uint)Placement.HotspotY), unchecked((uint)Placement.ImageWidth), unchecked((uint)Placement.ImageHeight)]);
            values.AddRange(Life.Previews); values.AddRange([Life.AbstractType, Types[100].Flags2, Drop.Preview]); return values.ToArray();
        }
        /// <summary>접근한 각 슬롯의 전체 원문 바이트를 번호 순으로 표시한다.</summary>
        public string Raws() => string.Join(';', Touched.Select(sid => sid.ToString(CultureInfo.InvariantCulture) + ":" + Convert.ToHexString(Pool.Slot(sid)).ToLowerInvariant()));
    }

    /// <summary>원본 522행의 전체 사건·전역·슬롯을 실제 위치 사슬까지 대조한다.</summary>
    [Fact]
    public void NativePreviewGenerationReuseAndPlacementChainMatch()
    {
        string[][] rows = X86Fixture.Read("cursor-previews"); Assert.Equal(522, rows.Length); var scene = new Scene(); int chains = 0;
        X86Fixture.CheckRows(rows, row =>
        {
            uint[] input = Numbers(row[0]); scene.Prepare(input); CursorPreviewHooks hooks = scene.Hooks(); CursorPlacementHooks placementHooks = scene.PlacementHooks(hooks);
            var placement = new RawCursorPlacement(scene.Pool, scene.Types, ReadOnlyMemory<ushort>.Empty, scene.Drop, scene.Life, scene.Placement, placementHooks);
            if (input[13] != 0) { RawCursorPreviews.BindPlacement(hooks, scene.Pool, placement, placementHooks); chains++; }
            var previews = new RawCursorPreviews(scene.Pool, scene.Types, scene.Drop, scene.Life, scene.Surfaces, hooks); var lifecycle = new CursorLifecycleHooks(); previews.BindLifecycle(lifecycle);
            // 반복 호출은 첫 생성 결과를 같은 수명에 유지한다.
            for (uint call = 0; call < input[11]; call++) lifecycle.CreatePreviews!();
            return (scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)) == row[1] && scene.Snapshot().SequenceEqual(Numbers(row[2])) && scene.Raws() == row[3];
        });
        Assert.Equal(32, chains);
    }

    /// <summary>선택된 누락과 다른 판본·풀은 성공으로 처리하지 않는다.</summary>
    [Fact]
    public void PreviewRequiresSelectedDependenciesAndSameWorld()
    {
        var scene = new Scene(); scene.Prepare([1, 1, 0, 4, 0, 2, 1, 0, 0, 0, 0, 1, 0, 0]);
        var missing = new RawCursorPreviews(scene.Pool, scene.Types, scene.Drop, scene.Life, scene.Surfaces, new());
        Assert.Throws<InvalidOperationException>(missing.Create); Assert.Same(scene.Pool, missing.Pool);
        var cd = new RawSidPool(24000, false, edition: OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawCursorPreviews(cd, scene.Types, scene.Drop, scene.Life, scene.Surfaces, scene.Hooks()));
        var hooks = scene.Hooks(); var ph = scene.PlacementHooks(hooks); var placement = new RawCursorPlacement(scene.Pool, scene.Types, ReadOnlyMemory<ushort>.Empty, scene.Drop, scene.Life, scene.Placement, ph);
        Assert.Throws<ArgumentException>(() => RawCursorPreviews.BindPlacement(hooks, cd, placement, ph));
    }
}
