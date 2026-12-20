using System.Buffers.Binary;
using Netstorm.Core.Original;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 원문 건설 조각 배치와 실제 lazy SID·현재 역할·진단 복귀의 효과 순서를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>세 PE의3078고유 입력과 실제 PATCH 수신 경계로 배치를 대조한다.</summary>
public sealed class RawConstructionPlaceTests
{
    /// <summary>같은 실제 풀·표와 명시 외부 효과를 행마다 준비하는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>모든 행이 같은 번호 체계로 빌리는24000슬롯이다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>원문 입력의 현재 TYPE 레코드다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>원문 입력의 현재 프레임 메타다.</summary>
        public PriestPlainCanonType[] Frames { get; }
        /// <summary>현재 배치 역할·Player 입력이다.</summary>
        public ConstructionPlaceState State { get; private set; } = new();
        /// <summary>실제 외부 효과의 순서와 인자다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>SP 조회 경계가 돌려줄 현재 잔액 비트다.</summary>
        public uint Money { get; private set; }
        /// <summary>fixture가 선언한 순서의 SID 메모리다.</summary>
        public ushort[] Sids { get; private set; } = [];
        /// <summary>판본별 같은 TYPE/프레임 표와 원문 풀을 만든다.</summary>
        public Scene(OriginalEdition edition = OriginalEdition.Patch1078)
        {
            Pool = new(24000, false, edition: edition); int count = edition == OriginalEdition.Patch1078 ? 188 : 171;
            Types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray(); Frames = Enumerable.Range(0, count).Select(_ => new PriestPlainCanonType()).ToArray();
        }
        /// <summary>현재 입력만 표/void슬롯에 쓰고 기대 출력은 생산 코드에 전달하지 않는다.</summary>
        public ConstructionPlaceRequest Prepare(uint[] v)
        {
            Events.Clear(); Money = v[9]; State = new() { LocalPlayer = v[6], ChargeBlocked = v[7] != 0, Server = v[10] != 0, Authority = v[11] != 0, BattleShown = v[12] != 0, BridgeLife = unchecked((int)v[24]) };
            // 이전 행의 레코드·메타를 빌리지 않도록 입력 표를 초기화한다.
            for (int index = 0; index < Types.Length; index++) { Types[index] = new(); Frames[index] = new(); }
            Types[v[0]].Cost = BitConverter.UInt32BitsToSingle(v[8]); Types[v[0]].Flags1 = v[19]; Types[v[0]].Flags2 = v[20]; Types[v[0]].MaxHitPoints = unchecked((int)v[21]); Types[164].MaxHitPoints = unchecked((int)v[22]);
            Frames[v[0]] = new() { Frames = RawConstructionClearTests.InputFrames(v[18]), DefaultFrame = unchecked((int)v[23]) };
            // 원문 실행기의 Player 이름·표시 DWORD를 번호별로 보충한다.
            for (uint player = 0; player < 9; player++) { State.PlayerNames[player] = $"P{player}"; State.PlayerFlags[player] = (player % 2 != 0 ? 0xfffffbffu : 0u) | (v[13] != 0 ? 0x400u : 0u); }
            Sids = new ushort[v[25]];
            // 독립 실행기의 SID 영역·슬롯 채움 profile을 그대로 준비한다.
            for (int index = 0; index < Sids.Length; index++)
            {
                bool local = v[16] == 0 || (v[16] == 2 && index % 2 == 0); int sid = (local ? 50 : Pool.ServerFirstValue) + index; Sids[index] = checked((ushort)sid); Span<byte> raw = Pool.RawSlot(sid);
                // 슬롯의 모든 BYTE 입력을 보충하고 void·할당 상태만 실행기와 같이 고친다.
                for (int at = 0; at < raw.Length; at++) raw[at] = v[17] == 0 ? (byte)0 : v[17] == 1 ? (byte)0xff : unchecked((byte)(at * 37 + 11));
                BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); raw[10] = unchecked((byte)v[0]); raw[11] = (byte)((raw[11] | 4) & 0xfe);
            }
            return new(v[0], BitConverter.UInt32BitsToSingle(v[3]), BitConverter.UInt32BitsToSingle(v[4]), v[1], v[2], v[5], Sids, v[14], v[15]);
        }
        /// <summary>같은 풀의 실제 HP 모듈을 만들며 현재 TYPE 레코드는 공유한다.</summary>
        public RawSquidReward Reward() => new(Pool, Types, new(), new(), Pool.Edition == OriginalEdition.Patch1078 ? new RawSpStore(new GameRandom(1), () => 1) : null);
        /// <summary>문구/통지는 기존 PE 검사와 같고 소유자·Pop·표면/SID 수신은 명시 효과로 관측한다.</summary>
        public ConstructionPlaceHooks Hooks() => RawConstructionShortfallTests.Hooks(Events) with
        {
            StoredSp = owner => { Events.Add($"G:{owner}"); return BitConverter.UInt32BitsToSingle(Money); },
            Take = (type, sid) => { Events.Add($"T:{type}:{sid}"); return sid; }, NotifySurface = sid => Events.Add($"N:{sid}"),
            SetOwner = (sid, player) => { Pool.RawSlot(sid)[Pool.Edition == OriginalEdition.Patch1078 ? 34 : 32] = unchecked((byte)player); Events.Add($"O:{sid}:{player}"); },
            Pop = (sid, x, y, flags) => Events.Add($"P:{sid}:{BitConverter.SingleToUInt32Bits(x)}:{BitConverter.SingleToUInt32Bits(y)}:{flags}"),
            Assertion = (expression, _, _) => Events.Add("Assert:" + expression),
        };
        /// <summary>현재 장면의 같은 표/보상과 함수 값 사본으로 전체 배치 모듈을 만든다.</summary>
        public RawConstructionPlace Body(ConstructionPlaceHooks? hooks = null) => new(Pool, Types, Frames, State, Reward(), hooks ?? Hooks());
    }

    /// <summary>세 PE3078고유 입력의 사건·전체 슬롯을 대조하고 PATCH는 실제 수신에도 같은1246입력을 재생한다.</summary>
    [Theory]
    [InlineData("originals", 1246, false)]
    [InlineData("originalCD", 916, false)]
    [InlineData("original1037", 916, false)]
    [InlineData("originals", 1246, true)]
    public void MatchesOriginalPlaceObservations(string edition, int expectedCount, bool actual)
    {
        var scene = new Scene(Edition(edition)); int count = 0;
        // 기대 슬롯은 실행이 끝난 뒤에만 읽어 입력 조각과 비교한다.
        foreach (string[] row in Rows("constructionplace-x86.tsv").Where(row => row[0] == "Place" && row[1] == edition))
        {
            uint[] v = Numbers(row[2]); ConstructionPlaceRequest request = scene.Prepare(v); var body = scene.Body();
            int observedBytes = scene.Pool.Edition == OriginalEdition.Cd1072 ? RawSidPool.CdStride : RawSidPool.Stride;
            byte[][] suffixes = scene.Sids.Select(sid => scene.Pool.Slot(sid)[observedBytes..].ToArray()).ToArray();
            if (actual) body.ActualPlace(request, (uint)scene.Sids.Length, index => scene.Sids[index]); else body.Place(request);
            Assert.Equal(row[3], scene.Events.Count == 0 ? "-" : string.Join(';', scene.Events));
            Assert.Equal(row[4], scene.Sids.Length == 0 ? "-" : string.Join(',', scene.Sids.Select(sid => Convert.ToHexString(scene.Pool.Slot(sid)[..observedBytes]).ToLowerInvariant())));
            // CD의 원문36BYTE 뒤에 있는 DN 공통 저장 여유분은 입력 그대로여야 한다.
            for (int index = 0; index < scene.Sids.Length; index++) Assert.Equal(suffixes[index], scene.Pool.Slot(scene.Sids[index])[observedBytes..].ToArray());
            int player = unchecked((int)v[5]); Assert.Equal(row[5], edition == "originals" && player > 0 && player < 9 ? scene.State.PlayerFlags[v[5]].ToString() : "-"); count++;
        }
        Assert.Equal(expectedCount, count);
    }

    /// <summary>typed 개수/Player 사전 검사는 비용이나 조각 쓰기 전에 끝난다.</summary>
    [Fact]
    public void TypedCountAndPlayerChecksPrecedeAllEffects()
    {
        var scene = new Scene(); ConstructionPlaceRequest request = scene.Prepare(Plain()); var before = scene.Pool.Slot(50).ToArray(); var body = scene.Body();
        Assert.Throws<ArgumentException>(() => body.Place(request with { Sids = ReadOnlyMemory<ushort>.Empty }));
        Assert.Throws<InvalidOperationException>(() => body.Place(request with { Player = 9 })); Assert.Empty(scene.Events); Assert.Equal(before, scene.Pool.Slot(50).ToArray());
        var minimum = new RawConstructionPlace(scene.Pool, scene.Types, scene.State, scene.Hooks()); Assert.Throws<InvalidOperationException>(() => minimum.Place(request));
    }

    /// <summary>실제 Player/void 진단 복귀 뒤 현재 패턴·다리 표/수명을 읽고 마지막에 개수를 진단한다.</summary>
    [Fact]
    public void ActualDiagnosticsAndSurfaceNoticeConsumeCurrentOwners()
    {
        var scene = new Scene(); uint[] v = Plain(); v[23] = 0; v[19] = 0x10; v[21] = 120; ConstructionPlaceRequest request = scene.Prepare(v) with { Player = 9, Sids = ReadOnlyMemory<ushort>.Empty, Quality = 1 };
        var bridge = new UIntBox { Value = 100 }; var noIsland = new UIntBox { Value = 157 }; var life = new IntBox { Value = 6 }; var trace = new List<string>(); int notices = 0;
        scene.State.SharedServer = () => false; scene.State.SharedBridgeType = bridge; scene.State.SharedNoIslandType = noIsland; scene.State.SharedBridgeLife = life;
        scene.State.PatternTypesRead = () => { trace.Add("Patterns"); Assert.Equal(100u, noIsland.Value); return scene.State.PatternTypes; };
        scene.Pool.RawSlot(53).Clear();
        var hooks = scene.Hooks() with
        {
            Take = (type, sid) => { trace.Add("Take"); Assert.Equal(100u, type); Assert.Equal(scene.Pool.ServerFirstValue, sid); return 53; },
            Assertion = (expression, file, line) =>
            {
                trace.Add("Assert:" + expression);
                if (expression == "playerId != GAME_SERVER_ID") { Assert.Equal(@"\Ns\O\Construction.cpp", file); Assert.Equal(0x273u, line); noIsland.Value = 100; }
                else if (expression == "isVoid()") { Assert.Equal(@"c:\ns\o\squid.h", file); Assert.Equal(0x282u, line); scene.Pool.RawSlot(53)[10] = 100; scene.Pool.RawSlot(53)[11] = 5; }
                else { Assert.Equal("i == sidCount", expression); Assert.Equal(0x2f2u, line); }
            },
            NotifySurface = sid => { Assert.Equal(53, sid); trace.Add("Notify"); if (notices++ == 0) { scene.Frames[100].Frames = new([new((byte)'M', 5, 0, 0), new((byte)'M', 5, 0, 0x20)]); life.Value = 131; } },
            SetOwner = (sid, owner) => { Assert.Equal(53, sid); Assert.Equal(9u, owner); trace.Add("Owner"); },
            Pop = (sid, x, y, flags) => { Assert.Equal(53, sid); Assert.Equal(request.X, x); Assert.Equal(request.Y, y); Assert.Equal(0x41u, flags); trace.Add("Pop"); },
        };
        scene.Body(hooks).ActualPlace(request, 0, index => { Assert.Equal(0u, index); trace.Add("Sid"); return (ushort)scene.Pool.ServerFirstValue; });
        Assert.Equal(new[] { "Assert:playerId != GAME_SERVER_ID", "Patterns", "Sid", "Take", "Assert:isVoid()", "Notify", "Notify", "Owner", "Pop", "Assert:i == sidCount" }, trace);
        ReadOnlySpan<byte> raw = scene.Pool.Slot(53); Assert.Equal((byte)5, raw[11]); Assert.Equal(120u, BinaryPrimitives.ReadUInt32LittleEndian(raw[26..])); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(raw[36..])); Assert.Equal(0x594, BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]));
    }

    /// <summary>실제 비용은 SP 조회 뒤 같은 선택 레코드에서 재조회하며 typed 경로는 비용 사본을 유지한다.</summary>
    [Theory]
    [InlineData(false, -250f)]
    [InlineData(true, -17f)]
    public void ActualChargeRereadsSelectedTypeAfterMoney(bool actual, float expected)
    {
        var scene = new Scene(); uint[] v = Plain(); v[6] = 1; v[8] = BitConverter.SingleToUInt32Bits(250); var request = scene.Prepare(v); float? charged = null;
        OriginalTypeRecord selected = scene.Types[100]; var hooks = scene.Hooks() with { StoredSp = _ => { selected.Cost = 17; scene.Types[100] = new() { Cost = 999 }; return 1000; }, AddPlayerSp = (_, delta) => charged = delta };
        var body = scene.Body(hooks);
        if (actual) body.ActualPlace(request, 1, _ => 50); else body.Place(request);
        Assert.Equal(expected, charged); Assert.Single(scene.Events, value => value.StartsWith("P:"));
    }

    /// <summary>저장된 로컬 값이 낡아도 현재 로컬 소유자 몫은 배치 본체가 차감하지 않는다(커서가 차감).
    /// 메타맵 전투에서 소유자 2의 신전 비용이 두 번 빠지던 것을 2026-12-20 2.348에서 고쳤다.</summary>
    [Fact]
    public void CurrentLocalOwnerIsNotChargedByPlacementBody()
    {
        var scene = new Scene(); uint[] v = Plain(); v[6] = 1; v[8] = BitConverter.SingleToUInt32Bits(250); var request = scene.Prepare(v); float? charged = null;
        scene.State.SharedLocalPlayer = () => request.Player;
        var body = scene.Body(scene.Hooks() with { StoredSp = _ => 1000, AddPlayerSp = (_, delta) => charged = delta });
        body.Place(request);
        Assert.Null(charged);
    }

    /// <summary>다음 SID 읽기 예외 전에 끝난 비용/첫 Pop을 남기고 후행 개수 진단은 생략한다.</summary>
    [Fact]
    public void LazySidFailurePreservesFirstPieceAndSkipsFinalCount()
    {
        uint[] input = Rows("constructionplace-x86.tsv").Where(row => row[0] == "Place" && row[1] == "originals").Select(row => Numbers(row[2])).First(v => v[25] > 1);
        var scene = new Scene(); var request = scene.Prepare(input); var secondBefore = scene.Pool.Slot(scene.Sids[1]).ToArray(); var failure = new InvalidOperationException("다음 SID"); int reads = 0;
        var seen = Assert.Throws<InvalidOperationException>(() => scene.Body().ActualPlace(request, 0, index => { reads++; if (index == 1) throw failure; return scene.Sids[index]; }));
        Assert.Same(failure, seen); Assert.Equal(2, reads); Assert.Single(scene.Events, value => value.StartsWith("P:")); Assert.DoesNotContain(scene.Events, value => value.StartsWith("Assert:")); Assert.Equal(secondBefore, scene.Pool.Slot(scene.Sids[1]).ToArray());
    }

    /// <summary>품질 누락 진단 뒤 실제 수신은 음수1을 쓰고 Pop까지 진행하며 typed는 중간에 실패한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MissingQualityFrameHasDifferentTypedAndActualBoundary(bool actual)
    {
        var scene = new Scene(); uint[] v = Plain(); v[23] = 0; ConstructionPlaceRequest request = scene.Prepare(v) with { Quality = 1 }; scene.State.BridgeType = 100; scene.State.SharedBridgeType = new() { Value = 100 };
        scene.Frames[100].Frames = new([new((byte)'A', 0, 0, 0)]); var body = scene.Body();
        if (actual)
        {
            body.ActualPlace(request, 1, _ => 50); Assert.Contains("Assert:0", scene.Events); Assert.Equal(uint.MaxValue, BinaryPrimitives.ReadUInt32LittleEndian(scene.Pool.Slot(50)[36..])); Assert.Single(scene.Events, value => value.StartsWith("P:"));
        }
        else { Assert.Throws<InvalidOperationException>(() => body.Place(request)); Assert.DoesNotContain(scene.Events, value => value.StartsWith("P:")); }
    }

    /// <summary>실제 수신의 물리 TYPE에 BYTE 상한을 추가하지 않고 예약/빈 슬롯도 쓸 수 있다.</summary>
    [Fact]
    public void ActualUsesPhysicalTypeAndReservedSlotWhileTypedRejects()
    {
        var scene = new Scene(); scene.Prepare(Plain()); var types = scene.Types.Concat(Enumerable.Range(0, 113).Select(_ => new OriginalTypeRecord())).ToArray(); var frames = scene.Frames.Concat(Enumerable.Range(0, 113).Select(_ => new PriestPlainCanonType())).ToArray(); frames[300] = scene.Frames[100];
        scene.Pool.RawSlot(1).Clear(); scene.Pool.RawSlot(1)[10] = 100; scene.Pool.RawSlot(1)[11] = 5;
        var body = new RawConstructionPlace(scene.Pool, types, frames, scene.State, scene.Reward(), scene.Hooks()); var request = new ConstructionPlaceRequest(300, 20, 20, 0, 0, 0, new ushort[] { 1 }, 0, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Place(request)); body.ActualPlace(request, 1, _ => 1); Assert.Single(scene.Events, value => value.StartsWith("P:1:")); Assert.Equal((byte)5, scene.Pool.Slot(1)[11]);
    }

    /// <summary>전체 생성자는 실제 HP의 같은 풀과 필수 효과를 첫 쓰기 전에 검사한다.</summary>
    [Fact]
    public void FullConstructorRejectsForeignPoolAndMissingEffects()
    {
        var scene = new Scene(); scene.Prepare(Plain()); var other = new Scene(); other.Prepare(Plain());
        Assert.Throws<ArgumentException>(() => new RawConstructionPlace(scene.Pool, scene.Types, scene.Frames, scene.State, other.Reward(), scene.Hooks()));
        Assert.Throws<ArgumentException>(() => scene.Body(scene.Hooks() with { SendReject = null })); Assert.Throws<ArgumentException>(() => scene.Body(scene.Hooks() with { Pop = null })); Assert.Empty(scene.Events);
        var cd = new Scene(OriginalEdition.Cd1072); cd.Prepare(Plain()); var body = cd.Body(cd.Hooks() with { Format = null, Tell = null, TellOthers = null, TellPlayer = null, SendReject = null, StoredSp = null, AddLocalSp = null, AddPlayerSp = null });
        Assert.Throws<InvalidOperationException>(() => body.ActualPlace(default, 0, _ => 0));
    }

    /// <summary>공통 HP 모듈은 받침의 판본별 abstract 위치만 읽고 다른 판본 위치를 무시한다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078, 40, 35)]
    [InlineData(OriginalEdition.Cd1072, 35, 40)]
    public void SharedRewardReadsEditionSpecificDaisAbstract(OriginalEdition edition, int selected, int other)
    {
        var scene = new Scene(edition); scene.Prepare(Plain()); scene.Types[100].Flags2 = 0x400000; scene.Types[164].MaxHitPoints = 777;
        var reward = scene.Reward(); scene.Pool.RawSlot(50)[selected] = 0; scene.Pool.RawSlot(50)[other] = 1;
        Assert.False(reward.HasHitPoints(50)); Assert.Equal(0, reward.MaxHitPoints(50));
        scene.Pool.RawSlot(50)[selected] = 1; scene.Pool.RawSlot(50)[other] = 0;
        Assert.True(reward.HasHitPoints(50)); Assert.Equal(777, reward.MaxHitPoints(50));
    }

    /// <summary>한 칸 일반 TYPE100의 효과 없는 비용 입력을 준비한다.</summary>
    private static uint[] Plain() => [100, 7, 0, BitConverter.SingleToUInt32Bits(20), BitConverter.SingleToUInt32Bits(21), 3, 3, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 3, 5, 1];
    /// <summary>fixture 입력 DWORD만 정밀도 손실 없이 읽는다.</summary>
    private static uint[] Numbers(string input) => input.Split(',').Select(U).ToArray();
}
