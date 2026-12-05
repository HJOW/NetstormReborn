using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Core.Original;
using Netstorm.Tests;

// 최초 x86 자료의 후보/생성·현재 Player·공유 자원 및 일반 제외 요청을 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>기대 출력으로 입력을 재구성하지 않는 로컬 간헐천의 원문 대조다.</summary>
public sealed class LocalGeyserTests
{
    /// <summary>signed 또는0x 입력을 원래 하위DWORD 비트로 읽는다.</summary>
    private static uint N(string value) => value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToUInt32(value[2..], 16) : unchecked((uint)long.Parse(value, CultureInfo.InvariantCulture));
    /// <summary>원문 단정도 좌표의 비트다.</summary>
    private static uint Bits(float value) => BitConverter.SingleToUInt32Bits(value);
    /// <summary>원문 문자열의 DWORD를 문화권과 무관하게 잇는다.</summary>
    private static string Words(params uint[] values) => string.Join(',', values.Select(value => value.ToString(CultureInfo.InvariantCulture)));
    /// <summary>실행기에 직접 공급한 다섯 사각형 입력이다.</summary>
    private static FortRandomRectangle Rectangle(uint profile) => profile switch { 0 => new(16, 24, 48, 56), 1 => new(16.25f, 24.5f, 48.75f, 56.25f), 2 => new(16, 24, 16.5f, 24.5f), 3 => new(16, 24, 15, 23), 4 => new(0, 0, 2, 2), _ => throw new ArgumentOutOfRangeException(nameof(profile)) };
    /// <summary>선택한 실제 DWORD 또는 BYTE만 쓴다.</summary>
    private static void Put(Span<byte> bytes, int offset, uint value, bool single = false) { if (single) bytes[offset] = (byte)value; else BinaryPrimitives.WriteUInt32LittleEndian(bytes[offset..], value); }
    /// <summary>독립 Player 프로필의 flags/지역만 작성한다.</summary>
    private static void Players(byte[] players, uint profile)
    {
        uint[] flags = new uint[9], regions = Enumerable.Repeat(127u, 9).ToArray();
        if (profile == 1) { flags[1] = 2; regions[1] = 1; }
        else if (profile == 2) { flags[1] = 2; regions[1] = 1; flags[2] = 32; regions[2] = 2; }
        else if (profile == 3) { flags[4] = 34; regions[4] = 4; flags[5] = 2; regions[5] = 5; }
        else if (profile == 4) { flags = [0, 1, 2, 32, 34, 0, 0, 2, 32]; regions = [127, 1, 127, 3, 4, 5, 127, 7, 8]; }
        // 같은9기록의 해당 원본 폭만 쓰고 나머지 필드는 유지한다.
        for (int owner = 0; owner < 9; owner++) { Put(players, owner * 180 + 0x50, flags[owner], true); Put(players, owner * 180 + 0x78, regions[owner]); }
    }
    /// <summary>원문에 넘긴 hash0/프레임 입력을 같은 실제 raw 슬롯에 설치한다.</summary>
    private static void Surface(RawSidPool pool, RawSquidHash hash, RiftTypeFrames[] frames, uint profile)
    {
        if (profile == 0) return; string pattern = profile == 1 ? "FFFFFFFFF" : profile == 2 ? "FBICANGDH" : "fbicangdh"; List<RiftFrameCode> codes = [];
        // 명시한 첫3×3의 입력이며 출력 좌표를 역산하지 않는다.
        for (int index = 0; index < 9; index++) { int sid = 20 + index; pool.RawSlot(sid)[10] = 97; Put(pool.RawSlot(sid), 36, (uint)index); hash.Cell(0, 31 + index / 3, 35 + index % 3) = (ushort)sid; codes.Add(new((byte)pattern[index], 65, (byte)index, 0)); }
        frames[97] = new(codes);
    }
    /// <summary>실제 계산 밖의 명시된 생성/공간·변경 입력과 효과 기록이다.</summary>
    private sealed class Environment
    {
        /// <summary>본문과 공유한 현재 독립 전역이다.</summary>
        internal required LocalGeyserState State { get; init; }
        /// <summary>본문과 같은 최근 목록이다.</summary>
        internal required RawPostPopList Recent { get; init; }
        /// <summary>현재 반복이 선택하는 실제 Player 입력이다.</summary>
        internal required byte[] CurrentPlayers { get; set; }
        /// <summary>Pop 효과가 변경하는 같은 TYPE다.</summary>
        internal required OriginalTypeRecord[] Types { get; init; }
        /// <summary>실제 주소 연결 검사만 사용하는 별도 공유 자원이다.</summary>
        internal IntBox? SharedPool { get; set; }
        /// <summary>명시된 설정 반환이다.</summary>
        internal uint Predictable { get; init; }
        /// <summary>명시된 외부 효과 변경 프로필이다.</summary>
        internal uint Mutation { get; init; }
        /// <summary>원문 관측 경계와 같은 실제 factory 반환 순번이다.</summary>
        internal uint Created { get; private set; }
        /// <summary>원문 TimeSeed에 입력한 같은 double다.</summary>
        internal double Time { get; init; }
        /// <summary>실제 외부 호출의 순서를 기록한다.</summary>
        internal List<string> Trace { get; } = [];
        /// <summary>삭제/Pop 효과가 선택하는 같은 현재 자원 주소다.</summary>
        private IntBox Pool => SharedPool ?? State.ResourcePool;
        /// <summary>실제 큰 하위만 공급하며 후보/반복/최근/자원 결과를 계산하지 않는다.</summary>
        internal LocalGeyserHooks Hooks() => new()
        {
            ConfigInt = (key, fallback) => { Assert.Equal("predictableGeysers", key); Assert.Equal(1, fallback); Trace.Add("Config"); return (int)Predictable; },
            WallSeconds = () => { Trace.Add("Time"); return Time; },
            PlayerBounds = owner =>
            {
                Trace.Add("Bounds:" + owner); if (Mutation == 2 && owner == 1) { State.FirstPlayerQuantity = 1; Put(CurrentPlayers, 2 * 180 + 0x50, 32, true); Put(CurrentPlayers, 2 * 180 + 0x78, 2); }
                float origin = owner * 16; return new(origin, origin, origin + 32, origin + 32);
            },
            NegativeQuantity = () => Trace.Add("Assert"),
            Destroy = (sid, flags) => { Assert.Equal(9, sid); if (Mutation == 3) Pool.Value = 12000; Trace.Add($"Destroy:{sid}:{flags}"); },
            Confirm = request => Trace.Add("Confirm:" + Words(request.Type, Bits(request.X), Bits(request.Y), request.Player, request.Argument, request.Direction, request.Flags, request.TimeLow, request.TimeHigh, request.Quality)),
            Create = (type, flags) => { int sid = (int)(50 + Created++); Trace.Add($"Create:{type}:{flags}:{sid}"); return sid; },
            Pop = (sid, x, y, flags) => { Trace.Add($"Pop:{sid}:{Bits(x)}:{Bits(y)}:{flags}"); if (Mutation == 1) { Pool.Value = 16777217; Types[122].Cost = 4000; Recent.Count = 4; } else if (Mutation == 3) Pool.Value += 1000; },
        };
    }
    /// <summary>독립·공유 자원·실제 GameAux·현재/지연 Player의 다섯 구성 경로로 원문221행 전부를 재생한다.</summary>
    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, true, true, false)]
    [InlineData(true, true, true, true)]
    public void Original221InputsMatchAcrossActualOwners(bool shared, bool gameOwner, bool currentBase, bool deferred)
    {
        int count = 0;
        // 입력과 외부 효과를 행마다 독립 구성하고 원문 출력10열 전체를 비교한다.
        foreach (string[] row in X86Fixture.Read("local-geyser"))
        {
            Assert.Equal(26, row.Length); var pool = new RawSidPool(32768); var hash = new RawSquidHash(); byte[] spots = Enumerable.Repeat((byte)N(row[3]), 65536).ToArray(), players = new byte[1620];
            OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[122].Cost = 2000; types[84].FootX = types[84].FootY = 256; RiftTypeFrames[] frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
            if (N(row[8]) != 0)
            {
                Span<byte> raw = pool.RawSlot(9); BinaryPrimitives.WriteUInt16LittleEndian(raw[8..], 0); raw[10] = 84; raw[40] = 0; Put(raw, 14, Bits(255)); Put(raw, 18, Bits(255));
                // 명시된 넓은 고갈된 간헐천을 실제 finder hash3에 입력한다.
                for (int y = 0; y < 16; y++)
                {
                    // 모든 검색 버킷에서 같은 경계 SID9를 받는 원문 입력이다.
                    for (int x = 0; x < 16; x++) hash.Cell(3, x, y) = 9;
                }
            }
            Surface(pool, hash, frames, N(row[15])); var recent = new RawPostPopList { Count = 3, Entries = [31, 32, 33, 34, 35, 36, 37] }; var state = new LocalGeyserState { Boss = N(row[5]) != 0, Fort = N(row[6]) != 0, FirstPlayerQuantity = unchecked((int)N(row[12])), LastPlayerQuantity = unchecked((int)N(row[13])) }; state.ResourcePool.Value = unchecked((int)N(row[7])); Players(players, N(row[9]));
            if (N(row[14]) == 2) { Put(players, 180 + 0x50, 2, true); Put(players, 180 + 0x78, 1); }
            var environment = new Environment { State = state, Recent = recent, CurrentPlayers = players, Types = types, Predictable = N(row[10]), Time = BitConverter.UInt64BitsToDouble(ulong.Parse(row[11], CultureInfo.InvariantCulture)), Mutation = N(row[14]) };
            var aux = new RawGameAuxState(); aux.ResourcePool = state.ResourcePool.Value; var sharedPool = gameOwner ? aux.ResourcePoolBox : new IntBox { Value = state.ResourcePool.Value };
            if (gameOwner) { state.SharedGeyserType = () => aux.GeyserType; state.GeyserType = 70; }
            if (shared) { state.ResourcePool.Value = -777; environment.SharedPool = sharedPool; }
            LocalGeyserHooks hooks = environment.Hooks(); hooks = hooks with { PlayerBoundsRecord = (owner, _) => hooks.PlayerBounds!(owner) };
            var body = deferred ? new RawLocalGeyser(() => players, pool, hash, spots, types, frames, recent, state, hooks) : new RawLocalGeyser(pool, hash, spots, types, frames, players, recent, state, hooks);
            if (currentBase) { if (!deferred) body.BindCurrentPlayers(() => players); byte[] old = players; players = old.ToArray(); environment.CurrentPlayers = players; old.AsSpan().Fill(0xee); }
            Assert.Same(pool, body.Pool); Assert.Same(recent, body.Recent); if (shared) { body.BindResourcePool(sharedPool); Assert.Same(sharedPool, body.ResourcePool); }
            var random = new GameRandom(N(row[1])); var point = new LocalGeyserPoint { X = BitConverter.UInt32BitsToSingle(0xdeadbeef), Y = BitConverter.UInt32BitsToSingle(0xcafebabe) }; uint result = 0;
            if (row[0] == "T") result = body.TryCandidate(random, Rectangle(N(row[2])), ref point) ? 1u : 0u;
            else if (row[0] == "P") body.Populate(unchecked((int)N(row[4])), random, Rectangle(N(row[2]))); else { Assert.Equal("G", row[0]); body.Generate(); }
            uint[] actual = [result, Bits(point.X), Bits(point.Y), random.State(), recent.Count]; Assert.Equal(row.Skip(16).Take(5).Select(N), actual);
            Assert.Equal(row[21], Words(recent.Entries)); Assert.Equal(N(row[22]), unchecked((uint)body.ResourcePool.Value)); if (shared) Assert.Equal(-777, state.ResourcePool.Value);
            Assert.Equal(N(row[23]), unchecked((uint)state.FirstPlayerQuantity)); Assert.Equal(N(row[24]), environment.Created); Assert.Equal(row[25], environment.Trace.Count == 0 ? "-" : string.Join('|', environment.Trace)); count++;
        }
        Assert.Equal(221, count);
    }
    /// <summary>실행기에 입력한 최대8개 제외 사각형만 공급하며 결과를 계산하지 않는다.</summary>
    private static FortRandomRectangle[] Exclusions(uint profile) => profile switch { 0 => [], 1 => [new(30, 34, 36, 40)], 2 => [new(33, 37, 33, 37)], 3 => [new(50, 50, 55, 55)], 4 => Enumerable.Repeat(new FortRandomRectangle(0, 0, 1, 1), 7).Append(new(30, 34, 36, 40)).ToArray(), 5 => [new(36, 40, 30, 34)], _ => throw new ArgumentOutOfRangeException(nameof(profile)) };
    /// <summary>일반 지형/허공/제외 요청183개에서 원문 전체 출력과 현재 Player 변경을 비교한다.</summary>
    [Fact]
    public void General183InputsMatchMixedTerrainAndCurrentPlayerExclusions()
    {
        int count = 0;
        // 원문23입력 열만 실행에 넘기고 출력11열을 그대로 대조한다.
        foreach (string[] row in X86Fixture.Read("geyser-placement"))
        {
            Assert.Equal(35, row.Length); var pool = new RawSidPool(32768); var hash = new RawSquidHash(); byte[] spots = Enumerable.Repeat((byte)N(row[3]), 65536).ToArray(), players = new byte[1620]; OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); types[122].Cost = 2000; types[84].FootX = types[84].FootY = 256; RiftTypeFrames[] frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); Surface(pool, hash, frames, N(row[15])); Players(players, 0);
            if (row[0] == "P")
            {
                // 제외 finder의 생성 전 독립 프로필만 실제 필드에 쓴다.
                for (uint owner = 1; owner <= 8; owner++) { uint profile = N(row[21]); bool active = profile == 1 && owner == 1 || profile == 3 || profile == 4 && owner <= 3 || profile == 5 && owner == 4; uint flags = active ? 1u : profile == 2 && owner == 1 ? 2u : profile == 2 && owner == 2 ? 32u : 0; Put(players, (int)owner * 180 + 0x50, flags, true); Put(players, (int)owner * 180 + 0x78, active ? owner : 127); }
            }
            if (N(row[20]) != 0) spots[35 * 256 + 31] = N(row[3]) == 2 ? (byte)0 : (byte)2;
            var recent = new RawPostPopList { Count = 3, Entries = [31, 32, 33, 34, 35, 36, 37] }; var state = new LocalGeyserState { Boss = N(row[5]) != 0, Fort = N(row[6]) != 0, FirstPlayerQuantity = unchecked((int)N(row[12])), LastPlayerQuantity = unchecked((int)N(row[13])) }; state.ResourcePool.Value = unchecked((int)N(row[7]));
            var environment = new Environment { State = state, Recent = recent, CurrentPlayers = players, Types = types }; LocalGeyserHooks original = environment.Hooks();
            var hooks = original with
            {
                RegionExists = region => { environment.Trace.Add("Exists:" + region); if (N(row[23]) == 1 && region == 1) { Put(players, 2 * 180 + 0x50, 1, true); Put(players, 2 * 180 + 0x78, 2); } return region >= 0 && region < 9 && (N(row[22]) == 1 || N(row[22]) == 2 && region % 2 != 0); },
                PlayerBounds = owner => { if (N(row[23]) == 2) { Put(players, 3 * 180 + 0x50, 1, true); Put(players, 3 * 180 + 0x78, 3); } return original.PlayerBounds!(owner); },
            };
            var body = new RawLocalGeyser(pool, hash, spots, types, frames, players, recent, state, hooks); var random = new GameRandom(N(row[1])); var point = new LocalGeyserPoint { X = BitConverter.UInt32BitsToSingle(0xdeadbeef), Y = BitConverter.UInt32BitsToSingle(0xcafebabe) }; uint result = 0;
            if (row[0] == "T") result = body.TryCandidate(random, Rectangle(N(row[2])), ref point, N(row[17]), N(row[18]), Exclusions(N(row[19]))) ? 1u : 0u;
            else body.Populate(unchecked((int)N(row[4])), random, Rectangle(N(row[2])), new(N(row[16]), N(row[17]), N(row[18])));
            uint[] actual = [result, Bits(point.X), Bits(point.Y), random.State(), recent.Count]; Assert.Equal(row.Skip(24).Take(5).Select(N), actual); Assert.Equal(row[29], Words(recent.Entries)); Assert.Equal(N(row[30]), unchecked((uint)body.ResourcePool.Value)); Assert.Equal(N(row[31]), unchecked((uint)state.FirstPlayerQuantity)); Assert.Equal(N(row[32]), environment.Created); Assert.Equal(row[33], environment.Trace.Count == 0 ? "-" : string.Join('|', environment.Trace)); Assert.Equal(row[34], Convert.ToHexStringLower(players)); count++;
        }
        Assert.Equal(183, count);
    }
    /// <summary>지역 존재 효과 뒤 base가 바뀌어도 이미 선택한 this는 유지하고 다음 차례는 현재base를 고른다.</summary>
    [Fact]
    public void SelectedPlayerRecordSurvivesEffectsAndGenerateStillChecksBoundsBeforeBoss()
    {
        var pool = new RawSidPool(32768); var hash = new RawSquidHash(); byte[] spots = new byte[65536], before = new byte[1620], after = new byte[1620], current = before; OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); RiftTypeFrames[] frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray();
        Put(before, 180 + 0x50, 1, true); Put(before, 180 + 0x78, 7); Put(after, 360 + 0x50, 1, true); Put(after, 360 + 0x78, 8); var recent = new RawPostPopList { Entries = [1, 2, 3, 4, 5], Count = 3 }; var state = new LocalGeyserState { Boss = false }; var environment = new Environment { State = state, Recent = recent, Types = types, CurrentPlayers = before, Predictable = 1 }; List<uint> seen = []; int reads = 0;
        LocalGeyserHooks hooks = environment.Hooks() with
        {
            RegionExists = region => { Assert.True(region is 7 or 8); current = after; return true; },
            PlayerBoundsRecord = (owner, record) =>
            {
                seen.Add(owner); ReadOnlySpan<byte> expected = (owner == 1 ? before : after).AsSpan((int)owner * 180, 180); Assert.True(record.Overlaps(expected, out int offset)); Assert.Equal(0, offset);
                if (owner == 1) current = after; return new(BinaryPrimitives.ReadUInt32LittleEndian(record[0x78..]), 0, 20, 30);
            },
        };
        var body = new RawLocalGeyser(() => { reads++; return current; }, pool, hash, spots, types, frames, recent, state, hooks); Assert.Equal(0, reads);
        FortRandomRectangle[] exclusions = body.PlayerExclusions(); Assert.Equal(new uint[] { 1, 2 }, seen); Assert.Equal(8, reads); Assert.Equal(-5f, exclusions[0].Left); Assert.Equal(-4f, exclusions[1].Left);
        Put(before, 180 + 0x50, 2, true); Put(after, 360 + 0x50, 32, true); current = before; seen.Clear(); body.Generate(); Assert.Equal(new uint[] { 1, 2 }, seen); Assert.Equal(16, reads); Assert.Equal(3u, recent.Count); Assert.Equal(0u, environment.Created);
    }
    /// <summary>공유 권한 관문과 선택된 제외 하위 누락에서 최근 쓰기/난수의 원문 접두를 보존한다.</summary>
    [Fact]
    public void ActualBossAndSelectedExclusionFailureKeepPrefix()
    {
        var pool = new RawSidPool(32768); var hash = new RawSquidHash(); byte[] players = new byte[1620]; OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); RiftTypeFrames[] frames = Enumerable.Range(0, 188).Select(_ => new RiftTypeFrames([])).ToArray(); var recent = new RawPostPopList { Entries = [1, 2, 3, 4, 5], Count = 3 }; bool boss = false; var state = new LocalGeyserState { SharedBoss = () => boss };
        Put(players, 180 + 0x50, 1, true); Put(players, 180 + 0x78, 1); var environment = new Environment { State = state, Recent = recent, Types = types, CurrentPlayers = players }; var body = new RawLocalGeyser(pool, hash, new byte[65536], types, frames, players, recent, state, environment.Hooks()); var random = new GameRandom(123);
        body.Populate(0, random, default, new(1, 1, 1)); Assert.Equal(3u, recent.Count); boss = true; state.Boss = false;
        Assert.Throws<InvalidOperationException>(() => body.Populate(0, random, default, new(1, 1, 1))); Assert.Equal(0u, recent.Count); Assert.Equal(123u, random.State()); Assert.Empty(environment.Trace);
        body.Populate(-1, random, default); Assert.Equal(new[] { "Assert" }, environment.Trace); Assert.Equal(123u, random.State());
        var shared = new IntBox { Value = 71 }; body.BindResourcePool(shared); body.BindResourcePool(shared); Assert.Equal(71, body.ResourcePool.Value); Assert.Throws<InvalidOperationException>(() => body.BindResourcePool(new()));
        Assert.Throws<ArgumentException>(() => new RawLocalGeyser(pool, hash, new byte[65536], types, frames, players, recent, state, environment.Hooks() with { Create = null }));
        Assert.Throws<ArgumentException>(() => body.BindCurrentPlayers(() => players));
    }
    /// <summary>최근5개는 전체 장부와 별도이며 prepared 대여/반납은 보존하고 fresh만 같은 배열을 지운다.</summary>
    [Fact]
    public void RecentStoragePreservesPreparedAndClearsOnlyFreshWorld()
    {
        var storage = new RawSurfaceStorage(); RawPostPopList recent = storage.RecentGeysers; uint[] entries = recent.Entries; Assert.Equal(5, entries.Length); Assert.NotSame(recent, storage.SidLists.Geysers); entries[2] = 73; recent.Count = 3;
        using (storage.AcquirePrepared()) { Assert.Same(recent, storage.RecentGeysers); Assert.Equal(73u, entries[2]); Assert.Equal(3u, recent.Count); }
        Assert.Equal(3u, recent.Count); using (storage.Acquire()) { Assert.Same(entries, recent.Entries); Assert.Equal(0u, recent.Count); Assert.All(entries, value => Assert.Equal(0u, value)); }
    }
}
