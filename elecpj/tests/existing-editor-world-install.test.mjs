// 실제 Session 생성자 구간에서 편집 모드/지연 Template와 같은 Runtime child 수명을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { ClientCoreDataGlobals } from '../../webpj/www/core/client-core-data-globals.js';
import { FortTypeConversionStorage } from '../../webpj/www/core/fort-type-conversion-storage.js';
import { RawFortBadgesGlobals } from '../../webpj/www/core/raw-fort-badges-globals.js';
import { ClientPlayerRecords } from '../../webpj/www/core/client-player-records.js';
import { samePointer } from '../../webpj/www/core/raw-player-core-data.js';

// 실제 manager/header만 관측하는 독립 DWORD 읽기다.
const read = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 같은 Client Core/Player 장기 저장소를 묶고 명시 편집 확장을 첫 파생 모듈 전에 적용한다.
function scene(extension = makeExistingEditorWorldInstall()) {
    const coreDataGlobals = new ClientCoreDataGlobals(), playerRecords = new ClientPlayerRecords(); playerRecords.bindCoreData(coreDataGlobals);
    const o = campaignOwners({ worldInstall: extension, coreDataGlobals, playerRecords, fortBadges: new RawFortBadgesGlobals(), fortTypeConversion: new FortTypeConversionStorage() }); return { o, extension };
}

test('첫 객체 전 편집 모드는 같은 실제 모드/Player/Core에 쓰고 지연 Template와 Runtime을 한 번 조립한다', () => {
    const { o, extension: e } = scene(), fort = { sections: Array.from({ length: 35 }, () => new Uint8Array(0)) };
    try {
        assert.deepEqual([o.core.ownerMode.fort, o.core.ownerMode.battle, o.core.ownerMode.challenge, o.core.bridgeState.mission], [true, false, false, false]);
        assert.deepEqual([o.globals.editor, o.globals.missionPost, o.playerState.fortMode, o.fullDeck], [1, true, true, 1]);
        assert.deepEqual([o.objectState.special, o.objectState.mission, o.objectState.fort, o.finishState.special, o.priestState.regen.modeBlocked], [true, false, true, true, true]);
        assert.equal(o.state.assetState.fortMode, true); assert.equal(o.state.assetState.inBattle, false); assert.equal(o.state.regularState.fortMode, true); assert.equal(o.rewardState.currentFixedSpA(), true); assert.equal(o.rewardState.currentFixedSpB(), true); assert.equal(o.rewardState.currentHalfHealthMode(), false);
        assert.ok(samePointer(o.coreDataGlobals.current, o.players.subarray(180 + 0x6c, 180 + 0x6c + 10))); const pool = o.core.pool.bytes(), headers = o.headers.slice(), seed = o.random.state;
        o.connectWorldInstall(fort, e); assert.equal(e.state.deferredFort, fort); assert.ok(e.state.children); assert.equal(e.state.children.meta.pool, o.core.pool); assert.equal(o.runtime.pool, o.core.pool);
        assert.deepEqual(o.headers, headers); assert.deepEqual(o.core.pool.bytes(), pool); assert.equal(read(o.headers, 20), 0); assert.equal(o.random.state, seed); assert.equal(o.loaded, false); assert.equal(o.installModules.ready, true);
        assert.throws(() => e.configureOwner(o), /한 번/u); assert.throws(() => e.prepareTemplate(o, fort), /반복/u);
    } finally { o.dispose(); }
});

test('지연 조립 실패는 기존 manager와 입력을 보존하고 같은 Client 저장소를 정상 반납한다', () => {
    const { o, extension: e } = scene(), records = o.playerRecords, storage = o.templateStorage;
    try {
        const existing = { sections: Array.from({ length: 35 }, () => new Uint8Array(0)) }; storage.install(4, existing, 'preserved.fort'); const headers = o.headers.slice();
        delete o.services.fortBadges; assert.throws(() => o.connectWorldInstall(existing, e), /장부/u); assert.equal(e.state.deferredFort, existing); assert.equal(e.state.children, null); assert.deepEqual(o.headers, headers); assert.equal(storage.template(4), existing); assert.equal(o.loaded, false);
        assert.throws(() => o.connectWorldInstall(existing, e), /반복/u);
    } finally { o.dispose(); }
    const lease = records.acquire(); lease.adoptCurrent(); lease.release();
});
