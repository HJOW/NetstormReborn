// nsmap 문서의 설정·언어·메시지·버튼을 고치는 편집 모델이다. 화면과 파일을 다루지 않는다.
// 사용: const edit = new NsmapEdit(document)로 만들고 고친 문서는 edit.document로 읽는다. 받은 문서는 바꾸지 않는다.
// cpppj NsmapEdit와 같은 규칙이다. 대본을 조각으로 나눠 고친 곳만 바꾸고 나머지 글자는 그대로 둔다. (2026-12-31 EL-NSMAP-3)
import { encodeOriginalText } from '../assets/text-encoding.js';
import { asciiLower, cloneNsmapDocument, encodeNsmap, inspectNsmap, normalizeNsmapNewlines, NSMAP_LABEL_BYTES, NSMAP_LANGUAGES, nsmapDisplayBytes, nsmapMarks, NsmapPiece, nsmapSectionKey, nsmapSectionSlug, sameBytes, sortedEntries, tokenizeNsmapScenario, validNsmapId } from './nsmap-document.js';
import { ScenarioDocument } from './scenario-document.js';

const PLACEHOLDER = 'NsmapTextPlaceholder'; // ScenarioDocument가 따옴표와 위치를 정한 뒤 문구 표시로 바꿀 임시 값이다.
const NOT_MESSAGE = new Set(['[header]', '[options]', '[end]']); // 메시지가 아닌 구역의 비교용 이름이다.

