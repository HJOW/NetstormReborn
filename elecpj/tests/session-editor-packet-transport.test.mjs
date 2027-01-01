// 같은 실제 외곽 Session/Client Player/World/State와 Editor zlocal 양끝을 결합한다. DOM/게임 창은 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { EditorLocalTransport } from '../../webpj/www/editor/editor-local-transport.js';
import { makeSessionEditorInstallUi } from '../../webpj/www/editor/session-editor-install-ui.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { RawConnectionRegistry } from '../../webpj/www/core/raw-connection-registry.js';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';

// 실제 LocalState 공통 ret와 전체 checkpoint/UI 준비가 끝난 뒤에만 loaded를 공개한다.
function commit(s) {
    s.checkpoint.install(s.effects, { value: 0 }, s.files);
    const local = s.owner.localStateGlobals, state = local.state(), ui = makeSessionEditorInstallUi(s.owner, s.checkpoint);
    state.current[0] = 1; state.phase[0] = 3;
    new RawLocalMissionState(state, { player: s.owner.playerState }, {
        logState: () => {}, assertion: () => assert.fail('예상 밖 State 진단'), invalidState: () => assert.fail('예상 밖 State'),
        parentState: () => {
            ui.prepare(local, s.inputQueue, { hud: () => {}, wallSeconds: () => 100, requestMusic: () => {}, fortPalette: () => {}, islandCount: () => s.owner.islands.count }, () => {});
            return LocalMissionParentResult.Commit;
        },
    }).run();
    ui.commit(local);
}

// 공장은 실제 Player 초기화 뒤 그 물리와 같은 Client Registry를 빌린다. close/free의 로컬 효과는 wire 자체가 소유한다.
function scene(t, kind = 'new') {
    const registry = new RawConnectionRegistry(); let wire;
    const s = editorCheckpointScene(t, kind, { connectionRegistry: registry, packetTransport: ({ players, server, registry: current }) => {
        assert.equal(current, registry);
        wire = new EditorLocalTransport(players, server, { now: () => 100, record: () => {}, terminate: (node) => registry.disconnect(node.sender | 0), close: () => {}, release: () => {} }, registry);
        return wire;
    } });
    return { ...s, wire, registry };
}

test('실제 편집 Session은 Login 없이 같은 Player/Registry/큐로 보내고 최종 State ret 뒤에만 Poll한다', (t) => {
    const s = scene(t), received = [];
    try {
        assert.equal(s.wire.players, s.session.playerRecords()); assert.equal(s.owner.services.connectionRegistry, s.registry); assert.equal(s.owner.login, null);
        assert.equal(s.session.localConnectionReady(), false);
        s.wire.open(6799);
        assert.throws(() => s.session.sendLocalPacket(9, Uint8Array.of(1, 0x24, 5, 0, 77)), /설치 전/);
        assert.throws(() => s.session.pumpLocalConnection(), /최종 Session 설치 전/);
        commit(s);
        assert.equal(s.wire.players.buffer, s.playerRecords.records().buffer); assert.equal(s.wire.players.byteOffset, s.playerRecords.records().byteOffset);
        s.wire.dispatch.register(0x24, (sender, node, bytes) => { assert.equal(s.session.connectionCallbackActive(), true); received.push([sender, bytes[4]]); });
        s.wire.dispatch.version(0x24, 1, 0);
        s.session.sendLocalPacket(9, Uint8Array.of(1, 0x24, 5, 0, 77));
        assert.deepEqual(received, []); assert.equal(s.wire.queuedFrames, 1);
        s.session.pumpLocalConnection(); assert.deepEqual(received, [[0xffffffff, 77]]);
        assert.equal(s.session.localConnectionReady(), false); assert.equal(s.owner.login, null);
        assert.equal(s.session.connectionCallbackActive(), false);
    } finally { s.session.dispose(); s.wire.closeOwnedConnections(); }
});

test('실제 mutable/복사된 이동 송신·건설 Registry 중계는 같은 wire를 쓰고 Session 반납은 노드를 닫지 않는다', (t) => {
    const s = scene(t), received = [];
    let savedSend;
    try {
        s.wire.open(6800); savedSend = s.owner.services.carrierRequest;
        assert.throws(() => s.session.sendMutableLocalPacket(9, Uint8Array.of(1, 0x24, 5, 0, 77)), /설치 전/);
        commit(s);
        s.wire.dispatch.register(0x24, (sender, node, bytes) => received.push(bytes[4])); s.wire.dispatch.version(0x24, 1, 0);
        s.wire.dispatch.observePacket(0x24, (bytes, sending) => { if (sending) bytes[4] += 1; });
        const source = Uint8Array.of(1, 0x24, 5, 0, 77);
        s.session.sendMutableLocalPacket(9, source); assert.equal(source[4], 78); s.session.pumpLocalConnection();
        s.wire.dispatch.observePacket(0x24, null);
        savedSend(9, Uint8Array.of(1, 0x24, 5, 0, 79)); s.session.pumpLocalConnection();
        s.owner.tables.sendConstructionMutable(9, Uint8Array.of(1, 0x24, 5, 0, 80)); s.session.pumpLocalConnection();
        assert.deepEqual(received, [78, 79, 80]);
        const token = s.registry.tokenFor(s.wire.client);
        s.session.dispose(); assert.equal(s.registry.owns(token), true); assert.equal(s.wire.clientAlive, true);
        assert.equal(s.wire.dispatch.registration(0x24).receive, null); assert.throws(() => savedSend(9, source), /반납한 Session/);
        assert.throws(() => s.session.sendLocalPacket(9, source), /반납한 외곽/);
    } finally { s.session.dispose(); s.wire.closeOwnedConnections(); }
});

// 전송 대여 뒤 World 조립이 실패해도 이전 Session closure를 등록표에 남기지 않는다.
test('실제 Session 생성 후반 실패는 같은 전송 대여를 반납하고 Client 기본 등록은 보존한다', (t) => {
    const extension = makeExistingEditorWorldInstall(); let wire;
    assert.throws(() => editorCheckpointScene(t, 'new', {
        packetTransport: ({ players, server, registry }) => {
            wire = new EditorLocalTransport(players, server, { now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} }, registry);
            return wire;
        },
        worldInstall: { ...extension, prepareTemplate: (...args) => { extension.prepareTemplate(...args); throw new Error('실제 World 조립 중단'); } },
    }), /실제 World 조립 중단/);
    assert.equal(wire.clientAlive, false); assert.equal(wire.pendingAlive, false);
    assert.equal(wire.dispatch.snapshotReceiver(1).nativeEntry, 0x004e2f00);
    assert.equal(wire.dispatch.registrations.connectionCallbackActive(), false);
    assert.doesNotThrow(() => wire.dispatch.registrations.bindSession({}).detach());
    wire.dispose();
});
