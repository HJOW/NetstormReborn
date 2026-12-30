// 공통 HP·비용·보상을 같은 실제 슬롯과 전역에 적용한다.
namespace Netstorm.Core.Original;

/// <summary>
/// 보상 계산이 비교하는 원본 타입 번호 전역. 두 PE 의 초기값이 같다.
/// 이름은 cpppj `--dump-types` 의 타입 이름이다.
/// </summary>
public sealed class SquidRewardTypes
{
    /// <summary>제단(altar) 타입. 보상 대상이 아니며 비용 곡선의 개수가 하나 줄어든다.</summary>
    public uint None { get; set; } = 164;

    /// <summary>받침(dais) 타입. 제단과 같은 개수 규칙을 쓴다.</summary>
    public uint Dais { get; set; } = 165;

    /// <summary>비를 막는 벽(rainBlocker) 타입. 삭제 보상에서는 제외하고 해체 보상에서는 포함한다.</summary>
    public uint Silent { get; set; } = 147;

    /// <summary>성장형 rainBlocker 타입. 비용은 rainBlocker 것을 쓰고 해체 환불은 0 이다.</summary>
    public uint Alias { get; set; } = 150;

    /// <summary>너겟(nugget) 타입. 해체 환불 비용에 1/4 배율을 곱하지 않는다.</summary>
    public uint FullValue { get; set; } = 154;

    /// <summary>사제(priest) 타입. 사제 1/4 HP 모드의 대상이다.</summary>
    public uint Priest { get; set; } = 158;
}

/// <summary>
/// 보상 계산이 읽거나 갱신하는 판본별 전역과 AI 지갑(원본 SquidRewardState, 10.78 패치판).
/// 실제 세션의 공유 전역(Percent·GeyserPool·PriestQuarterHp 장기 주소 빌리기)은 R4 세션 조립 때 연결하며, 이 단위는 값형 전역으로 L1을 대조한다.
/// 0.571에서 장기 공유 주소(Percent·GeyserPool·FixedSp·HalfHealth·타입 번호) 별칭 읽기를 추가했다.
/// </summary>
public sealed class SquidRewardState
{
    /// <summary>보상 계산이 비교하는 타입 번호 전역.</summary>
    public SquidRewardTypes Types { get; } = new();

    /// <summary>삭제 보상 비율(원본 DAT_005424bc). 전투 초기화가 25 로 정한다.</summary>
    public uint Percent { get; set; } = 25;

    /// <summary>보상하지 않은 가치의 누적(원본 DAT_00595088). 샘 생성 비교에 쓴다.</summary>
    public int GeyserPool { get; set; }

    /// <summary>삭제 보상과 간헐천 누적을 만들지 않을 객체를 고른다. 평소 null이다. 21차 캠페인의 적은 자료의 가치로 따로 지급하므로 쓴다. 2026-12-29 DN 2.495(DN-KYIS-04)에서 추가했다.</summary>
    public Func<int, bool>? Excluded { get; set; }

    /// <summary>유닛별 최대 HP 배율이다. 평소 null이며 그때는 종류별 값 그대로다. 21차 캠페인의 업그레이드만 연결한다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</summary>
    public Func<int, double>? HitPointScale { get; set; }

    /// <summary>건설 뒤에 그 유닛에 더 들어간 돈이다. 회수 금액은 건설 가격에 이 값을 더한 돈의 25%다. 평소 null이며 21차 캠페인의 업그레이드만 연결한다. 2026-12-30 DN 2.514(DN-KYIS-15)에서 추가했다.</summary>
    public Func<int, int>? Invested { get; set; }

    /// <summary>SP 를 고정값으로 만드는 첫 전역(원본 DAT_00594fb8).</summary>
    public bool FixedSpA { get; set; }

    /// <summary>SP 를 고정값으로 만드는 둘째 전역(원본 DAT_005c85a4).</summary>
    public bool FixedSpB { get; set; }

    /// <summary>해체 환불을 HP 절반 미만에서 0 으로 만드는 전역(원본 DAT_00594fbc).</summary>
    public bool HalfHealthMode { get; set; }

    /// <summary>AI 지갑 갱신을 끄는 전역(원본 DAT_00594fc8).</summary>
    public bool AiMirrorDisabled { get; set; }

    /// <summary>지갑을 0x4a6 이상으로 올리는 객체 조건(원본 DAT_005634a0→+0x68).</summary>
    public bool WalletClamp { get; set; }

    /// <summary>사제 최대 HP 1/4 전역(원본 DAT_005ca8f0).</summary>
    public bool PriestQuarterHp { get; set; }

    /// <summary>패치 0049fce0 의 디버그 assert 전역(원본 DAT_005e4794). 켜지면 위반 입력을 거부한다.</summary>
    public bool DebugAsserts { get => Checking.IsEnabled; set => Checking.Set(value); }

