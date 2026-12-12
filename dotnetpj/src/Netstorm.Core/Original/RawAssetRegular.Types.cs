// 거주 구역/간헐천/신전 Handle이 읽고 갱신하는 실제 전역과 아직 잇지 못한 외부 효과 경계다.
namespace Netstorm.Core.Original;

/// <summary>거주 구역·간헐천·신전 Handle이 읽고 갱신하는 실제 전역이다. 신전 목록은 postPop 저장소 자체를 공유한다.</summary>
/// <remarks>2026-12-13 2.023에서 R4-4남음2 Damageable 전체 몸체용으로 추가했다. 근거: cpppj <c>o/RawAssetRegular.h</c>의 <c>AssetRegularState</c>.</remarks>
public sealed class AssetRegularState
{
    /// <summary>신전의 편집 모드 역방향 프레임 진행을 선택한다.</summary>
    public bool FortMode { get; set; }

    /// <summary>신전 이탈 사건의 3회/23회 대기를 선택한다.</summary>
    public bool Boss { get; set; } = true;

    /// <summary>신전 이탈 패킷 생성을 억제하는 원본 전역이다.</summary>
    public bool SuppressLeaveRequest { get; set; }

    /// <summary>event4가 count4 이후 대기를 생략하는 진단 전역이다.</summary>
    public RawCheckingFlag CheckingForms { get; set; } = new();

    /// <summary>독립 호출의 고정 옵션 입력이다. 실제 캠페인은 갈고리로 현재 설정을 읽는다.</summary>
    public bool ThemeMode { get; set; } = true;

    /// <summary>event1이 탐색하는 실제 장식 타입 전역이다. 두 판본 초기값은 102다.</summary>
    public uint DecorationType { get; set; } = 102;

    /// <summary>원본 전역에 저장하는 한 번의 finder 최대 조사 개수다.</summary>
    public uint MaxDecorationScan { get; set; }

    /// <summary>Damageable의 폭발 연쇄 사건 번호다.</summary>
    public uint DamageEvent { get; set; } = 6699;

    /// <summary>Damageable의 abstract 건설 재시도 사건 번호다.</summary>
    public uint ConstructionEvent { get; set; } = 6700;

    /// <summary>abstract 건설 재시도가 찾는 부착 프로세스 번호다.</summary>
    public uint ConstructionProcessType { get; set; } = 30;

    /// <summary>독립 기존 입력의 ViewMeta 명령이다. 실제 Client는 갈고리에서 같은 현재 명령을 읽는다.</summary>
    public uint AnimationType { get; set; } = 0x2000013;

    /// <summary>독립 기존 입력의 상위 WORD 서버 선택이다. 실제 Client는 갈고리에서 현재 서버를 읽는다.</summary>
    public uint RegionGeneration { get; set; }

    /// <summary>Session/물리 저장소와 같은 권한만 공유하며 예약/목록은 실행기에 남긴다.</summary>
    public RawAuthorityState? SharedAuthority { get; set; }

    /// <summary>같은 Client의 현재 00594fb8을 빌리며 독립 입력은 기존 값을 쓴다.</summary>
    public BoolBox? SharedFortMode { get; set; }

    /// <summary>신전 이탈 대기의 실제 비교 위치에서 현재 권한을 읽는다.</summary>
    /// <returns>공유 권한이 있으면 그 boss, 없으면 독립 값이다.</returns>
    public bool BossCurrent() => SharedAuthority?.Boss ?? Boss;

    /// <summary>사건1의 실제 분기 위치에서 현재 편집 모드를 읽는다.</summary>
    /// <returns>공유 모드가 있으면 그 값, 없으면 독립 값이다.</returns>
    public bool FortModeCurrent() => SharedFortMode?.Value ?? FortMode;
}

/// <summary>아직 독립 하위 모듈로 연결해야 하는 효과다. 누락 시 해당 사건을 거부하며 무효 반환으로 대신하지 않는다.</summary>
/// <remarks>2026-12-13 2.023에서 R4-4남음2 Damageable 전체 몸체용으로 추가했다. 근거: cpppj <c>o/RawAssetRegular.h</c>의 <c>AssetRegularHooks</c>.</remarks>
public sealed class AssetRegularHooks
{
    /// <summary>거주 구역의 일치 신전 조회 뒤 현재 모드를 읽는다. 미연결 독립 호출은 상태 값을 쓴다.</summary>
    public Func<uint>? ThemeMode { get; set; }

    /// <summary>주민 변화 뒤 실제 연결 재평가를 호출한다.</summary>
    public Action<int>? NotifySurface { get; set; }

    /// <summary>거주 구역 아래의 실제 표면 SID를 조회한다.</summary>
    public Func<float, float, int>? Surface { get; set; }

