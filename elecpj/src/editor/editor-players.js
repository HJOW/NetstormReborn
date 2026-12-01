// 편집 모드의 이름/Player 필드/직접 기술 생성 부모를 현재 실제 메모리에 적용한다.

// 선택된 하위만 요구하며 앞선 실제 쓰기를 유지한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('Editor Player 장치 미연결: ' + name); return hooks[name](...args); }
// 같은 원본 주소부터 남은 물리 범위를 빌린다. Player 한 레코드로 임의 절단하지 않는다.
function at(bytes, offset) { if (!(bytes instanceof Uint8Array) || offset > bytes.length) throw new RangeError('Editor Player 현재 주소 물리 범위'); return bytes.subarray(offset); }
// NUL을 쓴 뒤 판정하는 전방 BYTE 복사다. 겹침/중간 실패의 부분 효과를 유지한다.
function copy(target, source) {
    for (let index = 0; ; index++) { // 읽기/쓰기 실제 끝에서만 거부하고 뒤의 stale BYTE는 보존한다.
        if (!(source instanceof Uint8Array) || index >= source.length || index >= target.length) throw new RangeError('Editor Player 이름 NUL/쓰기 범위');
        const value = source[index]; target[index] = value; if (!value) return;
    }
}

// owner1의 이름과 현재 handle을 먼저 쓰고 owner2..8의 기술·필드·이름·전체 eligible 타입을 처리한다.
export function initializeEditorPlayers(hooks) {
    const human = need(hooks, 'translate', 'Human Player'); copy(at(need(hooks, 'players'), 0xc0), human);
    const player = need(hooks, 'translate', 'Player'); copy(at(need(hooks, 'handle'), 0), player);
    for (let owner = 2; owner <= 8; owner++) { // 각 기술 부모와 Player 주소는 해당 owner 반복 동안 고정한다.
        const parent = need(hooks, 'technology', owner), record = at(need(hooks, 'players'), owner * 180), view = new DataView(record.buffer, record.byteOffset, record.byteLength);
        view.setUint32(0x2c, owner, true);
        const computer = need(hooks, 'translate', 'Computer #%d'), name = need(hooks, 'format', 30, computer, owner - 1); copy(at(record, 0xc), name);
        view.setUint32(0x50, (view.getUint32(0x50, true) & 0xfffffeff) | 3, true);
        for (let type = 0; type < (need(hooks, 'typeCount') | 0); type = (type + 1) | 0) { // 현재 signed count와 현재 타입 기록을 매 반복 다시 읽는다.
            const kind = need(hooks, 'typeAt', type); if (kind.group === 10 || kind.theme === 5) continue;
            need(hooks, 'createContained', parent, type >>> 0, 0, 4, 0x10, 0);
        }
    }
    need(hooks, 'finish');
}
