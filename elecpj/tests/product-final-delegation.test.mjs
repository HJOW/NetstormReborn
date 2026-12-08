// 제품 최종 위임 12종의 CPP 관문·Session 전달을 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1846)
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

function dispose(app) { app._surfaceStorage.dispose(); }

// 같은 stub Session·pin으로 팩토리 결선을 검증한다. (2026-12-09 WB04-E1846)
function stubbed(app) {
    const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
    const gameplay = app._clientGameplay, calls = [], pins = [], released = [];
    const fakeSession = {
        creditAiWallet: (...args) => calls.push(['wallet', ...args]),
        chooseBuriedReward: (...args) => { calls.push(['choose', ...args]); return 104; },
        cancelContentCursor: (...args) => calls.push(['cancel', ...args]),
        ascendVortexTemple: (...args) => { calls.push(['ascend', ...args]); return true; },
        countForeignVortexIslands: (...args) => { calls.push(['foreign', ...args]); return 2; },
        findVortexIsland: (...args) => { calls.push(['island', ...args]); return 5; },
        setVortexOwner: (...args) => calls.push(['owner', ...args]),
        preDestroyVortex: (...args) => calls.push(['pre', ...args]),
        updateNativeRegion: (...args) => calls.push(['region', ...args]),
    };
    gameplay.requireSession = () => fakeSession;
    gameplay.pinCurrentRuntime = () => { const pin = createRuntimePin({}, () => released.push(pin)); pins.push(pin); return pin; };
    return { devices, calls, pins, released };
}

test('최종 위임 12종은 같은 현재 Runtime을 보유한 채 Session·실제 장치에 전달한다', () => {
    const app = makeNativeApp();
    try {
        const { devices, calls, pins, released } = stubbed(app);
        gameplayBorrowed(app, true);
        devices.reward.creditWallet(3, 100);
        assert.deepEqual(calls[0], ['wallet', 3, 100]);
        assert.equal(devices.buriedResource.choose(7), 104);
        assert.deepEqual(calls[1], ['choose', 7]);
        devices.content.effects.cancelCursor();
        assert.deepEqual(calls[2], ['cancel']);
        assert.equal(devices.vortex.ascend(9, 2), true);
        assert.deepEqual(calls[3], ['ascend', 9, 2]);
        assert.equal(devices.vortex.foreignIslands(4), 2);
        assert.deepEqual(calls[4], ['foreign', 4]);
        assert.equal(devices.vortex.islandNumber(1.5, 2.5), 5);
        assert.deepEqual(calls[5], ['island', 1.5, 2.5]);
        devices.region.vortexOwner(11, 2);
        assert.deepEqual(calls[6], ['owner', 11, 2]);
        devices.region.vortexPre(12, 3);
        assert.deepEqual(calls[7], ['pre', 12, 3]);
        devices.region.regionChanged(4.5, 5.5);
        assert.deepEqual(calls[8], ['region', 4.5, 5.5]);
        assert.equal(pins.length, 9);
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

test('최종 위임 Session 결선은 Session 없이 요구한다', () => {
    const app = makeNativeApp();
    try {
        const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
        assert.throws(() => devices.reward.creditWallet(1, 1), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.buriedResource.choose(5), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.vortex.ascend(1, 0), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.vortex.foreignIslands(1), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.vortex.islandNumber(0, 0), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.region.vortexOwner(1, 1), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.region.vortexPre(1, 0), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.region.regionChanged(0, 0), /현재 게임 Runtime 미연결/u);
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
