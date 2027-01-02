// 초기 자산의 실제 Handle를 같은 raw 풀·프레임 지정기·게임 난수에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>신전 event1·2의 실제 프레임 진행 대체 플래그다.</summary>
internal static class AssetRegularFrameFlags
{
    /// <summary>원문 kFrameUpdateAlternate(0x2000)다.</summary>
    internal const uint Alternate = SquidFrame.FrameUpdateAlternate;
}

/// <summary>거주 구역/간헐천/신전/Factory의 가상 Handle와 공통 Damageable 사건을 분기별로 복원한다.</summary>
/// <remarks>2026-12-13 2.023에서 R4-4남음2 Damageable 전체 몸체용으로 추가했다. 근거: cpppj <c>o/RawAssetRegular.h/.cpp</c>.</remarks>
public sealed class RawAssetRegular
{
    /// <summary>거주 구역 가상 표(10.78)다.</summary>
    private const uint ResidenceVtable = 0x0050f540u;

    /// <summary>간헐천 가상 표(10.78)다.</summary>
    private const uint GeyserVtable = 0x0050da88u;

    /// <summary>거주 구역 가상 표(CD 10.72)다.</summary>
    private const uint CdResidenceVtable = 0x00501b90u;

    /// <summary>간헐천 가상 표(CD 10.72)다.</summary>
    private const uint CdGeyserVtable = 0x00500760u;

    /// <summary>실행 부모와 이웃을 다시 조회하는 단일 raw 풀이다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>거주 구역 장식 finder의 실제 동적 해시다.</summary>
    private readonly RawSquidHash _hash;

    /// <summary>현재 비용/genus를 읽는 공유 타입 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>현재 프레임의 signed flags/글자 구간을 읽는 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;

    /// <summary>원본 타입 +98의 현재 원소 값이다.</summary>
    private readonly IReadOnlyList<int> _elements;

    /// <summary>실제 표시/해시/공간 효과를 보존하는 프레임 지정기다.</summary>
    private readonly SquidFrame _setter;

    /// <summary>실제 한 번 감싸기 프레임 진행기다.</summary>
    private readonly RawFrameAdvance _advance;

    /// <summary>모든 자산 사건이 소비하는 같은 난수 상태다.</summary>
    private readonly GameRandom _random;

    /// <summary>postPop와 동일한 신전 목록이다.</summary>
    private readonly AssetPostPopState _assets;

    /// <summary>현재 모드·통지·최대 finder 조사 전역이다.</summary>
    private readonly AssetRegularState _state;

    /// <summary>위에 명시한 실제 외부 효과 경계다.</summary>
    private readonly AssetRegularHooks _hooks;

    /// <summary>같은 월드의 표·프레임 지정기만 허용하고 비용·원소를 사본으로 만들지 않는다.</summary>
    /// <param name="pool">실행 부모와 이웃을 다시 조회하는 단일 raw 풀이다.</param>
    /// <param name="hash">거주 구역 장식 finder의 실제 동적 해시다.</param>
    /// <param name="types">현재 비용/genus를 읽는 공유 타입 표다.</param>
    /// <param name="frames">현재 프레임의 글자 구간을 읽는 표다.</param>
    /// <param name="elements">원본 타입 +98의 현재 원소 값이다.</param>
    /// <param name="setter">실제 프레임 지정기다.</param>
    /// <param name="advance">실제 프레임 진행기다.</param>
    /// <param name="random">모든 자산 사건이 소비하는 같은 난수 상태다.</param>
    /// <param name="assets">postPop와 동일한 신전 목록이다.</param>
    /// <param name="state">현재 모드·통지 전역이다.</param>
    /// <param name="hooks">실제 외부 효과 경계다.</param>
    /// <exception cref="ArgumentException">풀·프레임·타입 표 불일치다.</exception>
    public RawAssetRegular(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types,
        IReadOnlyList<RiftTypeFrames> frames, IReadOnlyList<int> elements,
        SquidFrame setter, RawFrameAdvance advance, GameRandom random,
        AssetPostPopState assets, AssetRegularState state, AssetRegularHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(elements); ArgumentNullException.ThrowIfNull(setter);
        ArgumentNullException.ThrowIfNull(advance); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        uint count = pool.Edition == OriginalEdition.Patch1078 ? 188u : 171u;
        if (!ReferenceEquals(setter.Pool, pool) || !ReferenceEquals(advance.Pool, pool) || !ReferenceEquals(advance.Setter, setter)
            || types.Count != count || frames.Count != count || elements.Count != count)
            throw new ArgumentException("자산 Handle 풀/프레임/타입 표 불일치");
        _pool = pool; _hash = hash; _types = types; _frames = frames; _elements = elements;
        _setter = setter; _advance = advance; _random = random; _assets = assets; _state = state; _hooks = hooks.Copy();
    }

