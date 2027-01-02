using System.Buffers.Binary;

// 다이스와 제단의 최초 배치 후처리를 공통 피해 처리 앞에 둔다.
namespace Netstorm.Core.Original;

/// <summary>독립 검사에서 Player의 두 SID 쌍과 홈 섬 번호를 보관한다.</summary>
public sealed class DaisPostPopPlayer
{
    /// <summary>첫 번째 등록 SID와 그 복제본이다.</summary>
    public uint First { get; set; }
    /// <summary>첫 번째 등록 SID의 복제본이다.</summary>
    public uint FirstMirror { get; set; }
    /// <summary>두 번째 등록 SID다.</summary>
    public uint Second { get; set; }
    /// <summary>두 번째 등록 SID의 복제본이다.</summary>
    public uint SecondMirror { get; set; }
    /// <summary>홈 섬 번호다.</summary>
    public uint HomeIsland { get; set; }
}

/// <summary>로그인 종료 시각과 로딩 깊이, 독립 Player 입력을 공유한다.</summary>
public sealed class DaisPostPopState
{
    /// <summary>로그인 종료 벽시각이다. 게임 프레임 시각과 다르다.</summary>
    public double LoginEnd { get; set; }
    /// <summary>연결된 실제 로그인 종료 벽시각이다.</summary>
    public Func<double>? SharedLoginEnd { get; set; }
    /// <summary>제단 21 예약에 사용하는 현재 저항 시간이다.</summary>
    public float StruggleSeconds { get; set; } = 3.0f;
    /// <summary>같은 제단 정기가 읽는 장기 저항 상태다.</summary>
    public AltarSacrificeState? SharedAltar { get; set; }
    /// <summary>공통 피해 후처리와 같은 로딩 상태다.</summary>
    public CarrierPostPopState Loading { get; }
    /// <summary>실제 Player 기록이 없을 때 사용하는 독립 입력이다.</summary>
    public DaisPostPopPlayer[] Players { get; } = Enumerable.Range(0, 9).Select(_ => new DaisPostPopPlayer()).ToArray();
    /// <summary>같은 로딩 상태를 빌린다.</summary>
    public DaisPostPopState(CarrierPostPopState loading) => Loading = loading ?? throw new ArgumentNullException(nameof(loading));
    /// <summary>현재 로그인 종료 시각을 읽는다.</summary>
    public double CurrentLoginEnd() => SharedLoginEnd?.Invoke() ?? LoginEnd;
    /// <summary>예약 직전에 실제 제단 상태의 현재 저항 시간을 읽는다.</summary>
    public float CurrentStruggleSeconds() => SharedAltar?.StruggleSeconds ?? StruggleSeconds;
}

/// <summary>최초 배치에서 도달한 실제 공간·생성·표시 장치다.</summary>
public sealed class DaisPostPopHooks
{
    /// <summary>프레임 표시와 공간을 갱신한다.</summary>
    public Action<int, int, uint>? SetFrame { get; set; }
    /// <summary>로딩 중 기존 배치를 해제한다.</summary>
    public Action<int, uint>? Unpop { get; set; }
    /// <summary>로딩 중 변경한 프레임으로 다시 배치한다.</summary>
    public Action<int, uint>? Repop { get; set; }
    /// <summary>현재 제단 타입을 생성한다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>새 제단의 현재 소유자를 지정한다.</summary>
    public Action<int, uint>? SetOwner { get; set; }
    /// <summary>새 제단을 실제 월드에 배치한다.</summary>
    public Action<int, float, float, uint>? Pop { get; set; }
    /// <summary>제단 로컬 정기 객체를 확보한다.</summary>
    public Func<bool>? ReserveRegular { get; set; }
    /// <summary>확보한 제단 로컬 정기를 같은 Host에 붙인다.</summary>
    public Action<int, uint, float>? AddRegular { get; set; }
    /// <summary>현재 좌표의 지면을 조회한다.</summary>
    public Func<float, float, int>? Surface { get; set; }
    /// <summary>지면의 섬 번호 존재 여부를 읽는다.</summary>
    public Func<int, bool>? HasIsland { get; set; }
    /// <summary>지면의 현재 섬 번호를 읽는다.</summary>
    public Func<int, uint>? IslandNumber { get; set; }
    /// <summary>경고 억제 옵션을 조회한다.</summary>
    public Func<string, bool>? Option { get; set; }
    /// <summary>홈 섬 밖 제단 안내를 전달한다.</summary>
    public Action<string>? Tell { get; set; }
    /// <summary>현재 미션 억제 여부다. 없으면 독립 룬 상태를 쓴다.</summary>
    public Func<bool>? Suppressed { get; set; }
    /// <summary>현재 권한이다. 없으면 독립 의식 상태를 쓴다.</summary>
    public Func<bool>? Boss { get; set; }
    /// <summary>현재 가상 Count 분배다. 없으면 실제 다이스 가상표만 직접 조회한다.</summary>
    public Func<int, uint>? Count { get; set; }
    /// <summary>구성 뒤 외부에서 묶음을 바꿔도 기존 선택을 유지한다.</summary>
    internal DaisPostPopHooks Copy() => (DaisPostPopHooks)MemberwiseClone();
}

