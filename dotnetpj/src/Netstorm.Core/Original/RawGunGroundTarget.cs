// AI의 별도 지상 검색을 같은 실제 풀/해시/TYPE/총 표적에 연결한다.

namespace Netstorm.Core.Original;

// 지상 검색 모듈을 담는 네임스페이스다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.
// 근거: cpppj o/RawGunGroundTarget.h/.cpp의 RawGunGroundTarget이다. 세션 결선은 R6 후속에서 잇는다.

// 원문 각 조회 위치에서 다시 읽는 현재 값이다.
public sealed class GunGroundTargetGlobals
{
    /// <summary>00541178의 현재 보행 운반체 제외 TYPE다. 초기값은 72다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    public Func<uint>? ExcludedType { get; set; }

    /// <summary>00541074의 현재 Depend Form TYPE다. 초기값은 1이다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    public Func<uint>? DependType { get; set; }

    /// <summary>005e4794의 현재 원본 진단 활성화다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    public RawCheckingFlag? Checking { get; set; }

    /// <summary>00594fc8의 현재 전역 모드다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    public Func<bool>? Metamap { get; set; }

    /// <summary>00540bc4의 현재 권한이다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    public Func<bool>? Boss { get; set; }

    /// <summary>원본 진단 장치이며 반환하면 원래 순서로 계속한다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    public Action<string, uint>? Assertion { get; set; }
}

// AI의 배치 group 3이 쓰는 별도 지상 표적 검색이다.
// 근거: cpppj o/RawGunGroundTarget.h/.cpp의 RawGunGroundTarget이다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.
public sealed class RawGunGroundTarget
{
    /// <summary>원본 float 0.99999이며 일반 ceil의 0.9999와 다르다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private const float SnapBias = 0.99999f;

    /// <summary>후보 flags1의 "hit points 있음" 비트다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private const uint HitPoints = 0x10u;

    /// <summary>후보 flags2의 비행 비트다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private const uint Airborne = 0x120000u;

    /// <summary>후보 flags2의 보행 비트다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private const uint Walker = 0x10000u;

    /// <summary>현재 상태/좌표를 읽는 실제 풀이다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>네 단계 실제 공간 해시다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private readonly RawSquidHash _hash;

    /// <summary>현재 발자국/flags1/flags2/group이다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>현재 사거리/높이 확장이다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private readonly IReadOnlyList<GunTargetType> _targetTypes;

    /// <summary>같은 HP/서버대역/동맹/사제수량·발자국 필터다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private readonly RawGunTarget _targeting;

    /// <summary>현재 friendlyFire와 Player 동맹 조회다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private readonly GunTargetState _state;

    /// <summary>원본 각 조회 위치에서 다시 읽는 현재값이다. 2026-12-10 R6-live4c19 지상 검색 본체 이식에서 추가됐다.</summary>
    private readonly GunGroundTargetGlobals _globals;

