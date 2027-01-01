// 두 원본 x87 정밀도의390관측과 부모 반환/전체 trace/부분 pending을 비교한다.
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { checkStartupState } from '../../webpj/www/editor/startup-state-check.js';

// 원문 BYTE와 double 메모리 관측이며 분 계산이나 분기를 복제하지 않는다.
const hex = (text) => Buffer.from(text, 'latin1').toString('hex');
// double 값의 메모리 8바이트를 16진 문자열로 바꾼다.
const doubleHex = (value) => { const bytes = Buffer.alloc(8); bytes.writeDoubleLE(value); return bytes.toString('hex'); };
// CPP 시험의 시작 상태 검사 관측 파일을 줄바꿈을 통일해 읽는다.
const fixture = fs.readFileSync(new URL('../../cpppj/tests/fixtures/startup-state-check-x86.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
// 관측 파일에서 주석과 빈 줄을 빼고 탭으로 나눈 행 목록이다.
const rows = fixture.split('\n').filter((line) => line && !line.startsWith('#')).map((line) => line.split('\t'));

test('원본390관측의 두 x87 정밀도/float32 경과분·선택중단·전체 trace/현재 pending이 일치한다', () => {
    assert.equal(rows.length, 390); assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'), '3c1f3cd6718c3db2f8a0eea3d8c9a560b68e21d6f5362f95100290d9856768ea');
    for (const row of rows) { // 입력4값만으로 실행한 뒤 원본 출력 열과 대조한다.
        const [option, saved, time, mutation] = row[1].split(','), now = Buffer.from(time, 'hex').readDoubleLE(), trace = []; let pending = 'BeforeSavedState', translations = 0, formats = 0, completion = 'return', result;
        const emit = (boundary, value, count = 1) => { trace.push(value); if (mutation === 'saved-pending' && boundary === 'saved') pending = 'RestoredPending'; if (mutation === boundary + '-stop') throw boundary; if (count === 2 && mutation === boundary + '2-stop') throw boundary + '2'; }; // 외부 장치 효과와 명시 중단만 적용한다.
        const hooks = {
            configInt: (key) => { assert.equal(key, 'startupStateCheck'); emit('startup-option', 'STARTUP-OPTION:' + option); return +option | 0; },
            readSavedState: () => { emit('saved', 'SAVED-STATE:' + saved); return +saved; }, wallSeconds: () => { emit('time', 'TIME:' + doubleHex(now)); return now; },
            translate: (text) => { emit('translate', 'TRANSLATE:' + hex(text), ++translations); return text; },
            formatButtons: (format, yes, no) => { assert.equal(yes, 'Yes'); assert.equal(no, 'No'); emit('format', 'FORMAT:' + hex(format), ++formats); return 'ExplicitButtons'; },
            formatWarning: (format, minutes, buttons) => { assert.equal(buttons, 'ExplicitButtons'); emit('format', 'FORMAT:' + hex(format) + ':elapsed64=' + doubleHex(minutes), ++formats); return 'ExplicitWarning'; },
            tell: (text, first, second) => { assert.equal(first, 0); assert.equal(second, 0); emit('tell', 'TELL:' + hex(text) + ':0:0'); },
        };
        try { result = checkStartupState(hooks); } catch (error) { completion = error; }
        assert.equal(completion, row[2], row[1]); if (completion === 'return') assert.equal(result, +row[3], row[1]); assert.equal(hex(pending), row[4], row[1]); assert.equal(trace.join(';'), row[5].replace(/^STARTUP:editor=1;/u, ''), row[1]);
    }
});

test('설정0의 미선택 장치와 비영의 누락 reader를 구별하고 saved0 뒤에도 벽시각을 조회한다', () => {
    assert.equal(checkStartupState({ configInt: () => 0 }), 0); assert.throws(() => checkStartupState({ configInt: () => 1 }), /readSavedState/u);
    let walls = 0; assert.equal(checkStartupState({ configInt: () => 1, readSavedState: () => 0, wallSeconds: () => { walls++; return 700; } }), 0); assert.equal(walls, 1);
});
