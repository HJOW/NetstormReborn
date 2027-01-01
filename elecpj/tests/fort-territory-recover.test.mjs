// 같은 원본974행의 공유writer·편집회복을 전체주변메모리/현재owner/효과순서와 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { recoverFortTerritory, recoverSessionFortTerritory } from '../../webpj/www/editor/fort-territory-recover.js';
import { writeFortTerritoryRecords } from '../../webpj/www/core/raw-fort-territory-write.js';
import { writeMemStream, MEM_STREAM_ASSERTION } from '../../webpj/www/core/raw-mem-stream.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';

// 관측기의 원시주소토큰은 호스트주소로 해석하지 않는다.
const MANAGERS = [0, 0x12001000, 0x12002000], STREAMS = [0x12003000, 0x12003020, 0x12003040], BUFFERS = [0x12004000, 0x12004200, 0x12004400];
// 전체원시와 현재DWORD만 관측하는 검사장치다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 지정 위치의 DWORD를 읽는 함수이다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 명시callback 중단과0주소 접근을 원본관측 원인으로 구별한다.
class RecoveryStop extends Error {
    // 원본이 도달한 중단 경계다.
    code;
    // 기대값을 읽지 않고 도달한 실제 원인만 보관한다.
    constructor(code) { super(code); this.code = code; }
}
// 원본에도 공급한 초기20기록패턴이며 회복결과는 계산하지 않는다.
function recordsFor(slot, pattern) {
    const bytes = Uint8Array.from({ length: 120 }, (_, index) => index * 13 + 7 + slot * 11);
    for (let index = 0; index < 20; index++) { // flags 이외의 다섯BYTE는 보존한다.
        const offset = index * 6 + 1; bytes[offset] &= 0xfb;
        if (pattern === 4) bytes[offset] = 255; else if (pattern === 1 || pattern === 2 && index % 2 === 0 || pattern === 3 && index === 19) bytes[offset] |= 4;
    }
    return bytes;
}

