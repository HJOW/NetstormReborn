// cpppj client/ScenarioDocument의 원문 보존형 문서다. 게임 Config/월드와 별도로 선택한 값/본문만 수정하며 파일 I/O는 하지 않는다.
import { asciiLower, CONFIG_SIGNATURE, findKey, findSection, getRaw, sectionRange } from '../../../webpj/www/assets/config.js';
import { decodeWindows1252 } from '../../../webpj/www/assets/text-encoding.js';
import { xorDecode } from '../../../webpj/www/assets/taff.js';

// 최초 입력 형식을 설명하는 C++ enum 값이며 수정한 출력은 모두 UTF-8 BOM 평문이다.
export const ScenarioDocumentEncoding = Object.freeze({ Windows1252: 0, Utf8Bom: 1, EncodedWindows1252: 2, EncodedUtf8Bom: 3 });
// 새 UTF-8 저장의 BOM과 외부 직접 생성 방지 표식이다.
const BOM = Uint8Array.of(0xef, 0xbb, 0xbf), CONSTRUCT = Symbol('검증한 시나리오 문서');

// 원문 키/값 주위에서 건너뛰는 두 공백만 판정한다.
function blank(value) { return value === ' ' || value === '\t'; }

// 유효한 단일 ASCII 키만 받으며 기존 키의 철자/위치는 바꾸지 않는다.
function checkKey(key) { if (!/^[A-Za-z0-9_]+$/u.test(key)) throw new TypeError('시나리오 설정 키에 지원하지 않는 문자가 있습니다'); }

