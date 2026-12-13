// 검사 C++가 관측한 실제 시각 호출을 해독하고, 순서가 다르면 중단하는 JS 시각 공급원을 만든다.
// 사용: parseCppTimeTape(원시 바이트), new CppTimeTapeSource(원시 바이트).
import { Buffer } from 'node:buffer';

// 머리·14BYTE 두 호출 반복 구간·정상 마감 표지를 검증한다. 호출 종류와 반복 수를 생략하지 않는다.
export function parseCppTimeTape(input) {
    if (!(input instanceof Uint8Array)) throw new TypeError('C++ 시각 기록은 바이트여야 합니다.');
    const bytes = Buffer.from(input.buffer, input.byteOffset, input.byteLength), segments = [];
    if (bytes.length < 22 || !bytes.subarray(0, 8).equals(Buffer.from('NSTIME02')) || (bytes.length - 8) % 14) throw new Error('C++ 시각 기록 머리·길이 오류');
    let finished = false, calls = 0;
    // 기록 순서대로 모든 구간을 보존하고 잘린 정상 종료 표지는 거부한다.
    for (let at = 8; at < bytes.length; at += 14) {
        const kind = bytes[at], value = bytes.readUInt32LE(at + 1), secondKind = bytes[at + 5], secondValue = bytes.readUInt32LE(at + 6), count = bytes.readUInt32LE(at + 10);
        if (kind === 127) {
            if (value || secondKind || secondValue || count || at + 14 !== bytes.length) throw new Error('C++ 시각 기록 종료 표지 오류');
            finished = true; break;
        }
        if (kind < 1 || kind > 4 || !count || (kind === 2 && value > 0x7fffffff) || (kind === 3 && value) || (kind === 4 && value > 2)) throw new Error('C++ 시각 기록 종류·값·반복 수 오류');
        if (secondKind > 4 || (secondKind === 2 && secondValue > 0x7fffffff) || (secondKind === 3 && secondValue) || (secondKind === 4 && secondValue > 2) || (!secondKind && (secondValue || count !== 1 || at + 28 !== bytes.length))) throw new Error('C++ 시각 기록 두 번째 호출 오류');
        segments.push({ first: { kind, value }, second: secondKind ? { kind: secondKind, value: secondValue } : null, count }); calls += count * (secondKind ? 2 : 1);
        if (!Number.isSafeInteger(calls)) throw new RangeError('C++ 시각 기록 전체 호출 수 범위');
    }
    if (!finished) throw new Error('C++ 시각 기록 정상 마감 누락');
    return { segments, calls };
}

// 입력 기록의 현재 호출 종류가 맞을 때만 한 번 소비한다. 빠진 호출·시각을 합성하지 않는다.
export class CppTimeTapeSource {
    #segments; // 파일과 독립된 순서 있는 압축 구간 사본이다.
    #segment = 0; #within = 0; #consumed = 0; #calls; // 현재 구간·구간 내 소비·전체 소비와 기록된 전체 호출 수다.
    // 완성된 원시 파일만 받고 파서가 검증한 순서를 내부에서 단독 소유한다.
    constructor(bytes) { const parsed = parseCppTimeTape(bytes); this.#segments = parsed.segments; this.#calls = parsed.calls; }
    // 실제 기록은 OS 시각 모드이며 고정 프레임으로 대체하지 않는다.
    get fixedEnabled() { return false; }
    // 아직 소비하지 않은 관측 수를 읽는다. 이 조회는 시각을 전진시키지 않는다.
    get remaining() { return this.#calls - this.#consumed; }
    // 소비 수와 다음 종류를 진단에 제공한다. 내부 구간을 반환하지 않는다.
    position() { const row = this.#segments[this.#segment]; return { consumed: this.#consumed, segment: this.#segment, within: this.#within, nextKind: row ? (this.#within % 2 ? row.second.kind : row.first.kind) : null }; }
    // 종류 불일치는 상태를 유지한 채 실패해 정확히 같은 경계에서 원인을 조사하게 한다.
    #take(kind, expectedValue = undefined) {
        const row = this.#segments[this.#segment], event = row ? (this.#within % 2 ? row.second : row.first) : null;
        if (!event || event.kind !== kind || (expectedValue !== undefined && event.value !== expectedValue)) throw new Error(`C++ 시각 재생 순서 불일치: 호출${this.#consumed}, 요청${kind}, 관측${event?.kind ?? '끝'}`);
        this.#consumed++; this.#within++;
        if (this.#within === row.count * (row.second ? 2 : 1)) { this.#within = 0; this.#segment++; }
        return event.value;
    }
    // ClientFrameClock의 현재 OS 밀리초 조회와 같은 경계다.
    milliseconds() { return this.#take(1); }
    // CRT 재시드/epoch 초기화의 실제 time32 조회와 같은 경계다.
    unixSeconds() { return this.#take(2); }
    // 원래 Client의 전진 호출 한 번만 소비한다. 메시지 펌프에서도 호출되므로 캡처 프레임 수로 해석하지 않는다.
    advanceFixed() { this.#take(3); }
    // 별도 프레임 표에 기록된 실제 시작0/종료1 경계만 소비한다. 메시지 펌프 전진과 구별한다.
    frameBoundary(phase) { if (phase !== 0 && phase !== 1 && phase !== 2) throw new RangeError('실제 프레임 경계 종류 오류'); this.#take(4, phase); }
}
