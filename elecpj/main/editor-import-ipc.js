// 첫 Edit 이관의 상태 조회와 4파일 단위 작업만 노출한다. 파일 경로·임의 IPC·Node 객체는 렌더러가 지정하지 못한다.
'use strict';
// 목록과 같은 표시/필터 검증을 사용하고 실제 workspace의 수명은 기존 목록 장치가 소유한다.
const { normalizeCatalogRequest } = require('./editor-catalog-ipc.js');

// 고정 연산별 필드를 검사한다. 시작 요청만 기존 목록 표시 값을 받을 수 있다.
function normalizeImportRequest(input) {
    if (!input || typeof input !== 'object' || Array.isArray(input) || ![Object.prototype, null].includes(Object.getPrototypeOf(input))) throw new Error('편집 이관 요청이 올바르지 않습니다.');
    const fields = input.op === 'start' ? ['op', 'request'] : ['op'];
    if (!['start', 'next', 'cancel'].includes(input.op) || Object.keys(input).some((key) => !fields.includes(key))) throw new Error('허용하지 않은 편집 이관 연산/필드입니다.');
    return input.op === 'start' ? { op: input.op, request: normalizeCatalogRequest(input.request) } : { op: input.op };
}

// 원래 오류는 로그 소유자에게 넘기고 IPC에는 제한된 메시지 사본만 전달한다.
function failure(error, onError) {
    try { onError?.(error); } catch { /* 로깅 실패가 이관 오류를 숨기지 않는다. */ }
    return { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
}

// 동기 상태 조회는 복사/장부 변경 전에 로딩창 필요 여부만 받는다. 임의 요청 인수는 허용하지 않는다.
function makeEditorImportStatusHandler({ getCatalog, isTrustedSender, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length) throw new Error('허용하지 않은 편집 이관 조회 호출자/인수입니다.');
            event.returnValue = { ok: true, value: getCatalog().needsImport() };
        } catch (error) { event.returnValue = failure(error, onError); }
    };
}

// invoke 응답마다 렌더러가 실제 화면을 출력한 뒤 다음 배치를 요청한다. 메인은 한 목록 장치의 같은 작업만 진행한다.
function makeEditorImportHandler({ getCatalog, isTrustedSender, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event) || args.length !== 1) throw new Error('허용하지 않은 편집 이관 호출자/인수입니다.');
            const request = normalizeImportRequest(args[0]), catalog = getCatalog();
            const value = request.op === 'start' ? catalog.startImport(request.request) : request.op === 'next' ? catalog.stepImport() : catalog.cancelImport();
            return { ok: true, value };
        } catch (error) { return failure(error, onError); }
    };
}

module.exports = { normalizeImportRequest, makeEditorImportStatusHandler, makeEditorImportHandler };
