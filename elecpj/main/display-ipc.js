// 현재 표시 크기와 확대 선택의 제한된 조회·변경만 허용하는 동기 IPC 경계다.
const { setExactContentSize } = require('./content-size.js');
// 화면 크기·확대 설정을 다루는 동기 IPC 처리기를 만든다.
function makeDisplayHandler({ store, current, getWindow, isTrustedSender, canUpscale = () => false, onError = null }) {
    const approved = new Set(); // 현재 최상위 문서가 확인한 큰 출력만 창 변경에 사용할 수 있다.
    // 임의 파일·부분 축·호출자·추가 인수를 파일 접근 전에 거부한다.
    const handle = (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 화면 설정 호출입니다.');
            const request = args[0]; // 고정 연산과 두 정수만 받는 복사 객체다.
            if (!request || typeof request !== 'object' || Array.isArray(request)) throw new TypeError('화면 설정 요청 형식이 올바르지 않습니다.');
            const names = Object.keys(request).sort().join(',');
            if (request.op === 'read' && names === 'op') event.returnValue = { ok: true, value: { ...current } };
            else if (request.op === 'setUpscaleModes' && names === 'modes,op' && Array.isArray(request.modes) && request.modes.length <= 12) {
                const next = new Set();
                // 목록 전체가 고유한 CPP 큰 해상도일 때에만 기존 판정을 교체한다.
                for (const size of request.modes) {
                    if (!size || typeof size !== 'object' || Array.isArray(size) || Object.keys(size).sort().join(',') !== 'height,width' || !store.supportsDisplay(size.width, size.height, true) || size.width <= 1280) throw new Error('업스케일 해상도 판정 목록이 올바르지 않습니다.');
                    const key = `${size.width}x${size.height}`; if (next.has(key)) throw new Error('중복 업스케일 해상도입니다.'); next.add(key);
                }
                approved.clear(); for (const key of next) approved.add(key); // 잘못된 목록은 기존 판정을 보존한다.
                event.returnValue = { ok: true, value: true };
            }
            else if (request.op === 'readUpscale' && names === 'op') event.returnValue = { ok: true, value: store.getUpscale() };
            else if (request.op === 'writeUpscale' && names === 'enabled,op' && typeof request.enabled === 'boolean') {
                if (!request.enabled && current.width > 1280) throw new Error('큰 해상도에서는 업스케일을 끌 수 없습니다.');
                store.setUpscale(request.enabled); event.returnValue = { ok: true, value: request.enabled };
            }
            else if (request.op === 'readAntiAlias' && names === 'op') event.returnValue = { ok: true, value: store.getAntiAlias() };
            // 18차 향상된 에셋의 사용 여부다. 묶음 검증은 enhanced-ipc.js 가 맡는다(E3015).
            else if (request.op === 'readEnhanced' && names === 'op') event.returnValue = { ok: true, value: store.getEnhanced() };
            else if (request.op === 'writeEnhanced' && names === 'enabled,op' && typeof request.enabled === 'boolean') { store.setEnhanced(request.enabled); event.returnValue = { ok: true, value: request.enabled }; }
            // 안티앨리어싱은 해상도와 무관하게 켜고 끌 수 있다(8차, E2759).
            else if (request.op === 'writeAntiAlias' && names === 'enabled,op' && typeof request.enabled === 'boolean') { store.setAntiAlias(request.enabled); event.returnValue = { ok: true, value: request.enabled }; }
            else if ((request.op === 'apply' || request.op === 'applyUpscale') && names === 'height,op,width' && (request.op === 'apply' ? store.supportsDisplay(request.width, request.height) : store.supportsDisplay(request.width, request.height, true) && request.width > 1280 && (approved.has(`${request.width}x${request.height}`) || canUpscale(request.width, request.height)))) {
                const window = getWindow(); // 이 앱이 소유한 단일 창만 변경한다.
                if (!window || window.isDestroyed()) throw new Error('변경할 게임 창이 없습니다.');
                const bounds = window.getNormalBounds(), maximized = window.isMaximized(); // 실패 시 최대화 전의 창 위치/크기와 최대화를 되돌린다.
                try {
                    if (!window.isFullScreen()) { if (maximized) window.unmaximize(); setExactContentSize(window, request.width, request.height); }
                    store.setDisplay(request.width, request.height, request.op === 'applyUpscale');
                } catch (error) {
                    try { if (!window.isFullScreen()) { window.setBounds(bounds); if (maximized) window.maximize(); } } catch { /* 최초 오류를 보존한다. */ }
                    throw error;
                }
                Object.assign(current, { width: request.width, height: request.height });
                event.returnValue = { ok: true, value: { ...current } };
            } else throw new Error('허용하지 않은 화면 설정 연산입니다.');
        } catch (error) {
            try { onError?.(error); } catch { /* 원래 요청 오류를 보존한다. */ }
            event.returnValue = { ok: false, error: error.message };
        }
    };
    // 최상위 문서가 교체되거나 창이 닫히면 전 문서의 GPU 판정을 폐기한다.
    handle.clearUpscaleModes = () => { approved.clear(); };
    return handle;
}
module.exports = { makeDisplayHandler };
