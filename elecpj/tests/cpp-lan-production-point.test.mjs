// 생산 내용물 TYPE·표시 상태와 이미지 적중점의 원본 순서를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { InventoryItemNode } from '../../webpj/www/ui/inventory-gump.js';
import { ImageGumpNode } from '../../webpj/www/ui/image-gump.js';
import { findCppLanProductionPoint } from '../tools/cpp-lan-production-point.mjs';

// 실제 파생 노드와 내용물 바이트를 공유하는 작은 조회 장면이다.
function scene() {
    const item = new InventoryItemNode(); Object.assign(item, { flags: 1, content: 9, child: 2 });
    const icon = new ImageGumpNode(), nodes = new Map([[1, item], [2, icon]]), raw = new Uint8Array(32); raw[18] = 133;
    const root = { createState: () => ({ entries: [0, 1, 2] }), node: token => nodes.get(token), collection: () => ({ bounds: () => ({ left: 10, top: 20, right: 16, bottom: 26 }) }) };
    return { item, root, pool: { slot: sid => { assert.equal(sid, 9); return raw; } } };
}

test('생산 항목 중심을 우선하고 투명하면 첫 실제 불투명 화소를 찾는다', () => {
    const s = scene(); let hit = { hit: (_, x, y) => x === 3 && y === 3 };
    assert.deepEqual(findCppLanProductionPoint(s.root, s.pool, hit, 133), { x: 13, y: 23 });
    hit = { hit: (_, x, y) => (x === 4 && y === 1) || (x === 1 && y === 2) };
    assert.deepEqual(findCppLanProductionPoint(s.root, s.pool, hit, 133), { x: 14, y: 21 });
    assert.equal(findCppLanProductionPoint(s.root, s.pool, hit, 82), null);
    s.item.flags = 0x10001; assert.equal(findCppLanProductionPoint(s.root, s.pool, hit, 133), null);
    s.item.flags = 0; assert.equal(findCppLanProductionPoint(s.root, s.pool, hit, 133), null);
});
