using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 세 PE에서 관찰한1020입력의 범위·첫 후보/삭제 플래그와 현재 전역을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>원문 기대값을 계산에 공급하지 않는 예측 조각 정리의 독립 입력 재생이다.</summary>
public sealed class RawConstructionClearTests
{
    /// <summary>원문 실행기의 방향 A~P/번호0~12/품질·역순 프레임 입력을 만든다.</summary>
    internal static RiftTypeFrames InputFrames(uint profile)
    {
        var codes = new List<RiftFrameCode>(); byte basis = profile == 2 ? (byte)0x80 : (byte)0;
        // 방향마다 같은 번호/품질 프레임을 원문 입력 순서대로 추가한다.
        for (int side = 'A'; side <= 'P'; side++)
        {
            // 패턴 셀이 찾는 일반 번호0~10의 독립 입력이다.
            for (int number = 0; number <= 10; number++) codes.Add(new((byte)side, (byte)'P', (byte)number, basis));
            if (profile != 3) { codes.Add(new((byte)side, (byte)'P', 11, (byte)(basis | 0x20))); codes.Add(new((byte)side, (byte)'P', 12, (byte)(basis | 0x40))); }
        }
        if (profile == 1) codes.Reverse(); codes.Add(codes[0]); return new(codes);
    }
    /// <summary>각 판본에서 같은 풀과 해시를 재사용하고 행별 TYPE/프레임·후보만 준비한다.</summary>
    private sealed class Scene
    {
        /// <summary>원문 실행기와 같은24000 raw 슬롯이다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>원문 입력 단계별 후보 연결을 담는 실제 해시다.</summary>
        public RawSquidHash Hash { get; } = new();
        /// <summary>각 행의 발자국을 보충하는 실제 판본 TYPE 표다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>각 행의 원문 frame profile/default를 보충하는 메타 표다.</summary>
        public PriestPlainCanonType[] Frames { get; }
        /// <summary>같은 행의 현재 권한/다리·패턴 역할이다.</summary>
        public ConstructionClearState State { get; private set; } = new();
        /// <summary>독립 실행기의 범위/가상 삭제 관측 문자열이다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>풀은 판본마다 한 번만 만들고 객체/월드를 실행하지 않는다.</summary>
        public Scene(OriginalEdition edition)
        {
            Pool = new(24000, false, edition: edition); int count = edition == OriginalEdition.Patch1078 ? 188 : 171; Types = new OriginalTypeRecord[count]; Frames = new PriestPlainCanonType[count];
        }
        /// <summary>요청의 같은13DWORD 입력만 풀 외의 행별 표에 보충한다.</summary>
        public void Prepare(uint[] input)
        {
            Hash.Reset(); Events.Clear(); State = new() { Authority = input[6] != 0 };
            // C++ value 초기화와 같은 TYPE/메타 표를 행마다 준비한다.
            for (int index = 0; index < Types.Length; index++) { Types[index] = new(); Frames[index] = new(); }
            Types[(int)input[0]].FootX = unchecked((int)input[7]); Types[(int)input[0]].FootY = unchecked((int)input[8]); Types[102].FootX = unchecked((int)input[11]); Types[102].FootY = unchecked((int)input[12]); Frames[(int)input[0]] = new() { Frames = InputFrames(input[9]), DefaultFrame = unchecked((int)input[10]) };
        }
        /// <summary>기대 출력과 무관한 raw 후보를 지정한 해시 단계의 머리에 연결한다.</summary>
        public void Node(uint[] input)
        {
            bool patch = Pool.Edition == OriginalEdition.Patch1078; int sid = (int)input[0]; Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = (byte)input[1]; raw[patch ? 40 : 35] = (byte)input[2]; raw[patch ? 34 : 32] = (byte)input[5]; BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], input[3]); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], input[4]);
            if (patch) BinaryPrimitives.WriteUInt32LittleEndian(raw[36..], input[6]); else raw[34] = (byte)input[6];
            ref ushort head = ref Hash.Bucket((int)input[7], BitConverter.UInt32BitsToSingle(input[3]), BitConverter.UInt32BitsToSingle(input[4])); BinaryPrimitives.WriteUInt16LittleEndian(raw[4..], head); head = (ushort)sid;
        }
        /// <summary>삭제는 기록만 하며 원문 관찰처럼 실제 해시/슬롯을 제거하지 않는다.</summary>
        public ConstructionClearHooks Hooks() => new()
        {
            Destroy = (sid, flags) => Events.Add($"K:{sid}:{flags}"), Scan = area => Events.Add($"A:{area.Left}:{area.Top}:{area.Right}:{area.Bottom}"),
        };
    }
    /// <summary>PATCH420·CD 두 판본 각300행의 전체 사건 순서를 원문과 일치 대조한다.</summary>
    [Theory]
    [InlineData("originals", 420)]
    [InlineData("originalCD", 300)]
    [InlineData("original1037", 300)]
    public void MatchesOriginalClearObservations(string edition, int count)
    {
        string[][] rows = X86Fixture.Read("constructionclear"); Assert.Equal(1020, rows.Length); var scene = new Scene(edition == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072); int checkedRows = 0;
        // 각 독립 원문 입력의 요청/후보만 준비하고 출력 사건을 그대로 비교한다.
        foreach (string[] row in rows.Where(row => row[0] == edition))
        {
            uint[] input = row[1].Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(13, input.Length); scene.Prepare(input);
            if (row[2] != "-")
                // 실행기가 등록한 후보 순서대로 같은 해시 머리에 넣는다.
                foreach (string node in row[2].Split(';')) scene.Node(node.Split(',').Select(X86Fixture.UInt).ToArray());
            var body = new RawConstructionClear(scene.Pool, scene.Hash, scene.Types, scene.Frames, scene.State, scene.Hooks()); Assert.Same(scene.Pool, body.Pool);
            body.Clear(new(input[0], BitConverter.UInt32BitsToSingle(input[3]), BitConverter.UInt32BitsToSingle(input[4]), input[1], input[2], input[5])); Assert.True(row[3] == (scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events)), $"{edition} {checkedRows}: {row[1]} | {row[2]}\n기대: {row[3]}\n실제: {string.Join(';', scene.Events)}"); checkedRows++;
        }
        Assert.Equal(count, checkedRows);
    }
    /// <summary>발자국·지도 경계·정수/소수 위치에서 원문 넓은 정밀도/큰 쪽 bias를 확인한다.</summary>
    [Theory]
    [InlineData(20.5f, 21.25f, 1, 1, 20, 21, 21, 22)]
    [InlineData(20.5f, 21.25f, 3, 2, 18, 20, 21, 22)]
    [InlineData(20f, 21f, 1, 1, 20, 21, 20, 21)]
    [InlineData(.5f, .5f, 2, 2, 0, 0, 1, 1)]
    [InlineData(0f, 5f, 1, 1, 1, 5, 1, 5)]
    [InlineData(256f, 300f, 1, 1, 255, 255, 255, 255)]
    [InlineData(-3.5f, -2.5f, 2, 2, 1, 1, 1, 1)]
    public void CellAreaPreservesOriginalClampAndWideTruncation(float x, float y, int width, int height, int left, int top, int right, int bottom)
    {
        var area = RawConstructionClear.CellArea(x, y, width, height); Assert.Equal((left, top, right, bottom), (area.Left, area.Top, area.Right, area.Bottom));
    }
    /// <summary>decoder는 현재 패턴을 한 번 고르고 scan 뒤 후보의 현재 boss/다리 역할과 callable 사본을 사용한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CurrentPatternAuthorityAndBridgeAreReadAtOriginalPositions(bool other)
    {
        var scene = new Scene(OriginalEdition.Patch1078); scene.Prepare([100, 0, 0, 0, 0, 3, 1, 1, 1, 0, 0, 1, 1]); var events = new List<string>(); bool boss = true; var bridge = new UIntBox { Value = 101 }; scene.State.PatternTypes[0] = 100; scene.State.SharedBridgeType = bridge;
        scene.State.PatternTypesRead = () => { events.Add("Pattern"); return new uint[] { 107, 82, 94, 157, 131, 129, 140, 142 }; }; scene.State.SharedAuthority = () => { events.Add("Authority"); return boss; };
        scene.Node([50, other ? 102u : 100u, 1, BitConverter.SingleToUInt32Bits(20), BitConverter.SingleToUInt32Bits(21), 3, 1, 0]);
        var hooks = new ConstructionClearHooks { Scan = _ => { events.Add("Scan"); boss = false; bridge.Value = 100; }, Destroy = (sid, flags) => { Assert.Equal(50, sid); Assert.Equal(other ? 0u : RawConstructionClear.SamePieceFlag, flags); events.Add("Delete"); } };
        var body = new RawConstructionClear(scene.Pool, scene.Hash, scene.Types, scene.Frames, scene.State, hooks); hooks.Destroy = null; body.Clear(new(100, 20, 21, 0, 0, 3)); Assert.Equal(other ? new[] { "Pattern", "Scan", "Authority", "Delete" } : new[] { "Pattern", "Scan", "Delete" }, events);
    }
    /// <summary>필수 삭제 경계는 생성에서, 현재 물리 TYPE 범위는 decoder/관찰 전에 거부한다.</summary>
    [Fact]
    public void MissingDeleteAndInvalidTypeFailBeforeSelectedEffects()
    {
        var scene = new Scene(OriginalEdition.Patch1078); Assert.Throws<ArgumentException>(() => new RawConstructionClear(scene.Pool, scene.Hash, scene.Types, scene.Frames, scene.State, new()));
        var body = new RawConstructionClear(scene.Pool, scene.Hash, scene.Types, scene.Frames, scene.State, new() { Destroy = (_, _) => throw new IOException("미선택 삭제"), Scan = _ => throw new IOException("미선택 관찰") }); Assert.Throws<ArgumentOutOfRangeException>(() => body.Clear(new(uint.MaxValue, 0, 0, 0, 0, 0)));
    }
}
