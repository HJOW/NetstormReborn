using System.Buffers.Binary;

// RawSunFlyerFrame.cpp의 같은136BYTE·현재전역과 전용 폭탄/통지/장식 프레임을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>TYPE170/134/174와70이며 B끝은 원문 필드를 그대로 사용한다.</summary>
public readonly record struct SunFlyerFrameType(
    // TYPE170의 낙하 프레임 개수다.
    int FallingFrames,
    // TYPE134의 폭발 첫 번호다.
    int ExplosionFirst,
    // TYPE174의 원문 폭발 끝 값이며 first+count로 바꾸지 않는다.
    int ExplosionEnd,
    // 생성된 폭탄TYPE70의 발사 소리 토큰이다.
    uint Sound);
/// <summary>외부 효과 뒤 다시 읽는 현재 권한/정지/시각/전체DWORD 역할이다.</summary>
public sealed class SunFlyerFrameGlobals
{
    /// <summary>현재 삭제 권한이다.</summary>
    public required Func<bool> Boss { get; init; }
    /// <summary>현재 중첩 정지 판정이다.</summary>
    public required Func<bool> Paused { get; init; }
    /// <summary>현재 단일 게임 시각이다.</summary>
    public required Func<double> Now { get; init; }
    /// <summary>005412e4의 현재 폭탄163 역할이다.</summary>
    public required UIntBox BombType { get; init; }
    /// <summary>전역 참조는 공유하며 묶음의 함수 값만 복사한다.</summary>
    internal SunFlyerFrameGlobals Copy() => new() { Boss = Boss, Paused = Paused, Now = Now, BombType = BombType };
}
/// <summary>기존 실제 공통제어와 가상공간/객체/음향 경계다.</summary>
public sealed class SunFlyerFrameHooks
{
    /// <summary>원문 불변식 실패의 줄 번호다.</summary>
    public Action<uint>? Assertion { get; set; }
    /// <summary>실제004ac140의 현재SID/진단 판정이다.</summary>
    public Func<ushort, bool, bool>? Robust { get; set; }
    /// <summary>현재 가상10 삭제다.</summary>
    public Action<ushort, uint>? Destroy { get; set; }
    /// <summary>현재 가상48 공간 해제다.</summary>
    public Action<ushort, uint>? Unpop { get; set; }
    /// <summary>현재 가상90 위치 등록이다.</summary>
    public Action<ushort, float, float, uint>? Pop { get; set; }
    /// <summary>현재 가상4c 재배치다.</summary>
    public Action<ushort, uint>? Repop { get; set; }
    /// <summary>현재 부모 문맥과 WORD표적의 실제46af80이다.</summary>
    public Func<ushort, ushort, bool>? MayTarget { get; set; }
    /// <summary>현재 폭탄TYPE/flags2의 실제 공장이다.</summary>
    public Func<uint, uint, ushort>? Create { get; set; }
    /// <summary>현재 위치와 생성폭탄 소리의 실제4a9c30이다.</summary>
    public Action<float, float, uint>? Sound { get; set; }
    /// <summary>현재 부모 프레임 글자의 실제개수다.</summary>
    public Func<ushort, int>? RunCount { get; set; }
    /// <summary>같은 이미지의 실제45c9d0 공통제어다.</summary>
    public Action<FlyerProcessFields>? BaseFrame { get; set; }
    /// <summary>같은 이미지의 실제45b760 공통통지다.</summary>
    public Action<FlyerProcessFields, uint, uint, uint>? BaseNotify { get; set; }
    /// <summary>같은 이미지의 실제45b7a0 현재홈 통지다.</summary>
    public Action<FlyerProcessFields>? BaseParentDying { get; set; }
    /// <summary>원문 함수 값만 복사하며 효과는 실행하지 않는다.</summary>
    internal SunFlyerFrameHooks Copy() => (SunFlyerFrameHooks)MemberwiseClone();
}
/// <summary>공통비행의112+24BYTE를 같은 저장소로 쓰는 훨리기그 전용 본체다.</summary>
public sealed class RawSunFlyerFrame
{
    /// <summary>원문outer의 폭탄/낙하시각/다음발사/다음그림/저장위치 오프셋이다.</summary>
    private const int BombOffset = 96, DropTime = 104, NextDrop = 112, NextFrame = 120, SavedX = 128, SavedY = 132;
    /// <summary>보호PE의 장식주기/역수·폭발그림 간격이다.</summary>
    private const double Period = 0.14535599946975708, InversePeriod = 6.8796610832214355, ExplosionDelay = 0.03999999910593033;
    /// <summary>원문 본체위치 복귀float다.</summary>
    private const float Restore = 0.05000000074505806f;
    /// <summary>부모/폭탄/가상효과의 같은 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>실제로더의 현재SHP 물리프레임 참조다.</summary>
    private readonly IReadOnlyList<SquidDisplayShape> _shapes;
    /// <summary>같은번호의 원문vector 값 사본이다.</summary>
    private readonly SunFlyerFrameType[] _types;
    /// <summary>효과 뒤 다시 읽는 실제전역이다.</summary>
    private readonly SunFlyerFrameGlobals _globals;
    /// <summary>실제소비 위치에서 요구하는 함수값 사본이다.</summary>
    private readonly SunFlyerFrameHooks _hooks;
    /// <summary>PATCH188과 실제셰이프/타입을 확인하고 원문vector만 복사한다.</summary>
    public RawSunFlyerFrame(RawSidPool pool, IReadOnlyList<SquidDisplayShape> shapes, IReadOnlyList<SunFlyerFrameType> types, SunFlyerFrameGlobals globals, SunFlyerFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(shapes); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || shapes.Count != 188 || types.Count != 188) throw new ArgumentException("훨리기그 Frame PATCH188 자료 불일치"); Pool = pool; _shapes = shapes; _types = types.ToArray(); _globals = globals.Copy(); _hooks = hooks.Copy();
    }
    /// <summary>선택된 실제 하위만 호출 직전에 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("훨리기그 실제 하위 몸체 미연결");
    /// <summary>원문슬롯의 비정렬DWORD를 읽는다.</summary>
    private static uint RawRead(ReadOnlySpan<byte> raw, int at) => BinaryPrimitives.ReadUInt32LittleEndian(raw[at..]);
    /// <summary>원문슬롯의DWORD만 바꿔 인접필드를 보존한다.</summary>
    private static void RawWrite(Span<byte> raw, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value);
    /// <summary>분리한 두배열의 현재136BYTE에서DWORD만 읽는다.</summary>
    private static uint Read(FlyerProcessFields fields, int at)
    {
        if (at < 0 || at > 132) throw new ArgumentOutOfRangeException(nameof(at), "훨리기그 필드 범위 오류"); uint value = 0;
        // 각바이트가 실제로 속한 저장소를 선택하며 포인터산술을 하지 않는다.
        for (int index = 0; index < 4; index++) { int offset = at + index; value |= (uint)(offset < 112 ? fields.Bytes[offset] : fields.SunTail[offset - 112]) << (8 * index); }
        return value;
    }
    /// <summary>주변padding을 보존하며136BYTE의 선택DWORD만 쓴다.</summary>
    private static void Write(FlyerProcessFields fields, int at, uint value)
    {
        if (at < 0 || at > 132) throw new ArgumentOutOfRangeException(nameof(at), "훨리기그 필드 범위 오류");
        // 두저장소를 이어진 포인터로 취급하지 않고 각바이트를 지정한다.
        for (int index = 0; index < 4; index++) { int offset = at + index; if (offset < 112) fields.Bytes[offset] = (byte)(value >> (8 * index)); else fields.SunTail[offset - 112] = (byte)(value >> (8 * index)); }
    }
    /// <summary>현재 두DWORD의double 저장비트를 읽는다.</summary>
    private static double Time(FlyerProcessFields fields, int at) => BitConverter.UInt64BitsToDouble(Read(fields, at) | ((ulong)Read(fields, at + 4) << 32));
    /// <summary>현재double의 실제 두DWORD만 쓴다.</summary>
    private static void Time(FlyerProcessFields fields, int at, double value) { ulong bits = BitConverter.DoubleToUInt64Bits(value); Write(fields, at, (uint)bits); Write(fields, at + 4, (uint)(bits >> 32)); }
    /// <summary>현재슬롯 위치의binary32 성분이다.</summary>
    private static float Position(ReadOnlySpan<byte> raw, int at) => BitConverter.UInt32BitsToSingle(RawRead(raw, at));
    /// <summary>폭탄의전체DWORD를 실제SID 범위에서만 해석한다.</summary>
    private static ushort Bomb(FlyerProcessFields fields) { uint value = Read(fields, BombOffset); if (value > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(fields), "훨리기그 폭탄 SID 범위 오류"); return (ushort)value; }
    /// <summary>원문idiv 정상입력을 실행하며0/오버플로는 명시 오류다.</summary>
    private static int Remainder(int value, int divisor) { if (divisor == 0 || value == int.MinValue && divisor == -1) throw new ArithmeticException("훨리기그 원본idiv 무효 경로"); return value % divisor; }
    /// <summary>생성자 미정위치는 전용 첫초기화에서만−10000으로 쓴다.</summary>
    public void Initialize(FlyerProcessFields fields)
    {
        Time(fields, DropTime, 0); Write(fields, BombOffset, 0); Write(fields, SavedY, BitConverter.SingleToUInt32Bits(-10000)); Write(fields, SavedX, BitConverter.SingleToUInt32Bits(-10000)); Write(fields, 80, 0); Write(fields, 88, 0); Time(fields, 72, _globals.Now() + 20); Write(fields, 84, 1);
    }
    /// <summary>사건1만 전용발사/정지이며 나머지는 같은 공통통지로 넘긴다.</summary>
    public void Notify(FlyerProcessFields fields, uint message, uint first, uint second)
    {
        if (message != 1) { Need(_hooks.BaseNotify)(fields, message, first, second); return; } if (first == 0) { Write(fields, 80, 0); Time(fields, NextDrop, 0); } else Time(fields, NextDrop, _globals.Now() + 2);
    }
    /// <summary>삭제효과가 현재폭탄을 바꾸더라도 마지막에DWORD0을 다시 쓴다.</summary>
    public void ClearBomb(FlyerProcessFields fields)
    {
        uint value = Read(fields, BombOffset); if (value <= ushort.MaxValue && Need(_hooks.Robust)((ushort)value, true)) Need(_hooks.Destroy)((ushort)value, 0x10); Write(fields, BombOffset, 0);
    }
    /// <summary>폭탄정리 뒤 같은 현재필드로 공통홈 통지를 실행한다.</summary>
    public void ParentDying(FlyerProcessFields fields) { ClearBomb(fields); Need(_hooks.BaseParentDying)(fields); }
    /// <summary>현재 실제SHP 프레임의 첫float 월드폭이며TYPE 발자국과 구별한다.</summary>
    private float Width(ushort parent)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(parent); byte type = raw[10]; if (type >= _shapes.Count) throw new ArgumentOutOfRangeException(nameof(parent), "훨리기그 SHP TYPE 범위 오류"); SquidDisplayShape shape = _shapes[type]; uint frame = RawRead(raw, 36); if (!shape.Loaded || frame >= shape.Frames.Count) throw new ArgumentOutOfRangeException(nameof(parent), "훨리기그 현재 SHP 프레임 오류"); return shape.Frames[(int)frame].CellWidth;
    }
    /// <summary>전용폭탄/부모/타이머의 전체순서 뒤에만 기존 공통Frame을 실행한다.</summary>
    public void Frame(FlyerProcessFields fields)
    {
        if (Read(fields, 84) == 0) Initialize(fields); ushort parent = fields.Parent(); SunFlyerFrameType bombType = _types[_globals.BombType.Value];
        if ((Pool.Slot(parent)[40] & 0x20) != 0) { if (_globals.Boss()) Need(_hooks.Destroy)(parent, 0x200000); return; }
        ushort bomb = Bomb(fields);
        if (bomb != 0 && !_globals.Paused())
        {
            if ((Pool.Slot(bomb)[11] & 4) == 0) Need(_hooks.Unpop)(bomb, 0); int frame = unchecked((int)RawRead(Pool.Slot(bomb), 36));
            if (frame < bombType.FallingFrames)
            {
                ReadOnlySpan<byte> before = Pool.Slot(parent); float x = Position(before, 14), ceiling = (float)((double)Position(before, 18) + 4), elapsed = (float)(_globals.Now() - Time(fields, DropTime));
                float left = (float)((double)x - (double)Width(parent) * .5); double displacement = ((double)elapsed * 9 + 10) * elapsed, candidate = displacement + Position(Pool.Slot(parent), 18); float y = ceiling; if (!(candidate > ceiling)) y = (float)(displacement + Position(Pool.Slot(parent), 18));
                RawWrite(Pool.AllocatedBytes(bomb), 36, unchecked((uint)Remainder(unchecked(frame + 1), bombType.FallingFrames))); Need(_hooks.Pop)(bomb, left, y, 0); if (y >= ceiling) RawWrite(Pool.AllocatedBytes(bomb), 36, unchecked((uint)bombType.ExplosionFirst));
            }
            else
            {
                if (Time(fields, NextFrame) <= _globals.Now())
                {
                    int next = unchecked(frame + 1); RawWrite(Pool.AllocatedBytes(bomb), 36, unchecked((uint)next)); if (next >= bombType.ExplosionEnd) { ClearBomb(fields); return; } Pool.AllocatedBytes(bomb)[35] = 0xed; Time(fields, NextFrame, _globals.Now() + ExplosionDelay);
                }
                Need(_hooks.Repop)(bomb, 0);
            }
            ReadOnlySpan<byte> current = Pool.Slot(parent); float currentX = Position(current, 14), currentY = Position(current, 18); if (currentY > BitConverter.UInt32BitsToSingle(Read(fields, SavedY))) { Need(_hooks.Unpop)(parent, 0); Need(_hooks.Pop)(parent, currentX, (float)((double)currentY - Restore), 0); }
        }
        if (Need(_hooks.MayTarget)(fields.Parent(), (ushort)Read(fields, 12)) && Time(fields, NextDrop) != 0 && Time(fields, NextDrop) <= _globals.Now() && Read(fields, BombOffset) == 0)
        {
            ushort created = Need(_hooks.Create)(_globals.BombType.Value, 2); Span<byte> raw = Pool.AllocatedBytes(created); raw[40] |= 8; RawWrite(raw, 36, 0); if (Read(fields, BombOffset) != 0) Need(_hooks.Assertion)(0x5be); Write(fields, BombOffset, created); Time(fields, DropTime, _globals.Now());
            Need(_hooks.Unpop)(parent, 0); ReadOnlySpan<byte> current = Pool.Slot(parent); Write(fields, SavedX, RawRead(current, 14)); Write(fields, SavedY, RawRead(current, 18)); Need(_hooks.Pop)(parent, Position(current, 14), (float)((double)Position(current, 18) + .4), 0);
            ReadOnlySpan<byte> after = Pool.Slot(parent); float x = Position(after, 14), y = Position(after, 18); uint sound = _types[Pool.Slot(created)[10]].Sound; Need(_hooks.Sound)(x, y, sound); Time(fields, NextDrop, _globals.Now() + 2);
        }
        Need(_hooks.BaseFrame)(fields);
    }
    /// <summary>두실제fmod의 넓은위상과 float저장/반올림을 보존한다.</summary>
    public int Animation(FlyerProcessFields fields)
    {
        int count = Need(_hooks.RunCount)(fields.Parent()); float countFloat = count; double phase = (double)fields.Form() % Period * InversePeriod + _globals.Now(), remainder = phase % Period; float rounded = (float)(((double)countFloat - 1) * remainder * InversePeriod); double value = (double)rounded + .5;
        if (!double.IsFinite(value) || value < int.MinValue || value >= 2147483648.0) throw new ArgumentOutOfRangeException(nameof(fields), "훨리기그 원본 장식프레임 정수화 범위 오류"); return (int)value;
    }
    /// <summary>보호PE00509f3c의float60을double로 반환한다.</summary>
    public static double ReturnDelay() => 60;
}
