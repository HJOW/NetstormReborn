// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawGameAuxState 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>
/// 게임 보조 영역의 실제 전역 값을 나누며 목록·호스트가 참조한다
/// (cpppj <c>o/RawGameAuxState.h</c>의 <c>RawGameAuxState</c>).
/// </summary>
/// <remarks>2026-11-04 F2c-11에서 추가했다. 같은 주소를 고정하는 게임 데이터 owner 주소이며 세션 조립(F3) 때 연결한다.</remarks>
public sealed partial class RawGameAuxState
{
    /// <summary>공통 패킷 버퍼·헤더·압축 누적 상태다. 월드 교체와 일반 준비에서도 유지한다.</summary>
    public RawSquidTransmissionState SquidTransmission { get; } = new();

    /// <summary>005950ac의 값이다. 시작이 많은 간헐천 부분을 읽는다.</summary>
    public uint OrdinaryGeysers { get; set; }

    /// <summary>005950b0의 값이다. 486bc0의 미복원 프레임 입력이다.</summary>
    public uint GeyserFrameFlag { get; set; }

    /// <summary>00595090의 값이다. 저장 상태 읽기의 현재 출력 주소 소스다.</summary>
    public uint SavedGeyserCount { get => SavedGeyserCountBox.Value; set => SavedGeyserCountBox.Value = value; }
    /// <summary>저장 reader와 스펠 수가 공유하는 같은00595090 DWORD다. 현재 부분 read도 즉시 보인다.</summary>
    public UIntBox SavedGeyserCountBox { get; } = new();

    /// <summary>일반 시작의 스펠 수는 저장 reader의 같은00595090 DWORD를 직접 읽고 쓴다.</summary>
    public uint SpellCount { get => SavedGeyserCountBox.Value; set => SavedGeyserCountBox.Value = value; }
    /// <summary>일반 Login과 저장 reader가 함께 빌리는 실제 스펠 수 주소다.</summary>
    public UIntBox SpellCountBox => SavedGeyserCountBox;
    /// <summary>005950d0의 별도 BSS 게임 시각 예약이며 Session 교체에서 초기화하지 않는다.</summary>
    public double SpellDeadline { get => SpellDeadlineBox.Value; set => SpellDeadlineBox.Value = value; }
    /// <summary>일반 시작의 게임 시각180초 예약을 같은 주소에 쓰는 실제 owner다.</summary>
    public DoubleBox SpellDeadlineBox { get; } = new();

    /// <summary>005950b8의 게임 시각 별도 8바이트 기한이다.</summary>
    public double GeyserDeadline { get; set; }

    /// <summary>005950c0의 원문 정리 작업 별도 8바이트다.</summary>
    public double CleanupDeadline { get; set; }

    /// <summary>005950c8의 b8과 별개인 게임 프레임 기한이다.</summary>
    public double SecondaryGeyserDeadline { get; set; }

    /// <summary>00595358의 그리기·받침 부모가 읽는 별도 게임 기한이다. 무승부 수신이 같은 저장소를 직접 갱신하므로 필드로 둔다.</summary>
    /// <remarks>고정 0x6f가 같은 현재 값을 바꾸므로 임시 사본 복사·복원을 하지 않는다. 2026-12-01 H-1f1b21b1에서 속성에서 필드로 바꿨다.</remarks>
    public double ScheduledDrawDeadline;

    /// <summary>0059508c의 실제 Pop·소멸 집계 부호 있는 비용 DWORD다.</summary>
    public int TotalCost { get => TotalCostBox.Value; set => TotalCostBox.Value = value; }
    /// <summary>장기 PostPop/삭제가 같은 signed 비용 DWORD를 직접 빌린다.</summary>
    public IntBox TotalCostBox { get; } = new();

    /// <summary>00595088의 보상·로컬 간헐천이 직접 공유하는 부호 있는 물리 값이다. 0.571에서 상자 공유로 바꿨다.</summary>
    public int ResourcePool { get => _resourcePoolBox.Value; set => _resourcePoolBox.Value = value; }

    /// <summary>같은 자원 signed DWORD를 빌리는 공유 owner다. 0.571에서 추가됐다.</summary>
    public IntBox ResourcePoolBox => _resourcePoolBox;

