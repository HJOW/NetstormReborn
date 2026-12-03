// 실제 앱/파일/Native 부모의 Guide 조기 반환과 소비된 요청 교체를 검사한다. 희귀 분기 선택만 명시 외곽 입력이다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
import { SAVE_GO_MAIN } from '../src/editor/editor-save-go-main.js';
import { EDITOR_TEST_BATTLE } from '../src/editor/editor-test-battle.js';
import { EditorScenarioFiles, makeEditorScenarioFileHooks } from '../src/editor/editor-scenario-files.js';

// 실제 사용자 저장 파일은 같은 main 장치를 사용한다. DOM은 외부 단추의 부착만 제공한다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 실제 TEST01 Editor를 설치하고 같은 Client/보호 workspace를 후속 Guide에도 빌린다.
function scene(t) {
    const io = editorFileIpcScene(t), native = netstormEditorClientScene(t), { app } = native; // 서로 다른 앱의 준비 값을 섞지 않는다.
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280;
    app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => {} }); app._root.appendChild = () => {};
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._gameData.set('intro', 1); app._clientLocal.state().phase[0] = 3;
    const saved = new SavedStateFile(io.metadataRoot), state = new NetstormEditorState(app, io.files, saved); t.after(() => saved.dispose()); // 동일 저장 파일만 읽고 사용자 홈은 쓰지 않는다.
    state.request('TEST01'); state.poll(); state.poll(); app._runCampaignInputFrame();
    return { ...io, ...native, state };
}

// 검사 실패의 미완료 World는 직접 반납해 전체 Fort 저장 guard가 앞선 실패를 덮지 않게 한다.
function dispose(s) {
    const { app, state } = s; // 실제 실패 수명만 정리하고 상태/완료 표식을 쓰지 않는다.
    if (app._campaignWorld && !app._campaignWorld.session().loaded) { app._campaignWorld.dispose(); app._campaignWorld = null; }
    state.dispose(); app._clientGuide.close(); app._releaseCampaignWorld();
}

test('제품 State3 Guide 조기 반환은 앞단/HUD를 반복하지 않고 phase를 보존한 뒤 다음7에서만 새 World를 설치한다', (t) => {
    const s = scene(t), { app, state } = s, blocks = app._clientLocal.state(), previous = app._campaignWorld, beforePhase = blocks.phase.slice(), beforeOld = blocks.old.slice(); // 이전 정상 Editor와 전체 상태를 보관한다.
    const scenario = new EditorScenarioFiles(makeEditorScenarioFileHooks(s.files, app._gameData)), title = app._refreshFortWindowTitle.bind(app), interpret = app._interpretClientStateOptions.bind(app); // 실제 생성한 English와 파일을 같은 Guide에 제공한다.
    let redirected = false, prefixes = 0, runtime, script;
    app._interpretClientStateOptions = () => { prefixes++; return interpret(); };
    app._refreshFortWindowTitle = () => {
        title();
        if (!redirected && blocks.current[0] === 3) {
            redirected = true; state.request('TEST01'); blocks.current[0] = 2; app._clientFort.currentBytes().set(Buffer.from('TEST01\0')); // CPP continuation fixture와 같은 이름/선택 분기 입력이다.
            app._clientGuide.begin('TEST01', 0, 0, (path) => scenario.readForMission('TEST01', path));
            ({ runtime, script } = app._clientGuide.current());
        }
    };
    try {
        state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 0 }); assert.equal(state.poll(), true);
        const partial = app._campaignWorld, request = app._clientGuide.fortRequest(); // 실제 checkpoint가 만든 부분 World와 소유 요청이다.
        assert.equal(redirected, true); assert.equal(prefixes, 1); assert.notEqual(partial, previous); assert.throws(() => previous.session().loaded, /반납/u);
        assert.deepEqual(blocks.phase, beforePhase); assert.deepEqual(blocks.old, beforeOld); assert.equal(blocks.current[0], 2); assert.equal(blocks.next[0], 7);
        assert.equal(partial.session().loaded, false); assert.equal(app._campaignProduction.worldBound, false); assert.equal(app._clientGameplay.world.editor, 0);
        assert.throws(() => partial.session().snapshotFort(1), /Session 설치 전 전체 Fort 저장/u);
        assert.ok(request); assert.equal(request.fort, 'TEST01'); assert.equal(request.zone.length, 86); assert.equal(request.consumed, false); assert.equal(request.next[0], 7); assert.equal(app._clientGuide.pending().pending(), true);
        assert.equal(Buffer.from(request.zone.subarray(24, 32)).toString('latin1'), 'Champion'); assert.equal(app._gameData.get('fort.mySubHandle'), 'Champion');
        const saved = s.files.work.read(s.files.resolve('d/TEST01.fort')); // 파일만 읽은 범위의 전체 Objects/Deck/Subscriber 바이트를 정리 뒤에도 유지한다.
        assert.equal(state.poll(), true); assert.notEqual(app._campaignWorld, partial); assert.throws(() => partial.session().loaded, /반납/u);
        assert.equal(app._campaignWorld.connecting, true); assert.equal(app._clientGuide.current().runtime, runtime); assert.equal(app._clientGuide.current().script, script); assert.equal(app._clientGuide.fortRequest(), request); assert.equal(request.consumed, true); assert.ok(request.starting); assert.equal(app._clientGuide.pending().pending(), false);
        assert.equal(blocks.phase[0], 8);
        assert.deepEqual(s.files.work.read(s.files.resolve('d/TEST01.fort')), saved);
    } finally { dispose(s); }
});

test('제품 Guide 요청은 실제 State7에서 소비된 이전 이미지와 같은 Script/Runtime을 새 요청으로 이어 받는다', (t) => {
    const s = scene(t), { app, state } = s, blocks = app._clientLocal.state(); // 기존 Test Battle 부모로 실제 첫 요청을 소비한다.
    try {
        state.testBattle({ code: EDITOR_TEST_BATTLE, x: 0, y: 0 }); app._clientGuide.run(); app._clientGuide.run(); assert.equal(state.poll(), true);
        const current = app._clientGuide.current(), first = app._clientGuide.fortRequest(), battle = app._campaignWorld, beforePhase = blocks.phase.slice(), beforeOld = blocks.old.slice(); // 첫 요청의 소비는 실제 World 생성자가 수행했다.
        assert.equal(first.consumed, true); assert.equal(app._clientGuide.pending().pending(), false); assert.equal(battle.connecting, true);
        state.request('TEST01'); assert.equal(state.poll(), true);
        const partial = app._campaignWorld, second = app._clientGuide.fortRequest(); // 같은 활성 Guide에서 파일을 읽은 뒤 새 요청만 소유한다.
        assert.notEqual(partial, battle); assert.notEqual(second, first); assert.equal(first.consumed, true); assert.equal(second.consumed, false); assert.equal(second.zone.length, 86);
        assert.equal(app._clientGuide.current().script, current.script); assert.equal(app._clientGuide.current().runtime, current.runtime); assert.deepEqual(blocks.phase, beforePhase); assert.deepEqual(blocks.old, beforeOld); assert.equal(blocks.current[0], 1); assert.equal(blocks.next[0], 7); assert.equal(partial.session().loaded, false);
        assert.equal(state.poll(), true); assert.notEqual(app._campaignWorld, partial); assert.equal(second.consumed, true); assert.equal(app._campaignWorld.connecting, true); assert.equal(app._clientGuide.current().runtime, current.runtime); assert.equal(blocks.phase[0], 8);
    } finally { dispose(s); }
});
