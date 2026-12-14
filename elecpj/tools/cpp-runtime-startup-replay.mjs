// 같은 C++ 시작의 OS 입력을 실제 JS Runtime에 공급해 첫 주루프 캡처까지 실행한다.
// 사용: await replayCppRuntimeStartup(검증된 client). 소켓·창·임의 시드·성공 상태는 생성하지 않는다.
import { Netstorm } from '../../webpj/www/netstorm.js';
import { ClientTimeSource } from '../../webpj/www/core/client-time-source.js';
import { CppTimeTapeSource } from './cpp-time-tape.mjs';

// 시험 프로세스의 prototype 대여 범위는 하나다. 그 안의 여러 Client는 공급원 객체별 테이프를 소유한다.
let borrowed = false;

// 현재 숫자의 IEEE754 double 비트를 읽는다. 값을 반올림하거나 다시 계산하지 않는다.
export function startupDoubleBits(value) { const bytes = new DataView(new ArrayBuffer(8)); bytes.setFloat64(0, value, true); return bytes.getBigUint64(0, true).toString(); }

// 실제 초기화·초 경계 준비·첫Capture를 실행하고 원문 첫 프레임과의 결과를 호출자에게 돌려준다.
export async function replayCppRuntimeStartup(client, devices = {}) {
    return withCppRuntimeClockSources(scope => scope.start(client, devices));
}

// 여러 실제 Runtime을 같은 범위에서 준비하고 교대로 실행한다. 생성 중 최초 Unix 조회만 새 공급원과 입력을 결속한다.
export async function withCppRuntimeClockSources(run) {
    if (borrowed) throw new Error('C++ 시작 시각 공급원의 중첩 대여');
    if (typeof run !== 'function') throw new TypeError('C++ 다중 Runtime의 실제 실행 장치 계약');
    const methods = ['milliseconds', 'unixSeconds', 'advanceFixed'], owners = new WeakMap();
    const original = Object.fromEntries(methods.map(name => [name, ClientTimeSource.prototype[name]])); // 범위 밖 OS 장치는 마지막에 반드시 복구한다.
    let pending = null, active = true; // 동기 Runtime 생성에만 새 결속을 허용하며 비동기 준비 중 다른 소유자를 빌리지 않는다.
    borrowed = true;
    try {
        for (const name of methods) ClientTimeSource.prototype[name] = function () { // 현재 호출 객체의 테이프만 읽는다. 마지막으로 준비한 Client를 전역 선택하지 않는다.
            if (!active) throw new Error('C++ Runtime 시각의 종료된 범위');
            let tape = owners.get(this);
            if (!tape) {
                if (!active || !pending || name !== 'unixSeconds') throw new Error('C++ Runtime 시각의 등록되지 않은 실제 공급원');
                tape = pending; owners.set(this, tape); pending = null;
            }
            return tape[name]();
        };
        return await run({ start: (client, devices) => { if (!active) throw new Error('C++ Runtime 시각의 종료된 범위'); return prepareRuntime(client, devices, initialize); } });
    } finally { active = false; pending = null; Object.assign(ClientTimeSource.prototype, original); borrowed = false; }

    // 새 Runtime의 동기 SP 생성만 결속한다. 이후 await/본문은 이미 등록된 자기 공급원으로만 시각을 읽는다.
    function initialize(app, tape, allocationRows) {
        if (!active || pending) throw new Error('C++ Runtime 시각의 종료된 범위/동기 생성 재진입');
        pending = tape;
        try {
            let next = 0; // 같은 Client의 실제 최초 할당만 원래 초기화 순서에 제공한다.
            const allocation = allocationRows ? bytes => { if (bytes.length !== 36 || next >= allocationRows.length) throw new Error('C++ Runtime SP 최초 할당 순서 오류'); bytes.set(allocationRows[next++]); } : null;
            app._initializeClientRuntime(false, true, allocation);
            if (allocation && next !== 32) throw new Error('C++ Runtime SP 최초 할당 소비 누락');
            if (pending) throw new Error('C++ Runtime SP의 최초 Unix 공급원 미등록');
        }
        finally { pending = null; }
    }
}

