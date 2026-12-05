using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 원문820입력의 좌표16BYTE·공유 여백·현재 모드·외부 호출 순서를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>범위를 재계산한 기대값 대신 독립 x86 결과와 실제 변경/실패 경계를 검사한다.</summary>
public sealed class WorldGeyserBoundsTests
{
    /// <summary>signed 값과0x DWORD를 원래 하위32비트로 읽는다.</summary>
    private static uint Number(string value) => value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToUInt32(value[2..], 16) : unchecked((uint)long.Parse(value, CultureInfo.InvariantCulture));
    /// <summary>원본 네 float 비트만 낮은BYTE부터 직렬화한다.</summary>
    private static string Hex(FortRandomRectangle rectangle)
    {
        byte[] bytes = new byte[16]; BinaryPrimitives.WriteSingleLittleEndian(bytes, rectangle.Left); BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(4), rectangle.Top); BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(8), rectangle.Right); BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(12), rectangle.Bottom); return Convert.ToHexStringLower(bytes);
    }
    /// <summary>원문23열의 입력17열만 실행에 쓰고 독립 출력6열 전체를 비교한다.</summary>
    [Fact]
    public void Original820InputsMatchCoordinatesMarginBudgetAndCurrentHookOrder()
    {
        int count = 0;
        // 모드/옵션/지도/여백/Player를 사례마다 독립 초기화한다.
        foreach (string[] row in X86Fixture.Read("world-geyser-bounds"))
        {
            Assert.Equal(23, row.Length); bool mission = Number(row[1]) != 0, battle = Number(row[16]) != 0; byte size = unchecked((byte)Number(row[2]));
            var margin = new IntBox { Value = 0x12345678 }; var limit = new IntBox { Value = 256 }; uint calls = 0, alter = Number(row[13]); List<string> trace = [];
            var hooks = new WorldGeyserBoundsHooks
            {
                ChunkBounds = region =>
                {
                    trace.Add("C," + region.ToString(CultureInfo.InvariantCulture)); calls++;
                    if (calls == 1) { if (alter is 1 or 5) mission = true; else if (alter == 2) mission = false; else if (alter == 3) size = 3; else if (alter == 4) size = 0; }
                    else if (calls == 2 && alter == 5) mission = false;
                    int at = region == 0 ? 5 : 9; return new(unchecked((int)Number(row[at])), unchecked((int)Number(row[at + 1])), unchecked((int)Number(row[at + 2])), unchecked((int)Number(row[at + 3])));
                },
                Spacing = () => { trace.Add("S"); return RawWorldGeyserSpacing.Spacing(size); },
            };
            var body = new RawWorldGeyserBounds(OriginalEdition.Patch1078, new() { MissionPost = () => mission, MapLimit = limit, SpacingMargin = margin }, hooks);
            string rectangle = "a5a5a5a5a5a5a5a5a5a5a5a5a5a5a5a5"; int budget = 0;
            if (row[0] == "B")
            {
                byte[] players = new byte[9 * 0xb4], options = new byte[87]; uint present = Number(row[14]), hidden = Number(row[15]);
                // owner0와 flags50를 비영 입력으로 넣어 실제+2c/숨김 관문과 구별한다.
                for (int owner = 0; owner < 9; owner++)
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(owner * 0xb4 + 0x2c), owner == 0 || (present & (1u << (owner - 1))) != 0 ? 0x80000000u : 0u); players[owner * 0xb4 + 0x50] = 0xff;
                    if (owner != 0) options[62 + owner] = (hidden & (1u << (owner - 1))) != 0 ? (byte)0x80 : (byte)0;
                }
                budget = RawWorldGeyserBounds.Budget(OriginalEdition.Patch1078, battle, players, options);
            }
            else rectangle = Hex(row[0] == "W" ? body.Whole() : body.Partition(unchecked((int)Number(row[3])), unchecked((int)Number(row[4]))));
            string[] actual = [rectangle, unchecked((uint)margin.Value).ToString(CultureInfo.InvariantCulture), budget.ToString(CultureInfo.InvariantCulture), trace.Count == 0 ? "-" : string.Join(';', trace), mission ? "1" : "0", size.ToString(CultureInfo.InvariantCulture)];
            Assert.Equal(row.Skip(17), actual); count++;
        }
        Assert.Equal(820, count);
    }
    /// <summary>미선택 하위는 요구하지 않고 fallback/오류 앞의 청크 효과와 공유 여백을 보존한다.</summary>
    [Fact]
    public void SelectedHooksKeepCurrentReferencesAndFailurePrefix()
    {
        bool mission = true; var limit = new IntBox { Value = 256 }; var margin = new IntBox { Value = 17 }; List<int> regions = [];
        var state = new WorldGeyserBoundsState { MissionPost = () => mission, MapLimit = limit, SpacingMargin = margin };
        var body = new RawWorldGeyserBounds(OriginalEdition.Patch1078, state, new() { ChunkBounds = region => { regions.Add(region); return new(2, 3, 13, 12); } });
        Assert.Empty(regions); body.Whole(); Assert.Equal(new[] { 0, 1 }, regions); Assert.Equal(17, margin.Value);
        regions.Clear(); body.Partition(1, 0); Assert.Equal(new[] { 0, 0, 1 }, regions);
        mission = false; regions.Clear(); Assert.Throws<InvalidOperationException>(() => body.Whole()); Assert.Equal(new[] { 0 }, regions); Assert.Equal(17, margin.Value);
        regions.Clear(); Assert.Throws<ArgumentOutOfRangeException>(() => body.Partition(0, 0)); Assert.Equal(new[] { 0 }, regions);
        var changed = new RawWorldGeyserBounds(OriginalEdition.Patch1078, state, new() { ChunkBounds = region => region == 0 ? new(2, 3, 13, 12) : new(5, 1, 15, 14), Spacing = () => 6 });
        changed.Whole(); Assert.Equal(4, margin.Value); mission = true; Assert.Equal(new FortRandomRectangle(32, 16, 240, 224), changed.Whole());
        limit.Value = 16; Assert.Equal(new FortRandomRectangle(240, 224, 240, 224), changed.Whole());
    }
    /// <summary>기존 원문 예산과10차 보정은 별도 선택이며 스커미시 수는8명으로 제한한다.</summary>
    [Theory]
    [InlineData(0u, 0, 0)]
    [InlineData(1u, 11, 11)]
    [InlineData(6u, 36, 36)]
    [InlineData(7u, 35, 42)]
    [InlineData(8u, 32, 48)]
    [InlineData(uint.MaxValue, 32, 48)]
    public void SkirmishAndMonotoneBudgetRemainExplicit(uint count, int original, int corrected)
    {
        byte[] players = new byte[9 * 0xb4], options = new byte[87];
        Assert.Equal(original, RawWorldGeyserBounds.Budget(OriginalEdition.Patch1078, false, players, options, count)); Assert.Equal(corrected, RawWorldGeyserBounds.Budget(OriginalEdition.Patch1078, false, players, options, count, true));
        Assert.Equal(0, RawWorldGeyserBounds.Budget(OriginalEdition.Patch1078, true, players, options, count, true));
    }
    /// <summary>사용 전 물리 폭을 검증하며 선택된 청크 누락 전에 간격을 쓰지 않는다.</summary>
    [Fact]
    public void PhysicalShapesAndEditionAreRejectedWithoutCallingEffects()
    {
        var state = new WorldGeyserBoundsState { MissionPost = () => false, MapLimit = new(), SpacingMargin = new() { Value = 19 } };
        Assert.Throws<ArgumentException>(() => new RawWorldGeyserBounds(OriginalEdition.Cd1072, state, new()));
        var body = new RawWorldGeyserBounds(OriginalEdition.Patch1078, state, new() { Spacing = () => throw new IOException("선택되지 않은 간격") });
        Assert.Throws<InvalidOperationException>(() => body.Whole()); Assert.Equal(19, state.SpacingMargin.Value);
        Assert.Throws<ArgumentException>(() => RawWorldGeyserBounds.Budget(OriginalEdition.Patch1078, false, new byte[1619], new byte[87]));
        Assert.Throws<ArgumentException>(() => RawWorldGeyserBounds.Budget(OriginalEdition.Patch1078, false, new byte[1620], new byte[86]));
    }
}
