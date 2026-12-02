// 실제 앱/보호 파일의 State1/4 분배와 같은 World 전체 설치/교체를 검사한다. 창/프레임 루프를 시작하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
import { createEditorExtensions } from '../src/platform/editor-runtime.js';

// 고정 사용자 파일은 실제 main 장치를 사용한다. 이 모듈은 Electron 창을 열지 않는다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

// 실제 메뉴 버튼의 외부 DOM 부착/반납만 제공한다. Gump/World/게임 입력은 앱 본문을 사용한다.
function scene(t) {
    const io = editorFileIpcScene(t), native = netstormEditorClientScene(t), { app } = native, buttons = [];
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280;
    app._root.ownerDocument.createElement = (tag) => {
        assert.equal(tag, 'button'); const button = { style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => { const at = buttons.indexOf(button); if (at >= 0) buttons.splice(at, 1); } }; return button;
    };
    app._root.appendChild = (button) => buttons.push(button);
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._clientLocal.state().phase[0] = 3;
    const savedState = new SavedStateFile(io.metadataRoot); t.after(() => savedState.dispose());
    const state = new NetstormEditorState(app, io.files, savedState);
    return { ...io, ...native, buttons, savedState, state };
}

test('실제 앱의 기존/신규 편집 요청은 다음 Poll1에서 전체 설치하고 Poll4가 별도로 공통 확정한다', (t) => {
    // 원본 사본과 신규 파일 경로가 같은 State/IPC/전체 UI 부모를 사용한다.
    for (const name of ['TEST01', 'StateFresh']) {
        const s = scene(t), blocks = s.app._clientLocal.state();
        try {
            blocks.next[7] = 0x12345678; s.app._clientSceneMusicState.songEnd = 123.5; s.state.request(name); assert.equal(blocks.next[0], 1); assert.equal(s.app._campaignWorld, null); assert.equal(s.app._clientFort.pending(), name);
            assert.equal(s.state.poll(), true); const world = s.app._campaignWorld;
            assert.equal(world.session().loaded, true); assert.equal(world.connecting, false); assert.equal(blocks.phase[0], 1); assert.equal(blocks.phase[7], 0x12345678); assert.equal(blocks.current[0], 0); assert.equal(blocks.next[0], 4);
            assert.equal(s.app._clientSceneMusicState.songEnd, 0); // 원문 wide(565e68,0)는 구동기 없이도 같은 Client의 실제 기한을 지운다.
            assert.equal(s.app._campaignProduction.worldBound, true); assert.equal(s.buttons.length, 1); assert.equal(s.app._clientGameplay.requireSession(), world.session());
            assert.equal(s.state.poll(), true); assert.equal(blocks.phase[0], 4); assert.equal(blocks.next[0], 0); assert.equal(s.state.poll(), false);
            assert.equal(s.app._clientGuide.current(), null); s.app._runCampaignInputFrame();
            assert.ok(s.files.work.exists('d/' + name + '.fort')); assert.ok(s.files.source.tryRead('d/' + name + '.english'));
        } finally { s.state.dispose(); }
        assert.equal(s.buttons.length, 0); assert.equal(s.app._campaignWorld, null); assert.equal(s.app._surfaceStorage.borrowed, false); assert.throws(() => s.state.request('Late'), /반납한/);
    }
});

test('같은 앱의 두 번째 편집 설치는 이전 실제 World/HUD를 반납하고 보호 사본을 보존한다', (t) => {
    const s = scene(t), source = fs.readFileSync(s.sourceRoot + '/d/TEST01.fort');
    try {
        s.state.request('TEST01'); s.state.poll(); s.state.poll(); const first = s.app._campaignWorld, firstRecords = s.app._clientPlayers.records();
        s.state.request('StateSecond'); assert.equal(s.app._campaignWorld, first); s.state.poll();
        assert.notEqual(s.app._campaignWorld, first); assert.notEqual(s.app._clientPlayers.records(), firstRecords); assert.throws(() => first.session().loaded, /반납/); assert.equal(s.buttons.length, 1);
        assert.deepEqual(fs.readFileSync(s.sourceRoot + '/d/TEST01.fort'), source); assert.equal(s.app._campaignWorld.session().loaded, true);
    } finally { s.state.dispose(); }
});

test('실제 늦은 사용자 파일 실패는 State1을 확정하지 않고 부분 World를 같은 앱 부모로 반납한다', (t) => {
    const s = scene(t); s.app._gameData.set('startupStateCheck', 1); s.savedState.path = () => { throw new Error('실제 사용자 파일 경로 실패'); };
    try {
        s.state.request('StatePartial'); assert.throws(() => s.state.poll(), /실제 사용자 파일 경로 실패/);
        assert.equal(s.app._clientLocal.state().current[0], 1); assert.equal(s.app._clientLocal.state().phase[0], 3); assert.equal(s.app._campaignWorld.session().loaded, false); assert.ok(s.app._surfaceStorage.borrowed);
        assert.ok(fs.existsSync(s.files.resolve('d/StatePartial.fort')));
    } finally { s.state.dispose(); }
    assert.equal(s.app._campaignWorld, null); assert.equal(s.buttons.length, 0);
});

test('다른 Native 상태와 빈 Poll은 기존 소비자에게 남기며 파일/World를 만들지 않는다', (t) => {
    const s = scene(t);
    try {
        assert.equal(s.state.poll(), false); s.app._clientLocal.state().next[0] = 7; assert.equal(s.state.poll(), false); assert.equal(s.app._clientLocal.state().next[0], 7); assert.equal(s.app._campaignWorld, null); assert.equal(s.buttons.length, 0);
    } finally { s.state.dispose(); }
});

test('제품 ReadFort 명령과 호스트 Poll 경계가 같은 실제 앱의 편집 World를 공개한다', (t) => {
    const s = scene(t), extensions = createEditorExtensions({ ...s.host, savedState: s.savedState });
    try {
        assert.equal(extensions['state.poll'](s.app), false); assert.equal(extensions['editor.command'](s.app, { name: 'Unwired' }), false);
        assert.equal(extensions['editor.command'](s.app, { name: 'ReadFort', argument: 'TEST01' }), true); assert.equal(s.app._campaignWorld, null);
        assert.equal(extensions['state.poll'](s.app), true); assert.equal(s.app._clientFort.current(), 'TEST01'); assert.equal(s.app._campaignWorld.session().loaded, true);
        assert.equal(extensions['state.poll'](s.app), true); assert.equal(s.app._clientLocal.state().phase[0], 4);
    } finally { s.app._releaseCampaignWorld(); s.state.dispose(); }
});
