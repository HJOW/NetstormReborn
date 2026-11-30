using System.Buffers.Binary;

// RawWindFlyer.cpp의 고정 공격 정기와 별도 그림 타이머를 같은 현재 월드에 복원한다.
namespace Netstorm.Core.Original;

/// <summary>더스트 데빌이 선택한 실제 큰 효과와 원문 진단 경계다.</summary>
public sealed class WindFlyerHooks
{
    /// <summary>현재 글자 프레임 구간의 개수다.</summary>
    public Func<ushort, int>? RunCount { get; set; }
    /// <summary>원문 주기·부모 진단의 줄 번호다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>event0 밖의 공통44b900 정기다.</summary>
    public Func<ushort, uint, uint, float, float>? Damageable { get; set; }
    /// <summary>count80 이상/boss의 실제 가상10 삭제다.</summary>
    public Action<ushort, uint>? Destroy { get; set; }
    /// <summary>현재 위치와 activeSound 토큰의 실제 재생이다.</summary>
    public Action<float, float, uint>? Sound { get; set; }
    /// <summary>현재 Gun 문맥의 실제46af80 자격이다.</summary>
    public Func<ushort, ushort, bool>? MayTarget { get; set; }
    /// <summary>현재source 가상bc의 초당 피해다.</summary>
    public Func<ushort, ushort, float>? DamageRate { get; set; }
    /// <summary>현재target 가상98에 정수 피해/소유자/source를 전달한다.</summary>
    public Action<ushort, int, byte, ushort>? Damage { get; set; }
    /// <summary>현재 다리의421db0 수명·프레임 약화다.</summary>
    public Action<ushort>? Weaken { get; set; }
    /// <summary>원문 함수 값만 복사하며 효과는 실행하지 않는다.</summary>
    internal WindFlyerHooks Copy() => (WindFlyerHooks)MemberwiseClone();
}

