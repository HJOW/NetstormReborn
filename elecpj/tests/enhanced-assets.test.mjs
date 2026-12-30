// 18차 향상된 에셋의 두 배 층·그림·옵션·IPC 검사다(elecpj, E3015). 실행: node --test elecpj/tests/enhanced-assets.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { drawIndexedImage } from '../../webpj/www/render/indexed-surface.js';
import { drawScaledVfxImage, drawTranslatedVfxImage } from '../../webpj/www/render/vfx-transform.js';
import { scrollScreenPixels } from '../../webpj/www/render/screen.js';
import { copyDrawSurface, drawLayerFor, nameDrawImage, setDrawObserver, trackDrawBuffer, watchDrawSurface } from '../../webpj/www/render/draw-observer.js';
import { ShapeDatabase } from '../../webpj/www/assets/shapes.js';
import { EnhancedDrawing, EnhancedPicture, ditherCells } from '../src/platform/enhanced-assets.js';
import { EnhancedOutput } from '../src/platform/enhanced-output.js';
import { createUpscaleMenuExtensions } from '../src/platform/upscale-menu.js';
import { readEnhancedOption, writeEnhancedOption } from '../src/host/options-codec.js';
// CommonJS 모듈을 불러오기 위한 require 함수이다.
const require = createRequire(import.meta.url);
// 시험 대상인 향상 에셋 묶음 관리자와 IPC 처리기 생성 함수이다.
const { EnhancedPack, makeEnhancedHandlers } = require('../main/enhanced-ipc.js');
// 게임 자료 루트와 요청 파일 경로를 구하는 함수들이다.
const { contentRoots, resolveRequestFile } = require('../main/app-paths.js');
// 묶음 manifest 검증 함수이다.
const { verifyEnhancedPack } = require('../main/enhanced-pack-verify.js');
// 저장소 루트 디렉터리의 절대 경로이다.
const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');

// 색 번호 n 이 0xff000000+n 인 표시 색표다. 결과 색만 보고 번호를 알 수 있다.
const lookup = Uint32Array.from({ length: 256 }, (_, i) => 0xff000000 + i);
// 모든 칸이 불투명한 원본 그림과, 칸마다 다른 번호를 가진 두 배 그림을 만든다.
const solid = (width, height, value) => ({ width, height, indices: new Uint8Array(width * height).fill(value), opacity: new Uint8Array(width * height).fill(255) });
// 한 가지 셰이프만 가진 묶음 대역이다.
const assetsOf = (shape, picture = null, cells = null) => ({ shape: () => shape, picture: () => picture, cells: () => cells, title: image => new EnhancedPicture(image.width, image.height, image.colors) });
// 관찰자를 넣고 표면을 감시하며 끝나면 원래대로 돌린다.
function scene(t, assets, width = 8, height = 6) {
    const drawing = new EnhancedDrawing(), previous = setDrawObserver(drawing), pixels = new Uint8Array(width * height); t.after(() => setDrawObserver(previous));
    watchDrawSurface(pixels, width, height); drawing.use(assets);
    const output = new Uint32Array(width * height * 4);
    const compose = () => { drawLayerFor(pixels).compose(pixels, width, lookup, null, output, { left: 0, top: 0, right: width, bottom: height }); return output; };
    // 논리 칸 (x, y)의 2×2 결과를 번호로 읽는다.
    const cell = (x, y) => { const at = (y * width * 2 + x) * 2; return [output[at], output[at + 1], output[at + width * 2], output[at + width * 2 + 1]].map(color => color - 0xff000000); };
    return { drawing, pixels, compose, cell, width, height };
}
// 셰이프 출처를 가진 그림으로 등록한다.
const name = (drawing, image) => { drawing.nameShape(image, { bytes: { length: 1 } }, 0, 0); return image; };

test('두 배 그림의 칸을 쓰고, 나중에 다른 경로가 덮은 칸은 논리 색으로 표시한다', t => {
    const doubled = { width: 4, height: 4, indices: Uint8Array.from({ length: 16 }, (_, i) => 100 + i), opacity: new Uint8Array(16).fill(255) }, s = scene(t, assetsOf(doubled));
    drawIndexedImage(s.pixels, 8, 6, name(s.drawing, solid(2, 2, 9)), 3, 1); s.compose();
    assert.deepEqual(s.cell(3, 1), [100, 101, 104, 105]); assert.deepEqual(s.cell(4, 2), [110, 111, 114, 115]); assert.deepEqual(s.cell(2, 1), [0, 0, 0, 0]);
    assert.equal(s.pixels[8 + 3], 9); // 논리 화면은 원본 그대로다.
    s.pixels[8 + 3] = 77; s.compose(); assert.deepEqual(s.cell(3, 1), [77, 77, 77, 77]);
});

