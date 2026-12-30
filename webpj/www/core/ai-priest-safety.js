// 20차 개선 AI의 사제 안전 판단이다(cpppj `o/AiPriestSafety.h/.cpp`, CP1592 CP-AISAFE). 자기 사제가 위험한 곳으로 채집하거나 건설하러 가지 않게 한다.
// 사제는 신전 곁이 제자리다. 신전이 공격받아도 다른 곳으로 달아나지 않는다. 회수·제단·희생 의식·미션 대본의 이동에는 관여하지 않는다.
// 위험도는 그 자리를 쏠 수 있는 적 시설의 초당 피해 합이고, 머무는 시간을 곱한 예상 피해가 현재 체력의 정해진 비율을 넘으면 거부한다.
// 사용법: Session이 `new AiPriestGuard(now, hooks)`를 만들어 기존 사제 행동(raw-ai-priest-actions.js)의 채집·건설 요청을 감싼다. 기존 전략 AI(계획 없음)와 사제가 아닌 운반체에는 관여하지 않는다.
//  hooks = { plan(token)→사제 계획|null, priest(sid)→bool, position(sid)→{ x, y }, hitPoints(sid), occupied(sid)(의식·건설 예약 중), route(sid)→[{ x, y, time }](첫 점은 지금 자리, 멈춰 있으면 []),
//            stop(sid), home(token, sid)(원래 신전 복귀. 이미 신전 곁이거나 신전이 없으면 아무 일도 하지 않는다), log?(token, text) }
// 이 모듈은 DOM·난수·게임 상태를 쓰지 않는다. (2026-12-29 E3064: cpppj CP1592 이식으로 추가)
import { AiTargetKind } from './ai-improved-strategy.js';

// 시설이 쏠 수 있는 방향의 모양이다. Any: 모든 방향, Cross: 가로·세로, Line: 놓인 한 방향, Cone: 보는 방향의 부채꼴. (2026-12-29 E3064)
export const AiGunArc = Object.freeze({ Any: 0, Cross: 1, Line: 2, Cone: 3 });
// 사제를 보내는 까닭이다. None은 허락한 일이 없음, Rebuild는 신전이나 워크샾이 하나도 없을 때의 건설이다. (2026-12-29 E3064)
export const AiPriestErrand = Object.freeze({ None: 0, Build: 1, Rebuild: 2, Collect: 3 });
// 네 판본이 같이 쓰는 수치다. tests/ai-priest-safety.test.mjs가 cpppj 헤더의 이름·순서·값과 대조한다. (2026-12-29 E3064)
export const AI_PRIEST_SAFETY_WEIGHTS = Object.freeze({
    rangeMargin: 1.5,       // 시설의 사거리에 더하는 여유 칸이다.
    lineHalfWidth: 2.5,     // 캐논 사선의 중심에서 양쪽으로 위험하다고 보는 칸 수다.
    coneCosine: 0.766044443118978, // 부채꼴 반각 40도의 코사인이다.
    checkSeconds: 0.5,      // 이동 중 다시 살피는 간격이다.
    buildSeconds: 12.0,     // 보통 건설 자리에서 견뎌야 한다고 보는 시간이다. 새 건물도 함께 공격받으므로 넉넉히 잡는다.
    workSeconds: 2.0,       // 도착해 건설을 시작하기까지의 시간이다. 건물은 스스로 완성되므로 사제는 곧 신전으로 돌아간다. 다시 세울 때의 위험은 이 시간으로 본다.
    collectSeconds: 4.0,    // 채집 자리에 머무는 시간이다.
    enterRatio: 0.25,       // 보통 일에서 허용하는 예상 피해/현재 체력 비율이다.
    urgentRatio: 0.5,       // 다시 세울 때의 비율이다.
    leaveMargin: 0.25,      // 이미 간 일을 그만둘 때 더해 주는 여유다(들락날락 방지).
    lastResortRatio: 0.9,   // 안전한 자리가 없어 가장 덜 위험한 자리로 갈 때의 비율이다.
    holdSeconds: 30.0,      // 거부한 자리를 빼 두는 시간이다.
    holdRadius: 3.0,        // 거부한 자리로 보는 둘레다.
});
// 방향 0..7의 걸음이다(0은 위, 시계 방향). 원본 사격 방향 표와 같다. (2026-12-29 E3064)
const STEP_X = [0, 1, 1, 1, 0, -1, -1, -1], STEP_Y = [-1, -1, 0, 1, 1, 1, 0, -1];
// 같은 목적지로 보는 거리(칸)다. 실제 경로는 대상 옆이나 보정한 칸에서 끝난다. (2026-12-29 E3064)
const SAME_PLACE = 3.0;
// 건설하러 간 사제는 새 건물에 밀려 옆으로 옮겨지므로 이 거리까지 같은 일로 본다. (2026-12-29 E3064)
const BUILD_PLACE = 8.0;

