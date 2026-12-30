// 제품 damageable 5종·제단 위임의 CPP 관문·Session 전달을 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1845)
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

// 보호된 실제 TYPE·SHP·팔레트를 읽는다. (2026-12-09 WB04-E1845)
const capture = realCaptureAssets();
const game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

// 같은 앱 장기 전역·설정·Native 저장소를 준비한다. LAN 제공은 흉내낸다. (2026-12-09 WB04-E1845)
function makeNativeApp() {
    const app = new Netstorm({ nativeClientDevices: true });
    app._initializeClientRuntime(false);
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._canMultiplayer = () => true;
    app._initializeClientWorldStorage(game, app._gameData.files);
    assert.equal(app._surfaceStorage.usesNativeTransmissionDevices(), true);
    return app;
}

// 시험 app의 표면 저장소를 반납한다.
function dispose(app) { app._surfaceStorage.dispose(); }

// 같은 stub Session·pin으로 팩토리 결선을 검증한다. (2026-12-09 WB04-E1845)
function stubbed(app) {
    const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
    const gameplay = app._clientGameplay, calls = [], pins = [], released = [];
    const fakeSession = {
        emitDamageableCollapse: (...args) => calls.push(['collapse', ...args]),
        emitDamageableExplosion: (...args) => calls.push(['explosion', ...args]),
        spawnReleasedPriest: (...args) => calls.push(['spawn', ...args]),
        dropDamageableDude: (...args) => calls.push(['dropDude', ...args]),
        dropDamageableIsland: (...args) => calls.push(['dropIsland', ...args]),
        finishDaisSacrifice: (...args) => calls.push(['dais', ...args]),
    };
    gameplay.requireSession = () => fakeSession;
    gameplay.pinCurrentRuntime = () => { const pin = createRuntimePin({}, () => released.push(pin)); pins.push(pin); return pin; };
    return { devices, calls, pins, released };
}

test('damageable 5종·제단 위임은 같은 현재 Runtime을 보유한 채 Session 본문에 전달한다', () => {
    const app = makeNativeApp();
    try {
        const { devices, calls, pins, released } = stubbed(app);
        devices.damageable.collapse(41);
        assert.deepEqual(calls[0], ['collapse', 41]);
        devices.damageable.explosion(42);
        assert.deepEqual(calls[1], ['explosion', 42]);
        devices.damageable.spawnPriest(1.5, 2.5, 102, 7);
        assert.deepEqual(calls[2], ['spawn', 1.5, 2.5, 102, 7]);
        devices.damageable.dropDude(43, 2, true);
        assert.deepEqual(calls[3], ['dropDude', 43, 2, true]);
        devices.damageable.dropIsland(3.5, 4.5, 8, 1);
        assert.deepEqual(calls[4], ['dropIsland', 3.5, 4.5, 8, 1]);
        devices.daisFinish(44);
        assert.deepEqual(calls[5], ['dais', 44]);
        assert.equal(pins.length, 6);
        assert.deepEqual(released, pins);
    } finally { dispose(app); }
});

test('damageable 5종·제단 위임은 Session 없이 요구한다', () => {
    const app = makeNativeApp();
    try {
        const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
        assert.throws(() => devices.damageable.collapse(1), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.damageable.explosion(1), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.damageable.spawnPriest(0, 0, 0, 0), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.damageable.dropDude(1, 0, false), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.damageable.dropIsland(0, 0, 0, 0), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.daisFinish(1), /현재 게임 Runtime 미연결/u);
    } finally { dispose(app); }
});

test('실제 Fort Session의 damageable·제단 진입점은 Native 저장소에서 동작한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true });
    try {
        s.app._gameData.set('lastMultiplayerFort', 'DamageableDelegate');
        s.app._runScriptCommand({ name: 'Connect', argument: '0' });
        s.app.platform.extensions.invoke('input.frame', () => { throw new Error('실제 입력'); }, s.app);
        s.poll();
        const session = s.app._campaignWorld.session();
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), true);
        // Session 내부 라우팅까지 도달함을 증명한다(무효 입력은 각 본체의 원문 진단을 그대로 낸다).
        assert.throws(() => session.emitDamageableCollapse(0), /파편 source\/중첩 생성 오류/u);
        assert.throws(() => session.emitDamageableExplosion(0), /파편 source\/중첩 생성 오류/u);
        assert.throws(() => session.spawnReleasedPriest(0, 0, 70, 0), /사제 Carrier 검사 genus 누락/u);
        assert.throws(() => session.dropDamageableDude(0, 0, false), /Dude drop sourceSID 원본 assert/u);
        assert.equal(session.dropDamageableIsland(0, 0, 0, 1), undefined);
        assert.throws(() => session.finishDaisSacrifice(0), /진단복귀뒤SHP물리범위오류/u);
    } finally { await s.finish(); }
});
