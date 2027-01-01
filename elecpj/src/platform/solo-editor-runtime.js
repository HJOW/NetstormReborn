// 단독 편집의 명령·입력·메뉴·반납을 게임의 호스트 확장 이름에 연결한다. 편집 상태와 이름 창은 호출자가 만들어 준다.
// 사용: const solo = createSoloEditorRuntime({ createState, host }); 호스트 확장 = { ...solo.entries, ...자기 것 }. 첫 편집 명령까지 상태를 만들지 않는다.
// LAN·메타·맵 목록·녹화 같은 호스트 기능은 host의 갈고리로만 끼운다. 이 파일과 여기서 닿는 모듈은 LAN 코드를 import하지 않는다.
// 웹 판에서도 쓸 수 있게 editor-runtime.js에서 나눴다. 사건을 묻는 순서는 나누기 전과 같다. (2027-01-01 E3088 WB-CMAP-1)
import { EditorGameMenus, EditorTestBattleGameMenus } from '../editor/editor-game-menus.js';
import { SAVE_GO_MAIN } from '../editor/editor-save-go-main.js';
import { DELETE_SAVED_STATE, dispatchSavedStateDelete } from '../editor/saved-state-delete-command.js';
import { InputCode } from '../../../webpj/www/core/input-queue.js';
import { dispatchObjectOwner, SET_OBJECT_OWNER_COMMAND } from '../../../webpj/www/core/object-owner-commands.js';
import { ADD_ISLAND_COMMAND, dispatchEditorIslandDialog } from '../editor/editor-island-dialog.js';
import { EDITOR_TEST_BATTLE } from '../editor/editor-test-battle.js';
import { EditorScenarioCommand, isEditorScenarioCommand } from '../editor/editor-scenario-controller.js';
import { prepareScenarioFonts } from '../editor/scenario-fonts.js';
import { netstormNativeTitle } from '../editor/netstorm-native-title.js';
import { nativeMainMenuActivityNow } from '../editor/native-main-menu-activity.js'; // 실제 메인 부모만 생성과 같은 벽시계로 Idle한다.
import { editorIceDeleteInput } from '../editor/ice-tower-delete-input.js';

// 원본 일반 입력의 전체 다리 품질 명령이다. y의 DWORD0/1/2는 Cracked/Normal/Hard다.
export const SET_ALL_BRIDGE = 0x020000d6;
// 원문 개별 Cracked/Normal/Hard 세 명령은 연속 ID이며 y는 메뉴가 보관한 SID다.
export const SET_BRIDGE_CRACKED = 0x02000125, SET_BRIDGE_NORMAL = 0x02000126, SET_BRIDGE_HARD = 0x02000127;

// 호스트가 끼울 수 있는 자리와 기본 동작이다. 주지 않은 자리는 아무 일도 하지 않는다. current는 앱의 편집 묶음이며 아직 없으면 undefined다. (2027-01-01 E3088 WB-CMAP-1)
const HOST_HOOKS = Object.freeze({
    beforeDispose: (_app) => {}, // 반납의 맨 앞이다. 편집 상태가 없어도 부른다.
    disposeParts: (_current) => {}, // 이름 창을 닫고 편집 상태를 반납하기 전이다.
    afterDispose: (_app) => {}, // 편집 상태를 반납한 뒤다.
    command: (_app, _command, _name) => false, // 대본·창의 명령이다. 처리했으면 참을 준다. 편집 명령보다 먼저 묻는다.
    readFort: null, // ReadFort를 편집 말고 다른 곳에 보낼 때 (app, name)으로 받는다. 보냈으면 참을 준다.
    dialogBeforeName: (_current) => 0, // 글자를 받을 모달의 토큰이다. 이름 창보다 앞과 뒤의 두 자리다.
    dialogAfterName: (_app, _current) => 0,
    frameFirst: (_app) => false, // 입력 단계의 맨 앞이다. 여기서 편집 상태가 생길 수 있어 그 뒤에 current를 읽는다. 참이면 이번 프레임의 입력을 모두 미룬다.
    busy: (_current) => false, // 메뉴의 명령 처리를 멈춰야 하는지다.
    menuCodes: Object.freeze([]), // World 없는 메뉴에서 호스트가 받을 명령 번호다.
    menuEvent: (_app, _event, _code) => {}, // menuCodes의 명령을 꺼낸 뒤 처리한다.
    frameBeforeName: (_app) => false, // 이름 창의 앞과 뒤에 입력을 받을 창이다.
    frameAfterName: (_app) => false,
    inputFirst: (_app, _event, _code) => null, // World 입력이다. 맡으면 나중에 실행할 함수를 준다. 편집 명령의 앞에 두 자리다.
    input: (_app, _event, _code) => null,
    menuParents: (_app, _hooks) => null, // 편집도 Test Battle도 아닐 때의 게임 메뉴 작성기다.
    ownsState: (_next) => false, // 소리 장치가 준비되기 전에 기다려야 할 다른 State 번호다.
});

