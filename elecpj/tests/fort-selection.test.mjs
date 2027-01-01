// 원본3672관측으로 Fort 선택의 현재 상태·실제 부분쓰기·재조회·외부 효과 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { ASK_EDIT_FORT, READ_FORT, setPendingFortName, requestFortRead, requestFortEdit, dispatchFortSelectionCommand, queueFortSelectionAction } from '../../webpj/www/editor/fort-selection.js';
import { InputCode, InputQueue } from '../../webpj/www/core/input-queue.js';
import { ScriptStringRing } from '../../webpj/www/ui/script-command.js';

// 장치의 callback 변경은 입력 자료이며 부모의 분기/최종 State를 대신 만들지 않는다.
function deviceFor(row = ['unused', '', '0', '7', '0', '14', '0', '7', '6', '6', '123.75', '-1', 'fixed']) {
    const next = new Uint32Array(36).fill(0xabcdef01), pending = { value: 'old' }, trace = [], cores = [new Uint8Array(32).fill(0xa5), new Uint8Array(32).fill(0xa5)];
    next[0] = Number(row[3]);
    for (let slot = 0; slot < 2; slot++) { // 두 슬롯 모두 지정된 flag/시각 이외의 입력 바이트를 그대로 보존한다.
        cores[slot][0] = Number(row[8 + slot]); cores[slot].set([0x44, 0x33, 0x22, 0x11], 12);
    }
    const globals = { mode: Number(row[2]), inBattle: Number(row[4]), currentState: Number(row[5]), templateOwner: Number(row[6]), owner: Number(row[7]), get nextState() { return next[0]; }, set nextState(value) { next[0] = value; } };
    let coreCalls = 0; // 첫째/둘째 core 조회 후 장치 변경을 구별한다.
    const mutate = (boundary) => { const prefix = boundary + '-'; if (row[12] === prefix + 'mode0') globals.mode = 0; else if (row[12] === prefix + 'mode2') globals.mode = 2; else if (row[12] === prefix + 'slot1') globals.templateOwner = 1; else if (row[12] === prefix + 'owner2') globals.owner = 2; else if (row[12] === prefix + 'next99') globals.nextState = 99; };
    const hooks = {
        resolveString: (token) => { assert.equal(token, 202); return 'Selected'; },
        lastEditPath: () => { trace.push('path:lastEditFort:0:0:0'); mutate('path'); return 'LastEdit'; },
        pending: (name) => { trace.push('pending:' + name); setPendingFortName(pending, name); mutate('pending'); },
        refresh: (mode) => { trace.push('refresh:' + mode); mutate('refresh'); }, tell: (section) => { trace.push('tell:' + section); mutate('tell'); },
        currentFortPath: () => { trace.push('current-path'); mutate('path'); return 'CurrentPath'; },
        loadFort: (slot, name) => { trace.push(`load:${slot}:${name}`); mutate('load'); },
        core: (slot) => { trace.push('core:' + slot); mutate('core' + ++coreCalls); assert.ok(cores[slot]); return cores[slot]; },
        gameSeconds: () => { trace.push('time'); return Number(row[10]); },
        ownedIslands: (owner) => { trace.push('islands:' + owner); mutate('islands'); return Number(row[11]); },
        notify: (slot) => { trace.push('notify:' + slot); mutate('notify'); },
    };
    return { globals, next, pending, cores, trace, hooks };
}

test('독립 x86 두 정밀도3672입력의 pending·next·현재 슬롯·State32BYTE·전체 호출 순서가 일치한다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/fort-selection-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#'));
    assert.equal(rows.length, 3672);
    for (const line of rows) { // 기대값은 제품 로직으로 계산하지 않고 관측의 출력 열에서만 읽는다.
        const row = line.split('\t'), device = deviceFor(row), { globals, hooks } = device; assert.equal(row.length, 22);
        if (row[1] === 'next6') requestFortRead(globals); else if (row[1] === 'next1') requestFortEdit(globals, hooks);
        else assert.equal(dispatchFortSelectionCommand({ code: row[1] === 'ask' ? ASK_EDIT_FORT : READ_FORT, x: 101, y: 202 }, globals, hooks), true);
        assert.deepEqual([globals.mode, globals.nextState, globals.templateOwner, globals.owner], row.slice(13, 17).map(Number), row[0]);
        assert.deepEqual(device.cores.map((core) => Buffer.from(core).toString('hex')), row.slice(17, 19), row[0]); assert.equal(device.pending.value, row[19], row[0]); assert.equal(device.trace.join(';'), row[20], row[0]); assert.equal(row[21], '0'); assert.ok(device.next.subarray(1).every((value) => value === 0xabcdef01));
    }
});

