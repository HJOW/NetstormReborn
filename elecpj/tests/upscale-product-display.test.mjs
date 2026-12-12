// 실제 Electron 플랫폼 확장의 고해상도 적용·복원과 GPU 손실 복구를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createElectronPlatform } from '../src/platform/game-platform.js';

// 제한된 호스트 API와 주입 GPU 장치만 대역으로 두고 제품 조합 코드를 그대로 사용한다.
function scene(initial = { width: 1024, height: 768 }, { selected = false, supported = true, failRender = false } = {}) {
    const calls = [], reports = []; let current = { ...initial }, saved = selected;
    const display = { read: () => ({ ...current }), readUpscale: () => saved, writeUpscale: value => { calls.push(['write', value]); saved = value; }, setUpscaleModes: modes => calls.push(['modes', modes]), apply: (width, height) => { calls.push(['normal', width, height]); current = { width, height }; return { ...current }; }, applyUpscale: (width, height) => { calls.push(['large', width, height]); current = { width, height }; saved = true; return { ...current }; } };
    const host = { display, storage: { getItem: () => null, setItem() {}, removeItem() {} }, resetAll() {}, quit() {} };
    const createUpscaler = () => supported ? { supportsOutput: () => true, render: () => { if (failRender) throw new Error('GPU 손실'); return {}; }, dispose: () => calls.push('dispose') } : null;
    const platform = createElectronPlatform(host, { createUpscaler, report: (...args) => reports.push(args) }), app = { options: { maxCanvasPixels: 16_777_216 }, _clientRenderer: { invalidateAll: () => calls.push('redraw') }, _applyLayout: () => calls.push('layout') }, document = { defaultView: { devicePixelRatio: 1 } };
    const output = platform.extensions['presentation.createOutput'](app, document); app._presenter = { output };
    return { platform, app, output, calls, reports, state: () => ({ current: { ...current }, saved }) };
}

test('제품은 지원 후보를 등록해 큰 크기를 적용하고 자동 확대를 끄지 못하게 한다', () => {
    const s = scene(), ext = s.platform.extensions, rows = ext['display.resolutions'](); assert.equal(rows.length, 19); assert.equal(ext['display.supportsSize'](1920, 1080), true);
    ext['display.applySize'](1920, 1080); assert.deepEqual(ext['display.logicalSize'](), { width: 1280, height: 720 }); assert.deepEqual(s.state(), { current: { width: 1920, height: 1080 }, saved: true });
    assert.equal(s.output.requested, true); const menu = ext['presentation.options'](s.app)[0]; assert.equal(menu.checked, true); assert.equal(menu.enabled, false); assert.equal(ext['presentation.optionTell'](s.app, menu.target), true); assert.equal(s.state().saved, true);
    ext['display.applySize'](1280, 720); assert.equal(ext['presentation.options'](s.app)[0].enabled, true); s.output.release();
});

test('저장된 큰 크기가 미지원이면 초기화 중 같은 화면비 일반 크기로 복구한다', () => {
    const s = scene({ width: 3840, height: 2160 }, { selected: true, supported: false });
    assert.deepEqual(s.state(), { current: { width: 1280, height: 720 }, saved: false }); assert.deepEqual(s.platform.extensions['display.currentSize'](), { width: 1280, height: 720 }); assert.equal(s.output.selected, false); s.output.release();
});

test('큰 크기에서 GPU 출력이 실패하면 그리기 복귀 뒤 일반 크기와 설정을 복구한다', async () => {
    const s = scene({ width: 1920, height: 1080 }, { selected: true, failRender: true }), context = { setTransform() {}, drawImage() {} };
    assert.equal(s.output.present(context, { width: 1280, height: 720 }, { canvasWidth: 1920, canvasHeight: 1080 }), false);
    await Promise.resolve(); assert.deepEqual(s.state(), { current: { width: 1280, height: 720 }, saved: false }); assert.equal(s.output.state, 'failed'); assert.ok(s.calls.includes('layout')); assert.equal(s.reports[0][0], 'upscale'); s.output.release();
});
