// 제품 최종 위임의 Session pin과 장기 신전·영역 소비 경계를 검사한다. 창은 실행하지 않는다.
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
import { RegularProcess } from '../../webpj/www/core/squid-process.js';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';

// 보호된 실제 TYPE·SHP·팔레트를 읽는다. (2026-12-09 WB04-E1846)
const capture = realCaptureAssets();
const game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

// 같은 앱 장기 전역·설정·Native 저장소를 준비한다. LAN 제공은 흉내낸다. (2026-12-09 WB04-E1846)
function makeNativeApp() {
    const app = new Netstorm({ nativeClientDevices: true });
    app._initializeClientRuntime(false);
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._canMultiplayer = () => true;
    app._initializeClientWorldStorage(game, app._gameData.files);
    assert.equal(app._surfaceStorage.usesNativeTransmissionDevices(), true);
    return app;
}

// app이 가진 표면 저장소를 해제한다.
function dispose(app) { app._surfaceStorage.dispose(); }

// 같은 stub Session·pin으로 팩토리 결선을 검증한다. (2026-12-09 WB04-E1846)
function stubbed(app) {
    const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
    const gameplay = app._clientGameplay, calls = [], pins = [], released = [];
    const fakeSession = {
        creditAiWallet: (...args) => calls.push(['wallet', ...args]),
        cancelContentCursor: (...args) => calls.push(['cancel', ...args]),
    };
    gameplay.requireSession = () => fakeSession;
    gameplay.pinCurrentRuntime = () => { const pin = createRuntimePin({}, () => released.push(pin)); pins.push(pin); return pin; };
    return { devices, calls, pins, released };
}

test('나머지 최종 위임은 같은 현재 Runtime을 보유한 채 Session·실제 장치에 전달한다', () => {
    const app = makeNativeApp();
    try {
        const { devices, calls, pins, released } = stubbed(app);
        gameplayBorrowed(app, true);
        devices.reward.creditWallet(3, 100);
        assert.deepEqual(calls[0], ['wallet', 3, 100]);
        devices.content.effects.cancelCursor();
        assert.deepEqual(calls[1], ['cancel']);
        assert.equal(pins.length, 2);
        assert.deepEqual(released, pins);
        // Session 없는 장치는 실제 설정·선택·전송 계약만으로 동작한다.
        assert.equal(typeof devices.residence.theme(), 'number');
        devices.deletion.rememberPlacement(10, 20, 70);
        assert.equal(devices.content.effects.remoteNotice(1), undefined);
    } finally { gameplayBorrowed(app, false); dispose(app); }
});

// 빌림 검사용 가짜 대여 상태다. 실제 대여는 열지 않는다. (2026-12-09 WB04-E1846)
function gameplayBorrowed(app, value) {
    app._clientGameplay.borrowed = () => value;
}

test('지갑 Session 결선은 Session 없이 요구한다', () => {
    const app = makeNativeApp();
    try {
        const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
        assert.throws(() => devices.reward.creditWallet(1, 1), /현재 게임 Runtime 미연결/u);
    } finally { dispose(app); }
});

test('제품 묻힌 보상은 Session 없이 같은 장기 TYPE·제외 목록과 게임 난수를 사용한다', () => {
    const app = makeNativeApp(), storage = app._surfaceStorage, devices = buildProductNativeClientDevices(app, storage);
    const types = storage.types, flags = types.slice(0, 79).map(type => type.flags2), level = types[78].level;
    try {
        app._clientConstruction.gemState().typeCount = 79;
        // 현재 TYPE 후보를 한 개로 한정해 실제 Deck 추첨과 제외 목록을 확인한다.
        for (let type = 0; type < 79; type += 1) types[type].flags2 &= ~0x100;
        types[78].flags2 |= 0x100; types[78].level = 0;
        const seed = app._clientRandom.game.state; assert.equal(devices.buriedResource.choose(5), 78); assert.notEqual(app._clientRandom.game.state, seed);
        storage.authority.boss = true; storage.loadingDepth = 0;
        const buried = storage.factory.create(112, 0); storage.buriedPostPop.postPop(buried, 1);
        const raw = storage.pool.physical(buried); assert.equal(raw[12] | raw[13] << 8, 78);
        assert.ok(storage.processes.host.findEvent(buried, 0)); assert.ok(storage.processes.host.findEvent(buried, 1));
        app._clientConstruction.excludedTypes().entries = [78]; app._clientConstruction.excludedTypes().count = 1;
        assert.equal(devices.buriedResource.choose(5), 0);
        app._clientConstruction = null; assert.throws(() => devices.buriedResource.choose(5), /장기 건설 owner 미연결/);
    } finally {
        // 다른 검사와 공유하는 TYPE 입력을 복원한다.
        for (let type = 0; type < 79; type += 1) types[type].flags2 = flags[type];
        types[78].level = level; dispose(app);
    }
});

