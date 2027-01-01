// 실제 State cleanup과 EditorLocalTransport/Client 기본 표·카메라·청크·옵션을 함께 실행한다. 제품 DOM은 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { prepareNativeFortState } from '../../webpj/www/editor/native-fort-state.js';
import { NATIVE_CARRIER_RECEIVERS } from '../src/network/native-carrier-packet-receivers.js';
import { nativeEditorClientScene } from './editor-native-client-support.mjs';
import { samePointer } from '../../webpj/www/core/raw-player-core-data.js';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';

test('Native Editor 공통 준비는 실제 전체 정리 뒤 새 Player/기본 표/로컬 client9와 같은 Core를 구성한다', (t) => {
    const s = nativeEditorClientScene(t), c = s.context, g = c.gameplay, oldPlayers = c.players.records(), background = c.html.text.background;
    c.local.state().current[0] = 1; c.local.state().phase[0] = 14; c.local.sourceType().value = 0x87654321; background.fill(0x55); c.storage.ownerMode.battle = true; s.command.current = { actual: 'chat-parent' };
    s.devices.leaveBattle = () => { assert.equal(c.players.records(), oldPlayers); assert.equal(background[0], 0); s.events.push('leave'); };
    const publish = s.sources.publishEditor.bind(s.sources);
    s.sources.publishEditor = (source) => { publish(source); assert.equal(source.dispatch.snapshotReceiver(0x41), null); };
    prepareNativeFortState(true, c, s.devices);
    assert.notEqual(c.players.records(), oldPlayers); assert.equal(c.players.records().length, 1620); assert.equal(c.players.initialized(), true); assert.equal(g.borrowed(), false); assert.equal(c.storage.borrowed, false);
    assert.equal(s.events[0], 'leave'); assert.ok(s.events.indexOf('options') < s.events.indexOf('publish')); assert.deepEqual(s.events.find((event) => Array.isArray(event) && event[0] === 'bubble'), ['bubble', s.command.current, 0x02000088, 0, 0]);
    assert.equal(background[0], 0); assert.equal(background[1], 0x55); assert.equal(c.local.sourceType().value, 0);
    assert.deepEqual([c.storage.ownerMode.fort, c.storage.ownerMode.battle, c.storage.ownerMode.challenge, g.world.editor, g.world.missionPost, g.player.fortMode], [true, false, false, 1, true, true]);
    assert.deepEqual([g.player.playerKnown, g.player.battleOwner, g.player.templateOwner, g.fullDeck().value, g.fortKeepGenus().value, g.server().value, g.boss().value, g.stateAuxFC4().value], [1, 1, 1, 1, 0xffffffff, true, true, 0]);
    assert.ok(samePointer(c.coreData.current, c.players.records().subarray(288, 298))); assert.equal(c.editor.transport.players, c.players.records()); assert.equal(c.editor.transport.registry, c.connections); assert.equal(c.editor.transport.clientAlive, true); assert.equal(c.editor.transport.port, 6799); assert.equal(c.editor.transport.dispatch.snapshotReceiver(0x41).nativeEntry, 0x0042dc90);
    assert.equal(c.storage.chunks.mode, 1); assert.ok(c.missionOptions.subarray(23, 63).every((byte) => byte === 0xa5)); assert.deepEqual([...c.missionOptions.subarray(71, 79)], [0, 1, 2, 3, 4, 5, 6, 7]);
    assert.equal(c.kencloud.worldRedraw().value, 1); assert.deepEqual(g.camera().snapshot().bytes, g.camera().rendererView().bytes); assert.equal(c.local.state().current[0], 1); assert.equal(c.local.state().phase[0], 14);
});

test('실제 Native prefix의 같은 Client 물리를 외곽 Session과 TEST01 checkpoint에 직접 이어 준다', (t) => {
    let native;
    const s = editorCheckpointScene(t, 'existing', ({ game }) => {
        native = nativeEditorClientScene(t, game); const c = native.context; c.local.state().current[0] = 1;
        prepareNativeFortState(true, c, native.devices);
        return { adoptPreparedWorld: true, adoptInitializedPlayers: true, worldInstall: makeExistingEditorWorldInstall({ adoptPrepared: true }), gameplayGlobals: c.gameplay, surfaceStorage: c.storage, localStateGlobals: c.local, subscriberGlobals: c.subscribers, playerRecords: c.players, coreDataGlobals: c.coreData, randomGlobals: c.random, spGlobals: native.spGlobals, processKernel: c.kernel, kencloudGlobals: c.kencloud, templateStorage: c.templates, missionOptions: c.missionOptions, connectionRegistry: c.connections, connectionActivityGlobals: c.activity, packetTransport: () => c.editor.transport };
    });
    const c = native.context, base = c.players.base(), pointer = c.coreData.current;
    try {
        assert.equal(s.owner.world.storage, c.storage); assert.equal(s.owner.players, c.players.records()); assert.equal(s.owner.packetTransport.dispatch, c.editor.transport.dispatch); assert.equal(s.owner.coreDataGlobals.current, pointer); assert.equal(s.owner.loaded, false);
        assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.ready, true); assert.equal(s.owner.runtime.ready, true); assert.equal(c.players.base(), base); assert.equal(s.owner.loaded, false);
    } finally { s.session.dispose(); }
    assert.equal(c.editor.transport.clientAlive, true); assert.equal(c.gameplay.borrowed(), false); assert.equal(c.storage.borrowed, false);
});

