// Native 건설의 장기 Source/Core/Runtime을 실제 자산·물리로 대조한다. 게임/창을 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { GameAssets } from '../www/assets/game-assets.js';
import { CanonDecoder } from '../www/assets/territory.js';
import { CampaignSessionAssets } from '../www/core/raw-campaign-session-owners.js';
import { RawCampaignConstructionBindings, RawCampaignConstructionState, bindConstructionCore, bindConstructionRuntime, makePlayerGeyserBoundsState } from '../www/core/raw-campaign-construction-bindings.js';
import { RawSurfaceStorage } from '../www/core/raw-surface-storage.js';
import { RawSurfaceWorld } from '../www/core/raw-surface-world.js';
import { BridgeConnectState } from '../www/core/raw-bridge-connect.js';
import { FortSerializationGlobals } from '../www/core/fort-serialization-globals.js';
import { ScrambledSpStore } from '../www/core/sp-store.js';
import { ClientRandomGlobals, GameRandom } from '../www/core/random.js';
import { ClientPlayerRecords } from '../www/core/client-player-records.js';
import { ClientBuildReplayGlobals, ClientBuildReplayContext } from '../www/core/client-build-replay.js';
import { ClientKencloudGlobals } from '../www/core/client-kencloud-globals.js';
import { createRuntimePin } from '../www/core/runtime-pin.js';
import { ClientConstructionBodyOwner, ClientConstructionDevices, ClientConstructionPlacement, ClientConstructionRuntime, bindClientConstructionPatterns, bindClientConstructionGlobals, bindClientConstructionRegionDevices, makeClientConstructionBounds } from '../www/core/client-construction-backing.js';
import { RegularProcess } from '../www/core/squid-process.js';
import { Netstorm } from '../www/netstorm.js';
import { buildProductNativeClientDevices } from '../www/core/product-native-client-devices.js';
import { realCaptureAssets } from './capture-assets-support.mjs';

// 실제 10.78 자산의 장기 Source와 원래 로딩 TYPE/프레임 표다.
const data = realCaptureAssets(), game = new GameAssets(data.table, data.database);
// 선택하지 않은 외부 파일/장치는 성공으로 대체하지 않는다.
function forbidden() { throw new Error('장기 건설 검사에서 선택하지 않은 효과'); }
// 같은 자산 자료는 공유하되 실제 물리는 검사마다 새 저장소가 소유한다.
const assets = new CampaignSessionAssets(game, { read: forbidden });
// 첫 World 전에 Native 전송 장치만 연결한 실제 저장소다.
function storage(source = game, broadcast = forbidden, sp = new ScrambledSpStore(new GameRandom(55), () => 123), gameplay = null, rewardHooks = null) {
    const s = new RawSurfaceStorage(assets.types, assets.frames, data.shapes, { source, ...(gameplay ? { authority: gameplay.authority(), gameAux: gameplay.gameAux() } : {}) });
    s.bindTransmissionDevices({ broadcast, connected: forbidden, send: forbidden });
    s.bindSerializationGlobals(new FortSerializationGlobals());
    s.bindRewardDevices({ sp, editor: { value: 0 }, refreshSp: rewardHooks?.refreshSp ?? forbidden, creditWallet: rewardHooks?.creditWallet ?? forbidden });
    s.bindPostPopDevices({ aiNotice: forbidden, localOwner: forbidden, recheckSelection: forbidden });
    s.bindDeletionDevices({ unitLost: forbidden, rememberPlacement: forbidden });
    s.bindDisplayDevices({ view: () => ({ cameraX: 0, cameraY: 0, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }),
        suppressed: () => true, invalidate: forbidden, metaRefresh: forbidden });
    return s;
}

test('Native 장기 배치 상태와 실제 판정기는 World 반납에도 같은 물리와 현재 전역을 유지한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), reports = [];
    s.bindDisplayDiagnostics({ value: '' }, (...args) => reports.push(args));
    assert.throws(() => new ClientConstructionPlacement(storage(), gameplay), /같은 실제 Client/);
    const before = s.pool.bytes(), playerBase = app._clientPlayers.base(), placement = new ClientConstructionPlacement(s, gameplay), state = placement.state(), anchor = placement.anchor();
    assert.notEqual(anchor, state.anchor);
    assert.deepEqual([state.permission.useAlliances, anchor.graphReady, anchor.fenceType, anchor.windArcherType], [1, 1, 90, 140]);
    assert.equal(state.geometry.decoderDiagnostics, s.placementAssets.geometry.decoderDiagnostics);
    const originalDiagnostics = s.placementAssets.geometry.decoderDiagnostics, replacementDiagnostics = { checking: () => 0, assertion: forbidden };
    s.placementAssets.geometry.decoderDiagnostics = replacementDiagnostics; assert.equal(state.geometry.decoderDiagnostics, replacementDiagnostics);
    s.placementAssets.geometry.decoderDiagnostics = originalDiagnostics; assert.equal(state.geometry.decoderDiagnostics, originalDiagnostics);
    gameplay.fullDeck().value = 9; assert.equal(anchor.currentIgnoreRestrictions, 9); assert.equal(state.anchor.currentIgnoreRestrictions, 9);
    gameplay.gameAux().missionSettings()[1] = 1;
    const pipeline = placement.pipeline(); assert.equal(placement.pipeline(), pipeline); assert.equal(pipeline.pool, s.pool);
    const query = { type: 75, argument: 0, x: 20, y: 21, flags: 0, owner: 1, mode: 0 };
    assert.equal(pipeline.mayPlace(query), true);
    gameplay.gameAux().missionSettings()[1] = 0;
    anchor.graphAssertion('현재 그래프', 'Graph.cpp', 7);
    assert.deepEqual(reports, [['현재 그래프', 'Graph.cpp', 7]]);
    placement.additional().entries = [0]; placement.additional().append(123); placement.regions()[0].exists = 4;
    const links = Object.assign(new BridgeConnectState(), { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(s.types, s.frames, s.shapes, links, 97, { storage: s }); world.dispose();
    assert.equal(placement.pipeline(), pipeline); assert.equal(placement.state(), state); assert.equal(placement.anchor(), anchor); assert.equal(anchor.graphReady, 1);
    assert.deepEqual(placement.additional().items(), [123]); assert.equal(placement.regions()[0].exists, 4);
    assert.deepEqual([s.borrowed, app._clientPlayers.base()], [false, playerBase]); assert.deepEqual(s.pool.bytes(), before);
});

test('Native 건설 요청의 장기 MayPlace는 현재 Player·동맹·섬과 TYPE을 매번 읽는다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, players = app._clientPlayers, s = storage(game, forbidden, app._clientSp.store(), gameplay);
    const state = new RawCampaignConstructionState(), devices = new ClientConstructionDevices(s);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, devices), body = owner.body(app._clientSp, players, gameplay.battleOptionsOwner());
    const placement = owner.placement(), target = placement.state(), raw = new DataView(s.islands.buffer, s.islands.byteOffset, s.islands.byteLength);
    gameplay.gameAux().missionSettings()[1] = 1; gameplay.player.battleOwner = 0xffffffff; gameplay.world.editor = 1;
    gameplay.gameAux().constructionDisplaceGenus = 0x200; s.authority.server = true; s.types[75].flags2 |= 0x200;
    raw.setUint32(0, 3, true); raw.setUint32(4, 0x80000001, true); raw.setUint32(8, 7, true);
    placement.anchor().graphReady = 0; placement.anchor().fenceType = 93; players.alliances()[10] = 2;
    const request = { type: 75, x: 20, y: 21, player: 1, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 };
    assert.throws(() => body.request(request), /Runtime 효과 미연결/);
    assert.equal(target.placement.localPlayer, -1); assert.equal(target.permission.editor, 1); assert.equal(target.permission.alliances, players.alliances());
    assert.deepEqual([target.anchor.graphReady, target.anchor.fenceType, target.collision.clientMode, target.collision.ignoredGenus, target.relations.islandCount], [0, 93, 1, 0x200, 3]);
    assert.deepEqual(placement.regions()[0], { restricted: 0x80000001, exists: 7 });
    assert.deepEqual(target.geometry.patternTypes, state.confirm.patternTypesRead());
    gameplay.player.battleOwner = 2; gameplay.world.editor = 0; s.authority.server = false; raw.setUint32(8, 9, true);
    assert.equal(target.collision.clientMode, 0); gameplay.gameAux().constructionDisplaceGenus = 0x400; assert.equal(target.collision.ignoredGenus, 0x400);
    gameplay.gameAux().constructionDisplaceGenus = 0x200;
    s.gameAux.puzzlePieceType = 108; placement.anchor().graphReady = 1;
    assert.throws(() => body.request(request), /Runtime 효과 미연결/);
    assert.deepEqual([target.placement.localPlayer, target.permission.editor, target.anchor.graphReady, target.collision.clientMode, placement.regions()[0].exists, target.geometry.patternTypes[0]], [2, 0, 1, 0, 9, 108]);
    assert.equal(placement.pipeline().pool, s.pool);
    gameplay.gameAux().missionSettings()[1] = 0;
    assert.equal(placement.mayPlace({ type: 75, argument: 0, x: -100, y: 21, flags: 0, owner: 1, mode: 0 }, players, state), false);
    // 같은 실제 섬 배열의 존재 조회가 간헐천 제외 영역 경로에도 전달된다.
    players.records()[0xb4 + 0x50] = 1; players.records()[0xb4 + 0x78] = 0; raw.setUint32(8, 0, true);
    assert.deepEqual(body.localGeysers.playerExclusions(), []);
});

