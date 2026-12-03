// 실제 Native State42의 제목 표시 동안 같은 상태 블록과 이미 고정한 Client 프레임을 보존한다. 시작 관문의 일반 제목 표시는 맡지 않는다.
import { NATIVE_TITLE_DEFERRED } from '../../../webpj/www/core/native-intro-state.js';
import { GamePalette } from '../../../webpj/www/assets/palette.js';

// 각 앱의 한 번의 제목 루프만 소유하며 World/Session을 대신 만들지 않는다.
const titles = new WeakMap();

// 현재 앱의 제목 장치를 조회한다. create가 참일 때만 실제 Native 선택에 쓸 장치를 만든다.
export function netstormNativeTitle(app, create = false) {
    let title = titles.get(app);
    if (!title && create) { title = new NetstormNativeTitle(app); titles.set(app, title); }
    return title;
}

// 같은 Client의 화면·커서·색표를 빌리고 비동기 종료 뒤 원문 State42 꼬리만 다시 실행하게 한다.
class NetstormNativeTitle {
    // 앱과 실제 블록의 수명, 대기/완료 단계, 중단된 프레임 보유 여부다.
    #app; #blocks = null; #saved = null; #phase = 'idle'; #suspended = false; #cursorHidden = false;
    // 생성만으로 파일·화면·상태를 건드리지 않는다.
    constructor(app) { this.#app = app; }
    // 같은 Native 제목의 완료 꼬리를 실행할 수 있는지 조회한다.
    completed() { return this.#phase === 'complete'; }
    // 제목 표시 중의 전용 프레임 루프인지 조회한다.
    waiting() { return this.#phase === 'waiting'; }
    // 이미 캡처한 주 프레임이 Poll 위치에서 멈췄음을 기록한다.
    suspendFrame() { if (!this.waiting()) throw new Error('Native 제목 대기 전 프레임 중단'); this.#suspended = true; }
    // 완료 뒤 한 번만 기존 캡처를 계속 사용한다. 게임 시각/번호를 다시 고정하지 않는다.
    continueCapture() { if (!this.completed() || !this.#suspended) return false; this.#suspended = false; return true; }
    // 원문 커서 표시 여부를 하드웨어/소프트웨어 양쪽 장치에 전달한다. 성공한 꼬리 끝에서만 상태 참조를 놓는다.
    cursor(show) {
        const app = this.#app;
        app.platform.extensions.invoke('presentation.cursorVisible', () => { throw new Error('Native 제목의 실제 커서 장치 없음'); }, Boolean(show));
        this.#cursorHidden = !show;
        app._cursorKey = null; app._applyCursor();
        if (show) { this.#phase = 'idle'; this.#blocks = this.#saved = null; }
    }
    // 선택된 실제 State42와 세 장의 제목 자산을 확인한 뒤 기존 제품 표시를 연다.
    begin() {
        const app = this.#app, blocks = app._clientLocal.state();
        if (this.#phase !== 'idle' || blocks.current[0] !== 42 || app._resources?.titleScreens?.length !== 3) throw new Error('Native 제목의 실제 State42/세 장 자산 계약');
        this.#blocks = blocks; this.#saved = blocks.current.slice(); this.#phase = 'waiting';
        app._enterTitleScreens(); return NATIVE_TITLE_DEFERRED;
    }
    // 클릭/키/세 장 만료 후 다음 Poll에 같은 전체144BYTE를 되돌린다. phase와 기존 World는 여기서 확정하지 않는다.
    finish() {
        if (!this.waiting()) return false;
        const app = this.#app, blocks = app._clientLocal.state();
        if (blocks !== this.#blocks || blocks.current[0] !== 42 || blocks.next[0]) throw new Error('Native 제목 완료의 같은 실제 State42 계약');
        blocks.next.set(this.#saved); this.#phase = 'complete'; app._setState('mainMenu'); return true;
    }
    // CPP의 fortPal→GamePalSpec 대입과 Screen.LoadPaletteFile(...,1)을 사용한다. Kencloud 전환/RNG는 호출하지 않는다.
    restorePalette() {
        console.info('init palette');
        const app = this.#app, pal = app._gameData.pathSpec('fortPal'), path = app._gameData.pathSpec('GamePalSpec', pal), bytes = app._gameData.files.read(path);
        if (!bytes) throw new Error('Native 제목 복구 팔레트 파일 없음:' + path);
        app._clientPaletteScreen.loadPalette(GamePalette.parse(bytes), 1);
    }
    // 앱 반납 때 보유 커서와 제목 참조를 놓는다. 정상 완료나 Native 상태 성공을 합성하지 않는다.
    dispose() {
        if (this.#cursorHidden) { this.#app.platform.extensions.invoke('presentation.cursorVisible', () => {}, true); this.#app._cursorKey = null; this.#app._applyCursor(); }
        this.#phase = 'idle'; this.#blocks = this.#saved = null; this.#suspended = false; titles.delete(this.#app);
    }
}
