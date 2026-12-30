// 원본 HTML 대화상자(HtmlWindowGump)의 본문 처리를 복원하는 모듈이다: HTML 유사 본문 → 스타일 문자열 변환, `$Button=` 같은 지시문 추출,
// 그리고 두 번 변환하는 전체 준비 절차(원본 공장 004cf270)다.
//  - 기본 변환(원본 0046bf00 HtmlTextParser::Parse): `<h2>` `<p>` `<br>` `<i>` `<b>` `<c>` `<q>` `<a>` `<background=...>` 태그를 StyleText 제어문자열로 바꾼다.
//  - 지시문 추출(원본 004c83b0): `$Button` `$ButtonInstant` `$Menu` `$Checked` `$Timeout` `$OnExit` `$Key` `$Input` `$Zsend` 아홉 종류를 우선순위대로 찾아 컨트롤로 만들고 본문에서 지운다.
//  - 준비 절차(원본 004cf270): 설정 치환 → 첫 변환 → 지시문 추출(버튼·메뉴가 없으면 기본 확인 버튼 `OkButton`) → 모든 LF 를 `<br>` 로 바꿔 두 번째 변환 → 끝 LF 추가.
// 복원 기준: cpppj HtmlTextParser.cpp·HtmlWindowMetadata.cpp·HtmlWindowFactory.cpp(10.78 경로). 조건 태그 `<?`·그림 `<!`·링크 `<a>` 의 효과와 목록 메뉴 `@`·`#`·`%`·`*TECHLIST*` 등은 호출자가 훅으로 공급한다.
// (2026-10-28 WB03-D: Tell 대화상자 본문을 처리하기 위해 추가)
import { configParseLong } from '../assets/config.js';
import { HtmlTextParser, htmlPictureText, htmlPictureTextRepaired } from './html-text-parser.js';

// 변환 결과 최대 길이(바이트)이다. 원본 출력 버퍼 8192바이트에서 NUL 자리를 뺀 한도로 쓴다. (2026-10-28 WB03-D)
const OUTPUT_CAPACITY = 8192;

// 미공급 효과를 건너뛰는 기존 앱 경로의 빈 효과와 빈 문자열 효과다. (2026-11-14 WB04-E460)
const NO_EFFECT = () => {};
// 글자 효과가 공급되지 않았을 때 쓰는 빈 문자열 반환 함수다.
const EMPTY_TEXT = () => '';

// 대화상자에 만들 수 있는 최대 버튼 수이다(원본 +0x20c4 의 20행 표). (2026-10-28 WB03-D)
export const MAX_DIALOG_BUTTONS = 20;

