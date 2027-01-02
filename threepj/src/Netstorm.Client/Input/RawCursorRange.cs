using System.Buffers.Binary;
using Netstorm.Core.Original;

// PATCH10.78의 원형/직선 사정거리 표시를 같은 월드와 Kernel 수명으로 실행한다.
namespace Netstorm.Client.Input;

// 원본 new(0x200)의 필드다.100칸 목록과 패딩도 독립 관측에서 보존한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public sealed class CursorRangeFields
{
    /// <summary>원본 0x200바이트 전체다. +14 목록·1a4/1a8 개수·1b0 사거리·1d0/1d8/1e0 시각이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public byte[] Bytes { get; } = new byte[0x200];
}

// 실제 원본 전역이다. 같은 Session에서 모든 사정거리 프로세스가 공유한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public sealed class CursorRangeGlobals
{
    /// <summary>생성 시 마나 전역과 연결해 같은 맵 경계·범위 밖 위치·공급 반경을 읽는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public required CursorManaGlobals Coordinates { get; set; }

    /// <summary>마나와 총의 같은 좌표/픽셀/Wind 전역을 빌린다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public required GunTargetState Targeting { get; set; }

    /// <summary>005411f8의 별도 사정거리 객체 번호다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public uint RangeType { get; set; } = 104u;

    /// <summary>0054113c의 별도 사정거리 프로세스 번호다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public uint ProcessType { get; set; } = 51u;
}

// 현재 TYPE/총 방향/그림과 실제 객체 가상 효과를 연결한다. 몸체의 표시 계산은 대체하지 않는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public sealed class CursorRangeHooks
{
    /// <summary>같은 생성/분리/복원/삭제/위치/중심을 사용하며 WORD/theme는 호출하지 않는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public CursorManaHooks World { get; set; } = new();

    /// <summary>현재 TYPE+44의 현재 사거리다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<uint, float>? Range { get; set; }
    /// <summary>선택한 유닛의 사거리 배율이다. null이면 종류별 값 그대로다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public Func<int, double>? Scale { get; set; }

    /// <summary>원문 FindContained(parent,1,0,0)이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<int, int>? FirstContent { get; set; }

    /// <summary>현재004d4d00의 실제 공격 모드다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<int, uint>? Mode { get; set; }

    /// <summary>실제00469120의8DWORD/지정 방향 판정이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<GunTargetQuery, int, bool>? CannonDirection { get; set; }

    /// <summary>004ade70(parent,rect,0)의 확장 높이 없는 현재 발자국이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<int, GunTargetRect>? Footprint { get; set; }

    /// <summary>현재 부모 가상+b8(방향)의 실제 프레임이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<int, int, int>? DirectionFrame { get; set; }

    /// <summary>실제419850(TYPE,0,frame)의 헤더+32/+34다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<uint, int, (short X, short Y)>? FiringOffset { get; set; }

    /// <summary>TYPE+130/+170의 현재 A/B Run이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Func<uint, uint, RiftTypeFrames.LetterRun>? FrameRun { get; set; }

    /// <summary>Dead circle range!의 실제 색상 진단 출력 경계다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public Action<uint, string>? Diagnostic { get; set; }
}

// 실제 생성자 Attach의 네 인자를 같은 Host에 넘긴다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public delegate void CursorRangeAttach(
    /// <summary>붙일 필드 저장소다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    CursorRangeFields fields,
    /// <summary>실제 부모 SID다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    int parent,
    /// <summary>실제 Form SID다. 0이면 새로 만든다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    int form,
    /// <summary>부착 플래그다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    uint flags);