// 두 점의 직선거리다. (2026-12-29 E3064)
function distanceOf(ax, ay, bx, by) { const dx = ax - bx, dy = ay - by; return Math.sqrt(dx * dx + dy * dy); }
// 직선 하나의 사선 안인지 본다. along은 쏘는 방향으로 나아간 거리, across는 옆으로 벗어난 거리다. (2026-12-29 E3064)
function onLine(along, across, reach, halfWidth) { return along >= -halfWidth && along <= reach && Math.abs(across) <= halfWidth; }
// 필요한 hook이 없으면 연결 누락을 알린다. (2026-12-29 E3064)
function need(hook) { if (typeof hook !== 'function') throw new Error('개선 AI 사제 안전의 연결 누락'); return hook; }

// 사제 한 명의 안전 상태를 만든다. guns/rebuilding은 updateAiPriestPlan이 채우고 나머지는 판단기가 쓴다. (2026-12-29 E3064)
export function createAiPriestPlan() {
    return {
        guns: [], rebuilding: false, holds: [], // holds = { x, y, until } 잠시 뺀 자리다.
        errand: AiPriestErrand.None, errandX: 0, errandY: 0, workUntil: 0, lastResort: false, nextCheck: 0, // workUntil: 이 시각까지는 도착해서 건설을 시작하도록 둔다.
        fallbackValid: false, fallbackHeld: false, fallbackThreat: 0, fallbackX: 0, fallbackY: 0, // 안전한 자리가 없을 때 쓸 가장 덜 위험한 합법 자리다.
        refusedSpots: 0, refusedMoves: 0, retreats: 0, lastResorts: 0,
    };
}
// 까닭마다 머무는 시간이다. (2026-12-29 E3064)
export function aiPriestStaySeconds(errand, weights = AI_PRIEST_SAFETY_WEIGHTS) {
    return errand === AiPriestErrand.Rebuild ? weights.workSeconds : errand === AiPriestErrand.Collect ? weights.collectSeconds : weights.buildSeconds;
}
// 허용하는 예상 피해 비율이다. 다시 세우기만 더 크다. (2026-12-29 E3064)
export function aiPriestRiskRatio(errand, weights = AI_PRIEST_SAFETY_WEIGHTS) {
    return errand === AiPriestErrand.Rebuild ? weights.urgentRatio : weights.enterRatio;
}
// 시설 하나가 (x, y)를 쏠 수 있는지 거리와 방향으로 본다. (2026-12-29 E3064)
export function aiPriestInFire(gun, x, y, weights = AI_PRIEST_SAFETY_WEIGHTS) {
    const reach = gun.range + weights.rangeMargin, dx = x - gun.x, dy = y - gun.y, distance = Math.sqrt(dx * dx + dy * dy), half = weights.lineHalfWidth;
    if (gun.arc === AiGunArc.Any) return distance <= reach;
    if (gun.arc === AiGunArc.Cross) return onLine(dx, dy, reach, half) || onLine(-dx, dy, reach, half) || onLine(dy, dx, reach, half) || onLine(-dy, dx, reach, half);
    const stepX = STEP_X[gun.facing & 7], stepY = STEP_Y[gun.facing & 7], length = Math.sqrt(stepX * stepX + stepY * stepY);
    const along = (dx * stepX + dy * stepY) / length, across = (dx * stepY - dy * stepX) / length;
    if (gun.arc === AiGunArc.Line) return onLine(along, across, reach, half);
    return distance <= reach && (distance <= weights.rangeMargin || along >= distance * weights.coneCosine); // 바로 옆은 방향과 관계없이 위험하다고 본다.
}
// 한 자리의 위험도(초당 피해 합)다. 번호 순서로 더해 네 판본의 합이 같다. (2026-12-29 E3064)
export function aiPriestThreatAt(guns, x, y, weights = AI_PRIEST_SAFETY_WEIGHTS) {
    let threat = 0;
    for (const gun of guns) if (gun.hp > 0 && gun.dps > 0 && aiPriestInFire(gun, x, y, weights)) threat += gun.dps; // 쏠 수 있는 시설만 더한다.
    return threat;
}
// 경로를 지나며 받을 피해다. 한 칸 간격의 가운데 점마다 위험도에 시간을 곱한다. (2026-12-29 E3064)
export function aiPriestRouteDamage(guns, route, weights = AI_PRIEST_SAFETY_WEIGHTS) {
    let damage = 0;
    // 이웃한 두 점씩 본다.
    for (let index = 1; index < route.length; index += 1) {
        const from = route[index - 1], to = route[index], seconds = to.time - from.time;
        if (!(seconds > 0)) continue;
        const pieces = Math.max(1, Math.ceil(distanceOf(from.x, from.y, to.x, to.y)));
        // 나눈 조각마다 더한다.
        for (let piece = 0; piece < pieces; piece += 1) {
            const part = (piece + 0.5) / pieces;
            damage += aiPriestThreatAt(guns, from.x + (to.x - from.x) * part, from.y + (to.y - from.y) * part, weights) * seconds / pieces;
        }
    }
    return damage;
}
// 예상 피해를 받아들일 수 있는지 본다. 체력이 낮을수록 엄격하다. (2026-12-29 E3064)
export function aiPriestAccepts(damage, hp, ratio) { return damage <= 0 || (hp > 1 && damage <= hp * ratio); }
// 잠시 뺀 자리의 둘레인지 본다. (2026-12-29 E3064)
export function aiPriestHeld(plan, x, y, now, weights = AI_PRIEST_SAFETY_WEIGHTS) { return plan.holds.some((hold) => now < hold.until && distanceOf(x, y, hold.x, hold.y) <= weights.holdRadius); }
// 자리를 정해진 시간 동안 뺀다. 같은 자리를 다시 빼면 기한만 늘린다. (2026-12-29 E3064)
export function holdAiPriestSpot(plan, x, y, now, weights = AI_PRIEST_SAFETY_WEIGHTS) {
    plan.holds = plan.holds.filter((hold) => now < hold.until && !(distanceOf(x, y, hold.x, hold.y) < 0.5));
    plan.holds.push({ x: Math.fround(x), y: Math.fround(y), until: now + weights.holdSeconds });
}
// 월드 스냅샷에서 땅을 쏠 수 있는 적의 살아 있는 사격 시설을 옮긴다. 개선 전략의 평가 주기마다 부른다. (2026-12-29 E3064)
export function updateAiPriestPlan(plan, world) {
    plan.guns = world.units.filter((unit) => unit.kind === AiTargetKind.Gun && unit.owner < world.hostile.length && world.hostile[unit.owner] && unit.hitsGround && unit.hp > 0 && unit.dps > 0);
    plan.rebuilding = !world.templeAlive[world.owner] || world.ownWorkshops === 0;
}
// 관측용 한 줄이다(뺀 후보·거부한 이동·물러남·마지막 선택 횟수). 네 판본의 형식이 같다. (2026-12-29 E3064)
export function describeAiPriestPlan(plan) { return `priest spots=${plan.refusedSpots} moves=${plan.refusedMoves} retreats=${plan.retreats} last=${plan.lastResorts}`; }

