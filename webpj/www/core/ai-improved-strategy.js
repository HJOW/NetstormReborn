// 20차 개선 AI의 순수 전략 계산이다(cpppj `o/AiImprovedStrategy.h/.cpp`, CP-AI20). 기존 10.78 AI의 합법 배치·다리·사격 기능을 그대로 쓰면서 "어디로 전진하고 무엇을 노릴지"만 다시 판단한다.
// 월드 스냅샷(createAiImprovedWorld 모양)을 입력으로 받고 Session·UI·DOM·난수·벽시각·삼각함수에 의존하지 않는다. 같은 입력이면 cpppj와 같은 결과를 낸다(배정도 산술·고정 방위표·번호 오름차순 순회·동점 규칙을 그대로 옮겼다).
// 사용법: Session이 AI마다 createAiImprovedPlan() 하나를 두고, 주기마다 evaluateAiImprovedPlan으로 거점·표적 메모를 갱신한 뒤
//         adjustAiDropScore(배치 표적 점수 보정)·allowAiRepeat(반복 배치 허용)·noteAiBridgeProgress(다리 진척)·noteAiDeployment(예정 화력)를 호출한다.
// cpppj와의 표현 차이: C++ 출력 인자(reason, 앵커 좌표)는 `{ value }`/`{ x, y }` 상자로, std::optional은 null로, float 필드(위치·dps·range·reach·foothold.x/y·예약 dps)는 Math.fround로 저장한 수로 옮겼다.
//   함수 이름은 첫 글자만 소문자로 바꾼 같은 이름이고 정의 순서도 cpppj 파일과 같다(이후 cpppj 수정의 diff를 그대로 반영하기 위해서다).
// 이 모듈은 DOM을 쓰지 않는다. (2026-12-24 E3011: AGENTS.md 20차 목표, cpppj CP-AI20 이식으로 추가. 기존 AI는 AiPolicy.Legacy1078로 한 비트도 바뀌지 않는다.)
import { AiDifficulty } from './ai-difficulty.js';

// AI 전략 판본이다. Legacy1078은 원본 10.78 전략 그대로이고 Improved20은 이 파일의 전략 계층을 더한다. (2026-12-24 E3011)
export const AiPolicy = Object.freeze({
    Legacy1078: 0, // 기존(원본) 전략이다. 보통 이하 난이도와 데모·편집·멀티플레이가 쓴다.
    Improved20: 1, // 20차 개선 전략이다. 어려움/아주 어려움의 적 AI와 테스트 자동 플레이의 아군 AI가 쓴다.
});

// AI 하나의 전략 판본을 정할 때 필요한 사실들의 기본값이다(cpppj AiPolicyQuery). 생성 직전에 Session이 채운다.
//  demo: 데모(자동 시연), editor: 편집 모드(Test Battle 포함), multiplayer: LAN/메타 멀티플레이, enemyOfLocal: 이 AI가 로컬 플레이어의 적,
//  level: 이 AI의 유효 난이도(AiDifficulty), testAlly: 테스트 자동 플레이의 로컬/동맹 AI, forced: 테스트 비교용 명시 지정(없으면 null). (2026-12-24 E3011)
export function createAiPolicyQuery() {
    return { demo: false, editor: false, multiplayer: false, enemyOfLocal: false, level: AiDifficulty.Normal, testAlly: false, forced: null };
}

// 표적의 전략적 종류다. TYPE의 flags2만으로 정하며 표시 이름·언어에 의존하지 않는다. (2026-12-24 E3011)
export const AiTargetKind = Object.freeze({
    Ignored: 0,  // 섬·다리·간헐천·수정·투사체처럼 공격 계획의 표적이 아닌 것이다.
    Generic: 1,  // 일반 시설(새집 등)이다.
    Gun: 2,      // 사격 시설(아처·캐논·펜스)이다.
    Blocker: 3,  // 방어벽(블로커)이다.
    Supply: 4,   // 공급 시설(배터리)이다.
    Workshop: 5, // 워크샾·아웃포스트(생산 시설)다. 핵심 표적이다.
    Temple: 6,   // 신전이다. 핵심 표적이다.
    Priest: 7,   // 사제다. 핵심 표적이다.
    Altar: 8,    // 제단이다. 자기 사제를 억류했을 때 구출 표적이 된다.
    Carrier: 9,  // 걸어 다니거나 떠다니는 운반체다. 자기 사제를 싣고 있을 때 구출 표적이 된다.
});

// 점유 지도 한 칸의 상태다(월드 스냅샷 cell(x, y)의 반환값). (2026-12-24 E3011)
export const AiCell = Object.freeze({
    Open: 0,    // 아무것도 없는 열린 하늘이다. 다리 끝을 둘 수 있다.
    Own: 1,     // 이 AI의 섬·다리·시설이 있는 칸이다. 다리 끝을 둘 수는 없지만 다리가 출발하거나 지나온 자리일 수 있다.
    Foreign: 2, // 적·동맹·중립의 섬·다리·시설이 있거나 지도 밖인 칸이다. 다리가 지나갈 수 없다.
});

// 스냅샷의 객체 하나의 기본값이다(cpppj AiImprovedUnit). Session이 현재 풀에서 읽어 채우며 전략 계산은 이 값만 본다.
//  sid: 객체 번호(스냅샷은 번호 오름차순), owner: 소유자 1..8(0은 중립), x/y: 칸 단위 위치(float), hp/maxHp: 현재/최대 체력(int32),
//  dps: TYPE의 초당 피해(float, 사격 시설이 아니면 0), range: TYPE의 사거리(float), kind: AiTargetKind, holdsOwnPriest: 이 AI의 사제를 싣거나 억류 중. (2026-12-24 E3011)
//  hitsGround: 땅 위의 사제를 공격할 수 있는가(밴더 타워·펜스는 거짓), arc: 쏘는 방향의 모양(ai-priest-safety.js의 AiGunArc), facing: 놓인 방향 0..7 — 이 셋은 사제 안전 판단만 읽는다. (2026-12-29 E3064)
export function createAiImprovedUnit() {
    return { sid: 0, owner: 0, x: 0, y: 0, hp: 0, maxHp: 0, dps: 0, range: 0, kind: AiTargetKind.Ignored, holdsOwnPriest: false, hitsGround: true, arc: 0, facing: 0 };
}

// 전략 계산 한 번의 입력 기본값이다(cpppj AiImprovedWorld). AI 하나의 시점에서 본 현재 월드다.
//  owner: 이 AI의 소유자 번호(+260), enemy: 기존 AI가 고른 주 적(+264, 0이면 없음), hostile[9]: 소유자별 적대 여부, units: 살아 있는 실제 객체(번호 오름차순),
//  anchors: 자기 다리·신전 위치 `[x, y]`(float) 표본, homeX/homeY: 자기 신전(없으면 지역 중심) 위치(float), reach: 대표 사거리(float, 0이면 기본값),
//  bridgePeriod: 다리 보충 주기(초, float +220), bridgeStock: 다리 재고 목표(+238), mapLimit: 지도 한 변의 칸 수, now: 게임 논리 시각(초),
//  mayAdvance: 미션이 허용한 다리 건설+접근/포위 기능, resourcesReady: 자원 연결 충족(+2d0), wallet: 지갑(+2d8), baseCost: 기준 비용(+290),
//  geyserIdle: 자원 연결 목표인데 시도할 간헐천이 없음, templeAlive[9]: 소유자별 신전 생존, priestCaptured: 자기 사제가 포획/억류 상태,
//  linkTarget: 적 섬에 다리를 직접 이을 때 향할 객체 번호(주 적의 신전, 신전이 없고 사제 포획 기능이 있으면 주 적의 사제, 0이면 없음), linkX/linkY: 그 객체의 발자국 중심(float),
//  linked: 자기 신전의 지면 그래프가 이미 그 객체가 선 지면과 이어져 있음(걷는 운반체가 건너갈 수 있다) — 이 네 필드는 E3012 추가,
//  cell: (x, y)→AiCell 점유 조회(null이면 모든 칸이 열린 하늘). (2026-12-24 E3011)
export function createAiImprovedWorld() {
    return {
        owner: 0, enemy: 0, hostile: Array(9).fill(false), units: [], anchors: [], homeX: 0, homeY: 0, reach: 0, bridgePeriod: 0, bridgeStock: 0, mapLimit: 256, now: 0,
        mayAdvance: false, resourcesReady: false, wallet: 0, baseCost: 0, geyserIdle: false, templeAlive: Array(9).fill(false), priestCaptured: false, ownWorkshops: 0, // ownWorkshops: 살아 있는 자기 워크샾 수다. 신전이나 워크샾이 없으면 사제가 더 큰 위험을 감수한다. (2026-12-29 E3064)
        linkTarget: 0, linkX: 0, linkY: 0, linked: false, cell: null,
    };
}

