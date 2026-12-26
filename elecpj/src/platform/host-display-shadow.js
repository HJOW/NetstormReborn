// CPP 호스트 화면(메인 메뉴·배경 GIF·인트로 영상)이 Gump 등록부에 만드는 노드를 Electron에서도 같은 순서·크기로 등록하는 그림자 노드 모듈이다.
// 사용: `new HostDisplayShadow(app)` → `composeMainMenu()`(메뉴 부모+돌 버튼8+배경8을 현재 루트 아래에 만든다).
// 그림자 노드는 그리기·입력에 개입하지 않는 기본 Gump(크기만 CPP와 같음)이며 실제 화면은 기존 웹 메뉴가 계속 그린다.
// (2026-12-22 WB EL-9-74: CPP 생성 순서 추적으로 확정된 serial 36 차이를 등록 노드로 맞추기 위해 추가)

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
        for (let index = 0; index < buttons; index += 1) {
            const stone = root.createBase(0, 0, 0, 1, INERT); root.attach(stone, 0, 0, parent, 1);
            const background = root.createBase(0, STONE_BACKGROUND.width, STONE_BACKGROUND.height, 1, INERT); root.attach(background, 0, 0, stone, 1);
        }
        this.#menu = parent; return parent;
    }
    // CPP Uber 루트 생성 끝의 배경 GIF(`message`) 노드(너비·높이 0, flags 1)를 새 루트 아래에 하나 만든다. 배경 이름이 비어 있으면 만들지 않는다. 웹은 배경을 Canvas로 그려 실제 GIF 노드를 쓰지 않는다.
    openBackgroundGif(backgroundName) {
        if (!backgroundName || backgroundName[0] === 0) return 0;
        const root = this.#root(); if (!root) return 0;
        const rootToken = root.createState().entries[0];
        const gif = root.createBase(0, 0, 0, 1, INERT); root.attach(gif, 0, 0, rootToken, 0); return gif;
    }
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
