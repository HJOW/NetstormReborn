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
    /// <summary>아크 스파이어의 실제 빔·위치 음향 생성이다.</summary>
    public Action<int, int>? Beam { get; set; }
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
    /// <summary>같은 현재 TYPE·동맹·지면·공간 장치를 공유하는 장기 아크 스파이어 본체다.</summary>
    private RawArcSpire? _arcSpire;
    /// <summary>Player 소유의 고정 81칸 동맹 표 참조다. 2.222에서 추가했다.</summary>
    private uint[]? _arcSpireAlliances;
    /// <summary>선택된 현재 함수 누락은 앞선 효과 뒤 명시 실패한다.</summary>
    private static T NeedAttack<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("장기 공격의 실제 선택 하위 미연결");
    /// <summary>아크 스파이어가 읽는 고정 81칸 동맹 표를 첫 조회 전에 한 번 연결한다.</summary>
    /// <param name="alliances">같은 실제 Player 소유의 길이 81 동맹 배열이다.</param>
    /// <remarks>2026-12-17 2.222에서 아크 스파이어 정기·빔 제품 결선용으로 추가했다. 근거는 cpppj RawSurfaceAttack.cpp ArcSpire가 PlayerRecords 동맹 표를 빌리는 계약이다.</remarks>
    public void BindArcSpireAlliances(uint[] alliances)
    {
        ArgumentNullException.ThrowIfNull(alliances);
        // Native 최초 대여 전에만 실제 Player 동맹 배열을 보관한다.
        if (!UsesNativeTransmissionDevices() || _borrowed || _arcSpire is not null || _arcSpireAlliances is not null || alliances.Length != 81)
            throw new ArgumentException("아크 스파이어의 실제 Native 동맹 표 계약", nameof(alliances));
        _arcSpireAlliances = alliances;
    }
    /// <summary>현재 좌표의 typed 점을 같은 일반 finder로 찾는다.</summary>
    private Sid FindTypeAtForArcSpire(float x, float y, uint type)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(x), "아크 스파이어 typed 조회 비유한 좌표");
        if (type >= (uint)Types.Count) throw new ArgumentOutOfRangeException(nameof(type), "아크 스파이어 typed 조회 TYPE 범위 오류");
        if (x < -2147483648f || x >= 2147483648f || y < -2147483648f || y >= 2147483648f) throw new ArgumentOutOfRangeException(nameof(x), "아크 스파이어 typed 조회 절삭 범위 오류");
        int cellX = (int)x, cellY = (int)y;
        var finder = new RawSquidFinder(Pool, Hash, Types);
        // 현재 같은 위치에서 시작 게이트를 적용한 첫 일치만 반환한다.
        for (int sid = finder.Begin(new SquidSearchArea(cellX, cellY, cellX, cellY), (Types[(int)type].Flags2 & 6u) == 0 ? 1u : 0u);
            sid != 0; sid = finder.Next())
            if (Pool.Slot(sid)[RawSidPool.TypeOffset] == type) return new Sid(unchecked((ushort)sid));
        return new Sid(0);
    }
    /// <summary>이어진 두 아크 스파이어(부모, 이웃 SID)의 배율이다. 21차 캠페인만 연결하고 떠날 때 null로 되돌린다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
    public Func<int, int, ArcSpireLink?>? ArcLink { get; set; }
    /// <summary>현재 TYPE94와 고정 81동맹·지면·빔·피해를 같게 빌리는 아크 스파이어 본체를 조회한다.</summary>
    /// <remarks>2026-12-17 2.222에서 DN-ARC0-3 선행 이식으로 추가했다. 근거는 cpppj RawSurfaceAttack.cpp ArcSpire 조립과 RawSurfaceStorage.cpp 기본 정기 분배다.</remarks>
    public RawArcSpire ArcSpire()
    {
        if (!UsesNativeTransmissionDevices() || _rewardDevices.Editor is null || _arcSpireAlliances is null)
            throw new InvalidOperationException("아크 스파이어의 실제 현재 회집 장치 미연결");
        if (_arcSpire is null)
        {
            UIntBox editor = _rewardDevices.Editor;
            var hooks = new ArcSpireHooks
            {
                Range = parent => Types[Pool.Slot(parent.Value)[10]].Range,
                DamageRate = parent => Types[Pool.Slot(parent.Value)[10]].DamagePerSecond,
                Find = FindTypeAtForArcSpire, Link = (parent, other) => ArcLink?.Invoke(parent.Value, other.Value),
                Iterate = (area, consume) =>
                {
                    var finder = new RawSquidFinder(Pool, Hash, Types);
                    // 같은 공간 체인에서 매번 반환되는 객체를 소비자에게 그대로 전달한다.
                    for (int current = finder.Begin(area, 1); current != 0; current = finder.Next()) consume(new Sid(unchecked((ushort)current)));
                },
                Beam = (source, target) => AttackCall(current => { NeedAttack(current.Beam)(source.Value, target.Value); return 0; }),
                Damage = (target, amount, owner, source) => AttackCall(current => { NeedAttack(current.Damage)(target.Value, amount, owner, source.Value); return 0; }),
                SetFrame = (parent, frame, flags) => FrameExecutor().Set(parent.Value, frame, flags),
                Damageable = (parent, ev, count, payload) => ResourceDamageableRegular(parent.Value, ev, count, payload),
            };
            _arcSpire = new(Pool, Types, Frames, Spots, _arcSpireAlliances, editor, hooks);
        }
        return _arcSpire;
    }
    // 애시드 장벽 정기 본체다. 처음 쓴 세션의 패킷 본체가 바뀌면 다시 만든다.
    private RawAcidFence? _acidFence;
    private RawAcidZap? _acidFenceZap;

    /// <summary>VT 0x50e738의 애시드 장벽 정기 본체를 현재 편집·권한·동맹·전송 장치로 만든다. cpppj AcidFence()와 같은 결선이다.</summary>
    /// <param name="zap">현재 세션의 0x61 포획 패킷 작성·수신 본체다.</param>
    /// <param name="localOwner">48bfe0 호출 시점의 로컬 소유자다.</param>
    /// <remarks>2026-12-20 2.338에서 추가했다.</remarks>
    public RawAcidFence AcidFence(RawAcidZap zap, Func<uint> localOwner)
    {
        ArgumentNullException.ThrowIfNull(zap);
        if (!UsesNativeTransmissionDevices() || _rewardDevices.Editor is null || _arcSpireAlliances is null)
            throw new InvalidOperationException("애시드 실제 현재 편집·동맹 장치 미연결");
        if (_acidFence is null || !ReferenceEquals(_acidFenceZap, zap))
        {
            var hooks = new AcidFenceHooks
            {
                Range = parent => Types[Pool.Slot(parent.Value)[10]].Range,
                Find = FindTypeAtForArcSpire,
                Iterate = (area, consume) =>
                {
                    var finder = new RawSquidFinder(Pool, Hash, Types);
                    // 영역 안 객체의 SID를 차례로 소비 함수에 넘긴다.
                    for (int current = finder.Begin(area, 1); current != 0; current = finder.Next()) consume(new Sid(unchecked((ushort)current)));
                },
                ReserveRegular = () => AllocateResourceRegular(),
                Regular = (parent, @event, payload) => ConstructResourceRegular(parent.Value, @event, payload),
                Damage = (target, amount, owner, source) => AttackCall(current => { NeedAttack(current.Damage)(target.Value, amount, owner, source.Value); return 0; }),
                Broadcast = packet => (_transmissionDevices.Broadcast ?? throw new InvalidOperationException("애시드 현재 실제 방송 장치 미연결"))(packet),
                SetFrame = (parent, frame) => FrameExecutor().Set(parent.Value, frame, 0),
            };
            var special = new AcidFenceTypes
            {
                RainFlyer = () => GameAux().RainFlyerTypeBox.Value,
                SunFlyer = () => GameAux().SunFlyerTypeBox.Value,
                WindFlyer = () => GameAux().WindFlyerTypeBox.Value,
            };
            _acidFence = new RawAcidFence(Pool, Types, Frames, Spots, _arcSpireAlliances, () => Authority().Boss, _rewardDevices.Editor,
                () => GameAux().MissionSettings[3], localOwner, special, zap, hooks);
            _acidFenceZap = zap;
        }

        return _acidFence;
    }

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
    /// <summary>공격하는 유닛의 피해 배율이다. 평소 null이며 21차 캠페인의 업그레이드만 연결한다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public Func<int, double>? UnitScale { get; set; }
    /// <summary>현재 source TYPE의 실제48/1b0/1b4를 선택 지점에서 다시 읽는다.</summary>
    public float AttackDamageRate(int source, int target)
    {
        double scale = UnitScale?.Invoke(source) ?? 1; OriginalTypeRecord type = Types[Pool.Slot(source)[10]];
        float rate = type.UseAirDamage != 0 && (Types[Pool.Slot(target)[10]].Flags2 & 0x120000) != 0 ? type.AirDamagePerSecond : type.DamagePerSecond;
        return scale == 1 ? rate : (float)(rate * scale);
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
