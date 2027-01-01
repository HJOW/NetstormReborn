// 실제 앱 키/문자 큐와 보호 IPC 파일을 사용해 NewFort 모달→다음 State 설치를 검사한다. 창은 열지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { createEditorExtensions } from '../src/platform/editor-runtime.js';
import { createGamePlatform } from '../../webpj/www/platform/game-platform.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { decodeNsmap, expandNsmap } from '../../webpj/www/editor/nsmap-document.js';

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
    const extensions = createEditorExtensions({ ...io.host, savedState, editorCatalog: { list: (input) => io.device.list(input) } }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    return { ...native, ...io, extensions, buttons };
}

// 실제 DOM keydown 경계가 가상키/문자를 같은40칸 입력 큐에 넣는다.
function key(app, value, code = 'Key' + value.toUpperCase()) { app._onKeyDown({ key: value, code, repeat: false, preventDefault() {} }); }

// 원문 Home/Shift-End 선택으로 기존 이름을 교체한다. Ctrl+A 같은 새 단축키를 만들지 않는다.
function replaceName(app, text) {
    key(app, 'Home', 'Home'); app._onKeyDown({ key: 'End', code: 'End', shiftKey: true, repeat: false, preventDefault() {} });
    // 이름은 실제 문자 큐에 입력하며 각 검사 이름은40칸 고리의 용량보다 짧다.
    for (const letter of text) key(app, letter, letter === ' ' ? 'Space' : 'Key' + letter.toUpperCase());
    key(app, 'Enter', 'Enter');
}

test('편집 이름 창의 직접 큐 사건은 길게 누르기 상태와 독립이다', (t) => {
    const { app, extensions } = scene(t); app._resetLongPressInput();
    app._runScriptCommand({ name: 'NewFort', argument: 0 }); extensions['input.frame'](app);
    const modal = app._mainMenu.dialog, point = modal.controlPoint('Cancel'); assert.ok(point);
    modal.pointerDown(point.x, point.y);
    assert.deepEqual(app._clientInputQueue.pop(false), { code: InputCode.leftButton, x: point.x, y: point.y });
    assert.equal(app._longPress.pending(), false); assert.deepEqual(app._longPress.tick(100000), []);
    modal.pointerUp(point.x, point.y);
    assert.deepEqual(app._clientInputQueue.pop(false), { code: (InputCode.leftButton | InputCode.release) >>> 0, x: point.x, y: point.y });
    assert.equal(app._longPress.active(), false); assert.equal(app._clientInputQueue.empty, true);
});

