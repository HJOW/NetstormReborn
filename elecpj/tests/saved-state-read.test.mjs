// 원본 관측538개 전체 BYTE/trace와 물리 밖4개를 구별한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { readSavedState } from '../../webpj/www/editor/saved-state-read.js';
import { savedStateReadScene, savedHex, putSavedDword } from './saved-state-read-support.mjs';

// 변경하지 않은 최초 원본 관측의 개행만 정규화한다.
const fixture = fs.readFileSync(new URL('../../cpppj/tests/fixtures/saved-state-read-x86.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
test('원본538관측의 모든 전역/두 Player/stack/trace·선택중단과24회 예외 반납이 같다', () => {
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'), 'f08cdcc2b456c2a835dcd7aca7f8afb0ddace2ed70bdb7be2bdb4008b83b85a2'); let compared = 0, stops = 0, faults = 0, cleanup = 0;
    for (const line of fixture.split('\n')) { // 입력만 실행한 뒤 원본 출력9열과 비교한다.
        if (!line || line.startsWith('#')) continue; const row = line.split('\t'); assert.equal(row.length, 9); if (row[2] === 'fault') { faults++; continue; }
        const s = savedStateReadScene(row[1]); let normal = true, result;
        try { result = readSavedState(s.scratch, s.globals, s.hooks); } catch (error) { assert.equal(error, 'saved-stop', row[1]); normal = false; stops++; }
        assert.equal(normal, row[2] === 'normal', row[1]); if (normal) assert.equal(result >>> 0, +row[3], row[1]); assert.equal(s.state(), row[4], row[1]); assert.equal(s.pending(), row[5], row[1]); assert.equal(s.raw(), row[6], row[1]); assert.equal(savedHex(s.scratch), row[7], row[1]); assert.equal(s.trace.join(';'), row[8], row[1]); compared++; cleanup += +s.state().split(',')[7];
    }
    assert.deepEqual([compared, stops, faults, cleanup], [538, 32, 4, 24]);
});
test('부재는 미선택 장치를 요구하지 않고 선택된 누락은 같은 파일을 한 번 반납한다', () => {
    const absent = savedStateReadScene('0,0,2,0,1,976,0,none'); assert.equal(readSavedState(null, {}, { path: absent.hooks.path, exists: absent.hooks.exists }), 0);
    for (const [name, reads] of [['read', 0], ['pending', 2], ['initializeCore', 5], ['metadata', 12]]) { // 선택 위치까지의 실제 부분 읽기와 close만 검사한다.
        const s = savedStateReadScene('1,0,2,0,1,976,0,none'); delete s.hooks[name]; assert.throws(() => readSavedState(s.scratch, s.globals, s.hooks), /선택 장치 미연결/u); assert.equal(s.calls.open, 1); assert.equal(s.calls.close, 1); assert.equal(s.calls.read ?? 0, reads);
    }
});
test('물리 밖 Player/NUL 실패는 앞선 pending/부분 읽기와 파일 반납을 보존한다', () => {
    const invalid = savedStateReadScene('1,0,2,0,1,976,1,none'); putSavedDword(invalid.data, 272, 9); assert.throws(() => readSavedState(invalid.scratch, invalid.globals, invalid.hooks), RangeError); assert.equal(invalid.pending(), Buffer.from('SavedBattle').toString('hex')); assert.equal(invalid.calls.close, 1); assert.equal(invalid.calls.metadata, undefined); assert.equal(invalid.state().split(',')[6], '358');
    const missing = savedStateReadScene('1,0,2,0,1,976,0,none'); missing.data.fill(65, 4, 260); assert.throws(() => readSavedState(missing.scratch, missing.globals, missing.hooks), RangeError); assert.equal(missing.pending(), Buffer.from('BeforeSaved').toString('hex')); assert.equal(missing.calls.close, 1);
});
test('Buffer scratch에서도 metadata의 Core10 값 인자는 원문 지역 변경과 별도 사본이다', () => {
    const s = savedStateReadScene('1,0,2,0,1,976,0,none', true), metadata = s.hooks.metadata; s.hooks.metadata = (owner, subscriber, core) => { const before = Uint8Array.from(core); s.scratch.fill(0xff, 0x24, 0x2e); assert.deepEqual(core, before); metadata(owner, subscriber, core); }; assert.equal(readSavedState(s.scratch, s.globals, s.hooks), 1);
});
