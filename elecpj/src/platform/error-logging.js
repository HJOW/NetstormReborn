// renderer의 원래 console/전역 오류 동작을 유지하며 원인/스택/게임 문맥을 제한된 호스트 로그로 복제한다.
// 사용: installRendererLogging(host, window). 반환 함수는 자신이 설치한 listener/timer/console 래퍼만 해제한다.

// 메시지·스택·구조 크기를 제한해 진단 자체가 큰 게임 객체나 모드 원문 전체를 전송하지 않게 한다.
const TEXT_LIMIT = 8192;
const STACK_LIMIT = 32768;

// 오류 원인과 값형 문맥을 순환/getter 실행 없이 복사한다.
export function diagnosticValue(value, depth = 0, seen = new WeakSet()) {
    if (value === null || value === undefined || typeof value === 'boolean') return value;
    if (typeof value === 'number') return Number.isFinite(value) ? value : String(value);
    if (typeof value !== 'object') { try { return String(value).slice(0, TEXT_LIMIT); } catch { return '[문자열 변환 실패]'; } }
    if (depth > 4 || seen.has(value)) return '[깊이/순환 한도]';
    seen.add(value);
    try {
        if (value instanceof Error) return { name: String(value.name).slice(0, 128), message: String(value.message).slice(0, TEXT_LIMIT), stack: String(value.stack || '').slice(0, STACK_LIMIT), cause: diagnosticValue(value.cause, depth + 1, seen) };
        if (ArrayBuffer.isView(value)) return { type: value.constructor.name, bytes: value.byteLength };
        if (Array.isArray(value)) return value.slice(0, 32).map((item) => diagnosticValue(item, depth + 1, seen));
        return Object.fromEntries(Object.keys(value).slice(0, 32).map((key) => {
            const field = Object.getOwnPropertyDescriptor(value, key);
            return [key, field && Object.hasOwn(field, 'value') ? diagnosticValue(field.value, depth + 1, seen) : '[접근자]'];
        }));
    } catch { return '[진단 값 조회 실패]'; }
}

// 현재 앱의 진단에 필요한 값형 필드만 읽는다. 아직 부팅 전/이미 반납한 앱도 허용한다.
function gameContext(view) {
    try {
        const app = view.netstorm;
        return { state: app?.state ?? null, mission: app?._lastCampaignMission?.name ?? null, frame: app?._gameClock?.time?.()?.number ?? null, language: app?._gameData?.language ?? null, width: app?._layout?.logicalWidth ?? null, height: app?._layout?.logicalHeight ?? null };
    } catch { return { state: 'unavailable' }; }
}

// 전역 오류는 원래처럼 보고하고 프레임 복귀/브라우저 예외 정책을 바꾸지 않는다. 정상 활동은 상태가 바뀔 때만 보낸다.
export function installRendererLogging(host, view = globalThis) {
    const console = view.console, originals = { error: console.error, warn: console.warn };
    let disposed = false, failed = false, lastState = '';
    // 전송 실패는 원래 console로 한 번만 알린다. 로그 실패가 재귀 호출이나 원래 오류 누락을 만들지 않는다.
    const emit = (record) => {
        if (disposed || typeof host?.log !== 'function') return;
        try {
            Promise.resolve(host.log({ ...record, context: { ...gameContext(view), ...record.context } })).catch((error) => {
                if (!failed && !disposed) { failed = true; originals.warn.call(console, '[elecpj] 로그 전달 실패:', error); }
            });
        } catch (error) { if (!failed) { failed = true; originals.warn.call(console, '[elecpj] 로그 전달 실패:', error); } }
    };
    // 원래 콘솔 호출을 먼저 실행하고 구조화한 인수/오류를 함께 보존한다.
    const wrappers = Object.fromEntries(['error', 'warn'].map((method) => [method, (...args) => {
        originals[method].apply(console, args);
        try {
            const values = args.slice(0, 32).map((value) => diagnosticValue(value));
            const message = values.map((value) => typeof value === 'string' ? value : JSON.stringify(value)).join(' ').slice(0, TEXT_LIMIT);
            emit({ level: method === 'warn' ? 'warning' : 'error', scope: 'renderer.console', message, error: diagnosticValue(args.find((value) => value instanceof Error)), context: { arguments: values } });
        } catch { /* 진단 복제 실패는 원래 콘솔 호출을 방해하지 않는다. */ }
    }]));
    console.error = wrappers.error; console.warn = wrappers.warn;
    // 파일/줄/열과 원래 Error를 보존하며 preventDefault로 오류를 숨기지 않는다.
    const onError = (event) => emit({ level: 'error', scope: 'renderer.uncaught', message: String(event.message || 'renderer error').slice(0, TEXT_LIMIT), error: diagnosticValue(event.error), context: { source: event.filename, line: event.lineno, column: event.colno } });
    // 값형 Promise 거부도 별도의 발생 단계로 기록한다.
    const onRejection = (event) => emit({ level: 'error', scope: 'renderer.unhandled-rejection', message: '처리되지 않은 renderer Promise 거부', error: diagnosticValue(event.reason) });
    // 게임 시계/난수를 변경하지 않는 낮은 빈도의 활동 관찰이다.
    const sample = () => { const context = gameContext(view), state = JSON.stringify([context.state, context.mission, context.language, context.width, context.height]); if (state !== lastState) { lastState = state; emit({ level: 'info', scope: 'renderer.state', message: '게임 상태', context }); } };
    view.addEventListener('error', onError); view.addEventListener('unhandledrejection', onRejection);
    const timer = view.setInterval(sample, 1000); sample();
    // 자신이 설치한 자원만 반납하고 다른 console 교체는 덮어쓰지 않는다.
    const dispose = () => {
        if (disposed) return; disposed = true;
        view.clearInterval(timer); view.removeEventListener('error', onError); view.removeEventListener('unhandledrejection', onRejection); view.removeEventListener('beforeunload', dispose);
        if (console.error === wrappers.error) console.error = originals.error;
        if (console.warn === wrappers.warn) console.warn = originals.warn;
    };
    view.addEventListener('beforeunload', dispose); return dispose;
}