test('제품 NewFort 이름 입력과 같은 큐 ReadFort는 다음 Poll에서만 신규 World를 설치한다', (t) => {
    const s = scene(t), { app, extensions } = s;
    app._openTell('LOADLOADFORT'); assert.ok(app._mainMenu.dialog); const originalList = app._mainMenu.dialog; assert.equal(app._clientInputQueue.peek().code, 0x02000079);
    assert.equal(extensions['input.frame'](app), true); const token = extensions['input.dialog'](app);
    assert.ok(token); assert.equal(app._campaignInputDialogOpen(), token); assert.equal(app._campaignWorld, null);
    app._mainMenu.render(app._surface); assert.ok(app._surface.pixels.some((value) => value !== 0));
    // 큐 최대39칸보다 짧은 실제 입력을 한 프레임에 넣는다.
    for (const letter of 'Modal Fresh') key(app, letter, letter === ' ' ? 'Space' : 'Key' + letter.toUpperCase());
    key(app, 'Enter', 'Enter'); assert.equal(app._clientLocal.state().next[0], 0);
    assert.equal(extensions['input.frame'](app), true); assert.equal(app._clientLocal.state().next[0], 1); assert.equal(app._clientFort.pending(), 'Modal Fresh'); assert.equal(app._campaignWorld, null);
    assert.equal(extensions['input.dialog'](app), 0); assert.equal(app._mainMenu.dialog, null); assert.equal(originalList.closed, true); // 이름이 확정되면 뒤의 맵 목록 창도 함께 닫는다. (2027-01-01 EL-MAPLIST-1)
    assert.equal(extensions['state.poll'](app), true); assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._clientFort.current(), 'Modal Fresh'); assert.ok(s.files.work.exists('d/Modal Fresh.nsmap')); assert.equal(s.files.work.exists('d/Modal Fresh.fort'), false); assert.ok(fs.readdirSync(s.workRoot + '/d').includes('Modal Fresh.nsmap')); // 사용자가 쓴 대소문자를 지킨다.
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

test('제품 ReadFort는 일반 멀티 fort를 편집 State 예약 전에 거부한다', (t) => {
    const s = scene(t), { app, extensions } = s, fixture = fs.readFileSync(new URL('./fixtures/nb14-generated-multiplayer.fort', import.meta.url)), messages = [];
    s.files.work.writeAtomic('d/NB14Multiplayer.fort', fixture); const oldPending = Uint8Array.from(app._clientFort.pendingBytes());
    app._runScriptCommand = command => { messages.push(command); return true; };
    assert.equal(extensions['editor.command'](app, { name: 'ReadFort', argument: 'NB14Multiplayer' }), true);
    assert.equal(app._campaignWorld, null); assert.equal(app._clientLocal.state().next[0], 0); assert.deepEqual(app._clientFort.pendingBytes(), oldPending);
    assert.equal(messages.length, 1); assert.equal(messages[0].name, 'Warning');
});

test('제품 LeaveEditMode의 Cancel/No/Yes는 실제 Tell 단추와 같은 입력 큐에서 편집 유지 또는 다음3을 선택한다', (t) => {
    // 저장 선택을 직접 상태 쓰기로 대신하지 않고 원문 세 단추의 명령을 실행한다.
    for (const label of ['Cancel', 'No', 'Yes']) {
        const { app, extensions } = scene(t); app._gameData.set('intro', 1); app._gameData.set('WelcomeGiven', 1);
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld; app._openTell('LeaveEditMode'); const dialog = app._mainMenu.dialog, point = dialog.controlPoint(label); assert.ok(point);
        dialog.pointerDown(point.x, point.y); dialog.pointerUp(point.x, point.y);
        if (label === 'Cancel') { assert.equal(app._clientLocal.state().next[0], 0); assert.equal(app._campaignWorld, world); continue; }
        assert.equal(app._clientInputQueue.peek().code, 0x020000cb); assert.equal(app._clientLocal.state().next[0], 0);
        app._runCampaignInputFrame(); assert.equal(app._clientLocal.state().next[0], 3); assert.equal(app._campaignWorld, world);
        assert.equal(extensions['state.poll'](app), true); assert.equal(app._campaignWorld, null); assert.equal(extensions['state.poll'](app), true); assert.equal(app._clientLocal.state().phase[0], 4);
    }
});

test('제품 Save as는 같은 World의 전체 snapshot과 시나리오를 저장하고 새 fort를 실제 다시 연다', (t) => {
    const s = scene(t), { app, extensions } = s;
    extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app);
    app._runCampaignInputFrame(); // 원문 설치 후 예약된 AddIsland 등의 기존 큐를 실제 입력 부모가 먼저 소비한다.
    const world = app._campaignWorld, owner = app._clientGameplay.player.templateOwner, headers = app._clientTemplates.headers(), header = new DataView(headers.buffer, headers.byteOffset + owner * 20, 20);
    assert.ok(header.getUint32(0, true)); header.setUint32(8, 1, true);
    app._runScriptCommand({ name: 'NewFort', argument: 1 }); assert.equal(app._clientInputQueue.peek().y, 1); extensions['input.frame'](app);
    const token = extensions['input.dialog'](app); assert.equal(app._clientGump.node(token).fortMode, 1);
    replaceName(app, 'Saved Copy'); extensions['input.frame'](app);
    assert.equal(extensions['input.dialog'](app), 0); assert.equal(header.getUint32(8, true), 0); assert.equal(app._clientFort.current(), 'Saved Copy'); assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.equal(app._clientLocal.state().next[0], 0);
    const copy = decodeNsmap(s.files.peek('d/Saved Copy.nsmap')); assert.match(expandNsmap(copy, 'english'), /\[A\.\]/u); assert.ok(copy.fort.length > 1000); assert.equal(s.files.work.exists('d/Saved Copy.fort'), false); assert.equal(s.files.peek('d/TEST01.nsmap'), null); // 새 파일 하나에 지도와 시나리오가 들고 원래 맵은 바뀌지 않는다.
    extensions['editor.command'](app, { name: 'ReadFort', argument: 'Saved Copy' }); extensions['state.poll'](app); extensions['state.poll'](app);
    assert.notEqual(app._campaignWorld, world); assert.equal(app._clientFort.current(), 'Saved Copy'); assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._clientLocal.state().phase[0], 4);
    assert.deepEqual(fs.readFileSync(s.sourceRoot + '/d/TEST01.fort'), s.original);
});

