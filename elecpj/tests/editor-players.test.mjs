// 원본666관측의 Player/handle 전체 물리와 현재 타입/기술 부모·직접 생성 순서를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { initializeEditorPlayers } from '../../webpj/www/editor/editor-players.js';
import { ClientPlayerRecords } from '../../webpj/www/core/client-player-records.js';
import { ClientSubscriberGlobals } from '../../webpj/www/core/client-subscriber-globals.js';

// 원시 CP1252/ASCII와 물리 DWORD의 독립 관측 장치다.
const text = (value) => Buffer.from(value + '\0', 'latin1');
// 바이트를 16진 문자열로 바꾸는 관측 도구이다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 지정 위치의 DWORD를 읽는 함수이다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);

// 기대 열을 사용하지 않고 초기 입력·명시 하위 효과만 구성한다.
function devices(description) {
    const fields = description.split(','), variant = +fields[1], language = +fields[2], flags = +fields[3], parentMode = +fields[4], mutation = fields[5];
    const d = { count: +fields[0], playerBase: 0, handleBase: 0, poolBase: 0, owner: 0, parentCalls: 0, creates: 0, finishCalls: 0, countReads: 0, recordCalls: 0, typeIndex: 0, capturedBase: 0, playerReads: 0, handleReads: 0, players: [], handles: [], types: [], trace: [] };
    for (let base = 0; base < 2; base++) { // 두 독립 표와 handle의 변경하지 않은 BYTE도 대조한다.
        d.players.push(Uint8Array.from({ length: 1620 }, (_, offset) => 0xa5 + offset * 13 + base * 7)); d.handles.push(Uint8Array.from({ length: 64 }, (_, offset) => 0xd0 + offset + base * 7));
        for (let owner = 0; owner < 9; owner++) put(d.players[base], owner * 180 + 0x50, (flags ^ (owner << 20) ^ (base << 28)) >>> 0); // owner별 상위 flags를 구별한다.
    }
    for (let number = 0; number < 32; number++) d.types.push(!variant ? { group: number % 5 === 4 ? 10 : number % 4, theme: number % 4 === 3 ? 5 : number % 4 } : variant === 1 ? { group: number % 2 ? 10 : number % 4, theme: number % 3 === 0 ? 5 : number % 4 } : { group: 10, theme: 0 }); // eligible 판단은 제품이 한다.
    const translations = (language === 0 ? ['Human Player', 'Player', 'Computer #%d'] : language === 1 ? ['', '', ''] : ['J\xf6ueur', 'Moi', 'Bot [%d]']).map(text);
    // 현재 주소 선택과 실제 레코드의 명시 변이만 담당한다.
    const mutate = (boundary) => {
        if (mutation === boundary + '-players1') d.playerBase = 1;
        else if (mutation === 'player-handle1' && boundary === 'player') d.handleBase = 1;
        else if (mutation === 'format2-flags' && boundary === 'format2') put(d.players[d.capturedBase], d.owner * 180 + 0x50, 0x5a5a01fc);
        else if (mutation === 'technology2-count3' && boundary === 'technology2') d.count = 3;
        else if (mutation === 'format2-count0' && boundary === 'format2' || mutation === 'record1-count0' && boundary === 'record1') d.count = 0;
        else if (['record1-count12', 'create1-count12'].includes(mutation) && boundary === mutation.split('-')[0]) d.count = 12;
        else if (mutation === 'record1-eligible' && boundary === 'record1') Object.assign(d.types[d.typeIndex], { group: 0, theme: 0 });
        else if (mutation === 'create1-pool1' && boundary === 'create1') d.poolBase = 1;
        else if (mutation === 'create1-parentrecord' && boundary === 'create1') put(d.players[d.playerBase], d.owner * 180 + 0x9c, 999);
        else if (mutation === boundary + '-stop') throw { cause: boundary };
    };
    d.hooks = {
        translate: (key) => { const index = ['Human Player', 'Player', 'Computer #%d'].indexOf(key), source = translations[index]; assert.ok(source); d.trace.push('T:' + index + ':' + hex(source.subarray(0, source.length - 1))); if (index === 2) d.capturedBase = d.playerBase; mutate(index === 0 ? 'human' : index === 1 ? 'player' : 'computer' + d.owner); return source; },
        players: () => { d.playerReads++; return d.players[d.playerBase]; }, handle: () => { d.handleReads++; return d.handles[d.handleBase]; },
        technology: (owner) => { d.owner = owner; d.parentCalls++; const parent = parentMode ? owner === 2 ? 0 : 500 + owner : 100 + owner; d.trace.push(`P:${owner}:${parent}`); put(d.players[d.playerBase], owner * 180 + 0x9c, parent); mutate('technology' + owner); return parent; },
        format: (capacity, source, number) => { const raw = source.subarray(0, source.indexOf(0)); d.trace.push(`M:${capacity}:${number}:` + hex(raw)); mutate('format' + d.owner); return text(Buffer.from(raw).toString('latin1').replace('%d', String(number)).slice(0, capacity - 1)); },
        typeCount: () => { d.countReads++; d.trace.push(`N:${d.owner}:${d.count}`); return d.count; }, typeAt: (index) => { d.typeIndex = index; const kind = d.types[index]; d.recordCalls++; d.trace.push(`R:${index}:${kind.group}:${kind.theme}`); mutate('record' + d.recordCalls); return kind; },
        createContained: (parent, type, argument, flags, attach, quality) => { d.creates++; d.trace.push(`C:${d.poolBase}:${parent}:${type}:${argument}:${flags}:${attach}:${quality}`); mutate('create' + d.creates); return 700 + d.creates; }, finish: () => { d.finishCalls++; d.trace.push('F'); mutate('finish'); },
    };
    return d;
}