// 문구 표시를 만든다.
function mark(id) { return '{t:' + id + '}'; }
// 화면에 이름으로 나오는 설정인지 본다.
function nameSetting(key) { return /^(?:title|ai.*name)$/u.test(asciiLower(key)); }
// 사용자가 입력한 글자가 대본에서도 같은 글자로 나오게 특수문자 세 개를 보호한다.
function escapeName(value) {
    if (/[\r\n]/u.test(value)) throw new TypeError('이름에는 줄바꿈을 넣을 수 없습니다');
    if (value.endsWith('`')) throw new TypeError('이름은 ` 문자로 끝날 수 없습니다'); return value.replace(/[`"{]/gu, (letter) => '`' + letter);
}
// 보호한 특수문자를 사용자가 쓴 글자로 되돌린다. 웹 창이 제목과 이름을 보일 때 쓴다. (2027-01-01 WB04-E3095)
export function plainName(value) { return value.replace(/`(.)/gu, '$1'); }
// 범위 안의 조각을 순서대로 이어 대본으로 만든다.
function join(tokens, first, last = tokens.length) { return tokens.slice(first, last).map((token) => token.text).join(''); }
// 명령 이름이나 인자로 쓸 수 있는 글자인지 확인한다. 원본 해석기는 빈칸과 '$'에서 인자를 끊는다.
function checkArgument(value) { if (!value || /[ \t\r\n$,{}]/u.test(value)) throw new TypeError('버튼 동작의 인자에 쓸 수 없는 문자가 있습니다'); }
// 새로 입력하는 버튼 문구는 원본 버퍼 80바이트 안에 들어야 한다.
function checkLabel(value) { if (nsmapDisplayBytes(value) >= NSMAP_LABEL_BYTES) throw new RangeError('버튼 문구가 너무 깁니다'); }

// 문서 하나를 고친다. 잘못된 입력은 TypeError나 RangeError(너무 긴 문구)로 거부하고 문서를 바꾸지 않는다.
export class NsmapEdit {
    // 고치는 중인 문서와 마지막으로 저장한 내용의 바이트다. 바이트는 바뀌었는지 볼 때 쓴다.
    #document; #accepted;
    // 문서를 복사해 소유한다.
    constructor(document) { this.#document = cloneNsmapDocument(document); this.#accepted = encodeNsmap(this.#document); }
    // 지금까지 고친 문서다. 받은 쪽은 고치지 않아야 한다.
    get document() { return this.#document; }
    // 처음 문서나 마지막 accept 뒤와 다른지다.
    get changed() { return !sameBytes(encodeNsmap(this.#document), this.#accepted); }
    // 저장이 끝난 상태를 새 기준으로 삼는다.
    accept() { this.#accepted = encodeNsmap(this.#document); }
    // 고친 문구(touched)에 오류가 없을 때만 문서를 바꾸고, 이번 편집으로 자리가 없어진 문구를 모든 언어에서 지운다. 원래 있던 다른 문제로는 막지 않는다.
    #commit(next, touched = []) {
        const used = new Set(nsmapMarks(next.scenario));
        for (const id of nsmapMarks(this.#document.scenario)) if (!used.has(id)) for (const table of next.texts.values()) table.delete(id); // 자리가 없어진 문구다.
        const issue = inspectNsmap(next).find((item) => item.error && touched.includes(item.where)); if (issue) throw new TypeError('문구를 쓸 수 없습니다: ' + issue.code);
        this.#document = next;
    }
    // prefix 뒤에 1부터 번호를 붙여 어느 언어에서도 쓰지 않은 ID를 만든다. 지운 문구의 번호는 다시 쓸 수 있다.
    #newId(prefix) {
        const marks = new Set(nsmapMarks(this.#document.scenario)), tables = [...this.#document.texts.values()];
        for (let number = 1; ; number++) { const id = prefix + number; if (!marks.has(id) && !tables.some((table) => table.has(id))) return id; } // 비어 있는 번호까지 센다.
    }
    // 새 문구를 기본 언어에 넣고, 다른 언어로 편집 중이면 그 언어에도 같은 글자로 넣는다.
    #addText(next, id, language, value) {
        ScenarioDocument.validateUtf8(value); const text = normalizeNsmapNewlines(value);
        for (const name of new Set([next.defaultLanguage, language])) { if (!next.texts.has(name)) next.texts.set(name, new Map()); next.texts.get(name).set(id, text); } // 기본 언어에는 항상 문구가 있어야 한다.
    }
    // 설정 하나를 사용자가 입력한 글자로 바꾼다. 제목과 AI 이름은 그 언어의 문구로, 나머지는 공통 대본의 값으로 저장한다.
    setSetting(key, value, language) {
        const next = cloneNsmapDocument(this.#document), script = ScenarioDocument.fromUtf8(next.scenario);
        if (!nameSetting(key) || !value) { script.setLiteral(key, value); next.scenario = script.text; this.#commit(next); return; }
        const text = escapeName(value), raw = script.raw(key) ?? '', marks = nsmapMarks(raw), single = marks.length === 1 && raw === mark(marks[0]); let id = marks[0];
        if (!single) { const lower = asciiLower(key), base = lower === 'title' ? 'title' : lower.slice(0, -4) + '.name'; id = nsmapMarks(next.scenario).includes(base) || next.texts.get(next.defaultLanguage)?.has(base) ? this.#newId(base + '-') : base; }
        script.setLiteral(key, PLACEHOLDER); next.scenario = script.text.replace(PLACEHOLDER, () => mark(id)); // 원래 따옴표가 없던 값도 따옴표로 감싸 //가 든 이름이 잘리지 않게 한다.
        if (single) { if (!next.texts.has(language)) next.texts.set(language, new Map()); next.texts.get(language).set(id, text); } else this.#addText(next, id, language, text);
        this.#commit(next, [id]);
    }
    // 문구가 있는 언어다. 기본 언어, 정해진 여섯 언어, 그 밖의 언어 순서다.
    languages() { const base = this.#document.defaultLanguage, texts = this.#document.texts; return [...new Set([base, ...NSMAP_LANGUAGES.filter((name) => texts.has(name)), ...sortedEntries(texts).map(([name]) => name)])]; }
    // 대본에 있으나 그 언어로 번역하지 않은 문구 수다. 같은 문구가 여러 곳에 있어도 한 번만 센다.
    missing(language) { return [...new Set(nsmapMarks(this.#document.scenario))].filter((id) => this.own(id, language) === null).length; }
    // 기본 언어를 바꾼다. 빠진 번역은 지금 기본 언어의 문구로 채우고 이미 번역한 문구는 바꾸지 않는다.
    setDefaultLanguage(language) {
        if (!NSMAP_LANGUAGES.includes(language)) throw new TypeError('기본 언어로 쓸 수 없는 언어입니다');
        const next = cloneNsmapDocument(this.#document); next.texts.set(language, new Map([...next.texts.get(next.defaultLanguage), ...(next.texts.get(language) ?? [])])); next.defaultLanguage = language; this.#commit(next);
    }
    // 한 언어의 번역을 모두 지운다. 기본 언어는 거부한다.
    removeLanguage(language) { if (language === this.#document.defaultLanguage) throw new TypeError('기본 언어는 지울 수 없습니다'); const next = cloneNsmapDocument(this.#document); next.texts.delete(language); this.#document = next; }
    // 그 언어에 직접 적힌 문구다. 없으면 null이다.
    own(id, language) { return this.#document.texts.get(language)?.get(id) ?? null; }
    // 화면에 나올 문구다. 번역이 없으면 기본 언어, 그것도 없으면 ID다.
    text(id, language) { return this.own(id, language) ?? this.own(id, this.#document.defaultLanguage) ?? id; }
    // 문구를 바꾼다. 빈 값은 번역을 지우며 기본 언어에서는 거부한다.
    setText(id, language, value) {
        if (!validNsmapId(id)) throw new TypeError('문구 ID가 잘못되었습니다'); const next = cloneNsmapDocument(this.#document); if (!next.texts.has(language)) next.texts.set(language, new Map()); const table = next.texts.get(language);
        if (!value) { if (language === next.defaultLanguage) throw new TypeError('기본 언어의 문구는 비울 수 없습니다'); table.delete(id); this.#commit(next); return; }
        ScenarioDocument.validateUtf8(value); const text = normalizeNsmapNewlines(value); if (text.includes('{t:')) throw new TypeError('문구에 {t: 를 넣을 수 없습니다');
        if (tokenizeNsmapScenario(next.scenario).some((token) => token.kind === NsmapPiece.Label && nsmapMarks(token.text).includes(id))) checkLabel(text); // 버튼 자리에 쓰는 문구만 길이를 본다.
        table.set(id, text); this.#commit(next, [id]);
    }
    // [END]와 설정을 뺀 모든 메시지다. { sections, key, items, first, last }이고 items는 { command, id, argument, first, last }다. command가 비어 있으면 본문이며 first와 last는 대본 조각의 범위다.
    messages() {
        const result = []; let open = false;
        const only = (text) => { const marks = nsmapMarks(text); return marks.length === 1 && text === mark(marks[0]) ? marks[0] : ''; }; // 조각 전체가 문구 하나일 때만 고칠 수 있다.
        tokenizeNsmapScenario(this.#document.scenario).forEach((token, index) => { // 조각을 앞에서부터 모아 메시지와 줄로 묶는다.
            if (token.kind === NsmapPiece.Section) { const key = nsmapSectionKey(token.sections); open = !NOT_MESSAGE.has(key); if (open) result.push({ sections: token.sections, key, items: [], first: index, last: index + 1 }); return; }
            if (!open) return; const message = result.at(-1); message.last = index + 1;
            if (token.kind === NsmapPiece.Body) message.items.push({ command: '', id: only(token.text), argument: '', first: index, last: index + 1 });
            else if (token.kind === NsmapPiece.Command) message.items.push({ command: token.name, id: '', argument: '', first: index, last: index + 1 });
            else if (token.kind === NsmapPiece.Label) Object.assign(message.items.at(-1), { id: only(token.text), last: index + 1 });
            else if (token.kind === NsmapPiece.Tail) Object.assign(message.items.at(-1), { argument: token.text.replace(/^[ \t,]+|[ \t]+$/gu, ''), last: index + 1 }); // 앞의 쉼표와 뒤의 공백은 보이지 않게 한다.
        });
        return result;
    }
    // 번호로 메시지를 찾는다. 없는 번호는 RangeError다.
    #message(index) { const message = this.messages()[index]; if (!message) throw new RangeError('메시지 번호 범위'); return message; }
    // 본문과 버튼 하나가 있는 메시지를 [END] 앞에 더하고 그 번호를 준다. 같은 조건이 있으면 거부한다.
    addMessage(sections, language, body, label, command, argument) {
        if (!sections.length) throw new TypeError('메시지 조건이 비었습니다');
        for (const name of sections) if (!name || /[[\]{}\r\n$]/u.test(name) || encodeOriginalText(name).length > 60) throw new TypeError('메시지 이름에 쓸 수 없는 문자가 있습니다'); // 원본 구역 이름은 1252 글자만 읽는다.
        const key = nsmapSectionKey(sections); if (NOT_MESSAGE.has(key)) throw new TypeError('설정 구역 이름은 쓸 수 없습니다');
        if (this.messages().some((message) => message.key === key)) throw new TypeError('같은 조건의 메시지가 이미 있습니다'); // 원본은 같은 이름 가운데 첫 구역만 쓴다.
        checkArgument(command); checkArgument(argument); checkLabel(label);
        const slug = nsmapSectionSlug(sections), text = this.#newId(slug + '.body'), button = this.#newId(slug + '.button'), tokens = tokenizeNsmapScenario(this.#document.scenario), end = tokens.findIndex((token) => token.kind === NsmapPiece.Section && nsmapSectionKey(token.sections) === '[end]'), at = end < 0 ? tokens.length : end; // [END] 뒤는 원본이 읽지 않는 자리로 쓴다.
        const next = cloneNsmapDocument(this.#document); let before = join(tokens, 0, at); if (before && !before.endsWith('\n')) before += '\n';
        next.scenario = before + sections.map((name) => '[' + name + ']').join('') + '\n' + mark(text) + '\n$Button=' + mark(button) + ',' + command + ',' + argument + '\n\n' + join(tokens, at);
        this.#addText(next, text, language, body); this.#addText(next, button, language, label); this.#commit(next, [text, button]); return this.messages().findIndex((message) => message.key === key);
    }
    // 메시지와 모든 언어의 문구를 지운다. 첫 브리핑 [A.]는 거부한다.
    removeMessage(message) {
        const target = this.#message(message); if (target.key === '[a.]') throw new TypeError('첫 브리핑은 지울 수 없습니다');
        const tokens = tokenizeNsmapScenario(this.#document.scenario), next = cloneNsmapDocument(this.#document); next.scenario = join(tokens, 0, target.first) + join(tokens, target.last); this.#commit(next);
    }
    // 본문이 없는 메시지의 구역 머리 바로 다음 줄에 본문을 더한다.
    addBody(message, language, text) {
        const target = this.#message(message); if (target.items.some((item) => !item.command)) throw new TypeError('본문이 이미 있습니다');
        const tokens = tokenizeNsmapScenario(this.#document.scenario), id = this.#newId(nsmapSectionSlug(target.sections) + '.body'), next = cloneNsmapDocument(this.#document); let head = join(tokens, 0, target.first + 1); if (!head.endsWith('\n')) head += '\n';
        next.scenario = head + mark(id) + '\n' + join(tokens, target.first + 1); this.#addText(next, id, language, text); this.#commit(next, [id]);
    }
    // 메시지의 마지막 내용 다음 줄에 버튼을 더하고, 뒤의 빈 줄은 그대로 둔다.
    addButton(message, language, label, command, argument) {
        checkArgument(command); checkArgument(argument); checkLabel(label);
        const target = this.#message(message), tokens = tokenizeNsmapScenario(this.#document.scenario), id = this.#newId(nsmapSectionSlug(target.sections) + '.button'), next = cloneNsmapDocument(this.#document);
        const content = join(tokens, target.first, target.last), rest = /[ \t\n]*$/u.exec(content)[0]; // 내용 뒤의 빈 줄이다.
        next.scenario = join(tokens, 0, target.first) + content.slice(0, content.length - rest.length) + '\n$Button=' + mark(id) + ',' + command + ',' + argument + (rest || '\n') + join(tokens, target.last); this.#addText(next, id, language, label); this.#commit(next, [id]);
    }
    // 본문이나 명령 한 줄과 그 문구를 지운다. 줄이 비게 되면 그 줄바꿈도 함께 지운다.
    removeItem(message, item) {
        const target = this.#message(message).items[item]; if (!target) throw new RangeError('메시지 줄 번호 범위');
        const tokens = tokenizeNsmapScenario(this.#document.scenario), before = join(tokens, 0, target.first); let after = join(tokens, target.last); if (/(?:^|\n)[ \t]*$/u.test(before) && after.startsWith('\n')) after = after.slice(1); // 앞이 줄의 시작이고 뒤가 바로 줄 끝일 때만이다.
        const next = cloneNsmapDocument(this.#document); next.scenario = before + after; this.#commit(next);
    }
}
