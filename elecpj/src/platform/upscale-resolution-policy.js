// Electron 고해상도 후보를 현재 DPI·Canvas 예산·실제 WebGL 장치 한도로 거른다.
import { UPSCALE_RESOLUTIONS, logicalResolution, supportedResolution } from './screen-resolutions.js';

// 공통 표시기의 기본 Canvas 픽셀 예산이며 호출자가 실제 앱 예산을 넘길 수 있다.
const DEFAULT_MAX_PIXELS = 16_777_216;

// 지정 창이 화면비대로 채워질 때 공통 표시기의 DPI 내림과 픽셀 예산을 따른다.
export function estimateUpscaleCanvas(width, height, devicePixelRatio = 1, maxCanvasPixels = DEFAULT_MAX_PIXELS) {
    if (!supportedResolution(width, height, true) || width <= 1280) throw new RangeError('업스케일 출력 목록에 없는 크기입니다.');
    const ratio = Number.isFinite(devicePixelRatio) && devicePixelRatio > 0 ? devicePixelRatio : 1;
    const budget = Number.isFinite(maxCanvasPixels) && maxCanvasPixels >= 1 ? Math.floor(maxCanvasPixels) : DEFAULT_MAX_PIXELS;
    let pixelsWide = Math.floor(width * ratio + 1e-6), pixelsHigh = Math.floor(height * ratio + 1e-6);
    if (!Number.isSafeInteger(pixelsWide) || !Number.isSafeInteger(pixelsHigh)) return null;
    if (pixelsWide * pixelsHigh > budget) { const factor = Math.sqrt(budget / (pixelsWide * pixelsHigh)); pixelsWide = Math.max(1, Math.floor(pixelsWide * factor)); pixelsHigh = Math.max(1, Math.floor(pixelsHigh * factor)); }
    return { width: pixelsWide, height: pixelsHigh };
}

// 장치가 없거나 목록 밖이면 조회하지 않는다. 작은 Canvas로 축소될 경우 확대 출력을 허용하지 않는다.
export function canUseUpscaleResolution(output, width, height, devicePixelRatio = 1, maxCanvasPixels = DEFAULT_MAX_PIXELS) {
    if (!output || typeof output.supportsOutput !== 'function' || !supportedResolution(width, height, true) || width <= 1280) return false;
    const estimated = estimateUpscaleCanvas(width, height, devicePixelRatio, maxCanvasPixels), logical = logicalResolution({ width, height });
    if (!estimated || estimated.width < logical.width || estimated.height < logical.height) return false;
    return output.supportsOutput(estimated.width, estimated.height) === true;
}

// CPP 원래 순서를 유지한 지원 후보의 독립 사본을 돌려준다.
export function availableUpscaleResolutions(output, devicePixelRatio = 1, maxCanvasPixels = DEFAULT_MAX_PIXELS) {
    return UPSCALE_RESOLUTIONS.filter(({ width, height }) => canUseUpscaleResolution(output, width, height, devicePixelRatio, maxCanvasPixels)).map(({ width, height }) => ({ width, height }));
}
