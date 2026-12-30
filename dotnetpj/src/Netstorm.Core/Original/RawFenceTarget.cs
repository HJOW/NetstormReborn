using System.Buffers.Binary;

// PATCH10.78의 실제 fencemark 교차 좌표와 가장 가까운 표적 코너를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>같은 raw 풀·해시·TYPE·현재 동맹으로 배리어 뒤의 투사체 도착 좌표를 계산한다.</summary>
/// <remarks>2026-12-18 2.271에서 R4-2b 투사체 목적지·포구 훅을 제품 미션에 결선하려고 cpppj o/RawFenceTarget.cpp를 이식했다.</remarks>
public sealed class RawFenceTarget
{
    /// <summary>원본 BoardCoord의 invalid와 현재 hash 최댓값 경계의 float 상수다.</summary>
    private const float HashEpsilon = 0.001f, CeilBias = 0.9999f;
    /// <summary>잘못된 교차·후보 좌표를 나타내는 원문 값이다.</summary>
    private static readonly float[] Invalid = [-10000f, -10000f];
    /// <summary>압축 배리어 끝점과 현재 발사자/표적의 실제 SID 저장소다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>실제 후보 순서와 현재 선택 해시 단계의 경계 도장에 사용한다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 발자국/TYPE 핫스폿/group 자료다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>실제 물리 SHP 포구 WORD 자료다.</summary>
    private readonly IReadOnlyList<ProjectileGeometryType> _geometry;
    /// <summary>같은 월드의 실제 foot/2 중심 조회다.</summary>
    private readonly RawGunTarget _target;
    /// <summary>현재 BoardCoord 픽셀 배율을 각 호출에서 다시 읽는다.</summary>
    private readonly GunTargetState _targeting;
    /// <summary>원본9×9 동맹 표와 같은 현재 저장소다.</summary>
    private readonly GunProcessState _process;
    /// <summary>실제 전역 fencemark 타입 번호다.</summary>
    private readonly uint _fenceType;

