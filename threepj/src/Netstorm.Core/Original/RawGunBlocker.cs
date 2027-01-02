// AI의 별도 장애물 수집·통지를 같은 실제 풀/해시/TYPE/총 표적에 연결한다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 GunBlockerState, GunBlockerHooks, RawGunBlocker 형식이 있다.
namespace Netstorm.Core.Original;

// 장애물 수집 모듈을 담는 네임스페이스다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.
// 근거: cpppj o/RawGunBlocker.h/.cpp의 RawGunBlocker다.

// TYPE 초기화의 최대 사거리와 현재 스톤 타워 번호다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.
public sealed class GunBlockerState
{
    /// <summary>캐논 사거리다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    public float CannonRange { get; set; }

    /// <summary>아처 사거리다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    public float ArcherRange { get; set; }

    /// <summary>새 장애물 크기의 발자국 TYPE다. 원문 초기값 78이다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    public uint StoneTowerType { get; set; } = 78u;
}

// 원본 Form/Kernel·현재 방향·포구와 기존 Gun 표적 지정 경계다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.
public sealed class GunBlockerHooks
{
    /// <summary>총이 없으면 빈 값이며 표적 0도 실제 값이다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    public Func<Sid, Sid?>? CurrentTarget { get; set; }

    /// <summary>004d4d00의 현재 공격 방향이다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    public Func<Sid, uint>? Mode { get; set; }

    /// <summary>SHP 포구와 TYPE 핫스폿 보정 위치다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    public Func<Sid, RawPathPoint>? Muzzle { get; set; }

    /// <summary>기존 GunProcess의 0046a960을 호출한다. 새 Gun을 만들지 않는다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    public Action<Sid, Sid>? SetTarget { get; set; }
}

// 일반 finder의 현재 해시/체인 순서와 발사기→네 캐논 방향 순회를 복원한다.
// 근거: cpppj o/RawGunBlocker.h/.cpp의 RawGunBlocker다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.
public sealed class RawGunBlocker
{
    /// <summary>원본 BoardCoord의 무효와 현재 해시 최댓값 경계의 float 상수다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private static readonly float[] InvalidPoint = [-10000f, -10000f];

    /// <summary>0.9999f 절삭 편향이다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private const float CeilBias = 0.9999f;

    /// <summary>원본 422230 중심 snap의 float 상수다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private const float SnapBias = 0.99999f;

    /// <summary>원문 0/2/4/6 순서의 현재 방향표다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private static readonly int[] Dx = [0, 1, 0, -1];

    /// <summary>원문 0/2/4/6 순서의 현재 방향표다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private static readonly int[] Dy = [-1, 0, 1, 0];

    /// <summary>PATCH 실제 소유자 바이트의 위치다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private const int OwnerOffset = 34;

    /// <summary>현재 Gun/표적/타워가 공유하는 실제 풀이다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>일반 finder의 네 단계 현재 버킷 머리다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly RawSquidHash _hash;

    /// <summary>현재 발자국/group/추상 플래그다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>현재 사거리/확장 높이다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly IReadOnlyList<GunTargetType> _targetTypes;

    /// <summary>같은 발자국 중심 getter를 재사용한다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly RawGunTarget _targeting;

    /// <summary>원문 boss/friendlyFire/방향별 동맹의 현재 값이다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly GunProcessState _process;

    /// <summary>TYPE 초기화의 최대 사거리와 현재 스톤 타워 번호다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly GunBlockerState _state;

    /// <summary>원본 Form/Kernel·현재 방향·포구와 기존 Gun 표적 지정 경계다. 2026-12-10 R6-live4c21 장애물 검색 본체 이식에서 추가됐다.</summary>
    private readonly GunBlockerHooks _hooks;

    /// <summary>같은 풀/해시/TYPE와 기존 GunTarget/프로세스 전역을 빌린다.</summary>
    /// <param name="pool">현재 Gun/표적/타워가 공유하는 실제 풀이다.</param>
    /// <param name="hash">일반 finder의 네 단계 현재 버킷 머리다.</param>
    /// <param name="types">현재 발자국/group/추상 플래그 표다.</param>
    /// <param name="targetTypes">현재 사거리/확장 높이 표다.</param>
    /// <param name="targeting">같은 발자국 중심 getter를 재사용한다.</param>
    /// <param name="process">원문 boss/friendlyFire/방향별 동맹의 현재 값이다.</param>
    /// <param name="state">TYPE 초기화의 최대 사거리와 현재 스톤 타워 번호다.</param>
    /// <param name="hooks">원본 Form/Kernel·현재 방향·포구와 기존 Gun 표적 지정 경계다.</param>
    public RawGunBlocker(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<GunTargetType> targetTypes, RawGunTarget targeting, GunProcessState process, GunBlockerState state, GunBlockerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(hash);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(targetTypes);
        ArgumentNullException.ThrowIfNull(targeting);
        ArgumentNullException.ThrowIfNull(process);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount || targetTypes.Count != types.Count || !ReferenceEquals(pool, targeting.Pool) || state.StoneTowerType >= types.Count)
        {
            throw new ArgumentException("장애물 통지의 판본/TYPE/실제 풀 누락", nameof(pool));
        }