// 사용자 문자열을 Config의 literal 문법으로 보호한다. 단일 필드에 줄바꿈은 허용하지 않는다.
function escapeLiteral(value) {
    ScenarioDocument.validateUtf8(value);
    if (/[\r\n]/u.test(value)) throw new TypeError('시나리오 필드에는 줄바꿈을 넣을 수 없습니다');
    return value.replace(/[`"{]/gu, (byte) => '`' + byte);
}

// 마지막 백틱은 닫는 quote 밖에 두어 GetRaw의 직전 글자 규칙을 보존한다.
function quoteEscaped(value) {
    let end = value.length;
    // 끝의 백틱만 별도로 이동하고 나머지 문자는 그대로 둔다.
    while (end && value[end - 1] === '`') end -= 1;
    return '"' + value.slice(0, end) + '"' + value.slice(end);
}

// 첫 LF의 CR 유무만 새로 추가하는 줄에 적용한다. 기존 혼합 줄바꿈은 유지한다.
function newline(text) { const lf = text.indexOf('\n'); return lf > 0 && text[lf - 1] === '\r' ? '\r\n' : '\n'; }

// 첫 Header 끝/첫 다른 섹션 앞에만 없는 키를 삽입한다. CR 단독은 줄 이동으로 보지 않는다.
function insertionPoint(text) {
    let line = 0, headerSeen = false;
    // LF로만 이동하면서 섹션 판정에 필요한 주변 공백만 제거한다.
    for (;;) {
        let start = line;
        // 섹션 앞의 원문 들여쓰기를 건너뛴다.
        while (start < text.length && blank(text[start])) start += 1;
        const found = text.indexOf('\n', start), end = found < 0 ? text.length : found;
        const section = text.slice(start, end).replace(/[\r \t]+$/u, '');
        if (section.startsWith('[')) {
            if (headerSeen) return line;
            if (asciiLower(section) === '[header]') headerSeen = true;
            else return line;
        }
        if (end === text.length) return text.length;
        line = end + 1;
    }
}

// 브리핑 제목의 HTML 제어문자만 보호하며 실제 대본 literal 보호는 별도로 수행한다.
function escapeHtml(value) { return value.replace(/[&<>"]/gu, (character) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[character]); }

// 문자열 앞에 UTF-8 BOM을 붙인 독립 바이트를 만든다. 호출 전 유효 Unicode 검증을 마쳐야 한다.
function utf8Bytes(text) { const body = new TextEncoder().encode(text), bytes = new Uint8Array(BOM.length + body.length); bytes.set(BOM); bytes.set(body, BOM.length); return bytes; }

// 원문 바이트/최초 본문/현재 본문을 각각 소유한다. 공개 생성은 fromBytes/fromUtf8을 사용한다.
export class ScenarioDocument {
    // 최초 입력 identity·변경 비교 본문·현재 편집 본문과 입력 인코딩이다.
    #originalBytes;
    #originalText;
    #text;
    #encoding;

    // 검증한 정적 생성 함수만 실제 바이트 사본과 본문을 설치한다.
    constructor(token, bytes, text, encoding) {
        if (token !== CONSTRUCT) throw new TypeError('ScenarioDocument는 검증한 정적 생성 함수를 사용합니다');
        this.#originalBytes = Uint8Array.from(bytes);
        this.#originalText = this.#text = text;
        this.#encoding = encoding;
    }

    // 원본 CP1252·UTF-8 BOM·XOR Config를 읽는다. BOM 없는 UTF-8 추측으로 바이트 의미를 바꾸지 않는다.
    static fromBytes(bytes) {
        if (!(bytes instanceof Uint8Array)) throw new TypeError('시나리오 원본 BYTE 뷰가 필요합니다');
        const encoded = bytes.length >= 3 && bytes[0] === 0 && bytes[2] === 0;
        const plain = encoded ? xorDecode(bytes) : bytes;
        const signature = plain.length >= CONFIG_SIGNATURE.length && CONFIG_SIGNATURE.split('').every((character, index) => plain[index] === character.charCodeAt(0));
        if (encoded && !signature) throw new TypeError('시나리오 암호 Config 서명이 손상되었습니다');
        if (plain.includes(0)) throw new TypeError('시나리오 문서에 NUL 바이트가 있습니다');
        const body = plain.subarray(signature ? CONFIG_SIGNATURE.length : 0);
        const bom = body.length >= 3 && BOM.every((byte, index) => body[index] === byte);
        const text = (signature ? CONFIG_SIGNATURE : '') + (bom ? new TextDecoder('utf-8', { fatal: true, ignoreBOM: true }).decode(body.subarray(3)) : decodeWindows1252(body));
        ScenarioDocument.validateUtf8(text);
        return new ScenarioDocument(CONSTRUCT, bytes, text, encoded ? (bom ? ScenarioDocumentEncoding.EncodedUtf8Bom : ScenarioDocumentEncoding.EncodedWindows1252) : (bom ? ScenarioDocumentEncoding.Utf8Bom : ScenarioDocumentEncoding.Windows1252));
    }

    // 새 유효 Unicode 문서는 UTF-8 BOM 바이트를 최초 identity로 삼는다.
    static fromUtf8(text) { ScenarioDocument.validateUtf8(text); return new ScenarioDocument(CONSTRUCT, utf8Bytes(text), text, ScenarioDocumentEncoding.Utf8Bom); }

    // JavaScript 문자열의 NUL/고립 서로게이트를 거부한다. 바이트 입력의 최단 UTF-8 검사는 fatal decoder가 담당한다.
    static validateUtf8(text) {
        if (typeof text !== 'string') throw new TypeError('시나리오 UTF-8 본문은 문자열이어야 합니다');
        // UTF-16 코드 단위에서 유효 Unicode 스칼라만 허용해 TextEncoder의 자동 치환을 방지한다.
        for (let at = 0; at < text.length; at += 1) {
            const unit = text.charCodeAt(at);
            if (!unit) throw new TypeError('시나리오 텍스트에 NUL이 있습니다');
            if (unit >= 0xd800 && unit <= 0xdbff) {
                const low = text.charCodeAt(++at);
                if (!(low >= 0xdc00 && low <= 0xdfff)) throw new TypeError('시나리오 Unicode 서로게이트가 손상되었습니다');
            } else if (unit >= 0xdc00 && unit <= 0xdfff) throw new TypeError('시나리오 Unicode 서로게이트가 손상되었습니다');
        }
    }

    // 원문 Config의 첫 일치 키에서 quote만 제거한 원시값을 읽는다. 치환/뒤 공백 정리는 하지 않는다.
    raw(key) { return getRaw(this.#text, key); }

    // 기존 첫 값 구간만 바꾸고 철자/주석/중복/브리핑은 제자리에 보존한다. 없는 키만 Header 끝에 추가한다.
    setLiteral(key, value) {
        checkKey(key);
        const escaped = escapeLiteral(value), found = findKey(this.#text, key);
        if (found >= 0) {
            let first = this.#text.indexOf('=', found);
            // 연속 '='와 값 앞 공백은 원문처럼 보존 구간이다.
            while (first < this.#text.length && (this.#text[first] === '=' || blank(this.#text[first]))) first += 1;
            let end = first, quoted = false, previous = '';
            // ConfigGetRaw와 같은 quote/직전 백틱/주석 경계만 사용한다.
            for (; end < this.#text.length; end += 1) {
                const byte = this.#text[end];
                if (byte === '\r' || byte === '\n' || (!quoted && byte === '/' && this.#text[end + 1] === '/')) break;
                if (byte === '"' && previous !== '`') quoted = !quoted;
                previous = byte;
            }
            if (quoted) throw new TypeError('수정할 시나리오 필드의 따옴표가 닫히지 않았습니다');
            // 주석 앞 기존 공백은 변경 구간에서 제외한다.
            while (end > first && blank(this.#text[end - 1])) end -= 1;
            const old = (this.raw(key) ?? '').replace(/[ \t]+$/u, '');
            if (old === escaped) return false;
            this.#text = this.#text.slice(0, first) + quoteEscaped(escaped) + this.#text.slice(end);
            return true;
        }
        const insertion = insertionPoint(this.#text), nl = newline(this.#text);
        const addition = (insertion && this.#text[insertion - 1] !== '\n' ? nl : '') + key + '=' + quoteEscaped(escaped) + nl;
        this.#text = this.#text.slice(0, insertion) + addition + this.#text.slice(insertion);
        return true;
    }

    // 원문 Config가 찾은 첫 섹션의 본문 사본만 읽는다.
    section(name) { const range = sectionRange(this.#text, name); return range ? this.#text.slice(range.start, range.start + range.length) : null; }

    // 선택한 섹션의 본문만 바꾸며 새 섹션 행 삽입은 거부한다. 없는 섹션은 첫 END 앞에 추가한다.
    setSection(name, body) {
        ScenarioDocument.validateUtf8(body);
        if (!name || name.includes('[') || name.includes(']') || /[\r\n]/u.test(name)) throw new TypeError('시나리오 섹션 이름 범위');
        if (/(?:^|[\r\n])\[/u.test(body)) throw new TypeError('브리핑 본문에 새 섹션 행을 넣을 수 없습니다');
        const header = '[' + name + ']', start = findSection(this.#text, 0, header), nl = newline(this.#text);
        const replacement = body + (body && !body.endsWith('\n') ? nl : '');
        if (start >= 0) {
            let end = start;
            // 기존 첫 본문의 실제 다음 섹션 시작까지만 교체한다.
            while (end < this.#text.length && !(this.#text[end] === '[' && end && (this.#text[end - 1] === '\n' || this.#text[end - 1] === '\r'))) end += 1;
            if (this.#text.slice(start, end) === replacement) return false;
            this.#text = this.#text.slice(0, start) + replacement + this.#text.slice(end);
            return true;
        }
        const lower = asciiLower(this.#text);
        let insertion = this.#text.length, at = lower.indexOf('[end]');
        // 빈 END도 본문 존재 검사 없이 찾아 앞에 추가한다.
        while (at >= 0) {
            if (!at || this.#text[at - 1] === '\n' || this.#text[at - 1] === '\r') { insertion = at; break; }
            at = lower.indexOf('[end]', at + 1);
        }
        const prefix = insertion && this.#text[insertion - 1] !== '\n' ? nl : '';
        this.#text = this.#text.slice(0, insertion) + prefix + header + nl + replacement + this.#text.slice(insertion);
        return true;
    }

    // 변경하지 않았으면 입력 바이트 그대로, 변경했으면 BOM UTF-8 평문인 독립 사본을 돌려준다.
    serialize() { return this.changed ? utf8Bytes(this.#text) : Uint8Array.from(this.#originalBytes); }
    // C++ 값 복사처럼 최초 identity와 현재 편집 상태를 함께 복제한다.
    clone() { const copy = new ScenarioDocument(CONSTRUCT, this.#originalBytes, this.#originalText, this.#encoding); copy.#text = this.#text; return copy; }
    // 현재 디코딩 본문이며 게임 전역 Config를 변경하지 않는다.
    get text() { return this.#text; }
    // 저장 성공 여부와 별개인 최초 본문 대비 변경 여부다.
    get changed() { return this.#text !== this.#originalText; }
    // 입력 형식의 안내 값이며 수정 출력 형식을 강제하지 않는다.
    get encoding() { return this.#encoding; }
}

// 새 맵의 명시적 기본 Tutorial/SP5000/all/안내만 만든다. 사제·AI·승리 조건이나 파일은 생성하지 않는다.
export function createDefaultEditorScenario(mapName) {
    ScenarioDocument.validateUtf8(mapName);
    return ScenarioDocument.fromUtf8('[Header]\r\nmissionType="Tutorial"\r\nmissionNumber=1\r\ntutorialNumber=0\r\ntitle=' + quoteEscaped(escapeLiteral(mapName)) +
        '\r\nmyStartMoney=5000\r\nmyTech="all"\r\nmoreGeysers=0\r\n\r\n[Options]\r\n\r\n[A.]\r\n<h2>' + escapeLiteral(escapeHtml(mapName)) + '</h2>\r\n$Button=Go!,DoNothing,0\r\n\r\n[END]\r\n');
}
