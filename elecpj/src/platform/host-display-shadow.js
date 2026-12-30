// CPP 호스트 화면(메인 메뉴·배경 GIF·인트로 영상)이 Gump 등록부에 만드는 노드를 Electron에서도 같은 순서·크기로 등록하는 그림자 노드 모듈이다.
// 사용: `new HostDisplayShadow(app)` → `composeMainMenu()`(메뉴 부모+돌 버튼8+배경8을 현재 루트 아래에 만든다).
// 그림자 노드는 그리기·입력에 개입하지 않는 기본 Gump(크기만 CPP와 같음)이며 실제 화면은 기존 웹 메뉴가 계속 그린다.
// 전투 결과 화면(State6)의 배경만은 웹 메뉴가 그리지 않으므로 `openBackgroundGif(name, true)`가 만든 노드가 직접 그린다.
// (2026-12-22 WB EL-9-74: CPP 생성 순서 추적으로 확정된 serial 36 차이를 등록 노드로 맞추기 위해 추가)

import { decodeBackgroundGif } from '../../../webpj/www/assets/gif.js'; // 승리·패배 그림의 첫 프레임 해독이다.
import { titlePosition } from '../../../webpj/www/ui/main-menu.js'; // 메인 메뉴와 같은 가운데 위치 계산이다.
import { nameDrawImage } from '../../../webpj/www/render/draw-observer.js'; // 향상된 에셋 층에 그림의 출처를 알린다.

// 메인 메뉴가 화면 높이에 맞춰 둔 제목 그림의 배경 이름이다(대소문자 무시).
const TITLE_NAME = 'titlemenu';
// 현재 노드의 화면 표시 비트다.
const VISIBLE = 1;

// CPP `RawButtonControls::SetControls`가 만드는 돌 버튼 수와 배경 크기다(추적 serial 3~18, 배경 73x18).
const STONE_BUTTONS = 8;
const STONE_BACKGROUND = Object.freeze({ width: 73, height: 18 });
// 모든 그림자 노드의 입력 처리기다. 사건을 소비하지 않고 0을 돌려준다.
const INERT = () => 0;

// 앱마다 하나의 그림자 노드 소유자를 보관하는 표다(앱이 사라지면 함께 해제).
const OWNERS = new WeakMap();