test('그림자는 두 배 층의 색을 변환하고, 뒤집은 그림은 두 배 표본도 뒤집는다', t => {
    const doubled = { width: 4, height: 4, indices: Uint8Array.from({ length: 16 }, (_, i) => 100 + i), opacity: new Uint8Array(16).fill(255) }, s = scene(t, assetsOf(doubled)), image = name(s.drawing, solid(2, 2, 9));
    const next = Uint8Array.from({ length: 256 }, (_, i) => i + 1 & 255);
    drawIndexedImage(s.pixels, 8, 6, image, 0, 0); drawIndexedImage(s.pixels, 8, 6, image, 0, 0, undefined, next, true); s.compose();
    assert.deepEqual(s.cell(0, 0), [101, 102, 105, 106]); assert.equal(s.pixels[0], 10);
    const frame = { special: false, rect: { left: 0, top: 0, right: 1, bottom: 1 } }, clip = { left: 0, top: 0, right: 8, bottom: 6 };
    drawScaledVfxImage(s.pixels, 8, 6, image, frame, { x: 5, y: 3 }, -0x10000, 0x10000, clip); s.compose();
    assert.deepEqual(s.cell(4, 3), [103, 102, 107, 106]); assert.deepEqual(s.cell(5, 3), [101, 100, 105, 104]);
    drawTranslatedVfxImage(s.pixels, 8, 6, image, frame, { x: 5, y: 3 }, -0x10000, 0x10000, clip, next); s.compose();
    assert.deepEqual(s.cell(4, 3), [104, 103, 108, 107]);
});

test('화면 이동과 표면 복사는 두 배 층도 같은 거리로 옮긴다', t => {
    const doubled = { width: 4, height: 4, indices: Uint8Array.from({ length: 16 }, (_, i) => 100 + i), opacity: new Uint8Array(16).fill(255) };
    for (const [dx, dy] of [[1, 1], [-2, -1], [1, -1]]) { // 겹친 영역의 네 방향 복사 순서를 확인한다.
        const s = scene(t, assetsOf(doubled)); drawIndexedImage(s.pixels, 8, 6, name(s.drawing, solid(2, 2, 9)), 3, 2);
        scrollScreenPixels(s.pixels, 8, 8, 6, 0, 0, 8, 6, dx, dy); s.compose();
        assert.deepEqual(s.cell(3 - dx, 2 - dy), [100, 101, 104, 105], `${dx},${dy}`); assert.deepEqual(s.cell(4 - dx, 3 - dy), [110, 111, 114, 115], `${dx},${dy}`);
    }
    const s = scene(t, assetsOf(doubled)), wide = new Uint8Array(12 * 6); watchDrawSurface(wide, 12, 6);
    drawIndexedImage(wide, 12, 6, name(s.drawing, solid(2, 2, 9)), 3, 2);
    // 넓게 그린 행의 앞 8칸을 시험 화면에 옮긴다.
    for (let y = 0; y < 6; y += 1) s.pixels.set(wide.subarray(y * 12, y * 12 + 8), y * 8);
    copyDrawSurface(wide, 12, s.pixels, 8, { left: 0, top: 0, right: 8, bottom: 6 }); s.compose();
    assert.deepEqual(s.cell(4, 3), [110, 111, 114, 115]);
});

test('RGB 그림은 화면 팔레트가 그림과 같은 번호만 쓰고, 움직이는 구름은 처음 위치의 칸을 따라간다', t => {
    const palette = lookup.slice(); palette[5] = 0xff123456;
    const picture = new EnhancedPicture(4, 4, new Uint32Array(16).fill(0xff00ff00), palette), s = scene(t, assetsOf(null, picture)), image = nameDrawImage(solid(2, 2, 4), 'd\\Bulf.gif');
    image.indices[1] = 5; drawIndexedImage(s.pixels, 8, 6, image, 0, 0); const output = s.compose();
    assert.equal(output[0], 0xff00ff00); assert.equal(output[2], 0xff000005); // 팔레트가 다른 5번 칸은 논리 색이다.
    const cloud = Uint8Array.of(1, 2, 3, 4), values = Uint32Array.of(0x0a0a0a0a, 0x14141414, 0x1e1e1e1e, 0x28282828), origin = trackDrawBuffer(cloud.buffer, 'd/gifcloud.gif', 4);
    s.drawing.use(assetsOf(null, null, values)); cloud.copyWithin(0, 1); origin.copyWithin(0, 1);
    drawIndexedImage(s.pixels, 8, 6, { width: 4, height: 1, indices: cloud, opacity: new Uint8Array(4).fill(1) }, 0, 0); s.compose();
    assert.deepEqual(s.cell(0, 0), [20, 20, 20, 20]); assert.deepEqual(s.cell(2, 0), [40, 40, 40, 40]);
});

