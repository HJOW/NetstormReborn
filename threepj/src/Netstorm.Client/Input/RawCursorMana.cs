using System.Buffers.Binary;
using Netstorm.Core.Original;

// 원본 커서 마나 표시를 실제 SID 객체와 BaseProcess 수명으로 실행한다.
namespace Netstorm.Client.Input;

// 커서 마나 모듈을 담는 네임스페이스다. 2026-12-02 H-1f1b21c2에서 추가됐다.

// 원본 new(0xe0)의 필드이며 미사용 padding도 독립 관측에서 보존한다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public sealed class CursorManaFields
{
    /// <summary>원본 0xe0바이트 전체다. +c의 30SID·84개수·8c반경·c0/c8/d0시각 등을 원본 폭으로 저장한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public byte[] Bytes { get; } = new byte[0xe0];
}

// 생성/좌표 제한이 사용하는 현재 원본 전역이다. 프로세스 사이에서 하나를 공유한다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public sealed class CursorManaGlobals
{
    /// <summary>005411f4의 마나 객체 번호다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public uint ManaType { get; set; } = 103u;

    /// <summary>00541138의 마나 프로세스 번호다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public uint ProcessType { get; set; } = 50u;

    /// <summary>00531928의 실제 장기 주소 또는 독립 입력을 직접 읽고 쓰는 맵 경계다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Func<int> MapLimit { get; set; } = static () => 256;

    /// <summary>0052f838의 범위 밖 위치다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public float InvalidPoint { get; set; } = 1f;

    /// <summary>0052f488의 같은 현재 공급 반경이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Func<float> RadiusLimit { get; set; } = static () => 22f;
}

// 계산 밖의 실제 객체 생성·가상 표시/삭제와 중심 조회다. 선택한 경계의 누락은 예외다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public sealed class CursorManaHooks
{
    /// <summary>004af530의 현재 타입/flags2 생성이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Func<uint, uint, int>? Create { get; set; }

    /// <summary>004ac220의 하위WORD와 타입별 후속 통지다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Action<int, uint>? SetWord { get; set; }

    /// <summary>초기화된 theme 문자에 대응하는 프레임이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Func<int, uint>? ThemeFrame { get; set; }

    /// <summary>현재 가상+48이며 인자는0이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Action<int, uint>? Detach { get; set; }

    /// <summary>현재 가상+4c이며 인자는0이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Action<int, uint>? Unpop { get; set; }

    /// <summary>현재 가상+10이며 인자는0이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Action<int, uint>? Destroy { get; set; }

    /// <summary>실제 가상+90의 표시/공간 갱신이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Action<int, float, float, uint>? Position { get; set; }

    /// <summary>현재 부모의004adea0 중심이며 콜백마다 다시 읽는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public Func<int, (float X, float Y)>? Center { get; set; }
}

// 생성자의 실제 Attach는 호출자가 제공한다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public delegate void CursorManaAttach(
    /// <summary>붙일 필드 저장소다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    CursorManaFields fields,
    /// <summary>실제 부모 SID다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    int parent,
    /// <summary>실제 Form SID다. 0이면 새로 만든다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    int form,
    /// <summary>부착 플래그다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    uint flags);

