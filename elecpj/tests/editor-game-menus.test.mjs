// cpppj RawGameMenus::Game/Edit의 편집 분기·원문 순서·인자와 선택된 실패 접두를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { EditorGameMenus } from '../../webpj/www/editor/editor-game-menus.js';
import { gameMenuCommandValue } from '../../webpj/www/core/game-menu-commands.js';

// 실제 작성기의 외부 호출만 관측한다. 메뉴 구성 계산은 제품 부모가 수행한다.
function recorder(globals = {}, translate = (text) => text, enabled = () => true) {
    const stack = [], menus = [], reads = [];
    const values = { 0x5c85a4: 1, 0x59507c: 0, 0x594fbc: 0, 0x594fc8: 0, ...globals };
    const hooks = { global: (address) => { reads.push(address); const command = gameMenuCommandValue(address); if (command !== null && command !== undefined) return command; if (!(address in values)) throw new Error('전역 누락:' + address.toString(16)); return values[address]; }, translate, enabled,
        vertical: () => stack.push([]), separator: () => stack.at(-1).push('separator'), item: (...args) => stack.at(-1).push(args), submenu: (...args) => stack.at(-1).push(['submenu', ...args]), take: () => { menus.push(stack.pop()); return menus.length; } };
    return { hooks, values, menus, reads };
}

test('편집 Game은 원문 Test Battle/Main Menu/승급 관문/Quit 순서와 문자열 인자를 보존한다', () => {
    const s = recorder(); assert.equal(new EditorGameMenus(s.hooks).game(), 1);
    assert.deepEqual(s.menus[0], [['Test Battle', gameMenuCommandValue(0x5429fc), 0, 1, 1], 'separator', ['Main Menu', 0x02000095, 'LeaveEditMode', 1, 1], 'separator', ['Quit Game', gameMenuCommandValue(0x542944), 0, 1, 1]]);
    assert.deepEqual(s.reads, [0x5c85a4, 0x5429fc, 0x542948, 0x59507c, 0x594fbc, 0x594fc8, 0x542944]);
});

test('Edit은 Save as1·Add Island와 원문 다리0/1/2·번역하지 않는 하위 제목을 보존한다', () => {
    const s = recorder({}, (text) => 'T:' + text, (code) => code === 0x02000079); assert.equal(new EditorGameMenus(s.hooks).edit(), 2);
    assert.deepEqual(s.menus[0], [['T:Cracked', gameMenuCommandValue(0x542a4c), 0, 1, 0], ['T:Normal', gameMenuCommandValue(0x542a4c), 1, 1, 0], ['T:Hard', gameMenuCommandValue(0x542a4c), 2, 1, 0]]);
    assert.deepEqual(s.menus[1], [['T:Save as...', 0x02000079, 1, 1, 1], ['T:Add Island', 0x02000022, 0, 1, 0], ['submenu', 'Set All Bridge', 1, 1, 0]]);
});

test('번역 뒤 현재 승급 금지를 읽으며 선택된 LAN 실패는 이미 작성한 편집 접두를 남긴다', () => {
    const s = recorder(); s.hooks.translate = (text) => { s.values[0x59507c] = 1; return text + '\0ignored'; };
    new EditorGameMenus(s.hooks).game(); assert.equal(s.reads.includes(0x594fbc), false); assert.equal(s.menus[0][0][0], 'Test Battle');
    const failure = recorder({ 0x594fbc: 1, 0x594fa4: 0 }); assert.throws(() => new EditorGameMenus(failure.hooks).game(), /battleLeave/); assert.equal(failure.menus.length, 0); assert.equal(failure.reads.includes(0x594fc8), false);
    const outside = recorder({ 0x5c85a4: 0 }); assert.throws(() => new EditorGameMenus(outside.hooks).game(), /Editor/);
});

test('원본 PE fixture의 Editor Game/Edit 지원 분기 전체는 토큰·전달 인자·순서가 같다', () => {
    const source = fs.readFileSync(new URL('../../cpppj/tests/fixtures/game-menus-x86.tsv', import.meta.url), 'utf8'); let checked = 0;
    // 원문20DWORD 중 Editor/Game의 지원 범위와 독립 Edit 부모만 선택한다. LAN 이탈 부모는 이 단위의 범위 밖이다.
    for (const line of source.split(/\r?\n/u)) {
        if (!line || line.startsWith('#')) continue;
        const [name, input, expected] = line.split('\t'), values = input.split(',').map(Number), kind = values[0];
        if (kind !== 1 && !(kind === 0 && values[1] && (values[9] || !values[2] || values[3]))) continue;
        const trace = [], stack = [], globals = { 0x5c85a4: values[1], 0x594fbc: values[2], 0x594fa4: values[3], 0x594fc8: values[5], 0x59507c: values[9] }; let created = 0;
        const hex = (text) => Buffer.from(text, 'latin1').toString('hex'), parameter = (value) => typeof value === 'string' ? 's' + hex(value) : 'n' + (value >>> 0);
        const hooks = { global: (address) => { const command = gameMenuCommandValue(address); if (command !== null && command !== undefined) return command; assert.ok(address in globals); return globals[address]; },
            translate: (text) => { trace.push('T,' + hex(text)); return text; }, vertical: () => { trace.push('V'); stack.push(0x01001000 + (++created) * 0x100); }, separator: () => trace.push('X'), take: () => { trace.push('Q'); return stack.pop(); },
            item: (text, code, value, include, enabled) => trace.push(['I', hex(text), code, parameter(value), include, enabled, 0].join(',')), submenu: (text, child, enabled, check) => trace.push(['S', hex(text), child, enabled, check].join(',')) };
        const menus = new EditorGameMenus(hooks), token = kind === 1 ? menus.edit() : menus.game();
        assert.equal(token + '|' + trace.join(';'), expected, name); assert.equal(stack.length, 0); checked++;
    }
    assert.equal(checked, 216, '원본 두 정밀도의 실제 지원 분기 관측');
});
