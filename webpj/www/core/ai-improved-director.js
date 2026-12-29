// 20차 개선 AI: AI 본체(token)마다 개선 전략 상태(계획)를 보관하고 기존 AI의 프레임 순서에 끼워 넣는 연결 계층이다(cpppj `o/AiImprovedDirector.h/.cpp`, CP-AI20).
// 전략 계산은 ai-improved-strategy.js 의 순수 함수가 하고, 이 클래스는 수명(등록/삭제)·평가 주기·기존 다리 경로 상태의 전환만 맡는다.
// 사용법: Session이 AI 생성 직후 register, 소멸 직전 forget을 호출한다. 프레임마다 준비 단계 뒤 update, 다리 단계에서 bridges를 호출하고
//         bridges가 참이면 기존 다리 전략(RawAiBridgeStrategies.update)을 건너뛴다. 기존 전략으로 등록된 AI에는 모든 호출이 아무 일도 하지 않으며 어떤 hook도 부르지 않는다.
//  - new AiImprovedDirector(now, hooks, weights): now()는 게임 논리 시각(초)의 현재 값(cpppj의 `const double&` 참조 대신 조회 함수), hooks는 Session이 공급하는 월드 경계다.
//    hooks = { world(token)→월드 스냅샷(읽기 전용 조회), advance(token, x, y)→AiFootholdStatus(RawAiBridgeStrategies.foothold),
//    resetPath(token)(기존 다리 경로 상태 +3cc/+3d0/+3d4/+3d8/+5f0 을 원본 목표 변경 때와 같은 값으로 초기화),
//    pathPoint(token, point)→bool(현재 다리 끝 좌표 +3d0/+3d4 를 point `{ x, y }` 상자에 쓰고 지도 안의 유효한 좌표면 참), log?(token, text)(관측용 한 줄, 없으면 남기지 않는다) }.
//    world/advance/resetPath/pathPoint는 개선 전략 AI가 있으면 반드시 필요하다(도달한 위치에서 누락을 명시 실패로 알린다).
// 이 모듈은 DOM을 쓰지 않는다. (2026-12-24 E3011: cpppj CP-AI20 이식으로 추가)
import { AiPolicy, AiImprovedReason, createAiImprovedPlan, defaultAiImprovedWeights, describeAiImprovedPlan, evaluateAiImprovedPlan, noteAiBridgeProgress, adjustAiDropScore, allowAiRepeat, noteAiDeployment } from './ai-improved-strategy.js';

import { createAiPriestPlan, updateAiPriestPlan } from './ai-priest-safety.js';

// 개선 전략이 실제로 도달한 경계의 누락을 빈 성공으로 바꾸지 않는다. (2026-12-24 E3011)
function need(hook) {
    if (typeof hook !== 'function') throw new Error('개선 AI 실제 하위 미연결');
    return hook;
}

// AI별 개선 전략 상태의 소유자다. Session 하나에 하나를 두며 Session과 함께 사라진다. (2026-12-24 E3011)
export class AiImprovedDirector {
    // 게임 논리 시각 조회, 월드 접근 경계, 전략 가중치, token별 상태(항목 = { plan 전략 상태, bridgePeriod 마지막 평가 때의 다리 보충 주기(초), bridgeStock 마지막 평가 때의 다리 재고 목표,
    // logged 마지막으로 로그에 남긴 결론(같은 결론을 되풀이해 적지 않는다), loggedGeneration 마지막으로 로그에 남긴 거점 번호 })이다. (2026-12-24 E3011)
    #now;
    #hooks;
    #weights;
    #entries = new Map();

    // 생성은 게임 상태를 읽거나 바꾸지 않는다. (2026-12-24 E3011)
    constructor(now, hooks, weights = defaultAiImprovedWeights()) {
        if (typeof now !== 'function') throw new TypeError('개선 AI 게임 시각 조회 누락');
        this.#now = now;
        this.#hooks = hooks ?? {};
        this.#weights = weights;
    }

    // 새 AI 본체를 등록한다. 같은 token이 이미 있으면 새 상태로 바꾼다(이전 계획이 남지 않는다). 0 token은 등록하지 않는다. (2026-12-24 E3011)
    register(token, owner, policy) {
        if (token === 0) return;
        const plan = createAiImprovedPlan(); plan.policy = policy; plan.owner = owner; plan.nextEvaluation = this.#now(); // 첫 update에서 바로 평가한다.
        this.#entries.set(token, { plan, priest: createAiPriestPlan(), bridgePeriod: 0, bridgeStock: 0, logged: AiImprovedReason.None, loggedGeneration: 0 });
    }

