// 실제 편집 모드/Runtime의 월드 읽기와 실패 재실행 관문을 검사한다. 제품 창/미션 플레이는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';
import { makeExistingEditorWorldLoad } from '../../webpj/www/editor/existing-editor-world-load.js';
import { snapshotSessionInstallingFort } from '../../webpj/www/editor/session-installation-snapshot.js';
import { fortSection } from '../../webpj/www/assets/fort.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { FortTypeConversionStorage } from '../../webpj/www/core/fort-type-conversion-storage.js';
import { RawFortBadgesGlobals } from '../../webpj/www/core/raw-fort-badges-globals.js';

// 보호 원본은 읽기만 하며 검사마다 새 Template에 설치한다.
const original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url));
// 완성 레코드 대신 같은 실제 manager의 지형과 빈 원시 Objects/Technology 입력을 사용한다.
function scene() {
    const calls = [], extension = makeExistingEditorWorldInstall(), o = campaignOwners({ worldInstall: extension, fortTypeConversion: new FortTypeConversionStorage(), fortBadges: new RawFortBadgesGlobals(), fortTechnologyUi: () => { calls.push('rank'); }, player: { log: (...args) => { calls.push(args); } }, production: { allocationBytes: (bytes) => bytes.fill(0x31), effects: { configInt: () => 0 } } });
    o.connectWorldInstall({ sections: [] }, extension); o.templateStorage.installFile(1, { sections: [] }, original, 'TEST01.fort');
    o.connectOutcome(); o.connectAiBrains(); o.connectAiWorld(); o.connectAiProduction(); // 외곽 Session 생성자의 실제 후반 조립이며 AI 프레임은 실행하지 않는다.
    for (const name of [...Array.from({ length: 20 }, (_, i) => `Terr${String(i).padStart(2, '0')}`), 'Chaff']) o.templateStorage.writeSection(o.templateStorage.createSection(1, name), Uint8Array.of(1)); // 객체를 새로 만들어 붙이는 효과는 Player와 기술 부모 검사로 한정한다.
    o.templateStorage.writeSection(o.templateStorage.createSection(1, 'Technology'), Uint8Array.of(0));
    return { o, calls, load: makeExistingEditorWorldLoad(o, extension.state) };
}

test('같은 실제 Runtime에 Player→Core 자연반환→Territory 회복→일반 월드를 읽고 전체 완료를 앞당기지 않는다', () => {
    const { o, calls, load } = scene();
    try {
        load.load(); assert.equal(load.state.ready, true); assert.equal(o.objectState.loadingDepth, 0); assert.ok(o.player.currentTechnology()); assert.equal(o.loaded, false); assert.equal(o.fortTypeConversion.current().value, 0); assert.equal(calls.filter((call) => call === 'rank').length, 1); assert.throws(() => load.load(), /한 번/u);
        const seed = o.random.state; load.deck(1); assert.ok(o.productionDeck.get(1)); assert.notEqual(o.random.state, seed); assert.equal(o.objectState.loadingDepth, 0); assert.equal(o.loaded, false); assert.throws(() => load.deck(9), /슬롯/u);
    }
    finally { o.dispose(); }
});

test('시작 전 Deck을 거부하고 Player 생성 실패는 시작 표식과 실제 생성 접두를 보존한다', () => {
    const { o, load } = scene();
    try {
        const other = makeExistingEditorWorldLoad(o, { configured: true, bound: true, children: { meta: { pool: {} } } }); assert.throws(() => other.load(), /같은 실제 Pool/u); assert.equal(other.state.started, false);
        assert.throws(() => load.deck(), /World 뒤/u); const create = o.player.create.bind(o.player); let parent = 0;
        o.player.create = (owner) => { parent = create(owner); throw new Error('Player 뒤 중단'); };
        assert.throws(() => load.load(), /Player 뒤 중단/u); assert.ok(parent); assert.equal(o.player.currentTechnology(), parent); assert.equal(o.objectState.loadingDepth, 1); assert.equal(load.state.started, true); assert.equal(load.state.ready, false); assert.equal(o.loaded, false); assert.throws(() => load.load(), /한 번/u); assert.throws(() => load.deck(), /World 뒤/u);
    } finally { o.dispose(); }
});

test('정상 World 뒤 내부 snapshot은 실제 child 쓰기를 진행하고 누락 장치 실패 뒤 범위/공개 관문을 복구한다', () => {
    const { o, load } = scene();
    try {
        assert.throws(() => snapshotSessionInstallingFort(o, load.state, 1), /World 뒤/u); load.load(); load.deck(1); assert.equal(o.runtime.ready, true);
        assert.throws(() => o.snapshotFortBody(1), /설치\/슬롯 계약/u); assert.throws(() => snapshotSessionInstallingFort(o, load.state, 1), /현재 Mission 읽기 장치 미연결/u);
        assert.equal(fortSection(o.templateStorage.template(1), 'Money').length, 4); assert.equal(o.loaded, false); assert.throws(() => o.snapshotFort(1), /설치 전 전체 Fort/u); assert.throws(() => o.snapshotFortBody(1), /설치\/슬롯 계약/u);
    } finally { o.dispose(); }
});
