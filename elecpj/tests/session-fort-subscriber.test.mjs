// 실제 Session의 같은Template/handle/ID/Client CRT로 읽기·등록·신규쓰기를 연결한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { loadSessionFortSubscriber, saveSessionFortSubscriber } from '../../webpj/www/editor/session-fort-subscriber.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { ClientSubscriberGlobals } from '../../webpj/www/core/client-subscriber-globals.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';

// 실제원시DWORD/WORD를 독립적으로 구성하고 관측한다.
const get = (bytes, at, width = 4) => width === 2 ? new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint16(at, true) : new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 바이트 배열의 지정 위치에 2바이트 또는 4바이트 little endian 값을 쓴다.
const put = (bytes, at, value, width = 4) => { const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); if (width === 2) view.setUint16(at, value, true); else view.setUint32(at, value, true); };
// 고정name길이 뒤의NUL은 읽기부모가 쓰며 파일입력에는 포함하지 않는다.
function fileSubscriber(owner, id, name) { const bytes = new Uint8Array(6 + name.length); put(bytes, 0, id); put(bytes, 4, name.length, 2); bytes.set(name, 6); const stream = owner.templateStorage.createSection(1, 'Subscriber'); owner.templateStorage.writeSection(stream, bytes); }
// 같은 장기 Subscriber·CRT와 실제 Session 생성자 구간을 준비하며 World Load/게시를 하지 않는다.
function scene(extra = {}) {
    const subscribers = new ClientSubscriberGlobals(), random = new ClientRandomGlobals(), owner = campaignOwners({ subscriberGlobals: subscribers, randomGlobals: random, ...extra });
    owner.templateStorage.install(1, { sections: Array.from({ length: 35 }, () => new Uint8Array(0)) }, 'sample.fort'); return { owner, subscribers, random };
}

test('알려진ID는등록/시각장치없이같은Client ID와물리handle에읽고현재stream의pos를진행한다', () => {
    const { owner: o, subscribers, random } = scene();
    try {
        const handle = o.handle, source = Buffer.from('Loaded'), crt = random.crt.state, game = random.game.state; handle.fill(0xa5); fileSubscriber(o, 0x12345678, source); loadSessionFortSubscriber(o, 1);
        assert.equal(o.handle, subscribers.handle()); assert.equal(o.handle, handle); assert.equal(subscribers.mySubscriber().value, 0x12345678); assert.equal(o.globals.mySubscriber, 0x12345678); assert.deepEqual(handle.subarray(0, 7), Uint8Array.from(Buffer.from('Loaded\0'))); assert.equal(handle[7], 0xa5); assert.deepEqual([random.crt.state, random.game.state, random.subscriberIdInitialized], [crt, game, 0]);
        o.templateStorage.accessSection(o.templateStorage.currentWriteStream(1), (fields) => assert.equal(get(fields, 4), 12)); assert.equal(o.loaded, false);
        fileSubscriber(o, 0xffffffff, Buffer.from('Registered')); o.services.subscriber = { readRegistered: (key, current) => { assert.equal(key, 'registeredSubId'); current.subscriber = 777; return true; } }; loadSessionFortSubscriber(o, 1); assert.equal(subscribers.mySubscriber().value, 777); assert.equal(random.crt.state, crt);
    } finally { o.dispose(); }
});

test('원본실제CRT720행의연속등록ID·현재CRT/초기화DWORD·시각호출을같은Session장치로재현한다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/subscriber-id-generate-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')).map((line) => line.split('\t')).filter((row) => { const input = row[1].split(','); return input[0] === '0' && input[7] === 'none'; }); assert.equal(rows.length, 720);
    const { owner: o, subscribers, random } = scene();
    try {
        for (const row of rows) { // 기대ID/상태/호출은 원본출력열에서만 읽는다. ID계산을 시험에서 복제하지 않는다.
            const n = row[1].split(',').slice(0, 7).map(Number), values = [], configured = [], time = []; random.crt.setState(n[2]); random.subscriberIdInitialized = n[1]; const game = random.game.state;
            o.services.unixSeconds = () => { time.push('T'); return n[3] | 0; }; o.services.subscriber = { clock: () => { time.push('C'); return n[4]; }, readRegistered: () => false, configure: (text) => configured.push(text) };
            for (let invocation = 0; invocation < n[6]; invocation++) { // 같은CRT/최초시드DWORD를 호출사이에 초기화하지 않는다.
                fileSubscriber(o, 0xffffffff, Buffer.from('Player')); loadSessionFortSubscriber(o, 1); values.push(subscribers.mySubscriber().value);
            }
            assert.equal(values.join(',') || '-', row[3], row[1]); assert.equal([random.subscriberIdInitialized, random.crt.state].join(','), row[4], row[1]); assert.deepEqual(time, row[5].split(';').filter((event) => event === 'T' || event === 'C'), row[1]); assert.deepEqual(configured, values.map((id) => `registerdSubId = "${id}"`), row[1]); assert.equal(random.game.state, game); assert.equal(o.loaded, false);
        }
    } finally { o.dispose(); }
});

test('신규쓰기의고정ID와현재등록ID를구별하고손상읽기뒤ID/handle/pos의부분효과를보존한다', () => {
    const { owner: o, subscribers, random } = scene();
    try {
        const handle = subscribers.handle(), source = Buffer.from('Writer\0'); handle.set(source); subscribers.mySubscriber().value = 0xffffffff; const crt = random.crt.state;
        o.services.subscriber = { readRegistered: (key, current) => { assert.equal(key, 'registeredSubId'); current.subscriber = 1234; return true; } }; saveSessionFortSubscriber(o, 1, 0xffffffff, handle);
        assert.equal(subscribers.mySubscriber().value, 1234); const section = o.templateStorage.currentWriteStream(1); o.templateStorage.accessSection(section, (fields, memory) => { const bytes = memory.buffer(get(fields, 0)); assert.equal(get(bytes, 0), 0xffffffff); assert.equal(get(bytes, 4, 2), 6); assert.deepEqual(bytes.subarray(6, 12), Uint8Array.from(Buffer.from('Writer'))); }); assert.equal(random.crt.state, crt);
        const oversized = new Uint8Array(64).fill(88); fileSubscriber(o, 0x87654321, oversized); assert.throws(() => loadSessionFortSubscriber(o, 1), /물리범위/u); assert.equal(subscribers.mySubscriber().value, 0x87654321); assert.deepEqual(handle, oversized); o.templateStorage.accessSection(o.templateStorage.currentWriteStream(1), (fields) => assert.equal(get(fields, 4), 70)); assert.equal(random.crt.state, crt); assert.equal(o.loaded, false);
        fileSubscriber(o, 0xffffffff, Buffer.from('Missing')); o.services.subscriber = { readRegistered: () => false }; delete o.services.randomGlobals;
        assert.throws(() => loadSessionFortSubscriber(o, 1), /CRT 소유자/u); assert.equal(subscribers.mySubscriber().value, 0xffffffff); assert.deepEqual(handle.subarray(0, 8), Uint8Array.from(Buffer.from('Missing\0'))); assert.equal(random.crt.state, crt); o.services.randomGlobals = random; // 등록실패도앞선파일ID/이름을롤백하거나별도CRT로우회하지않는다.
    } finally { o.dispose(); }
});