// 지시문 아홉 종류의 이름과 정규식이다(원본 4c83b0 의 9 regex 우선순위 순서). 앞 종류가 문서 뒤쪽에 있어도 뒤 종류의 앞쪽 위치보다 먼저 처리된다.
// 캡처 1 = 라벨(또는 초 수), 캡처 2 = 명령 이름, 캡처 3 = 인자(공백이나 `$` 앞에서 끝남). `$Checked` 는 캡처 5개다. (2026-10-28 WB03-D)
const DIRECTIVES = Object.freeze([
    Object.freeze({ kind: 'button', pattern: /\$Button[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'buttonInstant', pattern: /\$ButtonInstant[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'menu', pattern: /\$Menu[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'checked', pattern: /\$Checked[ \t]*=[ \t]*([^,]+),([^,]+),([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'timeout', pattern: /\$Timeout[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'onExit', pattern: /\$OnExit[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'key', pattern: /\$Key[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'input', pattern: /\$Input[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
    Object.freeze({ kind: 'zsend', pattern: /\$Zsend[ \t]*=[ \t]*([^,]+),([^,]+),([^$ ]+)/ }),
]);

// 기본 확인 버튼 지시문의 대체값이다. 설정 키 OkButton 이 없을 때만 쓴다(원본 config.english: "$Button=OK,DoNothing,0"). (2026-10-28 WB03-D)
const DEFAULT_OK_BUTTON = '$Button=OK,DoNothing,0';

// 기본 변환의 현재 상태를 만든다(원본 HtmlTextParser 필드). shown 은 평문·태그를 표시하는지(조건 태그가 숨기면 0)이다. (2026-10-28 WB03-D)
export function createParserState() {
    return { shown: 1, hiddenDepth: 0, inTag: 0, textAllowed: 0, afterHeading: 0, inputOffset: 0, output: '' };
}

// 같은 대화상자 처리가 공유하는 전역이다(원본 565ec0·565e70). suppressParagraph 는 다음 `<p>` 의 빈 줄 출력을 한 번 막고,
// background 는 가장 최근 `<background="이름">` 의 이름이다. (2026-10-28 WB03-D)
export function createParserGlobals() {
    return { suppressParagraph: 0, background: '' };
}

// HTML 유사 본문을 StyleText 제어문자열로 바꾼다(원본 HtmlTextParser::Parse, 10.78 경로). 실제 변환은 `html-text-parser.js` 의 HtmlTextParser 가 하며(2026-11-14 WB04-E460 위임),
// 이 함수는 앱 기존 경로의 계약만 유지한다: 공급되지 않은 효과(command·condition·picture·link)는 건너뛰고, `<background>` 이름은 문자열 globals.background 에 남긴다(80BYTE 미만).
//  `<br>` → LF, `<p>` → `~*` LF [+ 빈 줄], `<h1>` → `~N~4~E`, `<h2>` → `~N~3~E`, `<h3>` → `~N~5~B~E`, `</h?>` → `~*~N~.` LF, `<b>` → `~N~B`, `<i>` → `~N~j`,
//  `<c>` → `~N~i`, `<q>` → `~N~q`, `</b>`·`</i>`·`</c>`·`</q>` → `~N` 또는 `~.`, `<a href>` → 링크 훅 + `~l~E`, `</a>` → 링크 훅 + `~N~.`, `<background="이름">` → 전역 이름 저장.
// state 와 globals 는 호출자가 소유하고 hooks 는 선택 태그의 효과를 공급한다: { command, condition, picture, link, background, insideTag, beforeClose, afterTag }.
// 마지막에 LF 하나를 붙여 돌려준다. 출력이 용량을 넘으면 RangeError 를 던진다. 원본처럼 효과 미연결을 거부하는 경로는 `HtmlTextParser` 를 직접 쓴다.
// 사용: parseHtml('<h2>제목</h2>', state, globals, hooks) → '~N~3~E제목~*~N~.\n\n'. (2026-10-28 WB03-D)
export function parseHtml(source, state, globals, hooks = {}, capacity = OUTPUT_CAPACITY) {
    // 기존 앱 경로는 미공급 효과를 조용히 건너뛴다. 원본 경로(HtmlTextParser)는 같은 분기에서 거부한다.
    const adapted = {
        ...hooks,
        command: hooks.command ?? NO_EFFECT,
        condition: hooks.condition ?? NO_EFFECT,
        picture: hooks.picture ?? EMPTY_TEXT,
        link: hooks.link ?? EMPTY_TEXT,
        // 배경 이름은 문자열 전역에 남기고 80BYTE 이상이면 거부한다(원본 565e70 80BYTE NUL 범위).
        background: (parserState, name) => {
            if (name.length >= 80) throw new RangeError('HTML 배경 이름이 80바이트를 넘었습니다.');
            globals.background = name;
            hooks.background?.(parserState, name);
        },
    };
    return new HtmlTextParser(state, globals, adapted).parse(source, capacity);
}

// 링크 목적지 표이다(원본 HtmlLinkTextState 의 문자열 저장소). `<a href="...">` 를 만날 때마다 목적지를 등록하고 그 번호를 StyleText 태그 `~[T번호]` 로 본문에 넣는다.
// 번호는 1부터이며 0 은 링크 아님(닫는 태그)이다. 사용: const links = new LinkTable(); parseHtml(text, state, globals, { link: (s, raw, closing) => links.text(raw, closing) });
// 원본은 번호로 저장소 바이트 위치를 쓰지만 번호 값 자체에는 의미가 없다. (2026-10-30 WB03-G: 도움말 창 링크용으로 추가)
export class LinkTable {
    // 링크 목적지를 담을 빈 표를 만든다.
    constructor() {
        // 등록한 목적지 문자열이다. 번호 n 의 목적지는 destinations[n - 1] 이다.
        this.destinations = [];
    }

    // `<a>` 태그 원문(`a href="#anchor">...` 처럼 태그 이름부터 시작하는 나머지 본문)에서 목적지를 뽑아 등록하고 StyleText 태그를 돌려준다(원본 HtmlLinkText, 0046bfc0).
    // 닫는 태그이거나 첫 따옴표가 없으면 번호 0(`~[T0]`)이다. 목적지는 첫 따옴표 뒤(맨 앞 `#` 하나는 건너뜀)부터 다음 따옴표·`>`·끝 앞까지이며 대소문자·공백을 바꾸지 않는다.
    text(raw, closing) {
        let number = 0;
        const source = raw.includes('\0') ? raw.slice(0, raw.indexOf('\0')) : raw;
        const quote = source.indexOf('"');
        const end = source.indexOf('>');
        if (!closing && quote >= 0 && (end < 0 || quote < end)) {
            let first = quote + 1;
            if (source[first] === '#') first += 1;
            let last = first;
            // 목적지의 끝(다음 따옴표·꺾쇠·끝)을 찾는다.
            while (last < source.length && source[last] !== '"' && source[last] !== '>') last += 1;
            this.destinations.push(source.slice(first, last));
            number = this.destinations.length;
        }
        return `~[T${number}]`;
    }

    // 번호의 목적지 문자열을 돌려준다. 없는 번호(0 포함)는 null 이다.
    resolve(number) {
        return number >= 1 && number <= this.destinations.length ? this.destinations[number - 1] : null;
    }
}

// 그림 태그 `<!"이름.프레임">` 의 원문에서 StyleText 그림 명령 `~[I이름.프레임]` 을 만든다(원본 HtmlPictureText). 구현은 `html-text-parser.js` 로 옮겼고 여기서는 같은 함수를 다시 내보낸다. (2026-10-30 WB03-G, 2026-11-14 WB04-E460)
export { htmlPictureText, htmlPictureTextRepaired };

// 원본 토큰 읽기(공통 helper)이다. offset 부터 space·tab 만 건너뛴 뒤 delimiters 의 글자를 만나기 전까지(따옴표 안은 제외) 읽는다. 따옴표 글자는 출력하지 않고, 입력 한도는 78글자이며, 끝의 공백·탭은 첫 글자만 남기고 지운다.
// 반환: { text, next }(next 는 읽은 뒤 구분자까지 건너뛴 위치). 사용: 조건 태그의 왼쪽·오른쪽 식을 읽는다. (2026-10-30 WB03-G)
// 스크립트 명령(`<$...>`)·Tell 이름의 지역 인자도 같은 helper 를 쓰므로 내보낸다. 한 글자가 한 바이트인 문자열(원본 바이트 문자열)로 쓰면 원본 바이트 결과와 같다. (2026-10-30 WB03-J)
export function readRawTextToken(source, start, delimiters) {
    const input = source.includes('\0') ? source.slice(0, source.indexOf('\0')) : source;
    let offset = start;
    // 토큰 앞의 공백과 탭을 건너뛴다.
    while (offset < input.length && (input[offset] === ' ' || input[offset] === '\t')) offset += 1;
    let text = '';
    let quoted = false;
    let remaining = 78;
    // 구분자·입력 한도에 닿을 때까지 한 글자씩 읽는다.
    while (offset < input.length) {
        const char = input[offset];
        if (remaining === 0 || (!quoted && delimiters.includes(char))) {
            // 멈춘 자리의 연속 구분자는 건너뛴다.
            while (offset < input.length && delimiters.includes(input[offset])) offset += 1;
            break;
        }
        if (char === '"') quoted = !quoted;
        else text += char;
        offset += 1;
        remaining -= 1;
    }
    // 토큰 끝의 공백과 탭을 한 글자만 남을 때까지 잘라 낸다.
    while (text.length > 1 && (text.endsWith(' ') || text.endsWith('\t'))) text = text.slice(0, -1);
    return { text, next: offset };
}

// 조건 태그 `<?식>` ~ `</?>` 를 처리한다(원본 HtmlConditionEffect::Apply, 10.78 경로). raw 는 `?` 로 시작하는 태그 원문, closing 은 닫는 태그 여부, substitute 는 설정 치환 함수이다.
// 식은 `{키}`(0 이 아니면 참), `??왼쪽=오른쪽`(문자열 같음), `g`·`ge`·`l`·`le` 비교(`>`·`>=`·`<`·`<=` 대신 쓰는 글자), 앞이나 연산자 뒤의 `!`(부정)이다.
// 거짓이면 state.shown 을 끄고 hiddenDepth 를 올려 짝이 맞는 닫는 태그까지 본문을 숨긴다. 숨긴 중첩 조건은 평가하지 않고 깊이만 센다.
// 사용: hooks.condition = (state, raw, closing) => applyHtmlCondition(state, raw, closing, (text) => data.substitute(text)). (2026-10-30 WB03-G)
export function applyHtmlCondition(state, raw, closing, substitute) {
    const text = raw.includes('\0') ? raw.slice(0, raw.indexOf('\0')) : raw;
    if (text[0] !== '?') throw new Error('HTML 조건 원문은 ?에서 시작해야 합니다.');
    if (!state.shown && !state.hiddenDepth) return;
    if (closing) {
        if (state.hiddenDepth) {
            state.hiddenDepth -= 1;
            if (!state.hiddenDepth) state.shown = 1;
        }
        return;
    }
    const byte = (index) => (index < text.length ? text[index] : '\0');
    // 연산자 글자는 해당 영문자 한 글자의 대소문자만 허용한다.
    const is = (char, lower) => char === lower || char === lower.toUpperCase();
    let offset = 1;
    const leadingNegation = byte(offset) === '!';
    if (leadingNegation) offset += 1;
    // 0 = 불리언, 1 = 문자열 같음, 2 = g, 3 = ge, 4 = l, 5 = le 이다.
    let operation = 0;
    if (byte(offset) === '?') {
        offset += 1;
        operation = 1;
    }
    if (is(byte(offset), 'g')) {
        offset += 1;
        operation = 2;
        if (is(byte(offset), 'e')) {
            offset += 1;
            operation = 3;
        }
    }
    if (is(byte(offset), 'l')) {
        offset += 1;
        operation = 4;
        if (is(byte(offset), 'e')) {
            offset += 1;
            operation = 5;
        }
    }
    // 10.78 은 연산자 뒤 `!` 도 앞 `!` 와 같은 부정으로 취급한다.
    const operatorNegation = byte(offset) === '!';
    if (operatorNegation) offset += 1;
    if (!state.shown) return;
    let predicate;
    if (operation) {
        const left = readRawTextToken(text, offset, '=');
        const right = readRawTextToken(text, left.next, '>');
        // 원본은 오른쪽을 먼저 치환하고 숫자로 읽은 뒤 왼쪽을 치환한다.
        const rightValue = substitute(right.text);
        if (operation === 1) {
            predicate = substitute(left.text) === rightValue;
        } else {
            const rightNumber = configParseLong(rightValue);
            const leftNumber = configParseLong(substitute(left.text));
            predicate = operation === 2 ? rightNumber < leftNumber : operation === 3 ? rightNumber <= leftNumber : operation === 4 ? leftNumber < rightNumber : leftNumber <= rightNumber;
        }
    } else {
        predicate = configParseLong(substitute(readRawTextToken(text, offset, '=>').text)) !== 0;
    }
    if (predicate !== (!leadingNegation && !operatorNegation)) {
        state.shown = 0;
        // 원문 DWORD 증가이므로 0xffffffff 에서 0 으로 감긴다(원본 관측 htmlcondition 행으로 확인, 2026-11-15 WB04-E478).
        state.hiddenDepth = (state.hiddenDepth + 1) >>> 0;
    }
}

// 처리한 문자열에 영문·숫자가 하나라도 있는지 검사한다(원본 004c8d50 관문). 스타일 제어문자(`~w` 등)의 글자도 포함한다.
// 없으면(참이 아니면) 대화상자를 만들지 않고 빈 본문 경로로 간다. (2026-10-28 WB03-D)
export function hasAlphanumeric(text) {
    return /[A-Za-z0-9]/.test(text);
}

// 지시문 이름을 명령 객체로 바꾼다. 원본 4c83b0 은 명령 이름을 명령 번호로 풀지만(ResolveDialogExitCommand), 웹은 이름과 인자를 그대로 두고
// 실행하는 쪽(Tell 창의 onCommand)이 해석한다. command 는 대소문자 구분 없이 비교하도록 이름을 그대로 보존한다. (2026-10-28 WB03-D)
function makeCommand(name, argument) {
    return Object.freeze({ name, argument });
}

// 본문 문자열에서 지시문을 우선순위대로 모두 찾아 처리하고 본문에서 지운다(원본 HtmlWindowMetadata::Process, 4c83b0).
// 처리할 때마다 처음(버튼)부터 다시 검색한다. 지워지는 범위는 일치 시작부터 다음 LF·`$`·끝 앞까지(LF 가 끝이면 LF 포함)이다.
// 결과: { text(남은 본문), buttons[{label, command, instant}], menuItems[{label, command, kind, ...}], menuStarted, timeout, onExit, handledAny }.
//  - buttons: `$Button`·`$ButtonInstant`(instant=true). 20개를 넘는 단추는 만들지 않는다(처리한 수는 센다).
//  - menuItems: `$Menu`(일반 항목 또는 `@목록`·`#파일목록`·`%인라인목록`·특수 이름), `$Checked`(checked 값·활성 여부 포함).
//  - timeout: { seconds, command } 이며 대화상자가 열린 뒤 seconds 초 지나면 command 를 실행한다.
// hooks.expandMenu(label, command, argument) 가 있으면 `@`·`#` 목록 메뉴 항목 배열을 돌려받아 menuItems 에 이어 붙이고, hooks.inlineList 가 있으면 `%` 목록의 삽입 문자열을 받는다.
// 알 수 없거나 지원하지 않는 지시문은 hooks.onUnsupported 로 알리고 본문에서는 지운다. (2026-10-28 WB03-D)
export function extractDirectives(source, hooks = {}) {
    let text = source;
    const result = { text, buttons: [], menuItems: [], menuStarted: false, timeout: null, onExit: null, handledAny: false, closed: false };
    let processedButtons = 0;
    // 지시문이 더 없을 때까지 우선순위 순서대로 첫 일치를 처리한다.
    for (;;) {
        let kindIndex = 0;
        let match = null;
        // 앞 종류의 첫 일치가 뒤 종류의 더 이른 위치보다 우선한다.
        for (; kindIndex < DIRECTIVES.length; kindIndex += 1) {
            match = DIRECTIVES[kindIndex].pattern.exec(text);
            if (match) break;
        }
        if (!match) break;
        const kind = DIRECTIVES[kindIndex].kind;
        const label = match[1];
        const command = match[2];
        const argument = match[3];
        let replacement = null;
        if (kind === 'checked') {
            result.menuStarted = true;
            // 완료(체크 표시)·활성 값은 원본처럼 ConfigParseLong 으로 읽는다(32비트 감김). 원본은 활성 값이 0 이어도 전역 userCheat(설정 값이 0x845fed 일 때만 유효)나
            // 특수 모드(0055a480, 항상 0)가 켜져 있으면 활성으로 보지만, 웹 판본에는 설정 파일 직접 편집 경로가 없어 이 두 전역을 지원하지 않는다. (2026-10-29 WB03-E)
            result.menuItems.push({ kind: 'checked', label, command: makeCommand(command, argument), checked: configParseLong(match[4]), enabled: configParseLong(match[5]) });
        } else if (kind === 'menu') {
            result.menuStarted = true;
            const lower = label.toLowerCase();
            const resolved = makeCommand(command, argument);
            if (lower === '*sololist*' || lower === '*fortlist*' || lower === '*techlist*' || lower === '*themetechlist*') {
                // 연결된 호스트의 특수 목록만 확장한다. 기본 웹은 기존 미지원 경로를 유지한다.
                const items = hooks.expandSpecialMenu?.(label, command, argument);
                if (items) result.menuItems.push(...items);
                else hooks.onUnsupported?.(`메뉴 목록 ${label}`, match[0]);
            } else if (label.startsWith('@') || label.startsWith('#')) {
                const items = hooks.expandMenu?.(label, command, argument);
                if (items) result.menuItems.push(...items);
                else hooks.onUnsupported?.(`메뉴 목록 ${label}`, match[0]);
            } else if (label.startsWith('%')) {
                replacement = hooks.inlineList?.(label.slice(1), command, argument) ?? null;
                if (replacement === null) hooks.onUnsupported?.(`인라인 목록 ${label}`, match[0]);
            } else {
                result.menuItems.push({ kind: 'text', label, command: resolved });
            }
        } else if (kind === 'timeout') {
            result.timeout = { seconds: Number.parseInt(label, 10) | 0, command: makeCommand(command, argument) };
        } else if (kind === 'onExit') {
            result.onExit = makeCommand(command, argument);
        } else if (kind === 'zsend' && hooks.zsend) {
            // 호스트가 송신 장치를 주면 원본처럼 지시문 위치에서 세 문자열을 넘긴다. 기본 웹은 아래 미지원 안내를 유지한다. (2026-12-18 WB04-E2800)
            hooks.zsend(label, command, argument);
        } else if (kind === 'input' && hooks.input) {
            // 호스트가 입력 창을 주면 안내·형식·후속 섹션을 넘긴다. 기본 웹은 아래 미지원 안내를 유지한다. (2026-12-25 E3019)
            // 원문은 입력 창을 띄운 바로 뒤 명령 0x020000be(MenuJustClosed)를 넣어 이 본문 창을 닫는다. (cpppj HtmlWindowMetadata.cpp 43행)
            hooks.input(label, command, argument); result.closed = true;
        } else if (kind === 'input' || kind === 'zsend') {
            hooks.onUnsupported?.(`지시문 ${kind}`, match[0]);
        } else if (kind !== 'key') {
            // `$Button`·`$ButtonInstant` 는 단추로 만든다(20개 한도). `$Key` 는 해석만 하고 컨트롤을 만들지 않는다.
            if (result.buttons.length < MAX_DIALOG_BUTTONS) result.buttons.push({ label, command: makeCommand(command, argument), instant: kind === 'buttonInstant' });
            processedButtons += 1;
        }
        // 일치 시작부터 다음 LF·`$`·끝 앞까지 지운다(`$` 로 시작하면 그 글자는 건너뛰고 센다).
        const start = match.index;
        let end = start + (text[start] === '$' ? 1 : 0);
        // 지시문 시작에서 줄바꿈이나 $ 앞까지 진행해 지시문의 끝을 찾는다.
        while (end < text.length && text[end] !== '\n' && text[end] !== '$') end += 1;
        if (end < text.length && text[end] === '\n') end += 1;
        text = text.slice(0, start) + text.slice(end);
        // `%` 인라인 목록은 지운 자리에 삽입 문자열을 넣는다(원본은 지운 뒤 길이만큼만 앞에 복사하는 특이한 방식이라 일반 삽입과 다르다 — 웹은 일반 삽입).
        if (replacement !== null) text = text.slice(0, start) + replacement + text.slice(start);
    }
    result.text = text;
    result.handledAny = processedButtons > 0 || result.menuStarted;
    return result;
}

// 대화상자 본문 하나를 준비한다(원본 공장 004cf270 의 본문 처리 부분).
//  1) 설정 치환(substitute) → 2) 첫 변환 → 3) 영숫자가 없으면 빈 본문(content 없음, empty=true)
//  4) 지시문 추출(버튼·메뉴가 없으면 OkButton 지시문을 한 번 더 추출) → 5) 모든 LF 를 `<br>` 로 바꿔 두 번째 변환 → 6) 끝 LF 한 개 더 추가.
// 반환: { empty, styleText(두 번째 변환 결과 + LF), directives(추출 결과), background(마지막 배경 이름) }.
// options: { substitute(text) → 설정 치환 함수, okButton(OkButton 설정값), hooks(변환·지시문 훅), globals(공유 전역) }.
// 사용: prepareDialogContent(tellSectionBody, { substitute: data.substitute.bind(data), okButton: data.get('OkButton') }). (2026-10-28 WB03-D)
export function prepareDialogContent(body, options = {}) {
    const substitute = options.substitute ?? ((text) => text);
    const globals = options.globals ?? createParserGlobals();
    const hooks = options.hooks ?? {};
    const state = createParserState();
    const substituted = substitute(body.length > OUTPUT_CAPACITY ? body.slice(0, OUTPUT_CAPACITY) : body);
    const first = parseHtml(substituted, state, globals, hooks);
    if (!hasAlphanumeric(first)) return { empty: true, styleText: '', directives: null, background: globals.background };
    let directives = extractDirectives(first, hooks);
    if (!directives.handledAny) {
        // 버튼·메뉴가 하나도 없으면 기본 확인 버튼 지시문을 추출해 단추를 만든다.
        const ok = extractDirectives(options.okButton ?? DEFAULT_OK_BUTTON, hooks);
        directives = { ...directives, buttons: [...directives.buttons, ...ok.buttons], menuItems: [...directives.menuItems, ...ok.menuItems], timeout: directives.timeout ?? ok.timeout, onExit: directives.onExit ?? ok.onExit };
    }
    // 남은 본문의 LF 를 모두 `<br>` 로 바꿔 같은 파서 상태(조건 숨김 깊이 포함)와 전역으로 두 번째 변환한다.
    const second = parseHtml(directives.text.replaceAll('\n', '<br>'), state, globals, hooks);
    return { empty: false, styleText: `${second}\n`, directives, background: globals.background };
}
