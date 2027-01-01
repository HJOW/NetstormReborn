// 실제 편집 checkpoint/State ret 뒤 같은 Session의 전체 typed 수신 등록과 SP 계산·실패/반납을 검사한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { EditorLocalTransport } from '../../webpj/www/editor/editor-local-transport.js';
import { makeSessionEditorInstallUi } from '../../webpj/www/editor/session-editor-install-ui.js';
import { EDITOR_GAMEPLAY_MESSAGES } from '../../webpj/www/editor/session-editor-packets.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../webpj/www/core/raw-local-mission-state.js';
import { RawPacketDispatch } from '../../webpj/www/core/raw-packet-dispatch.js';
import { withCampaignInstallingPacketRegistration } from '../../webpj/www/core/raw-campaign-packet-transport.js';
import { writeConstructionMoneyPacket } from '../../webpj/www/core/raw-construction-failure-packets.js';

// 실제 새 맵/Client 물리·UI 모듈·Native State 공통 ret까지 실행하고 loaded는 아직 열지 않는다.
function scene(t, beforeLease = null) {
    let wire;
    const s = editorCheckpointScene(t, 'new', { packetTransport: ({ players, server, registry }) => {
        wire = new EditorLocalTransport(players, server, { now: () => 100, record: () => {}, terminate: (node) => wire.registry.disconnect(node.sender | 0), close: () => {}, release: () => {} }, registry);
        beforeLease?.(wire); return wire;
    } });
    s.checkpoint.install(s.effects, { value: 0 }, s.files);
    const local = s.owner.localStateGlobals, blocks = local.state(), ui = makeSessionEditorInstallUi(s.owner, s.checkpoint);
    blocks.current[0] = 1; blocks.current[3] = 0x12345678; blocks.phase[0] = 3;
    new RawLocalMissionState(blocks, { player: s.owner.playerState }, {
        logState: () => {}, assertion: () => assert.fail('예상 밖 State 진단'), invalidState: () => assert.fail('예상 밖 State'),
        parentState: () => { ui.prepare(local, s.inputQueue, { hud: () => {}, wallSeconds: () => 100, requestMusic: () => {}, fortPalette: () => {}, islandCount: () => s.owner.islands.count }, () => {}); return LocalMissionParentResult.Commit; },
    }).run();
    t.after(() => { s.session.dispose(); wire.closeOwnedConnections(); });
    return { ...s, local, blocks, ui, wire };
}

test('실제 State ret 뒤 loaded 전에50게임/3전역 수신기를 등록하고 큐의 편집 고정 SP 계산/표시를 수행한다', (t) => {
    const s = scene(t), dispatch = s.wire.dispatch;
    assert.equal(s.owner.loaded, false); assert.equal(dispatch.registration(0x6c).receive, null);
    assert.throws(() => s.session.registerConstructionCommands(dispatch), /미설치/);
    const original = s.session.registerFactoryResearchCommands;
    s.session.registerFactoryResearchCommands = (current) => { assert.equal(s.owner.loaded, false); return original.call(s.session, current); };
    s.wire.open(6799); s.ui.commit(s.local);
    assert.equal(s.owner.loaded, true); assert.equal(EDITOR_GAMEPLAY_MESSAGES.length, 50);
    // 모든 실제 등록 타입이 같은 Session 대여에 묶인 것을 확인한다.
    for (const type of [...EDITOR_GAMEPLAY_MESSAGES, 0x41, 0x64, 0x52]) {
        const entry = dispatch.registration(type); assert.equal(typeof entry.receive, 'function', 'type:' + type); assert.equal(entry.leased, true, 'type:' + type);
    }
    const owner = s.owner.playerState.battleOwner, before = s.session.sp(owner), refreshes = s.events.filter((event) => event === 'sp').length, packet = writeConstructionMoneyPacket({ player: owner, source: owner, kind: 1, amount: 137 });
    assert.equal(before, 194162);
    s.session.sendLocalPacket(9, packet); assert.equal(s.session.sp(owner), before);
    s.session.pumpLocalConnection(); assert.equal(s.session.sp(owner), 194162); assert.equal(s.events.filter((event) => event === 'sp').length, refreshes + 1);
    assert.equal(s.owner.login, null); assert.equal(s.session.localConnectionReady(), false);
});

