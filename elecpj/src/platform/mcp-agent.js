// Electron 분석 실행에서 기존 웹 게임 도구를 현재 게임 수명에 맞춰 제공한다.
import { GameAgentHost } from '../../../webpj/www/platform/game-agent-host.js';

// 직렬화 가능한 여섯 도구만 반환하며(2026-12-23 WB/EL-MCP-1에서 배치 좌표 조회 추가), 게임을 반납하면 기존 녹화기와 Canvas도 반납한다.
// 사용: 명시적 MCP 실행에서 window.netstormAgent = createElectronMcpAgent(netstorm).
export function createElectronMcpAgent(app, makeHost = value => new GameAgentHost(value)) {
    let host = null, lifetime = null;
    // 초기화된 현재 게임의 단일 호스트를 빌리고 이전 세대의 수명이 끝나면 반납한다.
    function current() {
        const signal = app?._abort?.signal;
        if (!signal || signal.aborted) throw new Error('게임 도구 수명이 끝났습니다.');
        if (!host || signal !== lifetime) {
            if (host) void host.dispose().catch(error => console.error('게임 도구 반납 실패:', error));
            const created = makeHost(app); host = created; lifetime = signal;
            signal.addEventListener('abort', () => {
                if (host === created) { host = null; lifetime = null; }
                void created.dispose().catch(error => console.error('게임 도구 반납 실패:', error));
            }, { once: true });
        }
        return host;
    }
    return Object.freeze({
        // 현재 상태 사본을 조회한다.
        netstorm_get_state: () => current().getState(),
        // 논리 좌표와 키 입력을 원래 게임 사건 경로에 전달한다.
        netstorm_input: input => current().input(input),
        // 덱에서 집은 다리·유닛의 현재 마우스 주변 배치 가능 칸과 클릭 좌표를 조회한다. 게임 상태는 바꾸지 않는다. (2026-12-23 WB/EL-MCP-1)
        netstorm_placement_candidates: input => current().placementCandidates(input ?? {}),
        // 게임 Canvas의 PNG와 크기를 반환한다.
        netstorm_capture: () => current().capture(),
        // 게임 소리와 화면의 녹화를 시작한다.
        netstorm_recording_start: input => current().startRecording(input),
        // 녹화를 종료하고 요청된 경우 사용자 Captures에 저장한다.
        netstorm_recording_stop: input => current().stopRecording(input),
    });
}
