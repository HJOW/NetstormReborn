// cpppj의 독립 x86 관측216입력 전체 캐시·행·외부 요청 순서를 그대로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { RawSoloMapList, createSoloMapListState } from '../../webpj/www/editor/raw-solo-map-list.js';

// 원본 좁은 문자열을1바이트당1문자로 보존한다. UTF-8 재해석으로 기대 바이트를 바꾸지 않는다.
const decode = (value) => value === '_' ? '' : Buffer.from(value, 'hex').toString('latin1');
// 관측과 같은 소문자 hex이며 빈 문자열은 원래의 _ 표식이다.
const encode = (value) => Buffer.from(value, 'latin1').toString('hex') || '_';

test('실제 x86 216입력의50칸 캐시·표시 행·설정/파일/Template/번역 요청 순서가 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/solo-map-list-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')).map((line) => line.split('\t'));
    assert.equal(rows.length, 216);
    for (const row of rows) { // 기대 출력은 관측 열에서만 읽고 제품 계산으로 생성하지 않는다.
        assert.equal(row.length, 18); const state = createSoloMapListState(), trace = [];
        state.dirty = Number(row[3]); state.count = Number(row[4]); state.names = row[5].split(',').map((value) => value === '-' ? null : decode(value)); state.flags = row[6].split(',').map(Number);
        const files = row[7] === '-' ? [] : row[7].split(';').map((text) => { const fields = text.split('/'); return { name: decode(fields[0]), kind: Number(fields[1]), present: fields[2] === '1', state: Number(fields[3]), subscriber: decode(fields[4]) }; });
        const find = (name) => { const file = files.find((item) => item.name === name); assert.ok(file); return file; }; let active;
        const list = new RawSoloMapList(state, {
            mayEditMissions: () => { trace.push('O'); return Number(row[2]); }, enumerate: () => { trace.push('E'); return files.map((file) => file.name); },
            kind: (name) => { trace.push('K:' + name); return find(name).kind; }, construct: () => { trace.push('C'); active = null; }, load: (name) => { trace.push('L:' + name); active = find(name); },
            present: () => { trace.push('P'); return active.present; }, subscriber: () => { trace.push('S'); return active.subscriber; }, stateByte: () => { trace.push('B'); return active.state; },
            userName: () => { trace.push('U'); return decode(row[8]); }, reserved: () => { trace.push('R'); return 0; }, translate: (text) => { trace.push('T'); return text; },
        });
        assert.equal(list.refresh(Number(row[1])), Number(row[11]), '반환 ' + row[0]); assert.equal(state.dirty, Number(row[12]));
        assert.deepEqual(state.names, row[13].split(',').map((value) => value === '-' ? null : decode(value))); assert.deepEqual(state.flags, row[14].split(',').map(Number));
        const observed = row[15].split(',').map((value) => { const item = list.row(Number(value), decode(row[9]), decode(row[10])); return item ? `${Number(item.checked)},${Number(item.enabled)},${encode(item.label)},${encode(item.name)}` : 'n'; });
        assert.equal(observed.join(';'), row[16], '표시 ' + row[0]); assert.equal(trace.join(','), row[17], '요청 순서 ' + row[0]);
    }
});

test('설정의 dirty는 다음 갱신에 적용하고 번역 뒤 이름은 새 값을 읽되 선택/flags는 앞선 값을 쓴다', () => {
    const state = createSoloMapListState(); state.names[0] = 'Old'; state.flags[0] = 2; state.count = 1;
    const list = new RawSoloMapList(state, { mayEditMissions: () => { state.dirty = 1; return 0; }, translate: () => { state.names[0] = 'New'; state.flags[0] = 8; return '%s (~rCORRUPT~.)'; } });
    assert.equal(list.refresh(2), 1); assert.equal(state.dirty, 1); assert.deepEqual(list.row(0, 'old'), { label: 'New (~rCORRUPT~.)', name: 'New', checked: true, enabled: true });
    assert.equal(list.row(1), null); assert.throws(() => list.row(-1), /범위/u);
});

test('무제한 정책은127개를 보존하고 dirty 뒤 다시 확장하며 긴 한글/기호 이름을 잘라내지 않는다', () => {
    const state = createSoloMapListState({ limit: 0x7fffffff }), names = Array.from({ length: 127 }, (_, index) => '맵' + index); names[126] = '긴 이름$&' + '한글'.repeat(200);
    let loads = 0; const list = new RawSoloMapList(state, { mayEditMissions: () => 0, enumerate: () => names, kind: () => 2, construct: () => {}, load: () => { loads++; }, present: () => true, subscriber: () => 'me', stateByte: () => 0, userName: () => 'ME', reserved: () => 0 });
    assert.equal(list.refresh(2), 127); assert.equal(state.names.length, 127); assert.equal(list.row(126).label, names[126]); assert.equal(list.refresh(1), 127); assert.equal(loads, 127);
    state.dirty = 1; assert.equal(list.refresh(2), 127); assert.equal(loads, 254); assert.equal(state.names.length, 127);
});
