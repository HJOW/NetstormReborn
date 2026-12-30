// 원본 10.78 의 게임 보조 전역(현재 TYPE 번호·모드·장부·기한 등)을 클라이언트 수명으로 한 번만 소유하는 모듈이다.
// 원본은 각 값이 .data/BSS 의 고정 DWORD/float/double 이고, 생성·Pop·보상·HP·지형 등 여러 소비자가 같은 주소를 직접 읽고 쓴다.
// 웹도 소비자마다 사본을 만들지 않고 이 객체 하나를 빌린다. 세션/미션 생성·반납으로 다시 만들지 않으며, 원본 일반 월드 준비에 해당하는 일부 값만 resetForGeneralWorld 가 되돌린다.
// 근거: cpppj `o/RawGameAuxState.h`(커밋 886f2d23). 초기값은 보호 원본 originals/Netstorm.exe 의 .data(초기화 영역)·BSS(0)와 같다(tests/game-aux-state.test.mjs 가 PE 를 읽어 대조).
// E567의 애니메이션 송신 소비자가 공통 전송 버퍼/압축 전역도 같은 owner에서 빌린다. CD 10.72 주소는 다루지 않는다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-11-05 WB04-C2, 2026-11-16 WB04-E567: 애니메이션 TYPE·헤더·공통 전송 owner 연결)
import { createSquidTransmissionState } from './raw-squid-transmission.js';

// 필드 폭 종류이다: u8(부호 없는 BYTE), u32(부호 없는 DWORD), i32(signed DWORD), f32(float), f64(double), bool(원본 0/1 바이트). (2026-11-05 WB04-C2)
const KIND_CHECKS = Object.freeze({
    // 0~255 정수만 받는다.
    u8: (value) => {
        if (!Number.isInteger(value) || value < 0 || value > 255) throw new RangeError('부호 없는 BYTE 범위 오류');
        return value;
    },
    // 0~0xffffffff 정수만 받는다.
    u32: (value) => {
        if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) throw new RangeError('부호 없는 DWORD 범위 오류');
        return value;
    },
    // signed 32비트 정수만 받는다.
    i32: (value) => {
        if (!Number.isInteger(value) || value < -0x80000000 || value > 0x7fffffff) throw new RangeError('signed DWORD 범위 오류');
        return value;
    },
    // 수를 float32 로 반올림해 저장한다.
    f32: (value) => {
        if (typeof value !== 'number') throw new TypeError('float 값은 수여야 합니다.');
        return Math.fround(value);
    },
    // double 은 수를 그대로 저장한다.
    f64: (value) => {
        if (typeof value !== 'number') throw new TypeError('double 값은 수여야 합니다.');
        return value;
    },
    // 원본 0/1 값이며 boolean 만 받는다.
    bool: (value) => {
        if (typeof value !== 'boolean') throw new TypeError('bool 값은 boolean 이어야 합니다.');
        return value;
    },
});

