// ClientBuildReplay의 장기 전역·현재 context와 재생 프로세스 수명이다.
// 최신 rec 선택·제품 ProcessForm 부착/키 입력은 Client 연결 단계에 남는다.
import { BuildReplayState, isBuildReplayLabel, notifyBuildReplayLabel, readBuildReplay, runBuildReplayFrame } from './raw-build-replay.js';
import { SquidProcess } from './squid-process.js';

// Client의 실제 playing DWORD와 현재 context 약한 대여다. 반납이 playing을 임의로0으로 바꾸지 않는다.
export class ClientBuildReplayGlobals {
    // 최초 BSS0과 빈 weak 포인터다. 실제 생성 부모가 publish/playing1을 판독 전에 쓴다.
    #playing = 0; current = null;
    // 같은 DWORD 비트로 읽고 쓰며 Source의 다른 전역과 합치지 않는다.
    get playing() { return this.#playing; } set playing(value) { this.#playing = value >>> 0; }
}

// 실제 프로세스가 강하게 소유할 상태/장치다. 현재 전역은 WeakRef로만 빌린다.
export class ClientBuildReplayContext {
    // 원문 기본 초기 상태와 현재 Client 장치 표다. 생성 자체는 게임/파일 효과가 없다.
    state = new BuildReplayState(); hooks = {};
    // GC 시점과 무관하게 shared_ptr 소멸의 수명 종료를 구별하는 웹 관문이다.
    #disposed = false;
    // 실제 부모가 context의 마지막 소유를 반납할 때 호출한다. playing이나 이벤트를 초기화하지 않는다.
    dispose() { this.#disposed = true; }
    // 현재 weak 참조가 남아도 호스트 소유가 끝났는지 판단한다.
    get disposed() { return this.#disposed; }
}

// 같은 Kernel/Form이 소유하는 기록 재생 프로세스다. 생성 중 실제 현재 객체를 공개하고 바이트를 읽는다.
// 사용: new ClientBuildReplayProcess(globals, bytes, hooks)를 실제 host.attach로 부착한다.
export class ClientBuildReplayProcess extends SquidProcess {
    // 프로세스가 강하게 보유하는 Client 전역·상태와 C++ 호스트의 25바이트 송신 물리다.
    #globals; #context; #packet = new Uint8Array(25);
    // 프레임 도중 Kill이 소유권을 반납해도 현재 호출의 context는 복귀까지 유지한다.
    #active = 0; #destroyed = false;

    // 실제 publish와 playing=1은 입력 판독 전에 일어난다. 판독 예외 시 context만 반납한다.
    constructor(globals, bytes, hooks) {
        super();
        if (!(globals instanceof ClientBuildReplayGlobals)) throw new TypeError('건설 재생 현재 전역 미설치');
        this.#globals = globals; this.#context = new ClientBuildReplayContext(); this.#context.hooks = { ...hooks };
        globals.current = new WeakRef(this.#context); globals.playing = 1;
        try { readBuildReplay(bytes, this.#context.state, this.#context.hooks); }
        catch (error) { this.#context.dispose(); throw error; }
    }

    // 한 프레임은 현재 context를 보유하고 원문 Run의 종료·송신을 실제 호스트에 전달한다.
    runFrame() {
        if (this.#destroyed) throw new Error('반납된 건설 재생 프로세스 실행');
        const context = this.#context, globals = this.#globals, process = this;
        const playing = { get value() { return globals.playing; }, set value(value) { globals.playing = value; } };
        this.#active += 1;
        try {
            runBuildReplayFrame(context.state, playing, this.#packet, { ...context.hooks, kill: () => {
                if (!process.host) throw new Error('재생 Run의 실제 Host 미설치'); process.host.kill(process, 0);
            } });
        } finally { this.#active -= 1; if (this.#destroyed && !this.#active) context.dispose(); }
    }

    // Kernel 소멸은 playing을 바꾸지 않으며 실행 중 context는 해당 호출이 끝난 뒤 반납한다.
    destroy() { if (this.#destroyed) return; this.#destroyed = true; if (!this.#active) this.#context.dispose(); }
}

// 판독 후 현재 Player source와 TYPE을 조회해 원문의 flags 0x10으로 실제 호스트에 부착한다.
// 사용: startClientBuildReplay(globals, bytes, hooks, { records, battleOwner, processType, host, kernel }).
export function startClientBuildReplay(globals, bytes, hooks, devices) {
    const process = new ClientBuildReplayProcess(globals, bytes, hooks);
    try {
        const records = devices.records(), owner = devices.battleOwner() >>> 0, offset = owner * 180 + 0x9c;
        if (!(records instanceof Uint8Array) || offset + 4 > records.length) throw new RangeError('건설 재생 현재 Player 물리 범위');
        const source = new DataView(records.buffer, records.byteOffset, records.byteLength).getUint32(offset, true);
        if (source > 65535) throw new RangeError('기록 재생 현재 source SID의 WORD 범위');
        const type = devices.processType() >>> 0, attached = devices.host().attach(process, type, source, 0x10);
        if (!attached) process.destroy(); // 부모가 비활성이면 C++의 미인계 unique_ptr이 소멸한다.
        return attached;
    } catch (error) {
        const kernel = devices?.kernel;
        // Kernel 등록 전 실패만 호출자가 반납한다. 등록 후 부분 실패는 Kernel의 실제 소유권을 보존한다.
        if (!kernel || typeof kernel.find !== 'function' || typeof kernel.get !== 'function' || (kernel.find(process) === 0 && kernel.get(0) !== process)) process.destroy();
        throw error;
    }
}

// 매 호출의 현재 weak 포인터를 잠가 같은 호출 동안 강하게 보유한다. stale을 빈 이벤트로 대체하지 않는다.
function current(globals) {
    if (!globals) throw new Error('현재 건설 재생 전역 미연결');
    const context = globals.current?.deref(); if (!context || context.disposed) throw new Error('현재 건설 재생 객체의 호스트 수명 종료'); return context;
}
// 현재 객체의 실제 상태/장치로495710을 호출하며 이전 context를 값으로 고정하지 않는다.
export function currentBuildReplayIsLabel(globals) { const context = current(globals); return isBuildReplayLabel(context.state, context.hooks); }
// 현재 객체를 먼저 요구한 뒤495730의 callback/현재 이름/SID 처리를 실행한다.
export function notifyCurrentBuildReplay(globals, sid) { const context = current(globals); notifyBuildReplayLabel(context.state, sid, context.hooks); }
