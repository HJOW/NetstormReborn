// 실제 메뉴 노드의 표시·자식·조각과 항목 좌표 조회를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { MenuGumpNode } from '../../webpj/www/ui/menu-gump.js';
import { findCppLanMenuPoint } from '../tools/cpp-lan-menu-point.mjs';

// 실제 메뉴 노드와 조각 표를 사용하는 독립 조회 장면이다.
function scene() {
    const menu = new MenuGumpNode(); Object.assign(menu, { flags: 1, parent: 2, itemCount: 2, width: 100, height: 30 });
    menu.offsets.set([0, 12]); menu.heights.set([12, 18]); menu.items[0].styled = 1; menu.items[1].command = 0x02000060; menu.items[1].parameter = 0x007b3a9c;
    const nodes = new Map([[1, menu], [2, { flags: 1, parent: 0 }]]), fragments = new Map([[1, { text: Uint8Array.of(67, 111, 110, 0), next: 2 }], [2, { text: Uint8Array.of(115, 116, 114, 117, 99, 116, 0), next: 0 }]]);
    const root = { createState: () => ({ entries: [0, 1, 2] }), node: token => nodes.get(token), collection: () => ({ position: () => ({ x: 20, y: 30 }) }) };
    return { menu, nodes, fragments, root };
}

test('보이는 실제 메뉴의 스타일 문자열과 명령/인자로 행 중앙을 찾는다', () => {
    const s = scene();
    assert.deepEqual(findCppLanMenuPoint(s.root, s.fragments, { label: 'Construct' }), { x: 70, y: 36 });
    assert.deepEqual(findCppLanMenuPoint(s.root, s.fragments, { command: 0x02000060, parameter: 0x007b3a9c }), { x: 70, y: 51 });
    s.menu.menuFlags = 0x40000; s.menu.itemWidth = 40;
    assert.deepEqual(findCppLanMenuPoint(s.root, s.fragments, { label: 'Construct' }), { x: 40, y: 45 });
    assert.deepEqual(findCppLanMenuPoint(s.root, s.fragments, { command: 0x02000060, parameter: 0x007b3a9c }), { x: 80, y: 45 });
});

test('숨긴 부모와 삭제 예약은 제외하고 손상된 조각·부모 체인은 거부한다', () => {
    const s = scene(); s.nodes.get(2).flags = 0;
    assert.equal(findCppLanMenuPoint(s.root, s.fragments, { label: 'Construct' }), null);
    s.nodes.get(2).flags = 0x10001;
    assert.equal(findCppLanMenuPoint(s.root, s.fragments, { label: 'Construct' }), null);
    s.nodes.get(2).flags = 1; s.fragments.get(2).next = 1;
    assert.throws(() => findCppLanMenuPoint(s.root, s.fragments, { label: 'Construct' }), /순환/u);
    s.fragments.get(2).next = 0; s.nodes.get(2).parent = 1;
    assert.throws(() => findCppLanMenuPoint(s.root, s.fragments, { label: 'Construct' }), /순환/u);
});
