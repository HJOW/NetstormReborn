// 단독 편집 쪽 모듈이 LAN 없이 서는지 본다. 앞은 import 관계 검사이고, 뒤는 LAN 부품을 하나도 넣지 않은 조합으로 실제 맵을 편집하는 시험이다.
// 사용: node --test tests/solo-editor.test.mjs. 웹 판으로 옮길 모듈의 경계를 지킨다. (2027-01-01 E3088 WB-CMAP-1)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { ScriptStringRing } from '../../webpj/www/ui/script-command.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { attachNetstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { registerPacketSourceType } from '../src/editor/client-packet-sources.js';
import { EDITOR_TEST_BATTLE } from '../src/editor/editor-test-battle.js';
import { SoloEditorState } from '../src/editor/solo-editor-state.js';
import { NetstormEditorMaps } from '../src/editor/netstorm-editor-maps.js';
import { NetstormEditorNameUi } from '../src/editor/netstorm-editor-name-ui.js';
import { createEditorFiles } from '../src/platform/editor-files.js';
import { createSoloEditorRuntime, SET_ALL_BRIDGE } from '../src/platform/solo-editor-runtime.js';

const SOURCE = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../src'); // 검사할 elecpj 소스 폴더다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js'); // 고정 사용자 파일은 실제 main 장치를 사용한다.
// 웹 판과 함께 쓸 편집의 시작 모듈이다. 여기서 닿는 모든 모듈이 검사 대상이다.
const SOLO_ENTRIES = ['platform/solo-editor-runtime.js', 'editor/solo-editor-state.js', 'editor/netstorm-editor-name-ui.js', 'editor/netstorm-editor-maps.js'];
// network 폴더 밖에 있지만 LAN이나 Electron 호스트에만 필요한 모듈이다.
const HOST_ONLY = new Set(['editor/netstorm-editor-state.js', 'editor/netstorm-multiplayer-fort-ui.js', 'editor/netstorm-multiplayer-fort-state.js', 'editor/netstorm-lan-choice.js', 'platform/editor-runtime.js', 'platform/editor-catalog.js']);

