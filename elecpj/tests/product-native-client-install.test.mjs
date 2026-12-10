// 제품 Native 최초 설치 훅: 선택 플래그·LAN 게이팅과 메뉴/단독 typed 불변을 검증한다. (2026-12-09 WB04-E1839)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../../webpj/www/netstorm.js';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { GamePalette } from '../../webpj/www/assets/palette.js';
import { GameData, ARCHIVE_PATH, SETUP_PATH } from '../../webpj/www/assets/game-data.js';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { readData } from '../../webpj/tests/helpers.mjs';
import {
    buildProductNativeClientDevices,
    tryInstallProductNativeClientDevices,
    PRODUCT_NATIVE_SKIPPED_FLAG_OFF,
    PRODUCT_NATIVE_SKIPPED_LAN_UNAVAILABLE,
    PRODUCT_NATIVE_ALREADY_INSTALLED,
} from '../../webpj/www/core/product-native-client-devices.js';

// 보호된 실제 TYPE·SHP·팔레트를 읽는다. (2026-12-09 WB04-E1839)
const capture = realCaptureAssets();
const game = new GameAssets(capture.table, capture.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));

// 같은 앱 장기 전역·설정을 준비한다. LAN 흉내는 호출자가 `_canMultiplayer` 로 덮는다. (2026-12-09 WB04-E1839)
function makeApp(options = {}) {
    const app = new Netstorm(options);
    app._initializeClientRuntime(false);
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    return app;
}

// 같은 앱에 장기 저장소를 만든다. 제품 훅은 이 안에서 동작한다. (2026-12-09 WB04-E1839)
function initStorage(app) {
    app._initializeClientWorldStorage(game, app._gameData.files);
    return app._surfaceStorage;
}

test('선택 플래그가 꺼져 있으면 설치를 건너뛰고 typed 경로를 유지한다', () => {
    const app = makeApp({ nativeClientDevices: false });
    const storage = initStorage(app);
    try {
        assert.equal(tryInstallProductNativeClientDevices(app, storage), PRODUCT_NATIVE_SKIPPED_FLAG_OFF);
        assert.equal(storage.usesNativeTransmissionDevices(), false);
        assert.equal(storage.borrowed, false);
        assert.equal(storage.processes.host.findEvent(9, 9), null);
    } finally { storage.dispose(); }
});

test('LAN 제공이 없으면 선택 플래그가 켜져도 설치하지 않는다', () => {
    const app = makeApp({ nativeClientDevices: true });
    assert.equal(app._canMultiplayer(), false);
    const storage = initStorage(app);
    try {
        assert.equal(tryInstallProductNativeClientDevices(app, storage), PRODUCT_NATIVE_SKIPPED_LAN_UNAVAILABLE);
        assert.equal(storage.usesNativeTransmissionDevices(), false);
        assert.equal(storage.processes.host.findEvent(9, 9), null);
    } finally { storage.dispose(); }
});

test('LAN 제품에서 선택 플래그가 켜지면 설치하고 두 번째 시도는 이미 설치됨으로 둔다', () => {
    const app = makeApp({ nativeClientDevices: true });
    app._canMultiplayer = () => true;
    const storage = initStorage(app);
    try {
        assert.equal(storage.usesNativeTransmissionDevices(), true);
        assert.equal(tryInstallProductNativeClientDevices(app, storage), PRODUCT_NATIVE_ALREADY_INSTALLED);
        assert.equal(storage.processes.host.findEvent(9, 9), null);
        storage.broadcastAssetPacket(new Uint8Array([7, 7]));
    } finally { storage.dispose(); }
});

test('제품 장치의 실제 결선은 같은 버퍼·값을 쓰고 미이식은 명시 오류를 던진다', () => {
    const app = makeApp({ nativeClientDevices: true });
    app._canMultiplayer = () => true;
    const storage = initStorage(app);
    try {
        const devices = buildProductNativeClientDevices(app, storage);
        assert.equal(typeof devices.graphTrace, 'function');
        devices.graphTrace(29, 'hook-check');
        assert.equal(devices.transmission.connected(0), false);
        assert.equal(devices.transmission.connected(1), false);
        const before = app._clientInputQueue.size;
        devices.contentCommand(0x0200001f, 0, 0);
        assert.equal(app._clientInputQueue.size, before + 1);
        assert.throws(() => devices.alliances(9, 0), RangeError);
        assert.equal(typeof devices.alliances(0, 0), 'number');
        // E1846에서 남은 12종도 Session·실제 장치에 위임됐다(미이식 없음: dump·tell 제외). 호출 시점 계약만 확인한다.
        assert.equal(typeof devices.residence.theme(), 'number');
        devices.deletion.rememberPlacement(10, 20, 70);
        devices.content.effects.remoteNotice(1);
        assert.equal(devices.allocationDiagnostics.dump().constructor, Object);
        // postPop 쌍은 E1843, resource 7종은 E1844, damageable 5종·제단은 E1845에서 Session에 위임됐다. brain·선택 없이는 Session을 요구하지 않는다.
        devices.postPop.aiNotice(1, 0, true);
        devices.postPop.recheckSelection();
    } finally { storage.dispose(); }
});

test('제품 팩토리는 부족한 앱·저장소를 거부한다', () => {
    const app = makeApp({ nativeClientDevices: true });
    app._canMultiplayer = () => true;
    const storage = initStorage(app);
    try {
        assert.throws(() => buildProductNativeClientDevices(null, storage), TypeError);
        assert.throws(() => tryInstallProductNativeClientDevices(null, storage), TypeError);
        assert.equal(tryInstallProductNativeClientDevices(app, storage), PRODUCT_NATIVE_ALREADY_INSTALLED);
    } finally { storage.dispose(); }
});

// 설치 시점의 빈 base와 실제 Player 활성 변경을 세 장치가 같은 버퍼에서 조회해야 한다.
test('제품 Native 전송은 설치 뒤 현재 Player 활성 비트를 같은 기록 버퍼로 읽는다', () => {
    const app = makeApp({ nativeClientDevices: true }); app._canMultiplayer = () => true;
    const storage = initStorage(app);
    try {
        const devices = buildProductNativeClientDevices(app, storage);
        assert.equal(devices.transmission.connected(2), false);
        const alliances = []; // 초기화가 발행하는 자기 동맹 입력만 관찰하며 전송 결과는 조작하지 않는다.
        app._clientPlayers.initialize((owner, mask) => alliances.push([owner, mask]));
        assert.equal(alliances.length, 9);
        const records = app._clientPlayers.records();
        records[2 * 180 + 0x50] = 1;
        assert.equal(devices.transmission.connected(2), true);
        records[2 * 180 + 0x50] = 0;
        assert.equal(devices.transmission.connected(2), false);
    } finally { storage.dispose(); }
});