// 원본512바이트 필드와 같은 자료로 생성·갱신·이벤트·소멸을 실행한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public sealed class RawCursorRange
{
    /// <summary>원본 사정거리 가상표다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private const uint RangeVtable = 0x50c498u;

    /// <summary>원본 base 가상표다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private const uint BaseVtable = 0x5019ecu;

    /// <summary>실제 표시 객체가 공유하는 단일 SID 풀이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>현재 TYPE/발자국/핫스팟을 빌린다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>같은 Host의 double 게임 시각이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private readonly SquidProcessState _clock;

    /// <summary>현재 종류/좌표/픽셀/관측각 전역이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private readonly CursorRangeGlobals _globals;

    /// <summary>마나/취득/취소와 같은 현재 커서 프로세스 토큰이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private readonly CursorDropState _cursor;

    /// <summary>복원 계산 밖의 실제 자료/객체 효과다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private readonly CursorRangeHooks _hooks;

    /// <summary>모든 자료와 효과는 몸체 및 부착한 프로세스보다 오래 살아야 한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public RawCursorRange(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, SquidProcessState clock, CursorRangeGlobals globals, CursorDropState cursor, CursorRangeHooks hooks)
    {
        // 같은 판본·TYPE 폭만 허용하며 참조만 보관한다.
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(cursor);
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(globals.Coordinates);
        ArgumentNullException.ThrowIfNull(globals.Targeting);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188)
            throw new ArgumentException("사정거리10.78 Pool/TYPE 계약 오류", nameof(types));
        _pool = pool; _types = types; _clock = clock; _globals = globals; _cursor = cursor; _hooks = hooks;
    }

    /// <summary>선택된 실제 효과만 요구하며 빈 경계로 동작을 생략하지 않는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("실제 커서 사정거리 경계 미연결");

    /// <summary>비정렬 원문 DWORD를 호스트 정렬과 무관하게 읽는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static uint U(CursorRangeFields fields, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(fields.Bytes.AsSpan(offset, 4));

    /// <summary>원본 signed 필드의 비트 패턴을 유지한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static int I(CursorRangeFields fields, int offset) => unchecked((int)U(fields, offset));

    /// <summary>원본 float 필드의 비트 패턴을 유지한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static float F(CursorRangeFields fields, int offset) => BitConverter.UInt32BitsToSingle(U(fields, offset));

    /// <summary>원본 double 시각의 전체64비트를 읽는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static double D(CursorRangeFields fields, int offset) => BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(fields.Bytes.AsSpan(offset, 8)));

    /// <summary>DWORD 필드의 현재 값만 바꾼다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static void Put(CursorRangeFields fields, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(offset, 4), value);

    /// <summary>원본 fstp DWORD의 단정도 저장 경계를 보존한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static void PutF(CursorRangeFields fields, int offset, float value) => Put(fields, offset, BitConverter.SingleToUInt32Bits(value));

    /// <summary>시각을 중간 float 변환 없이 저장한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static void PutD(CursorRangeFields fields, int offset, double value) => BinaryPrimitives.WriteUInt64LittleEndian(fields.Bytes.AsSpan(offset, 8), BitConverter.DoubleToUInt64Bits(value));

    /// <summary>raw 객체의 단정도 좌표를 비정렬 읽기한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static float RawFloat(ReadOnlySpan<byte> raw, int offset) => BitConverter.ToSingle(raw.Slice(offset, 4));

    /// <summary>실제 _ftol의64비트 결과 중 EAX만 사용하는 원본 시간 절삭이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static int TimeInteger(double value)
    {
        // 유한하지 않거나64비트 범위를 벗어나면0이다.
        if (!double.IsFinite(value) || Math.Abs(value) >= 9223372036854775808.0) return 0;
        return unchecked((int)(uint)unchecked((ulong)unchecked((long)value)));
    }

    /// <summary>x87 fcos/fsin은 범위 밖 유한 입력을 그대로 남긴다. 게임 범위에서는 실제 삼각 함수를 계산한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static double Trig(double angle, bool cosine)
    {
        // 범위 밖 유한 입력은 그대로 두며 게임 범위는 실제 값을 계산한다.
        if (double.IsFinite(angle) && Math.Abs(angle) >= 9223372036854775808.0) return angle;
        return cosine ? Math.Cos(angle) : Math.Sin(angle);
    }

    /// <summary>실제468e70은360을 그대로 허용하며 음수에서 한 바퀴를 더한 뒤 나머지를 구한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static float Normalize(float value)
    {
        // 음수는 한 바퀴를 더하고360을 넘으면 나머지를 구한다.
        if (value < 0) value = (float)((double)unchecked(1 - TimeInteger((double)value / 360.0)) * 360.0 + value);
        if (value > 360) value = (float)((double)value % 360.0);
        return value;
    }

    /// <summary>원본 Angle::contains의 원형 최소 구간은 양 끝점을 포함한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static bool Contains(float value, float first, float last)
    {
        // 긴 구간이면 바깥쪽을 선택한다.
        if (first > last) (first, last) = (last, first);
        return (double)last - first <= 180 ? first <= value && value <= last : value <= first || value >= last;
    }

    /// <summary>각도의 짧은 쪽 거리를 원본의 중간 float 저장 없이 계산한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private static double AngleDistance(float value, float endpoint)
    {
        // 180을 넘으면 반대쪽 둘레를 잰다.
        double distance = Math.Abs((double)value - endpoint);
        return distance > 180 ? 360.0 - distance : distance;
    }

    /// <summary>도달한 raw 슬롯만 호스트 범위 안에서 읽는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private ReadOnlySpan<byte> Raw(int sid)
    {
        // 0~4는 유효 범위 검사에만 쓰며 실제 선택 객체로 읽지 않는다.
        if (sid < 5 || sid >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "사정거리 SID 범위 오류");
        return _pool.Slot(sid);
    }

    /// <summary>Baseprocess는 현재 부모의 종속 머리가 살아 있음을 진단한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private int Parent(CursorRangeFields fields)
    {
        // 물리 범위 뒤 실제 종속 머리가 있는지 확인한다.
        uint value = U(fields, 8);
        if (value >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(fields), "사정거리 부모 SID 범위 오류");
        int sid = unchecked((int)value);
        ReadOnlySpan<byte> raw = Raw(sid);
        if (!(raw[6] != 0 || raw[7] != 0)) throw new InvalidOperationException("parent->getHead() != 0 원본 사정거리 진단");
        return sid;
    }

    /// <summary>원본 목록의DWORD SID를16비트로 조용히 절단하지 않는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private int Marker(CursorRangeFields fields, int index)
    {
        // 목록 100칸과 물리 범위를 모두 검사한다.
        if (index < 0 || index >= 100) throw new ArgumentOutOfRangeException(nameof(index), "사정거리100칸 목록 범위 오류");
        uint value = U(fields, 20 + 4 * index);
        if (value >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(index), "사정거리 목록 SID 범위 오류");
        return unchecked((int)value);
    }

    /// <summary>NaN과 맵 끝점도 원본의 엄격한 부등식을 통과하지 못한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private (float X, float Y) Clamp((float X, float Y) point)
    {
        // 엄격한 안쪽만 통과하며 밖은 범위 밖 대체점으로 바꾼다.
        float limit = _globals.Coordinates.MapLimit();
        if (!(point.X > 0 && point.X < limit && point.Y > 0 && point.Y < limit)) point = (_globals.Coordinates.InvalidPoint, _globals.Coordinates.InvalidPoint);
        return point;
    }

    /// <summary>방향0/2/4/6의 현재8DWORD 문맥과 생성 순서를 유지한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private void CreateRays(CursorRangeFields fields, int parent)
    {
        // 펜스(group6)는 같은 문맥을 읽지만 Cannon 방향 제한을 적용하지 않는다.
        _ = Need(_hooks.Footprint)(parent);
        for (int direction = 0; direction < 8; direction += 2)
        {
            // 매번 현재 좌표·소유자·프레임·모드를 다시 읽는다.
            ReadOnlySpan<byte> raw = Raw(parent);
            uint mode = Need(_hooks.Mode)(parent);
            (float X, float Y) center = Need(_hooks.World.Center)(parent);
            var query = new GunTargetQuery
            {
                X = RawFloat(raw, 14), Y = RawFloat(raw, 18), Type = raw[10],
                Direction = unchecked((int)mode), Owner = raw[34],
                Frame = BitConverter.ToInt32(raw.Slice(36, 4)), CenterX = center.X, CenterY = center.Y,
            };
            Put(fields, 0x1f0 + 2 * direction, (U(fields, 0x10) != 0 || Need(_hooks.CannonDirection)(query, direction)) ? 1u : 0u);
        }
        Put(fields, 0x1a4, 0); Put(fields, 0x1ac, 0);
        // 목록은 방향별 현재 변 길이로 색인하고 원문처럼1a4는0인 채 생성 수만1ac에 더한다.
        for (int side = 0; side < 4; side++)
        {
            // 생성/위치 콜백 뒤 다음 조건도 현재 개수를 읽는다.
            for (int item = 0; item < I(fields, 0x1a8); item++) if (U(fields, 0x1f0 + 4 * side) != 0)
                {
                    int index = I(fields, 0x1a8) * side + item;
                    if (index < 0 || index >= 100) throw new ArgumentOutOfRangeException(nameof(fields), "사정거리 직선 생성 목록 범위 오류");
                    int sid = Need(_hooks.World.Create)(_globals.RangeType, 2);
                    Raw(sid);
                    _pool.AllocatedBytes(sid)[40] |= 8;
                    Put(fields, 20 + 4 * index, unchecked((uint)sid));
                    Put(fields, 0x1ac, U(fields, 0x1ac) + 1);
                    Need(_hooks.World.Position)(sid, _globals.Coordinates.InvalidPoint, _globals.Coordinates.InvalidPoint, 0);
                }
        }
        PutF(fields, 0x1c0, 15);
    }

    /// <summary>원형 표시8개는 현재 A/B 첫 프레임을 적용한 뒤 실제 가상 Pop에 넘긴다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private void CreateCircle(CursorRangeFields fields)
    {
        // 개수를 먼저 두고 각 생성/위치 효과 뒤 현재 개수·변형을 다시 읽는다.
        Put(fields, 0x1a4, 8); Put(fields, 0x1ac, 8);
        // 원형을 이루는 사정거리 표식 객체를 현재 개수만큼 만든다.
        for (int index = 0; index < I(fields, 0x1a4); index++)
        {
            if (index >= 100) throw new ArgumentOutOfRangeException(nameof(fields), "사정거리 원형 생성 목록 범위 오류");
            int sid = Need(_hooks.World.Create)(_globals.RangeType, 2);
            Span<byte> bytes = _pool.AllocatedBytes(sid);
            bytes[40] |= 8;
            int first = Need(_hooks.FrameRun)(bytes[10], U(fields, 0x1ec)).First;
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(36, 4), unchecked((uint)first));
            Put(fields, 20 + 4 * index, unchecked((uint)sid));
            Need(_hooks.World.Position)(sid, _globals.Coordinates.InvalidPoint, _globals.Coordinates.InvalidPoint, 0);
        }
    }

    /// <summary>현재 TYPE 포인터와 초기 부모 주소를 유지하되 콜백 뒤 다시 읽는 필드는 다시 읽는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public void Construct(CursorRangeFields fields, int parent, int form, CursorRangeAttach attach)
    {
        // 생성자는 필드 전체를 원본 순서대로 초기화한다.
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(attach);
        Put(fields, 0, RangeVtable); Put(fields, 4, 0); Put(fields, 8, 0);
        PutF(fields, 0x1c4, -1); PutF(fields, 0x1c8, -1);
        PutD(fields, 0x1d0, 0); PutD(fields, 0x1d8, 0); PutD(fields, 0x1e0, 0);
        ReadOnlySpan<byte> raw = Raw(parent);
        uint type = raw[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "사정거리 부모 TYPE 범위 오류");
        OriginalTypeRecord definition = _types[(int)type];
        Put(fields, 12, 1); Put(fields, 16, definition.Group == 6 ? 1u : 0u);
        if (definition.Group == 1 || U(fields, 16) != 0) Put(fields, 12, 0);
        if (raw[10] == _globals.Targeting.WindArcherType)
        {
            uint mode = Need(_hooks.Mode)(parent);
            float angle = Normalize((float)((double)mode * 45.0));
            PutF(fields, 0x1c4, Normalize(Normalize((float)((double)angle - _globals.Targeting.WindHalfAngle))));
            PutF(fields, 0x1c8, Normalize(Normalize(_globals.Targeting.WindHalfAngle + angle)));
            PutF(fields, 0x1c4, Normalize(F(fields, 0x1c4)));
            PutF(fields, 0x1c8, Normalize(F(fields, 0x1c8)));
            PutF(fields, 0x1cc, (float)((360.0 - AngleDistance(F(fields, 0x1c4), F(fields, 0x1c8))) * 0.5));
        }
        raw = Raw(parent);
        uint currentType = raw[10];
        if (currentType >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "사정거리 현재 TYPE 범위 오류");
        uint rangeType = currentType;
        if ((_types[(int)currentType].Flags2 & 0x30000u) != 0)
        {
            ReadOnlySpan<byte> content = Raw(Need(_hooks.FirstContent)(parent));
            rangeType = content[18] | ((uint)content[19] << 8);
        }
        float range = Need(_hooks.Range)(rangeType); double scale = rangeType == currentType ? _hooks.Scale?.Invoke(parent) ?? 1 : 1;
        PutF(fields, 0x1b0, scale == 1 ? range : (float)(range * scale));
        PutF(fields, 0x1bc, 5);
        Put(fields, 0x1a8, unchecked((uint)TimeInteger((double)F(fields, 0x1b0) * (double)0.20000000298023224f)));
        // 목록100칸만0으로 초기화하고 원본의 다른 padding을 유지한다.
        for (int index = 0; index < 100; index++) Put(fields, 20 + 4 * index, 0);
        Put(fields, 0x1ec, (_types[(int)currentType].Flags2 & 0x100u) != 0 ? 1u : 0u);
        if (U(fields, 12) == 0) CreateRays(fields, parent);
        else if (U(fields, 12) == 1) CreateCircle(fields);
        PutF(fields, 0x1b4, 0);
        Need(attach)(fields, parent, form, 0x10);
        Put(fields, 0x1b8, 0); PutD(fields, 0x1d0, _clock.Now); PutD(fields, 0x1d8, _clock.Now); PutD(fields, 0x1e0, 0); Put(fields, 0x1e8, 0);
    }

    /// <summary>종료 시 preview extra8은 다른 현재 토큰도 지우므로 소멸자의 동일성 검사로 대체하지 않는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private void Stop(CursorRangeFields fields, Action kill)
    {
        // preview extra8이면 현재 다른 토큰도 지운다.
        if ((Raw(Parent(fields))[40] & 8) != 0) _cursor.CursorGump = 0;
        Need(kill)();
    }

    /// <summary>실제 직선 간격·이동 위상·프레임을 현재 자료로 계산한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private bool Rays(CursorRangeFields fields, Action kill)
    {
        // 현재 변 길이·성장·위상을 읽고 종료면 멈춘다.
        float step = (float)((double)F(fields, 0x1b0) / I(fields, 0x1a8));
        double grown = (_clock.Now - D(fields, 0x1d8)) * F(fields, 0x1c0);
        float visible = (float)grown;
        float phase = (float)(grown % step);
        if (U(fields, 0x1b8) != 0) { Stop(fields, kill); return false; }
        int parent = Parent(fields);
        uint type = Raw(parent)[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(fields), "사정거리 직선 TYPE 범위 오류");
        OriginalTypeRecord definition = _types[(int)type];
        ReadOnlySpan<byte> parentRaw = Raw(Parent(fields));
        float x = RawFloat(parentRaw, 14), y = RawFloat(parentRaw, 18);
        _ = Need(_hooks.Footprint)(Parent(fields));
        (int X, int Y)[] directions = [(0, -1), (1, 0), (0, 1), (-1, 0)];
        // 네 방향의 현재 부모 가상 프레임과 발사구를 각각 읽는다.
        for (int side = 0; side < 4; side++)
        {
            int frame = Need(_hooks.DirectionFrame)(Parent(fields), side * 2);
            (short X, short Y) offset = Need(_hooks.FiringOffset)(type, frame);
            float originX = (float)((double)x + (double)offset.X / _globals.Targeting.ScaleX);
            float originY = (float)((double)y + (double)offset.Y / _globals.Targeting.ScaleY);
            float beginX = (float)((double)originX - (double)definition.HotspotX / _globals.Targeting.ScaleX);
            float beginY = (float)((double)originY - (double)definition.HotspotY / _globals.Targeting.ScaleY);
            // 숨김/미허용이어도 현재 Run을 원문처럼 읽는다.
            for (int item = 0; item < I(fields, 0x1a8); item++)
            {
                uint variant = U(fields, 0x1ec);
                int count = Need(_hooks.FrameRun)(_globals.RangeType, variant).Count;
                int first = Need(_hooks.FrameRun)(_globals.RangeType, variant).First;
                double product = (double)item * step;
                if (U(fields, 0x1f0 + 4 * side) != 0 && U(fields, 0x1e8) == 0 && product < visible)
                {
                    int sid = Marker(fields, I(fields, 0x1a8) * side + item);
                    if ((Raw(sid)[11] & 4) == 0) Need(_hooks.World.Detach)(sid, 0);
                    float distance = (float)((double)(float)product + phase);
                    (float X, float Y) point = Clamp(((float)((double)directions[side].X * distance + beginX), (float)((double)directions[side].Y * distance + beginY)));
                    if (count <= 0) throw new InvalidOperationException("사정거리 실제 Run 개수 오류");
                    int animation = TimeInteger((double)distance * 2.0) % count + first;
                    Span<byte> bytes = _pool.AllocatedBytes(sid);
                    BinaryPrimitives.WriteUInt32LittleEndian(bytes.Slice(36, 4), unchecked((uint)animation));
                    Need(_hooks.World.Position)(sid, point.X, point.Y, 0x10);
                }
            }
        }
        return true;
    }

    /// <summary>실제 원형 반경과 Wind 관측각의 근사 상수를 유지하고 각 효과 뒤 현재 상태를 읽는다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private bool Circle(CursorRangeFields fields, float delta, Action kill)
    {
        // 반경 증감과 종료를 먼저 계산한다.
        float radius = F(fields, 0x1b4);
        if (U(fields, 0x1b8) == 0) { if (radius < F(fields, 0x1b0)) { double value = (double)delta * 15.0 + radius; PutF(fields, 0x1b4, (float)(value >= F(fields, 0x1b0) ? F(fields, 0x1b0) : value)); } }
        else { if (radius <= 0.10000000149011612f) { Stop(fields, kill); return false; } double value = radius - (double)delta * 30.0; PutF(fields, 0x1b4, (float)(value <= 0 ? 0 : value)); }
        if (U(fields, 0x1e8) == 0)
        {
            // 반복마다 현재 개수와 raw dead/void를 읽는다.
            for (int index = 0; index < I(fields, 0x1a4); index++)
            {
                int sid = Marker(fields, index);
                ReadOnlySpan<byte> raw = Raw(sid);
                if ((raw[11] & 2) != 0) { Need(_hooks.Diagnostic)(29, "Dead circle range!"); continue; }
                if ((raw[11] & 4) == 0) Need(_hooks.World.Detach)(sid, 0);
                double phase = F(fields, 0x1b4) == F(fields, 0x1b0) ? (_clock.Now - TimeInteger(_clock.Now)) * 3.1415927410125732 : 0.0;
                float angle = (float)((double)6.283180236816406f / I(fields, 0x1a4) * index + phase);
                float degrees = Normalize((float)(((double)1.5707900524139404f - angle) * 57.29583));
                double factor = 1, theta = angle;
                if (F(fields, 0x1c4) >= 0 && F(fields, 0x1c4) < 360 && !Contains(degrees, F(fields, 0x1c4), F(fields, 0x1c8)))
                {
                    angle = AngleDistance(degrees, F(fields, 0x1c8)) <= AngleDistance(degrees, F(fields, 0x1c4)) ? F(fields, 0x1c8) : F(fields, 0x1c4);
                    factor = 1.0 - AngleDistance(degrees, angle) / F(fields, 0x1cc);
                    theta = (double)1.5707900524139404f - (double)angle * (double)0.01744999922811985f;
                }
                float xx = (float)(Trig(theta, true) * factor * F(fields, 0x1b4)), yy = (float)(-(Trig(theta, false) * factor) * F(fields, 0x1b4));
                (float X, float Y) center = Need(_hooks.World.Center)(Parent(fields));
                (float X, float Y) point = Clamp((center.X + xx, center.Y + yy));
                Need(_hooks.World.Position)(sid, point.X, point.Y, 0);
            }
        }
        return true;
    }

    /// <summary>내부 frame은 현재 값을 다시 읽으므로 바깥 몸체는 시간 차와 종료 시각을 계산한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public void Frame(CursorRangeFields fields, Action kill)
    {
        // 종료 시각을 먼저 보고 직선/원형 분기로 갱신한다.
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(kill);
        _ = Raw(Parent(fields));
        float delta = (float)(_clock.Now - D(fields, 0x1d0));
        if (D(fields, 0x1e0) != 0 && D(fields, 0x1e0) < _clock.Now) Put(fields, 0x1b8, 1);
        uint mode = U(fields, 12);
        if ((mode == 0u && !Rays(fields, kill)) || (mode == 1u && !Circle(fields, delta, kill))) return;
        PutD(fields, 0x1d0, _clock.Now);
    }

    /// <summary>event1은100칸 고정으로 SID0을 건너뛴다. 마나의 현재 개수 반복과 구별한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public void Notify(CursorRangeFields fields, uint ev, uint info, uint value)
    {
        // 사건3은 종료, 사건1 외는 종료 시각 연기, 사건1은 숨김 전환이다.
        ArgumentNullException.ThrowIfNull(fields);
        _ = value;
        if (ev == 3) { Put(fields, 0x1b8, 1); return; }
        if (ev != 1) { PutD(fields, 0x1e0, _clock.Now + 3.0); return; }
        Put(fields, 0x1e8, info);
        // 실제 가상 효과 뒤 다음 칸과 현재 숨김 값을 읽는다.
        for (int index = 0; index < 100; index++)
        {
            int sid = Marker(fields, index);
            if (sid == 0) continue;
            ReadOnlySpan<byte> raw = Raw(sid);
            if (U(fields, 0x1e8) == 0) { if ((raw[11] & 4) != 0) Need(_hooks.World.Unpop)(sid, 0); }
            else if ((raw[11] & 4) == 0) Need(_hooks.World.Detach)(sid, 0);
        }
    }

    /// <summary>원본 소멸자는 free만 제외한다. dead도 제외하는 마나와 구별한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public void Destroy(CursorRangeFields fields, uint token)
    {
        // 고정100칸의 현재 SID/free를 읽고 선택한 가상 삭제를 실행한다.
        ArgumentNullException.ThrowIfNull(fields);
        if (_cursor.CursorGump == token) _cursor.CursorGump = 0;
        // 사정거리 표식 100칸을 돌며 살아 있는 객체를 없앤다.
        for (int index = 0; index < 100; index++)
        {
            int sid = Marker(fields, index);
            if (sid != 0 && (Raw(sid)[11] & 1) == 0) Need(_hooks.World.Destroy)(sid, 0);
        }
        Put(fields, 0, BaseVtable); Put(fields, 4, 0xffffcfc7u); Put(fields, 8, 0xffffcfc7u);
    }

    /// <summary>실제 단일 풀과 현재 타입을 연결 시점에 검증하는 조회다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>부착 시점의 현재 프로세스 타입이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public uint ProcessType => _globals.ProcessType;

    /// <summary>같은 실제 전역을 빌린다. 계약 검사와 세션 결선이 같은 객체를 공유한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public CursorRangeGlobals Globals => _globals;

    /// <summary>실제 new/Attach를 실행하며 메모리 확보 실패만 null로 구별한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public static CursorRangeProcess? CreateCursorRangeProcess(SquidProcessHost host, RawCursorRange logic, int parent, int form)
    {
        // 같은 풀에서만 만들며 생성 뒤 부착을 구별한다.
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(logic);
        if (!ReferenceEquals(host.Pool(), logic.Pool)) throw new ArgumentException("사정거리/Host SID 풀 불일치", nameof(host));
        CursorRangeProcess process;
        try { process = new CursorRangeProcess(logic); }
        catch (OutOfMemoryException) { return null; }
        CursorRangeProcess result = process;
        logic.Construct(result.Fields, parent, form, (CursorRangeFields fields, int actualParent, int actualForm, uint flags) =>
        {
            // 생성자 안에서 같은 Host에 붙이며 실패는 원문 오류로 알린다.
            if (host.Attach(process, logic.ProcessType, actualParent, flags, actualForm) is null)
                throw new InvalidOperationException("사정거리 부모 부착 실패");
        });
        return result;
    }
}

