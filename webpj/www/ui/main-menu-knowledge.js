// 메인 메뉴 도움말 ▸ 「지식」으로 여는 지식 창이다. 게임 중 F6 과 같은 카드를 미션 없이 만들고, 보유 정보가 없으므로 모든 유닛을 활성으로 보인다.
// 메인 메뉴는 미션의 화면 트리(ClientGumpRoot)를 그리지도 입력받지도 않으므로, 이 창만 쓰는 트리를 따로 만들어 MainMenuScreen 의 대화상자로 감싼다. 미션의 트리·입력 큐·F6 창에는 손대지 않는다.
// 사용: const dialog = new MainMenuKnowledge(parts, devices); mainMenu.setDialog(dialog);
//   parts = { game(자산), data(설정), fonts, paletteScreen, colorSort, types(TYPE 레코드), templeProduct, checking() }
//   devices = { screen: { width, height }, language()(원본 언어 번호), translate(글), sound(이름), poll(코드), now(), changed(), onType(유닛 번호), onTheme(), onClose() }
//   카드를 누르면 창을 닫고 onType/onTheme 을 부른다. 카드 밖을 누르거나 close() 를 부르면 닫고 onClose 만 부른다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-12-30 WB04-E3072: 사용자 요청 WB-KNOW-1 로 추가. 같은 동작의 cpppj 는 1593)
import { InputCode } from '../core/input-queue.js';
import { bindAiTypeRequiredEnergy } from '../core/raw-type-required-energy.js';
import { showKnowledgeMenu } from '../core/raw-knowledge-menu.js';
import { RENDER_ENTRY_BYTES } from '../core/raw-render-collection.js';
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../render/gump-draw.js';
import { sortRenderEntries } from '../render/draw-submission.js';
import { ClientGumpBackground } from './client-gump-background.js';
import { ClientGumpRoot } from './client-gump-root.js';
import { ClientKnowledgeMenu } from './client-knowledge-menu.js';
import { createClientSharedProductionMenu } from './client-production-menu.js';
import { CURSOR_NORMAL } from './cursor.js';
import { GumpHelp, GumpHelpState } from './gump-help.js';

// 카드 항목의 도움말 명령, 원소 머리의 정적 문자열 토큰, 항목의 비활성 비트, 한 카드가 만드는 표시 항목의 한도다. (2026-12-30 WB04-E3072)
const HELP_COMMAND = 0x02000017, THEME_TOKEN = 0x61000001, DISABLED = 0x200, MAX_ENTRIES = 1000;

// 지식 카드 작성기가 미션 Session 에 묻는 것을 메인 메뉴의 고정된 답으로 돌려준다: 모두 보유, 금지·생산 중 없음, 들고 있는 조각 없음. (2026-12-30 WB04-E3072)
function menuKnowledgeSource({ game, types, templeProduct }) {
    const mana = bindAiTypeRequiredEnergy(game.typeTable.definitions, types);
    return {
        knowledgeAvailable: () => true, core: () => ({ types }),
        showKnowledge: (state, hooks) => showKnowledgeMenu(types, Object.assign(state, { templeProduct }), { ...hooks, blocked: () => false, cancel: () => {}, currentTechnology: () => 0, owns: () => true, mana, inProduction: () => false, excluded: () => false }),
    };
}

// 메인 메뉴의 지식 창 하나다. MainMenuScreen 이 부르는 대화상자 함수(fit·place·draw·pointer*·cursorAt·update·cancel)를 갖춘다.
export class MainMenuKnowledge {
    // 자산·장치, 이 창 전용 트리와 메뉴 작성기, F6 과 같은 카드 창이다.
    #parts; #devices; #root = null; #menu = null; #knowledge = null;
    // 카드를 만든 화면 크기, 다시 그릴 것이 생겼는지, 방금 고른 카드의 인자다.
    #built = null; #dirty = true; #chosen = null;
    // 닫혔는지다. 닫힌 창은 입력과 그리기를 받지 않는다.
    closed = false;
    // MainMenuScreen 이 현재 논리 화면 크기를 써 넣는 칸이다.
    screen;

