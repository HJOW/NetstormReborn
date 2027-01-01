// 신호 NaN 입력의 비트 관측은 최적화 전에 동일 정책을 적용한다.
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { finishEditorWorld } from '../../webpj/www/editor/editor-world-finish.js';

// 원본 두 Pool의32비트 주소 식별자이며 실제 호스트 포인터가 아니다.
const BASES = [0x12001000, 0x12001000 + 16000];
// 실제 BYTE/DWORD와 전체 원문 물리의 독립 관측 장치다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
function put(bytes, offset, value, width = 4) { for (let byte = 0; byte < width; byte++) bytes[offset + byte] = value >>> (byte * 8); } // 지정 폭만 초기화한다.
function read(bytes, offset, width) { let result = 0; for (let byte = 0; byte < width; byte++) result |= bytes[offset + byte] << (byte * 8); return result >>> 0; } // 낮은 BYTE부터 읽는다.
function adler(bytes) { let a = 1, b = 0; for (let start = 0; start < bytes.length; start += 5552) { const end = Math.min(start + 5552, bytes.length); for (let index = start; index < end; index++) { a += bytes[index]; b += a; } a %= 65521; b %= 65521; } return ((b << 16) | a) >>> 0; } // zlib의 안전한 블록별 누적이다.

// 입력5개만 받는다. 기대 출력/trace의 주소·셀·분기를 실행 입력으로 제공하지 않는다.
function devices(input) {
    const [profile, x, y, neighbors] = input.slice(0, 4).map(Number), mutation = input[4];
    const d = { pool: 0, map: 0, spot: 0, capacity: profile === 5 ? 2 : 16, noIsland: profile === 4 ? 413 : 157, island: 94, board: 256, pools: [], maps: [], spots: [], form: null, pending: null, events: [] };
    for (let table = 0; table < 2; table++) { // 두 실제 Pool과 표 전체의 비변경 BYTE도 입력 패턴으로 구별한다.
        const pool = Uint8Array.from({ length: 32 * 50 }, (_, at) => at * 13 + 0xa5 + table * 7), map = Uint8Array.from({ length: 256 * 256 * 2 }, (_, at) => at % 2 ? 0xa5 : 0x1d + table), spot = new Uint8Array(256 * 256).fill(0xb3 + table);
        for (let sid = 0; sid < 32; sid++) { put(pool, sid * 50, 0x14000000); pool[sid * 50 + 10] = 85; pool[sid * 50 + 11] = sid < 16 ? 0 : 1; put(pool, sid * 50 + 14, x); put(pool, sid * 50 + 18, y); } // 좌표 비트를 float 연산으로 정규화하지 않는다.
        if (profile !== 0) { pool[110] = 157; if (profile === 2 || profile === 3) { pool[160] = 157; pool[210] = 157; pool[161] = 1; } if (profile === 2) pool[60] = 157; if (profile === 3) pool[810] = 157; }
        pool[260] = table ? 42 : 94; pool[310] = 42; pool[360] = 94; d.pools.push(pool); d.maps.push(map); d.spots.push(spot);
    }
    // 실제 set trap에서 얻은 쓰기 위치/폭을 다음 경계에서 관측한다. 기대 주소는 읽지 않는다.
    const flush = () => { const p = d.pending; if (!p) return; const bytes = p.bytes, offset = p.index * p.width; assert.deepEqual(bytes.subarray(0, offset), p.before.subarray(0, offset)); assert.deepEqual(bytes.subarray(offset + p.width), p.before.subarray(offset + p.width)); d.events.push(`${p.kind}:${p.table}:${p.index}:` + read(bytes, offset, p.width)); d.pending = null; };
    const table = (kind) => { flush(); const selected = kind === 'S' ? d.map : d.spot, bytes = (kind === 'S' ? d.maps : d.spots)[selected], width = kind === 'S' ? 2 : 1; return new Proxy(bytes, { get: (target, property) => Reflect.get(target, property, target), set: (target, property, value) => { const offset = Number(property); if (!d.pending) d.pending = { bytes, kind, table: selected, width, index: Math.floor(offset / width), before: bytes.slice() }; assert.equal(Math.floor(offset / width), d.pending.index); return Reflect.set(target, property, value, target); } }); };
    const record = (event) => { flush(); d.events.push(event); };
    // 실제 하위 경계가 바꾸는 현재 전역 또는 캡처 form만 수정한다.
    const mutate = (boundary) => {
        if (mutation === boundary + '-stop') throw { cause: boundary };
        if (mutation === boundary + '-pool1') d.pool = 1; if (mutation === boundary + '-map1') d.map = 1; if (mutation === boundary + '-spots1') d.spot = 1;
        if (mutation === boundary + '-island') d.island = 42; if (mutation === boundary + '-board0') d.board = 0;
        if (mutation === boundary + '-coordinate') { put(d.form.bytes, 14, 0); put(d.form.bytes, 18, 0x40300000); }
        if (mutation === boundary + '-cap3') d.capacity = 3; if (mutation === boundary + '-cap20') d.capacity = 20;
        if (mutation === boundary + '-next-free') d.pools[0][161] = 0;
    };
    d.hooks = {
        pool: () => ({ bytes: d.pools[d.pool], address: BASES[d.pool], capacity: d.capacity }), noIslandType: () => d.noIsland, islandType: () => d.island, boardSize: () => d.board, surfaces: () => table('S'), spots: () => table('P'),
        begin: (form, left, top, right, bottom) => { d.form = form; record(`B:${left}:${top}:${right}:${bottom}`); mutate('begin'); const values = neighbors === 0 ? [] : neighbors === 1 ? [5] : [6, 5, 7]; let index = 0, calls = 0; return { current: () => values[index] ?? 0, next: () => { record('N:' + values[index]); mutate('next' + (++calls)); index++; } }; },
        unpop: (form, flags) => { d.form = form; record('U:' + ((form.address - BASES[0]) | 0) + ':' + flags); mutate('unpop'); }, release: (sid) => { record('R:' + sid); mutate('release'); }, graph: (flags) => { record('G:' + flags); mutate('graph'); },
    };
    d.flush = flush; return d;
}