    /// <summary>가상 소유자 지정의 실제 파생 분배를 호출한다.</summary>
    public Action<int, uint>? SetOwner { get; set; }

    /// <summary>거주 구역 event2의 실제 몸체를 실행한다.</summary>
    public Action<int>? ResidenceEvent2 { get; set; }

    /// <summary>간헐천의 가상 +88 표시 갱신이다.</summary>
    public Action<int, uint>? DisplayUpdate { get; set; }

    /// <summary>신전 event0의 섬 자산 삭제 진행 몸체다.</summary>
    public Func<int, uint, bool>? AscendTick { get; set; }

    /// <summary>신전 상태2 설정 뒤 실제 이름/채팅 알림을 표시한다.</summary>
    public Action<uint>? PlayerLeavingNotice { get; set; }

    /// <summary>신전 event3의 현재 플레이어와 다른 소유자 섬 개수 조회다. 반환은 원본처럼 버린다.</summary>
    public Func<uint, uint>? CountForeignOwnedIslands { get; set; }

    /// <summary>신전 이탈 패킷의 섬 번호를 조회한다.</summary>
    public Func<float, float, uint>? IslandNumber { get; set; }

    /// <summary>형식·신전·섬 번호와 1 payload를 실제 송신 경로에 넘긴다.</summary>
    public Action<int, uint>? RequestLeave { get; set; }

    /// <summary>event4의 지역 번호를 조회한다.</summary>
    public Func<float, float, uint>? RegionNumber { get; set; }

    /// <summary>전달받은 두 통지 토큰을 처리한다.</summary>
    public Action<uint, uint>? RemoveAnimation { get; set; }

    /// <summary>피해 시 지면 피해 사슬의 실제 몸체다.</summary>
    public Action<float, float>? DamageGround { get; set; }

    /// <summary>실제 가상 +98 피해/HP 처리다.</summary>
    public Func<int, uint, int, uint, int>? HitPoints { get; set; }

    /// <summary>건설 프로세스 번호의 현재 부착 프로세스를 조회한다.</summary>
    public Func<int, uint, int>? FindAttached { get; set; }

    /// <summary>건설 프로세스가 없는 abstract 객체의 실제 건설 시작이다.</summary>
    public Action<int, float>? StartConstruction { get; set; }

    /// <summary>사건3/count0의 실제 그림·건설·종속쌍이다.</summary>
    public Action<int, float>? BeginFactoryUpgrade { get; set; }

    /// <summary>사건3/count양수의 실제 완료·통지다.</summary>
    public Func<int, float>? FinishFactoryUpgrade { get; set; }

    /// <summary>사건5의 상위 레벨 실제 플레어다.</summary>
    public Action<int, int, uint>? FactoryFlare { get; set; }

    /// <summary>신전의 상태 WORD와 특정 TYPE 통지를 같은 실제 부모로 실행한다.</summary>
    public Action<int, ushort>? State { get; set; }

    /// <summary>event3의 소비 위치에서 현재 값을 조회한다. 독립 입력은 상태 값을 쓴다.</summary>
    public Func<bool>? SuppressLeaveRequest { get; set; }

    /// <summary>event4의 실제 지역 조회·Descend 명령 큐다. 독립 기존 입력만 아래 지역/애니메이션 갈고리를 사용한다.</summary>
    public Action<float, float>? Descend { get; set; }

    /// <summary>공장의 실제 현재 가상80이며 독립 입력만 기존 값을 쓴다.</summary>
    public Func<int, int>? VirtualCount { get; set; }

    /// <summary>효과 묶음의 얕은 사본을 만든다. 외부 재연결을 캡처된 장치와 구별한다.</summary>
    internal AssetRegularHooks Copy() => (AssetRegularHooks)MemberwiseClone();
}

/// <summary>선택되지 않은 프레임/난수 장치를 선행 조회하지 않는 신전 장치 묶음이다.</summary>
/// <remarks>2026-12-13 2.023에서 R4-4남음2 Damageable 전체 몸체용으로 추가했다. 근거: cpppj <c>o/RawAssetRegular.h</c>의 <c>VortexRegularDevices</c>.</remarks>
public sealed class VortexRegularDevices
{
    /// <summary>같은 실제 Frame 지정기다.</summary>
    public Action<int, int, uint>? Frame { get; set; }

    /// <summary>같은 현재 TYPE/글자 구간의 프레임 진행기다.</summary>
    public Action<int, int, uint>? Advance { get; set; }

    /// <summary>선택 시 같은 단일 게임 난수를 소비한다.</summary>
    public Func<uint, uint>? Random { get; set; }
}
