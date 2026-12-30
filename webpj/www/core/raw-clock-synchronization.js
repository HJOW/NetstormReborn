// Commander 시간 표본의 장기 저장소와 시간 동기화 본체를 옮긴 모듈이다(cpppj `o/RawClockSynchronization.h/.cpp`, 10.78 전용).
// 원문 BSS 표본과 진단값을 서버/Commander 의 서로 다른 초기화 범위로 장기 보유한다.
//  - latencyMilliseconds(005c8bf0)·sent(005c8bf8)·received(005c8bfc): 단방향 지연·송신·수신 현재 DWORD. next(005c8c08): 현재 벽시각 기한(double), 0 은 예약 없음.
//  - samples(005c8c10): 실제 70×32BYTE 이다. 헤더/미작성 4BYTE 도 각 표본 안에 보존한다.
// 일반 등록·서버 초기화·Commander 연결·수신·Poll은 RawClockSynchronization 이 같은 데이터와 분배기를 빌려 처리한다.
// 실제 Client는 같은 장기 데이터 owner가 있는 등록 시점에만5번 고정 수신기/baseline을 보존한다. 독립 주입은 기존 일반 등록을 유지한다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-11-12 WB04-E335: 데이터 구조 추가, 2026-11-15 WB04-E515~E517: 일반 등록·수신·Poll 이식)
import { sortClockSamples } from './ucrt-clock-sort.js';

// 표본 개수와 표본 한 칸의 바이트 수이다. (2026-11-12 WB04-E335)
export const CLOCK_SAMPLE_COUNT = 70;
export const CLOCK_SAMPLE_BYTES = 32;

// 시간 동기화의 장기 보관 데이터이다. 사용: const data = new ClockSynchronizationData(); data.sent = 1; data.samples[0][8] = 0x40. DWORD 필드는 쓰기에서 부호 없는 32비트로 감긴다. (2026-11-12 WB04-E335)
export class ClockSynchronizationData {
    // 지연(밀리초)·송신·수신 카운터 세 DWORD 이다.
    #counters = new Uint32Array(3);
    // 다음 표본 송신 벽시각 기한(double)이다. 0 은 예약 없음이다.
    next = 0;
    // 70×32BYTE 표본 표이다(표본마다 독립 Uint8Array).
    samples = Array.from({ length: CLOCK_SAMPLE_COUNT }, () => new Uint8Array(CLOCK_SAMPLE_BYTES));