    /// <summary>원문 HP 진단의 현재 DWORD를 빌리며 독립 DebugAsserts 입력도 유지한다.</summary>
    public RawCheckingFlag Checking { get; } = new();
    /// <summary>최대HP 조회에 빌리는 같은 현재 사제 약화 주소다.</summary>
    public BoolBox? SharedPriestQuarterHp { get; set; }
    /// <summary>현재 약화 비교의 사제 TYPE 주소다.</summary>
    public UIntBox? SharedPriestType { get; set; }
    /// <summary>현재 HP 플래그 예외 TYPE 주소다.</summary>
    public UIntBox? SharedDaisType { get; set; }
    /// <summary>현재 제단 TYPE 주소다. 0.571에서 추가됐다.</summary>
    public UIntBox? SharedAltarType { get; set; }
    /// <summary>현재 일반 레인 바리케이드 TYPE 주소다. 0.571에서 추가됐다.</summary>
    public UIntBox? SharedSilentType { get; set; }
    /// <summary>현재 성장형 레인 바리케이드 TYPE 주소다. 0.571에서 추가됐다.</summary>
    public UIntBox? SharedAliasType { get; set; }
    /// <summary>현재 너겟 TYPE 주소다. 0.571에서 추가됐다.</summary>
    public UIntBox? SharedNuggetType { get; set; }
    /// <summary>같은 장기 보상 비율 DWORD를 빌리는 owner다. 0.571에서 추가됐다.</summary>
    public UIntBox? SharedPercent { get; set; }
    /// <summary>같은 장기 자원 signed DWORD를 빌리는 owner다. 0.571에서 추가됐다.</summary>
    public IntBox? SharedGeyserPool { get; set; }
    /// <summary>같은 장기 fort 모드를 읽는 경계다. 0.571에서 추가됐다.</summary>
    public Func<bool>? SharedFixedSpA { get; set; }
    /// <summary>같은 장기 editor DWORD를 빌리는 owner다. 0.571에서 추가됐다.</summary>
    public UIntBox? SharedFixedSpB { get; set; }
    /// <summary>같은 장기 전투 모드를 읽는 경계다. 0.571에서 추가됐다.</summary>
    public Func<bool>? SharedHalfHealth { get; set; }

    /// <summary>현재 보상 비율을 원문 위치에서 읽는다. 0.571에서 추가됐다.</summary>
    public uint ReadPercent() => SharedPercent?.Value ?? Percent;

    /// <summary>삭제 효과 뒤에도 같은 현재 자원을 읽는다. 0.571에서 추가됐다.</summary>
    public int ReadGeyserPool() => SharedGeyserPool?.Value ?? GeyserPool;

    /// <summary>같은 장기 자원 DWORD에 쓰고 독립 값과 구별한다. 0.571에서 추가됐다.</summary>
    /// <param name="value">쓸 값이다.</param>
    public void WriteGeyserPool(int value)
    {
        if (SharedGeyserPool is { } box)
        {
            box.Value = value;
        }
        else
        {
            GeyserPool = value;
        }
    }

    /// <summary>SP 가산 관문의 현재 fort 모드를 조회한다. 0.571에서 추가됐다.</summary>
    public bool ReadFixedSpA() => SharedFixedSpA?.Invoke() ?? FixedSpA;

    /// <summary>SP 고정/정책 setter의 현재 editor를 조회한다. 0.571에서 추가됐다.</summary>
    public bool ReadFixedSpB() => SharedFixedSpB is { } box ? box.Value != 0u : FixedSpB;

    /// <summary>환불의 HP 절반 관문에서 현재 모드를 읽는다. 0.571에서 추가됐다.</summary>
    public bool ReadHalfHealth() => SharedHalfHealth?.Invoke() ?? HalfHealthMode;

    /// <summary>현재 보상 제외·개수 보정·다이스 최대HP의 제단 번호다. 0.571에서 추가됐다.</summary>
    public uint ReadAltarType() => SharedAltarType?.Value ?? Types.None;

    /// <summary>삭제 보상 제외와 성장형 비용 별칭을 같은 현재 번호로 판단한다. 0.571에서 추가됐다.</summary>
    public uint ReadSilentType() => SharedSilentType?.Value ?? Types.Silent;

    /// <summary>가상Count 뒤의 현재 성장형 제외를 조회한다. 0.571에서 추가됐다.</summary>
    public uint ReadAliasType() => SharedAliasType?.Value ?? Types.Alias;

    /// <summary>현재 너겟만 환불 단가의 1/4 배율을 생략한다. 0.571에서 추가됐다.</summary>
    public uint ReadNuggetType() => SharedNuggetType?.Value ?? Types.FullValue;

