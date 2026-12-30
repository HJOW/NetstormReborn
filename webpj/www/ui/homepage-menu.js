// 번들 밖의 `homepage.js` 가 메인 메뉴 버튼을 추가하거나 기존 버튼의 클릭을 바꾸게 해 주는 연결 부품이다.
// `homepage.js` 는 전역 `window.netstormHomepage = { setup(menu) { … } }` 하나만 정한다. 앱은 메인 메뉴를 만들기 전에 setup 을 한 번 부르고, 파일이 늦게 도착하면 도착했을 때 부른다.
// setup 이 받는 menu:
//   menu.language → 현재 언어 이름('english'·'korean'·'japanese'·'german'·'french'·'spanish')
//   menu.addButton({ id, label, row, onClick }) → 버튼을 추가하고 되돌리는 함수를 준다. id 는 고유 이름, label 은 문자열 또는 { 언어: 문구 }, row 는 1(윗줄)·2(아랫줄, 기본), onClick(menu) 은 누를 때 부르는 함수다.
//     onClick 대신 items 를 주면 옵션·도움말처럼 2차 메뉴가 열린다. 항목은 { label, onClick, checked?, enabled? }, { separator: true }, { label, items }(하위 메뉴)이다.
//     checked(파란 점)와 enabled 는 값이나 함수이며 메뉴를 열 때마다 읽는다. 한 메뉴에는 40개까지 넣는다. (2026-12-30 WB04-E3073, WB-HOME-3)
//   menu.overrideButton(이름, 함수) → 기존 버튼의 클릭을 바꾸고 되돌리는 함수를 준다. 이름은 번역과 무관한 영어 라벨이고 함수는 원래 동작을 실행하는 runDefault 를 받는다.
// 파일이 없거나 아무것도 하지 않으면 메뉴는 전과 같다. homepage.js 의 오류는 콘솔에 남기고 게임은 계속한다. 이 모듈은 DOM 을 쓰지 않는다.
// (2026-12-30 WB04-E3071: webpj 를 게임 홈페이지로도 쓰려는 사용자 요청 WB-HOME-1 로 추가)
import { MAIN_MENU_SLOTS } from './main-menu.js';
import { MENU_ITEM_CAPACITY } from './menu-list.js';

// `homepage.js` 를 불러온 HTML 이 창에 보내는 알림 이름이다. 앱이 먼저 준비된 경우 이 알림을 받고 setup 을 부른다. (2026-12-30 WB04-E3071)
export const HOMEPAGE_READY_EVENT = 'netstorm-homepage';

// 추가한 버튼의 명령 종류다. 원본 버튼의 type(tell·menu 등)과 겹치지 않는다. (2026-12-30 WB04-E3071)
export const HOMEPAGE_COMMAND = 'homepage';

// 2차 메뉴 항목의 명령 이름이다. 앱의 펼침 메뉴 명령(Toggle·Tell 등)과 겹치지 않는다. (2026-12-30 WB04-E3073)
export const HOMEPAGE_ITEM_COMMAND = 'Homepage';

// 하위 메뉴를 겹칠 수 있는 깊이다. 자기 자신을 넣은 목록이 끝없이 이어지는 것을 막는다. (2026-12-30 WB04-E3073)
const MAX_MENU_DEPTH = 5;

// 2차 메뉴 정의를 검사해 사본을 만든다. where 는 오류 문구에 쓰는 위치다. (2026-12-30 WB04-E3073)
function copyItems(items, where, depth = 1) {
    if (!Array.isArray(items) || items.length === 0) throw new TypeError(`${where}: items 는 비어 있지 않은 배열이어야 합니다.`);
    if (items.length > MENU_ITEM_CAPACITY) throw new RangeError(`${where}: 한 메뉴에는 항목을 ${MENU_ITEM_CAPACITY}개까지 넣을 수 있습니다.`);
    if (depth > MAX_MENU_DEPTH) throw new RangeError(`${where}: 하위 메뉴는 ${MAX_MENU_DEPTH}단계까지입니다.`);
    return items.map((item, index) => {
        const at = `${where} ${index + 1}번째 항목`;
        if (item?.separator === true) return { separator: true };
        const { label, onClick, items: children, checked, enabled = true } = item ?? {}; checkLabel(label, at);
        if ((typeof onClick === 'function') === (children !== undefined)) throw new TypeError(`${at}: onClick 함수와 items 가운데 하나만 있어야 합니다.`);
        return { label: copyLabel(label), onClick, checked, enabled, items: children === undefined ? null : copyItems(children, at, depth + 1) };
    });
}
// 문구가 문자열이나 { 언어: 문구 } 인지 확인하고 사본을 만든다. (2026-12-30 WB04-E3073: addButton 에서 분리)
function checkLabel(label, where) { if (typeof label !== 'string' && (label === null || typeof label !== 'object')) throw new TypeError(`${where}: label 은 문자열이나 { 언어: 문구 } 여야 합니다.`); }
// 문구가 문자열이면 그대로, 언어별 객체면 얕은 사본을 돌려준다.
function copyLabel(label) { return typeof label === 'string' ? label : { ...label }; }