test('실제 수신 등록의 다른 owner/잘못된 장기 전역 F 충돌은 첫 등록 전에 거부한다', (t) => {
    // 게임 수신/Chat/활동의 서로 다른 실제 충돌 계약을 각각 새 Session에서 확인한다.
    for (const type of [0x58, 0x41, 0x64]) {
        const s = scene(t, (wire) => {
            if (type === 0x58) wire.dispatch.register(type, () => {});
            else wire.dispatch.registerCanonicalDirect(type, 0x00400000, () => {});
        }), held = s.wire.dispatch.registration(type).receive;
        assert.throws(() => s.ui.commit(s.local), /다른 소유자/);
        assert.equal(s.owner.loaded, false); assert.equal(s.wire.dispatch.registration(type).receive, held);
        assert.equal(s.wire.dispatch.registration(0x6c).receive, null); assert.equal(s.ui.state.committed, false);
    }
});

test('실제 typed 등록 후반 실패는 prefix 수신기를 복구하고 loaded/State를 보존하며 정상 재시도를 허용한다', (t) => {
    const s = scene(t), state = s.blocks.phase.slice();
    s.session.registerFactoryResearchCommands = () => { throw new Error('실제 연구 등록 중단'); };
    assert.throws(() => s.ui.commit(s.local), /연구 등록 중단/);
    assert.equal(s.owner.loaded, false); assert.deepEqual(s.blocks.phase, state); assert.equal(s.ui.state.tailReady, true);
    assert.equal(s.wire.dispatch.registration(0x6c).receive, null); assert.equal(s.wire.dispatch.registration(0x30).packetObserver, null);
    assert.throws(() => s.session.registerConstructionCommands(s.wire.dispatch), /미설치/);
    delete s.session.registerFactoryResearchCommands;
    s.ui.commit(s.local); assert.equal(s.owner.loaded, true); assert.equal(typeof s.wire.dispatch.registration(0x58).receive, 'function');
});

test('동기 설치 등록 범위는 같은 실제 분배기에만 열리고 중첩/비동기/범위 밖 공개 관문은 닫힌다', (t) => {
    const s = scene(t), dispatch = s.wire.dispatch, other = new RawPacketDispatch(dispatch.hooks);
    assert.throws(() => withCampaignInstallingPacketRegistration(s.owner, other, () => {}), /같은 실제/);
    withCampaignInstallingPacketRegistration(s.owner, dispatch, () => {
        assert.throws(() => withCampaignInstallingPacketRegistration(s.owner, dispatch, () => {}), /동기 범위/);
        assert.throws(() => s.session.registerConstructionCommands(other), /미설치/);
    });
    assert.throws(() => withCampaignInstallingPacketRegistration(s.owner, dispatch, () => Promise.resolve()), /동기 호출/);
    assert.throws(() => s.session.registerFactoryResearchCommands(dispatch), /미설치/); assert.equal(other.registration(0x58).receive, null);
    s.ui.commit(s.local);
});

test('실제 Session 반납은 짧은 전체 수신기를 제거하고 같은 장기 F/노드를 보존한다', (t) => {
    let baseline;
    const s = scene(t, (wire) => { wire.dispatch.registerCanonicalDirect(0x58, 0x00400000, () => {}); baseline = wire.dispatch.snapshotReceiver(0x58); });
    s.wire.open(6800); s.ui.commit(s.local); assert.equal(s.wire.dispatch.registration(0x58).canonicalReceive, null);
    const token = s.wire.registry.tokenFor(s.wire.client);
    s.session.dispose(); assert.equal(s.wire.registry.owns(token), true); assert.equal(s.wire.dispatch.snapshotReceiver(0x58), baseline);
    assert.equal(s.wire.dispatch.registration(0x6c).receive, null); assert.equal(s.wire.dispatch.registration(0x41).receive, null);
    assert.doesNotThrow(() => s.wire.dispatch.registrations.bindSession({}).detach());
});
