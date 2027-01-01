// 커스텀 맵의 시나리오를 고치는 웹 창이다. 기본·플레이어·유닛·인공지능·동맹·메시지·번역을 탭으로 나눠 보인다.
// 사용: new ScenarioPanel({ parent, language, controller, title, assets, translate, hasPriest(번호), preview(본문) → 캔버스 또는 null, onSave(), onClose({ cancelled }) }).
// 값의 해석·검사·저장은 EditorScenarioController가 맡는다. 이 창은 그 입구만 부르므로 같은 값을 넣으면 게임 안 화면과 같은 파일이 된다.
// 맵에서 온 글자는 글자로만 넣고 HTML로 해석하지 않는다. 미리보기만 게임의 안내 창 해석기가 그린다.
// (2027-01-01 WB04-E3095, WB-PANEL-3·4)
import { listUnits, unitBoard, unitRow, UnitPictures } from '../ui/unit-tiles.js';
import { WebPanel } from '../ui/web-panel.js';
import { EditorScenarioModel } from './editor-scenario-model.js';
import { scenarioLanguageName, scenarioPhrase } from './editor-scenario-text.js';
import { nsmapMarks, nsmapSectionKey, NSMAP_LANGUAGES } from './nsmap-document.js';
import { plainName } from './nsmap-edit.js';
import { abilityOn, hasTechnology, isAllowed, setAbility, setAllowed, setAlly, splitList, toggleTechnology } from './scenario-lists.js';
import { scenarioPanelPhrase } from './scenario-panel-text.js';

// 탭의 순서와 문구 이름이다. 메시지 탭의 이름은 게임 안 화면과 같다.
const TABS = Object.freeze(['General', 'PlayerTab', 'Units', 'AiTab', 'Allies', 'Messages', 'Translate']);
// 켜고 끄는 규칙의 설정 키다.
const RULES = Object.freeze(['moreGeysers', 'randGeysers', 'denySalvage', 'denyAscend', 'allowAnyCapture']);
// 인공지능 표의 줄이다: 설정 이름과 칸의 종류다.
const AI_ROWS = Object.freeze([['Name', 'text'], ['Color', 'color'], ['StartMoney', 'number'], ['Tech', 'tech'], ['Ability', 'ability'], ['Enemy', 'enemy'], ['Collectors', 'number'], ['GeyserAttachments', 'number'], ['MaxInHand', 'number'], ['TimeBetweenMoves', 'number'], ['BridgeDrawRate', 'number'], ['StuffRefreshRate', 'number'], ['Off', 'flag'], ['NoTemple', 'flag']]);
// 색 이름을 보일 때의 색이다.
const SWATCHES = Object.freeze({ blue: '#3d6fe0', red: '#d8402f', white: '#f2f2f2', green: '#3fa548', purple: '#9a4fd0', yellow: '#e8d23a', lightblue: '#7cc8f0', orange: '#ee8a2b' });
const MONEY_RANGE = 20000; // 시작 스톰 파워 눈금의 끝이다. 숫자 칸에는 더 큰 값도 쓸 수 있다.
const WAIT = 300; // 글자를 쓰다 멈춘 뒤 반영할 때까지의 밀리초다.
const FALSE_VALUE = /^[+-]?0*$/u; // 원본 정수 해석에서 꺼짐이 되는 값이다.

// 이 창만의 모양이다.
const STYLE = `
.nsp-tabs{display:flex;flex-wrap:wrap;align-items:center;gap:4px;padding:6px 12px;border-bottom:1px solid #8d7443;background:#0005}
.nsp-tabs [role=tablist]{display:flex;flex-wrap:wrap;gap:4px;flex:1 1 auto}
.nsp-tabs label{display:flex;align-items:center;gap:6px}
.nsp-page{display:flex;flex-direction:column;gap:12px}
.nsp-form{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(260px,100%),1fr));gap:10px 16px;align-items:start}
.nsp-form label{display:flex;flex-direction:column;gap:4px}
.nsp-form input,.nsp-form select{width:100%}
.nsp-text{display:flex;flex-direction:column;gap:4px;margin-top:12px}.nsp-text input{width:100%}
.nsp-item input,.nsp-item textarea{width:100%}
.nsp-switch{display:flex;align-items:center;justify-content:space-between;gap:10px}
.nsp-switch button{flex:none;min-width:64px}
.nsp-money input[type=number],.nsp-money input[type=text]{width:120px}.nsp-money input[type=range]{flex:1 1 160px;min-width:120px;accent-color:#e0b152}
.nsp-theme+.nsp-theme{margin-top:12px}.nsp-theme h3{margin:0 8px 4px 0}
.nsp-scroll{overflow:auto;border:1px solid #6f5d3a;background:#0d0a07a6;max-height:100%}
.nsp table{border-collapse:separate;border-spacing:0;width:100%}
.nsp th,.nsp td{padding:4px 5px;border-bottom:1px solid #57482c;border-right:1px solid #3d3320;text-align:left;font-weight:400;vertical-align:middle}
.nsp thead th{position:sticky;top:0;z-index:2;background:#2c241a;color:#ffe2a0}
.nsp tbody th{position:sticky;left:0;z-index:1;min-width:130px;max-width:180px;background:#241d15;color:#e9d7a8}
.nsp thead th:first-child{left:0;z-index:3}
.nsp-ai td>input,.nsp-ai td>select,.nsp-ai td>button{width:118px}
.nsp-ai td[data-shared=true]>select,.nsp-ai td[data-shared=true]>button{color:#a8987a;font-style:italic}
.nsp-dot{display:inline-block;width:10px;height:10px;margin-right:5px;border:1px solid #000;border-radius:50%;vertical-align:-1px}
.nsp-allies td{text-align:center}.nsp-allies td button{width:100%;min-width:38px;min-height:32px;padding:0}
.nsp-messages{display:grid;grid-template-columns:minmax(170px,230px) minmax(0,1fr) minmax(0,340px);gap:12px;align-items:start}
.nsp-list{display:flex;flex-direction:column;gap:4px;max-height:420px;overflow:auto}
.nsp-list button{flex:none;text-align:left}.nsp-list small{display:block;color:#cbbd9c;font-size:.92em;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.nsp-item{display:flex;flex-direction:column;gap:5px;padding:8px 0;border-top:1px solid #57482c}
.nsp-item:first-of-type{border-top:0}
.nsp-item code{color:#cbbd9c;overflow-wrap:anywhere}
.nsp-base{margin:0;padding:6px 8px;border-left:3px solid #8d7443;background:#0007;color:#d9caa5;white-space:pre-wrap;overflow-wrap:anywhere;max-height:150px;overflow:auto}
.nsp-preview{text-align:center}.nsp-preview canvas{max-width:100%;image-rendering:auto}
.nsp-translate{display:grid;grid-template-columns:minmax(0,1fr) minmax(0,1fr);gap:8px 12px}
.nsp-translate>h3{grid-column:1/-1;margin:8px 0 0}
.nsp-abilities{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(300px,100%),1fr));gap:6px 20px}
@media (max-width:940px){.nsp-messages{grid-template-columns:minmax(150px,200px) minmax(0,1fr)}.nsp-preview{grid-column:1/-1}}
@media (max-width:640px){.nsp-messages{grid-template-columns:minmax(0,1fr)}.nsp-list{max-height:170px}.nsp-translate{grid-template-columns:minmax(0,1fr)}.nsp-tabs{padding:4px 8px}.nsp-tabs button{padding:3px 7px}.nsp tbody th{min-width:92px;max-width:110px}}
`;

