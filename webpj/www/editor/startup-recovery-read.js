// CPP UberEditor.inc:194의 시작 질문 읽기와 UberGump.cpp:2054의 거절 안내를 제품 시작 흐름에 잇는다.
// 시작 질문은 복구 reader를 쓰고 제품의 거절 안내는 공통 호스트 Tick에 맡긴다. 직접 Tell 어댑터는 network/recovery-failure-tell.js에 있다.
// 실제 복구 Client 공장·파일 거래를 주입으로만 사용하므로 렌더러 번들에 안전하다. 없으면 원래 단독 reader를 유지한다.
// (2026-12-09 WB04-E1872: EL-9e3b2 시작 읽기·실패 안내)
import { checkStartupState } from './startup-state-check.js';

// 자연 Client를 안전하게 조회한다. 없거나 반납됐으면 null이며 파일을 만들지 않는다.
export function tryNetworkClient(app) {
    try { return app.platform.extensions.invoke('network.client', () => null, app) ?? null; }
    catch { return null; }
}

// 시작 질문의 독립 조회를 만든다. readLegacy도 현재 Client를 바꾸지 않는 inspect 장치여야 한다.
export function makeRecoveryReadSavedState({ app, readLegacy }) {
    if (typeof readLegacy !== 'function') throw new TypeError('시작 읽기 대체 장치 미연결');
    return () => {
        const network = tryNetworkClient(app);
        if (typeof network?.hasRealLanRecovery === 'function' && network.hasRealLanRecovery()) return network.lanRecovery().inspectSaved();
        return readLegacy();
    };
}

// 시작 질문만 같은 reader로 수행한다. 거절 안내는 Native Poll 뒤 공통 호스트 큐가 다음 Tick에 표시한다.
export function checkRecoveryStartupState({ app, startup }) {
    if (startup === null || typeof startup !== 'object') throw new TypeError('시작 질문 장치 묶음 누락');
    const network = tryNetworkClient(app);
    const useRecovery = typeof network?.hasRealLanRecovery === 'function' && network.hasRealLanRecovery();
    const readSavedState = useRecovery
        ? () => network.lanRecovery().inspectSaved()
        : startup.readSavedState;
    if (typeof readSavedState !== 'function') throw new TypeError('시작 읽기 장치 미연결');
    return checkStartupState({ ...startup, readSavedState });
}
