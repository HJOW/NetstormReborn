// Electron 출력 관문의 선택·미지원·실패·반납을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { ElectronAdaptiveOutput } from '../src/platform/adaptive-output.js';

// 꺼짐은 GPU와 기존 Canvas를 건드리지 않으며 켠 프레임만 결과를 전달한다.
test('업스케일 출력: 꺼짐·켜짐과 같은 장치의 반납', () => {
    let enabled = false, created = 0, disposed = 0; const calls = [], document = {}, image = {};
    const device = { render: (...args) => { calls.push(['render', ...args]); return image; }, dispose: () => { disposed++; } };
    const output = new ElectronAdaptiveOutput(document, { enabled: () => enabled, create: value => { assert.equal(value, document); created++; return device; } });
    const ctx = { setTransform: (...args) => calls.push(['transform', ...args]), drawImage: (...args) => calls.push(['draw', ...args]) }, source = { width: 4, height: 3 }, layout = { canvasWidth: 8, canvasHeight: 6 };
    assert.equal(output.present(ctx, source, layout), false); assert.equal(created, 0); assert.deepEqual(calls, []); assert.equal(output.state, 'unprobed');
    enabled = true; assert.equal(output.present(ctx, source, layout), true); assert.equal(created, 1); assert.equal(output.state, 'supported');
    assert.deepEqual(calls, [['render', source, 8, 6], ['transform', 1, 0, 0, 1, 0, 0], ['draw', image, 0, 0, 8, 6]]); assert.equal(ctx.imageSmoothingEnabled, false);
    calls.length = 0; assert.equal(output.present(ctx, source, { canvasWidth: 3, canvasHeight: 3 }), false); assert.deepEqual(calls, []);
    output.release(); output.release(); assert.equal(disposed, 1); assert.throws(() => output.present(ctx, source, layout), /반납/u);
});

// 없는 WebGL과 실제 그래픽 오류는 각각 한 번만 판정하고 기존 화면으로 돌아간다.
test('업스케일 출력: 미지원과 오류는 기존 표시 fallback을 유지한다', () => {
    const source = { width: 1, height: 1 }, layout = { canvasWidth: 2, canvasHeight: 2 }, context = { setTransform: () => assert.fail('실패 전에 화면 변경'), drawImage: () => assert.fail('실패 전에 화면 변경') };
    let creates = 0; const unsupported = new ElectronAdaptiveOutput({}, { enabled: () => true, create: () => { creates++; return null; } });
    assert.equal(unsupported.present(context, source, layout), false); assert.equal(unsupported.present(context, source, layout), false); assert.equal(creates, 1); assert.equal(unsupported.state, 'unsupported'); unsupported.release();
    let disposed = 0, reported = 0; const failed = new ElectronAdaptiveOutput({}, { enabled: () => true, create: () => ({ render: () => { throw new Error('GPU 오류'); }, dispose: () => { disposed++; } }), report: error => { assert.match(error.message, /GPU/u); reported++; } });
    assert.equal(failed.present(context, source, layout), false); assert.equal(failed.present(context, source, layout), false); assert.equal(failed.state, 'failed'); assert.equal(disposed, 1); assert.equal(reported, 1); failed.release();
});

// 사용 여부와 무관하게 메뉴가 명시적으로 지원을 확인해도 실제 화면은 건드리지 않는다.
test('업스케일 지원 탐색: 지연 생성·결과 재사용·생성 오류와 반납', () => {
    let creates = 0, disposed = 0, reported = 0;
    const output = new ElectronAdaptiveOutput({}, { enabled: () => false, create: () => { creates++; return { dispose: () => { disposed++; } }; } });
    assert.equal(output.state, 'unprobed'); assert.equal(output.probe(), true); assert.equal(output.probe(), true); assert.equal(creates, 1); assert.equal(output.state, 'supported');
    output.release(); assert.equal(disposed, 1); assert.throws(() => output.probe(), /반납/u);
    const unsupported = new ElectronAdaptiveOutput({}, { enabled: () => false, create: () => { creates++; return null; } });
    assert.equal(unsupported.probe(), false); assert.equal(unsupported.probe(), false); assert.equal(creates, 2); assert.equal(unsupported.state, 'unsupported'); unsupported.release();
    const failed = new ElectronAdaptiveOutput({}, { enabled: () => false, create: () => { creates++; throw new Error('셰이더 오류'); }, report: () => { reported++; throw new Error('진단 오류'); } });
    assert.equal(failed.probe(), false); assert.equal(failed.probe(), false); assert.equal(creates, 3); assert.equal(reported, 1); assert.equal(failed.state, 'failed'); failed.release();
});

test('업스케일 크기 조회는 같은 장치의 판정과 조회 오류 fallback을 보존한다', () => {
    const sizes = []; let reports = 0, disposed = 0;
    const output = new ElectronAdaptiveOutput({}, { enabled: () => false, create: () => ({ supportsOutput: (width, height) => { sizes.push([width, height]); if (width === 9) throw new Error('한도 조회'); return width <= 4; }, dispose: () => { disposed++; } }), report: () => { reports++; } });
    assert.equal(output.supportsOutput(4, 3), true); assert.equal(output.supportsOutput(5, 3), false); assert.equal(output.state, 'supported');
    assert.equal(output.supportsOutput(9, 3), false); assert.equal(output.state, 'failed'); assert.equal(output.supportsOutput(2, 2), false); assert.deepEqual(sizes, [[4, 3], [5, 3], [9, 3]]); assert.equal(reports, 1); assert.equal(disposed, 1); output.release();
    assert.throws(() => output.supportsOutput(1, 1), /반납/u);
});