    /// <summary>최대HP 조회 시점의 현재 사제 TYPE 번호를 읽는다. 0.571에서 추가됐다.</summary>
    public uint ReadPriestType() => SharedPriestType?.Value ?? Types.Priest;

    /// <summary>현재 HP 예외/개수 보정의 다이스 번호다. 0.571에서 추가됐다.</summary>
    public uint ReadDaisType() => SharedDaisType?.Value ?? Types.Dais;

    /// <summary>원문 최대HP 조회 시점의 현재 약화 값을 읽는다. 0.571에서 추가됐다.</summary>
    public bool ReadPriestQuarterHp() => SharedPriestQuarterHp?.Value ?? PriestQuarterHp;

    /// <summary>소유자별 AI 지갑(1~8). 0 번은 쓰지 않는다.</summary>
    public int[] AiWallet { get; } = new int[RawPostPopState.OwnerCount];

    /// <summary>CD 판 로컬 SP 전역(원본 005120d4). 패치판은 이 필드 대신 SP 저장소를 쓴다.</summary>
    public float CdLocalSp { get; set; }
}

/// <summary>
/// 객체 보상 외부 동작을 연결하는 콜백 묶음(원본 SquidRewardHooks, 패치판 범위).
/// </summary>
public sealed class SquidRewardHooks
{
    /// <summary>파생 객체의 가상 +0x80 개수 조회. null 이면 상태 상위 3비트를 쓴다.</summary>
    public Func<int, int>? VirtualCount { get; set; }

    /// <summary>SP 표시 갱신(원본 0043dad0). 표시 효과이므로 null 이어도 된다.</summary>
    public Action? RefreshSp { get; set; }
}

/// <summary>
/// 한 번의 보상 계산 결과. <see cref="Applied"/> 가 거짓이면 아무 상태도 바뀌지 않았다.
/// </summary>
/// <param name="Applied">보상이 적용됐는지.</param>
/// <param name="Cost">정수 비용.</param>
/// <param name="Refund">지급액. 소유자가 0 이면 0 이다.</param>
public readonly record struct SquidRewardResult(bool Applied, int Cost, int Refund);

/// <summary>
/// 삭제·해체 보상(원본 패치 0044c2f0, 10.78): 비용 곡선·소유자 비율·SP 지급·AI 지갑·샘 풀을 복원한다.
/// 패치판 SP 저장소(<see cref="RawSpStore"/>)를 요구하며 CD 판은 옮기지 않았다.
/// 계산은 상태를 바꾸지 않고, 적용은 <see cref="Refund"/> 만 한다.
/// 근거: cpppj/src/o/SquidReward.cpp (W05 선행 조각, 2026-10-22).
/// </summary>
public sealed class RawSquidReward
{
    /// <summary>슬롯 안 타입 번호(1바이트)의 위치.</summary>
    private const int TypeOffset = 10;

    /// <summary>슬롯 안 상태 바이트의 위치. 상위 3비트가 가상 개수다.</summary>
    private const int StateOffset = 11;

    /// <summary>슬롯 안 HP DWORD 의 위치(10.78).</summary>
    private const int HpOffset = 26;

    /// <summary>슬롯 안 추가 비트 바이트의 위치(10.78).</summary>
    private const int ExtraOffset = 40;

    /// <summary>지갑을 끌어올리는 최소값(원본 float 0x500ff8 ≈ 0x4a6).</summary>
    private const int WalletFloor = 0x4a6;

    /// <summary>SP 고정 모드의 패치판 값(원본 194162.0).</summary>
    private const double PatchFixedSp = 194162.0;

    /// <summary>비용 표가 번호마다 더한 값(원본 23).</summary>
    private const long CostBias = 23;

    /// <summary>해체 환불 배율(원본 0.25).</summary>
    private const double SalvageScale = 0.25;

    /// <summary>타입 플래그2의 받침(dais) 비트.</summary>
    private const uint DaisKind = 0x400000;

    /// <summary>타입 플래그1의 HP 보유 비트.</summary>
    private const uint HasHitPointBit = 0x10;

    /// <summary>비용 누적이 정확한 정수 범위를 넘는지 보는 한계(2^53).</summary>
    private const double ExactLimit = 9007199254740992.0;

    /// <summary>비용 곡선 항 수의 상한. 넘으면 원본 계산 범위 밖이다.</summary>
    private const int MaxTerms = 0x01000000;

    /// <summary>객체 슬롯을 읽는 풀.</summary>
    private readonly RawSidPool _pool;

    /// <summary>타입 번호로 비용·HP·플래그를 조회하는 타입 표.</summary>
    private readonly OriginalTypeRecord[] _types;