test('공통80칸 문자열 고리/40칸 큐를 사용하며 같은 묶음의 마지막 선택이 next를 덮어쓴다', () => {
    const device = deviceFor(), queue = new InputQueue(), strings = new ScriptStringRing(), { globals, hooks } = device;
    hooks.resolveString = (token) => strings.resolve(token); hooks.pending = (name) => setPendingFortName(device.pending, name);
    assert.equal(queueFortSelectionAction('EditFort', 'unused', queue, strings), false); assert.equal(strings.index, 0);
    assert.equal(queueFortSelectionAction('ReadFort', 'First', queue, strings), true); assert.equal(queueFortSelectionAction('rEaDfOrT', 'Second', queue, strings), true);
    dispatchFortSelectionCommand(queue.pop(false), globals, hooks); assert.equal(device.pending.value, 'First'); assert.equal(globals.nextState, 6);
    globals.mode = 2; dispatchFortSelectionCommand(queue.pop(false), globals, hooks); assert.equal(device.pending.value, 'Second'); assert.equal(globals.nextState, 1);
    queueFortSelectionAction('AskEditFort', '0', queue, strings); dispatchFortSelectionCommand(queue.pop(false), globals, hooks); assert.equal(device.pending.value, 'LastEdit'); assert.equal(globals.mode, 2); assert.equal(globals.nextState, 1);
});

test('release·선택되지 않은 장치·부분 실패와 실제 pending BYTE 겹침/진단 후 변경을 보존한다', () => {
    const { globals, hooks } = deviceFor();
    assert.equal(dispatchFortSelectionCommand({ code: READ_FORT | InputCode.release }, globals, {}), false); assert.equal(dispatchFortSelectionCommand({ code: 0x02000089 }, globals, {}), false);
    assert.equal(dispatchFortSelectionCommand({ code: READ_FORT | InputCode.control | InputCode.shift | InputCode.alt | InputCode.outside, y: 202 }, globals, hooks), true); assert.equal(globals.nextState, 6);
    globals.inBattle = 1; globals.currentState = 13; requestFortEdit(globals, {}); assert.equal(globals.nextState, 1);
    globals.nextState = 7; assert.throws(() => dispatchFortSelectionCommand({ code: ASK_EDIT_FORT }, globals, {}), /미연결/u); assert.equal(globals.mode, 2); assert.equal(globals.nextState, 7);
    globals.currentState = 14; assert.throws(() => requestFortEdit(globals, {}), /미연결/u); assert.equal(globals.nextState, 1);
    const holder = { value: 'old' }; setPendingFortName(holder, 'Map\0.ignored'); assert.equal(holder.value, 'Map'); assert.throws(() => setPendingFortName(holder, 'bad.name'), /미연결/u); assert.equal(holder.value, 'Map');
    const source = Uint8Array.from([65, 46, 66, 0]), target = new Uint8Array(8).fill(0xa5); setPendingFortName(target, source, () => { source[1] = 67; source[2] = 0; }); assert.deepEqual([...target], [65, 67, 0, 0xa5, 0xa5, 0xa5, 0xa5, 0xa5]);
    const overlap = Uint8Array.from([65, 66, 67, 0, 0xa5]); setPendingFortName(overlap.subarray(0, 4), overlap.subarray(1)); assert.deepEqual([...overlap], [66, 67, 0, 0, 0xa5]);
    assert.throws(() => setPendingFortName(new Uint8Array(2), Uint8Array.from([65, 66, 0])), /물리 범위/u);
});