test('Native 장기 난수 배치는 같은 Client 난수와 현재 TYPE을 World 반납 뒤에도 유지한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s);
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices), random = app._clientRandom;
    const state = owner.randomPlacementState(), finish = owner.finishOwnerState(), gem = owner.gemState(), excluded = owner.excludedTypes();
    const gameBefore = random.game.state, crtBefore = random.crt.state, poolBefore = s.pool.bytes();
    assert.throws(() => owner.random(), /미결합/); assert.throws(() => owner.bindRandom({ game: random.game }), /실제 Client 난수/);
    owner.bindRandom(random); owner.bindRandom(random); assert.equal(owner.random(), random);
    assert.throws(() => owner.bindRandom(new ClientRandomGlobals()), /같은 실제 Client 난수/);
    s.gameAux.terrainType = 98; s.gameAux.edgeFarmType = 122;
    assert.deepEqual([state.currentIslandType(), state.currentEdgeFarmType()], [98, 122]);
    state.ownerOverride = 3; finish.invalidRegion = 126; gem.buriedType = 113; excluded.entries = [0]; excluded.append(100);
    const links = Object.assign(new BridgeConnectState(), { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(s.types, s.frames, s.shapes, links, 97, { storage: s }); world.dispose();
    assert.equal(owner.random(), random); assert.equal(owner.randomPlacementState(), state); assert.equal(owner.finishOwnerState(), finish);
    assert.equal(owner.gemState(), gem); assert.equal(owner.excludedTypes(), excluded);
    assert.deepEqual([state.ownerOverride, finish.invalidRegion, gem.buriedType, excluded.items()], [3, 126, 113, [100]]);
    assert.deepEqual([random.game.state, random.crt.state], [gameBefore, crtBefore]); assert.deepEqual(s.pool.bytes(), poolBefore);
});

test('Native 단일 난수 배치는 World 없이 같은 저장소의 배치·생성·소유자·Pop을 사용한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const packets = [], gameplay = app._clientGameplay, s = storage(game, packet => packets.push(Uint8Array.from(packet)), app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s);
    const product = buildProductNativeClientDevices(app, s);
    s.bindPostPopDevices(product.postPop); s.bindResourceDevices(product.resource);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices), local = new GameRandom(123);
    owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    const request = { type: 154, x: 20, y: 21, region: 0, mode: false, force: true };
    assert.throws(() => owner.placeRandomSingle(local, request), /난수 owner 미결합/);
    owner.bindRandom(app._clientRandom);
    assert.equal(owner.placeRandomSingle(local, request), 0); // 빈 spot은 다른 효과와 난수 소비 전에 거절한다.
    const globalBefore = app._clientRandom.game.state, localBefore = local.state;
    s.spots[21 * 256 + 20] = 1; gameplay.gameAux().missionSettings()[1] = 1;
    const sid = owner.placeRandomSingle(local, request);
    assert.ok(sid >= 5); assert.equal(s.pool.slot(sid)[10], 154); assert.equal(s.pool.slot(sid)[34], 0);
    assert.equal(local.state, localBefore); assert.notEqual(app._clientRandom.game.state, globalBefore); assert.equal(s.borrowed, false); assert.ok(packets.length > 0);
    // 강제하지 않는 배치는 청크 지역을 확인하고 같은 섬 기록의 현재 owner를 사용한다.
    const raw = new DataView(s.islands.buffer, s.islands.byteOffset, s.islands.byteLength);
    raw.setUint32(0, 1, true); raw.setUint32(8, 1, true); raw.setUint32(12, 4, true);
    const next = { ...request, x: 30, y: 31, force: false }; s.spots[31 * 256 + 30] = 1;
    s.chunks.at(1, 1).island = 1; assert.equal(owner.placeRandomSingle(local, next), 0);
    s.chunks.at(1, 1).island = 0; const second = owner.placeRandomSingle(local, next);
    assert.ok(second >= 5); assert.equal(s.pool.slot(second)[34], 4);
});

test('Native 전투 너겟 반복은 실제 시계 또는 지역 seed 뒤 같은 단일 배치를 호출한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const packets = [], gameplay = app._clientGameplay, s = storage(game, packet => packets.push(Uint8Array.from(packet)), app._clientSp.store(), gameplay);
    const product = buildProductNativeClientDevices(app, s); s.bindPostPopDevices(product.postPop); s.bindResourceDevices(product.resource);
    const devices = new ClientConstructionDevices(s); let clocks = 0;
    devices.bind({ configInt: forbidden, wallSeconds: () => { clocks += 1; return 1234; }, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices);
    owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner()); owner.bindRandom(app._clientRandom); owner.gemState().buriedType = 154;
    gameplay.world.missionPost = false; gameplay.gameAux().missionSettings()[1] = 1; s.authority.boss = true;
    s.spots[21 * 256 + 20] = 1; owner.placeBattleNuggets({ left: 20, top: 21, right: 20, bottom: 21 }, 1);
    assert.equal(clocks, 1); const firstPackets = packets.length; assert.ok(firstPackets > 0);
    s.authority.boss = false; s.spots[31 * 256 + 30] = 1;
    owner.placeBattleNuggets({ left: 30, top: 31, right: 30, bottom: 31 }, 1);
    assert.equal(clocks, 1); assert.ok(packets.length > firstPackets); assert.equal(s.borrowed, false);
});

test('Native 장기 너겟 보충은 모드 관문 뒤 현재 Bounds와 여백을 사용한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s), reports = [], placements = [];
    s.bindDisplayDiagnostics({ value: '' }, (...args) => reports.push(args));
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices);
    owner.bindBacking(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    owner.placeBattleNuggets = (area, count) => placements.push([area, count]);
    s.authority.boss = false; owner.replenishNuggets(); assert.deepEqual(reports, [['boss', '\\Ns\\O\\Nugget.cpp', 0x246]]);
    s.authority.boss = true; gameplay.world.missionPost = true; owner.replenishNuggets();
    gameplay.world.missionPost = false; s.ownerMode.fort = true; owner.replenishNuggets(); s.ownerMode.fort = false;
    gameplay.world.editor = 1; owner.replenishNuggets(); gameplay.world.editor = 0;
    assert.throws(() => owner.currentBody(), /미구성/); assert.deepEqual(placements, []);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    s.gameAux.worldGeyserMargin = 1; owner.replenishNuggets();
    s.gameAux.worldGeyserMargin = 2; owner.replenishNuggets();
    assert.equal(placements.length, 2); assert.equal(placements[0][1], 1); assert.equal(placements[1][1], 1);
    assert.equal(placements[1][0].left, placements[0][0].left - 16); assert.equal(placements[1][0].right, placements[0][0].right + 16);
    assert.equal(placements[1][0].top, placements[0][0].top - 16); assert.equal(placements[1][0].bottom, placements[0][0].bottom + 16);
    assert.equal(s.borrowed, false);
});

