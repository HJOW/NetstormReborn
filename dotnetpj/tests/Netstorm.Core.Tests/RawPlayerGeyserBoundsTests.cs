using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Tests;
using static Netstorm.Core.Tests.GeyserBoundsFixtureSupport;

// 원문439입력의 전체16BYTE·진단/현재 전역과 고정/현재/지연 Player base를 대조한다.
namespace Netstorm.Core.Tests;

/// <summary>최초 record 값 복사와 진입this/현재base의 서로 다른 수명을 검증한다.</summary>
public sealed class RawPlayerGeyserBoundsTests
{
    /// <summary>음수 지역/Player 입력도 원문 signed 값의 DWORD 비트로 읽는다.</summary>
    private static uint Number(string value) => value.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToUInt32(value[2..], 16) : unchecked((uint)long.Parse(value, System.Globalization.CultureInfo.InvariantCulture));
    /// <summary>원문 입력의 기본/대체6BYTE만 구성하고 위치/프레임을 계산하지 않는다.</summary>
    private static byte[] Record(string[] row, bool alternate = false) => [unchecked((byte)(((Number(row[2]) + (alternate ? 7u : 0)) & 63) | (Number(row[3]) << 6))), 0xa5, unchecked((byte)(Number(row[4]) ^ (alternate ? 0x55u : 0))), 17, 29, 41];
    /// <summary>원문 청크 크기/중복 지역/미발견·signedBYTE 검색 입력만 설치한다.</summary>
    private static ChunkMap Map(string[] row)
    {
        (int Width, int Height)[] dimensions = [(16, 16), (3, 4), (1, 1)]; var size = dimensions[Number(row[12])]; var map = new ChunkMap(size.Width, size.Height);
        // 유효 물리 지도 안의 모든 기본 record를 입력으로 채운다.
        for (int x = 0; x < size.Width; x++)
        {
            // 첫 일치의 검색 순서는 실제 모듈이 결정한다.
            for (int y = 0; y < size.Height; y++) { map.At(x, y).Island = 127; map.At(x, y).Record = [31, 41, 59, 26, 53, 58]; }
        }
        // 원문에 명시한 지역/record 입력만 같은 물리 항목에 설치한다.
        void Set(int x, int y, byte region, bool alternate = false) { map.At(x, y).Island = region; map.At(x, y).Record = Record(row, alternate); }
        int px = Math.Min(2, size.Width - 1), py = Math.Min(3, size.Height - 1); uint layout = Number(row[11]);
        if (layout == 0) Set(px, py, 7); else if (layout == 1) { Set(Math.Min(3, size.Width - 1), 0, 7); Set(0, Math.Min(3, size.Height - 1), 7, true); }
        else if (layout == 3) { Set(px, py, 7); Set(0, 0, 8, true); } else if (layout == 4) Set(px, py, 255); else if (layout == 5) Set(px, py, 128);
        return map;
    }
    /// <summary>세 공개 메모리 결합 방식이 동일439행의 전체 출력/현재 상태/진단을 재생한다.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Original439InputsMatchFixedCurrentAndDeferredPlayerBase(bool currentBase, bool deferred)
    {
        var pool = new RawSidPool(32768); int count = 0;
        // 기대 열을 계산에 공급하지 않고 독립 원문20열의 현재 입력만 준비한다.
        foreach (string[] row in X86Fixture.Read("player-geyser-bounds"))
        {
            Assert.Equal(20, row.Length); ChunkMap map = Map(row); OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); (int X, int Y)[] feet = [(1, 1), (2, 3), (0, 1), (-1, 2)]; var foot = feet[Number(row[13])]; RiftTypeFrames[] frames = Frames(types, foot.X, foot.Y, Number(row[14]) != 0);
            int owner = int.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture), player = owner is >= 0 and < 9 ? owner : 1; byte[] players = new byte[9 * 0xb4]; Put(players, player * 0xb4 + 0x50, Number(row[6]), 1); Put(players, player * 0xb4 + 0x78, Number(row[5]));
            bool battle = Number(row[7]) != 0, mission = Number(row[8]) != 0, metamap = Number(row[9]) != 0, mutated = false; byte mapSize = unchecked((byte)Number(row[10])); uint piece = 107, mutation = Number(row[15]); uint[] directions = [0, 4, 0, 6, 2, 7, 3, 5, 1]; List<uint> trace = [];
            if (Number(row[16]) != 0)
            {
                // ROM 기본값 대신 같은 현재 방향표 자체를 변경한다.
                for (int index = 0; index < directions.Length; index++) directions[index] = (directions[index] + 2) & 7;
            }
            var state = new PlayerGeyserBoundsState { Battle = () => battle, Mission = () => mission, Metamap = () => metamap, MapSize = () => mapSize, PuzzlePieceType = () => piece, PlayerDirections = () => directions };
            // 정상 복귀 가능한 원문 진단이 지정한 현재 변경만 재생한다.
            void Assertion(PlayerGeyserBoundsAssertion kind)
            {
                trace.Add((uint)kind); if (mutated || mutation == 0) return; mutated = true;
                if (mutation == 1) Put(players, player * 0xb4 + 0x78, 8); else if (mutation == 2) { mission = false; mapSize = 3; } else if (mutation == 3) { mission = true; types[107].FootX = 3; }
                else if (mutation == 4) { types[107].FootX = 2; types[107].FootY = 3; piece = 108; } else if (mutation == 5) map.At(Math.Min(2, map.XLength() - 1), Math.Min(3, map.YLength() - 1)).Record = Record(row, true);
            }
            var body = deferred ? new RawPlayerGeyserBounds(() => players, pool, map, types, frames, state, Assertion) : new RawPlayerGeyserBounds(pool, map, types, frames, players, state, Assertion); Assert.Same(pool, body.Pool); Assert.Same(map, body.Map);
            if (currentBase) { if (!deferred) body.BindCurrentPlayers(() => players); byte[] old = players; players = old.ToArray(); old.AsSpan().Fill(0xee); }
            byte[] output = new byte[16];
            // 원문 부분record 출력 뒤의 stale BYTE도 그대로 유지한다.
            for (int index = 0; index < 4; index++) Put(output, index * 4, 0xdeadbeef);
            if (row[0] == "B") { var area = body.Bounds(unchecked((uint)owner)); Put(output, 0, BitConverter.SingleToUInt32Bits(area.Left)); Put(output, 4, BitConverter.SingleToUInt32Bits(area.Top)); Put(output, 8, BitConverter.SingleToUInt32Bits(area.Right)); Put(output, 12, BitConverter.SingleToUInt32Bits(area.Bottom)); }
            else if (row[0] == "R") body.RegionRecord(unchecked((int)Number(row[5]))).CopyTo(output, 0);
            else { Assert.Equal("P", row[0]); var area = body.Placement(owner, Record(row)); Put(output, 0, unchecked((uint)area.Left)); Put(output, 4, unchecked((uint)area.Top)); Put(output, 8, unchecked((uint)area.Right)); Put(output, 12, unchecked((uint)area.Bottom)); }
            Assert.Equal(row[17], Words(BinaryPrimitives.ReadUInt32LittleEndian(output), BinaryPrimitives.ReadUInt32LittleEndian(output.AsSpan(4)), BinaryPrimitives.ReadUInt32LittleEndian(output.AsSpan(8)), BinaryPrimitives.ReadUInt32LittleEndian(output.AsSpan(12))));
            Assert.Equal(row[18], Words(battle ? 1u : 0, mission ? 1u : 0, metamap ? 1u : 0, mapSize, piece, unchecked((uint)types[107].FootX), unchecked((uint)types[107].FootY), BinaryPrimitives.ReadUInt32LittleEndian(players.AsSpan(player * 0xb4 + 0x78)))); Assert.Equal(row[19], trace.Count == 0 ? "-" : Words(trace.ToArray())); count++;
        }
        Assert.Equal(439, count);
    }
    /// <summary>현재base는 매 진입 선택하되 진단 중 base가 바뀌어도 이미 선택한 this를 유지한다.</summary>
    [Fact]
    public void SelectedThisSurvivesCurrentBaseReplacementAndExplicitRecordSkipsGetter()
    {
        var pool = new RawSidPool(32768); var map = new ChunkMap(2, 2); map.At(0, 0).Island = 7; map.At(0, 0).Record = [0, 0, 0x21, 0, 0, 0]; map.At(1, 0).Island = 8; map.At(1, 0).Record = [0, 0, 0x43, 0, 0, 0]; OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var frames = Frames(types, 1, 1, false); byte[] before = new byte[1620], after = new byte[1620], current = before; Put(before, 0xb4 + 0x78, 7); Put(after, 0xb4 + 0x50, 2, 1); Put(after, 0xb4 + 0x78, 7); int reads = 0, assertions = 0;
        var state = new PlayerGeyserBoundsState { Battle = () => true, Mission = () => true, Metamap = () => false, MapSize = () => 0, PuzzlePieceType = () => 107, PlayerDirections = () => new uint[9] };
        var body = new RawPlayerGeyserBounds(pool, map, types, frames, before, state, kind => { Assert.Equal(PlayerGeyserBoundsAssertion.InactivePlayer, kind); assertions++; Put(before, 0xb4 + 0x78, 8); current = after; }); body.BindCurrentPlayers(() => { reads++; return current; });
        var first = body.Bounds(1); Assert.Equal(60f, first.Left); Assert.Equal(76f, first.Top); Assert.Equal(1, reads); Assert.Equal(1, assertions); var second = body.Bounds(1); Assert.Equal(28f, second.Left); Assert.Equal(44f, second.Top); Assert.Equal(2, reads);
        Put(before, 0xb4 + 0x50, 2, 1); current = []; var selected = body.BoundsRecord(1, before.AsSpan(0xb4, 0xb4)); Assert.Equal(60f, selected.Left); Assert.Equal(2, reads);
    }
    /// <summary>지연 구성이 Player getter를 호출하지 않고 선택된 진입의 물리 크기/중복만 거부한다.</summary>
    [Fact]
    public void DeferredConstructorAndPhysicalPlayerBoundsStayLazy()
    {
        var pool = new RawSidPool(32768); var map = new ChunkMap(); OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var frames = Frames(types, 1, 1, false); int reads = 0;
        var body = new RawPlayerGeyserBounds(() => { reads++; return []; }, pool, map, types, frames, new(), _ => { }); Assert.Equal(0, reads); Assert.Throws<ArgumentOutOfRangeException>(() => body.Bounds(9)); Assert.Equal(0, reads); Assert.Throws<ArgumentOutOfRangeException>(() => body.Bounds(1)); Assert.Equal(1, reads); Assert.Throws<ArgumentException>(() => body.BindCurrentPlayers(() => [])); Assert.Throws<ArgumentNullException>(() => new RawPlayerGeyserBounds(pool, map, types, frames, new byte[1620], new(), null!));
    }
    /// <summary>현재 Player 패턴 폭/높이도 같은 실제 Canon checking/진단 소유자를 소비한다.</summary>
    [Fact]
    public void ActualCanonDimensionsUseSharedCheckingAndPreserveDiagnosticException()
    {
        var pool = new RawSidPool(32768); var map = new ChunkMap(); OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray(); var frames = Frames(types, 1, 1, false, 0x20); int reported = 0; var failure = new IOException("Player 범위 Canon 진단 중단");
        var diagnostics = new CanonDecoderDiagnostics { Checking = new(1u), Assertion = (_, _, line) => { Assert.Equal(0x325u, line); reported++; throw failure; } };
        var body = new RawPlayerGeyserBounds(pool, map, types, frames, new byte[1620], new() { PuzzlePieceType = () => 107, DecoderDiagnostics = diagnostics }, _ => throw new InvalidOperationException("다른 Player 진단 미선택"));
        Assert.Same(failure, Assert.Throws<IOException>(() => body.OriginPlacement(new byte[] { 3, 1, 0, 7, 0xaa, 0xbb }))); Assert.Equal(1, reported);
    }
}
