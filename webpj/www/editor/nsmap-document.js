// 커스텀 맵 새 포맷 nsmap의 읽기·쓰기·문구 바꾸기·기존 맵 변환이다. 파일과 게임 상태를 다루지 않는다.
// 사용: 문서는 { defaultLanguage, fort, scenario, texts, extra, mapExtra } 객체이고 texts는 언어→(ID→문구) Map이다.
// 규칙은 docs/nsmap-contract-20261231.md, 공통 표본은 shared/nsmap이다. cpppj NsmapDocument와 같은 순서로 나누고 검사해 결과가 바이트까지 같다. (2026-12-31 EL-NSMAP-1)
import { ScenarioDocument } from './scenario-document.js';

export const NSMAP_LANGUAGES = Object.freeze(['english', 'korean', 'japanese', 'german', 'french', 'spanish']); // 게임이 지원하는 여섯 언어다. 파일에 쓰는 순서와 변환할 때 찾는 순서로 쓴다.
export const NSMAP_MAXIMUM_BYTES = 4 * 1024 * 1024; // 열 수 있는 파일의 최대 크기다. 받은 맵이 메모리를 과하게 쓰지 못하게 한다.
export const NSMAP_LABEL_BYTES = 80; // 원본 대본 해석기의 버튼 문구 버퍼다. 끝의 NUL을 포함한다.
export const NSMAP_SECTION_BYTES = 8192; // 원본 대본 해석기의 메시지 본문 버퍼다. 끝의 NUL을 포함한다.
export const NSMAP_FORT_SECTIONS = 35; // `.fort`가 이름을 붙여 쓰는 구역 수다.

const FORMAT = 'netstorm-map', VERSION = 1; // 파일 식별자와 지금 쓰는 형식 번호다.
const MARK = '{t:'; // 문구 표시의 앞부분이다.
const MAX_DEPTH = 64; // 손상된 파일이 스택을 고갈시키지 못하게 하는 중첩 한도다.
const BASE64 = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'; // 표준 Base64 글자표다.
const COMMANDS = Object.freeze(['ButtonInstant', 'Button', 'Menu', 'Checked', 'Timeout', 'OnExit', 'Key', 'Input', 'Zsend']); // 원본 대본 해석기가 찾는 명령이다. 대소문자를 구별한다.
const LABEL_NOUNS = Object.freeze({ Button: 'button', ButtonInstant: 'button', Menu: 'menu', Checked: 'checked', Input: 'input' }); // 첫 인자가 화면 문구인 명령과 문구 ID에 쓰는 이름이다.
const ROOT_KEYS = new Set(['format', 'formatVersion', 'defaultLanguage', 'map', 'scenario', 'texts']); // 이 판본이 아는 최상위 항목이다.
const SPECIAL_1252 = new Set([0x20ac, 0x81, 0x201a, 0x192, 0x201e, 0x2026, 0x2020, 0x2021, 0x2c6, 0x2030, 0x160, 0x2039, 0x152, 0x8d, 0x17d, 0x8f, 0x90, 0x2018, 0x2019, 0x201c, 0x201d, 0x2022, 0x2013, 0x2014, 0x2dc, 0x2122, 0x161, 0x203a, 0x153, 0x9d, 0x17e, 0x178]); // Windows-1252의 0x80~0x9f가 나타내는 글자다.
const INT64_MIN = -(2n ** 63n), INT64_MAX = 2n ** 63n - 1n; // 모르는 항목의 정수를 그대로 보존하는 범위다.

// 대본을 나눈 조각의 종류다. 조각을 순서대로 이으면 원래 대본과 같다.
export const NsmapPiece = Object.freeze({ Section: 0, Raw: 1, Name: 2, Body: 3, Command: 4, Label: 5, Tail: 6 });

// 파일을 열 수 없는 이유다. code는 세 판본이 함께 쓰는 짧은 이름이고 message는 로그용 설명이다.
export class NsmapError extends Error {
    // code는 tooLarge, badJson, badFormat, newerVersion, badField, badMap, badId, badScript 또는 저장소가 쓰는 changedOutside, nameTaken이다.
    constructor(code, message) { super(code + ': ' + message); this.name = 'NsmapError'; this.code = code; }
}

// 영문 대문자만 소문자로 바꾼다. 다른 언어의 글자는 건드리지 않는다.
export function asciiLower(text) { return text.replace(/[A-Z]/gu, (letter) => letter.toLowerCase()); }
// UTF-8 바이트 순서와 같은 비교다. 한 글자가 두 단위인 문자의 순서까지 cpppj의 정렬과 같게 한다.
export function compareText(left, right) {
    for (let at = 0; ; at++) { // 처음 다른 자리의 글자를 비교한다.
        if (at >= left.length || at >= right.length) return left.length - right.length;
        if (left.charCodeAt(at) === right.charCodeAt(at)) continue;
        const first = left.charCodeAt(at), second = right.charCodeAt(at), high = (value) => value >= 0xd800 && value <= 0xdfff; // 대리쌍은 다른 모든 글자보다 뒤다.
        return high(first) === high(second) ? first - second : high(first) ? 1 : -1;
    }
}
// Map의 항목을 이름순으로 준다.
export function sortedEntries(map) { return [...map].sort(([left], [right]) => compareText(left, right)); }
// 새 문서를 만든다. 뺀 항목은 빈 값이다.
export function createNsmapDocument(fields = {}) { return { defaultLanguage: 'english', fort: new Uint8Array(0), scenario: '', texts: new Map(), extra: new Map(), mapExtra: new Map(), ...fields }; }
// 문서를 복사한다. 문구 표는 새로 만들고, 바꾸지 않는 지도와 모르는 항목은 함께 쓴다.
export function cloneNsmapDocument(document) { return { ...document, texts: new Map([...document.texts].map(([language, table]) => [language, new Map(table)])) }; }
// 두 바이트 배열이 같은지 본다. null은 서로만 같다.
export function sameBytes(left, right) { return left === right || (left !== null && right !== null && left.length === right.length && left.every((value, index) => value === right[index])); }

