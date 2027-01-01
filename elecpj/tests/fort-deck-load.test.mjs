// 원본 Deck 읽기1020행의 현재 전역·고정stream·호출 순서와 별도 예외cleanup을 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { loadFortDeck, unwindFortDeckLoad } from '../../webpj/www/editor/raw-fort-deck-load.js';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';

// 현재 원시DWORD와 명시 초기입력만 다루는 검사 장치다.
const read = (bytes, offset) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(offset, true);
// 덱 검사에서 지정 위치에 DWORD를 쓰는 함수이다.
const put = (bytes, offset, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(offset, value, true);

// 입력 열에서 실제 외부응답·MemStream16BYTE·물리버퍼·변환표를 만들고 기대 열은 읽지 않는다.
function devices(description) {
    const fields = description.split(','), input = fields.slice(0, 11).map(Number), mutation = fields[11];
    const d = { input, slot: input[0] | 0, manager: input[1], selected: input[3], depth: input[10], full: input[4], conversion: input[9], trace: [], streams: [], buffers: [], tables: [], assertions: 0, appends: 0, stop: {} };
    for (let index = 0; index < 2; index++) { // 두 반환stream과 서로 다른 물리 입력을 원본 관측과 똑같이 준비한다.
        const stream = new Uint8Array(16), buffer = new Uint8Array(2048).fill(index ? 0xdd : 0xcc); [input[5] ? index + 1 : 0, input[7], input[6], 2048].forEach((value, field) => put(stream, field * 4, value));
        const types = input[8] === 2 ? [0, 1, 245, 246, 254, 255] : input[8] === 3 ? Array.from({ length: 255 }, (_, type) => type) : input[8] !== 1 ? [75] : [];
        for (const position of [0, 512]) { // 뒤pos512 입력은 같은 물리 버퍼에서 앞의 긴 입력과 겹칠 수 있다.
            buffer[position] = types.length;
            types.forEach((type, item) => buffer.set([type, (item * 19 + 7) & 255, (item * 37 + 128) & 255, (item * 53 + 255) & 255], position + 1 + item * 4));
        }
        d.streams.push(stream); d.buffers.push(buffer); d.tables.push(Uint8Array.from({ length: 255 }, (_, type) => type === 0 ? 9 : type === 1 ? 0 : type === 245 ? 5 : index ? type * 7 + 9 : type));
    }
    // 하위 callback의 명시 입력 변화만 수행하며 부모의 다음 분기를 대신하지 않는다.
    const mutate = (boundary) => {
        const dash = mutation.indexOf('-'); if (dash < 0) return; const trigger = mutation.slice(0, dash), action = mutation.slice(dash + 1); if (trigger !== boundary && trigger !== boundary.replace(/\d+$/u, '')) return;
        if (action === 'stop') throw d.stop;
        if (action.startsWith('manager')) d.manager = Number(action.slice(7));
        else if (action.startsWith('conversion')) d.conversion = Number(action.slice(10));
        else if (action.startsWith('depth')) d.depth = Number(action.slice(5));
        else if (action.startsWith('full')) d.full = Number(action.slice(4));
        else if (action === 'stream1') d.selected = 1;
        else if (action === 'dataB') put(d.streams[d.selected], 0, 2);
        else if (action.startsWith('pos')) put(d.streams[d.selected], 4, Number(action.slice(3)));
        else if (action.startsWith('end')) put(d.streams[d.selected], 8, Number(action.slice(3)));
        else throw new Error('미해석 Deck 읽기 검사 입력: ' + action);
    };
    d.globals = { get loadingDepth() { return d.depth; }, set loadingDepth(value) { d.depth = value; }, get fullDeck() { return d.full; }, get conversion() { return d.conversion; }, set conversion(value) { d.conversion = value; } };
    d.hooks = {
        // manager는 조회시점 현재값이며 고정this의slot을 확인한다.
        manager: (fixed) => { assert.equal(fixed, d.slot); return d.manager; },
        assertion: (line) => { d.trace.push('A:' + line); mutate('assert' + (++d.assertions)); },
        deck: (owner) => { d.trace.push(`G:${owner}:${input[2]}`); mutate('get'); return input[2]; },
        select: (manager, name, writable) => { assert.equal(name, 'Deck'); assert.equal(writable, 1); d.trace.push(`S:${manager}:Deck:1`); mutate('select'); return d.selected + 1; },
        // 현재selected가 바뀌어도 처음 반환token이 가리키는 같은 필드/버퍼를 빌린다.
        access: (token, operation) => { if (token < 1 || token > 2) throw new RangeError('검사stream 토큰'); operation(d.streams[token - 1], { buffer: (data) => { if (data < 1 || data > 2) throw new RangeError('검사data 토큰'); return d.buffers[data - 1]; } }); },
        clear: (token) => { d.trace.push('clear:' + token); mutate('clear'); }, open: (token, seed) => { d.trace.push(`open:${token}:${seed}`); mutate('open'); }, full: (token) => { d.trace.push('full:' + token); mutate('full'); },
        prepareTypeNames: (fixed) => { d.trace.push('P:' + fixed); mutate('prepare'); }, conversionBuffer: (token) => { if (token !== 11 && token !== 22) throw new RangeError('검사conversion 토큰'); return d.tables[token === 11 ? 0 : 1]; },
        append: (token, type, chance, power, remaining) => { d.trace.push(`E:${token}:${type}:${chance}:${power}:${remaining}`); mutate('append' + (++d.appends)); }, releaseConversion: (token) => { d.trace.push('X:' + token); mutate('free'); }, refresh: (owner) => { d.trace.push('R:' + owner); mutate('refresh'); },
        loadingDepthChanged: (value) => d.trace.push('L:' + value),
    };
    return d;
}

test('원본1020행의 전체 두stream·현재 전역·호출trace와 중단 뒤 별도cleanup이 같다', () => {
    const fixture = fs.readFileSync(new URL('../../cpppj/tests/fixtures/fort-deck-load-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(fixture.length, 1020); let stopped = 0;
    for (const line of fixture) { // 입력 열로만 실행하고 그 뒤 원본 출력/cleanup 열을 읽는다.
        const row = line.split('\t'), d = devices(row[1]); assert.equal(row.length, 7); let completed = true;
        try { loadFortDeck(d.slot, d.globals, d.hooks); } catch (error) { if (error !== d.stop) throw error; completed = false; stopped++; }
        assert.equal(completed, row[2] === '1', row[1]); assert.equal([d.manager, d.selected, d.depth, d.full, d.conversion].join(','), row[3], row[1]); assert.equal(d.streams.flatMap((bytes) => [0, 4, 8, 12].map((offset) => read(bytes, offset))).join(','), row[4], row[1]); assert.equal(d.trace.join(';'), row[5], row[1]);
        if (!completed) { d.trace.length = 0; unwindFortDeckLoad(d.globals, d.hooks); assert.equal(d.depth + ':' + d.trace.join(';'), row[6], row[1]); } else assert.equal(row[6], '-');
    }
    assert.ok(stopped > 0);
});

test('선택되지 않은 저장 경로는 요구하지 않고 실패 깊이·직접 읽기의 물리끝을 보존한다', () => {
    const d = devices('1,11,101,0,1,1,1,0,0,11,0,none');
    for (const name of ['access', 'prepareTypeNames', 'append', 'conversionBuffer', 'releaseConversion', 'refresh']) delete d.hooks[name]; // full경로에서 선택하지 않는 장치다.
    loadFortDeck(1, d.globals, d.hooks); assert.equal(d.depth, 0); assert.equal(d.conversion, 11); assert.equal(d.trace.join(';'), 'L:1;G:1:101;S:11:Deck:1;clear:101;open:101:0;full:101;L:0');
    d.trace.length = 0; delete d.hooks.open; assert.throws(() => loadFortDeck(1, d.globals, d.hooks), /open/u); assert.equal(d.depth, 1); assert.equal(d.trace.join(';'), 'L:1;G:1:101;S:11:Deck:1;clear:101'); unwindFortDeckLoad(d.globals, d.hooks); assert.equal(d.depth, 0);
    const physical = devices('1,11,101,0,0,1,1,0,0,11,0,none'); physical.hooks.prepareTypeNames = () => put(physical.streams[0], 4, 2048);
    assert.throws(() => loadFortDeck(1, physical.globals, physical.hooks), /물리범위/u); assert.equal(physical.depth, 1); assert.equal(read(physical.streams[0], 4), 2048);
});

test('같은 실제 Client fullDeck DWORD를 Open 뒤 읽고 상위값 사본으로 분기를 고정하지 않는다', () => {
    const game = new ClientGameplayGlobals(), d = devices('1,11,101,0,0,1,1,0,0,0,0,none'), full = game.fullDeck();
    const globals = { get loadingDepth() { return d.depth; }, set loadingDepth(value) { d.depth = value; }, get conversion() { return d.conversion; }, set conversion(value) { d.conversion = value; }, get fullDeck() { return full.value; } };
    for (const value of [0x80000000, 0xffffffff, 0]) { // 같은 부모/현재 상자에서 매번 Open 응답이 다음 분기를 바꾼다.
        d.trace.length = 0; d.appends = 0; put(d.streams[0], 4, 0); const open = d.hooks.open, hooks = { ...d.hooks, open(token, seed) { open(token, seed); full.value = value; } }; loadFortDeck(1, globals, hooks);
        assert.equal(full.value, value); assert.equal(d.full, 0); assert.equal(d.depth, 0); assert.equal(d.trace.includes('full:101'), value !== 0); assert.equal(d.appends, value ? 0 : 1);
    }
});