test('원본 v2 618행의 부분 중단46·전체 Pool/표 checksum·현재7값·모든 실제 효과가 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/editor-world-finish-v2-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 618); let stops = 0;
    for (const line of rows) { // 초기 입력만 제품에 공급하고 모든 기대 열은 실행 뒤 대조한다.
        const row = line.split('\t'), d = devices(row[1].split(',')); let completion = '1'; try { finishEditorWorld(d.hooks); d.flush(); } catch (error) { if (error.cause) completion = error.cause; else if (error instanceof RangeError) completion = 'surface-range'; else throw error; }
        if (completion !== '1') stops++; assert.equal(completion, row[2], row[1]); assert.equal([d.pool, d.map, d.spot, d.capacity, d.noIsland, d.island, d.board >>> 0].join(','), row[3], row[1]); assert.equal(d.pools.map(hex).join(':'), row[4], row[1]); assert.equal([...d.maps, ...d.spots].map(adler).join(','), row[5], row[1]); assert.equal(d.events.join(';'), row[6], row[1]);
    }
    assert.equal(stops, 46);
});

test('빈 Pool은 실제 Graph만 선택하고 Graph 누락은 성공으로 통과하지 않는다', () => {
    const hooks = { pool: () => ({ bytes: new Uint8Array(), address: BASES[0], capacity: 0 }), graph: (flags) => assert.equal(flags, 0) }; finishEditorWorld(hooks); delete hooks.graph; assert.throws(() => finishEditorWorld(hooks), /graph/u);
});

test('실제 가상/Release 경계에서 앞선 쓰기·변경된 기준/표·캡처 form/셀을 유지한다', () => {
    const raw = new Uint8Array(150), maps = [new Uint8Array(131072).fill(0xa5), new Uint8Array(131072).fill(0xa5)], spots = [new Uint8Array(65536).fill(0xa5), new Uint8Array(65536).fill(0xa5)], cell = 4 * 256 + 3, order = []; let base = BASES[0], map = 0, spot = 0;
    raw[110] = 157; put(raw, 114, 0x40700000); put(raw, 118, 0x40880000);
    finishEditorWorld({ pool: () => ({ bytes: raw, address: base, capacity: 3 }), noIslandType: () => 157, surfaces: () => maps[map], spots: () => spots[spot],
        begin: (form, ...bounds) => { assert.equal(form.bytes.buffer, raw.buffer); assert.equal(form.bytes.byteOffset, 100); assert.equal(form.address, BASES[0] + 100); assert.deepEqual(bounds, [3, 4, 3, 4]); order.push('begin'); return { current: () => 0 }; },
        unpop: (form, flags) => { assert.equal(form.bytes.buffer, raw.buffer); assert.equal(flags, 0); assert.equal(read(maps[0], cell * 2, 2), 2); assert.equal(spots[0][cell], 0xa5); assert.equal(spots[1][cell], 0xa5); order.push('unpop'); base += 50; map = 1; spot = 1; },
        release: (sid) => { assert.equal(sid, 1); assert.equal(spots[1][cell], 0); assert.equal(spots[0][cell], 0xa5); assert.equal(read(maps[0], cell * 2, 2), 2); assert.equal(read(maps[1], cell * 2, 2), 0xa5a5); order.push('release'); map = 0; },
        graph: (flags) => { assert.equal(flags, 0); assert.equal(read(maps[0], cell * 2, 2), 0); assert.equal(read(maps[1], cell * 2, 2), 0xa5a5); order.push('graph'); },
    });
    assert.deepEqual(order, ['begin', 'unpop', 'release', 'graph']);
});