// 기존 사제 행동의 이동 요청을 감싸는 판단기다. Session 하나에 하나를 둔다. (2026-12-29 E3064)
export class AiPriestGuard {
    // 게임 시각 조회, 세션이 공급하는 경계, 수치다.
    #now; #hooks; #weights;
    // 게임 시각 공급원, 세션 훅, 안전 판단 수치를 받아 보관한다.
    constructor(now, hooks, weights = AI_PRIEST_SAFETY_WEIGHTS) { this.#now = need(now); this.#hooks = hooks; this.#weights = weights; }
    // 개선 전략 AI의 사제일 때만 계획을 돌려준다. (2026-12-29 E3064)
    #find(token, priest) { const plan = need(this.#hooks.plan)(token); return plan && priest && need(this.#hooks.priest)(priest) ? plan : null; }
    // 새 건설 탐색을 시작한다. 앞선 탐색의 대안을 버린다. (2026-12-29 E3064)
    beginSearch(token) { const plan = need(this.#hooks.plan)(token); if (plan) { plan.fallbackValid = false; plan.fallbackHeld = false; plan.lastResort = false; } }
    // 건설 후보 하나를 본다. legal()은 원래 배치 판정이다. 위험한 자리는 거짓이며, 더 나은 대안일 때만 원래 판정을 불러 기억한다. (2026-12-29 E3064)
    candidate(token, priest, x, y, legal) {
        const plan = this.#find(token, priest), w = this.#weights; if (!plan) return legal(); const now = this.#now();
        const threat = aiPriestThreatAt(plan.guns, x, y, w), held = aiPriestHeld(plan, x, y, now, w);
        if (!held && aiPriestAccepts(threat * w.buildSeconds, need(this.#hooks.hitPoints)(priest), aiPriestRiskRatio(AiPriestErrand.Build, w))) return legal(); // 다시 세울 때도 안전한 자리를 먼저 찾는다.
        if (plan.fallbackValid && ((held && !plan.fallbackHeld) || (held === plan.fallbackHeld && threat >= plan.fallbackThreat))) return false;
        if (!legal()) return false;
        plan.fallbackValid = true; plan.fallbackHeld = held; plan.fallbackThreat = threat; plan.fallbackX = x; plan.fallbackY = y; plan.refusedSpots += 1; return false;
    }
    // 안전한 자리가 없을 때 기억한 자리를 `{ x, y }`로 돌려준다. 다시 세울 때만 더 큰 위험을 허용하고, required면 자리만 돌려주고 판단은 build에 맡긴다. (2026-12-29 E3064)
    settle(token, required) {
        const plan = need(this.#hooks.plan)(token); if (!plan || !plan.fallbackValid || (!plan.rebuilding && !required)) return null;
        plan.fallbackValid = false; plan.lastResort = plan.rebuilding; if (plan.lastResort) plan.lastResorts += 1; return { x: plan.fallbackX, y: plan.fallbackY };
    }
    // 하던 일을 그만두고 신전으로 돌려보낸다. 신전이 위험해도 돌아간다. (2026-12-29 E3064)
    #sendHome(token, plan, priest) { plan.errand = AiPriestErrand.None; need(this.#hooks.home)(token, priest); }
    // 목적지를 먼저 보고, 이동을 시작한 뒤 실제 경로까지 더해 다시 본다. (2026-12-29 E3064)
    #move(token, plan, priest, x, y, errand, ratio, move) {
        const w = this.#weights, hooks = this.#hooks, stay = aiPriestStaySeconds(errand, w), hp = need(hooks.hitPoints)(priest);
        // 보내지 않을 때 자리를 빼고 이유를 남긴다.
        const refuse = (reason) => { holdAiPriestSpot(plan, x, y, this.#now(), w); plan.refusedMoves += 1; this.#sendHome(token, plan, priest); if (hooks.log) hooks.log(token, `Priest refused ${reason} (${Math.trunc(x)},${Math.trunc(y)})`); return false; };
        if (!aiPriestAccepts(aiPriestThreatAt(plan.guns, x, y, w) * stay, hp, ratio)) return refuse('spot');
        move(); const route = need(hooks.route)(priest);
        if (route.length === 0) { plan.errand = errand; plan.errandX = x; plan.errandY = y; plan.workUntil = this.#now() + w.workSeconds; return true; } // 이미 도착했거나 원래 이동이 시작되지 않았다.
        const last = route[route.length - 1];
        if (!aiPriestAccepts(aiPriestRouteDamage(plan.guns, route, w) + aiPriestThreatAt(plan.guns, last.x, last.y, w) * stay, hp, ratio)) { need(hooks.stop)(priest); return refuse('route'); }
        plan.errand = errand; plan.errandX = last.x; plan.errandY = last.y; plan.workUntil = last.time + w.workSeconds; plan.nextCheck = this.#now() + w.checkSeconds; return true;
    }
    // 건설 자리로 보낸다. move()는 원래 이동이다. 위험하면 신전으로 돌려보내고 거짓이다. (2026-12-29 E3064)
    build(token, priest, x, y, move) {
        const plan = this.#find(token, priest), w = this.#weights; if (!plan) { move(); return true; }
        const errand = plan.rebuilding ? AiPriestErrand.Rebuild : AiPriestErrand.Build;
        if (!plan.lastResort && aiPriestHeld(plan, x, y, this.#now(), w)) { this.#sendHome(token, plan, priest); return false; }
        return this.#move(token, plan, priest, x, y, errand, plan.lastResort ? w.lastResortRatio : aiPriestRiskRatio(errand, w), move);
    }
    // 채집 대상으로 보낸다. 위험하면 신전으로 돌려보내고 거짓이다. (2026-12-29 E3064)
    collect(token, priest, x, y, move) {
        const plan = this.#find(token, priest), w = this.#weights; if (!plan) { move(); return true; }
        if (aiPriestHeld(plan, x, y, this.#now(), w)) { this.#sendHome(token, plan, priest); return false; }
        return this.#move(token, plan, priest, x, y, AiPriestErrand.Collect, w.enterRatio, move);
    }
    // 채집 후보로 받아들일지 목적지만 보고 답한다. 경로는 실제로 보낼 때 본다. (2026-12-29 E3064)
    allows(token, priest, x, y) {
        const plan = this.#find(token, priest), w = this.#weights; if (!plan) return true;
        return !aiPriestHeld(plan, x, y, this.#now(), w) && aiPriestAccepts(aiPriestThreatAt(plan.guns, x, y, w) * w.collectSeconds, need(this.#hooks.hitPoints)(priest), w.enterRatio);
    }
    // 프레임마다 사제 행동보다 먼저 부른다. 채집이나 건설을 하러 간 사제만 살피며, 신전으로 돌려보냈으면 참이고 그 프레임의 원래 행동을 건너뛴다.
    // 하러 간 일이 없으면 신전이 위험해도 건드리지 않는다. 의식과 건설 예약은 끊지 않는다. (2026-12-29 E3064)
    watch(token, priest) {
        const plan = this.#find(token, priest), w = this.#weights, hooks = this.#hooks; if (!plan || plan.errand === AiPriestErrand.None) return false;
        const now = this.#now(); if (now < plan.nextCheck) return false;
        plan.nextCheck = now + w.checkSeconds; if (need(hooks.occupied)(priest)) return false;
        const at = need(hooks.position)(priest), route = need(hooks.route)(priest), moving = route.length !== 0, collecting = plan.errand === AiPriestErrand.Collect, end = moving ? route[route.length - 1] : at;
        if (distanceOf(end.x, end.y, plan.errandX, plan.errandY) > (collecting ? SAME_PLACE : BUILD_PLACE)) { plan.errand = AiPriestErrand.None; return false; } // 원래 행동이나 미션 대본이 다른 곳으로 옮겼다. 하러 간 일은 끝난 것으로 본다.
        if (!moving && !collecting) { // 건설을 시작할 시간이 지나면 위험하지 않아도 신전으로 돌아간다.
            if (now <= plan.workUntil) return false;
            this.#sendHome(token, plan, priest); return need(hooks.route)(priest).length !== 0;
        }
        const damage = aiPriestRouteDamage(plan.guns, route, w) + aiPriestThreatAt(plan.guns, end.x, end.y, w) * aiPriestStaySeconds(plan.errand, w), ratio = !collecting && plan.lastResort ? w.lastResortRatio : aiPriestRiskRatio(plan.errand, w);
        if (aiPriestAccepts(damage, need(hooks.hitPoints)(priest), ratio + w.leaveMargin)) return false;
        holdAiPriestSpot(plan, end.x, end.y, now, w); plan.retreats += 1; if (moving) need(hooks.stop)(priest);
        if (hooks.log) hooks.log(token, `Priest returns to temple from (${Math.trunc(end.x)},${Math.trunc(end.y)})`);
        this.#sendHome(token, plan, priest); return true;
    }
}