test('Save as의 저장 실패는 이유를 알린 채 이름 창과 기존 World를 남기고 같은 입력으로 재시도한다', (t) => {
    const s = scene(t), { app, extensions } = s;
    extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app);
    app._runCampaignInputFrame(); // 실제 자연 프레임과 같이 설치 예약 명령 뒤에 사용자 Save as를 처리한다.
    const world = app._campaignWorld, owner = app._clientGameplay.player.templateOwner, headers = app._clientTemplates.headers(), header = new DataView(headers.buffer, headers.byteOffset + owner * 20, 20), writes = s.device.file.bind(s.device); let failing = true;
    header.setUint32(8, 1, true); s.device.file = (request) => { if (failing && request.op === 'writeAtomic' && request.path.endsWith('Conflicted.nsmap')) throw new Error('디스크가 가득 참'); return writes(request); }; // 새 파일을 쓰는 순간만 실패하게 한다.
    const warnings = [], run = app._runScriptCommand.bind(app); app._runScriptCommand = (command) => { if (command.name === 'Warning') warnings.push(command.argument); return run(command); };
    app._runScriptCommand({ name: 'NewFort', argument: 1 }); extensions['input.frame'](app); const token = extensions['input.dialog'](app);
    replaceName(app, 'Conflicted'); extensions['input.frame'](app);
    assert.equal(extensions['input.dialog'](app), token); assert.equal(header.getUint32(8, true), 0); assert.equal(app._campaignWorld, world); assert.equal(app._clientLocal.state().next[0], 0); assert.equal(s.files.work.exists('d/Conflicted.nsmap'), false); assert.match(warnings.at(-1), /not saved.*디스크가 가득 참/u);
    failing = false; key(app, 'Enter', 'Enter'); extensions['input.frame'](app);
    assert.equal(extensions['input.dialog'](app), 0); assert.equal(app._clientFort.current(), 'Conflicted'); assert.ok(s.files.work.exists('d/Conflicted.nsmap')); assert.equal(app._campaignWorld, world);
});

test('같은 실제 Editor의 메뉴막대는 Game/Edit/View/Options/About와 원문 저장·다리 하위를 만든다', (t) => {
    const { app, extensions } = scene(t);
    extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
    const bar = app._campaignProduction.ui.gameMenu(), token = bar.open(), root = app._clientGump;
    assert.deepEqual(bar.labels(token), ['Game', 'Edit', 'View', 'Options', 'About']);
    const edit = root.createState().entries[root.node(token).items[1].childId]; assert.deepEqual(bar.labels(edit), ['Save as...', 'Add Island', 'Scenario...', 'Set All Bridge']);
    assert.equal(bar.isOpen(), true); assert.equal(bar.close(), true); assert.equal(bar.isOpen(), false); assert.equal(app._campaignWorld.session().loaded, true);
    // 메뉴가 월드 입력 중에 올린 Native 명령도 실제 같은 입력 부모가 소비해야 한다. 다음 프레임 앞의 별도 처리를 요구하지 않는다.
    app._clientInputQueue.pushCommand(0x02000079, 0, 1); app._runCampaignInputFrame();
    const dialog = app._campaignInputDialogOpen(); assert.ok(dialog); assert.equal(root.node(dialog).fortMode, 1);
    const modal = app._mainMenu.dialog, cancel = modal.controlPoint('Cancel'); modal.pointerDown(cancel.x, cancel.y); modal.pointerUp(cancel.x, cancel.y); extensions['input.frame'](app);
    assert.equal(app._campaignInputDialogOpen(), 0); assert.equal(app._campaignWorld.session().loaded, true);
});

test('편집을 끝낼 때 저장할지 묻는 창은 한국어에서 번역문으로 나온다', (t) => {
    const { extensions } = scene(t), present = extensions['presentation.editor'], original = '<h2>{H2}Leave Edit Mode</h2>\n$Button=Yes,SaveGoMain,1\n';
    assert.match(present(original, 'LeaveEditMode', 'korean'), /편집 모드 나가기[^]*\$Button=예,SaveGoMain,1\n\$Button=아니오,SaveGoMain,0\n\$Button=취소,DoNothing,0/u); for (const language of ['english', 'japanese']) assert.equal(present(original, 'LeaveEditMode', language), original); // 다른 언어는 번역 파일의 본문을 쓴다.
});