// 전략 가중치다(cpppj AiImprovedWeights). 반복 자동 플레이로 보정한 값이며 세 판본(cpppj·dotnetpj·webpj/elecpj)이 같은 값을 쓴다.
// tests/ai-improved-strategy.test.mjs 가 cpppj 헤더의 값과 이름·순서까지 대조한다. (2026-12-24 E3011)
const DEFAULT_WEIGHTS = Object.freeze({
    evaluationSeconds: 2.0,     // 전략을 다시 평가하는 주기(게임 초)다.
    horizonSeconds: 25.0,       // 지금 받고 있는 피해율로 이 시간 안에 표적이 처리되면 충분하다고 본다.
    damageWindowSeconds: 6.0,   // 표적 체력 표본을 이 간격으로 갱신한다. 피해율은 이 간격~두 배 사이의 창에서 잰다.
    rescueHorizonSeconds: 8.0,  // 구출 표적은 더 짧은 시간 안에 처리해야 충분하다고 본다.
    minimumNeed: 4.0,           // 남은 필요 가치가 이보다 작은 표적은 새 거점의 목표로 삼지 않는다.
    arriveDistance: 4.0,        // 다리 끝이 거점에서 이 거리 안에 오면 도달로 본다.
    edgeMargin: 12.0,           // 지도 가장자리에서 이만큼 안쪽만 거점으로 쓴다(기존 다리 탐색의 가장자리 한계와 맞춘다).
    distanceScale: 2.5,         // 다리로 가야 하는 거리 한 칸이 점수 분모에 더하는 값이다.
    threatWeight: 0.5,          // 거점이 받는 적 초당 피해 1이 깎는 점수다.
    threatBudget: 35.0,         // 일반 표적 거점이 감수하는 적 초당 피해 상한이다.
    coreThreatBudget: 70.0,     // 핵심 표적 거점의 상한이다.
    rescueThreatBudget: 140.0,  // 구출 거점의 상한이다(무한하지 않다).
    switchRatio: 1.3,           // 새 거점 점수가 현재 거점의 이 배수를 넘어야 갈아탄다(진동 방지).
    minimumHoldSeconds: 20.0,   // 거점을 고른 뒤 이 시간 동안은 더 좋은 후보가 있어도 유지한다.
    reachedHoldSeconds: 45.0,   // 도달한 표적은 이 시간 동안 새 거점 후보에서 뺀다(배치가 화력을 채울 시간).
    failedHoldSeconds: 120.0,   // 다리가 막히거나 정체한 표적은 이 시간 동안 뺀다.
    geyserIdleSeconds: 20.0,    // 자원 다리가 이 시간 이상 할 일이 없으면 공격 거점에 다리를 쓴다.
    idleSliceSeconds: 90.0,     // 자원 다리가 한가해서 연 공격 거점은 이 시간 뒤 한 번 자원 다리에 차례를 돌려준다.
    attackReserve: 1200,        // 지갑이 기준 비용보다 이만큼 넘으면 자원 연결이 덜 끝났어도 공격 거점을 연다(원본 목표 선택의 여유 1200과 같다).
    stallBaseSeconds: 45.0,     // 무진척 판단 기한의 고정분이다.
    stallPerPiece: 4.0,         // 무진척 기한에 (다리 주기 × 재고 개수)마다 곱해 더하는 배수다.
    reservationSeconds: 20.0,   // 방금 배치한 시설의 예정 화력을 인정하는 시간이다.
    lossLimit: 3,               // 손실 창 안에 자기 사격 시설을 이만큼 잃으면 전진을 멈추고 후퇴 시간을 둔다.
    lossWindowSeconds: 120.0,   // 손실을 세는 시간 창이다.
    retreatSeconds: 180.0,      // 손실 한도를 넘은 뒤 새 거점(구출 제외)을 열지 않는 시간이다.
    forceRatio: 1.5,            // 적 사격 시설의 화력 합이 자기 화력 합의 이 배수(와 아래 하한)를 넘으면 열세로 보고 전진하지 않는다.
    forceFloor: 150.0,          // 적 화력 합이 이 값 이하면 자기 화력과 무관하게 열세로 보지 않는다(초반의 작은 적 방어를 상대로는 다리부터 보낸다).
    searchFailureLimit: 3,      // 기존 다리 탐색이 연속으로 이만큼 실패하면 그 거점을 포기한다.
    detourLimitSteps: 60,       // 우회 경로가 거친 격자로 이 걸음(한 걸음 4칸)을 넘으면 그 거점을 포기한다. (E3012 추가)
    linkForceRatio: 1.0,        // 자기 화력 합이 적 화력 합의 이 배수 이상일 때만 적 섬에 직접 잇는다(우세할 때의 마무리). (E3012 추가)
    linkScore: 1000.0,          // 연결 거점의 점수다. 통상 거점보다 항상 높고 구출 거점만 이를 앞선다. (E3012 추가)
    saturationRatio: 2.0,       // 지금 피해율이 기간 안에 표적 체력의 이 배수를 넘게 줄 수 있으면 과잉으로 보고 추가 배치 점수를 최소(1)로 낮춘다.
    coveredDivisor: 4,          // 기존 화력이 충분한 표적의 배치 점수를 나누는 값이다.
    partialPenalty: 0.6,        // 부분적으로 덮인 표적의 배치 점수 감점 비율(덮인 정도에 곱한다)이다.
    workshopValue: 70,          // 워크샾의 전략 가치다.
    templeValue: 60,            // 신전의 전략 가치다.
    priestValue: 90,            // 취약한(신전을 잃은) 사제의 전략 가치다.
    shieldedPriestValue: 15,    // 신전이 살아 있어 아직 잡기 어려운 사제의 가치다.
    supplyValue: 20,            // 공급 시설의 가치다.
    altarValue: 18,             // 제단의 가치다.
    carrierValue: 12,           // 운반체의 가치다.
    genericValue: 10,           // 일반 시설의 가치다(기존 AI의 기본 10과 같다).
    blockerValue: 5,            // 방어벽의 가치다(기존 AI의 5와 같다).
    homeThreatValue: 80,        // 자기 신전을 사거리에 둔 적 사격 시설에 더하는 가치다(본진 방어 우선).
    rescueValue: 400,           // 자기 사제를 붙잡은 운반체/제단에 더하는 가치다.
    workshopDropBonus: 40,      // 배치 표적 점수에 더하는 워크샾 가산이다.
    templeDropBonus: 40,        // 신전 가산이다.
    priestDropBonus: 50,        // 취약한 사제 가산이다.
    supplyDropBonus: 10,        // 공급 시설 가산이다.
    rescueDropBonus: 600,       // 구출 표적 가산이다. 중복 화력 감점을 받지 않는다.
});

// 전진 거점 하나의 기본값이다(cpppj AiImprovedFoothold). valid: 거점이 정해졌는가, target: 노리는 표적 번호, x/y: 다리를 보낼 좌표(float),
// score: 고를 때의 점수(추가 성과 × 거리 할인 − 위험), rescue: 자기 사제 구출 거점인가,
// wayX/wayY: 지금 다리를 보낼 경유점(float, 직선으로 닿는 거점이면 x/y와 같고 우회 중이면 우회 경로 위에서 지금 직선으로 닿는 가장 먼 지점),
// detour: 자기 지면에서 거점까지의 직선이 막혀 우회 경로를 따르는 중인가,
// link: 적 섬에 다리를 직접 잇는 연결 거점인가(좌표는 적 신전 또는 사제의 중심이며 열린 하늘·사거리 조건을 보지 않는다). (2026-12-24 E3011, wayX/wayY/detour/link 는 E3012 추가)
export function createAiImprovedFoothold() {
    return { valid: false, target: 0, x: 0, y: 0, score: 0, rescue: false, wayX: 0, wayY: 0, detour: false, link: false };
}

// 마지막 평가가 낸 결론이다. 관측(로그·덤프)용이며 게임 판단에는 쓰지 않는다. (2026-12-24 E3011)
export const AiImprovedReason = Object.freeze({
    None: 0,          // 아직 평가하지 않았다.
    NoEnemy: 1,       // 주 적이 없다.
    AbilityOff: 2,    // 미션이 다리/접근 기능을 껐다.
    EconomyFirst: 3,  // 자원 연결이 먼저다.
    NoTarget: 4,      // 노릴 표적이 없다.
    AllCovered: 5,    // 모든 표적을 기존 화력이 충분히 덮고 있다.
    TooDangerous: 6,  // 남은 후보가 모두 손실 상한을 넘는다.
    Blocked: 7,       // 남은 후보 지점이 모두 섬·시설 위이거나, 자기 지면에서 그 지점까지 직선으로도 우회로도 닿을 수 없다.
    Outgunned: 8,     // 적 화력이 자기 화력보다 훨씬 커서 전진하지 않고 본진에서 버틴다.
    InPosition: 9,    // 이미 표적 가까이에 자기 지면이 있어 다리가 더 필요 없다.
    Selected: 10,     // 새 거점을 골랐다.
    Kept: 11,         // 기존 거점을 유지했다.
    Reached: 12,      // 다리가 거점에 도달했다.
    Failed: 13,       // 다리가 막혔거나 정체해 거점을 포기했다.
    Losses: 14,       // 손실이 커서 거점을 포기했고 후퇴 시간 동안 새 거점을 열지 않는다.
});

// 다리 전략이 거점으로 한 번 진행한 결과다(RawAiBridgeStrategies.foothold의 반환값과 같다). (2026-12-24 E3011)
export const AiFootholdStatus = Object.freeze({
    Gated: 0,    // 신전·그래프·기능·디버그 관문에 막혀 아무것도 하지 않았다.
    Waiting: 1,  // 다음 행동 기한 전이라 기다렸다.
    Advanced: 2, // 기존 다리 진행(시작점 선택·탐색·배치·재고 대기)을 한 단계 실행했다.
    Failed: 3,   // 기존 다리 진행이 시간 초과로 실패를 돌려주었다.
});