// 생성·원형/사각형 프레임·이벤트·소멸의 실제 몸체를 같은 현재 필드에 적용한다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public sealed class RawCursorMana
{
    /// <summary>원본 마나 가상표다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private const uint ManaVtable = 0x50c468u;

    /// <summary>원본 base 가상표다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private const uint BaseVtable = 0x5019ecu;

    /// <summary>wrtsWRTS.?>를 대문자로 조회한 초기 프레임이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static readonly uint[] ThemeFrames = [4, 5, 6, 7, 4, 5, 6, 7, 8, 9, 10];

    /// <summary>표시 객체를 생성/변경하는 단일 SID 풀이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>현재 부모의 TYPE/발자국/theme를 빌린다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>Host/Kernel과 같은 현재 double 게임 시각이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private readonly SquidProcessState _clock;

    /// <summary>현재 마나 종류/최대 반경/맵 경계다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private readonly CursorManaGlobals _globals;

    /// <summary>소멸 시 같은 현재 커서 프로세스 토큰을 지운다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private readonly CursorDropState _cursor;

    /// <summary>월드 객체 가상 효과를 실제 소비자에게 보낸다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private readonly CursorManaHooks _hooks;

    /// <summary>모든 참조와 효과는 이 몸체 및 연결한 프로세스보다 오래 살아야 한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public RawCursorMana(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, SquidProcessState clock, CursorManaGlobals globals, CursorDropState cursor, CursorManaHooks hooks)
    {
        // 같은 판본·TYPE 폭만 허용하며 참조만 보관한다.
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(cursor);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188)
            throw new ArgumentException("커서 마나10.78 Pool/TYPE 오류", nameof(types));
        _pool = pool; _types = types; _clock = clock; _globals = globals; _cursor = cursor; _hooks = hooks;
    }

    /// <summary>선택한 실제 하위가 없으면 그 위치에서 실패한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("실제 커서 마나 경계 미연결");

    /// <summary>비정렬 원문 DWORD를 호스트 정렬과 무관하게 읽는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static uint U(CursorManaFields fields, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(fields.Bytes.AsSpan(offset, 4));

    /// <summary>원본 signed 필드의 비트 패턴을 유지한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static int I(CursorManaFields fields, int offset) => unchecked((int)U(fields, offset));

    /// <summary>원본 float 필드의 비트 패턴을 유지한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static float F(CursorManaFields fields, int offset) => BitConverter.UInt32BitsToSingle(U(fields, offset));

    /// <summary>원본 double 시각의 전체64비트를 읽는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static double D(CursorManaFields fields, int offset) => BitConverter.UInt64BitsToDouble(BinaryPrimitives.ReadUInt64LittleEndian(fields.Bytes.AsSpan(offset, 8)));

    /// <summary>DWORD 필드의 현재 값만 바꾼다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static void Put(CursorManaFields fields, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(fields.Bytes.AsSpan(offset, 4), value);

    /// <summary>원본 fstp DWORD의 단정도 저장 경계를 보존한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static void PutF(CursorManaFields fields, int offset, float value) => Put(fields, offset, BitConverter.SingleToUInt32Bits(value));

    /// <summary>시각을 중간 float 변환 없이 저장한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static void PutD(CursorManaFields fields, int offset, double value) => BinaryPrimitives.WriteUInt64LittleEndian(fields.Bytes.AsSpan(offset, 8), BitConverter.DoubleToUInt64Bits(value));

    /// <summary>원본 SID 범위 밖의 호스트 메모리를 읽지 않는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private ReadOnlySpan<byte> Raw(int sid)
    {
        // 0~4는 유효 범위 검사에만 쓰며 실제 선택 객체로 읽지 않는다.
        if (sid < 5 || sid >= _pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "커서 마나 SID 범위 오류");
        return _pool.Slot(sid);
    }

    /// <summary>목록은 원본 DWORD SID이며 호스트의16비트 SID로 조용히 절단하지 않는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private int Marker(CursorManaFields fields, int index)
    {
        // 목록 30칸과 물리 범위를 모두 검사한다.
        if (index < 0 || index >= 30) throw new ArgumentOutOfRangeException(nameof(index), "커서 마나30칸 목록 범위 오류");
        uint value = U(fields, 12 + 4 * index);
        if (value >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(index), "커서 마나 목록 SID 범위 오류");
        return unchecked((int)value);
    }

    /// <summary>0041bfb0의 현재 부모와 종속 머리 진단을 유지한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private int Parent(CursorManaFields fields)
    {
        // 물리 범위 뒤 실제 종속 머리가 있는지 확인한다.
        uint value = U(fields, 8);
        if (value >= (uint)_pool.Capacity) throw new ArgumentOutOfRangeException(nameof(fields), "커서 마나 부모 SID 범위 오류");
        int sid = unchecked((int)value);
        ReadOnlySpan<byte> raw = Raw(sid);
        if (!(raw[6] != 0 || raw[7] != 0)) throw new InvalidOperationException("parent->getHead() != 0 원본 마나 진단");
        return sid;
    }

    /// <summary>NaN/끝점도 원본의 엄격한 부등식을 통과하지 못한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private (float X, float Y) Clamp((float X, float Y) point)
    {
        // 엄격한 안쪽만 통과하며 밖은 범위 밖 대체점으로 바꾼다.
        float limit = _globals.MapLimit();
        if (!(point.X > 0 && point.X < limit && point.Y > 0 && point.Y < limit)) point = (_globals.InvalidPoint, _globals.InvalidPoint);
        return point;
    }

    /// <summary>원본처럼 TYPE 포인터는 유지하고 theme·현재 개수·효과 뒤 시각은 매번 다시 읽는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public void Construct(CursorManaFields fields, int parent, int form, CursorManaAttach attach)
    {
        // 생성자는 필드 전체를 원본 순서대로 초기화한다.
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(attach);
        Put(fields, 0, ManaVtable); Put(fields, 4, 0); Put(fields, 8, 0);
        PutD(fields, 0xc0, 0); PutD(fields, 0xc8, 0); PutD(fields, 0xd0, 0);
        ReadOnlySpan<byte> raw = Raw(parent);
        uint type = raw[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(parent), "커서 마나 부모 TYPE 범위 오류");
        OriginalTypeRecord definition = _types[(int)type];
        Put(fields, 0x98, 0);
        PutF(fields, 0xbc, unchecked((float)(definition.FootX - 1)));
        PutF(fields, 0xb8, unchecked((float)(definition.FootY - 1)));
        float parentX = BitConverter.ToSingle(raw.Slice(14, 4)), parentY = BitConverter.ToSingle(raw.Slice(18, 4));
        // 객체 목록30칸을 초기화하며 원본의 나머지 padding을 건드리지 않는다.
        for (int index = 0; index < 30; index++) Put(fields, 12 + 4 * index, 0);
        // 각 표시 객체는 실제 생성·WORD setter·extra·프레임 쓰기 뒤 목록에 들어간다.
        int CreateAt(int index)
        {
            // 생성한 SID를 목록에 기록하기 전에 실제 효과를 순서대로 적용한다.
            int sid = Need(_hooks.Create)(_globals.ManaType, 2);
            _ = Raw(sid);
            Need(_hooks.SetWord)(sid, 1);
            _pool.AllocatedBytes(sid)[40] |= 8;
            uint frame = Need(_hooks.ThemeFrame)(definition.Theme);
            BinaryPrimitives.WriteUInt32LittleEndian(_pool.AllocatedBytes(sid).Slice(36, 4), frame);
            Put(fields, 12 + 4 * index, unchecked((uint)sid));
            return sid;
        }
        if (U(fields, 0x98) == 0)
        {
            // 원형 위상은 현재 개수를 가상 위치 효과가 바꾸어도 다음 조건에서 다시 읽는다.
            Put(fields, 0x84, 8);
            for (int index = 0; index < I(fields, 0x84); index++)
            {
                // 생성 목록 범위를 확인한다.
                if (index >= 30) throw new ArgumentOutOfRangeException(nameof(fields), "커서 마나 생성 목록 범위 오류");
                int sid = CreateAt(index);
                Need(_hooks.Position)(sid, _globals.InvalidPoint, _globals.InvalidPoint, 0);
            }
        }
        else
        {
            // 원문 생성자는5변을 생성한다. 프레임/소멸의4변·개수20과 임의로 통일하지 않는다.
            Put(fields, 0x88, 5); Put(fields, 0x84, 20);
            for (int side = 0; side < 5; side++)
            {
                // 원본의 현재 변별 개수를 생성 효과 뒤마다 다시 읽는다.
                for (int index = 0; index < I(fields, 0x88); index++)
                {
                    int offset = I(fields, 0x88) * side + index;
                    if (offset < 0 || offset >= 30) throw new ArgumentOutOfRangeException(nameof(fields), "커서 마나 사각 생성 목록 범위 오류");
                    int sid = CreateAt(offset);
                    double delta = (double)index * 1.600000023841858;
                    (float X, float Y) point;
                    if ((side & 1) == 0) point = ((float)((double)parentX - delta), parentY - (side == 0 ? F(fields, 0xb8) : 0));
                    else point = (parentX - (side == 1 ? F(fields, 0xbc) : 0), (float)((double)parentY - delta));
                    point = Clamp(point);
                    Need(_hooks.Position)(sid, point.X, point.Y, 0x10);
                }
            }
            // 사각형 위상7칸은 이 생성 분기에서만 초기화된다.
            for (int index = 0; index < 7; index++) Put(fields, 0x9c + 4 * index, 0);
        }
        PutF(fields, 0x8c, _globals.RadiusLimit()); PutF(fields, 0x90, 0);
        Need(attach)(fields, parent, form, 0x10);
        Put(fields, 0x94, 0); PutD(fields, 0xc0, _clock.Now); PutD(fields, 0xc8, _clock.Now); PutD(fields, 0xd0, 0); Put(fields, 0xd8, 0);
    }

    /// <summary>float 저장 위치를 제외한 연산은 원본 기본53비트 정밀도의 double로 수행한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public void Frame(CursorManaFields fields, Action kill)
    {
        // 부모·현재 시각·종료 시각을 읽고 사각/원형 분기로 갱신한다.
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(kill);
        int parent = Parent(fields);
        ReadOnlySpan<byte> raw = Raw(parent);
        float parentX = BitConverter.ToSingle(raw.Slice(14, 4)), parentY = BitConverter.ToSingle(raw.Slice(18, 4));
        float delta = (float)(_clock.Now - D(fields, 0xc0));
        if (D(fields, 0xd0) != 0 && D(fields, 0xd0) < _clock.Now) Put(fields, 0x94, 1);
        if (U(fields, 0x98) != 0)
        {
            // 커서 마나 사각의 item번째 위상 값을 돌려준다.
            float Phase(int item)
            {
                // 위상7칸 범위를 확인한다.
                if (item < 0 || item >= 7) throw new ArgumentOutOfRangeException(nameof(item), "커서 마나 사각 위상 범위 오류");
                return F(fields, 0x9c + 4 * item);
            }
            int index = 0;
            // 앞 절반은 현재 위상을 증가시키고 뒤 절반은 원본의 대칭 순서로 복사한다.
            for (; index <= I(fields, 0x88) / 2; index++)
            {
                if (index >= 7) throw new ArgumentOutOfRangeException(nameof(fields), "커서 마나 사각 위상 범위 오류");
                PutF(fields, 0x9c + 4 * index, (float)((double)index * 0.03 + Phase(index) + 0.3));
            }
            // 원본의 두 칸씩 증가하는 대칭 간격이다.
            for (int distance = 2; index < I(fields, 0x88); index++, distance += 2)
            {
                float value = Phase(index - distance);
                if (index >= 7) throw new ArgumentOutOfRangeException(nameof(fields), "커서 마나 사각 위상 범위 오류");
                PutF(fields, 0x9c + 4 * index, value);
            }
            int processed = 0;
            // 원본 frame은 생성자의5변 중4변을 이동시킨다.
            for (int side = 0; side < 4; side++)
            {
                // SID0은 건너뛰며 삭제한 뒤 다음 인덱스 계산도 현재 변별 개수를 읽는다.
                for (int item = 0; item < I(fields, 0x88); item++)
                {
                    int sid = Marker(fields, I(fields, 0x88) * side + item);
                    if (sid == 0) continue;
                    processed++;
                    Need(_hooks.Detach)(sid, 0);
                    ReadOnlySpan<byte> current = Raw(sid);
                    float dx = (parentX - (side == 1 ? F(fields, 0xbc) : 0)) - BitConverter.ToSingle(current.Slice(14, 4));
                    float dy = (parentY - (side == 0 ? F(fields, 0xb8) : 0)) - BitConverter.ToSingle(current.Slice(18, 4));
                    if (side >= 2) { dx = -dx; dy = -dy; }
                    double movement = (double)delta * Phase(item);
                    (float X, float Y) point;
                    if ((side & 1) != 0) point = ((parentX - (side == 1 ? F(fields, 0xbc) : 0)) + (dx + (float)movement) * (side == 1 ? -1f : 1f), BitConverter.ToSingle(current.Slice(18, 4)));
                    else point = (BitConverter.ToSingle(current.Slice(14, 4)), (parentY - (side == 0 ? F(fields, 0xb8) : 0)) + (dy + (float)movement) * (side == 0 ? -1f : 1f));
                    point = Clamp(point);
                    Need(_hooks.Position)(sid, point.X, point.Y, 0x10);
                    if (Math.Abs(dx) > F(fields, 0x8c) || Math.Abs(dy) > F(fields, 0x8c))
                    {
                        Need(_hooks.Destroy)(sid, 0);
                        int offset = I(fields, 0x88) * side + item;
                        if (offset < 0 || offset >= 30) throw new ArgumentOutOfRangeException(nameof(fields), "커서 마나 사각 삭제 목록 범위 오류");
                        Put(fields, 12 + 4 * offset, 0);
                    }
                }
            }
            if (processed == 0) Need(kill)();
        }
        else
        {
            float radius = F(fields, 0x90);
            if (U(fields, 0x94) == 0) { if (radius < F(fields, 0x8c)) { double value = (double)delta * 15.0 + radius; PutF(fields, 0x90, (float)(value >= F(fields, 0x8c) ? F(fields, 0x8c) : value)); } }
            else { if (radius <= 0.10000000149011612f) { Need(kill)(); return; } double value = radius - (double)delta * 30.0; PutF(fields, 0x90, (float)(value < 0 ? 0 : value)); }
            if (U(fields, 0xd8) == 0)
            {
                // 가상 해제/중심/이동이 다음 현재 시각·개수·부모를 바꿀 수 있어 반복마다 다시 읽는다.
                for (int index = 0; index < I(fields, 0x84); index++)
                {
                    int sid = Marker(fields, index);
                    if ((Raw(sid)[11] & 3) != 0) { Need(kill)(); return; }
                    Need(_hooks.Detach)(sid, 0);
                    double integer = TimeInteger(_clock.Now);
                    double angle = (6.28000020980835 / I(fields, 0x84)) * index + ((_clock.Now - integer) * 3.140000104904175) * 0.5;
                    float x = (float)(Trig(angle, true) * F(fields, 0x90)), y = (float)(Trig(angle, false) * F(fields, 0x90));
                    (float X, float Y) center = Need(_hooks.Center)(Parent(fields));
                    (float X, float Y) point = Clamp((center.X + x, center.Y + y));
                    Need(_hooks.Position)(sid, point.X, point.Y, 0);
                }
            }
        }
        PutD(fields, 0xc0, _clock.Now);
    }

    /// <summary>실제 _ftol의64비트 결과 중 EAX만 사용하는 원본 시간 절삭이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static int TimeInteger(double value)
    {
        // 유한하지 않거나64비트 범위를 벗어나면0이다.
        if (!double.IsFinite(value) || Math.Abs(value) >= 9223372036854775808.0) return 0;
        return unchecked((int)(uint)unchecked((ulong)unchecked((long)value)));
    }

    /// <summary>x87 fcos/fsin은 범위 밖 유한 입력을 그대로 남긴다. 게임 범위에서는 실제 삼각 함수를 계산한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private static double Trig(double angle, bool cosine)
    {
        // 범위 밖 유한 입력은 그대로 두며 게임 범위는 실제 값을 계산한다.
        if (double.IsFinite(angle) && Math.Abs(angle) >= 9223372036854775808.0) return angle;
        return cosine ? Math.Cos(angle) : Math.Sin(angle);
    }

    /// <summary>event1의 숨김 값은 DWORD 전체를 유지하고 각 객체의 현재 void 여부를 읽는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public void Notify(CursorManaFields fields, uint ev, uint info, uint value)
    {
        // 사건3은 축소, 사건1 외는 종료 시각 연기, 사건1은 숨김 전환이다.
        ArgumentNullException.ThrowIfNull(fields);
        _ = value;
        if (ev == 3) { Put(fields, 0x94, 1); return; }
        if (ev != 1) { PutD(fields, 0xd0, _clock.Now + 3.0); return; }
        Put(fields, 0xd8, info);
        // 효과가 개수/숨김/목록을 바꾸면 다음 조건에서 그 변경을 읽는다.
        for (int index = 0; index < I(fields, 0x84); index++)
        {
            int sid = Marker(fields, index);
            ReadOnlySpan<byte> raw = Raw(sid);
            if (U(fields, 0xd8) == 0) { if ((raw[11] & 4) != 0) Need(_hooks.Unpop)(sid, 0); }
            else if ((raw[11] & 4) == 0) Need(_hooks.Detach)(sid, 0);
        }
    }

    /// <summary>원문은 커서 토큰을 먼저 지워 중첩 삭제에서 같은 프로세스를 재취득하지 않게 한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public void Destroy(CursorManaFields fields, uint token)
    {
        // 현재 목록과 현재 signed 개수를 유지하며0/free/dead는 원본처럼 건너뛴다.
        ArgumentNullException.ThrowIfNull(fields);
        if (_cursor.CursorGump == token) _cursor.CursorGump = 0;
        // 커서 마나가 만든 표식 객체 중 살아 있는 것을 모두 없앤다.
        for (int index = 0; index < I(fields, 0x84); index++)
        {
            int sid = Marker(fields, index);
            if (sid != 0 && (Raw(sid)[11] & 3) == 0) Need(_hooks.Destroy)(sid, 0);
        }
        Put(fields, 0, BaseVtable); Put(fields, 4, 0xffffcfc7u); Put(fields, 8, 0xffffcfc7u);
    }

    /// <summary>실제 연결 대상의 자료를 확인하는 조회다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>부착 시점의 현재 프로세스 타입이다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public uint ProcessType => _globals.ProcessType;

    /// <summary>실제 theme 문자 표에서 확인한 프레임만 공급한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public static uint CursorManaThemeFrame(int theme)
    {
        // 표 범위를 벗어나면 거부한다.
        if (theme < 0 || theme >= ThemeFrames.Length) throw new ArgumentOutOfRangeException(nameof(theme), "마나 theme 프레임 범위 오류");
        return ThemeFrames[theme];
    }
}