test('Native 장기 오벨리스크 보상은 현재 할당·시계·제외 목록과 게임 난수를 선택한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s), reports = [];
    s.bindDisplayDiagnostics({ value: '' }, (...args) => reports.push(args));
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices), flags = s.types.slice(0, 79).map(type => type.flags2), level = s.types[78].level;
    let fills = 0, clocks = 0;
    const effects = { configInt: forbidden, wallSeconds: () => { clocks += 1; return 123; }, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden,
        allocationBytes: bytes => { fills += 1; bytes.fill(0); } };
    try {
        assert.throws(() => owner.gemReward(), /난수 owner 미결합/); owner.bindRandom(app._clientRandom); devices.bind(effects);
        const reward = owner.gemReward(), seed = app._clientRandom.game.state;
        assert.equal(owner.gemReward(), reward); assert.equal(reward.pool, s.pool);
        owner.gemState().typeCount = 79;
        // 실제 선택기가 후보 하나만 보도록 원본 TYPE 입력을 한정한다.
        for (let type = 0; type < 79; type += 1) s.types[type].flags2 &= ~0x100;
        s.types[78].flags2 |= 0x100; s.types[78].level = 0;
        assert.equal(reward.choose(), 78); assert.notEqual(app._clientRandom.game.state, seed); assert.deepEqual([fills, clocks], [1, 1]);
        owner.excludedTypes().entries = [78]; owner.excludedTypes().count = 1;
        const after = app._clientRandom.game.state; assert.equal(reward.choose(), 0); assert.equal(app._clientRandom.game.state, after);
        assert.deepEqual(reports, [['type', '\\Ns\\O\\Gem.cpp', 0x104]]);
        devices.release(); assert.throws(() => reward.choose(), /장치 미연결/);
        devices.bind(effects); owner.excludedTypes().count = 0; assert.equal(reward.choose(), 78); assert.equal(owner.gemReward(), reward);
    } finally {
        // 다른 검사가 공유하는 원래 TYPE 입력을 복원한다.
        for (let type = 0; type < flags.length; type += 1) s.types[type].flags2 = flags[type];
        s.types[78].level = level;
    }
});

test('Native 장기 보상 공개는 실제 생성·Pop·기존 오벨리스크 삭제를 같은 저장소에 적용한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const packets = [], gameplay = app._clientGameplay, s = storage(game, packet => packets.push(Uint8Array.from(packet)), app._clientSp.store(), gameplay);
    const product = buildProductNativeClientDevices(app, s); s.bindPostPopDevices(product.postPop); s.bindResourceDevices(product.resource); s.bindProcessDevices(product.process); s.enablePatchDestroyDiagnostics();
    const devices = new ClientConstructionDevices(s);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices), flags = s.types[154].flags2;
    try {
        owner.bindRandom(app._clientRandom); const reward = owner.gemReward(), buried = s.createAsset(112, 0), raw = s.pool.physical(buried);
        const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
        s.types[154].flags2 |= 0x100; view.setUint16(12, 154, true); view.setFloat32(14, 30, true); view.setFloat32(18, 31, true);
        const created = reward.reveal(buried), createdRaw = s.pool.slot(created), createdView = new DataView(createdRaw.buffer, createdRaw.byteOffset, createdRaw.byteLength);
        assert.notEqual(created, buried); assert.equal(createdRaw[10], 154);
        assert.deepEqual([createdView.getFloat32(14, true), createdView.getFloat32(18, true)], [30, 31]);
        assert.ok(s.pool.slot(buried)[11] & 1); assert.ok(packets.length > 0); assert.equal(s.borrowed, false);
    } finally { s.types[154].flags2 = flags; }
});

test('Native 장기 영역과 섬은 현재 redraw·미니맵·Player 기록을 공유한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s), cloud = app._clientKencloud;
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices);
    assert.throws(() => owner.regionPaintState(), /redraw 미결합/); assert.throws(() => owner.islands(), /redraw owner 미결합/);
    owner.bindRegionContext(cloud); owner.bindRegionContext(cloud);
    assert.throws(() => owner.bindRegionContext(new ClientKencloudGlobals()), /같은 실제 redraw/);
    assert.throws(() => owner.islands(), /backing 미결합/);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    const paint = owner.regionPaintState(), votes = owner.regionVoteState(), islands = owner.islands();
    assert.equal(owner.islands(), islands); assert.equal(islands.bytes, s.islands); assert.equal(islands.pool, s.pool);
    cloud.worldRedraw().value = 5; gameplay.mapRevision().value = 0;
    paint.incrementWorldRedraw(); votes.incrementWorldRedraw(); votes.requestMapRefresh();
    assert.deepEqual([cloud.worldRedraw().value, paint.worldRedraw, votes.worldRedraw, gameplay.mapRevision().value], [7, 7, 7, 1]);
    gameplay.mapRevision().value = 0; const players = app._clientPlayers.records(), view = new DataView(players.buffer, players.byteOffset, players.byteLength);
    view.setUint32(2 * 0xb4 + 0x78, 127, true); assert.equal(islands.add(1, 3), 0);
    islands.setBounds(0, { left: 1, top: 2, right: 8, bottom: 9 }); islands.setOwner(0, 2);
    assert.deepEqual([islands.owner(0), cloud.worldRedraw().value, gameplay.mapRevision().value, view.getUint32(2 * 0xb4 + 0x78, true)], [2, 8, 1, 0]);
    assert.equal(owner.regionPaintState(), paint); assert.equal(owner.regionVoteState(), votes); assert.equal(s.borrowed, false);
});

test('Native 장기 지역 조회는 실제 표면과 원본 snap 경계의 현재 값을 읽는다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s);
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices), surface = s.hash.view(0), flags = s.types[97].flags2;
    try {
        assert.equal(owner.islandNumber(10, 10), 127);
        const first = s.pool.physical(100), second = s.pool.physical(101);
        first[10] = second[10] = 97; first[8] = 7; first[9] = 0; second[8] = 9; second[9] = 0; s.types[97].flags2 = 2;
        surface[0] = 100; surface[1] = 101;
        const bits = new DataView(new ArrayBuffer(4)); bits.setUint32(0, 0x3727ffff, true); const lower = bits.getFloat32(0, true);
        bits.setUint32(0, 0x37280000, true); const upper = bits.getFloat32(0, true);
        assert.equal(owner.islandNumber(lower, 0), 7); assert.equal(owner.islandNumber(upper, 0), 9);
        second[8] = 11; assert.equal(owner.islandNumber(upper, 0), 11); assert.equal(owner.islandNumber(300, 0), 127);
        assert.throws(() => owner.islandNumber(Number.NaN, 0), /좌표 절삭/); assert.equal(s.borrowed, false);
    } finally { s.types[97].flags2 = flags; }
});

test('Native 장기 영역 투표는 실제 목록·도장과 같은 redraw·미니맵을 사용한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s);
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices), cloud = app._clientKencloud;
    assert.throws(() => owner.regionOwnership(), /redraw 미결합/); owner.bindRegionContext(cloud);
    const votes = owner.regionOwnership(); assert.equal(owner.regionOwnership(), votes); assert.equal(votes.pool, s.pool);
    assert.throws(() => votes.updateNative(20, 21), /난수 owner 미결합/);
    owner.bindRandom(app._clientRandom); cloud.worldRedraw().value = 10; gameplay.mapRevision().value = 0;
    votes.updateNative(20, 21);
    assert.deepEqual([cloud.worldRedraw().value, gameplay.mapRevision().value], [13, 1]);
    assert.deepEqual(owner.regionPaintState().bounds, [257, 257, -1, -1]); assert.equal(owner.regionVoteState().affected.length, 0);
    // 실제 Factory가 할당한 지면 슬롯에 도장해 현재 owner와 프레임 쓰기를 검증한다.
    const sid = s.factory.create(97, 0), raw = s.pool.physical(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
    view.setFloat32(14, 30, true); view.setFloat32(18, 31, true); s.hash.view(0)[31 * 256 + 30] = sid;
    owner.paintRegion({ x: 30, y: 31, owner: 2, theme: 0 });
    assert.equal(s.pool.slot(sid)[34], 2); assert.equal(cloud.worldRedraw().value, 14);
    view.setUint16(8, 3, true);
    const outpost = s.factory.create(75, 0), voter = s.pool.physical(outpost), voterView = new DataView(voter.buffer, voter.byteOffset, voter.byteLength);
    voterView.setFloat32(14, 30, true); voterView.setFloat32(18, 31, true); voter[34] = 3; s.sidLists.outposts.append(outpost);
    votes.updateNative(30, 31);
    assert.equal(s.pool.slot(sid)[34], 3); assert.equal(cloud.worldRedraw().value, 17); assert.equal(gameplay.mapRevision().value, 1);
    assert.equal(s.borrowed, false);
});