// 표적 하나에 대한 평가 메모의 기본값이다(cpppj AiImprovedTargetNote). 배치 표적 점수 보정이 번호로 찾아 쓴다.
//  sid: 표적 번호(오름차순 보관), kind: 전략적 종류, coverage: 이 표적이 지금 받고 있는 실제 피해율(예정 화력 포함)이 기간 안에 체력을 덮는 정도 0..1,
//  saturated: 피해율이 과잉(saturationRatio 이상, 이 표적을 노리는 추가 배치는 점수를 최소 1로 낮춘다), value: 전략 가치, rescue: 자기 사제를 붙잡고 있음, vulnerablePriest: 신전을 잃어 잡을 수 있는 사제. (2026-12-24 E3011)
function createAiImprovedTargetNote() {
    return { sid: 0, kind: AiTargetKind.Ignored, coverage: 0, saturated: false, value: 0, rescue: false, vulnerablePriest: false };
}

// 표적 하나의 체력 표본이다(cpppj AiImprovedDamageSample). 두 시점의 체력으로 실제 피해율을 잰다.
//  sid: 표적 번호(오름차순 보관), olderHp/olderTime: 더 오래된 표본의 체력(int32)과 시각, recentHp/recentTime: 최근 표본의 체력과 시각. (2026-12-24 E3011)
function createAiImprovedDamageSample(sid, olderHp, olderTime, recentHp, recentTime) {
    return { sid, olderHp, olderTime, recentHp, recentTime };
}

// 관측용 횟수 기록의 기본값이다(cpppj AiImprovedCounters, 모두 uint32). 반복 비교(기존/개선)의 지표로 쓴다.
//  evaluations 전략 평가, selections 새 거점 선택, reached 거점 도달, failed 다리 실패/정체 포기, losses 손실 포기, bridgeTicks 거점용 다리 진행 프레임,
//  adjusted 배치 표적 점수 변경, covered 충분히 덮인 표적 감점(과잉 거부 포함), vetoedRepeats 반복 배치 차단, deployments 예정 화력 기록. (2026-12-24 E3011)
function createAiImprovedCounters() {
    return { evaluations: 0, selections: 0, reached: 0, failed: 0, losses: 0, bridgeTicks: 0, adjusted: 0, covered: 0, vetoedRepeats: 0, deployments: 0 };
}

// AI 하나의 개선 전략 상태의 기본값이다(cpppj AiImprovedPlan). Session이 AI 본체(0xb08)와 별도로 소유하며 AI가 사라지면 함께 버린다.
// 저장/복구 대상이 아니다. 불러온 뒤에는 현재 월드에서 다시 계산한다.
//  policy: 전략 판본, owner: 소유자 번호, nextEvaluation: 다음 평가 시각, foothold: 현재 거점, overriding: 기존 다리 경로 상태를 거점용으로 쓰는 중,
//  generation: 새 거점을 고를 때마다 1씩 오르는 번호, pathGeneration: 경로 상태가 어느 거점 번호용으로 초기화되었는지, footholdSince: 현재 거점을 고른 시각,
//  lastProgress: 마지막으로 거점에 실제로 가까워진 시각, bestDistance: 다리 끝이 거점에 가장 가까웠던 거리, geyserIdleSince: 자원 다리가 할 일이 없어진 시각(-1이면 할 일이 있다),
//  idleGrantUntil: 자원 다리가 한가해서 공격 거점에 다리를 내준 기한(0이면 없음), lastGuns: 지난 평가의 자기 사격 시설 수,
//  lossTimes: 최근 손실 창 안에 자기 사격 시설을 잃은 시각들(시설 하나에 한 칸), retreatUntil: 이 시각까지는 새 거점(구출 제외)을 열지 않는다(0이면 후퇴 중이 아니다),
//  searchFailures: 현재 거점에서 기존 다리 탐색이 연속 실패한 횟수,
//  holds: 잠시 제외한 표적 `{ sid, until }`, reservations: 예정 화력 `{ target, dps(float), until }`, targets: 지난 평가의 표적 메모(번호 오름차순),
//  samples: 표적별 체력 표본(번호 오름차순, 사라진 표적의 표본은 다음 평가에서 버린다), reason: 지난 평가의 결론, counters: 관측용 횟수. (2026-12-24 E3011)
export function createAiImprovedPlan() {
    return {
        policy: AiPolicy.Legacy1078, owner: 0, nextEvaluation: 0, foothold: createAiImprovedFoothold(), overriding: false, generation: 0, pathGeneration: 0, footholdSince: 0,
        lastProgress: 0, bestDistance: 0, geyserIdleSince: -1.0, idleGrantUntil: 0, lastGuns: 0, lossTimes: [], retreatUntil: 0, searchFailures: 0,
        holds: [], reservations: [], targets: [], samples: [], reason: AiImprovedReason.None, counters: createAiImprovedCounters(),
    };
}

// 공격 계획의 표적이 아닌 TYPE flags2 비트다(섬 2, 다리 4, 폭탄 0x100, guy 0x400, fringe 0x1000, 매장물 0x2000, 수정 0x8000, edgefarm 0x80000,
// 비행체 0x100000, 다이스 0x400000, 3x3 섬 0x1000000, 가짜 객체 0x2000000, 간헐천 0x10000000, 거주 구역 0x40000000). (2026-12-24 E3011)
const IGNORED_FLAGS = (0x2 | 0x4 | 0x100 | 0x400 | 0x1000 | 0x2000 | 0x8000 | 0x80000 | 0x100000 | 0x400000 | 0x1000000 | 0x2000000 | 0x10000000 | 0x40000000) >>> 0;
// 거점 후보의 여덟 방위 단위 벡터다(동부터 45도 간격). 대각선 성분은 1/sqrt(2)의 고정 근삿값이다(삼각함수를 쓰지 않아 판본 사이의 결과 차이가 없다). (2026-12-24 E3011)
const DIAGONAL = 0.7071067811865476;
const DIRECTIONS = Object.freeze([[1.0, 0.0], [DIAGONAL, DIAGONAL], [0.0, 1.0], [-DIAGONAL, DIAGONAL], [-1.0, 0.0], [-DIAGONAL, -DIAGONAL], [0.0, -1.0], [DIAGONAL, -DIAGONAL]]);
// hpPerSec이 없는 새집(group 3)의 화력 대용값이다. 비행체 한 무리의 지속 피해를 낮게 잡은 값이다. (2026-12-24 E3011)
const AVIARY_DPS = 8.0;
// TYPE group 번호 가운데 새집(aviary)이다. (2026-12-24 E3011)
const AVIARY_GROUP = 3;
// 자기 기술의 대표 사거리를 모를 때 쓰는 기본값이다(썬 캐논 20과 아처 9 사이). (2026-12-24 E3011)
const DEFAULT_REACH = 12.0;
// 대표 사거리의 상한, 사거리에서 빼는 여유, 물러날 거리 후보 사이의 간격과 개수, 물러날 거리의 하한이다. (2026-12-24 E3011)
const REACH_CAP = 20.0, REACH_MARGIN = 2.0, RADIUS_STEP = 2.0, MINIMUM_STANDOFF = 3.0;
const RADIUS_COUNT = 3;
// 예정 화력·제외 목록이 끝없이 자라지 않게 하는 상한이다. (2026-12-24 E3011)
const MAXIMUM_RESERVATIONS = 64, MAXIMUM_HOLDS = 64;
// 아직 거점에 다가간 적이 없음을 뜻하는 거리다. (2026-12-24 E3011)
const FAR = 1.0e9;
// 우회 경로를 찾는 거친 격자의 크기다(cpppj AiRouteField 의 kCell·kSize). 지도를 4칸 블록 64×64개로 나눈다. buildAiRouteField 가 만드는 격자는
// `{ steps: Int16Array(4096), parent: Int16Array(4096) }` 이며 steps 는 자기 지면에서의 걸음 수(닿지 못하면 -1), parent 는 한 걸음 앞 블록의 번호(출발 블록과 닿지 못한 블록은 -1)다. (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
export const AiRouteField = Object.freeze({
    kCell: 4,  // 블록 한 변의 칸 수다.
    kSize: 64, // 한 변의 블록 수다(256칸 지도).
});
// 블록 중심까지의 칸 수다(cpppj 의 정수 나눗셈 kCell / 2). (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
const HALF_CELL = 2;
// int32 최댓값이다(배치 점수 보정의 상한). (2026-12-24 E3011)
const INT32_MAX = 2147483647;

// C++ std::min/std::max와 같은 비교 순서다(NaN·부호 0 처리까지 같게 하려고 Math.min/max를 쓰지 않는다). (2026-12-24 E3011)
const minOf = (a, b) => (b < a ? b : a);
// 두 값 중 큰 쪽을 C++ std::max와 같은 비교 순서로 고른다.
const maxOf = (a, b) => (a < b ? b : a);
// uint32 횟수를 1 올린다(C++ 부호 없는 넘침과 같다). (2026-12-24 E3011)
const increment = (value) => (value + 1) >>> 0;

// 우회 격자의 이웃 블록 방향이다(동·남·서·북 고정 순서). (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
const ROUTE_NEIGHBORS = Object.freeze([[1, 0], [0, 1], [-1, 0], [0, -1]]);

