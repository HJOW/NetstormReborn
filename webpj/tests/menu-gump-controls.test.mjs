// 전용 PE fixture가 없는 MenuGumpControls(controlled 메뉴 문자열/체크/제목/머리/하위 메뉴/구분선 래퍼)를 기준선 소스 계약과 손으로 계산한 값으로 검증한다. (2026-11-14 WB04-E429)
// cpppj에도 직접 시험이 없어 원본 직접 관측 수치가 아니다. 호출 순서/경계는 기준선 소스(MenuGumpControls.cpp)에서 옮겼다. 항목 추가/메뉴 크기/기본 생성 저장소는 실제이고 설정/제목 파서/측정/StyleText는 호출 기록 대역이다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { MenuGumpControls, bindMenuGumpControlConfig } from '../www/ui/menu-gump-controls.js';
import { layoutScene, only } from './menu-gump-support.mjs';

// 메뉴 항목·노드 플래그 비트(글자, 스타일, 인자, 체크, 비활성, 자식, 장식 메뉴) 값이다.
const TEXT = 0x10000; const STYLED = 0x400; const PARAMETER = 0x80; const CHECKED = 4; const DISABLED = 0x200; const CHILD = 0x20; const FANCY_MENU = 0xa80000;
// 일반 메뉴 항목이 기본으로 갖는 글자·스타일·인자 플래그의 조합이다.
const NORMAL = TEXT | STYLED | PARAMETER;

// 현재 controlled 메뉴(토큰 2)를 둔 장면이다. 설정은 값 표로 공급하고 조회 키를 기록하며 제목 파서는 호출을 기록한다.
function controlsScene(options = {}) {
    const s = layoutScene({ sizes: options.sizes ?? {}, omit: options.layoutOmit }); s.state.entries[1] = 2; s.state.index = 1;
    const config = options.config ?? { MenuColor: 11, MenuBGColor: 12, MenuCheckedColor: 21, MenuCheckedBGColor: 22, MenuTitleColor: 31, MenuTitleBGColor: 32, MenuHeaderColor: 41, MenuHeaderBGColor: 42, MenuSubColor: 51, MenuSubBGColor: 52 };
    const hooks = { node: s.hooks.node, base: s.hooks.baseNode, readInt: (key, holder) => { s.log.push(['read', key]); const result = s.on.read?.(key, holder); if (Object.hasOwn(config, key)) holder.value = config[key]; return result; } };
    // 옵션에서 빼기로 한 훅을 삭제해 해당 경계가 없을 때의 동작을 시험할 수 있게 한다.
    for (const key of options.omit ?? []) delete hooks[key];
    const titleMarkup = { parse: (token, text) => { s.log.push(['titleParse', token, text]); return s.on.titleParse?.(token, text); } };
    const controls = new MenuGumpControls(s.create, s.state, s.menu, s.layout, titleMarkup, hooks);
    return { ...s, controls, config, controlHooks: hooks, titleMarkup };
}
// 마지막 StyleText 파싱 요청에서 문자열만 읽는다.
const parsed = (log) => only(log, 'parse').map((entry) => entry[3]);

test('생성자/현재 메뉴 검증: 두 조회 경계가 필수이고 현재 메뉴가 없으면 변경 없이 거부한다', () => {
    const s = controlsScene();
    // node와 base 조회를 하나씩 뺀 훅으로 생성자가 거부하는지 확인한다.
    for (const missing of ['node', 'base']) { const hooks = { ...s.controlHooks }; delete hooks[missing]; assert.throws(() => new MenuGumpControls(s.create, s.state, s.menu, s.layout, s.titleMarkup, hooks), /controlled 메뉴 공유 저장소 필요/, missing); }
    const split = new MenuGumpControls(s.create, s.state, s.menu, s.layout, s.titleMarkup, { ...s.controlHooks, base: () => ({}) }); assert.throws(() => split.addText('x'), /controlled 메뉴 공유 노드 없음/);
    // 현재 칸이 비어 있으면 include 가 false 여도 거부한다(패치의 null 현재 메뉴 assert 가 include 검사보다 앞선다).
    s.state.index = 0; assert.throws(() => s.controls.addText('x', 1, 0, false), /controlled 메뉴 공유 노드 없음/); assert.throws(() => s.controls.addChecked(false, 'x', 1, 0, false), /controlled 메뉴 공유 노드 없음/);
    assert.throws(() => s.controls.addSubmenu('x', 5), /controlled 메뉴 공유 노드 없음/); assert.throws(() => s.controls.addSeparator(), /controlled 메뉴 공유 노드 없음/);
    assert.deepEqual(s.log, []);
});

