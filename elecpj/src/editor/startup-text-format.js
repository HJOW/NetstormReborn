// 시작 재접속 질문의 두 C 서식 인자와 Native 표시 BYTE 상한을 보존한다.
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';

// 기존 CRT의17자리 가수·다음 자리5이상 올림으로 유한 고정소수점 크기를 만든다. 부호는 별도로 보존한다.
function fixed(value, precision, limit) {
    const scientific = Math.abs(value).toExponential(16), split = scientific.indexOf('e'), digits = scientific.slice(0, split).replace('.', ''), keep = Number(scientific.slice(split + 1)) + 1 + precision;
    if (keep > limit) throw new RangeError('시작 질문 고정소수점 출력 상한');
    let units = keep > 0 ? digits.slice(0, keep).padEnd(keep, '0') : '0';
    if (keep >= 0 && keep < digits.length && digits[keep] >= '5') units = String(BigInt(units) + 1n);
    units = units.padStart(precision + 1, '0');
    return precision ? units.slice(0, -precision) + '.' + units.slice(-precision) : units;
}

// 한 C 문자열/실수 서식의 현재 표시 BYTE 폭·정밀도·부호/0 채움을 적용한다.
function field(spec, value, limit) {
    const [, flags, rawWidth, rawPrecision, type] = spec, width = Number(rawWidth || 0), precision = rawPrecision === undefined ? (type === 'f' ? 6 : null) : Number(rawPrecision || 0);
    if (width >= limit || (precision !== null && precision >= limit)) throw new RangeError('시작 질문 서식 폭/정밀도 상한');
    let text, sign = '';
    if (type === 's') {
        const bytes = displayTextCodec.encode(String(value).split('\0')[0]); text = displayTextCodec.decode(precision === null ? bytes : bytes.subarray(0, precision));
    } else {
        if (typeof value !== 'number' || !Number.isFinite(value)) throw new TypeError('시작 질문의 유한 실수 인자 필요');
        text = fixed(value, precision, limit); if (!precision && flags.includes('#')) text += '.';
        sign = value < 0 || Object.is(value, -0) ? '-' : flags.includes('+') ? '+' : flags.includes(' ') ? ' ' : '';
    }
    const padding = Math.max(0, width - displayTextCodec.encode(sign + text).length);
    if (flags.includes('-')) return sign + text + ' '.repeat(padding);
    if (type === 'f' && flags.includes('0')) return sign + '0'.repeat(padding) + text;
    return ' '.repeat(padding) + sign + text;
}

// 허용된 정확한 두 인자 종류만 순서대로 사용한다. %%, 상수 폭/정밀도를 지원하고 미완성/다른 종류는 거부한다.
function format(pattern, values, types, limit) {
    let output = '', argument = 0;
    // 다음 % 앞의 리터럴도 원문 순서로 출력하고 한 번 소비한 문자를 다시 서식으로 해석하지 않는다.
    for (let at = 0; at < pattern.length;) {
        if (pattern[at] !== '%') { output += pattern[at++]; continue; }
        if (pattern[at + 1] === '%') { output += '%'; at += 2; continue; }
        const spec = /^%([-+ #0]*)(\d*)(?:\.(\d*))?([fs])/u.exec(pattern.slice(at));
        if (!spec || argument >= types.length || spec[4] !== types[argument]) throw new TypeError('시작 질문의 실제 두 인자 서식 오류');
        output += field(spec, values[argument++], limit); at += spec[0].length;
    }
    if (argument !== types.length) throw new TypeError('시작 질문 서식 인자 개수 오류');
    if (displayTextCodec.encode(output).length >= limit) throw new RangeError('시작 질문 Native 출력 BYTE 상한:' + limit);
    return output;
}

// 지역256BYTE 버튼 버퍼의 두 번역 문자열이다. 끝 NUL 공간을 보존한다.
export function formatStartupButtons(pattern, yes, no) { return format(pattern, [yes, no], ['s', 's'], 256); }
// 동적8192BYTE 질문 출력의 double 승격 경과분과 실제 버튼 문자열이다.
export function formatStartupWarning(pattern, minutes, buttons) { return format(pattern, [minutes, buttons], ['f', 's'], 8192); }