// 공백과 탭인지 본다.
function blank(value) { return value === ' ' || value === '\t'; }
// 앞뒤에서 지정한 글자를 떼어 낸다.
function strip(text, characters) {
    let begin = 0, end = text.length;
    while (begin < end && characters.includes(text[begin])) begin++; // 앞쪽을 줄인다.
    while (end > begin && characters.includes(text[end - 1])) end--; // 뒤쪽을 줄인다.
    return text.slice(begin, end);
}
// 언어 이름은 소문자 영문 2~20자다.
function validLanguage(name) { return typeof name === 'string' && /^[a-z]{2,20}$/u.test(name); }
// at부터 첫 명령을 찾는다. 이름 뒤에 공백과 '='가 와야 명령이다. { begin, end, name }이며 end는 '=' 뒤 공백 다음이다.
function findCommand(text, from) {
    for (let at = text.indexOf('$', from); at >= 0; at = text.indexOf('$', at + 1)) { // '$'마다 아홉 이름을 비교한다.
        for (const name of COMMANDS) { // 긴 이름을 먼저 비교한다.
            if (!text.startsWith(name, at + 1)) continue;
            let end = at + 1 + name.length; while (end < text.length && blank(text[end])) end++; // 이름과 '=' 사이의 공백이다.
            if (text[end] !== '=') continue;
            end++; while (end < text.length && blank(text[end])) end++; // '='와 첫 인자 사이의 공백이다.
            return { begin: at, end, name };
        }
    }
    return null;
}
// 줄 전체가 [..][..] 모양이고 뒤에 주석만 있을 수 있는지 본다.
function fullSection(line) {
    let at = 0, count = 0;
    const blanks = () => { while (at < line.length && blank(line[at])) at++; }; // 구역 이름 사이의 공백을 건너뛴다.
    blanks();
    while (line[at] === '[') { const close = line.indexOf(']', at); if (close < 0) return false; at = close + 1; count++; blanks(); } // 이어진 구역 이름을 센다.
    return count > 0 && (at === line.length || line.startsWith('//', at));
}
// 줄이 구역 머리면 이름들을 준다. 첫 글자가 '['이거나 줄 전체가 구역 모양이어야 한다.
function sectionNames(line) {
    if (!line.startsWith('[') && !fullSection(line)) return null;
    const names = [];
    for (let at = line.indexOf('['); at >= 0;) { // '['마다 다음 ']'나 줄 끝까지가 이름이다.
        let close = line.indexOf(']', at + 1); if (close < 0) close = line.length;
        names.push(line.slice(at + 1, close)); at = close < line.length ? line.indexOf('[', close) : -1;
    }
    return names;
}
// 줄 앞의 title·aiName·ai1Name~ai8Name 키를 찾아 { key: 소문자 키, end: '=' 다음 위치 }를 준다.
function nameKey(line) {
    const match = /^[ \t]*([A-Za-z0-9]*)[ \t]*=/u.exec(line); if (!match) return null;
    const key = asciiLower(match[1]); return key === 'title' || /^ai[1-8]?name$/u.test(key) ? { key, end: match[0].length } : null;
}
// 보호하지 않은 따옴표가 있는지 본다.
function hasPlainQuote(text) {
    for (let at = 0; at < text.length; at++) { // `" 는 글자로 쓴 따옴표라 건너뛴다.
        if (text[at] === '`' && text[at + 1] === '"') at++; else if (text[at] === '"') return true;
    }
    return false;
}
// 설정 줄에서 이름 값의 글자 범위를 구한다. 따옴표가 섞였거나 값이 없으면 null이다.
function nameSpan(line, from) {
    let begin = from; while (begin < line.length && (line[begin] === '=' || blank(line[begin]))) begin++; // 원본처럼 이어진 '='와 공백을 건너뛴다.
    let end = begin, quoted = false, previous = '';
    for (; end < line.length; end++) { // 따옴표 밖의 주석 앞까지가 값이다.
        if (!quoted && line.startsWith('//', end)) break;
        if (line[end] === '"' && previous !== '`') quoted = !quoted; previous = line[end];
    }
    if (quoted) return null;
    while (end > begin && blank(line[end - 1])) end--; // 뒤쪽 공백은 값이 아니다.
    if (end - begin >= 2 && line[begin] === '"' && line[end - 1] === '"') { begin++; end--; }
    const value = line.slice(begin, end); return !value || hasPlainQuote(value) || value.endsWith('`') ? null : { begin, end };
}
// text[at]에서 시작하는 올바른 문구 표시의 ID를 준다. 아니면 null이다.
function markAt(text, at) {
    if (!text.startsWith(MARK, at)) return null;
    const close = text.indexOf('}', at); if (close < 0) return null;
    const id = text.slice(at + MARK.length, close); return validNsmapId(id) ? id : null;
}
// 문구 표시를 replace가 준 글자로 한 번만 바꾼다. 바꾼 글자 안은 다시 바꾸지 않는다.
function replaceMarks(text, replace) {
    let result = '', at = 0;
    for (let found = text.indexOf(MARK); found >= 0; found = text.indexOf(MARK, at)) { // 표시마다 앞 글자를 옮기고 문구를 붙인다.
        result += text.slice(at, found); const id = markAt(text, found);
        if (id === null) { result += MARK; at = found + MARK.length; } else { result += replace(id); at = found + MARK.length + id.length + 1; }
    }
    return result + text.slice(at);
}
// `{t:`로 시작하는 것이 모두 올바른지 확인한다.
function checkMarks(text, where) {
    for (let at = text.indexOf(MARK); at >= 0; at = text.indexOf(MARK, at + 1)) if (markAt(text, at) === null) throw new NsmapError('badId', where + '의 문구 표시가 잘못되었습니다'); // 잘린 표시와 문법에 맞지 않는 ID를 거부한다.
}
// JSON 문자열 값을 꺼낸다. NUL은 게임 문자열로 쓸 수 없어 거부한다.
function textOf(value, where) {
    if (typeof value !== 'string') throw new NsmapError('badField', where + '가 문자열이 아닙니다');
    if (value.includes('\0')) throw new NsmapError('badField', where + '에 쓸 수 없는 문자가 있습니다'); return value;
}
// 정규 Base64만 받아 바이트로 바꾼다. 공백과 남는 비트는 거부한다.
function decodeBase64(text) {
    if (!text || text.length % 4 || !/^[A-Za-z0-9+/]*={0,2}$/u.test(text)) throw new NsmapError('badMap', '지도 Base64 오류');
    const padding = text.endsWith('==') ? 2 : text.endsWith('=') ? 1 : 0, result = new Uint8Array(text.length / 4 * 3 - padding); let write = 0;
    for (let at = 0; at < text.length; at += 4) { // 네 글자를 세 바이트로 바꾼다.
        const missing = at + 4 === text.length ? padding : 0; let value = 0;
        for (let index = 0; index < 4; index++) value = value << 6 | (index >= 4 - missing ? 0 : BASE64.indexOf(text[at + index])); // 마지막 묶음의 '='만 0으로 읽는다.
        if (value & ((1 << missing * 8) - 1)) throw new NsmapError('badMap', '지도 Base64 오류');
        for (let index = 0; index < 3 - missing; index++) result[write++] = value >> 16 - index * 8 & 255; // 위쪽 바이트부터 넣는다.
    }
    return result;
}
// 바이트를 표준 Base64로 쓴다.
function encodeBase64(bytes) {
    const parts = [];
    for (let at = 0; at < bytes.length; at += 3) { // 세 바이트를 네 글자로 바꾼다.
        const count = Math.min(3, bytes.length - at), value = bytes[at] << 16 | (count > 1 ? bytes[at + 1] << 8 : 0) | (count > 2 ? bytes[at + 2] : 0);
        let group = ''; for (let index = 0; index < 4; index++) group += index <= count ? BASE64[value >> 18 - index * 6 & 63] : '='; // 채운 자리는 '='로 표시한다.
        parts.push(group);
    }
    return parts.join('');
}
// JSON 글자를 읽는다. 객체는 Map, 정수 표기는 BigInt, 소수 표기는 Number로 바꿔 모르는 항목을 저장할 때 그대로 쓴다. 문법이 잘못되면 badJson이다.
function parseJson(text) {
    // 읽은 값을 보관 형태로 바꾼다. 깊이와 짝이 없는 대리 문자를 함께 확인한다.
    const keep = (value, depth) => {
        if (depth > MAX_DEPTH) throw new RangeError('JSON이 너무 깊습니다');
        if (typeof value === 'string') { if (!value.isWellFormed()) throw new SyntaxError('짝이 없는 대리 문자가 있습니다'); return value; }
        if (Array.isArray(value)) return value.map((item) => keep(item, depth + 1));
        if (value !== null && typeof value === 'object') return new Map(Object.keys(value).map((key) => [keep(key, depth), keep(value[key], depth + 1)]));
        return value;
    };
    // 숫자는 원래 표기로 종류를 정한다. 64비트를 넘는 정수는 cpppj처럼 실수로 읽는다.
    const number = (key, value, context) => {
        if (typeof value !== 'number') return value; const source = context?.source ?? String(value);
        if (/^-?\d+$/u.test(source)) { const integer = BigInt(source); if (integer >= INT64_MIN && integer <= INT64_MAX) return integer; }
        if (!Number.isFinite(value)) throw new RangeError('JSON 숫자가 너무 큽니다'); return value;
    };
    try { return keep(JSON.parse(text, number), 0); } catch (error) { throw new NsmapError('badJson', String(error?.message ?? error)); }
}
// 실수를 cpppj의 std::to_chars와 같은 짧은 표기로 쓴다.
function realText(value) {
    const plain = String(value), short = value.toExponential().replace(/e([+-])(\d)$/u, 'e$10$2'); // 지수는 두 자리 이상이다.
    return plain.includes('e') || plain.length > short.length ? short : plain;
}
// 줄을 바꾸고 깊이만큼 두 칸씩 들여 쓴다.
function indent(depth) { return '\n' + '  '.repeat(depth); }
// 모르는 항목을 들여쓰기 두 칸의 JSON으로 쓴다. 객체의 키는 이름순이다.
function valueText(value, depth) {
    if (typeof value === 'string') return JSON.stringify(value);
    if (typeof value === 'number') return realText(value);
    if (Array.isArray(value)) return value.length ? '[' + value.map((item) => indent(depth + 1) + valueText(item, depth + 1)).join(',') + indent(depth) + ']' : '[]';
    if (value instanceof Map) return value.size ? '{' + sortedEntries(value).map(([key, item]) => indent(depth + 1) + JSON.stringify(key) + ': ' + valueText(item, depth + 1)).join(',') + indent(depth) + '}' : '{}';
    return String(value); // 정수, 참·거짓, null이다.
}
// 최상위나 map 안에 모르는 항목을 이름순으로 이어 쓴다.
function extraText(extra, depth) { return sortedEntries(extra).map(([key, value]) => ',' + indent(depth) + JSON.stringify(key) + ': ' + valueText(value, depth)).join(''); }