// 클릭을 바꿀 수 있는 원본 버튼 이름들이다. 판본에 따라 보이지 않는 버튼도 이름은 받는다. (2026-12-30 WB04-E3071)
const BUTTON_NAMES = Object.freeze(MAIN_MENU_SLOTS.map((slot) => slot.label));

// 메인 메뉴에 더한 버튼과 바꾼 클릭을 앱 수명 동안 보관한다.
// 사용: const homepage = new HomepageMenu({ source: () => window.netstormHomepage, language: () => 'korean', changed: () => 메뉴를 다시 그린다 });
//       homepage.load() → 새로 적용했으면 true, homepage.buttons() → 추가한 버튼 목록, homepage.run(명령, 라벨, 원래동작) → 대신 처리했으면 true.
export class HomepageMenu {
    // 전역 설정을 읽는 함수, 현재 언어를 읽는 함수, 구성이 바뀌었음을 알리는 함수다.
    #source; #language; #changed;
    // 이미 setup 을 부른 설정 객체다. 같은 객체는 다시 부르지 않는다.
    #applied = null;
    // 추가한 버튼(고유 이름 → 정의)과 바꾼 클릭(원본 이름 → 함수)이다. 추가한 순서를 지킨다.
    #buttons = new Map(); #overrides = new Map();
    // 마지막으로 연 2차 메뉴의 항목들이다. 명령의 인자는 이 배열의 번호다.
    #items = [];
    // homepage.js 에 넘기는 기능 묶음이다. 앱 내부는 노출하지 않는다.
    #menu;