test('원본666행의 전체 Player/handle·현재 값·효과 trace와 명시 중단40건이 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/editor-players-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 666); let stopped = 0;
    for (const line of rows) { // 입력 열만으로 실행한 뒤 기대 관측 열을 읽는다.
        const row = line.split('\t'), d = devices(row[1]); let completion = '1'; try { initializeEditorPlayers(d.hooks); } catch (error) { if (!error.cause) throw error; completion = error.cause; stopped++; }
        assert.equal(completion, row[2], row[1]); assert.equal([d.count, d.playerBase, d.handleBase, d.poolBase, d.parentCalls, d.creates, d.finishCalls, d.countReads].join(','), row[3], row[1]); assert.equal([...d.players, ...d.handles].map(hex).join(':'), row[4], row[1]); assert.equal(d.trace.join(';'), row[5], row[1]);
    }
    assert.equal(stopped, 40);
});

test('직접 생성은 반복 호출 때 중복 지급하며 제외 타입은 미연결 생성 장치를 요구하지 않는다', () => {
    const repeated = devices('1,0,0,4294967295,0,none'); initializeEditorPlayers(repeated.hooks); initializeEditorPlayers(repeated.hooks); assert.deepEqual([repeated.creates, repeated.parentCalls, repeated.finishCalls, repeated.playerReads, repeated.handleReads], [14, 14, 2, 16, 2]);
    const excluded = devices('16,2,0,0,0,none'); delete excluded.hooks.createContained; initializeEditorPlayers(excluded.hooks); assert.deepEqual([excluded.creates, excluded.parentCalls, excluded.finishCalls], [0, 7, 1]);
    const missing = devices('0,0,0,0,0,none'); delete missing.hooks.format; assert.throws(() => initializeEditorPlayers(missing.hooks), /format/u); assert.equal(missing.parentCalls, 1); assert.equal(get(missing.players[0], 2 * 180 + 0x2c), 2); assert.equal(missing.finishCalls, 0);
    const bytes = new Uint8Array(0xc2); assert.throws(() => initializeEditorPlayers({ translate: () => text('AB'), players: () => bytes }), /범위/u); assert.deepEqual([...bytes.subarray(0xc0)], [65, 66]);
});

test('같은 실제 ClientPlayerRecords/Subscriber handle을 수정하며 서식 예약30을 출력 길이로 자르지 않는다', () => {
    const records = new ClientPlayerRecords((length) => new Uint8Array(length).fill(0x7b)), subscribers = new ClientSubscriberGlobals(), calls = []; records.initialize(() => {}); const before = records.records(), handle = subscribers.handle();
    const hooks = { translate: (key) => text(key), players: () => records.records(), handle: () => subscribers.handle(), technology: (owner) => { put(records.records(), owner * 180 + 0x9c, owner + 100); return owner + 100; }, format: (reserve, pattern, number) => { assert.equal(reserve, 30); assert.equal(Buffer.from(pattern).toString('latin1'), 'Computer #%d\0'); return text('Z'.repeat(50) + number); }, typeCount: () => 2, typeAt: () => ({ group: 0, theme: 0 }), createContained: (parent, type) => { calls.push([parent, type]); put(records.records(), (parent - 100) * 180 + 0x9c, 999); return 0; }, finish: () => calls.push('finish') };
    initializeEditorPlayers(hooks); assert.equal(records.records(), before); assert.equal(subscribers.handle(), handle); assert.equal(Buffer.from(handle.subarray(0, 7)).toString(), 'Player\0'); assert.equal(Buffer.from(before.subarray(0xc0, 0xcd)).toString(), 'Human Player\0'); assert.equal(calls.length, 15); assert.equal(calls.at(-1), 'finish');
    for (let owner = 2; owner <= 8; owner++) { // 같은 물리와 반복 동안 고정한 기술 부모를 확인한다.
        assert.equal(get(before, owner * 180 + 0x2c), 0x5a5a5a5a); assert.equal(Buffer.from(before.subarray(owner * 180 + 12, owner * 180 + 64)).toString(), 'Z'.repeat(50) + (owner - 1) + '\0'); assert.equal(get(before, owner * 180 + 0x9c), 999); assert.deepEqual(calls.slice((owner - 2) * 2, (owner - 2) * 2 + 2), [[owner + 100, 0], [owner + 100, 1]]); // 긴 서식은 앞서 쓴+2c도 덮어쓰는 원문 복사다.
    }
});
