// Native Session 결선(b2a~d): 경로 송신 헤더·주문 spawns·주문 정기·Meltdown 방송을 실제 장기 분기로 연결한다. (2026-12-09 WB04-E1837)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { GamePalette } from '../../webpj/www/assets/palette.js';
import { SoundList } from '../../webpj/www/audio/sound-list.js';
import { RawCampaignSessionOwners } from '../../webpj/www/core/raw-campaign-session-owners.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { readData } from '../../webpj/tests/helpers.mjs';
import { typeNumber } from '../../webpj/www/assets/type-table.js';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';
import { ClientPlayerRecords } from '../../webpj/www/core/client-player-records.js';
import { ClientKencloudGlobals } from '../../webpj/www/core/client-kencloud-globals.js';
import { ClientConstructionBodyOwner, ClientConstructionDevices } from '../../webpj/www/core/client-construction-backing.js';
import { RawCampaignConstructionState } from '../../webpj/www/core/raw-campaign-construction-bindings.js';
import { RawPathProcess } from '../../webpj/www/core/raw-path-process.js';

// 선택되지 않아야 하는 장치가 호출되면 시험을 실패시키는 함수이다.
const forbidden = () => { throw new Error('unselected'); };
// 실제 원본 자료에서 읽은 타입 표, 데이터베이스, 도형 자산이다.
const data = realCaptureAssets();
// 실제 자료와 GIFCLOUD 팔레트로 만든 게임 자산이다.
const game = new GameAssets(data.table, data.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

// 장면에 결선할 Client 연결 단계 이름을 원래 순서대로 나열한 목록이다.
const BASE = ['PlayerTablesAndPackets', 'IslandsAndPriests', 'PlayersAndOwnership', 'BodiesAndTypeTables', 'GunAndCursorViews', 'HitBodies', 'GunBodies', 'Particles', 'Teleport', 'Combat', 'Vortex', 'Assets', 'WorldRuntimeHooks', 'ContentNotices', 'ContentLifetime', 'Production', 'Factories', 'Flare', 'Construction', 'Damageable', 'IceTower', 'CarrierSteal', 'BombPostPop', 'AcidZap', 'AcidFence', 'CarrierRegular', 'SunAviary', 'WindAviary', 'RainAviary', 'ArcSpire', 'Flyer', 'Fence', 'GemReward', 'WorldDeletion', 'WorldRegular', 'WorldTransmission', 'Terrain'];

// Native Session 시험용 저장소, 전역, 송신 기록을 갖춘 장면을 만든다.
function scene(queueCommand = undefined) {
    // 첫 World 전에 실제 Client 전역·난수·SP·직렬화 owner를 준비한다.
    const gameplayGlobals = new ClientGameplayGlobals(), randomGlobals = new ClientRandomGlobals();
    const spGlobals = new ClientSpGlobals(randomGlobals, () => 1700000000), templateStorage = new CampaignTemplateStorage();
    spGlobals.store().initialize();
    const types = buildTypeRecords(game.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 게임의 모든 타입에 대해 블록 위치에 프레임 코드 표를 채운다.
    for (const type of game.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    const storage = new RawSurfaceStorage(types, frames, data.shapes, { source: game, authority: gameplayGlobals.authority(), gameAux: gameplayGlobals.gameAux() });
    const sent = [];
    storage.bindTransmissionDevices({ broadcast: packet => { sent.push(packet); }, connected: () => false, send: () => {} });
    // Native 건설 Core가 대여할 같은 현재 장치를 World 획득 전에 결합한다. 보상·삭제·표시 효과는 선택하지 않는다.
    storage.bindSerializationGlobals(templateStorage.serializationGlobals);
    storage.bindRewardDevices({ sp: spGlobals.store(), editor: { get value() { return gameplayGlobals.world.editor; } }, refreshSp: forbidden, creditWallet: forbidden });
    storage.bindPostPopDevices({ aiNotice: forbidden, localOwner: forbidden, recheckSelection: forbidden });
    storage.bindDeletionDevices({ unitLost: forbidden, rememberPlacement: forbidden });
    storage.bindDisplayDevices({ view: forbidden, suppressed: forbidden, invalidate: forbidden, metaRefresh: forbidden });
    // Native Session은 같은 물리·Player·옵션·난수·화면 owner의 장기 건설 본체를 먼저 준비한다.
    const playerRecords = new ClientPlayerRecords(), kencloudGlobals = new ClientKencloudGlobals(), devices = new ClientConstructionDevices(storage);
    devices.bind({ configInt: forbidden, wallSeconds: forbidden, refresh: forbidden, negativeQuantity: forbidden, boundsAssertion: forbidden, format: forbidden, tell: forbidden });
    const constructionGlobals = new ClientConstructionBodyOwner(storage, gameplayGlobals, new RawCampaignConstructionState(), devices);
    constructionGlobals.bindBacking(spGlobals, playerRecords, gameplayGlobals.battleOptionsOwner()); constructionGlobals.bindRandom(randomGlobals); constructionGlobals.bindRegionContext(kencloudGlobals);
    const o = new RawCampaignSessionOwners(game, { read: forbidden }, 'thewarbegins', {
        gameplayGlobals, randomGlobals, spGlobals, templateStorage, playerRecords, kencloudGlobals, constructionGlobals, missionOptions: gameplayGlobals.battleOptionsOwner(),
        unixSeconds: () => 1700000000, soundNames: new SoundList(),
        sound: { wallSeconds: () => 0, play: forbidden, playOnceAt: forbidden, playLoopAt: forbidden, stop: forbidden, isPlaying: forbidden },
        carrierRequest: () => {}, deletion: { selected: () => 0 }, surfaceStorage: storage, assets: { queueCommand },
    });
    try {
        o.initializePlayersAndSp();
        // BASE의 각 이름에 해당하는 connect 메서드를 순서대로 호출해 장면을 결선한다.
        for (const name of BASE) o[`connect${name}`]();
        o.connectWorldInstall({ sections: Array.from({ length: 35 }, () => new Uint8Array(0)) });
        o.connectOutcome(); o.connectAiBrains(); o.connectAiWorld(); o.connectAiProduction(); o.connectBuilding();
        o.connectMotionArrivals(); o.connectMotionInputs(); o.connectCarrierRouting(); o.connectMotionRuntime();
        o.connectPriestPanic(); o.connectRitualPriest(); o.connectRitualTemple(); o.connectRitualDais();
        o.connectRitualAltar(); o.connectDaisLifecycle(); o.connectDaisNotice(); o.connectSalvage(); o.connectCarrierMove();
        o.connectAiMovementAll(); o.connectPathTransmission(); o.connectBridgeCarriers();
        return { o, storage, sent };
    } catch (error) { o.dispose(); storage.dispose(); throw error; }
}

test('Native Session은 장기 Content 정렬·상태·수명을 교체하지 않고 빌린다', () => {
    const s = scene(); // 원격 수입도 같은 장기 장치로 이어지는 실제 Session을 구성한다.
    try {
        assert.equal(s.o.contentForms, s.storage.contentForms);
        assert.equal(s.o.state.contentLifetimeState, s.storage.contentState);
        assert.equal(s.o.lifetime.contents(), s.storage.contentLifetime);
        assert.equal(s.o.hp, s.storage.reward);
        assert.equal(s.o.rewardState, s.storage.rewardState);
        assert.equal(s.o.world.commonDeletion, s.storage.commonDeletion);
        assert.equal(s.o.world.deletionState, s.storage.deletionState);
        s.storage.contentState.notice = 0x020000b5;
        assert.equal(s.o.state.contentLifetimeState.notice, 0x020000b5); // 기존 세션의 입력 소비자도 같은 현재 사건을 읽는다.
    } finally { s.o.dispose(); s.storage.dispose(); }
});

test('Native 경로 writer와 방송은 같은 장기 버퍼를 사용한다', () => {
    const s = scene(), storage = s.storage, original = storage.serializeProcessForm, shared = storage.gameAux.squidTransmission.buffer;
    try {
        const type = s.o.priests.movementProcessType(158), path = s.o.motion.paths.createByConstructor(s.o.core.types[type].constructorAddress);
        assert.ok(path instanceof RawPathProcess);
        storage.serializeProcessForm = (actual, buffer, changed, force) => { // 실제 설치된 writer에 전달되는 버퍼를 관측한다.
            assert.equal(actual, path); assert.equal(buffer, shared); assert.equal(changed, true); assert.equal(force, 0);
            buffer.set([1, 0x30, 24, 0]); return 24;
        };
        const wire = s.o.motionRuntimeModules.pathTransmission, length = wire.writeData(path, true);
        assert.equal(length, 24); wire.transmit(length);
        assert.equal(s.sent.length, 1); assert.equal(s.sent[0], shared); assert.deepEqual([...s.sent[0].subarray(0, 4)], [1, 0x30, 24, 0]);
        assert.throws(() => wire.transmit(shared.length + 1), /길이/u);
    } finally { storage.serializeProcessForm = original; s.o.dispose(); storage.dispose(); }
});

test('Native Session의 세 비행체 역할은 같은 장기 게임 전역을 양방향으로 사용한다', () => {
    const s = scene(), aux = s.storage.gameAux;
    try {
        assert.equal(aux, s.o.gameplayGlobals.gameAux());
        aux.sunFlyerType = 72; aux.windFlyerType = 137; aux.rainFlyerType = 143;
        assert.deepEqual([s.o.sunFlyerType, s.o.windFlyerType, s.o.rainFlyerType], [72, 137, 143]); // 현재 장기 전역의 변경이 기존 Session에 보인다.
        s.o.sunFlyerType = 74; s.o.windFlyerType = 139; s.o.rainFlyerType = 145;
        assert.deepEqual([aux.sunFlyerType, aux.windFlyerType, aux.rainFlyerType], [74, 139, 145]); // Session의 쓰기도 같은 세 칸에 도달한다.
    } finally { s.o.dispose(); s.storage.dispose(); }
});

test('Native Session의 Gump 유형은 같은 표면 저장소를 양방향으로 사용한다', () => {
    const s = scene();
    try {
        assert.equal(s.o.contentFinder, s.o.gameplayGlobals.finder); // 내용물 유형은 별도 finder 소유자다.
        s.storage.containedGumpType = 0x12345678;
        assert.equal(s.o.contentGumpType, 0x12345678); // 기존 Session의 통지·해제 소비자가 표면의 현재 DWORD를 읽는다.
        s.o.contentGumpType = 0x87654321;
        assert.equal(s.storage.containedGumpType, 0x87654321); // Session 쓰기도 같은 장기 물리에 도달한다.
        s.storage.containedUiEvent = 0x02000040;
        assert.equal(s.o.contentUnpopEvent, 0x02000039); // Session의 별도 이벤트는 표면 이벤트와 합치지 않는다.
    } finally { s.o.dispose(); s.storage.dispose(); }
});

test('Native Session의 내용물 UI 사건은 표면 사건과 독립적으로 현재 입력 큐에 전달된다', () => {
    const commands = [], s = scene((...args) => commands.push(args)), pool = s.storage.pool;
    const parent = 16000, child = 16001, parentRaw = pool.physical(parent), childRaw = pool.physical(child);
    const oldParent = parentRaw.slice(), oldChild = childRaw.slice();
    try {
        parentRaw.fill(0); childRaw.fill(0); parentRaw[6] = child & 255; parentRaw[7] = child >>> 8;
        childRaw[10] = s.o.contentGumpType; // 실제 Session 종단이 Gump 종속을 찾도록 지정한다.
        s.storage.containedUiEvent = 0x02000040; s.o.contentUnpopEvent = 0x02000041;
        s.o.containedUnpop.notifyUi(parent);
        s.o.contentUnpopEvent = 0x02000042; s.o.containedUnpop.notifyUi(parent);
        assert.deepEqual(commands, [[0x02000041, parent, 0], [0x02000042, parent, 0]]);
    } finally { parentRaw.set(oldParent); childRaw.set(oldChild); s.o.dispose(); s.storage.dispose(); }
});

test('Native Session은 C++ 지정 21개 가상 표의 사건과 인수를 같은 장기 처리기에 보낸다', () => {
    const s = scene(), storage = s.storage, raw = storage.pool.physical(0), original = raw.slice(0, 4), regular = storage.nativeSessionRegular, seen = [];
    // RawCampaignSession.cpp의 Native 직접 분배 목록이다. 장기 본문의 정확성은 별도 C++ fixture와 실제 LAN 입력으로 대조한다.
    const tables = [0x5196f0, 0x5197a8, 0x519860, 0x519918, 0x50a050, 0x50e668, 0x50e738, 0x50ee08, 0x50f210, 0x5075d8, 0x5076b8, 0x507770, 0x507950, 0x508cc8, 0x50f540, 0x509148, 0x509210, 0x509758, 0x50b570, 0x50a820, 0x50a8e8];
    try {
        storage.nativeSessionRegular = (...args) => { seen.push(args); return 12.5; }; // 실제 Session이 고른 저장소 경계와 인수만 관측한다.
        for (const table of tables) { // 각 현재 가상 표에서 SID·사건·횟수·payload와 반환을 보존한다.
            new DataView(raw.buffer, raw.byteOffset, 4).setUint32(0, table, true);
            assert.equal(s.o.regularModules.regular(0, 123, 7, -2.25), 12.5, table.toString(16));
        }
        assert.deepEqual(seen, tables.map(() => [0, 123, 7, -2.25]));
        storage.nativeSessionRegular = regular;
        for (const table of [0x502cf0, 0x502db0, 0x502c38, 0x5034c8, 0x50cc08, 0xffffffff]) { // 별도 Session 경로와 미지 가상 표는 직접 분배 계약 밖이다.
            assert.equal(storage.handlesNativeSessionRegular(table), false);
            new DataView(raw.buffer, raw.byteOffset, 4).setUint32(0, table, true);
            assert.throws(() => storage.nativeSessionRegular(0, 123, 7, -2.25), /가상 표 계약/u);
        }
    } finally { raw.set(original, 0); storage.nativeSessionRegular = regular; s.o.dispose(); storage.dispose(); }
});

test('Native 주문 spawns는 장기 현재 값을 빌린다', () => {
    const s = scene();
    try {
        s.o.connectDevastationStatus();
        assert.equal(s.o.devastationRegularTypes, null);
        s.o.connectDevastationSummons();
        assert.equal(s.o.windSpellCounts, s.storage.bombSpawns());
        assert.ok(s.o.windSpell);
        assert.ok(s.o.manoSpell);
        // 모든 타입의 spawns 값이 바람 주문의 개수 표에 반영됐는지 확인한다.
        for (const asset of game.types()) {
            const expected = Math.trunc(typeNumber(asset.definition, 'spawns') ?? 0);
            assert.equal(s.o.windSpellCounts[70 + asset.block], expected);
        }
    } finally { s.o.dispose(); s.storage.dispose(); }
});

test('Native 주문 정기는 장기 주문 본문을 빌린다', () => {
    const s = scene();
    try {
        s.o.connectDevastationStatus(); s.o.connectDevastationSummons();
        s.o.connectDevastationEffects(); s.o.connectDevastationStrike();
        s.o.connectDevastationTargets(); s.o.connectDevastationActivation();
        s.o.connectDevastationRegular();
        assert.equal(s.o.devastationRegular, s.storage.bombRegular);
    } finally { s.o.dispose(); s.storage.dispose(); }
});

test('Native Meltdown 방송은 같은 호출별 버퍼를 장기 방송 장치에 직접 넘긴다', () => {
    const s = scene();
    try {
        s.o.connectDevastationStatus(); s.o.connectDevastationSummons();
        s.o.connectDevastationEffects(); s.o.connectDevastationStrike();
        s.o.connectDevastationTargets(); s.o.connectDevastationActivation();
        s.o.connectDevastationRegular(); s.o.connectDevastationEffect();
        s.o.connectMeltdown();
        const packet = new Uint8Array([1, 2, 3, 4]);
        s.o.meltdownModules.hooks.broadcast(packet);
        assert.equal(s.sent.length, 1);
        assert.equal(s.sent[0], packet);
    } finally { s.o.dispose(); s.storage.dispose(); }
});
