using System.Buffers.Binary;
using Netstorm.Core.Simulation;

// 실제 충돌 anim160의 생성·프레임·종료와 두 판본 억제/Kernel 한도를 보존한다.
namespace Netstorm.Core.Original;

/// <summary>같은 로그인 종료 double과 원문 추가 억제 DWORD를 읽는 시각 효과 상태다.</summary>
public sealed class GunImpactState
{
    /// <summary>독립 호출에서만 소유하는 원문005c85f0/CD00564db8 값이다.</summary>
    public double SuppressedTime { get; set; }
    /// <summary>원문005c89b8/CD005178d4의 추가 억제 DWORD다.</summary>
    public uint Suppressed { get; set; }
    /// <summary>양쪽 판본의 실제 anim 자산 번호다.</summary>
    public uint AnimationType { get; init; } = 160;
    /// <summary>실제 로그인/State와 공유하는 같은 장기 double owner다.</summary>
    public DoubleBox? SharedSuppressedTime { get; init; }
    /// <summary>실제 현재 억제 double을 읽고 쓰며 독립 fallback은 그대로 보존한다.</summary>
    public double CurrentSuppressedTime
    {
        get => SharedSuppressedTime?.Value ?? SuppressedTime;
        set { if (SharedSuppressedTime is { } owner) owner.Value = value; else SuppressedTime = value; }
    }
}

/// <summary>같은 실제 공장·공간·Host·삭제·주변 Dude 반응 장치다.</summary>
public sealed record GunImpactHooks
{
    /// <summary>같은 Kernel의 현재 프로세스 수다.</summary>
    public Func<int>? ProcessCount { get; init; }
    /// <summary>실제 Factory.Create(anim160,2)다.</summary>
    public Func<uint, uint, int>? Create { get; init; }
    /// <summary>같은 객체의 실제 가상 Pop이다.</summary>
    public Action<int, float, float, uint>? Pop { get; init; }
    /// <summary>payload 간격과 flags50으로 실제 Regular를 생성/부착한다.</summary>
    public Action<int, uint, float>? Regular { get; init; }
    /// <summary>끝난 anim의 실제 가상 Destroy(0)다.</summary>
    public Action<int, uint>? Destroy { get; init; }
    /// <summary>00451470/CD004e8e70의 현재 주변 Dude 반응이다.</summary>
    public Action<float, float>? NotifyDudes { get; init; }
}

/// <summary>cpppj RawGunImpact의 실제 producer·ground·anim Handle 몸체다.</summary>
public sealed class RawGunImpact
{
    /// <summary>프레임/공장/Host가 공유하는 현재 SID 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>실제 A..P 첫 프레임과 개수의 현재 Run 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>같은 표시·해시·Pop/Unpop의 실제 프레임 지정기다.</summary>
    private readonly SquidFrame _setter;
    /// <summary>지면 효과의 난수100을 소비하는 같은 게임 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>현재 억제 owner와 실제 anim 타입이다.</summary>
    private readonly GunImpactState _state;
    /// <summary>연결 시의 실제 함수 값 사본이다.</summary>
    private readonly GunImpactHooks _hooks;

