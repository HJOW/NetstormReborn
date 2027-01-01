// 두 판본 원본 관측 중 10.78의 모든 입력을 직접 읽어 반환·진단과 지도 불변을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { ChunkMap } from '../../webpj/www/assets/territory.js';
import { canPlaceIsland } from '../../webpj/www/editor/raw-island-placement.js';

// Native 수집기에 제공한 같은 합성 프레임 입력이다. 출력 기대값은 fixture에서만 읽는다.
function frameCodes(profile = 0) {
    const codes = [];
    // 원문 puzzlePiece의 A~P 방향별 variation0~10 입력을 만든다.
    for (let side = 65; side <= 80; side += 1) {
        // 빈 profile을 제외한 관측 입력의 모든 번호다.
        for (let number = 0; number < 11; number += 1) if (profile !== 2) codes.push({ side, variant: 80, number, flags: 0 });
    }
    if (profile === 1) codes.reverse(); if (profile !== 2) codes.push({ ...codes[0] }); return profile === 3 ? codes.filter((code) => code.side !== 71) : codes;
}
// 줄 끝만 정규화하고 원본 관측의 계보를 고정한다.
function fixture() {
    const text = fs.readFileSync(new URL('../../cpppj/tests/fixtures/island-placement-x86.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
    const hash = crypto.createHash('sha256').update(text).digest('hex'); assert.equal(hash, 'ce55460c6af7cfe37c790e55e63b43b1e9c28a58fec032eed14f0b9e8d772445'); return { rows: text.trimEnd().split('\n').filter((line) => !line.startsWith('#')).map((line) => line.split('\t')) };
}
// 실제 빈 지도/현재 bounds/TYPE의 작은 독립 입력이다.
function scene() { return { map: new ChunkMap(), frames: Array.from({ length: 188 }, () => []), piece: 107, state: { bounds: { left: 0, top: 0, right: 16, bottom: 16 }, owner: 1 }, record: Uint8Array.of(3, 1, 0, 0, 0, 0) }; }

test('섬 배치 판정은 원본10.78의 모든 입력과 반환·진단이 같고 지도·상태를 쓰지 않는다', () => {
    const source = fixture(); assert.equal(source.rows.length, 4896); let compared = 0;
    // CD 입력은 10.78 범위와 구별해 제외한다. 원문 실제64모양/네방향·경계·충돌·빈/누락 프레임을 모두 비교한다.
    for (const [edition, raw, result, expected] of source.rows) {
        if (edition !== 'originals') continue;
        const input = raw.split(',').map(Number), s = scene(), trace = [], labels = { InvalidBounds: 'B', MissingFrame: 'F', ChunkRange: 'R' };
        s.frames[107] = frameCodes(input[2]); Object.assign(s.state.bounds, { left: input[4] | 0, top: input[5] | 0, right: input[6] | 0, bottom: input[7] | 0 }); s.record.set([input[0], 1, input[1], 0x55, 0xaa, 0xbb]);
        // 점유 입력과 기존 record/ordinal의 sentinel을 Native와 같은 전체 지도에 공급한다.
        for (let x = 0; x < 16; x += 1) {
            // 한 점/전체 점유는 현재 패턴을 고려하지 않은 독립 입력이다.
            for (let y = 0; y < 16; y += 1) Object.assign(s.map.at(x, y), { island: input[3] === 2 || (input[3] === 1 && x === 1 && y === 1) ? 0 : 127, side: '.', record: new Uint8Array(6).fill(0xa5), ordinal: 0x12345678 });
        }
        const before = structuredClone(s.map.entries), state = structuredClone(s.state), record = s.record.slice();
        assert.equal(canPlaceIsland(s.map, s.frames, () => s.piece, s.state, s.record, (kind) => { assert.ok(labels[kind]); trace.push(labels[kind]); }), Boolean(+result), raw);
        assert.equal(trace.join(';') || '-', expected, raw); assert.deepEqual(s.map.entries, before); assert.deepEqual(s.state, state); assert.deepEqual(s.record, record); compared += 1;
    }
    assert.equal(compared, 2448);
});

test('현재 지도/경계와 진단 뒤 TYPE은 재조회하되 record 값 사본은 진입 때 고정한다', () => {
    const s = scene(); s.frames[107] = frameCodes();
    const check = (diagnostic = () => {}) => canPlaceIsland(s.map, s.frames, () => s.piece, s.state, s.record, diagnostic);
    assert.equal(check(), true); s.map.at(0, 0).island = 0; assert.equal(check(), false); s.map.at(0, 0).island = 127; s.state.bounds.right = 0; assert.equal(check(), false);
    s.state.bounds.left = -1; s.state.bounds.right = 16;
    assert.equal(check((kind) => { assert.equal(kind, 'InvalidBounds'); s.state.bounds.left = 0; s.record[2] = 0xff; s.piece = 108; s.frames[108] = frameCodes(); }), true);
    assert.equal(s.record[2], 0xff); assert.equal(s.piece, 108);
});

test('원문 왼쪽/위쪽 범위 진단 뒤의 실제 clamp 조회를 보존하고 오른쪽 거부는 먼저 끝난다', () => {
    const s = scene(), trace = []; s.frames[107] = frameCodes(); s.state.bounds.left = -2; s.state.bounds.top = -2;
    assert.equal(canPlaceIsland(s.map, s.frames, () => 107, s.state, s.record, (kind) => { trace.push(kind); }), true); assert.ok(trace.includes('ChunkRange'));
    s.state.bounds.right = -3; trace.length = 0;
    assert.equal(canPlaceIsland(s.map, s.frames, () => 107, s.state, s.record, (kind) => { trace.push(kind); }), false); assert.deepEqual(trace, []);
    assert.throws(() => canPlaceIsland(s.map, s.frames, () => 188, s.state, s.record, () => {}), /TYPE 범위/u); assert.throws(() => canPlaceIsland(s.map, s.frames, () => 107, s.state, s.record), /진단/u);
});