// 두 점 사이의 거리다. (2026-12-24 E3011)
function distance(ax, ay, bx, by) { const dx = ax - bx, dy = ay - by; return Math.sqrt(dx * dx + dy * dy); }
// 번호 오름차순 목록에서 key(item)이 sid 이상인 첫 위치를 찾는다(std::lower_bound). (2026-12-24 E3011)
function lowerBound(items, sid, key) {
    let low = 0, high = items.length;
    // 반열린 구간을 절반씩 줄인다.
    while (low < high) { const middle = (low + high) >>> 1; if (key(items[middle]) < sid) low = middle + 1; else high = middle; }
    return low;
}
// 번호 오름차순 메모에서 표적을 찾는다. 없으면 null이다. (2026-12-24 E3011)
function findNote(notes, sid) {
    const found = lowerBound(notes, sid, (note) => note.sid);
    return found !== notes.length && notes[found].sid === sid ? notes[found] : null;
}
// 번호 오름차순 스냅샷에서 객체를 찾는다. 없으면 null이다. (2026-12-24 E3011)
function findUnit(world, sid) {
    const found = lowerBound(world.units, sid, (unit) => unit.sid);
    return found !== world.units.length && world.units[found].sid === sid ? world.units[found] : null;
}
// 이 AI가 공격 대상으로 삼을 수 있는 살아 있는 적 객체인지 돌려준다. (2026-12-24 E3011)
function isHostileTarget(world, unit) {
    return unit.owner < world.hostile.length && world.hostile[unit.owner] && unit.kind !== AiTargetKind.Ignored && unit.hp > 0;
}
// 표적이 지금 제외 중인지 돌려준다. (2026-12-24 E3011)
function isHeld(plan, sid, now) {
    // 제외 목록에서 아직 기한이 남은 같은 번호를 찾는다.
    for (const hold of plan.holds) if (hold.sid === sid && hold.until > now) return true;
    return false;
}
// 표적을 지정 시간 동안 거점 후보에서 뺀다. 이미 있으면 기한만 늘린다. (2026-12-24 E3011)
function hold(plan, sid, until) {
    // 같은 번호의 기존 항목을 먼저 찾는다.
    for (const item of plan.holds) if (item.sid === sid) { item.until = maxOf(item.until, until); return; }
    if (plan.holds.length >= MAXIMUM_HOLDS) plan.holds.shift(); // 가장 오래된 항목을 버려 상한을 지킨다.
    plan.holds.push({ sid, until });
}
// 거점을 해제한다. 기존 다리 경로 상태의 초기화는 Session 쪽이 overriding 변화를 보고 수행한다. (2026-12-24 E3011)
function clearFoothold(plan) { plan.foothold = createAiImprovedFoothold(); }
// 가장 가까운 자기 지면 표본(없으면 본진)까지의 거리를 돌려주고 그 위치를 anchor `{ x, y }` 상자에 쓴다. (2026-12-24 E3011)
function nearestAnchor(world, x, y, anchor) {
    let best = distance(x, y, world.homeX, world.homeY); anchor.x = world.homeX; anchor.y = world.homeY;
    // 모든 자기 다리·신전 표본을 견준다. 같은 거리면 먼저 나온 표본을 유지한다.
    for (const item of world.anchors) { const current = distance(x, y, item[0], item[1]); if (current < best) { best = current; anchor.x = item[0]; anchor.y = item[1]; } }
    return best;
}
// 거점에서 표적까지 허용하는 가장 먼 거리다. 자기 대표 사거리(없으면 기본값)에서 여유를 뺀다. 자기 다리가 이 거리 안에 있으면 이미 사격 위치다. (2026-12-24 E3011)
function standoff(world) {
    const reach = world.reach > 0.0 ? world.reach : DEFAULT_REACH;
    return maxOf(MINIMUM_STANDOFF, minOf(reach, REACH_CAP) - REACH_MARGIN);
}
// 칸과 그 둘레 한 칸(3×3)이 모두 열린 하늘인지 돌려준다. 조회가 없으면 모두 열려 있다고 본다. (2026-12-24 E3011)
function openSky(world, x, y) {
    if (!world.cell) return true;
    const cx = Math.trunc(x), cy = Math.trunc(y);
    // 3×3 칸 가운데 하나라도 막혀 있으면 다리 끝을 둘 수 없다.
    for (let dy = -1; dy <= 1; dy += 1) for (let dx = -1; dx <= 1; dx += 1) if (world.cell(cx + dx, cy + dy) !== AiCell.Open) return false;
    return true;
}
// 자기 지면 (ax,ay)에서 거점 (x,y)까지의 직선을 한 칸 간격으로 살펴 남의 섬·다리·시설에 가로막히는지 돌려준다.
// 기존 다리 탐색은 목표와의 거리만 줄여 가므로, 직선이 막힌 지점은 섬을 돌아가지 못하고 멈추기 쉽다. 자기 칸은 지나온 자리로 보고 허용한다. (2026-12-24 E3011)
function clearLine(world, ax, ay, x, y) {
    if (!world.cell) return true;
    const length = distance(ax, ay, x, y);
    const steps = Math.trunc(Math.ceil(length));
    // 양 끝을 뺀 사이 칸을 차례로 본다.
    for (let index = 1; index < steps; index += 1) {
        const px = ax + (x - ax) * index / steps, py = ay + (y - ay) * index / steps;
        if (world.cell(Math.floor(px), Math.floor(py)) === AiCell.Foreign) return false;
    }
    return true;
}
// 표적의 남은 필요 가치(전략 가치 × 아직 덮이지 않은 비율)다. (2026-12-24 E3011)
function need(note) { return note.value * (1.0 - note.coverage); }
// 한 번의 평가 안에서 우회 격자를 필요할 때 한 번만 만드는 보관함이다(cpppj RouteCache). built: 격자를 이미 만들었는가, field: 만들어 둔 격자. (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
function createRouteCache() { return { built: false, field: null }; }
// 보관함의 격자를 처음 필요할 때 만들고 같은 격자를 돌려준다(cpppj RouteCache::Get). (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
function routeGet(route, world) { if (!route.built) { route.field = buildAiRouteField(world); route.built = true; } return route.field; }
// 좌표가 속한 블록 번호다. 지도 밖이면 -1이다. (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
function routeBlock(x, y) {
    const bx = Math.trunc(Math.floor(x) / AiRouteField.kCell), by = Math.trunc(Math.floor(y) / AiRouteField.kCell);
    if (x < 0.0 || y < 0.0 || bx >= AiRouteField.kSize || by >= AiRouteField.kSize) return -1;
    return by * AiRouteField.kSize + bx;
}
// 거점 (x,y)로 가는 우회 경로 위에서 지금 다리를 보낼 경유점을 정해 way `{ x, y }` 상자에 쓴다. 거점 쪽에서부터 거슬러 오며, 가장 가까운 자기 지면에서 직선으로 닿는 첫 블록 중심을 고른다.
// 그런 블록이 없으면 출발 쪽에서 아직 자기 지면이 닿지 않은 첫 블록 중심을 쓴다(원본 탐색이 시도하고, 못 가면 정체 판단이 포기한다). (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
function routeWaypoint(world, field, x, y, weights, way) {
    way.x = x; way.y = y;
    let block = routeBlock(x, y);
    let fallbackX = x, fallbackY = y;
    // 부모 사슬을 따라 출발 블록까지 거슬러 간다. 사슬 길이는 걸음 수를 넘지 않는다.
    for (let guard = 0; block >= 0 && guard <= AiRouteField.kSize * AiRouteField.kSize; guard += 1) {
        const cx = (block % AiRouteField.kSize) * AiRouteField.kCell + HALF_CELL, cy = Math.trunc(block / AiRouteField.kSize) * AiRouteField.kCell + HALF_CELL;
        const anchor = { x: 0, y: 0 }; const length = nearestAnchor(world, cx, cy, anchor);
        if (length >= weights.arriveDistance) {
            if (clearLine(world, anchor.x, anchor.y, cx, cy)) { way.x = cx; way.y = cy; return; }
            fallbackX = cx; fallbackY = cy; // 출발 쪽에 더 가까운 미도달 블록으로 계속 바꿔 간다.
        }
        block = field.parent[block];
    }
    way.x = fallbackX; way.y = fallbackY;
}
// 거점을 포기하고 표적을 실패 기한만큼 제외한다. (2026-12-24 E3011)
function failFoothold(plan, now, weights) {
    hold(plan, plan.foothold.target, now + weights.failedHoldSeconds); clearFoothold(plan); plan.counters.failed = increment(plan.counters.failed); plan.reason = AiImprovedReason.Failed;
}

// 전략 판본을 고른다. 데모·편집·멀티플레이는 명시 지정보다 먼저 기존 전략으로 고정하고, 명시 지정이 있으면 그 값, 테스트 아군은 개선,
// 그 밖에는 적 AI의 난이도가 어려움 또는 아주 어려움이거나 동맹 AI의 난이도가 아주 쉬움일 때만 개선이다(아주 쉬움 4를 `>= 3`으로 잘못 켜지 않도록 명시 비교한다). (2026-12-24 E3011, 동맹은 2026-12-27 E3038)
export function selectAiPolicy(query) {
    if (query.demo || query.editor || query.multiplayer) return AiPolicy.Legacy1078;
    if (query.forced !== null && query.forced !== undefined) return query.forced;
    if (query.testAlly) return AiPolicy.Improved20;
    if (query.enemyOfLocal && (query.level === AiDifficulty.Hard || query.level === AiDifficulty.VeryHard)) return AiPolicy.Improved20;
    if (!query.enemyOfLocal && query.level === AiDifficulty.VeryEasy) return AiPolicy.Improved20;
    return AiPolicy.Legacy1078;
}
// 전략 판본의 영어 이름("legacy"/"improved")이다. 로그·덤프·테스트 인자가 같은 이름을 쓴다. (2026-12-24 E3011)
export function aiPolicyName(policy) { return policy === AiPolicy.Improved20 ? 'improved' : 'legacy'; }