test('Native 장기 신전 소유자는 현재 Player·실제 섬 진단과 생산 장치를 사용한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s), events = [], detail = { value: '' };
    s.bindDisplayDiagnostics(detail, (...args) => { events.push(args); throw new Error('신전 진단 중단'); });
    let refresh = 0; devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden, refreshProduction: () => { refresh += 1; } });
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices);
    assert.throws(() => owner.vortexOwner(), /backing 미결합/);
    owner.bindRegionContext(app._clientKencloud); owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    const vortex = owner.vortexOwner(), players = app._clientPlayers.records(), playerView = new DataView(players.buffer, players.byteOffset, players.byteLength);
    assert.equal(owner.vortexOwner(), vortex); assert.equal(vortex.pool, s.pool); assert.equal(vortex.records, players);
    const sid = s.factory.create(123, 0), raw = s.pool.physical(sid); s.ownerMode.battle = true;
    assert.ok(raw[11] & 4); vortex.set(sid, 1);
    assert.equal(raw[34], 1); assert.equal(playerView.getUint32(0xb4 + 0x7c, true), sid); assert.equal(playerView.getUint32(0xb4 + 0x80, true), sid);
    assert.equal(refresh, 1); assert.equal(gameplay.mapRevision().value, 1);
    raw[11] &= ~4; const position = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
    position.setFloat32(14, 10.75, true); position.setFloat32(18, 20.9, true);
    assert.throws(() => vortex.set(sid, 2), /신전 진단 중단/);
    assert.match(detail.value, /islandList.totalIslandIds=0\n/); assert.match(detail.value, /oldPlayerId=1\nnewPlayerId=2\n/);
    assert.deepEqual(events, [['0', '\\Ns\\O\\Vortex.cpp', 0x235]]);
    assert.equal(playerView.getUint32(0xb4 + 0x7c, true), 0); assert.equal(raw[34], 1); assert.equal(refresh, 1);
    // 실제 표면과 섬을 연결한 뒤 같은 신전의 섬 소유·영역 투표·생산 경로를 수행한다.
    owner.bindRandom(app._clientRandom); const islands = owner.islands(); islands.add(1, 0);
    islands.setBounds(0, { left: 1, top: 1, right: 30, bottom: 30 }); playerView.setUint32(2 * 0xb4 + 0x78, 127, true);
    const surface = s.factory.create(97, 0), ground = s.pool.physical(surface), groundView = new DataView(ground.buffer, ground.byteOffset, ground.byteLength);
    groundView.setUint16(8, 0, true); groundView.setFloat32(14, 10, true); groundView.setFloat32(18, 20, true); s.hash.view(0)[21 * 256 + 11] = surface;
    vortex.set(sid, 2);
    assert.equal(islands.owner(0), 2); assert.equal(raw[34], 2); assert.equal(playerView.getUint32(2 * 0xb4 + 0x7c, true), sid);
    assert.equal(playerView.getUint32(2 * 0xb4 + 0x78, true), 0); assert.equal(refresh, 2); assert.equal(s.borrowed, false);
});

test('Native 장기 신전 삭제 전처리는 실제 Damageable과 현재 Player 기록을 사용한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const wallet = [], spRefresh = [], rewardHooks = { creditWallet: (owner, amount) => wallet.push([owner, amount]), refreshSp: () => spRefresh.push(true) };
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay, rewardHooks), devices = new ClientConstructionDevices(s);
    const product = buildProductNativeClientDevices(app, s); s.bindPostPopDevices(product.postPop); s.bindResourceDevices(product.resource);
    s.bindProcessDevices(product.process); s.bindDamageableDevices(product.damageable); s.enablePatchDestroyDiagnostics();
    let refresh = 0; devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden, refreshProduction: () => { refresh += 1; } });
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices);
    owner.bindRegionContext(app._clientKencloud); owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    const pre = owner.vortexPreDestroy(), sid = s.factory.create(123, 0), raw = s.pool.physical(sid), players = app._clientPlayers.records();
    const playerView = new DataView(players.buffer, players.byteOffset, players.byteLength); raw[34] = 1; raw[40] = 9;
    playerView.setUint32(0xb4 + 0x7c, sid, true); playerView.setUint32(0xb4 + 0x80, sid, true);
    playerView.setUint32(0xb4 + 0x84, sid, true); playerView.setUint32(0xb4 + 0x88, sid, true);
    assert.equal(owner.vortexPreDestroy(), pre); pre.preDestroy(sid, 0);
    assert.deepEqual([0x7c, 0x80, 0x84, 0x88].map(offset => playerView.getUint32(0xb4 + offset, true)), [0, 0, 0, 0]);
    // 일반 신전은 같은 섬의 신전·소유자와 등록 목록을 지우고 실제 영역 투표 및 생산 갱신을 수행한다.
    owner.bindRandom(app._clientRandom); s.authority.boss = false; s.loadingDepth = 0;
    const next = s.factory.create(123, 0), temple = s.pool.physical(next), templeView = new DataView(temple.buffer, temple.byteOffset, temple.byteLength);
    temple[34] = 1; temple[40] = 0; templeView.setFloat32(14, 20, true); templeView.setFloat32(18, 21, true);
    const islands = owner.islands(); islands.add(1, 0); islands.setBounds(0, { left: 1, top: 1, right: 30, bottom: 30 }); islands.setTemple(0, next);
    const groundSid = s.factory.create(97, 0), ground = s.pool.physical(groundSid), groundView = new DataView(ground.buffer, ground.byteOffset, ground.byteLength);
    groundView.setUint16(8, 0, true); groundView.setFloat32(14, 20, true); groundView.setFloat32(18, 21, true); s.hash.view(0)[21 * 256 + 20] = groundSid;
    s.sidLists.temples.append(next); s.sidLists.residences.append(next); playerView.setUint32(0xb4 + 0x7c, next, true);
    pre.preDestroy(next, 0);
    assert.equal(islands.temple(0), 0); assert.equal(islands.owner(0), 0); assert.equal(s.sidLists.temples.items().includes(next), false);
    assert.equal(s.sidLists.residences.items().includes(next), false); assert.equal(playerView.getUint32(0xb4 + 0x7c, true), 0); assert.equal(refresh, 2);
    assert.equal(wallet.length, 1); assert.equal(wallet[0][0], 0); assert.equal(spRefresh.length, 1);
    assert.equal(s.borrowed, false);
});

