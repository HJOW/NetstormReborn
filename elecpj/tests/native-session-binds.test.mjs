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

const forbidden = () => { throw new Error('unselected'); };
const data = realCaptureAssets();
const game = new GameAssets(data.table, data.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

const BASE = ['PlayerTablesAndPackets', 'IslandsAndPriests', 'PlayersAndOwnership', 'BodiesAndTypeTables', 'GunAndCursorViews', 'HitBodies', 'GunBodies', 'Particles', 'Teleport', 'Combat', 'Vortex', 'Assets', 'WorldRuntimeHooks', 'ContentNotices', 'ContentLifetime', 'Production', 'Factories', 'Flare', 'Construction', 'Damageable', 'IceTower', 'CarrierSteal', 'BombPostPop', 'AcidZap', 'AcidFence', 'CarrierRegular', 'SunAviary', 'WindAviary', 'RainAviary', 'ArcSpire', 'Flyer', 'Fence', 'GemReward', 'WorldDeletion', 'WorldRegular', 'WorldTransmission', 'Terrain'];

function scene() {
    // 첫 World 전에 실제 Client 전역·난수·SP·직렬화 owner를 준비한다.
    const gameplayGlobals = new ClientGameplayGlobals(), randomGlobals = new ClientRandomGlobals();
    const spGlobals = new ClientSpGlobals(randomGlobals, () => 1700000000), templateStorage = new CampaignTemplateStorage();
    spGlobals.store().initialize();
    const types = buildTypeRecords(game.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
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
        carrierRequest: () => {}, deletion: { selected: () => 0 }, surfaceStorage: storage,
    });
    try {
        o.initializePlayersAndSp();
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

test('Native 경로 송신 헤더는 장기 writer로 설치된다', () => {
    const s = scene();
    try {
        assert.ok(s.o.motionRuntimeModules.pathTransmission);
    } finally { s.o.dispose(); s.storage.dispose(); }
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

test('Native 주문 spawns는 장기 현재 값을 빌린다', () => {
    const s = scene();
    try {
        s.o.connectDevastationStatus();
        assert.equal(s.o.devastationRegularTypes, null);
        s.o.connectDevastationSummons();
        assert.equal(s.o.windSpellCounts, s.storage.bombSpawns());
        assert.ok(s.o.windSpell);
        assert.ok(s.o.manoSpell);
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
