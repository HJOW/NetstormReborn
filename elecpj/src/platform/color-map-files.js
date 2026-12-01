// 공유 initializeCache의 read/createWriter 계약을 단일 native Cache 파일에 연결한다. Node API는 사용하지 않는다.
import { ColorCacheUnableToOpen } from '../../../webpj/www/core/raw-color-map-cache.js';

// 공유 코어가 사용하는 논리 경로다. 실제 경로는 메인이 사용자 Cache/!color.dat로 고정한다.
const LOGICAL_PATH = 'cache/!color.dat';

// 파일명/임의 경로를 native API로 보내지 않는다. 실제 장치 오류를 캐시 miss로 숨기지 않는다.
export function createColorMapFiles(host) {
    if (!host?.colorCache || !['read', 'create', 'append'].every((name) => typeof host.colorCache[name] === 'function')) throw new TypeError('색표 캐시 호스트 계약이 필요합니다.');
    // 다른 논리 경로는 열 수 없음이며 경로 정규화로 우회시키지 않는다.
    const check = (name) => { if (name !== LOGICAL_PATH) throw new ColorCacheUnableToOpen(); };
    return {
        read: (name) => { check(name); const bytes = host.colorCache.read(); return bytes === null ? null : Uint8Array.from(bytes); },
        createWriter: (name) => {
            check(name); host.colorCache.create();
            let closed = false; // 반납 뒤 쓰기는 잘못된 수명으로 거부한다. close 자체는 여러 번 호출해도 안전하다.
            return { write: (bytes) => { if (closed) throw new Error('닫힌 색표 캐시 writer입니다.'); host.colorCache.append(Uint8Array.from(bytes)); }, close: () => { closed = true; } };
        },
    };
}
