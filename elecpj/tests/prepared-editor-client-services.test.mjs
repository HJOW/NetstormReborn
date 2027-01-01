// Native 준비→같은 Client 서비스→실제 checkpoint/UI→State 공통 확정→실제 수신을 함께 검사한다. DOM/게임 창은 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { nativeEditorClientScene } from './editor-native-client-support.mjs';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { prepareNativeFortState } from '../../webpj/www/editor/native-fort-state.js';
import { makePreparedEditorClientServices } from '../../webpj/www/editor/prepared-editor-client-services.js';
import { makeSessionEditorInstallUi } from '../../webpj/www/editor/session-editor-install-ui.js';
import { EDITOR_GAMEPLAY_MESSAGES } from '../../webpj/www/editor/session-editor-packets.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { writeConstructionMoneyPacket } from '../../webpj/www/core/raw-construction-failure-packets.js';
import { ClientChatWindowGlobals } from '../../webpj/www/core/client-chat-window-globals.js';
import { withSessionEditorPrefixUi } from '../../webpj/www/editor/session-editor-prefix-ui.js';

// 실제 Native 준비가 만든 Client를 그대로 서비스 조립에 전달한다. 관측용 별도 Chat을 base에 넣어 실제 Client 선택도 검사한다.
function scene(t, kind = 'existing', entryState = 1, ordinary = false) {
    let native, services;
    const s = editorCheckpointScene(t, kind, ({ game }) => {
        native = nativeEditorClientScene(t, game); native.context.local.state().current[0] = entryState; native.context.local.state().phase[0] = 3;
        prepareNativeFortState(!ordinary, native.context, native.devices);
        services = makePreparedEditorClientServices(native.context, { localLogin: { campaignOnly: true }, chatGlobals: new ClientChatWindowGlobals(), adoptMainMenuFort: ordinary });
        return services;
    });
    return { ...s, native, services };
}

// 임시 loaded 쓰기 없이 실제 RawLocalMissionState의36DWORD 공통 ret 뒤에만 공개한다.
function commit(s, prepareUi = () => {}) {
    const local = s.native.context.local, ui = makeSessionEditorInstallUi(s.owner, s.checkpoint);
    new RawLocalMissionState(local.state(), { player: s.owner.playerState }, {
        logState: () => {}, assertion: () => assert.fail('예상 밖 State 진단'), invalidState: () => assert.fail('예상 밖 State'),
        parentState: () => { ui.prepare(local, s.inputQueue, { hud: () => {}, wallSeconds: () => 100, requestMusic: () => {}, fortPalette: () => {}, islandCount: () => s.owner.islands.count, battleOver: () => s.events.push('battleOver') }, prepareUi); return LocalMissionParentResult.Commit; },
    }).run();
    ui.commit(local); return ui;
}

test('준비된 실제 Client의 기존/신규 Session은 같은 Chat/연결표/전송으로 최종 UI와50+3 수신을 공개한다', (t) => {
    // 두 파일 경로 모두 같은 실제 Native prefix와 최종 State 공통 확정을 통과한다.
    for (const kind of ['existing', 'new']) {
        const s = scene(t, kind), c = s.native.context, wire = c.editor.transport, baseline = wire.dispatch.snapshotReceiver(0x32), playerBase = c.players.base();
        try {
            assert.equal(s.owner.chatGlobals, c.client.chatWindowGlobals()); assert.equal(s.owner.services.localLogin, undefined); assert.equal(s.owner.connectionActivityGlobals, c.activity); assert.equal(s.owner.templateStorage, c.templates); assert.equal(s.owner.loaded, false); assert.equal(s.owner.login, null);
            assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); const ui = commit(s, () => { assert.equal(s.owner.loaded, false); });
            assert.equal(ui.state.committed, true); assert.equal(s.owner.loaded, true); assert.equal(c.local.state().phase[0], 1); assert.equal(c.local.state().current[0], 0); assert.equal(c.local.state().next[0], 4); assert.equal(c.players.base(), playerBase);
            // 실제 같은 표의 게임/공통 수신 모두 현재 Session 대여에 속한다.
            for (const type of [...EDITOR_GAMEPLAY_MESSAGES, 0x41, 0x64, 0x52]) assert.equal(wire.dispatch.registration(type).leased, true, 'type:' + type);
            const refresh = s.events.filter((event) => event === 'sp').length, owner = c.gameplay.player.battleOwner;
            s.session.sendLocalPacket(9, writeConstructionMoneyPacket({ player: owner, source: owner, kind: 1, amount: 137 })); assert.equal(s.events.filter((event) => event === 'sp').length, refresh);
            s.session.pumpLocalConnection(); assert.equal(s.events.filter((event) => event === 'sp').length, refresh + 1); assert.equal(s.session.sp(owner), 194162);
        } finally { s.session.dispose(); }
        assert.equal(wire.clientAlive, true); assert.equal(wire.dispatch.snapshotReceiver(0x32), baseline); assert.equal(c.storage.borrowed, false);
    }
});

