// 같은 실제 Session의 네 Fort 하위와 부분 실패·반환 Technology 수명을 검사한다. 게임/GUI는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { makeSessionFortWorldChildren } from '../../webpj/www/editor/session-fort-world-children.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { FortTypeConversionStorage } from '../../webpj/www/core/fort-type-conversion-storage.js';
import { RawFortBadgesGlobals } from '../../webpj/www/core/raw-fort-badges-globals.js';
import { readPlayerSpAmount } from '../../webpj/www/core/raw-fort-money-load.js';

// 실제 물리 DWORD만 관측하고 설정한다. 계산/읽기 알고리즘의 기대값은 만들지 않는다.
const get = (bytes, at, width = 4) => width === 2 ? new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint16(at, true) : new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 실제 Template/Runtime.Objects·Client 장부/변환표를 구성하며 미션 Load는 호출하지 않는다.
function scene(effects = {}) {
    const fortBadges = new RawFortBadgesGlobals(), fortTypeConversion = new FortTypeConversionStorage(), o = campaignOwners({ fortBadges, fortTypeConversion, ...effects });
    o.connectWorldInstall({ sections: Array.from({ length: 35 }, () => new Uint8Array(0)) });
    const write = (name, bytes) => o.templateStorage.writeSection(o.templateStorage.createSection(1, name), Uint8Array.from(bytes)); // 실제 manager의 파일 입력만 준비한다.
    write('TypeNames', [1, 0xa2, 0x6c, 0x70, 0x68]); o.core.types[75].name = 'Alpha';
    for (const name of [...Array.from({ length: 20 }, (_, i) => `Terr${String(i).padStart(2, '0')}`), 'Chaff']) write(name, [1]); // 원문 버전1과 빈 객체 목록이다.
    write('Money', [0, 0, 128, 63]); write('Badges', [1, 75, 9]); write('Technology', [1, 0, 0x20]);
    const parent = o.world.create(75); put(o.core.pool.allocated(parent), 0, 0x50ee08); put(o.players, 180 + 0x9c, parent); // 기존 통지의 Player VT를 가진 실제 기술 그릇이며 Pop하지 않는다.
    return { o, write, parent, children: makeSessionFortWorldChildren(o, o.runtime.objects), fort: o.templateStorage.template(1) };
}
// 현재 선택한 실제 cursor를 얻으며 읽기 위치를 초기화하지 않는다.
function position(o, stream) { let result; o.templateStorage.accessSection(stream, (fields) => { result = get(fields, 4); }); return result; }

test('일반 Fort 네 하위는 같은 실제 Objects/장부/SP와 캡처 Technology에 쓰고 현재 변환표를 반납한다', () => {
    let refresh = 0; const s = scene({ fortTechnologyUi: () => { refresh++; } }), { o, children: c, fort, parent } = s;
    try {
        const pool = o.core.pool, seed = o.random.state; c.loadObjects(1); assert.equal(o.fortTypeConversion.current().value, 0); assert.equal(o.templateStorage.currentSection(1), 'Chaff'); assert.equal(o.random.state, seed);
        o.core.ownerMode.battle = false; o.rewardState.fixedSpA = true; c.selectMoney(fort, 1); c.money.loadSelected(() => c.moneyStream(fort, 1));
        assert.equal(readPlayerSpAmount(1, o.sp, { clientActive: () => 1, localOwner: () => 1 }), 194162); assert.equal(position(o, o.templateStorage.currentWriteStream(1)), 4);
        c.selectMeta(fort, 1, false); c.meta.loadBadgesSelected(() => c.metaStream(fort, false)); const records = o.services.fortBadges.records(); assert.equal(get(records, 11 * 220 + 216), 9); assert.equal(get(records, 216), 0); assert.equal(position(o, o.templateStorage.currentWriteStream(1)), 3);
        c.selectMeta(fort, 1, true); c.meta.loadTechnologySelected(() => c.metaStream(fort, true));
        assert.equal(o.templateStorage.currentSection(1), 'TypeNames'); assert.equal(position(o, c.stateOwner.technology), 3); assert.equal(refresh, 1); assert.equal(o.fortTypeConversion.current().value, 0); assert.equal(o.objectState.loadingDepth, 0);
        const child = get(pool.slot(parent), 6, 2); assert.ok(child); assert.equal(pool.slot(child)[10], 6); assert.equal(get(pool.slot(child), 18, 2), 75); assert.equal(get(pool.slot(child), 20, 2), 0x20); assert.equal(o.loaded, false);
    } finally { o.dispose(); }
});

test('Money wrapper는 현재 savedGame/known/difficulty를 선택하고 실제 SP 및 공유 깊이의 실패 접두를 남긴다', () => {
    let refreshed = 0; const { o, children: c, fort } = scene({ refreshSp: () => { refreshed++; } });
    try {
        o.core.ownerMode.battle = true; o.battleOptions[0x0e] = 1; o.players[2 * 180 + 0x50] |= 0x20; const seed = o.random.state;
        c.selectMoney(fort, 1); c.money.loadSelected(() => c.moneyStream(fort, 1)); assert.equal(c.money.state.spCheckCount, 99); assert.notEqual(o.random.state, seed);
        assert.equal(readPlayerSpAmount(1, o.sp, { clientActive: () => 1, localOwner: () => 1 }), 6500); assert.equal(readPlayerSpAmount(3, o.sp, { clientActive: () => 0 }), 6500); assert.equal(refreshed, 1);
        o.contentSavedGame = true; c.selectMoney(fort, 1); const blockedSeed = o.random.state; c.money.loadSelected(() => c.moneyStream(fort, 1)); assert.equal(o.random.state, blockedSeed); assert.equal(refreshed, 1);
        o.templateStorage.clear(1); c.selectMoney(fort, 1); assert.throws(() => c.money.loadSelected(() => c.moneyStream(fort, 1)), /원문 진단/u); assert.equal(o.objectState.loadingDepth, 0); assert.equal(o.loaded, false);
    } finally { o.dispose(); }
});

test('Technology 부분 실패는 실제 첫 생성/stream/변환표를 보존하고 UI/완료를 앞당기지 않는다', () => {
    let refreshed = 0; const { o, write, children: c, fort, parent } = scene({ fortTechnologyUi: () => { refreshed++; } });
    try {
        const create = o.contained.create.bind(o.contained); let calls = 0; // 첫 실제 생성 뒤 두 번째 장치에서만 실패하는 외부 경계다.
        o.contained.create = (...args) => { if (++calls === 2) throw new Error('두 번째 실제 생성 실패'); return create(...args); };
        write('Technology', [2, 0, 0x20, 0, 0x20]); c.selectMeta(fort, 1, true); assert.throws(() => c.meta.loadTechnologySelected(() => c.metaStream(fort, true)), /두 번째 실제 생성 실패/u);
        assert.ok(get(o.core.pool.slot(parent), 6, 2)); assert.ok(o.fortTypeConversion.current().value); assert.equal(position(o, c.stateOwner.technology), 5); assert.equal(o.objectState.loadingDepth, 0); assert.equal(refreshed, 0); assert.equal(o.loaded, false);
        assert.throws(() => makeSessionFortWorldChildren(o, { pool: {} }), /같은 Pool/u);
        c.selectMeta(fort, 8, true); assert.throws(() => c.meta.loadTechnologySelected(() => c.metaStream(fort, true)), /원문 진단/u); assert.equal(o.objectState.loadingDepth, 0);
    } finally { o.dispose(); }
});
