// 실제 배포 타이틀과 표시기의 부분 갱신/투명 UI 계약을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { decodeMenuTitle, menuTitleLayer, menuTitleMask, paintMenuTitle } from '../www/render/menu-title-color.js';
import { IndexedSurface } from '../www/render/indexed-surface.js';
import { IndexedPresenter } from '../www/render/presenter.js';
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../www/render/gump-draw.js';
import { buildRgbaLookup } from '../www/assets/palette.js';
import { buildMenuResources, MENU_ASSET_PATHS } from '../www/assets/menu-assets.js';
import { CURSOR_PATHS } from '../www/ui/cursor.js';
import { Netstorm } from '../www/netstorm.js';

// 색 변환/부분 갱신은 실제 표시기에 맡기고 Canvas 장치만 기록한다.
function scene(width = 6, height = 4) {
    const doc = { createElement: () => ({ getContext: () => ({ createImageData: (w, h) => ({ data: new Uint8ClampedArray(w * h * 4) }), putImageData() {}, drawImage() {} }) }) }; // 외부 Canvas 경계다.
    const presenter = new IndexedPresenter(doc), surface = new IndexedSurface(width, height), context = { setTransform() {}, drawImage() {} }; // 실제 표시기/표면이다.
    const layout = { canvasWidth: width, canvasHeight: height }, palette = new Uint8Array(768); // 검은 팔레트는 RGB 덮임을 분명하게 구별한다.
    presenter.setPalette(palette); surface.fill(7); presenter.present(context, surface, layout, true);
    const colors = buildRgbaLookup(Uint8Array.from({ length: 768 }, (_, i) => [0x12, 0x34, 0x56][i % 3])); // 호스트 바이트 순서에 맞춘 기대 RGB다.
    const title = { width: 3, height: 2, colors: new Uint32Array(6).fill(colors[0]) }; // 팔레트에 없는 별도 색이다.
    return { presenter, surface, context, layout, title };
}

test('타이틀 실제1278×960 RGB와 잘린/32비트 BMP 거부', () => {
    const bytes = fs.readFileSync(new URL('../www/data/d/titleMenu2x.bmp', import.meta.url)), image = decodeMenuTitle(bytes); // 배포와 같은 실제 파일이다.
    assert.deepEqual([image.width, image.height], [1278, 960]); assert.ok(new Set(image.colors).size > 100000);
    assert.throws(() => decodeMenuTitle(bytes.subarray(0, 100)), /픽셀 잘림/);
    bytes[28] = 32; assert.throws(() => decodeMenuTitle(bytes), /24비트/);
});

test('같은 색 번호 UI의 부분 갱신도 RGB를 가리고 투명 글리프는 보존', () => {
    const s = scene(), { surface, title, presenter, context, layout } = s; // 최초 색 번호 사본이 이미 있는 표시기다.
    paintMenuTitle(surface.pixels, 6, 4, title, { x: 0, y: 0 }, 4, surface.bounds);
    presenter.present(context, surface, layout, true); assert.equal(presenter.imageWords[7], title.colors[0]);
    const state = new GumpDrawState(); setGumpDrawClip(state, surface.bounds); // 실제 UI 클립이다.
    const target = new GumpPixelTarget(surface.pixels, 6, 4, state); // 메뉴/팝업과 같은 출력 경로다.
    target.fill({ left: 1, top: 1, right: 2, bottom: 2 }, 7);
    target.image({ width: 2, height: 1, indices: new Uint8Array([7, 7]), opacity: new Uint8Array([0, 255]) }, { x: 2, y: 1 });
    presenter.present(context, surface, layout, true, { left: 1, top: 1, right: 4, bottom: 2 });
    assert.equal(presenter.imageWords[7], presenter.lookup[7]); assert.equal(presenter.imageWords[8], title.colors[0]); assert.equal(presenter.imageWords[9], presenter.lookup[7]);
    assert.equal(presenter.imageWords[0], title.colors[0]); assert.ok(surface.pixels.every((value) => value === 7));
    surface.fill(7); presenter.present(context, surface, layout, true); assert.ok(presenter.imageWords.every((value) => value === presenter.lookup[7]));
});