// 현재 앱의 Gump 등록부에 그림자 노드를 만들고 수명을 보관한다.
export class HostDisplayShadow {
    // 소유 앱과 현재 살아 있는 메뉴 부모 토큰이다.
    #app; #menu = 0;
    // 그리는 배경이 있을 때 화면 크기 변경 뒤 다시 맞추는 함수다.
    #refit = null;
    // 앱의 Gump 루트 소유자를 빌린다.
    constructor(app) {
        if (!app) throw new TypeError('그림자 노드의 앱 필요');
        this.#app = app;
    }
    // 현재 등록부 루트 소유자를 돌려준다. 실제 Gump 등록부(createBase 제공)가 아직 없거나 시험용 대역이면 null이다(그림자 노드는 실제 등록부에만 둔다).
    #root() {
        const root = this.#app._clientGump;
        return root && typeof root.createBase === 'function' && typeof root.createState === 'function' ? root : null;
    }
    // 메뉴 부모가 살아 있는지 확인한다(삭제 표지 0x10000이면 죽은 것으로 본다).
    menuLive() {
        const root = this.#menu ? this.#root() : null, node = root ? root.node(this.#menu) : null;
        return Boolean(node) && !(node.flags & 0x10000);
    }
    // CPP `SetControls(mainMenuParent)` 생성 순서: 부모 1개, 이어서 돌 버튼과 그 배경을 8번 만든다.
    composeMainMenu() {
        if (this.menuLive()) return this.#menu;
        const root = this.#root(); if (!root) return 0;
        const rootToken = root.createState().entries[0];
        const parent = root.createBase(62, 0, 0, 1, INERT); root.attach(parent, 0, 0, rootToken, 0);
        // 인트로 영상이 있으면 CPP 메뉴도 Intro 단추를 하나 더 만든다. (2026-12-26 E3035)
        const buttons = STONE_BUTTONS + (this.#app.platform?.extensions?.invoke?.('intro.available', () => false, this.#app) ? 1 : 0);
        // 돌 단추 수만큼 단추와 배경 노드를 메뉴 아래에 만든다.
        for (let index = 0; index < buttons; index += 1) {
            const stone = root.createBase(0, 0, 0, 1, INERT); root.attach(stone, 0, 0, parent, 1);
            const background = root.createBase(0, STONE_BACKGROUND.width, STONE_BACKGROUND.height, 1, INERT); root.attach(background, 0, 0, stone, 1);
        }
        this.#menu = parent; return parent;
    }
    // 배경 이름의 현재 그림을 `{ image, color }`로 돌려준다. 제목은 메인 메뉴가 화면 높이에 맞춘 그림과 고해상도 RGB를 빌리고, 승리·패배 등은 게임 데이터의 원래 크기 GIF다. 파일이 없으면 CPP처럼 null이다. (2026-12-28 E3044)
    #picture(name) {
        const menu = this.#app._mainMenu;
        if (name.toLowerCase() === TITLE_NAME) return menu?.titleImage ? { image: menu.titleImage, color: menu.resources.titleColor ?? null } : null;
        const path = this.#app._gameData?.pathSpec('backgroundGifSpec', name), bytes = path ? this.#app._gameData.files.read(path) : null;
        return bytes ? { image: nameDrawImage(decodeBackgroundGif(bytes), path), color: null } : null;
    }
    // 그림 크기를 노드에 쓰고 화면 가운데로 옮긴다. 화면 크기가 바뀐 뒤 다시 불러도 된다. (2026-12-28 E3044)
    #placePicture(root, token, image) {
        const node = root.node(token), state = root.createState(), position = titlePosition(state.screenWidth, state.screenHeight, image);
        node.baseWidth = node.width = image.width; node.baseHeight = node.height = image.height; node.x = position.x; node.y = position.y;
    }
    // CPP Uber 루트 생성 끝의 배경 GIF(`message`) 노드(flags 1)를 새 루트 아래에 하나 만든다. 배경 이름이 비어 있으면 만들지 않는다.
    // visible이 거짓이면 크기 0의 등록 노드만 만든다(메인 메뉴는 웹 메뉴가 같은 배경을 Canvas로 그린다). 참이면 그림을 실제로 그리며 다음 루트 교체가 함께 반납한다. (2026-12-28 E3044: 전투 결과 창 뒤에 제목·승리·패배 그림이 나오지 않던 차이를 고치려고 visible 추가)
    openBackgroundGif(backgroundName, visible = false) {
        if (!backgroundName || backgroundName[0] === 0) return 0;
        const root = this.#root(); if (!root) return 0;
        const rootToken = root.createState().entries[0];
        this.#refit = null; const gif = root.createBase(0, 0, 0, VISIBLE, INERT); root.attach(gif, 0, 0, rootToken, 0);
        const end = backgroundName.indexOf(0), name = String.fromCharCode(...backgroundName.subarray(0, end < 0 ? backgroundName.length : end));
        let picture = visible ? this.#picture(name) : null; if (!picture) return gif;
        this.#placePicture(root, gif, picture.image);
        root.bindDraw(gif, (token, target) => {
            const position = root.collection().position(token), { image, color } = picture; // 현재 노드 위치에 색 번호를 원시 복사하고 제목이면 고해상도 색을 덧놓는다.
            target.rawBitmap(image.indices, image.width, 0, { x: image.width, y: image.height }, position, { left: -0x80000000, top: -0x80000000, right: 0x7fffffff, bottom: 0x7fffffff });
            if (color) target.title(color, position, image.height);
        });
        const placed = { width: root.createState().screenWidth, height: root.createState().screenHeight }; // 그림을 맞춘 화면 크기다.
        // 화면 크기가 바뀌면 새 높이에 맞춘 그림으로 바꾸고 다시 가운데에 놓는다. 그림 노드가 반납됐으면 거짓이다.
        this.#refit = () => {
            const state = root.createState(), node = this.#root() === root ? root.node(gif) : null; if (!node || (node.flags & 0x10000)) return false;
            if (placed.width === state.screenWidth && placed.height === state.screenHeight) return true;
            const next = this.#picture(name); if (next) { picture = next; this.#placePicture(root, gif, next.image); this.#app._clientRenderer?.invalidateAll(); }
            placed.width = state.screenWidth; placed.height = state.screenHeight; return true;
        };
        return gif;
    }
    // 그리는 배경이 있으면 바뀐 화면 크기에 맞춘다. 매 State 폴링에서 부르며 배경이 없거나 크기가 같으면 아무 일도 하지 않는다. (2026-12-28 E3044)
    followScreen() { if (this.#refit && !this.#refit()) this.#refit = null; }
    // CPP `RawMovieControls::Open`의 등록 노드(너비·높이 0, flags 1)를 현재 루트 아래에 하나 만든다. 실제 재생은 intro-movie.js가 맡고 이 노드는 다음 루트 교체가 함께 반납한다.
    openIntroMovie() {
        const root = this.#root(); if (!root) return 0;
        const rootToken = root.createState().entries[0];
        const movie = root.createBase(0, 0, 0, 1, INERT); root.attach(movie, 0, 0, rootToken, 0); return movie;
    }
}

// 앱의 그림자 노드 소유자를 처음 쓸 때 만들어 돌려준다.
export function hostDisplayShadow(app) {
    let owner = OWNERS.get(app);
    if (!owner) { owner = new HostDisplayShadow(app); OWNERS.set(app, owner); }
    return owner;
}
