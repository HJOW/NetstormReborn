// CPP UberEditor.inc:194의 시작 질문 읽기와 UberGump.cpp:2054의 거절 안내를 제품 시작 흐름에 잇는다.
// 시작 질문은 복구 reader를 쓰고 제품의 거절 안내는 공통 호스트 Tick에 맡긴다. 직접 Tell 어댑터는 독립 호출자용이다.
// 실제 복구 Client 공장·파일 거래를 주입으로만 사용하므로 렌더러 번들에 안전하다. 없으면 원래 단독 reader를 유지한다.
// (2026-12-09 WB04-E1872: EL-9e3b2 시작 읽기·실패 안내)
import { checkStartupState } from './startup-state-check.js';
import { lanRecoveryFailureBody } from '../network/lan-recovery-text.js';

// 자연 Client를 안전하게 조회한다. 없거나 반납됐으면 null이며 파일을 만들지 않는다.
export function tryNetworkClient(app) {
    try { return app.platform.extensions.invoke('network.client', () => null, app) ?? null; }
    catch { return null; }
}

// 시작 질문의 readSavedState를 만든다. 실제 복구 Client 공장이 있으면 복구 reader로 읽고 없으면 원래 단독 reader를 사용한다.
export function makeRecoveryReadSavedState({ app, readLegacy }) {
    if (typeof readLegacy !== 'function') throw new TypeError('시작 읽기 대체 장치 미연결');
    return () => {
        const network = tryNetworkClient(app);
        if (typeof network?.hasRealLanRecovery === 'function' && network.hasRealLanRecovery()) return network.lanRecovery().readSaved();
        return readLegacy();
    };
}

// 거절된 읽기의 실패를 한 번만 소비한다. 없으면 undefined이며 새 저장소/파일을 만들지 않는다.
export function takeRecoveryFailure({ network }) {
    const recovery = typeof network?.existingLanRecovery === 'function' ? network.existingLanRecovery() : null;
    if (!recovery || typeof recovery.takeFailure !== 'function') return undefined;
    return recovery.takeFailure();
}

// 거절된 읽기의 실패를 ModRecoveryFailed Tell로 표시한다. 없으면 undefined이며 Tell을 열지 않는다.
// 독립 호출자의 명시 Tell 어댑터다. 제품 부팅/설치/재접속은 이 함수를 호출하지 않고 공통 호스트 큐를 사용한다(E1886).
export function postRecoveryFailureTell({ network, language = 0, tell }) {
    const failure = takeRecoveryFailure({ network });
    if (failure === undefined) return undefined;
    if (typeof tell !== 'function') throw new TypeError('거절 안내 Tell 장치 미연결');
    const body = lanRecoveryFailureBody(language);
    tell(body, 0, 0);
    return body;
}

// 시작 질문만 같은 reader로 수행한다. 거절 안내는 Native Poll 뒤 공통 호스트 큐가 다음 Tick에 표시한다.
export function checkRecoveryStartupState({ app, startup }) {
    if (startup === null || typeof startup !== 'object') throw new TypeError('시작 질문 장치 묶음 누락');
    const network = tryNetworkClient(app);
    const useRecovery = typeof network?.hasRealLanRecovery === 'function' && network.hasRealLanRecovery();
    const readSavedState = useRecovery
        ? () => network.lanRecovery().readSaved()
        : startup.readSavedState;
    if (typeof readSavedState !== 'function') throw new TypeError('시작 읽기 장치 미연결');
    return checkStartupState({ ...startup, readSavedState });
}
