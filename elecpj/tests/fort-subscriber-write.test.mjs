// 원본90관측을 실제 공통 문자열/등록/MemStream 쓰기와 같은 물리 입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { saveFortSubscriber, finishFortSubscriberRegistration } from '../../webpj/www/editor/raw-fort-subscriber.js';
import { writeMemStream } from '../../webpj/www/core/raw-mem-stream.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';

// 원본 전체 물리 출력의 FNV1a64 관측 형식이다. 기대값은 fixture에서만 읽는다.
function hash(bytes) { let value = 0xcbf29ce484222325n; for (const byte of bytes) value = BigInt.asUintN(64, (value ^ BigInt(byte)) * 0x100000001b3n); return value.toString(16).padStart(16, '0'); }
// 실제 바이트를 잘라내지 않는 출력 표기와 원본 stream DWORD 장치다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 지정 위치의 DWORD를 읽는 함수이다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);

test('독립 Subscriber 저장90행은 캡처ID·지연 이름 읽기·현재 manager/두 stream·전체 출력이 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/fort-subscriber-write-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 90);
    for (const line of rows) { // 입력 장치와 실제 일반 writer만 재생하고 부모의 최종 상태를 만들지 않는다.
        const row = line.split('\t'), fields = row[2].split(','), input = fields.slice(0, 12).map(Number), mutation = fields[12], pointers = [0x12040000, 0x12060000], names = [new Uint8Array(0x11000).fill(0xcc), new Uint8Array(0x11000).fill(0xcc)], output = [new Uint8Array(0x11000).fill(0xcc), new Uint8Array(0x11000).fill(0xcc)], streams = [new Uint8Array(16), new Uint8Array(16)], globals = { subscriber: input[3] }, trace = [];
        let manager = input[1], currentHandle = 0, writes = 0, status = 'normal';
        for (let index = 0; index < 2; index++) { put(streams[index], 0, pointers[index]); put(streams[index], 4, input[9]); put(streams[index], 8, input[10]); put(streams[index], 12, input[11]); } // 같은 두 입력 stream을 준비한다.
        names[1].set(Buffer.from('Other\0'));
        if (input[4] >= 4) { const length = input[4] === 4 ? 255 : input[4] === 5 ? 256 : 65536; for (let index = 0; index < length; index++) names[0][index] = 65 + index % 23; names[0][length] = 0; } // 길이WORD wrap도 전체 원문을 유지한다.
        else if (input[4] === 2) names[0][0] = 0; else if (input[4] === 3) names[0].set([65, 0, 66, 67, 0]); else names[0].set(Buffer.from('Alpha\0'));
        // 호출 경계를 기록하고 해당 경계면 변형이나 중단을 가하는 함수이다.
        const event = (boundary, text) => {
            trace.push(text); const dash = mutation.indexOf('-'); if (dash < 0 || mutation.slice(0, dash) !== boundary) return; const action = mutation.slice(dash + 1);
            if (action === 'stop') throw { subscriberStop: 'stop:' + boundary };
            if (action === 'manager22') manager = 22; else if (action === 'manager0') manager = 0; else if (action === 'id9') globals.subscriber = 9; else if (action === 'pointer2') currentHandle = 1;
            else if (action === 'name') names[0].set([90, 0, 89]); else if (action === 'grow') names[0].set(Buffer.from('Grown Word\0'));
            else if (action === 'streamB') { const stream = streams[input[8]]; put(stream, 0, pointers[1]); put(stream, 4, 4); put(stream, 8, 2); put(stream, 12, 0x11000); } else throw new Error('미해석 변형: ' + action);
        };
        const hooks = {
            manager: (slot) => { assert.equal(slot, input[0]); return manager; }, assertion: (kind) => event(kind === 0x1cf ? 'assert' : 'null', 'A:' + kind),
            registerSubscriber: () => { event('register', 'H'); finishFortSubscriberRegistration(globals, { readRegistered: (key, target) => { assert.equal(target, globals); target.subscriber = input[6]; event('read', 'R:' + key); return Boolean(input[5]); }, generate: () => { event('generate', 'G'); return input[7]; }, configure: (expression) => event('config', 'F:' + expression) }); },
            create: (selected, section) => { assert.equal(section, 'Subscriber'); event('create', 'C:' + selected); if (!selected) throw { subscriberStop: 'fault:manager0' }; return input[8] + 1; },
            write: (selected, bytes) => { writes++; event('write' + writes, `W:${writes}:${bytes.length}:${hash(bytes)}`); writeMemStream(streams[selected - 1], bytes, bytes.length, { buffer: (pointer) => { const bytes = output[pointers.indexOf(pointer)]; assert.ok(bytes); return bytes; }, assertion: () => event('capacity', 'A:36') }); },
        };
        try { saveFortSubscriber(input[0], input[2], input[4] === 1 ? null : names[0], hooks); } catch (error) { if (!error.subscriberStop) throw error; status = error.subscriberStop; }
        assert.equal(status, row[3], row[2]); assert.equal(`${globals.subscriber},${manager},${currentHandle}`, row[4]);
        assert.equal(streams.flatMap((stream) => [pointers.indexOf(get(stream, 0)) + 1, get(stream, 4), get(stream, 8), get(stream, 12)]).join(','), row[5]); assert.equal(output.map(hash).join(':'), row[6]); assert.equal(output.map((bytes) => hex(bytes.subarray(0, 64))).join(':'), row[7]); assert.equal(trace.join(';'), row[8]);
    }
});

test('실제 Template 빌림을 등록/ID 쓰기 중 바꿔도 선택한 같은 stream과 캡처 이름 포인터에 저장한다', () => {
    const storage = new CampaignTemplateStorage(), globals = { subscriber: 0xffffffff }, name = new Uint8Array(64), bytes = storage.headers(); let selected, writes = 0;
    for (const slot of [0, 2]) { // 별도 manager 두 개를 실제 공통 ctor/이름표/섹션 저장소로 만든다.
        const token = storage.allocateEmptyManager(276); storage.constructEmptyManager(token, 'slot' + slot + '.fort'); storage.initializeEmptyManager(token); put(bytes, slot * 20, token);
    }
    const initial = storage.createManagerSection(get(bytes, 0), 'Subscriber'); storage.writeSection(initial, Buffer.from([1, 0, 0, 0, 5, 0, 70, 105, 114, 115, 116]));
    storage.borrow(1, 0); name.set(Buffer.from('Original\0'));
    const hooks = {
        manager: (slot) => get(bytes, slot * 20), assertion: () => { throw new Error('예상 밖 진단'); },
        registerSubscriber: () => { finishFortSubscriberRegistration(globals, { readRegistered: (_key, target) => { target.subscriber = 7; return true; } }); storage.borrow(1, 2); name.set(Buffer.from('Helper\0')); },
        create: (manager, section) => { selected = storage.createManagerSection(manager, section); return 1; },
        write: (stream, data) => { assert.equal(stream, 1); storage.writeSection(selected, data); if (++writes === 1) { storage.borrow(1, 0); name.set(Buffer.from('AfterID\0')); } },
    };
    saveFortSubscriber(1, 0xffffffff, name, hooks); assert.equal(globals.subscriber, 7); assert.equal(writes, 3); assert.equal(storage.readSubscriberName(2), 'AfterID'); assert.equal(storage.readSubscriberName(0), 'First');
});