    /// <summary>같은 자원 DWORD를 빌리는 상자다. 0.571에서 추가됐다.</summary>
    private readonly IntBox _resourcePoolBox = new();

    /// <summary>로그인·폭탄의 부호 없는 조회에 쓰는 명시 비트 변환이다.</summary>
    /// <returns>같은 DWORD의 비트다.</returns>
    public uint ResourcePoolBits()
    {
        return unchecked((uint)ResourcePool);
    }

    /// <summary>다른 원문의 참조와 별칭 없이 같은 DWORD를 쓴다.</summary>
    /// <param name="value">쓸 비트다.</param>
    public void StoreResourcePoolBits(uint value)
    {
        ResourcePool = unchecked((int)value);
    }

    /// <summary>005424bc의 보상·로그인·전투 옵션이 공유하는 초기 25 DWORD다. 0.571에서 상자 공유로 바꿨다.</summary>
    public uint RefundPercent { get => _refundPercentBox.Value; set => _refundPercentBox.Value = value; }

    /// <summary>같은 보상 비율 DWORD를 빌리는 공유 owner다. 0.571에서 추가됐다.</summary>
    public UIntBox RefundPercentBox => _refundPercentBox;

    /// <summary>같은 보상 비율 DWORD를 빌리는 상자다. 최초 25를 한 번만 소유한다. 0.571에서 추가됐다.</summary>
    private readonly UIntBox _refundPercentBox = new() { Value = 25u };

    /// <summary>005453e4의 줍기 뒤 관문이 읽는 같은 DWORD의 raw 값이다.</summary>
    public int AllowAnyCapture { get; set; }

    /// <summary>005c8bb0의 실제 FarmCluster 모드이며 로그인의 bb4와 다르다.</summary>
    public uint Archipelago { get => ArchipelagoBox.Value; set => ArchipelagoBox.Value = value; }
    /// <summary>로그인/옵션/생성이같은FarmCluster모드DWORD를빌린다.</summary>
    public UIntBox ArchipelagoBox { get; } = new();

    /// <summary>00540a2c의 현재 생성·Zone 보정 DWORD다. 설정 뒤 최초 1이며 세션 교체로 새 값을 쓰지 않는다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj o/RawGameAuxState.h TerrainEnabled.</remarks>
    public uint TerrainEnabled { get => TerrainEnabledBox.Value; set => TerrainEnabledBox.Value = value; }
    /// <summary>Zone/생성이공유하는최초1의같은전체DWORD다.</summary>
    public UIntBox TerrainEnabledBox { get; } = new() { Value = 1 };

    /// <summary>0054264c의 현재 밀도 하한이다. 난수 범위를 계산하는 시점의 같은 signed DWORD다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj o/RawGameAuxState.h ArchipelagoMinimum.</remarks>
    public int ArchipelagoMinimum { get => ArchipelagoMinimumBox.Value; set => ArchipelagoMinimumBox.Value = value; }
    /// <summary>옵션밀도와생성이공유하는최초15의signed하한이다.</summary>
    public IntBox ArchipelagoMinimumBox { get; } = new() { Value = 15 };

    /// <summary>00542650의 현재 밀도 상한이다. 최초 35와 이후 원문 writer의 현재값을 구별한다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj o/RawGameAuxState.h ArchipelagoMaximum.</remarks>
    public int ArchipelagoMaximum { get => ArchipelagoMaximumBox.Value; set => ArchipelagoMaximumBox.Value = value; }
    /// <summary>옵션밀도와생성이공유하는최초35의signed상한이다.</summary>
    public IntBox ArchipelagoMaximumBox { get; } = new() { Value = 35 };

    /// <summary>005c8bb4의 강제 밀도이며 bb0 결과와 별개다. 로그인과 생성 root가 같은 현재 DWORD를 읽는다.</summary>
    /// <remarks>2026-11-12 0.453에서 지형 바인딩 입력 결선용으로 추가했다. 근거: cpppj o/RawGameAuxState.h ArchipelagoPercent.</remarks>
    public uint ArchipelagoPercent { get => ArchipelagoPercentBox.Value; set => ArchipelagoPercentBox.Value = value; }
    /// <summary>로그인설정과생성밀도가공유하는강제밀도DWORD다.</summary>
    public UIntBox ArchipelagoPercentBox { get; } = new();