test('Native 장기 신전 상승은 현재 섬·표면 TYPE·게임 난수와 실제 가상 삭제를 사용한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const packets = [], gameplay = app._clientGameplay, s = storage(game, packet => packets.push(Uint8Array.from(packet)), app._clientSp.store(), gameplay);
    const product = buildProductNativeClientDevices(app, s); s.bindPostPopDevices(product.postPop); s.bindResourceDevices(product.resource);
    s.bindProcessDevices(product.process); s.enablePatchDestroyDiagnostics();
    const devices = new ClientConstructionDevices(s);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices);
    assert.throws(() => owner.vortexAscend(), /난수 owner 미결합/);
    owner.bindRandom(app._clientRandom); owner.bindRegionContext(app._clientKencloud);
    owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    const ascend = owner.vortexAscend(), islands = owner.islands(), oldFlags = s.types[112].flags2;
    try {
        assert.equal(owner.vortexAscend(), ascend); assert.equal(ascend.pool, s.pool);
        islands.add(1, 0); islands.add(2, 1); islands.setBounds(1, { left: 1, top: 1, right: 30, bottom: 30 });
        assert.equal(ascend.countForeignOwnedIslands(1), 1); islands.setOwner(1, 1); assert.equal(ascend.countForeignOwnedIslands(1), 0);
        const temple = s.factory.create(123, 0), templeRaw = s.pool.physical(temple), templeView = new DataView(templeRaw.buffer, templeRaw.byteOffset, templeRaw.byteLength);
        templeRaw[34] = 1; templeView.setFloat32(14, 20, true); templeView.setFloat32(18, 21, true);
        const surface = s.factory.create(97, 0), ground = s.pool.physical(surface), groundView = new DataView(ground.buffer, ground.byteOffset, ground.byteLength);
        groundView.setUint16(8, 0, true); groundView.setFloat32(14, 20, true); groundView.setFloat32(18, 21, true); s.hash.view(0)[21 * 256 + 20] = surface;
        const target = s.createAsset(112, 0), raw = s.pool.physical(target), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
        raw[34] = 2; view.setFloat32(14, 20, true); view.setFloat32(18, 21, true); s.types[112].flags2 = 0;
        s.spots[21 * 256 + 20] = 2; view.setUint16(4, s.hash.bucket(1, 20, 21), true); s.hash.setBucket(1, 20, 21, target);
        s.links.noIslandType = 97; assert.equal(ascend.candidate(target, 0, 1), false);
        s.links.noIslandType = 157; assert.equal(ascend.candidate(target, 0, 1), true);
        const seed = app._clientRandom.game.state; assert.equal(ascend.tick(temple, 1), true);
        assert.notEqual(app._clientRandom.game.state, seed); assert.ok(s.pool.slot(target)[11] & 1); assert.ok(packets.length > 0); assert.equal(s.borrowed, false);
    } finally { s.types[112].flags2 = oldFlags; }
});

test('Native 장기 신전 장치는 실제 저장소의 소유자·삭제·정기 분배에 연결된다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const packets = [], gameplay = app._clientGameplay, s = storage(game, packet => packets.push(Uint8Array.from(packet)), app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s);
    const product = buildProductNativeClientDevices(app, s); s.bindPostPopDevices(product.postPop); s.bindResourceDevices(product.resource);
    s.bindProcessDevices(product.process); s.bindDamageableDevices(product.damageable); s.enablePatchDestroyDiagnostics();
    const owner = new ClientConstructionBodyOwner(s, gameplay, new RawCampaignConstructionState(), devices), before = s.pool.bytes(), seed = app._clientRandom.game.state;
    assert.throws(() => bindClientConstructionRegionDevices(storage(), owner), /같은 실제/);
    const lease = s.acquirePrepared(); assert.throws(() => bindClientConstructionRegionDevices(s, owner), /World 대여 전에/); lease.release();
    bindClientConstructionRegionDevices(s, owner); assert.deepEqual(s.pool.bytes(), before); assert.equal(app._clientRandom.game.state, seed);
    assert.throws(() => bindClientConstructionRegionDevices(s, owner), /최초|장치 미연결/);
    let refreshes = 0; devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden, refreshProduction: () => { refreshes += 1; } });
    owner.bindRegionContext(app._clientKencloud); owner.bindRandom(app._clientRandom); owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    const sid = s.factory.create(123, 0), raw = s.pool.physical(sid), players = app._clientPlayers.records(), view = new DataView(players.buffer, players.byteOffset, players.byteLength);
    raw[40] = 0; s.setAssetOwner(sid, 1); assert.equal(raw[34], 1); assert.equal(view.getUint32(0xb4 + 0x7c, true), sid); assert.equal(refreshes, 1);
    raw[40] = 9; s.destroyAsset(sid, 0); assert.equal(view.getUint32(0xb4 + 0x7c, true), 0); assert.ok(s.pool.slot(sid)[11] & 1); assert.ok(packets.length > 0);
    const next = s.factory.create(123, 0); s.pool.physical(next)[11] &= ~4;
    const host = s.processes.host, regular = host.attachRegular(new RegularProcess(0, 1), next);
    host.runRegular(regular); assert.equal(regular.count, 1); assert.equal(s.borrowed, false);
});

test('Native 건설 자산: Source 단일 소유·진단 갱신과 대여 없는 조회', () => {
    const s = storage(), before = s.pool.bytes();
    let checking = 3; const reports = [];
    s.bindChecking(() => checking);
    s.bindDisplayDiagnostics({ value: '' }, (...args) => reports.push(args));
    const metadata = s.placementAssets;
    assert.equal(s.placementAssets, metadata);
    assert.deepEqual(metadata.frames[122].frames, game.typeTable.definitions[52].clusters.map(cluster => cluster.code));
    assert.equal(metadata.geometry.decoderDiagnostics.checking(), 3);
    checking = 7; s.bindChecking(() => checking);
    assert.equal(metadata.geometry.decoderDiagnostics.checking(), 7);
    metadata.geometry.decoderDiagnostics.assertion('current', 'file', 23);
    assert.deepEqual(reports, [['current', 'file', 23]]);
    assert.deepEqual([s.borrowed, s.generation], [false, 0]);
    assert.deepEqual(s.pool.bytes(), before);
    const use = s.acquirePrepared(); use.release();
    assert.equal(s.placementAssets, metadata);
    assert.throws(() => storage(null).placementAssets, /Source/);
    const typed = new RawSurfaceStorage(assets.types, assets.frames, data.shapes, { source: game });
    assert.throws(() => typed.placementAssets, /Source/);
    assert.throws(() => bindConstructionCore(typed), /Native/);
    assert.throws(() => bindConstructionRuntime(typed), /Native/);
});

test('Native Canon 진단은 같은 현재 checking과 실제 진단 장치를 decoder에서 읽는다', () => {
    const s = storage(), reports = []; let checking = 0;
    s.bindChecking(() => checking); s.bindDisplayDiagnostics({ value: '' }, (...args) => reports.push(args));
    const diagnostics = s.placementAssets.geometry.decoderDiagnostics;
    const codes = [{ side: 65, variant: 80, number: 1, flags: 0x20 }];
    const pattern = { first: 1, width: 2, height: 1, sides: 'AA', variations: '11', labels: 'ab' };
    const decoder = new CanonDecoder(codes, pattern, 0, 20, 30, null, diagnostics);
    assert.ok(decoder.valid); assert.equal(reports.length, 0);
    checking = 1; decoder.advance(); assert.ok(decoder.valid); assert.equal(reports.length, 1);
    assert.deepEqual(reports[0], ['frame == EMPTY_FRAME || !(typeStruct->frameInfo[frame].flags & FF_CRACKED)', '\\Ns\\O\\Canondecoder.cpp', 0x325]);
    s.bindChecking(() => 0); assert.equal(s.placementAssets.geometry.decoderDiagnostics, diagnostics); assert.equal(diagnostics.checking(), 0);
});