/// <summary>더스트 데빌의 전용 초기화·애니메이션·정기 피해를 같은 raw 자료로 실행한다.</summary>
public sealed class RawWindFlyer
{
    /// <summary>509c60의 실제double이며0.08로 줄이지 않는다.</summary>
    private const double AnimationDelay = 0.07999999821186066;
    /// <summary>현재 부모·후보와 같은 실제 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 일반finder가 읽는 네 단계 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>후보의 현재genus를 읽는 같은 TYPE참조다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재TYPE별 같은 프레임 소리 억제 장부다.</summary>
    private readonly uint[] _soundFrames;
    /// <summary>같은TYPE의 현재activeSound 토큰 참조다.</summary>
    private readonly IReadOnlyList<uint> _activeSounds;
    /// <summary>같은Kernel의 현재 게임 시각이다.</summary>
    private readonly Func<double> _now;
    /// <summary>count80 이상에서만 읽는 현재 삭제 권한이다.</summary>
    private readonly Func<bool> _boss;
    /// <summary>현재 출력 프레임 번호다.</summary>
    private readonly Func<uint> _frame;
    /// <summary>각 원문 소비 위치에서 요구하는 함수 값 사본이다.</summary>
    private readonly WindFlyerHooks _hooks;
    /// <summary>같은PATCH188 자료·장부와 현재 전역 owner만 빌린다.</summary>
    public RawWindFlyer(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, uint[] soundFrames, IReadOnlyList<uint> activeSounds, Func<double> now, Func<bool> boss, Func<uint> frame, WindFlyerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(soundFrames); ArgumentNullException.ThrowIfNull(activeSounds); ArgumentNullException.ThrowIfNull(now); ArgumentNullException.ThrowIfNull(boss); ArgumentNullException.ThrowIfNull(frame); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || soundFrames.Length != 188 || activeSounds.Count != 188) throw new ArgumentException("더스트 데빌 PATCH188 자료 불일치");
        Pool = pool; _hash = hash; _types = types; _soundFrames = soundFrames; _activeSounds = activeSounds; _now = now; _boss = boss; _frame = frame; _hooks = hooks.Copy();
    }
    /// <summary>선택된 실제 하위 누락은 앞선 효과 뒤 명시 거부한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("더스트 데빌 실제 하위 미연결");
    /// <summary>원문 비정렬DWORD의 저장 비트를 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int at) => BinaryPrimitives.ReadUInt32LittleEndian(raw[at..]);
    /// <summary>원문DWORD만 써 주변padding을 보존한다.</summary>
    private static void Put(Span<byte> raw, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value);
    /// <summary>원문float의 저장 비트를 읽는다.</summary>
    private static float Float(ReadOnlySpan<byte> raw, int at) => BinaryPrimitives.ReadSingleLittleEndian(raw[at..]);
    /// <summary>같은이미지의double을 읽는다.</summary>
    private static double Time(FlyerProcessFields fields, int at) => BinaryPrimitives.ReadDoubleLittleEndian(fields.Bytes.AsSpan(at));
    /// <summary>별도dirty 없이 같은double만 쓴다.</summary>
    private static void Time(FlyerProcessFields fields, int at, double value) => BinaryPrimitives.WriteDoubleLittleEndian(fields.Bytes.AsSpan(at), value);
    /// <summary>원문CRT의signed64 절삭 뒤lowDWORD와 불확정0을 보존한다.</summary>
    private static int Truncate(double value) => value >= -9223372036854775808.0 && value < 9223372036854775808.0 ? unchecked((int)(long)value) : 0;
    /// <summary>41d7a0의 보정→정수→float 저장→절삭 순서다.</summary>
    private static int Cell(float value) => Truncate((float)Truncate((double)value + 0.9999899864196777f));
    /// <summary>기본 생성자 부착 뒤 기존 실제104BYTE 전문화 본체를 사용한다.</summary>
    public static void Specialize(FlyerProcessFields fields) => RawFlyerProcess.SpecializeWind(fields);
    /// <summary>45e230의 최초시각·공격·착륙·20초 대기 쓰기 순서다.</summary>
    public void Initialize(FlyerProcessFields fields) { Time(fields, 96, _now()); Put(fields.Bytes, 80, 0); Put(fields.Bytes, 88, 0); Put(fields.Bytes, 84, 1); Time(fields, 72, _now() + 20.0); }
    /// <summary>각 부모조회마다 현재head가0이면 진단한 뒤 같은 raw를 반환한다.</summary>
    private ReadOnlySpan<byte> Parent(FlyerProcessFields fields)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(fields.Parent()); if (raw[6] == 0 && raw[7] == 0) Need(_hooks.Assertion)(0xa4); return raw;
    }
    /// <summary>0.08초 별도기한·정지·signed나머지와 매 부모조회의 진단을 유지한다.</summary>
    public int Animation(FlyerProcessFields fields)
    {
        if ((Parent(fields)[40] & 0x20) != 0 || !(Time(fields, 96) <= _now())) return unchecked((int)Read(Parent(fields), 36));
        Time(fields, 96, _now() + AnimationDelay); uint current = Read(Parent(fields), 36); int count = Need(_hooks.RunCount)(fields.Parent()), next = unchecked((int)(current + 1));
        if (count == 0 || next == int.MinValue && count == -1) throw new ArithmeticException("더스트 데빌 원본idiv 범위 오류"); return next % count;
    }
    /// <summary>event0의80회공격/40회소리와 현재boss 삭제를 실행한다.</summary>
    public float Handle(ushort sid, uint @event, uint count, float period)
    {
        if (@event != 0) return Need(_hooks.Damageable)(sid, @event, count, period); int signedCount = unchecked((int)count);
        if (signedCount < 80) { if (period != .25) Need(_hooks.Assertion)(0x19e); Attack(sid, .25f); }
        else if (_boss()) { Need(_hooks.Destroy)(sid, 0); return -1; }
        if (signedCount % 40 == 0)
        {
            byte type = Pool.Slot(sid)[10];
            if (_soundFrames[type] != _frame()) { _soundFrames[Pool.Slot(sid)[10]] = _frame(); float x = Float(Pool.Slot(sid), 14), y = Float(Pool.Slot(sid), 18); Need(_hooks.Sound)(x, y, _activeSounds[Pool.Slot(sid)[10]]); }
        }
        return .25f;
    }
    /// <summary>한칸의 실제finder 순서로 최대10항목을 저장한 뒤 현재후보/소유자로 피해를 처리한다.</summary>
    public void Attack(ushort sid, float period)
    {
        float x = Float(Pool.Slot(sid), 14), y = Float(Pool.Slot(sid), 18); int cx = Cell(x), cy = Cell(y); var finder = new RawSquidFinder(Pool, _hash, _types); ushort[] victims = new ushort[10]; int size = 0;
        // 원문반경0/flags0으로표면까지포함하며 모든후보를 먼저저장한다.
        for (int candidate = finder.Begin(new(cx, cy, cx, cy), 0); candidate != 0; candidate = finder.Next())
        {
            if (Need(_hooks.MayTarget)(sid, (ushort)candidate) && (_types[Pool.Slot(candidate)[10]].Flags2 & 0x120000) == 0 && size < victims.Length) victims[size++] = (ushort)candidate;
            if ((_types[Pool.Slot(candidate)[10]].Flags2 & 4) != 0 && size < victims.Length) victims[size++] = (ushort)candidate;
        }
        // 각효과뒤후보의현재free/genus와공격자의현재owner를다시읽는다.
        for (int index = 0; index < size; index++)
        {
            ushort target = victims[index]; if ((Pool.Slot(target)[11] & 1) != 0) continue;
            if ((_types[Pool.Slot(target)[10]].Flags2 & 4) != 0) Need(_hooks.Weaken)(target);
            else { float rate = Need(_hooks.DamageRate)(sid, target); Need(_hooks.Damage)(target, Truncate((double)rate * period), Pool.Slot(sid)[34], sid); }
        }
    }
}
