// Electron 전체화면의 비동기 장치 전환·15초 미리보기·확인 저장을 소유한다. Node 객체는 렌더러에 공개하지 않는다.
'use strict';

// C++ modernScreenMode와 같은 DIB/비플립 호환 비트 정리다. 원문 플래그의 의미를 IPC에서도 유지한다.
function normalize(flags) { return ((flags | 130) & ((flags & 1) ? ~4 : ~84)) >>> 0; }

// 허용된 플래그만 장치에 전달하며 구름 없는 시차/움직임 조합은 거부한다.
function validate(flags) {
    if (!Number.isInteger(flags) || flags < 0 || flags > 255 || (!(flags & 8) && (flags & 48))) throw new RangeError('지원하지 않는 화면 모드입니다.');
    return normalize(flags);
}

// 하나의 창에만 적용한다. 미리보기 중 종료·충돌 시 저장 파일은 이전 확인 상태로 남는다.
function createScreenModeController({ store, getWindow, changed = () => {}, onError = () => {}, previewMilliseconds = 15000, transitionMilliseconds = 5000 }) {
    const saved = store.getScreenMode(); // 시작 시 마지막 확인 설정을 한 번 읽는다.
    let flags = normalize(saved.windowScreenFlags), busy = false, previous = null, timer = null; // 장치 확정값과 미리보기의 복구값이다.
    let settled = Promise.resolve(); // 메인 자동 복구와 Tell의 취소가 동시에 와도 같은 장치 작업 뒤에 처리한다.
    // 외부에 반환하는 것은 복사한 숫자/불리언뿐이다.
    const read = () => ({ flags, fullScreen: Boolean(flags & 1), workingFullScreenFlags: saved.workingFullScreenFlags, windowScreenFlags: saved.windowScreenFlags, preview: previous !== null });
    // 현재 앱 창이 살아 있는지 전환 직전에 확인한다.
    const windowFor = () => { const window = getWindow(); if (!window || window.isDestroyed()) throw new Error('변경할 게임 창이 없습니다.'); return window; };
    // macOS의 비동기 전환도 해당 사건 뒤에만 성공으로 판정한다. 타이머와 리스너는 모든 경로에서 반납한다.
    const move = (next) => {
        const window = windowFor(), fullScreen = Boolean(next & 1);
        if (window.isFullScreen() === fullScreen) return Promise.resolve();
        return new Promise((resolve, reject) => {
            const event = fullScreen ? 'enter-full-screen' : 'leave-full-screen';
            // 사건이 와도 실제 장치 상태를 확인한다.
            const done = () => { cleanup(); window.isFullScreen() === fullScreen ? resolve() : reject(new Error('전체화면 전환 결과가 요청과 다릅니다.')); };
            const timeout = setTimeout(() => { cleanup(); reject(new Error('전체화면 전환 시간이 초과되었습니다.')); }, transitionMilliseconds);
            // 자체 창 사건만 제거한다. 다른 게임/창 수명 리스너는 건드리지 않는다.
            const cleanup = () => { clearTimeout(timeout); window.removeListener(event, done); };
            window.once(event, done);
            try { window.setFullScreen(fullScreen); } catch (error) { cleanup(); reject(error); }
        });
    };
    // 성공 상태만 알리고 미리보기의 자동 복구를 다시 예약한다.
    const notify = () => changed(read());
    // 이전 화면 상태가 있으면 시간 초과 때 되돌리는 타이머를 다시 거는 함수이다.
    const schedule = () => {
        clearTimeout(timer); timer = null;
        if (previous === null) return;
        timer = setTimeout(() => { request({ op: 'cancel' }).catch((error) => { onError(error); schedule(); }); }, previewMilliseconds);
        timer.unref?.();
    };
    // 파일 게시 실패나 장치 실패는 이전 장치로 복구한다. 복구 실패도 원래 오류에 문맥을 남긴다.
    const change = async (next, persist) => {
        const old = flags;
        try { await move(next); if (persist) store.setScreenMode(next); flags = next; if (persist && (next & 1)) saved.workingFullScreenFlags = next; }
        catch (error) { try { await move(old); } catch (rollback) { error.cause = rollback; } throw error; }
    };
    // 고정 연산·정확한 인수 키만 받고 동시에 들어온 전환은 거부한다. 호출자는 오류 뒤 다시 시도할 수 있다.
    async function request(input) {
        if (!input || typeof input !== 'object' || Array.isArray(input)) throw new TypeError('화면 모드 요청 형식이 올바르지 않습니다.');
        const keys = Object.keys(input).sort().join(','), op = input.op;
        if (!(['toggle', 'accept', 'cancel', 'cursor'].includes(op) && keys === 'op') && !(['apply', 'preview'].includes(op) && keys === 'flags,op')) throw new Error('허용하지 않은 화면 모드 연산입니다.');
        if (busy) { if (op === 'cancel' || op === 'accept') { await settled; return request(input); } throw new Error('화면 모드를 전환 중입니다.'); }
        const next = ['apply', 'preview'].includes(op) ? validate(input.flags) : op === 'toggle' ? validate((flags & 1) ? saved.windowScreenFlags : saved.workingFullScreenFlags) : null;
        busy = true;
        let release; // 장치 성공/실패에 관계없이 기다리는 확인/취소 요청을 깨운다.
        settled = new Promise((resolve) => { release = resolve; });
        try {
            // 원문 F12는 현재 전체화면의 비트64만 바꾸며 Accept 전의 마지막 정상 설정을 덮지 않는다.
            if (op === 'cursor') { if (flags & 1) await change(flags ^ 64, false); }
            else if (op === 'accept') { if (previous !== null) { store.setScreenMode(flags); if (flags & 1) saved.workingFullScreenFlags = flags; previous = null; } }
            else if (op === 'cancel') { if (previous !== null) { await change(previous, false); previous = null; } }
            else { const old = flags; await change(next, op !== 'preview'); previous = op === 'preview' ? previous ?? old : null; }
            schedule(); notify(); return read();
        } finally { busy = false; release(); }
    }
    return {
        read, request,
        // 문서를 적재하기 전에만 호출해 시작 화면이 잘못된 모드로 잠깐 나타나지 않게 한다.
        restore: async () => { await change(normalize(saved.startInFullScreen ? saved.workingFullScreenFlags : saved.windowScreenFlags), false); notify(); },
        // 전체화면 장치를 먼저 반납한 뒤 창을 닫는다. 저장된 다음 실행 모드는 변경하지 않는다.
        prepareQuit: async () => { await settled; clearTimeout(timer); timer = null; previous = null; await change(normalize(saved.windowScreenFlags), false); notify(); },
        // 창 반납 뒤 미리보기 타이머가 새 창을 조작하지 못하게 한다.
        dispose: () => { clearTimeout(timer); timer = null; },
    };
}

module.exports = { createScreenModeController };
