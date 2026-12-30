// 선택적 C++ 타이틀 후반 관측의 마감/순서와 실제 링커 함수 주소를 검증한다. OS/게임은 실행하지 않는다.
export function parseCppTitleCallers(text, symbolsText) {
    if (typeof text !== 'string' || typeof symbolsText !== 'string') throw new TypeError('제목 호출자/기호 TSV 문자열 필요');
    const lines = text.trimEnd().split(/\r?\n/u), symbolLines = symbolsText.trimEnd().split(/\r?\n/u);
    if (lines.shift() !== 'netstorm_title_callers\t1' || symbolLines.shift() !== 'netstorm_title_symbols\t1' || symbolLines.pop() !== 'end') throw new Error('제목 호출자/기호 머리·마감 오류');
    const end = /^end\t([0-9]+)$/u.exec(lines.pop() ?? ''); if (!end || Number(end[1]) !== lines.length || !lines.length || lines.length > 128) throw new Error('제목 호출자 정상 마감/수 오류');
    const symbols = []; // 원래 링크 MAP에서 실제 스택에 도달한 함수 시작 주소만 보존한 표다.
    // 기호 행의 형식과 주소 오름차순을 확인하며 함수 시작 주소 표를 만든다.
    for (const line of symbolLines) {
        const match = /^([0-9a-f]{1,16})\t(\S+)$/u.exec(line); if (!match) throw new Error('제목 호출자 기호 행 오류');
        const address = BigInt('0x' + match[1]); if (symbols.length && address <= symbols.at(-1).address) throw new Error('제목 호출자 기호 주소 순서 오류');
        symbols.push({ address, name: match[2] });
    }
    if (!symbols.length) throw new Error('제목 호출자 기호 없음');
    let previous = null; // 순번/시각 관측 위치가 건너뛰거나 역행한 자료를 거부한다.
    return lines.map((line, index) => {
        const parts = line.split('\t'), [number, offset, kind, value] = parts.slice(0, 4).map(Number);
        if (number !== index + 1 || !Number.isSafeInteger(offset) || offset < 1 || (previous !== null && offset !== previous + 1) || ![1, 2, 3].includes(kind) || !Number.isInteger(value) || value < 0 || value > 0xffffffff || (kind === 3 && value) || parts.length < 5 || parts.length > 16) throw new Error('제목 호출자 순번/관측 위치/종류 오류');
        previous = offset;
        const stack = parts.slice(4).map(raw => {
            if (!/^[0-9a-f]{1,16}$/u.test(raw)) throw new Error('제목 호출자 스택 주소 오류');
            const address = BigInt('0x' + raw), symbol = symbols.findLast(row => row.address <= address);
            if (!symbol) throw new Error('제목 호출자의 실제 기호 누락');
            return { address: raw, name: symbol.name, displacement: (address - symbol.address).toString(16) };
        });
        return { number, offset, kind, value, stack };
    });
}