/// <summary>CPP RawDaisLifecycle의 다이스·제단 후처리와 Player 등록 부분이다. 삭제 경로는 포함하지 않는다.</summary>
public sealed class RawDaisPostPop
{
    /// <summary>두 판본의 다이스 가상표다.</summary>
    private const uint PatchDais = 0x00507950, CdDais = 0x00504090;
    /// <summary>두 판본의 제단 가상표다.</summary>
    private const uint PatchAltar = 0x005076b8, CdAltar = 0x00504200;
    /// <summary>저장된 개수에서 복원하는 다음 첫 프레임이다.</summary>
    private static readonly int[] NextFirst = [3, 64, 120, 0];
    /// <summary>로딩 중 단계 초기화에 쓰는 첫 프레임이다.</summary>
    private static readonly int[] StageFirst = [0, 3, 64, 120];
    /// <summary>현재 객체 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 풀의 단계·개수 몸체다.</summary>
    private readonly RawTempleRitual _temple;
    /// <summary>같은 풀의 전체 피해 후처리다.</summary>
    private readonly RawCarrierPostPop _postPop;
    /// <summary>의식·룬 및 Player 기록 상태다.</summary>
    private readonly DaisRegularState _dais;
    /// <summary>로그인·로딩과 독립 Player 상태다.</summary>
    private readonly DaisPostPopState _state;
    /// <summary>선택된 외부 장치다.</summary>
    private readonly DaisPostPopHooks _hooks;
    /// <summary>선택한 장치가 없으면 해당 효과 위치에서 실패한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("다이스 후처리의 선택된 실제 장치 미연결");
    /// <summary>동일 풀의 의식·피해 몸체와 공유 상태를 연결한다.</summary>
    public RawDaisPostPop(RawSidPool pool, RawTempleRitual temple, RawCarrierPostPop postPop, DaisRegularState dais, DaisPostPopState state, DaisPostPopHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(temple); ArgumentNullException.ThrowIfNull(postPop);
        ArgumentNullException.ThrowIfNull(dais); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(pool, temple.Pool) || !ReferenceEquals(pool, postPop.Pool)
            || (dais.PlayerRecords is not null && dais.PlayerEdition != pool.Edition))
            throw new ArgumentException("다이스 후처리 풀 또는 Player 판본 불일치");
        _pool = pool; _temple = temple; _postPop = postPop; _dais = dais; _state = state; _hooks = hooks.Copy();
    }
    /// <summary>분배기가 월드 동일성을 검사할 때 쓰는 풀이다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>선택한 실제 장치 또는 현재 의식 상태를 조회한다.</summary>
    private bool Boss() => _hooks.Boss?.Invoke() ?? _dais.Ritual.BossCurrent();
    /// <summary>선택한 실제 장치 또는 현재 룬 억제 상태를 조회한다.</summary>
    private bool Suppressed() => _hooks.Suppressed?.Invoke() ?? _dais.Rune.CurrentSuppressDuration();
    /// <summary>효과 뒤 현재 소유자 바이트를 읽는다.</summary>
    private uint Owner(int sid) => _pool.Slot(sid)[_pool.Edition == OriginalEdition.Patch1078 ? 34 : 32];
    /// <summary>중립을 포함한 아홉 Player의 물리 범위를 확인한다.</summary>
    private static void Player(uint owner) { if (owner > 8) throw new ArgumentOutOfRangeException(nameof(owner), "다이스 Player 범위"); }
    /// <summary>PATCH는 실제 가상표만, CD는 타입과 가상표를 함께 확인한다.</summary>
    public bool Handles(int sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid); uint table = BinaryPrimitives.ReadUInt32LittleEndian(raw);
        return _pool.Edition == OriginalEdition.Patch1078 ? table == PatchDais || table == PatchAltar
            : (raw[10] == _dais.Rune.CurrentDaisType() && table == CdDais) || (raw[10] == _dais.Rune.CurrentAltarType() && table == CdAltar);
    }
    /// <summary>현재 선택 가상표가 다이스인지 확인한다.</summary>
    private bool IsDais(int sid) => _pool.Edition == OriginalEdition.Patch1078
        ? BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)) == PatchDais : _pool.Slot(sid)[10] == _dais.Rune.CurrentDaisType();
    /// <summary>공간 쓰기 전 타입·가상표와 초기 Player 입력을 확인한다.</summary>
    public void Validate(int sid, uint flags)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid); bool patch = _pool.Edition == OriginalEdition.Patch1078;
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(raw);
        if (!((raw[10] == _dais.Rune.CurrentDaisType() && table == (patch ? PatchDais : CdDais))
            || (raw[10] == _dais.Rune.CurrentAltarType() && table == (patch ? PatchAltar : CdAltar))))
            throw new ArgumentException("다이스/제단 Pop 타입 또는 가상표 오류");
        if (raw[10] != _dais.Rune.CurrentDaisType()) return;
        uint owner = Owner(sid); Player(owner);
        if (!_dais.Rune.CurrentSuppressDuration() && _state.CurrentLoginEnd() == 0 && (flags & 7) != 0 && _dais.GrantFlag(owner) >= NextFirst.Length)
            throw new ArgumentOutOfRangeException(nameof(sid), "다이스 초기 개수 범위");
    }
    /// <summary>현재 가상 Count를 조회하며 독립 입력에서는 실제 다이스 몸체만 사용한다.</summary>
    private uint Count(int sid)
    {
        if (_hooks.Count is not null) return Need(_hooks.Count)(sid);
        if (BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)) != (_pool.Edition == OriginalEdition.Patch1078 ? PatchDais : CdDais))
            throw new InvalidOperationException("다이스 현재 가상 Count 미연결");
        return _temple.Count(sid);
    }
    /// <summary>현재 기록 또는 독립 입력의 Player 필드를 읽는다.</summary>
    private uint PlayerField(uint owner, int field)
    {
        Player(owner); byte[]? records = _dais.PlayerRecords;
        if (records is not null)
        {
            bool patch = _pool.Edition == OriginalEdition.Patch1078;
            int at = (int)owner * (patch ? 0xb4 : 0xac) + (field == 4 ? (patch ? 0x78 : 0x70) : (patch ? 0x8c : 0x84) + field * 4);
            return BinaryPrimitives.ReadUInt32LittleEndian(records.AsSpan(at));
        }
        DaisPostPopPlayer value = _state.Players[owner];
        return field switch { 0 => value.First, 1 => value.FirstMirror, 2 => value.Second, 3 => value.SecondMirror, 4 => value.HomeIsland, _ => throw new ArgumentOutOfRangeException(nameof(field)) };
    }
    /// <summary>현재 Player의 SID 필드 한 DWORD만 쓴다.</summary>
    private void SetPlayerField(uint owner, int field, uint sid)
    {
        Player(owner);
        if (field < 0 || field > 3) throw new ArgumentOutOfRangeException(nameof(field));
        byte[]? records = _dais.PlayerRecords;
        if (records is not null)
        {
            bool patch = _pool.Edition == OriginalEdition.Patch1078;
            int at = (int)owner * (patch ? 0xb4 : 0xac) + (patch ? 0x8c : 0x84) + field * 4;
            BinaryPrimitives.WriteUInt32LittleEndian(records.AsSpan(at), sid); return;
        }
        DaisPostPopPlayer value = _state.Players[owner];
        switch (field) { case 0: value.First = sid; break; case 1: value.FirstMirror = sid; break; case 2: value.Second = sid; break; case 3: value.SecondMirror = sid; break; }
    }
    /// <summary>표시 갱신 없이 로딩 중 원본 프레임 필드만 쓴다.</summary>
    private void WriteFrame(int sid, int frame)
    {
        Span<byte> raw = _pool.RawSlot(sid);
        if (_pool.Edition == OriginalEdition.Patch1078) BinaryPrimitives.WriteInt32LittleEndian(raw[36..], frame);
        else raw[34] = unchecked((byte)frame);
    }
    /// <summary>다이스 등록·제단 생성 또는 제단 정기 예약 뒤 전체 피해 후처리를 호출한다.</summary>
    public void PostPop(int sid, uint flags)
    {
        if (!Handles(sid)) throw new ArgumentException("다이스 후처리 가상표 오류", nameof(sid));
        if (!IsDais(sid))
        {
            if ((flags & 1) != 0 && Need(_hooks.ReserveRegular)()) Need(_hooks.AddRegular)(sid, 21, _state.CurrentStruggleSeconds());
            _postPop.DamageablePostPop(sid, flags); return;
        }
        if (!Suppressed())
        {
            Player(Owner(sid));
            if (_state.CurrentLoginEnd() == 0 && (flags & 7) != 0)
            {
                byte saved = _dais.GrantFlag(Owner(sid));
                if (saved >= NextFirst.Length) throw new ArgumentOutOfRangeException(nameof(sid), "다이스 초기 개수 범위");
                Need(_hooks.SetFrame)(sid, NextFirst[saved], 0);
            }
            uint owner = Owner(sid); Player(owner);
            if (_pool.Edition == OriginalEdition.Patch1078)
            {
                ref byte destination = ref _dais.GrantFlagSlot(owner);
                uint count = Count(sid); destination = unchecked((byte)(count - 1));
            }
            else { uint count = Count(sid); _dais.SetGrantFlag(owner, unchecked((byte)(count - 1))); }
        }
        if ((flags & 2) != 0 && Owner(sid) != 0) { SetPlayerField(Owner(sid), 2, (uint)sid); SetPlayerField(Owner(sid), 3, (uint)sid); }
        if ((flags & 1) != 0 && Owner(sid) != 0) { SetPlayerField(Owner(sid), 0, (uint)sid); SetPlayerField(Owner(sid), 1, (uint)sid); }
        if ((flags & 1) != 0)
        {
            if (Boss())
            {
                if (_state.Loading.ReadLoadingDepth() != 0 && _temple.Stage(sid) != 0)
                {
                    Need(_hooks.Unpop)(sid, 0); uint count = Count(sid);
                    if (count >= StageFirst.Length) throw new ArgumentOutOfRangeException(nameof(sid), "다이스 단계 첫 프레임 범위");
                    WriteFrame(sid, StageFirst[count]); Need(_hooks.Repop)(sid, 0);
                }
                int altar = Need(_hooks.Create)(_dais.Rune.CurrentAltarType(), 0);
                Need(_hooks.SetOwner)(altar, Owner(sid));
                ReadOnlySpan<byte> raw = _pool.Slot(sid);
                Need(_hooks.Pop)(altar, BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), 0);
            }
            if (Owner(sid) == _dais.LocalOwner && _state.Loading.ReadLoadingDepth() == 0)
            {
                ReadOnlySpan<byte> raw = _pool.Slot(sid);
                int surface = Need(_hooks.Surface)(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
                if (surface > 0 && surface < _pool.Capacity && Need(_hooks.HasIsland)(surface))
                {
                    Player(Owner(sid));
                    if (Need(_hooks.IslandNumber)(surface) != PlayerField(Owner(sid), 4)
                        && !Need(_hooks.Option)("noShowWarnCantUpgrade") && !Suppressed())
                        Need(_hooks.Tell)("WarnCantUpgradeAltarOffHomeIsland");
                }
            }
        }
        _postPop.DamageablePostPop(sid, flags);
    }
}
