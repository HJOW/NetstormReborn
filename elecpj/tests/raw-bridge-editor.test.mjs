// 원본 PE의 전체30/개별240/순환120관측을 실제 PATCH 풀과 같은 게임 난수로 대조한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { SidPool } from '../../webpj/www/core/sid-pool.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { RawBridgeEditor } from '../../webpj/www/editor/raw-bridge-editor.js';

// 최초 원문 수집기와 같은 여덟 SID·방향/P/번호/플래그 입력이다. 기대 슬롯은 fixture에서만 읽는다.
const sids = [1, 5, 6, 7, 8, 9, 10, 15000], initialFrames = [0, 0, 1, 2, 4, 7, 0, 3];
const codes = [['A', 1, 0], ['A', 11, 32], ['A', 20, 64], ['A', 21, 96], ['B', 1, 0], ['B', 11, 32], ['B', 20, 64], ['C', 1, 0], ['C', 20, 64], ['D', 20, 64]].map(([side, number, flags]) => ({ side: side.charCodeAt(0), variant: 80, number, flags }));
// 시험 입력의 비정렬 little endian DWORD를 작성/조회한다.
const put = (raw, at, value) => new DataView(raw.buffer, raw.byteOffset + at, 4).setUint32(0, value, true);
// 바이트 배열에서 2바이트 또는 4바이트 little endian 값을 읽는다.
const get = (raw, at, width = 4) => width === 2 ? new DataView(raw.buffer, raw.byteOffset + at, 2).getUint16(0, true) : new DataView(raw.buffer, raw.byteOffset + at, 4).getUint32(0, true);

