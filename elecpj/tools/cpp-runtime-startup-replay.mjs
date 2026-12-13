// 같은 C++ 시작의 OS 입력을 실제 JS Runtime에 공급해 첫 주루프 캡처까지 실행한다.
// 사용: await replayCppRuntimeStartup(검증된 client). 소켓·창·임의 시드·성공 상태는 생성하지 않는다.
import { Netstorm } from '../../webpj/www/netstorm.js';
import { ClientTimeSource } from '../../webpj/www/core/client-time-source.js';
import { CppTimeTapeSource } from './cpp-time-tape.mjs';

// 시험 프로세스의 prototype 대여가 겹쳐 다른 Client의 시각을 소비하지 못하게 한다.
let borrowed = false;

// 현재 숫자의 IEEE754 double 비트를 읽는다. 값을 반올림하거나 다시 계산하지 않는다.
export function startupDoubleBits(value) { const bytes = new DataView(new ArrayBuffer(8)); bytes.setFloat64(0, value, true); return bytes.getBigUint64(0, true).toString(); }

// 실제 초기화·초 경계 준비·첫Capture를 실행하고 원문 첫 프레임과의 결과를 호출자에게 돌려준다.
export async function replayCppRuntimeStartup(client, { createApp = () => new Netstorm(), prepareAssets = null, afterCapture = null } = {}) {
    if (borrowed) throw new Error('C++ 시작 시각 공급원의 중첩 대여');
    if (!client?.timeTape || !client.frameTable?.rows?.length) throw new TypeError('C++ 시작의 같은 시각 기록·프레임 표가 필요합니다.');
    if (typeof createApp !== 'function' || (prepareAssets !== null && typeof prepareAssets !== 'function') || (afterCapture !== null && typeof afterCapture !== 'function')) throw new TypeError('C++ Runtime 재생의 실제 앱/자산/프레임 장치 계약');
    const first = client.frameTable.rows[0]; // 실제 C++ 최초 캡처 경계이며 중간/종료 행으로 대체하지 않는다.
    if (first.phase !== 0 || first.offset < 4) throw new Error('C++ 첫 캡처 경계 오류');
    const tape = new CppTimeTapeSource(client.timeTape), methods = ['milliseconds', 'unixSeconds', 'advanceFixed'];
    const original = Object.fromEntries(methods.map(name => [name, ClientTimeSource.prototype[name]])); // 이 프로세스의 원래 OS 공급 장치를 보관한다.
    const windowsPrelude = []; // JS 게임 프레임 밖에서 소비한 원본 OS 호출을 종류/값/위치 그대로 보존한다.
    borrowed = true;
    try {
        // 실제 Runtime이 만든 ClientTimeSource만 관측 입력을 읽고 원래 게임/난수 몸체는 그대로 실행한다.
        for (const name of methods) ClientTimeSource.prototype[name] = function () { return tape[name](); };
        const app = createApp(); if (!(app instanceof Netstorm)) throw new TypeError('C++ Runtime 재생의 실제 Netstorm 앱 필요'); app._initializeClientRuntime(false, true);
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
    } finally { Object.assign(ClientTimeSource.prototype, original); borrowed = false; }
}
