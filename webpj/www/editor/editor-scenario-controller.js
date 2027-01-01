// 시나리오 편집 화면의 페이지와 입력을 nsmap 편집 모델과 맵 저장소에 연결한다. 화면 부품은 다루지 않는다.
// 사용: const screen = new EditorScenarioController(store, context, language); screen.page(0)의 행을 메뉴로 보이고, 행이 보낸 명령에 따라 edit·apply·act·inherit·save를 부른다.
// cpppj EditorScenarioController와 같은 페이지 번호·행·저장 결과를 쓴다. (2026-12-31 EL-NSMAP-3: 언어별 `.english` 파일 대신 nsmap을 고치도록 다시 만들었다)
import { displayTextCodec } from '../assets/display-text.js';
import { EditorScenarioModel, SCENARIO_ORDINARY_KEYS } from './editor-scenario-model.js';
import { scenarioLanguageName, scenarioPhrase } from './editor-scenario-text.js';
import { expandNsmap, NSMAP_LABEL_BYTES, NSMAP_LANGUAGES, nsmapSectionKey } from './nsmap-document.js';
import { NsmapEdit, plainName } from './nsmap-edit.js';
import { ScenarioDocument } from './scenario-document.js';

// 원문 일반 명령과 겹치지 않는 Scenario 확장 명령이다. Action은 마지막으로 만든 페이지의 동작 하나를 실행한다.
export const EditorScenarioCommand = Object.freeze({ Open: 0x0300e100, Page: 0x0300e101, Edit: 0x0300e102, Save: 0x0300e103, Discard: 0x0300e104, Inherit: 0x0300e105, Action: 0x0300e106 });
// 메뉴 관문은 확장 명령 범위만 허용하고 인접 원문 명령을 통과시키지 않는다.
export function isEditorScenarioCommand(code) { return Number.isInteger(code) && code >= EditorScenarioCommand.Open && code <= EditorScenarioCommand.Action; }
// apply가 지금 페이지를 다시 보이라고 알리는 값이다.
export const SCENARIO_STAY = 0xffffffff;
// 메시지 화면의 페이지 종류다. 아래 24비트에 번호를 둔다. 목록, 메시지, 본문이나 버튼 한 줄, 새 메시지의 조건, 새 버튼의 동작 순서다.
export const ScenarioPage = Object.freeze({ List: 0x1000000, Message: 0x2000000, Item: 0x3000000, Condition: 0x4000000, Button: 0x5000000 });

const AI_FIELDS = Object.freeze(['Name', 'StartMoney', 'Tech', 'Off', 'Color', 'AllyList', 'Enemy', 'NoTemple', 'Ability', 'BridgeDrawRate', 'StuffRefreshRate', 'TimeBetweenMoves', 'GeyserAttachments', 'MaxInHand', 'Collectors']); // 고정 AI 필드 ID의 순서다. owner*32+index를 바꾸지 않는다.
const INPUTS = 0x100000; // 마지막 페이지가 만든 입력의 첫 필드 ID다.
const ROWS = 20; // 목록 한 화면의 행 수다. 앞뒤 이동과 추가 행을 더해도 메뉴의 40행 안에 든다.
const TEXT_BYTES = 8000; // 본문 입력 창의 전체 바이트 상한이다. 원본의 긴 브리핑도 고칠 수 있게 메시지 본문 버퍼보다 조금 작게 둔다.
const LINE_BYTES = 1000; // 입력 창이 한 줄에 그릴 수 있는 바이트 상한이다.
const AI_EVENTS = Object.freeze([['priestdead', 'PriestDead'], ['priestcaptured', 'PriestCaptured'], ['templehalfdead', 'TempleHalf'], ['templedead', 'TempleDead']]); // AI마다 있는 네 조건의 구역 이름 끝부분과 문구 이름이다.

