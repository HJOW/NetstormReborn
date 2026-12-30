// 20차 개선 AI(cpppj CP-AI20)의 Session 결선 raw-campaign-session-ai-improved.js 를 실제 공유 Session(2인 스커미시 월드)과 덕타입 owner 로 검사한다.
//  - 전략 판본 분배: cpppj CampaignTestPlay_ActualAiPolicyDistribution 과 같은 규칙(난이도 다섯 단계 × 적/동맹/로컬, 테스트 자동 플레이, 명시 지정, 데모)을 실제 AI 생성 경로(RawAiCreate → construct → 등록)로 확인한다.
//    cpppj 는 미션 2-4(GuardMyBack)를 쓰지만 웹 Node 검사에는 가벼운 미션 시작 틀이 없어, AI 자금 검사와 같은 실제 스커미시 장면에서 적(owner 2)·동맹(owner 3)·로컬(owner 1) AI 를 만든다.
//  - 편집·LAN/메타(elecpj 경로)는 미션 서비스(데모/난이도)를 읽지 않고 기존 전략으로 남는다.
//  - 기존 전략 AI 는 프레임을 돌려도 개선 계획이 한 번도 평가·보정되지 않고, 개선 전략 AI 는 실제 풀 스냅샷으로 주기마다 평가된다.
// 실제 창·브라우저 실행이 아니다. (2026-12-24 E3011: cpppj CP-AI20 이식과 함께 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import { aiProductionScene } from './ai-production-budget-support.mjs';
import { AiPolicy } from '../www/core/ai-improved-strategy.js';
import { captureSessionStateDump, formatSessionStateDump } from '../www/core/session-state-dump.js';
import { aiPolicyFor, parseAiPolicyName } from '../www/core/raw-campaign-session-ai-improved.js';

// 한 번도 평가하지 않은 기존 전략 계획의 관측 한 줄이다(20칸). (2026-12-24 E3011)
const UNTOUCHED_LEGACY = ['legacy', 'none', ...Array(18).fill('0')].join('\t');

// 600BYTE AI 설정을 만든다. ally 가 참이면 로컬(owner 1)을 동맹으로 선언하고(+23c), abilities 는 능력 DWORD(+248)다. 주기는 1초다. (2026-12-24 E3011)
function settings(ally, abilities = 0) {
    const bytes = new Uint8Array(600), view = new DataView(bytes.buffer);
    // 세 주기(다리 보충·재고 갱신·행동 간격)를 같은 값으로 둔다.
    for (const at of [0x220, 0x224, 0x228]) view.setFloat32(at, 1, true);
    view.setUint32(0x22c, 5000, true); view.setUint32(0x248, abilities >>> 0, true);
    if (ally) view.setUint32(0x23c, 1 << 1, true);
    return bytes;
}

// 관측 한 줄의 첫 칸(판본 이름)이다. 계획이 없으면 빈 문자열이다. (2026-12-24 E3011)
function policyOf(session, owner) { return session.aiImprovedObservation(owner).split('\t')[0]; }

// 콘솔 알림(개선 전략 적용 한 줄)을 모으며 action 을 실행한다. (2026-12-24 E3011)
function quietly(action) {
    const original = console.info, lines = [];
    console.info = (...parts) => { lines.push(parts.join(' ')); };
    try { action(); } finally { console.info = original; }
    return lines;
}