test('addText(활성): MenuColor→MenuBGColor 순서로 읽어 "~[C.%d]~[B.%d]~E" 접두를 붙이고 명령 비트/명시 인자/문자열/스타일 flags 를 쓴다', () => {
    const s = controlsScene(); s.controls.addText('Open', 5, 6);
    assert.deepEqual(only(s.log, 'read'), [['read', 'MenuColor'], ['read', 'MenuBGColor']]); assert.deepEqual(parsed(s.log), ['~[C.11]~[B.12]~EOpen']);
    const item = s.menuNode.items[0]; assert.deepEqual([item.flags, item.command, item.parameter, item.childId], [NORMAL | 1, 5, 6, 0]); assert.equal(s.menuNode.itemCount, 1);
    // 명령 0 은 명령 비트를 세우지 않고 인자 비트는 항상 있어 인자를 쓴다.
    s.controls.addText('Plain'); assert.deepEqual([s.menuNode.items[1].flags, s.menuNode.items[1].command, s.menuNode.items[1].parameter], [NORMAL, 0, 0]);
    s.menuNode.items[2].command = 9; s.controls.addText('P', 0, 7); assert.deepEqual([s.menuNode.items[2].command, s.menuNode.items[2].parameter], [9, 7]);
    // 명령 비트는 큰 DWORD 명령에서도 켜진다.
    s.controls.addText('Big', 0xffffffff, 1); assert.equal(s.menuNode.items[3].flags, NORMAL | 1); assert.equal(s.menuNode.items[3].command, 0xffffffff);
});

test('addText(조건/비활성): include false 는 설정 조회 없이 생략하고 비활성도 색을 읽지만 접두 없이 %% 만 해석하며 forceColor 는 접두를 유지한다', () => {
    const s = controlsScene(); s.controls.addText('Hidden', 5, 0, false); assert.equal(s.menuNode.itemCount, 0); assert.deepEqual(only(s.log, 'read'), []);
    s.controls.addText('Off %% 100', 5, 0, true, false);
    assert.deepEqual(only(s.log, 'read'), [['read', 'MenuColor'], ['read', 'MenuBGColor']]); assert.deepEqual(parsed(s.log), ['~*~xOff % 100']); assert.equal(s.menuNode.items[0].flags, NORMAL | 1 | DISABLED);
    s.log.length = 0; s.controls.addText('Off', 0, 0, true, false, true);
    assert.deepEqual(only(s.log, 'read').length, 2); assert.deepEqual(parsed(s.log), ['~*~x~[C.11]~[B.12]~EOff']); assert.equal(s.menuNode.items[1].flags, NORMAL | DISABLED);
    // 활성 항목은 입력의 '%' 를 재해석하지 않고 그대로 넘긴다.
    s.log.length = 0; s.controls.addText('50%d', 0, 0, true, true); assert.deepEqual(parsed(s.log), ['~[C.11]~[B.12]~E50%d']);
    // 비활성의 변환 인자 없는 '%' 는 원본의 무효 스택 입력이라 거부한다(항목은 추가되지 않는다).
    const before = s.menuNode.itemCount; assert.throws(() => s.controls.addText('50%d', 0, 0, true, false), (error) => error instanceof TypeError && /변환 인자 없음/.test(error.message)); assert.equal(s.menuNode.itemCount, before);
    // 끝의 단독 '%' 는 원본 무인자 vsprintf(msvcrt)처럼 버린다: 실제 msvcrt 관측 50%→50·75%%→75%·100%→100·%%%→%·plain (cpppj CP1550, 2026-12-24 E2992).
    for (const [source, shown] of [['50%', '50'], ['75%%', '75%'], ['100%', '100'], ['%%%', '%'], ['plain', 'plain']]) {
        s.log.length = 0; s.controls.addText(source, 0, 0, true, false); assert.equal(parsed(s.log).at(-1)?.endsWith(shown), true, source);
    }
    assert.equal(s.menuNode.itemCount, before + 5);
});