test('양끝 잘림·pitch·독립 복사본과 같은 메모리 보기의 수명 구별', () => {
    const pixels = new Uint8Array(12), image = { width: 6, height: 2, colors: Uint32Array.from({ length: 12 }, (_, i) => i + 1) }; // 패딩 포함 표면이다.
    paintMenuTitle(pixels, 6, 2, image, { x: -1, y: 0 }, 2, { left: 0, top: 0, right: 4, bottom: 2 });
    const result = new Uint32Array(8); menuTitleLayer(pixels).composite(result, 4); // 출력은 패딩을 제외한다.
    assert.deepEqual([...result], [2, 3, 4, 5, 8, 9, 10, 11]);
    assert.equal(menuTitleLayer(pixels.slice()), null); assert.equal(menuTitleMask(pixels.subarray()), menuTitleMask(pixels));
    assert.equal(menuTitleMask(pixels.subarray(1)), null);
});

test('체크 채움·원시 복사·선이 실제로 쓴 픽셀만 RGB를 가림', () => {
    const { surface, title } = scene(); paintMenuTitle(surface.pixels, 6, 4, title, { x: 0, y: 0 }, 4, surface.bounds);
    const state = new GumpDrawState(); setGumpDrawClip(state, surface.bounds);
    const target = new GumpPixelTarget(surface.pixels, 6, 4, state), mask = menuTitleMask(surface.pixels); // 같은 실제 UI 가림이다.
    target.fill({ left: 0, top: 0, right: 2, bottom: 2 }, 7, true); assert.equal(mask[0], 255); assert.equal(mask[1], 0); assert.equal(mask[6], 0); assert.equal(mask[7], 255);
    target.rawBitmap(new Uint8Array([7, 7]), 2, 0, { x: 2, y: 1 }, { x: 2, y: 2 }, surface.bounds); assert.deepEqual([...mask.slice(14, 16)], [0, 0]);
    surface.drawLines([{ x1: 4, y1: 0, x2: 4, y2: 3, color: 7 }]); assert.ok([4, 10, 16, 22].every((at) => mask[at] === 0));
});

test('원본 GIF만 있는 자산 묶음도 메뉴 자원 생성 가능', () => {
    const files = new Map(); // 고해상도 파일만 제외한 기존 자산 구성이다.
    // 메뉴에 필요한 기존 파일만 실제 배포본에서 읽는다.
    for (const file of [...Object.values(MENU_ASSET_PATHS), ...Object.values(CURSOR_PATHS)]) if (file !== MENU_ASSET_PATHS.titleColor) files.set(file, fs.readFileSync(new URL(`../www/data/${file}`, import.meta.url)));
    const resources = buildMenuResources(files); assert.equal(resources.titleColor, null); assert.deepEqual([resources.title.width, resources.title.height], [639, 480]);
});

test('메뉴에서 실제 게임 DIB 출력으로 전환하면 이전 RGB가 남지 않음', () => {
    const s = scene(), app = new Netstorm(); // 현재 메뉴 표면을 장기 앱에 그대로 빌린다.
    paintMenuTitle(s.surface.pixels, 6, 4, s.title, { x: 0, y: 0 }, 4, s.surface.bounds);
    app._surface = s.surface; app._presenter = s.presenter; app._layout = { logicalWidth: 6, logicalHeight: 4, visible: false };
    app._presentClientScreen(s.surface.bounds, { width: 6, height: 4, pitch: 8, pixels: new Uint8Array(32).fill(7) });
    s.presenter.present(s.context, s.surface, s.layout, true);
    assert.ok(s.presenter.imageWords.every((value) => value === s.presenter.lookup[7]));
});
