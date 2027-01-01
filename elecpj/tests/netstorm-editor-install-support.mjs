// 실제 앱·World·보호 IPC 파일의 공통 편집 checkpoint 시험 장면이다. 창/루프는 시작하지 않는다.
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { prepareNativeFortState } from '../../webpj/www/editor/native-fort-state.js';
import { makeNetstormEditorServices, makeNetstormEditorCheckpoint } from '../../webpj/www/editor/netstorm-editor-install.js';
import { CampaignGameWorld } from '../../webpj/www/core/campaign-game-world.js';
import { setPendingFortName } from '../../webpj/www/editor/fort-selection.js';

// 고정 사용자 저장 파일의 실제 main 장치를 창 없이 빌린다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

// 먼저 준비한 실제 앱을 같은 GameWorld/Client 서비스와 전체 workspace checkpoint에 연결한다.
export function netstormEditorInstallScene(t, name = 'TEST01', startup = 0, change = () => {}, appOptions = {}) {
    const io = editorFileIpcScene(t), native = netstormEditorClientScene(t, appOptions), { app, context, devices, editor } = native;
    app._gameData.set('startupStateCheck', startup); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default');
    setPendingFortName(app._clientFort.pendingBytes(), new TextEncoder().encode(name + '\0'), () => assert.fail('예상 밖 이름 진단'));
    context.local.state().current[0] = 1; context.local.state().phase[0] = 3; prepareNativeFortState(true, context, devices);
    const services = makeNetstormEditorServices(app, context), configure = services.worldInstall.configureOwner; let owner;
    services.worldInstall.configureOwner = (current) => { configure(current); owner = current; }; // 실제 World가 조립하는 같은 내부 owner만 후속 파일 장치에 빌린다.
    const world = new CampaignGameWorld(app._gameAssets, app._gameData.files, { sections: [] }, name, services, { x: 1280, y: 720 }); app._campaignWorld = world; context.gameplay.bindRuntimeOwner(world.session(), world);
    const savedState = new SavedStateFile(io.metadataRoot); t.after(() => savedState.dispose()); const controls = { editor, savedState }; change({ io, native, app, owner, controls });
    const install = makeNetstormEditorCheckpoint(app, owner, services.worldInstall.state, io.files, controls); t.after(() => install.dispose());
    return { ...io, ...native, owner, world, install, savedState };
}