    // 시간 동기화의 지연 시간(밀리초) 카운터를 돌려준다.
    get latencyMilliseconds() { return this.#counters[0]; }

    // 지연 시간(밀리초) 카운터를 갱신한다.
    set latencyMilliseconds(next) { this.#counters[0] = next; }

    // 지금까지 보낸 시간 패킷 수를 돌려준다.
    get sent() { return this.#counters[1]; }

    // 보낸 시간 패킷 수 카운터를 갱신한다.
    set sent(next) { this.#counters[1] = next; }

    // 지금까지 받은 시간 패킷 수를 돌려준다.
    get received() { return this.#counters[2]; }

    // 받은 시간 패킷 수 카운터를 갱신한다.
    set received(next) { this.#counters[2] = next; }
}

// 시간 패킷과 표본은 32바이트이고 세 시각은 비정렬 little-endian double 이다. (2026-11-15 WB04-E515)
const CLOCK_PACKET_BYTES = 32;

// 선택된 시계·응답 장치만 사용 시점에 요구한다. (2026-11-15 WB04-E515)
function needClockHook(hook) {
    if (typeof hook !== 'function') throw new Error('시간 동기화의 실제 장치 미연결');
    return hook;
}

// 시간 패킷의 물리 범위를 확인하고 같은 바이트의 DataView 를 돌려준다. (2026-11-15 WB04-E515)
function clockView(packet) {
    if (!(packet instanceof Uint8Array) || packet.length < CLOCK_PACKET_BYTES) throw new RangeError('시간 수신의 실제32BYTE 범위');
    return new DataView(packet.buffer, packet.byteOffset, packet.byteLength);
}

// 표본의 세 시각만 지우고 헤더와 미사용 바이트는 보존한다. (2026-11-15 WB04-E517)
function clearClockTimes(sample) {
    const view = clockView(sample);
    view.setFloat64(8, 0, true);
    view.setFloat64(16, 0, true);
    view.setFloat64(24, 0, true);
}

// x86 signed 64비트 절삭의 하위 DWORD를 돌려준다. 범위 밖과 비유한 값은 0이다. (2026-11-15 WB04-E517)
function truncateClockDword(value) {
    if (!Number.isFinite(value) || value >= 2 ** 63 || value < -(2 ** 63)) return 0;
    return Number(BigInt.asUintN(32, BigInt(Math.trunc(value))));
}

// 같은 Client 전역·표본·패킷 분배기에 시간 응답과 주기 보정을 연결한다. (2026-11-15 WB04-E515, E517 수정)
export class RawClockSynchronization {
    // Client 의 연결·응답 모드·시계 보정을 빌린다.
    #globals;
    // Client 수명의 70표본과 카운터를 빌린다.
    #data;
    // 선택된 시각과 실제 응답 송신 장치를 빌린다.
    #hooks;
    #dataOwner; // 장기 고정 F가 실제 Client LocalState를 보유하며 짧은 동기화/Session 객체와 구별한다.

    // 생성은 등록이나 현재 저장소의 초기화를 수행하지 않는다. (2026-11-15 WB04-E515)
    constructor(globals, data, hooks = {}, dataOwner = null) {
        this.#globals = globals;
        this.#data = data;
        this.#hooks = hooks; this.#dataOwner = dataOwner;
    }

    // 일반 분배의 5번 빈 관찰기와 수신기를 등록한다. 수신 바이트는 원문 어댑터처럼 32바이트를 복사한다. (2026-11-15 WB04-E515)
    #register(dispatch) {
        dispatch.observe(5, () => {});
        if (this.#dataOwner) {
            dispatch.registerCanonicalDirect(5, 0x004c1f60, makeFixedClockReceiver(this.#globals, this.#data, { ...this.#hooks }, this.#dataOwner));
            dispatch.persistCanonicalBaseline(5); return; // 실제 InitializeServer/Attach 등록 시점에만 같은 장기 F/비NULL 빈 observer를 보존한다.
        }
        dispatch.register(5, (_sender, connection, packet) => {
            clockView(packet);
            this.receive(connection, Uint8Array.from(packet.subarray(0, CLOCK_PACKET_BYTES)));
        });
    }

    // 기존 표본·기한·연결은 보존하고 등록 뒤 송수신 수와 응답 모드만 갱신한다. (2026-11-15 WB04-E515)
    initializeServer(dispatch) {
        this.#register(dispatch);
        this.#data.sent = 0;
        this.#data.received = 0;
        this.#globals.replyMode = 1;
    }

    // 등록 뒤 70표본 전체를 지우고 현재 벽시각을 읽어 측정 연결을 준비한다. (2026-11-15 WB04-E515)
    attach(dispatch, connection) {
        this.#register(dispatch);
        // 각 32바이트에는 헤더와 사용하지 않는 자리도 포함된다.
        for (const sample of this.#data.samples) sample.fill(0);
        const now = needClockHook(this.#hooks.wallSeconds)();
        this.#data.sent = 0;
        this.#data.received = 0;
        this.#globals.replyMode = 0;
        this.#data.next = now;
        this.#globals.connection = connection >>> 0;
    }

    // 응답 모드에서는 게임 시각을 돌려주고, 측정 모드에서는 첫 요청 시각 일치 표본을 갱신한다. (2026-11-15 WB04-E515)
    receive(connection, packet) {
        const view = clockView(packet);
        const address = new Uint8Array(20);
        address[0] = 2;
        if (connection.flags & 0x220) address.set(connection.address);
        if (this.#globals.replyMode) {
            const now = needClockHook(this.#hooks.gameSeconds)();
            view.setFloat64(16, now, true);
            needClockHook(this.#hooks.reply)(connection, packet.subarray(0, CLOCK_PACKET_BYTES), (connection.flags & 0x220) ? address : null);
            return;
        }
        const now = needClockHook(this.#hooks.wallSeconds)();
        view.setFloat64(24, now, true);
        // 중복 요청 시각도 첫 일치 표본만 바꾸고 빈 시각도 원문처럼 비교한다.
        for (const sample of this.#data.samples) {
            if (clockView(sample).getFloat64(8, true) === view.getFloat64(8, true)) {
                this.#data.received = (this.#data.received + 1) >>> 0;
                sample.set(packet.subarray(0, CLOCK_PACKET_BYTES));
                return;
            }
        }
    }

    // 만료 표본·빠른 절반 평균·현재 기한의 송신을 원문 순서로 처리한다. (2026-11-15 WB04-E517)
    poll() {
        if (this.#globals.replyMode || !this.#globals.connection) return;
        const now = needClockHook(this.#hooks.wallSeconds)();
        const accepted = [];
        // 각 표본의 세 double만 현재 순서로 읽고 만료된 시각만 지운다.
        for (const sample of this.#data.samples) {
            const view = clockView(sample);
            const request = view.getFloat64(8, true);
            const server = view.getFloat64(16, true);
            const received = view.getFloat64(24, true);
            if (!(now - request <= 2) && received === 0) {
                clearClockTimes(sample);
                continue;
            }
            if (request !== 0 && server !== 0 && received !== 0) {
                const roundTrip = received - request;
                const offset = received - server;
                if (roundTrip >= 2 || Number.isNaN(roundTrip)) {
                    clearClockTimes(sample);
                    continue;
                }
                accepted.push({ offset, roundTrip });
            }
        }
        if (accepted.length) {
            sortClockSamples(accepted);
            const used = Math.max(Math.floor(accepted.length / 2), 1);
            let roundTrips = 0;
            let offsets = 0;
            // native CRT 순서에서 빠른 절반을 앞에서부터 누적한다.
            for (let index = 0; index < used; index += 1) {
                roundTrips += accepted[index].roundTrip;
                offsets += accepted[index].offset;
            }
            const reciprocal = 1 / used;
            const latency = (reciprocal * roundTrips) * 0.5;
            this.#data.latencyMilliseconds = truncateClockDword(1000 * latency);
            this.#globals.gameTicks = truncateClockDword((reciprocal * offsets - latency) * 1000);
        }
        if (!(((this.#data.sent | 0) <= 30 || this.#data.received !== 0) && this.#data.next !== 0 && this.#data.next <= now)) return;
        // 오래된 시각을 지우며 첫 빈 표본만 선택해 같은 버퍼를 송신한다.
        for (const sample of this.#data.samples) {
            const view = clockView(sample);
            if (now - view.getFloat64(8, true) > 30) clearClockTimes(sample);
            if (view.getFloat64(8, true) !== 0) continue;
            clearClockTimes(sample);
            sample[1] = 5;
            sample[2] = 32;
            sample[3] = 0;
            view.setFloat64(8, now, true);
            needClockHook(this.#hooks.send)(this.#globals.connection, sample);
            this.#data.sent = (this.#data.sent + 1) >>> 0;
            break;
        }
        this.#data.next = 0;
        if ((this.#data.sent | 0) < 60) this.#data.next = now + 1;
    }
}

// 고정 F는 실제 Client 데이터/시계/Registry만 보유하며 이전 Front/Session/짧은 this를 저장하지 않는다.
function makeFixedClockReceiver(globals, data, hooks, owner) {
    return (_sender, connection, packet) => {
        void owner; if (!connection) throw new Error('시간 수신의 실제 connection 누락'); clockView(packet);
        new RawClockSynchronization(globals, data, hooks).receive(connection, packet.slice(0, CLOCK_PACKET_BYTES)); // 생성은 등록/초기화 없이 같은 현재 데이터를 읽으며 writable32BYTE만 복사한다.
    };
}

// 실제 Session의 시계 훅을 값으로 고르고 Registry만 캡처한다. persistent는 제품 Client의 frameLoginTimer 계약이다.
export function makeClientClockSynchronization(local, registry, hooks, persistent = false) {
    const selected = { gameSeconds: hooks.gameSeconds, wallSeconds: hooks.wallSeconds,
        send: (token, packet) => registry.sendDirect(token, packet),
        reply: (connection, packet, address) => {
            if (address && (address.length !== connection.address.length || address.some((byte, index) => byte !== connection.address[index]))) throw new Error('현재 내부 연결과 다른 시간 응답 주소는 웹 범위 밖');
            registry.sendDirect(registry.tokenFor(connection), packet);
        },
    }; // 실제 고정 TCP/내부 peer 외의 UDP/인터넷 목적지를 합성하지 않는다.
    return new RawClockSynchronization(local.clockSynchronization(), local.clockSamples(), selected, persistent ? local : null);
}