// 실제 Kernel 객체다. 원본 사각형 Kill 뒤 쓰기를 안전하게 유지하도록 프레임 동안 필드를 공유 소유한다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public sealed class CursorManaProcess : SquidProcess
{
    /// <summary>Kernel보다 오래 사는 실제 몸체다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    private readonly RawCursorMana _logic;

    /// <summary>새 필드는 값 초기화하되 원본 몸체는 자신이 쓰는 바이트만 변경한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public CursorManaProcess(RawCursorMana logic)
    {
        // 같은 어셈블리의 실제 몸체를 빌린다.
        ArgumentNullException.ThrowIfNull(logic);
        _logic = logic;
    }

    /// <summary>자기 삭제 프레임이 끝날 때까지 살아 있는 단일 필드 저장소다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public CursorManaFields Fields { get; } = new();

    /// <summary>같은 현재 필드로 원본 frame을 실행한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public override void RunFrame() => _logic.Frame(Fields, () =>
    {
        // 실제 Kill이 자기 객체를 즉시 삭제해도 필드는 꼬리 쓰기까지 살아 있다.
        SquidProcessHost? host = Host();
        if (host is null) throw new InvalidOperationException("미부착 커서 마나 실행");
        host.Kill(this, 0);
    });

    /// <summary>Baseprocess의 실제 Form/부모 DWORD를 필드에 반영한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public override void OnAttached()
    {
        // 부착 통지가 오기 전에 쓰면 원본 순서와 달라지므로 여기서만 쓴다.
        BinaryPrimitives.WriteUInt32LittleEndian(Fields.Bytes.AsSpan(4, 4), unchecked((uint)Form()));
        BinaryPrimitives.WriteUInt32LittleEndian(Fields.Bytes.AsSpan(8, 4), unchecked((uint)Parent()));
    }

    /// <summary>같은 가상+1c를 분배한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public override void Notify(uint ev, uint info, uint value) => _logic.Notify(Fields, ev, info, value);

    /// <summary>실제 표시 객체와 현재 커서 토큰을 원본 순서로 정리한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public override void OnFormDestroy(uint flags)
    {
        // 전달 flags는 원본처럼 사용하지 않는다.
        _ = flags;
        _logic.Destroy(Fields, KernelId);
    }

    /// <summary>호스트 주소 대신 현재 Kernel 등록 번호를 UI에 전달한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public uint Token() => KernelId;
}

// 실제 new/Attach를 실행한다. 2026-12-02 H-1f1b21c2에서 추가됐다.
public static class CursorManaFactory
{
    /// <summary>실제 Host/Kernel에 같은 필드 저장소를 소유하는 프로세스를 만들어 붙인다. 2026-12-02 H-1f1b21c2에서 추가됐다.</summary>
    public static CursorManaProcess CreateCursorManaProcess(SquidProcessHost host, RawCursorMana logic, int parent, int form)
    {
        // 같은 풀에서만 만들며 부분 실패는 호출자에게 그대로 전달한다.
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(logic);
        if (!ReferenceEquals(host.Pool(), logic.Pool)) throw new ArgumentException("커서 마나/Host SID 풀 불일치", nameof(host));
        var process = new CursorManaProcess(logic);
        logic.Construct(process.Fields, parent, form, (CursorManaFields fields, int actualParent, int actualForm, uint flags) =>
        {
            // 생성자 안에서 같은 Host에 붙이며 실패는 원본 오류로 알린다.
            if (host.Attach(process, logic.ProcessType, actualParent, flags, actualForm) is null)
                throw new InvalidOperationException("커서 마나 부모 부착 실패");
        });
        return process;
    }
}