test('개선 AI Session: 실제 AI 생성의 전략 판본 분배(난이도 다섯 단계·테스트 자동 플레이·명시 지정·데모)', () => {
    let level = 0, play = null;
    const scene = aiProductionScene({ foundation: false, aiServices: { difficulty: (owner, enemy) => (enemy ? level : 0), testPlay: () => play } });
    const { session } = scene, participation = session.participation();
    // 같은 owner 의 본체를 실제 참여 경로로 지우고(개선 계획도 함께 버려진다) 다시 만든다.
    const recreate = (owner, ally) => { if (participation.brain(owner)) participation.removeBrain(owner); return session.createAi(owner, settings(ally)); };
    try {
        const lines = quietly(() => {
            assert.equal(session.localOwner(), 1);
            // 옵션 난이도 0(없음)/쉬움/보통/아주 쉬움: 모든 AI가 기존 전략이며 로컬에는 AI가 없다.
            for (const value of [0, 1, 2, 4]) {
                level = value; recreate(2, false); recreate(3, true);
                assert.deepEqual([participation.brain(1), session.aiImprovedObservation(1), policyOf(session, 2), policyOf(session, 3)], [0, '', 'legacy', 'legacy'], `난이도 ${value}`);
            }
            // 어려움/아주 어려움: 적 AI(owner 2)만 개선이고 동맹 AI(owner 3)는 기존이다. 아주 쉬움(4)은 `>= 3` 이어도 기존이었다(위).
            for (const value of [3, 5]) {
                level = value; recreate(2, false); recreate(3, true);
                assert.deepEqual([policyOf(session, 2), policyOf(session, 3), participation.brain(1)], ['improved', 'legacy', 0], `난이도 ${value}`);
            }
            // 본체가 사라지면 계획도 사라진다(다음 AI에 남지 않는다).
            participation.removeBrain(2); assert.equal(session.aiImprovedObservation(2), '');
            // 테스트 자동 플레이: 적 난이도가 쉬움이어도 로컬·동맹 AI는 개선이고, 적은 난이도 규칙대로 기존이다.
            play = { allyAi: true }; level = 1; recreate(2, false); recreate(3, true); session.createAi(1, settings(true));
            assert.deepEqual([policyOf(session, 1), policyOf(session, 2), policyOf(session, 3)], ['improved', 'legacy', 'improved']);
            // 적 난이도 어려움이면 적도 개선이다.
            level = 3; recreate(2, false);
            assert.deepEqual([policyOf(session, 1), policyOf(session, 2), policyOf(session, 3)], ['improved', 'improved', 'improved']);
            // 비교 시험용 명시 지정이 난이도·테스트 아군 규칙보다 우선한다.
            play = { allyAi: true, allyPolicy: 'legacy', enemyPolicy: 'legacy' }; recreate(1, true); recreate(2, false); recreate(3, true);
            assert.deepEqual([policyOf(session, 1), policyOf(session, 2), policyOf(session, 3)], ['legacy', 'legacy', 'legacy']);
            play = { allyAi: true, enemyPolicy: 'Improved' }; level = 1; recreate(1, true); recreate(2, false);
            assert.deepEqual([policyOf(session, 1), policyOf(session, 2)], ['improved', 'improved']);
            // 잘못된 판본 이름은 생성 전에 거부한다.
            play = { allyAi: true, enemyPolicy: 'smart' }; participation.removeBrain(2);
            assert.throws(() => session.createAi(2, settings(false)), /legacy\/improved/);
            assert.equal(participation.brain(2), 0);
            // 데모는 어려움 적·테스트 아군·명시 지정이어도 기존 전략이다.
            scene.mode.demo = 1; play = { allyAi: true, allyPolicy: 'improved', enemyPolicy: 'improved' }; level = 5; recreate(2, false); recreate(3, true);
            assert.deepEqual([policyOf(session, 2), policyOf(session, 3)], ['legacy', 'legacy']);
        });
        // 개선 전략을 적용할 때만 한 줄 알린다(cpppj std::clog 와 같은 문구).
        assert.ok(lines.length > 0 && lines.every((line) => /^개선 AI\(20차\): owner [123] 전략 improved 적용$/.test(line)));
    } finally { session.dispose(); }
});