// 창 하나와 고치는 중인 화면 상태를 소유한다. 문서는 controller가 소유한다.
export class ScenarioPanel {
    // 바깥에서 받은 장치, 시나리오 제어기, 공통 창, 그림, 유닛 목록, 탭 줄과 본문 자리다.
    #options; #controller; #panel; #pictures; #units; #bar; #page; #save;
    // 지금 탭, 따로 연 AI의 지식·행동 편집({ owner, field }), 고른 메시지 번호, 번역 안 된 것만 볼지, 동맹을 양쪽 함께 바꿀지, 새 메시지·버튼에서 고른 값이다.
    #tab = 'General'; #detail = null; #message = 0; #missingOnly = false; #mutual = true; #newMessage = { kind: 'victory', value: '' }; #newButton = { kind: 'Continue', value: '' };
    // 아직 반영하지 않은 입력(칸 이름 → { node, commit, redraw })과, 거부돼 칸에 남은 글자(칸 이름 → { value, reason, tab })다.
    #pending = new Map(); #drafts = new Map(); #timer = 0; #previewTimer = 0;
    // 창을 띄우고 기본 탭을 보인다.
    constructor(options) {
        this.#options = options; this.#controller = options.controller;
        this.#panel = new WebPanel({ parent: options.parent, language: options.language, name: 'scenario', title: options.title, texture: options.texture ?? null, style: STYLE, onPress: options.onPress, dirty: () => this.dirty(), onClose: (result) => { const view = this.#view(); view?.clearTimeout(this.#timer); view?.clearTimeout(this.#previewTimer); options.onClose(result); } });
        this.#pictures = new UnitPictures(options.parent.ownerDocument, options.assets); this.#units = listUnits(options.assets);
        this.#bar = this.#panel.element('div', { class: 'nsp-tabs' }); this.#page = this.#panel.element('div', { class: 'nsp-page', role: 'tabpanel' }); this.#panel.body.before(this.#bar); this.#panel.body.append(this.#page);
        this.#save = this.#panel.button(this.#say('Save'), () => this.save(), { primary: true, data: { action: 'save' } }); this.#panel.footer.append(this.#save, this.#panel.button(this.#panel.say('Cancel'), () => { this.#flush(); this.#panel.requestClose(); }, { data: { action: 'cancel' } }));
        this.#message = Math.max(0, this.#controller.edits.messages().findIndex((message) => message.key === '[a.]')); // 첫 안내부터 보인다. 원본 맵은 그 앞에 빈 구역이 있을 수 있다.
        this.#render(); this.#panel.focusFirst(this.#bar.querySelector('[role=tab]'));
    }
    // 공통 창이다.
    get panel() { return this.#panel; }
    // 창이 속한 브라우저 창이다.
    #view() { return this.#options.parent.ownerDocument.defaultView; }
    // 이 창의 문구다.
    #say(name, values) { return scenarioPanelPhrase(name, this.#options.language, values); }
    // 게임 안 화면과 함께 쓰는 문구다.
    #phrase(name, value = null) { return scenarioPhrase(name, this.#options.language, value === null ? null : String(value)); }
    // 저장하지 않은 변경이 있는지다. 아직 반영하지 않았거나 거부된 글자도 변경으로 본다.
    dirty() { return this.#pending.size > 0 || this.#drafts.size > 0 || this.#controller.dirty(); }

    // 글자 칸을 반영한다. 거부되면 칸에 글자를 남기고 붉게 표시한다. 다시 그려야 하는 칸이 있었으면 참이다.
    #flush(key = null) {
        let redraw = false;
        for (const [name, item] of [...this.#pending]) { // 한 칸만 반영하거나 남은 것을 모두 반영한다.
            if (key !== null && name !== key) continue; this.#pending.delete(name); const { node } = item;
            try { item.commit(node.value); this.#drafts.delete(name); node.removeAttribute('aria-invalid'); node.removeAttribute('title'); redraw ||= item.redraw; } catch (error) { this.#drafts.set(name, { value: node.value, reason: error.message, tab: this.#tab }); node.setAttribute('aria-invalid', 'true'); node.title = error.message; }
        }
        this.#status(); this.#previewLater(); return redraw;
    }
    // 글자 칸의 변경을 잠깐 모았다가 반영한다. 한글 조합이 끝나기 전에는 반영하지 않는다.
    #edit(key, node, commit, redraw) { this.#pending.set(key, { node, commit, redraw }); const view = this.#view(); view.clearTimeout(this.#timer); this.#timer = view.setTimeout(() => this.#flush(), WAIT); }
    // 글자 칸 하나다. commit(값)은 문서를 고치고, 거부하면 이유를 던진다. redraw면 칸을 떠날 때 다른 칸도 다시 그린다.
    #input(key, value, commit, { multiline = false, redraw = false, label = null, rows = 5, ...attributes } = {}) {
        const draft = this.#drafts.get(key), node = this.#panel.element(multiline ? 'textarea' : 'input', { type: multiline ? null : 'text', rows: multiline ? rows : null, spellcheck: 'false', autocomplete: 'off', 'aria-label': label, 'aria-invalid': draft ? 'true' : null, title: draft?.reason ?? null, ...attributes, value: draft?.value ?? value, data: { key } });
        node.addEventListener('input', (event) => { if (!event.isComposing) this.#edit(key, node, commit, redraw); }); node.addEventListener('compositionend', () => this.#edit(key, node, commit, redraw));
        node.addEventListener('change', () => { if (!this.#pending.has(key)) this.#pending.set(key, { node, commit, redraw }); if (this.#flush(key)) this.#view().setTimeout(() => { if (this.#panel.open) this.#render(); }, 0); }); // 다음 칸으로 초점이 옮겨 간 뒤에 다시 그린다.
        return node;
    }
    // 선택 목록 하나다. choices는 [값, 글자]다.
    #select(key, value, choices, change, attributes = {}) { const node = this.#panel.element('select', { ...attributes, data: { key }, on: { change: () => change(node.value) }, value }, choices.map(([item, text]) => this.#panel.element('option', { value: item, text }))); return node; }
    // 누름으로 생긴 변경을 반영하고 다시 그린다. 거부되면 아래줄에 이유를 보인다.
    #apply(run) { this.#flush(); try { run(); } catch (error) { this.#render(); this.#panel.status(error.message, true); return; } this.#render(); }
    // 이름표가 붙은 칸이다.
    #labelled(text, node, note = null) { return this.#panel.element('label', {}, this.#panel.element('span', { text }), node, note ? this.#panel.element('span', { class: 'nsp-note', text: note }) : null); }
    // 아래줄의 안내와 탭의 표시를 지금 상태에 맞춘다.
    #status() {
        const bad = new Set([...this.#drafts.values()].map((draft) => draft.tab)); this.#panel.status(bad.size ? this.#say('FixFirst') : this.dirty() ? this.#say('Changed') : this.#controller.stored ? '' : this.#say('NewFile'), bad.size > 0);
        for (const node of this.#bar.querySelectorAll('[role=tab]')) if (bad.has(node.dataset.tab)) node.setAttribute('aria-invalid', 'true'); else node.removeAttribute('aria-invalid'); // 고칠 값이 어느 탭에 있는지 알린다.
    }
    // 탭을 옮긴다. 쓰던 글자를 먼저 반영한다.
    #open(tab, detail = null) { this.#flush(); this.#tab = tab; this.#detail = detail; this.#render(); this.#panel.body.scrollTop = 0; }
    // 저장한다. 고칠 값이 남아 있으면 그 탭을 보이고 멈춘다. 저장에 실패하면 이유를 보이고 창을 그대로 둔다.
    save() {
        this.#flush(); const [draft] = this.#drafts.values(); if (draft) { this.#open(draft.tab); this.#panel.find('[aria-invalid=true]:not([role=tab])')?.focus(); return; }
        try { this.#options.onSave(); } catch (error) { this.#panel.status(error.message, true); return; } this.#panel.close();
    }

    // 탭 줄과 본문을 다시 만든다. 초점과 스크롤은 공통 창이 지킨다.
    #render() {
        const panel = this.#panel, controller = this.#controller, base = controller.edits.document.defaultLanguage;
        const tab = (name) => panel.button(name === 'Messages' ? this.#phrase(name) : this.#say(name), () => this.#open(name), { role: 'tab', 'aria-selected': String(this.#tab === name), tabindex: this.#tab === name ? '0' : '-1', data: { tab: name, key: 'tab-' + name, action: 'tab-' + name } });
        const list = panel.element('div', { role: 'tablist', on: { keydown: (event) => { // 화살표로 탭을 옮긴다.
            const step = { ArrowRight: 1, ArrowLeft: -1 }[event.key]; if (!step) return; event.preventDefault(); const next = TABS[(TABS.indexOf(this.#tab) + step + TABS.length) % TABS.length]; this.#open(next); this.#bar.querySelector(`[data-tab=${next}]`).focus(); } } }, TABS.map(tab));
        const languages = NSMAP_LANGUAGES.map((name) => { const missing = name === base ? 0 : controller.edits.missing(name); return [name, scenarioLanguageName(name) + (name === base ? ` (${this.#phrase('Default')})` : missing ? ` (${this.#say('Missing', { n: missing })})` : '')]; });
        panel.redraw(this.#bar, list, this.#labelled(this.#say('Language'), this.#select('language', controller.language, languages, (name) => this.#apply(() => { controller.language = name; }))));
        panel.redraw(this.#page, this.#content()); this.#page.setAttribute('aria-label', this.#tab === 'Messages' ? this.#phrase('Messages') : this.#say(this.#tab)); this.#status(); this.#previewNow();
    }
    // 지금 탭의 내용이다.
    #content() {
        if (this.#detail) return this.#aiDetail(this.#detail);
        return { General: () => this.#general(), PlayerTab: () => this.#player(), Units: () => this.#allowed(), AiTab: () => this.#aiTable(), Allies: () => this.#allies(), Messages: () => this.#messages(), Translate: () => this.#translation() }[this.#tab]();
    }

    // 글자나 수를 쓰는 설정 칸이다. 식이면 원문을 보이고 식이라고 알린다.
    #setting(name, attributes = {}) { const view = this.#controller.setting(name), raw = view.raw ?? ''; return this.#labelled(this.#say(name), this.#input(name, name === 'title' && !view.dynamic ? plainName(raw) : raw, (value) => this.#controller.setSetting(name, value), { placeholder: view.raw ? null : view.effective || null, ...attributes }), view.dynamic ? this.#say('Formula') : null); }
    // 켜고 끄는 설정이다. 식이면 글자 칸으로 보인다.
    #switch(name) {
        const view = this.#controller.setting(name); if (view.dynamic) return this.#setting(name); const on = !FALSE_VALUE.test(view.effective.trim()), id = 'nsp-rule-' + name;
        return this.#panel.element('div', { class: 'nsp-switch' }, this.#panel.element('span', { id, text: this.#say(name) }), this.#panel.button(this.#say(on ? 'On' : 'Off'), () => this.#apply(() => this.#controller.setSetting(name, on ? '0' : '1')), { pressed: on, 'aria-labelledby': id, data: { key: name, action: name } }));
    }
    // 기본 탭이다: 제목, 미션 종류와 번호, 규칙이다.
    #general() {
        const panel = this.#panel, type = this.#controller.setting('missionType'), known = ['', 'tutorial', 'battle'].includes(type.effective.toLowerCase()) && !type.dynamic;
        const kind = known ? this.#labelled(this.#say('missionType'), this.#select('missionType', type.effective.toLowerCase(), [['', '-'], ['tutorial', 'Tutorial'], ['battle', 'Battle']], (value) => this.#apply(() => this.#controller.setSetting('missionType', { tutorial: 'Tutorial', battle: 'Battle' }[value] ?? '')))) : this.#setting('missionType');
        return [panel.element('div', { class: 'nsp-card nsp-form' }, this.#setting('title'), kind, this.#setting('missionNumber', { inputmode: 'numeric' }), this.#setting('tutorialNumber', { inputmode: 'numeric' })), panel.element('div', { class: 'nsp-card' }, panel.element('h3', { text: this.#say('Rules') }), panel.element('div', { class: 'nsp-form' }, RULES.map((name) => this.#switch(name))))];
    }
    // 숫자 칸과 눈금이 함께 움직이는 시작 스톰 파워다.
    #money() {
        const controller = this.#controller, view = controller.setting('myStartMoney'), number = Number(view.effective), field = this.#input('myStartMoney', view.raw ?? '', (value) => { controller.setSetting('myStartMoney', value); const next = Number(value); if (range && Number.isFinite(next)) range.value = String(next); }, { inputmode: 'numeric', label: this.#say('myStartMoney'), placeholder: view.raw ? null : view.effective || null });
        const range = view.dynamic || !Number.isFinite(number) ? null : this.#panel.element('input', { type: 'range', min: '0', max: String(MONEY_RANGE), step: '100', value: String(number), 'aria-label': this.#say('myStartMoney'), data: { key: 'myStartMoney-range' }, on: { input: () => { field.value = range.value; this.#edit('myStartMoney', field, (value) => controller.setSetting('myStartMoney', value), false); } } });
        return this.#panel.element('div', { class: 'nsp-card nsp-money' }, this.#panel.element('h3', { text: this.#say('myStartMoney') }), this.#panel.element('div', { class: 'nsp-row' }, field, range), view.dynamic ? this.#panel.element('p', { class: 'nsp-note', text: this.#say('Formula') }) : null);
    }
    // 플레이어 탭이다: 시작 스톰 파워와 처음부터 가진 지식이다.
    #player() { return [this.#money(), this.#panel.element('div', { class: 'nsp-card' }, this.#panel.element('h3', { text: this.#say('myTech') }), this.#panel.element('p', { class: 'nsp-note', text: this.#say('StartHelp') }), this.#technology('myTech', this.#controller.setting('myTech')))]; }

    // 유닛 그림판에 한꺼번에 켜고 끄는 단추와 글자 칸을 붙인다. text는 지금 적용되는 목록, on(유닛)은 켜짐, change(글자)는 목록을 바꾸는 함수다.
    #board({ key, text, raw, units, on, step, change, dynamic, look, count }) {
        const panel = this.#panel, field = () => this.#input(key, raw ?? '', (value) => change(value), { label: this.#say('AsText'), redraw: true, placeholder: raw ? null : text || null }); if (dynamic) return [panel.element('p', { class: 'nsp-note', text: this.#say('Formula') }), field()];
        const turn = (members, value) => this.#apply(() => change(members.reduce((list, unit) => step(list, unit, value), text))), heads = (title, members) => [[true, 'AllOn'], [false, 'AllOff']].map(([value, name]) => panel.button(this.#say(name), () => turn(members, value), { label: `${panel.say(title)}: ${this.#say(name)}`, disabled: members.every((unit) => on(unit) === value), data: { key: `${key}-${title}-${name}` } }));
        const common = { translate: this.#options.translate, pictures: this.#pictures, state: (unit) => ({ pressed: on(unit), look: look(on(unit)) }), toggle: (unit) => turn([unit], !on(unit)) }, spells = units.filter((unit) => unit.kind === 'spell');
        return [panel.element('div', { class: 'nsp-row' }, panel.element('strong', { text: count }), panel.button(this.#say('AllOn'), () => turn(units, true), { data: { key: key + '-all' } }), panel.button(this.#say('AllOff'), () => turn(units, false), { data: { key: key + '-none' } })),
            ...unitBoard(panel, { ...common, units: units.filter((unit) => unit.kind !== 'spell'), heads }), spells.length ? panel.element('div', { class: 'nsp-theme' }, panel.element('h3', { text: this.#say('Spells') }), unitRow(panel, { ...common, units: spells })) : null,
            this.#asText(field())];
    }
    // 목록을 글자로 고치는 칸이다. 판 아래에 넓게 놓는다.
    #asText(field) { const node = this.#labelled(this.#say('AsText'), field); node.className = 'nsp-text'; return node; }
    // 가진 지식을 고르는 판이다. 플레이어와 AI가 함께 쓴다.
    #technology(name, view) {
        const units = this.#units.filter((unit) => unit.kind !== 'workshop'), text = view.effective, on = (unit) => hasTechnology(text, unit);
        return this.#board({ key: name, text, raw: view.raw, dynamic: view.dynamic, units, on, step: (list, unit, value) => toggleTechnology(list, units, unit, value), change: (value) => this.#controller.setSetting(name, value), look: (value) => value ? 'on' : 'off', count: this.#say('Owned', { n: units.filter(on).length }) });
    }
    // 생산 가능한 유닛 탭이다. 켜진 것이 허용이고 금지한 것은 붉게 보인다.
    #allowed() {
        const view = this.#controller.setting('techAllowed'), text = view.effective, on = (unit) => isAllowed(text, unit.name);
        return this.#panel.element('div', { class: 'nsp-card' }, this.#panel.element('p', { class: 'nsp-note', text: this.#say('AllowHelp') }), this.#board({ key: 'techAllowed', text, raw: view.raw, dynamic: view.dynamic, units: this.#units, on, step: (list, unit, value) => setAllowed(list, unit.name, value), change: (value) => this.#controller.setSetting('techAllowed', value), look: (value) => value ? null : 'banned', count: this.#say('Forbidden', { n: this.#units.filter((unit) => !on(unit)).length }) }));
    }

    // 고칠 수 있는 AI 번호다. 로컬 플레이어는 게임이 AI를 만들지 않아 뺀다.
    #owners() { return [1, 2, 3, 4, 5, 6, 7, 8].filter((owner) => owner !== this.#controller.localOwner); }
    // 설정 키다. owner가 0이면 모든 AI의 공통값이다.
    #aiKey(owner, field) { return 'ai' + (owner || '') + field; }
    // 번호의 이름이다.
    #playerName(owner) { return this.#say(owner === this.#controller.localOwner ? 'You' : 'Player', { n: owner }); }
    // 인공지능 표다. 첫 칸은 공통값이고 나머지는 번호마다 하나다.
    #aiTable() {
        const panel = this.#panel, controller = this.#controller, owners = this.#owners(), views = new Map(owners.map((owner) => [owner, controller.ai(owner).fields]));
        const head = (owner) => { const color = SWATCHES[views.get(owner).get('Color').effective], placed = this.#options.hasPriest(owner); return panel.element('th', { scope: 'col', data: { owner } }, color ? panel.element('span', { class: 'nsp-dot', style: { background: color } }) : null, this.#playerName(owner), placed ? null : panel.element('div', { class: 'nsp-note', text: this.#say('NoPriest') })); };
        return [panel.element('p', { class: 'nsp-note', text: this.#say('AiHelp') }), panel.element('div', { class: 'nsp-scroll', data: { scroll: 'ai' } }, panel.element('table', { class: 'nsp-ai' }, panel.element('thead', {}, panel.element('tr', {}, panel.element('th', { scope: 'col' }), panel.element('th', { scope: 'col', text: this.#say('Common') }), owners.map(head))),
            panel.element('tbody', {}, AI_ROWS.map(([field, type]) => panel.element('tr', {}, panel.element('th', { scope: 'row', text: this.#say(field === 'Off' ? 'AiOff' : field) }), [0, ...owners].map((owner) => this.#aiCell(owner, field, type, owner ? views.get(owner).get(field) : controller.setting('ai' + field))))))))];
    }
    // 표의 한 칸이다. 비어 있어 공통값을 따르는 칸은 그 값을 흐리게 보인다.
    #aiCell(owner, field, type, view) {
        const controller = this.#controller, name = this.#aiKey(owner, field), raw = field === 'Name' && !view.dynamic ? plainName(view.raw ?? '') : view.raw ?? '', label = `${owner ? this.#playerName(owner) : this.#say('Common')}: ${this.#say(field === 'Off' ? 'AiOff' : field)}`, set = (value) => this.#apply(() => controller.setSetting(name, value));
        const text = () => this.#input(name, raw, (value) => controller.setSetting(name, value), { label, placeholder: raw || !view.effective ? null : view.effective.replace(/(\.\d*?)0+$/u, '$1').replace(/\.$/u, ''), redraw: !owner, inputmode: type === 'number' ? 'decimal' : null, title: view.dynamic ? this.#say('Formula') : null }); // 공통값을 고치면 물려받는 칸도 바뀐다.
        const choose = (choices) => { const known = raw === '' || choices.some(([value]) => value === raw.toLowerCase()); if (view.dynamic || !known) return text(); const shown = choices.find(([value]) => value === view.effective.toLowerCase())?.[1] ?? view.effective; return this.#select(name, raw.toLowerCase(), [['', owner ? this.#say('Shared', { n: shown || '-' }) : '-'], ...choices], set, { 'aria-label': label }); };
        const open = (caption) => this.#panel.button(caption, () => this.#open('AiTab', { owner, field }), { label: `${label}: ${caption}`, data: { key: name, action: name } });
        const cell = { text, number: text, color: () => choose(EditorScenarioModel.aiColors().map((color) => [color, this.#say(color)])), flag: () => choose([['1', this.#say('On')], ['0', this.#say('Off')]]), enemy: () => choose([['0', this.#say('Automatic')], ...[1, 2, 3, 4, 5, 6, 7, 8].filter((other) => other !== owner).map((other) => [String(other), this.#playerName(other)])]),
            tech: () => open(view.dynamic ? this.#phrase('Expression') : !owner && !raw ? '-' : this.#say('Count', { n: this.#units.filter((unit) => unit.kind !== 'workshop' && hasTechnology(view.effective, unit)).length })), ability: () => open(view.dynamic ? this.#phrase('Expression') : !owner && !raw ? '-' : this.#say('Count', { n: EditorScenarioModel.aiAbilities().filter((ability) => this.#ability(owner, ability)).length })) }[type]();
        return this.#panel.element('td', { data: { shared: owner && !raw ? 'true' : null } }, cell);
    }
    // 이 AI(0이면 공통)의 능력이 켜졌는지다. 모두 켜진 상태에 공통값, 자기 값을 차례로 적용한다.
    #ability(owner, ability, own = true) { const common = abilityOn(this.#controller.setting('aiAbility').effective, ability, true); return owner && own ? abilityOn(this.#controller.setting(this.#aiKey(owner, 'Ability')).effective, ability, common) : owner ? common : own ? common : true; }
    // AI 한 명의 지식이나 행동 방식을 따로 고치는 화면이다.
    #aiDetail({ owner, field }) {
        const panel = this.#panel, controller = this.#controller, name = this.#aiKey(owner, field), raw = controller.setting(name).raw ?? '', title = `${owner ? this.#playerName(owner) : this.#say('Common')}: ${this.#say(field)}`, view = owner ? controller.ai(owner).fields.get(field) : controller.setting(name);
        const back = panel.button('\u2190 ' + this.#say('Back'), () => this.#open('AiTab'), { data: { key: 'back', action: 'back' } }), shared = owner && raw ? panel.button(this.#say('UseShared'), () => this.#apply(() => controller.setSetting(name, '')), { data: { key: 'shared', action: 'use-shared' } }) : null;
        const body = field === 'Tech' ? this.#technology(name, view) : this.#abilities(owner, name, view);
        return [panel.element('div', { class: 'nsp-row' }, back, panel.element('h3', { text: title, style: { margin: '0' } }), shared), panel.element('div', { class: 'nsp-card' }, body)];
    }
    // 열세 가지 행동 방식을 켜고 끈다.
    #abilities(owner, name, view) {
        const controller = this.#controller, raw = controller.setting(name).raw ?? '', text = () => this.#asText(this.#input(name, raw, (value) => controller.setSetting(name, value), { redraw: true })); if (view.dynamic) return [this.#panel.element('p', { class: 'nsp-note', text: this.#say('Formula') }), text()];
        return [this.#panel.element('div', { class: 'nsp-abilities' }, EditorScenarioModel.aiAbilities().map((ability) => { const on = this.#ability(owner, ability), id = 'nsp-ability-' + ability; return this.#panel.element('div', { class: 'nsp-switch' }, this.#panel.element('span', { id, text: this.#say(ability) }), this.#panel.button(this.#say(on ? 'On' : 'Off'), () => this.#apply(() => controller.setSetting(name, setAbility(raw, ability, !on, this.#ability(owner, ability, false)))), { pressed: on, 'aria-labelledby': id, data: { key: ability, action: ability } })); })), text()];
    }

    // 동맹 탭이다. 줄은 그 AI, 칸은 상대다. 한쪽만 동맹인 경우도 그대로 보인다.
    #allies() {
        const panel = this.#panel, controller = this.#controller, owners = this.#owners(), everyone = [1, 2, 3, 4, 5, 6, 7, 8], masks = new Map(owners.map((owner) => [owner, controller.ai(owner).allyMask])), common = new Set(splitList(controller.setting('aiAllyList').effective).map(Number));
        const put = (owner, other, on) => { const key = this.#aiKey(owner, 'AllyList'); controller.setSetting(key, setAlly(controller.setting(key).raw ?? '', other, on)); };
        const toggle = (owner, other, on) => this.#apply(() => { put(owner, other, on); if (this.#mutual && owners.includes(other) && !common.has(owner)) put(other, owner, on); }); // 공통값으로 정해진 쪽은 번호마다 끌 수 없다.
        const cell = (owner, other) => { if (owner === other) return panel.element('td', { text: '\u2013' }); const on = Boolean(masks.get(owner) & 1 << other), fixed = common.has(other) || controller.setting(this.#aiKey(owner, 'AllyList')).dynamic; return panel.element('td', {}, panel.button(on ? '\u2713' : '', () => toggle(owner, other, !on), { pressed: on, disabled: fixed, label: this.#say('AllyCell', { n: owner, m: other }), title: fixed ? this.#say('FromShared') : this.#say('AllyCell', { n: owner, m: other }), data: { key: `ally-${owner}-${other}`, action: `ally-${owner}-${other}` } })); };
        return [panel.element('p', { class: 'nsp-note', text: this.#say('AllyIntro') }), panel.element('div', { class: 'nsp-switch', style: { justifyContent: 'flex-start' } }, panel.element('span', { id: 'nsp-mutual', text: this.#say('Mutual') }), panel.button(this.#say(this.#mutual ? 'On' : 'Off'), () => { this.#mutual = !this.#mutual; this.#render(); }, { pressed: this.#mutual, 'aria-labelledby': 'nsp-mutual', data: { key: 'mutual', action: 'mutual' } })),
            panel.element('div', { class: 'nsp-scroll', data: { scroll: 'allies' } }, panel.element('table', { class: 'nsp-allies' }, panel.element('thead', {}, panel.element('tr', {}, panel.element('th', { scope: 'col' }), everyone.map((owner) => panel.element('th', { scope: 'col', text: this.#playerName(owner) })))), panel.element('tbody', {}, owners.map((owner) => panel.element('tr', {}, panel.element('th', { scope: 'row' }, this.#playerName(owner), this.#options.hasPriest(owner) ? null : panel.element('div', { class: 'nsp-note', text: this.#say('NoPriest') })), everyone.map((other) => cell(owner, other))))))),
            panel.element('details', { class: 'nsp-card' }, panel.element('summary', { text: this.#say('AsText'), tabindex: '0' }), panel.element('div', { class: 'nsp-form' }, [0, ...owners].map((owner) => { const key = this.#aiKey(owner, 'AllyList'); return this.#labelled(owner ? this.#playerName(owner) : this.#say('Common'), this.#input(key, controller.setting(key).raw ?? '', (value) => controller.setSetting(key, value), { redraw: true })); })))];
    }

    // 본문에서 서식을 뺀 앞부분이다. 목록에서 메시지를 알아보게 한다.
    #snippet(message) { const edit = this.#controller.edits, item = message.items.find((entry) => !entry.command && entry.id); return item ? edit.text(item.id, this.#controller.language).replace(/~\[[^\]]*\]|<[^>]*>|\{[^}]*\}/gu, ' ').replace(/\s+/gu, ' ').trim().slice(0, 60) : ''; }
    // 메시지 탭이다: 왼쪽 목록, 가운데 편집, 오른쪽 미리보기다.
    #messages() {
        const panel = this.#panel, controller = this.#controller, messages = controller.edits.messages(), language = controller.language; this.#message = Math.max(0, Math.min(this.#message, messages.length - 1)); const current = messages[this.#message];
        const list = messages.map((message, index) => { const missing = message.items.filter((item) => item.id && controller.edits.own(item.id, language) === null).length; return panel.button(null, () => { this.#message = index; this.#open('Messages'); }, { 'aria-current': index === this.#message ? 'true' : null, pressed: index === this.#message, data: { key: 'message-' + index, action: 'message-' + index } }, controller.conditionLabel(message).replace(/ ?\[.*$/u, '') || message.sections.join(', '), panel.element('small', { text: this.#snippet(message) || this.#phrase('Empty') }), missing ? panel.element('small', { class: 'nsp-error', text: this.#say('Missing', { n: missing }) }) : null); });
        return panel.element('div', { class: 'nsp-messages' }, panel.element('div', {}, panel.element('div', { class: 'nsp-list', role: 'group', 'aria-label': this.#phrase('Messages'), data: { scroll: 'messages' } }, list), this.#addMessage(messages)),
            current ? this.#messageEditor(current, messages) : panel.element('div'), panel.element('div', { class: 'nsp-card nsp-preview' }, panel.element('h3', { text: this.#say('Preview') }), panel.element('div', { data: { preview: '' } })));
    }
    // 새 메시지의 조건을 골라 더하는 칸이다. 이미 있는 조건은 고를 수 없다.
    #addMessage(messages) {
        const panel = this.#panel, used = new Set(messages.map((message) => message.key)), state = this.#newMessage, choices = [['victory', this.#phrase('Victory'), ['Succeeded', 'BadTeamDead']], ['defeat', this.#phrase('Defeat'), ['Failed', 'GoodTeamDead']]];
        for (const owner of this.#owners()) for (const [name, suffix] of [['PriestDead', 'PriestDead'], ['PriestCaptured', 'PriestCaptured'], ['TempleHalf', 'TempleHalfDead'], ['TempleDead', 'TempleDead']]) choices.push([`${owner}-${name}`, this.#phrase(name, owner), ['Ai' + owner + suffix]]); // AI마다 네 조건이 있다.
        const kinds = [...choices, ['seconds', this.#phrase('Seconds'), null], ['named', this.#phrase('Named'), null]], free = kinds.filter(([, , sections]) => !sections || !used.has(nsmapSectionKey(sections))); if (!free.some(([kind]) => kind === state.kind)) state.kind = free[0][0];
        const typed = state.kind === 'seconds' || state.kind === 'named', value = typed ? panel.element('input', { type: 'text', value: state.value, inputmode: state.kind === 'seconds' ? 'numeric' : null, maxlength: '40', placeholder: state.kind === 'seconds' ? '60' : null, 'aria-label': this.#phrase(state.kind === 'seconds' ? 'Seconds' : 'MessageName'), data: { key: 'new-message-value' }, on: { input: () => { state.value = value.value; } } }) : null;
        const add = () => this.#apply(() => {
            const fixed = free.find(([kind]) => kind === state.kind)[2], text = state.value.trim(); if (!fixed && !(state.kind === 'seconds' ? /^0*[1-9]\d*$/u : /^\w+$/u).test(text)) throw new Error(this.#phrase('Invalid')); // 입력 창과 같은 규칙이다.
            this.#message = this.#controller.addMessage(fixed ?? [state.kind === 'seconds' ? '@' + Number(text) : text]); state.value = '';
        });
        return panel.element('div', { class: 'nsp-card', style: { marginTop: '10px' } }, panel.element('h3', { text: this.#phrase('AddMessage') }), this.#labelled(this.#say('When'), this.#select('new-message', state.kind, free.map(([kind, text]) => [kind, text]), (kind) => { state.kind = kind; state.value = ''; this.#render(); }, { style: { width: '100%' } })), value, panel.button('+ ' + this.#say('Add'), add, { data: { key: 'add-message', action: 'add-message' }, style: { marginTop: '8px' } }));
    }
    // 메시지 하나의 본문과 버튼을 대본의 순서대로 고친다.
    #messageEditor(message, messages) {
        const panel = this.#panel, controller = this.#controller, index = this.#message, name = controller.conditionLabel(message); let buttons = 0;
        const erase = (run) => panel.ask(this.#say('DeleteAsk'), [{ action: 'stay', text: panel.say('Cancel') }, { action: 'delete', text: this.#say('Delete'), primary: true }], () => this.#apply(run));
        const rows = message.items.map((item, at) => { // 고칠 문구가 없는 줄은 이름과 인자만 보인다.
            const title = item.command.toLowerCase() === 'button' || item.command && item.id ? this.#say('ButtonText', { n: ++buttons }) : item.command || this.#say('Body'), remove = panel.button(this.#say('Delete'), () => erase(() => controller.change((edit) => edit.removeItem(index, at))), { label: `${this.#say('Delete')}: ${title}`, data: { key: 'delete-item-' + at, action: 'delete-item-' + at } });
            return panel.element('div', { class: 'nsp-item', data: { item: at } }, panel.element('div', { class: 'nsp-row' }, panel.element('strong', { text: title, style: { flex: '1' } }), remove), item.id ? this.#text(item.id, Boolean(item.command), title) : panel.element('p', { class: 'nsp-note', text: this.#say('Fixed') }), item.command ? panel.element('code', { text: `${this.#say('Action')}: ${this.#action(item)}` }) : null);
        });
        return panel.element('div', { class: 'nsp-card' }, panel.element('div', { class: 'nsp-row' }, panel.element('h3', { text: name, style: { flex: '1' } }), message.key === '[a.]' ? null : panel.button(this.#say('DeleteMessage'), () => erase(() => controller.change((edit) => edit.removeMessage(index))), { data: { key: 'delete-message', action: 'delete-message' } })), rows,
            message.items.every((item) => item.command) ? panel.button('+ ' + this.#phrase('AddBody'), () => this.#apply(() => controller.change((edit) => edit.addBody(index, controller.language, scenarioPhrase('NewBody', controller.language)))), { data: { key: 'add-body', action: 'add-body' } }) : null, this.#addButton(message, messages));
    }
    // 버튼의 동작을 읽을 수 있는 말로 바꾼다. 모르는 명령은 대본의 글자 그대로다.
    #action(item) { const [command, ...rest] = item.argument.split(','), argument = rest.join(',').trim(), name = { donothing: this.#say('DoNothing'), showtechnology: this.#phrase('Knowledge'), missionabort: this.#phrase('Leave'), missionbegin: `${this.#phrase('NextMission')}: ${argument}`, tell: `${this.#phrase('OpenMessage')}: ${argument}` }[command.trim().toLowerCase()]; return name ?? `${item.command} ${item.argument}`; }
    // 새 버튼의 동작을 골라 더하는 칸이다.
    #addButton(message, messages) {
        const panel = this.#panel, state = this.#newButton, targets = messages.filter((item) => item !== message && item.sections.length === 1 && !/[ @$,]/u.test(item.sections[0])), kinds = [['Continue', this.#say('DoNothing')], ['Knowledge', this.#phrase('Knowledge')], ['Leave', this.#phrase('Leave')], ['NextMission', this.#phrase('NextMission')], ...targets.length ? [['OpenMessage', this.#phrase('OpenMessage')]] : []]; if (!kinds.some(([kind]) => kind === state.kind)) state.kind = 'Continue';
        const extra = state.kind === 'NextMission' ? panel.element('input', { type: 'text', value: state.value, maxlength: '63', 'aria-label': this.#phrase('MissionName'), placeholder: this.#phrase('MissionName'), data: { key: 'new-button-value' }, on: { input: () => { state.value = extra.value; } } }) : state.kind === 'OpenMessage' ? this.#select('new-button-value', targets.some((item) => item.sections[0] === state.value) ? state.value : state.value = targets[0].sections[0], targets.map((item) => [item.sections[0], this.#controller.conditionLabel(item)]), (value) => { state.value = value; }, { 'aria-label': this.#phrase('OpenMessage') }) : null;
        return panel.element('div', { class: 'nsp-item' }, panel.element('strong', { text: this.#phrase('AddButton') }), panel.element('div', { class: 'nsp-row' }, this.#select('new-button', state.kind, kinds, (kind) => { state.kind = kind; state.value = ''; this.#render(); }, { 'aria-label': this.#say('Action') }), extra, panel.button('+ ' + this.#say('Add'), () => this.#apply(() => { this.#controller.addButton(this.#message, state.kind, state.value.trim()); state.value = ''; }), { data: { key: 'add-button', action: 'add-button' } })));
    }
    // 문구 하나의 편집 칸이다. 다른 언어를 편집하면 기본 문구를 위에 보이고, 비우면 번역을 지운다.
    #text(id, label, title) {
        const controller = this.#controller, edit = controller.edits, language = controller.language, base = edit.document.defaultLanguage, other = language !== base, value = other ? edit.own(id, language) ?? '' : edit.text(id, base);
        const field = this.#input(`text-${id}-${language}`, value, (next) => controller.setText(id, language, next, label), { multiline: !label, rows: Math.min(14, Math.max(4, value.split('\n').length + 1)), label: `${title} (${scenarioLanguageName(language)})`, placeholder: other ? this.#say('EmptyUsesBase') : null });
        return this.#panel.element('div', {}, other ? this.#panel.element('pre', { class: 'nsp-base', text: edit.text(id, base) }) : null, other ? this.#copyBase(id, label, title) : null, field);
    }
    // 아직 번역하지 않은 문구를 기본 문구로 채우는 단추다. 긴 글은 이것을 고쳐 쓰는 편이 쉽다.
    #copyBase(id, label, title) {
        const controller = this.#controller, { language } = controller, edit = controller.edits; if (edit.own(id, language) !== null || this.#drafts.has(`text-${id}-${language}`)) return null;
        return this.#panel.button(this.#say('CopyBase'), () => this.#apply(() => controller.setText(id, language, edit.text(id, edit.document.defaultLanguage), label)), { label: `${this.#say('CopyBase')}: ${title}`, data: { key: 'copy-' + id, action: 'copy-' + id }, style: { margin: '5px 0' } });
    }

    // 번역 탭이다. 대본에 나오는 모든 문구를 기본 언어와 나란히 보인다.
    #translation() {
        const panel = this.#panel, controller = this.#controller, edit = controller.edits, language = controller.language, base = edit.document.defaultLanguage, other = language !== base, places = new Map();
        for (const message of edit.messages()) { let buttons = 0; for (const item of message.items) { if (item.command && item.id) buttons += 1; if (item.id && !places.has(item.id)) places.set(item.id, { title: `${controller.conditionLabel(message)} \u2013 ${item.command ? this.#say('ButtonText', { n: buttons }) : this.#say('Body')}`, label: Boolean(item.command) }); } } // 메시지에 쓰는 문구다.
        for (const id of nsmapMarks(edit.document.scenario)) if (!places.has(id)) { const owner = /^ai(\d)?\.name/u.exec(id); places.set(id, { title: id.startsWith('title') ? this.#say('title') : owner ? `${owner[1] ? this.#playerName(Number(owner[1])) : this.#say('Common')}: ${this.#say('Name')}` : id, label: true, name: id.startsWith('title') ? 'title' : owner ? `ai${owner[1] ?? ''}Name` : null }); } // 제목과 AI 이름 같은 설정이다.
        const shown = [...places].filter(([id]) => !other || !this.#missingOnly || edit.own(id, language) === null || this.#drafts.has(`text-${id}-${language}`));
        const tools = other ? [panel.button(this.#phrase('MakeDefault', scenarioLanguageName(language)), () => this.#apply(() => controller.change((next) => next.setDefaultLanguage(language))), { data: { key: 'make-default', action: 'make-default' } }), edit.document.texts.has(language) ? panel.button(this.#phrase('RemoveLanguage', scenarioLanguageName(language)), () => panel.ask(this.#phrase('RemoveLanguage', scenarioLanguageName(language)) + '?', [{ action: 'stay', text: panel.say('Cancel') }, { action: 'delete', text: this.#say('Delete'), primary: true }], () => this.#apply(() => controller.change((next) => next.removeLanguage(language)))), { data: { key: 'remove-language', action: 'remove-language' } }) : null,
            panel.button(this.#say('MissingOnly'), () => { this.#flush(); this.#missingOnly = !this.#missingOnly; this.#render(); }, { pressed: this.#missingOnly, data: { key: 'missing-only', action: 'missing-only' } })] : panel.element('p', { class: 'nsp-note', text: this.#say('BaseLanguage') });
        return [panel.element('div', { class: 'nsp-row' }, tools), other && !shown.length ? panel.element('p', { text: this.#say('AllTranslated') }) : null, panel.element('div', { class: 'nsp-translate', style: other ? null : { gridTemplateColumns: 'minmax(0,1fr)' } }, shown.flatMap(([id, place]) => {
            const show = place.name ? plainName : (text) => text, value = show(other ? edit.own(id, language) ?? '' : edit.text(id, base)), rows = Math.min(10, Math.max(2, value.split('\n').length + 1, edit.text(id, base).split('\n').length)), field = this.#input(`text-${id}-${language}`, value, (next) => { if (place.name && next) controller.setSetting(place.name, next); else controller.setText(id, language, next, place.label); }, { multiline: !place.label, rows, label: `${place.title} (${scenarioLanguageName(language)})`, placeholder: other ? this.#say('EmptyUsesBase') : null });
            return [panel.element('h3', { text: place.title, data: { text: id } }, other && !place.label ? [' ', this.#copyBase(id, place.label, place.title)] : null), other ? panel.element('pre', { class: 'nsp-base', text: show(edit.text(id, base)) }) : null, field];
        }))];
    }

    // 글자를 쓰는 동안에는 잠깐 모았다가 미리보기를 다시 그린다.
    #previewLater() { const view = this.#view(); view.clearTimeout(this.#previewTimer); this.#previewTimer = view.setTimeout(() => this.#previewNow(), WAIT); }
    // 고른 메시지를 게임의 안내 창으로 그려 보인다.
    #previewNow() {
        const place = this.#panel.find('[data-preview]'); if (!place || !this.#panel.open) return; let canvas = null;
        try { canvas = this.#options.preview(this.#controller.body(this.#message)); } catch (error) { console.warn('메시지 미리보기를 그리지 못했습니다.', error); } // 쓰는 중인 글이 잠깐 깨져 있을 수 있다.
        if (canvas) { canvas.setAttribute('role', 'img'); canvas.setAttribute('aria-label', this.#say('Preview')); place.replaceChildren(canvas); } else place.replaceChildren(this.#panel.element('p', { class: 'nsp-note', text: this.#say('NoPreview') }));
    }
}
