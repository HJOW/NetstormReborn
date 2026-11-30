using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문998입력의 위치/발자국·기본53비트 절삭과 현재 전역/전체 물리를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>예상 출력과 구별한 현재 원문 입력/경계 효과만 제공한다.</summary>
public sealed class RawCarrierDropPointTests
{
    /// <summary>관측한 DWORD를 문화권에 관계없이 원문 순서의 문자열로 기록한다.</summary>
    private static string Csv(params uint[] values) => string.Join(',', values.Select(value => value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    /// <summary>두 float 결과를 산술 없이 실제 저장 비트로 기록한다.</summary>
    private static string Bits((float X, float Y) point) => Csv(BitConverter.SingleToUInt32Bits(point.X), BitConverter.SingleToUInt32Bits(point.Y));
    /// <summary>원문 기대값을 계산에 공급하지 않는18DWORD·현재 TYPE/전역·효과 입력이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 raw50 슬롯을 보존하는 실제 PATCH 풀이다.</summary>
        public RawSidPool Pool { get; } = new(24000);
        /// <summary>외부 효과 뒤 같은 항목에서 foot/genus를 다시 읽는188TYPE다.</summary>
        public OriginalTypeRecord[] Types { get; } = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>현재 지도 한계/실패점을 효과가 바꿀 수 있는 동일 상태다.</summary>
        public CarrierDropPointState State { get; } = new();
        /// <summary>operation,x,y,owner,genus,footX/Y,centerX/Y,limit,invalidX/Y,성공순번/반환,변경,argument/flags/owner 순서다.</summary>
        public uint[] Input { get; private set; } = [];
        /// <summary>실제로 호출된 배치/중심 경계 인수의 순서다.</summary>
        public List<string> Trace { get; } = [];
        /// <summary>명시 배치 경계의 현재 호출 순번이다.</summary>
        private uint _queries;
        /// <summary>기대값과 별개로 원문 전체A5 슬롯과 지정 필드/현재 전역만 초기화한다.</summary>
        public void Prepare(string text)
        {
            Input = text.Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(18, Input.Length); _queries = 0; Trace.Clear(); Span<byte> raw = Pool.RawSlot(50); raw.Fill(0xa5); raw[10] = 158; raw[34] = unchecked((byte)Input[3]); BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], Input[1]); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], Input[2]);
            Types[123].Flags2 = Input[4]; Types[123].FootX = unchecked((int)Input[5]); Types[123].FootY = unchecked((int)Input[6]); State.MapLimit = unchecked((int)Input[9]); State.InvalidPoint = (BitConverter.UInt32BitsToSingle(Input[10]), BitConverter.UInt32BitsToSingle(Input[11]));
        }
        /// <summary>원문에 선언된 현재 변경/반환과 중심 입력만 제공하며 위치/반복을 계산하지 않는다.</summary>
        public CarrierDropPointHooks Hooks() => new()
        {
            MayPlace = query =>
            {
                _queries++; Trace.Add("P," + Csv(query.Type, query.Argument, BitConverter.SingleToUInt32Bits(query.X), BitConverter.SingleToUInt32Bits(query.Y), query.Flags, query.Owner, query.Mode));
                if (_queries == 1)
                {
                    uint mutation = Input[14]; Span<byte> raw = Pool.RawSlot(50);
                    if (mutation is 1 or 8) raw[34] = unchecked((byte)(Input[3] + 3));
                    if (mutation == 2) { Types[123].FootX = 0; Types[123].FootY = 0; }
                    if (mutation is 3 or 8) { Types[123].FootX = 3; Types[123].FootY = 3; }
                    if (mutation is 4 or 8) State.MapLimit = 64;
                    if (mutation is 5 or 8) State.InvalidPoint = (17.25f, 18.5f);
                    if (mutation == 6) { BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 99); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], -77); }
                    if (mutation == 7) Types[123].Flags2 = 0x100;
                    if (mutation == 9) Types[123].FootY = 1;
                }
                return _queries == Input[12] && Input[13] != 0;
            },
            Center = sid => { Trace.Add("C," + Csv((uint)sid)); return (BitConverter.UInt32BitsToSingle(Input[7]), BitConverter.UInt32BitsToSingle(Input[8])); },
        };
        /// <summary>원문이 관측한 현재 지도/실패점/TYPE 여섯DWORD를 읽기만 한다.</summary>
        public string Snapshot() => Csv(unchecked((uint)State.MapLimit), BitConverter.SingleToUInt32Bits(State.InvalidPoint.X), BitConverter.SingleToUInt32Bits(State.InvalidPoint.Y), Types[123].Flags2, unchecked((uint)Types[123].FootX), unchecked((uint)Types[123].FootY));
    }
    /// <summary>위치/발자국742입력의 실제 결과·전체 호출·현재 전역/전체50BYTE를 전수 대조한다.</summary>
    [Fact]
    public void Original742FindAndFootprintInputsMatchAllEffectsAndCurrentState()
    {
        var scene = new Scene(); int count = 0;
        // 각 행의 독립 원문 입력을 다시 준비하며 기대 열을 제품에 전달하지 않는다.
        foreach (string[] row in X86Fixture.Read("carrier-drop-point"))
        {
            Assert.Equal(6, row.Length); if (row[0].StartsWith("2,", StringComparison.Ordinal)) continue; scene.Prepare(row[0]); var body = new RawCarrierDropPoint(scene.Pool, scene.Types, scene.State, scene.Hooks()); uint[] input = scene.Input;
            var point = input[0] == 0 ? body.Find(50, 123) : body.FindFootprint(123, input[15], BitConverter.UInt32BitsToSingle(input[1]), BitConverter.UInt32BitsToSingle(input[2]), input[16], input[17]);
            Assert.Equal(row[1], Bits(point)); Assert.Equal(row[2], scene.Trace.Count == 0 ? "-" : string.Join(';', scene.Trace)); Assert.Equal(row[3], scene.Snapshot()); Assert.Equal(row[4], Convert.ToHexStringLower(scene.Pool.Slot(50))); count++;
        }
        Assert.Equal(742, count);
    }
    /// <summary>비유한/거대한 값·하위DWORD 경계256입력은 기본53비트와 대조하고64비트 차이31행을 보존한다.</summary>
    [Fact]
    public void Original256SnapInputsUse53BitDefaultAndPreserve31PrecisionDifferences()
    {
        int count = 0, different = 0;
        // 원문 두 정밀도의 차이를 기대값 재생성이나 반올림 함수로 숨기지 않는다.
        foreach (string[] row in X86Fixture.Read("carrier-drop-point"))
        {
            if (!row[0].StartsWith("2,", StringComparison.Ordinal)) continue; uint[] input = row[0].Split(',').Select(X86Fixture.UInt).ToArray(); Assert.Equal(row[1], Bits(RawCarrierDropPoint.Snap((BitConverter.UInt32BitsToSingle(input[1]), BitConverter.UInt32BitsToSingle(input[2])))));
            if (row[5] != "-") { Assert.NotEqual(row[1], row[5]); different++; } count++;
        }
        Assert.Equal(256, count); Assert.Equal(31, different);
    }
    /// <summary>실제 선택된 큰 경계·TYPE/SID·빈TYPE 계약을 명시 거부하고 미선택 경계는 요구하지 않는다.</summary>
    [Fact]
    public void SelectedMissingBoundariesAndPhysicalRangesAreRejected()
    {
        var scene = new Scene(); scene.Prepare("0,1109450752,1112211456,1,0,2,3,0,0,256,0,0,0,1,0,0,0,1"); var body = new RawCarrierDropPoint(scene.Pool, scene.Types, scene.State, new()); Assert.Same(scene.Pool, body.Pool);
        Assert.Throws<InvalidOperationException>(() => body.Find(50, 123)); scene.Types[123].Flags2 = 0x100; Assert.Throws<InvalidOperationException>(() => body.Find(50, 123)); Assert.Throws<ArgumentOutOfRangeException>(() => body.Find(50, 188)); Assert.Throws<ArgumentOutOfRangeException>(() => body.Find(24000, 123)); Assert.Throws<InvalidOperationException>(() => body.FindFootprint(123, 0, 20, 30, 0, 1)); Assert.Throws<ArgumentException>(() => new RawCarrierDropPoint(scene.Pool, [], scene.State, new()));
        scene.Types[123].FootX = 0; Assert.Equal(scene.State.InvalidPoint, body.FindFootprint(123, 0, 20, 30, 0, 1));
    }
}
