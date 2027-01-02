using System.Buffers.Binary;

// RawFlyerFrame.cpp의 현재 읽기·float 저장·부분 효과와 가상 호출 순서를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>공통 비행 제어와 맨 오 워 수명·프레임의 원문 본체다.</summary>
public sealed class RawFlyerFrame
{
    /// <summary>원문 outer의 dirty/홈/표적/속도/반경 오프셋이다.</summary>
    private const int Dirty = 8, Home = 10, TargetOffset = 12, Speed = 16, Radius = 20;
    /// <summary>같은 이미지의 시각·공격·초기화·착륙·애니메이션·수명 오프셋이다.</summary>
    private const int Last = 32, Return = 40, Search = 64, InitialDelay = 72, Attack = 80, Initialized = 84, Landing = 88, Animation = 96, Lifetime = 104;
    /// <summary>00509c58의 실제 binary64이며0.1로 줄이지 않는다.</summary>
    private const double RainDelay = 0.10000000149011612;
    /// <summary>같은 현재 부모·홈·그림자 저장소다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>원문 vector처럼 복사한 불변 발자국 표다.</summary>
    private readonly OriginalTypeRecord[] _types;
    /// <summary>같은 번호의 사거리·소리 값 사본이다.</summary>
    private readonly FlyerFrameType[] _details;
    /// <summary>TYPE별 같은 프레임 재생을 억제하는 공유 장부다.</summary>
    private readonly Memory<uint> _soundFrames;
    /// <summary>각 효과 뒤 다시 읽는 같은 전역 owner다.</summary>
    private readonly FlyerFrameGlobals _globals;
    /// <summary>선택 위치에서만 요구하는 함수 값 사본이다.</summary>
    private readonly FlyerFrameHooks _hooks;
    /// <summary>PATCH188 자료와 같은 장부만 빌리고 원문의 두 vector를 복사한다.</summary>
    public RawFlyerFrame(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<FlyerFrameType> details, Memory<uint> soundFrames, FlyerFrameGlobals globals, FlyerFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(details); ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || details.Count != 188 || soundFrames.Length != 188) throw new ArgumentException("비행 Frame의 PATCH188 자료/장부 필요");
        Pool = pool; _types = types.Select(type => type.Clone()).ToArray(); _details = details.ToArray(); _soundFrames = soundFrames; _globals = globals.Copy(); _hooks = hooks.Copy();
    }
    /// <summary>선택된 하위 누락은 앞선 원문 쓰기를 유지하고 명시 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("비행 Frame 실제 하위 몸체 미연결");
    /// <summary>비정렬 원문 WORD/DWORD를 필요한 폭만 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int at, int width = 4) => width == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(raw[at..]) : BinaryPrimitives.ReadUInt32LittleEndian(raw[at..]);
    /// <summary>padding을 보존하고 원문의 WORD/DWORD만 쓴다.</summary>
    private static void Put(Span<byte> raw, int at, uint value, int width = 4) { if (width == 2) BinaryPrimitives.WriteUInt16LittleEndian(raw[at..], (ushort)value); else BinaryPrimitives.WriteUInt32LittleEndian(raw[at..], value); }
    /// <summary>같은 원문 double 필드의 저장 비트를 읽는다.</summary>
    private static double Time(FlyerProcessFields fields, int at) => BinaryPrimitives.ReadDoubleLittleEndian(fields.Bytes.AsSpan(at));
    /// <summary>다른 dirty를 더하지 않고 같은 double만 쓴다.</summary>
    private static void Time(FlyerProcessFields fields, int at, double value) => BinaryPrimitives.WriteDoubleLittleEndian(fields.Bytes.AsSpan(at), value);
    /// <summary>원문 float 저장 비트를 해석한다.</summary>
    private static float Float(ReadOnlySpan<byte> raw, int at) => BinaryPrimitives.ReadSingleLittleEndian(raw[at..]);
    /// <summary>현재 Pop 좌표의 두float snapshot이다.</summary>
    private static (float X, float Y) Position(ReadOnlySpan<byte> raw) => (Float(raw, 14), Float(raw, 18));
    /// <summary>현재 표적 WORD를 읽는다.</summary>
    private static ushort Target(FlyerProcessFields fields) => (ushort)Read(fields.Bytes, TargetOffset, 2);
    /// <summary>0/256 경계를 제외하며 NaN도 원문 비교로 거부한다.</summary>
    private static bool Valid((float X, float Y) p) => p.X > 0 && p.Y > 0 && p.X < 256 && p.Y < 256;
    /// <summary>원문 비교 순서대로 각 축을1..255에 제한한다.</summary>
    private static float Clamp(float value) { value = value >= 1 ? value : 1; return value > 255 ? 255 : value; }
    /// <summary>float delta와 구별하는 double 차·곱·합·제곱근이다.</summary>
    private static double Distance((float X, float Y) a, (float X, float Y) b) { double x = (double)a.X - b.X, y = (double)a.Y - b.Y; return Math.Sqrt(x * x + y * y); }
    /// <summary>원문 CRT의 정상 float 좌표를0방향 절삭한다.</summary>
    private static int Truncate(float value) { if (!float.IsFinite(value) || value < -2147483648.0f || value >= 2147483648.0f) throw new ArgumentOutOfRangeException(nameof(value), "비행 좌표 ftol 정상 범위 오류"); return (int)value; }
    /// <summary>원문의 기본/맨 오 워 초기화 쓰기 순서다.</summary>
    public void Initialize(FlyerProcessFields fields, bool rain)
    {
        if (rain) Time(fields, Lifetime, _globals.Now() + 60.0); Put(fields.Bytes, Attack, 0); Put(fields.Bytes, Landing, 0);
        double ready = _globals.Now() + 20.0; Put(fields.Bytes, Initialized, 1); Time(fields, InitialDelay, ready);
    }
    /// <summary>맨 오 워 수명은 server와 별개의 현재 boss만 검사한다.</summary>
    public void Frame(FlyerProcessFields fields)
    {
        if (Read(fields.Bytes, 0) == 0x509f60)
        {
            if (Read(fields.Bytes, Initialized) == 0) Initialize(fields, true);
            if (_globals.Boss() && ((Pool.Slot(fields.Parent())[40] & 0x20) != 0 || Time(fields, Lifetime) <= _globals.Now())) { Need(_hooks.Destroy)(fields.Parent(), 0x200000); return; }
        }
        BaseFrame(fields);
    }
    /// <summary>현재 부모TYPE의 불변 발자국으로 실제004adea0 중심을 읽는다.</summary>
    private (float X, float Y) Center(ushort sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid); OriginalTypeRecord type = _types[raw[10]]; return ((float)((double)Float(raw, 14) - type.FootX * .5), (float)((double)Float(raw, 18) - type.FootY * .5));
    }
    /// <summary>의존 해제의 재진입 뒤 현재 dirty·표적WORD를 쓰고 통지/전송한다.</summary>
    public void ClearTarget(FlyerProcessFields fields)
    {
        if (!_globals.Boss()) Need(_hooks.Assertion)(0x2ac); ushort target = Target(fields); if (target == 0) return;
        Need(_hooks.RemoveDepend)(fields.Form(), target); fields.Bytes[Dirty] |= 4; Put(fields.Bytes, TargetOffset, 0, 2); Notify(fields, 1, 0, 0); Need(_hooks.RefreshForm)(fields);
    }
    /// <summary>정확한 훨리기그 표는 전용 통지로 보내고 나머지는 공통45b760이다.</summary>
    public void Notify(FlyerProcessFields fields, uint message, uint first, uint second)
    {
        if (Read(fields.Bytes, 0) == 0x509f24) { Need(_hooks.SunNotify)(fields, message, first, second); return; } BaseNotify(fields, message, first, second);
    }
    /// <summary>사건2/server에서만 현재 표적을 해제하며 사건1은 원문 빈 몸체다.</summary>
    public void BaseNotify(FlyerProcessFields fields, uint message, uint first, uint second)
    {
        if (message != 2 || !_globals.Server()) return; if (second != Target(fields)) Need(_hooks.Assertion)(0x2ba); ClearTarget(fields);
    }
    /// <summary>더스트 데빌과0/ffff·범위 밖/죽은 홈은 생략하고 현재 살아 있는 홈만 통지한다.</summary>
    public void ParentDying(FlyerProcessFields fields)
    {
        if (Pool.Slot(fields.Parent())[10] == _globals.WindType.Value) return; ushort home = fields.Home(); if (home == 0 || home == ushort.MaxValue || home >= Pool.Capacity) return;
        if ((Pool.Slot(home)[11] & 3) == 0) Need(_hooks.HomeNotice)(home, 0, 0);
    }
    /// <summary>RawCheckingDiagnostics.h의004ad730이며 dead 종속은 허용한다.</summary>
    public bool CheckForms(ushort parent)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(parent); if (raw[10] <= 69 || (raw[11] & 5) != 0) return false; uint next = Read(raw, 6, 2); int guard = 0;
        // 실제 현재 next를 소비하며 free/void·자산 종속과 순환만 거부한다.
        while (next != 0)
        {
            if (next >= Pool.Capacity || ++guard > Pool.Capacity) throw new InvalidOperationException("checkForms 실제 물리 범위 밖/순환 체인");
            ReadOnlySpan<byte> child = Pool.Slot((int)next); if ((child[11] & 5) != 0 || child[10] > 69) return false; next = Read(child, 4, 2);
        }
        return true;
    }
    /// <summary>이동 분기에서 선택한 홈 snapshot으로 착륙/재생산하며 종료 뒤false다.</summary>
    private bool ReturnHome(FlyerProcessFields fields, ushort parent, ushort home)
    {
        if (Read(Pool.Slot(home), 12, 2) != fields.Parent()) { Need(_hooks.Finish)(fields); return false; }
        SunAviaryProcessFields sun = Need(_hooks.SunProcess)(home, _globals.SunAviaryProcess.Value);
        if (Read(fields.Bytes, Landing) == 0)
        {
            Put(fields.Bytes, Landing, 1); sun.Bytes[8] |= 4; Put(sun.Bytes, 24, 9); Need(_hooks.RefreshSun)(sun);
            Need(_hooks.Unpop)(home, 0); Put(Pool.AllocatedBytes(home), 36, 27); Need(_hooks.Repop)(home, 0); return true;
        }
        if (sun.Stage() == 9) return true;
        Need(_hooks.RemoveDepend)(fields.Form(), Target(fields)); fields.Bytes[Dirty] |= 4; Put(fields.Bytes, TargetOffset, 0, 2);
        double delay = Need(_hooks.ReturnDelay)(fields); Time(fields, Return, delay + _globals.Now()); Need(_hooks.RefreshForm)(fields); Need(_hooks.Command)(parent, 2); Put(fields.Bytes, Landing, 0); return true;
    }
    /// <summary>원문의 초기화·진단·표적·이동·프레임·서버 후반을 같은 순서로 실행한다.</summary>
    public void BaseFrame(FlyerProcessFields fields)
    {
        if (Read(fields.Bytes, Initialized) == 0) { if (Read(fields.Bytes, 0) == 0x509f24) Need(_hooks.SunInitialize)(fields); else Initialize(fields, Read(fields.Bytes, 0) == 0x509f60); }
        if ((Pool.Slot(fields.Parent())[11] & 2) != 0) return; if ((Pool.Slot(fields.Parent())[11] & 1) != 0) return;
        if (_globals.Checking.IsEnabled && !Need(_hooks.Robust)(fields)) Need(_hooks.Assertion)(0x42c);
        if (fields.Home() != 0 && !Need(_hooks.SidRobust)(fields.Home(), false)) Need(_hooks.Assertion)(0x431);
        ushort parent = fields.Parent(); if (!Need(_hooks.SidRobust)(parent, true)) Need(_hooks.Assertion)(0x434); ReadOnlySpan<byte> raw = Pool.Slot(parent);
        if ((raw[40] & 1) != 0) return; if ((raw[40] & 0x20) != 0) { if (_globals.Boss()) Need(_hooks.Destroy)(parent, 0x200000); return; }
        var position = Position(raw); double elapsed = _globals.Now() - Time(fields, Last); float storedElapsed = (float)elapsed;
        if (elapsed > 0)
        {
            if (!Valid(position)) Need(_hooks.Assertion)(0x447);
            if (_globals.Server() && Time(fields, Return) != 0 && Time(fields, Return) <= _globals.Now())
            {
                if (Pool.Slot(fields.Parent())[10] != _globals.SunType.Value) Need(_hooks.Assertion)(0x44b);
                if (Target(fields) != 0) Need(_hooks.RemoveDepend)(fields.Form(), Target(fields));
                ushort home = fields.Home(); if (home == 0 || home >= Pool.Capacity || (Pool.Slot(home)[11] & 1) != 0 || Read(Pool.Slot(home), 12, 2) != Read(fields.Bytes, 56)) { Need(_hooks.Finish)(fields); return; }
                fields.Bytes[Dirty] |= 4; Put(fields.Bytes, TargetOffset, home, 2); Need(_hooks.AddDepend)(Target(fields), fields.Form()); Time(fields, Return, 0); Need(_hooks.RefreshForm)(fields); Need(_hooks.Command)(parent, 3);
            }
            ushort target = Target(fields);
            if (target == 0 || (Pool.Slot(target)[11] & 1) != 0) position = Position(Pool.Slot(parent));
            else
            {
                var destination = Center(target); bool different = target != fields.Home();
                if (!different && Pool.Slot(fields.Parent())[10] != _globals.SunType.Value) Need(_hooks.Assertion)(0x46f);
                var offset = Need(_hooks.Offset)(parent, !different); destination = ((float)((double)destination.X + offset.X), (float)((double)destination.Y + offset.Y));
                var orbit = Need(_hooks.Scatter)(Target(fields), fields.Parent()); destination = ((float)((double)destination.X + orbit.X), (float)((double)destination.Y + orbit.Y));
                destination = (Clamp(destination.X), Clamp(destination.Y)); if (!Valid(destination)) Need(_hooks.Assertion)(0x487);
                var delta = ((float)((double)destination.X - position.X), (float)((double)destination.Y - position.Y));
                double distance = Distance(destination, position), minimum = 0.00009999999747378752f; if (distance < minimum) distance = minimum;
                double candidate = ((double)Float(fields.Bytes, Speed) / distance) * storedElapsed, ratio = candidate < 1.0 ? candidate : 1.0;
                position = ((float)(ratio * delta.Item1 + position.X), (float)(ratio * delta.Item2 + position.Y));
                if (distance >= Float(fields.Bytes, Radius))
                {
                    Need(_hooks.RefreshTime)(parent);
                    if (Read(fields.Bytes, Attack) != 0) { Notify(fields, 1, 0, 0); Put(fields.Bytes, Attack, 0); if (Pool.Slot(parent)[10] == _globals.RainType.Value) Need(_hooks.RemoveSound)(parent, _globals.SoundProcess.Value); }
                }
                else if (different)
                {
                    if (Read(fields.Bytes, Attack) == 0) { Need(_hooks.RefreshTime)(parent); Put(fields.Bytes, Attack, 1); Notify(fields, 1, 1, 0); }
                    else if (Pool.Slot(parent)[10] != _globals.WindType.Value) Need(_hooks.Hit)(parent, Target(fields));
                }
                else if (distance < 1.0 && _globals.Server() && !ReturnHome(fields, parent, target)) return;
            }
        }
        int frame = Read(fields.Bytes, 0) == 0x509f60 ? RainFrame(fields) : Need(_hooks.OtherFrame)(fields);
        if (Valid(position))
        {
            ReadOnlySpan<byte> current = Pool.Slot(parent);
            if (position != Position(current) || unchecked((uint)frame) != Read(current, 36))
            {
                var old = Position(current); Need(_hooks.Unpop)(parent, 0); Put(Pool.AllocatedBytes(parent), 36, unchecked((uint)frame)); Need(_hooks.Pop)(parent, position.X, position.Y, 0x40);
                if (Truncate(old.X) != Truncate(position.X) || Truncate(old.Y) != Truncate(position.Y)) Need(_hooks.MovedCell)(parent);
            }
        }
        fields.Bytes[Dirty] |= 0x40; Time(fields, Last, _globals.Now()); if (!_globals.Server()) return;
        if (Target(fields) != 0)
        {
            ushort current = fields.Parent(); if (!Need(_hooks.CheckForms)(current)) Need(_hooks.Assertion)(0x4f3);
            float range = _details[Pool.Slot(current)[10]].Range; double scale = _hooks.Scale?.Invoke(current) ?? 1; if (scale != 1) range = (float)(range * scale); ushort target = Target(fields); bool keep = Need(_hooks.MayTarget)(fields.Parent(), Target(fields));
            if (keep) { int count = Need(_hooks.CloserCount)(Target(fields), fields.Parent()); keep = count < Need(_hooks.Capacity)(Target(fields)); }
            if (keep || Target(fields) == fields.Home())
            {
                var center = Center(target); ReadOnlySpan<byte> source = Pool.Slot(current); float dx = (float)((double)center.X - unchecked((int)Read(source, 42))), dy = (float)((double)center.Y - unchecked((int)Read(source, 46)));
                double distance = Math.Sqrt((double)dx * dx + (double)dy * dy); if (!(distance < range)) ClearTarget(fields);
            }
            else ClearTarget(fields);
            if (Target(fields) != 0) return;
        }
        if (Time(fields, Search) <= _globals.Now())
        {
            Need(_hooks.FindTarget)(fields);
            if (Target(fields) != 0) { Need(_hooks.AddDepend)(Target(fields), fields.Form()); Need(_hooks.RefreshForm)(fields); return; }
            Time(fields, Search, _globals.Now() + 5.0);
        }
    }
    /// <summary>frame6·표적·공격이 모두 맞을 때 발사하고 현재 TYPE별 같은tick 소리를 억제한다.</summary>
    public int RainFrame(FlyerProcessFields fields)
    {
        if (!(_globals.Now() >= Time(fields, Animation))) return unchecked((int)Read(Pool.Slot(fields.Parent()), 36));
        Time(fields, Animation, _globals.Now() + RainDelay); ushort parent = fields.Parent();
        if (Read(Pool.Slot(parent), 36) == 6 && Target(fields) != 0 && Read(fields.Bytes, Attack) != 0)
        {
            Need(_hooks.Launch)(fields.Parent(), Target(fields), 0); byte type = Pool.Slot(parent)[10];
            if (_soundFrames.Span[type] != _globals.Frame()) { _soundFrames.Span[Pool.Slot(parent)[10]] = _globals.Frame(); var position = Position(Pool.Slot(parent)); Need(_hooks.Sound)(position.X, position.Y, _details[Pool.Slot(parent)[10]].Sound); }
        }
        int frame = unchecked((int)Read(Pool.Slot(fields.Parent()), 36)), count = Need(_hooks.RunCount)(fields.Parent());
        if (count == 0) throw new DivideByZeroException("원본 비행 프레임 signed 나머지0"); int next = unchecked(frame + 1); if (next == int.MinValue && count == -1) throw new OverflowException("원본 비행 idiv 오버플로"); return next % count;
    }
}
