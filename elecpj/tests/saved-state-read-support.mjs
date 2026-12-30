// 최초 PE 수집기의 명시 입력/외부 응답만 만든다. 제품 parser와 기대 출력 계산은 포함하지 않는다.
import assert from 'node:assert/strict';

// 원문 little endian 입력 DWORD와 NUL 문자열의 작성·관측 도우미다.
export const putSavedDword = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 바이트 배열을 16진 문자열로 바꾼다.
export const savedHex = (bytes) => Buffer.from(bytes).toString('hex');
// 바이트 앞 4바이트를 little endian DWORD로 읽는 함수와 문자열을 바이트로 바꾸는 함수이다.
const get = (bytes) => new DataView(bytes.buffer, bytes.byteOffset, 4).getUint32(0, true), ascii = (text) => new TextEncoder().encode(text);
// 원본 관측 도구의 고정976BYTE 입력만 작성한다.
export function savedStateImage(profile = 0, participants = 2, tail = 0, time = 123456789) {
    const bytes = new Uint8Array(976), names = ['SavedBattle', '.Hidden', 'Has.Dot', '', 'A'.repeat(255), 'Short']; putSavedDword(bytes, 0, profile === 5 ? 0x12345678 : 0xa004e); bytes.set(ascii(names[profile]), 4); putSavedDword(bytes, 260, 1); putSavedDword(bytes, 264, time); putSavedDword(bytes, 268, 0x8899aabb);
    for (let index = 0; index < 8; index++) { // 서로 다른8개86BYTE 입력 레코드다.
        const at = 272 + index * 86; putSavedDword(bytes, at, index + 1); putSavedDword(bytes, at + 4, 100 + index); bytes.set(ascii('New' + (index + 1)), at + 8); bytes.set(ascii('Address' + (index + 1)), at + 38); putSavedDword(bytes, at + 68, index < participants ? 0x41 : 0x201); putSavedDword(bytes, at + 72, 200 + index);
        for (let byte = 0; byte < 10; byte++) bytes[at + 76 + byte] = (index * 17 + byte * 13) & 255; // 별도 Core 입력이다.
    }
    putSavedDword(bytes, 960, 0x11223344); putSavedDword(bytes, 964, 0x55667788); putSavedDword(bytes, 968, 0x99aabbcc); putSavedDword(bytes, 972, tail); return bytes;
}
// 두 현재 Player 물리·지정 stack/전역·선택 중단을 가진 최초 수집기의 외부 장면이다.
export function savedStateReadScene(input, useBuffer = false) {
    const [present, profile, participants, tail, time, length, initial, mutation] = input.split(','), scratch = (useBuffer ? Buffer.alloc(392) : new Uint8Array(392)).fill(+initial ? 0xa5 : 0), players = [new Uint8Array(1620), new Uint8Array(1620)], cache = new Uint8Array(144).fill(0x91), handle = new Uint8Array(256), path = new Uint8Array(256), words = Array.from({ length: 5 }, () => new Uint8Array(4)), calls = {}, trace = [], data = savedStateImage(+profile, +participants, +tail, +time).subarray(0, +length);
    let activeBase = 1, position = 0, cleanup = 0, stopped = false, pending = 'BeforeSaved'; // 출력 전역과 파일 cursor의 수명이다.
    putSavedDword(scratch, 4, 1); putSavedDword(scratch, 8, 0x22334455); putSavedDword(scratch, 0, 0x201); putSavedDword(scratch, 0x3c, 0x80000000); putSavedDword(scratch, 0x40, +initial ? 0xa004e : 0);
    for (const [at, text, width] of [[0x48, 'StackA', 32], [0x68, 'StackB', 32], [0x88, 'StackFort', 256]]) { scratch.fill(0, at, at + width); scratch.set(ascii(text), at); } // 고정 stack 문자열/잔여만 작성한다.
    putSavedDword(words[0], 0, 7); putSavedDword(words[1], 0, 0x11223344); for (const word of words.slice(2)) putSavedDword(word, 0, 0xabababab); // 직접 read 전역의 이전 상위 BYTE다.
    handle.set(ascii('BeforeHandle')); path.set(ascii('!state.dat'));
    for (let block = 0; block < 2; block++) { players[block].fill(0x31 + block); for (let player = 0; player < 9; player++) { const name = ascii('Old' + block + player); players[block].set(name, player * 180 + 12); players[block][player * 180 + 12 + name.length] = 0; } } // 이전 Player 이름과 전체 미사용 padding 입력이다.
    // 외부 callback의 명시 변경과 선택 중단만 적용한다.
    const mutate = (boundary) => {
        if (!mutation.startsWith(boundary + '-')) return; const action = mutation.slice(boundary.length + 1);
        if (action === 'stop') { stopped = true; throw 'saved-stop'; }
        if (action === 'cursor976') position = 976; else if (action === 'owner8') putSavedDword(words[0], 0, 8); else if (action === 'baseB') activeBase = 2; else if (action === 'baseA') activeBase = 1; else if (action === 'flags0') putSavedDword(scratch, 0, 0); else if (action === 'time0') putSavedDword(scratch, 0x3c, 0); else if (action === 'tail1') putSavedDword(scratch, 0x34, 1); else if (action === 'tail0') putSavedDword(scratch, 0x34, 0); else assert.ok(action.startsWith('short'));
    };
    // 실제 호출 순서/현재 getter와 대상 물리 주소를 정규화한다.
    const event = (kind, text) => { trace.push(text); return calls[kind] = (calls[kind] ?? 0) + 1; };
    // 버퍼 주소를 비교해 전역 대상은 G번호, 임시 버퍼는 S오프셋으로 표기한다.
    const target = (bytes) => { for (const [index, word] of [words[0], ...words.slice(2)].entries()) if (bytes.buffer === word.buffer && bytes.byteOffset === word.byteOffset) return 'G' + index; assert.equal(bytes.buffer, scratch.buffer); return 'S' + (bytes.byteOffset - scratch.byteOffset); };
    const globals = { owner: () => words[0], subscriber: () => words[1], previousHandle: () => handle, players: () => { event('base', 'B:' + activeBase); return players[activeBase - 1]; }, tail: words.slice(2).map((word) => () => word) };
    const hooks = {
        path: () => { const count = event('path', 'P'); mutate('path' + count); return path; }, exists: (name) => { assert.equal(name, '!state.dat'); const count = event('exists', 'E:!state.dat'); mutate('exists' + count); return +present; },
        open: (name, object, first, second) => { assert.equal(name, '!state.dat'); assert.equal(object.length, 24); assert.equal(first | second, 0); const count = event('open', 'O:!state.dat:0:0'); mutate('open' + count); return 101; },
        read: (file, bytes, limit) => { assert.equal(file, 101); assert.equal(limit, 0xffffffff); const boundary = 'read' + ((calls.read ?? 0) + 1); let count = Math.min(bytes.length, Math.max(0, data.length - position)); if (mutation === boundary + '-short0') count = 0; else if (mutation === boundary + '-short2') count = Math.min(count, 2); bytes.set(data.subarray(Math.min(position, data.length), Math.min(position, data.length) + count)); position += count; const number = event('read', 'R:' + target(bytes) + ':' + bytes.length + ':' + count); mutate('read' + number); return count; },
        close: (file, object) => { assert.equal(file, 101); assert.equal(object.length, 24); if (stopped) cleanup = 1; const count = event('close', 'D'); mutate('close' + count); },
        pending: (name) => { pending = name; const count = event('pending', 'N:' + Buffer.from(name, 'latin1').toString('hex')); mutate('pending' + count); }, initializeCore: (core) => { assert.equal(core.length, 10); core.fill(0); const count = event('init', 'I'); mutate('init' + count); },
        metadata: (number, subscriber, core) => { assert.ok(number < 9); putSavedDword(cache, number * 16, subscriber); cache.set(core, number * 16 + 4); const count = event('metadata', 'M:' + number + ':' + subscriber + ':' + savedHex(core)); mutate('metadata' + count); },
    };
    return { scratch, globals, hooks, calls, data, players, words, handle, trace, state: () => [...words.map(get), activeBase, position, cleanup].join(','), pending: () => pending ? Buffer.from(pending, 'latin1').toString('hex') : '-', raw: () => [handle, cache, ...players].map(savedHex).join('') };
}
