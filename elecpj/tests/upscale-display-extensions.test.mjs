// 고해상도 후보·창 거래·저장된 크기의 지원 실패 복구를 실제 표시 확장에서 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createDisplayExtensions } from '../src/platform/display-modes.js';

// 파일·창 IPC와 장치의 허용/실패 지점을 독립적으로 제어한다.
function scene(initial = { width: 1024, height: 768 }, { supported = true, selected = false, allowStored = false } = {}) {
    const calls = [], errors = []; let failApply = false, failSelection = false;
    const output = { requested: selected, supportsOutput: () => supported, adoptSelected: value => { calls.push(['adopt', value]); output.requested = value; }, setSelected: value => { calls.push(['select', value]); if (failSelection) throw new Error('설정 쓰기'); output.requested = value; return true; } };
    const host = { display: { read: () => initial, setUpscaleModes: modes => calls.push(['modes', modes]), applyUpscale: (width, height) => { calls.push(['large', width, height]); if (failApply) throw new Error('창 또는 파일'); return { width, height }; }, apply: (width, height) => { calls.push(['normal', width, height]); return { width, height }; }, writeUpscale: value => calls.push(['write', value]) } };
    const extensions = createDisplayExtensions(host, { getOutput: () => output, allowStoredUpscale: allowStored, onError: error => errors.push(error.message) });
    return { extensions, output, calls, errors, setSupported: value => { supported = value; }, setFailApply: value => { failApply = value; }, setFailSelection: value => { failSelection = value; } };
}

test('지원된 큰 크기만 목록·선택에 노출하고 성공한 거래만 현재 크기에 반영한다', () => {
    const s = scene(); const options = s.extensions['display.resolutions'](); assert.equal(options.length, 19); assert.equal(s.calls[0][1].length, 12);
    assert.equal(s.extensions['display.supportsSize'](3840, 2160), true); assert.equal(s.extensions['display.supportsSize'](1900, 1080), false);
    s.setFailApply(true); assert.throws(() => s.extensions['display.applySize'](1920, 1080), /창 또는 파일/u); assert.deepEqual(s.extensions['display.currentSize'](), { width: 1024, height: 768 }); assert.equal(s.output.requested, false);
    s.setFailApply(false); s.extensions['display.applySize'](1920, 1080); assert.deepEqual(s.extensions['display.currentSize'](), { width: 1920, height: 1080 }); assert.deepEqual(s.extensions['display.logicalSize'](), { width: 1280, height: 720 }); assert.equal(s.output.requested, true);
    s.setSupported(false); assert.equal(s.extensions['display.supportsSize'](2560, 1440), false); assert.throws(() => s.extensions['display.applySize'](2560, 1440), /지원하지 않는/u); assert.deepEqual(s.extensions['display.currentSize'](), { width: 1920, height: 1080 });
});

test('저장된 큰 크기는 지원을 다시 확인하고 실패하면 같은 화면비 일반 크기로 복구한다', () => {
    const unsupported = scene({ width: 3840, height: 2160 }, { supported: false, selected: true, allowStored: true });
    assert.equal(unsupported.extensions['display.prepareUpscale'](), true); assert.deepEqual(unsupported.extensions['display.currentSize'](), { width: 1280, height: 720 }); assert.equal(unsupported.output.requested, false);
    assert.deepEqual(unsupported.calls, [['normal', 1280, 720], ['select', false]]);
    const supported = scene({ width: 1920, height: 1200 }, { allowStored: true }); assert.equal(supported.extensions['display.prepareUpscale'](), false); assert.equal(supported.output.requested, true); assert.deepEqual(supported.calls, [['select', true]]);
    const failedWrite = scene({ width: 1920, height: 1200 }, { allowStored: true }); failedWrite.setFailSelection(true); assert.equal(failedWrite.extensions['display.prepareUpscale'](), true);
    assert.deepEqual(failedWrite.extensions['display.currentSize'](), { width: 1280, height: 800 }); assert.deepEqual(failedWrite.errors, ['설정 쓰기']);
    assert.throws(() => scene({ width: 1920, height: 1080 }), /해상도/u); // 기본 제품 경로는 여전히 큰 저장 크기를 거부한다.
});