    /// <summary>실제 가상 표에서 거주 구역1/간헐천2/신전3/Factory4를 구한다.</summary>
    /// <param name="sid">확인할 부모 번호다.</param>
    /// <returns>종류 번호이며 해당 없으면 0이다.</returns>
    public uint Kind(int sid)
    {
        uint table = Read(_pool.Slot(sid), 0);
        bool patch = _pool.Edition == OriginalEdition.Patch1078;
        if (table == (patch ? ResidenceVtable : CdResidenceVtable)) return 1;
        if (table == (patch ? GeyserVtable : CdGeyserVtable)) return 2;
        if (patch ? table == 0x005196f0u || table == 0x005197a8u || table == 0x00519860u || table == 0x00519918u
            : table == 0x00501d28u || table == 0x00501de0u || table == 0x00501e98u) return 3;
        if (table == (patch ? 0x00509148u : 0x00503298u) || table == (patch ? 0x00509210u : 0x00503358u)) return 4;
        return 0;
    }

    /// <summary>+5c가 복원된 부모인지 실제 가상 표로 확인한다.</summary>
    /// <param name="sid">확인할 부모 번호다.</param>
    /// <returns>네 종류 중 하나이면 참이다.</returns>
    public bool Handles(int sid) => Kind(sid) != 0;

    /// <summary>판본별 현재 프레임 DWORD/BYTE를 읽는다.</summary>
    /// <param name="sid">읽을 부모 번호다.</param>
    /// <returns>현재 프레임 값이다.</returns>
    public int CurrentFrame(int sid) => _pool.Edition == OriginalEdition.Patch1078
        ? unchecked((int)Read(_pool.Slot(sid), 36))
        : _pool.Slot(sid)[34];

    /// <summary>잘못된 타입/가상 표는 외부 효과보다 먼저 거부한다.</summary>
    /// <param name="sid">처리할 부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">전달 값이다.</param>
    /// <returns>다음 예약 지연이다.</returns>
    /// <exception cref="ArgumentOutOfRangeException">타입 범위 오류다.</exception>
    /// <exception cref="ArgumentException">가상 표 미복원이다.</exception>
    public float Handle(int sid, uint @event, uint count, float payload)
    {
        if (_pool.Slot(sid)[10] >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "자산 Handle 타입 범위 오류");
        return Kind(sid) switch
        {
            1 => Residence(sid, @event, count, payload),
            2 => Geyser(sid, @event, count, payload),
            3 => Vortex(sid, @event, count, payload),
            4 => Factory(sid, @event, count, payload),
            _ => throw new ArgumentException("자산 Handle 가상 표 미복원", nameof(sid)),
        };
    }

    /// <summary>사제·보호막 등 기존 처리기를 먼저 합성할 때 미복원 자산은 fallback이 명시적으로 책임진다.</summary>
    /// <param name="fallback">맡지 않는 부모의 기존 처리기다. 없으면 예외다.</param>
    /// <returns>같은 풀의 현재 가상 표로 분배하는 처리기다.</returns>
    public RegularHandler Handler(RegularHandler? fallback = null) => (sid, @event, count, payload) =>
    {
        if (Handles(sid)) return Handle(sid, @event, count, payload);
        if (fallback is null) throw new ArgumentException("Regular 부모 Handle 미연결");
        return fallback(sid, @event, count, payload);
    };

