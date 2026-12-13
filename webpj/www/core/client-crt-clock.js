// 같은 Client의 CRT clock 경계를 게임 시각과 분리한다. 공급자가 없으면 기존 호출자의 장치를 사용한다.
import { invokeHostExtension } from '../platform/host-extensions.js';

// 실제 동기 정수 반환 한 번만 읽고 원문의 uint32 캐스팅을 적용한다. 미완료/잘못된 값은 대체하지 않는다.
export function readClientCrtClock(app, fallback) {
    if (typeof fallback !== 'function') throw new TypeError('CRT clock의 기존 동기 장치 필요');
    const value = invokeHostExtension(app?.platform?.extensions, 'client.crtClock', fallback, app);
    if (value && typeof value.then === 'function') { void Promise.resolve(value).catch(() => {}); throw new TypeError('CRT clock 장치는 동기 정수여야 합니다.'); }
    if (!Number.isSafeInteger(value)) throw new TypeError('CRT clock 장치의 정수 반환 필요');
    return value >>> 0;
}