    /// <summary>00541204의 현재 조각 타입이다. 패턴·Player 범위·지형을 공유한다. 비Native 독립 세션도 같은 107을 쓴다.</summary>
    /// <remarks>2026-11-12 0.455에서 Generate 라이브 연결용으로 추가했다. 근거: cpppj RawCampaignSession.cpp 621~622행 localPiece(107).</remarks>
    public uint PuzzlePieceType { get; set; } = 107u;

    /// <summary>005c848c의 공통 소멸이 따로 기록하는 최근 소실 X다.</summary>
    public float LostX { get => LostXBox.Value; set => LostXBox.Value = value; }
    /// <summary>실제 삭제와 GameAux가 같은 손실 X 비트를 공유한다.</summary>
    public FloatBox LostXBox { get; } = new();

    /// <summary>005c8490의 최근 소실 Y이며 정리가 X보다 먼저 둔다.</summary>
    public float LostY { get => LostYBox.Value; set => LostYBox.Value = value; }
    /// <summary>실제 삭제와 GameAux가 같은 손실 Y 비트를 공유한다.</summary>
    public FloatBox LostYBox { get; } = new();

    /// <summary>00540bdc의 초기 2000 부호 있는 정수이며 타입 비용과는 float로 변환해 둔다.</summary>
    public int DefaultSp { get; set; } = 2000;

    /// <summary>00541240의 실제 현재 간헐천 타입이며 호스트 pollType이 같은 주소를 고정한다. 주소 빌림은 같은 상자를 쓴다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 상자 공유로 바꿨다.</summary>
    public uint GeyserType
    {
        get => _geyserTypeBox.Value;
        set => _geyserTypeBox.Value = value;
    }

    /// <summary>같은 간헐천 타입 DWORD의 공유 owner다. 호스트 pollType이 이 주소를 고정한다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public UIntBox GeyserTypeBox => _geyserTypeBox;

    /// <summary>같은 간헐천 타입 DWORD를 빌리는 상자다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    private readonly UIntBox _geyserTypeBox = new() { Value = 122u };

    /// <summary>두 보호 PE의 최초 ProcessForm 번호이며 일반 World 준비에서도 유지한다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public uint ProcessFormType
    {
        get => _processFormTypeBox.Value;
        set => _processFormTypeBox.Value = value;
    }

    /// <summary>같은 ProcessForm 번호 DWORD의 공유 owner다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public UIntBox ProcessFormTypeBox => _processFormTypeBox;

    /// <summary>같은 ProcessForm 번호 DWORD를 빌리는 상자다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    private readonly UIntBox _processFormTypeBox = new() { Value = 2u };

    /// <summary>두 Create·검색에서 읽는 현재 감시 Form DWORD다. 일반 World 초기화에서도 현재 번호를 유지한다.</summary>
    public uint DependFormType { get => DependFormTypeBox.Value; set => DependFormTypeBox.Value = value; }

    /// <summary>00541074/CD0051c964의 같은 장기 현재 타입 주소다. 소비자에게 이 상자를 빌려 준다.</summary>
    public UIntBox DependFormTypeBox { get; } = new() { Value = 1u };

    /// <summary>일반 절차 번호의 실제 초기 DWORD다. 일반 World 준비에서도 유지한다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public uint RegularProcessType
    {
        get => _regularProcessTypeBox.Value;
        set => _regularProcessTypeBox.Value = value;
    }

    /// <summary>같은 일반 절차 번호 DWORD의 공유 owner다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public UIntBox RegularProcessTypeBox => _regularProcessTypeBox;

    /// <summary>같은 일반 절차 번호 DWORD를 빌리는 상자다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    private readonly UIntBox _regularProcessTypeBox = new() { Value = 46u };

    /// <summary>공유 절차 번호의 실제 초기 DWORD다. 일반 World 준비에서도 유지한다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public uint SharedRegularProcessType
    {
        get => _sharedRegularProcessTypeBox.Value;
        set => _sharedRegularProcessTypeBox.Value = value;
    }

    /// <summary>같은 공유 절차 번호 DWORD의 공유 owner다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public UIntBox SharedRegularProcessTypeBox => _sharedRegularProcessTypeBox;

