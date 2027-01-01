// 스커미시를 시작하기 전에 상대와 동맹, 난이도, 금지 유닛을 한 화면에서 고르는 웹 창이다. 값과 시작 계획은 core/skirmish-setup.js의 것을 그대로 쓴다.
// 사용: new SkirmishPanel({ parent, language, settings, unlocks, assets, texture, translate, difficultyName, onChange(settings), onStart(settings), onCancel }).
// 설정은 고칠 때마다 onChange로 알려 지금처럼 바로 저장한다. 시작은 창을 닫은 뒤 onStart를, 취소·ESC는 onCancel을 부른다.
// (2027-01-01 WB04-E3095, WB-PANEL-2: 안내 창 네 쪽을 오가던 설정 화면을 대신한다)
import { AiDifficulty } from '../core/ai-difficulty.js';
import { difficultyChoices } from '../core/difficulty-option.js';
import { SKIRMISH_BANNABLE, SKIRMISH_MAX_AI, SKIRMISH_MAX_BANS } from '../core/skirmish-setup.js';
import { listUnits, unitBoard, UnitPictures } from './unit-tiles.js';
import { WebPanel } from './web-panel.js';
import { skirmishPhrase } from './web-panel-text.js';

// 이 창만의 모양이다. 넓으면 두 편과 금지 유닛을 나란히, 좁으면 위아래로 놓는다.
const STYLE = `
.nsp-skirmish{display:grid;grid-template-columns:minmax(0,5fr) minmax(0,6fr);gap:12px;align-items:start}
.nsp-teams{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:10px}
.nsp-team{display:flex;flex-direction:column;gap:8px;min-height:150px}
.nsp-team[data-side=ally]{border-color:#5a93b8;background:#0c2030a8}
.nsp-team[data-side=enemy]{border-color:#b8624f;background:#33120ca8}
.nsp-team h3{display:flex;justify-content:space-between;margin:0}
.nsp-player{display:flex;flex-direction:column;gap:6px;padding:7px 8px;border:1px solid #6f5d3a;border-radius:3px;background:#0009}
.nsp-player strong{flex:1}
.nsp-player .nsp-group{display:flex}.nsp-player .nsp-group button{flex:1 1 auto;padding:3px 5px}
.nsp-versus{margin:10px 0;text-align:center;color:#ffe2a0;font-size:1.33em}
.nsp-bans .nsp-theme{margin-top:10px}.nsp-bans h3{margin:0 0 4px}
@media (max-width:900px){.nsp-skirmish{grid-template-columns:minmax(0,1fr)}}
@media (max-width:420px){.nsp-teams{gap:6px}.nsp-team{padding:6px}}
`;

