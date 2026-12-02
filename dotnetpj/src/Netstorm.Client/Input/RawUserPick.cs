using System.Buffers.Binary;
using Netstorm.Core.Original;

// 원본 화면 선택이 같은 현재 풀·타입과 조회 장치를 사용한다.
namespace Netstorm.Client.Input;

/// <summary>화면 후보 선택에서 도달한 현재 값과 실제 검색·픽셀 판정 경계다.</summary>
public sealed class UserPickHooks
{
    /// <summary>현재 게임의 정지 여부다.</summary>
    public Func<uint>? Paused { get; set; }
    /// <summary>현재 로컬 소유자다.</summary>
    public Func<uint>? LocalOwner { get; set; }
    /// <summary>메타맵 검색 반경의 현재 선택이다.</summary>
    public Func<uint>? Metamap { get; set; }
    /// <summary>현재 건물 숨김 설정이다.</summary>
    public Func<uint>? HideBuildings { get; set; }
    /// <summary>화면 점을 현재 월드 점으로 투영한다.</summary>
    public Func<int, int, RawPathPoint>? Project { get; set; }
    /// <summary>같은 실제 검색의 첫 후보를 얻는다.</summary>
    public Func<RawPathPoint, int, int, uint>? Begin { get; set; }
    /// <summary>같은 실제 검색의 다음 후보를 얻는다.</summary>
    public Func<uint>? Next { get; set; }
    /// <summary>현재 객체의 발자국 중심이다.</summary>
    public Func<int, RawPathPoint>? Center { get; set; }
    /// <summary>현재 후보의 원본 가상 픽셀 판정이다.</summary>
    public Func<int, int, int, bool>? Hit { get; set; }
    /// <summary>함수 선택을 보관하되 각 함수가 읽는 현재 전역은 복사하지 않는다.</summary>
    internal UserPickHooks Copy() => (UserPickHooks)MemberwiseClone();
}

/// <summary>원본 004d5840의 후보 순위와 가까운 이동 유닛 보정을 복원한다.</summary>
public sealed class RawUserPick
{
    /// <summary>선택 시점의 실제 객체 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 객체 TYPE별 속성이다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>검색과 화면 효과의 현재 장치다.</summary>
    private readonly UserPickHooks _hooks;

    /// <summary>같은 10.78 풀과 TYPE, 실제 조회 장치를 빌린다.</summary>
    public RawUserPick(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, UserPickHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("화면 선택은 10.78 풀 필요", nameof(pool));
        _pool = pool; _types = types; _hooks = hooks.Copy();
    }

    /// <summary>도달한 하위 장치가 없는 경우 해당 위치에서만 실패한다.</summary>
    private static T Need<T>(T? hook) where T : class => hook ?? throw new InvalidOperationException("화면 선택의 실제 하위 미연결");
    /// <summary>콜백 뒤에도 현재 슬롯의 TYPE을 다시 조회한다.</summary>
    private OriginalTypeRecord Type(int sid)
    {
        int type = _pool.Slot(sid)[10];
        return type < _types.Count ? _types[type] : throw new ArgumentOutOfRangeException(nameof(sid), "화면 선택의 현재 TYPE 범위");
    }
    /// <summary>슬롯의 비정렬 float 원문을 읽는다.</summary>
    private static float Position(ReadOnlySpan<byte> raw, int offset) => BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(raw.Slice(offset, 4)));

    /// <summary>원본 순서의 후보 필터·픽셀 순위와 근접 이동 유닛을 결정한다.</summary>
    /// <param name="x">현재 논리 화면의 X다.</param>
    /// <param name="y">현재 논리 화면의 Y다.</param>
    /// <param name="force">비선택 및 추상 필터를 우회하는 원본 플래그다.</param>
    /// <returns>선택된 실제 SID 또는 0이다.</returns>
    public int Pick(int x, int y, uint force = 0)
    {
        if (Need(_hooks.Paused)() != 0) return 0;
        RawPathPoint point = Need(_hooks.Project)(x, y);
        bool meta = Need(_hooks.Metamap)() != 0;
        uint candidate = Need(_hooks.Begin)(point, meta ? 8 : 4, meta ? 8 : 7);
        int best = 0, near = 0, bestDepth = 9999;
        float bestX = 0, bestY = 0, nearest = 1.6f;
        bool bestOwned = false, bestMobile = false;
        // 실제 검색이 반환한 원문 범위의 각 후보만 현재 슬롯에서 다시 읽는다.
        while (candidate > 0 && candidate < _pool.Capacity)
        {
            if (candidate > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(candidate), "화면 선택의 WORD SID 범위");
            int sid = (int)candidate;
            bool owned = _pool.Slot(sid)[34] == Need(_hooks.LocalOwner)();
            bool mobile = owned && (Type(sid).Flags2 & 0x30000u) != 0;
            OriginalTypeRecord type = Type(sid); var raw = _pool.Slot(sid);
            bool hidden = Need(_hooks.HideBuildings)() != 0 && ((type.Flags2 & 2421574144u) != 0 || raw[10] is 164 or 84);
            if (!hidden && (force != 0 || ((type.Flags2 & 0x2000000u) == 0 && (type.Flags1 & 0x8000000u) == 0 && ((raw[40] & 0x10) == 0 || raw[34] == Need(_hooks.LocalOwner)()))))
            {
                if ((Type(sid).Flags2 & 0x30000u) != 0)
                {
                    double distance = AiPointDistanceHelper.Distance(point, Need(_hooks.Center)(sid));
                    if (distance < nearest) { nearest = (float)distance; near = sid; }
                }
                var current = _pool.Slot(sid);
                float px = Position(current, 14), py = Position(current, 18), dy = py - bestY, dx = px - bestX;
                int dz = unchecked((sbyte)current[35]) - bestDepth;
                bool allowed = owned || !bestOwned;
                if (allowed && owned == bestOwned)
                {
                    if (mobile && !bestMobile) allowed = true;
                    else if (!mobile && bestMobile) allowed = false;
                    else if (dz >= 0 && (dz != 0 || (dy <= 0f && (dy != 0f || dx <= 0f)))) allowed = false;
                }
                if (allowed && Need(_hooks.Hit)(sid, x, y))
                {
                    bestY = dy + bestY; bestDepth += dz; bestX = dx + bestX;
                    best = sid; bestOwned = owned; bestMobile = mobile;
                }
            }
            candidate = Need(_hooks.Next)();
        }
        if ((best == 0 || (Type(best).Flags2 & 0x80006u) != 0) && near != 0) best = near;
        return best;
    }
}