test('제품 신전·영역 장치는 Session 없이 같은 장기 owner와 실제 저장소를 사용한다', () => {
    const app = makeNativeApp();
    try {
        const storage = app._surfaceStorage, devices = buildProductNativeClientDevices(app, storage), calls = [];
        storage.bindDisplayDevices({ view: () => ({ cameraX: 0, cameraY: 0, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }),
            suppressed: () => true, invalidate: () => { throw new Error('선택하지 않은 표시 갱신'); }, metaRefresh: () => { throw new Error('선택하지 않은 메타 표시'); } });
        app._clientGump = { input: () => ({ route: (...args) => calls.push(args) }) };
        assert.equal(devices.vortex.ascend(0, 0), true); assert.equal(devices.vortex.foreignIslands(1), 0);
        assert.equal(devices.vortex.islandNumber(-10000, -10000), 127); devices.region.regionChanged(-10000, -10000);
        const sid = storage.factory.create(123, 0), raw = storage.pool.physical(sid), records = app._clientPlayers.records();
        const player = new DataView(records.buffer, records.byteOffset, records.byteLength);
        storage.setAssetOwner(sid, 1); assert.equal(player.getUint32(0xb4 + 0x7c, true), sid);
        raw[40] = 9; devices.region.vortexPre(sid, 0); assert.equal(player.getUint32(0xb4 + 0x7c, true), 0);
        const temple = storage.factory.create(123, 0); storage.pool.physical(temple)[11] &= ~4;
        const host = storage.processes.host, regular = host.attachRegular(new RegularProcess(0, 1), temple);
        host.runRegular(regular); assert.equal(regular.count, 1);
        assert.deepEqual(calls, [[0x02000003, 0, 0, true]]); assert.equal(storage.borrowed, false);
        app._clientConstruction = null; assert.throws(() => devices.vortex.ascend(0, 0), /장기 건설 owner 미연결/);
    } finally { dispose(app); }
});

test('실제 Fort Session의 최종 위임 진입점은 Native 저장소에서 동작한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true });
    try {
        s.app._gameData.set('lastMultiplayerFort', 'FinalDelegate');
        s.app._runScriptCommand({ name: 'Connect', argument: '0' });
        s.app.platform.extensions.invoke('input.frame', () => { throw new Error('실제 입력'); }, s.app);
        s.poll();
        const session = s.app._campaignWorld.session();
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), true);
        // Session 내부 라우팅까지 도달함을 증명한다(무효 입력은 각 본체의 원문 진단을 그대로 낸다).
        assert.throws(() => session.creditAiWallet(40, 1), /실제 Player9 범위/u);
        assert.equal(typeof session.chooseBuriedReward(5), 'number');
        assert.doesNotThrow(() => session.cancelContentCursor());
        assert.equal(session.ascendVortexTemple(0, 0), true);
        assert.equal(session.countForeignVortexIslands(1), 0);
        assert.equal(session.findVortexIsland(-10000, -10000), 127);
        assert.doesNotThrow(() => session.setVortexOwner(0, 1));
        assert.throws(() => session.preDestroyVortex(0, 0), /할당되지 않은 SID 쓰기/u);
        assert.doesNotThrow(() => session.updateNativeRegion(-10000, -10000));
    } finally { await s.finish(); }
});