    /// <summary>같은 공유 절차 번호 DWORD를 빌리는 상자다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    private readonly UIntBox _sharedRegularProcessTypeBox = new() { Value = 61u };

    /// <summary>절차 상한의 실제 초기 DWORD다. 일반 World 준비에서도 유지한다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public uint ProcessTypeEnd
    {
        get => _processTypeEndBox.Value;
        set => _processTypeEndBox.Value = value;
    }

    /// <summary>같은 절차 상한 DWORD의 공유 owner다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public UIntBox ProcessTypeEndBox => _processTypeEndBox;

    /// <summary>같은 절차 상한 DWORD를 빌리는 상자다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    private readonly UIntBox _processTypeEndBox = new() { Value = 63u };

    /// <summary>발사 애니메이션 절차의 실제 초기 DWORD다. 일반 World 준비에서도 유지한다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public uint FireAnimationProcessType
    {
        get => _fireAnimationProcessTypeBox.Value;
        set => _fireAnimationProcessTypeBox.Value = value;
    }

    /// <summary>같은 발사 번호 DWORD의 공유 owner다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public UIntBox FireAnimationProcessTypeBox => _fireAnimationProcessTypeBox;

    /// <summary>0054112c의 현재 소리 프로세스 역할 번호다. 미션 교체에서47로 다시 쓰지 않는다.</summary>
    public uint SoundProcessType { get => SoundProcessTypeBox.Value; set => SoundProcessTypeBox.Value = value; }

    /// <summary>소리 프로세스와 부착이 같은 주소로 빌리는 현재 역할DWORD다.</summary>
    public UIntBox SoundProcessTypeBox { get; } = new() { Value = 47u };
    /// <summary>EvilRay 생성자가 등록 앞에 읽는 장기 프로세스 TYPE다.</summary>
    public UIntBox EvilRayProcessTypeBox { get; } = new() { Value = 10u };
    /// <summary>입자 생성자가 공통 부착 뒤 읽는 장기 원천 DWORD다.</summary>
    public UIntBox ParticleSourceBox { get; } = new();
    /// <summary>불꽃 표시 생성자가 매번 읽는 장기 프로세스 TYPE다.</summary>
    public UIntBox FieryTailProcessTypeBox { get; } = new() { Value = 11u };
    /// <summary>건설 Streak 생성과 도착 삭제가 공유하는 장기 프로세스 TYPE다.</summary>
    public UIntBox StreakProcessTypeBox { get; } = new() { Value = 12u };

    /// <summary>같은 발사 번호 DWORD를 빌리는 상자다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    private readonly UIntBox _fireAnimationProcessTypeBox = new() { Value = 35u };

    /// <summary>회전 애니메이션 절차의 실제 초기 DWORD다. 일반 World 준비에서도 유지한다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public uint RotateAnimationProcessType
    {
        get => _rotateAnimationProcessTypeBox.Value;
        set => _rotateAnimationProcessTypeBox.Value = value;
    }

    /// <summary>같은 회전 번호 DWORD의 공유 owner다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    public UIntBox RotateAnimationProcessTypeBox => _rotateAnimationProcessTypeBox;

    /// <summary>같은 회전 번호 DWORD를 빌리는 상자다. 2026-11-07 F2d 프로세스 호스트 저장소 껍데기 이식에서 추가됐다.</summary>
    private readonly UIntBox _rotateAnimationProcessTypeBox = new() { Value = 36u };

    /// <summary>005411dc의 같은 현재 지형 타입이며 지역 조회·진단이 빌린다.</summary>
    public uint TerrainType { get; set; } = 97u;

    /// <summary>0054123c의 같은 현재 가장자리 농장 타입이다.</summary>
    public uint EdgeFarmType { get; set; } = 121u;

    /// <summary>00542654의 현재 공백·육지·분할 범위에 속한 생성 값이며 같은 주소를 둔다.</summary>
    public int WorldGeyserMargin { get => WorldGeyserMarginBox.Value; set => WorldGeyserMarginBox.Value = value; }
    /// <summary>지형 성장·간헐천 배치가 같은 현재00542654를 읽고 쓰는 실제 signed DWORD다.</summary>
    public IntBox WorldGeyserMarginBox { get; } = new() { Value = 2 };

