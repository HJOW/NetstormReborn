// 실제 C++ 주루프 프레임 표를 같은 실행의 시각 기록 위치와 대조한다. 프레임·난수를 진행하지 않는다.
import { parseCppTimeTape } from './cpp-time-tape.mjs';

// 전체 시각 호출을 펼치지 않고 프레임 경계4번의 순서와 실제 상태 원문을 검증한다.
export function parseCppFrameTable(text, timeBytes) {
    if (typeof text !== 'string') throw new TypeError('C++ 프레임 표는 문자열이어야 합니다.');
    const lines = text.replaceAll('\r\n', '\n').trimEnd().split('\n'), tape = parseCppTimeTape(timeBytes), rows = [], frameTimeChanges = []; // 프레임 안의 원문 시각 변경도 보존해 별도 보고한다.
    if (lines.shift() !== 'netstorm_frame_table\t1' || lines.pop() !== 'end') throw new Error('C++ 프레임 표 머리·정상 마감 오류');
    let segment = 0, start = 1, previous = null, boundaries = 0;
    // 실제 표와 동일한 경계 수인지 독립적으로 확인하며 압축 구간을 펼치지 않는다.
    for (const row of tape.segments) boundaries += row.count * (Number(row.first.kind === 4) + Number(row.second?.kind === 4));
    // 파일의 모든 행을 읽고 순서·실제 호출 위치·double 원문 비트를 검증한다.
    for (const line of lines) {
        const cells = line.split('\t');
        if (cells.length !== 11 || cells.some(value => !/^(0|[1-9][0-9]*)$/u.test(value))) throw new Error('C++ 프레임 표 행 형식 오류');
        const [phase, offset, frame] = cells.slice(0, 3).map(Number), [gameBits, wallBits, deltaBits] = cells.slice(3, 6), fields = cells.slice(6).map(Number);
        if (![phase, offset, frame, ...fields].every(Number.isSafeInteger) || phase > 2 || offset < 1 || frame < 1 || fields.some(value => value > 0xffffffff) || [gameBits, wallBits, deltaBits].some(value => BigInt(value) > 0xffffffffffffffffn)) throw new Error('C++ 프레임 표 숫자 범위 오류');
        if (previous && (offset <= previous.offset || (previous.phase === 1 ? phase !== 0 || frame !== previous.frame + 1 : frame !== previous.frame || (previous.phase === 0 ? phase !== 1 && phase !== 2 : phase !== 1)))) throw new Error('C++ 프레임 표 시작/종료 순서 오류');
        if (previous && phase !== 0 && (gameBits !== previous.gameBits || wallBits !== previous.wallBits || deltaBits !== previous.deltaBits)) frameTimeChanges.push({ frame, before: [previous.gameBits, previous.wallBits, previous.deltaBits], after: [gameBits, wallBits, deltaBits] });
        if (!previous && phase !== 0) throw new Error('C++ 프레임 표 첫 시작 누락');
        // 원하는 호출이 속한 구간까지 단조 전진하고 같은 위치의4번 값만 대조한다.
        while (segment < tape.segments.length) {
            const row = tape.segments[segment], width = row.second ? 2 : 1, end = start + row.count * width;
            if (offset < end) break;
            start = end; segment++;
        }
        const row = tape.segments[segment], event = row ? ((offset - start) % 2 ? row.second : row.first) : null;
        if (!event || event.kind !== 4 || event.value !== phase) throw new Error('C++ 프레임 표 시각 기록 위치 불일치');
        const [gameRandom, crtRandom, gameTicks, current, statePhase] = fields;
        previous = { phase, offset, frame, gameBits, wallBits, deltaBits, gameRandom, crtRandom, gameTicks, current, statePhase }; rows.push(previous);
    }
    if (rows.length !== boundaries) throw new Error('C++ 프레임 표 경계 수 불일치');
    // 종료 도중 마지막 시작만 남은 경우를 보존하고 완성 프레임과 구별한다.
    return { rows, completedFrames: rows.filter(row => row.phase === 1).length, incompleteLastFrame: rows.length > 0 && rows.at(-1).phase !== 1, frameTimeChanges };
}
