// 실제 편집 World/보호 workspace/Client Gump의 페이지·입력·저장과 수명 관문을 검사한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
import { NetstormEditorScenarioUi } from '../../webpj/www/editor/netstorm-editor-scenario-ui.js';
import { expandNsmap, encodeNsmap, decodeNsmap } from '../../webpj/www/editor/nsmap-document.js';
import { ScenarioDocument } from '../../webpj/www/editor/scenario-document.js';
import { NetstormEditorMaps } from '../../webpj/www/editor/netstorm-editor-maps.js';
import { EditorScenarioModel } from '../../webpj/www/editor/editor-scenario-model.js';
import { EditorScenarioCommand as Command } from '../../webpj/www/editor/editor-scenario-controller.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { EDITOR_TEST_BATTLE } from '../../webpj/www/editor/editor-test-battle.js';

// 실제 사용자 파일 main 장치를 빌리며 Electron 창/프레임 루프는 시작하지 않는다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 실제 앱 설치의 외부 DOM 메뉴 버튼만 제공한다. World/파일/입력/글자 계산은 제품 코드다.
function scene(t) {
    const io = editorFileIpcScene(t), native = netstormEditorClientScene(t), { app } = native;
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280;
    app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => {} }); app._root.appendChild = () => {};
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._clientLocal.state().phase[0] = 3;
    const saved = new SavedStateFile(io.metadataRoot), maps = new NetstormEditorMaps(app, io.files), state = new NetstormEditorState(app, io.files, saved, { maps }); t.after(() => saved.dispose());
    state.request('TEST01'); state.poll(); state.poll(); app._runCampaignInputFrame();
    const ui = new NetstormEditorScenarioUi(app, maps, () => state.fortNameHeader(), () => ui.save()), model = () => new EditorScenarioModel(ScenarioDocument.fromUtf8(expandNsmap(maps.store.document, 'english'))), stored = () => io.files.peek('d/TEST01.nsmap'); // 저장한 시나리오와 nsmap 바이트를 읽는다.
    return { ...io, ...native, state, ui, maps, model, stored, workspace: io.files };
}
// 실제 현재 메뉴/버튼 좌표를 같은 입력 큐의 마우스 누름/뗌으로 선택한다.
function click(s, label) {
    const point = s.ui.controlPoint(label); assert.ok(point, label); Object.assign(s.app._input.pointer, { x: point.x, y: point.y, inside: true });
    s.app._clientInputQueue.push(InputCode.leftButton, point.x, point.y); s.app._clientInputQueue.push((InputCode.leftButton | InputCode.release) >>> 0, point.x, point.y); s.ui.frame();
}
// 사용자 입력과 같은 전체 지우기/문자/Enter 사건으로 값을 적용한다.
function enter(s, value) {
    const queue = s.app._clientInputQueue; queue.push((InputCode.control | 8) >>> 0, 0, 0);
    for (const letter of value) queue.push(letter.charCodeAt(0), 0, 0); // 실제40칸 큐 안의 짧은 편집 입력이다.
    queue.push(13, 0, 0); s.ui.frame();
}

test('실제 Scenario 페이지/마우스/문자 입력은 같은 보류 문서를 저장하고 재열기한다', (t) => {
    const s = scene(t), { app, ui } = s;
    try {
        ui.event({ code: Command.Open, x: 0, y: 0 }); assert.ok(ui.current()); click(s, 'Player start'); click(s, 'myStartMoney'); enter(s, '9876'); click(s, 'myTech'); enter(s, 'sunWalker;windBattery');
        click(s, 'Back'); ui.event({ code: Command.Page, x: 0, y: 12 }); click(s, 'Name'); enter(s, 'Enemy UI'); click(s, 'AllyList'); enter(s, '1;3');
        click(s, 'Back'); click(s, 'Save changes'); assert.equal(ui.current(), 0);
        const model = s.model(); assert.equal(model.player().startingMoney, 9876); assert.equal(model.player().technology.effective, 'sunWalker;windBattery'); assert.equal(model.ai(2).fields.get('Name').effective, 'Enemy UI'); assert.equal(model.ai(2).allyMask & 10, 10);
        ui.event({ code: Command.Open, x: 0, y: 0 }); click(s, 'Player start'); click(s, 'myStartMoney'); enter(s, '4321'); ui.event({ code: 27, x: 0, y: 0 }); assert.equal(ui.current(), 0); assert.equal(s.model().player().startingMoney, 9876);
        assert.equal(app._campaignWorld.session().loaded, true);
    } finally { ui.dispose(); s.state.dispose(); }
});

test('실제 Scenario 입력 거부/필드 Cancel·World 반납은 보류 문서와 원본을 보존한다', (t) => {
    const s = scene(t), ui = s.ui;
    try {
        ui.event({ code: Command.Open, x: 0, y: 0 }); click(s, 'Player start'); click(s, 'myStartMoney'); const token = ui.current(); enter(s, '2147483648'); assert.equal(ui.current(), token);
        click(s, 'Cancel'); assert.notEqual(ui.current(), token); ui.event({ code: Command.Discard, x: 0, y: 0 }); assert.equal(ui.current(), 0); assert.equal(s.stored(), null);
        ui.event({ code: Command.Open, x: 0, y: 0 }); ui.dispose(); assert.equal(ui.current(), 0); assert.throws(() => ui.openPage(0), /설치 완료/u); assert.equal(s.stored(), null);
    } finally { ui.dispose(); s.state.dispose(); }
});

