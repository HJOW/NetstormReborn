// 같은 C++ 시작의 자산·보호 파일·Native 상태를 이미 원점을 준비한 실제 앱에 부착한다. 창/소켓을 열지 않는다.
import { createRequire } from 'node:module';
import { attachNetstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
import { netstormNativeTitle } from '../../webpj/www/editor/netstorm-native-title.js';
import { createSoftwareCursorExtensions } from '../src/platform/software-cursor.js';
import { requestInitialTitleBitmap } from '../../webpj/www/core/title-bitmap-lifetime.js';

const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js'); // 같은 임시 사용자 경로의 실제 고정 reader다.

// scope.after는 생성 역순 반납을 모으며 client는 검증된 E2199 입력의 고유 역할/owner다. Clock·난수·성공 상태는 쓰지 않는다.
export function attachCppRuntimeNativeScene(scope, app, client, devices = {}) {
    const index = client.owner - 1; if (!Number.isInteger(index) || index < 0 || index > 2) throw new Error('C++ 시작의 실제 owner 범위');
    const startupStateCheck = devices.startupStateCheck ?? 0; // 이관 cfg(E2199)는0이며 새 격리 실행은 해당 실행의 실제 초기 옵션을 명시한다.
    if (![0, 1].includes(startupStateCheck)) throw new TypeError('C++ 시작 복구 확인 옵션은 실제0/1이어야 합니다.');
    attachNetstormEditorClientScene(scope, app, { width: 1024, height: 768 });
    // 원래 수집기의 --set과 해당 실행의 초기 cfg다. 전투 뒤 저장 cfg를 부팅 상태로 대입하지 않는다.
    for (const [key, value] of Object.entries({ SCREENW: 1024, SCREENH: 768, WelcomeGiven: 1, autoDemo: 0, tellTips: 0, tracelevel: 1, startupStateCheck,
        registeredSubId: 0x610001 + index, lastMultiplayerFort: ['SceneHost', 'ScenePeer', 'SceneRemote'][index] })) app._gameData.set(key, value);
    const io = devices.io ?? editorFileIpcScene(scope), saved = devices.saved ?? new SavedStateFile(io.metadataRoot); if (!devices.saved) scope.after(() => saved.dispose());
    for (const [name, hook] of Object.entries(createSoftwareCursorExtensions())) if (!app.platform.extensions.has(name)) app.platform.extensions.register(name, hook); // 정식 호스트가 있으면 같은 실제 제공자를 보존한다.
    if (!app.platform.extensions.has('title.complete')) app.platform.extensions.register('title.complete', () => netstormNativeTitle(app)?.finish() ?? false);
    if (devices.prepareClient) devices.prepareClient(app); // 실제 LAN owner는 자산 뒤·Native 부모 앞에 생성/반납 순서를 등록한다.
    const state = devices.createState ? devices.createState(app) : new NetstormEditorState(app, io.files, saved); scope.after(() => state.dispose());
    requestInitialTitleBitmap(app._clientLocal.state().next); return state; // CPP 시작의 next42 요청만 수행하고 phase/current는 Poll이 쓴다.
}