test('addText: 설정 값은 signed DWORD 십진수이고 누락 설정은 0, 첫 NUL 이후는 쓰지 않으며 256바이트 한도를 지킨다', () => {
    const s = controlsScene({ config: { MenuColor: -5, MenuBGColor: 0x7fffffff } }); s.controls.addText('A\0B'); assert.deepEqual(parsed(s.log), ['~[C.-5]~[B.2147483647]~EA']);
    const t = controlsScene({ config: {} }); t.controls.addText('Z'); assert.deepEqual(parsed(t.log), ['~[C.0]~[B.0]~EZ']);
    // 접두 "~[C.11]~[B.12]~E"(16바이트)+240바이트는 255 로 통과하고 241바이트는 256 이라 거부한다.
    const u = controlsScene(); u.controls.addText('a'.repeat(239)); assert.equal(u.menuNode.itemCount, 1); assert.throws(() => u.controls.addText('a'.repeat(240)), (error) => error instanceof RangeError && /포맷 버퍼 한도/.test(error.message)); assert.equal(u.menuNode.itemCount, 1);
    const v = controlsScene(); assert.throws(() => v.controls.addText('a'.repeat(256), 0, 0, true, false), /포맷 버퍼 한도/); v.controls.addText('a'.repeat(251), 0, 0, true, false);
    // 포맷 버퍼는 통과해도 비활성 접두(4)를 붙인 StyleText 원본 버퍼(256)를 넘으면 레이아웃이 거부한다.
    assert.throws(() => v.controls.addText('a'.repeat(252), 0, 0, true, false), /StyleText 원본 버퍼 한도/); assert.equal(v.menuNode.itemCount, 1);
    // 선두 NUL 은 빈 문자열이다.
    const x = controlsScene(); x.controls.addText(' hidden'); assert.deepEqual(parsed(x.log), ['~[C.11]~[B.12]~E']);
    // NUL 뒤의 긴 입력은 길이 한도에 쓰이지 않는다.
    x.controls.addText(' ' + 'a'.repeat(300)); assert.equal(x.menuNode.itemCount, 2);
    // Uint8Array 입력도 첫 NUL 앞까지 쓴다.
    const w = controlsScene(); w.controls.addText(Uint8Array.of(0x48, 0x69, 0, 0x21)); assert.deepEqual(parsed(w.log), ['~[C.11]~[B.12]~EHi']);
});