// 고정 필드 ID를 원문 저장 키로 바꾼다. 페이지가 바뀌어도 같은 ID는 같은 키를 가리킨다.
function key(field) {
    if (field < SCENARIO_ORDINARY_KEYS.length) return SCENARIO_ORDINARY_KEYS[field];
    if (field >= 0x200 && field < 0x200 + AI_FIELDS.length) return 'ai' + AI_FIELDS[field - 0x200];
    const owner = Math.floor(field / 32), index = field % 32; if (owner >= 1 && owner <= 8 && index < AI_FIELDS.length) return 'ai' + owner + AI_FIELDS[index];
    throw new RangeError('시나리오 UI 필드 ID 범위');
}
// 표시 문자 limit개에서만 자른다. 표시할 수 없는 글자가 있어도 패널 전체를 잃지 않게 물음표로 준다.
function preview(text, limit = 24) {
    try {
        const bytes = displayTextCodec.encode(text); let end = 0, count = 0;
        while (end < bytes.length && count < limit) { // 유효한 원문 확장4BYTE만 한 문자로 소비한다.
            const extended = bytes[end] === 31 && end + 3 < bytes.length && displayTextCodec.decode(bytes.subarray(end, end + 4)).length === 1; end += extended ? 4 : 1; count++;
        }
        return displayTextCodec.decode(bytes.subarray(0, end)) + (end < bytes.length ? '...' : '');
    } catch (error) { if (!(error instanceof RangeError)) throw error; return '?'; }
}
// 사용자 글자의 서식 제어 문자를 메뉴 표시로 읽지 않게 한 줄 평문으로 만든다.
function safe(value) { return value.replace(/[~\r\n]/gu, ' '); }
// 본문에서 <태그>와 ~[그림] 표시를 빼고 앞부분만 보인다.
function plain(text, limit) { return preview(safe(text.replace(/~\[[^\]]*\]/gu, '').replace(/<[^>]*(?:>|$)/gu, ' ')).replace(/^ +/u, ''), limit); }
// 입력 창에 넣을 수 있는 크기인지 본다. 넘으면 RangeError다.
function checkSize(text, maximum) { const bytes = displayTextCodec.encode(text); let column = 0; if (bytes.length >= maximum) throw new RangeError('시나리오 입력 BYTE 상한 초과'); for (const byte of bytes) { if (byte === 10) column = 0; else if (++column > LINE_BYTES) throw new RangeError('한 줄은1000BYTE 이하여야 합니다'); } } // 줄바꿈마다 한 줄의 길이를 다시 센다.
// 설정 하나에 쓸 수 있는 표시 바이트 수다. AI 이름은 원본 저장 자리, 나머지는 원본 임시 버퍼의 크기다.
function settingLimit(name) { return name.endsWith('Name') ? 30 : name === 'title' ? 240 : 512; }
// 메뉴 한 행의 표시와 명령이다. 명령이 0이면 안내만 하는 행이다.
function row(label, command = 0, parameter = 0, enabled = command !== 0) { return { label, command, parameter, enabled }; }

// 저장소에 열어 둔 맵의 문서를 복사해 고친다. 생성과 페이지 조회는 파일을 바꾸지 않는다.
export class EditorScenarioController {
    // 맵 저장소, 현재 게임 설정 문맥, 처음 연 맵의 이름이다.
    #store; #context; #map;
    // 화면 문구의 언어와 지금 편집하는 언어다.
    #screen; #language;
    // 저장 전의 문서와, 편집 언어로 푼 대본이다. 뒤의 것은 값 표시와 입력 검사에만 쓴다.
    #edit; #model;
    // 마지막 페이지의 동작과 입력이다. 입력은 { request, reason, accept(value) }이고 reason은 거부했을 때 보일 문구 이름이다.
    #actions = []; #inputs = [];
    // language는 지금 게임 언어이며 화면 문구와 처음 편집할 언어로 쓴다.
    constructor(store, context = {}, language = 'english') {
        this.#store = store; this.#map = store.name; this.#screen = language; this.#language = language; this.#context = { localOwner: 1, startingSp: 2500, stuffRefreshRate: 3, ...context }; this.#edit = new NsmapEdit(store.document); this.#refresh();
    }
    // 화면 언어의 문구다. value가 있으면 {0} 자리에 넣는다.
    #say(name, value = null) { return scenarioPhrase(name, this.#screen, value === null ? null : String(value)); }
    // 고친 문서를 편집 언어로 풀어 설정 화면의 값을 다시 만든다.
    #refresh() { this.#model = new EditorScenarioModel(ScenarioDocument.fromUtf8(expandNsmap(this.#edit.document, this.#language)), this.#context); }
    // 누르면 action을 실행하는 행이다. action은 이어서 보일 페이지를 준다.
    #actionRow(label, action, enabled = true) { this.#actions.push(action); return row(label, EditorScenarioCommand.Action, this.#actions.length - 1, enabled); }
    // 누르면 입력 창을 여는 행이다.
    #inputRow(label, input) { this.#inputs.push(input); return row(label, EditorScenarioCommand.Edit, INPUTS + this.#inputs.length - 1); }
    // 문서를 고치고 page를 이어서 보인다.
    #change(change, page) { change(); this.#refresh(); return page; }

