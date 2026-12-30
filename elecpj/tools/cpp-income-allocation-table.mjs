// C++ 원격 수입의 실제 최초 할당 바이트와 같은 시각·프레임 위치를 검사한다.
import { parseCppTimeTape } from './cpp-time-tape.mjs';

// 원문의 정규 십진수와 실제 정수 범위만 허용한다.
function integer(text, max) {
    if (!/^(?:0|[1-9][0-9]*)$/u.test(text)) throw new Error('수입 할당 관측 정수 형식 오류');
    const value = Number(text); if (!Number.isSafeInteger(value) || value > max) throw new RangeError('수입 할당 관측 정수 범위 오류'); return value;
}

// 정상 종료한 원문을 같은 실행의 시각 테이프와 프레임 경계에 교차 검증한다.
export function parseCppIncomeAllocationTable(input, { timeTape, frameTable } = {}) {
    const lines = new TextDecoder('utf-8', { fatal: true }).decode(input).split('\n');
    if (lines.pop() !== '' || lines.shift() !== 'netstorm_income_allocation\t1') throw new Error('수입 할당 관측 머리/개행 오류');
    const end = lines.pop()?.split('\t'), rows = []; // 정상 마감과 실제 입력을 구별한다.
    if (end?.length !== 2 || end[0] !== 'end') throw new Error('수입 할당 관측 정상 마감 누락');
    const calls = integer(end[1], Number.MAX_SAFE_INTEGER), total = timeTape ? parseCppTimeTape(timeTape).calls : Number.MAX_SAFE_INTEGER;
    for (const line of lines) { // 순서를 바꾸거나 누락된 호출을 보충하지 않는다.
        const cells = line.split('\t'); if (cells.length !== 5) throw new Error('수입 할당 관측 열 수 오류');
        const row = { sequence: integer(cells[0], Number.MAX_SAFE_INTEGER), frame: integer(cells[1], 0xffffffff), phase: integer(cells[2], 0xffffffff), offset: integer(cells[3], total), data: cells[4] };
        if (row.sequence !== rows.length + 1 || (rows.length && row.offset < rows.at(-1).offset) || (row.phase > 2 && !(row.phase === 0xffffffff && row.frame === 0)) || !/^[0-9a-f]{16}$/u.test(row.data)) throw new Error('수입 할당 관측 순서/위치/입력 오류');
        if (frameTable) {
            const boundaries = frameTable.rows; let low = 0, high = boundaries.length; // 같은 시각 위치의 마지막 프레임 경계를 찾는다.
            // 이진 탐색으로 행 위치 이하의 마지막 프레임 경계를 찾는다.
            while (low < high) { const middle = Math.floor((low + high) / 2); if (boundaries[middle].offset <= row.offset) low = middle + 1; else high = middle; }
            const boundary = boundaries[low - 1];
            if (boundary ? boundary.frame !== row.frame || boundary.phase !== row.phase : row.frame !== 0 || row.phase !== 0xffffffff) throw new Error('수입 할당 관측의 같은 실행 프레임 불일치');
        }
        rows.push(row);
    }
    if (rows.length !== calls) throw new Error('수입 할당 관측 정상 마감 수 불일치'); return { calls, rows };
}

// 기록된 최초 입력을 일치하는 재생 위치에서만 공급한다.
export class CppIncomeAllocationTapeSource {
    #rows; #where; #position = 0; // 원문 사본과 실제 소비 위치다.
    // 외부 변조를 막고 현재 재생 위치 장치를 보관한다.
    constructor(table, where) {
        if (!table || table.calls !== table.rows?.length || typeof where !== 'function') throw new TypeError('수입 할당 공급원의 실제 표/위치 필요');
        this.#rows = table.rows.map(row => ({ ...row })); this.#where = where;
    }
    // 남은 행은 사본으로 제공한다.
    peek() { const row = this.#rows[this.#position]; return row ? { ...row } : null; }
    // 현재 소비 수와 남은 수만 조회한다.
    progress() { return { consumed: this.#position, remaining: this.#rows.length - this.#position }; }
    // 위치와 바이트 폭이 맞는 경우에만 원본 입력을 복사하고 소비한다.
    fill(bytes) {
        const row = this.#rows[this.#position], where = this.#where();
        if (!row || !where || !(bytes instanceof Uint8Array) || bytes.length !== 8 || ['frame', 'phase', 'offset'].some(key => where[key] !== row[key])) throw new Error('수입 할당 재생의 실제 호출/위치 불일치');
        for (let index = 0; index < bytes.length; index++) bytes[index] = Number.parseInt(row.data.slice(index * 2, index * 2 + 2), 16); // 헤더 쓰기 이전의 8바이트를 그대로 공급한다.
        this.#position++; return bytes;
    }
    // 접두 재생과 모든 실제 입력 소비를 구분한다.
    assertComplete() { if (this.#position !== this.#rows.length) throw new Error('수입 할당 실제 입력 미소비'); }
}
