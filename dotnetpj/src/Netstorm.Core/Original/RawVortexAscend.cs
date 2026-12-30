// 신전 Ascend의 반경별 적 자산 삭제와 후보 조건을 같은 raw 풀/해시/spot에서 판정한다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 VortexAscendIsland, VortexAscendHooks, RawVortexAscend 형식이 있다.
namespace Netstorm.Core.Original;

// 신전 상승 본체를 담는 네임스페이스다. cpppj src/o/RawVortexAscend.cpp를 옮겼다. 2026-12-23 DN 2.400(DN-MP-11).

/// <summary>원본 IslandList의 존재 DWORD와 소유자 DWORD다. 2026-12-23 DN 2.400에서 추가됐다.</summary>
/// <param name="Exists">원본 섬의 존재 DWORD다.</param>
/// <param name="Owner">원본 섬의 소유자 DWORD다. 0은 소유자 없는 섬이다.</param>
public readonly record struct VortexAscendIsland(uint Exists, uint Owner);

/// <summary>섬 조회·버퍼 확보·가상 삭제의 실제 외부 효과다. 2026-12-23 DN 2.400에서 추가됐다.</summary>
public sealed class VortexAscendHooks
{
    /// <summary>객체 좌표의 현재 섬 번호 조회다.</summary>
    public required Func<float, float, int> IslandNumber { get; init; }

    /// <summary>원본 new 0x50 후보 버퍼 확보다. 거짓이면 후보를 쓸 수 없다.</summary>
    public required Func<bool> ReserveCandidateBuffer { get; init; }

    /// <summary>원본 free 경계다.</summary>
    public required Action ReleaseCandidateBuffer { get; init; }

    /// <summary>고른 후보의 실제 가상 삭제다. 두 번째 값은 flags 0x100000이다.</summary>
    public required Action<Sid, uint> Destroy { get; init; }
}

/// <summary>
/// 신전 사건 0 본체 004db8e0과 후보 판정 004db680이다.
/// </summary>
/// <remarks>
/// 사용법은 같은 월드의 풀/해시/spot/TYPE/섬/난수로 만들고, 신전 정기 사건 0에서 <see cref="Tick"/>,
/// 사건 3의 다른 섬 수에 <see cref="CountForeignOwnedIslands"/>, 상승 수신의 추가 후보 판정에 <see cref="Candidate"/>를 쓴다.
/// </remarks>
public sealed class RawVortexAscend
{
    /// <summary>Ascend에서 제외하는 표면/내용물/유닛 genus 묶음이다.</summary>
    private const uint ExcludedGenus = 0x128b302u;

    /// <summary>원본 고정 new 0x50 버퍼의 DWORD 후보 수다.</summary>
    private const int CandidateCount = 20;

    /// <summary>반경 finder 생성자가 좌표에 더하는 원본 float 편향이다. 후보의 spot 좌표에는 더하지 않는다.</summary>
    private const float RadiusBias = 0.99999f;

    /// <summary>현재 후보와 부모를 읽는 raw 풀이다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>반경 finder와 0단계 표면이 함께 읽는 해시다.</summary>
    private readonly RawSquidHash _hash;

    /// <summary>현재 발자국 spot 비트 지도다.</summary>
    private readonly ReadOnlyMemory<byte> _spots;

    /// <summary>genus/flags1을 읽는 현재 TYPE 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>실제 월드의 섬 목록이다. 고정 목록 입력이면 null이다.</summary>
    private readonly RawIslandRuntime? _liveIslands;

    /// <summary>고정 입력 섬 목록이다. 실제 월드면 비어 있다.</summary>
    private readonly IReadOnlyList<VortexAscendIsland> _islands;

    /// <summary>삭제 후보 선택이 한 번 소비하는 게임 난수다.</summary>
    private readonly GameRandom _random;

    /// <summary>현재 noIsland 표면 TYPE 조회다. 후보마다 다시 읽는다.</summary>
    private readonly Func<uint> _noIslandType;

    /// <summary>실제 외부 효과다.</summary>
    private readonly VortexAscendHooks _hooks;

