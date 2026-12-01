using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;
using static Netstorm.Core.Tests.RawPathProcessTests;

// 원문 로컬 건설 전체와 실제 공장·예측 배치의 조각 순서를 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>세 PE1450입력과 미리보기·현재 플래그·실제 배치 합성을 대조한다.</summary>
public sealed class RawConstructionLocalTests
{
    /// <summary>현재 입력과 효과만 보관하는 독립 로컬 장면이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 판본의 물리 슬롯 풀이다.</summary>
        public RawSidPool Pool { get; }
        /// <summary>효과가 현재 flags/발자국을 바꿀 수 있는 TYPE 표다.</summary>
        public OriginalTypeRecord[] Types { get; }
        /// <summary>같은 현재 Canon 메타 표다.</summary>
        public PriestPlainCanonType[] Frames { get; }
        /// <summary>현재 spot 비트를 빌리는256×256 지도다.</summary>
        public byte[] Spots { get; } = new byte[65536];
        /// <summary>같은 로컬 Player와 decoder 역할이다.</summary>
        public ConstructionLocalState State { get; } = new();
        /// <summary>관측한 실제 경계 사건이다.</summary>
        public List<string> Events { get; } = [];
        /// <summary>행별 입력이며 기대 출력과 구별한다.</summary>
        public uint[] Input { get; private set; } = [];
        /// <summary>생성 경계가 발급한 번호 수다.</summary>
        public int Born { get; private set; }
        /// <summary>판본별 최소 TYPE/프레임 표를 준비한다.</summary>
        public Scene(OriginalEdition edition = OriginalEdition.Patch1078)
        {
            Pool = new(24000, false, edition: edition); int count = edition == OriginalEdition.Patch1078 ? 188 : 171;
            Types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray(); Frames = Enumerable.Range(0, count).Select(_ => new PriestPlainCanonType()).ToArray();
        }
        /// <summary>실행기 입력으로 TYPE·Frame·Form·spot만 채운다.</summary>
        public void Prepare(uint[] v)
        {
            Input = v; Events.Clear(); Born = 0; State.LocalPlayer = v[5];
            // 이전 행의 현재 레코드를 공유하지 않도록 표를 다시 준비한다.
            for (int index = 0; index < Types.Length; index++) { Types[index] = new(); Frames[index] = new(); }
            Types[v[0]].Flags1 = v[9]; Frames[v[0]] = new() { Frames = RawConstructionClearTests.InputFrames(v[13]), DefaultFrame = unchecked((int)v[14]) };
            if (v[0] != 157) Frames[157] = new() { Frames = RawConstructionClearTests.InputFrames(v[13]), DefaultFrame = 3 };
            Types[94].FootX = unchecked((int)v[11]); Types[94].FootY = unchecked((int)v[12]); Array.Fill(Spots, unchecked((byte)(v[10] == 8 ? 0 : v[10])));
            if (v[10] == 8) { int x = (int)((double)BitConverter.UInt32BitsToSingle(v[1]) + 0.9998999834060669), y = (int)((double)BitConverter.UInt32BitsToSingle(v[2]) + 0.9998999834060669); if (x >= 0 && x < 256 && y >= 0 && y < 256) Spots[y * 256 + x] = 2; }
            Span<byte> raw = Pool.RawSlot(50); raw.Clear(); BinaryPrimitives.WriteUInt32LittleEndian(raw, 0x11010000); BinaryPrimitives.WriteUInt16LittleEndian(raw[18..], unchecked((ushort)v[0])); BinaryPrimitives.WriteUInt16LittleEndian(raw[20..], unchecked((ushort)v[6])); raw[Pool.Edition == OriginalEdition.Patch1078 ? 30 : 26] = unchecked((byte)v[7]);
        }
        /// <summary>고정 DWORD/좌표 비트를 원문 사건 표현으로 잇는다.</summary>
        public void Event(string letter, params uint[] values) => Events.Add(letter + ":" + string.Join(':', values));
        /// <summary>원문에서 명시한 외부 효과와 같은 입력 변경만 공급한다.</summary>
        public ConstructionLocalHooks Hooks() => new()
        {
            PreviewSource = sid => { Event("Q", (uint)sid, Input[8]); if (Input[16] != 0) { BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid)[20..], unchecked((ushort)(Input[6] ^ 0x108))); Pool.RawSlot(sid)[Pool.Edition == OriginalEdition.Patch1078 ? 30 : 26] = unchecked((byte)(Input[7] ^ 3)); } return Input[8]; },
            DestroyPreview = (sid, flags) => { Event("D", (uint)sid, flags); Pool.RawSlot(sid).Clear(); }, ReturnPiece = (flags, source, quality) => Event("R", flags, source, quality),
            Create = (type, flags) => { int sid = 100 + Born++; Event("C", type, flags, (uint)sid); return sid; },
            Place = request => { Event("P", request.Type, BitConverter.SingleToUInt32Bits(request.X), BitConverter.SingleToUInt32Bits(request.Y), request.Argument, request.Direction, request.Player, (uint)request.Sids.Length, request.Abstract, request.Quality); Events[^1] += ":" + (request.Sids.IsEmpty ? "-" : string.Join(',', request.Sids.ToArray())); if (request.Type == Input[0]) Types[request.Type].Flags1 ^= Input[15]; },
            MoveBuilder = (player, sid, low, high) => Event("B", player, (uint)sid, low, high),
            Send = (target, message) => { Event("S", target); Events[^1] += ":" + MessageBytes(message); },
        };
        /// <summary>같은 현재 표/지도와 값 복사한 효과로 로컬 배치기를 만든다.</summary>
        public RawConstructionLocal Body(ConstructionLocalHooks? hooks = null) => new(Pool, Types, Frames, Spots, State, hooks ?? Hooks());
    }

    /// <summary>세 PE의1450고유 입력에서 정리/반환/생성/배치/이동/서버 요청 순서를 대조한다.</summary>
    [Theory]
    [InlineData("originals", 558)]
    [InlineData("originalCD", 446)]
    [InlineData("original1037", 446)]
    public void Matches1450OriginalLocalObservations(string edition, int expectedCount)
    {
        var scene = new Scene(Edition(edition)); int count = 0;
        // 원문 기대값은 모든 로컬 효과가 끝난 뒤에만 비교한다.
        foreach (string[] row in Rows("constructionlocal-x86.tsv").Where(row => row[0] == edition))
        {
            uint[] v = Numbers(row[1]); scene.Prepare(v); scene.Body().Place(new(50, BitConverter.UInt32BitsToSingle(v[1]), BitConverter.UInt32BitsToSingle(v[2]), v[3], v[4]));
            Assert.Equal(row[2], string.Join(';', scene.Events)); Assert.Equal(v[17] + v[18], (uint)scene.Born); count++;
        }
        Assert.Equal(expectedCount, count);
    }

    /// <summary>호출자 요청 변경과 Form 삭제 뒤에도 캡처 인자를 유지하고 본 배치 뒤 현재 사제 플래그를 읽는다.</summary>
    [Fact]
    public void CapturesRequestAndFormValuesThenReadsCurrentBuilderFlag()
    {
        var scene = new Scene(); uint[] v = Plain(); v[5] = 0xffffff03; v[6] = 8; v[7] = 3; v[8] = 0; v[15] = 0x8000; scene.Prepare(v);
        var request = new ConstructionLocalRequest(50, 20, 21, 0x12345678, 0x100); var hooks = scene.Hooks(); var source = hooks.PreviewSource!;
        hooks = hooks with { PreviewSource = sid => { request = request with { Argument = 0, Direction = 0 }; return source(sid); } }; var body = scene.Body(hooks); body.Place(request);
        string events = string.Join(';', scene.Events); Assert.StartsWith("Q:50:0;D:50:0;R:8:0:3", events); Assert.Contains("B:4294967043:100:0:0", events); Assert.Contains(":305419896:256:4294967043:", events); Assert.Equal(0u, request.Argument); Assert.Equal(0u, request.Direction); Assert.Equal((byte)0, scene.Pool.Slot(50)[30]); Assert.Same(scene.Pool, body.Pool);
    }

    /// <summary>첫 효과 전 자료 검증과 삭제 뒤 잘못된 생성 WORD의 실패 접두를 구별한다.</summary>
    [Fact]
    public void InvalidInputsFailAtOriginalBoundaries()
    {
        var scene = new Scene(); scene.Prepare(Plain()); var body = scene.Body();
        Assert.Throws<ArgumentException>(() => new RawConstructionLocal(scene.Pool, scene.Types, scene.Frames, new byte[65535], scene.State, scene.Hooks()));
        Assert.Throws<ArgumentException>(() => scene.Body(scene.Hooks() with { Send = null }));
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Place(new(0, 20, 21, 0, 0))); Assert.Throws<ArgumentOutOfRangeException>(() => body.Place(new(50, float.NaN, 21, 0, 0)));
        BinaryPrimitives.WriteUInt16LittleEndian(scene.Pool.RawSlot(50)[18..], 300); Assert.Throws<ArgumentOutOfRangeException>(() => body.Place(new(50, 20, 21, 0, 0))); Assert.Empty(scene.Events);
        scene.Prepare(Plain()); scene.Types[100].Flags1 = 0x400; Assert.Throws<ArgumentOutOfRangeException>(() => body.Place(new(50, -3, 21, 0, 0))); Assert.Empty(scene.Events);
        scene.Prepare(Plain()); var invalid = scene.Body(scene.Hooks() with { Create = (_, _) => 0 }); Assert.Throws<ArgumentException>(() => invalid.Place(new(50, 20, 21, 0, 0))); Assert.Equal(new[] { "Q:50:77", "D:50:0" }, scene.Events);
    }

    /// <summary>정리 뒤 Canon 진단이 중단하면 예측 SID·배치·서버 요청은 발생하지 않는다.</summary>
    [Fact]
    public void CurrentCanonDiagnosticRunsAfterPreviewCleanup()
    {
        var scene = new Scene(); uint[] v = Plain(); v[14] = 0; scene.Prepare(v); scene.Frames[100].Frames = new([new((byte)'A', (byte)'P', 0, 0x20)]);
        int reports = 0; var failure = new IOException("로컬 Canon 진단 중단"); scene.State.DecoderDiagnostics = new() { Checking = new(() => 1), Assertion = (_, _, line) => { reports++; Assert.Equal(0x325u, line); Assert.Equal(new[] { "Q:50:77", "D:50:0" }, scene.Events); throw failure; } };
        Assert.Same(failure, Assert.Throws<IOException>(() => scene.Body().Place(new(50, 20, 21, 0, 0)))); Assert.Equal(1, reports); Assert.Equal(0, scene.Born);
    }

    /// <summary>생성 뒤 현재 flags가 받침을 요구하면 최초 범위 결과를 재사용하고 지도 밖을 읽지 않는다.</summary>
    [Fact]
    public void LateBaseFlagPreservesCreationAndRejectsMapBeforePlacement()
    {
        var scene = new Scene(); scene.Prepare(Plain()); var hooks = scene.Hooks(); var create = hooks.Create!;
        var body = scene.Body(hooks with { Create = (type, flags) => { scene.Types[100].Flags1 = 0x400; return create(type, flags); } });
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Place(new(50, -3, 21, 0, 0))); Assert.Equal(1, scene.Born); Assert.DoesNotContain(scene.Events, value => value.StartsWith("P:") || value.StartsWith("S:"));
    }

    /// <summary>같은 실제 공장·소유권·보상·배치기로 본 SID를 먼저 확보하고 받침9칸부터 놓는다.</summary>
    [Theory]
    [InlineData(OriginalEdition.Patch1078)]
    [InlineData(OriginalEdition.Cd1072)]
    public void ConnectsRealFactoryPlacementOwnerAndBridgeQuality(OriginalEdition edition)
    {
        bool patch = edition == OriginalEdition.Patch1078; var pool = new RawSidPool(24000, true, edition: edition); int count = patch ? 188 : 171;
        var types = Enumerable.Range(0, count).Select(_ => new OriginalTypeRecord()).ToArray(); var frames = Enumerable.Range(0, count).Select(_ => new PriestPlainCanonType()).ToArray();
        types[82].Flags1 = 0x8410; types[82].MaxHitPoints = 40; types[82].Cost = 250; types[82].FootX = types[82].FootY = types[157].FootX = types[157].FootY = 1; types[94].FootX = 3; types[94].FootY = 2;
        frames[82] = new() { Frames = RawConstructionClearTests.InputFrames(0), DefaultFrame = 3 }; frames[157] = new() { Frames = RawConstructionClearTests.InputFrames(0), DefaultFrame = 3 };
        var factory = new RawSquidFactory(pool, types); var books = new RawPostPopState(); var owner = new SquidOwner(pool, types, books, new()); var store = new RawSpStore(new GameRandom(), () => 1); var reward = new RawSquidReward(pool, types, books, new(), patch ? store : null); var state = new ConstructionPlaceState { LocalPlayer = 1 }; var pops = new List<int>(); var otherEvents = new List<string>();
        var placeHooks = RawConstructionShortfallTests.Hooks(otherEvents) with { Take = (_, sid) => sid, NotifySurface = _ => { }, SetOwner = (_, _) => { }, Pop = (sid, x, y, flags) => { Assert.Equal(2u, flags); if (pops.Count == 0) { Assert.Equal(18f, x); Assert.Equal(20f, y); } pops.Add(sid); Assert.Equal(1, pool.Slot(sid)[patch ? 40 : 35] & 1); Assert.Equal((byte)1, pool.Slot(sid)[patch ? 34 : 32]); } };
        var place = new RawConstructionPlace(pool, types, frames, state, reward, RawConstructionPlace.MakeHooks(pool, factory, owner, reward, patch ? store : null, state, placeHooks));
        int preview = factory.Create(82, (SidAllocation)2); Span<byte> raw = pool.AllocatedBytes(preview); BinaryPrimitives.WriteUInt16LittleEndian(raw[18..], 82); BinaryPrimitives.WriteUInt16LittleEndian(raw[20..], 8); raw[patch ? 30 : 26] = 1;
        int returned = 0, moved = 0, sent = 0, target = 0;
        var hooks = new ConstructionLocalHooks
        {
            PreviewSource = _ => 77, DestroyPreview = (sid, flags) => { Assert.Equal(0u, flags); pool.Release(sid); },
            ReturnPiece = (flags, source, quality) => { Assert.Equal(8u, flags); Assert.Equal(77u, source); Assert.Equal(1u, quality); Assert.Empty(pops); returned++; },
            MoveBuilder = (player, sid, low, high) => { Assert.Equal(1u, player); Assert.Equal(0u, low | high); Assert.True(pops.Count > 9); target = sid; moved++; },
            Send = (player, message) => { Assert.Equal(9u, player); Assert.Equal((byte)82, message.Type); Assert.Equal((byte)1, message.Quality); Assert.Equal((byte)2, message.Direction); Assert.Equal(1, moved); sent++; },
        };
        var local = new RawConstructionLocal(pool, types, frames, new byte[65536], new() { LocalPlayer = 1 }, RawConstructionLocal.MakeHooks(pool, factory, place, hooks)); local.Place(new(preview, 20, 21, 0, 2));
        Assert.Equal(1, returned); Assert.Equal(1, moved); Assert.Equal(1, sent); Assert.Equal(pops[9], target); Assert.Empty(otherEvents);
        // 실제 배치가 쓴 타입/abstract/owner와 다리 HP·품질·수명을 조각 순서로 확인한다.
        for (int index = 0; index < pops.Count; index++)
        {
            int sid = pops[index]; ReadOnlySpan<byte> piece = pool.Slot(sid); Assert.True(sid < pool.ServerFirstValue); Assert.Equal(index < 9 ? (byte)157 : (byte)82, piece[10]);
            if (index >= 9) { Assert.Equal(0u, patch ? BinaryPrimitives.ReadUInt32LittleEndian(piece[26..]) : BinaryPrimitives.ReadUInt16LittleEndian(piece[26..])); Assert.Equal(32, BinaryPrimitives.ReadUInt16LittleEndian(piece[12..]) & 0x78); int frame = patch ? BinaryPrimitives.ReadInt32LittleEndian(piece[36..]) : piece[34]; Assert.Equal(0x20, frames[82].Frames.Codes[frame].Flags & 0x20); }
        }
        var foreign = new RawSquidFactory(new(24000, true, edition: edition), types); Assert.Throws<ArgumentException>(() => RawConstructionLocal.MakeHooks(pool, foreign, place, hooks));
    }

    /// <summary>원문21BYTE 본문을 정렬 없이 관측하며 시각0/0도 비교한다.</summary>
    private static string MessageBytes(ConstructionLocalMessage message)
    {
        var raw = new byte[21]; raw[0] = message.Type; BinaryPrimitives.WriteSingleLittleEndian(raw.AsSpan(1), message.X); BinaryPrimitives.WriteSingleLittleEndian(raw.AsSpan(5), message.Y); BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(9), message.Argument); raw[11] = message.Direction; raw[12] = message.Quality; BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(13), message.TimeLow); BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(17), message.TimeHigh); return Convert.ToHexString(raw).ToLowerInvariant();
    }
    /// <summary>한 칸 일반 TYPE의 원문 입력을 준비한다.</summary>
    private static uint[] Plain() => [100, BitConverter.SingleToUInt32Bits(20), BitConverter.SingleToUInt32Bits(21), 7, 8, 3, 0, 0, 77, 0, 2, 3, 3, 0, 3, 0, 0, 1, 0];
    /// <summary>기대 출력과 분리된 입력 DWORD만 읽는다.</summary>
    private static uint[] Numbers(string value) => value.Split(',').Select(U).ToArray();
}