test('구름은 원본이 쓰는 번호만으로 나타내고, 꺼진 관찰자는 층을 만들지 않는다', async t => {
    const picture = new EnhancedPicture(4, 2, Uint32Array.of(0xff000010, 0xff000010, 0xff0000f0, 0xff0000f0, 0xff000010, 0xff000010, 0xff0000f0, 0xff0000f0), lookup);
    assert.deepEqual([...await ditherCells(picture, Uint8Array.of(16, 240))], [0x10101010, 0xf0f0f0f0]);
    const s = scene(t, null); assert.equal(drawLayerFor(s.pixels), null);
    drawIndexedImage(s.pixels, 8, 6, solid(2, 2, 9), 0, 0); assert.equal(s.pixels[0], 9);
    s.drawing.use(assetsOf(null)); assert.equal(drawLayerFor(new Uint8Array(48)), null); // 독립 버퍼는 층이 없다.
});

test('저장소의 실제 묶음은 게임 자료로 검증되고 모든 셰이프가 원본의 정확히 두 배다', () => {
    const roots = contentRoots({ isPackaged: false }), pack = new EnhancedPack({ directory: roots.enhanced, data: roots.data, record: reason => assert.fail(reason) });
    const address = 'netstorm-app://game/enhanced/shapes.nsep', open = () => resolveRequestFile(address, { ...roots, enhanced: pack.directory });
    assert.equal(pack.available(), true); assert.equal(open(), null); // 검증 전에는 주소가 열리지 않는다.
    const result = pack.load(); assert.equal(result.usable, true, result.reason); assert.equal(open(), path.join(roots.enhanced, 'shapes.nsep'));
    assert.equal(resolveRequestFile('netstorm-app://game/enhanced/..%2f..%2fREADME.md', { ...roots, enhanced: pack.directory }), null);
    // 목록의 소문자 표기가 실제 파일의 대소문자로 바뀐다.
    assert.equal(result.sources['cursors/rt_cursor_10.bin'], 'cursors/RT_CURSOR_10.bin');
    // 목록의 파일 표기가 실제 파일 이름과 대소문자까지 같은지 확인한다.
    for (const file of Object.values(result.sources)) assert.ok(fs.readdirSync(path.join(roots.data, path.dirname(file))).includes(path.basename(file)), file);
    const database = new ShapeDatabase(new Uint8Array(fs.readFileSync(path.join(roots.data, 'd', '_shapes.shp'))));
    return import('../src/platform/enhanced-pack.js').then(({ parseEnhancedShapePack, decodeEnhancedShape }) => {
        const shapes = parseEnhancedShapePack(new Uint8Array(fs.readFileSync(path.join(roots.enhanced, 'shapes.nsep')))); assert.ok(shapes.entries.size > 3000);
        // 묶음의 모든 그림 크기가 원본 프레임의 두 배인지 확인한다.
        for (const { block, frame, width, height } of shapes.entries.values()) { const { rect } = database.frame(block, frame); assert.deepEqual([width, height], [(rect.right - rect.left + 1) * 2, (rect.bottom - rect.top + 1) * 2], `${block}:${frame}`); }
        assert.ok(decodeEnhancedShape(shapes, 0, [...shapes.entries.values()].find(entry => entry.block === 0).frame));
    });
});

test('묶음 IPC는 최상위 문서의 인수 없는 호출만 받고, 실패 사유를 한 번만 기록한다', t => {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-enhanced-ipc-')), reasons = []; t.after(() => fs.rmSync(directory, { recursive: true, force: true }));
    const pack = new EnhancedPack({ directory, data: directory, record: reason => reasons.push(reason) }), trusted = { ok: true }, handlers = makeEnhancedHandlers({ pack, isTrustedSender: event => event === trusted });
    handlers.available(trusted); assert.deepEqual(trusted.returnValue, { ok: true, value: false });
    assert.equal(handlers.load({}).ok, false); assert.equal(handlers.load(trusted, '../x').ok, false);
    assert.equal(handlers.load(trusted).value.reason, 'absent'); handlers.load(trusted); assert.deepEqual(reasons, ['absent']); assert.equal(verifyEnhancedPack(directory, directory).usable, false);
});

