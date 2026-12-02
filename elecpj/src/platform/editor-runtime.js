// 실제 Edit 목록/ReadFort와 같은 앱의 Native State Poll을 연결한다. 파일 장치는 첫 선택 때만 만든다.
import { createEditorCatalogExtensions } from './editor-catalog.js';
import { createEditorFiles } from './editor-files.js';
import { NetstormEditorState } from '../editor/netstorm-editor-state.js';
import { NetstormEditorNameUi } from '../editor/netstorm-editor-name-ui.js';
import { EditorGameMenus } from '../editor/editor-game-menus.js';
import { SAVE_GO_MAIN } from '../editor/editor-save-go-main.js';

// 목록만 제공하는 호스트는 기존 목록 기능을 유지한다. 실제 파일/저장 장치가 있는 호스트만 편집 진입을 제공한다.
export function createEditorExtensions(host) {
    const catalog = createEditorCatalogExtensions(host);
    if (typeof host?.editorFiles?.root !== 'function' || typeof host?.savedState?.path !== 'function') return catalog;
    const states = new WeakMap(); // 앱별 장기 Native owner이며 별도 전역 World/Player를 만들지 않는다.
    // 첫 ReadFort까지 파일 root/카탈로그/State 분배기를 만들지 않는다.
    const state = (app) => {
        let current = states.get(app);
        if (!current) {
            const files = createEditorFiles(host), native = new NetstormEditorState(app, files, host.savedState);
            current = { state: native, nameUi: new NetstormEditorNameUi(app, files, (name) => native.request(name), { header: () => native.fortNameHeader(), setName: (name) => native.saveAs(name) }), audioTask: null, error: null }; states.set(app, current);
        }
        return current;
    };
    return { ...catalog,
        'editor.command': (app, command) => {
            if (catalog['editor.command']?.(app, command)) return true;
            const name = String(command.name).toLowerCase();
            if (name === 'newfort') { state(app).nameUi.queue(command.argument ?? 0); return true; }
            if (name === 'savegomain') { app._clientInputQueue.pushCommand(SAVE_GO_MAIN, 0, Number(command.argument) >>> 0); return true; }
            if (name !== 'readfort') return false;
            state(app).state.request(String(command.argument ?? '')); return true;
        },
        // 같은 입력 단계와 문자/붙여넣기 경계만 빌린다. World/Guide를 만들어 모달을 가장하지 않는다.
        'input.dialog': (app) => states.get(app)?.nameUi.current() ?? 0,
        'input.frame': (app) => states.get(app)?.nameUi.frame() ?? false,
        // 메뉴가 월드 입력 도중 예약한 명령은 같은 루프가 꺼낸 뒤 실행한다. 미선택 사건은 기존 부모에 남긴다.
        'input.command': (app, event) => {
            const code = (event.code & 0x03ffffff) >>> 0;
            if (code === SAVE_GO_MAIN && app._clientGameplay.world.editor) return () => state(app).state.saveGoMain(event);
            return code === 0x02000079 || code === 0x020000ca ? () => state(app).nameUi.command(event) : null;
        },
        // 같은 실제 Editor만 추가 부모를 쓴다. Save as/메인 메뉴 복귀를 활성화하고 미연결 편집 명령은 기존 가용성 판정을 지킨다.
        'gameMenu.parents': (app, hooks) => {
            if (!app._clientGameplay.world.editor) return null;
            return new EditorGameMenus({ ...hooks, global: (address) => address === 0x59507c ? app._clientGameplay.denyAscend().value : hooks.global(address),
                editorEnabled: (code) => code === 0x02000079 || code === 0x02000095 || (code === 0x02000094 && hooks.enabled(code)) });
        },
        'state.poll': (app) => {
            const current = states.get(app); if (!current) return false;
            if (current.error) throw current.error;
            if (!app._clientSoundPlayer) {
                if (![1, 2].includes(app._clientLocal.state().next[0])) return false;
                // 웹 음향의 실제 비동기 준비가 끝날 때까지 같은 next 요청을 보존한다. Game/State 효과를 먼저 실행하지 않는다.
                current.audioTask ??= app._prepareCampaignAudio().catch((error) => { current.error = error; });
                return true;
            }
            return current.state.poll();
        },
    };
}