    /// <summary>실제 월드의 섬 목록과 연결한다.</summary>
    /// <param name="pool">같은 월드 풀이다.</param>
    /// <param name="hash">같은 월드 해시다.</param>
    /// <param name="spots">65536칸 spot 지도다.</param>
    /// <param name="types">현재 TYPE 표다.</param>
    /// <param name="islands">같은 풀의 섬 목록이다.</param>
    /// <param name="random">게임 난수다.</param>
    /// <param name="noIslandType">현재 noIsland TYPE 조회다.</param>
    /// <param name="hooks">실제 외부 효과다.</param>
    public RawVortexAscend(RawSidPool pool, RawSquidHash hash, ReadOnlyMemory<byte> spots, IReadOnlyList<OriginalTypeRecord> types,
        RawIslandRuntime islands, GameRandom random, Func<uint> noIslandType, VortexAscendHooks hooks)
        : this(pool, hash, spots, types, random, noIslandType, hooks)
    {
        ArgumentNullException.ThrowIfNull(islands);
        if (!ReferenceEquals(islands.Pool(), pool)) throw new ArgumentException("Ascend 섬 목록과 raw 풀 불일치", nameof(islands));
        _liveIslands = islands;
    }

    /// <summary>고정 섬 목록으로 만든다. 원본 대조 장면에서 쓴다.</summary>
    /// <param name="pool">같은 월드 풀이다.</param>
    /// <param name="hash">같은 월드 해시다.</param>
    /// <param name="spots">65536칸 spot 지도다.</param>
    /// <param name="types">현재 TYPE 표다.</param>
    /// <param name="islands">섬 존재/소유자 목록이다.</param>
    /// <param name="random">게임 난수다.</param>
    /// <param name="noIslandType">현재 noIsland TYPE 조회다.</param>
    /// <param name="hooks">실제 외부 효과다.</param>
    public RawVortexAscend(RawSidPool pool, RawSquidHash hash, ReadOnlyMemory<byte> spots, IReadOnlyList<OriginalTypeRecord> types,
        IReadOnlyList<VortexAscendIsland> islands, GameRandom random, Func<uint> noIslandType, VortexAscendHooks hooks)
        : this(pool, hash, spots, types, random, noIslandType, hooks)
    {
        ArgumentNullException.ThrowIfNull(islands);
        _islands = islands;
    }

    /// <summary>두 생성자가 공유하는 필수 입력 검사다.</summary>
    private RawVortexAscend(RawSidPool pool, RawSquidHash hash, ReadOnlyMemory<byte> spots, IReadOnlyList<OriginalTypeRecord> types,
        GameRandom random, Func<uint> noIslandType, VortexAscendHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(noIslandType); ArgumentNullException.ThrowIfNull(hooks);
        if (spots.Length != 65536) throw new ArgumentException("Ascend 공유 spot 지도 크기 오류", nameof(spots));
        _pool = pool; _hash = hash; _spots = spots; _types = types; _random = random; _noIslandType = noIslandType; _hooks = hooks;
        _islands = [];
    }

    /// <summary>판본별 소유자 BYTE 위치다.</summary>
    private int OwnerOffset => _pool.Edition == OriginalEdition.Patch1078 ? 34 : 32;

    /// <summary>같은 섬·허용 genus·spot/표면/flags1 조건·다른 소유자를 원본 순서로 확인한다(004db680 / CD 0044e230).</summary>
    /// <param name="sid">후보 SID다.</param>
    /// <param name="island">신전의 섬 번호다.</param>
    /// <param name="owner">신전 소유자다.</param>
    /// <returns>삭제 후보면 참이다.</returns>
    public bool Candidate(Sid sid, int island, uint owner)
    {
        byte type = _pool.Slot(sid.Value)[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "Ascend 후보 타입 오류");
        float x = Position(sid, 14), y = Position(sid, 18);
        if ((_types[type].Flags2 & ExcludedGenus) != 0) return false;
        if (_hooks.IslandNumber(x, y) != island) return false;
        int cellX = Truncate(x), cellY = Truncate(y);
        if (cellX < 0 || cellX >= 256 || cellY < 0 || cellY >= 256) throw new ArgumentOutOfRangeException(nameof(sid), "Ascend spot 지도 범위 오류");
        int index = cellY * 256 + cellX;
        if ((_spots.Span[index] & 2) != 0)
        {
            ushort support = _hash.Entries(0)[index];
            if (support == 0 || _pool.Slot(support)[10] == _noIslandType()) return false;
        }
        else
        {
            byte current = _pool.Slot(sid.Value)[10];
            if (current >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "Ascend 후속 후보 타입 오류");
            if ((_types[current].Flags1 & 0x200000u) == 0) return false;
        }

        return _pool.Slot(sid.Value)[OwnerOffset] != owner;
    }

