// 호스트별 구현을 앱 수명 안에 등록한다. 등록이 없으면 호출자가 제공한 원래 오류/동작을 그대로 실행한다.
// 사용: const off = extensions.register('campaign.warning.challengePlayerText', 구현함수); extensions.invoke(키, 기존분기, ...인수); off().

// 공개 기능 키는 진단/문서에서 안정적으로 참조하는 ASCII 이름이다. 파일 경로나 실행 코드로 해석하지 않는다.
const FEATURE_NAME = /^[a-z][a-zA-Z0-9.-]{0,127}$/u;

// 전역 등록소를 만들지 않는 기능 목록이다. 기본 앱마다 별도 인스턴스를 생성한다.
export class HostExtensions {
    // 기능 이름별 실제 구현과 등록 소유 토큰이다. 늦은 해제가 새 등록을 지우지 않게 한다.
    #handlers = new Map();
    // 초기 등록은 호스트의 명시적 함수 객체만 받는다. 빈 목록은 기존 웹 동작이다.
    constructor(entries = {}) {
        if (!entries || typeof entries !== 'object' || Array.isArray(entries) || ![null, Object.prototype].includes(Object.getPrototypeOf(entries))) throw new TypeError('호스트 기능 목록이 필요합니다.');
        // 모든 초기 기능을 같은 검증/중복 규칙으로 등록한다.
        for (const [name, handler] of Object.entries(entries)) this.register(name, handler);
    }
    // 중복 등록은 거부하며 반환 함수는 자신의 등록만 한 번 해제한다.
    register(name, handler) {
        if (typeof name !== 'string' || !FEATURE_NAME.test(name) || typeof handler !== 'function') throw new TypeError('호스트 기능 이름/구현이 올바르지 않습니다.');
        if (this.#handlers.has(name)) throw new Error('이미 등록한 호스트 기능입니다: ' + name);
        const token = Symbol(name);
        this.#handlers.set(name, { handler, token });
        return () => { if (this.#handlers.get(name)?.token === token) this.#handlers.delete(name); };
    }
    // 제공자가 없는 경로도 기존 fallback이 동일한 위치에서 오류를 내도록 한다. 반환값/예외를 바꾸지 않는다.
    invoke(name, fallback, ...args) {
        if (typeof fallback !== 'function') throw new TypeError('호스트 기능의 기존 분기가 필요합니다.');
        const handler = this.#handlers.get(name)?.handler ?? fallback;
        return handler(...args);
    }
    // 실제 구현이 등록됐는지 UI/호스트 조립이 조회한다. 호출이나 초기화를 수행하지 않는다.
    has(name) { return this.#handlers.has(name); }
    // 진단용 이름 사본이다. 함수와 내부 등록 장부는 노출하지 않는다.
    names() { return [...this.#handlers.keys()].sort(); }
}

// 기존 모듈의 선택적 hooks 경계다. 등록소가 없으면 기존 분기를 그대로 부르고 잘못된 객체는 거부한다.
export function invokeHostExtension(extensions, name, fallback, ...args) {
    if (extensions === null || extensions === undefined) return fallback(...args);
    if (!(extensions instanceof HostExtensions)) throw new TypeError('호스트 기능 등록소 형식이 올바르지 않습니다.');
    return extensions.invoke(name, fallback, ...args);
}
