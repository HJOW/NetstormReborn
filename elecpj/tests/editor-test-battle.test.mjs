// 원본174관측의 이름 주소/현재 Guide/선택 모드/실제 next와 부분 효과를 대조한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import test from 'node:test';
import { dispatchEditorTestBattle, EDITOR_TEST_BATTLE } from '../../webpj/www/editor/editor-test-battle.js';
import { requestFortEdit } from '../../webpj/www/editor/fort-selection.js';
import { InputCode, InputQueue } from '../../webpj/www/core/input-queue.js';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';

// 변경하지 않은 원본 fixture를 개행만 정규화해 읽는다.
const fixture = fs.readFileSync(new URL('../../cpppj/tests/fixtures/editor-test-battle-x86.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
// 명시 입력 하위 중단만 구별하며 다른 제품 오류는 실패로 둔다.
const STOP = Symbol('Test Battle 명시 중단');

// 원문 C 문자열의 현재 NUL까지 이진 문자열로 관측한다. 제품의 지연 복사 시점을 대신 계산하지 않는다.
function text(bytes) { const end = bytes.indexOf(0); assert.ok(end >= 0); return Buffer.from(bytes.subarray(0, end)).toString('latin1'); }

test('Test Battle 원본174관측의 늦은 이름/주소·재진입·모드/next·trace·중단12건이 같다', () => {
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'), '5d0b1ec2926b27e159c1517d01c6ae2a6f66d32e96049948dc0b8e35b2b9e6fe');
    let compared = 0, stopped = 0;
    // 최초14열만 입력으로 쓰고 출력14열은 실행 뒤 비교 위치에서만 읽는다.
    for (const line of fixture.trimEnd().split('\n').slice(1)) {
        const row = line.split('\t'); assert.equal(row.length, 28);
        const names = [new Uint8Array(256), new Uint8Array(256)], trace = [], local = new ClientLocalStateGlobals();
        let active = Number(row[5]), pointer = Number(row[6]), guide = 'OldGuide', pending = 'old', newMode = 7, newDemo = 3, normal = true;
        const globals = { mode: Number(row[7]), get nextState() { return local.state().next[0]; }, set nextState(value) { local.state().next[0] = value; } };
        globals.nextState = Number(row[8]);
        // 같은 고정256BYTE 버퍼의 주소를 유지한 채 명시 입력 이름을 설치한다.
        const name = (index, value) => { assert.ok(value.length < 256); names[index].set(Buffer.from(value + '\0', 'latin1')); };
        name(0, 'OriginalFort'); name(1, 'AlternateFort');
        // 선택 하위의 명시 mutation만 현재 저장소에 적용하며 기대 trace를 실행 입력으로 쓰지 않는다.
        const effect = (trigger, label) => {
            trace.push(label);
            // 원문 관측 시 입력으로 지정한 변경만 해당 하위 시점에 수행한다.
            for (const item of row[12] === '-' ? [] : row[12].split(';')) {
                const [when, field, value] = item.split('/'); if (when !== trigger) continue;
                if (field === 'name0' || field === 'name1') name(Number(field.at(-1)), value);
                else if (field === 'pointer') pointer = Number(value);
                else if (field === 'mode') globals.mode = Number(value);
                else if (field === 'next') globals.nextState = Number(value);
                else if (field === 'active') active = Number(value);
                else assert.fail('미명시 mutation 필드:' + field);
            }
            if (row[13] === trigger) throw STOP;
        };
        const hooks = {
            snapshot: () => effect('save', 'save'), currentFortName: () => names[pointer],
            guide: {
                current: () => active !== 0,
                finish: () => effect('finish', `finish:${active}`),
                release: () => { const previous = active; active = Number(row[11]) ? 2 : 0; guide = ''; effect('release', `release:${previous}`); },
                create: (value) => { guide = value; newMode = newDemo = 0; effect('create', 'create:' + value); active = 3; },
                mode: (value) => { assert.equal(active, 3); newMode = value; },
            },
            pending: (value) => { pending = text(value); effect('pending', 'pending:' + pending); },
            requestEdit: () => { effect('edit', 'edit:' + globals.mode); requestFortEdit(Object.assign(globals, { inBattle: false, currentState: 14, templateOwner: 1, owner: 1 }), {}); },
        };
        try {
            if (!(active && Number(row[9])) && !Number(row[10])) assert.equal(dispatchEditorTestBattle({ code: Number(row[2]), x: Number(row[3]) | 0, y: Number(row[4]) | 0 }, globals, hooks), true);
        } catch (error) { assert.equal(error, STOP, row[0]); normal = false; stopped += 1; }
        assert.equal(normal, row[14] === '1', row[0]);
        assert.deepEqual([active, pointer, text(names[0]), text(names[1]), guide, pending, newMode, newDemo, globals.mode, globals.nextState, trace.join(';') || '-'],
            [Number(row[15]), Number(row[16]), row[17], row[18], row[19], row[20], Number(row[21]), Number(row[22]), Number(row[23]), Number(row[24]), row[25]], row[0]);
        if (normal) assert.equal(Number(row[26]), 0); assert.ok(Number(row[27]) > 0);
        compared += 1;
    }
    assert.deepEqual([compared, stopped], [174, 12]);
});

// 실제 InputQueue의 두번째 정수로 분기하며 선택되지 않은 큰 장치를 요구하지 않는다.
test('Test Battle: 큐의 0/1 인자·뗌·현재 모드와 선택 하위 실패 순서', () => {
    const globals = { mode: 73 }, queue = new InputQueue(), trace = [];
    const hooks = { snapshot: () => trace.push('S'), currentFortName: () => 'Fort', guide: { current: () => false, create: (name) => { assert.equal(name, 'Fort'); trace.push('C'); } } };
    assert.equal(dispatchEditorTestBattle({ code: 0x020000c9, y: 0 }, globals, {}), false);
    assert.equal(dispatchEditorTestBattle({ code: EDITOR_TEST_BATTLE | InputCode.release, y: 1 }, null, null), true);
    queue.pushCommand(EDITOR_TEST_BATTLE, 1, 0);
    assert.throws(() => dispatchEditorTestBattle(queue.pop(false), globals, hooks), /미연결/);
    assert.deepEqual(trace, ['S', 'C']); assert.equal(globals.mode, 73);
    trace.length = 0;
    assert.throws(() => dispatchEditorTestBattle({ code: EDITOR_TEST_BATTLE, x: 0, y: 1 }, globals, hooks), /미연결/);
    assert.deepEqual(trace, []); assert.equal(globals.mode, 73);
    hooks.pending = (name) => { assert.equal(name, 'Fort'); trace.push('P'); };
    assert.throws(() => dispatchEditorTestBattle({ code: EDITOR_TEST_BATTLE, x: 0, y: -1 }, globals, hooks), /미연결/);
    assert.deepEqual(trace, ['P']); assert.equal(globals.mode, 2);
    trace.length = 0; globals.mode = 91;
    hooks.guide.mode = (value) => { assert.equal(value, 1); trace.push('M'); };
    hooks.requestEdit = () => { assert.equal(globals.mode, 2); trace.push('E'); };
    queue.pushCommand(EDITOR_TEST_BATTLE, 99, 0); dispatchEditorTestBattle(queue.pop(false), globals, hooks);
    assert.deepEqual(trace, ['S', 'C', 'M']); assert.equal(globals.mode, 91);
    trace.length = 0;
    queue.pushCommand(EDITOR_TEST_BATTLE, 99, 1); dispatchEditorTestBattle(queue.pop(false), globals, hooks);
    assert.deepEqual(trace, ['P', 'E']); assert.equal(globals.mode, 2); assert.equal(queue.size, 0);
});

// C++ string_view의 NUL 없는 전체 물리도 허용하며 ANSI 상위 BYTE를 문자 치환 없이 전달한다.
test('Test Battle: NUL 없는 제한 이름 뷰의 원본 상위 BYTE', () => {
    const names = [], globals = { mode: 91 };
    dispatchEditorTestBattle({ code: EDITOR_TEST_BATTLE, y: 0 }, globals, {
        snapshot: () => {}, currentFortName: () => Uint8Array.of(0xe9, 0xff),
        guide: { current: () => false, create: (name) => names.push(name), mode: (value) => assert.equal(value, 1) },
    });
    assert.deepEqual(names, ['\xe9\xff']); assert.equal(globals.mode, 91);
});