    /// <summary>원본 거주 구역은 마지막 base Handle에서 payload를 그대로 반환한다.</summary>
    private float Residence(int sid, uint @event, uint count, float payload)
    {
        bool patch = _pool.Edition == OriginalEdition.Patch1078;
        if (patch)
        {
            var current = new ResidenceRegularHooks
            {
                Random = () => _random,
                Notify = sid => AssetNeed(_hooks.NotifySurface)(sid),
                Frame = (parent, value, flags) => _setter.Set(parent, value, flags),
                Surface = (x, y) => AssetNeed(_hooks.Surface)(x, y),
                SetOwner = (target, player) => AssetNeed(_hooks.SetOwner)(target, player),
                Dude = _hooks.ResidenceEvent2,
                Element = temple =>
                {
                    uint type = _pool.Slot(temple)[10];
                    if (type >= _elements.Count) throw new ArgumentOutOfRangeException(nameof(temple), "거주 구역 현재 신전 원소 범위");
                    return _elements[(int)type];
                },
                ThemeMode = () => AssetNeed(_hooks.ThemeMode)(),
                DecorationType = () => _state.DecorationType,
                RecordScan = value => _state.MaxDecorationScan = Math.Max(_state.MaxDecorationScan, unchecked((uint)value)),
            };
            return RawResidenceRegular.Run(_pool, _hash, _types, _frames, _assets.Temples, sid, @event, count, payload, current);
        }
        if (@event == 0)
        {
            AssetNeed(_hooks.NotifySurface)(sid);
            Span<byte> raw = _pool.RawSlot(sid);
            uint word = Read(raw, 12, 2);
            Write(raw, 12, (word & 0xfff0u) | (((word & 15u) == 0) ? 1u : 0u), 2);
            AssetNeed(_hooks.NotifySurface)(sid);
            int current = CurrentFrame(sid);
            int even = patch ? (current / 2 * 2) : current & ~1;
            _setter.Set(sid, Add(even, (int)(_pool.Slot(sid)[12] & 15u)), 0);
            return RandomDelay();
        }
        if (@event == 1)
        {
            ReadOnlySpan<byte> raw = _pool.Slot(sid);
            double x = BitConverter.UInt32BitsToSingle(Read(raw, 14));
            double y = BitConverter.UInt32BitsToSingle(Read(raw, 18));
            int searchX = Add(Truncate(x - 48.0), Range(Truncate(x - 32.0), Truncate(x + 32.0)));
            int searchY = Add(Truncate(y - 32.0), Range(Truncate(y - 32.0), Truncate(y + 32.0)));
            searchX = Math.Clamp(searchX, 10, 246);
            searchY = Math.Clamp(searchY, 10, 246);
            int bottom = Truncate(Math.Min(y + 32.0, 246.0));
            var finder = new RawSquidFinder(_pool, _hash, _types);
            int candidate = finder.Begin(new SquidSearchArea(searchX - 1, searchY - 3, searchX + 1, bottom));
            bool changed = false;
            uint scanned = 0;
            // 연결된 후보 객체를 따라가며 상태가 바뀔 때까지 검사한다.
            while (candidate != 0 && !changed)
            {
                ++scanned;
                ReadOnlySpan<byte> target = _pool.Slot(candidate);
                if (target[10] == _state.DecorationType)
                {
                    int current = CurrentFrame(candidate);
                    IReadOnlyList<RiftFrameCode> codes = _frames[target[10]].Codes;
                    if (current < 0 || current >= codes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "거주 구역 장식 프레임 오류");
                    byte flags = codes[current].Flags;
                    if ((flags & 8) != 0) { _setter.Set(candidate, Add(current, 1), 0); changed = true; }
                    else if ((flags & 16) != 0) { _setter.Set(candidate, Add(current, -1), 0); changed = true; }
                }
                candidate = finder.Next();
            }
            _state.MaxDecorationScan = Math.Max(_state.MaxDecorationScan, scanned);
            return 1.0f;
        }
        if (@event == 2) { AssetNeed(_hooks.ResidenceEvent2)(sid); return payload; }
        if (@event == 3 && patch)
        {
            ReadOnlySpan<byte> raw = _pool.Slot(sid);
            int support = AssetNeed(_hooks.Surface)(BitConverter.UInt32BitsToSingle(Read(raw, 14)), BitConverter.UInt32BitsToSingle(Read(raw, 18)));
            if (support != 0) AssetNeed(_hooks.SetOwner)(sid, _pool.Slot(support)[34]);
            int theme = 0;
            // 소유자가 같은 신전을 찾아 그 테마를 정한다.
            foreach (uint value in _assets.Temples.Items())
            {
                int temple = unchecked((int)value);
                if (_pool.Slot(temple)[34] != _pool.Slot(sid)[34]) continue;
                uint type = _pool.Slot(temple)[10];
                if (type >= _elements.Count) throw new ArgumentOutOfRangeException(nameof(sid), "거주 구역 신전 원소 오류");
                int element = _elements[(int)type];
                uint enabled = AssetNeed(_hooks.ThemeMode)();
                if (enabled != 0) theme = element == 2 ? 1 : element == 0 ? 2 : element == 1 ? 3 : 0;
                break;
            }
            _setter.Set(sid, Add(unchecked((int)Read(_pool.Slot(sid), 42)), theme * 6), 0);
            int frame = CurrentFrame(sid);
            _setter.Set(sid, (frame / 2 * 2) + (_pool.Slot(sid)[12] & 15), 0);
            return 0.1f;
        }
        return payload;
    }