    /// <summary>
    /// 신전 주변 반경에서 후보를 처음 20개까지 모아 하나를 삭제한다(004db8e0 / CD 0044ee30).
    /// </summary>
    /// <param name="temple">상승 중인 신전 SID다.</param>
    /// <param name="count">정기 사건 횟수이며 반경으로 쓴다. 32를 넘으면 64다.</param>
    /// <returns>반경 64에서 후보가 없으면 거짓(예약 종료)이다.</returns>
    public bool Tick(Sid temple, uint count)
    {
        int radius = unchecked((int)count);
        if (radius > 32) radius = 64;
        int island = _hooks.IslandNumber(Position(temple, 14), Position(temple, 18));
        // finder 생성자처럼 편향을 더해 절삭한 좌표에 부호 있는 반경을 더하고 뺀다.
        int x = RadiusCoordinate(Position(temple, 14)), y = RadiusCoordinate(Position(temple, 18));
        int negative = unchecked(0 - radius);
        var finder = new RawSquidFinder(_pool, _hash, _types);
        int sid = finder.Begin(new SquidSearchArea(unchecked(x + negative), unchecked(y + negative), unchecked(x + radius), unchecked(y + radius)));
        bool allocated = _hooks.ReserveCandidateBuffer();
        var candidates = new Sid[CandidateCount];
        int size = 0;
        try
        {
            // 후보 소유자는 매번 현재 신전 슬롯에서 읽고 20개가 차면 다음 탐색 없이 멈춘다.
            while (sid != 0)
            {
                var current = new Sid(unchecked((ushort)sid));
                if (Candidate(current, island, _pool.Slot(temple.Value)[OwnerOffset]))
                {
                    if (!allocated) throw new InvalidOperationException("Ascend 후보 버퍼 확보 실패");
                    candidates[size++] = current;
                    if (size == candidates.Length) break;
                }

                sid = finder.Next();
            }

            if (size != 0) _hooks.Destroy(candidates[(int)_random.Next((uint)size)], 0x100000u);
        }
        finally
        {
            _hooks.ReleaseCandidateBuffer();
        }

        return size != 0 || radius != 64;
    }

    /// <summary>존재하며 소유자가 0이 아니고 인자와 다른 섬의 수를 센다(0046f480 / CD 004bdba0).</summary>
    /// <param name="owner">자기 소유자 번호다.</param>
    /// <returns>다른 소유자의 섬 수다.</returns>
    public uint CountForeignOwnedIslands(uint owner)
    {
        uint result = 0;
        if (_liveIslands is not null)
        {
            // 원본처럼 반복마다 signed 개수와 현재 기록을 다시 읽는다.
            for (int index = 0; index < unchecked((int)_liveIslands.Count()); index++)
            {
                if (_liveIslands.Exists(index) != 0 && _liveIslands.Owner(index) != owner && _liveIslands.Owner(index) != 0) result++;
            }

            return result;
        }

        // 빈 번호와 소유자 없는 섬은 세지 않는다.
        foreach (VortexAscendIsland island in _islands)
        {
            if (island.Exists != 0 && island.Owner != 0 && island.Owner != owner) result++;
        }

        return result;
    }

    /// <summary>슬롯의 비정렬 좌표 float를 읽는다.</summary>
    private float Position(Sid sid, int offset) =>
        BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid.Value).Slice(offset, 4)));

    /// <summary>원본 ftol의 low DWORD를 signed로 읽는다.</summary>
    private static int Truncate(float value)
    {
        double wide = value;
        if (!(wide >= -9223372036854775808.0 && wide < 9223372036854775808.0)) throw new ArgumentOutOfRangeException(nameof(value), "Ascend 좌표 CRT 범위 오류");
        return unchecked((int)(uint)(ulong)(long)wide);
    }

    /// <summary>x87 double 합을 절삭한 반경 좌표다(0041d7a0 / CD 00440a80).</summary>
    private static int RadiusCoordinate(float value)
    {
        double biased = (double)value + RadiusBias;
        if (!(biased >= -2147483648.0 && biased < 2147483648.0)) throw new ArgumentOutOfRangeException(nameof(value), "Ascend 반경 좌표 범위 오류");
        return (int)biased;
    }
}
