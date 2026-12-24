// UTF-16의 고립 서로게이트는 표준 TextEncoder처럼 대체 문자로 바꾼다.
globalThis.TextEncoder = class TextEncoder {
    // 원문 문자열을 UTF-8 바이트 배열 사본으로 만든다.
    encode(input = '') {
        const bytes = [];
        // 보조 평면 문자는 code point 단위로 묶어 처리한다.
        for (const character of String(input)) {
            let value = character.codePointAt(0);
            if (value >= 0xd800 && value <= 0xdfff) value = 0xfffd;
            if (value < 0x80) bytes.push(value);
            else if (value < 0x800) bytes.push(0xc0 | value >>> 6, 0x80 | value & 63);
            else if (value < 0x10000) bytes.push(0xe0 | value >>> 12, 0x80 | value >>> 6 & 63, 0x80 | value & 63);
            else bytes.push(0xf0 | value >>> 18, 0x80 | value >>> 12 & 63, 0x80 | value >>> 6 & 63, 0x80 | value & 63);
        }
        return new Uint8Array(bytes);
    }
};
