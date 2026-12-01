// 실제 Edit 목록/ReadFort와 같은 앱의 Native State Poll을 연결한다. 파일 장치는 첫 선택 때만 만든다.
import { createEditorCatalogExtensions } from './editor-catalog.js';
import { createEditorFiles } from './editor-files.js';
import { NetstormEditorState } from '../editor/netstorm-editor-state.js';

// 목록만 제공하는 호스트는 기존 목록 기능을 유지한다. 실제 파일/저장 장치가 있는 호스트만 편집 진입을 제공한다.
export function createEditorExtensions(host) {
    const catalog = createEditorCatalogExtensions(host);
    if (typeof host?.editorFiles?.root !== 'function' || typeof host?.savedState?.path !== 'function') return catalog;
    const states = new WeakMap(); // 앱별 장기 Native owner이며 별도 전역 World/Player를 만들지 않는다.
    // 첫 ReadFort까지 파일 root/카탈로그/State 분배기를 만들지 않는다.
    const state = (app) => {
        let current = states.get(app);
        if (!current) { current = { state: new NetstormEditorState(app, createEditorFiles(host), host.savedState), audioTask: null, error: null }; states.set(app, current); }
        return current;
    };
    return { ...catalog,
        'editor.command': (app, command) => {
            if (catalog['editor.command']?.(app, command)) return true;
            if (String(command.name).toLowerCase() !== 'readfort') return false;
            state(app).state.request(String(command.argument ?? '')); return true;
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