// createState(app)는 { state, nameUi }와 호스트가 더 쓸 것을 담은 객체를 준다. 반환값의 current(app)는 만들지 않고 읽기만 하고, state(app)는 없으면 만든다.
export function createSoloEditorRuntime({ createState, host: given = {} }) {
    if (typeof createState !== 'function') throw new TypeError('단독 편집의 상태 공장이 필요합니다.');
    for (const name of Object.keys(given)) if (!Object.hasOwn(HOST_HOOKS, name)) throw new TypeError('알 수 없는 편집 연결 자리:' + name); // 잘못 적은 이름이 조용히 무시되지 않게 한다.
    const hooks_ = { ...HOST_HOOKS, ...given }, states = new WeakMap(); // 앱별 장기 Native owner이며 별도 전역 World/Player를 만들지 않는다.
    // 첫 실제 파일/편집 명령까지 root/카탈로그/State 분배기를 만들지 않는다.
    const state = (app) => { let current = states.get(app); if (!current) { current = { ...createState(app), audioTask: null, error: null }; states.set(app, current); } return current; };
    // 최종 Client 종료에서만 기존 소비자를 조회한다. 정리 때문에 새 파일/State를 생성하지 않는다.
    const assertCanDispose = (app) => { const current=states.get(app);current?.state.assertCanDispose();current?.nameUi.assertCanDispose(); };
    // 같은 Root의 모달과 실제 편집 World를 반납한 뒤에만 이전 Client 참조를 장부에서 제거한다.
    const dispose = (app) => { hooks_.beforeDispose(app);const current=states.get(app);if(!current)return;assertCanDispose(app);current.nameUi.close();hooks_.disposeParts(current);current.state.dispose();states.delete(app);hooks_.afterDispose(app); };
    // 뗌은 Native 파일 owner를 만들기 전 소비하며 누름일 때만 실제 장치를 선택한다.
    const deleteCommand = (app, event) => dispatchSavedStateDelete(event, () => state(app).state.deleteSavedState());
    // release/미허용 모드/선택0은 파일·World owner를 만들지 않는다. 선택된 가상 변경만 실제 편집 Session을 요구한다.
    const objectOwnerCommand = (app, event) => dispatchObjectOwner(event, app._clientKencloud.worldRedraw(), {
        editor: () => app._clientGameplay.world.editor, missionPost: () => app._clientGameplay.world.missionPost, selected: () => app._clientGameplay.selection.selected,
        owner: (sid, target) => {
            if (!app._clientGameplay.world.editor) throw new Error('일반 미션 후처리의 실제 owner 변경 Session 미연결');
            state(app).state.setObjectOwner(sid, target);
        }, follow: (sid) => state(app).state.followObjectOwner(sid),
    });
    // 게임이 부르는 이름별 구현이다. 호스트는 같은 이름을 덮어쓰지 말고 위의 갈고리로 끼운다.
    const entries = {
        // 명시 Native 시작 재생은 같은 지연 부모를 준비한다. next/phase/World/시각은 생성 때문에 앞당기지 않는다.
        'client.prepareNativeState': app => { state(app); },
        'client.assertCanDispose': assertCanDispose,
        'client.dispose': dispose,
        'client.prepareQuit': dispose,
        // 최초 시작 제목은 기존 경로에 남기고 실제 Native42가 보유한 표시/캡처만 계속한다.
        'title.complete': (app) => netstormNativeTitle(app)?.finish() ?? false,
        'mainMenu.activityNow': (app) => nativeMainMenuActivityNow(app), // 메인 부모가 현재 HUD에 있으면 실제 벽시계로 활동을 판정한다.
        'title.frameExclusive': (app) => netstormNativeTitle(app)?.waiting() ?? false,
        'title.suspendFrame': (app) => netstormNativeTitle(app)?.suspendFrame(),
        'frame.continueCapture': (app) => netstormNativeTitle(app)?.continueCapture() ?? false,
        'editor.command': (app, command) => {
            const name = String(command.name).toLowerCase();
            if (hooks_.command(app, command, name)) return true;
            if (name === 'newfort') { state(app).nameUi.queue(command.argument ?? 0); return true; }
            if (name === 'savegomain') { app._clientInputQueue.pushCommand(SAVE_GO_MAIN, 0, Number(command.argument) >>> 0); return true; }
            if (name === 'delstatefile') { app._clientInputQueue.pushCommand(DELETE_SAVED_STATE, 0, 0); return true; }
            if (name === 'setallbridge') { app._clientInputQueue.pushCommand(SET_ALL_BRIDGE, 0, Number(command.argument) | 0); return true; }
            if (name === 'setowner') { app._clientInputQueue.pushCommand(SET_OBJECT_OWNER_COMMAND, 0, Number(command.argument) | 0); return true; }
            if (name !== 'readfort') return false;
            if (!hooks_.readFort?.(app, String(command.argument ?? ''))) state(app).state.request(String(command.argument??'')); return true;
        },
        // 실제 창 검사용 조회다. 편집 상태를 새로 만들지 않는다. (2026-12-31 EL-NSMAP-4)
        'editor.scenarioView': (app, label = null) => states.get(app)?.state.scenarioView(label) ?? (label === null ? [] : null),
        // 같은 입력 단계와 문자/붙여넣기 경계만 빌린다. World/Guide를 만들어 모달을 가장하지 않는다.
        'input.dialog': (app) => { const current = states.get(app); return current?.state.scenarioDialog() || hooks_.dialogBeforeName(current) || current?.nameUi.current() || hooks_.dialogAfterName(app, current) || 0; },
        'input.frame': (app) => {
            if (hooks_.frameFirst(app)) return true;
            const current = states.get(app), queue = app._clientInputQueue; let handled = false;
            current?.state.moveIslandPointer(app._input.pointer.x | 0, app._input.pointer.y | 0); // 같은 실제 포인터 폴링으로 열린 섬 창의 미리보기만 갱신한다.
            if (current?.state.testBattleStarting()) return true; // 원문 LoadingMission 구간의 이전 Editor 입력은 새 Tutorial 장치를 요구하지 않는다.
            if (current?.state.scenarioFrame()) return true; // Scenario 확장 명령/ESC는 같은 입력 큐의 일반 모달보다 먼저 분배한다.
            if (!app._modPanel && !app._campaignWorld && !current?.nameUi.current() && queue) {
                // World 없는 메뉴도 같은 큐 머리의 목록/삭제/owner 명령을 원래 순서로 처리한다. Guide/Gump와 owner의 미선택 관문은 실제 Client에 맡긴다.
                while (!hooks_.busy(current) && queue.peek()) {
                    const code = (queue.peek().code & 0x03ffffff) >>> 0, extra = hooks_.menuCodes.includes(code); if (!extra && code !== DELETE_SAVED_STATE && code !== SET_OBJECT_OWNER_COMMAND) break; // 다른 명령은 원래 부모에 남긴다.
                    const event = queue.pop(false); if (extra) hooks_.menuEvent(app, event, code); else if (code === SET_OBJECT_OWNER_COMMAND) objectOwnerCommand(app, event); else deleteCommand(app, event); handled = true;
                }
            }
            return hooks_.frameBeforeName(app) || (states.get(app)?.nameUi.frame() ?? false) || hooks_.frameAfterName(app) || handled;
        },
        // 메뉴가 월드 입력 도중 예약한 명령은 같은 루프가 꺼낸 뒤 실행한다. 미선택 사건은 기존 부모에 남긴다.
        'input.command': (app, event) => {
            const code = (event.code & 0x03ffffff) >>> 0;
            const first = hooks_.inputFirst(app, event, code); if (first) return first;
            const iceDelete = editorIceDeleteInput(app, event); if (iceDelete) return iceDelete;
            const other = hooks_.input(app, event, code); if (other) return other;
            if (isEditorScenarioCommand(code)) return () => {
                if (event.code & InputCode.release || !app._clientGameplay.world.editor || !app._campaignWorld?.session().loaded) return;
                const current = state(app);
                if (code !== EditorScenarioCommand.Open || app._resources.fonts.unicode) { current.state.scenarioEvent(event); return; }
                const world = app._campaignWorld, map = app._clientFort.current(); // 준비 중 다른 맵/World로 옮기면 늦은 열기를 버린다.
                const live = () => app._campaignWorld === world && app._clientGameplay.world.editor && app._clientFort.current() === map; // 실패 안내도 같은 실제 수명에만 남긴다.
                current.scenarioFonts ??= prepareScenarioFonts(app).catch((error) => { current.scenarioFonts = null; throw error; });
                current.scenarioFonts.then(() => { if (live()) current.state.scenarioEvent(event); })
                    .catch((error) => { if (live()) app._runScriptCommand({ name: 'Warning', argument: error.message }); });
            };
            if (code === EDITOR_TEST_BATTLE && (app._clientGameplay.world.editor || app._clientGuide?.current()?.runtime.mode64 === 1)) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                state(app).state.testBattle(event);
            };
            if (code === ADD_ISLAND_COMMAND && app._clientGameplay.world.editor) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                dispatchEditorIslandDialog(event, () => state(app).state.openIslandWindow());
            };
            if (code === SET_OBJECT_OWNER_COMMAND) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                objectOwnerCommand(app, event);
            };
            if (code === DELETE_SAVED_STATE) return () => {
                // World 일반 명령은 원문 Guide/Gump 우선 전달을 거친다. 모달 우선 처리는 공유 입력 루프가 이미 수행한다.
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                deleteCommand(app, event);
            };
            if (code === SAVE_GO_MAIN && app._clientGameplay.world.editor) return () => state(app).state.saveGoMain(event);
            if (code === SET_ALL_BRIDGE && app._clientGameplay.world.editor) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                if (!(event.code & InputCode.release)) state(app).state.setAllBridgeQuality(event.y >>> 0);
                app._displayDirty = true;
            };
            if (code >= SET_BRIDGE_CRACKED && code <= SET_BRIDGE_HARD && app._clientGameplay.world.editor) return () => {
                if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
                if (!(event.code & InputCode.release)) state(app).state.setBridgeQuality(event.y >>> 0, code - SET_BRIDGE_CRACKED);
                app._displayDirty = true;
            };
            return code === 0x02000079 || code === 0x020000ca ? () => state(app).nameUi.command(event) : null;
        },
        // 같은 실제 Editor만 추가 부모를 쓴다. Save as/메인 메뉴 복귀를 활성화하고 미연결 편집 명령은 기존 가용성 판정을 지킨다.
        'gameMenu.parents': (app, hooks) => {
            if (!app._clientGameplay.world.editor) {
                if (app._clientGuide?.current()?.runtime.mode64 === 1) return new EditorTestBattleGameMenus({ ...hooks, editingMission: () => app._clientGuide?.current()?.runtime.mode64 === 1 });
                return hooks_.menuParents(app, hooks);
            }
            return new EditorGameMenus({ ...hooks, scenarioCommand: EditorScenarioCommand.Open, global: (address) => address === 0x59507c ? app._clientGameplay.denyAscend().value : hooks.global(address),
                // 원문 작성기의 고정 하위 제목은 실제 제품 표시 경계에서만 번역해 원문 관측 계약을 유지한다.
                submenu: (text, ...args) => hooks.submenu(text === 'Set All Bridge' ? app._resources.translate(text) : text, ...args),
                editorEnabled: (code) => code === EDITOR_TEST_BATTLE || code === 0x02000079 || code === 0x02000095 || code === ADD_ISLAND_COMMAND || code === SET_ALL_BRIDGE || (code === 0x02000094 && hooks.enabled(code)) });
        },
        'state.poll': (app) => {
            const current = states.get(app); if (!current) return false;
            if (current.error) throw current.error;
            if (!app._clientSoundPlayer) {
                const next = app._clientLocal.state().next[0]; if (next !== 1 && next !== 2 && !hooks_.ownsState(next)) return false;
                // 웹 음향의 실제 비동기 준비가 끝날 때까지 같은 next 요청을 보존한다. Game/State 효과를 먼저 실행하지 않는다.
                current.audioTask ??= app._prepareCampaignAudio().catch((error) => { current.error = error; });
                return true;
            }
            return current.state.poll();
        },
    };
    return { entries, state, current: (app) => states.get(app) };
}