test('Native 건설 본체는 World·Player 전에 구성되고 World 반납 뒤 같은 실제 받침을 확정한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); // 실제 Client 장기 전역만 준비하며 시작 루프와 World는 만들지 않는다.
    app._clientPlayers = new ClientPlayerRecords(); // World 전과 같은 실제 미할당 Player owner를 같은 제품 장치에 전달한다.
    const packets = [], sp = app._clientSp.store(), s = storage(game, packet => packets.push(Uint8Array.from(packet)), sp);
    s.bindPostPopDevices(buildProductNativeClientDevices(app, s).postPop); // AI/선택 관문은 제품의 같은 현재 Client 몸체다.
    s.authority.server = true; s.authority.boss = true; s.ownerMode.battle = true;
    const players = app._clientPlayers, metadata = s.placementAssets, state = new RawCampaignConstructionState();
    const bounds = makePlayerGeyserBoundsState(s.ownerMode, { mission: false, mapSize: 0, puzzlePieceType: 107, playerDirections: s.geyserPlayerDirections, decoderDiagnostics: metadata.geometry.decoderDiagnostics });
    let reads = 0, refreshes = 0; // Player 선택과 실제 확정의 표시 갱신 횟수다.
    const runtime = { ...bindConstructionRuntime(s), players: () => { reads += 1; return players.records(); } }, before = s.pool.bytes();
    const effects = { configInt: (key, fallback) => fallback, wallSeconds: forbidden, refresh: () => { refreshes += 1; }, negativeQuantity: forbidden, boundsAssertion: forbidden };
    const body = new RawCampaignConstructionBindings(runtime, s.reward, sp, s.rewardState, metadata.frames, s.chunks, null, null, state, bounds, s.recentGeysers, s.sidLists.geysers, effects);
    assert.equal(players.initialized(), false); assert.equal(players.base(), 0); assert.equal(reads, 0); assert.deepEqual([s.borrowed, s.generation], [false, 0]); assert.deepEqual(s.pool.bytes(), before);
    state.notice.historyCounter = 17; // 같은 장기 상태가 짧은 World의 수명 전후에 보존되는지 확인한다.
    const random = new GameRandom(123); body.populateGeysers(0, random, {}, {}); assert.equal(random.state, 123); assert.equal(players.base(), 0);
    const links = Object.assign(new BridgeConnectState(), { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(s.types, s.frames, s.shapes, links, 97, { storage: s }); world.dispose();
    world.create = forbidden; world.pop = forbidden; world.destroy = forbidden; // 반납한 World로 잘못 우회하면 명시 실패한다.
    assert.equal(s.borrowed, false); assert.equal(body.pool, s.pool); assert.equal(state.notice.historyCounter, 17); assert.equal(reads, 0);
    assert.equal(body.confirmSupport({ type: 157, x: 100, y: 100, player: 0, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 }), true);
    const packet = body.lastPacket(); assert.deepEqual([packet.length, packet[0], packet[1], packet[26]], [45, 1, 0x3f, 9]);
    assert.equal(packets.length, 1); assert.deepEqual([...packets[0].subarray(0, 45)], [...packet]);
    // 전송한 SID마다 실제 같은 Pool/Hash/spot의 받침 등록과 위치를 확인한다.
    for (let index = 0; index < 9; index += 1) {
        const sid = packet[27 + index * 2] | packet[28 + index * 2] << 8, raw = s.pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
        const x = Math.trunc(view.getFloat32(14, true)), y = Math.trunc(view.getFloat32(18, true));
        assert.ok(sid >= s.pool.layout.serverFirst && raw[10] === 157 && !(raw[11] & 15) && !(raw[40] & 1));
        assert.equal(s.hash.entries(0)[y * 256 + x], sid); assert.ok(s.spots[y * 256 + x] & 2);
    }
    assert.ok(refreshes > 0); assert.equal(players.base(), 0); assert.equal(reads, 0); assert.equal(s.borrowed, false);
});

test('Native 건설 패턴은 실제 Client 장기 TYPE과 요청 전역을 현재 값으로 공유한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), state = new RawCampaignConstructionState(), before = s.pool.bytes();
    assert.throws(() => bindClientConstructionPatterns(storage(), gameplay, state), /같은 실제/);
    bindClientConstructionPatterns(s, gameplay, state); bindClientConstructionPatterns(s, gameplay, state);
    const aux = gameplay.gameAux(); aux.puzzlePieceType = 108; aux.thunderCannonType = 130; aux.rainCannonType = 128; aux.windBlockerType = 143;
    s.links.noIslandType = 100; gameplay.player.battleOwner = 2; s.ownerMode.fort = true; aux.constructionDisplaceGenus = 0x200;
    const expected = [108, 82, 94, 100, 130, 128, 140, 143];
    assert.deepEqual(state.place.currentPatternTypes(), expected); assert.deepEqual(state.confirm.patternTypesRead(), expected);
    assert.deepEqual(state.clear.currentPatternTypes(), expected); assert.deepEqual(state.request.currentPatternTypes(), expected);
    assert.equal(state.request.editorNow(), true); assert.equal(state.request.localPlayerNow(), 2); assert.equal(state.request.displaceGenusNow(), 0x200);
    assert.equal(state.request.islandTypeNow(), 94); assert.equal(state.request.noIslandTypeNow(), 100); assert.equal(state.clear.bridgeTypeNow(), 82);
    aux.resetForGeneralWorld(); assert.deepEqual(state.place.currentPatternTypes(), expected);
    const other = storage(game, forbidden, app._clientSp.store(), gameplay);
    assert.throws(() => bindClientConstructionPatterns(other, gameplay, state), /다른 owner/);
    assert.equal(app._clientPlayers.base(), 0); assert.deepEqual([s.borrowed, s.generation], [false, 0]); assert.deepEqual(s.pool.bytes(), before);
});

test('Native 건설 전역은 같은 Client의 권한·배치·이력·간헐천·진단을 공유한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), state = new RawCampaignConstructionState(), aux = gameplay.gameAux();
    bindClientConstructionGlobals(s, gameplay, state); bindClientConstructionGlobals(s, gameplay, state);
    s.authority.boss = false; s.authority.server = false; gameplay.player.battleOwner = 3; gameplay.player.playerKnown = 2; gameplay.world.missionPost = true;
    gameplay.fullDeck().value = 1; aux.constructionBlocked = 7; aux.nuggetType = 153; aux.daisType = 164; aux.priestType = 159;
    aux.geyserType = 121; aux.emptyGeyserType = 83; aux.terrainType = 96; aux.firstLocalGeyserQuantity = 6; aux.lastLocalGeyserQuantity = 7; s.ownerMode.fort = true;
    assert.equal(state.place.authorityNow(), false); assert.equal(state.clear.authorityNow(), false); assert.equal(state.notice.authorityNow(), false); assert.equal(state.geyser.readBoss(), false);
    assert.equal(state.place.serverNow(), false); assert.equal(state.place.localPlayerNow(), 3); assert.equal(state.notice.localPlayerNow(), 3);
    assert.equal(state.place.battleShownNow(), true); assert.equal(state.place.chargeBlockedRead(), true); assert.equal(state.command.chargeBlockedRead(), true);
    assert.deepEqual([state.command.blocked, state.command.localPlayer, state.place.nuggetTypeNow(), state.place.bridgeLifeNow()], [7, 3, 153, 5]);
    state.command.blocked = 99; state.command.localPlayer = 8; assert.deepEqual([aux.constructionBlocked, gameplay.player.battleOwner, state.command.blocked, state.command.localPlayer], [7, 3, 7, 3]);
    assert.equal(state.confirm.skipBuilderCheckNow(), true); assert.deepEqual([state.notice.daisTypeNow(), state.notice.priestTypeNow()], [164, 159]);
    assert.equal(state.notice.sharedHistory, gameplay.camera().constructionHistory()); state.notice.setHistoryCounter(23); assert.equal(gameplay.camera().constructionHistory().index, 23);
    assert.deepEqual([state.geyser.readFort(), state.geyser.readGeyserType(), state.geyser.readEmptyGeyserType(), state.geyser.readIsleType(), state.geyser.readFirstQuantity(), state.geyser.readLastQuantity()], [true, 121, 83, 96, 6, 7]);
    const consumers = [state.request, state.confirm, state.place, state.clear], geometry = s.placementAssets.geometry;
    // 각 소비자가 결합 시 같은 진단 객체를 조회하는지 확인한다.
    for (const target of consumers) assert.equal(target.decoderDiagnostics, geometry.decoderDiagnostics);
    const previous = geometry.decoderDiagnostics, reports = [], replacement = { checking: () => 1, assertion: (...args) => reports.push(args) };
    geometry.decoderDiagnostics = replacement;
    // 네 소비자가 교체된 장치로 실제 디코더 진단을 호출하는지 확인한다.
    for (const target of consumers) {
        assert.equal(target.decoderDiagnostics, replacement);
        const decoder = new CanonDecoder([{ side: 65, variant: 80, number: 1, flags: 0x20 }], { first: 1, width: 2, height: 1, sides: 'AA', variations: '11', labels: 'ab' }, 0, 20, 30, null, target.decoderDiagnostics);
        decoder.advance();
    }
    assert.equal(reports.length, 8); geometry.decoderDiagnostics = previous;
    // 원래 장치로 복귀할 때도 네 소비자의 조회가 갱신되는지 확인한다.
    for (const target of consumers) assert.equal(target.decoderDiagnostics, previous);
    const other = storage(game, forbidden, app._clientSp.store(), gameplay); assert.throws(() => bindClientConstructionGlobals(other, gameplay, state), /다른 owner/);
    assert.equal(state.place.sharedAuthority(), false); assert.equal(app._clientPlayers.base(), 0); assert.deepEqual([s.borrowed, s.generation], [false, 0]);
});