    // 0 첫 화면, 1 플레이어 시작, 2 제목과 규칙, 4 언어, 10 AI 공통, 11~18 AI별, 그 밖은 ScenarioPage의 메시지 화면이다. 한 페이지는 40행을 넘지 않으며, 새 페이지를 만들면 앞 페이지의 동작과 입력은 버린다.
    page(page, hasPriest = null) {
        const commands = EditorScenarioCommand, kind = page - page % 0x1000000, number = page % 0x1000000; let rows = [], back = 0; this.#actions = []; this.#inputs = [];
        if (page === 0) return this.#home(hasPriest);
        if (page === 1 || page === 2) {
            SCENARIO_ORDINARY_KEYS.forEach((name, field) => { // 로컬 SP/기술3개와 일반9개는 같은 고정 ID를 나눠 보여 준다. 실효값은 보기이고 입력 초기값은 원시 값을 쓴다.
                if ((page === 1) !== [4, 5, 6].includes(field)) return; const view = this.#model.field(name); rows.push(row(name + ' = ' + safe(preview(view.effective)) + (view.dynamic ? ' [' + this.#say('Expression') + ']' : ''), commands.Edit, field));
            });
        } else if (page === 4) rows = this.#languages();
        else if (page === 10) rows = [...AI_FIELDS.map((name, index) => row('ai' + name + ' = ' + safe(preview(this.#model.field('ai' + name).effective)), commands.Edit, 0x200 + index)), row(this.#say('CommonFirst'))]; // 가산 공통 관계는 공통 페이지에서 명시 편집할 수 있다.
        else if (page >= 11 && page <= 18) {
            const owner = page - 10, view = this.#model.ai(owner);
            rows = AI_FIELDS.map((name, index) => { const field = view.fields.get(name); return row(name + ' = ' + safe(preview(field.effective)) + (!field.raw ? ' [' + this.#say('Inherited') + ']' : ''), commands.Edit, owner * 32 + index); }); // 표시값과 상속 표시는 구별하며 관계를 자동 대칭화하지 않는다.
            rows.push(row(this.#say('AllyHelp')), row(this.#say('KeyHelp')));
        } else if (kind === ScenarioPage.List) rows = this.#messageList(number);
        else if (kind === ScenarioPage.Message) { const message = number >> 8; rows = this.#messagePage(message, number & 255); back = ScenarioPage.List + message - message % ROWS; }
        else if (kind === ScenarioPage.Item) { const item = number & 255; rows = this.#itemPage(number >> 8, item); back = ScenarioPage.Message + number - item % ROWS; }
        else if (kind === ScenarioPage.Condition) { rows = this.#conditionPage(number); back = number ? ScenarioPage.Condition : ScenarioPage.List; }
        else if (kind === ScenarioPage.Button) { rows = this.#buttonPage(number); back = ScenarioPage.Message + number * 256; }
        else throw new RangeError('시나리오 페이지 범위');
        rows.push(row(this.#say('Back'), commands.Page, back)); return rows;
    }
    // 첫 화면이다. 기존 맵을 처음 저장하면 새 파일이 생긴다는 것도 알린다.
    #home(hasPriest) {
        const commands = EditorScenarioCommand, rows = [row(this.#say('PlayerStart'), commands.Page, 1), row(this.#say('General'), commands.Page, 2), row(this.#say('Messages'), commands.Page, ScenarioPage.List), row(this.#say('Languages') + ' (' + scenarioLanguageName(this.#language) + ')', commands.Page, 4),
            row(this.#say(this.#store.stored ? 'File' : 'NotSaved', safe(this.#map) + '.nsmap')), row(this.#say('AiCommon'), commands.Page, 10)];
        for (let owner = 1; owner <= 8; owner++) { const local = owner === this.#context.localOwner; rows.push(row(this.#say(local ? 'LocalPlayer' : hasPriest?.(owner) ? 'PriestPlaced' : 'PriestNeeded', owner), commands.Page, 10 + owner, !local)); } // 일반 Test Battle은 로컬 owner의 AI를 만들지 않아 그 행을 막는다.
        rows.push(row(this.#say(this.dirty() ? 'SaveChanges' : 'Save'), commands.Save), row(this.#say('Discard'), commands.Discard)); return rows;
    }
    // 언어 화면이다. 편집 언어를 고르고, 기본 언어를 바꾸거나 한 언어의 번역을 지운다. 여섯 언어는 문구가 없어도 고를 수 있다.
    #languages() {
        const document = this.#edit.document, base = document.defaultLanguage, language = this.#language, rows = [row(this.#say('EditingLanguage', scenarioLanguageName(language))), row(this.#say('DefaultLanguage', scenarioLanguageName(base)))];
        for (const name of NSMAP_LANGUAGES) { // 첫 문구를 쓰면 파일에 그 언어가 생긴다.
            const missing = this.#edit.missing(name), note = name === base ? this.#say('Default') : missing ? this.#say('Untranslated', missing) : '';
            rows.push(this.#actionRow(this.#say('EditLanguage', scenarioLanguageName(name)) + (note ? ' (' + note + ')' : ''), () => this.#change(() => { this.#language = name; }, 4)));
        }
        if (language === base) return rows; // 아래 두 동작은 기본 언어에는 뜻이 없다.
        rows.push(this.#actionRow(this.#say('MakeDefault', scenarioLanguageName(language)), () => this.#change(() => this.#edit.setDefaultLanguage(language), 4)));
        if (document.texts.has(language)) rows.push(this.#actionRow(this.#say('RemoveLanguage', scenarioLanguageName(language)), () => this.#change(() => this.#edit.removeLanguage(language), 4))); return rows;
    }
    // 메시지 조건의 표시다. 원본 맵이 자주 쓰는 조건은 뜻으로, 나머지는 대본의 이름 그대로 보인다.
    #condition(message) {
        const name = message.key, raw = message.sections.map((section) => '[' + section + ']').join(''), named = (label) => label + ' ' + raw, has = (...names) => names.some((item) => name.includes(item));
        if (name === '[a.]') return named(this.#say('Briefing')); if (name.startsWith('[@') && message.sections.length === 1) return this.#say('After', name.slice(2, -1));
        const ai = /^\[ai([1-8])(\w+)\]$/u.exec(name), event = ai && AI_EVENTS.find(([suffix]) => suffix === ai[2]); if (event) return named(this.#say(event[1], ai[1])); // 구역 이름이 하나일 때만 맞는다.
        if (has('[badteamdead]', '[succeeded]')) return named(this.#say('Victory')); return has('[goodteamdead]', '[failed]') ? named(this.#say('Defeat')) : raw;
    }
    // 본문이나 버튼 한 줄의 표시다. 번역이 없으면 표시를 붙이고, 고칠 문구가 없는 명령은 이름과 인자를 보인다.
    #itemLabel(item) {
        if (!item.id) return safe(item.command + (item.argument ? ' ' + item.argument : '')); const text = this.#edit.text(item.id, this.#language);
        return (item.command ? this.#say('Button', safe(preview(text))) + ' [' + safe(item.argument) + ']' : this.#say('Body', plain(text, 32))) + (this.#edit.own(item.id, this.#language) === null ? ' (' + this.#say('Untranslated', 1) + ')' : '');
    }
    // 메시지 목록이다. 본문의 앞부분을 함께 보여 같은 조건 이름이 많아도 구별되게 한다.
    #messageList(start) {
        const messages = this.#edit.messages(), first = start < messages.length ? start : 0, commands = EditorScenarioCommand, rows = []; if (first) rows.push(row(this.#say('Previous'), commands.Page, ScenarioPage.List + Math.max(0, first - ROWS)));
        messages.slice(first, first + ROWS).forEach((message, index) => { // 한 화면에 보일 메시지만 만든다.
            const missing = message.items.filter((item) => item.id && this.#edit.own(item.id, this.#language) === null).length, item = message.items.find((entry) => !entry.command && entry.id && plain(this.#edit.text(entry.id, this.#language), 20)), body = item ? plain(this.#edit.text(item.id, this.#language), 20) : ''; // 번역이 빠진 문구 수와 첫 본문이다.
            rows.push(row(safe(this.#condition(message)) + ': ' + (body || this.#say('Empty')) + (missing ? ' (' + this.#say('Untranslated', missing) + ')' : ''), commands.Page, ScenarioPage.Message + (first + index) * 256));
        });
        if (first + ROWS < messages.length) rows.push(row(this.#say('Next'), commands.Page, ScenarioPage.List + first + ROWS)); rows.push(row(this.#say('AddMessage'), commands.Page, ScenarioPage.Condition)); return rows;
    }
    // 메시지 하나의 본문과 버튼을 대본의 순서대로 보인다. 번호가 한 바이트에 드는 줄까지 고칠 수 있다.
    #messagePage(message, start) {
        const target = this.#message(message), commands = EditorScenarioCommand, page = ScenarioPage.Message + message * 256, first = start < target.items.length ? start : 0, count = Math.min(target.items.length, 256), rows = [row(safe(this.#condition(target)))];
        if (first) rows.push(row(this.#say('Previous'), commands.Page, page + Math.max(0, first - ROWS)));
        for (let index = first; index < Math.min(first + ROWS, count); index++) rows.push(row(this.#itemLabel(target.items[index]), commands.Page, ScenarioPage.Item + message * 256 + index)); // 한 화면에 보일 줄만 만든다.
        if (first + ROWS < count) rows.push(row(this.#say('Next'), commands.Page, page + first + ROWS));
        if (target.items.every((item) => item.command)) rows.push(this.#actionRow(this.#say('AddBody'), () => this.#change(() => this.#edit.addBody(message, this.#language, scenarioPhrase('NewBody', this.#language)), page)));
        rows.push(row(this.#say('AddButton'), commands.Page, ScenarioPage.Button + message));
        if (target.key !== '[a.]') rows.push(this.#actionRow(this.#say('RemoveAll'), () => this.#change(() => this.#edit.removeMessage(message), ScenarioPage.List + message - message % ROWS))); return rows;
    }
    // 번호로 메시지를 찾는다. 없는 번호는 RangeError다.
    #message(index) { const message = this.#edit.messages()[index]; if (!message) throw new RangeError('시나리오 메시지 번호 범위'); return message; }
    // 본문이나 버튼 하나의 편집·번역 지우기·삭제다. 다른 언어를 편집할 때는 기본 문구를 함께 보여 준다.
    #itemPage(message, index) {
        const item = this.#message(message).items[index]; if (!item) throw new RangeError('시나리오 메시지 줄 번호 범위');
        const page = ScenarioPage.Item + message * 256 + index, base = this.#edit.document.defaultLanguage, language = this.#language, rows = [row(this.#itemLabel(item))], id = item.id;
        if (id) {
            rows.push(this.#inputRow(this.#say('EditText') + ' (' + scenarioLanguageName(language) + ')', { reason: 'Rejected', accept: (value) => this.#change(() => this.#edit.setText(id, language, value), page),
                request: { key: id, title: this.#say('EditText') + ': ' + scenarioLanguageName(language), initial: this.#edit.text(id, language), maximum: item.command ? NSMAP_LABEL_BYTES : TEXT_BYTES, multiline: !item.command } }));
            if (language !== base) {
                rows.push(row(this.#say('BaseText', scenarioLanguageName(base)))); const lines = this.#edit.text(id, base).replace(/\n$/u, ''); for (const line of lines ? lines.split('\n').slice(0, 8) : []) rows.push(row('  ' + safe(preview(line, 56)))); // 앞의 여덟 줄이면 무엇을 번역하는지 알 수 있다.
                if (this.#edit.own(id, language) !== null) rows.push(this.#actionRow(this.#say('ClearTranslation'), () => this.#change(() => this.#edit.setText(id, language, ''), page)));
            }
        }
        rows.push(this.#actionRow(this.#say('RemoveAll'), () => this.#change(() => this.#edit.removeItem(message, index), ScenarioPage.Message + message * 256))); return rows;
    }
    // 새 메시지의 조건을 고른다. 원본 맵이 가장 많이 쓰는 조건만 보이고 이미 있는 조건은 고를 수 없다. owner가 있으면 그 AI의 네 조건이다.
    #conditionPage(owner) {
        const used = new Set(this.#edit.messages().map((message) => message.key)), rows = [], add = (label, sections) => rows.push(this.#actionRow(label, () => this.#createMessage(sections), !used.has(nsmapSectionKey(sections)))); // 같은 조건이 있으면 눌리지 않는 행으로 보인다.
        if (owner) { const name = 'Ai' + owner; add(this.#say('PriestDead', owner), [name + 'PriestDead']); add(this.#say('PriestCaptured', owner), [name + 'PriestCaptured']); add(this.#say('TempleHalf', owner), [name + 'TempleHalfDead']); add(this.#say('TempleDead', owner), [name + 'TempleDead']); return rows; }
        add(this.#say('Victory'), ['Succeeded', 'BadTeamDead']); add(this.#say('Defeat'), ['Failed', 'GoodTeamDead']);
        rows.push(this.#inputRow(this.#say('Seconds'), { reason: 'Invalid', request: { key: '@', title: this.#say('Seconds'), initial: '60', maximum: 8, multiline: false }, accept: (value) => { if (!/^\d+$/u.test(value) || !Number(value)) throw new TypeError('초는 1 이상의 정수여야 합니다'); return this.#createMessage(['@' + Number(value)]); } }));
        rows.push(this.#inputRow(this.#say('Named'), { reason: 'Invalid', request: { key: 'name', title: this.#say('MessageName'), initial: '', maximum: 40, multiline: false }, accept: (value) => { if (!/^\w+$/u.test(value)) throw new TypeError('메시지 이름은 영문과 숫자만 씁니다'); return this.#createMessage([value]); } }));
        for (let player = 2; player <= 8; player++) if (player !== this.#context.localOwner) rows.push(row('AI ' + player + '...', EditorScenarioCommand.Page, ScenarioPage.Condition + player)); // AI마다 네 조건이 있어 다음 화면에서 고른다.
        return rows;
    }
    // 새 버튼의 동작을 고른다. 인자가 필요하면 먼저 입력받는다. 원본처럼 승리 메시지에서 나갈 때만 MissionAbort에 1을 쓴다.
    #buttonPage(message) {
        const messages = this.#edit.messages(), target = this.#message(message), victory = /\[(?:badteamdead|succeeded)\]/u.test(target.key), rows = [
            this.#actionRow(this.#say('Continue'), () => this.#createButton(message, 'Continue', 'DoNothing', '0')), this.#actionRow(this.#say('Knowledge'), () => this.#createButton(message, 'Knowledge', 'ShowTechnology', '55')), this.#actionRow(this.#say('Leave'), () => this.#createButton(message, 'Leave', 'MissionAbort', victory ? '1' : '0')),
            this.#inputRow(this.#say('NextMission'), { reason: 'Invalid', request: { key: 'MissionBegin', title: this.#say('MissionName'), initial: '', maximum: 64, multiline: false }, accept: (value) => this.#createButton(message, 'NextMission', 'MissionBegin', value) }), row(this.#say('OpenMessage') + ':')];
        messages.filter((item, index) => index !== message && item.sections.length === 1 && !/[ @$,]/u.test(item.sections[0])).slice(0, ROWS).forEach((item) => rows.push(this.#actionRow('  ' + safe(this.#condition(item)), () => this.#createButton(message, 'Continue', 'Tell', item.sections[0])))); return rows; // 이름 하나로 부를 수 있는 다른 메시지만 고를 수 있다.
    }
    // 기본 본문과 버튼으로 메시지를 만들고 그 화면을 준다. 승리와 패배는 미션을 나가는 버튼, 나머지는 창을 닫는 버튼으로 시작한다.
    #createMessage(sections) {
        const name = nsmapSectionKey(sections), victory = name === '[succeeded][badteamdead]', end = victory || name === '[failed][goodteamdead]', language = this.#language;
        const index = this.#edit.addMessage(sections, language, end ? '<h2>' + scenarioPhrase(victory ? 'Victory' : 'Defeat', language) + '</h2>' : scenarioPhrase('NewBody', language), scenarioPhrase(end ? 'Leave' : 'Continue', language), end ? 'MissionAbort' : 'DoNothing', victory ? '1' : '0'); this.#refresh(); return ScenarioPage.Message + index * 256;
    }
    // 기본 문구로 버튼을 만들고 메시지 화면을 준다.
    #createButton(message, label, command, argument) { return this.#change(() => this.#edit.addButton(message, this.#language, scenarioPhrase(label, this.#language), command, argument), ScenarioPage.Message + message * 256); }

    // 입력 창에 보일 { key, title, initial, maximum, multiline }이다. 고정 ID는 설정의 원문 값을, 나머지는 마지막 페이지가 만든 입력을 준다. 창에 다 들어가지 않는 값은 자르지 않고 거부한다.
    edit(field) {
        if (field >= INPUTS) { const input = this.#inputs[field - INPUTS]; if (!input) throw new RangeError('시나리오 입력 번호 범위'); this.#guard('Rejected', () => checkSize(input.request.initial, input.request.maximum)); return { ...input.request }; }
        const name = key(field), result = { key: name, title: name + (name.startsWith('ai') ? ' / ' + this.#say('EmptyInherits') : ''), initial: this.#model.document().raw(name) ?? '', maximum: settingLimit(name), multiline: false };
        this.#guard('Invalid', () => checkSize(result.initial, result.maximum)); return result;
    }
    // 확정한 글자를 검사해 반영하고 이어서 보일 페이지를 준다. 고정 ID는 SCENARIO_STAY를 준다. 그대로 확인한 값은 원문을 유지한다.
    apply(field, value) {
        const request = this.edit(field), input = field >= INPUTS ? this.#inputs[field - INPUTS] : null;
        return this.#guard(input?.reason ?? 'Invalid', () => { checkSize(value, request.maximum); return input ? input.accept(value) : this.#set(request.key, value, request.initial); });
    }
    // 설정 하나를 검사해 바꾼다. 기술·색·숫자 같은 값의 검사는 기존 모델이 맡으며, 원래 값과 같으면 원문을 유지한다.
    #set(name, value, initial) { if (value === initial) return SCENARIO_STAY; new EditorScenarioModel(this.#model.document(), this.#context).set(name, value); return this.#change(() => this.#edit.setSetting(name, value, this.#language), SCENARIO_STAY); }

    // 아래는 웹 창(scenario-panel.js)이 쓰는 입구다. 페이지와 행 없이 같은 모델·검사·저장을 쓴다. (2027-01-01 WB04-E3095, WB-PANEL-3)
    // 로컬 플레이어의 번호다.
    get localOwner() { return this.#context.localOwner; }
    // 고칠 언어를 바꾼다. 여섯 언어는 문구가 없어도 고를 수 있다.
    set language(name) { if (!NSMAP_LANGUAGES.includes(name)) throw new RangeError('시나리오 편집 언어'); this.#language = name; this.#refresh(); }
    // 저장소에 파일이 있는지다.
    get stored() { return this.#store.stored; }
    // 설정 하나의 값이다: { raw, effective, dynamic, origin }. raw가 null이면 대본에 없다.
    setting(name) { return this.#model.field(name); }
    // AI 한 명의 실제 적용 값과 출처다.
    ai(owner) { return this.#model.ai(owner); }
    // 이름으로 설정을 바꾼다. 입력 창과 같은 크기·내용 검사를 거치고, 거부하면 화면 언어의 이유를 던진다.
    setSetting(name, value) { const { raw } = this.#model.field(name); if (/^(?:title|ai\d?Name)$/u.test(name) && raw !== null && plainName(raw) === value) return; this.#guard('Invalid', () => { checkSize(value, settingLimit(name)); this.#set(name, value, raw ?? ''); }); }
    // 메시지 편집 모델이다. 읽을 때만 쓰고 고칠 때는 아래 change를 쓴다.
    get edits() { return this.#edit; }
    // 메시지나 문구를 고친다. run은 NsmapEdit를 받는다. 거부하면 화면 언어의 이유를 던지고 문서는 그대로다.
    change(run, reason = 'Rejected') { return this.#guard(reason, () => { const result = run(this.#edit); this.#refresh(); return result; }); }
    // 문구 하나를 바꾼다. 본문과 버튼의 크기 제한은 입력 창과 같다.
    setText(id, language, value, label) { this.change((edit) => { checkSize(value, label ? NSMAP_LABEL_BYTES : TEXT_BYTES); edit.setText(id, language, value); }); }
    // 메시지 조건을 읽을 수 있는 말로 바꾼다.
    conditionLabel(message) { return this.#condition(message); }
    // 기본 본문과 버튼이 있는 메시지를 만들고 그 번호를 준다.
    addMessage(sections) { return this.change(() => this.#createMessage(sections) % ScenarioPage.Message / 256, 'Invalid'); }
    // 기본 문구의 버튼을 만든다. kind는 Continue·Knowledge·Leave·NextMission·OpenMessage이고 argument는 뒤의 둘에만 쓴다.
    addButton(message, kind, argument = '') {
        const victory = /\[(?:badteamdead|succeeded)\]/u.test(this.#message(message).key), [label, command, value] = { Continue: ['Continue', 'DoNothing', '0'], Knowledge: ['Knowledge', 'ShowTechnology', '55'], Leave: ['Leave', 'MissionAbort', victory ? '1' : '0'], NextMission: ['NextMission', 'MissionBegin', argument], OpenMessage: ['Continue', 'Tell', argument] }[kind];
        this.change(() => this.#createButton(message, label, command, value), 'Invalid');
    }
    // 편집 언어로 푼 메시지 하나의 본문과 버튼이다. 미리보기가 게임의 안내 창 해석기에 그대로 넘긴다.
    body(message) { const { sections } = this.#message(message); return ScenarioDocument.fromUtf8(expandNsmap(this.#edit.document, this.#language)).section(sections[0]) ?? ''; }
    // 입력을 거부한 이유를 화면 언어의 문구로 바꾼다. 원래 오류는 cause로 남긴다.
    #guard(reason, action) { try { return action(); } catch (error) { if (!(error instanceof RangeError || error instanceof TypeError)) throw error; throw new Error(this.#say(/상한|이하여야|너무 깁니다/u.test(error.message) ? 'TooLong' : reason), { cause: error }); } }
    // 마지막 페이지의 동작을 실행하고 이어서 보일 페이지를 준다.
    act(action) { const run = this.#actions[action]; if (!run) throw new RangeError('시나리오 동작 번호 범위'); return run(); }
    // AI 값을 비워 공통값을 따르게 한다. 공통의 가산 관계는 제거하지 않는다.
    inherit(field) { const name = key(field); if (!name.startsWith('ai')) throw new TypeError('AI override만 상속할 수 있습니다'); this.#change(() => this.#edit.setSetting(name, '', this.#language), SCENARIO_STAY); }
    // 지금 지도와 함께 저장한다. 저장이 끝난 뒤에만 바뀐 내용이 없는 상태가 된다.
    save() { this.#store.saveScenario(this.#edit.document); this.#edit = new NsmapEdit(this.#store.document); }
    // 저장하지 않은 변경이 있는지다.
    dirty() { return this.#edit.changed; }
    // 맵 전환 뒤 지연 콜백의 identity 검사에 사용하는 맵 이름이다.
    map() { return this.#map; }
    // 고치는 중인 문서다. 다른 이름으로 저장할 때 함께 넘긴다.
    get document() { return this.#edit.document; }
    // 지금 편집하는 언어다.
    get language() { return this.#language; }
}