test('addChecked: 체크 색 키·체크/명령 비트(명령 0 에도 켬)·비활성 접두 처리와 include 검사', () => {
    const s = controlsScene(); s.controls.addChecked(true, 'On', 0);
    assert.deepEqual(only(s.log, 'read'), [['read', 'MenuCheckedColor'], ['read', 'MenuCheckedBGColor']]); assert.deepEqual(parsed(s.log), ['~[C.21]~[B.22]~EOn']);
    assert.deepEqual([s.menuNode.items[0].flags, s.menuNode.items[0].command], [NORMAL | 1 | CHECKED, 0]);
    assert.equal(s.menuNode.items[0].parameter, 0); s.menuNode.items[1].parameter = 5; s.menuNode.items[1].command = 5;
    s.controls.addChecked(false, 'Off', 7, 9); assert.deepEqual([s.menuNode.items[1].flags, s.menuNode.items[1].command, s.menuNode.items[1].parameter], [NORMAL | 1, 7, 9]);
    s.log.length = 0; s.controls.addChecked(true, 'Dis %%', 3, 0, true, false); assert.deepEqual(only(s.log, 'read').map((entry) => entry[1]), ['MenuCheckedColor', 'MenuCheckedBGColor']); assert.deepEqual(parsed(s.log), ['~*~xDis %']); assert.equal(s.menuNode.items[2].flags, NORMAL | 1 | CHECKED | DISABLED);
    s.log.length = 0; s.controls.addChecked(true, 'No', 3, 0, false); assert.deepEqual(s.log, []); assert.equal(s.menuNode.itemCount, 3);
    // 강제 색 인자는 없다: 비활성 체크 항목은 항상 접두 없이 처리한다.
    assert.throws(() => s.controls.addChecked(false, 'x%y', 1, 0, true, false), /변환 인자 없음/);
});

test('addTitle/addHeader(일반 메뉴): 제목/머리 색으로 한 번 감싸고 다시 메뉴 색으로 감싸 비활성 항목으로 추가한다', () => {
    const s = controlsScene(); s.controls.addTitle('Menu');
    assert.deepEqual(only(s.log, 'read'), [['read', 'MenuTitleColor'], ['read', 'MenuTitleBGColor'], ['read', 'MenuColor'], ['read', 'MenuBGColor']]);
    assert.deepEqual(parsed(s.log), ['~*~x~[C.11]~[B.12]~E~3~E~[C.31]~[B.32]Menu~.']); assert.equal(s.menuNode.items[0].flags, NORMAL | DISABLED);
    // 제목 항목은 명령/인자/자식을 쓰지 않는다(인자 비트가 있어도 값 0).
    assert.deepEqual([s.menuNode.items[0].command, s.menuNode.items[0].parameter, s.menuNode.items[0].childId], [0, 0, 0]); assert.deepEqual(only(s.log, 'lattach'), []);
    s.log.length = 0; s.controls.addHeader('Head');
    assert.deepEqual(only(s.log, 'read').map((entry) => entry[1]), ['MenuHeaderColor', 'MenuHeaderBGColor', 'MenuColor', 'MenuBGColor']); assert.deepEqual(parsed(s.log), ['~*~x~[C.11]~[B.12]~E~E~[C.41]~[B.42]Head~.']);
    // 첫 NUL 뒤는 쓰지 않는다.
    s.log.length = 0; s.controls.addTitle('A\0B'); assert.ok(parsed(s.log)[0].endsWith('~E~3~E~[C.31]~[B.32]A~.'));
});

test('addTitle/addHeader(장식 메뉴): 현재 title 에 접두 포함 문자열을 Parse 만 하고 항목 추가/Reflow 는 하지 않는다', () => {
    const s = controlsScene(); Object.assign(s.menuNode, { menuFlags: FANCY_MENU, title: 4, fancy: 3 });
    s.controls.addTitle('Hi'); assert.deepEqual(s.log, [['read', 'MenuTitleColor'], ['read', 'MenuTitleBGColor'], ['titleParse', 4, '~3~E~[C.31]~[B.32]Hi~.']]); assert.equal(s.menuNode.itemCount, 0);
    s.log.length = 0; s.controls.addHeader('Hd'); assert.deepEqual(s.log.map((entry) => entry[0]), ['read', 'read', 'titleParse']); assert.equal(s.log[2][2], '~E~[C.41]~[B.42]Hd~.');
    // 제목 토큰이 없으면 Parse 전에 거부한다.
    s.menuNode.title = 0; assert.throws(() => s.controls.addTitle('x'), /fancy 메뉴 제목 없음/);
    // 장식 비트만 판단한다(bit0 만 있는 메뉴는 장식이 아니다).
    const t = controlsScene(); t.menuNode.menuFlags = 1; t.controls.addTitle('x'); assert.equal(t.menuNode.itemCount, 1);
});

