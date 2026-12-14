// 같은 C++ 실행의 프레임 경계에서 읽은 Client 기한의 원래 비트를 검증한다.
// 사용: parseCppFrameDeadlines(원문, 같은 실행의 frameTable).

// 각 행을 같은 시각 기록 경계와 하나씩 대조하며 유실·추가·폭 오류를 거부한다.
export function parseCppFrameDeadlines(text, frameTable) {
    if (typeof text !== 'string' || !Array.isArray(frameTable?.rows)) throw new TypeError('실제 기한 원문과 같은 프레임 표가 필요합니다.');
    const lines = text.replaceAll('\r\n', '\n').trimEnd().split('\n');
    if (lines.shift() !== 'netstorm_frame_deadlines\t1' || lines.pop() !== 'end' || lines.length !== frameTable.rows.length) throw new Error('C++ 기한 관측 머리·마감·경계 수 오류');
    return lines.map((line, index) => { // 원래 순서에서 각 프레임·offset과 실제 비트 폭을 확인한다.
        const cells = line.split('\t'), frame = frameTable.rows[index];
        if (cells.length !== 8 || cells.some(value => !/^(0|[1-9][0-9]*)$/u.test(value))) throw new Error('C++ 기한 관측 행 형식 오류');
        const [phase, offset, number] = cells.slice(0, 3).map(Number), bits = cells.slice(3, 6), values = cells.slice(6).map(Number);
        if (phase !== frame.phase || offset !== frame.offset || number !== frame.frame || bits.some(value => BigInt(value) > 0xffffffffffffffffn) || values.some(value => !Number.isSafeInteger(value) || value > 0xffffffff)) throw new Error('C++ 기한 관측의 프레임·비트 폭 오류');
        return { phase, offset, frame: number, activityBits: bits[0], saveBits: bits[1], captureBits: bits[2], kind: values[0], forced: values[1] };
    });
}
