// 생산 Deck 관측(판 1)의 형식·덤프·비교(의미 바이트 대 힙 잔여)와 Python 분리기의 짝을 검사한다.
// (2026-12-22 WB EL-9-75: 전체 Session 덤프에 없는 Deck을 같은 입력 재생에 넣는 관측 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { dumpCppProductionDeck, parseCppProductionDeck, compareCppProductionDeckObservations } from '../tools/cpp-production-deck.mjs';
import { RawProductionDeckStorage } from '../../webpj/www/core/raw-production-deck.js';

// 352바이트 블록을 만든다: 첫 항목 5바이트, 개수(+0x14c)와 가중합(+0x150).
function block({ count = 1, entry = [0x85, 1, 1, 0xff, 0], residue = 0 } = {}) {
    const bytes = new Uint8Array(352); bytes.set(entry, 0);
    for (let offset = 5; offset < 0x14a; offset += 1) bytes[offset] = residue; // 개수 밖 잔여 구간이다.
    const view = new DataView(bytes.buffer); view.setInt32(0x14c, count, true); view.setInt32(0x150, 1, true);
    return bytes;
}
// 저장소 대역에 블록을 토큰으로 등록한다.
function storageWith(blocks) {
    const map = new Map(blocks);
    return { has: (token) => map.has(token >>> 0), bytes: (token) => map.get(token >>> 0) };
}
// 같은 텍스트를 C++ 원문 대신 쓰는 클라이언트·앱 대역이다.
function sides(expectedBlocks, actualBlocks) {
    const text = dumpCppProductionDeck(storageWith(expectedBlocks));
    return { client: { productionDeck: { begin: { text } } }, app: { _clientPlayers: { productionDeckMemory: () => storageWith(actualBlocks) } } };
}

test('덤프는 토큰 순서의 블록을 쓰고 파서는 판·블록 수·352바이트를 검증한다', () => {
    const text = dumpCppProductionDeck(storageWith([[0x30000160, block()], [0x30000000, block({ count: 2 })]]));
    const rows = parseCppProductionDeck(text);
    assert.deepEqual(rows.map(row => row[1]), ['805306368', '805306720']); // 토큰 오름차순이다.
    assert.ok(text.startsWith('netstorm_production_deck\t1\nblocks\t2\n'));
    assert.throws(() => parseCppProductionDeck(text.replace('blocks\t2', 'blocks\t3')), /블록 행 수/u);
    assert.throws(() => parseCppProductionDeck(text.replace('netstorm_production_deck\t1', 'netstorm_production_deck\t2')), /판번호/u);
    assert.throws(() => parseCppProductionDeck(text.replace(/block\t805306368\t[0-9a-f]{704}/u, 'block\t805306368\t00')), /물리/u);
});

test('의미 있는 바이트 차이는 count로, 개수 밖 힙 잔여 차이는 residue로 따로 센다', () => {
    const same = sides([[0x30000000, block({ residue: 0x41 })]], [[0x30000000, block({ residue: 0 })]]);
    const equalLive = compareCppProductionDeckObservations(same.app, same.client, 'begin');
    assert.equal(equalLive.count, 0); assert.ok(equalLive.residue > 300); // 잔여만 다르면 의미 차이0이다.
    const liveDiff = sides([[0x30000000, block()]], [[0x30000000, block({ entry: [0x85, 1, 2, 0xff, 0] })]]);
    const different = compareCppProductionDeckObservations(liveDiff.app, liveDiff.client, 'begin');
    assert.equal(different.count, 1); assert.deepEqual(different.examples[0], { block: 0, offset: 2, expected: '01', actual: '02' });
    const countDiff = sides([[0x30000000, block({ count: 1 })]], [[0x30000000, block({ count: 2 })]]);
    assert.ok(compareCppProductionDeckObservations(countDiff.app, countDiff.client, 'begin').count > 0); // 개수 DWORD는 의미 바이트다.
});

test('블록 수·토큰 차이와 미관측 기록 처리', () => {
    const missing = sides([[0x30000000, block()], [0x30000160, block()]], [[0x30000000, block()]]);
    assert.ok(compareCppProductionDeckObservations(missing.app, missing.client, 'begin').count >= 1);
    const token = sides([[0x30000160, block()]], [[0x30000000, block()]]);
    assert.ok(compareCppProductionDeckObservations(token.app, token.client, 'begin').examples.some(item => item.field === 'token'));
    assert.equal(compareCppProductionDeckObservations({}, { productionDeck: null }, 'begin'), null); // 관측 없는 기록은 합성하지 않는다.
    assert.throws(() => compareCppProductionDeckObservations({}, { productionDeck: { begin: { text: 'x' } } }, 'late'), /시점/u);
});

test('실제 JS 저장소의 블록을 덤프하며 Python 분리기가 같은 형식을 읽는다', () => {
    const storage = new RawProductionDeckStorage(), players = new Uint8Array(9 * 180);
    storage.get(players, 0, (bytes) => bytes.fill(0x41));
    const text = dumpCppProductionDeck(storage);
    assert.equal(parseCppProductionDeck(text).length, 1);
    const python = "import sys;sys.path.insert(0,'tools');from cpp_production_deck_observation import split_production_deck_sidecar as s;t=sys.stdin.read();head,deck=s('PREFIX\\n'+t,True);print(head.strip(),deck==t)";
    assert.equal(execFileSync('python', ['-X', 'utf8', '-I', '-c', python.replace("'tools'", "'" + new URL('../tools', import.meta.url).pathname.slice(1) + "'")], { input: text, encoding: 'utf8' }).trim(), 'PREFIX True');
    assert.throws(() => execFileSync('python', ['-X', 'utf8', '-c', "import sys;sys.path.insert(0,'" + new URL('../tools', import.meta.url).pathname.slice(1) + "');from cpp_production_deck_observation import split_production_deck_sidecar as s;s('abc\\n',True)"], { stdio: 'pipe' }), /Command failed/u);
});
