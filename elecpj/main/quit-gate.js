// 창 닫기/OS 종료 요청을 렌더러의 저장 정리에 연결하고, 확정 IPC 뒤에만 실제 app.quit을 실행한다.
'use strict';

// 최상위 호출자·인수·준비 상태를 검증한다. schedule은 IPC 성공 응답보다 실제 종료가 앞서지 않게 한다.
function createQuitGate({ isTrustedSender, flush, quit, sendRequest, schedule = setImmediate, onError = null }) {
    let readyContents = null, approved = false, pending = null; // 종료 준비를 등록한 창과 한 번의 확정 수명이다.
    // 진단 실패가 원래 파일/통신 오류를 덮지 않게 한다.
    const report = (error) => { try { onError?.(error); } catch { /* 원래 종료 실패를 유지한다. */ } };
    // 준비/확정 요청은 같은 최상위 앱 문서만 보낸다.
    const trusted = (event) => { if (!isTrustedSender(event)) throw new Error('허용하지 않은 종료 호출자입니다.'); };
    return {
        // preload 구독을 등록/반납한다. 임의 창 ID는 받지 않는다.
        ready(event, value, ...extra) {
            trusted(event);
            if (extra.length || typeof value !== 'boolean') throw new Error('종료 준비 요청은 불리언 하나만 받습니다.');
            if (value) readyContents = event.sender;
            else if (readyContents === event.sender) readyContents = null;
            return true;
        },
        // 준비된 자기 창에는 정리 요청을 보낸다. 부팅 전/소멸 후 창은 일반 창 닫기를 허용한다.
        request(contents) {
            if (approved || !contents || contents !== readyContents || contents.isDestroyed()) return false;
            try { sendRequest(contents); return true; } catch (error) { report(error); return false; }
        },
        // 파일은 동기 fsync로 이미 저장됐다. Chromium의 대기 저장도 밀고 IPC 응답 뒤 정상 종료한다.
        commit(event, ...args) {
            trusted(event);
            if (args.length) throw new Error('종료 요청은 인수를 받지 않습니다.');
            if (approved) return Promise.resolve(true);
            if (pending) return pending;
            pending = Promise.resolve().then(flush).then(() => {
                approved = true;
                try { schedule(quit); } catch (error) { approved = false; throw error; }
                return true;
            }).catch((error) => { report(error); throw error; }).finally(() => { pending = null; });
            return pending;
        },
    };
}

module.exports = { createQuitGate };
