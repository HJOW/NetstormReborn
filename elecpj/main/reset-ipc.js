// 전체 초기화 IPC는 최상위 앱 문서의 인수 없는 요청만 받는다. 삭제 경로/패턴을 렌더러가 지정할 수 없다.
'use strict';

// 동기 초기화 결과를 반환한다. 종료 요청은 성공 응답을 받은 플랫폼 제공자가 기존 quit 통로로 보낸다.
function makeResetRequestHandler({ store, isTrustedSender, onError = null }) {
    return (event, ...args) => {
        try {
            if (!isTrustedSender(event)) throw new Error('허용하지 않은 초기화 호출자입니다.');
            if (args.length !== 0) throw new Error('전체 초기화 요청은 인수를 받지 않습니다.');
            store.resetAll(); event.returnValue = { ok: true };
        } catch (error) {
            try { onError?.(error); } catch { /* 진단 실패로 초기화 오류를 대체하지 않는다. */ }
            event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) };
        }
    };
}

module.exports = { makeResetRequestHandler };
