// 실제 캠페인 World의 현재 마우스 폴링과 커서 옵션을 처리한다.
// 사용: new CampaignUserInput(world, config, services).updateCursor({ code, x, y }) / event(사건). 브라우저 장치 연결은 후속이다.
import { InputCode } from './input-queue.js';
import { queueProductionShortcut, PRODUCTION_BRIDGE_COMMAND, PRODUCTION_REPEAT_COMMAND } from './production-shortcuts.js';
import { dispatchSelectionKeyInput } from './client-input-commands.js';
import { gameMenuCommandValue } from './game-menu-commands.js';

// 방향키 한 번의 카메라 이동량(논리 화면 픽셀)이다. 해상도·FPS와 무관하게 키 사건당 같다(cpppj UserInput 의 cameraKeyStep). (2026-11-23 WB04-E1291)
export const ARROW_CAMERA_STEP = 32;
// 입력 코드(가상 키 << 16)별 방향키 이동 방향(dx, dy)이다. ←0x25 ↑0x26 →0x27 ↓0x28. 위·왼쪽은 음수이다. (2026-11-23 WB04-E1291)
export const ARROW_CAMERA_STEPS = new Map([[0x250000, [-ARROW_CAMERA_STEP, 0]], [0x260000, [0, -ARROW_CAMERA_STEP]], [0x270000, [ARROW_CAMERA_STEP, 0]], [0x280000, [0, ARROW_CAMERA_STEP]]]);

