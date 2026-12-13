using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

namespace Netstorm.Core.Tests; // 두 원본의 전체 미션 사건 순서와 현재 물리를 대조한다.

/// <summary>전체 승패 Check의 원본 결과·콜백 상태를 검증한다.</summary>
public sealed class MissionOutcomeEvaluationTests
{
    /// <summary>쉼표로 기록된 원본 DWORD 목록을 읽는다.</summary>
    private static uint[] Numbers(string value) => value.Length == 0 || value == "-" ? [] : value.Split(',').Select(item => unchecked((uint)long.Parse(item, CultureInfo.InvariantCulture))).ToArray();
    /// <summary>원본 43개 잠금의 순서로 현재 같은 상자를 반환한다.</summary>
    private static UIntBox[] Latches(MissionOutcomeState state)
    {
        var boxes = new List<UIntBox>();
        // 중립을 제외한 각 Player의 원본 잠금 순서를 보존한다.
        for (int player = 1; player <= 8; player++)
        {
            var item = state.Latches[player]; boxes.AddRange([item.TempleDead, item.TempleHalfDead, item.PriestDead, item.PriestCaptured, item.PriestSaved]);
        }
        boxes.AddRange([state.GoodTeamDead, state.BadTeamDead, state.Failed]); return boxes.ToArray();
    }
    /// <summary>원본 효과 당시 관측한 현재 입력과 잠금을 같은 순서로 기록한다.</summary>
    private static string Snapshot(MissionOutcomeState state, PriestPostPopState priests)
    {
        string flags = string.Join(',', state.Players.Select(player => player.Flags));
        string temples = string.Join(',', state.Players.Select(player => player.Temple));
        return $"{state.LocalPlayer},{state.Demo},{state.TellBlocked}/{flags}/{temples}/{string.Join(',', priests.GetOwnerState())}/{string.Join(',', Latches(state).Select(box => box.Value))}";
    }
    /// <summary>독립 원본이 지정한 콜백 중 현재 입력 변경만 같은 시점에 적용한다.</summary>
    private static void Mutate(string kind, uint mutation, HashSet<string> done, MissionOutcomeState state, PriestPostPopState priests)
    {
        if (!done.Add(kind)) return;
        if (kind == "section" && mutation == 1) { state.LocalPlayer = 2; state.Players[2].Flags = 0; priests.GetOwnerState()[1] = 2; state.Players[1].Temple = 0; }
        else if (kind == "close" && mutation == 2) { state.TellBlocked = 1; state.Demo = 1; priests.GetOwnerState()[1] = 1; }
        else if (kind == "stop" && mutation == 3) { state.Latches[1].TempleHalfDead.Value = 7; priests.GetOwnerState()[2] = 2; }
        else if (kind == "region" && mutation == 4) state.LocalPlayer = 2;
    }

