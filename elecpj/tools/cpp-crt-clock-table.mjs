// 별도 CRT clock의 실제 반환값을 같은 실행의 게임 시각/프레임 위치와 검증한다.
import { parseCppTimeTape } from './cpp-time-tape.mjs';

// 손실 없는 십진 정수만 지정한 원문 범위로 읽는다.
function integer(text, min, max) {
    if (!/^(?:0|-?[1-9][0-9]*)$/u.test(text)) throw new Error('CRT clock 관측 정수 형식 오류');
    const value = Number(text);
    if (!Number.isSafeInteger(value) || value < min || value > max) throw new RangeError('CRT clock 관측 정수 범위 오류');
    return value;
}

// 게임 시각을 소비하지 않고 기록된 실제 CRT 순서/프레임/위치만 검증한다.
export function parseCppCrtClockTable(input, { timeTape, frameTable } = {}) {
    const lines = new TextDecoder('utf-8', { fatal: true }).decode(input).split('\n');
    if (lines.pop() !== '' || lines.shift() !== 'netstorm_crt_clock\t1') throw new Error('CRT clock 관측 머리/개행 오류');
    const end = lines.pop()?.split('\t'), rows = []; // 원래 정상 마감과 독립 행을 분리한다.
    if (end?.length !== 2 || end[0] !== 'end') throw new Error('CRT clock 관측 정상 마감 누락');
    const calls = integer(end[1], 0, Number.MAX_SAFE_INTEGER), total = timeTape ? parseCppTimeTape(timeTape).calls : Number.MAX_SAFE_INTEGER;
    for (const line of lines) { // 순번/시각 위치를 정렬하거나 빠진 호출을 채우지 않는다.
        const cells = line.split('\t');
        if (cells.length !== 5) throw new Error('CRT clock 관측 열 수 오류');
        const row = { sequence: integer(cells[0], 1, Number.MAX_SAFE_INTEGER), frame: integer(cells[1], 0, 0xffffffff), phase: integer(cells[2], 0, 0xffffffff), offset: integer(cells[3], 0, total), value: integer(cells[4], -0x80000000, 0x7fffffff) };
        if (row.sequence !== rows.length + 1 || (rows.length && row.offset < rows.at(-1).offset) || (row.phase > 2 && !(row.phase === 0xffffffff && row.frame === 0))) throw new Error('CRT clock 관측 순서/프레임 오류');
        if (frameTable) {
            const boundaries = frameTable.rows; let low = 0, high = boundaries.length; // 같은 호출 위치 직전의 실제 경계를 찾는다.
            while (low < high) { const middle = Math.floor((low + high) / 2); if (boundaries[middle].offset <= row.offset) low = middle + 1; else high = middle; } // 큰 시각 테이프를 전개하지 않는다.
            const boundary = boundaries[low - 1];
            if (boundary ? boundary.frame !== row.frame || boundary.phase !== row.phase : row.frame !== 0 || row.phase !== 0xffffffff) throw new Error('CRT clock 관측의 같은 실행 프레임 위치 불일치');
        }
        rows.push(row);
    }
    if (rows.length !== calls) throw new Error('CRT clock 관측 정상 마감 수 불일치');
    return { calls, rows };
}

// 실제 CRT 장치 경계만 공급한다. 게임 밀리초/난수/프레임 테이프와 합치지 않는다.
export class CppCrtClockTapeSource {
    #rows; #where; #position = 0; // 외부와 독립된 호출 사본/현재 읽기 위치다.
    // 표를 복사하고 실제 현재 위치를 읽는 동기 장치만 결속한다.
    constructor(table, where) {
        if (!table || table.calls !== table.rows?.length || typeof where !== 'function') throw new TypeError('CRT clock 공급원의 실제 표/위치 장치 필요');
        this.#rows = table.rows.map(row => ({ ...row })); this.#where = where;
    }
    // 다음 행은 사본으로만 빌려 외부 변조를 차단한다.
    peek() { const row = this.#rows[this.#position]; return row ? { ...row } : null; }
    // 완료/접두의 차이를 시각 조회 없이 보여 준다.
    progress() { return { consumed: this.#position, remaining: this.#rows.length - this.#position }; }
    // 같은 실제 위치일 때만 원래 CRT 반환값 한 번을 소비한다.
    clock() {
        const row = this.#rows[this.#position], where = this.#where();
        if (!row || !where || ['frame', 'phase', 'offset'].some(key => row[key] !== where[key])) throw new Error('CRT clock 재생의 실제 프레임/시각 위치 불일치');
        this.#position++; return row.value;
    }
    // 정상 전체 재생만 완료로 인정하며 접두 종료는 이 검사를 쓰지 않는다.
    assertComplete() { if (this.#position !== this.#rows.length) throw new Error('CRT clock 실제 호출 미소비'); }
}
