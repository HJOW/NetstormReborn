// 독립 원본 PE의 덱860·명령230관측을 실제352BYTE·공유 난수·현재 전역과 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { appendRestoredDeckEntry, getFullDeckCommand, loadFullDeck, openRestoredDeck } from '../../webpj/www/editor/raw-deck-restore.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { RawProductionDeckStorage } from '../../webpj/www/core/raw-production-deck.js';

// 기대값 계산 없이 현재 원시 메모리만 읽고 쓰는 검사 장치다.
const read = (bytes, offset) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(offset, true);
// 덱 검사에서 지정 위치에 DWORD를 쓰는 함수이다.
const put = (bytes, offset, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(offset, value, true);
// 바이트를 16진 문자열로 바꾸는 함수이다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 기존 고정 fixture의 입력·기대 관측 열을 그대로 읽는다.
const rows = (name) => fs.readFileSync(new URL('../../cpppj/tests/fixtures/' + name, import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')).map((line) => line.split('\t'));

// 원본 관측기에 공급했던 입력 패턴이며 실행 결과를 만들지 않는다.
function initial(count) {
    const deck = new Uint8Array(352).fill(0xa7), types = [0, 71, 158, 255], powers = [255, 0, 1, 128, 127];
    for (let index = 0; index < 66; index++) { // 항목·사용하지 않은 꼬리도 전체 메모리 대조에 포함한다.
        deck.set([types[index % 4], index % 7 + 1, powers[index % 5], 37, index], index * 5);
    }
    [count, 0x12345678, 0x23456789, 0x3456789a, 0x456789ab].forEach((value, index) => put(deck, 332 + index * 4, value));
    return deck;
}

// 입력 열의 명시 callback 변이·중단만 구성한다. 원본 기대 열은 참조하지 않는다.
function devices(description) {
    const fields = description.split(','), input = fields.slice(0, 12).map((value) => Number(value) >>> 0), mutation = fields[12];
    const d = { input, deck: initial(input[7]), random: new GameRandom(input[1]), typeCount: input[8] | 0, nugget: input[10], geyser: input[11], types: [], trace: [], assertions: 0, calls: 0, currentType: 0, stop: {} };
    for (let index = 0; index < 260; index++) d.types.push({ group: input[9] === 1 && index % 2 === 0 ? 9 : 10, flags2: input[9] === 2 ? 256 : 0 }); // 고정 원시 TYPE 입력이다.
    // 원본 관측의 지정된 하위 응답 위치에서만 현재 입력을 바꾼다.
    const mutate = (boundary) => {
        const separator = mutation.indexOf('-'); if (separator < 0 || mutation.slice(0, separator) !== boundary) return; const action = mutation.slice(separator + 1);
        if (action === 'stop') throw d.stop;
        if (action.startsWith('count')) { const value = Number(action.slice(5)) >>> 0; if (boundary.startsWith('type')) d.typeCount = value | 0; else put(d.deck, 332, value); }
        else if (action.startsWith('sum')) put(d.deck, 336, Number(action.slice(3)));
        else if (action === 'power0') d.deck[2] = 0;
        else if (action === 'chance0') d.deck[1] = 0;
        else if (action === 'group9') d.types[d.currentType].group = 9;
        else if (action === 'flags256') d.types[d.currentType].flags2 = 256;
        else if (action === 'excluded0') d.nugget = 0;
        else if (action === 'random0') d.random.setState(0);
        else throw new Error('검사 입력의 미해석 효과: ' + action);
    };
    d.globals = { get typeCount() { return d.typeCount; }, get nuggetType() { return d.nugget; }, get geyserType() { return d.geyser; } };
    d.hooks = {
        // 진단의 현재 count/집계 변경은 실제 deck에 직접 쓴다.
        assertion: (line) => { d.trace.push('A:' + line); mutate('assert' + (++d.assertions)); },
        // 동일 TYPE의 두 조회도 별도로 관측하며 count/type/RNG 변이를 실행한다.
        type: (index) => { if (index >= d.types.length) throw new RangeError('검사 TYPE 물리범위'); d.currentType = index; d.trace.push('T:' + index); mutate('type' + (++d.calls)); return d.types[index]; },
    };
    return d;
}

test('원본 덱 복원860행의 전체352BYTE·난수·현재 전역·진단/TYPE 순서가 같다', () => {
    const fixture = rows('deck-restore-x86.tsv'); assert.equal(fixture.length, 860); let stopped = 0;
    for (const row of fixture) { // 실행은 입력 열만 사용하고 완료 뒤 원본 출력 열을 대조한다.
        assert.equal(row.length, 6); const d = devices(row[1]), n = d.input; let completed = true;
        try { if (n[0] === 0) openRestoredDeck(d.deck, d.random, n[2]); else if (n[0] === 1) appendRestoredDeckEntry(d.deck, n[3], n[4], n[5], n[6], d.hooks); else { assert.equal(n[0], 2); loadFullDeck(d.deck, d.random, d.globals, d.hooks); } }
        catch (error) { if (error !== d.stop) throw error; completed = false; stopped++; }
        assert.equal(completed, row[2] === '1', row[1]); assert.equal([d.random.state, d.typeCount >>> 0, d.nugget, d.geyser].join(','), row[3], row[1]); assert.equal(hex(d.deck), row[4], row[1]); assert.equal(d.trace.join(';') || '-', row[5], row[1]);
    }
    assert.ok(stopped > 0);
});

test('원본 전체 덱 명령230행의 현재owner·모드/dirty 부분쓰기·난수·전체메모리가 같다', () => {
    const fixture = rows('full-deck-command-x86.tsv'); assert.equal(fixture.length, 230); let stopped = 0;
    for (const row of fixture) { // 기대 전역과 CPU store 부가 관측은 실행 장치로 사용하지 않는다.
        assert.equal(row.length, 8); const fields = row[1].split(','), n = fields.slice(0, 6).map((value) => Number(value) >>> 0), mutation = fields[6], deck = initial(4), random = new GameRandom(n[0]);
        const full = { value: n[2] }, owner = { value: n[1] }, dirty = { value: n[3] }, stop = {}, trace = []; let count = n[4] | 0, calls = 0, gets = 0, completed = true;
        const globals = { get typeCount() { return count; }, nuggetType: 2, geyserType: 4 };
        const hooks = {
            // 정상 부모 입력은 진단 없이 처리되어야 한다.
            assertion: () => assert.fail('전체 덱 명령의 예상 밖 진단'),
            // 첫 TYPE 응답만 명시 변이를 실행한다.
            type: (index) => { trace.push('T:' + index); if (++calls === 1) { if (mutation === 'type1-stop') throw stop; if (mutation === 'type1-full0') full.value = 0; if (mutation === 'type1-count0') count = 0; } return { group: n[5] !== 1 || index % 2 ? 10 : 9, flags2: n[5] === 2 ? 256 : 0 }; },
        };
        // 현재 owner를 전달한 뒤 callback이 바꾼 전역을 덱 본문이 덮어쓰지 않는지 확인한다.
        const select = (selected) => { gets++; assert.equal(selected, n[1]); assert.equal(full.value, 1); assert.equal(dirty.value, n[3]); if (mutation === 'deck1-stop') throw stop; if (mutation === 'deck1-full0') full.value = 0; if (mutation === 'deck1-owner8') owner.value = 8; if (mutation === 'deck1-dirty1234') dirty.value = 1234; return deck; };
        try { getFullDeckCommand(full, owner, dirty, select, random, globals, hooks); } catch (error) { if (error !== stop) throw error; completed = false; stopped++; }
        assert.equal(completed, row[2] === '1', row[1]); assert.equal(gets, 1); assert.equal([full.value, owner.value, dirty.value, random.state, count >>> 0].join(','), row[3], row[1]); assert.equal(hex(deck), row[4], row[1]); assert.equal(trace.join(';') || '-', row[5], row[1]); assert.ok(row[6].startsWith('F:1;G:')); assert.ok(Number(row[7]) > 0);
    }
    assert.equal(stopped, 4);
});

test('같은 실제 덱 저장소·난수와 선택장치 누락·메타데이터 겹침·물리범위를 보존한다', () => {
    const storage = new RawProductionDeckStorage(), players = new Uint8Array(1620), deckToken = storage.get(players, 1, (bytes) => bytes.fill(0xa7)), deck = storage.bytes(deckToken), random = new GameRandom(1), before = random.state;
    openRestoredDeck(deck, random, 123); assert.equal(random.state, before); assert.equal(read(deck, 344), 123); assert.ok(read(deck, 348) & 1);
    openRestoredDeck(deck, random, 0); assert.notEqual(random.state, before); assert.equal(storage.bytes(deckToken), deck);
    appendRestoredDeckEntry(deck, 75, 7, 0xffffff80, 255); assert.equal(read(deck, 332), 1); assert.equal(deck[2], 128);
    assert.throws(() => appendRestoredDeckEntry(deck, 256, 7, 1, 255), /assertion/u); assert.equal(deck[5], 0); assert.equal(read(deck, 332), 1);
    put(deck, 332, 70); assert.throws(() => appendRestoredDeckEntry(deck, 256, 7, 1, 255, { assertion() { /* 원본 진단 뒤 계속하는 명시 검사 장치다. */ } }), /물리범위/u);
    put(deck, 332, 9); loadFullDeck(deck, random, { typeCount: 0 }); assert.deepEqual([read(deck, 332), read(deck, 336), read(deck, 340)], [0, 0, 0]);
    const full = { value: 9 }, owner = { value: 8 }, dirty = { value: 77 }, saved = deck.slice(), seed = random.state;
    assert.throws(() => getFullDeckCommand(full, owner, dirty, null, random, { typeCount: 0 }), /deck/u); assert.deepEqual([full.value, owner.value, dirty.value, random.state], [1, 8, 77, seed]); assert.deepEqual(deck, saved);
    assert.throws(() => openRestoredDeck(new Uint8Array(351), random, 1), /352BYTE/u);
    storage.release(deckToken);
});