    /// <summary>명시 연결한 같은 물리 TYPE 뷰다. 비용표의 생성 시 입력과 구별한다.</summary>
    private ArraySegment<OriginalTypeRecord>? _currentTypes;

    /// <summary>현재 TYPE와 구별하는 최초 로딩 비용188개 표이며 빈 대여는 생성 시 비용으로 복귀한다.</summary>
    private IReadOnlyList<OriginalTypeRecord>? _loadedCosts;

    /// <summary>현재 HP 진단이 선택하는 실제 장치다.</summary>
    private Action<string, string, uint>? _hitPointAssertion;

    /// <summary>현재 HP/플래그 기록 또는 독립 구성의 생성 시 표다.</summary>
    private ArraySegment<OriginalTypeRecord> CurrentTypes => _currentTypes ?? new ArraySegment<OriginalTypeRecord>(_types);

    /// <summary>AI 부착·로컬 소유자 장부.</summary>
    private readonly RawPostPopState _bookkeeping;

    /// <summary>보상 전역과 AI 지갑.</summary>
    private readonly SquidRewardState _state;

    /// <summary>패치판 SP 저장소. CD판 장면에서는 null이며 지갑 가산 경로에서만 읽는다.</summary>
    private readonly RawSpStore? _store;

    /// <summary>외부 표시·개수 조회 훅.</summary>
    private readonly SquidRewardHooks _hooks;

    /// <summary>실제 패치 세션의 AI 지갑 가산 처리기. 연결되면 모든 지갑 가산이 이 몸체를 쓰며 값형 부착·지갑 배열과 동기화하지 않는다.</summary>
    private Action<uint, int>? _patchWallet;

    /// <summary>가상 +0x80 을 물은 횟수(진단용).</summary>
    private uint _virtualCalls;