// 원문 자료의 LF 해시·행 수를 고정한다. 헤더 외 관측을 제외하지 않는다.
function fixture(name, hash, count) {
    const source = fs.readFileSync(new URL('../../cpppj/tests/fixtures/' + name, import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
    assert.equal(crypto.createHash('sha256').update(source).digest('hex'), hash);
    const rows = source.split('\n').filter((line) => line && !line.startsWith('#') && !line.startsWith('mode\t') && !line.startsWith('editor\t')).map((line) => line.split('\t')); assert.equal(rows.length, count); return rows;
}
// 예약/free/dead 슬롯까지 원문 입력을 실제 풀의 명시 물리에 준비한다.
function scene(pattern = 0, seed = 1, cycle = false) {
    const pool = new SidPool(24000), random = new GameRandom(seed), trace = []; let notified = 0;
    // Native fixture의 전체 초기 슬롯을 쓰고 free만 켠다. 게임 할당/목록 재구성은 실행하지 않는다.
    for (let sid = 0; sid < pool.capacity; sid++) { const raw = pool.physical(sid); raw.fill(0); raw[11] = 1; }
    // 수집기가 지정한 여덟 입력 슬롯이다. SID1은 전체 순회가 방문하면 안 되는 관측점이다.
    for (let index = 0; index < sids.length; index++) { const sid = sids[index], raw = pool.physical(sid); put(raw, 0, 0x5034c8); raw[10] = sid === 10 ? 70 : 82; raw[11] = sid === 6 ? 6 : 4; raw[12] = (0xa5ff ^ pattern) & 255; raw[13] = ((0xa5ff ^ pattern) >>> 8) & 255; put(raw, 36, initialFrames[index]); }
    const hooks = { frames: (type) => { assert.equal(type, 82); return cycle ? codes : codes.slice(0, 8); }, notifySurface: () => { notified++; },
        refresh: (sid) => { const raw = pool.physical(sid); trace.push(sid + ':' + get(raw, 12, 2) + ':' + get(raw, 36)); } };
    return { pool, random, trace, hooks, notified: () => notified, editor: (overrides = {}) => new RawBridgeEditor(pool, () => 82, () => 5, random, { ...hooks, ...overrides }) };
}
// 50BYTE 기대값을 원문 관측 슬롯에만 반영한 전체 풀과 실제 전체 풀을 비교한다.
function compare(s, before, slots, trace, random) {
    const expected = before.slice();
    // fixture에 기록된 원시 슬롯 외 모든 BYTE도 초기값을 보존해야 한다.
    for (const item of slots.split(';')) { const [sid, hex] = item.split(':'), bytes = Buffer.from(hex, 'hex'); assert.equal(bytes.length, 50); expected.set(bytes, +sid * 50); }
    assert.deepEqual(s.pool.bytes(), expected); assert.equal(s.trace.join(';') || '-', trace || '-'); assert.equal(s.random.state, +random);
}

test('전체 다리 품질은 원본30관측의 전체 슬롯·표시 trace·난수·free 개수와 일치한다', () => {
    // mode/seed/WORD 입력만 실행하며 기대 슬롯/표시/난수는 독립 원본 출력이다.
    for (const [quality, seed, pattern, slots, trace, random] of fixture('editor-bridges-x86.tsv', '7e6fb85bf465a8f8f8347bb95aa8ff44a3edfd9e6a88f77267ebb4a95f3386b1', 30)) {
        const s = scene(+pattern, +seed), before = s.pool.bytes(), free = s.pool.freeCount; s.editor().setAll(+quality); compare(s, before, slots, trace, random); assert.equal(s.notified(), +quality <= 2 ? 6 : 0); assert.equal(s.pool.freeCount, free);
    }
});

test('개별 다리는 원본240관측의 비편집/예약/free/dead/TYPE·전체 풀·표시·난수가 같다', () => {
    // 원문 개별 입력은 free11도 직접 변경 가능하며 비편집은 SID 접근 전 반환한다.
    for (const [editor, quality, sid, seed, slots, trace, random] of fixture('editor-bridge-one-x86.tsv', '606401a4c4a5bc9e005e32fdb921e5625d91f5e848f32b4beff4460f9840aa8b', 240)) {
        const s = scene(0, +seed), raw = s.pool.physical(11); put(raw, 0, 0x5034c8); raw[10] = 82; raw[11] = 1; raw[12] = 255; raw[13] = 165;
        const before = s.pool.bytes(), free = s.pool.freeCount, type = s.pool.physical(+sid)[10]; s.editor().setOne(+editor, +sid, +quality); compare(s, before, slots, trace, random); assert.equal(s.notified(), +editor && type === 82 && +quality <= 2 ? 1 : 0); assert.equal(s.pool.freeCount, free);
    }
});

test('다리 순환은 원본120관측의20/40 우선·Cracked 부재 복구·전체 슬롯·난수가 같다', () => {
    // 입력 프레임/flags2/seed/WORD만 제공하고 원본 결과 전체를 비교한다.
    for (const [value, flags, seed, pattern, slots, trace, random] of fixture('editor-bridge-cycle-x86.tsv', '5f4cb1163036c40a984b0dc5d4f78d452669b194aa5fafb7bd5810dd91abafdf', 120)) {
        const s = scene(+pattern, +seed, true); put(s.pool.physical(5), 36, +value); const before = s.pool.bytes(); s.editor({ flags2: () => +flags }).cycle(5); compare(s, before, slots, trace, random);
    }
});

test('선택된 실패는 수명 쓰기를 남기고 비편집/미지원 품질은 미선택 장치를 요구하지 않는다', () => {
    const s = scene(), editor = new RawBridgeEditor(s.pool, () => 82, () => 5, s.random), before = s.pool.bytes();
    editor.setAll(0xffffffff); editor.setOne(0, 0xffffffff, 0); editor.setOne(1, 10, 0); editor.setOne(1, 5, 3); assert.deepEqual(s.pool.bytes(), before);
    assert.throws(() => editor.setOne(1, 0xffffffff, 0), /범위/); assert.throws(() => editor.setOne(1, 5, 0), /미연결/); assert.equal(get(s.pool.physical(5), 12, 2), 0xa5a7); assert.equal(get(s.pool.physical(5), 36), 0); assert.equal(s.random.state, 1);
});

test('순환은 flags2를 분기마다 읽고 프레임은 frames callback 전에 보관한다', () => {
    const s = scene(); let flags = 0, frames = 0;
    s.editor({ flags2: () => ++flags === 1 ? 4 : 0, frames: () => { frames++; return codes; } }).cycle(5); assert.equal(flags, 2); assert.equal(frames, 2); assert.equal(s.notified(), 1);
    const next = scene(); put(next.pool.physical(6), 36, 1); flags = frames = 0;
    next.editor({ flags2: () => { flags++; return 4; }, frames: () => { if (++frames === 1) put(next.pool.physical(6), 36, 2); return codes; } }).cycle(6);
    assert.equal(flags, 1); assert.equal(frames, 2); assert.equal(get(next.pool.physical(6), 36), 0);
});
