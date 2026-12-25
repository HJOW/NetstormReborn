// R의 일반/대기/Challenge 표와 LAN 선택·모드 해석 전역이다. Client의22칸 연결표를 빌리지 않는다.

// 프로세스 최초 BSS0과 pendingCount의 PE 초기1을 구성한다. 재초기화는 후속 Lifecycle의 선택된 칸만 지운다.
export function createRootConnectionState() {
    return { transceivers: new Uint32Array(256), pending: new Uint32Array(32), challenges: new Uint32Array(51), pendingCount: 1, pendingInitialized: 0,
        modeFlags: 0, localLaunch: 0, assertions: 0, exitRequested: 0, udpBroadcastId: 0, ipxBroadcastId: 0, challengeStateCount: 0,
        allowRemoteConnections: false }; // 다른 네트워크 참가자의 TCP 수락·로그인 허용이다. 설정을 읽기 전에는 LAN 한정이다(2026-12-26 EL-RMT-02).
}

// 최초 네트워크 전역의 BSS0과 이전 참가자 수의 PE 초기1을 구성한다.
export function createRootNetworkState() { return { mainTimeout: 0, pendingTimeout: 0, challengeTimeout: 0, emptyExitTimeout: 0, previousChallengeParticipants: 1, emptySince: 0 }; }

// 정확히 두 인자/소문자 lan일 때만 현재 선택1을 쓴다. 다른 입력은 이전 값을 지우지 않는다.
export function selectRootLanLaunch(state, args) { if (args.length === 2 && String(args[1]).split('\0', 1)[0] === 'lan') state.localLaunch = 1; }

// 세 임시0 설정과 OR 비트·LAN 고유 개수·마지막 signed 증가를 원문 순서로 실행한다. 실제 연결 성공을 쓰지 않는다.
export function interpretRootMode(state, readInt) {
    if (typeof readInt !== 'function') throw new Error('R 모드의 실제 설정 reader 미연결');
    if (readInt('diagModeRecv', 0)) state.modeFlags = (state.modeFlags | 1) >>> 0;
    if (readInt('diagModeXmit', 0)) state.modeFlags = (state.modeFlags | 16) >>> 0;
    if (readInt('rootMode', 0)) state.modeFlags = (state.modeFlags | 2) >>> 0;
    if (state.localLaunch) { state.modeFlags = (state.modeFlags | 8) >>> 0; state.challengeStateCount = 1; }
    state.challengeStateCount = (state.challengeStateCount + 1) | 0;
}
