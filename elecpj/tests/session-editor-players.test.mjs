// 같은 실제 편집 월드의 Player 기술 생성과 noIsland 정리를 검사한다. 창이나 AI 프레임은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { finishSessionEditorWorld, installSessionEditorPlayers } from '../../webpj/www/editor/session-editor-players.js';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';
import { makeExistingEditorWorldLoad } from '../../webpj/www/editor/existing-editor-world-load.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { FortTypeConversionStorage } from '../../webpj/www/core/fort-type-conversion-storage.js';
import { RawFortBadgesGlobals } from '../../webpj/www/core/raw-fort-badges-globals.js';

// 보호 원본의 지형을 매 검사 Template에만 설치한다.
const original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url));
// 실제 기록의 unsigned DWORD와 NUL 이름을 독립적으로 읽는다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// NUL 앞까지의 바이트를 문자열로 해석한다.
const name = (bytes) => new TextDecoder().decode(bytes.subarray(0, bytes.indexOf(0)));
// 실제 생성자·편집 모드·일반 World를 준비하며 저장 객체는 빈 원시 목록을 쓴다.
function scene() {
    const extension = makeExistingEditorWorldInstall(), o = campaignOwners({ worldInstall: extension, fortTypeConversion: new FortTypeConversionStorage(), fortBadges: new RawFortBadgesGlobals(), fortTechnologyUi: () => {}, player: { log: () => {} } });
    o.connectWorldInstall({ sections: [] }, extension); o.connectOutcome(); o.connectAiBrains(); o.connectAiWorld(); o.connectAiProduction(); o.templateStorage.installFile(1, { sections: [] }, original, 'TEST01.fort');
    for (const section of [...Array.from({ length: 20 }, (_, i) => `Terr${String(i).padStart(2, '0')}`), 'Chaff']) o.templateStorage.writeSection(o.templateStorage.createSection(1, section), Uint8Array.of(1)); // Player 기술 생성 이외의 저장 객체 효과를 분리한다.
    o.templateStorage.writeSection(o.templateStorage.createSection(1, 'Technology'), Uint8Array.of(0)); const load = makeExistingEditorWorldLoad(o, extension.state); load.load(); return { o, load };
}

test('실제 편집 Player2..8을 직접 만들고 같은 기술 그릇/기록/handle 및 최종 월드 정리를 사용한다', () => {
    const { o, load } = scene(), calls = [];
    try {
        installSessionEditorPlayers(o, load.state, { translate: (key) => new TextEncoder().encode(key + '\0'), format: (capacity, text, number) => { calls.push([capacity, name(text), number]); return new TextEncoder().encode(`Computer #${number}\0`); } });
        assert.equal(name(o.players.subarray(0xc0)), 'Human Player'); assert.equal(name(o.handle), 'Player'); assert.equal(calls.length, 7);
        for (let owner = 2; owner <= 8; owner++) { // 현재 실제 Player 레코드/기술 Form을 각 번호에서 관측한다.
            const record = o.players.subarray(owner * 180, (owner + 1) * 180), parent = o.player.technology(owner); assert.ok(parent); assert.equal(get(record, 0x2c), owner); assert.equal(name(record.subarray(12)), `Computer #${owner - 1}`); assert.equal(get(record, 0x50) & 0x103, 3); assert.ok(o.priests.carrier.findContained(parent, 4, 75, 0)); assert.deepEqual(calls[owner - 2], [30, 'Computer #%d', owner - 1]);
        }
        assert.equal(o.loaded, false); assert.equal(load.state.ready, true);
    } finally { o.dispose(); }
});

test('noIsland 정리는 진단 사본 대신 같은 실제 Pool/표면/spot을 수정하고 서식 실패는 Player 접두를 남긴다', () => {
    const { o, load } = scene();
    try {
        const sid = o.world.create(o.objectState.noIslandType), free = o.core.pool.freeCount; o.world.pop(sid, 5, 5, 0); finishSessionEditorWorld(o); assert.ok(o.core.pool.slot(sid)[11] & 1); assert.equal(o.core.pool.freeCount, free + 1); assert.equal(o.core.hash.view(0)[5 + 5 * 256], 0); assert.equal(o.core.spots[5 + 5 * 256], 0);
        assert.throws(() => installSessionEditorPlayers(o, load.state, { translate: (key) => new TextEncoder().encode(key + '\0') }), /format/u); assert.ok(o.player.technology(2)); assert.equal(get(o.players, 2 * 180 + 0x2c), 2); assert.equal(o.loaded, false);
        assert.throws(() => installSessionEditorPlayers(o, { ready: false }), /World 준비/u);
    } finally { o.dispose(); }
});
