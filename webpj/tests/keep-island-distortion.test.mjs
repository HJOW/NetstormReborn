// 21차 캠페인의 적 그리기(색 섞기·배율·물결)를 실제 그림으로 확인한다. (2026-12-29 E3057)
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { openKeepIsland, stages } from './keep-island-support.mjs';
import { game } from './campaign-visual-session-support.mjs';
import { KeepIslandDistortion, buildTintMap } from '../www/render/keep-island-distortion.js';
import { SpritePixelTarget, SpriteShapeMode } from '../www/render/sprite-draw.js';

// 회색 단계 팔레트이다(번호 = 밝기).
const gray = Uint32Array.from({ length: 256 }, (_value, index) => index | (index << 8) | (index << 16));

test('색 섞기: 팔레트에서 가장 가까운 번호로 바꾸고 투명 번호는 만들지도 바꾸지도 않는다', () => {
    const map = buildTintMap(gray, [100, 100, 100], 0.5); assert.equal(map[0], 50); assert.equal(map[200], 150); assert.equal(map[255], 255);
    assert.equal(buildTintMap(gray, [255, 255, 255], 1)[10], 10);
});

test('일그러진 그리기: 겉모습이 있는 적만 바뀌고 계산한 사각형 안에만 그린다', () => {
    const run = openKeepIsland('KeepIsland1', { stage: { waves: [[{ unit: 'bulf', tier: 4, count: 1, gap: 1, delay: 0, path: 0 }]] } });
    try {
        run.island.startNow(); run.step(4); const sid = run.island.enemies[0], enemy = run.at(sid), view = new DataView(run.pool.slot(sid).buffer, run.pool.slot(sid).byteOffset, 50);
        const distortion = new KeepIslandDistortion(run.owner.core, game.shapes, (id) => run.island.look(id)); assert.equal(distortion.of(sid), null); distortion.setPalette(gray);
        assert.equal(distortion.of(run.island.temple), null); assert.equal(distortion.margin(run.island.temple), 0); assert.ok(distortion.margin(sid) > 0);
        const camera = { x: view.getInt16(22, true) - 150, y: view.getInt16(24, true) - 150 }, rects = []; distortion.invalidate((rect) => rects.push(rect), camera, [sid]); assert.equal(rects.length, 1);
        const pixels = new Uint8Array(300 * 300).fill(7), record = run.owner.core.types[enemy.type], clip = { left: 0, top: 0, right: 300, bottom: 300 };
        const target = new SpritePixelTarget(pixels, 300, 300, clip, (type) => ({ database: game.shapes, block: type - 70 }), () => null);
        target.drawDistorted({ type: enemy.type, frame: enemy.frame, position: { x: 150 - record.hotspotX, y: 150 - record.hotspotY }, mode: SpriteShapeMode.plain }, distortion.of(sid));
        const drawn = []; pixels.forEach((value, index) => { if (value !== 7) drawn.push([index % 300, Math.floor(index / 300)]); }); const [rect] = rects;
        assert.ok(drawn.length > 100); assert.ok(drawn.every(([x, y]) => x >= rect.left && x < rect.right && y >= rect.top && y < rect.bottom));
        // 나눠 그려도 한 번에 그린 것과 같다(다시 그리는 영역이 달라도 줄이 어긋나지 않는다).
        const parts = new Uint8Array(300 * 300).fill(7);
        // 화면을 세 띠로 나눠 왜곡 그리기를 해서 한 번에 그린 결과와 비교할 픽셀을 만든다.
        for (const [top, bottom] of [[0, 131], [131, 140], [140, 300]]) new SpritePixelTarget(parts, 300, 300, { left: 0, top, right: 300, bottom }, (type) => ({ database: game.shapes, block: type - 70 }), () => null)
            .drawDistorted({ type: enemy.type, frame: enemy.frame, position: { x: 150 - record.hotspotX, y: 150 - record.hotspotY }, mode: SpriteShapeMode.plain }, distortion.of(sid));
        assert.deepEqual(parts, pixels); assert.equal(stages.tiers.length, 5);
        // 다음 프레임에는 지난 자리도 다시 그리게 한다.
        rects.length = 0; distortion.invalidate((item) => rects.push(item), camera, []); assert.deepEqual(rects, [rect]);
    } finally { run.close(); }
});