// TYPE flags2와 group 번호에서 표적 종류를 정한다. 제외 비트를 먼저 보고, 사제→신전→워크샾→제단→운반체→공급→방어벽→사격 시설→일반 시설 순으로 정한다.
// 사제는 걷는 유닛 비트도 함께 가지므로 운반체보다 먼저 검사한다. group 3(aviary, 비행체를 날려 공격하는 새집)은 사격 시설로 본다. group을 모르면 -1을 준다. (2026-12-24 E3011)
export function classifyAiTarget(flags2, group = -1) {
    flags2 >>>= 0;
    if (flags2 & IGNORED_FLAGS) return AiTargetKind.Ignored;
    if (flags2 & 0x200000) return AiTargetKind.Priest;
    if (flags2 & 0x200) return AiTargetKind.Temple;
    if (flags2 & 0x4000) return AiTargetKind.Workshop;
    if (flags2 & 0x80000000) return AiTargetKind.Altar;
    if (flags2 & 0x30000) return AiTargetKind.Carrier;
    if (flags2 & 0x800) return AiTargetKind.Supply;
    if (flags2 & 0x4000000) return AiTargetKind.Blocker;
    if (flags2 & 0x28000000) return AiTargetKind.Gun;
    if (flags2 & 0x40000) return group === AVIARY_GROUP ? AiTargetKind.Gun : AiTargetKind.Generic; // 새집은 비행체로 공격하므로 화력·위협 계산에 넣는다.
    return AiTargetKind.Ignored;
}
// 화력 계산에 쓰는 초당 피해(float)다. TYPE의 hpPerSec을 그대로 쓰되, 값이 없는 새집(group 3)은 비행체 공격을 대신하는 고정값을 쓴다. (2026-12-24 E3011)
export function aiUnitDps(group, typeDps) { return group === AVIARY_GROUP && !(typeDps > 0.0) ? AVIARY_DPS : typeDps; }
// 워크샾·신전·사제인지 돌려준다(일반 유닛보다 높은 전략 가치를 주는 세 종류). (2026-12-24 E3011)
export function isAiCoreTarget(kind) { return kind === AiTargetKind.Workshop || kind === AiTargetKind.Temple || kind === AiTargetKind.Priest; }
// 세 판본이 공유하는 기본 가중치다. 얼린 같은 객체를 모든 호출이 공유한다. (2026-12-24 E3011)
export function defaultAiImprovedWeights() { return DEFAULT_WEIGHTS; }

// AiImprovedReason의 영어 이름이다(로그·덤프용). 덤프와 반복 비교 도구가 그대로 읽는다. (2026-12-24 E3011)
export function aiImprovedReasonName(reason) {
    switch (reason) {
    case AiImprovedReason.NoEnemy: return 'no-enemy';
    case AiImprovedReason.AbilityOff: return 'ability-off';
    case AiImprovedReason.EconomyFirst: return 'economy-first';
    case AiImprovedReason.NoTarget: return 'no-target';
    case AiImprovedReason.AllCovered: return 'all-covered';
    case AiImprovedReason.TooDangerous: return 'too-dangerous';
    case AiImprovedReason.Blocked: return 'blocked';
    case AiImprovedReason.Outgunned: return 'outgunned';
    case AiImprovedReason.InPosition: return 'in-position';
    case AiImprovedReason.Selected: return 'selected';
    case AiImprovedReason.Kept: return 'kept';
    case AiImprovedReason.Reached: return 'reached';
    case AiImprovedReason.Failed: return 'failed';
    case AiImprovedReason.Losses: return 'losses';
    default: return 'none';
    }
}

// 표적의 전략 가치(int32)를 돌려준다. 종류별 기본값에 사격 시설의 위협(초당 피해), 본진 위협, 구출 가산을 더하고 주 적이 아니면 절반으로 줄인다(구출은 줄이지 않는다).
// 가산은 모두 유한하며 손실 상한과 함께 비교된다. (2026-12-24 E3011)
export function aiTargetValue(world, target, weights) {
    let value;
    switch (target.kind) {
    case AiTargetKind.Workshop: value = weights.workshopValue; break;
    case AiTargetKind.Temple: value = weights.templeValue; break;
    case AiTargetKind.Priest: value = target.owner < world.templeAlive.length && world.templeAlive[target.owner] ? weights.shieldedPriestValue : weights.priestValue; break;
    case AiTargetKind.Supply: value = weights.supplyValue; break;
    case AiTargetKind.Altar: value = weights.altarValue; break;
    case AiTargetKind.Carrier: value = weights.carrierValue; break;
    case AiTargetKind.Blocker: value = weights.blockerValue; break;
    case AiTargetKind.Gun: {
        const threat = target.dps < 0.0 ? 0.0 : 1000.0 < target.dps ? 1000.0 : target.dps; // std::clamp(dps, 0, 1000)과 같은 비교 순서다.
        value = weights.genericValue + (Math.trunc(threat) | 0); // 위협이 큰 사격 시설일수록 가치가 높다.
        if (target.range > 0.0 && distance(target.x, target.y, world.homeX, world.homeY) <= target.range) value += weights.homeThreatValue; // 본진을 사거리에 둔 시설의 제거가 먼저다.
        break;
    }
    case AiTargetKind.Generic: value = weights.genericValue; break;
    default: return 0;
    }
    if (target.holdsOwnPriest) return value + weights.rescueValue; // 구출 표적은 주 적이 아니어도 줄이지 않는다.
    if (world.enemy !== 0 && target.owner !== world.enemy) value = Math.trunc(value / 2); // 기존 AI와 같이 주 적이 아닌 소유자의 표적은 절반이다.
    return value;
}

// 표적의 체력 표본을 갱신하고 지금까지 관측한 실제 피해율(초당 체력 감소, 음수면 0)을 돌려준다. 표본이 없던 표적은 0이다.
// 관측은 결과(체력 감소)만 본다. 어느 시설이 어느 표적을 쏘는지 추정하면 실제 사격 규칙과 어긋나 덮임을 과대평가하게 된다.
// 같은 번호가 다른 객체로 바뀌어 체력이 늘었으면 피해율은 0이고 표본은 창 간격 뒤 새 값으로 넘어간다. (2026-12-24 E3011)
export function observeAiDamage(sample, hp, now, weights) {
    let rate = 0;
    if (now > sample.olderTime && sample.olderHp > hp) rate = (sample.olderHp - hp) / (now - sample.olderTime);
    if (now - sample.recentTime >= weights.damageWindowSeconds) { sample.olderHp = sample.recentHp; sample.olderTime = sample.recentTime; sample.recentHp = hp; sample.recentTime = now; } // 창을 한 칸 민다.
    return rate;
}
// 아직 기한이 남은 예정 화력 가운데 이 표적 몫의 합이다. 기한이 지난 예약은 세지 않는다. (2026-12-24 E3011)
export function aiReservedDps(reservations, target, now) {
    let total = 0;
    // 같은 표적의 유효한 예약을 모두 더한다.
    for (const reservation of reservations) if (reservation.target === target && reservation.until > now && reservation.dps > 0.0) total += reservation.dps;
    return total;
}

// 피해율이 기간 안에 표적 체력을 얼마나 덮는지 0..1로 돌려준다(화력×시간을 체력으로 나눈 값을 1에서 자른다). 체력이 1 미만이면 1로 본다. (2026-12-24 E3011)
export function aiCoverage(hp, dps, horizonSeconds) {
    if (!(dps > 0.0) || !(horizonSeconds > 0.0)) return 0.0;
    const health = hp < 1 ? 1.0 : hp;
    return minOf(1.0, dps * horizonSeconds / health);
}

