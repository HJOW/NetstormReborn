// 거절된 LAN 복구 읽기를 한 번 소비해 안내 창으로 보이는 독립 어댑터다. 사용: postRecoveryFailureTell({ network, language, tell }).
// 편집기가 쓰는 시작 읽기(editor/startup-recovery-read.js)에서 LAN 문구가 필요한 부분만 옮겼다. (2027-01-01 E3088 WB-CMAP-1)
import { lanRecoveryFailureBody } from './lan-recovery-text.js';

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
