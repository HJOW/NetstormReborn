// 원본288관측으로 이름 확정/취소를 대조하고 실제 공유 부모 노드의 생성/버튼/실패 접두를 검사한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import { confirmFortName, cancelFortName, FortNameDialog, FORT_NAME_EXCLUDED } from '../../webpj/www/editor/fort-name-dialog.js';
import { SaveFortNameDialogNode } from '../../webpj/www/ui/save-fort-name-dialog.js';
import { GumpCreateNode } from '../../webpj/www/ui/gump-create.js';

// 이 fixture는 ASCII만 포함하며 외부 CRT 장치의 실제 signed 인자를 그대로 관측한다.
const alnum = (value) => (value >= 48 && value <= 57) || (value >= 65 && value <= 90) || (value >= 97 && value <= 122);
// 원문 좁은 문자열/HEX 관측을 변환한다. UTF-8 표시 문자열로 재해석하지 않는다.
const hex = (value) => value ? Buffer.from(value, 'latin1').toString('hex') : '-';

test('이름 확정/취소 원본288관측의 현재 mode·readonly·문자열·전체 trace가 같다', () => {
    const lines = fs.readFileSync(new URL('../../cpppj/tests/fixtures/save-fort-name-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(lines.length, 288);
    // 모든 원문 mode/cancel/manager/readonly/exists/입력 조합의 독립 기대값을 사용한다.
    for (const line of lines) {
        const row = line.split('\t'), header = new Uint8Array(20), view = new DataView(header.buffer), trace = [], input = row[6] === '-' ? Buffer.alloc(0) : Buffer.from(row[6], 'hex'); let name = '';
        view.setUint32(0, Number(row[3]) ? 0x12345678 : 0, true); view.setUint32(8, Number(row[4]), true);
        const hooks = { copyText: (bytes) => { trace.push('copy'); bytes.set(input); bytes[input.length] = 0; }, alnum: (value) => { trace.push('alnum:' + value); return alnum(value); },
            path: (value) => { trace.push('path:' + hex(value)); return 'd/' + value + '.fort'; }, exists: () => { trace.push('exists'); return Number(row[5]); }, header: () => header,
            setName: (value) => { name = value; trace.push('set:' + hex(value) + ':' + view.getUint32(8, true)); }, tell: (section) => trace.push('tell:' + section),
            readFort: (value) => { name = value; trace.push('store:' + hex(value), 'queue:33554638,287454020,287454020'); } };
        const result = row[0] === 'Confirm' ? confirmFortName({ value: Number(row[1]) }, hooks) : cancelFortName({ value: Number(row[2]) }, hooks.tell);
        assert.deepEqual([result, view.getUint32(8, true), hex(name), trace.join(';') || '-'], [Number(row[7]), Number(row[8]), row[9], row[10]], line);
    }
});

test('현재 mode 재조회·signed CRT 인자·예외 뒤 readonly 접두와 NUL/폭 계약을 보존한다', () => {
    const mode = { value: 0 }, header = new Uint8Array(20), view = new DataView(header.buffer), calls = []; view.setUint32(0, 1, true); view.setUint32(8, 0x12345678, true);
    const hooks = { copyText: (bytes) => { bytes.set([0xff, 95, 32, 0]); }, alnum: (value) => { calls.push(value); return false; }, path: (name) => { assert.equal(name, ' _ '); mode.value = 1; return 'actual'; }, exists: () => 0, header: () => header };
    assert.throws(() => confirmFortName(mode, hooks), /setName/); assert.deepEqual(calls, [-1, 95, 32]); assert.equal(view.getUint32(8, true), 0);
    assert.equal(cancelFortName({ value: 1 }, undefined), 1); assert.throws(() => cancelFortName({ value: 0 }, () => { throw new Error('실제 안내 중단'); }), /실제 안내 중단/);
    assert.throws(() => confirmFortName(mode, { copyText: (bytes) => bytes.fill(65) }), /NUL/);
    assert.throws(() => confirmFortName(mode, { ...hooks, header: () => Uint8Array.of(1, 0, 0, 0) }), /header 폭/);
});

// 공유 부모 노드는 실제 클래스를 사용하고 외부 글자/배경/버튼 장치의 변경/호출 순서만 관측한다.
// titleWidth는 글자를 맞춘 뒤의 제목 폭이다. (2027-01-01 E3087)
function scene(titleWidth = 180.25) {
    const nodes = new Map(), trace = [], sizes = [], state = { screenWidth: 640, screenHeight: 480, entries: [90] }; let next = 100;
    const hooks = { allocate: (bytes) => { const token = next++; sizes.push(bytes); const node = bytes === 0xdc ? new SaveFortNameDialogNode() : new GumpCreateNode(); node.serial = token + 1000; nodes.set(token, node); return token; },
        node: (token) => nodes.get(token), base: (token) => nodes.get(token), entry: (token) => nodes.get(token),
        decoration: (token, width, height) => { Object.assign(nodes.get(token), { baseWidth: width, baseHeight: height, width, height, scale: 1 }); },
        textEntry: (token, width, height, text) => { Object.assign(nodes.get(token), { baseWidth: width, baseHeight: height, text }); trace.push(['text', text]); },
        excluded: (token, value) => { nodes.get(token).excluded = value; }, background: (token, width, height) => Object.assign(nodes.get(token), { baseWidth: width, baseHeight: height }),
        title: (token, text) => { nodes.get(token).text = text; }, translate: (text) => { trace.push(['translate', text]); return text; }, fitTitle: (token) => { nodes.get(token).baseWidth = titleWidth; },
        stone: (token, text) => { Object.assign(nodes.get(token), { text, baseWidth: 70, baseHeight: 18 }); }, fitStone: () => {}, push: (token) => trace.push(['push', token]),
        attach: (token, x, y, parent, mode) => { Object.assign(nodes.get(token), { x, y, parent }); trace.push(['attach', token, x, y, parent, mode]); },
        depth: (token, delta) => { nodes.get(token).depth = delta; }, modal: (token) => trace.push(['modal', token]),
        accept: () => 1, cancel: () => 1, kill: (token) => trace.push(['kill', token]), baseHandle: () => 7 };
    return { nodes, trace, sizes, hooks, state, dialog: new FortNameDialog(state, hooks) };
}

test('이름 창은 같은 공유 두 버튼 부모에 원문 크기/VT/상한/기하와 initial 선택을 연결한다', () => {
    const s = scene(), token = s.dialog.showName(1, 0, 'Current'), root = s.nodes.get(token), entry = s.nodes.get(root.entry);
    assert.deepEqual(s.sizes, [0xdc, 0x110, 0xb8, 0xa4, 0x170, 0x170]); assert.deepEqual([root.vtable, root.command, root.fortMode, root.canCancel], [0x00517bc8, 32, 1, 0]);
    assert.deepEqual([entry.text, entry.maxLength, entry.multiline, entry.excluded, entry.x, entry.y], ['Current', 40, 0, FORT_NAME_EXCLUDED, 20, 45]);
    assert.deepEqual([root.baseWidth, root.baseHeight, root.x, root.y], [225.3125, 104, 207.34375, 188]); assert.equal(s.nodes.get(root.title).text, 'Save Fortress As?'); assert.ok(s.nodes.get(root.title).flags & 4);
    assert.equal(s.dialog.handle(token, 0x02000038, 0, 0), 1); assert.deepEqual(s.trace.at(-1), ['kill', token]); assert.equal(s.dialog.handle(token, 123, 0, 0), 7);
    const other = scene(), next = other.dialog.showName(0, 1, 'Current', ''); assert.equal(other.nodes.get(other.nodes.get(next).entry).text, ''); assert.equal(other.nodes.get(other.nodes.get(next).title).text, 'New Save-Game Name?');
});

test('제목이 짧은 이름 창도 입력 칸과 테두리가 창 안에 있다', () => { // (2027-01-01 E3087)
    // 새 이름과 다른 이름으로 저장 각각 짧은 제목 폭을 넣어 본다.
    for (const mode of [0, 1]) for (const width of [0, 108.5, 133.25, 160]) {
        const s = scene(width), root = s.nodes.get(s.dialog.showName(mode, 1, 'Current')), entry = s.nodes.get(root.entry), cancel = s.nodes.get(root.cancel);
        assert.deepEqual([root.baseWidth, root.width, root.x], [200, 200, 220]); assert.ok(entry.x + entry.baseWidth + 4 <= root.baseWidth - 16); assert.ok(cancel.x + cancel.baseWidth <= root.baseWidth);
    }
});