    // AI 본체가 사라질 때 계획·예약·제외 목록을 모두 버린다(다음 AI에 붙지 않게). 없는 token은 무시한다. (2026-12-24 E3011)
    forget(token) { this.#entries.delete(token); }

    // 모든 계획을 버린다(미션 전환·정리). (2026-12-24 E3011)
    clear() { this.#entries.clear(); }

    // token의 전략 판본이다. 등록되지 않았으면 기존 전략이다. (2026-12-24 E3011)
    policy(token) { const found = this.#entries.get(token); return found === undefined ? AiPolicy.Legacy1078 : found.plan.policy; }

    // 개선 전략으로 등록된 항목만 돌려주어 기존 전략 AI에는 이후 동작이 없게 한다. (2026-12-24 E3011)
    #find(token) {
        const found = this.#entries.get(token);
        return found === undefined || found.plan.policy !== AiPolicy.Improved20 ? null : found;
    }

    // 결론이나 거점이 바뀌었을 때만 한 줄 남긴다(같은 결론·같은 거점을 프레임마다 되풀이해 적지 않는다). (2026-12-24 E3011)
    #log(token, entry) {
        if (!this.#hooks.log || (entry.logged === entry.plan.reason && entry.loggedGeneration === entry.plan.generation)) return;
        entry.logged = entry.plan.reason; entry.loggedGeneration = entry.plan.generation;
        this.#hooks.log(token, `Improved ${describeAiImprovedPlan(entry.plan)}`);
    }

    // 평가 주기가 되었으면 스냅샷을 받아 전략을 다시 평가한다. 기존 AI의 준비 단계 뒤에 호출한다. 주기가 되기 전에는 스냅샷도 만들지 않는다. (2026-12-24 E3011)
    update(token) {
        const entry = this.#find(token);
        if (!entry || !(this.#now() >= entry.plan.nextEvaluation)) return;
        const world = need(this.#hooks.world)(token);
        entry.bridgePeriod = world.bridgePeriod; entry.bridgeStock = world.bridgeStock;
        updateAiPriestPlan(entry.priest, world); // 사제가 피할 적 시설과 피난처다. (2026-12-29 E3064)
        evaluateAiImprovedPlan(entry.plan, world, this.#weights);
        entry.plan.nextEvaluation = this.#now() + this.#weights.evaluationSeconds;
        this.#log(token, entry);
    }

    // 거점이 있으면 기존 다리 경로 상태를 거점용으로 전환해 한 번 진행하고 참을 돌려준다. 거점이 없으면 경로 상태를 원본 목표용으로 되돌리고 거짓을 돌려준다.
    // 거점이 생기거나 바뀌거나 없어질 때만 기존 다리 경로 상태를 초기화한다(원본의 목표 변경 때와 같은 초기화). (2026-12-24 E3011)
    bridges(token) {
        const entry = this.#find(token);
        if (!entry) return false;
        const plan = entry.plan;
        if (!plan.foothold.valid) {
            if (plan.overriding) { need(this.#hooks.resetPath)(token); plan.overriding = false; } // 원본 목표가 깨끗한 경로 상태에서 다시 시작한다.
            return false;
        }
        if (!plan.overriding || plan.pathGeneration !== plan.generation) { need(this.#hooks.resetPath)(token); plan.overriding = true; plan.pathGeneration = plan.generation; }
        const status = need(this.#hooks.advance)(token, plan.foothold.wayX, plan.foothold.wayY); // 우회 중이면 경유점, 아니면 거점 자체다. (2026-12-24 E3012: cpppj CP-AI20-T1)
        const point = { x: 0, y: 0 }; const valid = need(this.#hooks.pathPoint)(token, point);
        noteAiBridgeProgress(plan, status, valid, point.x, point.y, this.#now(), entry.bridgePeriod, entry.bridgeStock, this.#weights);
        if (!plan.foothold.valid) { need(this.#hooks.resetPath)(token); plan.overriding = false; this.#log(token, entry); } // 도달/실패 뒤에는 다음 프레임부터 원본 목표가 이어받는다.
        return true;
    }

    // 배치 표적 점수 보정이다(RawAiDropTargets의 adjust hook). 기존 전략이면 입력 그대로다. (2026-12-24 E3011)
    adjustScore(token, target, score) { const entry = this.#find(token); return entry ? adjustAiDropScore(entry.plan, target, score, this.#weights) : score; }

    // 반복 배치 허용 여부다(RawAiDropSelection의 allowRepeat hook). 기존 전략이면 항상 허용이다. (2026-12-24 E3011)
    allowRepeat(token, target) { const entry = this.#find(token); return entry ? allowAiRepeat(entry.plan, target) : true; }

    // 방금 성공한 배치의 예정 화력을 기록한다. 기존 전략이면 기록하지 않는다. (2026-12-24 E3011)
    noteDeployment(token, target, dps) { const entry = this.#find(token); if (entry) noteAiDeployment(entry.plan, target, dps, this.#now(), this.#weights); }

    // 관측용 조회다. 등록되지 않았으면 null이다. 기존 전략 항목도 돌려준다(관측에서 정책 이름을 적기 위해서다). (2026-12-24 E3011)
    plan(token) { const found = this.#entries.get(token); return found === undefined ? null : found.plan; }

    // token의 사제 안전 상태다. 기존 전략이거나 등록되지 않았으면 null이다. (2026-12-29 E3064)
    priest(token) { const entry = this.#find(token); return entry ? entry.priest : null; }

    // 소유자 번호로 찾는 사제 안전 관측이다. 기존 전략이거나 없으면 null이다. (2026-12-29 E3064)
    priestOfOwner(owner) {
        // token 오름차순으로 찾는다. 한 소유자에는 AI 본체가 하나뿐이다.
        for (const token of [...this.#entries.keys()].sort((left, right) => left - right)) if (this.#entries.get(token).plan.owner === owner) return this.priest(token);
        return null;
    }

    // 소유자 번호로 찾는 관측용 조회다. 없으면 null이다. (2026-12-24 E3011)
    planOfOwner(owner) {
        // token 오름차순으로 찾는다(cpppj std::map의 순회 순서). 한 소유자에는 AI 본체가 하나뿐이다.
        for (const token of [...this.#entries.keys()].sort((left, right) => left - right)) { const entry = this.#entries.get(token); if (entry.plan.owner === owner) return entry.plan; }
        return null;
    }

    // 등록된 AI 수다(검사용). (2026-12-24 E3011)
    size() { return this.#entries.size; }
}
