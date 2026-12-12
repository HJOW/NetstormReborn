// 선택형 표시 출력이 기본 웹 픽셀 경로와 수명을 보존하는지 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { IndexedPresenter } from '../www/render/presenter.js';
import { IndexedSurface } from '../www/render/indexed-surface.js';

// 미처리 출력은 기존 팔레트 변환·최근접 그리기를 그대로 실행한다.
test('표시 출력 경계: 미처리 시 기존 Canvas 경로와 입력을 보존한다', () => {
    const uploads = [], draws = [], outputs = [], sourceContext = { createImageData: (width, height) => ({ data: new Uint8ClampedArray(width * height * 4) }), putImageData: (...args) => uploads.push(args) };
    const document = { createElement: () => ({ width: 0, height: 0, getContext: () => sourceContext }) }, context = { setTransform() {}, drawImage: (...args) => draws.push(args) };
    let released = 0; const output = { present: (...args) => { outputs.push(args); return false; }, release: () => { released++; } };
    const presenter = new IndexedPresenter(document, 'nearest', output), palette = new Uint8Array(768), surface = new IndexedSurface(4, 3), layout = { canvasWidth: 8, canvasHeight: 6 };
    palette[3] = 255; presenter.setPalette(palette); surface.fill(1); presenter.present(context, surface, layout, true);
    assert.equal(uploads.length, 1); assert.equal(outputs.length, 1); assert.equal(outputs[0][0], context); assert.equal(outputs[0][1], presenter.source); assert.equal(outputs[0][2], layout);
    assert.deepEqual(draws[0].slice(1), [0, 0, 8, 6]); assert.ok(presenter.imageWords.every(value => value === presenter.lookup[1]));
    presenter.release(); presenter.release(); assert.equal(released, 1);
});

// 출력이 완료한 경우에만 기존 Canvas 경로를 실행하지 않는다.
test('표시 출력 경계: 처리된 프레임과 잘못된 장치 계약', () => {
    const sourceContext = { createImageData: (width, height) => ({ data: new Uint8ClampedArray(width * height * 4) }), putImageData() {} };
    const document = { createElement: () => ({ width: 0, height: 0, getContext: () => sourceContext }) }, context = { setTransform: () => assert.fail('기본 출력 호출'), drawImage: () => assert.fail('기본 출력 호출') };
    let calls = 0; const presenter = new IndexedPresenter(document, 'sharp', { present: () => { calls++; return true; }, release() {} });
    presenter.setPalette(new Uint8Array(768)); presenter.present(context, new IndexedSurface(4, 3), { canvasWidth: 8, canvasHeight: 6 }, true); assert.equal(calls, 1);
    assert.throws(() => new IndexedPresenter(document, 'sharp', {}), TypeError); presenter.release();
});

// 별도 출력 실패 직후에는 변경 사각형 밖의 옛 처리 결과까지 기본 픽셀로 되돌린다.
test('표시 출력 복귀: 첫 기본 프레임은 전체, 그다음은 다시 변경 영역만 그린다', () => {
    const draws = [], sourceContext = { createImageData: (width, height) => ({ data: new Uint8ClampedArray(width * height * 4) }), putImageData() {} };
    const document = { createElement: () => ({ width: 0, height: 0, getContext: () => sourceContext }) }, context = { setTransform() {}, drawImage: (...args) => draws.push(args) };
    let handled = true; const presenter = new IndexedPresenter(document, 'nearest', { present: () => handled, release() {} }), surface = new IndexedSurface(4, 3), layout = { canvasWidth: 8, canvasHeight: 6 }, dirty = { left: 1, top: 1, right: 2, bottom: 2 };
    presenter.setPalette(new Uint8Array(768)); presenter.present(context, surface, layout, true); assert.deepEqual(draws, []);
    handled = false; presenter.present(context, surface, layout, true, dirty); assert.deepEqual(draws[0].slice(1), [0, 0, 8, 6]);
    presenter.present(context, surface, layout, true, dirty); assert.deepEqual(draws[1].slice(1), [1, 1, 1, 1, 2, 2, 2, 2]); presenter.release();
});
