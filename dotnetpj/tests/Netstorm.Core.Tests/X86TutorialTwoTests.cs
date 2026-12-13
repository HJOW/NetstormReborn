using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

namespace Netstorm.Core.Tests; // 튜토리얼 2를 독립 원본 기계어 관측과 비교한다.

/// <summary>실제 10.78 관측 346행의 상태·옵션·호출 순서를 확인한다.</summary>
public sealed class X86TutorialTwoTests
{
    /// <summary>원본 DWORD를 부호를 보존한 32비트 값으로 읽는다.</summary>
    private static uint Word(string text) => uint.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>원본 QWORD 비트를 double로 읽는다.</summary>
    private static double Double(string text) => BitConverter.UInt64BitsToDouble(ulong.Parse(text, CultureInfo.InvariantCulture));
    /// <summary>원본 14개 필드의 입력 비트를 공통 게이트 상태로 읽는다.</summary>
    private static MissionFrameGateState GateState(string text)
    {
        string[] v = text.Split(','); Assert.Equal(14, v.Length);
        return new()
        {
            Stage = unchecked((int)Word(v[0])), StageDirty = Word(v[1]), TutorialNumber = Word(v[2]), Demo = Word(v[3]),
            StartSeconds = Double(v[4]), NextStageSeconds = Double(v[5]), DelaySeconds = BitConverter.UInt32BitsToSingle(Word(v[6])),
            LockFrames = unchecked((int)Word(v[7])), Started = Word(v[8]), DemoEndSeconds = Double(v[9]), TimerSeconds = Double(v[10]),
            TellAtSeconds = Double(v[11]), ScriptPaused = Word(v[12]), ClearFrames = unchecked((int)Word(v[13]))
        };
    }

    /// <summary>원본 관측과 같은 필드 순서 및 비트로 현재 게이트를 직렬화한다.</summary>
    private static string Snapshot(MissionFrameGateState s) => string.Join(',', new ulong[]
    {
        unchecked((uint)s.Stage), s.StageDirty, s.TutorialNumber, s.Demo, BitConverter.DoubleToUInt64Bits(s.StartSeconds),
        BitConverter.DoubleToUInt64Bits(s.NextStageSeconds), BitConverter.SingleToUInt32Bits(s.DelaySeconds), unchecked((uint)s.LockFrames),
        s.Started, BitConverter.DoubleToUInt64Bits(s.DemoEndSeconds), BitConverter.DoubleToUInt64Bits(s.TimerSeconds),
        BitConverter.DoubleToUInt64Bits(s.TellAtSeconds), s.ScriptPaused, unchecked((uint)s.ClearFrames)
    });

    /// <summary>원본 각 행의 현재 물리·게이트·효과를 조립하고 원본 반환 및 전체 변경을 대조한다.</summary>
    [Fact]
    public void NativeFixtureMatchesStateAndCallOrder()
    {
        string[][] rows = X86Fixture.Read("tutorial-two"); Assert.Equal(346, rows.Length);
        // 모든 행은 서로 독립인 원본 풀과 장부에서 시작한다.
        X86Fixture.CheckRows(rows, row =>
        {
            Assert.Equal(27, row.Length); var pool = new RawSidPool(32768);
            var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            types[71].Flags2 = 0x20; types[85].Flags2 = 0x4000; types[123].Flags2 = 0x200;
            pool.PhysicalMemory.Span[pool.SlotStride + 10] = 71; pool.PhysicalMemory.Span[2 * pool.SlotStride + 10] = 123;
            var storage = new RawTotalMadeStorage(); storage.LocalSecondaryCounts[123] = Word(row[10]);
            storage.LocalSecondaryCounts[85] = Word(row[11]); storage.LocalSecondaryCounts[71] = Word(row[12]);
            uint[] restrictions = new uint[256]; restrictions[85] = Word(row[18]);
            var made = new TotalMade(types, storage, restrictions); var state = GateState(row[9]);
            uint depth = Word(row[3]), selected = Word(row[13]), mutation = Word(row[8]);
            double now = Double(row[2]); bool production = Word(row[14]) != 0, tellResult = Word(row[15]) != 0;
            var trace = new List<string>(); var changed = new HashSet<string>();
            // 실제 외부 효과의 첫 호출에서만 원본 fixture가 지정한 공유 입력을 바꾼다.
            void Effect(string kind)
            {
                trace.Add(kind); if (!changed.Add(kind)) return;
                if (mutation == 1 && kind == "R") storage.LocalSecondaryCounts[123] = 1;
                else if (mutation == 2 && kind == "Tell") production = true;
                else if (mutation == 3 && kind == "Z") state.TimerSeconds = 99;
                else if (mutation == 4 && kind == "K") { depth = 3; state.ScriptPaused = 7; }
            }
            var gate = new MissionFrameGate(state, new()
            {
                GameSeconds = () => now, Paused = () => { Effect("Q"); return depth != 0; }, Pause = () => { Effect("P"); depth++; },
                Resume = () => throw new InvalidOperationException("직접 판정에서 Resume"), CheckOutcome = () => throw new InvalidOperationException(),
                DialogsClear = () => throw new InvalidOperationException(), KnowledgeOpen = () => throw new InvalidOperationException(),
                GuideOpen = () => throw new InvalidOperationException(), BlockingGumpOpen = () => throw new InvalidOperationException(),
                TellStage = () => throw new InvalidOperationException(), TellAt = () => throw new InvalidOperationException(),
                EndDemo = () => throw new InvalidOperationException(), Tutorial = (_, _) => throw new InvalidOperationException()
            });
            byte[] options = Convert.FromHexString(row[16]); var deny = new IntBox { Value = unchecked((int)Word(row[17])) };
            var body = new TutorialTwo(pool, types, made, gate, new()
            {
                BattleOptions = options, DenySalvage = deny, WorkshopType = () => 85, ArcherType = () => 71, SalvageCommand = () => 0x01230000
            }, new()
            {
                GameSeconds = () => now, RefreshEnergyRange = () => Effect("R"), Selected = () => { Effect("S"); return selected; },
                ProductionContains = type => { Assert.Equal(71u, type); Effect("C71"); return production; },
                ResetSelection = () => { Effect("Z"); selected = 0; }, ClearSelection = () => { Effect("X"); selected = 0; },
                Tell = name => { Assert.Equal("NotVortex", name); Effect("Tell"); return tellResult; }, CloseTransient = () => Effect("K")
            });
            uint result = body.Handle(Word(row[1]));
            return result == Word(row[22]) && Snapshot(state) == row[19] && depth == Word(row[20]) && string.Join(',', trace) == row[21] &&
                options.SequenceEqual(Convert.FromHexString(row[23])) && unchecked((uint)deny.Value) == Word(row[24]) &&
                restrictions[85] == Word(row[25]) && selected == Word(row[26]);
        });
    }
}