// 시작 모듈에서 정적·동적 import로 닿는 elecpj 소스를 모두 모은다. 값은 처음 닿은 길이다.
function reach(entries) {
    const found = new Map(entries.map((name) => [name, [name]])), queue = [...entries];
    while (queue.length) { // 새로 닿은 파일이 없을 때까지 따라간다.
        const name = queue.shift(), text = fs.readFileSync(path.join(SOURCE, name), 'utf8');
        for (const match of text.matchAll(/(?:\bfrom|\bimport)\s*\(?\s*['"](\.[^'"]+)['"]/gu)) { // import문, 다시 내보내기, 동적 import를 함께 본다.
            const next = path.relative(SOURCE, path.resolve(SOURCE, path.dirname(name), match[1])).replaceAll('\\', '/');
            if (!next.startsWith('..') && !found.has(next)) { found.set(next, [...found.get(name), next]); queue.push(next); }
        }
    }
    return found;
}

test('단독 편집 모듈은 LAN과 Electron 호스트 전용 모듈을 import하지 않는다', () => {
    const found = reach(SOLO_ENTRIES); assert.ok(found.size > 90, '검사 대상이 너무 적다: ' + found.size);
    const offenders = [...found].filter(([name]) => name.startsWith('network/') || HOST_ONLY.has(name)).map(([, route]) => route.join(' -> ')); assert.deepEqual(offenders, []);
    assert.ok([...reach(['platform/editor-runtime.js']).keys()].some((name) => name.startsWith('network/'))); // 같은 검사가 LAN을 쓰는 쪽은 찾아낸다.
});

// LAN이 없는 호스트의 편집 조합이다. Electron의 맵 목록·일반 요새·네트워크 확장은 넣지 않는다.
function scene(t) {
    const io = editorFileIpcScene(t), savedState = new SavedStateFile(io.metadataRoot); t.after(() => savedState.dispose());
    const solo = createSoloEditorRuntime({ createState: (current) => {
        const store = new NetstormEditorMaps(current, createEditorFiles(io.host)), strings = new ScriptStringRing(), state = new SoloEditorState(current, store.files, savedState, { maps: store });
        return { state, nameUi: new NetstormEditorNameUi(current, store.files, (name) => state.request(name), { strings, header: () => state.fortNameHeader(), setName: (name) => state.saveAs(name), taken: (file) => store.store.takenPath(file) }) };
    } });
    const app = new Netstorm({ platform: { capabilities: { hasEditor: true }, extensions: solo.entries } }); app._initializeClientRuntime(false); const native = attachNetstormEditorClientScene(t, app), buttons = [];
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280; app._root.appendChild = (button) => buttons.push(button);
    app._root.ownerDocument.createElement = () => { const button = { style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => { const at = buttons.indexOf(button); if (at >= 0) buttons.splice(at, 1); } }; return button; }; // 게임 메뉴 버튼의 외부 DOM만 대신한다.
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._clientLocal.state().phase[0] = 3;
    return { ...io, ...native, app, solo, poll: () => solo.entries['state.poll'](app), command: (name, argument) => solo.entries['editor.command'](app, { name, argument }), frame: () => app._runCampaignInputFrame() };
}

test('LAN 부품 없이 맵을 열고 다리를 바꾸고 새 이름으로 저장한 뒤 메인 메뉴로 돌아간다', (t) => {
    const s = scene(t), { app, solo } = s;
    try {
        assert.equal(app.platform.extensions.has('network.client'), false); assert.equal(app._surfaceStorage.usesNativeTransmissionDevices(), false); assert.equal(solo.current(app), undefined);
        assert.equal(s.command('ReadFort', 'TEST01'), true); s.poll(); s.poll(); s.frame(); const world = app._campaignWorld; assert.equal(world.session().loaded, true); assert.equal(app._clientGameplay.world.editor, 1); assert.equal(app._clientFort.current(), 'TEST01');
        const before = world.session().core().pool.bytes().slice(); app._clientInputQueue.pushCommand(SET_ALL_BRIDGE, 0, 2); s.frame(); assert.notDeepEqual(world.session().core().pool.bytes(), before); // 편집 명령이 같은 실제 World를 바꾼다.
        solo.current(app).state.saveAs('SOLOCOPY'); assert.equal(app._clientFort.current(), 'SOLOCOPY'); assert.equal(app._campaignWorld, world); assert.ok(s.files.work.exists('d/SOLOCOPY.nsmap')); assert.equal(Boolean(s.files.work.exists('d/TEST01.nsmap')), false);
        assert.equal(s.command('SaveGoMain', 1), true); s.frame(); s.poll(); s.poll(); assert.equal(app._clientGameplay.world.editor, 0); assert.equal(app._clientLocal.state().phase[0], 4); assert.equal(world.isLive?.() ?? false, false);
        assert.equal(s.command('Connect', 1), false); assert.equal(app._clientInputQueue.empty, true); // 일반 요새·LAN 명령은 이 조합이 받지 않는다.
    } finally { solo.entries['client.dispose'](app); }
    assert.equal(solo.current(app), undefined);
});

test('LAN 부품 없이 Test Battle을 시작해 편집 중인 지도로 새 World를 만든다', (t) => {
    const s = scene(t), { app, solo } = s;
    try {
        s.command('ReadFort', 'TEST01'); s.poll(); s.poll(); s.frame(); const world = app._campaignWorld;
        app._clientInputQueue.pushCommand(EDITOR_TEST_BATTLE, 0, 0); s.frame(); assert.equal(app._clientGuide.current().runtime.mode64, 1); assert.equal(solo.current(app).state.testBattleStarting(), true);
        app._clientGuide.run(); app._clientGuide.run(); assert.equal(app._clientLocal.state().next[0], 7); assert.equal(app._campaignWorld, world); s.poll(); assert.notEqual(app._campaignWorld, world); assert.equal(app._clientGameplay.world.editor, 0);
    } finally { app._clientGuide.close(); app._releaseCampaignWorld(); solo.entries['client.dispose'](app); }
});

test('편집 연결은 모르는 자리 이름과 빠진 상태 공장을 거부하고 호스트에 묻는 순서를 지킨다', () => {
    assert.throws(() => createSoloEditorRuntime({}), /상태 공장/); assert.throws(() => createSoloEditorRuntime({ createState: () => {}, host: { comand: () => false } }), /알 수 없는 편집 연결 자리:comand/);
    const calls = [], app = { _clientInputQueue: null, _modPanel: null }, part = (name, value = 0) => () => { calls.push(name); return value; };
    const state = { scenarioDialog: part('scenario'), moveIslandPointer: part('island'), testBattleStarting: part('starting', false), scenarioFrame: part('scenarioFrame', false), assertCanDispose: part('check'), dispose: part('dispose') }, nameUi = { current: part('name'), frame: part('nameFrame', false), assertCanDispose: part('nameCheck'), close: part('nameClose') };
    app._input = { pointer: { x: 1, y: 2 } };
    const solo = createSoloEditorRuntime({ createState: () => ({ state, nameUi }), host: { dialogBeforeName: part('before'), dialogAfterName: part('after', 9), frameFirst: part('first', false), frameBeforeName: part('frameBefore', false), frameAfterName: part('frameAfter', true), beforeDispose: part('disposeFirst'), disposeParts: part('disposeParts'), afterDispose: part('disposeLast') } });
    solo.entries['client.dispose'](app); assert.deepEqual(calls.splice(0), ['disposeFirst']); // 편집을 연 적이 없어도 호스트의 반납은 한다.
    solo.state(app); assert.equal(solo.entries['input.dialog'](app), 9); assert.deepEqual(calls.splice(0), ['scenario', 'before', 'name', 'after']);
    assert.equal(solo.entries['input.frame'](app), true); assert.deepEqual(calls.splice(0), ['first', 'island', 'starting', 'scenarioFrame', 'name', 'frameBefore', 'nameFrame', 'frameAfter']);
    solo.entries['client.dispose'](app); assert.deepEqual(calls, ['disposeFirst', 'check', 'nameCheck', 'nameClose', 'disposeParts', 'dispose', 'disposeLast']);
});

test('전송 형식 등록은 같은 형식만 다시 받는다', () => {
    class Sample {} // 시험용 전송 형식이다.
    registerPacketSourceType('solo-test', Sample); registerPacketSourceType('solo-test', Sample); assert.throws(() => registerPacketSourceType('solo-test', class {}), /이미 등록한/); assert.throws(() => registerPacketSourceType('solo-test', null), /등록 계약/);
});