// 창 하나와 고치는 중인 설정을 소유한다.
export class SkirmishPanel {
    // 공통 창, 고치는 설정, 바깥에 알릴 함수들, 그림, 금지할 수 있는 유닛, 본문 자리다.
    #panel; #settings; #options; #pictures; #units; #content;
    // settings는 loadSkirmishSettings의 결과이며 이 창이 직접 고친다.
    constructor(options) {
        this.#options = options; this.#settings = options.settings; const say = (name, values) => skirmishPhrase(name, options.language, values);
        this.#panel = new WebPanel({ parent: options.parent, language: options.language, name: 'skirmish', title: say('Title'), texture: options.texture ?? null, style: STYLE, onPress: options.onPress, onClose: ({ cancelled }) => { options.onClose?.(); if (cancelled) options.onCancel?.(); } });
        this.#pictures = new UnitPictures(options.parent.ownerDocument, options.assets); const known = new Map((options.assets ? listUnits(options.assets) : []).map((unit) => [unit.name.toLowerCase(), unit]));
        this.#units = SKIRMISH_BANNABLE.map(({ type, label }) => ({ name: type, label: known.get(type.toLowerCase())?.label ?? label, theme: known.get(type.toLowerCase())?.theme ?? ['wind', 'rain', 'thunder'].findIndex((prefix) => type.startsWith(prefix)) })); // 게임 자료가 아직 없으면 이름의 앞부분으로 원소를 정한다.
        for (const unit of this.#units) if (unit.theme < 0) unit.theme = unit.name === 'bulf' ? 2 : 3; // 접두어가 없는 벌프는 썬더, 나머지는 썬이다.
        this.#content = this.#panel.element('div', { class: 'nsp-skirmish' }); this.#panel.body.append(this.#content);
        this.#panel.footer.append(this.#panel.button(say('Start'), () => this.start(), { primary: true, data: { action: 'start' } }), this.#panel.button(this.#panel.say('Cancel'), () => this.#panel.requestClose(), { data: { action: 'cancel' } }));
        this.#render(); this.#panel.focusFirst(this.#panel.find('[data-action=start]')); // 바로 Enter로 시작할 수 있다.
    }
    // 공통 창이다. 조회 도구와 시험이 쓴다.
    get panel() { return this.#panel; }
    // 이 창의 문구다.
    #say(name, values) { return skirmishPhrase(name, this.#options.language, values); }
    // 설정을 고치고 저장한 뒤 다시 그린다.
    #change(run) { run(this.#settings); this.#options.onChange(this.#settings); this.#render(); }
    // 인공지능 한 명을 더한다. 난이도는 보통이다.
    #add(ally) { this.#change((settings) => { settings.ai[settings.aiCount] = { difficulty: AiDifficulty.Normal, ally }; settings.aiCount += 1; }); }
    // 인공지능 한 명을 빼고 뒤의 번호를 당긴다.
    #remove(index) { this.#change((settings) => { settings.ai.splice(index, 1); settings.ai.push({ difficulty: AiDifficulty.Normal, ally: false }); settings.aiCount -= 1; }); }

    // 인공지능 한 명의 카드다. 난이도와 편을 바로 바꾸고 뺄 수 있다.
    #player(index) {
        const panel = this.#panel, ai = this.#settings.ai[index], number = index + 1, name = this.#say('Ai', { n: number });
        return panel.element('div', { class: 'nsp-player', role: 'group', 'aria-label': name, data: { ai: number } },
            panel.element('div', { class: 'nsp-row' }, panel.element('strong', { text: name }), panel.button('\u00d7', () => this.#remove(index), { class: 'nsp-icon', label: this.#say('Remove', { n: number }), disabled: this.#settings.aiCount <= 1, data: { key: 'remove-' + number, action: 'remove-' + number } })),
            panel.element('div', { class: 'nsp-group', role: 'group', 'aria-label': this.#say('Difficulty', { n: number }) }, difficultyChoices(ai.difficulty, this.#options.unlocks).map(({ number: level }) => panel.button(this.#options.difficultyName(level), () => this.#change((settings) => { settings.ai[index].difficulty = level; }), { pressed: ai.difficulty === level, data: { key: `level-${number}-${level}`, level } }))), // 열린 난이도만 나온다.
            panel.button(this.#say(ai.ally ? 'MakeEnemy' : 'MakeAlly'), () => this.#change((settings) => { settings.ai[index].ally = !settings.ai[index].ally; }), { data: { key: 'side-' + number, action: 'side-' + number } }));
    }
    // 한 편의 칸이다. 우리 편에는 플레이어가 먼저 온다.
    #team(ally) {
        const panel = this.#panel, members = this.#settings.ai.slice(0, this.#settings.aiCount).map((ai, index) => [ai, index]).filter(([ai]) => ai.ally === ally), count = members.length + (ally ? 1 : 0), side = ally ? 'ally' : 'enemy';
        return panel.element('section', { class: 'nsp-card nsp-team', 'aria-label': this.#say(ally ? 'YourSide' : 'EnemySide'), data: { side } }, panel.element('h3', {}, panel.element('span', { text: this.#say(ally ? 'YourSide' : 'EnemySide') }), panel.element('span', { text: String(count) })),
            ally ? panel.element('div', { class: 'nsp-player' }, panel.element('strong', { text: this.#say('You') })) : null, members.map(([, index]) => this.#player(index)), !ally && !members.length ? panel.element('p', { class: 'nsp-error', text: this.#say('NoEnemy') }) : null,
            panel.button('+ ' + this.#say(ally ? 'AddAlly' : 'AddEnemy'), () => this.#add(ally), { disabled: this.#settings.aiCount >= SKIRMISH_MAX_AI, data: { key: 'add-' + side, action: 'add-' + side } }));
    }
    // 금지 유닛 판이다. 다섯 개를 채우면 고르지 않은 칸을 누를 수 없다.
    #bans() {
        const panel = this.#panel, { bans } = this.#settings, full = bans.length >= SKIRMISH_MAX_BANS;
        const toggle = (unit) => this.#change((settings) => { const at = settings.bans.indexOf(unit.name); if (at >= 0) settings.bans.splice(at, 1); else if (settings.bans.length < SKIRMISH_MAX_BANS) settings.bans.push(unit.name); });
        return panel.element('section', { class: 'nsp-card nsp-bans' }, panel.element('div', { class: 'nsp-row' }, panel.element('h3', { text: this.#say('Banned', { n: bans.length }), data: { bans: bans.length } }), panel.button(this.#say('ClearBans'), () => this.#change((settings) => { settings.bans.length = 0; }), { disabled: !bans.length, data: { key: 'clear-bans', action: 'clear-bans' } })),
            panel.element('p', { class: 'nsp-note', text: this.#say(full ? 'BanFull' : 'BanHelp') }),
            unitBoard(panel, { units: this.#units, translate: this.#options.translate, pictures: this.#pictures, toggle, state: (unit) => { const banned = bans.includes(unit.name); return { pressed: banned, disabled: full && !banned, look: banned ? 'banned' : null }; } }));
    }
    // 본문을 다시 만든다. 초점과 스크롤은 공통 창이 지킨다.
    #render() {
        const panel = this.#panel, { ai, aiCount } = this.#settings, allies = ai.slice(0, aiCount).filter((item) => item.ally).length;
        panel.redraw(this.#content, panel.element('div', {}, panel.element('p', { class: 'nsp-note', text: this.#say('Intro') }), panel.element('p', { class: 'nsp-versus', text: this.#say('Versus', { n: allies + 1, m: aiCount - allies }) }), panel.element('div', { class: 'nsp-teams' }, this.#team(true), this.#team(false))), this.#bans());
    }
    // 창을 닫고 지금 설정으로 시작한다.
    start() { const settings = this.#settings; this.#panel.close({ restoreFocus: false }); this.#options.onStart(settings); }
}
