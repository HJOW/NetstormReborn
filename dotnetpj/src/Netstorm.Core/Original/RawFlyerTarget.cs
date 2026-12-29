using System.Buffers.Binary;

// RawFlyerTarget.cpp의 현재 표적 검색·의존 경쟁 수·포위 위치를 같은 raw 풀에 복원한다.
namespace Netstorm.Core.Original;

/// <summary>비행 검색의 현재 권한·시각·전체DWORD 역할 owner다.</summary>
public sealed class FlyerTargetGlobals
{
    /// <summary>현재 표적 검색 서버 권한이다.</summary>
    public required Func<bool> Server { get; init; }
    /// <summary>현재 진단 DWORD의 비영 뷰다.</summary>
    public RawCheckingFlag Checking { get; init; } = new();
    /// <summary>현재 단일 게임 시각이다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>현재 훨리기그73 역할이다.</summary>
    public required UIntBox SunType { get; init; }
    /// <summary>현재 프로세스TYPE 상한63 역할이다.</summary>
    public required UIntBox ProcessEnd { get; init; }
    /// <summary>현재 의존 Form1 역할이다.</summary>
    public required UIntBox DependType { get; init; }
    /// <summary>참조는 공유하며 checking 뷰의 함수 값만 복사한다.</summary>
    internal FlyerTargetGlobals Copy() => new() { Server = Server, Checking = new(Checking), Now = Now, SunType = SunType, ProcessEnd = ProcessEnd, DependType = DependType };
}
/// <summary>산술·선택 규칙과 구별하는 실제 같은 월드의 큰 소비자다.</summary>
public sealed class FlyerTargetHooks
{
    /// <summary>Flyer.cpp 또는 Baseprocess.cpp의 진단 줄이다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>같은 현재 종속 체인의 진단이다.</summary>
    public Func<ushort, bool>? CheckForms { get; set; }
    /// <summary>현재 부모 가상cc의 이동 위치 보정이다.</summary>
    public Func<ushort, (float X, float Y)>? Offset { get; set; }
    /// <summary>현재 정수 사각형/flags로 일반finder를 시작한다.</summary>
    public Func<SquidSearchArea, uint, ushort>? Begin { get; set; }
    /// <summary>같은 커서의 다음 후보다.</summary>
    public Func<ushort>? Next { get; set; }
    /// <summary>현재 부모 발사 문맥과 후보의 실제0046af80이다.</summary>
    public Func<ushort, ushort, bool>? MayTarget { get; set; }
    /// <summary>상대 의존 Form의 실제 부모004ae510이다.</summary>
    public Func<ushort, ushort>? Watcher { get; set; }
    /// <summary>실제004ae2d0의 현재inner8 부모다.</summary>
    public Func<ushort, ushort>? ProcessParent { get; set; }
    /// <summary>현재outerc의 수명/귀환 지연이다.</summary>
    public Func<FlyerProcessFields, double>? ReturnDelay { get; set; }
    /// <summary>훨리기그의 최초 표적 결정 명령2다.</summary>
    public Action<ushort, uint>? Command { get; set; }
    /// <summary>함수 값만 복사하고 효과를 실행하지 않는다.</summary>
    /// <summary>비행 유닛의 사거리 배율이다. null이면 종류별 값 그대로다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public Func<int, double>? Scale { get; set; }
    internal FlyerTargetHooks Copy() => (FlyerTargetHooks)MemberwiseClone();
}
/// <summary>현재 raw 필드·의존 체인과 원문 엄격한 거리/첫 동률 선택 본체다.</summary>
public sealed class RawFlyerTarget
{
    /// <summary>오른쪽/아래 절삭 전00502310의 실제float 보정이다.</summary>
    private const float RightBias = 0.99999f;
    /// <summary>PE00532794의 포위 위치 순서다.</summary>
    private static readonly (float X, float Y)[] ScatterOffsets = [(0, -1), (-1, 1), (1, 1)];
    /// <summary>부모·표적·의존 Form의 단일 현재 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>원문span처럼 현재 TYPE를 참조한다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 번호의 불변 사거리vector 사본이다.</summary>
    private readonly float[] _ranges;
    /// <summary>각 효과 뒤 다시 읽는 실제 전역이다.</summary>
    private readonly FlyerTargetGlobals _globals;
    /// <summary>원문 함수 값의 사본이다.</summary>
    private readonly FlyerTargetHooks _hooks;
    /// <summary>같은PATCH188 자료만 빌리고 사거리vector를 복사한다.</summary>
    public RawFlyerTarget(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<float> ranges, FlyerTargetGlobals globals, FlyerTargetHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(ranges); ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || ranges.Count != 188) throw new ArgumentException("비행 표적의 같은 PATCH188TYPE 자료 필요");
        Pool = pool; _types = types; _ranges = ranges.ToArray(); _globals = globals.Copy(); _hooks = hooks.Copy();
    }
    /// <summary>선택된 미설치 경계를 원문 앞선 효과 뒤 명시 거부한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("비행 표적 실제 하위 몸체 미연결");
    /// <summary>원문WORD/DWORD의 필요한 바이트만 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int at, int width = 4) => width == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(raw[at..]) : BinaryPrimitives.ReadUInt32LittleEndian(raw[at..]);
    /// <summary>주변padding을 보존하고 원문WORD/DWORD만 쓴다.</summary>
    private static void Put(Span<byte> raw, int at, uint value, int width = 4) { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[at..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value); }
    /// <summary>현재float의 저장 비트를 읽는다.</summary>
    private static float Float(ReadOnlySpan<byte> raw, int at) => BinaryPrimitives.ReadSingleLittleEndian(raw[at..]);
    /// <summary>원문ftol의signed64 절삭 뒤 하위DWORD를 보존한다.</summary>
    private static int Truncate(double value) { if (!double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0) throw new ArgumentOutOfRangeException(nameof(value), "비행 표적 좌표 ftol 범위 오류"); return unchecked((int)(long)value); }
    /// <summary>같은raw의현재double을 읽는다.</summary>
    private static double Time(FlyerProcessFields fields, int at) => BinaryPrimitives.ReadDoubleLittleEndian(fields.Bytes.AsSpan(at));
    /// <summary>같은raw에현재double만 대입한다.</summary>
    private static void Time(FlyerProcessFields fields, int at, double value) => BinaryPrimitives.WriteDoubleLittleEndian(fields.Bytes.AsSpan(at), value);
    /// <summary>두float 차이를 중간float 저장 없이double로 계산한다.</summary>
    private static double Distance((float X, float Y) a, (float X, float Y) b) { double x = (double)a.X - b.X, y = (double)a.Y - b.Y; return Math.Sqrt(x * x + y * y); }
    /// <summary>0/256과비유한 좌표를 원문 비교로 제외한다.</summary>
    private static bool Valid(float x, float y) => x > 0 && y > 0 && x < 256 && y < 256;
    /// <summary>추가 점을 원문 비교 순서로1..255에 제한한다.</summary>
    private static float Clamp(float value) { value = value >= 1 ? value : 1; return value > 255 ? 255 : value; }
    /// <summary>추가 점을 먼저 제한하고 기존 꼭짓점의 유효성에 따라 사각형을 확장한다.</summary>
    private static void Include(float[] rect, (float X, float Y) point)
    {
        point = (Clamp(point.X), Clamp(point.Y));
        if (!Valid(rect[0], rect[1])) { rect[0] = point.X; rect[1] = point.Y; } else { rect[0] = Math.Min(rect[0], point.X); rect[1] = Math.Min(rect[1], point.Y); }
        if (!Valid(rect[2], rect[3])) { rect[2] = point.X; rect[3] = point.Y; } else { rect[2] = Math.Max(rect[2], point.X); rect[3] = Math.Max(rect[3], point.Y); }
    }
    /// <summary>의존finder가 반환 전 저장한next와 현재TYPE 필터를 같은 풀에서 처리한다.</summary>
    private sealed class DependCursor
    {
        /// <summary>같은현재객체/의존풀이다.</summary>
        private readonly RawSidPool _pool;
        /// <summary>각후보에서다시읽는의존TYPE다.</summary>
        private readonly UIntBox _depend;
        /// <summary>반환전에저장한현재nextWORD다.</summary>
        private uint _next;
        /// <summary>손상된순환만거부하는호스트한계다.</summary>
        private int _steps;
        /// <summary>현재부모headWORD로시작한다.</summary>
        public DependCursor(RawSidPool pool, ushort parent, UIntBox depend) { _pool = pool; _depend = depend; _next = Read(pool.Slot(parent), 6, 2); }
        /// <summary>free/dead를추가제외하지않고원문의현재후보를반환한다.</summary>
        public ushort Next()
        {
            // 원문은각후보의next를먼저저장한뒤TYPE를검사한다.
            while (_next != 0)
            {
                if (_next >= _pool.Capacity || ++_steps > _pool.Capacity) throw new InvalidOperationException("비행 의존 finder 범위/순환 오류");
                ushort current = (ushort)_next; ReadOnlySpan<byte> raw = _pool.Slot(current); _next = Read(raw, 4, 2); if (raw[10] <= 69 && raw[10] == _depend.Value) return current;
            }
            return 0;
        }
    }
    /// <summary>원문Parentgetter는head가비면진단복귀뒤같은부모를반환한다.</summary>
    private ushort Parent(FlyerProcessFields fields) { ushort sid = fields.Parent(); if (Read(Pool.Slot(sid), 6, 2) == 0) Need(_hooks.Assertion)(0xa4); return sid; }
    /// <summary>현재좌표에서현재TYPE발자국절반을뺀다.</summary>
    private (float X, float Y) Center(ushort sid) { ReadOnlySpan<byte> raw = Pool.Slot(sid); OriginalTypeRecord type = _types[raw[10]]; return ((float)((double)Float(raw, 14) - type.FootX * .5), (float)((double)Float(raw, 18) - type.FootY * .5)); }
    /// <summary>free를추가검사하지않고dead와1×1발자국만구별한다.</summary>
    public int Capacity(ushort target) { if (target == 0) return 3; ReadOnlySpan<byte> raw = Pool.Slot(target); OriginalTypeRecord type = _types[raw[10]]; return (raw[11] & 2) == 0 && type.FootX == 1 && type.FootY == 1 ? 1 : 3; }
    /// <summary>기준거리는float저장하고다른플라이어거리는double로비교한다.</summary>
    public int CloserCount(ushort target, ushort flyer)
    {
        if (target == 0 || flyer == 0 || (Pool.Slot(target)[11] & 3) != 0 || (Pool.Slot(flyer)[11] & 3) != 0) return 0;
        var center = Center(target); float mine = (float)Distance(Center(flyer), center); int count = 0; var cursor = new DependCursor(Pool, target, _globals.DependType);
        // 반환전에저장한next로같은의존목록을계속한다.
        for (ushort form = cursor.Next(); form != 0; form = cursor.Next())
        {
            ushort watcher = Need(_hooks.Watcher)(form); if (watcher == 0) continue; byte type = Pool.Slot(watcher)[10]; if (type < 10 || type >= _globals.ProcessEnd.Value) continue; ushort parent = Need(_hooks.ProcessParent)(watcher);
            if (parent != flyer && (_types[Pool.Slot(parent)[10]].Flags2 & 0x100000) != 0 && Distance(Center(parent), center) < mine) count++;
        }
        return count;
    }
    /// <summary>자기의존Form을찾고다시시작해더작은실제Form번호의비행체만센다.</summary>
    public int SlotIndex(ushort target, ushort flyer)
    {
        ushort mine = 0; var first = new DependCursor(Pool, target, _globals.DependType);
        // 첫검색은상대Form의가상부모를직접비교한다.
        for (ushort form = first.Next(); form != 0; form = first.Next()) { ushort watcher = Need(_hooks.Watcher)(form); if (watcher != 0 && Read(Pool.Slot(watcher), 16, 2) == flyer) { mine = form; break; } }
        if (mine == 0) { if (_globals.Checking.IsEnabled) Need(_hooks.Assertion)(0x374); return 0; }
        int count = 0; var second = new DependCursor(Pool, target, _globals.DependType);
        // 순회순서대신실제Form번호의크기로자리를결정한다.
        for (ushort form = second.Next(); form != 0; form = second.Next())
        {
            ushort watcher = Need(_hooks.Watcher)(form); if (watcher == 0) continue; byte type = Pool.Slot(watcher)[10]; if (type < 10 || type >= _globals.ProcessEnd.Value) continue; ushort parent = Need(_hooks.ProcessParent)(watcher);
            if (Read(Pool.Slot(parent), 6, 2) == 0) Need(_hooks.Assertion)(0xa4); if ((_types[Pool.Slot(parent)[10]].Flags2 & 0x100000) != 0 && form < mine) count++;
        }
        return count;
    }
    /// <summary>현재capacity와자리로원문의세포위위치만고른다.</summary>
    public (float X, float Y) Scatter(ushort target, ushort flyer) { if (Capacity(target) == 1) return (0, 0); int index = SlotIndex(target, flyer); return index >= 0 && index < Capacity(target) ? ScatterOffsets[index] : (0, 0); }
    /// <summary>원문현재읽기순서·일반finder순서·엄격한거리와첫동률을보존한다.</summary>
    public void Find(FlyerProcessFields fields)
    {
        if (!_globals.Server()) Need(_hooks.Assertion)(0x3af); ushort parent = Parent(fields); if (!Need(_hooks.CheckForms)(parent)) Need(_hooks.Assertion)(0x3b7);
        ushort home = fields.Home(); ReadOnlySpan<byte> raw = Pool.Slot(parent); float range = _ranges[raw[10]]; double scale = _hooks.Scale?.Invoke(parent) ?? 1; if (scale != 1) range = (float)(range * scale); var origin = Center(parent); var offset = Need(_hooks.Offset)(parent); origin = ((float)((double)origin.X - offset.X), (float)((double)origin.Y - offset.Y));
        if (Read(raw, 42) == 0 && Read(raw, 46) == 0) { Put(Pool.AllocatedBytes(parent), 42, unchecked((uint)Truncate(origin.X))); Put(Pool.AllocatedBytes(parent), 46, unchecked((uint)Truncate(origin.Y))); } else origin = (unchecked((int)Read(raw, 42)), unchecked((int)Read(raw, 46)));
        if (Read(fields.Bytes, 12, 2) != 0) Need(_hooks.Assertion)(0x3d5); fields.Bytes[8] |= 4; Put(fields.Bytes, 12, 0, 2);
        float[] rect = [origin.X, origin.Y, origin.X, origin.Y]; Include(rect, ((float)((double)origin.X + range), (float)((double)origin.Y + range))); Include(rect, ((float)((double)origin.X - range), (float)((double)origin.Y - range))); float best = (float)((double)range + range);
        var area = new SquidSearchArea(Truncate(rect[0]), Truncate(rect[1]), Truncate((double)rect[2] + RightBias), Truncate((double)rect[3] + RightBias));
        // 원문일반finder의같은순서와중복후보를유지한다.
        for (ushort target = Need(_hooks.Begin)(area, 1); target != 0; target = Need(_hooks.Next)())
        {
            uint flags = _types[Pool.Slot(target)[10]].Flags2;
            if (!Need(_hooks.MayTarget)(fields.Parent(), target) || (flags & 0x120000) != 0 || target == home || ((flags & 0x210000) != 0 && Pool.Slot(parent)[10] == _globals.SunType.Value)) continue;
            int capacity = Capacity(target); if (CloserCount(target, parent) >= capacity) continue;
            var first = Center(target); var second = Center(target); float dx = (float)((double)first.X - origin.X), dy = (float)((double)second.Y - origin.Y); if (!(Math.Sqrt((double)dx * dx + (double)dy * dy) < range)) continue;
            double distance = Distance(Center(target), origin); if (!(distance < best && distance < range)) continue; best = (float)distance; fields.Bytes[8] |= 4; Put(fields.Bytes, 12, target, 2);
            if (Pool.Slot(Parent(fields))[10] == _globals.SunType.Value && Time(fields, 40) == 0) { double delay = Need(_hooks.ReturnDelay)(fields); Time(fields, 40, delay + _globals.Now()); Need(_hooks.Command)(Parent(fields), 2); }
        }
        if (!Need(_hooks.CheckForms)(parent)) Need(_hooks.Assertion)(0x413);
    }
}
