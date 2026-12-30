// 제품 postPop 위임(aiNotice·recheckSelection)의 CPP 관문·Session 전달을 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1843)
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
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';

// 보호된 실제 TYPE·SHP·팔레트를 읽는다. (2026-12-09 WB04-E1843)
const capture = realCaptureAssets();
const game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

// 같은 앱 장기 전역·설정·Native 저장소를 준비한다. LAN 제공은 흉내낸다. (2026-12-09 WB04-E1843)
function makeNativeApp() {
    const app = new Netstorm({ nativeClientDevices: true });
    app._initializeClientRuntime(false);
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._canMultiplayer = () => true;
    app._initializeClientWorldStorage(game, app._gameData.files);
    assert.equal(app._surfaceStorage.usesNativeTransmissionDevices(), true);
    return app;
}

// postPop 위임 시험이 끝난 app의 표면 저장소를 반납한다.
function dispose(app) { app._surfaceStorage.dispose(); }

test('postPop 위임은 brain·challenge·범위 관문을 지키고 Session 없이 요구한다', () => {
    const app = makeNativeApp();
    try {
        const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
        const records = app._clientPlayers.records();
        assert.equal(records.length, 1620);
        records.fill(0);
        // brain 비영·challenge·범위 밖이 아니면 Session을 요구하지 않는다.
        devices.postPop.aiNotice(1, 0, true);
        devices.postPop.aiNotice(0, 0, true);
        devices.postPop.recheckSelection();
        // challenge 모드는 brain이 있어도 조용히 돌아간다.
        records[1 * 180 + 0xb0] = 7;
        app._surfaceStorage.ownerMode.challenge = true;
        devices.postPop.aiNotice(1, 0, true);
        app._surfaceStorage.ownerMode.challenge = false;
        // brain이 있으면 같은 현재 Session을 요구한다.
        assert.throws(() => devices.postPop.aiNotice(1, 0, true), /현재 게임 Runtime 미연결/u);
        assert.throws(() => devices.postPop.aiNotice(9, 0, true), RangeError);
        // 선택 TYPE이 있으면 같은 현재 Session을 요구한다.
        app._clientGameplay.selection.mouseType = 3;
        assert.throws(() => devices.postPop.recheckSelection(), /현재 게임 Runtime 미연결/u);
        app._clientGameplay.selection.mouseType = 0;
    } finally { dispose(app); }
});

test('postPop 위임은 같은 현재 Runtime을 보유한 채 Session 본체에 전달한다', () => {
    const app = makeNativeApp();
    try {
        const devices = buildProductNativeClientDevices(app, app._surfaceStorage);
        const gameplay = app._clientGameplay, calls = [], pins = [];
        const fakeSession = { notifyAiObject: (...args) => calls.push(['notice', ...args]), recheckCurrentSelection: (...args) => calls.push(['recheck', ...args]) };
        gameplay.requireSession = () => fakeSession;
        gameplay.pinCurrentRuntime = () => { const pin = { released: false, release() { this.released = true; } }; pins.push(pin); return pin; };
        const records = app._clientPlayers.records();
        records.fill(0); records[2 * 180 + 0xb0] = 9;
        devices.postPop.aiNotice(2, 4321, false);
        assert.deepEqual(calls, [['notice', 2, 4321, false]]);
        assert.equal(pins.length, 1);
        gameplay.selection.mouseType = 5;
        devices.postPop.recheckSelection();
        assert.deepEqual(calls[1], ['recheck']);
        assert.equal(pins.length, 2);
        gameplay.selection.mouseType = 0;
    } finally { dispose(app); }
});

test('실제 Fort Session의 postPop 위임 진입점은 Native 저장소에서도 동작한다', async t => {
    const s = multiplayerFortScene(t, { nativeClientDevices: true });
    try {
        s.app._gameData.set('lastMultiplayerFort', 'PostPopDelegate');
        s.app._runScriptCommand({ name: 'Connect', argument: '0' });
        s.app.platform.extensions.invoke('input.frame', () => { throw new Error('실제 입력 부모'); }, s.app);
        s.poll();
        const session = s.app._campaignWorld.session();
        assert.equal(s.app._surfaceStorage.usesNativeTransmissionDevices(), true);
        assert.doesNotThrow(() => session.notifyAiObject(2, 0, true));
        assert.doesNotThrow(() => session.recheckCurrentSelection());
    } finally { await s.finish(); }
});
