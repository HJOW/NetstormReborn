// 동기 저장 IPC의 권한·입력·오류 경계다. 등록 통로와 실제 사용자 루트는 main.js가 정한다.
'use strict';

// 허용된 고정 연산만 실행한다. 경로나 Node 객체를 받거나 응답하지 않는다.
function performStorageRequest(store, request) {
    if (!request || typeof request !== 'object' || Array.isArray(request) || typeof request.key !== 'string') throw new Error('저장 요청 형식이 올바르지 않습니다.');
    const fields = request.op === 'setItem' ? ['op', 'key', 'value'] : ['op', 'key'];
    if (Object.keys(request).some((key) => !fields.includes(key))) throw new Error('허용하지 않은 저장 요청 필드입니다.');
    if (request.op === 'getItem') return store.getItem(request.key);
    if (request.op === 'removeItem') { store.removeItem(request.key); return null; }
    if (request.op === 'setItem' && typeof request.value === 'string') { store.setItem(request.key, request.value); return null; }
    throw new Error('허용하지 않은 저장 연산입니다.');
}

// sender의 최상위 앱 문서 확인을 저장소 접근보다 먼저 수행한다. 호출자는 Electron ipcMain.on에 그대로 등록한다.
function makeStorageRequestHandler({ store, isTrustedSender, onError = null }) {
    return (event, request) => {
        try {
            if (!isTrustedSender(event)) throw new Error('허용하지 않은 저장 호출자입니다.');
            event.returnValue = { ok: true, value: performStorageRequest(store, request) };
        } catch (error) {
            try { onError?.(error); } catch { /* 로그 실패가 원래 저장 오류를 가리지 않는다. */ }
            event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
        }
    };
}

module.exports = { makeStorageRequestHandler };
