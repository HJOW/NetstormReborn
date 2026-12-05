using System.Buffers.Binary;
using System.Text;

// 같은 실제 공간·Player·현재 전역을 사용하는 로컬/일반 간헐천 생성이다.
namespace Netstorm.Core.Original;

/// <summary>후보 실패에서도 마지막 반올림 좌표를 보존하는 원본 두 float다.</summary>
public struct LocalGeyserPoint
{
    /// <summary>실제 Pop 기준 x이며 받침 확정 좌표보다2 크다.</summary>
    public float X;
    /// <summary>실제 Pop 기준 y이며 받침 확정 좌표보다2 크다.</summary>
    public float Y;
}
/// <summary>00486130의 제외/지형/허공 허용 DWORD다. 로컬 요청은0/0/1이다.</summary>
public readonly record struct GeyserPlacementOptions
{
    /// <summary>현재 참여 Player의 범위를 제외한다.</summary>
    public uint ExcludePlayers { get; init; }
    /// <summary>spot 하위6비트가2인 지형을 허용한다.</summary>
    public uint AllowLand { get; init; }
    /// <summary>spot 하위6비트가0인 허공을 허용한다.</summary>
    public uint AllowVoid { get; init; }
    /// <summary>명시 로컬 기본값을 만든다. default 값 대신 이 생성자를 사용한다.</summary>
    public GeyserPlacementOptions() : this(0, 0, 1) { }
    /// <summary>원본 세 DWORD의 비영 판정을 그대로 보관한다.</summary>
    public GeyserPlacementOptions(uint excludePlayers, uint allowLand, uint allowVoid) { ExcludePlayers = excludePlayers; AllowLand = allowLand; AllowVoid = allowVoid; }
}
/// <summary>독립 입력과 실제 Client 전역 조회를 구별하며 생성 효과 뒤에도 현재값을 읽는다.</summary>
public sealed class LocalGeyserState
{
    /// <summary>독립 입력의 생성 권한이다.</summary>
    public bool Boss { get; set; } = true;
    /// <summary>독립 입력의 요새 관문이다.</summary>
    public bool Fort { get; set; }
    /// <summary>독립 입력의 앞 네 Player 요청 수다.</summary>
    public int FirstPlayerQuantity { get; set; } = 3;
    /// <summary>독립 입력의 뒤 네 Player 요청 수다.</summary>
    public int LastPlayerQuantity { get; set; } = 4;
    /// <summary>독립 입력만 사용하는 자원 주소다. 실제 결합 시 복사하지 않는다.</summary>
    public IntBox ResourcePool { get; } = new();
    /// <summary>독립 입력의 고갈된 간헐천 역할이다.</summary>
    public uint EmptyGeyserType { get; set; } = 84;
    /// <summary>독립 입력의 생성/비용 역할이다.</summary>
    public uint GeyserType { get; set; } = 122;
    /// <summary>독립 입력의 받침 확정 역할이다.</summary>
    public uint NoIslandType { get; set; } = 157;
    /// <summary>독립 입력의 지면 프레임 역할이다.</summary>
    public uint IsleType { get; set; } = 97;
    /// <summary>현재 실제 생성 권한을 각 Populate 진입에서 조회한다.</summary>
    public Func<bool>? SharedBoss { get; set; }
    /// <summary>권한 관문 뒤 현재 실제 요새 모드를 조회한다.</summary>
    public Func<bool>? SharedFort { get; set; }
    /// <summary>현재 실제 앞 네 Player 수량을 범위 조회 뒤 읽는다.</summary>
    public Func<int>? SharedFirstQuantity { get; set; }
    /// <summary>현재 실제 뒤 네 Player 수량을 범위 조회 뒤 읽는다.</summary>
    public Func<int>? SharedLastQuantity { get; set; }
    /// <summary>후보 생성자와 교체 시점의 실제 현재 역할이다.</summary>
    public Func<uint>? SharedEmptyGeyserType { get; set; }
    /// <summary>생성/Pop 뒤의 비용 조회도 사용하는 실제 현재 역할이다.</summary>
    public Func<uint>? SharedGeyserType { get; set; }
    /// <summary>삭제 효과 뒤의 실제 받침 역할이다.</summary>
    public Func<uint>? SharedNoIslandType { get; set; }
    /// <summary>각 지면 슬롯 비교에서 다시 읽는 실제 현재 역할이다.</summary>
    public Func<uint>? SharedIsleType { get; set; }
    /// <summary>현재 권한 또는 독립 입력을 읽는다.</summary>
    internal bool CurrentBoss() => SharedBoss?.Invoke() ?? Boss;
    /// <summary>현재 요새 모드 또는 독립 입력을 읽는다.</summary>
    internal bool CurrentFort() => SharedFort?.Invoke() ?? Fort;
    /// <summary>현재 앞 네 Player 수량을 읽는다.</summary>
    internal int CurrentFirst() => SharedFirstQuantity?.Invoke() ?? FirstPlayerQuantity;
    /// <summary>현재 뒤 네 Player 수량을 읽는다.</summary>
    internal int CurrentLast() => SharedLastQuantity?.Invoke() ?? LastPlayerQuantity;
    /// <summary>현재 고갈된 역할을 읽는다.</summary>
    internal uint CurrentEmpty() => SharedEmptyGeyserType?.Invoke() ?? EmptyGeyserType;
    /// <summary>현재 생성/비용 역할을 읽는다.</summary>
    internal uint CurrentGeyser() => SharedGeyserType?.Invoke() ?? GeyserType;
    /// <summary>현재 받침 역할을 읽는다.</summary>
    internal uint CurrentSupport() => SharedNoIslandType?.Invoke() ?? NoIslandType;
    /// <summary>현재 지면 프레임 역할을 읽는다.</summary>
    internal uint CurrentIsle() => SharedIsleType?.Invoke() ?? IsleType;
}
/// <summary>원본 계산 밖의 실제 설정·Player 경계·가상 생성/삭제·건설 확정이다.</summary>
public sealed record LocalGeyserHooks
{
    /// <summary>현재 predictableGeysers와 기본1을 조회한다.</summary>
    public Func<string, int, int>? ConfigInt { get; init; }
    /// <summary>선택된 시각 seed의 현재 벽시각이다.</summary>
    public Func<double>? WallSeconds { get; init; }
    /// <summary>독립 입력의 실제 Player 확장 범위다.</summary>
    public Func<uint, FortRandomRectangle>? PlayerBounds { get; init; }
    /// <summary>수량 음수 진단이며 복귀하면0개 요청으로 계속한다.</summary>
    public Action? NegativeQuantity { get; init; }
    /// <summary>고갈된 간헐천의 실제 가상 삭제다.</summary>
    public Action<int, uint>? Destroy { get; init; }
    /// <summary>같은 풀의 noIsland/Player0 실제 건설 확정이다.</summary>
    public Action<ConstructionConfirmRequest>? Confirm { get; init; }
    /// <summary>현재 간헐천 역할의 실제 factory다.</summary>
    public Func<uint, uint, int>? Create { get; init; }
    /// <summary>실제 생성 SID의 가상 Pop+90이다.</summary>
    public Action<int, float, float, uint>? Pop { get; init; }
    /// <summary>제외 요청에서만 선택되는 실제 지역 존재 조회다.</summary>
    public Func<int, bool>? RegionExists { get; init; }
    /// <summary>현재base 순회가 앞서 선택한 같은 Player this의 경계 호출이다.</summary>
    public Func<uint, ReadOnlySpan<byte>, FortRandomRectangle>? PlayerBoundsRecord { get; init; }
}
/// <summary>cpppj/src/o/RawLocalGeyser.cpp의 후보·최근5목록·공유 자원과 Player 순회다.</summary>
public sealed class RawLocalGeyser
{
    /// <summary>PATCH Player의 실제 한 행 폭이다.</summary>
    private const int PlayerStride = 0xb4;
    /// <summary>원본의 각 생성별 후보 시도 상한이다.</summary>
    private const int AttemptLimit = 100;
    /// <summary>전체 간헐천 목록과 구별한 최근 생성 상한이다.</summary>
    private const int RecentLimit = 5;
    /// <summary>confirm spot 조회의 실제 ROM 단정도 편향이다.</summary>
    private const float SpotBias = 0.99989998340606689453125f;
    /// <summary>현재 실제 생성/삭제와 공간 조회가 공유하는 유일한 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 전체 장부와 구별한 같은 최근 목록이다.</summary>
    public RawPostPopList Recent { get; }
    /// <summary>같은 실제 공간 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>후보/확정 사이에도 같은 현재65536BYTE를 읽는다.</summary>
    private readonly ReadOnlyMemory<byte> _spots;
    /// <summary>현재 역할별 footprint/비용을 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 지면 프레임 문자를 읽는188행이다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>독립 입력만 보관하는 고정 Player 물리다.</summary>
    private readonly ReadOnlyMemory<byte> _players;
    /// <summary>원문 반복의 각 차례에서만 호출하는 현재base 조회다.</summary>
    private Func<ReadOnlySpan<byte>>? _currentPlayers;
    /// <summary>현재 권한/수량/역할을 다시 읽는 같은 상태다.</summary>
    private readonly LocalGeyserState _state;
    /// <summary>생성자가 값 복사한 실제 하위 함수다.</summary>
    private readonly LocalGeyserHooks _hooks;
    /// <summary>실제 보상과 공유하는00595088 주소이며 값 복사를 하지 않는다.</summary>
    private IntBox? _resourcePool;
    /// <summary>고정9기록과 실제 필수 생성 장치를 결합한다.</summary>
    public RawLocalGeyser(RawSidPool pool, RawSquidHash hash, ReadOnlyMemory<byte> spots, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, ReadOnlyMemory<byte> players, RawPostPopList recent, LocalGeyserState state, LocalGeyserHooks hooks)
        : this(pool, hash, spots, types, frames, players, recent, state, hooks, null) { }
    /// <summary>구성 시 Player를 조회하지 않고 실제 순회까지 지연한다.</summary>
    public RawLocalGeyser(Func<ReadOnlySpan<byte>> players, RawSidPool pool, RawSquidHash hash, ReadOnlyMemory<byte> spots, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, RawPostPopList recent, LocalGeyserState state, LocalGeyserHooks hooks)
        : this(pool, hash, spots, types, frames, default, recent, state, hooks, players ?? throw new ArgumentNullException(nameof(players))) { }
    /// <summary>원문 자료 폭과 필수 효과만 검증하고 선택된 Player base는 조회하지 않는다.</summary>
    private RawLocalGeyser(RawSidPool pool, RawSquidHash hash, ReadOnlyMemory<byte> spots, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, ReadOnlyMemory<byte> players, RawPostPopList recent, LocalGeyserState state, LocalGeyserHooks hooks, Func<ReadOnlySpan<byte>>? currentPlayers)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(recent); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188 || spots.Length != 65536 || currentPlayers is null && players.Length != 9 * PlayerStride || currentPlayers is not null && hooks.PlayerBoundsRecord is null
            || recent.Storage.Length < RecentLimit || hooks.ConfigInt is null || hooks.WallSeconds is null || hooks.PlayerBounds is null || hooks.NegativeQuantity is null || hooks.Destroy is null || hooks.Confirm is null || hooks.Create is null || hooks.Pop is null)
            throw new ArgumentException("로컬 간헐천의 현재 원본 자료/실제 생성 경계 누락");
        Pool = pool; _hash = hash; _spots = spots; _types = types; _frames = frames; _players = players; _currentPlayers = currentPlayers; Recent = recent; _state = state; _hooks = hooks with { };
    }
    /// <summary>선택된 큰 하위의 누락을 원래 호출 위치에서 거부한다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("로컬 간헐천 실제 선택 하위 미연결");
    /// <summary>_ftol signed64의 하위DWORD이며 불확정값의 하위는0이다.</summary>
    private static int Truncate(double value) => !double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0 ? 0 : unchecked((int)(uint)(long)value);
    /// <summary>signed 상한이0 이하이면 난수 상태를 소비하지 않는다.</summary>
    private static uint Next(GameRandom random, int limit) => limit > 0 ? random.Next((uint)limit) : 0;
    /// <summary>원본 linear주소만 계산하며 x/y를 먼저 clamp하지 않는다.</summary>
    private byte Spot(int x, int y)
    {
        long index = (long)y * 256 + x; if (index < 0 || index >= _spots.Length) throw new ArgumentOutOfRangeException(nameof(x), "로컬 간헐천 spot 물리 범위"); return _spots.Span[(int)index];
    }
    /// <summary>같은 실제 자원 주소를 빌리고 다른 주소의 중복 연결만 거부한다.</summary>
    public void BindResourcePool(IntBox resourcePool) { ArgumentNullException.ThrowIfNull(resourcePool); if (_resourcePool is not null && !ReferenceEquals(_resourcePool, resourcePool)) throw new InvalidOperationException("로컬 간헐천 자원 주소 중복"); _resourcePool = resourcePool; }
    /// <summary>실제 결합은 같은 보상 주소이며 독립 입력만 상태의 주소를 쓴다.</summary>
    public IntBox ResourcePool => _resourcePool ?? _state.ResourcePool;
    /// <summary>다음 반복부터 현재base를 선택하며 연결 자체는 조회하지 않는다.</summary>
    public void BindCurrentPlayers(Func<ReadOnlySpan<byte>> players) { ArgumentNullException.ThrowIfNull(players); if (_currentPlayers is not null || _hooks.PlayerBoundsRecord is null) throw new ArgumentException("현재 간헐천 Player/선택 this 부모 중복/누락"); _currentPlayers = players; }
    /// <summary>각 원문 반복에서 한 번 선택한 실제9기록만 검증한다.</summary>
    private ReadOnlySpan<byte> Players() { ReadOnlySpan<byte> value = _currentPlayers is { } read ? read() : _players.Span; if (value.Length != 9 * PlayerStride) throw new ArgumentOutOfRangeException("players", "현재 간헐천 Player9 물리 부족"); return value; }
    /// <summary>현재base 방식은 앞서 선택한 같은 this를 유지하고 고정 입력은 owner 함수를 쓴다.</summary>
    private FortRandomRectangle SelectedBounds(uint owner, ReadOnlySpan<byte> record) => _currentPlayers is not null ? Need(_hooks.PlayerBoundsRecord)(owner, record) : _hooks.PlayerBounds!(owner);
    /// <summary>현재 flags1→지역 존재→같은 Player 경계 순서로 양끝12를 확장한다.</summary>
    public FortRandomRectangle[] PlayerExclusions()
    {
        List<FortRandomRectangle> result = [];
        // 앞선 실제 하위가 바꾼 다음 Player 기록을 매 차례 다시 읽는다.
        for (uint owner = 1; owner <= 8; owner++)
        {
            ReadOnlySpan<byte> selected = Players().Slice((int)owner * PlayerStride, PlayerStride); if ((selected[0x50] & 1) == 0) continue;
            if (!Need(_hooks.RegionExists)(BinaryPrimitives.ReadInt32LittleEndian(selected[0x78..]))) continue;
            FortRandomRectangle area = SelectedBounds(owner, selected); result.Add(new(area.Left - 12, area.Top - 12, area.Right + 12, area.Bottom + 12));
        }
        return result.ToArray();
    }
    /// <summary>로컬 후보의 마지막 좌표와 정확한 난수 소비를 보존한다.</summary>
    public bool TryCandidate(GameRandom random, FortRandomRectangle rectangle, ref LocalGeyserPoint point) => Candidate(random, rectangle, ref point, _state.CurrentEmpty(), 0, 1, []);
    /// <summary>명시 제외 영역과 두 허용 DWORD를 사용하는 일반 후보다.</summary>
    public bool TryCandidate(GameRandom random, FortRandomRectangle rectangle, ref LocalGeyserPoint point, uint allowLand, uint allowVoid, ReadOnlySpan<FortRandomRectangle> exclusions)
    {
        if (exclusions.Length > 8) throw new ArgumentOutOfRangeException(nameof(exclusions), "간헐천 finder 제외 사각형8개 물리 범위"); return Candidate(random, rectangle, ref point, _state.CurrentEmpty(), allowLand, allowVoid, exclusions);
    }
    /// <summary>높이→폭 난수·반올림·제외/3×3 spot/재사용·프레임 문자 거부를 순서대로 수행한다.</summary>
    private bool Candidate(GameRandom random, FortRandomRectangle rectangle, ref LocalGeyserPoint point, uint reuseType, uint allowLand, uint allowVoid, ReadOnlySpan<FortRandomRectangle> exclusions)
    {
        int width = Truncate((double)rectangle.Right - rectangle.Left), height = Truncate((double)rectangle.Bottom - rectangle.Top);
        if (width != 0 && height != 0) { uint dy = Next(random, height), dx = Next(random, width); point.Y = (float)((double)dy + rectangle.Top); point.X = (float)((double)dx + rectangle.Left); } else { point.X = rectangle.Left; point.Y = rectangle.Top; }
        point.X = (float)Math.Floor((double)point.X + 0.5f); point.Y = (float)Math.Floor((double)point.Y + 0.5f);
        // 포함 경계의 제외 검사는 원문처럼 첫 footprint 조회보다 먼저다.
        foreach (FortRandomRectangle excluded in exclusions) if (excluded.Left <= point.X && point.X <= excluded.Right && excluded.Top <= point.Y && point.Y <= excluded.Bottom) return false;
        float left = (float)((double)point.X - 2f), top = (float)((double)point.Y - 2f);
        if (!(rectangle.Left <= left && left <= rectangle.Right && rectangle.Top <= top && top <= rectangle.Bottom)) return false;
        int firstX = Truncate(left), firstY = Truncate(top); var pattern = new StringBuilder(); uint previousSurface = uint.MaxValue;
        // x 바깥/y 안쪽 순서와 단정도 비교를 유지한다.
        for (long x = firstX; (double)(float)x <= point.X; x++)
        {
            // 첫 거부 칸에서 뒤 칸이나 난수를 추가로 읽지 않는다.
            for (long y = firstY; (double)(float)y <= point.Y; y++)
            {
                if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(rectangle), "간헐천 후보 정수 범위");
                int sx = (int)x, sy = (int)y; byte spot = Spot(sx, sy);
                if (reuseType != 0 && FindType(sx, sy, reuseType) is var existing && existing != 0) { ReadOnlySpan<byte> raw = Pool.Slot(existing); point.X = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]); point.Y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]); return true; }
                if ((spot & 0x3d) != 0) return false; uint kind = (uint)(spot & 0x3f);
                if (allowLand == 0 && kind == 2 || allowVoid == 0 && kind == 0) return false;
                if (previousSurface != uint.MaxValue && kind != previousSurface) return false; previousSurface = kind;
                int surface = sx >= 0 && sy >= 0 && sx < 256 && sy < 256 ? _hash.BorrowEntries(0)[sy * 256 + sx] : 0;
                ReadOnlySpan<byte> current = Pool.Slot(surface);
                if (current[10] == _state.CurrentIsle())
                {
                    int frame = BinaryPrimitives.ReadInt32LittleEndian(current[36..]);
                    if (current[10] >= _frames.Count || frame < 0 || frame >= _frames[current[10]].Codes.Count) throw new ArgumentOutOfRangeException(nameof(frame), "로컬 간헐천 지면 프레임 물리 범위");
                    byte side = _frames[current[10]].Codes[frame].Side; if (side >= 'a' && side <= 'z') side = (byte)(side - 'a' + 'A'); pattern.Append((char)side);
                }
            }
        }
        string text = pattern.ToString(); int zero = text.IndexOf('\0'); if (zero >= 0) text = text[..zero]; return text != "FBICANGDH";
    }
    /// <summary>현재 TYPE genus가 정한 표면 생략과 첫 exact 일치만 사용한다.</summary>
    private int FindType(float x, float y, uint type)
    {
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(type), "현재 고갈된 간헐천 역할 범위");
        var finder = new RawSquidFinder(Pool, _hash, _types); int ix = Truncate(x), iy = Truncate(y); uint flags = (_types[(int)type].Flags2 & 6) != 0 ? 0u : 1u;
        // 앞선 칸이 바꾼 현재 raw 타입을 첫 일치까지 조회한다.
        for (int sid = finder.Begin(new(ix, iy, ix, iy), flags); sid != 0; sid = finder.Next()) if (Pool.Slot(sid)[10] == type) return sid;
        return 0;
    }
    /// <summary>원본 로컬 기본 인수0/0/1로 같은 전체 Populate에 들어간다.</summary>
    public void Populate(int quantity, GameRandom random, FortRandomRectangle rectangle) => Populate(quantity, random, rectangle, new());
    /// <summary>권한→최근 초기화→제외→100회 후보→삭제/확정/생성/Pop→최근/자원 순서다.</summary>
    public void Populate(int quantity, GameRandom random, FortRandomRectangle rectangle, GeyserPlacementOptions options)
    {
        if (!_state.CurrentBoss() || _state.CurrentFort()) return;
        if (quantity < 0) { _hooks.NegativeQuantity!(); quantity = 0; } Recent.Count = 0;
        FortRandomRectangle[] exclusions = options.ExcludePlayers != 0 ? PlayerExclusions() : []; uint reuseType = _state.CurrentEmpty();
        // 한 생성의100회 실패는 이번 요청만 끝내고 상위 Player 순회는 계속한다.
        while (quantity != 0)
        {
            LocalGeyserPoint point = default; bool found = false;
            // 같은 로컬 난수와 현재 공간을 후보 본문에 전달한다.
            for (int attempt = 0; attempt < AttemptLimit; attempt++) if (Candidate(random, rectangle, ref point, reuseType, options.AllowLand, options.AllowVoid, exclusions)) { found = true; break; }
            if (!found) return; int empty = FindType(point.X, point.Y, _state.CurrentEmpty()); if (empty != 0) _hooks.Destroy!(empty, 0x400000); quantity--;
            float x = (float)((double)point.X - 2f), y = (float)((double)point.Y - 2f);
            if ((Spot(Truncate((double)point.X + SpotBias), Truncate((double)point.Y + SpotBias)) & 2) == 0) _hooks.Confirm!(new(_state.CurrentSupport(), x, y, 0, 0, 0, 0, 0, 0, 0));
            int created = _hooks.Create!(_state.CurrentGeyser(), 0); if (created == 0) throw new InvalidOperationException("로컬 간헐천 실제 factory 생성 실패"); _hooks.Pop!(created, point.X, point.Y, 0);
            if (unchecked((int)Recent.Count) < RecentLimit) { if (Recent.Count >= Recent.Storage.Length) throw new ArgumentOutOfRangeException("recent", "로컬 간헐천 최근목록 물리 범위"); Recent.Storage[(int)Recent.Count] = (uint)created; Recent.Count++; }
            float pool = ResourcePool.Value; uint type = _state.CurrentGeyser(); if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(type), "로컬 간헐천 현재 비용 타입 범위");
            ResourcePool.Value = Math.Max(0, Truncate((double)pool - _types[(int)_state.CurrentGeyser()].Cost));
        }
    }
    /// <summary>같은 로컬 seed와 현재 Player1~8 flags/지역/수량을 원문 시점에 조회한다.</summary>
    public void Generate()
    {
        var random = new GameRandom(0xfed); if (_hooks.ConfigInt!("predictableGeysers", 1) == 0) random.SetState(RawFortFinishOwner.TimeSeed(_hooks.WallSeconds!()));
        // 권한 조기 반환을 추가하지 않으며 경계 조회 뒤 각 Populate가 현재 권한을 판단한다.
        for (uint owner = 1; owner <= 8; owner++)
        {
            ReadOnlySpan<byte> selected = Players().Slice((int)owner * PlayerStride, PlayerStride); if ((selected[0x50] & 0x22) == 0 || BinaryPrimitives.ReadUInt32LittleEndian(selected[0x78..]) == 127) continue;
            FortRandomRectangle rectangle = SelectedBounds(owner, selected); Populate(owner <= 4 ? _state.CurrentFirst() : _state.CurrentLast(), random, rectangle);
        }
    }
}
