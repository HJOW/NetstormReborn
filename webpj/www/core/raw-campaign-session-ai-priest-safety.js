// 20차 개선 AI의 사제 안전 판단(ai-priest-safety.js)을 실제 Session의 사제·이동·경로에 연결한다.
// 근거: cpppj `client/RawCampaignSession.cpp`의 AiPriestGuardHooks 조립·AiPriestRoute·탐색·건설·채집 감싸기(CP1592)다.
// 사용법: raw-campaign-session-motion-runtime.js가 사제 행동과 자원 선택 뒤에 부르며, 판단기는 처음 쓸 때 한 번 만들어 o.aiPriestGuard에 둔다. 이 모듈은 DOM을 쓰지 않는다.
// (2026-12-29 E3064: cpppj CP1592 이식으로 추가)
import { AiPriestGuard, describeAiPriestPlan, updateAiPriestPlan } from './ai-priest-safety.js';
import { aiImprovedSnapshot } from './raw-campaign-session-ai-improved.js';
import { aiPriestInRitual } from './raw-ai-priest-actions.js';
import { RawPathProcess } from './raw-path-process.js';

// 목표가 없음을 뜻하는 −10000.0f 비트다. (2026-12-29 E3064)
const UNSET_BITS = 0xc61c4000;
// 같은 바이트 배열의 현재 내용을 읽는 보기다. (2026-12-29 E3064)
function viewOf(bytes) { return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); }

// 사제의 남은 경로를 실제 이동 프로세스에서 읽는다. 첫 점은 지금 자리와 지금 시각이며 멈춰 있으면 빈 배열이다. (2026-12-29 E3064)
export function aiPriestRoute(o, actor) {
    const c = o.core, form = o.aiMovement.movementForm(actor), path = form ? c.processes.fromForm(form) : null;
    if (!(path instanceof RawPathProcess) || path.runtime.finished) return [];
    const raw = viewOf(c.pool.slot(actor)), route = [{ x: raw.getFloat32(14, true), y: raw.getFloat32(18, true), time: c.processState.now }];
    // 지금 향하는 꼭짓점(current)부터 아직 닿지 않은 것만 넣는다.
    for (let index = Math.max(path.runtime.current, 0); index < path.runtime.count; index += 1) if (path.runtime.time(index) > c.processState.now) { const point = path.runtime.point(index); route.push({ x: point.x, y: point.y, time: path.runtime.time(index) }); }
    return route;
}
// Session owner의 판단기를 돌려준다. 처음 부를 때 만든다. (2026-12-29 E3064)
export function aiPriestGuard(o) {
    if (o.aiPriestGuard) return o.aiPriestGuard;
    const c = o.core, slot = (sid) => viewOf(c.pool.slot(sid));
    o.aiPriestGuard = new AiPriestGuard(() => c.processState.now, {
        plan: (token) => (o.aiImproved ? o.aiImproved.priest(token) : null),
        priest: (sid) => { if (sid > 65535 || sid >= c.pool.capacity) return false; const raw = c.pool.slot(sid); return raw[10] === o.priestState.movement.priest && !(raw[11] & 0x0f); }, // 지도 위에 살아 있는 사제만 살핀다.
        position: (sid) => ({ x: slot(sid).getFloat32(14, true), y: slot(sid).getFloat32(18, true) }),
        hitPoints: (sid) => slot(sid).getInt32(26, true),
        occupied: (sid) => aiPriestInRitual(c.pool, c.frames, sid) || Boolean(c.processes.findEvent(sid, 0x493)),
        route: (sid) => aiPriestRoute(o, sid),
        stop: (sid) => o.aiMovement.stop(sid),
        home: (token, sid) => o.aiMovement.home(token, sid),
        log: (token, text) => { const raw = viewOf(o.aiMemory.bytes(token)); if (raw.getUint32(0xb00, true) && o.services.player.log) o.services.player.log(29, `AI${raw.getInt32(0x260, true)}: ${text}\n`); }, // 원본 AI 로그와 같은 관문이다.
    });
    return o.aiPriestGuard;
}
// 건설 후보의 배치 판정이다. 개선 AI가 탐색 중이면 후보마다 안전을 먼저 본다. (2026-12-29 E3064)
export function aiSafetyMayPlace(o, query, legal) {
    const token = o.aiSafetySearch;
    return token ? aiPriestGuard(o).candidate(token, viewOf(o.aiMemory.bytes(token)).getUint32(0x29c, true), query.x, query.y, legal) : legal();
}
// 건설 탐색을 진행한다. 끝났는데 안전한 자리가 없으면 필요할 때만 가장 덜 위험한 자리를 쓴다. (2026-12-29 E3064)
export function scanAiPriestSites(o, token, budget) {
    const improved = Boolean(o.aiImproved && o.aiImproved.priest(token)); o.aiSafetySearch = improved ? token : 0;
    try { o.aiBuildSearch.scan(token, budget); } finally { o.aiSafetySearch = 0; }
    if (!improved) return;
    const raw = viewOf(o.aiMemory.bytes(token)), x = raw.getFloat32(0x57c, true), y = raw.getFloat32(0x580, true), limit = o.cursorManaGlobals.mapLimit;
    if (raw.getInt32(0x5a4, true) < raw.getInt32(0x5a0, true) || (x > 0 && x < limit && y > 0 && y < limit)) return;
    const spot = aiPriestGuard(o).settle(token, raw.getUint32(0x574, true) === o.state.runeState.readDaisType());
    if (spot) { raw.setFloat32(0x57c, spot.x, true); raw.setFloat32(0x580, spot.y, true); }
}
// 사제를 건설 자리로 보낸다. 위험해서 보내지 않으면 목표를 비워 다음 탐색이 다른 자리를 찾게 한다. (2026-12-29 E3064)
export function sendAiPriestToSite(o, token, actor, point) {
    if (aiPriestGuard(o).build(token, actor, point.x, point.y, () => o.aiMovement.toPoint(token, actor, point, 0))) return;
    const raw = viewOf(o.aiMemory.bytes(token)); raw.setUint32(0xad4, UNSET_BITS, true); raw.setUint32(0xad0, UNSET_BITS, true);
}
// 채집 이동과 채집 대상 허용이다. 골렘 등 사제가 아닌 운반체는 그대로 움직인다. (2026-12-29 E3064)
export function collectWithAiPriest(o, token, actor, target) { const center = o.core.neighbors.center(target); aiPriestGuard(o).collect(token, actor, center[0], center[1], () => o.aiMovement.toTarget(token, actor, target, 0)); }
// 개선 AI 의 사제 안전 판단으로 대상 위치의 채집을 허용하는지 돌려준다.
export function allowAiPriestCollect(o, token, actor, target) { const center = o.core.neighbors.center(target); return aiPriestGuard(o).allows(token, actor, center[0], center[1]); }
// 사제가 피할 시설을 바로 다시 읽는다. 게임 상태는 바꾸지 않는다. 기존 전략이거나 AI가 없으면 거짓이다. (2026-12-29 E3064)
export function refreshAiPriestSafety(o, owner) { const token = o.participation.brain(owner), plan = token && o.aiImproved ? o.aiImproved.priest(token) : null; if (!plan) return false; updateAiPriestPlan(plan, aiImprovedSnapshot(o, token)); return true; }
// 사제 안전 횟수 한 줄이다. 기존 전략이거나 AI가 없으면 빈 문자열이다. (2026-12-29 E3064)
export function aiPriestObservation(o, owner) { const plan = o.aiImproved ? o.aiImproved.priestOfOwner(owner) : null; return plan ? describeAiPriestPlan(plan) : ''; }
