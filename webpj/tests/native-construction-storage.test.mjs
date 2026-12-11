// Native 건설의 장기 Source/Core/Runtime을 실제 자산·물리로 대조한다. 게임/창을 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { GameAssets } from '../www/assets/game-assets.js';
import { CampaignSessionAssets } from '../www/core/raw-campaign-session-owners.js';
import { RawCampaignConstructionBindings, RawCampaignConstructionState, bindConstructionCore, bindConstructionRuntime, makePlayerGeyserBoundsState } from '../www/core/raw-campaign-construction-bindings.js';
import { RawSurfaceStorage } from '../www/core/raw-surface-storage.js';
import { RawSurfaceWorld } from '../www/core/raw-surface-world.js';
import { BridgeConnectState } from '../www/core/raw-bridge-connect.js';
import { FortSerializationGlobals } from '../www/core/fort-serialization-globals.js';
import { ScrambledSpStore } from '../www/core/sp-store.js';
import { GameRandom } from '../www/core/random.js';
import { ClientPlayerRecords } from '../www/core/client-player-records.js';
import { ClientConstructionBodyOwner, ClientConstructionDevices, bindClientConstructionPatterns } from '../www/core/client-construction-backing.js';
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
function storage(source = game, broadcast = forbidden, sp = new ScrambledSpStore(new GameRandom(55), () => 123), gameplay = null) {
    const s = new RawSurfaceStorage(assets.types, assets.frames, data.shapes, { source, ...(gameplay ? { authority: gameplay.authority(), gameAux: gameplay.gameAux() } : {}) });
    s.bindTransmissionDevices({ broadcast, connected: forbidden, send: forbidden });
    s.bindSerializationGlobals(new FortSerializationGlobals());
    s.bindRewardDevices({ sp, editor: { value: 0 }, refreshSp: forbidden, creditWallet: forbidden });
    s.bindPostPopDevices({ aiNotice: forbidden, localOwner: forbidden, recheckSelection: forbidden });
    s.bindDeletionDevices({ unitLost: forbidden, rememberPlacement: forbidden });
    s.bindDisplayDevices({ view: () => ({ cameraX: 0, cameraY: 0, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }),
        suppressed: () => true, invalidate: forbidden, metaRefresh: forbidden });
    return s;
}

test('Native 건설 자산: Source 단일 소유·진단 갱신과 대여 없는 조회', () => {
    const s = storage(), before = s.pool.bytes();
    let checking = 3; const reports = [];
    s.bindChecking(() => checking);
    s.bindDisplayDiagnostics({ value: '' }, (...args) => reports.push(args));
    const metadata = s.placementAssets;
    assert.equal(s.placementAssets, metadata);
    assert.deepEqual(metadata.frames[122].frames, game.typeTable.definitions[52].clusters.map(cluster => cluster.code));
    assert.equal(metadata.geometry.decoderDiagnostics.checking, 3);
    checking = 7; s.bindChecking(() => checking);
    assert.equal(metadata.geometry.decoderDiagnostics.checking, 7);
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

test('Native 장기 본체 소유자는 World·Player 전 한번 생성하고 반납 뒤 같은 실제 본체를 쓴다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, players = app._clientPlayers, sp = app._clientSp, options = gameplay.battleOptionsOwner(), packets = [];
    const s = storage(game, packet => packets.push(Uint8Array.from(packet)), sp.store(), gameplay);
    s.bindPostPopDevices(buildProductNativeClientDevices(app, s).postPop);
    s.authority.server = true; s.authority.boss = true; s.ownerMode.battle = true;
    const state = new RawCampaignConstructionState(), metadata = s.placementAssets;
    const bounds = makePlayerGeyserBoundsState(s.ownerMode, { mission: false, mapSize: 0, puzzlePieceType: 107, playerDirections: s.geyserPlayerDirections, decoderDiagnostics: metadata.geometry.decoderDiagnostics });
    let refreshes = 0;
    const devices = new ClientConstructionDevices(s);
    const effects = { configInt: (key, fallback) => fallback, wallSeconds: forbidden, refresh: () => { refreshes += 1; }, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden };
    assert.throws(() => new ClientConstructionBodyOwner(storage(), gameplay, state, bounds, devices), /같은 실제/);
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, bounds, devices), before = s.pool.bytes();
    assert.throws(() => owner.currentBody(), /미구성/);
    assert.throws(() => owner.body(sp, players, options), /장치 미연결/);
    devices.bind(effects);
    state.place.noIslandType = 156; // 구성 실패 후에도 본체를 공개하지 않으며 같은 backing을 재시도한다.
    assert.throws(() => owner.body(sp, players, options), /현재 전역 불일치/);
    assert.throws(() => owner.currentBody(), /미구성/);
    state.place.noIslandType = 157;
    const body = owner.body(sp, players, options);
    assert.equal(owner.currentBody(), body); assert.equal(owner.body(sp, players, options), body);
    assert.throws(() => owner.body(sp, new ClientPlayerRecords(), options), /다른 owner/);
    assert.throws(() => owner.body(sp, players, new Uint8Array(87)), /같은 실제 owner/);
    assert.equal(players.base(), 0); assert.deepEqual([s.borrowed, s.generation], [false, 0]); assert.deepEqual(s.pool.bytes(), before);
    state.notice.historyCounter = 17;
    const random = new GameRandom(123); body.populateGeysers(0, random, {}, {}); assert.equal(random.state, 123);
    const links = Object.assign(new BridgeConnectState(), { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(s.types, s.frames, s.shapes, links, 97, { storage: s }); world.dispose();
    world.create = forbidden; world.pop = forbidden; world.destroy = forbidden;
    assert.equal(owner.body(sp, players, options), body); assert.equal(state.notice.historyCounter, 17); assert.equal(body.pool, s.pool);
    assert.equal(body.confirmSupport({ type: 157, x: 100, y: 100, player: 0, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 }), true);
    assert.deepEqual([body.lastPacket().length, body.lastPacket()[1], body.lastPacket()[26]], [45, 0x3f, 9]);
    assert.equal(packets.length, 1); assert.ok(refreshes > 0); assert.equal(players.base(), 0); assert.equal(s.borrowed, false);
});

test('장기 Client 장치는 선택 중 교체·실패와 반납 뒤 재선택 거부를 보존한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); app._clientPlayers = new ClientPlayerRecords();
    const gameplay = app._clientGameplay, s = storage(game, forbidden, app._clientSp.store(), gameplay), devices = new ClientConstructionDevices(s);
    const metadata = s.placementAssets, state = new RawCampaignConstructionState();
    const bounds = makePlayerGeyserBoundsState(s.ownerMode, { mission: false, mapSize: 0, puzzlePieceType: 107, playerDirections: s.geyserPlayerDirections, decoderDiagnostics: metadata.geometry.decoderDiagnostics });
    const owner = new ClientConstructionBodyOwner(s, gameplay, state, bounds, devices);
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
