// R 메인 반복/파일 감시·예약을 같은 현재 Clock/Challenge/전송 부모에 연결한다. 근거: cpppj/src/root/MainLoop.cpp/.h.
import { truncateRootSeconds } from './clock.js';

// 재초기화에서도 보존하는 요청·예약·지연 파일 감시의 최초 BSS0이다.
export function createRootMainLoopState() { return { resetRequests: 0, stopRequests: 0, scheduledAt: 0, goingDown: 0, lastWarning: 0, watcherFlags: 0, lastFilePoll: 0 }; }

// 실제 선택된 상위 장치를 요구하며 빈 초기화/통신/목록 장치로 성공시키지 않는다.
function need(device, name) { if (typeof device !== 'function') throw new Error('R 메인 루프의 선택된 실제 상위 장치 미연결:' + name); return device; }

// 같은 프로세스 전역과 모듈의 참조만 보관한다. 실제 최종 서버 owner는 이 수명보다 오래 살아야 한다.
export class RootMainLoop {
    // 최종 owner가 빌린 실제 모듈과 현재 요청 전역·OS 적응 장치다.
    #modules; #state; #hooks; #running = false; #stepping = false;
    // 생성 시 창/시계/파일/소켓/로그를 실행하지 않는다.
    constructor(modules, state, hooks = {}) { this.#modules = modules; this.#state = state; this.#hooks = hooks; }
    // 같은 MainLoop의 중복 Run을 막으며 각 전체 Step 뒤에만 현재 종료/리셋 요청을 다시 읽는다.
    async run(lanArgument) {
        if (this.#running) throw new Error('R 메인 루프 Run 재진입'); this.#running = true;
        const modules = this.#modules, state = this.#state, hooks = this.#hooks;
        try {
            need(hooks.stdout, 'stdout')('Netstorm Root Server 11.01\n'); if (lanArgument) modules.connections.localLaunch = 1;
            if (modules.connections.localLaunch) { need(hooks.stdout, 'stdout')('Lan Launch Set True\n'); await need(hooks.lanLaunch, 'lanLaunch')(); } // 임베디드 앱은 콘솔 창/Windows broadcast 대신 명시 호스트 경계를 사용한다. 준비 성공 통지가 아니다.
            let first = true;
            // 같은 프로세스 owner를 재사용하고 stop만 최외곽 반복을 끝낸다.
            while (!state.stopRequests) {
                await need(hooks.initialize, 'initialize')(first); need(hooks.log, 'log')(0, 'Running in ' + need(hooks.moduleDirectory, 'moduleDirectory')() + '\n'); first = false;
                // 실제 비동기 소켓 처리 뒤에도 IPC/타이머에 한 번 양보한다. 추가 게임 Tick이나 가짜 준비를 만들지 않는다.
                while (!state.resetRequests && !state.stopRequests) { await this.step(); await need(hooks.yield, 'yield')(); }
                await need(hooks.shutdown, 'shutdown')(); state.resetRequests = 0;
            }
            return 0;
        } finally { this.#running = false; }
    }
    // 같은 Challenge token snapshot을 조건부 두 번 Tick하고 한 번의 실제 전송 뒤 파일/예약 순서를 유지한다.
    async step() {
        if (this.#stepping) throw new Error('R 메인 루프 Step 재진입'); this.#stepping = true;
        const { connections, clock, challenges, transport, store } = this.#modules; let wait = 60;
        try {
            clock.tick();
            // 각 슬롯은 현재 token을 한 번 읽고 실제 최소식의 두 번째 호출도 같은 token을 쓴다.
            for (let index = 0; index < 51; index++) {
                const challenge = connections.challenges[index]; if (!challenge) continue;
                const next = await challenges.tick(challenge); if (!(wait < next)) wait = await challenges.tick(challenge);
            }
            await transport.pump(wait, store.bindNetwork(this.#hooks.network)); this.pollFiles(); await this.pollSchedule();
        } finally { this.#stepping = false; }
    }
    // 최초 감시 표식 뒤60초를 엄격히 넘은 경우에만 뉴스→서버 목록→블랙리스트를 감시한다.
    pollFiles() {
        const state = this.#state, { clock, files } = this.#modules;
        if (!(state.watcherFlags & 1)) { state.watcherFlags = (state.watcherFlags | 1) >>> 0; state.lastFilePoll = 0; }
        if (!(60 < clock.state().game - state.lastFilePoll)) return;
        state.lastFilePoll = clock.state().game; files.checkNews(); need(this.#hooks.reloadRootServers, 'reloadRootServers')(); files.checkBlacklist();
    }
    // 도달한 예약은 먼저 지우고 요청만 증가시킨다. 남은 시간의300/60초 안내는 엄격한 부등식을 사용한다.
    async pollSchedule() {
        const state = this.#state, { clock, routing } = this.#modules;
        if (state.scheduledAt === 0) return;
        if (state.scheduledAt <= clock.state().game) { state.scheduledAt = 0; if (state.goingDown) state.stopRequests = (state.stopRequests + 1) >>> 0; else state.resetRequests = (state.resetRequests + 1) >>> 0; return; }
        const scheduled = state.scheduledAt, remaining = scheduled - clock.state().game, interval = remaining <= 300 ? 60 : 300;
        if (!(interval < clock.state().game - state.lastWarning)) return;
        const minutes = (truncateRootSeconds((scheduled - clock.state().game) / 60) + 1) | 0, text = '~r~3~EServer is ' + (state.goingDown ? 'going down' : 'resetting') + ' in ' + minutes + ' minutes.\n';
        await routing.broadcastText(text); need(this.#hooks.log, 'log')(29, text); state.lastWarning = clock.state().game;
    }
}