test('개선 AI Session: 편집·LAN/메타는 미션 서비스를 읽지 않고 기존 전략이며 범위 밖 소유자도 기존 전략이다', () => {
    // 읽으면 안 되는 서비스는 호출 즉시 실패하게 둔다.
    const forbidden = () => { throw new Error('편집·LAN 경로가 미션 서비스를 읽었다'); };
    // 덕타입 Session owner 다. 로컬 owner 1, 동맹 마스크 0 이므로 설정이 동맹을 선언하지 않은 owner 2 는 적이다.
    const owner = (overrides = {}) => ({
        globals: { editor: 0, missionPost: true }, core: { ownerMode: { challenge: false } }, playerState: { battleOwner: 1 }, players: new Uint8Array(9 * 180),
        services: { missionOutcome: { demo: () => 0 }, ai: { difficulty: () => 5, testPlay: () => ({ allyAi: true, allyPolicy: 'improved', enemyPolicy: 'improved' }) } }, ...overrides,
    });
    assert.equal(aiPolicyFor(owner(), 2, settings(false)), AiPolicy.Improved20); // 기준: 일반 미션의 아주 어려움 적은 개선이다.
    const strict = { missionOutcome: { demo: forbidden }, ai: { difficulty: forbidden, testPlay: forbidden } };
    assert.equal(aiPolicyFor(owner({ globals: { editor: 1, missionPost: true }, services: strict }), 2, settings(false)), AiPolicy.Legacy1078); // 편집(Test Battle 포함)이다.
    // 편집기에서 Test Battle을 시작하면 새 World에는 editor 비트가 없고 실제 Guide의 모드만 남는다.
    const battle = owner();
    battle.services.ai.testBattle = () => true;
    assert.equal(aiPolicyFor(battle, 2, settings(false), { demo: false, value: 5 }), AiPolicy.Legacy1078);
    assert.equal(aiPolicyFor(battle, 3, settings(true)), AiPolicy.Legacy1078);
    battle.services.ai.testBattle = () => false;
    assert.equal(aiPolicyFor(battle, 2, settings(false)), AiPolicy.Improved20);
    assert.equal(aiPolicyFor(owner({ globals: { editor: 0, missionPost: false }, services: strict }), 2, settings(false)), AiPolicy.Legacy1078); // LAN 일반 전투는 미션 장부가 꺼져 있다.
    assert.equal(aiPolicyFor(owner({ core: { ownerMode: { challenge: true } }, services: strict }), 2, settings(false)), AiPolicy.Legacy1078); // 메타맵이다.
    assert.equal(aiPolicyFor(owner({ services: { ...strict, installMode: 'general' } }), 2, settings(false)), AiPolicy.Legacy1078); // 캠페인이 아닌 설치 모드다.
    assert.equal(aiPolicyFor(owner({ services: { ...owner().services, installMode: 'campaign' } }), 2, settings(false)), AiPolicy.Improved20);
    // 범위 밖 owner/로컬은 동맹표를 읽지 않고 기존 전략이다.
    assert.equal(aiPolicyFor(owner(), 9, settings(false)), AiPolicy.Legacy1078);
    assert.equal(aiPolicyFor(owner({ playerState: { battleOwner: 9 } }), 2, settings(false)), AiPolicy.Legacy1078);
    // 일반 실행(테스트 서비스 없음)의 난이도 규칙: 어려움 3·아주 어려움 5만 개선이고 아주 쉬움 4는 기존이다. 동맹은 아주 쉬움 4만 개선이다. (동맹은 2026-12-27 E3038)
    for (const [value, expected] of [[0, 0], [1, 0], [2, 0], [3, 1], [4, 0], [5, 1], [99, 0]]) {
        const normal = owner({ services: { missionOutcome: { demo: () => 0 }, ai: { difficulty: (who, enemy) => (enemy ? value : 0), friendlyDifficulty: () => value } } });
        assert.equal(aiPolicyFor(normal, 2, settings(false)), expected ? AiPolicy.Improved20 : AiPolicy.Legacy1078, `적 난이도 ${value}`);
        assert.equal(aiPolicyFor(normal, 3, settings(true)), value === 4 ? AiPolicy.Improved20 : AiPolicy.Legacy1078, `동맹 난이도 ${value}`);
    }
    assert.ok(parseAiPolicyName('x', 'LEGACY') === AiPolicy.Legacy1078 && parseAiPolicyName('x', 'improved') === AiPolicy.Improved20 && parseAiPolicyName('x', undefined) === null);
    assert.throws(() => parseAiPolicyName('enemyPolicy', 'smart'), RangeError);
});