    /// <summary>005411e8·00541338·005411ec·0054133c의 현재 나무 둘·유적·나무 셋·기념물 순서다.</summary>
    public uint[] WorldDecorationTypes { get; } = [100u, 184u, 101u, 185u];

    /// <summary>005467bc의 구독자 별도 표시 DWORD다.</summary>
    public uint SubscriberMarker { get; set; }

    /// <summary>005ca8f0의 같은 현재 0·1이며 생성·HP·축소가 상태 정리를 공유한다.</summary>
    public bool PriestQuarterHp { get => PriestQuarterHpBox.Value; set => PriestQuarterHpBox.Value = value; }

    /// <summary>공장이 같은 현재 약화 전역을 빌리는 장기 owner다.</summary>
    public BoolBox PriestQuarterHpBox { get; } = new();

    /// <summary>005412d0의 현재 사제 TYPE이며 일반 월드 준비에서도 유지한다.</summary>
    public UIntBox PriestTypeBox { get; } = new() { Value = 158u };

    /// <summary>005412ec의 현재 받침 TYPE이며 HP 검사 예외가 읽는다.</summary>
    public UIntBox DaisTypeBox { get; } = new() { Value = 165u };

    /// <summary>005412f0의 현재 룬 TYPE이며 의식과 룬 후처리가 같은 주소를 빌린다.</summary>
    public UIntBox RuneTypeBox { get; } = new() { Value = 166u };

    /// <summary>00541244·48·4c의 현재 신전 TYPE이며 AI 건설과 메뉴가 같은 세 값을 읽는다.</summary>
    /// <remarks>cpppj RawCampaignSession의 tutorialTypes를 공통 전역 소유자에 둔다.</remarks>
    public uint[] TempleTypes { get; } = [123u, 124u, 125u];

    /// <summary>0054126c의현재133이며 신전 기본제품/이동 선택이 같은 장기 주소를 빌린다.</summary>
    public UIntBox TempleProductTypeBox { get; } = new() { Value = 133u };

    /// <summary>00541344의현재187이며 고갈된 타입의 이동/전달이 같은 장기 주소를 빌린다.</summary>
    public UIntBox EmptyCarrierTypeBox { get; } = new() { Value = 187u };

    /// <summary>005412c8의현재156이며 크리스탈 크랩 이동/내용물이 같은 장기 주소를 빌린다.</summary>
    public UIntBox RainWalkerTypeBox { get; } = new() { Value = 156u };

    /// <summary>00541274의현재135이며 벌프 이동/삭제 드롭이 같은 장기 주소를 빌린다.</summary>
    public UIntBox BulfTypeBox { get; } = new() { Value = 135u };

    /// <summary>005410d0의현재24이며 Dude 이동/정기/통지가 같은 장기 주소를 빌린다.</summary>
    public UIntBox DudePathTypeBox { get; } = new() { Value = 24u };
    /// <summary>0055a4fc의 signed 공급원 순환 DWORD이며 Session 생성/반납으로 초기화하지 않는다.</summary>
    public UIntBox DudeProviderIndexBox { get; } = new();

    /// <summary>00541280의 현재 더스트 데빌 TYPE이며 비행/드롭 판정이 함께 읽는다. 0.576에서 추가됐다.</summary>
    public UIntBox WindFlyerTypeBox { get; } = new() { Value = 138u };

    /// <summary>005412f4의 현재 보호막 역할이며 사제 보호막 조회와 생성이 같은 현재 DWORD를 읽는다. 0.581에서 추가됐다.</summary>
    public uint PriestForcefieldType { get => PriestForcefieldTypeBox.Value; set => PriestForcefieldTypeBox.Value = value; }

    /// <summary>같은 보호막 역할 DWORD를 빌리는 공유 owner다. 0.581에서 추가됐다.</summary>
    public UIntBox PriestForcefieldTypeBox { get; } = new() { Value = 167u };

    /// <summary>00541298의 현재 맨 오 워 TYPE이며 비행/삭제가 공유한다. 0.576에서 추가됐다.</summary>
    public UIntBox RainFlyerTypeBox { get; } = new() { Value = 144u };