// State가 실제로 소유한 Scenario 입력창에 짧은 문자 사건만 전달한다. 별도 문서나 controller를 만들지 않는다.
function stageField(s, field, value) {
    s.state.scenarioEvent({ code: Command.Edit, x: 0, y: field });
    const queue = s.app._clientInputQueue; queue.push((InputCode.control | 8) >>> 0, 0, 0);
    for (const letter of value) queue.push(letter.charCodeAt(0), 0, 0); // 실제40칸 입력 고리 안에서만 편집한다.
    queue.push(13, 0, 0); s.state.scenarioFrame();
}

test('Test Battle은 같은 State의 저장하지 않은 시나리오를 Guide 생성 전에 저장한다', (t) => {
    const s = scene(t), { app, state } = s;
    try {
        state.scenarioEvent({ code: Command.Open, x: 0, y: 0 }); stageField(s, 4, '7654'); stageField(s, 5, 'sunWalker;windBattery'); stageField(s, 65, '3210'); stageField(s, 69, '1;3');
        assert.equal(s.stored(), null);
        const world = app._campaignWorld; assert.equal(state.testBattle({ code: EDITOR_TEST_BATTLE, x: 0, y: 0 }), true);
        const model = s.model();
        assert.equal(model.player().startingMoney, 7654); assert.equal(model.player().technology.effective, 'sunWalker;windBattery'); assert.equal(model.ai(2).fields.get('StartMoney').effective, '3210'); assert.equal(model.ai(2).allyMask & 10, 10);
        const current = app._clientGuide.current(); assert.equal(current.runtime.mode64, 1); assert.equal(current.script.get('myStartMoney'), '7654'); assert.equal(current.script.get('ai2StartMoney'), '3210'); assert.equal(app._campaignWorld, world);
        app._clientGuide.run(); app._clientGuide.run(); assert.equal(app._clientLocal.state().next[0], 7);
    } finally { s.ui.dispose(); app._clientGuide.close(); state.dispose(); }
});

test('Test Battle의 시나리오 충돌은 Guide/World 전환 없이 보류 편집을 유지하고 재시도한다', (t) => {
    const s = scene(t), { app, state } = s, file = s.workspace.resolve('d/TEST01.nsmap'); s.maps.store.save(); const before = fs.readFileSync(file);
    try {
        state.scenarioEvent({ code: Command.Open, x: 0, y: 0 }); stageField(s, 4, '7654');
        fs.writeFileSync(file, Buffer.concat([before, Buffer.from('\n')]));
        const world = app._campaignWorld, token = state.scenarioDialog(); state.testBattle({ code: EDITOR_TEST_BATTLE, x: 0, y: 0 });
        assert.equal(app._clientGuide.current(), null); assert.equal(app._campaignWorld, world); assert.equal(app._clientLocal.state().next[0], 0); assert.equal(state.scenarioDialog(), token); assert.equal(fs.readFileSync(file).length, before.length + 1); assert.ok(app._mainMenu.dialog); app._mainMenu.setDialog(null);
        fs.writeFileSync(file, before); state.testBattle({ code: EDITOR_TEST_BATTLE, x: 0, y: 0 });
        assert.equal(s.model().player().startingMoney, 7654); assert.equal(app._clientGuide.current().runtime.mode64, 1);
    } finally { s.ui.dispose(); app._clientGuide.close(); state.dispose(); }
});

test('실제 화면에서 만든 메시지는 그 화면으로 이어지고 새 문구가 저장한 파일에 남는다', (t) => {
    const s = scene(t), { ui } = s;
    try {
        ui.event({ code: Command.Open, x: 0, y: 0 }); click(s, 'Messages'); click(s, 'Add a message'); click(s, 'Seconds'); enter(s, '45'); assert.ok(ui.controlPoint('Back')); click(s, 'Text:'); click(s, 'Edit text'); const token = ui.current(); assert.ok(token);
        s.app._clientInputQueue.push((InputCode.control | 8) >>> 0, 0, 0); for (const letter of 'Hurry') s.app._clientInputQueue.push(letter.charCodeAt(0), 0, 0); ui.frame(); const ok = ui.controlPoint('OK'); Object.assign(s.app._input.pointer, { x: ok.x, y: ok.y, inside: true }); s.app._clientInputQueue.push(InputCode.leftButton, ok.x, ok.y); s.app._clientInputQueue.push((InputCode.leftButton | InputCode.release) >>> 0, ok.x, ok.y); ui.frame(); // 여러 줄 입력은 실제 OK 단추로 확정한다.
        ui.event({ code: Command.Save, x: 0, y: 0 }); assert.equal(ui.current(), 0); const saved = decodeNsmap(s.stored()); assert.match(expandNsmap(saved, 'english'), /\[@45\]\nHurry\n\$Button=/u); assert.deepEqual(new Uint8Array(s.stored()), encodeNsmap(saved));
    } finally { ui.dispose(); s.state.dispose(); }
});
