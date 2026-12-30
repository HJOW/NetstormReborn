// 원본004b5890의 저장 상태 읽기와 부분 출력/파일 반납을 옮긴다. 파일·현재 전역 물리는 호출자가 빌린다.

// 존재 관문 전에는 scratch와 나머지 장치를 요구하지 않는다.
function need(owner, name, ...args) { if (typeof owner?.[name] !== 'function') throw new Error('저장 상태 읽기의 선택 장치 미연결:' + name); return owner[name](...args); }
// 선택된 원문 접근 폭만 검사하여 앞선 부분 출력을 보존한다.
function physical(bytes, at, width) { if (!(bytes instanceof Uint8Array) || at < 0 || width < 0 || at > bytes.length || width > bytes.length - at) throw new RangeError('저장 상태 읽기의 실제 물리 범위'); return bytes.subarray(at, at + width); }
// little endian DWORD만 읽고 쓰며 인접 필드를 건드리지 않는다.
function get(bytes, at = 0) { const view = physical(bytes, at, 4); return new DataView(view.buffer, view.byteOffset, 4).getUint32(0, true); }
// 지정 위치에 DWORD를 리틀 엔디언으로 쓴다.
function put(bytes, at, value) { const view = physical(bytes, at, 4); new DataView(view.buffer, view.byteOffset, 4).setUint32(0, value, true); }
// 같은 NUL 문자열을 BYTE 값으로 전달한다. Unicode 경로 해석은 파일 장치가 맡는다.
function text(bytes) { const end = bytes.indexOf(0); if (end < 0) throw new RangeError('저장 상태 읽기의 NUL 없는 문자열 물리'); return String.fromCharCode(...bytes.subarray(0, end)); }
// strchr('.')의 점/첫 NUL 순서를 보존한다.
function dot(bytes) { for (const byte of bytes) { if (byte === 46) return true; if (!byte) return false; } throw new RangeError('저장 상태 읽기의 점 검색 물리 끝'); }
// 읽기→한 BYTE 쓰기→NUL 판정 순서로 실제 물리 실패 전까지의 효과를 남긴다.
function copy(destination, output, source, input) { for (;;) { const byte = physical(source, input++, 1)[0]; physical(destination, output++, 1)[0] = byte; if (!byte) return; } }

// globals.owner/subscriber/tail은 같은 실제4BYTE를 돌려주는 getter다. scratch는 명시392BYTE이며 짧은 파일의 잔여를 초기화하지 않는다.
export function readSavedState(scratch, globals, hooks) {
    const path = need(hooks, 'path'); if (!need(hooks, 'exists', text(path))) return 0;
    put(scratch, 0x1c, 0); put(scratch, 0x20, 0); const object = physical(scratch, 0x0c, 24), file = need(hooks, 'open', text(path), object, 0, 0); let active = true;
    // close가 실패해도 중복 반납하지 않는다. open 실패 전에는 반납 책임이 없다.
    const close = () => { active = false; need(hooks, 'close', file, object); };
    // 원문은 읽은 길이를 검사하지 않으며 같은 target의 실제 잔여 BYTE를 계속 사용한다.
    const read = (target) => { need(hooks, 'read', file, target, 0xffffffff); };
    try {
        read(physical(scratch, 0x40, 4)); if (get(scratch, 0x40) !== 0xa004e) { close(); return 0; }
        read(physical(scratch, 0x88, 256)); const fort = physical(scratch, 0x88, scratch.length - 0x88); if (dot(fort)) { close(); return 0; }
        need(hooks, 'pending', text(fort)); const restoreOwner = need(globals, 'owner'); put(restoreOwner, 0, 0xffffffff); read(physical(restoreOwner, 0, 4)); read(physical(scratch, 0x3c, 4)); read(physical(scratch, 0x44, 4));
        let participants = 0; put(scratch, 0x30, 8); // 길이/내용에 따른 조기 종료 없이 현재 지역 카운터로8회 반복한다.
        // 참가자 8명의 저장 기록을 읽어 플레이어 정보에 반영한다.
        do {
            need(hooks, 'initializeCore', physical(scratch, 0x24, 10)); read(physical(scratch, 4, 4)); read(physical(scratch, 8, 4)); read(physical(scratch, 0x48, 30)); read(physical(scratch, 0x68, 30)); read(physical(scratch, 0, 4)); read(physical(scratch, 0x38, 4)); read(physical(scratch, 0x24, 10));
            const number = get(scratch, 4), flags = get(scratch), players = need(globals, 'players'), offset = number * 180, identity = get(scratch, 8); put(scratch, 0, flags & 0xffffffbf); put(players, offset + 0x2c, identity);
            if (get(scratch, 4) === get(need(globals, 'owner'))) { put(need(globals, 'subscriber'), 0, get(scratch, 8)); copy(need(globals, 'previousHandle'), 0, players, offset + 0x0c); }
            copy(players, offset + 0x0c, scratch, 0x48); copy(players, offset + 0x30, scratch, 0x68); put(players, offset + 0x50, get(scratch)); put(players, offset + 0x58, get(scratch, 0x38)); put(players, offset + 0x6c, get(scratch, 0x24)); put(players, offset + 0x70, get(scratch, 0x28));
            const coreTail = physical(scratch, 0x2c, 2), playerTail = physical(players, offset + 0x74, 2); playerTail[0] = coreTail[0]; playerTail[1] = coreTail[1];
            need(hooks, 'metadata', get(scratch, 4), get(scratch, 8), Uint8Array.from(physical(scratch, 0x24, 10))); const currentFlags = get(scratch); if ((currentFlags & 1) && !(currentFlags & 0x200)) participants++;
            put(scratch, 0x30, get(scratch, 0x30) - 1);
        } while (get(scratch, 0x30));
        for (const current of globals.tail) read(physical(current(), 0, 4)); // 세 고정 전역의 직접 부분 읽기다.
        put(scratch, 0x34, 0); read(physical(scratch, 0x34, 4)); if (get(scratch, 0x34)) { close(); return 0; }
        const result = participants >= 2 ? get(scratch, 0x3c) | 0 : 0; close(); return result;
    } catch (error) { if (active) close(); throw error; }
}
