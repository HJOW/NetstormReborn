// R 서버의 FullTime을 같은 장기 상태와 실제 시각 장치에 연결한다. Client GameClock의 프레임/난수/중첩 정지를 빌리지 않는다.
// 근거: cpppj/src/root/Clock.cpp/.h. initialize의 초 경계 대기만 호스트에 양보하며 최종 서버 owner가 단독 호출해야 한다.

// R 시각 초기화가 time32에서 감산하는 원문 epoch다.
const ROOT_EPOCH = 0x32c85780;

// 실제 장기 서버 전역의 초기0과 독립10개 history를 만든다. 재시작 때 이 함수를 다시 호출하지 않는다.
export function createRootClockState() {
    return { originMilliseconds: 0, baseSeconds: 0, frameNumber: 0, synchronizationMilliseconds: 0, pauseDepth: 0,
        instantaneousFps: 0, averageFps: 0, averageFrameSeconds: 0, wall: 0, game: 0, pausedTotal: 0, pausedGame: 0, firstGame: 0, delta: 0,
        initializationFlags: 0, history: new Float64Array(10) };
}

// 선택된 실제 장치만 요구한다. 생성 시 OS 시각/우선순위나 시계 입력을 실행하지 않는다.
function need(device, name) { if (typeof device !== 'function') throw new Error('R 시계의 실제 장치 미연결:' + name); return device; }

// signed DWORD의 나머지를 실제 history 인덱스로 사용한다. 음수 배열 접근을 정상 슬롯으로 감싸지 않는다.
function historyIndex(frame) { const index = (frame | 0) % 10; if (index < 0) throw new RangeError('R FullTime frame 감김 뒤 history 음수 물리 범위'); return index; }

// x87 signed64 절삭의 lowDWORD다. NaN/무한/범위 밖의 indefinite도 하위0이다.
export function truncateRootSeconds(seconds) {
    if (!Number.isFinite(seconds) || seconds < -(2 ** 63) || seconds >= 2 ** 63) return 0;
    return Number(BigInt.asUintN(32, BigInt(Math.trunc(seconds))));
}

// 상태는 복사하지 않으며 전송/예약/메인 루프가 같은 객체를 빌린다. devices는 milliseconds·초 경계·우선순위의 호스트 장치다.
export class RootClock {
    // 현재 프로세스 전역과 선택된 호스트/원문 진단 장치다.
    #state; #devices; #assertion;
    // 생성은 참조만 보관한다. 사용: new RootClock(state, devices, assertion).
    constructor(state, devices = {}, assertion) {
        if (!(state?.history instanceof Float64Array) || state.history.length !== 10) throw new TypeError('R 시계의 실제10칸 history 필요');
        this.#state = state; this.#devices = devices; this.#assertion = assertion;
    }
    // 같은 현재 전역을 조회하며 사본이나 새 프레임을 만들지 않는다.
    state() { return this.#state; }
    // 원문의 DWORD 감김→remainder/1000+quotient 순서다. wall/game은 각각 별도 장치 캡처다.
    #capture(synchronized) {
        const state = this.#state, now = need(this.#devices.milliseconds, 'milliseconds')();
        const milliseconds = (Math.imul(state.baseSeconds, 1000) + now - state.originMilliseconds - (synchronized ? state.synchronizationMilliseconds : 0)) >>> 0;
        return (milliseconds % 1000) / 1000 + Math.floor(milliseconds / 1000);
    }
    // 동기 보정/누적 정지를 빼지 않은 현재 wall 시각을 새로 캡처한다.
    captureWall() { return this.#capture(false); }
    // 원문 진단은 정지 중에도 먼저 호출하며 복귀한 뒤 현재 깊이/시각을 다시 읽는다.
    captureGame() {
        const state = this.#state;
        if (state.synchronizationMilliseconds && state.pausedTotal !== 0) need(this.#assertion, 'assertion')('serverDiffMils == 0.0 || timeStoppedAccumulator == 0.0', 'c:\\ns\\zacket\\fulltime.cpp', 77);
        return state.pauseDepth ? state.pausedGame : this.#capture(true) - state.pausedTotal;
    }
    // 최초 깊이0에서만 게임 시각을 저장하고 DWORD 증가를 수행한다.
    pause() { const state = this.#state; if (!state.pauseDepth) state.pausedGame = this.captureGame(); state.pauseDepth = (state.pauseDepth + 1) >>> 0; }
    // 마지막 깊이를 해제한 경우에만 현재 시각에서 누적 정지 시간을 계산한다.
    resume() { const state = this.#state; if (state.pauseDepth) { state.pauseDepth = (state.pauseDepth - 1) >>> 0; if (!state.pauseDepth) state.pausedTotal = (this.captureGame() - state.pausedGame) + state.pausedTotal; } }
    // CaptureGame의 nonzero 관문과 다른 원문 signed 양수 판정이다.
    isPaused() { return (this.#state.pauseDepth | 0) > 0; }
    // 누적 정지 시간만 지우며 원점/현재 프레임/깊이는 유지한다.
    resetAccumulator() { this.#state.pausedTotal = 0; }
    // 저장된 wall의 정수 초를 조회하며 새 호스트 시각을 읽지 않는다.
    now() { return truncateRootSeconds(this.#state.wall); }
    // game→별도wall→first/delta→history/FPS→DWORD 번호 순서다. 9간격 평균의 분자10도 원문 그대로다.
    tick() {
        const state = this.#state, previous = state.game;
        state.delta = previous; state.game = this.captureGame(); state.wall = this.captureWall(); if (state.firstGame === 0) state.firstGame = state.game; state.delta = state.game - previous;
        if (!(state.initializationFlags & 1)) { state.initializationFlags = (state.initializationFlags | 1) >>> 0; state.history.fill(0); }
        const frame = state.frameNumber | 0; state.history[historyIndex(state.frameNumber)] = state.wall;
        if (frame > 0) { const duration = state.wall - state.history[historyIndex((state.frameNumber + 9) >>> 0)]; state.instantaneousFps = duration > 0 ? 1 / duration : -1; }
        if (frame > 10) { const duration = state.wall - state.history[historyIndex((state.frameNumber + 1) >>> 0)]; state.averageFps = duration > 0 ? 10 / duration : -1; state.averageFrameSeconds = 1 / state.averageFps; }
        state.frameNumber = (state.frameNumber + 1) >>> 0;
    }
    // 실제 UTC 초 변경 뒤 원점/epoch와 최초Tick만 갱신한다. 대기는 이벤트 루프에 양보하고 우선순위 대여를 항상 반납한다.
    async initialize() {
        const devices = this.#devices, priority = devices.priority, previous = need(priority?.get, 'priority.get')();
        need(priority?.set, 'priority.set')('high');
        try {
            const second = need(devices.utcSecond, 'utcSecond')();
            // 초가 같은 동안만 양보하며 시각/프레임/다른 서버 전역을 초기화하지 않는다.
            while (need(devices.utcSecond, 'utcSecond')() === second) await need(devices.yield, 'yield')();
            this.#state.originMilliseconds = need(devices.milliseconds, 'milliseconds')();
            this.#state.baseSeconds = (need(devices.unixSeconds, 'unixSeconds')() - ROOT_EPOCH) >>> 0;
            this.tick();
        } finally { need(priority?.set, 'priority.set')(previous); }
    }
    // 전송이 빌리는 현재 frame wall과 별도 지역 wall 캡처를 구별한다.
    bind(hooks) { hooks.now = () => this.now(); hooks.captureNow = () => truncateRootSeconds(this.captureWall()); }
}