    /// <summary>같은 풀과 판본 Run 수·실제 anim 번호를 확인하고 장치를 실행하지 않는다.</summary>
    public RawGunImpact(RawSidPool pool, IReadOnlyList<RiftTypeFrames> frames, SquidFrame setter, GameRandom random, GunImpactState state, GunImpactHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(setter);
        ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(pool, setter.Pool) || frames.Count != (pool.Edition == OriginalEdition.Patch1078 ? 188 : 171) || state.AnimationType != 160)
            throw new ArgumentException("충돌 효과 실제 풀/프레임/anim 타입 오류");
        Pool = pool; _frames = frames; _setter = setter; _random = random; _state = state; _hooks = hooks with { };
    }

    /// <summary>0041d0d0/CD0043f950의1..255 제한이다. PATCH NaN 보존/CD NaN255를 구별한다.</summary>
    public static (float X, float Y) Clamp(float x, float y, OriginalEdition edition = OriginalEdition.Patch1078)
    {
        float a = x < 1f ? 1f : x, b = y < 1f ? 1f : y; bool patch = edition == OriginalEdition.Patch1078;
        if (patch ? a > 255f : !(a <= 255f)) a = 255f;
        if (patch ? b > 255f : !(b <= 255f)) b = 255f;
        return (a, b);
    }
    /// <summary>도달한 현재 타입의 실제 글자 Run을 범위 검사 후 읽는다.</summary>
    private static RiftTypeFrames.LetterRun Run(IReadOnlyList<RiftTypeFrames> frames, uint type, uint ev)
    {
        if (type >= frames.Count || ev >= 16) throw new ArgumentOutOfRangeException(nameof(type), "충돌 효과 실제 글자 구간 오류");
        return frames[(int)type].Run((byte)('A' + ev));
    }

    /// <summary>0045a750/CD0047c8a0의 억제/한도→Clamp→생성→첫 frame→Pop→Regular 순서다.</summary>
    public void Visual(float x, float y, uint variant, float interval)
    {
        if (_state.CurrentSuppressedTime != 0 || _state.Suppressed != 0) return;
        int count = (_hooks.ProcessCount ?? throw new InvalidOperationException("충돌 효과 실제 Kernel 개수 조회 누락"))();
        bool patch = Pool.Edition == OriginalEdition.Patch1078; if (count >= (patch ? 30001 : 3001)) return;
        var run = Run(_frames, _state.AnimationType, variant);
        if (_hooks.Create is null || _hooks.Pop is null || _hooks.Regular is null) throw new InvalidOperationException("충돌 효과 실제 생성/Pop/Regular 누락");
        var position = Clamp(x, y, Pool.Edition); int sid = _hooks.Create(_state.AnimationType, 2);
        if (!Handles(sid) || Pool.Slot(sid)[10] != _state.AnimationType) throw new InvalidOperationException("충돌 효과 Factory 실제 anim 생성 오류");
        Span<byte> raw = Pool.AllocatedBytes(sid); if (patch) BinaryPrimitives.WriteInt32LittleEndian(raw[36..], run.First); else raw[34] = unchecked((byte)run.First);
        _hooks.Pop(sid, position.X, position.Y, 0); _hooks.Regular(sid, variant, interval);
    }

    /// <summary>00470ac0/CD00455b40의 Clamp→Dude 반응→난수100→D효과0.02 순서다.</summary>
    public void Ground(float x, float y)
    {
        var notify = _hooks.NotifyDudes ?? throw new InvalidOperationException("충돌 효과 실제 주변 Dude 반응 미복원");
        var position = Clamp(x, y, Pool.Edition); notify(position.X, position.Y); _random.Next(100); Visual(position.X, position.Y, 3, .02f);
    }
    /// <summary>현재 raw 가상 표가 실제 anim일 때만 본문으로 진입한다.</summary>
    public float Handle(int sid, uint ev, uint count, float payload)
    {
        if (!Handles(sid)) throw new ArgumentException("충돌 효과 실제 anim Handle 가상 표 오류", nameof(sid));
        return HandleIn(Pool, _frames, _setter, _hooks.Destroy, sid, ev, count, payload);
    }
    /// <summary>0045a6e0/CD0047c810의 signed count 프레임 지정 또는 현재 가상 삭제/반환-1이다.</summary>
    public static float HandleIn(RawSidPool pool, IReadOnlyList<RiftTypeFrames> frames, SquidFrame setter, Action<int, uint>? destroy, int sid, uint ev, uint count, float payload)
    {
        var run = Run(frames, pool.Slot(sid)[10], ev); int index = unchecked((int)count);
        if (index >= 0 && index < run.Count) { setter.Set(sid, unchecked((int)((uint)run.First + count)), 0); return payload; }
        var current = destroy ?? throw new InvalidOperationException("충돌 효과 실제 anim 종료 삭제 누락"); current(sid, 0); return -1f;
    }
    /// <summary>호스트 포인터로 역참조하지 않고 실제 가상 표 DWORD만 판별한다.</summary>
    public bool Handles(int sid) => sid > 0 && sid < Pool.Capacity
        && BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) == (Pool.Edition == OriginalEdition.Patch1078 ? 0x00509758u : 0x00503b30u);
    /// <summary>현재 anim만 분배하고 나머지는 호출자가 빌린 실제 기존 처리기에 맡긴다.</summary>
    public RegularHandler Handler(RegularHandler? fallback = null) => (sid, ev, count, payload) => Handles(sid) ? Handle(sid, ev, count, payload)
        : (fallback ?? throw new InvalidOperationException("충돌 효과 외 실제 Handle 미연결"))(sid, ev, count, payload);

    /// <summary>같은 풀/판본의 실제 Factory/Kernel/ProcessHost를 재사용하는 어댑터다.</summary>
    public static GunImpactHooks MakeRuntimeHooks(RawSidPool pool, RawSquidFactory factory, Kernel kernel, SquidProcessHost host, GunImpactHooks hooks)
    {
        if (!ReferenceEquals(pool, factory.Pool) || !ReferenceEquals(pool, host.Pool())
            || kernel.Capacity() != (pool.Edition == OriginalEdition.Patch1078 ? KernelShape.ProcessCapacity : KernelShape.CdProcessCapacity))
            throw new ArgumentException("충돌 효과 실제 Factory/Host/Kernel 판본 오류");
        return hooks with
        {
            ProcessCount = kernel.Size, Create = (type, flags) => factory.Create(type, (SidAllocation)flags),
            Regular = (sid, ev, payload) => { if (host.AddRegular(sid, ev, payload, 0x50) is null) throw new InvalidOperationException("충돌 효과 실제 Regular 부착 실패"); },
        };
    }
    /// <summary>현재 미사일의 barrier/일반 표적 효과만 같은 실제 충돌 본체로 바꾼다.</summary>
    public static MissileHooks MakeMissileHooks(RawGunImpact impact, MissileHooks hooks)
    {
        var current = hooks.Copy(); current.Impact = impact.Visual; current.HitEffect = impact.Ground; return current;
    }
}
