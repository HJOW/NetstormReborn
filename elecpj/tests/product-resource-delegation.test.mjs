// 제품 resource의 Session pin과 운반 보충의 장기 owner 경계를 검사한다. 창은 실행하지 않는다.
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { GamePalette } from '../../webpj/www/assets/palette.js';
import { GameData, ARCHIVE_PATH, SETUP_PATH } from '../../webpj/www/assets/game-data.js';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { readData } from '../../webpj/tests/helpers.mjs';
import { buildProductNativeClientDevices } from '../../webpj/www/core/product-native-client-devices.js';
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';

// 보호된 실제 TYPE·SHP·팔레트를 읽는다. (2026-12-09 WB04-E1844)
const capture = realCaptureAssets();
const game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

// 같은 앱 장기 전역·설정·Native 저장소를 준비한다. LAN 제공은 흉내낸다. (2026-12-09 WB04-E1844)
function makeNativeApp() {
    const app = new Netstorm({ nativeClientDevices: true });
    app._initializeClientRuntime(false);
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._canMultiplayer = () => true;
    app._initializeClientWorldStorage(game, app._gameData.files);
    assert.equal(app._surfaceStorage.usesNativeTransmissionDevices(), true);
    return app;
}

// resource 위임 시험에서 만든 표면 저장소를 반납한다.
function dispose(app) { app._surfaceStorage.dispose(); }

// 같은 stub Session·pin으로 팩토리 결선을 검증한다. (2026-12-09 WB04-E1844)
function stubbed(app, storage) {
    const devices = buildProductNativeClientDevices(app, storage);
    const gameplay = app._clientGameplay, calls = [], pins = [], released = [];
    const fakeSession = {
        checkCarrierPostPop: (...args) => calls.push(['carrier', ...args]),
        notifyResourceGeyser: (...args) => calls.push(['geyser', ...args]),
        handleResourceDamageable: (...args) => { calls.push(['damageable', ...args]); return -7; },
        startConstruction: (...args) => calls.push(['construct', ...args]),
        destroyResourceObject: (...args) => { calls.push(['destroy', ...args]); return true; },
        handleCarrierResource: (...args) => { calls.push(['carrierRegular', ...args]); return 3; },
    };
    gameplay.requireSession = () => fakeSession;
    gameplay.pinCurrentRuntime = () => { const pin = createRuntimePin({}, () => released.push(pin)); pins.push(pin); return pin; };
    return { devices, calls, pins, released };
}

test('resource 위임은 Session 요구·pin 보유·본체 전달과 값을 보존한다', () => {
    const app = makeNativeApp();
    try {
        const { devices, calls, pins, released } = stubbed(app, app._surfaceStorage);
        devices.resource.carrierCheck(731);
        assert.deepEqual(calls, [['carrier', 731]]);
        devices.resource.damageableRegular(9, 1, 2, 3.5);
        assert.deepEqual(calls[1], ['damageable', 9, 1, 2, 3.5]);
        devices.resource.startConstruction(11);
        assert.deepEqual(calls[2], ['construct', 11, 0]);
        assert.equal(devices.resource.destroy(13, 4), true);
        assert.deepEqual(calls[3], ['destroy', 13, 4]);
        assert.equal(devices.resource.carrierRegular(15, 6, 7, 8.5), 3);
        assert.deepEqual(calls[4], ['carrierRegular', 15, 6, 7, 8.5]);
        app._surfaceStorage.authority.boss = true; app._clientGameplay.world.missionPost = true;
        devices.carrierReplenishment();
        assert.equal(pins.length, 5);
        assert.deepEqual(released, pins);
    } finally { dispose(app); }
});

test('resource 위임은 Session 없이 요구하고 간헐천은 현재 기록을 읽는다', () => {
    const app = makeNativeApp();
    try {
        const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
        assert.throws(() => devices.resource.carrierCheck(1), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.resource.damageableRegular(1, 0, 0, 0), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.resource.startConstruction(1), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.resource.destroy(1, 0), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.resource.carrierRegular(1, 0, 0, 0), /현재 게임 Runtime 미연결/u);
        app._surfaceStorage.authority.boss = true; app._clientGameplay.world.missionPost = true;
        assert.doesNotThrow(() => devices.carrierReplenishment());
        assert.throws(() => app._clientConstruction.currentBody(), /미구성/);
        const construction = app._clientConstruction; app._clientConstruction = null;
        assert.throws(() => devices.carrierReplenishment(), /장기 건설 owner 미연결/); app._clientConstruction = construction;
        // AI가 없으면 간헐천 등록은 Session을 요구하지 않고 조용히 끝난다.
        const records = app._clientPlayers.records();
        assert.equal(records.length, 1620);
        records.fill(0);
        devices.resource.geyserRegistration(77, 1);
        // 간헐천 AI 기록은 9기록 0xb0칸을 읽는다.
        records[3 * 180 + 0xb0] = 1;
        assert.throws(() => devices.resource.geyserRegistration(77, 1), /현재 게임 Runtime 미연결/u);
    } finally { dispose(app); }
});

test('실제 Fort Session의 resource 진입점은 Native 저장소에서 동작한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true });
    try {
        s.app._gameData.set('lastMultiplayerFort', 'ResourceDelegate');
        s.app._runScriptCommand({ name: 'Connect', argument: '0' });
        s.app.platform.extensions.invoke('input.frame', () => { throw new Error('실제 입력 부모'); }, s.app);
        s.poll();
        const session = s.app._campaignWorld.session();
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), true);
        // Session 내부 라우팅까지 도달함을 증명한다(장면 구성에 없는 갈래는 명시 오류).
        assert.throws(() => session.checkCarrierPostPop(0), /미연결/u);
        assert.throws(() => session.notifyResourceGeyser(0, 0, 0), /살아 있는 소유 메모리 누락/u);
        assert.equal(session.handleResourceDamageable(0, 0, 0, 0), 0);
        assert.equal(session.handleCarrierResource(0, 0, 0, 0), 0);
        assert.doesNotThrow(() => session.replenishCarrierNuggets());
    } finally { await s.finish(); }
});