// 보조 전역 필드 표이다: [이름, 원본 10.78 주소, 폭, 초기값, 대응 타입 이름(TYPE 번호 칸만), 설명].
// 초기값은 PE .data 의 값이고 BSS 는 0 이다. 대응 타입 이름은 웹 타입 표(TYPE_LOAD_ORDER·PROCESS_TYPE_NAMES·내장 Form)와 맞춰 본 이름이다. (2026-11-05 WB04-C2)
export const GAME_AUX_FIELDS = Object.freeze([
    // 공급자 보행의 현재 순환 인덱스이며 같은 Client의 다음 미션에도 유지한다.
    ['dudeProviderIndex', 0x0055a4fc, 'i32', 0, null, '공급자 보행 순환 인덱스'],
    ['ordinaryGeysers', 0x005950ac, 'u32', 0, null, 'Start 가 moreGeysers 의 부정을 쓴다'],
    ['geyserFrameFlag', 0x005950b0, 'u32', 0, null, '486bc0 의 미복원 프레임 입력'],
    ['savedGeyserCount', 0x00595090, 'u32', 0, null, '저장 상태 읽기 tail[0] 의 출력 저장소'],
    ['geyserDeadline', 0x005950b8, 'f64', 0, null, '간헐천 게임 시각 기한'],
    ['cleanupDeadline', 0x005950c0, 'f64', 0, null, '원문 정리가 쓰는 별도 기한(의미 미확정)'],
    ['secondaryGeyserDeadline', 0x005950c8, 'f64', 0, null, 'b8 과 별개인 게임 프레임 기한'],
    ['spellDeadline', 0x005950d0, 'f64', 0, null, '주문 재생성의 별도 게임 시각 기한'],
    ['incomePrimed', 0x00595124, 'u32', 0, null, '최초 SP 기한의 지급 준비 상태'],
    ['scheduledDrawDeadline', 0x00595358, 'f64', 0, null, 'Draw/Dais 부모가 읽는 게임 기한'],
    ['battleFinishFrames', 0x0055a44c, 'u8', 0, null, '일반 전투 종료 프레임의 signed 비교·BYTE 대기'],
    ['totalCost', 0x0059508c, 'i32', 0, null, 'Pop/삭제 장부의 signed 비용'],
    ['resourcePool', 0x00595088, 'i32', 0, null, '보상/지역 간헐천이 공유하는 signed 자원'],
    ['refundPercent', 0x005424bc, 'u32', 25, null, '보상/로그인/전투 옵션이 공유하는 환불 비율'],
    ['allowAnyCapture', 0x005453e4, 'i32', 0, null, 'atol 결과와 pickup 비0 관문(raw)'],
    ['archipelago', 0x005c8bb0, 'u32', 0, null, 'FarmCluster 군도 모드'],
    ['terrainEnabled', 0x00540a2c, 'u32', 1, null, '생성/Zone 보정 DWORD'],
    ['archipelagoMinimum', 0x0054264c, 'i32', 15, null, '군도 밀도 하한'],
    ['archipelagoMaximum', 0x00542650, 'i32', 35, null, '군도 밀도 상한'],
    ['archipelagoPercent', 0x005c8bb4, 'u32', 0, null, '강제 군도 밀도'],
    ['lostX', 0x005c848c, 'f32', 0, null, '공통 삭제가 소리 뒤 기록하는 최근 손실 X'],
    ['lostY', 0x005c8490, 'f32', 0, null, '최근 손실 Y'],
    ['defaultSp', 0x00540bdc, 'i32', 2000, null, '기본 SP(TYPE.cost 에는 float 로 변환)'],
    ['geyserType', 0x00541240, 'u32', 122, 'geyser', '현재 간헐천 TYPE'],
    // 생성·프레임·수신 공장이 같은 장기 DWORD를 매번 읽는 세 애니메이션 부모 TYPE이다. (2026-11-16 WB04-E567)
    ['sunArcherType', 0x00541174, 'u32', 71, 'sunArcher', '썬 디스크 발사기의 현재 TYPE'],
    // 애시드 탐색과 비행체가 공유하는 썬 비행체의 장기 TYPE이다.
    ['sunFlyerType', 0x0054117c, 'u32', 73, 'sunFlyer', '현재 썬 비행체 TYPE'],
    ['sunCannonType', 0x00541258, 'u32', 128, 'sunCannon', '썬 캐논의 현재 TYPE'],
    // 상태 타이머의 펜스 재구성이 같은 장기 DWORD를 재조회한다. (2026-11-16 WB04-E585)
    ['sunFenceType', 0x00541278, 'u32', 136, 'sunFence', '썬 바리케이드의 현재 TYPE'],
    // 직접 피해 주문 등 여러 소비자가 같은 장기 효과 TYPE를 현재 위치에서 읽는다.
    ['windFlyerType', 0x00541280, 'u32', 138, 'windFlyer', '현재 더스트 데빌 TYPE'],
    ['gravityEffectType', 0x00541310, 'u32', 174, 'GravitationEffect', '현재 그라비테이션 효과 TYPE'],
    ['meteorEffectType', 0x0054131c, 'u32', 177, 'MeteorEffect', '현재 미티어 효과 TYPE'],
    // 상태WORD 변경 뒤 표면 통지를 선택하는 같은 장기 DWORD다. (2026-11-16 WB04-E589)
    ['stateNotifyType', 0x005411a0, 'u32', 82, 'bridge', '상태 변경의 현재 표면 통지 TYPE'],
    ['windArcherType', 0x00541288, 'u32', 140, 'windArcher', '크로스보우의 현재 TYPE'],
    // 주문과 다른 비행 소비자가 장기 보조 owner의 같은 번호를 읽는다.
    ['rainFlyerType', 0x00541298, 'u32', 144, 'rainFlyer', '현재 맨 오 워 TYPE'],
    // 운반체 세 종류는 애시드의 높이별 영역 탐색이 각각 현재 값을 읽는다.
    ['sunBalloonType', 0x00541214, 'u32', 111, 'sunBalloon', '현재 썬 풍선 TYPE'],
    ['windBalloonType', 0x0054128c, 'u32', 141, 'windBalloon', '현재 윈드 풍선 TYPE'],
    ['rainBalloonType', 0x005412a0, 'u32', 146, 'rainBalloon', '현재 레인 풍선 TYPE'],
    ['bulfType', 0x00541274, 'u32', 135, 'bulf', '현재 벌프 TYPE'],
    ['rainWalkerType', 0x005412c8, 'u32', 156, 'rainWalker', '현재 크리스탈 크랩 TYPE'],
    ['priestForcefieldType', 0x005412f4, 'u32', 167, 'forceField', '현재 사제 보호막 TYPE'],
    ['damageRegularEvent', 0x005326c0, 'u32', 6699, null, '피해Regular의현재사건번호'],
    // 장기 Damageable의 건설 재시도 분기가 소비 위치마다 읽는 현재 사건 번호다. (2026-12-07 WB04-E1824)
    ['constructionRegularEvent', 0x005326c4, 'u32', 6700, null, '건설재시도Regular의현재사건번호'],
    ['dudePathType', 0x005410d0, 'u32', 24, 'dudeProcessType', '인간형 이동의 현재 프로세스 TYPE'],
    // Path 수신 trace가 공통 로그 임계값과 구별해 읽는 현재 signed 수준이다. (2026-11-16 WB04-E568)
    ['pathTraceLevel', 0x00540c68, 'i32', 99, null, '경로 수신의 현재 로그 수준'],
    ['fieryTailProcessType', 0x0054109c, 'u32', 11, 'fieryTailSystemProcessType', '불꽃 꼬리 생성자의 부착 TYPE'],
    ['streakProcessType', 0x005410a0, 'u32', 12, 'streakSystemProcessType', 'Teleport 생성·표시 부착·도착 삭제 TYPE'],
    ['regularProcessType', 0x00541128, 'u32', 46, 'regularProcessType', '일반 예약(Regular) 생성과 종속 조회 TYPE'],
    // 소리/내용물 타이머가 실제 부착 때 같은 현재 DWORD를 읽는다. 일반 대여/reset은47로 되돌리지 않는다. (2026-11-16 WB04-E571)
    ['soundProcessType', 0x0054112c, 'u32', 47, 'soundProcessType', '소리/내용물 프로세스의 현재 부착 TYPE'],
    // Session 생성자가 건설/미사일/운반의 실제 현재 값을 같은 Client owner에서 빌린다. (2026-11-16 WB04-E572)
    ['constructionProcessType', 0x005410e8, 'u32', 30, 'constructionProcessType', '건설/볼텍스 프로세스의 현재 부착 TYPE'],
    ['constructionBlocked', 0x00558e74, 'u32', 0, null, '현재 건설 수신 차단 DWORD'],
    ['constructionDisplaceGenus', 0x005325b4, 'u32', 0x10444200, null, '건설/경로/배치가 공유하는 밀어내기 장르'],
    ['emptyCarrierType', 0x00541344, 'u32', 187, null, '파일 적재 이름표 밖의 빈 운반체 추가 TYPE'],
    // Session 멤버 선언이 직접 빌리는 역할이다. 생성/반납 때 초기 번호를 다시 쓰지 않는다. (WB04-E574)
    ['freeTechnologyType', 0x005412bc, 'u32', 153, 'mog', '현재 무료 기술 TYPE'],
    ['templeProductType', 0x0054126c, 'u32', 133, 'sunWalker', '신전의 현재 기본 제품 TYPE'],
    ['bombFlareType', 0x00541200, 'u32', 106, 'flare', '폭탄의 현재 방향 플레어 TYPE'],
    ['fenceMarkerType', 0x005411c0, 'u32', 90, 'fencemark', '배리어의 현재 내부 표식 TYPE'],
    ['fenceShieldType', 0x00541300, 'u32', 170, 'fenceShield', '현재 배리어 포스 필드 TYPE'],
    ['sunAviaryProcessType', 0x005410f0, 'u32', 32, 'sunAviaryProcessType', '훨리베이스의 현재 프로세스 TYPE'],
    ['buildReplayProcessType', 0x00541134, 'u32', 49, null, '건설 기록 재생 프로세스의 현재 TYPE'],
    ['windAviaryProcessType', 0x0054115c, 'u32', 59, 'windAviaryProcessType', '데빌메이커의 현재 프로세스 TYPE'],
    ['rainAviaryProcessType', 0x00541160, 'u32', 60, 'rainAviaryProcessType', '맨 오 워 메이커의 현재 프로세스 TYPE'],
    ['emptyGeyserType', 0x005411a8, 'u32', 84, 'emptyGeyser', '고갈된 간헐천의 현재 TYPE'],
    ['firstLocalGeyserQuantity', 0x00540bd4, 'i32', 3, null, 'Player1~4의 현재 지역 간헐천 요청 수'],
    ['lastLocalGeyserQuantity', 0x00540bd8, 'i32', 4, null, 'Player5~8의 현재 지역 간헐천 요청 수'],
    ['islandDropBlocked', 0x0054db84, 'u32', 0, null, '로딩 깊이와 별개인 섬 정리 억제 DWORD'],
    ['islandStumpType', 0x005411d8, 'u32', 96, 'playerBanner', '섬 정리 때 비교하는 그루터기 역할의 현재 TYPE'],
    ['quickBuild', 0x0055a49c, 'u32', 0, null, '일반 건설의 현재 즉시 완료 DWORD'],
    ['quickVortex', 0x0055a498, 'u32', 0, null, '신전 건설의 현재 즉시 완료 DWORD'],
    ['developerCombatResizeCommand', 0x0054288c, 'u32', 0x02000065, null, '개발자 전투 패널 크기 변경의 현재 입력 명령'],
    ['developerScatterRow', 0x005326d8, 'i32', 3, null, '개발자 객체 분산 생성의 현재 행 번호'],
    ['rainCannonType', 0x0054125c, 'u32', 129, 'rainCannon', '아이스 캐논의 현재 원문 역할 TYPE'],
    ['thunderCannonType', 0x00541264, 'u32', 131, 'thunderCannon', '썬더 캐논의 현재 역할 TYPE'],
    // 건설 패턴과 간헐천 범위가 Session 없이 공유하는 현재 원본 TYPE이다.
    ['puzzlePieceType', 0x00541204, 'u32', 107, 'puzzlePiece', '현재 퍼즐 조각 TYPE'],
    ['windBlockerType', 0x00541290, 'u32', 142, 'windBlocker', '현재 윈드 배리어 TYPE'],
    ['processFormType', 0x00541078, 'u32', 2, 'ProcessForm', '공통 Process 부모 Create/Take TYPE'],
    ['dependFormType', 0x00541074, 'u32', 1, 'DependForm', '감시 쌍 Create 와 검색 TYPE'],
    // 아래 세 칸은 공통 Form 층·contained 해제가 호출마다 읽는 종속 전역이다(squid-forms.js squidFormGlobals). (2026-11-06 WB04-D3 추가)
    ['gumpFormType', 0x0054107c, 'u32', 3, 'GumpForm', 'contained 해제 UI 검색이 종속 raw TYPE BYTE 와 비교하는 현재 Form TYPE'],
    ['contentFormType', 0x00541088, 'u32', 6, 'ContentForm', '공통 부착 꼬리 진단·contained 부모 통지의 현재 내용물 Form TYPE'],
    ['contentUnpopEvent', 0x005427dc, 'u32', 0x02000039, null, 'contained 해제가 큐에 넣는 내용물 변경(UpdateContents) 사건(Player 통지 005427bc 와 별개)'],
    ['sharedRegularProcessType', 0x00541164, 'u32', 61, 'sharedRegularProcessType', '공유 예약 TYPE(일반 예약과 별개)'],
    ['processTypeEnd', 0x0054116c, 'u32', 63, null, '프로세스 TYPE 상한(원문 signed 비교, 10+53)'],
    ['evilRayProcessType', 0x00541098, 'u32', 10, 'evilRaySystemProcessType', '악마 광선 생성자 부착 TYPE'],
    ['particleSource', 0x00595128, 'u32', 0, null, '현재 파편 원천 DWORD(SID 로 줄이지 않음)'],
    ['flyerProcessType', 0x005410ec, 'u32', 31, 'baseFlyerProcessType', '비행 프로세스 생성/홈 조회 TYPE'],
    // 총 프로세스와 발사/회전 애니메이션 프로세스의 현재 TYPE 세 칸이다(cpppj RawGameAuxState 의 GunProcessType·FireAnimationProcessType·RotateAnimationProcessType).
    // (2026-11-15 WB04-E561 추가: RawCampaignAssetBindings 가 신규 Gun 생성과 Animation Form 조회에서 읽는다)
    ['gunProcessType', 0x005410f8, 'u32', 34, 'gunProcessType', '총 프로세스 신규 생성/전체 수신 TYPE'],
    ['fireAnimationProcessType', 0x005410fc, 'u32', 35, 'fireAnimProcessType', '발사 애니메이션 프로세스 TYPE(전체 발사 수신 부모가 조회)'],
    ['rotateAnimationProcessType', 0x00541100, 'u32', 36, 'rotateAnimProcessType', '회전 애니메이션 프로세스 TYPE(발사와 별개인 장기 DWORD)'],
    // Dais 데이터 수신은 자산 TYPE165가 아닌 같은 장기 Process TYPE을 사용한다.
    ['daisProcessType', 0x00541158, 'u32', 58, 'daisProcessType', 'DaisProcess 수신 부착 TYPE'],
    ['altarType', 0x005412e8, 'u32', 164, 'altar', '현재 제단 TYPE'],
    ['daisType', 0x005412ec, 'u32', 165, 'dais', '현재 다이스 TYPE'],
    ['priestType', 0x005412d0, 'u32', 158, 'priest', '현재 사제 TYPE'],
    ['fakeSurfaceType', 0x005412e0, 'u32', 162, 'fakeThreeByThreeSurface', 'Create 입구 진단이 읽는 TYPE'],
    ['runeType', 0x005412f0, 'u32', 166, 'rune', '현재 룬 TYPE'],
    ['rainBlockerType', 0x005412a4, 'u32', 147, 'rainBlocker', '현재 레인 바리케이드 TYPE'],
    ['growingRainBlockerType', 0x005412b0, 'u32', 150, 'growingRainBlocker', '성장형 레인 바리케이드 TYPE'],
    ['nuggetType', 0x005412c0, 'u32', 154, 'nugget', '현재 너겟 TYPE'],
    // 공통 객체 수신과 검증 로그가 공유하는 현재 검증 SID다.
    ['verifySid', 0x0054d4d8, 'u32', 0, null, '공통 객체 수신의 현재 검증 SID'],
    ['previousVerifySid', 0x0054d4dc, 'u32', 0, null, '객체 검증의 이전 SID 순회 위치'],
    ['supportTypeWas', 0x0054d4e4, 'u32', 0, null, '받침 상세가 읽는 이전 TYPE'],
    ['firstTimerFactoryType', 0x005411ac, 'u32', 85, 'sunFactory', 'Factory 최초 event2 가 읽는 TYPE'],
    ['secondTimerFactoryType', 0x005411b4, 'u32', 87, 'rainFactory', 'Factory 최초 event1 이 읽는 TYPE'],
    ['outpostType', 0x00541250, 'u32', 126, 'outpost', 'Factory 프레임·연구·업그레이드의 제외 TYPE'],
    ['terrainType', 0x005411dc, 'u32', 97, 'isle', '현재 지면 TYPE'],
    ['edgeFarmType', 0x0054123c, 'u32', 121, 'edgeFarm', '가장자리 농장 TYPE'],
    ['worldGeyserMargin', 0x00542654, 'i32', 2, null, '전체/분할 간헐천 범위의 여백'],
    ['subscriberMarker', 0x005467bc, 'u32', 0, null, 'Subscriber 별도 표시 DWORD'],
    ['priestQuarterHp', 0x005ca8f0, 'bool', false, null, '사제 1/4 HP 0/1(생성·HP·연소·정리 공유)'],
].map(([name, address, kind, initial, typeName, note]) => Object.freeze({ name, address, kind, initial, typeName, note })));

