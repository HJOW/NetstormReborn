using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 독립 x86 자료의 세계 요청/난수/현재 옵션·Player·역할 출력 전체를 비교한다.
namespace Netstorm.Core.Tests;

/// <summary>세계 부모의 원문354입력과 선택된 하위/제품 Even 보정 경계를 검증한다.</summary>
public sealed class WorldGeyserTests
{
    /// <summary>원문 DWORD 또는 signed 입력의 같은 하위32비트를 읽는다.</summary>
    private static uint N(string value) => value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToUInt32(value[2..], 16) : unchecked((uint)long.Parse(value, CultureInfo.InvariantCulture));
    /// <summary>정확한 네 float의16BYTE를 원본 순서로 직렬화한다.</summary>
    private static string Hex(FortRandomRectangle rectangle)
    {
        byte[] raw = new byte[16]; BinaryPrimitives.WriteSingleLittleEndian(raw, rectangle.Left); BinaryPrimitives.WriteSingleLittleEndian(raw.AsSpan(4), rectangle.Top); BinaryPrimitives.WriteSingleLittleEndian(raw.AsSpan(8), rectangle.Right); BinaryPrimitives.WriteSingleLittleEndian(raw.AsSpan(12), rectangle.Bottom); return Convert.ToHexStringLower(raw);
    }
    /// <summary>원문16열의 입력11열만 공급하고 요청 trace와 현재 전역의5출력 열 전부를 비교한다.</summary>
    [Fact]
    public void Original354InputsMatchEveryRequestRandomStateAndMutableGlobal()
    {
        int count = 0;
        // 매 행을 독립 세계/Player/옵션/타입 입력으로 구성한다.
        foreach (string[] row in X86Fixture.Read("world-geyser"))
        {
            Assert.Equal(16, row.Length); bool battle = N(row[0]) != 0; byte[] options = new byte[87], players = new byte[1620]; uint[] types = [100, 184, 101, 185]; options[6] = (byte)N(row[3]); options[17] = (byte)N(row[4]); options[18] = (byte)N(row[5]); options[9] = (byte)N(row[6]);
            // 예산이 읽는 실제+2c/숨김BYTE만 입력한다.
            for (int owner = 1; owner <= 8; owner++) { BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(owner * 180 + 0x2c), (N(row[1]) & (1u << (owner - 1))) != 0 ? 1u : 0u); options[62 + owner] = (N(row[2]) & (1u << (owner - 1))) != 0 ? (byte)128 : (byte)0; }
            uint alter = N(row[9]), consume = N(row[10]), timeCalls = 0, decorCalls = 0, popCalls = 0, densityCalls = 0, demoCalls = 0, demo = 0; List<string> trace = [];
            var hooks = new WorldGeyserHooks
            {
                Log = text => { Assert.Equal("Make Local Geysers\n", text); trace.Add("Log"); },
                Local = () => { trace.Add("Local"); if (alter == 1) { battle = true; options[9] = 1; } if (alter == 7) new uint[] { 101, 184, 100, 185 }.CopyTo(types, 0); },
                ConfigInt = (key, fallback) => { Assert.Equal("predictableGeysers", key); Assert.Equal(1, fallback); trace.Add("Config"); if (alter == 8) { options[18] = 1; options[17] = 3; options[6] = 0; } return unchecked((int)N(row[7])); },
                WallSeconds = () => { trace.Add("Time"); return BitConverter.UInt64BitsToDouble(ulong.Parse(row[8], CultureInfo.InvariantCulture)) + timeCalls++ * 0.125; },
                Budget = () => { trace.Add("Budget"); return RawWorldGeyserBounds.Budget(OriginalEdition.Patch1078, battle, players, options); },
                Density = () => { trace.Add("Density"); densityCalls++; if (alter == 10) { byte[] values = [1, 1, 2, 0, 3]; options[17] = values[Math.Min(densityCalls - 1, 4u)]; } return RawWorldGeyser.Density(options[17]); },
                Spacing = () => { trace.Add("Spacing"); return RawWorldGeyserSpacing.Spacing(options[6]); },
                Demo = () => { trace.Add("Demo"); demoCalls++; if (alter == 5) demo = demoCalls == 1 ? 1u : 0u; else if (alter == 9) demo = 1; return demo != 0 ? 1u : 0u; },
                Whole = () => { trace.Add("Whole"); return new(16.25f, 24.5f, 240.75f, 232.25f); },
                Partition = (cell, grid) => { trace.Add($"Part:{cell}:{grid}"); return new(cell * 10.25f, 24.5f, cell * 10.25f + 32.5f, 72.25f); },
                Decorate = (random, area, region, quantity, type, force) =>
                {
                    trace.Add($"Decor:{random.State()}:{Hex(area)}:{region},{quantity},{type},{force}"); decorCalls++;
                    if (alter == 2 && decorCalls == 1) options[9] = 0; if (alter == 6 && decorCalls == 1) types[3] = 100; if (consume != 0) random.SetState(unchecked(random.State() + 0x10203));
                },
                Populate = (quantity, random, area, flags) =>
                {
                    trace.Add($"Pop:{unchecked((uint)quantity)}:{random.State()}:{Hex(area)}:{flags.ExcludePlayers},{flags.AllowLand},{flags.AllowVoid}"); popCalls++;
                    if (alter == 3 && popCalls == 1) { options[18] = 1; options[17] = 3; } if (alter == 4 && popCalls == 1) { BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(2 * 180 + 0x2c), 0); options[63] = 1; } if (consume != 0) random.SetState(unchecked(random.State() + 0x10203));
                },
            };
            new RawWorldGeyser(OriginalEdition.Patch1078, new() { Battle = () => battle, Options = options, DecorationTypes = types }, hooks).Generate();
            string[] actual = [string.Join(';', trace), Convert.ToHexStringLower(options), Convert.ToHexStringLower(players), string.Join(',', types), demo.ToString(CultureInfo.InvariantCulture)]; Assert.Equal(row.Skip(11), actual); count++;
        }
        Assert.Equal(354, count);
    }
    /// <summary>선택되지 않은 하위는 요구하지 않고 로그/로컬 효과 뒤의 누락만 거부한다.</summary>
    [Fact]
    public void SelectedHooksKeepEarlierEffectsAndCurrentBattle()
    {
        bool battle = false; byte[] options = new byte[87]; List<string> trace = []; var state = new WorldGeyserState { Battle = () => battle, Options = options, DecorationTypes = new uint[] { 100, 184, 101, 185 } }; var hooks = new WorldGeyserHooks { Log = _ => trace.Add("L") };
        Assert.Throws<InvalidOperationException>(() => new RawWorldGeyser(OriginalEdition.Patch1078, state, hooks).Generate()); Assert.Equal(new[] { "L" }, trace);
        hooks = hooks with { Local = () => trace.Add("O"), ConfigInt = (_, _) => 1, Budget = () => 0, Density = () => 0, Spacing = () => 3 };
        trace.Clear(); new RawWorldGeyser(OriginalEdition.Patch1078, state, hooks).Generate(); Assert.Equal(new[] { "L", "O" }, trace);
        battle = true; options[9] = 1; trace.Clear(); Assert.Throws<InvalidOperationException>(() => new RawWorldGeyser(OriginalEdition.Patch1078, state, hooks).Generate()); Assert.Equal(new[] { "L", "O" }, trace);
    }
    /// <summary>원문 네 선택과 실제 밀도 값을 구별한다.</summary>
    [Theory]
    [InlineData((byte)0, -1)]
    [InlineData((byte)1, 0)]
    [InlineData((byte)2, 1)]
    [InlineData((byte)3, 2)]
    public void DensityUsesOriginalTable(byte selection, int density) => Assert.Equal(density, RawWorldGeyser.Density(selection));
    /// <summary>NB04는 아홉 구역을 한 번씩 방문하며 배치 난수와 독립된 시각 seed만 사용한다.</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(10.0)]
    public void ProductEvenShuffleKeepsPopulationSeedAndChangesLastCell(double time)
    {
        // 경계에서 순서/배치 seed만 관측하고 셔플 기대 배열을 재계산하지 않는다.
        int[] Run(double wall)
        {
            byte[] options = new byte[87]; options[18] = 2; List<int> seen = []; List<uint> seeds = []; int times = 0;
            new RawWorldGeyser(OriginalEdition.Patch1078, new() { Battle = () => true, Options = options, DecorationTypes = new uint[4], ShuffleEvenCells = true }, new()
            {
                Log = _ => seen.Clear(), Local = () => Assert.Empty(seen), ConfigInt = (_, _) => 1, Budget = () => 20, Density = () => 0, Spacing = () => 5,
                WallSeconds = () => { times++; return wall; }, Partition = (cell, grid) => { Assert.Equal(3, grid); seen.Add(cell); return new(cell, 0, 1, 1); }, Populate = (_, random, _, _) => seeds.Add(random.State()),
            }).Generate();
            Assert.Equal(1, times); Assert.Equal(Enumerable.Range(1, 9), seen.Order()); Assert.Equal(9, seeds.Count); Assert.All(seeds, seed => Assert.Equal(0xfedu, seed)); return seen.ToArray();
        }
        int[] first = Run(time); Assert.Equal(first, Run(time)); Assert.NotEqual(first, Run(time + 1));
    }
    /// <summary>판본/물리 폭/밀도 범위는 거부하고 구성 시 현재 전역을 조회하지 않는다.</summary>
    [Fact]
    public void PhysicalGuardsNeverQueryCurrentStateAtConstruction()
    {
        var state = new WorldGeyserState { Battle = () => throw new IOException("구성 시 현재 전투 조회"), Options = new byte[87], DecorationTypes = new uint[4] };
        _ = new RawWorldGeyser(OriginalEdition.Patch1078, state, new());
        Assert.Throws<ArgumentException>(() => new RawWorldGeyser(OriginalEdition.Cd1072, state, new())); Assert.Throws<ArgumentException>(() => new RawWorldGeyser(OriginalEdition.Patch1078, state with { Options = new byte[86] }, new())); Assert.Throws<ArgumentException>(() => new RawWorldGeyser(OriginalEdition.Patch1078, state with { DecorationTypes = new uint[3] }, new())); Assert.Throws<ArgumentOutOfRangeException>(() => RawWorldGeyser.Density(4));
    }
}