test('Native 장기 Bounds는 현재 옵션·방향·미션·TYPE과 실제 저장소를 읽는다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), options = gameplay.battleOptionsOwner();
    const bounds = makeClientConstructionBounds(s, gameplay), state = new RawCampaignConstructionState(), devices = new ClientConstructionDevices(s);
    assert.throws(() => makeClientConstructionBounds(storage(), gameplay), /같은 실제/);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, devices), body = owner.body(app._clientSp, app._clientPlayers, options);
    assert.equal(bounds.ownerMode, s.ownerMode); assert.equal(bounds.decoderDiagnostics, s.placementAssets.geometry.decoderDiagnostics);
    assert.equal(bounds.playerDirections, s.geyserPlayerDirections); assert.equal(app._clientPlayers.base(), 0);
    s.ownerMode.battle = true; s.links.mission = false; s.geyserPlayerDirections[1] = 2; options[6] = 0;
    assert.deepEqual(body.playerBounds.placement(1, new Uint8Array(6)), { left: 10, top: 7, right: 12, bottom: 9 });
    options[6] = 3; assert.deepEqual(body.playerBounds.placement(1, new Uint8Array(6)), { left: 13, top: 7, right: 15, bottom: 9 });
    s.geyserPlayerDirections[1] = 4; assert.deepEqual(body.playerBounds.placement(1, new Uint8Array(6)), { left: 7, top: 13, right: 9, bottom: 15 });
    s.links.mission = true; gameplay.gameAux().puzzlePieceType = 188;
    assert.equal(bounds.mission, true); assert.equal(bounds.puzzlePieceType, 188);
    assert.throws(() => body.playerBounds.placement(1, new Uint8Array(6)), /타입\/패턴 물리 범위/);
    assert.equal(owner.currentBody(), body); assert.equal(app._clientPlayers.base(), 0); assert.deepEqual([s.borrowed, s.generation], [false, 0]);
});

test('Native 장기 건설 확정은 같은 기록기 playing과 현재 weak context를 선택한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, packets = [], replay = new ClientBuildReplayGlobals(), state = new RawCampaignConstructionState();
    const s = storage(game, packet => packets.push(Uint8Array.from(packet)), app._clientSp.store(), gameplay);
    s.bindPostPopDevices(buildProductNativeClientDevices(app, s).postPop); s.authority.boss = true; s.authority.server = true; s.ownerMode.battle = true;
    const devices = new ClientConstructionDevices(s);
    devices.bind({ configInt: (key, fallback) => fallback, wallSeconds: forbidden, refresh: () => {}, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    assert.throws(() => new ClientConstructionBodyOwner(s, gameplay, state, devices, {}, {}), /같은 실제/);
    assert.throws(() => bindClientConstructionGlobals(s, gameplay, state, {}), /같은 실제/);
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, devices, {}, replay);
    const currentRuntime = { gameplay: { setOwner: (sid, player) => s.setAssetOwner(sid, player) } }; owner.bindRuntime(currentRuntime);
    const body = owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    assert.throws(() => bindClientConstructionGlobals(s, gameplay, state, new ClientBuildReplayGlobals()), /다른 기록기/);
    const request = (x, y) => ({ type: 157, x, y, player: 0, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 });
    assert.equal(state.confirm.recorderEnabledNow(), false); assert.equal(body.confirmSupport(request(60, 60)), true); assert.equal(packets.length, 1);
    const first = new ClientBuildReplayContext(), second = new ClientBuildReplayContext(), labels = [];
    first.state.events[0].name.set([76, 58, 65, 0]); second.state.events[0].name.set([76, 58, 66, 0]);
    first.hooks = { validPoint: () => false, label: (name, sid) => labels.push([name, sid]) };
    second.hooks = { validPoint: () => false, label: (name, sid) => labels.push([name, sid]) };
    replay.current = new WeakRef(first); replay.playing = 0x80000000; assert.equal(state.confirm.recorderEnabledNow(), true);
    assert.equal(body.confirmSupport(request(100, 100)), true); let packet = body.lastPacket();
    const firstSid = packet[27] | packet[28] << 8; assert.deepEqual(labels, [['A', firstSid]]);
    replay.current = new WeakRef(second); assert.equal(body.confirmSupport(request(140, 140)), true); packet = body.lastPacket();
    assert.deepEqual(labels, [['A', firstSid], ['B', packet[27] | packet[28] << 8]]);
    second.dispose(); assert.throws(() => body.confirmSupport(request(180, 180)), /호스트 수명 종료/);
    assert.equal(packets.length, 4); assert.equal(labels.length, 2); assert.equal(owner.currentBody(), body); assert.equal(app._clientPlayers.base(), 0);
});

test('장기 건설 Runtime은 선택 중 실제 pin·함수를 유지하고 반납 뒤 새 대여만 고른다', () => {
    const s = storage(), runtime = new ClientConstructionRuntime(s), trace = [], whole = { id: 7 };
    let released = 0, handle, selectedPin;
    const next = { gameplay: { request: { displace: () => { trace.push('next'); throw new Error('다음 실제 효과 실패'); } } } };
    const first = { pin: () => { trace.push('pin'); selectedPin = createRuntimePin(whole, () => { released += 1; }); return selectedPin; },
        gameplay: { request: { displace: () => { trace.push('first'); handle.release(); assert.equal(selectedPin.owner, whole);
            assert.throws(() => runtime.bind(next), /다른 Runtime/); throw new Error('선택 실제 효과 실패'); } } } };
    const call = runtime.forward(current => current.gameplay.request.displace);
    assert.throws(() => call(), /Runtime 효과 미연결/); assert.throws(() => runtime.bind(null), /실제 현재 Runtime/);
    handle = runtime.bind(first); assert.equal(runtime.bind(first), handle); assert.throws(() => runtime.bind(next), /다른 Runtime/);
    assert.throws(() => call(1, 2, 3, 4), /선택 실제 효과 실패/); assert.equal(released, 1); assert.equal(selectedPin.owner, null);
    assert.throws(() => call(), /Runtime 효과 미연결/); const nextHandle = runtime.bind(next);
    assert.throws(() => call(), /다음 실제 효과 실패/); assert.deepEqual(trace, ['pin', 'first', 'next']);
    const missing = runtime.forward(current => current.gameplay.request.cancel); assert.throws(() => missing(), /효과 본문 누락/);
    nextHandle.release(); assert.throws(() => call(), /Runtime 효과 미연결/);
    let badHandle; const bad = { pin: () => createRuntimePin(whole, () => { throw new Error('pin 반납 실패'); }),
        gameplay: { request: { displace: () => { badHandle.release(); return true; } } } };
    badHandle = runtime.bind(bad); assert.throws(() => call(), /pin 반납 실패/); // pin 반납 자체가 실패해도 선택 중인 대여 기록은 정리한다.
    runtime.bind(next).release(); assert.equal(runtime.matches(s), true); assert.equal(s.borrowed, false);
});