// 세계 장식 네 TYPE 의 원본 주소·초기값·이름이다(treeTwo·RUIN·treeThree·Monument 순서). 생성 부모는 반복 중 현재 Monument 를 다시 읽는다. (2026-11-05 WB04-C2)
export const WORLD_DECORATION_FIELDS = Object.freeze([
    [0x005411e8, 100, 'treeTwo'], [0x00541338, 184, 'RUIN'], [0x005411ec, 101, 'treeThree'], [0x0054133c, 185, 'Monument'],
].map(([address, initial, typeName]) => Object.freeze({ address, initial, typeName })));

// Session/32h가 같은7DWORD를 순서대로 읽고 쓰는 공개 필드 표다. 원본 주소는 비연속이며 연속 메모리 image로 취급하지 않는다. (WB04-E572)
export const MISSION_SETTING_FIELDS = Object.freeze([
    [0x005326cc, 1, '제네레이터 타이머'], [0x0055a488, 0, '강제 이동/배치'], [0x0055a48c, 0, '무적'],
    [0x0055a490, 0, '동맹 사격'], [0x0055a494, 0, '자원 탱크'], [0x005326d0, 1, '전투 패널 열'], [0x005326d4, 8, '전투 패널 행'],
].map(([address, initial, description]) => Object.freeze({ address, initial, description })));