// 우회 격자를 만든다. 출발 블록(자기 다리·본진)에서 너비 우선으로 넓히며, 블록 16칸 가운데 하나라도 남의 것(Foreign)이면 지날 수 없다.
// 출발 블록은 번호 오름차순으로 넣고 이웃은 동·남·서·북 순서로 넓혀 같은 입력이면 같은 경로가 나온다. 점유 조회(world.cell)가 없으면 모든 블록을 지날 수 있다.
// 원본 다리 탐색은 목표와의 거리만 줄여 가므로 섬을 돌아가지 못한다. 이 격자의 경로를 경유점 삼아 한 구간씩 직선으로 이어 가게 한다. (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
export function buildAiRouteField(world) {
    const size = AiRouteField.kSize, cell = AiRouteField.kCell;
    const field = { steps: new Int16Array(size * size).fill(-1), parent: new Int16Array(size * size).fill(-1) };
    const passable = new Int8Array(size * size); // 0 미확인, 1 지날 수 있음, 2 막힘이다. 필요한 블록만 점유를 읽는다.
    // 블록의 16칸을 처음 볼 때만 읽어 둔다.
    const open = (block) => {
        if (passable[block] !== 0) return passable[block] === 1;
        passable[block] = 1;
        if (world.cell) {
            const left = (block % size) * cell, top = Math.trunc(block / size) * cell;
            // 한 칸이라도 남의 섬·다리·시설이면 막힌 블록이다.
            for (let dy = 0; dy < cell && passable[block] === 1; dy += 1) for (let dx = 0; dx < cell; dx += 1) if (world.cell(left + dx, top + dy) === AiCell.Foreign) { passable[block] = 2; break; }
        }
        return passable[block] === 1;
    };
    const queue = [];
    // 자기 지면이 있는 블록을 걸음 0의 출발점으로 넣는다.
    const seed = (x, y) => {
        const block = routeBlock(x, y);
        if (block >= 0 && field.steps[block] < 0) { field.steps[block] = 0; queue.push(block); }
    };
    seed(world.homeX, world.homeY);
    // 자기 다리 표본을 스냅샷 순서로 넣은 뒤 블록 번호 순서로 정렬해 출발 순서를 고정한다.
    for (const anchor of world.anchors) seed(anchor[0], anchor[1]);
    queue.sort((left, right) => left - right);
    // 들어간 순서대로 꺼내며 이웃을 넓힌다.
    for (let head = 0; head < queue.length; head += 1) {
        const block = queue[head], bx = block % size, by = Math.trunc(block / size);
        // 네 이웃을 고정 순서(동·남·서·북)로 본다.
        for (const step of ROUTE_NEIGHBORS) {
            const nx = bx + step[0], ny = by + step[1];
            if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
            const next = ny * size + nx;
            if (field.steps[next] >= 0 || !open(next)) continue;
            field.steps[next] = field.steps[block] + 1;
            field.parent[next] = block;
            queue.push(next);
        }
    }
    return field;
}

// 거점 좌표 하나를 평가한다. 지도 가장자리·막힌 칸·이미 자기 지면 가까이·손실 상한 초과·경로 차단을 차례로 걸러 값이 없으면 null, 아니면 점수를 돌려준다.
// 직선이 막혀 있으면 우회 격자의 걸음 수(×4칸)를 다리 거리로 쓰며, 우회로도 닿지 못하거나 걸음 한도를 넘으면 값이 없다.
// reason `{ value }` 상자에는 값이 없는 이유(TooDangerous/Blocked/InPosition)를 적는다. target은 cpppj 서명을 맞추기 위한 인자이며 읽지 않는다.
// 공개 평가는 자기만의 우회 격자를 쓴다(여러 지점을 견주는 선택 함수는 격자 하나를 나눠 쓴다). (2026-12-24 E3011, E3012: 우회 반영)
export function scoreAiFootholdPoint(world, note, target, x, y, weights, reason) {
    const route = createRouteCache(), detour = { value: false };
    return scorePoint(world, note, x, y, weights, reason, route, detour);
}
// 거점 좌표 평가의 본체다(cpppj ScorePoint). 지도 가장자리·이미 확보한 위치·손실 상한·경로를 차례로 걸러 낸 뒤 점수를 계산한다.
// 우회가 필요하면 detour `{ value }` 상자에 참을 적는다(경유점은 고른 뒤에 한 번만 계산한다). route 는 createRouteCache 의 보관함이다. (2026-12-24 E3012: cpppj CP-AI20-T1 우회 다리 계획 이식)
function scorePoint(world, note, x, y, weights, reason, route, detour) {
    detour.value = false;
    const limit = world.mapLimit;
    if (!(x > weights.edgeMargin && y > weights.edgeMargin && x < limit - weights.edgeMargin && y < limit - weights.edgeMargin)) return null;
    if (!openSky(world, x, y)) { reason.value = AiImprovedReason.Blocked; return null; }
    const anchor = { x: 0, y: 0 }; const length = nearestAnchor(world, x, y, anchor);
    if (length < weights.arriveDistance) { reason.value = AiImprovedReason.InPosition; return null; }
    let threat = 0;
    // 이 지점을 사거리(여유 1칸)에 둔 살아 있는 적 사격 시설의 화력을 모두 더한다.
    for (const gun of world.units) {
        if (!isHostileTarget(world, gun) || gun.kind !== AiTargetKind.Gun || !(gun.dps > 0.0)) continue;
        if (distance(x, y, gun.x, gun.y) <= gun.range + 1.0) threat += gun.dps;
    }
    const budget = note.rescue ? weights.rescueThreatBudget : isAiCoreTarget(note.kind) ? weights.coreThreatBudget : weights.threatBudget;
    if (threat > budget) { reason.value = AiImprovedReason.TooDangerous; return null; }
    let travel = length; // 다리로 가야 하는 거리다.
    if (!clearLine(world, anchor.x, anchor.y, x, y)) { // 직선이 막혔으면 우회 격자로 닿는지 본다.
        const block = routeBlock(x, y); const steps = block < 0 ? -1 : routeGet(route, world).steps[block];
        if (steps < 0 || steps > weights.detourLimitSteps) { reason.value = AiImprovedReason.Blocked; return null; }
        travel = maxOf(length, steps * AiRouteField.kCell); detour.value = true;
    }
    const score = need(note) * 100.0 / (100.0 + travel * weights.distanceScale) - threat * weights.threatWeight;
    if (!(score > 0.0)) { reason.value = AiImprovedReason.TooDangerous; return null; }
    return score;
}

// 표적 메모에서 가장 점수가 높은 거점을 고른다. 표적마다 "가장 가까운 자기 지면 방향"(정면)과 여덟 방위로, 사거리 안의 세 가지 거리만큼 물러난 열린 하늘 지점을 견준다(우회·측면 후보).
// 자기 다리가 이미 사거리 안에 닿은 표적은 다리 대신 배치에 맡긴다(InPosition). 제외 중인 표적과 필요 가치가 작은 표적은 건너뛴다.
// 동점은 표적 번호가 작은 쪽, 그다음 방향 번호가 작은 쪽이다. rescueOnly가 참이면(자원 연결이 아직 먼저일 때) 자기 사제 구출 표적만 후보로 삼는다.
// reason `{ value }` 상자에 결론을 쓴다. (2026-12-24 E3011)
export function chooseAiFoothold(world, plan, weights, reason, rescueOnly = false) {
    let best = createAiImprovedFoothold(), anyTarget = false, anyNeed = false, anyDanger = false, anyInPosition = false, anyBlocked = false;
    const limit = standoff(world), route = createRouteCache();
    // 표적 메모를 번호 순서로 방문한다. 동점은 먼저 나온 후보가 유지된다.
    for (const note of plan.targets) {
        if (rescueOnly && !note.rescue) continue; // 자원이 먼저일 때는 구출만 예외다.
        anyTarget = true;
        if (need(note) < weights.minimumNeed) continue;
        anyNeed = true;
        if (isHeld(plan, note.sid, world.now)) continue;
        const target = findUnit(world, note.sid);
        if (!target) continue;
        const anchor = { x: 0, y: 0 }; const anchorDistance = nearestAnchor(world, target.x, target.y, anchor);
        if (anchorDistance <= limit) { anyInPosition = true; continue; } // 자기 다리가 이미 사거리 안에 닿은 표적은 다리 대신 배치가 맡는다.
        // 물러날 거리는 사거리 끝에서부터 안쪽으로 세 단계다. 바깥쪽 후보를 먼저 보므로 동점이면 더 안전한 바깥쪽이 남는다.
        for (let step = 0; step < RADIUS_COUNT; step += 1) {
            const radius = maxOf(MINIMUM_STANDOFF, limit - RADIUS_STEP * step);
            if (step > 0 && radius >= limit - RADIUS_STEP * (step - 1)) break; // 하한에 걸려 같은 거리를 되풀이하지 않는다.
            // 후보 0은 정면(자기 지면 방향), 1..8은 고정 방위다.
            for (let index = 0; index <= DIRECTIONS.length; index += 1) {
                let dx, dy;
                if (index === 0) { dx = (anchor.x - target.x) / anchorDistance; dy = (anchor.y - target.y) / anchorDistance; }
                else { dx = DIRECTIONS[index - 1][0]; dy = DIRECTIONS[index - 1][1]; }
                const x = Math.floor(target.x + dx * radius), y = Math.floor(target.y + dy * radius); // 칸 좌표로 내려 판본 사이의 소수 차이를 없앤다.
                const local = { value: AiImprovedReason.None }, detour = { value: false };
                const score = scorePoint(world, note, x, y, weights, local, route, detour);
                if (score === null) { if (local.value === AiImprovedReason.TooDangerous) anyDanger = true; else if (local.value === AiImprovedReason.InPosition) anyInPosition = true; else if (local.value === AiImprovedReason.Blocked) anyBlocked = true; continue; }
                if (!best.valid || score > best.score) best = { valid: true, target: note.sid, x: Math.fround(x), y: Math.fround(y), score, rescue: note.rescue, wayX: Math.fround(x), wayY: Math.fround(y), detour: detour.value, link: false };
            }
        }
    }
    if (best.valid && best.detour) { // 고른 거점이 우회 거점이면 지금 보낼 경유점을 한 번 계산한다.
        const way = { x: 0, y: 0 }; routeWaypoint(world, routeGet(route, world), best.x, best.y, weights, way);
        best.wayX = Math.fround(way.x); best.wayY = Math.fround(way.y);
    }
    if (best.valid) reason.value = AiImprovedReason.Selected;
    else if (anyDanger) reason.value = AiImprovedReason.TooDangerous;
    else if (anyBlocked) reason.value = AiImprovedReason.Blocked;
    else if (anyInPosition) reason.value = AiImprovedReason.InPosition;
    else if (anyTarget && !anyNeed) reason.value = AiImprovedReason.AllCovered;
    else if (anyTarget) reason.value = AiImprovedReason.AllCovered; // 필요는 있으나 모두 제외 중이면 기다린다.
    else reason.value = AiImprovedReason.NoTarget;
    return best;
}

