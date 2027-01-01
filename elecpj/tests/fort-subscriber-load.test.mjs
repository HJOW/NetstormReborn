// 원본694관측의 두 stream/현재 ID/고정 출력512BYTE와 부분 복사·등록 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { loadFortSubscriber, finishFortSubscriberRegistration } from '../../webpj/www/editor/raw-fort-subscriber.js';

// 독립 입력/기대 상태의 DWORD 읽기·쓰기이며 부모의 cursor/분기를 대신 계산하지 않는다.
const word = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 장치가 명시한 중단은 원문 물리 실패와 구별한다.
const STOP = Symbol('Subscriber 명시 장치 중단');

// fixture의 입력 열만으로 장치를 만들며 출력 열은 검사 본문에서만 읽는다.
function devices(fields) {
    const input = fields.slice(0, 12).map(Number), mutation = fields[12], globals = { subscriber: input[0] ? input[7] : 0x12345678 }, streams = [new Uint8Array(16), new Uint8Array(16)], buffers = [new Uint8Array(512), new Uint8Array(512)], output = new Uint8Array(512).fill(0xa5), trace = [];
    let manager = input[2], selected = input[3], assertions = 0; // 콜백이 바꾸는 실제 현재 장치 상태다.
    const raw = new Uint8Array(6 + Math.min(input[8], 300)); put(raw, 0, input[7]); raw[4] = input[8]; raw[5] = input[8] >>> 8;
    for (let byte = 0; byte < Math.min(input[8], 300); byte++) raw[6 + byte] = byte * 37 + 65; // 내부NUL도 포함하는 원본의 명시 파일 입력이다.
    for (let index = 0; index < 2; index++) { // 논리 end와 별개인 두 물리 저장소를 준비한다.
        put(streams[index], 0, input[4] ? index + 1 : 0); put(streams[index], 4, input[6]); put(streams[index], 8, input[5]); put(streams[index], 12, 512);
        for (let byte = 0; byte < 512; byte++) buffers[index][byte] = byte * 17 + index * 91; // callback이 바꾼 위치의 stale 물리도 원본과 같다.
        buffers[index].set(raw, 0); buffers[index].set(raw, 64);
    }
    // 지정 경계에서 선택한 변형을 상태에 가하는 지역 함수이다.
    const mutate = (boundary) => {
        const dash = mutation.indexOf('-'); if (dash < 0) return; const trigger = mutation.slice(0, dash), action = mutation.slice(dash + 1); if (trigger !== boundary && trigger !== boundary.replace(/\d+$/u, '')) return;
        const fields = streams[selected]; if (action === 'stop') throw STOP;
        if (action === 'manager22') manager = 22; else if (action === 'manager0') manager = 0; else if (action === 'subscriber9') globals.subscriber = 9; else if (action === 'stream1') selected = 1;
        else if (action.startsWith('pos')) put(fields, 4, Number(action.slice(3))); else if (action === 'data0') put(fields, 0, 0); else if (action === 'dataB') put(fields, 0, 2); else if (action === 'endffffffff') put(fields, 8, 0xffffffff); else throw new Error('미해석 변형: ' + action);
    };
    const hooks = {
        manager: (slot) => { assert.equal(slot >>> 0, input[1]); return manager; },
        select: (current, name, writable) => { trace.push(`S:${current}:${name}:${writable}`); mutate('select1'); return selected + 1; },
        access: (token, operation) => { if (!token || token > 2) throw new RangeError('stream 물리범위'); operation(streams[token - 1], { buffer: (pointer) => { if (!pointer || pointer > 2) throw new RangeError('data 물리범위'); return buffers[pointer - 1]; } }); },
        assertion: (line) => { trace.push('A:' + line); mutate('assert' + ++assertions); },
        readRegistered: (key, target) => { assert.equal(target, globals); trace.push('R:' + key); target.subscriber = input[10]; mutate('read1'); return Boolean(input[9]); },
        generate: () => { trace.push('G'); mutate('generate1'); return input[11]; }, configure: (expression) => { trace.push('C:' + expression); mutate('config1'); },
    };
    return { input, globals, streams, buffers, output, trace, hooks, manager: () => manager };
}

test('독립 PE694행의 정상·중단·물리 실패·현재 ID/두 stream·출력512BYTE·등록 호출이 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/fort-subscriber-load-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 694);
    for (const line of rows) { // 기대는 원본 출력 열에서만 읽으며 부분 실패 뒤 물리 전체도 비교한다.
        const row = line.split('\t'), d = devices(row[1].split(',')); let status = 'normal';
        try { if (d.input[0]) finishFortSubscriberRegistration(d.globals, d.hooks); else loadFortSubscriber(d.input[1] | 0, d.output, d.globals, d.hooks); } catch (error) { if (error === STOP) status = 'stop'; else if (error instanceof RangeError) status = 'fault'; else throw error; }
        assert.equal(status, row[2], row[1]); assert.equal(`${d.globals.subscriber},${d.manager()}`, row[3], row[1]);
        assert.equal(d.streams.flatMap((stream) => [0, 4, 8, 12].map((at) => word(stream, at))).join(','), row[4], row[1]); assert.equal(Buffer.from(d.output).toString('hex'), row[5], row[1]); assert.equal(d.trace.join(';') || '-', row[6], row[1]);
    }
});

test('이미 등록된 ID의 미선택 장치와 짧은 handle 실패의64BYTE prefix를 보존한다', () => {
    const known = { subscriber: 1 }; finishFortSubscriberRegistration(known, {}); assert.equal(known.subscriber, 1);
    const d = devices(['0', '1', '11', '0', '1', '512', '0', '1', '127', '0', '77', '88', 'none']), handle = new Uint8Array(64).fill(0xa5);
    assert.throws(() => loadFortSubscriber(1, handle, d.globals, d.hooks), /물리범위/u); assert.equal(d.globals.subscriber, 1); assert.equal(word(d.streams[0], 4), 6); assert.equal(d.trace.join(';'), 'S:11:Subscriber:0'); assert.deepEqual(handle, d.buffers[0].subarray(6, 70));
    const missing = devices(['0', '1', '11', '0', '1', '512', '0', '4294967295', '3', '0', '77', '88', 'none']); missing.hooks.generate = null;
    assert.throws(() => loadFortSubscriber(1, missing.output, missing.globals, missing.hooks), /generate/u); assert.equal(missing.globals.subscriber, 77); assert.equal(word(missing.streams[0], 4), 9); assert.equal(missing.output[3], 0);
});