// 원본 일반 월드 준비(기존 지역 Runtime 의 fresh 입력)에서 되돌리는 필드와 값이다. 원본 정리 전체가 아니다. (2026-11-05 WB04-C2)
const GENERAL_WORLD_RESET = Object.freeze({
    ordinaryGeysers: 0, totalCost: 0, resourcePool: 0, refundPercent: 25, allowAnyCapture: 0, archipelago: 0, lostX: 0, lostY: 0, geyserType: 122, priestQuarterHp: false,
});

// 정리(cleanup)가 손실 좌표에 쓰는 float 비트(0xc61c4000 = -10000.0)이다. (2026-11-05 WB04-C2)
const CLEANUP_LOST_POSITION = -10000;

// 표에서 만든 접근자가 비공개 저장소에 닿도록 클래스의 정적 초기화 블록이 채우는 읽기/쓰기 함수이다(클래스 밖에서 직접 쓰지 않는다). (2026-11-05 WB04-C2)
let readField;
let writeField;

// 게임 보조 전역 소유자이다. GAME_AUX_FIELDS 의 각 이름이 같은 이름의 읽기/쓰기 속성이며, 쓰기는 원본 폭을 검사한다(u8/u32/i32 범위·f32 반올림·bool).
// 사용: const aux = new GameAuxState(); aux.priestType === 158; aux.totalCost = -5; aux.worldDecorationTypes[3]. (2026-11-05 WB04-C2)
export class GameAuxState {
    // 비공개 저장소에 닿는 공통 읽기/쓰기 함수를 만든다(접근자 생성용).
    static {
        readField = (instance, name) => instance.#read(name);
        writeField = (instance, field, value) => instance.#write(field, value);
    }