// 전략을 한 번 평가한다. 표적 메모 갱신 → 관문(주 적·기능·자원) → 손실 한도와 전력 열세 → 현재 거점 재평가 → 새 거점 선택 순서로 표적 메모·예정 화력·제외 목록을 갱신하고 거점을 유지/교체/해제한다.
// 평가 주기와 무관하게 호출 즉시 계산한다. (2026-12-24 E3011)
export function evaluateAiImprovedPlan(plan, world, weights) {
    plan.counters.evaluations = increment(plan.counters.evaluations);
    const now = world.now;
    plan.holds = plan.holds.filter((item) => item.until > now);
    plan.reservations = plan.reservations.filter((reservation) => reservation.until > now);
    let guns = 0, ownPower = 0, enemyPower = 0;
    // 살아 있는 자기 사격 시설 수(손실 추적용)와 양쪽의 화력 합(전력 비교용)을 센다.
    for (const unit of world.units) {
        if (unit.kind !== AiTargetKind.Gun || unit.hp <= 0) continue;
        if (unit.owner === world.owner) { guns += 1; ownPower += unit.dps > 0.0 ? unit.dps : 0.0; }
        else if (isHostileTarget(world, unit)) enemyPower += unit.dps > 0.0 ? unit.dps : 0.0;
    }
    // 지난 평가보다 줄어든 시설 하나마다 손실 시각을 적고, 창을 벗어난 기록은 버린다.
    for (let lost = plan.lastGuns - guns; lost > 0; lost -= 1) plan.lossTimes.push(now);
    plan.lossTimes = plan.lossTimes.filter((time) => !(now - time > weights.lossWindowSeconds));
    plan.lastGuns = guns;
    const samples = []; // 이번 평가에 살아 있는 표적의 표본만 남긴다.
    plan.targets = []; let rescueActive = false;
    // 살아 있는 적 표적마다 가치와 덮임을 적는다. 스냅샷이 번호 순서이므로 메모도 번호 순서다.
    for (const unit of world.units) {
        if (!isHostileTarget(world, unit)) continue;
        const note = createAiImprovedTargetNote(); note.sid = unit.sid; note.kind = unit.kind; note.value = aiTargetValue(world, unit, weights); note.rescue = Boolean(unit.holdsOwnPriest);
        note.vulnerablePriest = unit.kind === AiTargetKind.Priest && !(unit.owner < world.templeAlive.length && world.templeAlive[unit.owner]);
        const found = lowerBound(plan.samples, unit.sid, (item) => item.sid);
        const sample = found !== plan.samples.length && plan.samples[found].sid === unit.sid ? { ...plan.samples[found] } : createAiImprovedDamageSample(unit.sid, unit.hp, now, unit.hp, now);
        const dps = observeAiDamage(sample, unit.hp, now, weights) + aiReservedDps(plan.reservations, unit.sid, now); // 실제 피해율 + 방금 배치한 시설의 예정 화력이다.
        samples.push(sample);
        const horizon = note.rescue ? weights.rescueHorizonSeconds : weights.horizonSeconds;
        note.coverage = aiCoverage(unit.hp, dps, horizon);
        note.saturated = !note.rescue && dps * horizon >= weights.saturationRatio * (unit.hp < 1 ? 1.0 : unit.hp); // 과잉 피해는 추가 이득이 아니다.
        rescueActive = rescueActive || note.rescue;
        plan.targets.push(note);
    }
    plan.samples = samples;
    if (plan.idleGrantUntil > 0.0 && now >= plan.idleGrantUntil) { plan.idleGrantUntil = 0.0; plan.geyserIdleSince = -1.0; } // 내준 시간이 끝나면 자원 다리가 다시 한가한지부터 새로 잰다.
    if (!plan.overriding) { // 거점용으로 경로 상태를 쓰는 동안에는 자원 다리의 한가함을 관측할 수 없다.
        if (world.geyserIdle) { if (plan.geyserIdleSince < 0.0) plan.geyserIdleSince = now; } else plan.geyserIdleSince = -1.0;
        if (plan.geyserIdleSince >= 0.0 && now - plan.geyserIdleSince >= weights.geyserIdleSeconds) plan.idleGrantUntil = now + weights.idleSliceSeconds;
    }
    if (world.enemy === 0) { clearFoothold(plan); plan.reason = AiImprovedReason.NoEnemy; return; }
    if (!world.mayAdvance) { clearFoothold(plan); plan.reason = AiImprovedReason.AbilityOff; return; }
    // 자원 연결이 끝났거나, 쓸 돈이 충분히 쌓였거나(거점이 이미 있으면 기준 비용만 넘어도 유지한다), 자원 다리가 오래 할 일이 없으면 공격 거점을 연다.
    const spare = world.wallet - world.baseCost;
    const rich = spare > weights.attackReserve || (plan.foothold.valid && !plan.foothold.rescue && spare > 0);
    const economyReady = world.resourcesReady || rich || now < plan.idleGrantUntil;
    if (!economyReady && !rescueActive) { clearFoothold(plan); plan.reason = AiImprovedReason.EconomyFirst; return; }
    if (plan.lossTimes.length >= weights.lossLimit) { // 손해가 이어지면 전진을 멈추고 한동안 본진을 지킨다.
        if (plan.foothold.valid && !plan.foothold.rescue) hold(plan, plan.foothold.target, now + weights.failedHoldSeconds);
        plan.retreatUntil = now + weights.retreatSeconds; plan.lossTimes = []; plan.counters.losses = increment(plan.counters.losses);
    }
    const retreating = now < plan.retreatUntil;
    const outgunned = enemyPower > maxOf(weights.forceFloor, ownPower * weights.forceRatio); // 훨씬 강한 적에게 다리를 대 주지 않는다.
    if ((retreating || outgunned) && !rescueActive) { clearFoothold(plan); plan.reason = retreating ? AiImprovedReason.Losses : AiImprovedReason.Outgunned; return; }
    const rescueOnly = !economyReady || retreating || outgunned; // 자원이 먼저이거나 후퇴 중이거나 열세인 동안에는 구출 표적만 다리를 쓴다.
    const chooseReason = { value: AiImprovedReason.None };
    let candidate = chooseAiFoothold(world, plan, weights, chooseReason, rescueOnly);
    // 마무리: 사격 시설로 적을 깎아도 사제를 잡으려면 걷는 운반체가 건너갈 지면 연결이 필요하다. 우세할 때 적 신전(없으면 사제) 쪽으로 원본의 신전 연결 목표처럼 다리를 직접 잇는다. (2026-12-24 E3012: cpppj 연결 거점)
    const linkPossible = !rescueOnly && world.linkTarget !== 0 && !world.linked && guns > 0 && ownPower >= enemyPower * weights.linkForceRatio;
    const rescueCandidate = candidate.valid && candidate.rescue;
    if (plan.foothold.valid && plan.foothold.link) { // 연결 거점은 표적 메모·지점 평가 대신 연결 여부만 본다.
        if (world.linked && plan.foothold.target === world.linkTarget) { hold(plan, plan.foothold.target, now + weights.reachedHoldSeconds); clearFoothold(plan); plan.counters.reached = increment(plan.counters.reached); plan.reason = AiImprovedReason.Reached; return; }
        if (linkPossible && plan.foothold.target === world.linkTarget && !rescueCandidate) { // 표적이 움직였으면(사제) 좌표만 따라간다.
            plan.foothold.x = plan.foothold.wayX = world.linkX; plan.foothold.y = plan.foothold.wayY = world.linkY; plan.reason = AiImprovedReason.Kept; return;
        }
        clearFoothold(plan); // 우세를 잃었거나 표적이 사라졌다.
    }
    if (linkPossible && !rescueCandidate && !isHeld(plan, world.linkTarget, now)) candidate = { valid: true, target: world.linkTarget, x: world.linkX, y: world.linkY, score: weights.linkScore, rescue: false, wayX: world.linkX, wayY: world.linkY, detour: false, link: true };
    if (plan.foothold.valid) {
        const note = findNote(plan.targets, plan.foothold.target); const target = findUnit(world, plan.foothold.target);
        if (!note || !target || need(note) < weights.minimumNeed) clearFoothold(plan); // 표적이 사라졌거나 이제 충분히 덮였다.
        else if (plan.foothold.rescue !== note.rescue || (rescueOnly && !note.rescue)) clearFoothold(plan); // 사제가 풀려났거나 넘겨졌으면(또는 자원이 다시 먼저가 되면) 새로 고른다.
        else {
            const local = { value: AiImprovedReason.None }, route = createRouteCache(), detour = { value: false };
            let rescored = scorePoint(world, note, plan.foothold.x, plan.foothold.y, weights, local, route, detour);
            const near = { x: 0, y: 0 };
            if (nearestAnchor(world, target.x, target.y, near) <= standoff(world)) { rescored = null; local.value = AiImprovedReason.InPosition; } // 자기 다리가 표적을 사거리 안에 두었다.
            if (rescored === null && local.value === AiImprovedReason.InPosition) { // 자기 지면이 거점 가까이(또는 표적 사거리 안)에 닿았다.
                hold(plan, plan.foothold.target, now + weights.reachedHoldSeconds); clearFoothold(plan); plan.counters.reached = increment(plan.counters.reached); plan.reason = AiImprovedReason.Reached; return;
            }
            if (rescored === null) clearFoothold(plan); // 거점이 너무 위험해졌다.
            else {
                const rescueSwitch = candidate.valid && candidate.rescue && !plan.foothold.rescue; // 구출은 유지 시간과 무관하게 바로 갈아탄다.
                const betterSwitch = candidate.valid && (candidate.link || (candidate.target !== plan.foothold.target && now - plan.footholdSince >= weights.minimumHoldSeconds && candidate.score > rescored * weights.switchRatio)); // 연결 거점은 바로 갈아탄다.
                if (!rescueSwitch && !betterSwitch) {
                    const way = { x: plan.foothold.x, y: plan.foothold.y };
                    if (detour.value) routeWaypoint(world, routeGet(route, world), plan.foothold.x, plan.foothold.y, weights, way);
                    if (Math.fround(way.x) !== plan.foothold.wayX || Math.fround(way.y) !== plan.foothold.wayY) { plan.lastProgress = now; plan.searchFailures = 0; } // 경유점이 앞으로 옮겨 갔으면 다리가 우회로를 따라 나아간 것이다.
                    plan.foothold.wayX = Math.fround(way.x); plan.foothold.wayY = Math.fround(way.y); plan.foothold.detour = detour.value;
                    plan.foothold.score = rescored; plan.reason = AiImprovedReason.Kept; return;
                }
            }
        }
    }
    if (candidate.valid) {
        plan.foothold = { ...candidate }; plan.footholdSince = now; plan.lastProgress = now; plan.bestDistance = FAR; plan.searchFailures = 0;
        plan.generation = increment(plan.generation); plan.counters.selections = increment(plan.counters.selections); plan.reason = AiImprovedReason.Selected; return;
    }
    clearFoothold(plan);
    plan.reason = rescueOnly && chooseReason.value === AiImprovedReason.NoTarget ? (retreating ? AiImprovedReason.Losses : outgunned ? AiImprovedReason.Outgunned : AiImprovedReason.EconomyFirst) : chooseReason.value;
}

