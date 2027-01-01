// 최초 원본144행의 전체 요청/양옆·Subscriber·512BYTE Zone/86BYTE 복제와 실패 접두를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { writeCurrentGuideFortRequest } from '../../webpj/www/editor/guide-fort-request.js';
import { changeFortSubscriber } from '../../webpj/www/editor/raw-fort-subscriber.js';
import { captureMissionFortZone, createMissionFortLoadRequest } from '../../webpj/www/core/mission-fort-request.js';

// 실제 원문 출력과 물리 전체를 비교하는 표시 함수다. 기대값은 제품 계산에서 만들지 않는다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 현재 물리 문자열의 첫 NUL 앞만 원문 trace에 기록한다.
const cString = (bytes) => bytes.subarray(0, bytes.indexOf(0));

test('현재 Guide Fort 요청144행의 전체160BYTE·Subscriber·512BYTE/86BYTE·순서가 원본과 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/guide-fort-request-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line.startsWith('R\t')).map((line) => line.split('\t')); assert.equal(rows.length, 144);
    for (const row of rows) { // 실제 요청144개만 선택하며 기존 Subscriber54개 검사를 중복 집계하지 않는다.
        const input = JSON.parse(row[1]), gate = input[4], variant = input[5], bytes = Uint8Array.from(Buffer.from(row[2], 'hex')), next = new Uint32Array(bytes.buffer, 8, 36);
        const address = Uint8Array.from(Buffer.from(input[1], 'hex')), handle = new Uint8Array(64).fill(0xa5), sequence = { value: input[3] }, my = { value: 0xffffffff }, image = createMissionFortLoadRequest();
        let owner = 1, fort = Number(gate !== 1), port = input[2], trace = '', packetBytes;
        const setHandle = (text) => handle.set(Buffer.from(text + '\0', 'latin1')); setHandle(input[6]); // strcpy 뒤의 stale 물리는 지우지 않는다.
        const subscriber = {
            owner: () => owner, manager: (slot) => gate === 0 ? 0 : 0x12340000 + slot, fortMode: () => fort, handle: () => handle,
            configure: (key, value) => { assert.equal(key, 'fort.mySubHandle'); trace = 'Config,' + hex(value); if (variant === 1) { owner = 8; my.value = 91; fort = 0; setHandle('AfterConfig'); address.set(Buffer.from('ABCDEFGHI')); port = 12345; sequence.value = 0xfffffffe; } },
            title: () => { trace += ';Title'; },
            subscriber: (slot, id, current) => { trace += (trace ? ';' : '') + `Subscriber,${slot},${id},${hex(cString(current))}`; if (variant === 2) { owner = 7; my.value = 0xabababab; setHandle('AfterSubscriber'); } },
            notify: (slot) => { trace += ';Notify,' + slot; },
        };
        writeCurrentGuideFortRequest({ next, sequence, localAddress: address, port: () => port }, {
            subscriber: (id, name) => changeFortSubscriber(id, name, my, subscriber), handle: () => handle,
            duplicate: (packet) => {
                trace += (trace ? ';' : '') + 'Allocate,86';
                if (variant === 3) { sequence.value = 0xffffffff; port = 9876; next[0x60 / 4] = 0x76543210; }
                assert.equal(captureMissionFortZone(image, packet), 1); packetBytes = hex(packet.storage); return 0x12200000;
            },
        });
        assert.equal(hex(bytes), row[3]); assert.equal(`${sequence.value},${my.value},${owner},${fort},${port}`, row[4]); assert.equal(hex(handle), row[5]);
        assert.equal(packetBytes, row[6]); assert.equal(hex(image.zone), row[7]); assert.equal(trace || '-', row[8]);
    }
});

test('현재 Guide 요청은 선택된 장치 실패 이전의 쓰기만 보존하며 잘못된 실제 물리를 거부한다', () => {
    const next = new Uint32Array(36).fill(0xa5a5a5a5), sequence = { value: 12 }, address = new Uint8Array(9).fill(0x42), globals = { next, sequence, localAddress: address, port: { value: 6799 } };
    let subscriberCalls = 0, handles = 0;
    const hooks = { subscriber: () => { subscriberCalls++; }, handle: () => { handles++; return 'Champion'; }, duplicate: () => { throw new Error('duplicate-stop'); } };
    assert.throws(() => writeCurrentGuideFortRequest({ ...globals, localAddress: address.subarray(0, 8) }, hooks), /9BYTE/u); assert.equal(subscriberCalls, 0);
    assert.throws(() => writeCurrentGuideFortRequest({ ...globals, next: next.subarray(0, 35) }, hooks), /36DWORD/u); assert.equal(subscriberCalls, 0);
    assert.throws(() => writeCurrentGuideFortRequest(globals, { ...hooks, subscriber: () => { subscriberCalls++; throw new Error('subscriber-stop'); } }), /subscriber-stop/u);
    assert.equal(handles, 0); assert.equal(next[0], 0xa5a5a5a5); assert.equal(sequence.value, 12);
    assert.throws(() => writeCurrentGuideFortRequest(globals, hooks), /duplicate-stop/u);
    assert.equal(next[0], 7); assert.equal(next[0x54 / 4], 0x42424242); assert.equal(next[0x5c / 4], 0xa5a5a542); assert.equal(next[0x7c / 4], 6799); assert.equal(next[0x80 / 4], 0xa5a5a5a5); assert.equal(sequence.value, 12);
    hooks.duplicate = () => 1; writeCurrentGuideFortRequest(globals, hooks); assert.equal(next[0x80 / 4], 1); assert.equal(sequence.value, 13);
});