    // 버튼 목록·언어 조회·변경 알림을 받아 homepage.js에 줄 메뉴 객체를 만든다.
    constructor({ source, language, changed = () => {} }) {
        if (typeof source !== 'function' || typeof language !== 'function' || typeof changed !== 'function') throw new TypeError('homepage.js 연결에 필요한 함수가 없습니다.');
        this.#source = source; this.#language = language; this.#changed = changed;
        const self = this;
        this.#menu = Object.freeze({
            get language() { return self.#language(); },
            addButton: (definition) => self.#add(definition),
            overrideButton: (name, handler) => self.#override(name, handler),
        });
    }

    // 전역 설정이 있고 아직 적용하지 않았으면 setup 을 부른다. setup 이 도중에 실패해도 그 앞까지의 변경은 남는다. 적용을 시도했으면 true 다.
    load() {
        let homepage = null;
        try { homepage = this.#source() ?? null; } catch (error) { this.#report('설정을 읽지 못했습니다', error); }
        if (homepage === null || homepage === this.#applied) return false;
        this.#applied = homepage;
        if (typeof homepage.setup === 'function') this.#call('setup 함수', () => homepage.setup(this.#menu));
        return true;
    }

    // 추가한 버튼을 현재 언어의 문구로 돌려준다: { id, text, row, command }. command 는 메인 메뉴가 누를 때 그대로 돌려주는 명령이다.
    buttons() {
        return [...this.#buttons.values()].map(({ id, label, row, command }) => ({ id, text: this.#text(label, id), row, command }));
    }

    // 메인 메뉴 버튼의 실행을 homepage.js 에 먼저 넘긴다. 추가한 버튼이거나 바꾼 클릭이면 그 함수를 부르고 true, 아니면 false 다.
    // runDefault 는 원래 동작을 실행하는 함수다. 함수가 실패해도 원래 동작을 대신 실행하지 않는다(이미 실행했을 수 있다).
    run(command, label, runDefault) {
        if (command?.type === HOMEPAGE_COMMAND) {
            const button = this.#buttons.get(command.target);
            if (button?.onClick) this.#call(`버튼 '${command.target}'`, () => button.onClick(this.#menu));
            return true;
        }
        const handler = this.#overrides.get(label);
        if (!handler) return false;
        this.#call(`버튼 '${label}'`, () => handler(runDefault, this.#menu));
        return true;
    }

    // 이 명령의 버튼이 2차 메뉴를 여는지다. (2026-12-30 WB04-E3074)
    opensMenu(command) { return command?.type === HOMEPAGE_COMMAND && Boolean(this.#buttons.get(command.target)?.items); }

    // 2차 메뉴를 가진 버튼이면 지금 언어와 상태로 만든 펼침 메뉴 항목 정의(ui/popup-menu.js 형식)를, 아니면 null 을 준다.
    popupItems(command) {
        const button = command?.type === HOMEPAGE_COMMAND ? this.#buttons.get(command.target) : null; if (!button?.items) return null;
        this.#items = []; return this.#popup(button.items, button.id);
    }

    // 펼침 메뉴에서 고른 항목의 함수를 부른다. argument 는 popupItems 가 만든 명령의 인자다.
    runItem(argument) {
        const item = this.#items[Number(argument)]; if (item) this.#call(`메뉴 '${this.#text(item.label, '')}'`, () => item.onClick(this.#menu));
    }

    // 항목 목록 하나를 펼침 메뉴 형식으로 바꾼다. 게임 글자의 서식 기호(~)는 글자 그대로 나오게 겹쳐 쓴다.
    #popup(items, id) {
        const state = (value, what) => { if (typeof value !== 'function') return Boolean(value); let result = false; this.#call(what, () => { result = Boolean(value(this.#menu)); }); return result; };
        return items.map((item) => {
            if (item.separator) return { kind: 'separator' };
            const label = this.#text(item.label, id).replace(/~/gu, '~~');
            if (item.items) return { kind: 'submenu', label, items: this.#popup(item.items, id) };
            const command = { name: HOMEPAGE_ITEM_COMMAND, argument: String(this.#items.push(item) - 1) }, enabled = state(item.enabled, `메뉴 '${label}'의 enabled`);
            return item.checked === undefined ? { kind: 'text', label, command, enabled } : { kind: 'check', label, command, enabled, checked: state(item.checked, `메뉴 '${label}'의 checked`) };
        });
    }

    // 버튼 정의를 검사해 추가한다. 같은 이름이 있으면 거부한다.
    #add(definition) {
        const { id, label, row = 2, onClick, items } = definition ?? {};
        if (typeof id !== 'string' || id.trim() === '') throw new TypeError('addButton: id 는 비어 있지 않은 문자열이어야 합니다.');
        if (this.#buttons.has(id) || BUTTON_NAMES.includes(id)) throw new Error(`addButton: 이미 있는 버튼 이름입니다: ${id}`);
        checkLabel(label, `addButton '${id}'`);
        if (row !== 1 && row !== 2) throw new RangeError(`addButton: '${id}' 의 row 는 1 또는 2 여야 합니다.`);
        if (items === undefined ? typeof onClick !== 'function' : onClick !== undefined) throw new TypeError(`addButton: '${id}' 에는 onClick 함수와 items 가운데 하나만 있어야 합니다.`);
        const button = { id, label: copyLabel(label), row, onClick, items: items === undefined ? null : copyItems(items, `addButton '${id}'`), command: Object.freeze({ type: HOMEPAGE_COMMAND, target: id }) };
        this.#buttons.set(id, button); this.#changed();
        // 되돌리는 함수는 자신이 추가한 버튼만 지운다.
        return () => { if (this.#buttons.get(id) === button) { this.#buttons.delete(id); this.#changed(); } };
    }

    // 기존 버튼의 클릭을 바꾼다. 같은 버튼을 다시 바꾸면 마지막 함수를 쓴다.
    #override(name, handler) {
        if (!BUTTON_NAMES.includes(name)) throw new RangeError(`overrideButton: 없는 버튼 이름입니다: ${name} (가능: ${BUTTON_NAMES.join(', ')})`);
        if (typeof handler !== 'function') throw new TypeError(`overrideButton: '${name}' 의 두 번째 인자는 함수여야 합니다.`);
        this.#overrides.set(name, handler);
        // 되돌리는 함수는 자신이 넣은 함수만 지운다.
        return () => { if (this.#overrides.get(name) === handler) this.#overrides.delete(name); };
    }

    // 현재 언어의 문구를 고른다. 없으면 영어, 그것도 없으면 처음 적힌 문구, 모두 없으면 고유 이름이다.
    #text(label, id) {
        if (typeof label === 'string') return label || id;
        return String(label[this.#language()] ?? label.english ?? Object.values(label)[0] ?? id);
    }

    // homepage.js 의 함수를 부른다. 바로 난 오류와 Promise 의 실패를 모두 콘솔에 남기고 게임으로 돌아온다.
    #call(what, action) {
        try {
            const result = action();
            if (typeof result?.then === 'function') result.then(null, (error) => this.#report(`${what} 실행이 실패했습니다`, error));
        } catch (error) { this.#report(`${what} 실행이 실패했습니다`, error); }
    }

    // 오류를 한 줄로 남긴다.
    #report(what, error) { console.error(`homepage.js: ${what}.`, error); }
}