// 실제 Client 하나의 준비 순서를 실행한다. 공급원 결속은 바깥의 한 범위가 소유한다.
async function prepareRuntime(client, { createApp = () => new Netstorm(), prepareAssets = null, afterCapture = null } = {}, initialize) {
    if (!client?.timeTape || !client.frameTable?.rows?.length) throw new TypeError('C++ 시작의 같은 시각 기록·프레임 표가 필요합니다.');
    if (typeof createApp !== 'function' || (prepareAssets !== null && typeof prepareAssets !== 'function') || (afterCapture !== null && typeof afterCapture !== 'function')) throw new TypeError('C++ Runtime 재생의 실제 앱/자산/프레임 장치 계약');
    const first = client.frameTable.rows[0]; // 실제 C++ 최초 캡처 경계이며 중간/종료 행으로 대체하지 않는다.
    if (first.phase !== 0 || first.offset < 4) throw new Error('C++ 첫 캡처 경계 오류');
    const tape = new CppTimeTapeSource(client.timeTape);
    const windowsPrelude = []; // JS 게임 프레임 밖에서 소비한 원본 OS 호출을 종류/값/위치 그대로 보존한다.
    const app = createApp(); if (!(app instanceof Netstorm)) throw new TypeError('C++ Runtime 재생의 실제 Netstorm 앱 필요');
    initialize(app, tape, client.spAllocation?.allocations ?? null); // 관측한 같은 실행에만 최초 입력을 제공한다.
    if (tape.position().consumed !== 1) throw new Error('C++ 시작 SP 초기화의 Unix 조회 수 불일치');
    // 원본 창 준비의 두 메시지 펌프를 게임 프레임으로 계산하지 않고 실제 순서대로 소비한다.
    for (let index = 0; index < 2; index++) { const before = tape.position(); tape.advanceFixed(); windowsPrelude.push({ stage: 'beforeOrigin', kind: 3, offset: before.consumed + 1, value: 0 }); }
    if (!await app._gameClock.prepareOrigin({ wait: async () => {} })) throw new Error('실제 JS 시작 원점 준비 미완료');
    const origin = { ...app._gameClock.time() }; // 이후 프레임 캡처가 같은 객체를 갱신하므로 이 시점의 결과만 복사한다.
    if (prepareAssets) {
        // C++ 원점 준비 뒤 창 준비의 전진만 먼저 소비한다. 이후 실제 자산 설치의 밀리초 조회는 같은 공급원에서 실행한다.
        while (tape.position().nextKind === 3 && tape.position().consumed < first.offset - 3) {
            const before = tape.position(); tape.advanceFixed(); windowsPrelude.push({ stage: 'beforeAssets', kind: 3, offset: before.consumed + 1, value: 0 });
        }
        await prepareAssets(app, tape);
    }
    // 마지막 전진/밀리초/캡처 표지 앞까지의 원본 OS 준비 호출만 소비한다. Unix/난수·게임 사건은 건너뛰지 않는다.
    while (tape.position().consumed < first.offset - 3) {
        const before = tape.position(), kind = before.nextKind;
        if (kind !== 1 && kind !== 3) throw new Error('C++ 첫 캡처 앞에 분류하지 않은 게임/시각 사건');
        const value = kind === 1 ? tape.milliseconds() : (tape.advanceFixed(), 0);
        windowsPrelude.push({ stage: 'afterOrigin', kind, offset: before.consumed + 1, value });
    }
    if (tape.position().consumed !== first.offset - 3) throw new Error('C++ 첫 캡처의 실제 호출 위치를 넘었습니다.');
    const frame = { ...app._gameClock.captureFrame() }; tape.frameBoundary(0); // 같은 실제 Clock이 전진/밀리초를 읽은 뒤 관측 경계만 소비한다.
    const random = { game: app._clientRandom.game.state, crt: app._clientRandom.crt.state }; // 직접 설정하지 않은 실제 SP/Runtime의 두 상태다.
    const capturePosition = tape.position(), body = afterCapture ? await afterCapture(app, tape) : null; // 실제 본문은 Clock 대여가 살아 있는 같은 앱에서만 이어 실행한다.
    return { role: client.role, origin, frame, bits: [startupDoubleBits(frame.game), startupDoubleBits(frame.wall), startupDoubleBits(frame.delta)], random, windowsPrelude, position: capturePosition, ...(afterCapture ? { body, finalPosition: tape.position() } : {}) };
}
