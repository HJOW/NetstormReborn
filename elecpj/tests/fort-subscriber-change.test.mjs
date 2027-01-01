// 원본 Guide fixture의 Subscriber54행과 큰 하위 실패 뒤 남는 현재 상태를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { changeFortSubscriber } from '../../webpj/www/editor/raw-fort-subscriber.js';

// 전체 물리 바이트와 NUL 앞 문자열의 독립 표시다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// NUL 앞까지의 바이트를 잘라 내는 함수이다.
const cString = (bytes) => bytes.subarray(0, bytes.indexOf(0));

test('원본 Subscriber54입력의 manager/fort 관문·현재 handle/owner·ID·설정/저장/통지 순서가 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/guide-fort-request-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line.startsWith('S\t')).map((line) => line.split('\t')); assert.equal(rows.length, 54);
    for (const row of rows) { // 기대 전역/64BYTE/trace는 원본 출력 열에서만 읽는다.
        const input = JSON.parse(row[1]), gate = input[4], variant = input[5], handle = new Uint8Array(64).fill(0xa5), my = { value: 0xffffffff }; let owner = 1, fort = Number(gate !== 1), count = input[3], port = input[2], trace = '';
        const setHandle = (text) => handle.set(Buffer.from(text + '\0', 'latin1')); setHandle(input[6]);
        const hooks = {
            owner: () => owner, manager: (slot) => gate === 0 ? 0 : 0x12340000 + slot, fortMode: () => fort, handle: () => handle,
            configure: (key, value) => { assert.equal(key, 'fort.mySubHandle'); trace = 'Config,' + hex(value); if (variant === 1) { owner = 8; my.value = 91; fort = 0; setHandle('AfterConfig'); port = 12345; count = 0xfffffffe; } },
            title: () => { trace += ';Title'; },
            subscriber: (slot, id, bytes) => { trace += (trace ? ';' : '') + `Subscriber,${slot},${id},${hex(cString(bytes))}`; if (variant === 2) { owner = 7; my.value = 0xabababab; setHandle('AfterSubscriber'); } },
            notify: (slot) => { trace += ';Notify,' + slot; },
        };
        changeFortSubscriber(input[7], input[8] ? Buffer.from('Selected\0') : null, my, hooks);
        assert.equal(row[2], row[3]); assert.equal(`${count},${my.value},${owner},${fort},${port}`, row[4]); assert.equal(hex(handle), row[5]); assert.equal(trace || '-', row[8]);
    }
});

test('설정/실제 writer 실패 전 이름/My를 남기고 미선택 fortMode와 뒷 통지를 실행하지 않는다', () => {
    const handle = new Uint8Array(64), my = { value: 0xffffffff }; let titles = 0, writes = 0, notifies = 0;
    const hooks = { owner: () => 1, manager: () => 1, fortMode: () => 1, handle: () => handle, configure: () => { throw new Error('config-stop'); }, title: () => titles++, subscriber: () => writes++, notify: () => notifies++ };
    assert.throws(() => changeFortSubscriber(1, Buffer.from('New\0'), my, hooks), /config-stop/u); assert.equal(Buffer.from(cString(handle)).toString(), 'New'); assert.equal(my.value, 0xffffffff); assert.equal(titles + writes + notifies, 0);
    hooks.configure = () => {}; hooks.subscriber = () => { writes++; throw new Error('writer-stop'); };
    assert.throws(() => changeFortSubscriber(7, null, my, hooks), /writer-stop/u); assert.equal(my.value, 7); assert.equal(writes, 1); assert.equal(titles + notifies, 0);
    hooks.manager = () => 0; hooks.fortMode = () => { throw new Error('미선택 장치'); }; changeFortSubscriber(2, Buffer.from('New\0'), my, hooks); assert.equal(my.value, 7);
    hooks.manager = () => 1; hooks.fortMode = () => 1; hooks.handle = () => handle.subarray(0, 2); assert.throws(() => changeFortSubscriber(3, Buffer.from('Long\0'), my, hooks), /물리 범위/u); assert.deepEqual([...handle.subarray(0, 2)], [76, 111]); assert.equal(my.value, 7);
});