// 입력10칸만으로 원시메모리·현재값·명시하위응답을 구성한다. 기대열은 검사본문에서만 읽는다.
function devices(description) {
    const f = description.split(','), n = f.slice(1, 9).map(Number), d = { kind: f[0], owner: n[0], fixed: n[0], other: (n[0] + 1) % 9, mutation: f[9], nullInput: n[7], calls: new Uint32Array(6), trace: [], sources: [], states: [], local: null, snapshot: new Uint8Array(120).fill(0xcd), output: 0, returned: 0, stateNull: false };
    d.headers = Uint8Array.from({ length: 180 }, (_, index) => 0x70 + index);
    for (let slot = 0; slot < 9; slot++) { // 각owner의 독립기록·State·헤더 주변BYTE를 구성한다.
        put(d.headers, slot * 20, 0); d.sources.push(recordsFor(slot, n[2])); const state = Uint8Array.from({ length: 28 }, (_, index) => 0x80 + slot + index * 7); state[0] = n[3]; d.states.push(state);
    }
    put(d.headers, d.other * 20, MANAGERS[2]); put(d.headers, d.owner * 20, MANAGERS[n[1] / 11]);
    d.managers = Array.from({ length: 2 }, (_, index) => { const bytes = Uint8Array.from({ length: 16 }, (_, at) => 0x50 + (index + 1) * 11 + at); put(bytes, 8, STREAMS[index]); return bytes; });
    d.streams = Array.from({ length: 3 }, (_, index) => { const bytes = new Uint8Array(16); [BUFFERS[index], n[4], n[5], n[6]].forEach((value, field) => put(bytes, field * 4, value)); return bytes; });
    d.buffers = Array.from({ length: 3 }, (_, index) => Uint8Array.from({ length: 256 }, (_, at) => 0xb0 + index * 7 + at)); d.input = recordsFor(d.owner, n[2]);
    // 미등록원시주소는 정상0이나 기본버퍼로 대체하지 않는다.
    const indexOf = (tokens, token) => { const index = tokens.indexOf(token); if (index < 0) throw new RangeError('회복관측 토큰범위'); return index; };
    // 지역수명안에서만 마지막메모리를 독립소유배열에 보관한다.
    const snapshot = () => { if (d.kind === 'recover' && d.local) d.snapshot.set(d.local); };
    // 중단직전의 현재지역메모리를 기록한다.
    const stop = (code) => { snapshot(); throw new RecoveryStop(code); };
    // 지정한 외부응답에서만 현재owner/manager/지역BYTE/State를 바꾼다.
    const mutate = (boundary) => {
        const mutation = d.mutation;
        if (mutation === boundary + '-owner') d.owner = d.other;
        else if (mutation === boundary + '-manager22') put(d.headers, (['create', 'assert521', 'assert522'].includes(boundary) ? d.fixed : d.owner) * 20, MANAGERS[2]);
        else if (mutation === 'create-current2' && boundary === 'create') { const manager = indexOf(MANAGERS, get(d.headers, d.fixed * 20)); if (manager) put(d.managers[manager - 1], 8, STREAMS[2]); }
        else if (mutation === 'log1-byte1-80' && boundary === 'log1') d.local[1] = 128;
        else if (mutation === 'log1-byte1-255' && boundary === 'log1' || mutation === 'write-byte1-255' && boundary === 'write') d.local[1] = 255;
        else if (mutation === 'log1-byte7-0' && boundary === 'log1') d.local[7] = 0;
        else if (mutation === 'state-returnother' && boundary === 'state') d.returned = d.other;
        else if (mutation === 'state-byte0-255' && boundary === 'state') d.states[d.returned][0] = 255;
        else if (mutation === 'state-zero' && boundary === 'state') d.stateNull = true;
        else if (mutation === 'assert36-data1' && boundary === 'assert36') put(d.streams[d.output], 0, BUFFERS[1]);
        else if (mutation === 'assert36-pos7' && boundary === 'assert36') put(d.streams[d.output], 4, 7);
        else if (mutation === boundary + '-stop' || mutation === 'read-partial-stop' && boundary === 'read') stop(boundary);
    };
    // 원본진단은 현재응답효과를 적용한 뒤 같은 실제쓰기몸체로 복귀한다.
    const assertion = (line) => { d.calls[5]++; d.trace.push('A:' + line); mutate('assert' + line); };
    const writer = {
        manager: (slot) => { const value = get(d.headers, slot * 20); d.trace.push(`M:${slot}:${indexOf(MANAGERS, value) * 11}`); return value; }, assertion,
        create: (token, name) => { assert.equal(name, 'Territory'); d.calls[2]++; d.trace.push(`K:${indexOf(MANAGERS, token) * 11}:Territory`); mutate('create'); },
        current: (token) => { const manager = indexOf(MANAGERS, token); if (!manager) stop('manager0'); const stream = get(d.managers[manager - 1], 8); d.trace.push(`C:${manager * 11}:${indexOf(STREAMS, stream)}`); return stream; },
        // 일반MemStream쓰기도 실제 공유제품몸체를 사용한다.
        write: (token, records, length) => { assert.equal(length, 120); d.output = indexOf(STREAMS, token); d.calls[3]++; d.trace.push(`W:${d.output}:120:${records ? hex(records) : 'null'}`); mutate('write'); try { writeMemStream(d.streams[d.output], records ?? new Uint8Array(0), length, { buffer: (data) => d.buffers[indexOf(BUFFERS, data)], assertion: (kind) => { assert.equal(kind, MEM_STREAM_ASSERTION.writeCapacity); assertion(36); } }); } catch (error) { if (error instanceof RangeError && !records) stop('source0'); throw error; } },
    };
    // writer의고정this는 현재owner를 읽은 부모 인자로만 갱신한다.
    const write = (slot, records) => { d.fixed = slot; d.trace.push('F:' + slot); writeFortTerritoryRecords(slot, records, writer); };
    d.hooks = {
        owner: () => d.owner,
        read: (slot, records) => { d.local = records; d.calls[0]++; d.trace.push(`R:${slot}:${hex(records)}`); records.set(d.sources[slot].subarray(0, d.mutation === 'read-partial-stop' ? 37 : 120)); mutate('read'); },
        log: (level, message) => { assert.equal(level, 29); assert.equal(message, 'Territory recovered from Battle!\n'); d.calls[1]++; d.trace.push('L:29:' + hex(Buffer.from(message))); mutate('log' + d.calls[1]); }, write,
        state: (slot) => { d.returned = slot; d.calls[4]++; d.trace.push('S:' + slot); mutate('state'); snapshot(); return d.stateNull ? new Uint8Array(0) : d.states[d.returned]; },
    };
    // 관측원인을 제품반환 뒤에만 읽어 정상/명시중단과 전체raw를 직렬화한다.
    d.run = () => { if (d.kind === 'write') { d.local = d.input; write(d.owner, d.nullInput ? null : d.input); } else { assert.equal(d.kind, 'recover'); try { recoverFortTerritory(d.hooks); } catch (error) { if (error instanceof RangeError && d.stateNull) throw new RecoveryStop('state0'); throw error; } } };
    d.raw = () => [hex(d.headers), ...d.managers.map(hex), ...d.streams.map(hex), ...d.buffers.map(hex), d.states.map(hex).join(''), hex(d.input), d.kind === 'recover' ? hex(d.snapshot) : '-'].join(':');
    return d;
}