    /// <summary>같은 PATCH 물리풀과 현재 전체 TYPE를 빌린다.</summary>
    /// <param name="pool">현재 상태/좌표의 실제 풀이다.</param>
    /// <param name="hash">네 단계 실제 공간 해시다.</param>
    /// <param name="types">현재 전체 TYPE 표다.</param>
    /// <param name="targetTypes">현재 사거리/높이 확장 표다.</param>
    /// <param name="targeting">같은 HP/서버대역/동맹/사제수량·발자국 필터다.</param>
    /// <param name="state">현재 friendlyFire와 Player 동맹 조회다.</param>
    /// <param name="globals">원문 각 조회 위치에서 다시 읽는 현재값이다.</param>
    public RawGunGroundTarget(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<GunTargetType> targetTypes, RawGunTarget targeting, GunTargetState state, GunGroundTargetGlobals globals)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(targetTypes);
        ArgumentNullException.ThrowIfNull(targeting);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(globals);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount || targetTypes.Count != types.Count || !ReferenceEquals(pool, targeting.Pool))
        {
            throw new ArgumentException("지상 표적 같은 PATCH 풀/TYPE 누락", nameof(pool));
        }

        _pool = pool;
        _hash = hash;
        _types = types;
        _targetTypes = targetTypes;
        _targeting = targeting;
        _state = state;
        _globals = globals;
    }

    /// <summary>도달한 실제 하위 누락을 빈 결과로 대신하지 않는다.</summary>
    /// <typeparam name="T">장치 대리자 형식이다.</typeparam>
    /// <param name="function">확인할 장치다.</param>
    /// <returns>연결된 장치다.</returns>
    private static T Need<T>(T? function) where T : class => function ?? throw new InvalidOperationException("AI 지상 표적 실제 하위 미연결");

    /// <summary>같은 실제 풀 연결을 확인한다.</summary>
    /// <returns>이 몸체가 쓰는 슬롯 풀이다.</returns>
    public RawSidPool Pool => _pool;

    /// <summary>정상 지도/사거리의 signed 절삭이다. 물리 주소 범위 밖 입력은 거부한다.</summary>
    /// <param name="value">절삭할 값이다.</param>
    /// <returns>절삭한 signed 값이다.</returns>
    private static int Integer(double value)
    {
        if (!double.IsFinite(value) || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "지상 표적 정수 좌표 범위");
        }

        return (int)value;
    }

    /// <summary>0041d7a0처럼 원본 float 0.99999를 더한 뒤 다시 절삭한다.</summary>
    /// <param name="value">자를 값이다.</param>
    /// <returns>절삭한 칸 번호다.</returns>
    private static int Cell(float value) => Integer((double)value + SnapBias);

    /// <summary>범위 조합이 signed 넘침으로 다른 주소가 되지 않게 거부한다.</summary>
    /// <param name="center">기준 칸이다.</param>
    /// <param name="distance">더할 사거리다.</param>
    /// <param name="maximum">참이면 더하고 거짓이면 뺀다.</param>
    /// <returns>사각형 경계 칸이다.</returns>
    private static int Bound(int center, int distance, bool maximum)
    {
        long value = (long)center + (maximum ? distance : -distance);
        if (value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(center), "지상 표적 검색 사각형 범위");
        }

        return (int)value;
    }

    /// <summary>진단 뒤 현재 head를 읽으며 free/dead 자식과 TYPE 0도 원본 필터대로 통과시킨다.</summary>
    /// <param name="parent">조회할 부모 SID 값이다.</param>
    /// <returns>의존 후보가 있으면 참이다.</returns>
    private bool HasDependency(int parent)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(parent);
        RawCheckingFlag checking = Need(_globals.Checking);
        if ((bool)checking && !Need(_globals.Metamap)() && (raw[RawSidPool.StateOffset] & RawSidPool.DeadBit) != 0 && !Need(_globals.Boss)())
        {
            Need(_globals.Assertion)("inMetamapMode || !cont.isDead() || boss || yesIKnowThatIShouldntLookInsideMyselfDuringADestroy", 0x158);
        }

        int current = raw[6] | (raw[7] << 8);
        var visited = new HashSet<int>();
        // next는 후보가 반환되기 전에 저장하며 자산 TYPE 70 이상만 먼저 건너뛴다.
        while (current != 0)
        {
            if (current >= _pool.Capacity || !visited.Add(current))
            {
                throw new InvalidOperationException("AI 지상 Depend 체인 손상");
            }

            ReadOnlySpan<byte> candidate = _pool.Slot(current);
            int next = candidate[4] | (candidate[5] << 8);
            if (candidate[RawSidPool.TypeOffset] < 70 && candidate[RawSidPool.TypeOffset] == Need(_globals.DependType)())
            {
                return true;
            }

            current = next;
        }

        return false;
    }

    /// <summary>비행/벌룬 제외→보행 운반체의 현재 TYPE/Depend 조회 뒤 기존 실제 MayTarget이다.</summary>
    /// <param name="query">검색 문맥이다.</param>
    /// <param name="target">검사할 후보 SID 값이다.</param>
    /// <returns>표적으로 삼을 수 있으면 참이다.</returns>
    public bool MayTarget(GunTargetQuery query, int target)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(target);
        if (raw[RawSidPool.TypeOffset] >= _types.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(target), "지상 표적 현재TYPE 범위");
        }

        if ((_types[raw[RawSidPool.TypeOffset]].Flags2 & Airborne) != 0)
        {
            return false;
        }

        if ((_types[raw[RawSidPool.TypeOffset]].Flags2 & Walker) != 0)
        {
            if (query.Type == Need(_globals.ExcludedType)() || HasDependency(target))
            {
                return false;
            }
        }

        return _targeting.MayTarget(query, target);
    }

    /// <summary>00469440의 확장 발자국/반대 경계 중점과 제곱 거리다. 비교 전에 float로 줄이지 않는다.</summary>
    /// <param name="query">검색 문맥이다.</param>
    /// <param name="target">잴 후보 SID 값이다.</param>
    /// <returns>제곱 거리다.</returns>
    private double Distance(GunTargetQuery query, int target)
    {
        GunTargetRect rect = _targeting.Footprint(target);
        double midX = ((double)rect.Left + rect.Right) * 0.5, midY = ((double)rect.Top + rect.Bottom) * 0.5;
        int direction = (RawSquidNeighbors.Direction(query.CenterX, query.CenterY, (float)midX, (float)midY) + 4) & 7;
        float x, y;
        if (direction == 0 || direction == 4)
        {
            x = (float)(((double)rect.Right - rect.Left) * 0.5 + rect.Left);
            y = direction == 0 ? rect.Top : rect.Bottom;
        }
        else
        {
            x = direction == 2 ? rect.Right : rect.Left;
            y = (float)(((double)rect.Bottom - rect.Top) * 0.5 + rect.Top);
        }

        double dx = (double)query.CenterX - x, dy = (double)query.CenterY - y;
        return dx * dx + dy * dy;
    }

    /// <summary>0046b540: 문맥 방향/프레임0→중심보정사각finder5→지상조건→엄격한 거리 최솟값이다.</summary>
    /// <param name="x">볼 X다.</param>
    /// <param name="y">볼 Y다.</param>
    /// <param name="type">볼 TYPE 번호다.</param>
    /// <param name="owner">볼 소유자다.</param>
    /// <returns>고른 후보 SID며 없으면 빈 SID다.</returns>
    public Sid Find(float x, float y, uint type, uint owner)
    {
        if (type >= (uint)_types.Count || owner > 8 || !float.IsFinite(x) || !float.IsFinite(y))
        {
            throw new ArgumentOutOfRangeException(nameof(type), "지상 표적 검색 문맥 범위");
        }

        var query = new GunTargetQuery
        {
            X = x,
            Y = y,
            CenterX = x - _types[(int)type].FootX * 0.5f,
            CenterY = y - _types[(int)type].FootY * 0.5f,
            Type = type,
            Direction = 0,
            Owner = owner,
            Frame = 0,
        };
        float range = _targetTypes[(int)type].Range;
        int distance = Integer(range), cx = Cell(query.CenterX), cy = Cell(query.CenterY);
        int[] heights = new int[_targetTypes.Count];
        // 원문처럼 현재 타입 번호순으로 높이를 복사한다.
        for (int index = 0; index < heights.Length; index++)
        {
            heights[index] = _targetTypes[index].HeightExtension;
        }

        var finder = new RawSquidFinder(_pool, _hash, _types, heights);
        int first = finder.Begin(new SquidSearchArea(Bound(cx, distance, false), Bound(cy, distance, false), Bound(cx, distance, true), Bound(cy, distance, true)), 5);
        float best = range * range;
        var result = new Sid(0);
        if (!_state.FriendlyFire && (_state.AllyMask(owner) & (1u << (int)owner)) == 0)
        {
            Need(_globals.Assertion)("shootMyFriend || me->isAlly(me->getPlayerId())", 0x2fc);
        }

        // 후보 반환 시에 저장된 next와 매 후보의 현재 raw를 사용한다. 추가 ground 패널티는 없다.
        for (int sid = first; sid != 0; sid = finder.Next())
        {
            ReadOnlySpan<byte> raw = _pool.Slot(sid);
            if (raw[RawSidPool.TypeOffset] >= _types.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(type), "지상 표적 후보TYPE 범위");
            }

            if ((_types[raw[RawSidPool.TypeOffset]].Flags1 & HitPoints) == 0 || !MayTarget(query, sid))
            {
                continue;
            }

            double score = Distance(query, sid);
            if (score < best)
            {
                best = (float)score;
                result = new Sid(unchecked((ushort)sid));
            }
        }

        return result;
    }
}
