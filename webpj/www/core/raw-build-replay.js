// RawBuildReplay의 200행 실제 물리·한 프레임 실행/라벨 조회·통지를 옮긴다(225553df, WB04-E601).
// 사용: 호출자가 FILE 바이트와 상태를 판독한 뒤 현재 playing 상자·패킷과 실제 hooks로 프레임을 실행한다. 파일 선택·Client 설치는 후속 구간이다.

// 원문 고정 행 수·행 크기와 C++ 상태의 실제 이벤트/시각·인덱스/개수 크기다.
export const BUILD_REPLAY_EVENT_LIMIT = 200;
export const BUILD_REPLAY_EVENT_BYTES = 40;
export const BUILD_REPLAY_STATE_BYTES = 8016;
const EVENTS_BYTES = BUILD_REPLAY_EVENT_LIMIT * BUILD_REPLAY_EVENT_BYTES;

// 선택된 실제 하위 함수만 원문 위치에서 요구한다.
function need(fn) { if (typeof fn !== 'function') throw new Error('건설 기록 재생의 실제 하위 미연결'); return fn; }

// 원문40BYTE의 같은 물리 행을 빌린다. 좌표/지연 저장은 단정도이며 이름과 정수는 비트를 유지한다.
export class BuildReplayEvent {
    // 외부 상태가 소유한 같은40BYTE와 비정렬 필드 뷰다.
    #raw; #view;
    // 새 행 사본을 만들지 않고 caller의 실제 구간만 빌린다.
    constructor(raw) { this.#raw = raw; this.#view = new DataView(raw.buffer, raw.byteOffset, BUILD_REPLAY_EVENT_BYTES); }
    // 주소 자체를 교체하지 않고 같은 행의 쓰기 가능한 바이트를 빌린다.
    get raw() { return this.#raw; }
    // NUL 포함20BYTE 이름의 현재 쓰기 가능한 구간이다.
    get name() { return this.raw.subarray(0, 20); }
    // 같은 원문 단정도 X/Y와 signed 인자/회전·지연이다. 쓰기는 해당 필드만 바꾼다.
    get x() { return this.#view.getFloat32(20, true); } set x(value) { this.#view.setFloat32(20, value, true); }
    // 건설 재생 항목의 y 좌표를 단정도 float 로 읽고 쓴다.
    get y() { return this.#view.getFloat32(24, true); } set y(value) { this.#view.setFloat32(24, value, true); }
    // 건설 재생 항목의 정수 인자를 읽고 쓴다.
    get argument() { return this.#view.getInt32(28, true); } set argument(value) { this.#view.setInt32(28, value, true); }
    // 건설 재생 항목의 회전값을 부호 있는 정수로 읽고 쓴다.
    get rotation() { return this.#view.getInt32(32, true); } set rotation(value) { this.#view.setInt32(32, value, true); }
    // 건설 재생 항목의 지연 시간을 단정도 float 로 읽고 쓴다.
    get delay() { return this.#view.getFloat32(36, true); } set delay(value) { this.#view.setFloat32(36, value, true); }
    // bit_cast가 필요한 현재 좌표/인자 DWORD를 산술 float 변환 없이 읽는다.
    bits(offset) { return this.#view.getUint32(offset, true); }
}

// 이벤트200개와 double 이전 시각·현재/개수 DWORD를 실제 C++ 구조체 배치로 소유한다.
export class BuildReplayState {
    // 같은 원문 상태 바이트와 고정 행 뷰다. 미판독 tail은 호출자의 입력을 보존한다.
    #raw; #events; #view;
    // 기본0은 C++ 호스트의 명시 초기값이며 원본 미정 heap의 관측값이라고 주장하지 않는다.
    constructor(raw = new Uint8Array(BUILD_REPLAY_STATE_BYTES)) {
        if (!(raw instanceof Uint8Array) || raw.length < BUILD_REPLAY_STATE_BYTES) throw new TypeError('건설 재생 실제 상태8016BYTE 필요');
        this.#raw = raw.subarray(0, BUILD_REPLAY_STATE_BYTES); this.#view = new DataView(raw.buffer, raw.byteOffset, BUILD_REPLAY_STATE_BYTES);
        // 각 뷰는 같은 이벤트 행만 빌리며 나머지 원문 물리를 복사/초기화하지 않는다.
        this.#events = Object.freeze(Array.from({ length: BUILD_REPLAY_EVENT_LIMIT }, (_, index) => new BuildReplayEvent(this.raw.subarray(index * BUILD_REPLAY_EVENT_BYTES, (index + 1) * BUILD_REPLAY_EVENT_BYTES))));
    }
    // 같은 실제 구조체와 고정 행 뷰이며 필드에 쓰되 주소를 새 배열로 교체하지 않는다.
    get raw() { return this.#raw; } get events() { return this.#events; }
    // 원문 double 시각과 unsigned32 저장/읽기다. signed 비교는 Run의 실제 위치에서만 한다.
    get previousTime() { return this.#view.getFloat64(EVENTS_BYTES, true); } set previousTime(value) { this.#view.setFloat64(EVENTS_BYTES, value, true); }
    // 재생 기록에서 현재 처리 위치(current)를 부호 없는 정수로 읽고 쓴다.
    get current() { return this.#view.getUint32(EVENTS_BYTES + 8, true); } set current(value) { this.#view.setUint32(EVENTS_BYTES + 8, value, true); }
    // 재생 기록에 담긴 항목 수를 부호 없는 정수로 읽고 쓴다.
    get count() { return this.#view.getUint32(EVENTS_BYTES + 12, true); } set count(value) { this.#view.setUint32(EVENTS_BYTES + 12, value, true); }
}

// C 런타임의 공백은 ASCII 여섯 문자이며 기록 이름의 바이트 판독에도 사용한다.
function replaySpace(code) { return code === 32 || (code >= 9 && code <= 13); }

// 양의 유리수를 지정된 이진 자리에서 짝수 우선으로 반올림한다.
function replayRoundRatio(numerator, denominator, shift) {
    if (shift >= 0) numerator <<= BigInt(shift); else denominator <<= BigInt(-shift);
    const quotient = numerator / denominator, remainder = numerator % denominator, twice = remainder * 2n;
    return quotient + (twice > denominator || (twice === denominator && (quotient & 1n) !== 0n) ? 1n : 0n);
}

// 정확한 양의 유리수를 IEEE 단정도 비트로 반올림한다. double 중간 반올림을 거치지 않는다.
function replayFloatBits(numerator, denominator, negative) {
    const sign = negative ? 0x80000000 : 0;
    if (numerator === 0n) return sign >>> 0;
    let exponent = numerator.toString(2).length - denominator.toString(2).length;
    if (exponent >= 0 ? numerator < (denominator << BigInt(exponent)) : (numerator << BigInt(-exponent)) < denominator) exponent -= 1;
    if (exponent > 127) return (sign | 0x7f800000) >>> 0;
    if (exponent < -126) {
        const mantissa = replayRoundRatio(numerator, denominator, 149);
        return (sign | Number(mantissa)) >>> 0;
    }
    let mantissa = replayRoundRatio(numerator, denominator, 23 - exponent);
    if (mantissa === 0x1000000n) { mantissa >>= 1n; exponent += 1; }
    if (exponent > 127) return (sign | 0x7f800000) >>> 0;
    return (sign | ((exponent + 127) << 23) | (Number(mantissa) & 0x7fffff)) >>> 0;
}

// 숫자 토큰을 정확한 유리수로 변환한 뒤 원문 float의 비트를 계산한다.
function replayNumericFloatBits(token) {
    const negative = token.startsWith('-'), unsigned = token.replace(/^[+-]/u, '');
    if (/^inf/iu.test(unsigned)) return negative ? 0xff800000 : 0x7f800000;
    if (/^nan/iu.test(unsigned)) return negative ? 0xffffffff : 0x7fffffff;
    const hex = /^0x([0-9a-f]*)(?:\.([0-9a-f]*))?(?:p([+-]?\d+))?$/iu.exec(unsigned);
    if (hex) {
        const digits = (hex[1] + (hex[2] || '')).replace(/^0+/u, '') || '0';
        const exponent = Number(hex[3] || 0) - 4 * (hex[2] || '').length;
        if (digits === '0') return negative ? 0x80000000 : 0;
        if (exponent + 4 * digits.length > 132) return negative ? 0xff800000 : 0x7f800000;
        if (exponent + 4 * digits.length < -150) return negative ? 0x80000000 : 0;
        const value = BigInt('0x' + digits);
        return replayFloatBits(exponent >= 0 ? value << BigInt(exponent) : value, exponent < 0 ? 1n << BigInt(-exponent) : 1n, negative);
    }
    const parts = /^(\d*)(?:\.(\d*))?(?:e([+-]?\d+))?$/iu.exec(unsigned);
    const digits = (parts[1] + (parts[2] || '')).replace(/^0+/u, '') || '0';
    const exponent = Number(parts[3] || 0) - (parts[2] || '').length;
    if (digits === '0') return negative ? 0x80000000 : 0;
    if (exponent + digits.length > 39) return negative ? 0xff800000 : 0x7f800000;
    if (exponent + digits.length < -45) return negative ? 0x80000000 : 0;
    const value = BigInt(digits);
    return replayFloatBits(exponent >= 0 ? value * 10n ** BigInt(exponent) : value, exponent < 0 ? 10n ** BigInt(-exponent) : 1n, negative);
}

// 기록 FILE의 현재 커서를 소유하며 scanf의 필드별 부분 쓰기를 유지한다.
class BuildReplayScanner {
    // bytes는 호출자가 소유한 원래 FILE 바이트이며 position은 다음 판독 위치다.
    constructor(bytes) {
        this.bytes = bytes; this.position = 0; this.text = '';
        // 전체 파일을 매 숫자마다 다시 변환하지 않도록 원시 바이트를 한 번만 보관한다.
        for (let at = 0; at < bytes.length; at += 8192) this.text += String.fromCharCode(...bytes.subarray(at, at + 8192));
    }
    // 공백 서식과 숫자 변환 앞에서 현재 ASCII 공백을 소비한다.
    space() { while (this.position < this.bytes.length && replaySpace(this.bytes[this.position])) this.position += 1; }
    // 지정한 리터럴을 순서대로 소비하며 처음 다른 바이트에서 멈춘다.
    literal(text) {
        // text 의 글자를 순서대로 소비하며 다른 바이트가 나오면 false 를 돌려준다.
        for (const char of text) { if (this.bytes[this.position] !== char.charCodeAt(0)) return false; this.position += 1; }
        return true;
    }
    // 나머지 원시 바이트를 한 바이트 문자로 읽어 숫자 토큰을 판별한다.
    tail() { return this.text.slice(this.position); }
    // scanf %d의 부호 있는 32비트 결과를 같은 필드에 쓴다.
    integer(event, field) {
        this.space(); const match = /^[+-]?\d+/u.exec(this.tail()); if (!match) return false;
        this.position += match[0].length;
        let value = BigInt(match[0]); // CRT의 64비트 변환이 넘치면 먼저 signed64 한계로 포화한다.
        if (value > 0x7fffffffffffffffn) value = 0x7fffffffffffffffn;
        if (value < -0x8000000000000000n) value = -0x8000000000000000n;
        event[field] = Number(BigInt.asIntN(32, value)); return true;
    }
    // scanf %f의 decimal·hex·무한대·NaN을 원문 단정도 필드에 쓴다.
    float(event, offset) {
        this.space(); const tail = this.tail();
        const match = /^[+-]?(?:(?:inf(?:inity)?)|(?:nan(?:\([a-z0-9_]*\))?)|(?:0x(?:[0-9a-f]+(?:\.[0-9a-f]*)?|\.[0-9a-f]+)(?:p[+-]?\d+)?)|(?:(?:\d+(?:\.\d*)?|\.\d+)(?:e[+-]?\d+)?))/iu.exec(tail);
        if (!match) return false;
        const token = match[0], following = tail[token.length];
        // CRT는 시작한 지수를 완성하지 못하면 해당 숫자 변환 전체를 실패한다.
        if (((following === 'e' || following === 'E') && !/^[-+]?0x/iu.test(token)) || ((following === 'p' || following === 'P') && /^[-+]?0x/iu.test(token))) return false;
        if (/^[+-]?nan$/iu.test(token) && following === '(') return false; // 닫히지 않은 NaN payload도 전체 변환 실패다.
        this.position += token.length;
        new DataView(event.raw.buffer, event.raw.byteOffset, event.raw.byteLength).setUint32(offset, replayNumericFloatBits(token), true); return true;
    }
    // 한 행의 이름과 다섯 필드를 C++ 판독 순서대로 쓴다. EOF는 -1이다.
    event(event) {
        this.space(); if (this.position >= this.bytes.length) return -1;
        let size = 0;
        // 공백 전까지 사건 이름을 최대 19바이트 읽어 저장한다.
        while (size < 19 && this.position < this.bytes.length && !replaySpace(this.bytes[this.position])) { event.name[size] = this.bytes[this.position]; size += 1; this.position += 1; }
        event.name[size] = 0;
        if (this.position < this.bytes.length && !replaySpace(this.bytes[this.position])) throw new RangeError('건설 재생 이름의 원문20BYTE 범위 초과');
        this.space(); if (!this.literal('(') || !this.float(event, 20) || !this.literal(',') || !this.float(event, 24) || !this.literal(')')) return 1;
        this.space(); if (!this.literal('canon=') || !this.integer(event, 'argument')) return 1;
        this.space(); if (!this.literal('rotation=') || !this.integer(event, 'rotation')) return 1;
        this.space(); if (!this.literal('delta=') || !this.float(event, 36)) return 1;
        this.space(); return 6;
    }
}

// 4955b0: 기록의 완전한 행만 세고 부분 행에 이미 쓴 바이트와 실패 접두를 보존한다.
// 사용: readBuildReplay(bytes, state, { now, assertion }); 200행 이후 진단과 실제 EOF도 처리한다.
export function readBuildReplay(bytes, state, hooks) {
    if (!(bytes instanceof Uint8Array) || !(state instanceof BuildReplayState)) throw new TypeError('건설 기록의 FILE 바이트와 실제 상태 필요');
    const scanner = new BuildReplayScanner(bytes); let count = 0;
    // 완전한 행만 누적하고 한도 도달 시 진단 후 EOF를 한 번 더 확인한다.
    for (;;) {
        if (count >= BUILD_REPLAY_EVENT_LIMIT) {
            need(hooks.assertion)('i < NUM_EVENTS', '.\\Recorder.cpp', 0x69);
            const overflow = new BuildReplayEvent(new Uint8Array(BUILD_REPLAY_EVENT_BYTES));
            if (scanner.event(overflow) !== -1) throw new RangeError('건설 기록의 원문200행 밖 부분 scanf 쓰기');
            break;
        }
        if (scanner.event(state.events[count]) !== 6) break;
        count += 1;
    }
    state.current = 0; state.count = count; state.previousTime = need(hooks.now)();
}

// count 이후라도 같은200행 물리는 조회하고, 실제 배열 밖 주소만 거부한다.
function current(state) { const index = state.current; if (index >= BUILD_REPLAY_EVENT_LIMIT) throw new RangeError('건설 재생 현재 이벤트 물리 범위'); return state.events[index]; }
// 현재 원문 BYTE의 첫 NUL까지만 읽는다. 라벨은 접두 검사 없이 두 BYTE를 생략한다.
function name(event, offset = 0) {
    const bytes = event.name; let result = '';
    // 두 번째 BYTE 앞의 NUL을 라벨 구간의 종료로 대신하지 않는다.
    for (let index = offset; index < bytes.length; index += 1) { if (bytes[index] === 0) return result; result += String.fromCharCode(bytes[index]); }
    throw new RangeError('건설 재생 이벤트 이름 NUL 누락');
}
// 정해진 폭의 lowBYTE만 쓰며 품질/시각/인접 필드는 보존한다.
function put(bytes, offset, value, width = 4) { for (let index = 0; index < width; index += 1) bytes[offset + index] = value >>> (index * 8); }

//4957a0: 한 프레임 한 이벤트만 소비한다. playing은 같은 현재 DWORD의 {value} 참조이고 packet은 최소25BYTE다.
export function runBuildReplayFrame(state, playing, packet, hooks) {
    const index = state.current;
    if ((index | 0) >= (state.count | 0)) { playing.value = 0; need(hooks.kill)(); return; }
    const event = current(state);
    if (!(need(hooks.now)() - state.previousTime > event.delay)) return;
    state.previousTime = need(hooks.now)(); state.current = index + 1;
    if (!need(hooks.validPoint)(event.x, event.y)) return;
    if (!(packet instanceof Uint8Array) || packet.length < 25) throw new RangeError('건설 재생 송신의 현재25BYTE 부족');
    need(hooks.constructPacket)(packet);
    const type = need(hooks.findType)(name(event)); put(packet, 9, event.bits(24)); packet[4] = type; put(packet, 5, event.bits(20)); put(packet, 13, event.bits(28), 2); packet[15] = event.rotation;
    need(hooks.send)(9, packet.subarray(0, 25));
}

//495710: 현재 이벤트의 보드 유효성만 판정한다. 이름 접두/count로 라벨을 추정하지 않는다.
export function isBuildReplayLabel(state, hooks) { const event = current(state); return !need(hooks.validPoint)(event.x, event.y); }
//495730: NULL callback은 실제 이벤트 조회보다 먼저 생략한다. 좌표 판정 효과 뒤 같은 행의 현재 이름을 읽는다.
export function notifyBuildReplayLabel(state, sid, hooks) {
    if (!hooks.label) return;
    const event = current(state); const label = need(hooks.validPoint)(event.x, event.y) ? '' : name(event, 2); hooks.label(label, sid >>> 0);
}
