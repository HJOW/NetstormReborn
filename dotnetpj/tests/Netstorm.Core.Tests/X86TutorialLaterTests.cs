using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using Netstorm.Tests;

namespace Netstorm.Core.Tests; // 튜토리얼 3~6을 독립 원본 기계어 관측과 비교한다.

/// <summary>실제 10.78 관측 533행의 상태·옵션·호출 순서를 확인한다.</summary>
public sealed class X86TutorialLaterTests
{
    /// <summary>원본 DWORD를 부호를 보존한 32비트 값으로 읽는다.</summary>
    private static uint Word(string text) => uint.Parse(text, CultureInfo.InvariantCulture);
    /// <summary>원본 QWORD 비트를 double로 읽는다.</summary>
    private static double Double(string text) => BitConverter.UInt64BitsToDouble(ulong.Parse(text, CultureInfo.InvariantCulture));
    /// <summary>원본 타입 전역 주소의 고정 TYPE 번호다. 근거: cpppj TutorialLaterTests.cpp의 kTypeGlobals다.</summary>
    private static readonly IReadOnlyDictionary<uint, uint> TypeGlobals = new Dictionary<uint, uint>
    {
        [0x541174u] = 71, [0x541178u] = 72, [0x541184u] = 75, [0x541188u] = 76, [0x54118cu] = 77,
        [0x541190u] = 78, [0x541244u] = 123, [0x541258u] = 128, [0x541264u] = 131, [0x541268u] = 132,
        [0x54126cu] = 133, [0x541288u] = 140, [0x54128cu] = 141, [0x5412ecu] = 165,
    };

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

    /// <summary>원본 DWORD 필드를 해당 4바이트만 쓴다.</summary>
    private static void Put(RawSidPool pool, int sid, int offset, uint value, int width)
    {
        Span<byte> span = pool.PhysicalMemory.Span;
        // 값을 낮은 바이트부터 지정 폭만큼 객체 슬롯의 필드에 쓴다.
        for (int i = 0; i < width; i++) span[sid * pool.SlotStride + offset + i] = unchecked((byte)(value >> (8 * i)));
    }

    /// <summary>원본 float 필드를 해당 4바이트만 쓴다.</summary>
    private static void PutFloat(RawSidPool pool, int sid, int offset, float value) =>
        BinaryPrimitives.WriteSingleLittleEndian(pool.PhysicalMemory.Span.Slice(sid * pool.SlotStride + offset, 4), value);