test('비편집 Fort의 State1/2/6은 같은 Native prefix·파일/HUD·공통 확정 뒤에만 공개한다', (t) => {
    for (const entryState of [1, 2, 6]) { // State3 continuation의1/2와 일반 복귀6의 다음 상태를 각각 검증한다.
        const s = scene(t, 'existing', entryState, true), c = s.native.context, players = c.players.records();
        try {
            assert.equal(s.owner.services.adoptMainMenuFort, true); assert.equal(s.owner.globals.editor, 0); assert.equal(s.owner.globals.missionPost, false); assert.equal(s.owner.loaded, false);
            c.local.state().current[0] = 3; assert.throws(() => withSessionEditorPrefixUi(s.owner, s.checkpoint, () => {}), /State1\/2/u); c.local.state().current[0] = entryState;
            withSessionEditorPrefixUi(s.owner, s.checkpoint, () => s.session.synchronizeProductionContents());
            assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.owner.loaded, false); const money = s.session.sp(1), ui = commit(s);
            assert.equal(ui.state.committed, true); assert.equal(s.owner.loaded, true); assert.equal(c.local.state().phase[0], entryState); assert.equal(c.local.state().next[0], entryState === 6 ? 0 : 4); assert.equal(c.players.records(), players);
            for (const type of [...EDITOR_GAMEPLAY_MESSAGES, 0x41, 0x64, 0x52]) assert.equal(c.editor.transport.dispatch.registration(type).leased, true, '비편집 수신:' + type); // 같은 비편집 Session의 실제50+3 수신 대여를 확인한다.
            assert.equal(s.owner.globals.editor, 0); assert.equal(s.owner.globals.missionPost, false); assert.equal(s.events.includes('battleOver'), entryState === 6); assert.equal(s.session.sp(1), money);
        } finally { s.session.dispose(); }
    }
});

test('준비 Client 서비스는 World 생성 전에 실제 전송 공개/같은 Client를 확인하고 Player를 재할당하지 않는다', (t) => {
    const n = nativeEditorClientScene(t), c = n.context, initial = c.players.records(); c.local.state().current[0] = 1;
    assert.throws(() => makePreparedEditorClientServices(c), /공개된 전송 계약/); assert.equal(c.players.records(), initial);
    prepareNativeFortState(true, c, n.devices); const selected = c.players.records(), services = makePreparedEditorClientServices(c);
    assert.equal(c.players.records(), selected); assert.throws(() => services.packetTransport({ players: selected.slice(), registry: c.connections }), /같은 실제 선택 전송/);
    n.sources.shutdown(() => c.connections.closeAll()); assert.throws(() => makePreparedEditorClientServices(c), /공개된 전송 계약/); assert.equal(c.players.records(), selected);
});

test('잘못된 Client 난수/SP·Subscriber 정체성은 앞선 Native 준비 값을 보존하고 서비스 조립을 거부한다', (t) => {
    const n = nativeEditorClientScene(t), c = n.context; c.local.state().current[0] = 1; prepareNativeFortState(true, c, n.devices); const selected = c.players.records(), snapshot = selected.slice();
    assert.throws(() => makePreparedEditorClientServices({ ...c, subscribers: null }), /실제 Client owner/); assert.throws(() => makePreparedEditorClientServices({ ...c, random: {} }), /실제 Client owner/); assert.throws(() => makePreparedEditorClientServices({ ...c, sp: {} }), /실제 Client owner/);
    assert.equal(c.players.records(), selected); assert.deepEqual(selected, snapshot); assert.equal(c.editor.transport.clientAlive, true); assert.equal(c.gameplay.world.editor, 1);
});

test('최종 UI 실패는 같은 준비 Session/World/전송과 아직 공개하지 않은 수신을 보존한다', (t) => {
    const s = scene(t, 'new'), c = s.native.context;
    try {
        s.checkpoint.install(s.effects, { value: 0 }, s.files);
        assert.throws(() => commit(s, () => { throw new Error('실제 UI 중단'); }), /실제 UI 중단/); assert.equal(s.owner.loaded, false); assert.equal(c.local.state().current[0], 1); assert.equal(c.local.state().next[0], 0); assert.equal(s.owner.runtime.ready, true); assert.equal(c.editor.transport.clientAlive, true); assert.equal(c.editor.transport.dispatch.registration(0x6c).receive, null);
    } finally { s.session.dispose(); }
});
