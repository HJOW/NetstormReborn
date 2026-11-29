// QuickJS 모드 realm의 최소 전역/컴파일 차단과 공개 로그만 제공하는 신뢰 ES 모듈이다.
#pragma once
#include <string_view>

namespace netstorm::platform::modding { // 외부 호스트 기능이 없는 독립 runtime에 추가하는 권한 경계다.
// guest보다 먼저 실행하며 내장 객체를 고정한다. 파일/네트워크/OS callback을 등록하지 않는다.
inline constexpr std::string_view kModIsolationSource = R"JS(
// console/print는 현재 등록/사건의 공개 log만 빌린다. guest 전역에 setter를 공개하지 않는다.
let currentLog = null;
// 제한된 장치를 사용하려는 경로를 공통 권한 오류로 종료한다.
function denied() {
    const error = new Error('모드에 허용되지 않은 실행 장치입니다.');
    error.name = 'ModError'; error.code = 'permissionDenied';
    throw error;
}
// 문자열 변환/횟수/길이 한도도 원래 공개 log를 거쳐 같은 사건에 적용한다.
function write(level, args) {
    if (!currentLog) denied();
    currentLog(level, args.map(value => String(value)).join(' '));
}
// 등록/사건 호출 동안에만 로그 권한을 빌리고 예외에서도 즉시 돌려준다.
export function withModLog(log, callback) {
    if (currentLog !== null) denied();
    currentLog = log;
    try { return callback(); } finally { currentLog = null; }
}
// 표준 Function과 우회 생성자의 원래 constructor를 끊는다. host의 정적 모듈 컴파일은 별도 C API다.
const functionPrototypes = [Function.prototype, Object.getPrototypeOf(function* () {}), Object.getPrototypeOf(async function () {}), Object.getPrototypeOf(async function* () {})];
// 함수의 constructor 체인으로 eval/동적 import 코드를 새로 만들 수 없게 한다.
for (const prototype of functionPrototypes) Object.defineProperty(prototype, 'constructor', { value: denied, writable: false, configurable: false });
// 시간/호스트 비동기/난수/새 컴파일 권한을 realm에서 제거한다. 기본 QuickJS에도 없는 이름을 함께 닫는다.
for (const name of ['Date', 'performance', 'setTimeout', 'clearTimeout', 'setInterval', 'clearInterval', 'setImmediate', 'queueMicrotask', 'Promise', 'crypto', 'eval', 'Function', 'WebAssembly', 'Atomics', 'SharedArrayBuffer', 'WeakRef', 'FinalizationRegistry', 'Worker', 'fetch', 'XMLHttpRequest', 'WebSocket', 'std', 'os', 'process', 'require', 'load', 'loadScript', 'scriptArgs']) {
    if (Object.hasOwn(globalThis, name)) delete globalThis[name];
}
Object.defineProperty(Math, 'random', { value: denied, writable: false, configurable: false });
// 같은 WB 순수 JS 알고리즘을 적용한 뒤 고정한다. 게임 자체의 C++ 난수/수학은 바꾸지 않는다.
globalThis.Math = createModMath(Math);
// 플랫폼 로그 이외의 console/print 기능은 제공하지 않는다.
Object.defineProperty(globalThis, 'console', { value: Object.freeze({
    // 보통 console.log를 공개 info 로그로 보낸다.
    log(...args) { write('info', args); },
    // info 호출도 같은 사건 로그 예산을 사용한다.
    info(...args) { write('info', args); },
    // 경고는7차 로그의 경고 심각도로 보낸다.
    warn(...args) { write('warn', args); },
    // 오류 로그도 현재 모드/사건의 한도 안에서만 기록한다.
    error(...args) { write('error', args); }
}), writable: false, configurable: false });
Object.defineProperty(globalThis, 'print', { value: (...args) => write('info', args), writable: false, configurable: false });
// 고정된 Error.prototype.name도 파생 Error의 this.name 대입은 허용해야 공통 ModError의 원래 의미가 유지된다.
Object.defineProperty(Error.prototype, 'name', {
    configurable: true,
    // 프로토타입을 읽는 경우의 원래 기본 이름이다.
    get() { return 'Error'; },
    // 인스턴스에만 독립한 own 속성을 만든다. 프로토타입 자체의 변경은 계속 거절한다.
    set(value) {
        if (this === Error.prototype) denied();
        Object.defineProperty(this, 'name', { value, writable: true, configurable: true, enumerable: true });
    }
});
// getter를 실행하지 않고 접근 가능한 내장 객체/함수/프로토타입을 모두 고정한다.
const seen = new WeakSet(), pending = [globalThis, ...functionPrototypes];
// 순환 참조는 한 번만 방문하고 JS 스택 재귀를 쓰지 않는다.
while (pending.length) {
    const value = pending.pop();
    if ((typeof value !== 'object' || value === null) && typeof value !== 'function') continue;
    if (seen.has(value)) continue;
    seen.add(value);
    const prototype = Object.getPrototypeOf(value);
    if (prototype !== null) pending.push(prototype);
    // 프로퍼티의 값/접근 함수만 방문한다. 접근자 본문은 실행하지 않는다.
    for (const descriptor of Object.values(Object.getOwnPropertyDescriptors(value))) {
        if ('value' in descriptor) pending.push(descriptor.value);
        if (descriptor.get) pending.push(descriptor.get);
        if (descriptor.set) pending.push(descriptor.set);
    }
    Object.freeze(value);
}
)JS";
} // namespace netstorm::platform::modding