    // 지식 창에 필요한 자산과 장치를 확인하고 화면 크기를 복사해 둔다.
    constructor(parts, devices) {
        if (!parts?.game || !parts.data || !parts.fonts || !parts.paletteScreen || !parts.colorSort || !parts.types || typeof parts.checking !== 'function') throw new TypeError('메인 메뉴 지식 창의 자산이 없습니다.');
        // 지식 창이 요구하는 장치 함수가 모두 있는지 확인한다.
        for (const name of ['language', 'translate', 'sound', 'poll', 'now', 'changed', 'onType', 'onTheme', 'onClose']) if (typeof devices?.[name] !== 'function') throw new TypeError(`메인 메뉴 지식 창의 장치가 없습니다: ${name}`);
        this.#parts = parts; this.#devices = devices; this.screen = { ...devices.screen };
    }

    // 현재 화면 크기로 전용 트리와 카드를 만든다. 앞서 만든 것이 있으면 먼저 반납한다.
    #build() {
        this.#release();
        const { game, data, fonts, paletteScreen, colorSort, checking } = this.#parts, devices = this.#devices, { width, height } = this.screen;
        const root = this.#root = new ClientGumpRoot(width, height, checking, () => { this.#dirty = true; }, (text) => console.error(`메인 메뉴 지식 창 진단: ${text}`));
        Object.assign(root.mapView(), { left: 0, top: 0, right: width, bottom: height });
        const help = new GumpHelp(root.createState(), new GumpHelpState(), { node: (token) => root.node(token) }), baseHandle = (...args) => help.handle(...args);
        const background = new ClientGumpBackground(root, game, () => 35, () => paletteScreen.shadeMaps(), () => paletteScreen.colors(), baseHandle);
        const missing = (what) => () => { throw new Error(`메인 메뉴 지식 창에는 ${what} 이(가) 없습니다.`); };
        this.#menu = createClientSharedProductionMenu(root, game, data, fonts, paletteScreen, colorSort, background, game.find('fortGump').block + 70, {
            formHost: missing('미션 객체'), ownerName: missing('플레이어'), affordable: missing('자금'), helpWord: () => '', baseHandle, sound: devices.sound, translate: devices.translate, now: devices.now, poll: devices.poll, cursor: () => {},
            command: (command, id, parameter) => { if (command === HELP_COMMAND) this.#chosen = parameter >>> 0; }, invalidate: () => { this.#dirty = true; },
        });
        this.#knowledge = new ClientKnowledgeMenu(menuKnowledgeSource(this.#parts), this.#menu.borrowNsInfoParts().menu, {
            translate: devices.translate, mark: () => {}, width: () => width, height: () => height, language: devices.language, storeText: () => THEME_TOKEN });
        if (!this.#knowledge.open()) throw new Error('메인 메뉴 지식 창의 카드가 없습니다.');
        this.#built = { width, height }; this.#chosen = null; this.#dirty = true;
    }

    // 카드·메뉴 작성기·전용 트리를 만든 역순으로 반납한다.
    #release() {
        this.#menu?.close(); this.#root?.dispose();
        this.#menu = this.#root = this.#knowledge = this.#built = null;
    }

    // 살아 있는 카드 토큰과 전용 트리다. 창·메뉴 조회 도구와 검사가 읽는다.
    tokens() { return this.#knowledge?.isOpen() ? this.#knowledge.tokens() : []; }
    // 지식 카드를 담은 전용 Gump 트리의 루트를 돌려준다.
    root() { return this.#root; }

    // 유닛 카드의 번호·이름·활성 여부·화면 사각형이다(원소 머리는 뺀다). name 은 두 줄 이름을 이은 화면 글자의 코드 배열을 해독하지 않고 TYPE 설명을 번역한 것이다.
    cards() {
        return this.tokens().slice(4).map((token) => {
            const node = this.#root.node(token), type = node.items[0].parameter >>> 0;
            return { type, name: this.#devices.translate(this.#parts.types[type].description), enabled: node.items.slice(0, node.itemCount).every((item) => !(item.flags & DISABLED)), bounds: this.#root.collection().bounds(token) };
        });
    }

    // 원소 머리 넷(윈드·레인·썬더·썬)의 이름과 화면 사각형이다. 이름은 화면 글자와 같고, 줄여 쓴 영어 THUN. 만 다 적는다. (2026-12-30 WB04-E3074)
    themes() { return ['WIND', 'RAIN', 'THUN.', 'SUN'].map((heading, index) => ({ name: this.#devices.translate(heading).replace(/^THUN\.$/u, 'THUNDER'), bounds: this.#root.collection().bounds(this.tokens()[index]) })); }

    // 화면 좌표가 카드(원소 머리 포함) 안인지 본다.
    contains(x, y) {
        return this.tokens().some((token) => { const rect = this.#root.collection().bounds(token); return x >= rect.left && x < rect.right && y >= rect.top && y < rect.bottom; });
    }

    // 창 크기는 카드가 정하므로 맞출 것이 없다.
    fit() {}
    // 처음 열리거나 화면 크기가 바뀌었으면 그 크기로 카드를 다시 만든다.
    place() { if (!this.closed && (this.#built?.width !== this.screen.width || this.#built?.height !== this.screen.height)) this.#build(); }

    // 카드를 만든 순서대로 8비트 화면에 그린다. 카드마다 F6 과 같은 수집·정렬·그리기를 쓴다.
    draw(surface) {
        const root = this.#root; this.#dirty = false; if (this.closed || !root) return;
        const state = new GumpDrawState(), clip = surface.bounds; setGumpDrawClip(state, clip);
        const target = new GumpPixelTarget(surface.pixels, surface.width, surface.height, state), bytes = new Uint8Array(MAX_ENTRIES * RENDER_ENTRY_BYTES);
        // 카드 토큰마다 표시 항목을 모아 깊이 순으로 그린다.
        for (const token of this.tokens()) {
            const count = root.collection().collectNode(token, clip, bytes, MAX_ENTRIES), entries = bytes.slice(0, count * RENDER_ENTRY_BYTES), view = new DataView(entries.buffer);
            sortRenderEntries(entries);
            // 카드 하나의 배경·그림·글자를 깊이 순서로 그린다.
            for (let index = 0; index < count; index += 1) root.draw(view.getUint32(index * RENDER_ENTRY_BYTES + 8, true), state, target);
        }
    }

    // 왼쪽 누름이다. 카드 밖이면 닫고, 유닛 카드면 닫은 뒤 그 유닛의 도움말을 연다. 어느 쪽이든 누름을 소비하므로 뒤의 메뉴에는 닿지 않는다.
    pointerDown(x, y) {
        if (this.closed) return true;
        if (!this.contains(x, y)) { this.close(); return true; }
        this.#chosen = null; this.#root.input().route(InputCode.leftButton, x | 0, y | 0);
        const chosen = this.#chosen; if (chosen === null) return true;
        this.close();
        if (chosen === THEME_TOKEN) this.#devices.onTheme(); else this.#devices.onType(chosen);
        return true;
    }

    // 포인터 아래 카드를 강조한다. 강조가 바뀌어 다시 그려야 하면 true 다.
    pointerMove(x, y) {
        if (this.closed || !this.#root) return false;
        this.#root.notifyPointer({ code: 0, x: x | 0, y: y | 0 }, 0, false, false); return this.#dirty;
    }
    // 카드는 누르는 순간 처리하므로 뗌에는 할 일이 없다.
    pointerUp() { return true; }
    // 지식 창 위에서는 기본 화살표를 쓴다.
    cursorAt() { return CURSOR_NORMAL; }
    // 진행 중인 누름이 없으므로 취소할 것도 없다.
    cancel() { return false; }
    // 시간에 따라 바뀌는 것이 없다. 다시 그릴 것이 남았으면 true 다.
    update() { return !this.closed && this.#dirty; }
    // 검사·자동 입력이 유닛 이름으로 카드의 가운데를 찾는다. 없으면 null 이다.
    controlPoint(label) {
        const rect = this.cards().find((card) => card.name === label)?.bounds; return rect ? { x: Math.trunc((rect.left + rect.right) / 2), y: Math.trunc((rect.top + rect.bottom) / 2) } : null;
    }

    // 창을 닫고 만든 것을 모두 반납한다. 여러 번 불러도 한 번만 알린다.
    close() {
        if (this.closed) return;
        this.closed = true; this.#release(); this.#devices.onClose(); this.#devices.changed();
    }
}