    // 필드 이름 → 현재 값이다.
    #values = new Map(GAME_AUX_FIELDS.filter((field) => field.name !== 'savedGeyserCount').map((field) => [field.name, field.initial]));
    // 00595090의 저장 reader 꼬리/스펠 수가 직접 공유하는 같은 BSS DWORD다. 별도 숫자 사본을 두지 않는다.
    #savedGeyserBytes = new Uint8Array(4);
    // 기존 숫자 속성도 같은 little endian 물리를 읽고 쓴다.
    #savedGeyserWord = new DataView(this.#savedGeyserBytes.buffer);
    // double 기한은 State의 직접 64비트 쓰기와 일반 숫자 접근이 같은 물리를 쓴다.
    #wideValues = new Map(GAME_AUX_FIELDS.filter((field) => field.kind === 'f64').map((field) => [field.name, Float64Array.of(field.initial)]));
    // 세계 장식 네 TYPE 의 실제 DWORD 저장소이다(빌려 주는 같은 배열).
    #decorations = Uint32Array.from(WORLD_DECORATION_FIELDS, (field) => field.initial);
    // 세 주문의 현재 TYPE DWORD는 Session 교체를 넘어 같은 배열을 유지한다.
    #manoSpellTypes = Uint32Array.of(179, 180, 181);
    // 현재 메시지/프로토콜 두 BYTE이며 World 교체/일반 초기화로 다시 만들지 않는다. (2026-11-16 WB04-E567)
    #rotateAnimationHeader = Uint8Array.of(0x3c, 1);
    #fireAnimationHeader = Uint8Array.of(0x3b, 1);
    // 원문0052ede6/7/8의 현재3e 생성자 헤더/길이WORD다. 같은 물리4BYTE를 장기 보관한다. (2026-11-16 WB04-E569)
    #constructionRequest = Uint8Array.of(0x3e, 1, 25, 0);
    #constructionRequestHeader = this.#constructionRequest.subarray(0, 2);
    // 원문00532690/91·005325b8/b9의 Dais6ah/건설37h 현재 message·protocol BYTE다. (WB04-E618)
    #daisProcessHeader = Uint8Array.of(0x6a, 1);
    #constructionHeader = Uint8Array.of(0x37, 1);
    // 005409b4/5·00532780/1의 Gun/Flyer 현재 메시지/프로토콜 BYTE이며 Client 수명에 한 번 만든다.
    #gunProcessHeader = Uint8Array.of(0x3a, 1);
    #flyerProcessHeader = Uint8Array.of(0x39, 1);
    // 00532786/7·0053278a/b·0053278e/f의 Sun/Wind/Rain 순서다. Sun38h와 Rain73h를 서로 바꾸지 않는다.
    #sunAviaryHeader = Uint8Array.of(0x38, 1);
    #windAviaryHeader = Uint8Array.of(0x74, 1);
    #rainAviaryHeader = Uint8Array.of(0x73, 1);
    // 0052ee9a/b의 타이머 두BYTE와00544c98의 별도 BSS DWORD0이다. 반환 크기22+2count와 구별한다.
    #bombTimerHeader = Uint8Array.of(0x7d, 1);
    #bombTimerInitialLength = new Uint32Array(1);
    // 0052edce/cf·00544c50의 같은 Path 머리이며 원문 RawPathDataHeader의 BYTE/BYTE/DWORD 초기값이다.
    #pathPacketHeader = { packetId: 0x30, packetFlags: 1, packetLength: 0 };
    // 실제 공통 전송 버퍼와 압축/헤더 상태를 한 번만 소유하고 각 소비자에게 같은 객체를 빌린다. (2026-11-16 WB04-E567)
    #squidTransmission = createSquidTransmissionState();
    // 새 Client에서 한 번 만든 같은 미션 설정 물리다. 일반/준비 대여·반납과 reset은 재생성하거나0으로 지우지 않는다. (WB04-E572)
    #missionSettings = Uint32Array.from(MISSION_SETTING_FIELDS, (field) => field.initial);
    // 00568afc/00568b00의 현재 중앙 좌표이며 같은 float32 물리를 계속 빌린다.
    #centralPosition = new Float32Array(2);
    // 005c848c/005c8490의 손실 좌표이며 State의 비트 쓰기도 같은 물리를 사용한다.
    #lostPosition = new Float32Array(2);
    // 원문 005451f8의 타입 사용 목록이며 명시 ClearTypes까지 Session 교체로 지우지 않는다.
    #typeUse = new Uint8Array(256);
    // 0052ed54/55의 디버그 패킷 헤더와 00544c24의 최초 BSS 길이 WORD다.
    #packet0cHeader = Uint8Array.of(0x0c, 1); #packet0cLength = new Uint16Array(1);
    // 0052ed78/79/7c의 직접1bh 생성자 헤더다. 수신 등록표와 독립이며 같은 Client에서 현재 값을 유지한다.
    #battleStartPeerHeader = { message: 0x1b, protocol: 1, length: 38 };
    // 0052ee2e/2f/30의 원격 수입 BYTE/BYTE/WORD는 Client 수명에 같은 현재 헤더를 유지한다.
    #contentIncomeHeader = { message: 0x5a, protocol: 1, length: 5 };

