// native 표시 목록·논리 크기·즉시 해상도 변경을 제공한다. Node/창 객체는 메인 프로세스에 둔다.
import { SCREEN_RESOLUTIONS, supportedResolution, logicalResolution } from './screen-resolutions.js';
import { availableUpscaleResolutions, canUseUpscaleResolution } from './upscale-resolution-policy.js';

// 저장 오류 안내는 게임이 선택한 언어를 따르며 임의 오류 문자열/경로를 화면에 넣지 않는다.
const FAILURE = Object.freeze({ english: 'Could not save the resolution. Check the error log and try again.', korean: '해상도를 저장하지 못했습니다. 오류 로그를 확인한 후 다시 시도하세요.', japanese: '解像度を保存できませんでした。エラーログを確認して再試行してください。', german: 'Die Auflösung konnte nicht gespeichert werden. Bitte das Fehlerprotokoll prüfen und erneut versuchen.', french: 'Impossible d’enregistrer la résolution. Consultez le journal des erreurs et réessayez.', spanish: 'No se pudo guardar la resolución. Revisa el registro de errores e inténtalo de nuevo.' });

// 메인이 창 변경/파일 저장을 확정한 응답만 현재 크기에 반영한다. 실패하면 기존 논리 크기를 유지한다.
export function createDisplayExtensions(host, { getOutput = () => null, getPixelRatio = () => 1, getMaxCanvasPixels = () => 16_777_216, allowStoredUpscale = false, onError = () => {} } = {}) {
    const current = { ...host.display.read() }; // contextBridge의 동결된 복사본을 앱 내부의 가변 상태로 복사한다.
    if (!supportedResolution(current?.width, current?.height, allowStoredUpscale)) throw new Error('호스트의 현재 해상도가 올바르지 않습니다.');
    // 두 고정 IPC가 있는 경우에만 후보를 GPU 한도로 확인하고 메인에 등록한다.
    const capable = () => typeof host.display.setUpscaleModes === 'function' && typeof host.display.applyUpscale === 'function';
    const supportsUpscale = (width, height) => capable() && canUseUpscaleResolution(getOutput(), width, height, getPixelRatio(), getMaxCanvasPixels());
    // 화면에서 쓸 수 있는 업스케일 해상도 목록을 구해 호스트에 알리는 함수이다.
    const candidates = () => {
        if (!capable()) return [];
        try { const sizes = availableUpscaleResolutions(getOutput(), getPixelRatio(), getMaxCanvasPixels()); host.display.setUpscaleModes(sizes); return sizes; }
        catch (error) { onError(error); return []; }
    };
    // 지원을 잃은 큰 크기는 같은 화면비의 일반 크기로 복귀하고 확대 저장값을 끈다.
    const recover = () => {
        if (current.width <= 1280) return false;
        const fallback = logicalResolution(current), next = host.display.apply(fallback.width, fallback.height); Object.assign(current, next);
        try { const output = getOutput(); if (output?.requested) output.setSelected(false); else host.display.writeUpscale?.(false); } catch (error) { onError(error); }
        return true;
    };
    return {
        'display.logicalSize': () => logicalResolution(current),
        'display.currentSize': () => ({ ...current }),
        'display.resolutions': () => [...SCREEN_RESOLUTIONS, ...candidates()].map(({ width, height }) => ({ width, height, label: `${width} by ${height}`, checked: width === current.width && height === current.height })),
        'display.supportsSize': (width, height) => supportedResolution(width, height) || supportsUpscale(width, height),
        'display.applySize': (width, height) => {
            if (width <= 1280) { const next = host.display.apply(width, height); Object.assign(current, next); return; }
            const output = getOutput(); if (!supportsUpscale(width, height) || typeof output?.adoptSelected !== 'function') throw new Error('지원하지 않는 업스케일 해상도입니다.');
            host.display.setUpscaleModes([{ width, height }]); const next = host.display.applyUpscale(width, height); Object.assign(current, next); output.adoptSelected(true);
        },
        // 큰 저장 크기는 장치 준비 뒤 다시 검사하고 불가능하면 일반 크기로 복귀한다.
        'display.prepareUpscale': () => {
            if (current.width <= 1280) return false;
            if (!supportsUpscale(current.width, current.height)) return recover();
            try { const output = getOutput(); if (!output.requested) output.setSelected(true); return false; }
            catch (error) { onError(error); return recover(); }
        },
        'display.recoverUpscale': recover,
        'presentation.displayFailure': (language) => FAILURE[language] ?? FAILURE.english,
    };
}
