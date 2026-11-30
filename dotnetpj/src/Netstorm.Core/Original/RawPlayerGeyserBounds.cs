using System.Buffers.Binary;

// Player의 실제 청크 record·현재 Canon 배치와 DWORD 좌표 변환을 같은 물리에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>정상 복귀 뒤 현재 전역/필드로 계속 진행하는 원문 진단 순서다.</summary>
public enum PlayerGeyserBoundsAssertion
{
    /// <summary>Player에 everLoggedIn/AI flags가 없다.</summary>
    InactivePlayer,
    /// <summary>PlayerId 조회가 현재 메타맵에서 실행됐다.</summary>
    Metamap,
    /// <summary>전투 밖에서 Player 청크 배치를 요청했다.</summary>
    NotBattle,
    /// <summary>배치의 Player 번호가1~8 밖이다.</summary>
    InvalidPlayer,
    /// <summary>현재 영역 패턴 셀에 맞는 실제 프레임이 없다.</summary>
    MissingFrame,
}
/// <summary>별도 모드/옵션 사본 대신 실제 현재 전역을 읽는 참조 묶음이다.</summary>
public sealed class PlayerGeyserBoundsState
{
    /// <summary>현재 전투 모드를 조회한다.</summary>
    public Func<bool>? Battle { get; set; }
    /// <summary>현재 미션 배치 모드를 조회한다.</summary>
    public Func<bool>? Mission { get; set; }
    /// <summary>현재 메타맵 모드를 조회한다.</summary>
    public Func<bool>? Metamap { get; set; }
    /// <summary>간격3/4/5/6을 선택하는 현재 옵션BYTE다.</summary>
    public Func<byte>? MapSize { get; set; }
    /// <summary>현재 영역 패턴 타입DWORD다.</summary>
    public Func<uint>? PuzzlePieceType { get; set; }
    /// <summary>복사하지 않고 현재 같은 Player 방향9DWORD를 빌린다.</summary>
    public Func<ReadOnlySpan<uint>>? PlayerDirections { get; set; }
    /// <summary>동일 지형/섬/설치 수명의 실제 Canon 진단 소유자다.</summary>
    public CanonDecoderDiagnostics? DecoderDiagnostics { get; set; }
    /// <summary>함수/소유자 참조를 값 복사하며 실제 전역은 계속 공유한다.</summary>
    internal PlayerGeyserBoundsState Copy() => (PlayerGeyserBoundsState)MemberwiseClone();
}
/// <summary>0048f5c0/432430/431ff0/432050의 실제 Player·청크·Canon 범위 본체다.</summary>
public sealed class RawPlayerGeyserBounds
{
    /// <summary>PATCH Player 레코드 한 행의 실제BYTE 폭이다.</summary>
    private const int PlayerBytes = 0xb4;
    /// <summary>현재 Player everLoggedIn/AI flags BYTE다.</summary>
    private const int FlagsOffset = 0x50;
    /// <summary>현재 Player 지역 signedDWORD다.</summary>
    private const int RegionOffset = 0x78;
    /// <summary>원문 칸 좌표의 양쪽 확장값이다.</summary>
    private const float Expansion = 4;
    /// <summary>현재 프레임/진단이 사용하는 같은 실제 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>축약 섬 목록 대신 실제 청크 지도를 빌린다.</summary>
    public ChunkMap Map { get; }
    /// <summary>현재 TYPE 발자국을 복사하지 않는188행이다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 TYPE의 실제 프레임 코드188행이다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>고정 입력만 사용하는 기존 Player 메모리다.</summary>
    private readonly ReadOnlyMemory<byte> _players;
    /// <summary>각 Bounds 진입에서 현재 base를 한 번 선택하는 장기 조회기다.</summary>
    private Func<ReadOnlySpan<byte>>? _currentPlayers;
    /// <summary>진단 뒤 각 위치에서 다시 읽는 현재 전역 참조다.</summary>
    private readonly PlayerGeyserBoundsState _state;
    /// <summary>정상 복귀/예외를 구별하는 실제 원문 진단이다.</summary>
    private readonly Action<PlayerGeyserBoundsAssertion> _assertion;
    /// <summary>고정9기록을 결합하며 생성 시 실제 Player를 조회하지 않는다.</summary>
    public RawPlayerGeyserBounds(RawSidPool pool, ChunkMap chunks, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, ReadOnlyMemory<byte> players, PlayerGeyserBoundsState state, Action<PlayerGeyserBoundsAssertion> assertion)
        : this(pool, chunks, types, frames, players, state, assertion, null) { }
    /// <summary>실제 장기 Player 조회기만 보관하고 할당/9기록 검사는 선택된 진입까지 지연한다.</summary>
    public RawPlayerGeyserBounds(Func<ReadOnlySpan<byte>> players, RawSidPool pool, ChunkMap chunks, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, PlayerGeyserBoundsState state, Action<PlayerGeyserBoundsAssertion> assertion)
        : this(pool, chunks, types, frames, default, state, assertion, players) { }
    /// <summary>같은 실제 판본·지도/표와 진단만 검증하고 getter는 호출하지 않는다.</summary>
    private RawPlayerGeyserBounds(RawSidPool pool, ChunkMap chunks, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, ReadOnlyMemory<byte> players, PlayerGeyserBoundsState state, Action<PlayerGeyserBoundsAssertion> assertion, Func<ReadOnlySpan<byte>>? currentPlayers)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(chunks); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(assertion);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188 || currentPlayers is null && players.Length != 9 * PlayerBytes) throw new ArgumentException("Player 간헐천 범위의 현재 원본 자료/진단 누락");
        Pool = pool; Map = chunks; _types = types; _frames = frames; _players = players; _currentPlayers = currentPlayers; _state = state.Copy(); _assertion = assertion;
    }
    /// <summary>현재 전역의 선택된 조회기 누락만 거부한다.</summary>
    private static T Need<T>(T? read) where T : Delegate => read ?? throw new InvalidOperationException("Player 간헐천 범위의 현재 전역 미연결");
    /// <summary>DWORD 청크 좌표의 실제<<4를 signed로 해석한 뒤 float로 저장한다.</summary>
    private static float Cell(int value) => unchecked((int)((uint)value << 4));
    /// <summary>현재 Player getter를 처음 연결하고 초기 base를 조회하거나 복사하지 않는다.</summary>
    public void BindCurrentPlayers(Func<ReadOnlySpan<byte>> players)
    {
        ArgumentNullException.ThrowIfNull(players); if (_currentPlayers is not null) throw new ArgumentException("현재 Player 범위 조회기의 중복"); _currentPlayers = players;
    }
    /// <summary>현재9기록을 한 번 선택하고 실제 물리 폭을 검사한다.</summary>
    private ReadOnlySpan<byte> Players()
    {
        ReadOnlySpan<byte> result = _currentPlayers is { } read ? read() : _players.Span; if (result.Length != 9 * PlayerBytes) throw new ArgumentOutOfRangeException("players", "현재 Player 범위의9기록 물리 부족"); return result;
    }
    /// <summary>y행/x열 순서의 첫 signed 섬BYTE 일치에서6BYTE를 값 복사한다. 미발견은0이다.</summary>
    public byte[] RegionRecord(int region)
    {
        // 원문은 각 행에서 x를 먼저 증가시킨다.
        for (int y = 0; y < Map.YLength(); y++)
        {
            // 첫 일치 뒤의 같은 지역 레코드는 읽지 않는다.
            for (int x = 0; x < Map.XLength(); x++)
            {
                ref ChunkEntry entry = ref Map.At(x, y); if (unchecked((sbyte)entry.Island) == region) return entry.Record.AsSpan(0, 6).ToArray();
            }
        }
        return new byte[6];
    }
    /// <summary>현재 타입을 먼저 선택하고 실제 Canon 생성/진단 뒤 같은 타입의 현재 발자국을 계산한다.</summary>
    private (int Width, int Height) Dimensions(ReadOnlySpan<byte> record)
    {
        if (record.Length != 6) throw new ArgumentException("실제 청크 record6BYTE 필요", nameof(record)); uint type = Need(_state.PuzzlePieceType)(); ReadOnlySpan<CanonPattern> patterns = CanonDecoder.TerritoryPatterns();
        if (type >= _types.Count || (record[0] & 63) >= patterns.Length) throw new ArgumentOutOfRangeException(nameof(record), "Player 범위 현재 타입/패턴 물리 범위");
        var decoder = new CanonDecoder(_frames[(int)type], patterns[record[0] & 63], (record[0] >> 6) * 2, 0, 0, () => _assertion(PlayerGeyserBoundsAssertion.MissingFrame), Pool.Edition, _state.DecoderDiagnostics);
        int[] bounds = decoder.Bounds(_types[(int)type].FootX, _types[(int)type].FootY); return (unchecked((int)((uint)bounds[2] - (uint)bounds[0])), unchecked((int)((uint)bounds[3] - (uint)bounds[1])));
    }
    /// <summary>record 위치 nibble 대신 실제 패턴 폭/높이를 원점6,6에 더한다.</summary>
    public ChunkRect OriginPlacement(ReadOnlySpan<byte> record)
    {
        var size = Dimensions(record); return new(6, 6, unchecked((int)(6u + (uint)size.Width)), unchecked((int)(6u + (uint)size.Height)));
    }
    /// <summary>매 호출 현재 옵션BYTE로 원문 로컬 간격3/4/5/6을 선택한다.</summary>
    private uint Spacing() { byte size = Need(_state.MapSize)(); if (size >= 4) throw new ArgumentOutOfRangeException("mapSize", "Player 배치 현재 옵션 물리 범위"); return (uint)(size + 3); }
    /// <summary>현재 미션의 패턴/위치 또는 현재 전투 옵션/Player 방향의 청크 배치다.</summary>
    public ChunkRect Placement(int player, ReadOnlySpan<byte> record)
    {
        if (!Need(_state.Battle)()) _assertion(PlayerGeyserBoundsAssertion.NotBattle); if (player < 1 || player > 8) _assertion(PlayerGeyserBoundsAssertion.InvalidPlayer);
        if (Need(_state.Mission)())
        {
            var size = Dimensions(record); uint x = (uint)(record[2] & 15) + 1, y = (uint)(record[2] >> 4) + 1; return new((int)x, (int)y, unchecked((int)(x + (uint)size.Width)), unchecked((int)(y + (uint)size.Height)));
        }
        ReadOnlySpan<uint> directions = Need(_state.PlayerDirections)(); if (directions.Length != 9 || player < 0 || player >= 9) throw new ArgumentOutOfRangeException(nameof(player), "Player 배치 방향표 물리 범위");
        uint direction = directions[player], even = direction & ~1u; if (even >= TerrainBuilder.NeighborCells.Length) throw new ArgumentOutOfRangeException(nameof(player), "Player 배치 현재 방향 물리 범위"); var (dx, dy) = TerrainBuilder.NeighborCells[(int)even];
        uint px = unchecked(9u + Spacing() * (uint)dx), py = unchecked(9u + Spacing() * (uint)dy); if ((direction & 1) != 0) { px = unchecked(px - Spacing() * (uint)dy); py = unchecked(py + Spacing() * (uint)dx); }
        return new(unchecked((int)(px - 2)), unchecked((int)(py - 2)), unchecked((int)px), unchecked((int)py));
    }
    /// <summary>현재 base는 진입에서 한 번만 고르고 같은 b4 this를 진단 뒤에도 유지한다.</summary>
    public FortRandomRectangle Bounds(uint player)
    {
        if (player >= 9) throw new ArgumentOutOfRangeException(nameof(player), "Player 간헐천 범위의9기록 경계"); ReadOnlySpan<byte> players = Players(); return BoundsRecord(player, players.Slice((int)player * PlayerBytes, PlayerBytes));
    }
    /// <summary>flags 진단→현재region record값복사→현재PlayerId/모드 진단→배치→칸변환/양끝4확장이다.</summary>
    public FortRandomRectangle BoundsRecord(uint player, ReadOnlySpan<byte> selected)
    {
        if (player >= 9 || selected.Length != PlayerBytes) throw new ArgumentOutOfRangeException(nameof(player), "선택한 Player this의 실제 b4 물리 범위");
        if ((selected[FlagsOffset] & 0x22) == 0) _assertion(PlayerGeyserBoundsAssertion.InactivePlayer); byte[] record = RegionRecord(BinaryPrimitives.ReadInt32LittleEndian(selected[RegionOffset..]));
        if (Need(_state.Metamap)()) _assertion(PlayerGeyserBoundsAssertion.Metamap); ChunkRect rectangle = Placement((int)player, record);
        return new((float)((double)Cell(rectangle.Left) - Expansion), (float)((double)Cell(rectangle.Top) - Expansion), (float)((double)Cell(rectangle.Right) + Expansion), (float)((double)Cell(rectangle.Bottom) + Expansion));
    }
}