// 설정 구역인지 본다. 첫 구역 앞은 이름이 비어 있다.
function settingsSection(name) { return !name || name === '[header]' || name === '[options]'; }
// 이름 값 줄의 앞뒤 조각이면 참이다. 따옴표와 키만 남은 조각은 비교하지 않는다.
function nameRemainder(shape) {
    if (/^"*$/u.test(shape)) return true;
    const key = nameKey(shape); return key !== null && /^=*"?$/u.test(shape.slice(key.end));
}
// 설정 조각에서 주석과 공백을 빼고 소문자로 만든다.
function settingShape(text) {
    const shape = asciiLower(text.replace(/\/\/[^\n]*/gu, '').replace(/[ \t\n\f\v]/gu, '')); return nameRemainder(shape) ? '' : shape;
}
// 대본을 공통 뼈대와 문구로 나눈다. { scenario, texts, sections[{ name, occurrence, shape, ids }] }를 준다.
function splitScript(text) {
    if (text.includes(MARK)) throw new NsmapError('badId', '대본에 이미 문구 표시와 같은 글자가 있습니다');
    const result = { scenario: '', texts: new Map(), sections: [{ name: '', occurrence: 0, shape: [], ids: [] }] }, seen = new Map(), slugs = new Set(); let counts = new Map(), prefix = 's';
    // 문구를 표에 넣고 대본에는 표시를 쓴다. 이미 쓴 ID면 뒤에 번호를 붙인다.
    const add = (identity, value) => {
        let id = identity; for (let number = 2; result.texts.has(id); number++) id = identity + '-' + number; // 같은 이름의 설정이 두 번 나올 때만 돈다.
        result.texts.set(id, value); result.sections.at(-1).ids.push(id); result.scenario += MARK + id + '}';
    };
    for (const token of tokenizeNsmapScenario(text)) { // 조각을 차례로 이어 뼈대를 만든다.
        const section = result.sections.at(-1);
        if (token.kind === NsmapPiece.Section) {
            const name = nsmapSectionKey(token.sections), occurrence = (seen.get(name) ?? 0) + 1; seen.set(name, occurrence); result.sections.push({ name, occurrence, shape: [], ids: [] });
            const base = nsmapSectionSlug(token.sections); prefix = base; for (let number = 2; slugs.has(prefix); number++) prefix = base + '-' + number; // 같은 이름의 구역이 또 나오면 번호를 붙인다.
            slugs.add(prefix); counts = new Map(); result.scenario += token.text;
        } else if (token.kind === NsmapPiece.Name) {
            add(token.name === 'title' ? 'title' : token.name.slice(0, -4) + '.name', token.text); section.shape.push(token.name + '=T');
        } else if (token.kind === NsmapPiece.Body || token.kind === NsmapPiece.Label) {
            const noun = token.kind === NsmapPiece.Body ? 'body' : LABEL_NOUNS[token.name], count = (counts.get(noun) ?? 0) + 1; counts.set(noun, count); add(prefix + '.' + noun + count, token.text); section.shape.push('T');
        } else {
            result.scenario += token.text; const shape = token.kind === NsmapPiece.Raw && settingsSection(section.name) ? settingShape(token.text) : asciiLower(token.text.replace(/[ \t\n]/gu, '')); if (shape) section.shape.push(shape);
        }
    }
    for (const section of result.sections) if (settingsSection(section.name)) section.shape.sort(compareText); // 설정은 순서가 달라도 같은 것으로 본다.
    return result;
}
// 같은 이름과 순번의 구역을 찾는다.
function findSection(sections, key) { return sections.find((section) => section.name === key.name && section.occurrence === key.occurrence) ?? null; }
// 두 글자 목록이 같은지 본다.
function sameList(left, right) { return left.length === right.length && left.every((value, index) => value === right[index]); }
// 본문 안의 <$명령>과 링크를 나온 순서로 모은다.
function inlineCommands(text) {
    const result = [];
    for (let at = 0; at < text.length;) { // 앞에서부터 겹치지 않게 찾는다.
        if (text.startsWith('<$', at)) { const close = text.indexOf('>', at + 2); if (close >= 0) { result.push(text.slice(at, close + 1)); at = close + 1; continue; } }
        if (asciiLower(text.slice(at, at + 4)) === 'href') {
            let end = at + 4; while (end < text.length && blank(text[end])) end++; // href와 '=' 사이의 공백이다.
            if (text[end] === '=') { end = text.indexOf('>', end); if (end < 0) end = text.length; result.push(text.slice(at, end)); at = end; continue; }
        }
        at++;
    }
    return result;
}
// 본문 문구가 대본의 구조를 바꾸는지 본다. 구역 머리나 명령이 있으면 참이다.
function breaksStructure(text) { return findCommand(text, 0) !== null || text.split('\n').some((line) => line.startsWith('[') || fullSection(line)); }

// 문구 ID 문법에 맞는지다. 소문자 영문이나 숫자로 시작하는 64자까지의 이름이다.
export function validNsmapId(id) { return /^[a-z0-9][a-z0-9._-]{0,63}$/u.test(id); }
// CRLF와 CR을 LF로 맞춘다. 다른 글자는 그대로 둔다.
export function normalizeNsmapNewlines(text) { return text.replace(/\r\n?/gu, '\n'); }
// 게임 글꼴 바이트 수다. Windows-1252로 쓸 수 있는 글자는 한 바이트, 나머지는 확장 표시 네 바이트다.
export function nsmapDisplayBytes(text) {
    let total = 0;
    for (const letter of text) { const point = letter.codePointAt(0); total += point < 0x80 || (point >= 0xa0 && point <= 0xff) || SPECIAL_1252.has(point) ? 1 : 4; } // 글자마다 크기를 더한다.
    return total;
}
// 글자 안의 {t:ID}에서 ID를 나온 순서대로 뽑는다. 되풀이되면 되풀이해 준다.
export function nsmapMarks(text) { const result = []; replaceMarks(text, (id) => { result.push(id); return ''; }); return result; }
// 구역 이름들을 [succeeded][badteamdead] 모양의 비교용 이름으로 만든다.
export function nsmapSectionKey(sections) { return sections.map((name) => '[' + asciiLower(name.replace(/[ \t]/gu, '')) + ']').join(''); }
// 구역 이름들로 문구 ID의 앞부분을 만든다. [@300]은 at300, 글자·숫자·밑줄이 아닌 것은 '-'로 쓴다.
export function nsmapSectionSlug(sections) {
    const parts = [];
    for (const section of sections) { // 구역 이름마다 ID에 쓸 수 있는 글자만 남긴다.
        let name = asciiLower(strip(section, ' \t')); if (name.startsWith('@')) name = 'at' + name.slice(1);
        const plain = strip(name.replace(/[^a-z0-9_]+/gu, '-'), '-_'); if (plain) parts.push(plain);
    }
    return parts.join('-').slice(0, 40).replace(/[-_]+$/u, '') || 's'; // 잘린 끝의 기호를 뗀다.
}
// LF 대본을 조각 { kind, text, name, sections }으로 나눈다. 줄 단위로 구역 머리와 설정을 가르고, 모은 본문은 명령 단위로 다시 나눈다.
export function tokenizeNsmapScenario(text) {
    const result = []; let body = '', settings = true;
    const put = (kind, value, name = '') => { if (value) result.push({ kind, text: value, name, sections: [] }); }; // 빈 조각은 만들지 않는다.
    // 모은 본문을 비우면서 조각으로 만든다.
    const flush = () => {
        const block = body; body = '';
        for (let at = 0; at < block.length;) { // 명령 앞의 본문과 명령을 번갈아 꺼낸다.
            const found = findCommand(block, at), piece = block.slice(at, found ? found.begin : block.length), core = strip(piece, ' \t\n');
            if (!core) put(NsmapPiece.Raw, piece);
            else { const left = piece.search(/[^ \t\n]/u); put(NsmapPiece.Raw, piece.slice(0, left)); put(NsmapPiece.Body, core); put(NsmapPiece.Raw, piece.slice(left + core.length)); }
            if (!found) break;
            const rest = block.slice(found.end), stop = rest.search(/[\n$]/u), span = stop < 0 ? rest : rest.slice(0, stop), comma = span.indexOf(',');
            let label = comma < 0 ? '' : span.slice(0, comma).replace(/[ \t]+$/u, ''); // 쉼표 앞 공백은 문구가 아니다.
            put(NsmapPiece.Command, block.slice(found.begin, found.end), found.name);
            if (!label || !LABEL_NOUNS[found.name] || '*@#%'.includes(label[0])) label = ''; // 목록 이름과 숫자 인자는 대본에 남긴다.
            put(NsmapPiece.Label, label, found.name); put(NsmapPiece.Tail, span.slice(label.length), found.name); at = found.end + span.length;
        }
    };
    for (let at = 0; at < text.length;) { // 줄바꿈은 그 줄에 붙여 둔다.
        const feed = text.indexOf('\n', at), end = feed < 0 ? text.length : feed + 1, line = text.slice(at, end), plain = text.slice(at, feed < 0 ? end : feed); at = end;
        const names = sectionNames(plain);
        if (names) {
            flush(); const single = names.length === 1 ? asciiLower(strip(names[0], ' \t')) : ''; settings = single === 'header' || single === 'options';
            result.push({ kind: NsmapPiece.Section, text: line, name: '', sections: names });
        } else if (settings) {
            const key = nameKey(plain), span = key ? nameSpan(plain, key.end) : null;
            if (span) { put(NsmapPiece.Raw, line.slice(0, span.begin)); put(NsmapPiece.Name, line.slice(span.begin, span.end), key.key); put(NsmapPiece.Raw, line.slice(span.end)); }
            else put(NsmapPiece.Raw, line);
        } else body += line;
    }
    flush(); return result;
}
// 지도로 읽을 수 있는 바이트인지 구역 길이만 확인한다. 아니면 NsmapError(badMap)다. 원본 일부에는 이름 있는 구역 뒤에 남는 바이트가 있다.
export function checkNsmapFort(fort) {
    if (fort.length < 4 || fort[0] !== 0x46) throw new NsmapError('badMap', '지도의 첫 바이트가 다르거나 너무 짧습니다');
    let at = 2;
    for (let index = 0; index < NSMAP_FORT_SECTIONS; index++) { // 이름이 있는 구역만 확인한다.
        if (at === fort.length && index) break; const length = at + 2 <= fort.length ? fort[at] | fort[at + 1] << 8 : 0;
        if (length < 2 || at + length > fort.length) throw new NsmapError('badMap', '지도 구역 ' + index + '의 길이가 잘못되었습니다'); at += length;
    }
}
// 원본 목록이 "손상"으로 표시하는 빈 지도다. 손상된 nsmap의 이름을 목록에 남길 때와 새 맵의 임시 지도로만 쓴다.
export function damagedNsmapFort() {
    const result = [0x46, 0];
    for (let index = 0; index < NSMAP_FORT_SECTIONS; index++) { // 소유자(6바이트)와 상태(28바이트) 구역만 최소 길이로 채운다.
        const body = new Array(index === 0 ? 6 : index === 1 ? 28 : 0).fill(0); if (index === 1) { body[0] = 1; body[17] = 2; } // 첫 바이트의 1은 손상 표시, 17번째의 2는 편집할 수 있는 단독 맵이다.
        result.push(body.length + 2, 0, ...body);
    }
    return Uint8Array.from(result);
}
// 바이트를 읽는다. 필수 항목과 문법을 확인하고 구조가 잘못되면 NsmapError를 던진다. 모르는 항목은 그대로 보관한다.
export function decodeNsmap(bytes) {
    if (bytes.length > NSMAP_MAXIMUM_BYTES) throw new NsmapError('tooLarge', '파일이 4MB를 넘습니다');
    let source; try { source = new TextDecoder('utf-8', { fatal: true, ignoreBOM: true }).decode(bytes); } catch { throw new NsmapError('badJson', 'UTF-8이 아닙니다'); }
    const root = parseJson(source.startsWith('\ufeff') ? source.slice(1) : source); if (!(root instanceof Map)) throw new NsmapError('badJson', 'JSON 객체로 읽을 수 없습니다');
    if (root.get('format') !== FORMAT) throw new NsmapError('badFormat', 'nsmap 파일이 아닙니다');
    const version = root.get('formatVersion'), number = Number(version); if ((typeof version !== 'bigint' && typeof version !== 'number') || number < 1 || !Number.isInteger(number)) throw new NsmapError('badFormat', '형식 번호가 없습니다');
    if (number > VERSION) throw new NsmapError('newerVersion', '새 버전에서 만든 맵입니다');
    const defaultLanguage = root.get('defaultLanguage'); if (!validLanguage(defaultLanguage)) throw new NsmapError('badField', 'defaultLanguage가 없습니다');
    const map = root.get('map'); if (!(map instanceof Map) || map.get('encoding') !== 'base64' || typeof map.get('data') !== 'string') throw new NsmapError('badField', 'map이 없거나 모르는 방식입니다');
    const fort = decodeBase64(map.get('data')); checkNsmapFort(fort);
    const lines = root.get('scenario'); if (!Array.isArray(lines) || !lines.length) throw new NsmapError('badField', 'scenario가 없습니다');
    lines.forEach((line, index) => { const where = 'scenario ' + (index + 1) + '번째 줄'; if (/[\r\n]/u.test(textOf(line, where))) throw new NsmapError('badField', where + '에 줄바꿈이 있습니다'); }); // 한 항목이 한 줄이어야 구역 판정이 판본마다 같다.
    const scenario = lines.join('\n'); checkMarks(scenario, 'scenario');
    const tables = root.get('texts'); if (!(tables instanceof Map) || !tables.has(defaultLanguage)) throw new NsmapError('badField', 'texts에 기본 언어가 없습니다');
    const texts = new Map();
    for (const [language, table] of sortedEntries(tables)) { // 모르는 언어도 문법만 맞으면 보존한다.
        if (!validLanguage(language) || !(table instanceof Map)) throw new NsmapError('badField', 'texts의 언어 ' + language + '가 잘못되었습니다'); const target = new Map(); texts.set(language, target);
        for (const [id, value] of sortedEntries(table)) { // 문구마다 ID와 내용을 확인한다.
            if (!validNsmapId(id)) throw new NsmapError('badId', '문구 ID ' + id + '가 잘못되었습니다'); const text = normalizeNsmapNewlines(textOf(value, language + '/' + id));
            if (text.includes(MARK)) throw new NsmapError('badId', language + '/' + id + ' 안에 문구 표시가 있습니다'); target.set(id, text);
        }
    }
    const extra = new Map([...root].filter(([key]) => !ROOT_KEYS.has(key))), mapExtra = new Map([...map].filter(([key]) => key !== 'encoding' && key !== 'data')); // 새 버전이 더한 항목을 잃지 않는다.
    return { defaultLanguage, fort, scenario, texts, extra, mapExtra };
}
// 세 판본이 같은 바이트를 쓰는 저장 형식으로 만든다. 항목 순서와 서식이 고정이며 검사는 하지 않는다.
export function encodeNsmap(document) {
    const used = new Set(nsmapMarks(document.scenario)), languages = [document.defaultLanguage, ...NSMAP_LANGUAGES.filter((name) => name !== document.defaultLanguage)]; // 문구는 처음 나오는 순서, 언어는 기본 언어 다음에 정해진 순서다.
    for (const [name] of sortedEntries(document.texts)) if (!languages.includes(name)) languages.push(name); // 모르는 언어는 이름순으로 뒤에 둔다.
    const tables = languages.filter((name) => document.texts.has(name)).map((name) => { // 표가 있는 언어만 쓴다.
        const table = document.texts.get(name), rows = [...[...used].filter((id) => table.has(id)).map((id) => [id, table.get(id)]), ...sortedEntries(table).filter(([id]) => !used.has(id))]; // 쓰지 않는 문구는 뒤에 이름순으로 둔다.
        return indent(2) + JSON.stringify(name) + ': {' + rows.map(([id, value]) => indent(3) + JSON.stringify(id) + ': ' + JSON.stringify(value)).join(',') + (rows.length ? indent(2) : '') + '}';
    });
    const text = '{\n  "format": "' + FORMAT + '",\n  "formatVersion": ' + VERSION + ',\n  "defaultLanguage": ' + JSON.stringify(document.defaultLanguage)
        + ',\n  "map": {\n    "encoding": "base64",\n    "data": "' + encodeBase64(document.fort) + '"' + extraText(document.mapExtra, 2) + '\n  },\n  "scenario": ['
        + document.scenario.split('\n').map((line) => indent(2) + JSON.stringify(line)).join(',') + '\n  ],\n  "texts": {' + tables.join(',') + (tables.length ? indent(1) : '') + '}' + extraText(document.extra, 1) + '\n}\n';
    return new TextEncoder().encode(text);
}
// 문구를 넣은 LF 대본이다. 없는 번역은 기본 언어, 그것도 없으면 ID로 쓴다.
export function expandNsmap(document, language) {
    const current = document.texts.get(language), base = document.texts.get(document.defaultLanguage); return replaceMarks(document.scenario, (id) => current?.get(id) ?? base?.get(id) ?? id);
}
// 게임 로더에 넘길 BOM·UTF-8·CRLF 대본 바이트다. 원본 해석기의 줄 판정은 LF와 CRLF에서 같다.
export function nsmapScriptBytes(document, language) { return new TextEncoder().encode('\ufeff' + expandNsmap(document, language).replaceAll('\n', '\r\n')); }
// 저장하기 전의 검사다. { error, code, language, where } 목록을 오류 먼저, 이름순으로 준다. error가 하나라도 있으면 저장하지 않는다.
export function inspectNsmap(document) {
    const issues = [], places = new Map(), base = document.texts.get(document.defaultLanguage) ?? new Map();
    const report = (error, code, language, where) => issues.push({ error, code, language, where }); // 찾은 문제를 목록에 더한다.
    for (const token of tokenizeNsmapScenario(document.scenario)) for (const id of nsmapMarks(token.text)) { // 표시가 놓인 조각의 종류를 모은다. 한 ID가 여러 자리에 있을 수 있다.
        const place = token.kind === NsmapPiece.Section ? 'section' : token.kind === NsmapPiece.Body ? 'body' : token.kind === NsmapPiece.Raw || token.kind === NsmapPiece.Name ? 'name' : 'label';
        if (!places.has(id)) places.set(id, new Set()); places.get(id).add(place);
    }
    for (const [id, place] of places) { // 대본에 있는 문구마다 모든 언어를 확인한다.
        if (place.has('section')) report(true, 'badPlace', '', id);
        if (!base.has(id)) report(true, 'missingText', document.defaultLanguage, id);
        for (const [language, table] of document.texts) { // 번역이 없으면 기본 언어로 나오므로 알리기만 한다.
            const text = table.get(id); if (text === undefined) { if (language !== document.defaultLanguage) report(false, 'untranslated', language, id); continue; }
            if (place.has('label') && (/[,\n$]/u.test(text) || !strip(text, ' \t'))) report(true, 'badLabel', language, id);
            if (place.has('label') && nsmapDisplayBytes(text) >= NSMAP_LABEL_BYTES) report(false, 'longLabel', language, id);
            if (place.has('name') && (text.includes('\n') || hasPlainQuote(text) || text.endsWith('`'))) report(true, 'badName', language, id);
            if (place.has('body')) { if (breaksStructure(text)) report(true, 'badBody', language, id); if (base.has(id) && !sameList(inlineCommands(text), inlineCommands(base.get(id)))) report(false, 'inlineCommand', language, id); }
        }
    }
    for (const [language, table] of document.texts) { // 쓰지 않는 문구와 너무 긴 구역을 알린다.
        for (const id of table.keys()) if (!places.has(id)) report(false, 'unusedText', language, id); // 지워도 되는 문구다.
        let name = '', size = 0;
        for (const token of [...tokenizeNsmapScenario(expandNsmap(document, language)), { kind: NsmapPiece.Section, sections: [] }]) { // 구역이 끝날 때마다 표시 바이트 합을 확인한다.
            if (token.kind !== NsmapPiece.Section) { size += nsmapDisplayBytes(token.text); continue; }
            if (size >= NSMAP_SECTION_BYTES && name !== '[header]' && name !== '[options]') report(false, 'longSection', language, name); name = nsmapSectionKey(token.sections); size = 0;
        }
    }
    return issues.sort((left, right) => Number(right.error) - Number(left.error) || compareText(left.code, right.code) || compareText(left.language, right.language) || compareText(left.where, right.where));
}
// 지도와 언어별 LF 대본(Map)을 합친다. 영어, current, 나머지 순서로 기준을 고르고, 다른 언어는 모양이 같은 구역의 문구만 가져온다.
// { document, issues[{ language, section, occurrence, reason }] }를 주며 issues가 비어 있으면 모든 언어를 그대로 합쳤다.
export function convertNsmap(fort, scripts, current = 'english') {
    checkNsmapFort(fort); const order = [...new Set(['english', current, ...NSMAP_LANGUAGES])].filter((name) => scripts.has(name)); if (!order.length) throw new NsmapError('badScript', '합칠 대본이 없습니다');
    const base = splitScript(scripts.get(order[0])), issues = [], document = createNsmapDocument({ defaultLanguage: order[0], fort: Uint8Array.from(fort), scenario: base.scenario, texts: new Map([[order[0], base.texts]]) });
    for (const language of order.slice(1)) { // 기준이 아닌 언어를 하나씩 합친다.
        const other = splitScript(scripts.get(language)), table = new Map(), report = (section, reason) => issues.push({ language, section: section.name || '[]', occurrence: section.occurrence, reason }); // 옮기지 못한 구역을 적는다.
        for (const mine of base.sections) { // 기준 언어의 구역 순서를 따른다.
            const theirs = findSection(other.sections, mine), settings = settingsSection(mine.name); if (!theirs) { if (mine.shape.length) report(mine, 'missing'); continue; }
            if (!sameList(mine.shape, theirs.shape)) { report(mine, settings ? 'settings' : 'layout'); if (!settings) continue; }
            if (settings) { for (const id of theirs.ids) if (mine.ids.includes(id)) table.set(id, other.texts.get(id)); } // 이름은 값이 달라도 키로 짝을 짓는다.
            else mine.ids.slice(0, theirs.ids.length).forEach((id, index) => table.set(id, other.texts.get(theirs.ids[index]))); // 메시지는 순서로 짝을 짓는다.
        }
        for (const section of other.sections) if (!findSection(base.sections, section) && section.shape.length) report(section, 'extra'); // 기준 언어에 없는 구역은 옮길 자리가 없다.
        if ([...table].some(([id, value]) => base.texts.get(id) !== value)) document.texts.set(language, table); // 기준 언어와 모두 같은 사본은 넣지 않는다.
    }
    return { document, issues };
}
// 기존 언어별 파일의 바이트를 LF 대본으로 바꾼다. 암호화된 원본과 Windows-1252도 읽는다. 읽을 수 없으면 badScript다.
export function legacyScriptText(bytes) {
    try { const text = ScenarioDocument.fromBytes(bytes).text; return normalizeNsmapNewlines(text.startsWith('mQdsT') ? text.slice(5) : text); } // 암호화 서명은 대본의 내용이 아니다.
    catch (error) { throw new NsmapError('badScript', String(error?.message ?? error)); }
}