    // 필드 값을 읽는다(접근자 공통 구현).
    #read(name) { if (name === 'savedGeyserCount') return this.#savedGeyserWord.getUint32(0, true); if (name === 'lostX') return this.#lostPosition[0]; if (name === 'lostY') return this.#lostPosition[1]; if (this.#wideValues.has(name)) return this.#wideValues.get(name)[0]; return this.#values.get(name); }

    // 필드 값을 폭 검사 뒤 쓴다(접근자 공통 구현).
    #write(field, value) {
        const checked = KIND_CHECKS[field.kind](value);
        if (field.name === 'savedGeyserCount') this.#savedGeyserWord.setUint32(0, checked, true);
        else if (field.name === 'lostX') this.#lostPosition[0] = checked;
        else if (field.name === 'lostY') this.#lostPosition[1] = checked;
        else if (field.kind === 'f64') this.#wideValues.get(field.name)[0] = checked;
        else this.#values.set(field.name, checked);
    }

    // 세계 장식 네 TYPE 의 실제 저장소(Uint32Array 4칸)를 빌려 준다. 원소 쓰기는 원본 메모리처럼 32비트로 감긴다.
    get worldDecorationTypes() { return this.#decorations; }

    // 원문 00541324/328/32c의 현재 세 주문 TYPE를 빌려 준다.
    get manoSpellTypes() { return this.#manoSpellTypes; }

    // 원문 00540468/69·0054046e/6f의 현재 메시지/프로토콜 BYTE를 직접 빌려 준다. (2026-11-16 WB04-E567)
    get rotateAnimationHeader() { return this.#rotateAnimationHeader; }
    // 발사 애니메이션 메시지에 쓰는 원본 헤더 BYTE 저장소를 그대로 빌려 준다.
    get fireAnimationHeader() { return this.#fireAnimationHeader; }

    // JoinTestBattle의 지역 패킷 생성자가 읽는 같은 BYTE/BYTE/WORD owner를 빌린다.
    battleStartPeerHeader() { return this.#battleStartPeerHeader; }

    // 원격 수입 송신이 호출마다 읽는 현재 BYTE/BYTE/WORD owner를 빌린다.
    get contentIncomeHeader() { return this.#contentIncomeHeader; }

    // 로컬 예측 배치와 실제 요청 생성자가 같은 현재 BYTE 두 개와 길이WORD를 읽는다. (2026-11-16 WB04-E569)
    get constructionRequestHeader() { return this.#constructionRequestHeader; }
    // Dais 일반/강제 writer가 같은 현재 BYTE를 읽으며 일반 월드 reset으로 바꾸지 않는다. (WB04-E618)
    get daisProcessHeader() { return this.#daisProcessHeader; }
    // 실제 건설 writer의 현재 헤더 두BYTE다. 다른 요청3eh 헤더와 구별한다. (WB04-E618)
    get constructionHeader() { return this.#constructionHeader; }
    // Native 실제 Gun writer가 호출 때마다 같은 현재 두BYTE를 빌린다.
    get gunProcessHeader() { return this.#gunProcessHeader; }
    // Native 실제 Flyer writer의 현재 메시지/프로토콜 두BYTE다.
    get flyerProcessHeader() { return this.#flyerProcessHeader; }
    // Native Sun38h writer의 두BYTE이며 다른 Aviary 머리와 물리를 공유하지 않는다.
    get sunAviaryHeader() { return this.#sunAviaryHeader; }
    // Native Wind74h writer의 현재 두BYTE다.
    get windAviaryHeader() { return this.#windAviaryHeader; }
    // Native Rain73h writer의 현재 두BYTE다.
    get rainAviaryHeader() { return this.#rainAviaryHeader; }
    // Native 타이머의 현재 메시지/프로토콜 두BYTE다.
    get bombTimerHeader() { return this.#bombTimerHeader; }
    // 타이머 선언 길이의 DWORD 전체를 읽는다. writer의 최소4 비교 전에 WORD로 좁히지 않는다.
    get bombTimerInitialLength() { return this.#bombTimerInitialLength[0]; }
    // 사용: bombTimerInitialLength = 현재 unsigned32 입력. 같은 장기 DWORD만 바꾸고 다른 writer 상태는 보존한다.
    set bombTimerInitialLength(value) { if (!Number.isInteger(value) || value < 0 || value > 0xffffffff) throw new RangeError('타이머 초기 길이DWORD 범위'); this.#bombTimerInitialLength[0] = value; }
    // Native Path writer가 같은 현재 packetId/packetFlags/packetLength를 직접 빌린다.
    get pathPacketHeader() { return this.#pathPacketHeader; }
    // 건설 요청 패킷의 2번 위치에 있는 16비트 길이 값을 읽는다.
    get constructionRequestLength() { return new DataView(this.#constructionRequest.buffer).getUint16(2, true); }
    // 건설 요청 길이를 0~65535 범위인지 확인한 뒤 패킷의 길이 WORD 에 쓴다.
    set constructionRequestLength(value) { if (!Number.isInteger(value) || value < 0 || value > 65535) throw new RangeError('건설 요청 길이WORD 범위'); new DataView(this.#constructionRequest.buffer).setUint16(2, value, true); }

    // 일반/강제 writer와 packet/송신이 같은 2048BYTE 물리를 공유한다. (2026-11-16 WB04-E567)
    get squidTransmission() { return this.#squidTransmission; }

    // 32h 수신/송신과 Session의 강제 배치/무적/동맹 사격이 공유하는7칸 현재DWORD 배열이다. (WB04-E572)
    missionSettings() { return this.#missionSettings; }
    // 일반 중앙섬과 State가 공유하는 두 좌표를 복사하지 않고 빌린다.
    centralPosition() { return this.#centralPosition; }
    // State 직접 저장과 일반 좌표 소비자가 공유하는 두 float32 물리다.
    lostPosition() { return this.#lostPosition; }
    // Native 저장 상태 tail[0]과 기존 savedGeyserCount 속성이 공유하는 같은4BYTE다. CPP의 SpellCount 별칭도 이 주소다.
    savedGeyserCountBytes() { return this.#savedGeyserBytes; }
    // 지정 double 기한의 원문 비트를 숫자 재변환 없이 읽는다.
    readWideBits(name) { const value = this.#wideValues.get(name); if (!value) throw new RangeError('GameAux double 필드 없음'); return new DataView(value.buffer).getBigUint64(0, true); }
    // 지정 double 기한의 같은 물리에 원문 비트를 직접 쓴다.
    writeWideBits(name, bits) { const value = this.#wideValues.get(name); if (!value) throw new RangeError('GameAux double 필드 없음'); new DataView(value.buffer).setBigUint64(0, bits, true); }

    // 로그인 초기화와 69h 수신이 같은 256BYTE를 직접 빌린다.
    typeUse() { return this.#typeUse; }

    // 버전 조회와 로그인 디버그 burst가 같은 현재 헤더와 길이를 사용한다.
    packet0cHeader() { return this.#packet0cHeader; }
    // 0x0c 패킷의 최초 길이 값을 돌려준다.
    get packet0cInitialLength() { return this.#packet0cLength[0]; }
    // 0x0c 패킷의 최초 길이 값을 공유 저장소에 쓴다.
    set packet0cInitialLength(value) { this.#packet0cLength[0] = value; }

    // 자원 DWORD 를 unsigned 비트로 읽는다(로그인/폭탄의 unsigned 조회).
    get resourcePoolBits() { return this.#read('resourcePool') >>> 0; }

    // 자원 DWORD 에 unsigned 비트를 같은 DWORD 로 쓴다(signed 로 다시 해석해 저장).
    storeResourcePoolBits(value) {
        this.resourcePool = KIND_CHECKS.u32(value) | 0;
    }

    // 원본 일반 월드 준비의 fresh 입력만 되돌린다. 현재 TYPE 들(사제·제단 등)·Form/예약 번호·기한·군도 밀도는 그대로 둔다.
    resetForGeneralWorld() {
        // 되돌릴 필드를 같은 폭 검사로 쓴다.
        for (const [name, value] of Object.entries(GENERAL_WORLD_RESET)) this[name] = value;
    }

    // 원본 정리의 두 저장(Y 다음 X)만 -10000.0 으로 쓴다. 일반 fresh 의 +0 과 구별한다.
    resetLostPositionForCleanup() {
        this.lostY = CLEANUP_LOST_POSITION;
        this.lostX = CLEANUP_LOST_POSITION;
    }
}

// 필드 표의 각 이름에 읽기/쓰기 접근자를 붙인다. 필드가 많아 표에서 만들며, 모든 쓰기가 같은 폭 검사를 거친다. (2026-11-05 WB04-C2)
for (const field of GAME_AUX_FIELDS) {
    Object.defineProperty(GameAuxState.prototype, field.name, {
        // 현재 값을 읽는다.
        get() { return readField(this, field.name); },
        // 폭 검사 뒤 쓴다.
        set(value) { writeField(this, field, value); },
        enumerable: true,
        configurable: false,
    });
}