    /// <summary>원본 각 행의 현재 물리·게이트·효과를 조립하고 원본 반환 및 전체 변경을 대조한다.</summary>
    [Fact]
    public void NativeFixtureMatchesStateAndCallOrder()
    {
        string[][] rows = X86Fixture.Read("tutorial-later").Where(row => row[0] != "input").ToArray();
        Assert.Equal(533, rows.Length);
        X86Fixture.CheckRows(rows, row =>
        {
            Assert.Equal(11, row.Length);
            ulong[] input = row[0].Split(',').Select(ulong.Parse).ToArray(); Assert.Equal(30, input.Length);
            var gate = new MissionFrameGateState
            {
                Stage = unchecked((int)(uint)input[1]), StageDirty = 7, Started = 1, StartSeconds = 2.0,
                LockFrames = unchecked((int)(uint)input[28]), TimerSeconds = BitConverter.UInt64BitsToDouble(input[25])
            };
            uint owner = 1, depth = unchecked((uint)input[27]), selected = unchecked((uint)input[21]);
            var trace = new List<string>(); var changed = new HashSet<string>();
            double now = BitConverter.UInt64BitsToDouble(input[26]);
            // 실제 외부 효과의 첫 호출에서만 원본 fixture가 지정한 공유 입력을 바꾼다.
            void Effect(string kind)
            {
                trace.Add(kind); if (!changed.Add(kind)) return;
                if (input[29] == 1 && kind.StartsWith('F')) owner = 2;
                else if (input[29] == 2 && kind.StartsWith('I')) input[5] = 0;
                else if (input[29] == 3 && kind == "S") selected = 2;
                else if (input[29] == 4 && kind.StartsWith('T')) gate.Stage = 'D';
                else if (input[29] == 5 && kind == "K") { depth = 3; gate.ScriptPaused = 7; }
            }
            var pool = new RawSidPool(32768);
            var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
            var players = new byte[9 * 180];
            Put(pool, 1, 10, (uint)input[9], 1); Put(pool, 1, 0x22, (uint)input[10], 1);
            PutFloat(pool, 1, 14, 12f);
            PutFloat(pool, 1, 18, 14f);
            Put(pool, 2, 10, (uint)input[12], 1);
            types[(int)(uint)input[9]].Flags2 = (uint)input[11];
            BinaryPrimitives.WriteUInt32LittleEndian(players.AsSpan(180 + 0x78, 4), (uint)input[19]);
            var storage = new RawTotalMadeStorage();
            Array.Fill(storage.GlobalCounts, (uint)input[6]); Array.Fill(storage.LocalCounts, (uint)input[7]);
            storage.GlobalCounts[123] = (uint)input[8];
            uint[] restrictions = new uint[256]; restrictions[165] = 9;
            var made = new TotalMade(types, storage, restrictions);
            var frame = new MissionFrameGate(gate, new()
            {
                GameSeconds = () => now, Paused = () => { Effect("Q"); return depth != 0; }, Pause = () => { Effect("P"); depth++; },
                Resume = () => throw new InvalidOperationException("직접 판정에서 Resume"),
                CheckOutcome = () => throw new InvalidOperationException("직접 판정에서 CheckOutcome"),
                DialogsClear = () => throw new InvalidOperationException("직접 판정에서 DialogsClear"),
                KnowledgeOpen = () => throw new InvalidOperationException("직접 판정에서 KnowledgeOpen"),
                GuideOpen = () => throw new InvalidOperationException("직접 판정에서 GuideOpen"),
                BlockingGumpOpen = () => throw new InvalidOperationException("직접 판정에서 BlockingGumpOpen"),
                TellStage = () => throw new InvalidOperationException("직접 판정에서 TellStage"),
                TellAt = () => throw new InvalidOperationException("직접 판정에서 TellAt"),
                EndDemo = () => throw new InvalidOperationException("직접 판정에서 EndDemo"),
                Tutorial = (_, _) => throw new InvalidOperationException("직접 판정의 중복 분배")
            });
            var mission = new MissionStartState { FieldC0 = (uint)input[23], FieldC4 = (uint)input[24] };
            var options = new byte[] { 3, 4, 5, 6, 7, 8, 9, 10 };
            // 사거리·배치·수납·기술·탈취·승천 효과를 구분하는 가짜 주소 상수들이다.
            const uint range = 0x1230001, placed = 0x1230002, contained = 0x1230003, technology = 0x1230004, capture = 0x1230005, ascend = 0x1230006;
            var body = new TutorialLater(pool, types, players, made, frame, mission, new()
            {
                BattleOptions = options, LocalOwner = () => owner, Type = address => { Effect("Y" + address); return TypeGlobals[address]; },
                RangeCommand = () => range, PlacedCommand = () => placed, ContainedCommand = () => contained,
                TechnologyCommand = () => technology, CaptureCommand = () => capture, AscendCommand = () => ascend
            }, new()
            {
                FindPriest = player => { uint result = (uint)input[player == 1 ? 13 : 14]; Effect("F" + player); return result; },
                GraphFor = sid => { uint result = (uint)input[sid == input[13] ? 15 : 16]; Effect("G" + sid); return result; },
                ProductionContains = type => { bool result = (input[5] & (1UL << (int)(type % 32))) != 0; Effect("C" + type); return result; },
                IndicateTechnology = type => Effect("I" + type),
                RegionFor = (x, y) => { Assert.Equal(12f, x); Assert.Equal(14f, y); Effect("R"); return unchecked((int)(uint)input[18]); },
                Nearby = (x, y, mask) => { Assert.Equal(12f, x); Assert.Equal(14f, y); Effect("N" + mask); return (uint)input[20]; },
                PriestCaptured = sid => { bool result = input[17] != 0; Effect("H" + sid); return result; },
                Selected = () => { Effect("S"); return selected; },
                GameSeconds = () => now,
                ResetSelection = () => { selected = 0; Effect("Z"); }, ClearSelection = () => { selected = 0; Effect("X"); },
                Tell = section => { bool result = input[22] != 0; Effect("T" + section); return result; },
                CloseTransientGumps = () => Effect("K")
            });
            uint result = body.Handle((uint)input[0], (uint)input[2], (uint)input[3], (uint)input[4]);
            return result == Word(row[4]) && Snapshot(gate) == row[1] && depth == Word(row[2]) && string.Join(',', trace) == row[3] &&
                Convert.ToHexString(options).ToLowerInvariant() == row[5] && restrictions[165] == Word(row[6]) && selected == Word(row[7]) &&
                mission.FieldC0 == Word(row[8]) && mission.FieldC4 == Word(row[9]) && owner == Word(row[10]);
        });
    }

