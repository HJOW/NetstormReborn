using System.Buffers.Binary;

// RawSurfaceAttack.cpp의 장기 Wind/실제 이름표와 현재 Runtime의 큰 표적·피해 경계다.
namespace Netstorm.Core.Original;

/// <summary>Core가 실제 Client SoundList의 정체성과 같은 Lookup을 빌리는 경계다.</summary>
public interface IRawSurfaceAttackSoundNames
{
    /// <summary>실제 장기 이름표에서 파일명의 원래 토큰을 조회한다.</summary>
    uint Lookup(string name);
}
/// <summary>장기 공격이 선택한 큰 효과 동안 현재 전체 Runtime을 보유한다.</summary>
public sealed class RawSurfaceAttackBindings
{
    /// <summary>현재 부모 문맥의 실제46af80 표적 자격이다.</summary>
    public Func<int, int, bool>? MayTarget { get; set; }
    /// <summary>현재 표적 가상98의 실제 피해다.</summary>
    public Action<int, int, byte, int>? Damage { get; set; }
    /// <summary>실제 전체 Runtime을 정상/예외 복귀까지 보유한다.</summary>
    public Func<object?>? Pin { get; set; }
}
/// <summary>장기 현재 풀/TYPE·소리와 약한 World 후단을 같은 Native 본체에 연결한다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>큰 월드효과만 약하게 빌리며 오래된 Session을 붙잡지 않는다.</summary>
    private WeakReference<RawSurfaceAttackBindings>? _attackRuntime;
    /// <summary>최초 성공 적재에 사용한 실제 이름표 정체성이다.</summary>
    private IRawSurfaceAttackSoundNames? _attackSoundNames;
    /// <summary>같은 현재188TYPE의 activeSound 토큰이다.</summary>
    private uint[]? _activeSounds;
    /// <summary>현재 실제 위치 단발 소리 소비자다.</summary>
    private Action<float, float, uint>? _attackSound;
    /// <summary>World 교체 뒤에도 같은 물리/장부를 사용하는 장기 Wind 본체다.</summary>
    private RawWindFlyer? _windFlyer;
    /// <summary>선택된 현재 함수 누락은 앞선 효과 뒤 명시 실패한다.</summary>
    private static T NeedAttack<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("장기 공격의 실제 선택 하위 미연결");
    /// <summary>후단 대여만 등록하며 순수 상태/본체는 초기화하지 않는다.</summary>
    public void BindAttackRuntime(RawSurfaceAttackBindings runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime); if (!UsesNativeTransmissionDevices() || _attackRuntime is not null && _attackRuntime.TryGetTarget(out _)) throw new ArgumentException("장기 공격의 실제 후단 대여 중복/누락", nameof(runtime)); _attackRuntime = new(runtime);
    }
    /// <summary>같은 자기 대여만 반납하고 다른 World와 장기 본체는 보존한다.</summary>
    public void ReleaseAttackRuntime(RawSurfaceAttackBindings runtime)
    {
        if (_attackRuntime is null || !_attackRuntime.TryGetTarget(out var current) || !ReferenceEquals(current, runtime)) throw new ArgumentException("장기 공격의 같은 실제 후단 반납 필요", nameof(runtime)); _attackRuntime = null;
    }
    /// <summary>선택된 큰 본문만 실제 전체 Runtime과 묶음을 복귀까지 보유한다.</summary>
    private TResult AttackCall<TResult>(Func<RawSurfaceAttackBindings, TResult> call)
    {
        var current = _attackRuntime is not null && _attackRuntime.TryGetTarget(out var selected) ? selected : throw new InvalidOperationException("장기 공격의 실제 현재 Runtime 미연결"); object owner = NeedAttack(current.Pin)() ?? throw new InvalidOperationException("장기 공격의 실제 전체 owner 반납");
        try { return call(current); }
        // 원문 weak.lock의 같은 묶음을 실제 pin 반납이 끝날 때까지 유지한다.
        finally { try { RawRuntimePin.Release(owner); } finally { GC.KeepAlive(current); } }
    }
    /// <summary>실제 같은 이름표만 허용하고 재결합으로 현재 토큰을 초기화하지 않는다.</summary>
    public void BindAttackSound(IRawSurfaceAttackSoundNames names, Action<float, float, uint> sound)
    {
        ArgumentNullException.ThrowIfNull(names); ArgumentNullException.ThrowIfNull(sound); if (!UsesNativeTransmissionDevices() || Source() is not IRawSurfaceSpellAssetSource source || _attackSoundNames is not null && !ReferenceEquals(_attackSoundNames, names)) throw new ArgumentException("장기 공격 소리의 실제 이름표/장치 불일치");
        if (_attackSoundNames is null)
        {
            uint[] tokens = new uint[Types.Count]; IReadOnlyList<RiftTypeDefinition> definitions = source.Definitions;
            // 실제 적재 block+70의 이름만 같은 표에서 읽고 재생/게임 난수는 소비하지 않는다.
            for (int block = 0; block < definitions.Count; block++) { string? name = definitions[block].String("activeSound"); tokens[70 + block] = string.IsNullOrEmpty(name) ? 0 : names.Lookup(name); }
            _activeSounds = tokens; _attackSoundNames = names;
        }
        _attackSound = sound;
    }
    /// <summary>현재 토큰 변경도 같은 Wind 본체가 즉시 읽는 장기188DWORD다.</summary>
    public uint[] ActiveSounds() => _attackSoundNames is not null && _activeSounds is { Length: 188 } sounds ? sounds : throw new InvalidOperationException("장기 공격 소리의 실제 TYPE 토큰 미연결");
    /// <summary>현재 source TYPE의 실제48/1b0/1b4를 선택 지점에서 다시 읽는다.</summary>
    public float AttackDamageRate(int source, int target)
    {
        if (Types[Pool.Slot(source)[10]].UseAirDamage != 0 && (Types[Pool.Slot(target)[10]].Flags2 & 0x120000) != 0) return Types[Pool.Slot(source)[10]].AirDamagePerSecond; return Types[Pool.Slot(source)[10]].DamagePerSecond;
    }
    /// <summary>정기/초기화/그림이 같은 장기 풀·시각·권한·음향 장부를 사용한다.</summary>
    public RawWindFlyer WindFlyer()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("더스트 데빌의 장기 Native 장치 미연결");
        if (_windFlyer is null)
        {
            RawSoundProcessState sound = SoundState();
            var hooks = new WindFlyerHooks
            {
                RunCount = sid => { ReadOnlySpan<byte> raw = Pool.Slot(sid); int current = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]); RiftTypeFrames table = Frames[raw[10]]; if (current < 0 || current >= table.Codes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "더스트 데빌 현재 글자 프레임 범위"); return table.Run(table.Codes[current].Side).Count; },
                Assertion = line => { if (line is not (0xa4 or 0x19e)) throw new InvalidOperationException("더스트 데빌 다른 원문 진단"); AssertDisplay(line == 0xa4 ? "parent->getHead() != 0" : "period == WIND_FLYER_ATTACK_TIME", line == 0xa4 ? @"\Ns\O\Baseprocess.cpp" : @"\Ns\O\Flyer.cpp", line); },
                Damageable = (sid, ev, count, payload) => ResourceDamageableRegular(sid, ev, count, payload), Destroy = (sid, flags) => DestroyAsset(sid, flags), Sound = (x, y, token) => NeedAttack(_attackSound)(x, y, token),
                MayTarget = (source, target) => AttackCall(current => NeedAttack(current.MayTarget)(source, target)), DamageRate = (source, target) => AttackDamageRate(source, target),
                Damage = (target, amount, owner, source) => AttackCall(current => { NeedAttack(current.Damage)(target, amount, owner, source); return 0; }), Weaken = sid => DamageablePost().Weaken(sid),
            };
            _windFlyer = new(Pool, Hash, Types, sound.TypeFrames.AsMemory(0, Types.Count), ActiveSounds(), () => Processes().State().Now, () => Authority().Boss, () => sound.Frame, hooks);
        }
        return _windFlyer;
    }
}