    /// <summary>005326c0의 실제 현재 피해 사건 번호이며 장기 Handle이 현재 비교 위치에서 빌린다. 0.576에서 추가됐다.</summary>
    public uint DamageRegularEvent { get => DamageRegularEventBox.Value; set => DamageRegularEventBox.Value = value; }

    /// <summary>같은 피해 사건 번호 DWORD를 빌리는 공유 owner다. 0.576에서 추가됐다.</summary>
    public UIntBox DamageRegularEventBox { get; } = new() { Value = 6699u };


    /// <summary>005412e8의 현재 제단 TYPE이며 보상/HP가 같은 주소에서 읽는다. 0.571에서 추가됐다.</summary>
    public UIntBox AltarTypeBox { get; } = new() { Value = 164u };

    /// <summary>005412a4의 현재 레인 바리케이드 TYPE이며 보상/일반 삭제가 공유한다. 0.571에서 추가됐다.</summary>
    public UIntBox RainBlockerTypeBox { get; } = new() { Value = 147u };

    /// <summary>005411c0의 현재 내부 표식 TYPE이며 펜스 생성/삭제가 공유한다. 0.589에서 추가됐다. (R4-1 펜스 정리 효과)</summary>
    public UIntBox FenceMarkerTypeBox { get; } = new() { Value = 90u };

    /// <summary>00541300의 현재 화면 포스 필드 TYPE이며 펜스 생성/연결선 정리가 공유한다. 0.589에서 추가됐다. (R4-1 펜스 정리 효과)</summary>
    public UIntBox FenceShieldTypeBox { get; } = new() { Value = 170u };

    /// <summary>005412b0의 현재 성장형 TYPE이며 비용 별칭/환불 제외를 선택한다. 0.571에서 추가됐다.</summary>
    public UIntBox GrowingRainBlockerTypeBox { get; } = new() { Value = 150u };

    /// <summary>005412c0의 현재 너겟 TYPE이며 보상 환불의 전액 단가 관문이다. 같은 장기 owner를 후속 운반/채집 소비자가 빌린다. 0.570에서 추가됐다.</summary>
    public uint NuggetType
    {
        get => _nuggetTypeBox.Value;
        set => _nuggetTypeBox.Value = value;
    }

    /// <summary>같은 너겟 TYPE DWORD의 공유 owner다. Content 상태가 이 주소를 별칭으로 빌린다. 0.570에서 추가됐다.</summary>
    public UIntBox NuggetTypeBox => _nuggetTypeBox;

    /// <summary>같은 너겟 TYPE DWORD를 빌리는 상자다. 최초 154를 한 번만 소유하고 Session 재대여로 덮어쓰지 않는다. 0.570에서 추가됐다.</summary>
    private readonly UIntBox _nuggetTypeBox = new() { Value = 154u };

    /// <summary>0052ed78/79/7c의 현재 1bh 생성자 바이트·바이트·워드이며 수신 등록 메타데이터와 별개다. 직접 Join도 같은 현재 생성자 헤더를 읽고 등록표로 대체하지 않는다.</summary>
    /// <remarks>2026-11-11 0.355에서 cpppj HEAD의 JoinTestBattle 생성자 헤더(`battleStartPeerHeader_`)를 반영했다. 월드·세션 교체로 초기화하지 않는다.</remarks>
    public FormPacketHeader BattleStartPeerHeader { get; set; } = new(0x1b, 1, 38);

    /// <summary>기존 지역 목록을 비어 있는 입력으로 되돌리며 실제 정리 전체가 아니다.</summary>
    public void ResetForGeneralWorld()
    {
        OrdinaryGeysers = 0;
        TotalCost = 0;
        ResourcePool = 0;
        RefundPercent = 25;
        AllowAnyCapture = 0;
        Archipelago = 0;
        LostX = 0.0f;
        LostY = 0.0f;
        GeyserType = 122;
        PriestQuarterHp = false;
    }

    /// <summary>실제 값 저장은 Y를 X보다 먼저 실행하며 일반 비움 0과 구별한다.</summary>
    public void ResetLostPositionForCleanup()
    {
        LostY = BitConverter.UInt32BitsToSingle(0xc61c4000u);
        LostX = BitConverter.UInt32BitsToSingle(0xc61c4000u);
    }
}