test('개선 AI Session: 기존 전략 AI는 프레임을 돌려도 계획이 그대로이고 개선 전략 AI는 실제 스냅샷으로 주기마다 평가된다', () => {
    // 일반 난이도(적은 기존 전략)에 테스트 자동 플레이의 로컬 AI(개선)를 더한 장면이다. 두 AI 모두 자기 섬과 사제가 있어 매 프레임 실행된다.
    const scene = aiProductionScene({ foundation: false, aiServices: { difficulty: () => 0, testPlay: () => ({ allyAi: true }) } });
    const { session } = scene, participation = session.participation();
    try {
        let enemy = 0, before = null;
        quietly(() => {
            // 두 AI 모두 다리 건설·적 섬 접근 능력(0x1000|0x24)을 가지고, 개선 AI는 사제 포획 능력(0x100)도 가져 연결 표적(적 사제) 조회까지 실제 풀에서 실행한다(E3012).
            participation.removeBrain(2);
            enemy = session.createAi(2, settings(false, 0x1024)); session.createAi(1, settings(true, 0x1124));
            assert.deepEqual([policyOf(session, 1), session.aiImprovedObservation(2)], ['improved', UNTOUCHED_LEGACY]);
            before = session.aiMemory().bytes(enemy).slice();
            scene.step(800); // 25ms × 800 = 20초: 2초 주기로 열 번 평가한다.
        });
        const observed = session.aiImprovedObservation(1).split('\t');
        assert.equal(observed.length, 20);
        assert.deepEqual([observed[0], observed[8]], ['improved', '10']);
        assert.notEqual(observed[1], 'none');
        assert.ok(Number(observed[18]) >= 1); // 실제 풀에서 읽은 적 표적(owner 2의 사제)이 메모에 있다.
        assert.notDeepEqual(session.aiMemory().bytes(enemy), before); // 기존 전략 AI도 같은 프레임 동안 실제로 실행되었다(본체의 기한·상태가 바뀌었다).
        assert.equal(session.aiImprovedObservation(2), UNTOUCHED_LEGACY); // 그래도 기존 전략 AI에는 평가·보정·예약·다리 전환이 한 번도 없다.
        assert.equal(session.aiImprovedObservation(3), ''); // AI가 없는 owner 는 빈 문자열이다.
        // 상태 덤프의 실제 Session 수집 경로다. 두 선택을 모두 켰을 때만 AI가 있는 owner 의 aiplan 행이 끝 직전에 붙고, 수집은 AI 상태와 난수를 바꾸지 않는다. (2026-12-25 E3025)
        const random = session.randomGlobals(), kernel = session.core().kernel;
        const dump = (options) => formatSessionStateDump(captureSessionStateDump('patch1078', 800, random, kernel, session, options));
        const plain = dump(), withAi = dump({ includeAi: true }), withPlans = dump({ includeAi: true, includeAiPlans: true });
        const planRows = [1, 2].map((owner) => `aiplan\t${owner}\t${session.aiImprovedObservation(owner)}`);
        assert.deepEqual(withPlans.split('\n').filter((row) => row.startsWith('aiplan\t')), planRows);
        assert.equal(withPlans, withAi.replace(/end\n$/, `${planRows.join('\n')}\nend\n`));
        assert.equal(dump({ includeAiPlans: true }), plain); // includeAi 없이 요청하면 기존 덤프 바이트 그대로다.
        assert.equal(dump({ includeAi: true, includeAiPlans: true }), withPlans); // 다시 수집해도 같다.
    } finally { session.dispose(); }
});

