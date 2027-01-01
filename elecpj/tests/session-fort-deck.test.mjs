// 실제 Session owner 조립과 같은 Template/Player/생산 덱/난수를 사용한다. 게임/GUI나 전체 Editor 설치 성공을 가장하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { readSessionFortDeck } from '../../webpj/www/editor/session-fort-deck.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { ClientPlayerRecords } from '../../webpj/www/core/client-player-records.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';
import { FortTypeConversionStorage } from '../../webpj/www/core/fort-type-conversion-storage.js';
import { GameRandom } from '../../webpj/www/core/random.js';

// 보존된 실제 원본은 읽기만 하며 각 검사owner가 자기 Template에 설치한다.
const original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url));
// 현재 물리DWORD만 읽는 독립 관측이다.
const read = (bytes, offset) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(offset, true);
// 같은 장기 Client 저장소와 실제 Session 생성자 구간을 준비한다. World Load는 실행하지 않는다.
function scene(client = {}) {
    const playerRecords = client.playerRecords ?? new ClientPlayerRecords(), templateStorage = client.templateStorage ?? new CampaignTemplateStorage(), fortTypeConversion = new FortTypeConversionStorage();
    const owner = campaignOwners({ playerRecords, templateStorage, fortTypeConversion, production: { allocationBytes: (bytes) => bytes.fill(0x31), effects: { configInt: () => 0 } } });
    templateStorage.installFile(1, { sections: [] }, original, 'TEST01.fort');
    return owner;
}

test('현재 Template의 Deck/TypeNames를 같은 실제 Session Player덱에 읽고 원래생산부모로 갱신한다', () => {
    const o = scene(), records = o.playerRecords.records(), storage = o.templateStorage, random = o.random, expected = new GameRandom(random.state), observations = [], refresh = o.production.refresh.bind(o.production);
    try {
        const section = storage.createSection(1, 'Deck'); storage.writeSection(section, Uint8Array.from([2, 75, 7, 1, 255, 71, 9, 1, 255]));
        o.production.refresh = (selected) => { const token = o.productionDeck.get(selected), bytes = o.productionDeck.bytes(token); observations.push([selected, read(bytes, 332), ...bytes.subarray(0, 10)]); return refresh(selected); };
        const seed = expected.next(10000); readSessionFortDeck(o, 1);
        const token = o.productionDeck.get(1), bytes = o.productionDeck.bytes(token); assert.equal(o.players, records); assert.equal(o.random, random); assert.equal(o.playerRecords.productionDeckMemory().bytes(token), bytes); assert.equal(read(records, 180 + 0x68), token);
        assert.deepEqual(observations, [[1, 2, 75, 7, 1, 255, 0, 71, 9, 1, 255, 0]]); assert.equal(random.state, expected.state); assert.equal(read(bytes, 344), seed); assert.ok(read(bytes, 348) & 1);
        assert.equal(o.objectState.loadingDepth, 0); assert.equal(o.fortTypeConversion.current().value, 0); assert.equal(o.loaded, false); assert.equal(storage.currentSection(1), 'TypeNames');
        assert.equal(read(bytes, 332), 0); assert.equal(read(bytes, 336), 0); // 같은 실제 생산 갱신은 공장 없는 항목의power를내리고정리한다.
    } finally { o.dispose(); }
    const use = o.playerRecords.acquire(); use.adoptCurrent(); use.release(); // 실제 Player고정뷰와덱수명을정상반납했다.
});

test('FullDeck는 같은 Session의 현재TYPE·공유난수·실제 Player덱을 사용하고 TypeNames를 선택하지 않는다', () => {
    const o = scene();
    try {
        o.fullDeck = 0x80000000; const start = o.random.state; o.prepareFortTypeNames = () => assert.fail('FullDeck에서 TypeNames를 선택함'); readSessionFortDeck(o, 1);
        const deck = o.productionDeck.bytes(o.productionDeck.get(1)); assert.ok(read(deck, 332) > 0); assert.ok(read(deck, 332) <= 66); assert.notEqual(o.random.state, start); assert.equal(o.templateStorage.currentSection(1), 'Deck'); assert.equal(o.objectState.loadingDepth, 0); assert.equal(o.loaded, false);
    } finally { o.dispose(); }
});

test('부분 읽기 실패는 같은 깊이만정리하고 덱/Open/변환표/stream 쓰기를 보존하며 다른 Session저장소를거부한다', () => {
    const first = scene(), second = scene();
    try {
        const storage = first.templateStorage, names = storage.createSection(1, 'TypeNames'); storage.writeSection(names, Uint8Array.of(255)); const deck = storage.createSection(1, 'Deck'); storage.writeSection(deck, Uint8Array.of(1, 75, 7, 1, 255));
        const start = first.random.state; assert.throws(() => readSessionFortDeck(first, 1), /범위/u); assert.equal(first.objectState.loadingDepth, 0); assert.equal(first.loaded, false); assert.notEqual(first.random.state, start); assert.ok(first.fortTypeConversion.current().value); assert.ok(read(first.productionDeck.bytes(first.productionDeck.get(1)), 348) & 1);
        const saved = first.productionDeck; first.productionDeck = second.productionDeck; assert.throws(() => readSessionFortDeck(first, 1), /같은 Template/u); first.productionDeck = saved;
        const before = first.random.state; assert.throws(() => readSessionFortDeck(first, 9), /슬롯/u); assert.equal(first.random.state, before); assert.equal(first.objectState.loadingDepth, 0);
    } finally { first.dispose(); second.dispose(); }
});
