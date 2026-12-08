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

const forbidden = () => { throw new Error('unselected'); };
const data = realCaptureAssets();
const game = new GameAssets(data.table, data.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

const BASE = ['PlayerTablesAndPackets', 'IslandsAndPriests', 'PlayersAndOwnership', 'BodiesAndTypeTables', 'GunAndCursorViews', 'HitBodies', 'GunBodies', 'Particles', 'Teleport', 'Combat', 'Vortex', 'Assets', 'WorldRuntimeHooks', 'ContentNotices', 'ContentLifetime', 'Production', 'Factories', 'Flare', 'Construction', 'Damageable', 'IceTower', 'CarrierSteal', 'BombPostPop', 'AcidZap', 'AcidFence', 'CarrierRegular', 'SunAviary', 'WindAviary', 'RainAviary', 'ArcSpire', 'Flyer', 'Fence', 'GemReward', 'WorldDeletion', 'WorldRegular', 'WorldTransmission', 'Terrain'];

function scene() {
    const types = buildTypeRecords(game.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    for (const type of game.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    const storage = new RawSurfaceStorage(types, frames, data.shapes, { source: game });
    const sent = [];
    storage.bindTransmissionDevices({ broadcast: packet => { sent.push(packet); }, connected: () => false, send: () => {} });
    const o = new RawCampaignSessionOwners(game, { read: forbidden }, 'thewarbegins', {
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
