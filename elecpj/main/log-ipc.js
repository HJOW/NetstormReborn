// 렌더러 로그는 제한된 값형 레코드만 받는다. 파일명/경로/임의 명령은 메인이 정한다.
'use strict';
// 구조화한 오류/문맥의 전송 상한과 허용 필드/심각도다.
const MAX_LOG_BYTES = 128 * 1024;
const FIELDS = new Set(['level', 'scope', 'message', 'error', 'context']);
const LEVELS = new Set(['info', 'warning', 'error', 'fatal']);

// 호출자 검증을 데이터 접근보다 먼저 수행하며 잘못된 요청이 게임/메인 로그 흐름을 중단하지 않게 한다.
function makeLogRequestHandler({ log, isTrustedSender }) {
    return (event, request) => {
        try {
            if (!isTrustedSender(event)) throw new Error('허용하지 않은 로그 호출자입니다.');
            if (!request || typeof request !== 'object' || Array.isArray(request) || Object.keys(request).some((key) => !FIELDS.has(key))) throw new Error('로그 요청 필드가 올바르지 않습니다.');
            if (!LEVELS.has(request.level) || typeof request.scope !== 'string' || !/^[A-Za-z0-9._:-]{1,128}$/u.test(request.scope) || typeof request.message !== 'string' || request.message.length > 8192) throw new Error('로그 레코드 형식이 올바르지 않습니다.');
            if (Buffer.byteLength(JSON.stringify(request), 'utf8') > MAX_LOG_BYTES) throw new Error('로그 레코드 크기 한도를 넘었습니다.');
            if (log.record(request.level, request.scope, request.message, { error: request.error ?? null, context: request.context ?? null }) === false) throw new Error('로그 파일을 저장하지 못했습니다.');
            return { ok: true };
        } catch (error) { return { ok: false, error: String(error?.message ?? error).slice(0, 2048) }; }
    };
}

// Electron45의 실제 console-message 사건 객체를 쓴다. 초기 부팅/CEF 진단도 renderer의 설치 여부와 무관하게 남긴다.
function makeConsoleLogHandler(log) {
    return (details) => {
        try {
            const level = details.level === 'error' ? 'error' : details.level === 'warning' ? 'warning' : 'info';
            log.record(level, 'renderer-console', details.message, { context: { source: details.sourceId, line: details.lineNumber, frame: details.frame?.url } });
        } catch (error) { log.record('error', 'logging.console', '콘솔 진단 해석 실패', { error }); }
    };
}

module.exports = { makeLogRequestHandler, makeConsoleLogHandler, MAX_LOG_BYTES };