// 캔버스 대역이다. 크기와 그리기 호출만 기록한다.
const fakeDocument = () => ({ defaultView: { performance }, createElement: () => ({ width: 0, height: 0, getContext() { return { createImageData: (width, height) => ({ data: new Uint8ClampedArray(width * height * 4) }), putImageData() {}, drawImage() {} }; } }) });

test('두 배 출력: 저장 선택을 적용하고, 출력이 논리 크기보다 클 때만 만들며, 실패하면 원본으로 남는다', async t => {
    const previous = setDrawObserver(null); t.after(() => setDrawObserver(previous));
    let saved = true, redraws = 0; const errors = [], host = { available: () => true, read: () => saved, write: value => { saved = value; }, load: async () => ({}) };
    const output = new EnhancedOutput(fakeDocument(), { host, redraw: () => { redraws += 1; }, report: error => errors.push(error), load: async () => assetsOf(null) });
    await output.start(); assert.equal(output.active, true); assert.equal(redraws, 1);
    const pixels = new Uint8Array(48).fill(3), surface = { width: 8, height: 6, pixels }, source = { width: 8, height: 6 }, frame = { surface, lookup, changed: true, dirty: null }; watchDrawSurface(pixels, 8, 6);
    assert.equal(output.compose(source, { canvasWidth: 8, canvasHeight: 6 }, frame), null);
    assert.equal(output.compose(source, { canvasWidth: 16, canvasHeight: 12 }, frame).exact, true);
    const reduced = output.compose(source, { canvasWidth: 12, canvasHeight: 9 }, frame); assert.deepEqual([reduced.exact, reduced.canvas.width, reduced.canvas.height], [false, 12, 9]);
    assert.equal(output.compose(source, { canvasWidth: 32, canvasHeight: 24 }, frame).canvas.width, 16);
    assert.equal(await output.setEnabled(false), true); assert.deepEqual([saved, output.active, output.compose(source, { canvasWidth: 16, canvasHeight: 12 }, frame)], [false, false, null]);
    output.dispose(); assert.equal(setDrawObserver(null), null);
    const broken = new EnhancedOutput(fakeDocument(), { host: { ...host, read: () => true }, report: error => errors.push(error), load: async () => { throw new Error('outputMissing'); } });
    await broken.start(); assert.deepEqual([broken.requested, broken.active, broken.available, errors.at(-1).message], [true, false, false, 'outputMissing']); broken.dispose();
});

test('옵션 행은 공용 번역 표와 같은 여섯 언어 문구이고, enhancedAssets 키로 저장한다', () => {
    const table = JSON.parse(fs.readFileSync(path.join(ROOT, 'assets', 'lang', 'european-overrides.json'), 'utf8')), chosen = [];
    const enhanced = { requested: false, available: true, setEnabled: value => { chosen.push(value); return Promise.resolve(true); } };
    const extensions = createUpscaleMenuExtensions(), app = language => ({ _gameData: { language }, _presenter: { output: { state: 'supported', probe: () => true, requested: false, enhanced } } });
    const row = language => extensions['presentation.options'](app(language)).at(-1);
    // 독일어·프랑스어·스페인어 메뉴 문구가 번역표와 같은지 확인한다.
    for (const language of ['german', 'french', 'spanish']) assert.equal(row(language).label, table[language]['Use Enhanced Assets']);
    // 한국어·일본어 메뉴 문구가 번역 파일에 있는지 확인한다.
    for (const language of ['korean', 'japanese']) assert.ok(fs.readFileSync(path.join(ROOT, 'assets', 'lang', language, 'xlat.' + language), 'utf8').includes(row(language).label), language);
    assert.deepEqual([row('english').label, row('english').checked, row('english').enabled], ['Use Enhanced Assets', false, true]);
    assert.equal(extensions['presentation.optionTell'](app('english'), row('english').target), true); assert.deepEqual(chosen, [true]);
    enhanced.available = false; assert.equal(row('english').enabled, false); enhanced.requested = true; assert.deepEqual([row('english').enabled, row('english').target], [true, 'Patch1101.ElectronEnhanced(0)']);
    const bytes = writeEnhancedOption(null, true); assert.equal(readEnhancedOption(bytes), true); assert.equal(readEnhancedOption(null), false); assert.equal(readEnhancedOption(writeEnhancedOption(bytes, false)), false);
    assert.throws(() => writeEnhancedOption(null, 1), TypeError);
});