    /// <summary>간헐천의 실제 프레임과 남은 결정량별 반환값을 처리한다.</summary>
    private float Geyser(int sid, uint @event, uint count, float payload)
    {
        bool patch = _pool.Edition == OriginalEdition.Patch1078;
        if (patch)
        {
            return RawGeyserRegular.Run(_pool, _types, sid, @event, count, payload, new GeyserRegularHooks
            {
                DisplayUpdate = (target, flags) => AssetNeed(_hooks.DisplayUpdate)(target, flags),
                Damageable = (parent, code, times, value) => DamageableHandle(parent, code, times, value),
            });
        }
        _advance.Advance(sid, 1, 0);
        if (@event == 0)
        {
            ReadOnlySpan<byte> raw = _pool.Slot(sid);
            double ratio = (double)Read(raw, 12, 2) / _types[raw[10]].Cost;
            double delay = 0.19 - ratio * 0.12;
            payload = (float)(delay < 0.03 ? delay : 0.03);
        }
        return DamageableHandle(sid, @event, count, payload);
    }

    /// <summary>신전 Ascend 정리/애니메이션/이탈 처리를 같은 실제 장치로 실행한다.</summary>
    private float Vortex(int sid, uint @event, uint count, float payload)
    {
        var devices = new VortexRegularDevices
        {
            Frame = (parent, frame, flags) => _setter.Set(parent, frame, flags),
            Advance = (parent, delta, flags) => _advance.Advance(parent, delta, flags),
            Random = limit => _random.Next(limit),
        };
        return RunVortexRegular(_pool, _frames, _state, _hooks, devices,
            (parent, code, times, value) => DamageableHandle(parent, code, times, value), sid, @event, count, payload);
    }