test('Native State3 공통 준비는 Editor 전용 앞단을 실행하지 않고 이전 listener를 정리한다', (t) => {
    const s = nativeEditorClientScene(t), c = s.context; c.local.state().current[0] = 1;
    prepareNativeFortState(true, c, s.devices); const old = c.editor.transport;
    c.local.state().current[0] = 3; c.local.state().phase[0] = 2; c.local.sourceType().value = 0x81234567; c.html.text.background.fill(0x45);
    prepareNativeFortState(false, c, s.devices);
    assert.notEqual(c.editor.transport, old); assert.equal(old.clientAlive, false); assert.equal(old.listenerAlive, false); assert.equal(c.editor.transport.clientAlive, true); assert.equal(c.gameplay.world.editor, 0); assert.equal(c.gameplay.world.missionPost, false); assert.equal(c.local.sourceType().value, 0); assert.ok(c.html.text.background.every((byte) => byte === 0x45));
    assert.equal(c.gameplay.player.fortMode, true); assert.equal(c.gameplay.server().value, true); old.dispose();
});

test('Native Editor 입구의 잘못된 State와 선택 하위 실패는 실제 앞선 효과/부분 전송을 보존한다', (t) => {
    const s = nativeEditorClientScene(t), c = s.context, original = c.players.records(); c.local.state().current[0] = 4;
    assert.throws(() => prepareNativeFortState(true, c, s.devices), /current1\/2/); assert.equal(c.players.records(), original); assert.deepEqual(s.events, []);
    c.local.state().current[0] = 2; c.local.sourceType().value = 9; c.local.state().phase[0] = 0x80000000; s.sources.publishEditor = () => { throw new Error('실제 Source 공개 중단'); };
    assert.throws(() => prepareNativeFortState(true, c, s.devices), /실제 Source 공개 중단/); assert.equal(c.local.sourceType().value, 0); assert.notEqual(c.players.records(), original); assert.ok(s.events.includes('options')); assert.equal(c.editor.transport.clientAlive, false); assert.equal(c.storage.ownerMode.fort, false); assert.equal(c.gameplay.world.editor, 0);
});

test('Native 준비의 늦은 포트·화면·옵션 실패는 각 원문 위치까지만 실행한다', (t) => {
    // 실패 위치별로 Client 전체를 새로 만들어 다른 시험의 부분 상태를 재사용하지 않는다.
    for (const [change, expression, opened, fort] of [
        [(s) => { s.context.gameplay.gameServerPort().value = 0; }, /로컬 포트/, false, false],
        [(s) => { s.context.client.screenWidth = () => 0; }, /초기 화면 크기/, true, true],
        [(s) => { s.context.missionOptions = new Uint8Array(86); }, /87BYTE/, true, true],
    ]) {
        const s = nativeEditorClientScene(t); s.context.local.state().current[0] = 1; change(s);
        assert.throws(() => prepareNativeFortState(true, s.context, s.devices), expression); assert.equal(s.context.editor.transport.clientAlive, opened); assert.equal(s.context.storage.ownerMode.fort, fort); assert.ok(s.events.includes('publish'));
    }
});

// 실제 Fort 준비는 Native 저장소에서 같은 Carrier 고정 F를 설치하며 typed 저장소는 생략한다.
test('Fort 전송 공장은 Native일 때만 Carrier 고정 수신기와 대여를 제공한다', t => {
    const native = nativeEditorClientScene(t, undefined, { nativeClientDevices: true }), context = native.context;
    context.local.state().current[0] = 1;
    prepareNativeFortState(true, context, native.devices);
    const wire = context.editor.transport;
    // 15행의 실제 고정 주소를 유지하면서 선택한 같은 전송에서 다시 대여한다.
    for (const [type, entry] of NATIVE_CARRIER_RECEIVERS) {
        const fixed = wire.dispatch.snapshotReceiver(type); assert.equal(fixed.nativeEntry, entry);
        wire.bindCarrierPacketReceiver(type); assert.equal(wire.dispatch.snapshotReceiver(type), fixed);
    }
    const typed = nativeEditorClientScene(t); typed.context.local.state().current[0] = 1;
    prepareNativeFortState(true, typed.context, typed.devices); assert.equal(typed.context.editor.transport.bindCarrierPacketReceiver, undefined);
});