// UserInput.cpp의 커서 설정·폴링 앞단이며 World와 설정 소유자는 이 객체보다 오래 살아야 한다.
export class CampaignUserInput {
    // 실제 World와 원본 ReadInt 형식의 현재 설정을 빌린다.
    #world; #config; #services;
    // 생성할 때 현재 커서나 설정을 변경하지 않는다.
    constructor(world, config, services = {}) { this.#world = world; this.#config = config; this.#services = { ...services }; }

    // 명시 호스트의 메타 포인터를 현재 입력 수명에만 연결하고 교체된 장치를 지우지 않는다.
    bindMetaPointer(handler) { if (typeof handler !== 'function') throw new TypeError('메타 포인터의 실제 처리기 필요'); this.#services.metaPointer = handler; return () => { if (this.#services.metaPointer === handler) delete this.#services.metaPointer; }; }

    // 두 설정의 지역 기본값 0을 각각 읽고 같은 실제 커서 전역에 기록한다.
    readCursorOptions() {
        const snap = this.#config.readInt('cursorSnapToGrid', 0).value, cannotPlace = this.#config.readInt('cursorShowCannotPlace', 0).value;
        const cursor = this.#world.session().cursor(); cursor.snapToGrid.value = snap >>> 0; cursor.placement.placementFlags = cannotPlace >>> 0;
    }
    // 실제 정지 상태를 도달한 위치마다 다시 읽는다.
    #paused() { if (typeof this.#services.paused !== 'function') throw new Error('사용자 입력의 현재 정지 장치 미연결'); return this.#services.paused(); }
    // 생산·선택 명령은 같은 40칸 입력 큐에 signed 인자를 보존해 예약한다.
    #queue(command, first, second) { const queue = this.#services.queue; if (!queue || typeof queue.pushCommand !== 'function') throw new Error('사용자 입력의 실제 명령 큐 미연결'); queue.pushCommand(command, first | 0, second | 0); }
    // 메타 포인터가 결속됐고 Session이 커서 런타임 부재를 명시하는 경우만 참이다. 커서가 있는 메타는 원래 순서를 따른다. (E2770)
    #cursorMissing() { return Boolean(this.#services.metaPointer) && this.#world.session().hasCursorRuntimeForState?.() === false; }
    // 정지·활성 커서·생산·선택 키와 마우스를 원본 순서로 처리한다. 나머지 좌클릭은 명시 거부한다.
    event(event) {
        if ((event.code & InputCode.release) || this.#paused()) return null;
        // 메타 포인터가 결속되고 커서 런타임이 없는 World는 원문 metaInput처럼 게임 커서를 쓰지 않는다. (2026-12-18 E2770)
        const gameCursor = !this.#cursorMissing();
        // 게임 커서가 필요한데 Session이 아직 설치 전(메타 접속 중 등)이면 사건을 소비만 한다. 누름에 실행되는 진행 창 단추($ButtonInstant)가 창을 먼저 닫아도
        // 같은 누름이 큐에 남아 이 World로 오는데, 그때 커서를 읽으면 예외가 났다. 원본은 그 누름을 창이 소비한다. (2026-12-23 E2968 EL-9-36)
        if (gameCursor && this.#world.session().cursorReady?.() === false) return null;
        if (gameCursor) this.readCursorOptions();
        if (gameCursor && (!this.#services.metaPointer || !this.#world.session().cursorDropSettings().lockDepth) && this.#world.session().cursor().handleInput(event, this.#world.cursorRotationMode())) return null;
        // 11.01 방향키 카메라 이동: 활성 조각의 ←/→ 회전이 위에서 먼저 소비한 뒤 남은 방향키만 화면을 옮긴다. 누름·자동 반복마다 32논리픽셀을 목표에 누적한다(cpppj 1328). (2026-11-23 WB04-E1291)
        const step = ARROW_CAMERA_STEPS.get(event.code & 0x03ffffff);
        if (step) {
            const cameraKey = this.#services.cameraKey; if (typeof cameraKey !== 'function') throw new Error('사용자 입력의 방향키 카메라 장치 미연결');
            cameraKey(step[0], step[1]); return null;
        }
        const queue = (command, first, second) => this.#queue(command, first, second);
        if (queueProductionShortcut(event, this.#paused(), { command: () => PRODUCTION_BRIDGE_COMMAND, repeatCommand: () => PRODUCTION_REPEAT_COMMAND, queue })) return null;
        const selection = {
            paused: () => this.#paused(), command: (address) => { const value = gameMenuCommandValue(address); if (value === null) throw new Error('선택 키의 현재 메뉴 명령 누락'); return value; },
            localOwner: () => this.#world.session().localOwner(), queue,
            next: (add) => this.#world.selectNextUnit(add), priest: () => this.#world.selectPriest(queue),
        };
        if (dispatchSelectionKeyInput(event, selection)) return null;
        const key = (event.code >>> InputCode.virtualKeyShift) & 255;
        if (key >= 8) return null;
        const mouse = (event.code & 0x03ffffff) >>> 0;
        // 준비된 호스트만 같은 커서·단축키 처리 뒤 메타 포인터를 소비한다.
        if ((mouse === InputCode.leftButton || mouse === InputCode.rightButton) && this.#services.metaPointer?.(event)) return null;
        if (mouse === InputCode.rightButton) {
            if (this.#world.inputMode() !== 0) { this.#world.highlight(0); this.#world.resetSelection(); return null; }
            const session = this.#world.session(), force = (event.code & InputCode.control) && (this.#world.specialSelection() || session.editor()) ? 1 : 0;
            const picked = this.#world.pick(event.x, event.y, force);
            if (picked) {
                if (session.editor()) {
                    if (typeof this.#services.editorObjectMenu !== 'function') throw new Error('웹 제외 편집 객체 메뉴 미연결');
                    this.#services.editorObjectMenu(picked, event); return null; // 명시 편집 호스트가 실제 메뉴를 열고 같은 사건을 소비한다.
                }
                return picked;
            }
            if (!session.core().ownerMode.challenge || !session.playerKnown()) this.#world.resetSelection();
            return null;
        }
        if (mouse === InputCode.leftButton) {
            if (this.#world.inputMode() === 2 || this.#world.inputMode() === 5) {
                const force = (event.code & InputCode.control) && this.#world.specialSelection() ? 1 : 0;
                const picked = this.#world.pick(event.x, event.y, force);
                if (event.code & InputCode.shift) this.#world.extendSelection(picked, force);
                else this.#world.moveSelected(event.x, event.y, (x, y) => this.#queue(0x02000044, x, y));
                return null;
            }
            const takingObject = this.#world.inputMode() === 1; // 원문 모드 조회/단락 평가 순서를 유지하며 모드1만 명시 호스트에 위임한다.
            if (takingObject || this.#world.inputMode() === 6) {
                const take = takingObject ? this.#services.editorTakeObject : null; // 항해 모드6과 웹 기본값은 기존 미연결 경계를 보존한다.
                if (typeof take !== 'function') throw new Error('웹 제외 편집/항해 좌클릭 미연결');
                take(event); return null;
            }
            const control = (event.code & InputCode.control) !== 0, force = control && this.#world.specialSelection() ? 1 : 0;
            this.#world.selectFromPointer(this.#world.pick(event.x, event.y, force), force, control, event);
            return null;
        }
        return null;
    }
    // 현재 화면점을 먼저 보관하고 창 밖·잠금·활성 커서 순서로 원본 폴링을 분배한다.
    updateCursor(mouse) {
        this.#world.setMousePoint(mouse.x, mouse.y);
        if (mouse.code & InputCode.outside) return;
        if (this.#world.session().cursorDropSettings().lockDepth) { this.#world.updateMovementCursor(); return; }
        if (this.#cursorMissing()) return; // 커서 없는 메타에는 배치 커서 갱신이 없다. (E2770)
        if (!this.#services.metaPointer) this.readCursorOptions(); this.#world.session().cursor().update(mouse.x, mouse.y);
    }
}
