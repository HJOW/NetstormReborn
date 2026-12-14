// 실제 다리 패턴을 펼쳐 목표 거리·동률·기존 점유와 커서 복원을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { findCppLanBridgeReachPoint } from '../tools/cpp-lan-bridge-reach-point.mjs';

// 실제 단일 칸 다리 패턴과 네 후보의 배치 판정을 사용하는 장면이다.
function scene() {
    const drop = { lockDepth: 0, preview: 1, type: 82, argument: 0, direction: 0, legal: 0, x: 0, y: 0 };
    const camera = { x: 1000, y: 800 }, visited = [];
    const cursor = { placement: { imageWidth: 2, imageHeight: 2, hotspotX: 0, hotspotY: 0 }, update: (x, y) => {
        drop.x = (x + camera.x - 1) / 16; drop.y = (y + camera.y - 1) / 11; visited.push([drop.x, drop.y]);
        drop.legal = Math.abs(drop.x - 100) + Math.abs(drop.y - 100) <= 1 ? 1 : 0;
    } };
    const frames = []; frames[82] = { codes: [{ side: 74, variant: 80, number: 1, flags: 0 }] };
    return { cursor, drop, camera, visited, frames, bridgeType: 82, width: 1024, height: 768, targetX: 100, targetY: 100 };
}

test('원본 거리 순서로 새 다리 칸을 찾고 같은 거리면 먼저 찾은 점을 유지한다', () => {
    const s = scene(); s.world = { find: () => 0 };
    assert.deepEqual(findCppLanBridgeReachPoint(s), { x: 601, y: 301 }); assert.deepEqual(s.visited.at(-1), [100, 100]);
    s.world = { find: (x, y) => x === 100 && y === 100 ? 1 : 0 };
    assert.deepEqual(findCppLanBridgeReachPoint(s), { x: 585, y: 301 }); assert.deepEqual(s.visited.at(-1), [99, 100]);
    s.world = { find: () => 1 }; assert.equal(findCppLanBridgeReachPoint(s), null);
    s.drop.lockDepth = 1; const count = s.visited.length; assert.equal(findCppLanBridgeReachPoint(s), null); assert.equal(s.visited.length, count);
});