// 같은 실제 ProcessForm/Kernel에 소유권을 넘기는 프로세스다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public sealed class CursorRangeProcess : SquidProcess
{
    /// <summary>Kernel보다 오래 사는 실제 몸체다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private readonly RawCursorRange _logic;

    /// <summary>단일 필드를 확보한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public CursorRangeProcess(RawCursorRange logic)
    {
        // 같은 어셈블리의 실제 몸체를 빌린다.
        ArgumentNullException.ThrowIfNull(logic);
        _logic = logic;
    }

    /// <summary>자기 삭제 프레임이 끝날 때까지 살아 있는 단일 필드 저장소다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public CursorRangeFields Fields { get; } = new();

    /// <summary>몸체에서 즉시 자기 삭제해도 현재 호출의 필드는 살아 있다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public override void RunFrame() => _logic.Frame(Fields, () =>
    {
        // 실제 Kill이 자기 객체를 즉시 삭제해도 필드는 꼬리 쓰기까지 살아 있다.
        SquidProcessHost? host = Host();
        if (host is null) throw new InvalidOperationException("미부착 사정거리 실행");
        host.Kill(this, 0);
    });

    /// <summary>실제 부착 결과를 원문 DWORD 폭으로 반영한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public override void OnAttached()
    {
        // 부착 통지가 오기 전에 쓰면 원문 순서와 달라지므로 여기서만 쓴다.
        BinaryPrimitives.WriteUInt32LittleEndian(Fields.Bytes.AsSpan(4, 4), unchecked((uint)Form()));
        BinaryPrimitives.WriteUInt32LittleEndian(Fields.Bytes.AsSpan(8, 4), unchecked((uint)Parent()));
    }

    /// <summary>같은 원본 이벤트를 분배한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public override void Notify(uint ev, uint info, uint value) => _logic.Notify(Fields, ev, info, value);

    /// <summary>실제 마커와 커서 토큰을 정리한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public override void OnFormDestroy(uint flags)
    {
        // 전달 flags는 원문처럼 사용하지 않는다.
        _ = flags;
        _logic.Destroy(Fields, KernelId);
    }

    /// <summary>호스트 주소 대신 현재 Kernel 등록 번호를 UI에 전달한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public uint Token() => KernelId;
}
