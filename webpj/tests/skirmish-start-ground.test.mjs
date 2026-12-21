// 원본 영역을 실제 스커미시 월드로 만들어 사제의 HP·강제 정지·지면 지지를 독립적으로 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { game } from './campaign-visual-session-support.mjs';
import { REPO_ROOT } from './helpers.mjs';
import { RawCampaignSession } from '../www/core/raw-campaign-session.js';
import { parseFort } from '../www/assets/fort.js';
import { createFortTypes } from '../www/assets/type-flags.js';
import { SoundList } from '../www/audio/sound-list.js';
import { SKIRMISH_START_ISLANDS, makeSkirmishEmptyWorldFort, makeSkirmishWorldPlan, buildSkirmishLaunch, createSkirmishSettings } from '../www/core/skirmish-setup.js';

// CPP1504가 유지한20개를 독립 기대값으로 고정하며 사제 배치 결과는 실제 월드에서 구한다.
const ALLOWED = [['FWOS9', 3], ['Imp1', 0], ['Imp1', 1], ['Imp1', 2], ['Imp1', 4], ['Imp1', 5], ['Imp1', 6], ['Imp1', 7], ['Imp3', 5], ['LCA', 0], ['LCA', 1], ['Razorianwar6', 5], ['Thundere', 1], ['Thundere', 2], ['TpVpath', 0], ['school5', 0], ['school5', 1], ['school5', 2], ['sw_m2', 2], ['tnron42', 5]];
// 문제가 있는 원본도 수정하지 않고 직접 읽어 진단 재현을 유지한다.
const EXCLUDED = [['sh3_n_2', 4], ['tnron51', 4]];
// 보호 공통 자료를 읽기만 하며 공개 묶음에서 제외한 옛 후보도 재현할 수 있다.
function readFort(name) { return new Uint8Array(fs.readFileSync(path.join(REPO_ROOT, 'assets/game-data/d', name + '.fort'))); }
// 중앙섬과 대조 참가자를 포함하는 실제2인 월드의 생성 입력을 만든다. 공격·승패·AI 프레임은 실행하지 않는다.
function scene(name, territory) {
    const launch = buildSkirmishLaunch(createSkirmishSettings(), 7);
    launch.islands = [{ fort: name, territory }, { fort: 'LCA', territory: 1 }];
    const plan = makeSkirmishWorldPlan(launch, readFort), fort = parseFort(makeSkirmishEmptyWorldFort(readFort('FWOS9')), createFortTypes(game.typeTable));
    return new RawCampaignSession(game, { read: () => { throw new Error('스커미시 검사의 외부 파일 요청'); } }, fort, 'Skirmish', {
        unixSeconds: () => 1700000000, soundNames: new SoundList(),
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {}, resetCamera: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 0 }, deletion: { selected: () => 0 },
        assets: { postPop: { playImpactSound: () => {} }, queueCommand: () => {} }, player: { log: () => {} },
        sound: { wallSeconds: () => 0, play: () => 0, playOnceAt: () => 0, playLoopAt: () => 0, stop: () => {}, isPlaying: () => false },
        ai: { assertion: expression => { throw new Error(expression); }, skirmishWorld: () => plan },
    });
}

test('스커미시 후보는 지면 밖 사제의 두 원본 영역을 제외한20개다', () => {
    assert.deepEqual(SKIRMISH_START_ISLANDS.map(({ fort, territory }) => [fort, territory]), ALLOWED);
});

// 후보마다 별도 실제 Pool/Graph/Template/World를 만들고 대조 참가자와 함께 검사한 뒤 반납한다.
for (const [name, territory] of [...ALLOWED, ...EXCLUDED]) {
    test(`스커미시 실제 월드 지면: ${name} 영역${territory}`, () => {
        const session = scene(name, territory), unsupported = EXCLUDED.some(([fort, choice]) => fort === name && choice === territory);
        try {
            session.load(); session.buildSkirmishWorld();
            const core = session.core(), priests = [];
            // 실제 생성된 살아 있는 사제만 소유자 BYTE로 찾으며 SID 고정값에 의존하지 않는다.
            for (let sid = 1; sid < core.pool.capacity; sid += 1) {
                const raw = core.pool.slot(sid);
                if (!(raw[11] & 1) && raw[10] === 158) priests.push({ sid, owner: raw[34] });
            }
            assert.deepEqual(priests.map(({ owner }) => owner).sort(), [1, 2]);
            // HP나 강제 정지의 영향이 아닌 실제 spot 지지 여부를 원문 현재 상태 판정과 대조한다.
            for (const { sid, owner } of priests) {
                const raw = core.pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), [x, y] = core.neighbors.center(sid);
                const cellX = Math.trunc(x + Math.fround(0.9999)), cellY = Math.trunc(y + Math.fround(0.9999));
                const support = session.world().storage.spots[cellY * 256 + cellX] & 6, bad = owner === 1 && unsupported;
                assert.equal(view.getInt32(26, true), session.hitPoints().maxHitPoints(sid)); assert.equal(raw[40] & 0x20, 0);
                assert.equal(support !== 0, !bad, `${owner}: (${x},${y}) 지면`);
                assert.equal(session.priests().priestState.groundImmobile(sid), bad);
            }
        } finally { session.dispose(); }
    });
}
