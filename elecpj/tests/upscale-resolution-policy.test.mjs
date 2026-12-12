// 후보 크기의 DPI·Canvas 예산·WebGL 한도 판정을 공통 실제 배치와 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { computeLayout } from '../../webpj/www/netstorm.js';
import { UPSCALE_RESOLUTIONS, logicalResolution } from '../src/platform/screen-resolutions.js';
import { estimateUpscaleCanvas, canUseUpscaleResolution, availableUpscaleResolutions } from '../src/platform/upscale-resolution-policy.js';

test('모든 큰 해상도와 DPI에서 예상 장치 크기는 실제 공통 Canvas와 같다', () => {
    // 같은 화면비 창의 공통 배치를 직접 계산해 GPU 판정 대상 크기를 검증한다.
    for (const { width, height } of UPSCALE_RESOLUTIONS) for (const ratio of [1, 1.25, 1.5, 2, 3]) for (const budget of [16_777_216, 4_000_000]) {
        const actual = computeLayout(width, height, ratio, 'auto', budget, logicalResolution({ width, height })), estimate = estimateUpscaleCanvas(width, height, ratio, budget);
        assert.equal(estimate.width, actual.canvasWidth, `${width}×${height} @${ratio} 폭`); assert.equal(estimate.height, actual.canvasHeight, `${width}×${height} @${ratio} 높이`);
    }
});

test('목록 밖·장치 없음·축소 입력과 GPU 상한을 거르고 CPP 순서를 유지한다', () => {
    const calls = [], output = { supportsOutput: (width, height) => { calls.push([width, height]); return width <= 4000 && height <= 4000; } };
    assert.equal(canUseUpscaleResolution(null, 1920, 1080), false); assert.equal(canUseUpscaleResolution(output, 1280, 720), false); assert.equal(canUseUpscaleResolution(output, 1900, 1080), false); assert.deepEqual(calls, []);
    assert.equal(canUseUpscaleResolution(output, 1920, 1080, 0.5), false); assert.deepEqual(calls, []);
    const available = availableUpscaleResolutions(output, 1), expected = UPSCALE_RESOLUTIONS.filter(({ width, height }) => width <= 4000 && height <= 4000);
    assert.deepEqual(available, expected); assert.equal(canUseUpscaleResolution(output, 3840, 2160, 2), false);
    assert.throws(() => estimateUpscaleCanvas(1280, 720), /목록/u); assert.equal(estimateUpscaleCanvas(1920, 1080, Infinity).width, 1920);
});
