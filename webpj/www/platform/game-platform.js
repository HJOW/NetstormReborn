// 게임 코어가 호스트 종류와 구현된 기능을 읽는 경계다. 기본값은 기존 웹 동작이다.
// 사용: new Netstorm({ platform: { kind, capabilities, createJapaneseGlyphRasterizer } }). 호스트 코드는 웹 모듈로 역참조하지 않는다.
import { getLocalStorage } from './settings.js';
import { MemoryColorMapFiles } from '../core/color-map-files.js';
import { HostExtensions } from './host-extensions.js';

// 기능이 실제 연결될 때만 해당 호스트가 참으로 지정한다. 저장 형식은 구현 선택용 설명이다.
export const WEB_CAPABILITIES = Object.freeze({ canQuit: false, hasDisplayModes: false, hasEditor: false, hasLan: false, storageKind: 'localStorage' });

// 호스트 선언을 복사·고정하고 선택적 서비스의 형식을 검증한다. 호출자가 원본 객체를 바꿔도 앱 기능은 바뀌지 않는다.
export function createGamePlatform(platform = {}) {
    if (!platform || typeof platform !== 'object') throw new TypeError('플랫폼 객체가 필요합니다.');
    const capabilities = { ...WEB_CAPABILITIES, ...platform.capabilities };
    // 기능 표의 불리언은 문자열 등의 참 값으로 암묵 변환하지 않는다.
    for (const name of ['canQuit', 'hasDisplayModes', 'hasEditor', 'hasLan']) {
        if (typeof capabilities[name] !== 'boolean') throw new TypeError('플랫폼 기능은 불리언이어야 합니다: ' + name);
    }
    if (!['localStorage', 'files', 'memory'].includes(capabilities.storageKind)) throw new TypeError('알 수 없는 플랫폼 저장소 종류입니다.');
    const kind = platform.kind ?? 'web';
    if (typeof kind !== 'string' || !kind) throw new TypeError('플랫폼 이름이 필요합니다.');
    const rasterizer = platform.createJapaneseGlyphRasterizer ?? null;
    if (rasterizer !== null && typeof rasterizer !== 'function') throw new TypeError('일본어 글꼴 제공자는 함수여야 합니다.');
    const storage = platform.storage ?? null, createColorMapFiles = platform.createColorMapFiles ?? null;
    if (storage !== null && !['getItem', 'setItem', 'removeItem'].every((name) => typeof storage[name] === 'function')) throw new TypeError('플랫폼 문자열 저장소 계약이 올바르지 않습니다.');
    if (createColorMapFiles !== null && typeof createColorMapFiles !== 'function') throw new TypeError('색표 파일 제공자는 함수여야 합니다.');
    const extensions = platform.extensions instanceof HostExtensions ? platform.extensions : new HostExtensions(platform.extensions ?? {});
    return Object.freeze({ kind, capabilities: Object.freeze(capabilities), createJapaneseGlyphRasterizer: rasterizer, storage, createColorMapFiles, extensions });
}

// 현재 문서의 저장소를 빌린다. 명시 주입이 없으면 기존 localStorage 접근/실패 정책과 같다.
export function getPlatformStorage(platform, view) { return platform?.storage ?? getLocalStorage(view); }

// 색표 파일은 앱 수명마다 한 번 만든다. 웹의 메모리 캐시와 호스트 파일 캐시가 같은 read/createWriter 계약을 쓴다.
export function createPlatformColorMapFiles(platform) {
    const files = platform?.createColorMapFiles ? platform.createColorMapFiles() : new MemoryColorMapFiles();
    if (!files || typeof files.read !== 'function' || typeof files.createWriter !== 'function') throw new TypeError('플랫폼 색표 파일 계약이 올바르지 않습니다.');
    return files;
}
