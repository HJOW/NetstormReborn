// 실제 앱/보호 파일/Native 부모로 State3의 비편집 Fort 이어 설치와 같은 준비 범위의 Player 재설치를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { netstormEditorInstallScene } from './netstorm-editor-install-support.mjs';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
import { SAVE_GO_MAIN } from '../../webpj/www/editor/editor-save-go-main.js';
import { reinstallNetstormEditorPlayers } from '../../webpj/www/editor/netstorm-editor-main-menu.js';
import { makeNetstormEditorUi } from '../../webpj/www/editor/netstorm-editor-ui.js';
import { cleanupNetstormStateWorld } from '../../webpj/www/core/netstorm-state-world.js';

// 창 없는 검사는 같은 main 저장 파일 장치를 쓰고 외부 DOM 단추의 부착만 관측한다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 실제 앱/Client/파일을 만들되 프레임 루프·Window는 열지 않는다.
function scene(t) {
    const io = editorFileIpcScene(t), native = netstormEditorClientScene(t), { app } = native;
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280;
    app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => {} }); app._root.appendChild = () => {};
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._gameData.set('intro', 1); app._clientLocal.state().phase[0] = 3;
    const saved = new SavedStateFile(io.metadataRoot); t.after(() => saved.dispose()); const state = new NetstormEditorState(app, io.files, saved);
    state.request('TEST01'); state.poll(); state.poll(); app._runCampaignInputFrame(); return { ...io, ...native, state };
}

test('제품 State3 continuation은 prefix/HUD를 반복하지 않고 실제 비편집 Fort의 State1/2를 완성한다', (t) => {
    for (const selected of [1, 2]) { // 제목 callback에서 선택되는 원문 두 분기를 고르고 완료 값/월드는 실제 부모에 맡긴다.
        const s = scene(t), { app, state } = s, blocks = app._clientLocal.state(), previous = app._campaignWorld, tells = [];
        let redirected = false, prefix = 0;
        const interpret = app._interpretClientStateOptions.bind(app), title = app._refreshFortWindowTitle.bind(app);
        app._beginSceneMusic = () => assert.fail('Fort UI가 전투 장면 음악/게임 난수를 시작했습니다');
        app._interpretClientStateOptions = () => { prefix++; return interpret(); };
        app._refreshFortWindowTitle = () => { title(); if (!redirected && blocks.current[0] === 3) { redirected = true; state.request('TEST01'); blocks.current[0] = selected; } };
        app._openTell = (section) => tells.push(section);
        try {
            state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 0 }); assert.equal(state.poll(), true);
            assert.equal(redirected, true); assert.equal(prefix, 1); assert.notEqual(app._campaignWorld, previous); assert.throws(() => previous.session().loaded, /반납/u);
            assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._campaignWorld.connecting, false); assert.equal(app._campaignProduction.worldBound, true);
            assert.equal(app._clientGameplay.world.editor, 0); assert.equal(app._clientGameplay.world.missionPost, false); assert.equal(blocks.phase[0], selected); assert.equal(blocks.current[0], 0); assert.equal(blocks.next[0], 4); assert.equal(app._clientFort.current(), 'TEST01'); assert.deepEqual(tells, []);
            const world = app._campaignWorld; assert.equal(state.poll(), true); assert.equal(app._campaignWorld, world); assert.equal(blocks.phase[0], 4); assert.equal(blocks.next[0], 0);
        } finally { state.dispose(); }
    }
});

test('제품 Player 재설치는 같은 실행 중 checkpoint/World만 빌리고 범위 밖에서도 이름 기록 접두를 보존한다', (t) => {
    const s = netstormEditorInstallScene(t, 'TEST01'), { app } = s, active = { world: s.world, owner: s.owner, install: s.install }, ui = makeNetstormEditorUi(app, s.owner, s.install.checkpoint);
    let invoked = false; const read = s.install.effects.startup.configInt, records = app._clientPlayers.records();
    s.install.effects.startup.configInt = (key) => {
        if (key === 'startupStateCheck' && !invoked) {
            invoked = true; assert.equal(s.install.checkpoint.state.running, true); assert.equal(s.install.checkpoint.world.state.ready, true);
            assert.throws(() => reinstallNetstormEditorPlayers(app, { ...active, owner: {} }), /checkpoint/u);
            reinstallNetstormEditorPlayers(app, active); assert.equal(app._campaignWorld, s.world); assert.equal(app._clientPlayers.records(), records); assert.equal(s.world.session().loaded, false); assert.equal(app._gameData.get('lastEditFort'), 'TEST01');
        }
        return read(key);
    };
    try {
        assert.throws(() => reinstallNetstormEditorPlayers(app, active), /checkpoint/u); ui.preparePrefix(); assert.equal(s.install.install(), true); assert.equal(invoked, true);
        assert.equal(s.install.checkpoint.state.running, false); assert.throws(() => reinstallNetstormEditorPlayers(app, active), /checkpoint/u); assert.equal(app._gameData.get('lastEditFort'), 'TEST01'); assert.equal(app._clientPlayers.records(), records);
    } finally { cleanupNetstormStateWorld(app, 0); }
});
