// 실제 Client 물리를 준비한 뒤 같은 외곽 Session/checkpoint에 대여한다. Native cleanup/제품 DOM 실행의 증빙은 아니다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';
import { EditorLocalTransport } from '../../webpj/www/editor/editor-local-transport.js';
import { CampaignSessionAssets } from '../../webpj/www/core/raw-campaign-session-owners.js';
import { PriestPlacementAssets } from '../../webpj/www/core/priest-placement-assets.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ClientLocalStateGlobals } from '../../webpj/www/core/client-local-state-globals.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { initializeClientPlayerRecords } from '../../webpj/www/core/client-player-runtime.js';

// 실제 준비 자료를 소유하고 종료 때 World 대여가 먼저 끝났는지 확인한다. 바깥 시험은 틀린 prefix 입력도 전달할 수 있다.
function preparedScene(t, kind = 'existing', change = () => {}) {
    let prepared;
    const result = editorCheckpointScene(t, kind, ({ game, randomGlobals, subscriberGlobals, playerRecords, coreDataGlobals }) => {
        const assets = new CampaignSessionAssets(game, {}), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
        const surfaceStorage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game }), gameplayGlobals = new ClientGameplayGlobals(subscriberGlobals, surfaceStorage.authority, surfaceStorage.gameAux), localStateGlobals = new ClientLocalStateGlobals();
        t.after(() => { assert.equal(surfaceStorage.borrowed, false); surfaceStorage.dispose(); });
        initializeClientPlayerRecords({ playerRecords: () => playerRecords, gameplayGlobals: () => gameplayGlobals });
        const spGlobals = new ClientSpGlobals(randomGlobals, () => 1700000000); spGlobals.store().initialize(); spGlobals.store().set(1, 54321);
        Object.assign(surfaceStorage.ownerMode, { fort: true, battle: false, challenge: false }); surfaceStorage.links.battle = false; surfaceStorage.links.mission = false;
        gameplayGlobals.player.fortMode = true; gameplayGlobals.world.editor = 1; gameplayGlobals.world.missionPost = true; gameplayGlobals.fullDeck().value = 7; gameplayGlobals.fortKeepGenus().value = 0xffffffff;
        coreDataGlobals.select(gameplayGlobals.player, 0, 1, 1);
        surfaceStorage.graph.stack[3] = 91; gameplayGlobals.cursor.lockDepth = 13;
        const pointer = coreDataGlobals.current, playerBytes = playerRecords.records(), playerBase = playerRecords.base(), seed = randomGlobals.game.state, wire = new EditorLocalTransport(playerBytes, gameplayGlobals.server(), { now: () => 100, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
        wire.open(6799); wire.send(9, Uint8Array.of(1, 0x24, 4, 0)); // 먼저 보낸 실제 프레임은 Session 생성 뒤에도 큐에 남는다.
        t.after(() => { wire.closeOwnedConnections(); wire.dispose(); });
        const services = { adoptPreparedWorld: true, adoptInitializedPlayers: true, surfaceStorage, gameplayGlobals, localStateGlobals, spGlobals, processKernel: surfaceStorage.processes.kernel, worldInstall: makeExistingEditorWorldInstall({ adoptPrepared: true }), connectionRegistry: wire.registry, packetTransport: () => wire };
        prepared = { surfaceStorage, gameplayGlobals, coreDataGlobals, playerRecords, pointer, playerBytes, playerBase, seed, wire, spGlobals }; change(prepared, services); return services;
    });
    return { ...result, prepared };
}

test('준비된 기존/신규 Editor는 먼저 열린 같은 Client 전송과 Player/Core를 재초기화 없이 대여한다', (t) => {
    // 기존 TEST01 전체 파일과 신규 파일의 실제 World 설치를 각각 끝까지 수행한다.
    for (const kind of ['existing', 'new']) {
        const s = preparedScene(t, kind), p = s.prepared;
        try {
            assert.equal(s.owner.players, p.playerBytes); assert.equal(s.playerRecords.base(), p.playerBase); assert.equal(s.owner.coreDataGlobals.current, p.pointer); assert.equal(s.owner.random.state, p.seed); assert.equal(s.owner.sp.get(1), 54321); assert.equal(s.owner.fullDeck, 7); assert.equal(s.owner.cursorDrop.lockDepth, 13); assert.equal(s.owner.world.storage.graph.stack[3], 91); assert.equal(p.wire.queuedFrames, 1);
            assert.equal(s.owner.packetTransport.dispatch, p.wire.dispatch); assert.equal(s.owner.loaded, false); assert.equal(s.owner.login, null);
            assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.ready, true); assert.equal(s.owner.runtime.ready, true); assert.equal(s.owner.loaded, false); assert.equal(s.playerRecords.base(), p.playerBase); assert.equal(s.owner.coreDataGlobals.current.buffer, p.playerBytes.buffer);
        } finally { s.session.dispose(); }
        assert.equal(p.wire.clientAlive, true); assert.equal(p.surfaceStorage.borrowed, false); assert.equal(p.gameplayGlobals.world.editor, 1);
    }
});

test('준비된 잘못된 모드/known/Core는 덮어 고치지 않고 실제 외곽 생성을 거부한다', (t) => {
    // 현재 known을1로 만들거나 잘못 고른 Core를 재선택해 입력 오류를 숨기지 않는다.
    for (const change of [({ gameplayGlobals }) => { gameplayGlobals.player.playerKnown = 0; }, ({ gameplayGlobals }) => { gameplayGlobals.world.editor = 0; }, ({ coreDataGlobals, playerBytes }) => { coreDataGlobals.current = playerBytes.subarray(0x6c, 0x76); }, ({ coreDataGlobals, playerBytes }) => { coreDataGlobals.current = playerBytes.subarray(288, 299); }]) {
        let prepared;
        assert.throws(() => preparedScene(t, 'new', (current, services) => { prepared = current; change(current, services); }), /prefix 모드\/Player|prefix Core 선택 불일치/);
        assert.equal(prepared.surfaceStorage.borrowed, false); assert.equal(prepared.playerRecords.base(), prepared.playerBase); assert.equal(prepared.wire.clientAlive, true);
    }
});

test('준비 대여는 미션 표식을 파일 이름/Guide 판정까지 보존한다', (t) => {
    const s = preparedScene(t, 'existing', ({ surfaceStorage }) => { surfaceStorage.links.mission = true; });
    try {
        assert.equal(s.owner.core.bridgeState.mission, true); let requested = 0; s.effects.fort.requestMission = () => { requested += 1; };
        assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), false); assert.equal(requested, 1); assert.equal(s.checkpoint.state.ready, false); assert.equal(s.owner.runtime.ready, false); assert.equal(s.owner.loaded, false);
    } finally { s.session.dispose(); }
});