test('Native 건설 본체는 큰 효과를 현재 Runtime에서 선택하고 반납 뒤 다시 고르지 않는다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), state = new RawCampaignConstructionState();
    const devices = new ClientConstructionDevices(s), trace = [], whole = { value: 1 }; let released = 0, lease, pin;
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    // 배치 파이프라인은 별도 미완료 단계이므로 이 검사는 현재 입력의 MayPlace 경계만 지정한다.
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, devices, { request: { mayPlace: () => true } });
    const body = owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    s.types[75].flags2 |= 0x200; gameplay.gameAux().constructionDisplaceGenus = 0x200;
    const request = { type: 75, x: 20, y: 21, player: 1, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 };
    assert.throws(() => body.request(request), /Runtime 효과 미연결/);
    const next = { gameplay: { request: { displace: () => { trace.push('next'); throw new Error('다음 실제 밀어내기 실패'); } } } };
    const first = { pin: () => { pin = createRuntimePin(whole, () => { released += 1; }); return pin; },
        gameplay: { request: { displace: () => { trace.push('first'); lease.release(); assert.equal(pin.owner, whole);
            assert.throws(() => owner.bindRuntime(next), /다른 Runtime/); throw new Error('선택 실제 밀어내기 실패'); } } } };
    lease = owner.bindRuntime(first); assert.throws(() => body.request(request), /선택 실제 밀어내기 실패/);
    assert.equal(released, 1); assert.equal(pin.owner, null); assert.equal(owner.currentBody(), body);
    const nextLease = owner.bindRuntime(next); assert.throws(() => body.request(request), /다음 실제 밀어내기 실패/);
    nextLease.release(); assert.throws(() => body.request(request), /Runtime 효과 미연결/);
    // 실제 취소 몸체의 송신도 같은 현재 Runtime만 선택한다. 너겟은 환불을 건너뛴다.
    const sent = [], transport = { effects: { presentation: { sendReject: (player, packet) => sent.push([player, packet]) } } };
    const transportLease = owner.bindRuntime(transport); body.reject(154, 1, 20, 21, 2, 3);
    assert.deepEqual(sent, [[1, { x: 20, y: 21, type: 154, argument: 2, direction: 3 }]]);
    transportLease.release(); assert.throws(() => body.reject(154, 1, 20, 21, 2, 3), /Runtime 효과 미연결/);
    assert.deepEqual(trace, ['first', 'next']); assert.equal(app._clientPlayers.base(), 0); assert.equal(s.borrowed, false);
});

test('Native 장기 본체 소유자는 World·Player 전 한번 생성하고 반납 뒤 같은 실제 본체를 쓴다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, players = app._clientPlayers, sp = app._clientSp, options = gameplay.battleOptionsOwner(), packets = [];
    const s = storage(game, packet => packets.push(Uint8Array.from(packet)), sp.store(), gameplay);
    s.bindPostPopDevices(buildProductNativeClientDevices(app, s).postPop);
    s.authority.server = true; s.authority.boss = true; s.ownerMode.battle = true;
    const state = new RawCampaignConstructionState();
    let refreshes = 0;
    const devices = new ClientConstructionDevices(s);
    const effects = { configInt: (key, fallback) => fallback, wallSeconds: forbidden, refresh: () => { refreshes += 1; }, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden };
    assert.throws(() => new ClientConstructionBodyOwner(storage(), gameplay, state, devices), /같은 실제/);
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, devices), before = s.pool.bytes();
    assert.throws(() => owner.currentBody(), /미구성/);
    assert.throws(() => owner.body(sp, players, options), /장치 미연결/);
    devices.bind(effects);
    state.confirm.patternTypesRead = () => [107, 82, 94, 156, 131, 129, 140, 142]; // 구성 실패 후에도 본체를 공개하지 않는다.
    assert.throws(() => owner.body(sp, players, options), /현재 전역 불일치/);
    assert.throws(() => owner.currentBody(), /미구성/);
    bindClientConstructionGlobals(s, gameplay, state); // 같은 실제 전역으로 재결합한 뒤 재시도한다.
    const currentRuntime = { gameplay: { setOwner: (sid, player) => s.setAssetOwner(sid, player) } }; owner.bindRuntime(currentRuntime);
    const body = owner.body(sp, players, options);
    assert.equal(owner.currentBody(), body); assert.equal(owner.body(sp, players, options), body);
    assert.throws(() => owner.body(sp, new ClientPlayerRecords(), options), /다른 owner/);
    assert.throws(() => owner.body(sp, players, new Uint8Array(87)), /같은 실제 owner/);
    assert.equal(players.base(), 0); assert.deepEqual([s.borrowed, s.generation], [false, 0]); assert.deepEqual(s.pool.bytes(), before);
    state.notice.setHistoryCounter(17);
    const random = new GameRandom(123); body.populateGeysers(0, random, {}, {}); assert.equal(random.state, 123);
    const links = Object.assign(new BridgeConnectState(), { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(s.types, s.frames, s.shapes, links, 97, { storage: s }); world.dispose();
    world.create = forbidden; world.pop = forbidden; world.destroy = forbidden;
    assert.equal(owner.body(sp, players, options), body); assert.equal(state.notice.historyCounterNow(), 17); assert.equal(body.pool, s.pool);
    assert.equal(body.confirmSupport({ type: 157, x: 100, y: 100, player: 0, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 }), true);
    assert.deepEqual([body.lastPacket().length, body.lastPacket()[1], body.lastPacket()[26]], [45, 0x3f, 9]);
    assert.equal(packets.length, 1); assert.ok(refreshes > 0); assert.equal(players.base(), 0); assert.equal(s.borrowed, false);
});

test('장기 Client 장치는 선택 중 교체·실패와 반납 뒤 재선택 거부를 보존한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s);
    const state = new RawCampaignConstructionState();
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, devices);
    let calls = 0;
    const next = { configInt: () => { calls += 1; throw new Error('다음 Client 설정 실패'); }, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden };
    const first = { ...next, configInt: () => { calls += 1; devices.bind(next); throw new Error('선택 Client 설정 실패'); } };
    devices.bind(first);
    const body = owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner());
    assert.throws(() => body.generateLocalGeysers(), /선택 Client 설정 실패/);
    next.configInt = forbidden; // 이미 결합한 함수 사본은 원래 집합의 이후 변경에 영향을 받지 않는다.
    assert.throws(() => devices.bind({ ...next, tell: null }), /장치 계약/);
    assert.throws(() => body.generateLocalGeysers(), /다음 Client 설정 실패/);
    assert.equal(calls, 2); assert.equal(owner.currentBody(), body); assert.equal(app._clientPlayers.base(), 0);
    devices.release();
    assert.throws(() => body.generateLocalGeysers(), /장치 미연결/);
    assert.throws(() => owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner()), /장치 미연결/);
    assert.equal(owner.currentBody(), body); assert.equal(calls, 2); assert.equal(s.borrowed, false);
    devices.bind({ ...next, configInt: () => { devices.release(); return 45; } });
    const selected = devices.effects(); assert.equal(selected.configInt('test', 0), 45);
    assert.throws(() => selected.configInt('test', 0), /장치 미연결/);
    devices.bind(next); assert.equal(owner.body(app._clientSp, app._clientPlayers, gameplay.battleOptionsOwner()), body);
});

test('Native 건설 Runtime: 같은13부품과 반납된 World를 참조하지 않는 실제 방송', () => {
    const packets = [], s = storage(game, packet => packets.push(packet)), before = s.pool.bytes(), runtime = bindConstructionRuntime(s), core = runtime.core;
    assert.deepEqual([core.pool, core.hash, core.spots, core.types, core.frames, core.bookkeeping, core.ownerMode, core.factory,
        core.owner, core.building, core.virtualDestroy, core.surfaces, core.bridgeState],
    [s.pool, s.hash, s.spots, s.types, s.frames, s.postPopState, s.ownerMode, s.factory,
        s.owner, s.building, s.virtualDestroy, s.surfaceLifetime, s.links]);
    assert.deepEqual([s.borrowed, s.generation], [false, 0]); assert.deepEqual(s.pool.bytes(), before);
    const links = Object.assign(new BridgeConnectState(), { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(s.types, s.frames, s.shapes, links, 97, { storage: s });
    const borrowed = bindConstructionRuntime(world);
    world.dispose();
    // 짧은 World의 메서드는 더 이상 호출될 수 없어야 한다. Native 선택은 장기 저장소의 실제 장치만 사용한다.
    world.create = forbidden; world.pop = forbidden; world.destroy = forbidden;
    assert.equal(borrowed.storage, s);
    const sid = borrowed.create(75, 0), packet = new Uint8Array(8);
    assert.equal(s.pool.slot(sid)[10], 75);
    borrowed.broadcast(packet); assert.equal(packets[0], packet);
    assert.equal(s.borrowed, false);
});