    /// <summary>
    /// 보상 처리기를 만든다. 풀·타입 표·장부·상태·SP 저장소는 이 객체보다 오래 살아야 한다.
    /// </summary>
    /// <param name="pool">객체 슬롯 풀.</param>
    /// <param name="types">판본과 같은 개수의 타입 표(패치 188·CD 171).</param>
    /// <param name="bookkeeping">AI 부착·로컬 소유자 장부.</param>
    /// <param name="state">보상 전역과 AI 지갑.</param>
    /// <param name="store">패치판 SP 저장소. null 이면 거부한다.</param>
    /// <param name="hooks">표시·개수 조회 훅.</param>
    public RawSquidReward(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, RawPostPopState bookkeeping,
        SquidRewardState state, RawSpStore? store, SquidRewardHooks? hooks = null)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(bookkeeping);
        ArgumentNullException.ThrowIfNull(state);
        // CD판 월드는 171개 TYPE 표도 쓴다. 기존 검사가 쓰던 188개 표도 CD 풀에서 그대로 받는다.
        // 근거: F3 보류 장면의 CD 재현(R4-7c2). 2026-11-25 R4-7c2 CD 표면 조립 연결에서 추가됐다.
        bool countOk = types.Count == OriginalConstructors.TypeCount
            || (pool.Edition == OriginalEdition.Cd1072 && types.Count == 171);
        if (!countOk)
        {
            throw new ArgumentException($"타입 레코드가 {types.Count}개입니다 (10.78 은 {OriginalConstructors.TypeCount}개)", nameof(types));
        }
        // CD판 장면은 SP 저장소 없이 HP 조회만 쓴다. 지갑 가산(AddSp)은 패치판 저장소를 요구한다.
        // 근거: F3 보류 장면의 CD 재현(R4-7c2). 2026-11-25 R4-7c2 CD 표면 조립 연결에서 추가됐다.
        if (store is null && pool.Edition == OriginalEdition.Patch1078)
        {
            throw new ArgumentException("패치판 보상은 SP 저장소가 필요합니다", nameof(store));
        }
        _pool = pool;
        _types = types.ToArray();
        _bookkeeping = bookkeeping;
        _state = state;
        _store = store;
        _hooks = hooks ?? new SquidRewardHooks();
    }

    /// <summary>이 몸체가 쓰는 슬롯 풀.</summary>
    public RawSidPool Pool => _pool;

    /// <summary>삭제 장부가 같은 풀·장부를 쓰는지 확인할 때 쓴다.</summary>
    public RawPostPopState Bookkeeping => _bookkeeping;

    /// <summary>가상 +0x80 을 물은 횟수.</summary>
    public uint VirtualCountCalls => _virtualCalls;

    /// <summary>같은 PATCH 물리 배열 또는 겹치는 뷰를 빌린다. null은 생성 시 표로 돌아간다.</summary>
    public void BindCurrentTypes(IReadOnlyList<OriginalTypeRecord>? types)
    {
        if (types is null) { _currentTypes = null; return; }
        if (_pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount)
            throw new ArgumentException("보상 현재 TYPE 대여의 판본/길이 오류");
        ArraySegment<OriginalTypeRecord> selected = types switch
        {
            OriginalTypeRecord[] array => new(array),
            ArraySegment<OriginalTypeRecord> segment => segment,
            RawTypeTableStorage storage => storage.PhysicalView,
            _ => throw new ArgumentException("보상 현재 TYPE는 실제 물리 배열/뷰가 필요하다"),
        };
        _currentTypes = selected;
    }

    /// <summary>최초 로딩 비용표의 같은 참조만 빌린다. 유효하지 않은 요청은 기존 연결을 보존하며 null/빈 표는 대여를 해제한다.</summary>
    public void BindLoadedCosts(IReadOnlyList<OriginalTypeRecord>? types)
    {
        if (types is { Count: > 0 } && (_pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount))
            throw new ArgumentException("보상 로딩 비용표 대여의 판본/길이 오류", nameof(types));
        _loadedCosts = types is { Count: > 0 } ? types : null;
    }

    /// <summary>선택된 HP 진단만 실제 장치로 전달한다. null은 그 경계를 명시 미연결로 둔다.</summary>
    public void BindHitPointDiagnostics(Action<string, string, uint>? assertion) => _hitPointAssertion = assertion;

    /// <summary>원본과 같이 번호·타입 범위를 확인한 뒤 슬롯을 읽는다.</summary>
    /// <param name="sid">대상 슬롯 번호.</param>
    private ReadOnlySpan<byte> Raw(int sid)
    {
        if (sid == 0 || sid >= _pool.Capacity)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), sid, "보상 SID 범위 오류");
        }
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        if (raw[TypeOffset] >= CurrentTypes.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), raw[TypeOffset], "보상 타입 번호 범위 오류");
        }
        return raw;
    }

    /// <summary>리틀 엔디언 32비트 값을 읽는다.</summary>
    /// <param name="raw">슬롯 바이트.</param>
    /// <param name="offset">읽기 시작 위치.</param>
    private static uint Dword(ReadOnlySpan<byte> raw, int offset)
    {
        uint value = 0;
        // 네 바이트를 호스트 정렬과 무관하게 모은다
        for (int i = 0; i < 4; i++)
        {
            value |= (uint)raw[offset + i] << (8 * i);
        }
        return value;
    }

    /// <summary>원본 __ftol: 0 방향 절삭 뒤 하위 32비트만 남긴다. 비유한·범위 밖은 거부한다.</summary>
    /// <param name="value">변환할 값.</param>
    private static int Ftol(double value)
    {
        if (!double.IsFinite(value) || Math.Abs(value) >= 9.2e18)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "보상 정수 변환 범위 오류");
        }
        return unchecked((int)(uint)(long)value);
    }

    /// <summary>
    /// SP 가산의 원본 CRT 변환(SpMirrorFtol): float 를 double 로 정확히 옮긴 뒤 0 방향으로 절삭해 하위 32비트만 남긴다.
    /// 비유한 값이거나 64비트 범위를 벗어나면 예외 대신 0 을 돌려준다. 보상 곡선 등의 <see cref="Ftol"/>으로 바꾸지 않는다.
    /// 근거: cpppj/src/o/SquidReward.cpp (R0-4 재대조, 2026-10-28).
    /// </summary>
    /// <param name="value">변환할 SP 증감(float).</param>
    private static int SpMirrorFtol(float value)
    {
        double exact = value;
        if (!double.IsFinite(exact) || exact >= 9223372036854775808.0 || exact < -9223372036854775808.0)
        {
            return 0;
        }
        return unchecked((int)(uint)(long)exact);
    }

    /// <summary>32비트로 감기는 정수 변환.</summary>
    /// <param name="value">변환할 64비트 값.</param>
    private static int Wrap(long value) => unchecked((int)(uint)value);

    /// <summary>
    /// 패치판 정수 비용 표(원본 DAT_0059ab50)의 디코딩 값이다. 로더가 ftol(cost + 번호*23)을 저장하고
    /// 읽을 때 번호*23 을 뺀다.
    /// </summary>
    /// <param name="type">타입 번호.</param>
    public int TypeCostUnits(uint type)
    {
        IReadOnlyList<OriginalTypeRecord> costs = _loadedCosts ?? _types;
        if (type >= costs.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "보상 로딩 비용표 번호 범위 오류");
        }
        double encoded = (double)costs[(int)type].Cost + (double)((long)type * CostBias);
        if (encoded < -2147483648.0 || encoded >= 2147483648.0)
        {
            throw new ArgumentOutOfRangeException(nameof(type), encoded, "보상 패치 비용 범위 오류");
        }
        return Wrap((long)encoded - (long)type * CostBias);
    }

    /// <summary>
    /// base 가상 +0x80 이 돌려주는 개수. 훅이 있으면 파생 구현이고, 없으면 상태 상위 3비트다.
    /// 호출마다 진단 카운터를 늘린다.
    /// </summary>
    /// <param name="sid">대상 슬롯 번호.</param>
    private int Count(int sid)
    {
        _virtualCalls++;
        return _hooks.VirtualCount is not null ? _hooks.VirtualCount(sid) : Raw(sid)[StateOffset] >> 5;
    }

    /// <summary>
    /// 타입의 최대 HP. 사제 1/4 모드를 적용하고, 디버그 assert 가 켜지면 HP 없는 타입을 거부한다.
    /// </summary>
    /// <param name="type">타입 번호.</param>
    public int TypeHitPoints(uint type)
    {
        ArraySegment<OriginalTypeRecord> selected = CurrentTypes;
        if (type >= selected.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "보상 HP 타입 번호 범위 오류");
        }
        BoolBox? quarter = _state.SharedPriestQuarterHp;
        UIntBox? priest = _state.SharedPriestType, dais = _state.SharedDaisType;
        return RawRiftHitPoints.ReadSelected(_pool.Edition, () => selected[(int)type], new()
        {
            Checking = _state.Checking,
            Quarter = new RawCheckingFlag(() => _state.ReadPriestQuarterHp()),
            Priest = () => _state.ReadPriestType(),
            Dais = () => _state.ReadDaisType(),
        }, new()
        {
            Number = () => RawRiftHitPoints.CurrentRiftTypeNumber((int)type, selected, CurrentTypes),
            Assertion = (expression, file, line) => (_hitPointAssertion
                ?? throw new InvalidOperationException("보상 HP TYPE 실제 진단 장치 미연결"))(expression, file, line),
        });
    }

    /// <summary>객체가 HP를 갖는지 확인한다. 받침은 PATCH+40/CD+35의 abstract 비트가 정한다.</summary>
    /// <param name="sid">대상 슬롯 번호.</param>
    public bool HasHitPoints(int sid)
    {
        ReadOnlySpan<byte> raw = Raw(sid);
        OriginalTypeRecord type = CurrentTypes[raw[TypeOffset]];
        int extra = _pool.Edition == OriginalEdition.Patch1078 ? ExtraOffset : 35;
        return (type.Flags2 & DaisKind) != 0 ? (raw[extra] & 1) != 0 : (type.Flags1 & HasHitPointBit) != 0;
    }

    /// <summary>객체의 최대 HP다. 받침은 판본별 abstract 비트가 켜져 있으면 제단 HP, 꺼져 있으면0이다.</summary>
    /// <param name="sid">대상 슬롯 번호.</param>
    public int MaxHitPoints(int sid)
    {
        ReadOnlySpan<byte> raw = Raw(sid);
        OriginalTypeRecord type = CurrentTypes[raw[TypeOffset]];
        if ((type.Flags2 & DaisKind) == 0)
        {
            double scale = _state.HitPointScale?.Invoke(sid) ?? 1; int points = TypeHitPoints(raw[TypeOffset]);
            return scale == 1 ? points : (int)Math.Floor(points * scale + 0.5);
        }
        int extra = _pool.Edition == OriginalEdition.Patch1078 ? ExtraOffset : 35;
        return (raw[extra] & 1) != 0 ? TypeHitPoints(_state.ReadAltarType()) : 0;
    }

    /// <summary>
    /// 원본 0044b220: 판본별 부동소수 순서로 비용 곡선을 계산한 뒤 0 방향으로 절삭한다.
    /// 제단·받침은 개수를 하나 줄여 곡선을 쓴다.
    /// </summary>
    /// <param name="type">타입 번호.</param>
    /// <param name="count">현재 개수.</param>
    private int CostCurve(uint type, int count)
    {
        if (type >= _types.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "보상 비용 타입 번호 범위 오류");
        }
        int n = type == _state.ReadAltarType() || type == _state.ReadDaisType() ? Wrap((long)count - 1) : count;
        if (n < 0)
        {
            return 0;
        }
        if (n >= MaxTerms)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "보상 비용 곡선 개수 범위 오류");
        }
        // 같은 float 비용을 n+1 번 누적한다. 항 수×단가가 정확한 정수 범위를 지키게 한다
        double unit = (double)(float)TypeCostUnits(type);
        double sum = unit * (double)(n + 1);
        if (Math.Abs(sum) >= ExactLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(count), sum, "보상 비용 곡선 누적 범위 오류");
        }
        return Ftol(sum);
    }

    /// <summary>
    /// 원본 0043cb30: 해체 환불용 float 비용(nugget 외에는 1/4). 개수가 음수면 0 이다.
    /// </summary>
    /// <param name="type">타입 번호.</param>
    /// <param name="count">현재 개수.</param>
    /// <param name="extra">건설 뒤에 더 들어간 돈이다. 원래 규칙에서는 0이다.</param>
    private float SalvageCost(uint type, int count, int extra)
    {
        if (type >= _types.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "보상 환불 타입 번호 범위 오류");
        }
        int n = type == _state.ReadAltarType() || type == _state.ReadDaisType() ? Wrap((long)count - 1) : count;
        double sum = 0.0;
        if (n >= 0)
        {
            if (n >= MaxTerms)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "보상 비용 곡선 개수 범위 오류");
            }
            double unit = (double)(float)TypeCostUnits(type);
            sum = unit * (double)(n + 1);
            if (Math.Abs(sum) >= ExactLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(count), sum, "보상 비용 곡선 누적 범위 오류");
            }
        }
        sum += extra;
        // 누적값에 배율을 곱한 뒤 결과만 float 로 절삭한다
        return (float)(type != _state.ReadNuggetType() ? sum * SalvageScale : sum);
    }

    /// <summary>
    /// 원본 0044c240: 메뉴가 보존한 타입·개수로 환불만 계산한다. HP 비례와 절반 HP 규칙을 적용한다.
    /// </summary>
    /// <param name="sid">대상 슬롯 번호.</param>
    /// <param name="type">계산에 쓸 타입 번호.</param>
    /// <param name="count">계산에 쓸 개수.</param>
    public int SalvageRefund(int sid, uint type, int count)
    {
        if (type == _state.ReadAliasType())
        {
            return 0;
        }
        float cost = SalvageCost(type, count, _state.Invested?.Invoke(sid) ?? 0);
        if (!HasHitPoints(sid))
        {
            return Ftol((double)cost);
        }
        ReadOnlySpan<byte> raw = Raw(sid);
        int hp = unchecked((int)Dword(raw, HpOffset));
        int max = MaxHitPoints(sid);
        // 절반 미만이면 환불 없음. 나머지 나눗셈은 0 방향 절삭이다
        if (_state.ReadHalfHealth() && hp < max / 2)
        {
            return 0;
        }
        // 최대 HP 0 은 x87 에서 무한/NaN 이 되어 절삭 변수가 무효값이 된다. 원본 기계 확인대로 0 을 돌려준다
        if (max == 0)
        {
            return 0;
        }
        float product = (float)((double)hp * (double)cost);
        return Ftol((double)product / (double)max);
    }

    /// <summary>
    /// 상태를 바꾸지 않고 비용·지급액을 계산한다. 손상 입력은 여기서 거부한다.
    /// 제단은 대상이 아니고, 삭제 보상에서는 rainBlocker 를 제외하며, 성장형 rainBlocker 는 비용만 대체한다.
    /// </summary>
    /// <param name="sid">대상 슬롯 번호.</param>
    /// <param name="recipient">받을 소유자(0~8). 0 이면 지급액이 0 이다.</param>
    /// <param name="salvage">참이면 남은 HP 비례 해체 환불, 거짓이면 삭제 보상 비율이다.</param>
    public SquidRewardResult Plan(int sid, uint recipient, bool salvage)
    {
        ReadOnlySpan<byte> raw = Raw(sid);
        if (recipient > RawPostPopState.OwnerCount - 1)
        {
            throw new ArgumentOutOfRangeException(nameof(recipient), recipient, "보상 수신자 번호는 0~8 이어야 합니다");
        }
        uint type = raw[TypeOffset];
        if (type == _state.ReadAltarType() || (!salvage && type == _state.ReadSilentType()))
        {
            return default;
        }
        // 가상 개수는 원본처럼 호출마다 다시 묻는다. 계산은 상태를 바꾸지 않는다
        int cost = CostCurve(type, Count(sid));
        if (raw[TypeOffset] == _state.ReadAliasType())
        {
            cost = CostCurve(_state.ReadSilentType(), Count(sid));
        }
        if (cost == 0)
        {
            return default;
        }
        int refund = salvage
            ? SalvageRefund(sid, raw[TypeOffset], Count(sid))
            : unchecked((int)unchecked(_state.ReadPercent() * (uint)cost)) / 100;
        if (recipient == 0)
        {
            refund = 0;
        }
        return new SquidRewardResult(true, cost, refund);
    }

    /// <summary>
    /// 원본 00413bb0: SP 를 바꾸기 전에 AI 가 붙은 소유자의 지갑에 정수 금액을 더한다.
    /// 실제 지갑 처리기가 연결되면 부착·비활성·최솟값 규칙을 따지지 않고 그 처리기에 그대로 넘긴다.
    /// 지갑 비활성·미부착·최솟값·32비트 감김 규칙을 쓴다.
    /// </summary>
    /// <param name="owner">소유자 번호.</param>
    /// <param name="amount">더할 정수 금액(음수면 차감).</param>
    private void AddWallet(uint owner, int amount)
    {
        if (_patchWallet is not null)
        {
            _patchWallet(owner, amount);
            return;
        }
        if (_state.AiMirrorDisabled || owner < 1 || owner > RawPostPopState.OwnerCount - 1 || !_bookkeeping.AiAttached[owner])
        {
            return;
        }
        int wallet = Wrap((long)_state.AiWallet[owner] + amount);
        if (_state.WalletClamp && wallet <= WalletFloor)
        {
            wallet = WalletFloor;
        }
        _state.AiWallet[owner] = wallet;
    }

    /// <summary>너겟 내용물 삭제가 SP 앞에 수행하는 별도 AI 지갑 정수 가산.</summary>
    /// <param name="owner">소유자 번호.</param>
    /// <param name="amount">더할 금액.</param>
    public void CreditWallet(uint owner, int amount) => AddWallet(owner, amount);

    /// <summary>
    /// 실제 패치 세션의 AI 지갑 가산 처리기를 연결한다. 연결 뒤의 모든 지갑 가산은 값형 부착·지갑 배열 대신 이 처리기를 쓴다.
    /// 패치판 SP 저장소 범위에서만 쓰므로 null 은 거부한다.
    /// 근거: cpppj/src/o/SquidReward.h BindPatchWallet (R0-4 재대조, 2026-10-28).
    /// </summary>
    /// <param name="credit">소유자와 금액을 받는 실제 지갑 가산 처리기.</param>
    public void BindPatchWallet(Action<uint, int> credit)
    {
        ArgumentNullException.ThrowIfNull(credit);
        _patchWallet = credit;
    }

    /// <summary>
    /// 원본 패치 0040eec0/0041df80: 소유자의 SP 에 delta 를 더하고 AI 지갑과 SP 표시를 갱신한다.
    /// SP 고정 모드에서는 delta 대신 고정값과의 차이가 쓰인다.
    /// 저장된 SP 가 비유한 값이거나 delta 가 비유한·64비트 범위 밖이어도 거부하지 않으며, 지갑에는 <see cref="SpMirrorFtol"/>의 0 을 넣는다.
    /// 근거: cpppj/src/o/SquidReward.cpp SpMirrorFtol (R0-4 재대조, 2026-10-28).
    /// </summary>
    /// <param name="owner">소유자 번호.</param>
    /// <param name="delta">더할 SP(음수면 차감).</param>
    public void AddSp(uint owner, float delta)
    {
        RawSpStore store = _store ?? throw new InvalidOperationException("지갑 가산은 패치판 SP 저장소가 필요합니다.");
        float sp = BitConverter.UInt32BitsToSingle(store.Get(owner));
        bool fixedMode = _state.ReadFixedSpA() || _state.ReadFixedSpB();
        if (fixedMode)
        {
            delta = (float)(PatchFixedSp - (double)sp);
        }
        float sum = (float)((double)sp + (double)delta);
        int mirror = SpMirrorFtol(delta);
        store.Set(owner, BitConverter.SingleToUInt32Bits(sum));
        AddWallet(owner, mirror);
        _hooks.RefreshSp?.Invoke();
    }

    /// <summary>
    /// 원본 패치 0044c2f0: 계획대로 SP·지갑을 지급하고 보상하지 않은 가치를 샘 풀에 누적한다.
    /// </summary>
    /// <param name="sid">대상 슬롯 번호.</param>
    /// <param name="recipient">받을 소유자(0~8).</param>
    /// <param name="salvage">참이면 해체 환불, 거짓이면 삭제 보상 비율이다.</param>
    public SquidRewardResult Refund(int sid, uint recipient, bool salvage)
    {
        if (_state.Excluded?.Invoke(sid) == true)
        {
            return default;
        }
        SquidRewardResult plan = Plan(sid, recipient, salvage);
        if (!plan.Applied)
        {
            return plan;
        }
        if (recipient == _bookkeeping.LocalOwner)
        {
            // 패치판은 로컬이든 다른 소유자든 같은 SP 저장소 가산 경로를 쓴다
            AddSp(recipient, (float)plan.Refund);
        }
        else
        {
            AddSp(recipient, (float)plan.Refund);
        }
        // 업그레이드한 유닛의 환불액은 건설 가격보다 클 수 있으므로 들어간 돈 전체에서 뺀다. 2026-12-30 DN 2.514(DN-KYIS-15)
        int invested = salvage ? _state.Invested?.Invoke(sid) ?? 0 : 0;
        _state.WriteGeyserPool(Wrap((long)_state.ReadGeyserPool() + plan.Cost + invested - plan.Refund));
        return plan;
    }
}