    /// <summary>입력 저장소와 현재 상태는 이 객체보다 오래 살아야 하며 PATCH10.78만 허용한다.</summary>
    /// <param name="pool">같은 실제 SID 풀이다.</param>
    /// <param name="hash">같은 현재 공간 해시다.</param>
    /// <param name="types">현재 TYPE 표다.</param>
    /// <param name="geometry">같은 TYPE 번호의 투사체 기하 표다.</param>
    /// <param name="target">같은 월드의 실제 표적 중심 본체다.</param>
    /// <param name="targeting">현재 픽셀 배율·각도 진단 상태다.</param>
    /// <param name="process">현재 동맹을 읽는 Gun 상태다.</param>
    /// <param name="fenceType">실제 전역 fencemark TYPE이며 원문 기본값은90이다.</param>
    public RawFenceTarget(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types,
        IReadOnlyList<ProjectileGeometryType> geometry, RawGunTarget target,
        GunTargetState targeting, GunProcessState process, uint fenceType = 90)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(geometry); ArgumentNullException.ThrowIfNull(target); ArgumentNullException.ThrowIfNull(targeting);
        ArgumentNullException.ThrowIfNull(process);
        if (pool.Edition != OriginalEdition.Patch1078 || !ReferenceEquals(target.Pool, pool) || types.Count != 188 || geometry.Count != types.Count)
            throw new ArgumentException("fencemark 표적의 판본/같은 Pool/TYPE 계약 오류");
        _pool = pool; _hash = hash; _types = types; _geometry = geometry; _target = target; _targeting = targeting; _process = process; _fenceType = fenceType;
    }

    /// <summary>현재 유효 자산의 같은 raw 슬롯을 읽는다.</summary>
    private ReadOnlySpan<byte> Slot(ushort sid)
    {
        if (sid < 5 || sid >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "fencemark 표적 SID 오류");
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        if (raw[10] < 70 || raw[10] >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "fencemark 표적 TYPE 오류");
        return raw;
    }

    /// <summary>현재 슬롯의 binary32 위치를 그대로 읽는다.</summary>
    private (float X, float Y) Position(ushort sid)
    {
        ReadOnlySpan<byte> raw = Slot(sid);
        return (BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
    }

    /// <summary>원본 x87 나눗셈/덧셈 후 각 성분을 float에 저장한다.</summary>
    private (float X, float Y) Add((float X, float Y) point, int x, int y)
    {
        if (!float.IsFinite(_targeting.ScaleX) || !float.IsFinite(_targeting.ScaleY) || _targeting.ScaleX <= 0 || _targeting.ScaleY <= 0)
            throw new ArgumentException("fencemark 현재 픽셀 배율 오류");
        return ((float)((double)x / _targeting.ScaleX + point.X), (float)((double)y / _targeting.ScaleY + point.Y));
    }

    /// <summary>실제 유효 좌표는 각 성분이0보다 크고256보다 작다.</summary>
    private static bool Valid((float X, float Y) point) => point.X > 0 && point.X < 256 && point.Y > 0 && point.Y < 256;

    /// <summary>원본 Rect 포함은 점을1..255로 자르고 기존 각 corner의 invalid를 별도로 처리한다.</summary>
    private static (float Left, float Top, float Right, float Bottom) Include((float Left, float Top, float Right, float Bottom) rect, float x, float y)
    {
        (float px, float py) = (Math.Clamp(x, 1f, 255f), Math.Clamp(y, 1f, 255f));
        if (Valid((rect.Left, rect.Top))) { rect.Left = Math.Min(rect.Left, px); rect.Top = Math.Min(rect.Top, py); }
        else { rect.Left = px; rect.Top = py; }
        if (Valid((rect.Right, rect.Bottom))) { rect.Right = Math.Max(rect.Right, px); rect.Bottom = Math.Max(rect.Bottom, py); }
        else { rect.Right = px; rect.Bottom = py; }
        return rect;
    }

    /// <summary>원본 Geometry 포함은 경계 접촉을 허용하되 min/min·max/max 대각 끝점은 제외한다.</summary>
    private static bool Interior((float Left, float Top, float Right, float Bottom) rect, (float X, float Y) point) =>
        rect.Left <= point.X && point.X <= rect.Right && rect.Top <= point.Y && point.Y <= rect.Bottom &&
        (point.X != rect.Left || point.Y != rect.Top) && (point.X != rect.Right || point.Y != rect.Bottom);

    /// <summary>발자국의 실제 마지막 칸까지 포함하는 flags0 사각형이다.</summary>
    private (float Left, float Top, float Right, float Bottom) Bounds(ushort sid)
    {
        (float X, float Y) position = Position(sid); OriginalTypeRecord type = _types[Slot(sid)[10]];
        var rect = (Left: position.X, Top: position.Y, Right: position.X, Bottom: position.Y);
        rect = Include(rect, (float)((double)position.X - (type.FootX - 1)), (float)((double)position.Y - (type.FootY - 1)));
        return rect;
    }

    /// <summary>일반 포구는 현재 SHP 좌표를 더한 뒤 TYPE 핫스폿을 빼며 아처 전용 기본프레임 포구와 구별한다.</summary>
    /// <param name="firing">현재 발사 부모 SID다.</param>
    /// <returns>현재 픽셀 보정을 마친 포구 좌표다.</returns>
    public float[] Muzzle(ushort firing)
    {
        ReadOnlySpan<byte> raw = Slot(firing); int number = raw[10], frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]);
        if (frame < 0 || frame >= _geometry[number].ShotOffsets.Length) throw new ArgumentOutOfRangeException(nameof(firing), "fencemark 현재 포구 SHP 프레임 오류");
        (short x, short y) offset = _geometry[number].ShotOffsets[frame];
        (float X, float Y) point = Add(Add(Position(firing), offset.x, offset.y), -_types[number].HotspotX, -_types[number].HotspotY);
        return [point.X, point.Y];
    }

    /// <summary>실제 기본 발자국의 두 corner에 현재 포구/TYPE 픽셀 보정을 각각 적용한다.</summary>
    /// <param name="firing">현재 발사 부모 SID다.</param>
    /// <returns>원문 순서의 왼쪽/위/오른쪽/아래 좌표다.</returns>
    public GunTargetRect SightBounds(ushort firing)
    {
        ReadOnlySpan<byte> raw = Slot(firing); int number = raw[10], frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]);
        if (frame < 0 || frame >= _geometry[number].ShotOffsets.Length) throw new ArgumentOutOfRangeException(nameof(firing), "fencemark 시야 SHP 프레임 오류");
        (short x, short y) offset = _geometry[number].ShotOffsets[frame];
        var rect = Bounds(firing);
        (float X, float Y) low = Add(Add((rect.Left, rect.Top), offset.x, offset.y), -_types[number].HotspotX, -_types[number].HotspotY);
        (float X, float Y) high = Add(Add((rect.Right, rect.Bottom), offset.x, offset.y), -_types[number].HotspotX, -_types[number].HotspotY);
        return new(low.X, low.Y, high.X, high.Y);
    }

    /// <summary>두 비수직 선의 첫 절편과 결과 x/y만 float로 저장하는 실제 x87 순서를 유지한다.</summary>
    /// <param name="a">첫 선의 시작점이다.</param>
    /// <param name="b">첫 선의 끝점이다.</param>
    /// <param name="c">둘째 선의 시작점이다.</param>
    /// <param name="d">둘째 선의 끝점이다.</param>
    /// <returns>양 사각형 내부 교차점 또는 invalid 좌표다.</returns>
    public static float[] Intersection(float[] a, float[] b, float[] c, float[] d)
    {
        ArgumentNullException.ThrowIfNull(a); ArgumentNullException.ThrowIfNull(b); ArgumentNullException.ThrowIfNull(c); ArgumentNullException.ThrowIfNull(d);
        if (a.Length < 2 || b.Length < 2 || c.Length < 2 || d.Length < 2) throw new ArgumentException("fencemark 교차점 입력 두 좌표 필요");
        var point = (X: 0f, Y: 0f);
        if (a[0] == b[0] || c[0] == d[0])
        {
            if (a[0] == b[0] && c[0] == d[0]) point = (b[0], b[1]);
            else
            {
                float[] vertical = a[0] == b[0] ? a : c, first = a[0] == b[0] ? c : a, last = a[0] == b[0] ? d : b;
                double slope = ((double)last[1] - first[1]) / ((double)last[0] - first[0]);
                point = (vertical[0], (float)(slope * vertical[0] + (first[1] - first[0] * slope)));
            }
        }
        else
        {
            double first = ((double)b[1] - a[1]) / ((double)b[0] - a[0]);
            double second = ((double)d[1] - c[1]) / ((double)d[0] - c[0]);
            float intercept = (float)(a[1] - a[0] * first);
            point.X = (float)(((c[1] - c[0] * second) - intercept) / (first - second));
            point.Y = (float)(point.X * first + intercept);
        }
        var firstRect = (Left: a[0], Top: a[1], Right: a[0], Bottom: a[1]);
        var secondRect = (Left: c[0], Top: c[1], Right: c[0], Bottom: c[1]);
        firstRect = Include(firstRect, b[0], b[1]); secondRect = Include(secondRect, d[0], d[1]);
        return Interior(firstRect, point) && Interior(secondRect, point) ? [point.X, point.Y] : [Invalid[0], Invalid[1]];
    }

    /// <summary>0041ce90의 좌표 차는 먼저float에 저장한다. cardinal이면 Y 동률을 우선한다.</summary>
    private static int Direction((float X, float Y) from, (float X, float Y) to, bool cardinal)
    {
        float x = (float)((double)to.X - from.X), y = (float)((double)to.Y - from.Y);
        if (cardinal) return Math.Abs(x) <= Math.Abs(y) ? (y > 0 ? 4 : 0) : (x <= 0 ? 6 : 2);
        if (x < 0) return y < 0 ? 7 : y > 0 ? 5 : 6;
        if (x > 0) return y < 0 ? 1 : y > 0 ? 3 : 2;
        return y < 0 ? 0 : y > 0 ? 4 : -1;
    }

    /// <summary>실제 BoardCoord.angle의 float 입력 저장·double fpatan 환산·정규화 뒤 CRT 절삭이다.</summary>
    private static int Angle((float X, float Y) from, (float X, float Y) to, BoardAngleDiagnostics diagnostics)
    {
        if (from == to) return 0;
        double radians = Math.Atan2(-((double)to.Y - from.Y), (double)to.X - from.X);
        float degrees = (float)(450.0 - radians * 57.295827908797776);
        return (int)RawBoardAngle.Normalize(degrees, OriginalEdition.Patch1078, diagnostics);
    }

    /// <summary>한 fencemark의 압축 끝점·동맹·발자국·선분 교차·픽셀 보정을 원문 순서로 계산한다.</summary>
    /// <param name="mark">현재 fencemark SID다.</param>
    /// <param name="firing">현재 발사자 SID다.</param>
    /// <param name="target">현재 표적 SID다.</param>
    /// <returns>배리어 교차 도착 좌표 또는 invalid 좌표다.</returns>
    public float[] Across(ushort mark, ushort firing, ushort target)
    {
        ReadOnlySpan<byte> raw = Slot(mark), firingRaw = Slot(firing);
        ushort firstSid = BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]);
        ReadOnlySpan<byte> firstRaw = Slot(firstSid);
        byte owner = firstRaw[34], firingOwner = firingRaw[34];
        uint secondId = (BinaryPrimitives.ReadUInt32LittleEndian(raw[26..]) << 8) | raw[30];
        if (owner >= 9 || firingOwner >= 9) throw new ArgumentOutOfRangeException(nameof(mark), "fencemark 동맹 Player 번호 오류");
        if (owner == firingOwner || _process.IsAlly(firingOwner, owner)) return [Invalid[0], Invalid[1]];
        if (secondId > 65535) throw new ArgumentOutOfRangeException(nameof(mark), "fencemark 압축 끝점 SID 오류");
        (float X, float Y) originalA = Position(firstSid), originalB = Position((ushort)secondId);
        (float X, float Y) firingPosition = Position(firing), targetPosition = Position(target);
        (float X, float Y) a = originalA, b = originalB;
        int direction = Direction(a, b, true), axis = direction is 2 or 6 ? 1 : 0;
        OriginalTypeRecord targetType = _types[Slot(target)[10]], firingType = _types[firingRaw[10]];
        int width = targetType.FootX, height = targetType.FootY, extent = axis != 0 ? height : width;
        // 장벽 축에 해당하는 좌표 성분을 고른다.
        float Coord((float X, float Y) point) => axis != 0 ? point.Y : point.X;
        if (Coord(firingPosition) == Coord(a)) return [Invalid[0], Invalid[1]];
        if (extent == 3 && Coord(targetPosition) == Coord(a)) return [Invalid[0], Invalid[1]];
        // 폭/높이3보다 큰 표적이 배리어 축에 걸친 원본 내부 칸을 검사한다.
        for (int index = 0; extent > 3 && index < extent - 2; ++index)
            if ((double)Coord(a) == (double)Coord(targetPosition) - index) return [Invalid[0], Invalid[1]];
        bool cannon = firingType.Group == 1;
        if (cannon && (axis != 0 ? (a.X == firingPosition.X || b.X == firingPosition.X) : (a.Y == firingPosition.Y || b.Y == firingPosition.Y)))
            return [Invalid[0], Invalid[1]];
        if (axis != 0)
        {
            if (a.X <= b.X) { b = Add(b, -32, -11); a = Add(a, 0, -11); }
            else { a = Add(a, -32, -11); b = Add(b, 0, -11); }
        }
        else
        {
            if (a.Y <= b.Y) { b = Add(b, -16, -22); a = Add(a, -16, 0); }
            else { a = Add(a, -16, -22); b = Add(b, -16, 0); }
        }
        if (width == 1 && height == 1) { width = 2; height = 2; }
        // 004567f0의 배리어 띠/발자국 겹침은 반환 AL의 참/거짓만 사용한다.
        bool Overlaps((float X, float Y) position, int footX, int footY)
        {
            (float X, float Y) edge = Add(originalA, axis != 0 ? 0 : -32, axis != 0 ? -22 : 0);
            (float X, float Y) low = Add(position, axis != 0 ? 0 : footX * -16 + 16, axis != 0 ? footY * -11 + 11 : 0);
            return Coord(position) >= Coord(edge) && Coord(low) <= Coord(originalA);
        }
        int firingDirection = Direction(originalA, firingPosition, false), targetDirection = Direction(originalA, targetPosition, false);
        // 원본8방향의 배리어 양쪽 분류이며 축 위는 -1이다.
        int SideOf(int way)
        {
            if (axis != 0) return way is 0 or 1 or 7 ? 1 : way is 3 or 4 or 5 ? 0 : -1;
            return way is 1 or 2 or 3 ? 0 : way is 5 or 6 or 7 ? 1 : -1;
        }
        int firstSide = SideOf(targetDirection), secondSide = SideOf(firingDirection); bool firingSide = secondSide == 1;
        bool ambiguous = firstSide < 0 || secondSide < 0; int targetSide = firstSide == 1 ? 1 : 0;
        if (Overlaps(targetPosition, width, height) || Overlaps(firingPosition, firingType.FootX, firingType.FootY))
        {
            (float X, float Y) nearTarget = targetPosition;
            if (targetSide == 0) nearTarget = Add(nearTarget, axis != 0 ? 0 : width * -16 + 16, axis != 0 ? height * -11 + 11 : 0);
            if (Coord(a) == Coord(nearTarget)) ambiguous = true;
            (float X, float Y) nearFiring = firingPosition;
            if (!firingSide) nearFiring = Add(nearFiring, axis != 0 ? 0 : firingType.FootX * -16 + 16, axis != 0 ? firingType.FootY * -11 + 11 : 0);
            if (Coord(a) == Coord(nearFiring)) return [Invalid[0], Invalid[1]];
            if (targetSide == (firingSide ? 1 : 0) && !ambiguous) return [Invalid[0], Invalid[1]];
        }
        var targetCenter = _target.Center(target); var firingCenter = _target.Center(firing);
        float[] point = Intersection([a.X, a.Y], [b.X, b.Y], [firingCenter.X, firingCenter.Y], [targetCenter.X, targetCenter.Y]);
        if (!Valid((point[0], point[1]))) return point;
        int angle = Angle((point[0], point[1]), (targetCenter.X, targetCenter.Y), _targeting.Angles);
        if (axis != 0)
        {
            (float X, float Y) result = Add((point[0], point[1]), 0, firingSide && !cannon && angle < 192 ? -11 : -22);
            return [result.X, result.Y];
        }
        if (cannon)
        {
            (float X, float Y) result = Add((point[0], firingCenter.Y), 0, -15);
            return [result.X, result.Y];
        }
        if (!firingSide) { (float X, float Y) result = Add((point[0], point[1]), 0, -11); return [result.X, result.Y]; }
        if (angle <= 60) { (float X, float Y) result = Add((point[0], point[1]), -16, 0); return [result.X, result.Y]; }
        return point;
    }

    /// <summary>004571b0: 실제 범위의 finder1을 순회하여 포구에 엄격히 가까운 유효 코너를 고른다.</summary>
    /// <param name="firing">현재 발사자 SID다.</param>
    /// <param name="target">현재 표적 SID다.</param>
    /// <returns>선택한 배리어 도착 좌표 또는 invalid 좌표다.</returns>
    public float[] Point(ushort firing, ushort target)
    {
        GunTargetRect sight = SightBounds(firing); float[] muzzle = Muzzle(firing);
        var bounds = Bounds(target);
        var rect = (Left: sight.Left, Top: sight.Top, Right: sight.Right, Bottom: sight.Bottom);
        rect = Include(rect, bounds.Left, bounds.Top); rect = Include(rect, bounds.Right, bounds.Bottom);
        int level = _hash.Selected(), scale = RawSquidHash.WorldCells / RawSquidHash.Side(level), last = RawSquidHash.Side(level) - 1;
        // 00432580의 절삭/정수 나눗셈이다.
        int Lower(float value) => scale * Math.Min((int)value / scale, last);
        float lowX = Lower(rect.Left), lowY = Lower(rect.Top);
        float highX = (float)((double)(Lower(rect.Right) + scale) - HashEpsilon);
        float highY = (float)((double)(Lower(rect.Bottom) + scale) - HashEpsilon);
        rect = Include(rect, lowX, lowY); rect = Include(rect, highX, highY);
        // 원본 오른쪽/아래 int 사각형 변환이다.
        int Ceil(float value) => (int)((double)value + CeilBias);
        var finder = new RawSquidFinder(_pool, _hash, _types);
        float[] result = [Invalid[0], Invalid[1]]; float best = 10000;
        // 실제 해시/체인 순서에서 현재 float 최솟값과 거리를 엄격히 비교하고 선택 후float에 저장한다.
        for (ushort sid = (ushort)finder.Begin(new((int)rect.Left, (int)rect.Top, Ceil(rect.Right), Ceil(rect.Bottom)), 1); sid != 0; sid = (ushort)finder.Next())
        {
            if (_pool.Slot(sid)[10] != _fenceType) continue;
            float[] point = Across(sid, firing, target);
            if (!Valid((point[0], point[1]))) continue;
            double x = (double)point[0] - muzzle[0], y = (double)point[1] - muzzle[1], distance = Math.Sqrt(x * x + y * y);
            if (distance < best) { best = (float)distance; result = point; }
        }
        return result;
    }
}
