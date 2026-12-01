using System.Buffers.Binary;
using Netstorm.Core.Original;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 원문 건설 통지1611입력과 같은 현재 wire/Client 이력·사제 후단을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>typed 세 판본과 실제 PATCH의 현재 필드·부분 효과를 검증한다.</summary>
public sealed class RawConstructionNoticeTests
{
    /// <summary>원문 입력의 raw/TYPE/이력과 명시 외부 효과를 소유하는 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>원문과 같은24000슬롯 번호 체계다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>현재 flags/group/genus를 공급한다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>행마다 준비하는 같은 현재 통지 상태다.</summary>
        public ConstructionNoticeState State { get; private set; } = new();
        /// <summary>원문 입력으로 만든 typed 통지다.</summary>
        public ConstructionNotice Notice { get; private set; } = new();
        /// <summary>기대 출력과 분리된36개 입력 DWORD다.</summary>
        public uint[] Values { get; private set; } = [];
        /// <summary>실제 경계의 호출 순서다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>현재 소유 사제 조회 횟수다.</summary>
        private int _priestCalls;
        /// <summary>현재 사제 이동 시도 횟수다.</summary>
        private int _moveCalls;
        /// <summary>판본별 같은 TYPE 물리와 raw 풀을 만든다.</summary>
        public Scene(OriginalEdition edition = OriginalEdition.Patch1078)
        {
            Pool = new(24000, false, edition: edition); Types = Enumerable.Range(0, edition == OriginalEdition.Patch1078 ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray();
        }
        /// <summary>현재 행의 입력만 TYPE·이력·통지·대상/사제 raw에 채운다.</summary>
        public void Prepare(string input)
        {
            Values = input.Split(',').Select(U).ToArray(); uint[] v = Values; Assert.Equal(36, v.Length); Events.Clear(); _priestCalls = _moveCalls = 0;
            // 이전 행의 TYPE 변경을 남기지 않는다.
            for (int index = 0; index < Types.Length; index++) Types[index] = new();
            Types[v[0]].Flags1 = v[1]; Types[v[0]].Group = unchecked((int)v[2]); Types[v[17]].Flags2 = v[19]; Types[158].Flags2 = v[23];
            State = new() { LocalPlayer = v[13], Authority = v[14] != 0, MoveLocalBuilder = v[15] != 0, DaisType = v[16], HistoryCounter = v[34] };
            // 원문 실행기의 초기40BYTE 이력을 기대 결과 계산 없이 보충한다.
            for (int index = 0; index < 5; index++) State.History[index] = new(BitConverter.UInt32BitsToSingle(unchecked(0x3f800000u + (uint)(index * 2) * 0x01020304)), BitConverter.UInt32BitsToSingle(unchecked(0x3f800000u + (uint)(index * 2 + 1) * 0x01020304)));
            Notice = new() { Type = (byte)v[0], X = BitConverter.UInt32BitsToSingle(v[3]), Y = BitConverter.UInt32BitsToSingle(v[4]), Argument = (byte)v[5], Direction = (byte)v[6], Player = (byte)v[7], Flags = (byte)v[8], Quality = (byte)v[9], TimeLow = v[10], TimeHigh = v[11] };
            // 실제 입력 순서로 SID 목록을 만든다.
            for (uint index = 0; index < v[12]; index++) Notice.Sids.Add((ushort)(50 + index));
            Node(50, v[0], 0); Node(unchecked((ushort)v[20]), 158, v[22]);
        }
        /// <summary>입력 사제 좌표와 타입·상태 BYTE를 해당 raw에 쓴다.</summary>
        private void Node(int sid, uint type, uint flags)
        {
            Span<byte> raw = Pool.RawSlot(sid); raw.Clear(); raw[10] = (byte)type; raw[11] = (byte)flags; BinaryPrimitives.WriteUInt32LittleEndian(raw[14..], Values[25]); BinaryPrimitives.WriteUInt32LittleEndian(raw[18..], Values[26]);
        }
        /// <summary>문자·필드 순서가 같은 원문 사건을 기록한다.</summary>
        private void Emit(string label, params object[] fields) => Events.Add(label + ":" + string.Join(':', fields));
        /// <summary>현재 배치 인자/이력을 관측하고 원문 입력의 합성 배치 raw만 반영한다.</summary>
        private void Place(ConstructionPlaceRequest request)
        {
            Emit("P", request.Type, BitConverter.SingleToUInt32Bits(request.X), BitConverter.SingleToUInt32Bits(request.Y), request.Argument, request.Direction, request.Player, request.Sids.Length, string.Join(',', request.Sids.ToArray()), request.Abstract, request.Quality); Emit("H", History(State.History), State.HistoryCounter);
            Span<byte> raw = Pool.RawSlot(request.Sids.Span[0]); raw[10] = (byte)Values[17]; raw[Pool.Edition == OriginalEdition.Patch1078 ? 34 : 32] = (byte)Values[18];
        }
        /// <summary>생산 몸체 밖의 원문 경계만 관측하고 입력에 명시된 좌표 변경을 공급한다.</summary>
        public ConstructionNoticeHooks Hooks() => Quiet() with
        {
            Clear = request => Emit("Q", request.Type, BitConverter.SingleToUInt32Bits(request.X), BitConverter.SingleToUInt32Bits(request.Y), request.Argument, request.Direction, request.Player),
            Place = Place,
            ActualPlace = (request, count, reader) =>
            {
                var sids = new ushort[count];
                // 관측 경계에서도 실제 reader가 돌려준 현재 WORD만 순서대로 읽는다.
                for (uint index = 0; index < count; index++) sids[index] = reader(index);
                Place(request with { Sids = sids });
            },
            MoveBuilder = (player, sid, low, high) => Emit("B", player, sid, low, high),
            FindPriest = player => { uint sid = Values[_priestCalls++ == 0 ? 20 : 21]; Emit("R", player, sid); return unchecked((ushort)sid); },
            ContainedType = type => { Emit("T", type, Values[35]); return Values[35]; }, RemoveContained = (sid, type) => Emit("X", sid, type, 0, 1),
            Immobile = sid => { Emit("I", sid, Values[24]); return Values[24] != 0; },
            Approach = (target, x, y, flags) => { int index = flags == 7 ? 27 : 29; Emit("A", target, BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), flags, Values[index], Values[index + 1]); return new(BitConverter.UInt32BitsToSingle(Values[index]), BitConverter.UInt32BitsToSingle(Values[index + 1])); },
            TryMove = (priest, x, y, target) => { uint success = Values[_moveCalls == 0 ? 31 : 32]; Emit("M", priest, BitConverter.SingleToUInt32Bits(x), BitConverter.SingleToUInt32Bits(y), target, success); if (_moveCalls == 0 && Values[33] != 0) { BinaryPrimitives.WriteSingleLittleEndian(Pool.RawSlot(priest)[14..], 15.25f); BinaryPrimitives.WriteSingleLittleEndian(Pool.RawSlot(priest)[18..], 16.5f); } _moveCalls++; return success != 0; },
            Refund = (type, owner) => Emit("F", type, owner), Destroy = (sid, flags) => Emit("D", sid, flags), Start = (sid, flags) => Emit("S", sid, flags), Refresh = () => Emit("W"),
        };
        /// <summary>같은 실제 풀/표와 현재 행 상태를 통지 처리기에 빌린다.</summary>
        public RawConstructionNotice Body(ConstructionNoticeHooks? hooks = null) => new(Pool, Types, State, hooks ?? Hooks());
    }

    /// <summary>세 PE1611고유 입력과 같은 PATCH537개의 실제 wire를 사건/이력/순번으로 대조한다.</summary>
    [Theory]
    [InlineData("originals", false)]
    [InlineData("originalCD", false)]
    [InlineData("original1037", false)]
    [InlineData("originals", true)]
    public void MatchesOriginalNoticeObservations(string edition, bool actual)
    {
        var scene = new Scene(Edition(edition)); int count = 0;
        // 각 PE 입력만 준비하고 기대 사건/이력은 실행 뒤에 비교한다.
        foreach (string[] row in Rows("constructionnotice-x86.tsv").Where(row => row[0] == edition))
        {
            scene.Prepare(row[1]); var body = scene.Body(); if (actual) body.ActualHandle(Packet(scene.Notice)); else body.Handle(scene.Notice);
            Assert.Equal(row[2], string.Join(';', scene.Events)); Assert.Equal(row[3], History(scene.State.History)); Assert.Equal(U(row[4]), scene.State.HistoryCounter); count++;
        }
        Assert.Equal(537, count);
    }

    /// <summary>같은 Client 이력은 배치 전에 바뀌고 typed SID 목록은 배치 중에도 원래 값 저장소를 빌린다.</summary>
    [Fact]
    public void TypedSharesHistoryAndLiveSidMemoryAcrossPlacement()
    {
        var pool = new RawSidPool(24000, false); var types = Types(); types[100].Flags1 = 0x8010; types[100].Group = 2; var state = new ConstructionNoticeState { LocalPlayer = 3, HistoryCounter = 7, SharedHistory = new() { Index = 4 } }; state.SharedHistory.Points[0] = new(70, 80); var notice = Basic(); var trace = new List<string>();
        var hooks = Quiet() with
        {
            Place = request => { trace.Add("Place"); Assert.Equal(0u, state.SharedHistory.Index); Assert.Equal(new ConstructionNoticePoint(20, 21), state.SharedHistory.Points[0]); Assert.Equal(new ConstructionNoticePoint(70, 80), state.SharedHistory.Points[1]); notice.Sids[0] = 51; Assert.Equal((ushort)51, request.Sids.Span[0]); notice.X = 99; Assert.Equal(20f, request.X); state.LocalPlayer = 5; },
            MoveBuilder = (player, sid, low, high) => { Assert.Equal(3u, player); Assert.Equal(51, sid); Assert.Equal(0x12345678u, low); Assert.Equal(0x40081234u, high); trace.Add("Builder"); }, Refresh = () => trace.Add("Refresh"),
        };
        new RawConstructionNotice(pool, types, state, hooks).Handle(notice); Assert.Equal(new[] { "Place", "Builder", "Refresh" }, trace); Assert.Equal(7u, state.HistoryCounter); Assert.All(state.History, point => Assert.Equal(default, point));
    }

    /// <summary>실제 Clear 뒤 같은 선택 TYPE/현재 패킷을 읽고 Place 뒤 현재 SID·시각·owner로 이동한다.</summary>
    [Fact]
    public void ActualKeepsSelectedTypeAndFixedScalarsButReadsLateSidAndTime()
    {
        var pool = new RawSidPool(24000, false); var types = Types(); types[100].Group = 2; var shared = new ConstructionHistoryState { Index = 4 }; var state = new ConstructionNoticeState { SharedLocalPlayer = () => 4, SharedHistory = shared }; byte[] packet = Packet(Basic()); var trace = new List<string>();
        var hooks = Quiet() with
        {
            Clear = request => { Assert.Equal(100u, request.Type); Assert.Equal(7u, request.Argument); Assert.Equal(6u, request.Direction); Assert.Equal(3u, request.Player); trace.Add("Clear"); types[100].Flags1 = 0x8010; packet[4] = 101; packet[13] = 8; packet[14] = 9; packet[15] = 4; packet[17] = 2; BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(5), 30); BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(9), 31); },
            ActualPlace = (request, count, reader) => { trace.Add("Place"); Assert.Equal(101u, request.Type); Assert.Equal(30f, request.X); Assert.Equal(31f, request.Y); Assert.Equal(7u, request.Argument); Assert.Equal(6u, request.Direction); Assert.Equal(4u, request.Player); Assert.Equal(1u, request.Abstract); Assert.Equal(2u, request.Quality); Assert.Equal(1u, count); Assert.True(request.Sids.IsEmpty); Assert.Equal(new ConstructionNoticePoint(30, 31), shared.Points[0]); packet[15] = 5; packet[17] = 9; BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(27), 51); BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(18), 0x11223344); BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(22), 0x55667788); Assert.Equal((ushort)51, reader(0)); Assert.Equal(2u, request.Quality); },
            MoveBuilder = (player, sid, low, high) => { Assert.Equal(5u, player); Assert.Equal(51, sid); Assert.Equal(0x11223344u, low); Assert.Equal(0x55667788u, high); trace.Add("Builder"); }, Refresh = () => trace.Add("Refresh"),
        };
        new RawConstructionNotice(pool, types, state, hooks).ActualHandle(packet); Assert.Equal(new[] { "Clear", "Place", "Builder", "Refresh" }, trace); Assert.Equal(0u, shared.Index);
    }

    /// <summary>실제 배치가 바꾼 같은 AI 이동 플래그를 로컬 분기에서만 다시 읽는다.</summary>
    [Fact]
    public void ActualReadsCurrentSharedBuilderFlagAfterPlacement()
    {
        var pool = new RawSidPool(24000, false); var types = Types(); types[100].Flags1 = 0x8010;
        bool enabled = false, next = true; int reads = 0, moves = 0;
        var state = new ConstructionNoticeState { SharedLocalPlayer = () => 3, SharedMoveLocalBuilder = () => { reads++; return enabled; } };
        var hooks = Quiet() with { ActualPlace = (_, _, _) => enabled = next, MoveBuilder = (_, _, _, _) => moves++ };
        var body = new RawConstructionNotice(pool, types, state, hooks); byte[] packet = Packet(Basic());
        body.ActualHandle(packet); Assert.Equal(1, reads); Assert.Equal(1, moves);
        next = false; body.ActualHandle(packet); Assert.Equal(2, reads); Assert.Equal(1, moves);
        packet[15] = 4; body.ActualHandle(packet); Assert.Equal(2, reads); Assert.Equal(2, moves);
    }

    /// <summary>실제 사제 두 조회의 현재 owner/TYPE와 재시도 좌표·처음 대상의 현재 환불을 구별한다.</summary>
    [Fact]
    public void ActualPriestRequeriesOwnerAndCoordinatesThenRefundsCapturedTarget()
    {
        var pool = new RawSidPool(24000, false); var types = Types(); types[100].Flags1 = 0x10; types[100].Flags2 = 0x400000; types[158].Flags2 = 0x200000; pool.RawSlot(50)[10] = 100; pool.RawSlot(70)[10] = 158; pool.RawSlot(70)[11] = 0; BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(70)[14..], 12.5f); BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(70)[18..], 13.75f);
        var priestType = new UIntBox { Value = 158 }; var state = new ConstructionNoticeState { SharedPriestType = priestType }; byte[] packet = Packet(Basic()); var trace = new List<string>(); int finds = 0, moves = 0;
        var hooks = Quiet() with
        {
            Clear = _ => trace.Add("Clear"), ActualPlace = (_, _, _) => trace.Add("Place"),
            FindPriest = owner => { if (finds++ == 0) { Assert.Equal(3u, owner); packet[15] = 4; priestType.Value = 159; trace.Add("FirstPriest"); return 70; } Assert.Equal(5u, owner); trace.Add("SecondPriest"); return 71; },
            ContainedType = type => { Assert.Equal(159u, type); packet[15] = 5; trace.Add("Contained"); return 144; },
            RemoveContained = (sid, type) => { Assert.Equal(71, sid); Assert.Equal(144u, type); BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(27), 51); pool.RawSlot(50)[10] = 101; pool.RawSlot(50)[34] = 9; trace.Add("Remove"); },
            Immobile = sid => { Assert.Equal(70, sid); trace.Add("Immobile"); return false; },
            Approach = (target, x, y, flags) => { Assert.Equal(50, target); if (flags == 7) { Assert.Equal(12.5f, x); Assert.Equal(13.75f, y); trace.Add("Approach7"); return new(-1.2f, 2.00001f); } Assert.Equal(3u, flags); Assert.Equal(15.25f, x); Assert.Equal(16.5f, y); trace.Add("Approach3"); return new(-1.00002f, 0.00001f); },
            TryMove = (priest, x, y, target) => { Assert.Equal(70, priest); Assert.Equal(50, target); Assert.Equal(0f, x); Assert.Equal(moves == 0 ? 3f : 0f, y); if (moves++ == 0) { BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(70)[14..], 15.25f); BinaryPrimitives.WriteSingleLittleEndian(pool.RawSlot(70)[18..], 16.5f); } trace.Add("Move"); return false; },
            Refund = (type, owner) => { Assert.Equal(101u, type); Assert.Equal(9u, owner); trace.Add("Refund"); }, Destroy = (sid, flags) => { Assert.Equal(50, sid); Assert.Equal(0u, flags); trace.Add("Destroy"); }, Refresh = () => trace.Add("Refresh"),
        };
        new RawConstructionNotice(pool, types, state, hooks).ActualHandle(packet); Assert.Equal(new[] { "Clear", "Place", "FirstPriest", "Contained", "SecondPriest", "Remove", "Immobile", "Approach7", "Move", "Approach3", "Move", "Refund", "Destroy", "Refresh" }, trace);
    }

    /// <summary>실제 통지는 선택되지 않은 SID를 선검사하지 않고 선택된 reader 실패만 앞 효과 뒤 전파한다.</summary>
    [Fact]
    public void ActualSkipsUnselectedSidAndPreservesPhysicalFailurePrefix()
    {
        var pool = new RawSidPool(24000, false); var types = Types(); var trace = new List<string>(); byte[] packet = Packet(Basic())[..27]; packet[26] = 255;
        var hooks = Quiet() with { Clear = _ => trace.Add("Clear"), ActualPlace = (request, count, _) => { Assert.Equal(255u, count); Assert.Equal(0u, request.Abstract); trace.Add("Place"); }, Refresh = () => trace.Add("Refresh") };
        new RawConstructionNotice(pool, types, new(), hooks).ActualHandle(packet); Assert.Equal(new[] { "Clear", "Place", "Refresh" }, trace); trace.Clear();
        hooks = hooks with { ActualPlace = (_, _, reader) => { trace.Add("Place"); reader(0); } }; Assert.Throws<ArgumentOutOfRangeException>(() => new RawConstructionNotice(pool, types, new(), hooks).ActualHandle(packet)); Assert.Equal(new[] { "Clear", "Place" }, trace);
        Assert.Throws<InvalidOperationException>(() => new RawConstructionNotice(pool, types, new(), Quiet()).ActualHandle(ReadOnlyMemory<byte>.Empty));
    }

    /// <summary>typed 입력/생성자 오류는 정리·이력 쓰기 전에 거부하고 CD는 contained 장치를 요구하지 않는다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)]
    [InlineData(OriginalEdition.Cd1072)]
    public void TypedInputAndEditionGuardsPrecedeEffects(OriginalEdition edition)
    {
        var pool = new RawSidPool(24000, false, edition: edition); var types = Enumerable.Range(0, edition == OriginalEdition.Patch1078 ? 188 : 171).Select(_ => new OriginalTypeRecord()).ToArray(); var state = new ConstructionNoticeState { HistoryCounter = 7 }; int effects = 0; var hooks = Quiet() with { Clear = _ => effects++, ContainedType = edition == OriginalEdition.Cd1072 ? null : _ => 0, RemoveContained = edition == OriginalEdition.Cd1072 ? null : (_, _) => { } }; var body = new RawConstructionNotice(pool, types, state, hooks);
        // 잘못된 TYPE·목록 길이·0/물리 밖 SID가 앞의 유효 조각에도 효과를 만들지 않아야 한다.
        for (int kind = 0; kind < 5; kind++) { ConstructionNotice notice = Basic(); if (kind == 0) notice.Type = 255; else if (kind == 1) notice.Sids.Clear(); else if (kind == 2) notice.Sids.AddRange(Enumerable.Repeat((ushort)50, 19)); else notice.Sids.Add(kind == 3 ? (ushort)0 : (ushort)24000); Assert.ThrowsAny<ArgumentException>(() => body.Handle(notice)); }
        Assert.Equal(0, effects); Assert.Equal(7u, state.HistoryCounter); Assert.Throws<ArgumentException>(() => new RawConstructionNotice(pool, types, state, hooks with { Refresh = null }));
        if (edition == OriginalEdition.Patch1078) Assert.Throws<ArgumentException>(() => new RawConstructionNotice(pool, types, state, hooks with { RemoveContained = null })); else Assert.Throws<InvalidOperationException>(() => body.ActualHandle(ReadOnlyMemory<byte>.Empty));
        Assert.Throws<ArgumentException>(() => RawConstructionNotice.MakeConfirmHooks(new(24000, false, edition: edition), body, new()));
    }

    /// <summary>같은 현재 권한을 배치 뒤 다시 읽어 자동 건설 시작을 선택한다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CurrentAuthorityIsReadAfterPlacement(bool actual)
    {
        var pool = new RawSidPool(24000, false); var types = Types(); types[100].Flags1 = 0x10; pool.RawSlot(50)[10] = 100; bool boss = true, next = false; int started = 0; var state = new ConstructionNoticeState { SharedAuthority = () => boss }; var hooks = Quiet() with { Place = _ => boss = next, ActualPlace = (_, _, _) => boss = next, Start = (sid, _) => { Assert.Equal(50, sid); started++; } }; var body = new RawConstructionNotice(pool, types, state, hooks); var notice = Basic();
        if (actual) body.ActualHandle(Packet(notice)); else body.Handle(notice); Assert.Equal(0, started); next = true; state.Authority = false;
        if (actual) body.ActualHandle(Packet(notice)); else body.Handle(notice); Assert.Equal(1, started);
    }

    /// <summary>독립 입력의 현재 TYPE188개를 준비한다.</summary>
    private static OriginalTypeRecord[] Types() => Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
    /// <summary>첫 SID와 전체 시각 비트를 가진 알려진 입력 통지를 만든다.</summary>
    private static ConstructionNotice Basic() { var notice = new ConstructionNotice { Type = 100, X = 20, Y = 21, Argument = 7, Direction = 6, Player = 3, Quality = 3, TimeLow = 0x12345678, TimeHigh = 0x40081234 }; notice.Sids.Add(50); return notice; }
    /// <summary>입력 통지만 실제512BYTE 형식으로 쓴다.</summary>
    private static byte[] Packet(ConstructionNotice notice) { var bytes = new byte[512]; RawConstructionPacket.Write(notice, new(), bytes); return bytes; }
    /// <summary>다섯 좌표를 원문 little endian40BYTE로 관측한다.</summary>
    private static string History(ConstructionNoticePoint[] points)
    {
        var bytes = new byte[40];
        // 원래 좌표 비트를 입력 순서대로 관측한다.
        for (int index = 0; index < 5; index++) { BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(index * 8), points[index].X); BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(index * 8 + 4), points[index].Y); }
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
    /// <summary>합성 검사의 명시 경계만 비우며 실제 제품 장치와 구별한다.</summary>
    private static ConstructionNoticeHooks Quiet() => new() { Clear = _ => { }, Place = _ => { }, MoveBuilder = (_, _, _, _) => { }, FindPriest = _ => 0, ContainedType = _ => 0, RemoveContained = (_, _) => { }, Immobile = _ => true, Approach = (_, _, _, _) => new(), TryMove = (_, _, _, _) => false, Refund = (_, _) => { }, Destroy = (_, _) => { }, Start = (_, _) => { }, Refresh = () => { } };
}