test('addTitle/addHeader: 접두를 붙인 결과가 256바이트 이상이면 추가/Parse 전에 거부한다', () => {
    // 장식 메뉴: 제목 접두 20바이트(~3~E ~[C.31] ~[B.32] ~.)+235바이트까지 Parse, 236바이트는 거부한다.
    const s = controlsScene(); Object.assign(s.menuNode, { menuFlags: FANCY_MENU, title: 4, fancy: 3 });
    s.controls.addTitle('a'.repeat(235)); assert.equal(only(s.log, 'titleParse').length, 1); assert.throws(() => s.controls.addTitle('a'.repeat(236)), (error) => error instanceof RangeError && /포맷 버퍼 한도/.test(error.message)); assert.equal(only(s.log, 'titleParse').length, 1);
    // 일반 메뉴: 메뉴 색 접두 16바이트가 더 붙어 219바이트까지 포맷 버퍼를 통과하고 220바이트는 거부한다. 비활성 접두 4바이트 때문에 216바이트부터는 레이아웃이 거부한다.
    const t = controlsScene(); t.controls.addTitle('a'.repeat(215)); assert.equal(t.menuNode.itemCount, 1);
    assert.throws(() => t.controls.addTitle('a'.repeat(216)), /StyleText 원본 버퍼 한도/); assert.throws(() => t.controls.addTitle('a'.repeat(219)), /StyleText 원본 버퍼 한도/); assert.throws(() => t.controls.addTitle('a'.repeat(220)), /포맷 버퍼 한도/); assert.equal(t.menuNode.itemCount, 1);
});

test('addSubmenu: 하위 메뉴 색 키·스타일/문자열 flags·체크/비활성 비트와 자식 연결은 실제 Append 에 맡긴다', () => {
    const s = controlsScene(); s.childA.id = 6; s.childA.flags |= 1; s.controls.addSubmenu('Sub', 5);
    assert.deepEqual(only(s.log, 'read'), [['read', 'MenuSubColor'], ['read', 'MenuSubBGColor']]); assert.deepEqual(parsed(s.log), ['~[C.51]~[B.52]~ESub']);
    const item = s.menuNode.items[0]; assert.deepEqual([item.flags, item.childId, item.command, item.parameter], [TEXT | STYLED | CHILD, 6, 0, 0]); assert.equal(s.childA.flags & 1, 0); assert.deepEqual(only(s.log, 'lattach'), [['lattach', 5, 0, 0, 2, 0]]);
    s.controls.addSubmenu('Chk', 0, true, true); assert.equal(s.menuNode.items[1].flags, TEXT | STYLED | CHECKED);
    s.log.length = 0; s.controls.addSubmenu('Dis %%', 0, false); assert.deepEqual(only(s.log, 'read').map((entry) => entry[1]), ['MenuSubColor', 'MenuSubBGColor']); assert.deepEqual(parsed(s.log), ['~*~xDis %']); assert.equal(s.menuNode.items[2].flags, TEXT | STYLED | DISABLED);
    s.controls.addSubmenu('Both', 0, false, true); assert.equal(s.menuNode.items[3].flags, TEXT | STYLED | DISABLED | CHECKED);
});

test('addSeparator: 구분선 flags 0x10010 으로 한 번만 추가하고 선두/연속은 기존 Append 가 생략하며 명령/인자는 쓰지 않는다', () => {
    const s = controlsScene(); s.controls.addSeparator(); assert.equal(s.menuNode.itemCount, 0);
    s.controls.addText('A', 1); s.menuNode.items[1].command = 77; s.menuNode.items[1].parameter = 88; s.controls.addSeparator();
    assert.equal(s.menuNode.itemCount, 2); assert.deepEqual([s.menuNode.items[1].flags, s.menuNode.items[1].command, s.menuNode.items[1].parameter], [0x10010 | TEXT, 77, 88]);
    s.controls.addSeparator(); assert.equal(s.menuNode.itemCount, 2);
    // 구분선은 설정을 읽지 않고 StyleText 도 쓰지 않는다.
    assert.deepEqual(only(s.log, 'read').length, 2); assert.equal(only(s.log, 'parse').length, 1);
});

