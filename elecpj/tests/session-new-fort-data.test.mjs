// 신규 자료 부모를 실제 Client 저장소에 연결하고 원문 부분 효과/선택되지 않은 장치를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createSessionNewFortData } from '../../webpj/www/editor/session-new-fort-data.js';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSubscriberGlobals } from '../../webpj/www/core/client-subscriber-globals.js';
import { fortSection } from '../../webpj/www/assets/fort.js';

// 실제 물리 DWORD만 독립적으로 관측한다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 같은 Template와 Player1 Core를 준비하며 파일 저장은 header의 실제 preventSave 관문으로 억제한다.
function scene() {
    const random = new ClientRandomGlobals(), subscribers = new ClientSubscriberGlobals(), calls = [], text = new TextEncoder().encode('이름없음\0'), extension = makeExistingEditorWorldInstall();
    const o = campaignOwners({ randomGlobals: random, subscriberGlobals: subscribers, worldInstall: extension, editorPlayerUi: { translate: (key) => { calls.push(key); return text; } }, install: { setConfig: (key, bytes) => { calls.push([key, [...bytes]]); }, refreshWindowTitle: () => { calls.push('title'); } }, subscriber: { readRegistered: (key, current) => { calls.push(key); current.subscriber = 12345; return true; } } });
    o.templateStorage.install(1, { sections: Array.from({ length: 35 }, () => new Uint8Array(0)) }, 'new.fort'); new DataView(o.headers.buffer, o.headers.byteOffset, o.headers.byteLength).setUint32(36, 1, true);
    o.templateStorage.writeSection(o.templateStorage.createSection(1, 'State'), new Uint8Array(28).fill(0xa5)); o.coreDataGlobals.select(o.playerState, 0, 1, 1); o.coreDataGlobals.current.fill(0x6a); o.handle.fill(0xa5); random.fortCoreSeed = 0xabcd0000; random.gameMode = 7;
    return { o, random, subscribers, calls, text };
}

test('신규 편집 자료는 같은 handle/ID/Core/seed와 실제 Subscriber·Territory·Money·State에 기록한다', () => {
    const { o, random, subscribers, calls, text } = scene();
    try {
        createSessionNewFortData(o); const fort = o.templateStorage.template(1), state = o.templateState.get(1), subscriber = fortSection(fort, 'Subscriber'), money = fortSection(fort, 'Money');
        assert.equal(o.globals.mySubscriber, 12345); assert.equal(subscribers.mySubscriber().value, 12345); assert.deepEqual(o.handle.subarray(0, text.length), text); assert.equal(o.handle[text.length], 0xa5);
        assert.equal(get(subscriber, 0), 12345); assert.equal(subscriber[4] | subscriber[5] << 8, text.length - 1); assert.deepEqual(subscriber.subarray(6), text.subarray(0, -1));
        assert.deepEqual(o.coreDataGlobals.current, new Uint8Array(10)); assert.equal(o.coreDataGlobals.active, 1); assert.equal(random.fortCoreSeed >>> 16, 0xabcd); assert.ok(random.fortCoreSeed & 0xffff); assert.equal(random.gameMode, 7); assert.equal(random.subscriberIdInitialized, 0);
        assert.deepEqual(fortSection(fort, 'Territory'), new Uint8Array(120)); assert.equal(money.length, 4); const value = new DataView(money.buffer, money.byteOffset, 4).getFloat32(0, true); assert.ok(value >= 333 && value <= 1342);
        assert.equal(state[17], 2); assert.equal(state[0], 0xa5); assert.equal(state[18], 0xa5); assert.equal(fortSection(fort, 'CoreData').length, 0); assert.equal(o.loaded, false); assert.equal(o.runtime, null);
        assert.equal(calls.filter((call) => call === 'registeredSubId').length, 1); assert.equal(calls.filter((call) => call === 'title').length, 2); assert.deepEqual(calls.filter(Array.isArray), [['fort.mySubHandle', [...text]], ['fort.mySubHandle', [...text]]]);
    } finally { o.dispose(); }
});

test('CoreWrite 뒤 실패는 앞선 handle/ID/Core를 남기며 seed와 후속 파일자료/State kind를 앞당기지 않는다', () => {
    const { o, random } = scene();
    try {
        const write = o.writeFortCoreDataBody.bind(o); o.writeFortCoreDataBody = (slot) => { write(slot); throw new Error('CoreWrite 뒤 중단'); }; const seed = random.fortCoreSeed;
        assert.throws(() => createSessionNewFortData(o), /CoreWrite 뒤 중단/u); assert.equal(o.globals.mySubscriber, 12345); assert.deepEqual(o.coreDataGlobals.current, new Uint8Array(10)); assert.equal(o.coreDataGlobals.active, 1); assert.equal(random.fortCoreSeed, seed);
        const fort = o.templateStorage.template(1); for (const name of ['Subscriber', 'Territory', 'Money']) assert.equal(fortSection(fort, name).length, 0); // 선택하지 않은 후속 쓰기만 검사한다.
        assert.equal(o.templateState.get(1)[17], 0xa5); assert.equal(o.loaded, false);
        delete o.services.randomGlobals; o.globals.mySubscriber = 777; assert.throws(() => createSessionNewFortData(o), /난수 소유자/u); assert.equal(o.globals.mySubscriber, 777);
    } finally { o.dispose(); }
});
