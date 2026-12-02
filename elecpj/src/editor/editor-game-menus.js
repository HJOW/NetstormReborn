// 원문 RawGameMenus의 Editor Game/Edit 부모를 같은 공통 작성기에 잇는다. View/Options/Players는 기존 공통 본문을 사용한다.
import { RawGameMenus } from '../../../webpj/www/ui/raw-game-menus.js';

// 현재 Editor/미션/Battle/메타 모드와 승급 금지의 원문 전역 주소다. 호스트 포인터로 해석하지 않는다.
const EDITOR = 0x5c85a4, MISSION = 0x594fa4, BATTLE = 0x594fbc, META = 0x594fc8, DENY_ASCEND = 0x59507c;

// 선택된 원문 효과만 도달한 위치에서 요구한다. 앞서 작성한 메뉴를 빈 성공으로 대체하지 않는다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('편집 메뉴의 실제 ' + name + ' 장치 미연결'); return hooks[name](...args); }

// 실제 Native 편집 상태의 두 부모다. 현재 Editor가 아닌 경우에는 공통 RawGameMenus를 직접 사용해야 한다.
export class EditorGameMenus extends RawGameMenus {
    // 같은 작성기/현재 전역/번역·명령 장치의 값 사본이다.
    #hooks;
    // 원문 C++ callable 값처럼 한 번 복사하되 장치가 조회하는 현재 게임 값은 매번 읽는다.
    constructor(hooks) { const saved = { ...hooks }; super(saved); this.#hooks = saved; }
    // 같은 현재 DWORD 전역 또는 명령 ID다.
    #global(address) { return need(this.#hooks, 'global', address) >>> 0; }
    // 번역을 마친 뒤 명령 전역/현재 연결 여부를 읽어 실제 한 행을 쓴다.
    #item(key, address, parameter = 0) {
        const translated = String(need(this.#hooks, 'translate', key)), end = translated.indexOf('\0'), label = end < 0 ? translated : translated.slice(0, end), command = this.#global(address);
        const enabled = typeof this.#hooks.editorEnabled === 'function' ? this.#hooks.editorEnabled(command, parameter) : typeof this.#hooks.enabled !== 'function' || this.#hooks.enabled(command);
        need(this.#hooks, 'item', label, command, parameter, 1, enabled ? 1 : 0);
    }
    // Editor Game: Test Battle·Main Menu와 원래 승급 금지/모드 선택 뒤 Quit이다. LAN 이탈은 선택될 때 외부 부모를 요구한다.
    game() {
        const h = this.#hooks; need(h, 'vertical');
        if (!this.#global(EDITOR)) throw new Error('편집 Game 부모의 실제 Editor 모드 누락');
        this.#item('Test Battle', 0x5429fc); need(h, 'separator'); this.#item('Main Menu', 0x542948, 'LeaveEditMode');
        if (!this.#global(DENY_ASCEND)) {
            if (this.#global(BATTLE) && !this.#global(MISSION)) need(h, 'battleLeave');
            if (this.#global(META)) this.#item('Main Menu', 0x542a08, 1);
        }
        need(h, 'separator'); this.#item('Quit Game', 0x542944); return need(h, 'take');
    }
    // Edit: Save as의 인자1·Add Island·선택적 Scenario와 다리 수준0/1/2 하위 메뉴를 원문 순서로 만든다.
    edit() {
        const h = this.#hooks; need(h, 'vertical'); this.#item('Save as...', 0x5428dc, 1); this.#item('Add Island', 0x542780);
        if (h.scenarioCommand !== undefined) need(h, 'item', need(h, 'translate', 'Scenario...'), h.scenarioCommand >>> 0, 0, 1, 1);
        need(h, 'vertical'); this.#item('Cracked', 0x542a4c, 0); this.#item('Normal', 0x542a4c, 1); this.#item('Hard', 0x542a4c, 2);
        const bridge = need(h, 'take'); need(h, 'submenu', 'Set All Bridge', bridge, 1, 0); return need(h, 'take');
    }
}

// 실제 편집 테스트 미션의 Game 부모다. Return to Editing 뒤의 미션/데모/종료 행은 기존 원문 순서를 따른다.
export class EditorTestBattleGameMenus extends RawGameMenus {
    // 같은 작성기와 현재 Guide/명령 활성 여부를 조회하는 비소유 장치다.
    #hooks;
    // 공통 View/Options/Players는 기존 부모를 그대로 사용한다.
    constructor(hooks) { const saved = { ...hooks }; super(saved); this.#hooks = saved; }
    // 번역 뒤 현재 명령 값을 읽으며 테스트 복귀 명령만 이 부모가 추가로 연결한다.
    #item(key, address, parameter = 0) {
        const h = this.#hooks, text = String(need(h, 'translate', key)).split('\0', 1)[0], command = need(h, 'global', address) >>> 0;
        need(h, 'item', text, command, parameter, 1, command === 0x020000c2 || typeof h.enabled !== 'function' || h.enabled(command) ? 1 : 0);
    }
    // RawGameMenus::Game의 실제 편집 미션 분기다. 일반 웹 미션은 이 부모를 선택하지 않는다.
    game() {
        const h = this.#hooks; need(h, 'vertical');
        if (need(h, 'global', EDITOR)) throw new Error('Test Battle 메뉴의 비편집 미션 계약');
        if (need(h, 'global', MISSION)) {
            if (need(h, 'editingMission')) { this.#item('Return to Editing', 0x5429fc, 1); need(h, 'separator'); }
            if (!need(h, 'demo')) { this.#item('Review Mission Objectives - ~iF8~.', 0x542938); need(h, 'separator'); this.#item('Restart Mission', 0x542928); this.#item('Leave Mission', 0x542924); }
            else { this.#item('Restart Demo', 0x542928); this.#item('Exit Demo', 0x542924, 1); }
        }
        if (h.canQuit?.()) { need(h, 'separator'); this.#item('Quit Game', 0x542944); }
        return need(h, 'take');
    }
}