        _pool = pool;
        _hash = hash;
        _types = types;
        _targetTypes = targetTypes;
        _targeting = targeting;
        _process = process;
        _state = state;
        _hooks = hooks;
    }

    /// <summary>도달한 실제 하위 누락을 빈 목록으로 대신하지 않는다.</summary>
    /// <typeparam name="T">장치 대리자 형식이다.</typeparam>
    /// <param name="function">확인할 장치다.</param>
    /// <returns>연결된 장치다.</returns>
    private static T Need<T>(T? function) where T : class => function ?? throw new InvalidOperationException("장애물 통지 실제 하위 미연결");

    /// <summary>정상 좌표와 최대 사거리의 CRT 절삭을 수행한다.</summary>
    /// <param name="value">절삭할 값이다.</param>
    /// <returns>절삭한 signed 값이다.</returns>
    private static int Truncate(double value)
    {
        if (!double.IsFinite(value) || value < int.MinValue || value >= int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "장애물 검색 정수 좌표 범위 오류");
        }

        return (int)value;
    }

    /// <summary>원문 BoardCoord의 유효 범위다. 0 초과 256 미만이다.</summary>
    /// <param name="point">검사할 좌표다.</param>
    /// <returns>유효하면 참이다.</returns>
    private static bool Valid(RawPathPoint point) => point.X > 0 && point.X < 256 && point.Y > 0 && point.Y < 256;

    /// <summary>min/max helper는 새 점을 먼저 보드에 clamp하고 무효인 기존 점을 교체한다.</summary>
    /// <param name="rect">넓힐 사각형이다.</param>
    /// <param name="x">넓힐 X다.</param>
    /// <param name="y">넓힐 Y다.</param>
    private static void Include(ref GunTargetRect rect, float x, float y)
    {
        float clampedX = Math.Clamp(x, 1f, 255f), clampedY = Math.Clamp(y, 1f, 255f);
        if (Valid(new RawPathPoint(rect.Left, rect.Top)))
        {
            rect = rect with { Left = Math.Min(rect.Left, clampedX), Top = Math.Min(rect.Top, clampedY) };
        }
        else
        {
            rect = rect with { Left = clampedX, Top = clampedY };
        }

        if (Valid(new RawPathPoint(rect.Right, rect.Bottom)))
        {
            rect = rect with { Right = Math.Max(rect.Right, clampedX), Bottom = Math.Max(rect.Bottom, clampedY) };
        }
        else
        {
            rect = rect with { Right = clampedX, Bottom = clampedY };
        }
    }

    /// <summary>원본 Geometry의 포함은 경계 접촉을 허용하되 min/min·max/max 대각 끝점은 제외한다.</summary>
    /// <param name="rect">검사할 사각형이다.</param>
    /// <param name="point">검사할 좌표다.</param>
    /// <returns>안에 있으면 참이다.</returns>
    private static bool Interior(GunTargetRect rect, RawPathPoint point) =>
        rect.Left <= point.X && point.X <= rect.Right && rect.Top <= point.Y && point.Y <= rect.Bottom &&
        (point.X != rect.Left || point.Y != rect.Top) && (point.X != rect.Right || point.Y != rect.Bottom);

    /// <summary>원문 41d530의 네 방향 edge midpoint를 동일한 float 차이/세로 동률 규칙으로 고른다.</summary>
    /// <param name="source">볼 좌표다.</param>
    /// <param name="rect">볼 발자국이다.</param>
    /// <returns>마주보는 변의 중점이다.</returns>
    private static RawPathPoint Edge(RawPathPoint source, GunTargetRect rect)
    {
        float centerX = (rect.Left + rect.Right) * 0.5f, centerY = (rect.Top + rect.Bottom) * 0.5f;
        float dx = centerX - source.X, dy = centerY - source.Y;
        int direction = (Math.Abs(dx) <= Math.Abs(dy) ? (dy > 0 ? 4 : 0) : (dx <= 0 ? 6 : 2)) + 4;
        if (direction % 8 == 0)
        {
            return new RawPathPoint((rect.Right - rect.Left) * 0.5f + rect.Left, rect.Top);
        }

        if (direction % 8 == 4)
        {
            return new RawPathPoint((rect.Right - rect.Left) * 0.5f + rect.Left, rect.Bottom);
        }

        return direction % 8 == 2
            ? new RawPathPoint(rect.Right, (rect.Bottom - rect.Top) * 0.5f + rect.Top)
            : new RawPathPoint(rect.Left, (rect.Bottom - rect.Top) * 0.5f + rect.Top);
    }

    /// <summary>두 비수직 선의 첫 절편과 결과 x/y만 float로 저장하는 실제 x87 순서를 유지한다.</summary>
    /// <param name="a">첫 선의 시작점이다.</param>
    /// <param name="b">첫 선의 끝점이다.</param>
    /// <param name="c">둘째 선의 시작점이다.</param>
    /// <param name="d">둘째 선의 끝점이다.</param>
    /// <returns>두 사각형 안에 드는 교차점이며 없으면 무효점이다.</returns>
    private static RawPathPoint Intersection(RawPathPoint a, RawPathPoint b, RawPathPoint c, RawPathPoint d)
    {
        RawPathPoint point;
        if (a.X == b.X || c.X == d.X)
        {
            if (a.X == b.X && c.X == d.X)
            {
                point = b;
            }
            else
            {
                RawPathPoint vertical = a.X == b.X ? a : c, first = a.X == b.X ? c : a, last = a.X == b.X ? d : b;
                double slope = ((double)last.Y - first.Y) / ((double)last.X - first.X);
                point = new RawPathPoint(vertical.X, (float)(slope * vertical.X + (first.Y - first.X * slope)));
            }
        }
        else
        {
            double first = ((double)b.Y - a.Y) / ((double)b.X - a.X);
            double second = ((double)d.Y - c.Y) / ((double)d.X - c.X);
            float intercept = (float)(a.Y - a.X * first);
            float x = (float)(((c.Y - c.X * second) - intercept) / (first - second));
            point = new(x, (float)(x * first + intercept));
        }

        var firstBox = new GunTargetRect(a.X, a.Y, a.X, a.Y);
        var secondBox = new GunTargetRect(c.X, c.Y, c.X, c.Y);
        Include(ref firstBox, b.X, b.Y);
        Include(ref secondBox, d.X, d.Y);
        return Interior(firstBox, point) && Interior(secondBox, point) ? point : new RawPathPoint(InvalidPoint[0], InvalidPoint[1]);
    }

    /// <summary>두 대각선과 원본 462800 교차를 차례로 확인한다. 사각형 경계는 포함하며 교차 helper의 끝점 규칙은 별개다.</summary>
    /// <param name="rect">검사할 사각형이다.</param>
    /// <param name="from">볼 시작점이다.</param>
    /// <param name="to">볼 끝점이다.</param>
    /// <returns>교차하면 참이다.</returns>
    private static bool Crosses(GunTargetRect rect, RawPathPoint from, RawPathPoint to)
    {
        RawPathPoint point = Intersection(from, to, new RawPathPoint(rect.Left, rect.Top), new RawPathPoint(rect.Right, rect.Bottom));
        if (rect.Left <= point.X && point.X <= rect.Right && rect.Top <= point.Y && point.Y <= rect.Bottom)
        {
            return true;
        }

        point = Intersection(from, to, new RawPathPoint(rect.Left, rect.Bottom), new RawPathPoint(rect.Right, rect.Top));
        return rect.Left <= point.X && point.X <= rect.Right && rect.Top <= point.Y && point.Y <= rect.Bottom;
    }

    /// <summary>같은 실제 풀 연결을 확인한다.</summary>
    /// <returns>이 몸체가 쓰는 슬롯 풀이다.</returns>
    public RawSidPool Pool => _pool;

    /// <summary>원본 0 표적의 점수 조회도 허용하고 풀 밖 입력만 거부한다.</summary>
    /// <param name="sid">조회할 SID 값이다.</param>
    /// <returns>현재 raw 슬롯이다.</returns>
    private ReadOnlySpan<byte> Slot(int sid)
    {
        if (sid >= _pool.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "장애물 통지 SID 오류");
        }

        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        if (raw[RawSidPool.TypeOffset] >= _types.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "장애물 통지 TYPE 오류");
        }

        return raw;
    }

    /// <summary>같은 raw float 좌표를 매번 읽는다.</summary>
    /// <param name="sid">조회할 SID 값이다.</param>
    /// <returns>현재 좌표다.</returns>
    private RawPathPoint Position(int sid)
    {
        ReadOnlySpan<byte> raw = Slot(sid);
        return new(BitConverter.ToSingle(raw.Slice(14, 4)), BitConverter.ToSingle(raw.Slice(18, 4)));
    }

    /// <summary>확장된 표적 발자국은 SID 0의 원본 빈 슬롯도 같은 min/max helper로 계산한다.</summary>
    /// <param name="sid">조회할 SID 값이다.</param>
    /// <returns>발자국 사각형이다.</returns>
    private GunTargetRect Bounds(int sid)
    {
        RawPathPoint point = Position(sid);
        int type = Slot(sid)[RawSidPool.TypeOffset];
        var rect = new GunTargetRect(point.X, point.Y, point.X, point.Y);
        Include(ref rect, point.X - (_types[type].FootX - 1), point.Y - (_types[type].FootY + _targetTypes[type].HeightExtension - 1));
        return rect;
    }

    /// <summary>발사기 점수는 float 저장 뒤 지상에 1000을 더하고 캐논은 x87 제곱 거리 전체를 사용한다.</summary>
    /// <param name="center">볼 중심이다.</param>
    /// <param name="target">비교할 후보 SID 값이다.</param>
    /// <param name="archer">발사기면 참이고 캐논이면 거짓이다.</param>
    /// <returns>제곱 거리(발사기는 지상 가산 포함)다.</returns>
    private double Score(RawPathPoint center, int target, bool archer)
    {
        RawPathPoint point = Edge(center, Bounds(target));
        double dx = (double)center.X - point.X, dy = (double)center.Y - point.Y;
        if (!archer)
        {
            return dx * dx + dy * dy;
        }

        float distance = (float)(dx * dx + dy * dy);
        return distance + ((_types[Slot(target)[RawSidPool.TypeOffset]].Flags2 & 0x100000u) != 0 ? 0.0 : 1000.0);
    }

    /// <summary>같은 발자국 중심 getter가 돌려주는 튜플을 내부 좌표로 바꾼다.</summary>
    /// <param name="sid">조회할 SID 값이다.</param>
    /// <returns>내부 좌표다.</returns>
    private RawPathPoint TargetCenter(int sid)
    {
        (float x, float y) = _targeting.Center(sid);
        return new RawPathPoint(x, y);
    }

    /// <summary>원문00469590의 현재 소유자/새 위치의 스톤 타워보다 먼 Gun SID를 모은다. 통지는 20DWORD, AI 평가는 30DWORD 목록을 전달한다.</summary>
    /// <param name="owner">수집할 소유자다.</param>
    /// <param name="point">수집할 좌표다.</param>
    /// <param name="capacity">모을 최대 개수다.</param>
    /// <returns>모은 Gun SID 값 목록이다.</returns>
    public List<uint> Collect(uint owner, RawPathPoint point, int capacity = 20)
    {
        if (owner > 8 || capacity < 0 || _hooks.CurrentTarget is null || _hooks.Mode is null || _hooks.Muzzle is null)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "장애물 수집 실제 경계/용량 오류");
        }

        OriginalTypeRecord stone = _types[(int)_state.StoneTowerType];
        var box = new GunTargetRect(point.X, point.Y, point.X, point.Y);
        Include(ref box, point.X - (stone.FootX - 1), point.Y - (stone.FootY - 1));
        RawPathPoint middle = new((box.Left + box.Right) * 0.5f, (box.Top + box.Bottom) * 0.5f);
        var result = new List<uint>(capacity);
        int[] heights = new int[_targetTypes.Count];
        // 원본처럼 같은 타입 번호순으로 높이를 복사한다.
        for (int index = 0; index < heights.Length; index++)
        {
            heights[index] = _targetTypes[index].HeightExtension;
        }

        int distance = Truncate(_state.ArcherRange);
        int cx = Truncate((float)Truncate((double)middle.X + SnapBias));
        int cy = Truncate((float)Truncate((double)middle.Y + SnapBias));
        var near = new RawSquidFinder(_pool, _hash, _types, heights);
        // 먼저 group0 원본 일반 finder를 순회한다. dead/free 비트를 별도로 더해 배제하지 않는다.
        for (int sid = near.Begin(new SquidSearchArea(cx - distance, cy - distance, cx + distance, cy + distance), 5); sid != 0; sid = near.Next())
        {
            ReadOnlySpan<byte> raw = Slot(sid);
            if (_types[raw[RawSidPool.TypeOffset]].Group != 0 || (raw[40] & 1) != 0 || (!_process.FriendlyFire && _process.IsAlly(owner, raw[OwnerOffset])))
            {
                continue;
            }

            (float centerX, float centerY) = _targeting.Center(sid);
            float length = (float)(((double)centerX - middle.X) * ((double)centerX - middle.X) + ((double)centerY - middle.Y) * ((double)centerY - middle.Y));
            // 원본 최대 반경 검사는 경계를 포함하고, 아래의 기존 표적과 비교는 엄격한 작음이다.
            if (!(length <= (double)_state.ArcherRange * _state.ArcherRange))
            {
                continue;
            }

            Sid? current = Need(_hooks.CurrentTarget)(new Sid(unchecked((ushort)sid)));
            _ = Need(_hooks.Mode)(new Sid(unchecked((ushort)sid)));
            if (current.HasValue && length < Score(TargetCenter(sid), current.Value.Value, true) && Crosses(box, Need(_hooks.Muzzle)(new Sid(unchecked((ushort)sid))), Position(current.Value.Value)) && result.Count < capacity)
            {
                result.Add(unchecked((uint)sid));
            }
        }

        // 캐논은 새 사각형에서 네 방향으로 뻗는 원문 ray 영역의 finder를 순서대로 사용한다.
        for (int direction = 0; direction <= 6; direction += 2)
        {
            GunTargetRect ray = box;
            Include(ref ray, (float)((double)Dx[direction / 2] * _state.CannonRange + middle.X), (float)((double)Dy[direction / 2] * _state.CannonRange + middle.Y));
            var finder = new RawSquidFinder(_pool, _hash, _types, heights);
            // 최소점은 plain ftol, 최대점은 0.9999f를 더한 뒤 절삭한다.
            for (int sid = finder.Begin(new SquidSearchArea(Truncate(ray.Left), Truncate(ray.Top), Truncate((double)ray.Right + CeilBias), Truncate((double)ray.Bottom + CeilBias)), 5); sid != 0; sid = finder.Next())
            {
                ReadOnlySpan<byte> raw = Slot(sid);
                if (_types[raw[RawSidPool.TypeOffset]].Group != 1 || (raw[40] & 1) != 0 || (!_process.FriendlyFire && _process.IsAlly(owner, raw[OwnerOffset])) || Need(_hooks.Mode)(new Sid(unchecked((ushort)sid))) != (uint)((direction - 4) & 7))
                {
                    continue;
                }

                Sid? current = Need(_hooks.CurrentTarget)(new Sid(unchecked((ushort)sid)));
                _ = Need(_hooks.Mode)(new Sid(unchecked((ushort)sid)));
                (float centerX, float centerY) = _targeting.Center(sid);
                float dx = (float)((double)centerX - middle.X), dy = (float)((double)centerY - middle.Y);
                if (current.HasValue && (double)dx * dx + (double)dy * dy < Score(TargetCenter(sid), current.Value.Value, false) && result.Count < capacity)
                {
                    result.Add(unchecked((uint)sid));
                }
            }
        }

        return result;
    }

    /// <summary>현재 수집을 마친 뒤 각 Gun의 기존 표적을 다시 통지한다. 도중 삭제된 Gun은 다시 조회하므로 자연스럽게 건너뛴다.</summary>
    /// <param name="blocker">새 장애물 SID다.</param>
    public void Notify(Sid blocker)
    {
        if (!_process.IsBoss())
        {
            return;
        }

        Need(_hooks.SetTarget);
        RawPathPoint position = Position(blocker.Value);
        // 소유자는 BYTE 하나다(cpppj Slot(blocker)[34]). DWORD로 읽어 뒤 바이트가 있으면 종료하던 것을 2026-12-19 2.312에서 고쳤다.
        foreach (uint value in Collect(_pool.Slot(blocker.Value)[OwnerOffset], position))
        {
            var sid = new Sid(unchecked((ushort)value));
            if (Need(_hooks.CurrentTarget)(sid).HasValue)
            {
                Need(_hooks.SetTarget)(sid, blocker);
            }
        }
    }
}