// 20차 사제 안전의 실제 결선이다(cpppj CampaignTestPlay_ActualPriestAvoidsEnemyFire와 같은 네 조합). 신전과 워크샾이 있는 실제 장면에서 원본 탐색이 고른 자리 옆에 적 시설을 세운다.
// 기존 전략은 시설이 있어도 가고, 개선 전략은 시설이 있을 때만 가지 않고 신전 곁에 머문다. (2026-12-29 E3064)
test('개선 AI Session: 개선 전략의 사제만 적 시설의 사거리에 건설하러 가지 않고 신전 곁에 머문다', () => {
    // 기존·개선 전략과 적 무장 여부의 네 조합으로 AI 사제의 건설 이동이 어떻게 갈리는지 검사한다.
    for (const improved of [false, true]) for (const armed of [false, true]) {
        const scene = quietScene(() => aiProductionScene({ aiServices: { difficulty: () => (improved ? 3 : 0) } })), { session, core } = scene, name = `improved=${improved} armed=${armed}`;
        try {
            const bytes = session.aiMemory().bytes(session.participation().brain(2)), body = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
            session.initializeAi(2); session.prepareAi(2); const priest = body.getUint32(0x29c, true); assert.ok(priest, name);
            body.setUint32(0x394, 85, true); body.setUint32(0x3b0, 4, true); for (let index = 0; index < 4; index += 1) body.setUint32(0x398 + index * 4, index, true); // 네 종류의 워크샾을 하나씩 원하는 전략 입력이다.
            const type = session.selectAiBuildType(2); assert.ok(type, name); session.startAiBuildSearch(2, type); session.advanceAiBuildSearch(2, 0); // 원본 탐색이 고른 실제 자리다.
            const x = body.getFloat32(0x57c, true), y = body.getFloat32(0x580, true); assert.ok(x > 0 && y > 0, name);
            const slot = core.pool.slot(priest), away = [x - new DataView(slot.buffer, slot.byteOffset).getFloat32(14, true), y - new DataView(slot.buffer, slot.byteOffset).getFloat32(18, true)], length = Math.hypot(...away), gunX = Math.round(x + away[0] / length * 7), gunY = Math.round(y + away[1] / length * 7); // 시설은 신전 반대쪽에 두어 신전에는 닿지 않게 한다.
            const gunType = core.types.findIndex((row) => row.name === 'sunArcher');
            if (armed) { const gun = session.world().create(gunType, 0); core.owner.set(gun, 1); session.world().pop(gun, gunX, gunY, 0); core.pool.allocated(gun)[11] &= 0xfb; assert.equal(core.pool.slot(gun)[34], 1); } // 상태 비트 4는 원본 활성화가 지운다.
            const ready = () => { for (const field of [0x5a8, 0x5ac, 0x5c0, 0x5c4, 0x5c8, 0x5cc]) body.setUint32(field, 0, true); }; // 다음 행동 기한을 모두 지난 것으로 둔다.
            ready(); assert.equal(session.refreshAiSafety(2), improved, name); session.manageAiPriest(2, priest);
            const end = session.aiPriestDestination(priest); assert.equal(Boolean(end) && Math.hypot(end.x - x, end.y - y) <= 4, !improved || !armed, name); assert.equal(session.aiPriestObservation(2), improved ? `priest spots=0 moves=${armed ? 1 : 0} retreats=0 last=0` : '', name);
            if (improved && !armed) {
                // 실제 경로로 끝까지 걸어가 짓고, 건설을 시작하면 곧 신전으로 돌아온다. 가는 동안 읽은 도착지는 바뀌지 않는다.
                const spot = (sid) => { const raw = core.pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); return [view.getFloat32(14, true), view.getFloat32(18, true)]; }, near = (sid, at) => { const p = spot(sid); return Math.hypot(p[0] - at[0], p[1] - at[1]); };
                const temple = core.neighbors.center(body.getUint32(0x294, true)), site = [end.x, end.y]; let arrived = -1, home = -1;
                for (let frame = 0; frame < 4000 && home < 0; frame += 1) { // 100초 한도다.
                    const going = session.aiPriestDestination(priest);
                    if (arrived < 0 && near(priest, site) > 1) assert.ok(going && Math.hypot(going.x - site[0], going.y - site[1]) <= 1, `${frame} ${JSON.stringify(going)}`);
                    else if (arrived < 0) arrived = frame;
                    else if (going && Math.hypot(going.x - temple[0], going.y - temple[1]) <= 8) home = frame;
                    scene.step();
                }
                assert.ok(arrived > 0 && home - arrived <= 200, `도착 ${arrived} 복귀 ${home}`); // 5초 안에 신전으로 향한다. 원래 AI는 20초 이상 그 자리에 있는다.
            }
            if (!improved || !armed) continue;
            // 목표를 비우고 신전으로 돌아간다. 실제 프레임을 100초 돌리는 동안 사제는 시설의 사거리에 들어가지 않는다.
            assert.deepEqual([body.getUint32(0xad0, true), body.getUint32(0xad4, true)], [0xc61c4000, 0xc61c4000]);
            const range = core.types[gunType].range, place = (sid) => { const raw = core.pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); return Math.hypot(view.getFloat32(14, true) - gunX, view.getFloat32(18, true) - gunY); };
            const factories = () => session.world().objects().filter((row) => row.object.owner === 2 && row.object.type >= 85 && row.object.type <= 88).map((row) => row.sid), first = factories(), start = place(priest); let nearest = start;
            for (let frame = 0; frame < 4000 && factories().length === first.length; frame += 1) { if (frame % 40 === 0) ready(); scene.step(); nearest = Math.min(nearest, place(priest)); } // 100초 한도 안에서 다음 건설을 기다린다. 행동 기한은 1초마다 연다.
            // 이 섬에서는 다른 자리로 가는 길도 모두 사거리를 지난다. 새로 지었다면 사거리 밖이어야 하고, 아니면 신전 곁에 머물러야 한다.
            const built = factories().filter((sid) => !first.includes(sid)); assert.ok(nearest >= Math.min(start, range), `${nearest} ${start}`); assert.ok(built.every((sid) => place(sid) > range));
            if (built.length === 0) { const temple = core.neighbors.center(body.getUint32(0x294, true)), at = core.pool.slot(priest), view = new DataView(at.buffer, at.byteOffset); assert.ok(Math.hypot(view.getFloat32(14, true) - temple[0], view.getFloat32(18, true) - temple[1]) <= 8, session.aiPriestObservation(2)); }
        } finally { session.dispose(); }
    }
});
// 장면을 만드는 동안의 콘솔 알림을 삼킨다. (2026-12-29 E3064)
function quietScene(make) { let made = null; quietly(() => { made = make(); }); return made; }