test('원본974행의 현재owner·전체주변메모리·순서와 명시중단510건이 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/fort-territory-recover-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 974); let stopped = 0;
    for (const line of rows) { // 입력으로만실행하고 기대출력4열은실행후대조한다.
        const row = line.split('\t'), d = devices(row[1]); let completion = '1'; try { d.run(); } catch (error) { if (!(error instanceof RecoveryStop)) throw error; completion = error.code; stopped++; }
        assert.deepEqual([completion, [d.owner, ...d.calls].join(','), d.raw(), d.trace.join(';')], row.slice(2), row[1]);
    }
    assert.equal(stopped, 510);
});

test('선택되지않은로그는요구하지않고 State누락/물리끝실패는앞선실제쓰기를유지한다', () => {
    const state = Uint8Array.of(255, 17, 33); let owners = 0, writes = 0;
    const hooks = { owner: () => { owners++; return 8; }, read: (slot, bytes) => { assert.equal(slot, 8); assert.deepEqual(bytes, new Uint8Array(120)); }, write: (slot, bytes) => { writes++; assert.equal(slot, 8); assert.equal(bytes.length, 120); }, state: () => state };
    recoverFortTerritory(hooks); assert.equal(owners, 3); assert.equal(writes, 1); assert.deepEqual(state, Uint8Array.of(251, 17, 33));
    delete hooks.state; assert.throws(() => recoverFortTerritory(hooks), /state/u); assert.equal(writes, 2); hooks.state = () => new Uint8Array(0); assert.throws(() => recoverFortTerritory(hooks), /첫BYTE/u); assert.equal(writes, 3);
});

test('실제 Session Runtime의읽기·현재owner의Template쓰기·같은State를연결하고반납뒤읽기를거부한다', () => {
    const logs = [], o = campaignOwners({ templateStateBytes: (bytes) => bytes.fill(0xa5), player: { log: (level, message) => { logs.push([level, message]); o.playerState.templateOwner = 2; } } }), fort = () => ({ sections: Array.from({ length: 35 }, () => new Uint8Array(0)) });
    try {
        o.connectWorldInstall(fort()); o.templateStorage.install(2, fort(), 'second.fort'); const first = recordsFor(1, 3), second = recordsFor(2, 0); o.writeTerritory(1, first); o.writeTerritory(2, second); const state1 = o.templateState.get(1), state2 = o.templateState.get(2); state1[0] = state2[0] = 255; const neighbor = state2.slice(1), expected = first.slice(); expected[115] &= 0xfb; o.playerState.templateOwner = 1;
        const pool = o.core.pool.bytes(), seed = o.random.state; recoverSessionFortTerritory(o);
        assert.equal(logs.length, 1); assert.equal(o.playerState.templateOwner, 2); assert.deepEqual(o.templateStorage.selectTerritory(1).bytes, first); assert.deepEqual(o.templateStorage.selectTerritory(2).bytes, expected);
        const current1 = o.templateState.get(1), current2 = o.templateState.get(2); // 쓰기/선택이 끝난 현재State를 다시 빌리며 앞선 span을 장기주소로 가정하지 않는다.
        assert.equal(current1[0], 255); assert.equal(current2[0], 251); assert.deepEqual(current2.subarray(1), neighbor); assert.deepEqual(o.core.pool.bytes(), pool); assert.equal(o.random.state, seed); assert.equal(o.loaded, false);
    } finally { o.dispose(); }
    assert.throws(() => recoverSessionFortTerritory(o), /반납/u);
});
