// 실제 앱 키/문자 큐와 보호 IPC 파일을 사용해 NewFort 모달→다음 State 설치를 검사한다. 창은 열지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { createEditorExtensions } from '../src/platform/editor-runtime.js';
import { createGamePlatform } from '../../webpj/www/platform/game-platform.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';

// 고정 사용자 파일의 실제 main 장치다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

// DOM 부착만 관측하고 실제 Root/입력/메뉴/World/파일은 제품 본문을 실행한다.
function scene(t) {
    let app; t.after(() => app?._releaseCampaignWorld()); // 실제 HUD를 Root보다 먼저 반납한다.
    const native = netstormEditorClientScene(t), io = editorFileIpcScene(t), buttons = []; app = native.app;
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280;
    app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute() {}, addEventListener() {}, removeEventListener() {}, getBoundingClientRect: () => ({ width: 70 }), remove() { buttons.splice(buttons.indexOf(this), 1); } });
    app._root.appendChild = (button) => buttons.push(button);
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._clientLocal.state().phase[0] = 3;
    const savedState = new SavedStateFile(io.metadataRoot); t.after(() => savedState.dispose());
    const extensions = createEditorExtensions({ ...io.host, savedState, editorCatalog: { list: (input) => io.device.list(input) } }); app.platform = createGamePlatform({ extensions });
    return { ...native, ...io, extensions, buttons };
}

// 실제 DOM keydown 경계가 가상키/문자를 같은40칸 입력 큐에 넣는다.
function key(app, value, code = 'Key' + value.toUpperCase()) { app._onKeyDown({ key: value, code, repeat: false, preventDefault() {} }); }

test('제품 NewFort 이름 입력과 같은 큐 ReadFort는 다음 Poll에서만 신규 World를 설치한다', (t) => {
    const s = scene(t), { app, extensions } = s;
    app._openTell('LOADLOADFORT'); assert.ok(app._mainMenu.dialog); const originalList = app._mainMenu.dialog; assert.equal(app._clientInputQueue.peek().code, 0x02000079);
    assert.equal(extensions['input.frame'](app), true); const modal = app._mainMenu.dialog, token = extensions['input.dialog'](app);
    assert.ok(token); assert.equal(app._campaignInputDialogOpen(), token); assert.equal(app._campaignWorld, null);
    app._mainMenu.render(app._surface); assert.ok(app._surface.pixels.some((value) => value !== 0));
    // 큐 최대39칸보다 짧은 실제 입력을 한 프레임에 넣는다.
    for (const letter of 'Modal Fresh') key(app, letter, letter === ' ' ? 'Space' : 'Key' + letter.toUpperCase());
    key(app, 'Enter', 'Enter'); assert.equal(app._clientLocal.state().next[0], 0);
    assert.equal(extensions['input.frame'](app), true); assert.equal(app._clientLocal.state().next[0], 1); assert.equal(app._clientFort.pending(), 'Modal Fresh'); assert.equal(app._campaignWorld, null);
    assert.equal(extensions['input.dialog'](app), 0); assert.notEqual(app._mainMenu.dialog, modal); assert.equal(app._mainMenu.dialog, originalList);
    assert.equal(extensions['state.poll'](app), true); assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._clientFort.current(), 'Modal Fresh'); assert.ok(s.files.work.exists('d/Modal Fresh.fort'));
    assert.equal(extensions['state.poll'](app), true); assert.equal(app._clientLocal.state().phase[0], 4);
});

test('제품 중복 이름은 실제 NameRequired 위에 머물고 확인·취소 뒤 같은 목록으로 복귀한다', (t) => {
    const s = scene(t), { app, extensions } = s; app._openTell('Credits'); const previous = app._mainMenu.dialog;
    app._clientFort.currentBytes().set(new TextEncoder().encode('TEST01\0'));
    app._runScriptCommand({ name: 'NewFort', argument: 0 }); extensions['input.frame'](app); const modal = app._mainMenu.dialog, token = extensions['input.dialog'](app);
    // 반복 크기 변경도 같은 형제 체인을 보존하고 가린 목록까지 실제 크기로 맞춘다.
    for (const [width, height] of [[1024, 768], [1280, 720], [1024, 768]]) { app._clientGump.resize(width, height); app._mainMenu.resize(width, height); const bounds = app._clientGump.collection().bounds(token); assert.ok(Math.abs((bounds.left + bounds.right) / 2 - width / 2) <= 1); assert.doesNotThrow(() => app._clientGump.blockingPopups()); assert.equal(previous.screen.width, width); }
    key(app, 'Enter', 'Enter'); extensions['input.frame'](app);
    assert.equal(extensions['input.dialog'](app), token); assert.equal(app._clientLocal.state().next[0], 0); assert.equal(app._campaignWorld, null);
    const ok = modal.controlPoint('OK'); assert.ok(ok); modal.draw(app._surface); modal.pointerDown(ok.x, ok.y); modal.pointerUp(ok.x, ok.y); extensions['input.frame'](app);
    const cancel = modal.controlPoint('Cancel'); assert.ok(cancel); modal.pointerDown(cancel.x, cancel.y); extensions['input.frame'](app); modal.pointerUp(cancel.x, cancel.y); extensions['input.frame'](app);
    assert.equal(extensions['input.dialog'](app), 0); assert.equal(app._mainMenu.dialog, previous); assert.equal(app._campaignWorld, null); assert.deepEqual(s.files.source.tryRead('d/TEST01.fort'), new Uint8Array(s.original));
});

test('제품 이름 모달 밖의 입력 큐는 그대로 두며 생성 전 mode1을 거부한다', (t) => {
    const { app, extensions } = scene(t); app._clientInputQueue.push(InputCode.leftButton, 1, 2);
    assert.equal(extensions['input.frame'](app), false); assert.equal(app._clientInputQueue.size, 1); assert.equal(extensions['input.dialog'](app), 0);
    assert.throws(() => app._runScriptCommand({ name: 'NewFort', argument: 1 }), /Save as/); assert.equal(app._clientInputQueue.size, 1); assert.equal(app._campaignWorld, null);
});