    /// <summary>두 판본 전체 Check 344행의 사건·상태·콜백 순서를 대조한다.</summary>
    [Fact]
    public void CheckMatchesBothOriginalExecutables()
    {
        var rows = X86Fixture.Read("missionoutcome").Where(row => row[1] == "Check").ToArray(); Assert.Equal(344, rows.Length);
        // 각 독립 관측은 별도 실제 풀·사제 목록과 미션 잠금으로 실행한다.
        foreach (string[] row in rows)
        {
            OriginalEdition edition = row[0] == "originals" ? OriginalEdition.Patch1078 : OriginalEdition.Cd1072;
            var pool = new RawSidPool(32768, edition: edition); var priests = new PriestPostPopState(); var state = new MissionOutcomeState();
            state.LocalPlayer = X86Fixture.UInt(row[2]); state.Demo = X86Fixture.UInt(row[3]); state.TellBlocked = X86Fixture.UInt(row[4]);
            uint[] flags = Numbers(row[9]), temples = Numbers(row[10]), statuses = Numbers(row[11]), allies = Numbers(row[12]), latches = Numbers(row[13]);
            // 중립을 포함한 원본 Player·사제 상태와 방향별 동맹을 채운다.
            for (int player = 0; player < 9; player++) { state.Players[player].Flags = checked((byte)flags[player]); state.Players[player].Temple = temples[player]; priests.OwnerState[player] = statuses[player]; }
            allies.CopyTo(state.Allies, 0); UIntBox[] boxes = Latches(state);
            // 각 잠금의 비영 원본 DWORD도 그대로 유지한다.
            for (int index = 0; index < boxes.Length; index++) boxes[index].Value = latches[index];
            priests.Priests.Entries = Numbers(row[14]); priests.Priests.Count = (uint)priests.Priests.Entries.Length;
            var maximum = new Dictionary<byte, int>();
            // 독립 관측에 명시된 Form 필드만 같은 풀의 현재 바이트에 쓴다.
            foreach (string item in row[15].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                uint[] node = Numbers(item); Span<byte> raw = pool.PhysicalMemory.Span.Slice(checked((int)node[0] * pool.SlotStride), pool.SlotStride);
                raw[10] = checked((byte)node[1]); raw[11] = checked((byte)node[2]); raw[edition == OriginalEdition.Patch1078 ? 34 : 32] = checked((byte)node[3]);
                if (edition == OriginalEdition.Patch1078) BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(26, 4), node[4]);
                else BinaryPrimitives.WriteUInt16LittleEndian(raw.Slice(26, 2), unchecked((ushort)node[4]));
                BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(14, 4), node[6]); BinaryPrimitives.WriteUInt32LittleEndian(raw.Slice(18, 4), node[7]);
                maximum[checked((byte)node[1])] = unchecked((int)node[5]);
            }
            uint mutation = X86Fixture.UInt(row[6]); var done = new HashSet<string>(); var trace = new List<string>();
            // 콜백마다 원본이 관측한 상태를 기록한 다음 지정된 변경을 수행한다.
            void Change(string kind) => Mutate(kind, mutation, done, state, priests);
            var hooks = new MissionOutcomeHooks
            {
                MaximumHitPoints = sid => maximum[pool.Slot(checked((int)sid))[10]],
                RegionOwner = (x, y) => { trace.Add($"region:{BitConverter.SingleToUInt32Bits(x)},{BitConverter.SingleToUInt32Bits(y)}#{Snapshot(state, priests)}"); Change("region"); return X86Fixture.UInt(row[7]); },
                Section = name => { trace.Add($"section:{name}#{Snapshot(state, priests)}"); Change("section"); return X86Fixture.UInt(row[5]) != 0; },
                CloseTransient = () => { trace.Add("close#" + Snapshot(state, priests)); Change("close"); },
                OnSection = () => { trace.Add("stop#" + Snapshot(state, priests)); Change("stop"); },
                InvalidPlayerAssert = player => trace.Add($"assert:{player}#{Snapshot(state, priests)}")
            };
            new MissionOutcomeEvaluation(pool, priests, state, hooks).Check();
            Assert.Equal(row[16], Snapshot(state, priests)); Assert.Equal(row[17], string.Join('|', trace));
        }
    }
    /// <summary>실제 Player 바이트와 방향별 동맹을 독립 상태 사본 대신 매번 읽는다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)]
    [InlineData(OriginalEdition.Cd1072)]
    public void CurrentPlayersAndMutualAlliancesAreReadWithoutCopies(OriginalEdition edition)
    {
        var pool = new RawSidPool(32768, edition: edition); var priests = new PriestPostPopState();
        int stride = edition == OriginalEdition.Patch1078 ? 180 : 172; byte[] players = new byte[9 * stride];
        players[stride + 0x50] = 0x22; players[2 * stride + 0x50] = 0x22;
        uint[] allies = new uint[81]; allies[1 * 9 + 1] = 1; allies[1 * 9 + 2] = 7;
        var sections = new List<string>();
        var hooks = new MissionOutcomeHooks
        {
            MaximumHitPoints = _ => 100, RegionOwner = (_, _) => 0,
            Section = name => { sections.Add(name); return false; }, CloseTransient = () => { }, OnSection = () => { }
        };
        var first = new MissionOutcomeState { LocalPlayer = 8, Demo = 9, TellBlocked = 9 };
        var evaluation = new MissionOutcomeEvaluation(pool, priests, first, hooks);
        evaluation.BindCurrentInputs(new() { Players = players, Allies = allies, LocalPlayer = () => 1, Demo = () => 0, TellBlocked = () => 0 });
        evaluation.Check();
        Assert.Contains("ai2TempleDead", sections); Assert.Equal(0u, first.BadTeamDead.Value);
        allies[2 * 9 + 1] = 9; sections.Clear();
        var second = new MissionOutcomeState { LocalPlayer = 8, TellBlocked = 9 };
        evaluation = new MissionOutcomeEvaluation(pool, priests, second, hooks);
        evaluation.BindCurrentInputs(new() { Players = players, Allies = allies, LocalPlayer = () => 1, Demo = () => 0, TellBlocked = () => 0 });
        evaluation.Check();
        Assert.Contains("BadTeamDead", sections); Assert.Equal(1u, second.BadTeamDead.Value);
    }
}
