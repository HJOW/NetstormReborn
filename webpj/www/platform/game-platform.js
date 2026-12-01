// 게임 코어가 호스트 종류와 구현된 기능을 읽는 경계다. 기본값은 기존 웹 동작이다.
// 사용: new Netstorm({ platform: { kind, capabilities, createJapaneseGlyphRasterizer } }). 호스트 코드는 웹 모듈로 역참조하지 않는다.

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
    return Object.freeze({ kind, capabilities: Object.freeze(capabilities), createJapaneseGlyphRasterizer: rasterizer });
}