// 기존 AI의 배치 표적 점수(int32)를 보정한다. 구출 → 핵심 가산 → 중복 화력 감점 순서다. 구출 표적은 크게 올리고, 핵심 표적은 유한하게 올리며, 이미 충분한 피해를 받고 있는 표적은 낮춘다.
// 피해율이 과잉인 표적(구출 제외)은 최소 점수 1을 돌려준다. 기존 전략이거나 메모에 없는 표적이거나 점수가 0 이하면 입력을 그대로 돌려준다. (2026-12-24 E3011)
export function adjustAiDropScore(plan, target, score, weights) {
    if (plan.policy !== AiPolicy.Improved20 || score <= 0) return score;
    const note = findNote(plan.targets, target);
    if (!note) return score;
    const clamp = (value) => (value < 1 ? 1 : INT32_MAX < value ? INT32_MAX : value); // 넘침 없이 양수 범위로 자른다.
    if (note.rescue) { plan.counters.adjusted = increment(plan.counters.adjusted); return clamp(score + weights.rescueDropBonus); }
    let value = score;
    if (note.kind === AiTargetKind.Workshop) value += weights.workshopDropBonus;
    else if (note.kind === AiTargetKind.Temple) value += weights.templeDropBonus;
    else if (note.kind === AiTargetKind.Priest && note.vulnerablePriest) value += weights.priestDropBonus;
    else if (note.kind === AiTargetKind.Supply) value += weights.supplyDropBonus;
    if (note.saturated) { plan.counters.covered = increment(plan.counters.covered); plan.counters.adjusted = increment(plan.counters.adjusted); return 1; } // 이미 넘치게 피해를 받는 표적을 노리는 후보는 최소 점수다(다른 후보가 있으면 그쪽이 남는다).
    if (note.coverage >= 1.0) { value = Math.trunc(value / maxOf(1, weights.coveredDivisor)); plan.counters.covered = increment(plan.counters.covered); } // 이미 처리 가능한 표적에 대한 추가 건설은 낮게 본다.
    else if (note.coverage > 0.0) value = Math.floor(value * (1.0 - weights.partialPenalty * note.coverage)); // 부족한 화력의 보강은 일부만 깎는다.
    const result = clamp(value);
    if (result !== score) plan.counters.adjusted = increment(plan.counters.adjusted);
    return result;
}

// 기존 AI가 "방금 성공한 배치를 한 번 더" 하려 할 때 허용할지 돌려준다. 표적이 이미 충분히 덮였으면(구출 표적 제외) 막는다. (2026-12-24 E3011)
export function allowAiRepeat(plan, target) {
    if (plan.policy !== AiPolicy.Improved20) return true;
    const note = findNote(plan.targets, target);
    if (note && !note.rescue && note.coverage >= 1.0) { plan.counters.vetoedRepeats = increment(plan.counters.vetoedRepeats); return false; }
    return true;
}

// 거점용 다리 진행의 결과(AiFootholdStatus)와 현재 다리 끝 좌표를 기록한다. 함수의 성공 반환이 아니라 다리 끝이 실제로 거점에 가까워졌는지를 진척으로 센다.
// 도달·실패·무진척 기한 초과를 판단해 거점을 해제하고 표적을 잠시 제외한다. pathValid가 거짓이면 아직 시작점이 없다는 뜻이며 진척으로 세지 않는다.
// now는 게임 논리 시각, bridgePeriod/bridgeStock은 다리 보충 주기(초)와 재고 목표 개수다. (2026-12-24 E3011)
export function noteAiBridgeProgress(plan, status, pathValid, pathX, pathY, now, bridgePeriod, bridgeStock, weights) {
    if (!plan.foothold.valid) return;
    if (status === AiFootholdStatus.Advanced) plan.counters.bridgeTicks = increment(plan.counters.bridgeTicks);
    if (status === AiFootholdStatus.Failed) { // 기존 탐색의 한 번 실패는 다음 호출이 시작점부터 다시 시도한다. 연속 실패가 쌓일 때만 포기한다.
        plan.searchFailures += 1;
        if (plan.searchFailures >= weights.searchFailureLimit) failFoothold(plan, now, weights);
        return;
    }
    if (status === AiFootholdStatus.Advanced && pathValid) {
        const length = distance(pathX, pathY, plan.foothold.x, plan.foothold.y);
        if (length <= weights.arriveDistance) { hold(plan, plan.foothold.target, now + weights.reachedHoldSeconds); clearFoothold(plan); plan.counters.reached = increment(plan.counters.reached); plan.reason = AiImprovedReason.Reached; return; }
        if (length < plan.bestDistance - 0.5) { plan.bestDistance = length; plan.lastProgress = now; plan.searchFailures = 0; }
    }
    const period = bridgePeriod > 1.0 ? bridgePeriod : 1.0;
    const stock = bridgeStock > 1 ? bridgeStock : 1.0;
    if (now - plan.lastProgress > weights.stallBaseSeconds + weights.stallPerPiece * period * stock) failFoothold(plan, now, weights); // 재고 보충을 기다리는 시간보다 길게 멈추면 정체다.
}

// 방금 배치한 시설의 예정 화력(float)을 표적에 예약한다. 다음 평가부터 같은 표적의 덮임에 반영된다. 상한을 넘으면 가장 오래된 예약부터 버린다. (2026-12-24 E3011)
export function noteAiDeployment(plan, target, dps, now, weights) {
    if (plan.policy !== AiPolicy.Improved20 || target === 0 || !(dps > 0.0)) return;
    if (plan.reservations.length >= MAXIMUM_RESERVATIONS) plan.reservations.shift();
    plan.reservations.push({ target, dps: Math.fround(dps), until: now + weights.reservationSeconds }); plan.counters.deployments = increment(plan.counters.deployments);
}

// 관측용 한 줄 요약이다(정책·결론·거점·횟수 20칸). 탭으로 구분하며 로그와 상태 덤프가 같은 형식을 쓴다. 소수는 내림한 정수로만 적어 판본·플랫폼의 서식 차이를 피한다. (2026-12-24 E3011)
export function describeAiImprovedPlan(plan) {
    let text = aiPolicyName(plan.policy);
    const add = (value) => { text += `\t${String(value + 0)}`; }; // 탭과 십진 정수 한 칸을 붙인다(−0은 0으로 적는다).
    text += `\t${aiImprovedReasonName(plan.reason)}`;
    add(plan.foothold.valid ? 1 : 0); add(plan.foothold.target); add(Math.floor(plan.foothold.x)); add(Math.floor(plan.foothold.y));
    add(Math.floor(plan.foothold.score)); add(plan.foothold.rescue ? 1 : 0);
    add(plan.counters.evaluations); add(plan.counters.selections); add(plan.counters.reached); add(plan.counters.failed); add(plan.counters.losses); add(plan.counters.bridgeTicks);
    add(plan.counters.adjusted); add(plan.counters.covered); add(plan.counters.vetoedRepeats); add(plan.counters.deployments);
    add(plan.targets.length); add(plan.holds.length);
    return text;
}
