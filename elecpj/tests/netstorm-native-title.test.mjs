// 실제 Client/파일/Raw 부모에서 제목42의 부분 반환과 같은 상태의41→3→다음4를 검사한다. 창 표시는 별도 제품 검사다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
import { netstormNativeTitle } from '../../webpj/www/editor/netstorm-native-title.js';
import { createSoftwareCursorExtensions } from '../src/platform/software-cursor.js';

// 보호 workspace와 같은 사용자 저장 reader만 실제 앱에 빌린다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 게임 시작 루프 없이 실제 파일/Client와 제품 Native 부모를 준비한다.
function scene(t) {
    const io = editorFileIpcScene(t), native = netstormEditorClientScene(t), { app } = native, saved = new SavedStateFile(io.metadataRoot); // 사용자 홈과 원본 파일은 쓰지 않는다.
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._gameData.set('intro', 1);
    // DOM이 없는 집중 검사에서는 커서 장치의 실제 상태만 연결하고 화면 부착은 하지 않는다.
    for (const [name, hook] of Object.entries(createSoftwareCursorExtensions())) app.platform.extensions.register(name, hook);
    app.platform.extensions.register('title.complete', () => netstormNativeTitle(app)?.finish() ?? false);
    const state = new NetstormEditorState(app, io.files, saved); t.after(() => { state.dispose(); saved.dispose(); });
    return { ...native, state };
}

test('실제 제목42는 원래 phase/old를 유지하고 완료 뒤 팔레트만 복구해41·3·다음4로 돌아간다', (t) => {
    const { app, state } = scene(t), blocks = app._clientLocal.state(), phase = blocks.phase.slice(), old = blocks.old.slice(), random = app._clientRandom.game.state, traces = [], load = app._clientPaletteScreen.loadPalette.bind(app._clientPaletteScreen); // 같은 실제 저장소를 관측한다.
    app._clientPaletteScreen.loadPalette = (palette, mode) => { traces.push(['palette', mode, app._clientRandom.game.state]); return load(palette, mode); };
    blocks.next[0] = 42; blocks.next[35] = 1;
    assert.equal(state.poll(), true); const title = netstormNativeTitle(app); assert.equal(title.waiting(), true); assert.equal(app.state, 'title');
    assert.deepEqual(blocks.phase, phase); assert.deepEqual(blocks.old, old); assert.equal(blocks.current[0], 42); assert.equal(blocks.next[0], 0); assert.equal(blocks.immediate[35], 1); assert.deepEqual(traces, []); assert.equal(app._clientRandom.game.state, random);
    title.suspendFrame(); assert.equal(title.continueCapture(), false); app._finishTitleScreens(); assert.equal(app.state, 'mainMenu'); assert.equal(title.completed(), true); assert.equal(blocks.next[0], 42); assert.deepEqual(blocks.phase, phase);
    assert.equal(title.continueCapture(), true); assert.equal(title.continueCapture(), false); assert.equal(state.poll(), true);
    assert.equal(blocks.phase[0], 3); assert.equal(blocks.old[0], 41); assert.equal(blocks.next[0], 4); assert.equal(blocks.phase[35], 0); assert.equal(title.completed(), false);
    assert.deepEqual(traces[0], ['palette', 1, random]); assert.equal(app._campaignWorld, null); // State3의 기존 Fort 팔레트/구름 전환은 이후 정상 난수를 사용한다.
    assert.equal(state.poll(), true); assert.equal(blocks.phase[0], 4); assert.equal(blocks.next[0], 0);
});

test('실제 제목의 팔레트 실패는 상태를 확정하지 않고 커서 숨김·즉시41을 유지한다', (t) => {
    const { app, state } = scene(t), blocks = app._clientLocal.state(), phase = blocks.phase.slice(); // 실패한 실제 장치의 직전 효과만 관측한다.
    blocks.next[0] = 42; assert.equal(state.poll(), true); app._finishTitleScreens();
    app._clientPaletteScreen.loadPalette = () => { throw new Error('actual palette failure'); };
    assert.throws(() => state.poll(), /actual palette failure/u); assert.deepEqual(blocks.phase, phase); assert.equal(blocks.current[0], 42); assert.equal(blocks.immediate[0], 41); assert.equal(blocks.immediate[35], 0); assert.equal(netstormNativeTitle(app).completed(), true);
});