    /// <summary>실제 신전 event0 Ascend 정리·event1/2 애니메이션·event3/4 이탈 처리를 같은 필드/목록으로 실행한다. 원문 0044dc20/CD0044ee00이다.</summary>
    /// <param name="pool">슬롯 풀이다.</param>
    /// <param name="frames">현재 프레임의 글자 구간을 읽는 표다.</param>
    /// <param name="state">현재 모드·통지 전역이다.</param>
    /// <param name="hooks">실제 외부 효과 경계다.</param>
    /// <param name="devices">프레임·진행·난수 장치다.</param>
    /// <param name="damageable">신전 현재 Damageable 부모 처리기다.</param>
    /// <param name="sid">처리할 신전 부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">전달 값이다.</param>
    /// <returns>다음 예약 지연이다.</returns>
    public static float RunVortexRegular(RawSidPool pool, IReadOnlyList<RiftTypeFrames> frames, AssetRegularState state,
        AssetRegularHooks hooks, VortexRegularDevices devices, RegularHandler damageable,
        int sid, uint @event, uint count, float payload)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks); ArgumentNullException.ThrowIfNull(devices); ArgumentNullException.ThrowIfNull(damageable);
        // 판본에 맞는 위치에서 객체의 현재 프레임 번호를 읽는다.
        int CurrentFrame() => pool.Edition == OriginalEdition.Patch1078 ? unchecked((int)Read(pool.Slot(sid), 36)) : pool.Slot(sid)[34];
        bool patch = pool.Edition == OriginalEdition.Patch1078;
        int ownerOffset = patch ? 34 : 32;
        // 후보가 없으면 cpp처럼 -1로 예약을 끝낸다(2026-12-23 DN 2.400).
        if (@event == 0) return AssetNeed(hooks.AscendTick)(sid, count) ? payload : -1.0f;
        if (@event == 1)
        {
            int delta = 1;
            if (state.FortModeCurrent())
            {
                uint type = pool.Slot(sid)[10];
                int side = RawPathAnimation.Side(frames[(int)type], CurrentFrame());
                delta = Add(frames[(int)type].Run((byte)side).Count, -1);
            }
            AssetNeed(devices.Advance)(sid, delta, AssetRegularFrameFlags.Alternate);
            return payload;
        }
        if (@event == 2)
        {
            if ((count & 31u) == 31u) { AssetNeed(devices.Frame)(sid, 0, AssetRegularFrameFlags.Alternate); return 2.0f; }
            if (CurrentFrame() == 0) AssetNeed(devices.Frame)(sid, 1, AssetRegularFrameFlags.Alternate);
            Func<uint, uint> random = AssetNeed(devices.Random);
            Action<int, int, uint> advance = AssetNeed(devices.Advance);
            advance(sid, unchecked((int)random(2) + 1), AssetRegularFrameFlags.Alternate);
            return 0.1f;
        }
        if (@event == 3)
        {
            int signedCount = unchecked((int)count);
            if (count == 0 && Read(pool.Slot(sid), 12, 2) == 2) return 0.0f;
            AssetNeed(hooks.CountForeignOwnedIslands);
            if (count == 0)
            {
                AssetNeed(hooks.PlayerLeavingNotice);
                if (hooks.State is not null) hooks.State(sid, 2);
                else Write(pool.RawSlot(sid), 12, 2, 2);
                hooks.PlayerLeavingNotice!(pool.Slot(sid)[ownerOffset]);
            }
            _ = hooks.CountForeignOwnedIslands!(pool.Slot(sid)[ownerOffset]);
            if (signedCount < (state.BossCurrent() ? 3 : 23)) return 1.0f;
            if (!(hooks.SuppressLeaveRequest is not null ? hooks.SuppressLeaveRequest() : state.SuppressLeaveRequest))
            {
                AssetNeed(hooks.IslandNumber);
                AssetNeed(hooks.RequestLeave);
                ReadOnlySpan<byte> raw = pool.Slot(sid);
                uint island = hooks.IslandNumber!(BitConverter.UInt32BitsToSingle(Read(raw, 14)), BitConverter.UInt32BitsToSingle(Read(raw, 18)));
                hooks.RequestLeave!(sid, island & 255u);
                if ((pool.Slot(sid)[11] & 1u) != 0) return -1.0f;
            }
            return 0.0f;
        }
        if (@event == 4)
        {
            int signedCount = unchecked((int)count);
            if (count == 0)
            {
                if (hooks.State is not null) hooks.State(sid, 4);
                else Write(pool.RawSlot(sid), 12, 4, 2);
            }
            if (!state.CheckingForms && (float)signedCount <= 4.0f) return 1.0f;
            ReadOnlySpan<byte> raw = pool.Slot(sid);
            if (hooks.Descend is not null) hooks.Descend(BitConverter.UInt32BitsToSingle(Read(raw, 14)), BitConverter.UInt32BitsToSingle(Read(raw, 18)));
            else
            {
                AssetNeed(hooks.RegionNumber);
                AssetNeed(hooks.RemoveAnimation);
                uint region = hooks.RegionNumber!(BitConverter.UInt32BitsToSingle(Read(raw, 14)), BitConverter.UInt32BitsToSingle(Read(raw, 18)));
                uint token = (state.RegionGeneration << 16) | region;
                hooks.RemoveAnimation!(state.AnimationType, token);
            }
            if (hooks.State is not null) hooks.State(sid, 0);
            else Write(pool.RawSlot(sid), 12, 0, 2);
            return 0.0f;
        }
        AssetNeed(damageable);
        return damageable(sid, @event, count, payload);
    }

    /// <summary>Factory의 프레임 난수/업그레이드/상위 플레어와 공통 Damageable 위임이다.</summary>
    private float Factory(int sid, uint @event, uint count, float payload)
    {
        bool patch = _pool.Edition == OriginalEdition.Patch1078;
        if (patch)
        {
            var current = new FactoryRegularHooks
            {
                Level = parent => _hooks.VirtualCount is not null ? _hooks.VirtualCount(parent) : unchecked((int)(_pool.Slot(parent)[11] >> 5)),
                FirstFrame = (parent, level) =>
                {
                    if (level < 0 || level >= 16) throw new ArgumentOutOfRangeException(nameof(level), "Factory 현재 firstFrame 레벨 범위");
                    return _frames[_pool.Slot(parent)[10]].Run((byte)('A' + level)).First;
                },
                FrameCount = (parent, level) =>
                {
                    if (level < 0 || level >= 16) throw new ArgumentOutOfRangeException(nameof(level), "Factory 현재 frameCount 레벨 범위");
                    return _frames[_pool.Slot(parent)[10]].Run((byte)('A' + level)).Count;
                },
                Random = limit =>
                {
                    if (limit == 0) { _random.Next(1); throw new DivideByZeroException("Factory 원문 난수0범위 나눗셈"); }
                    return _random.Next(limit);
                },
                Frame = (parent, value, flags) => _setter.Set(parent, value, flags),
                Advance = (parent, delta, flags) => _advance.Advance(parent, delta, flags),
                Begin = (target, value) => AssetNeed(_hooks.BeginFactoryUpgrade)(target, value),
                Finish = target => AssetNeed(_hooks.FinishFactoryUpgrade)(target),
                Flare = (target, first, second) => AssetNeed(_hooks.FactoryFlare)(target, first, second),
                Damageable = (parent, code, times, value) => DamageableHandle(parent, code, times, value),
            };
            return RawFactoryRegular.Run(_pool, sid, @event, count, payload, current);
        }
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        if (@event == 2)
        {
            int first = _frames[raw[10]].Run((byte)('A' + (raw[11] >> 5))).First;
            ReadOnlySpan<byte> current = _pool.Slot(sid);
            int size = _frames[current[10]].Run((byte)('A' + (current[11] >> 5))).Count;
            if (size <= 0) throw new InvalidOperationException("Factory Handle 원문 상태 프레임 난수 범위0");
            _setter.Set(sid, Add(first, unchecked((int)_random.Next(unchecked((uint)size)))), 0);
        }
        else if (@event == 1)
        {
            _advance.Advance(sid, 1, 0);
        }
        else if (@event == 5)
        {
            if (patch && (_pool.Slot(sid)[11] >> 5) > 2) { AssetNeed(_hooks.FactoryFlare)(sid, 2, 1); }
        }
        else if (@event == 3)
        {
            if (_pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("CD Factory 업그레이드 사건 미복원");
            if (count != 0) { AssetNeed(_hooks.FinishFactoryUpgrade); return AssetNeed(_hooks.FinishFactoryUpgrade)(sid); }
            AssetNeed(_hooks.BeginFactoryUpgrade)(sid, payload);
            _advance.Advance(sid, 1, 0);
        }
        else if (@event == 4 && count != 0)
        {
            return 0.0f;
        }
        return DamageableHandle(sid, @event, count, payload);
    }

    /// <summary>Damageable의 기본 사건만 payload 반환을 사용한다. 지정된 두 사건은 실제 하위 효과를 요구한다.</summary>
    /// <param name="sid">처리할 부모 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="native">Native 현재 사건값으로 이미 선택된 피해 경로면 참이다.</param>
    /// <returns>다음 예약 지연이다.</returns>
    public float DamageRegular(int sid, uint count, bool native = false)
    {
        AssetNeed(_hooks.DamageGround);
        if (!native) AssetNeed(_hooks.HitPoints);
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        _hooks.DamageGround!(BitConverter.UInt32BitsToSingle(Read(raw, 14)), BitConverter.UInt32BitsToSingle(Read(raw, 18)));
        int source = unchecked((int)count) >> 16;
        if (native) AssetNeed(_hooks.HitPoints);
        int result = _hooks.HitPoints!(sid, count & 65535u, source, 0);
        if (result == 0 && ((_types[_pool.Slot(sid)[10]].Flags2 & 0x200000u) == 0)) return -1.0f;
        return 0.0f;
    }

    /// <summary>공통 피해 연쇄/abstract 건설 재시도 분배를 다른 Damageable 파생에서 직접 재사용한다.</summary>
    /// <param name="sid">처리할 부모 번호다.</param>
    /// <param name="event">사건 번호다.</param>
    /// <param name="count">개수다.</param>
    /// <param name="payload">전달 값이다.</param>
    /// <returns>다음 예약 지연이다.</returns>
    public float DamageableHandle(int sid, uint @event, uint count, float payload)
    {
        if (@event == _state.DamageEvent) return DamageRegular(sid, count);
        if (@event == _state.ConstructionEvent)
        {
            uint extra = _pool.Edition == OriginalEdition.Patch1078 ? 40u : 35u;
            if ((_pool.Slot(sid)[unchecked((int)extra)] & 1u) != 0)
            {
                AssetNeed(_hooks.FindAttached);
                if (_hooks.FindAttached!(sid, _state.ConstructionProcessType) == 0)
                {
                    AssetNeed(_hooks.StartConstruction)(sid, 0.0f);
                }
            }
            return 0.0f;
        }
        return payload;
    }

    /// <summary>어댑터가 다른 월드의 풀을 섞지 않게 확인한다.</summary>
    /// <returns>같은 풀이다.</returns>
    public RawSidPool Pool() => _pool;

    /// <summary>정렬되지 않은 little endian 값을 현재 슬롯에서 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> raw, int offset, int width = 4)
    {
        uint value = 0;
        // 지정 폭의 바이트만 낮은 자리부터 조합한다.
        for (int index = 0; index < width; index++) value |= (uint)raw[offset + index] << (index * 8);
        return value;
    }

    /// <summary>지정 폭만 쓰고 raw 슬롯의 이웃 필드를 보존한다.</summary>
    private static void Write(Span<byte> raw, int offset, uint value, int width = 4)
    {
        // WORD/DWORD의 정확한 쓰기 폭을 유지한다.
        for (int index = 0; index < width; index++) raw[offset + index] = (byte)(value >> (index * 8));
    }

    /// <summary>x87 ftol의 signed64 절삭 후 low DWORD를 읽는다. 비유한/범위 밖 입력은 거부한다.</summary>
    private static int Truncate(double value)
    {
        if (!double.IsFinite(value) || value < -9223372036854775808.0 || value >= 9223372036854775808.0)
            throw new ArgumentOutOfRangeException(nameof(value), "자산 Handle 좌표 CRT 범위 오류");
        return unchecked((int)(long)value);
    }

    /// <summary>원본 signed 덧셈의 32비트 넘침을 보존한다.</summary>
    private static int Add(int value, int delta) => unchecked((int)(unchecked((uint)value) + unchecked((uint)delta)));

    /// <summary>원본 게임 난수 범위 helper의 한 번 소비와 unsigned 나머지다.</summary>
    private int Range(int low, int high)
    {
        uint span = unchecked((uint)high) - unchecked((uint)low);
        return Add(low, unchecked((int)_random.Next(span)));
    }

    /// <summary>원본 float 난수는 상위 WORD/65536에 두 float 차이 절댓값을 곱하고 마지막에만 float로 저장한다.</summary>
    private float RandomDelay() => (float)(_random.Next(65536) * (20.0 / 65536.0) + 15.0);

    /// <summary>도달한 장치만 요구하며 무효 반환으로 대신하지 않는다.</summary>
    private static T AssetNeed<T>(T? function) where T : class
    {
        if (function is null) throw new InvalidOperationException("자산 Handle의 선택된 실제 하위 미연결");
        return function;
    }
}