test('설정 조회가 현재 controlled 칸을 바꾸면 실제 Append 직전에 칸을 다시 읽는다', () => {
    const s = controlsScene(); s.state.entries[2] = 5; s.on.read = (key) => { if (key === 'MenuBGColor') s.state.index = 2; };
    s.controls.addText('Moved'); assert.equal(s.menuNode.itemCount, 0); assert.equal(s.childA.itemCount, 1); assert.equal(only(s.log, 'parse')[0][1], 5);
    // 제목/머리도 색 조회 뒤 현재 칸을 읽는다.
    const t = controlsScene(); t.state.entries[2] = 6; t.on.read = (key) => { if (key === 'MenuTitleBGColor') t.state.index = 2; }; Object.assign(t.childB, { menuFlags: FANCY_MENU, title: 4 }); t.controls.addTitle('T');
    assert.deepEqual(only(t.log, 'titleParse')[0].slice(1), [4, '~3~E~[C.31]~[B.32]T~.']);
});

test('설정 경계가 없으면 색 조회에 도달할 때 거부하고 구분선과 include false 경로는 설정 없이 동작한다', () => {
    const s = controlsScene({ omit: ['readInt'] });
    assert.throws(() => s.controls.addText('x'), (error) => error instanceof TypeError && /ReadInt 경계 필요/.test(error.message)); assert.throws(() => s.controls.addChecked(true, 'x', 1), /ReadInt/); assert.throws(() => s.controls.addTitle('x'), /ReadInt/); assert.throws(() => s.controls.addSubmenu('x', 0), /ReadInt/);
    // 비활성 항목도 색을 먼저 읽으므로 설정 경계가 없으면 거부하고 항목은 추가되지 않는다.
    assert.throws(() => s.controls.addText('off', 1, 0, true, false), /ReadInt/); assert.throws(() => s.controls.addSubmenu('off', 0, false), /ReadInt/); assert.equal(s.menuNode.itemCount, 0);
    // 구분선(선두 생략)과 include false 는 조회가 없으므로 설정 경계가 없어도 정상이다.
    s.controls.addSeparator(); s.controls.addText('x', 1, 0, false); s.controls.addChecked(true, 'x', 1, 0, false); assert.equal(s.menuNode.itemCount, 0);
});

test('noMenus: 실제 메뉴 생성/소멸 개수가 0 인지만 본다', () => {
    const s = controlsScene(); assert.equal(s.controls.noMenus(), true); s.state.instances = 1; assert.equal(s.controls.noMenus(), false);
    s.state.instances = 0xffffffff; assert.equal(s.controls.noMenus(), false); s.state.index = 0; s.state.instances = 0; assert.equal(s.controls.noMenus(), true);
});

test('bindMenuGumpControlConfig: 설정 인터페이스의 ReadInt 값만 홀더에 쓰고 변경 여부는 버린다', () => {
    const calls = []; const hooks = {}; const config = { readInt: (key, current) => { calls.push([key, current]); return key === 'A' ? { changed: true, value: 0x1ffffffff } : { changed: false, value: current }; } };
    bindMenuGumpControlConfig(hooks, config);
    const holder = { value: 0 }; hooks.readInt('A', holder); assert.equal(holder.value, -1); const other = { value: 8 }; hooks.readInt('B', other); assert.equal(other.value, 8); assert.deepEqual(calls, [['A', 0], ['B', 8]]);
    // 짝수/음수 값도 그대로이고 33비트 이상은 하위 DWORD 의 signed 값이다.
    const wide = { value: 0 }; config.readInt = () => ({ changed: true, value: 0x100000006 }); hooks.readInt('C', wide); assert.equal(wide.value, 6);
});