    /// <summary>누락된 생산 하위·짧은 옵션·범위 밖 번호는 단계 변경이나 옵션 쓰기 전에 명시 거부한다.</summary>
    [Fact]
    public void RejectsMissingConsumerAndBadTutorial()
    {
        var pool = new RawSidPool(32768);
        var types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        var players = new byte[9 * 180]; var storage = new RawTotalMadeStorage();
        var made = new TotalMade(types, storage, new uint[256]);
        var state = new MissionFrameGateState();
        var frame = new MissionFrameGate(state, new()
        {
            GameSeconds = () => 0, Paused = () => false, Pause = () => { }, Resume = () => { }, CheckOutcome = () => { },
            DialogsClear = () => true, KnowledgeOpen = () => false, GuideOpen = () => false, BlockingGumpOpen = () => false,
            TellStage = () => { }, TellAt = () => { }, EndDemo = () => { }, Tutorial = (_, _) => 0
        });
        var mission = new MissionStartState();
        TutorialLaterHooks hooks = new()
        {
            FindPriest = _ => 0, GraphFor = _ => 0, ProductionContains = _ => false, IndicateTechnology = _ => { },
            RegionFor = (_, _) => 0, Nearby = (_, _, _) => 0, PriestCaptured = _ => false, Selected = () => 0,
            GameSeconds = () => 0, ResetSelection = () => { }, ClearSelection = () => { }, Tell = _ => false, CloseTransientGumps = () => { }
        };
        TutorialLaterState inputs = new()
        {
            BattleOptions = new byte[8], LocalOwner = () => 1, Type = _ => 0,
            RangeCommand = () => 1, PlacedCommand = () => 1, ContainedCommand = () => 1,
            TechnologyCommand = () => 1, CaptureCommand = () => 1, AscendCommand = () => 1
        };
        // 짧은 옵션 표는 생성 전에 거부한다.
        TutorialLaterState shortOptions = new()
        {
            BattleOptions = new byte[2], LocalOwner = () => 1, Type = _ => 0,
            RangeCommand = () => 1, PlacedCommand = () => 1, ContainedCommand = () => 1,
            TechnologyCommand = () => 1, CaptureCommand = () => 1, AscendCommand = () => 1
        };
        Assert.Throws<ArgumentException>(() => new TutorialLater(pool, types, players, made, frame, mission, shortOptions, hooks));
        // null 하위도 생성 전에 거부한다.
        TutorialLaterHooks nullHooks = new()
        {
            FindPriest = _ => 0, GraphFor = _ => 0, ProductionContains = null!, IndicateTechnology = _ => { },
            RegionFor = (_, _) => 0, Nearby = (_, _, _) => 0, PriestCaptured = _ => false, Selected = () => 0,
            GameSeconds = () => 0, ResetSelection = () => { }, ClearSelection = () => { }, Tell = _ => false, CloseTransientGumps = () => { }
        };
        Assert.Throws<ArgumentException>(() => new TutorialLater(pool, types, players, made, frame, mission, inputs, nullHooks));
        var body = new TutorialLater(pool, types, players, made, frame, mission, inputs, hooks);
        // 3~6 밖 번호는 단계 변경 없이 거부한다.
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Handle(2, 0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Handle(7, 0, 0, 0));
        Assert.Equal(65, state.Stage);
        Assert.Equal(0, inputs.BattleOptions.Span[2]);
    }
}
