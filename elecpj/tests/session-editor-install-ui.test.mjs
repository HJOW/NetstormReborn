// 실제 checkpoint/커서·배치와 Native State Run 확정 뒤의 loaded 공개를 검사한다. DOM/게임 프레임은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { makeSessionEditorInstallUi } from '../../webpj/www/editor/session-editor-install-ui.js';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';

// 같은 실제 Client State에 요청/이전 phase와 이웃 DWORD를 남기고 Run의 공통 확정에 맡긴다.
function scene(t, install = true) {
    const s = editorCheckpointScene(t, 'new'); if (install) s.checkpoint.install(s.effects, { value: 0 }, s.files);
    const local = s.owner.localStateGlobals, blocks = local.state(), trace = []; blocks.current[0] = 1; blocks.current[4] = 0xabcdef; blocks.current[35] = 0x12345; blocks.phase[0] = 3; blocks.phase[5] = 0x7654;
    const ui = makeSessionEditorInstallUi(s.owner, s.checkpoint), effects = { hud: (command) => { trace.push(['hud', command]); }, wallSeconds: () => 100.5, requestMusic: (file) => { trace.push(file); }, fortPalette: () => { trace.push('palette'); }, islandCount: () => s.owner.islands.count };
    return { ...s, local, blocks, ui, trace, uiEffects: effects };
}
// 실제 큰 부모의 공통 확정을 사용하고 UI 모델이 State 복사를 대신하지 않는다.
function run(s, prepare) {
    const body = new RawLocalMissionState(s.blocks, { player: s.owner.playerState }, { logState: () => {}, assertion: () => { throw new Error('예상 밖 State 진단'); }, invalidState: () => { throw new Error('예상 밖 State'); }, parentState: () => { s.ui.prepare(s.local, s.inputQueue, s.uiEffects, prepare); return LocalMissionParentResult.Commit; } }); body.run();
}

test('같은 실제 checkpoint 뒤 커서/배치를 준비하고 실제 State ret·다음4 뒤 한 번만 loaded를 공개한다', (t) => {
    const s = scene(t), request = s.blocks.current.slice(), previous = s.blocks.phase.slice();
    try {
        assert.throws(() => s.ui.commit(s.local), /checkpoint\/UI/u);
        run(s, () => { assert.equal(s.session.loaded, false); assert.ok(s.owner.cursor); assert.ok(s.owner.gameplayPipeline); assert.ok(s.owner.buildingMover); assert.equal(s.ui.state.installing, true); assert.throws(() => s.ui.commit(s.local), /checkpoint\/UI/u); });
        assert.equal(s.ui.state.tailReady, true); assert.equal(s.ui.state.installing, false); assert.equal(s.session.loaded, false); assert.deepEqual(s.blocks.phase, request); assert.deepEqual(s.blocks.old, previous); assert.equal(s.blocks.current[0], 0); assert.equal(s.blocks.next[0], 4); assert.equal(s.local.activityEnd().value, 110.5);
        s.ui.commit(s.local); assert.equal(s.session.loaded, true); assert.equal(s.ui.state.committed, true); assert.deepEqual(s.trace, [['hud', 0x0200003d], 'ser22.mus', 'palette']); assert.ok(s.inputQueue.size > 0); assert.throws(() => s.ui.commit(s.local), /수명 계약/u);
    } finally { s.session.dispose(); }
});

test('State 공통 확정의 인접 DWORD를 바꾸면 최종 loaded를 열지 않는다', (t) => {
    const s = scene(t);
    try { run(s, () => {}); s.blocks.current[4] ^= 1; assert.throws(() => s.ui.commit(s.local), /State 공통 확정/u); assert.equal(s.session.loaded, false); assert.equal(s.ui.state.committed, false); }
    finally { s.session.dispose(); }
});

test('UI 실패는 실제 커서/배치 준비를 남기고 동기 scope만 닫으며 재준비/공개를 거부한다', (t) => {
    const s = scene(t), phase = s.blocks.phase.slice();
    try {
        assert.throws(() => run(s, () => { throw new Error('실제 UI 준비 중단'); }), /실제 UI 준비 중단/u); assert.ok(s.owner.cursor); assert.ok(s.owner.buildingMover); assert.equal(s.ui.state.prepared, true); assert.equal(s.ui.state.installing, false); assert.equal(s.ui.state.tailReady, false); assert.deepEqual(s.blocks.phase, phase); assert.equal(s.local.activityEnd().value, 0); assert.equal(s.session.loaded, false);
        assert.throws(() => s.ui.prepare(s.local, s.inputQueue, s.uiEffects, () => {}), /한 번 준비/u); assert.throws(() => s.ui.commit(s.local), /수명 계약/u);
    } finally { s.session.dispose(); }
});

test('checkpoint 전·다른 State 소유자·비편집6·Session 반납 뒤에는 준비/공개를 거부한다', (t) => {
    const s = scene(t, false);
    try {
        assert.throws(() => s.ui.prepare(s.local, s.inputQueue, s.uiEffects, () => {}), /checkpoint/u); assert.equal(s.ui.state.started, false); s.checkpoint.install(s.effects, { value: 0 }, s.files);
        assert.throws(() => s.ui.prepare(new ClientLocalStateGlobals(), s.inputQueue, s.uiEffects, () => {}), /같은 State/u); s.blocks.current[0] = 6; assert.throws(() => s.ui.prepare(s.local, s.inputQueue, s.uiEffects, () => {}), /같은 State/u); assert.equal(s.owner.cursor, null);
        s.session.dispose(); assert.throws(() => s.ui.prepare(s.local, s.inputQueue, s.uiEffects, () => {}), /미연결|수명/u); assert.throws(() => s.ui.commit(s.local), /미연결|수명/u);
    } finally { s.session.dispose(); }
});
