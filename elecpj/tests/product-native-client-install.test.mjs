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
import { buildProductConstructionDevices } from '../../webpj/www/core/product-client-construction-devices.js';
import { RawCampaignSessionOwners } from '../../webpj/www/core/raw-campaign-session-owners.js';
import { ClientBuildReplayGlobals } from '../../webpj/www/core/client-build-replay.js';
import { installCppIncomeReplay } from '../tools/cpp-income-device-replay.mjs';
import { CppIncomeAllocationTapeSource } from '../tools/cpp-income-allocation-table.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { fileURLToPath } from 'node:url';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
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

test('제품 건설 장치는 현재 설정·시계·화면·생산 및 Tell을 선택 시점에 읽는다', () => {
    const app = makeApp(), devices = buildProductConstructionDevices(app), calls = [], oldError = console.error;
    try {
        assert.throws(() => buildProductConstructionDevices(null), /실제 앱/);
        assert.equal(devices.configInt('장치없는검사설정', 17), 17);
        app._gameData.set('theammode', 7); assert.equal(devices.themeMode(), 7);
        app._gameData.set('theammode', 3); assert.equal(devices.themeMode(), 3);
        const before = app._gameClock.wallSeconds(), observed = devices.wallSeconds(), after = app._gameClock.wallSeconds();
        assert.ok(before <= observed && observed <= after);
        assert.throws(() => devices.refresh(), /Renderer 미연결/);
        app._clientRenderer = { invalidateAll: () => calls.push('redraw') }; devices.refresh();
        assert.throws(() => devices.refreshProduction(), /Gump 미연결/);
        app._clientGump = { input: () => ({ route: (...args) => calls.push(args) }) }; devices.refreshProduction();
        assert.throws(() => devices.tell('문구'), /Tell UI 미연결/);
        app._mainMenu = {}; app._openTell = text => calls.push(text); devices.tell('Warning');
        assert.equal(devices.format('%s!', 'name'), 'name!');
        console.error = message => calls.push(message); devices.negativeQuantity(); devices.boundsAssertion(3);
        assert.throws(() => devices.boundsAssertion(5), /진단 번호/);
        assert.deepEqual(calls, ['redraw', [0x02000003, 0, 0, true], 'Warning', '로컬 간헐천 원본 진단: reps >= 0', 'Player 간헐천 범위 원본 진단: Player1..8 범위']);
    } finally { console.error = oldError; }
});

test('선택 플래그가 꺼져 있으면 설치를 건너뛰고 typed 경로를 유지한다', () => {
    const app = makeApp({ nativeClientDevices: false });
    const storage = initStorage(app);
    try {
        assert.equal(tryInstallProductNativeClientDevices(app, storage), PRODUCT_NATIVE_SKIPPED_FLAG_OFF);
        assert.equal(storage.usesNativeTransmissionDevices(), false);
        assert.equal(app._clientConstruction, null); assert.equal(app._clientConstructionDevices, null);
        assert.equal(storage.borrowed, false);
        assert.equal(storage.processes.host.findEvent(9, 9), null);
    } finally { storage.dispose(); }
});

test('Native 보상의 SP 표시는 현재 Client의 실제 예산 갱신 입구에 전달한다', () => {
    const app = makeApp(), storage = initStorage(app), devices = buildProductNativeClientDevices(app, storage); let calls = 0;
    try { app._refreshCampaignStormPower = () => { calls += 1; }; devices.reward.refreshSp(); assert.equal(calls, 1); }
    finally { storage.dispose(); }
});

test('LAN 제공이 없으면 선택 플래그가 켜져도 설치하지 않는다', () => {
    const app = makeApp({ nativeClientDevices: true });
    assert.equal(app._canMultiplayer(), false);
    const storage = initStorage(app);
    try {
        assert.equal(tryInstallProductNativeClientDevices(app, storage), PRODUCT_NATIVE_SKIPPED_LAN_UNAVAILABLE);
        assert.equal(storage.usesNativeTransmissionDevices(), false);
        assert.equal(app._clientConstruction, null); assert.equal(app._clientConstructionDevices, null);
        assert.equal(storage.processes.host.findEvent(9, 9), null);
    } finally { storage.dispose(); }
});

test('Native 제품은 같은 장기 건설 owner를 준비하고 최종 Client 종료에 장치를 반납한다', () => {
    const app = makeApp({ nativeClientDevices: true }); app._canMultiplayer = () => true;
    const seed = app._clientRandom.game.state, players = app._clientPlayers.records(), storage = initStorage(app);
    const owner = app._clientConstruction, devices = app._clientConstructionDevices;
    assert.ok(owner && devices?.ready()); assert.equal(owner.matchesClient(storage, app._clientGameplay, app._clientGameplay.battleOptionsOwner()), true);
    assert.equal(owner.random(), app._clientRandom); assert.equal(app._clientRandom.game.state, seed); assert.equal(app._clientPlayers.records(), players);
    assert.throws(() => owner.currentBody(), /미구성/); assert.equal(owner.vortexAscend().pool, storage.pool);
    app._root = { ownerDocument: { title: '' }, style: {} }; app.destroy();
    assert.equal(devices.ready(), false); assert.equal(app._clientConstruction, null); assert.equal(app._clientConstructionDevices, null);
});

test('Native 제품 Session은 같은 장기 건설 상태를 빌리고 다른 owner는 거부한다', () => {
    const app = makeApp({ nativeClientDevices: true }); app._canMultiplayer = () => true;
    const storage = initStorage(app), construction = app._clientConstruction, services = app._campaignSharedServices();
    assert.equal(services.constructionGlobals, construction); assert.equal(services.missionOptions, app._clientGameplay.battleOptionsOwner());
    assert.equal(services.buildReplay, app._clientTrace.buildReplay);
    const generation = storage.generation, pool = storage.pool.bytes();
    assert.throws(() => new RawCampaignSessionOwners({}, app._gameData.files, 'InvalidSource', services), /월드 자산 불일치/);
    assert.equal(storage.borrowed, false); assert.equal(storage.generation, generation); assert.deepEqual(storage.pool.bytes(), pool);
    // 건설 owner와 기록기 오류는 World 대여·초기화 전에 거부한다.
    for (const invalid of [{ constructionGlobals: null }, { constructionGlobals: {} }, { buildReplay: new ClientBuildReplayGlobals() }]) {
        assert.throws(() => new RawCampaignSessionOwners(game, app._gameData.files, 'InvalidConstruction', { ...services, ...invalid }), /대여 전 같은 Native 건설 전역/);
        assert.equal(storage.borrowed, false); assert.equal(storage.generation, generation); assert.deepEqual(storage.pool.bytes(), pool);
    }
    app._clientConstruction = null; assert.throws(() => app._campaignSharedServices(), /같은 Native 건설 owner/); app._clientConstruction = construction;
    const replay = app._clientTrace.buildReplay; app._clientTrace.buildReplay = new ClientBuildReplayGlobals();
    assert.throws(() => app._campaignSharedServices(), /같은 Native 건설 owner/); app._clientTrace.buildReplay = replay;
    const unusedSound = () => { throw new Error('선택하지 않은 소리 장치'); };
    services.sound = { wallSeconds: () => app._gameClock.wallSeconds(), playLoopAt: unusedSound, playOnceAt: unusedSound, play: unusedSound, stop: unusedSound, isPlaying: unusedSound };
    const persistentState = construction.constructionState(), patterns = persistentState.place.patternTypesRead, fullDeck = persistentState.confirm.sharedFullDeck;
    const forcePlacement = construction.placement().state().placement.sharedForcePlacement;
    const o = new RawCampaignSessionOwners(game, app._gameData.files, 'NativeSharedConstruction', services);
    try {
        o.initializePlayersAndSp(); o.connectPlayerTablesAndPackets(); o.connectIslandsAndPriests(); o.connectPlayersAndOwnership();
        assert.equal(o.state.constructionState, persistentState); assert.equal(persistentState.place.patternTypesRead, patterns);
        assert.equal(o.additional, construction.placement().additional()); assert.equal(o.state.gameplayPlacement, construction.placement().state());
        assert.equal(o.state.anchorState, construction.placement().anchor()); assert.equal(o.state.gameplayPlacement.placement.sharedForcePlacement, forcePlacement);
        services.buildReplay.playing = true; assert.equal(persistentState.confirm.recorderEnabledNow(), true); services.buildReplay.playing = false;
        assert.equal(persistentState.confirm.sharedFullDeck, fullDeck);
        assert.equal(o.islands, construction.islands()); assert.equal(o.ownership.vortex(), construction.vortexOwner());
        assert.equal(o.ownership.islandNumber(-10000, -10000), construction.islandNumber(-10000, -10000));
        assert.equal(o.finishState, construction.finishOwnerState()); assert.equal(o.randomPlacement, construction.randomPlacementState());
        assert.equal(o.paint, construction.regionPaintState()); assert.equal(o.votes, construction.regionVoteState());
        assert.equal(o.gemRewardState, construction.gemState()); assert.equal(o.constructionExcludedTypes, construction.excludedTypes());
        o.fenceModules = { ready: true };
        try { o.connectGemReward(); assert.equal(o.gemReward, construction.gemReward()); assert.equal(o.buriedPostPop, storage.buriedPostPop); }
        finally { o.fenceModules = null; }
        o.finishState.special = true; o.gemRewardState.buriedType = 111; o.constructionExcludedTypes.entries = [0]; o.constructionExcludedTypes.append(17);
        assert.equal(construction.finishOwnerState().special, true); assert.equal(construction.gemState().buriedType, 111); assert.deepEqual(construction.excludedTypes().items(), [17]);
    } finally { o.dispose(); }
    assert.equal(storage.borrowed, false); assert.equal(o.gemReward, construction.gemReward()); assert.equal(o.buriedPostPop, storage.buriedPostPop);
    const next = new RawCampaignSessionOwners(game, app._gameData.files, 'NativeSharedNext', services);
    try { assert.equal(next.state.constructionState, persistentState); assert.equal(next.additional, construction.placement().additional()); assert.equal(next.state.gameplayPlacement, construction.placement().state()); assert.equal(next.state.anchorState, construction.placement().anchor()); assert.equal(next.state.gameplayPlacement.placement.sharedForcePlacement, forcePlacement); assert.equal(persistentState.place.patternTypesRead, patterns); assert.equal(persistentState.confirm.sharedFullDeck, fullDeck); assert.equal(next.finishState, construction.finishOwnerState()); assert.equal(next.finishState.special, true); assert.deepEqual(next.constructionExcludedTypes.items(), [17]); }
    finally { next.dispose(); }
    assert.throws(() => new RawCampaignSessionOwners(game, app._gameData.files, 'OtherConstruction', { ...services, constructionGlobals: {} }), /같은 Native 건설 전역/);
    assert.throws(() => new RawCampaignSessionOwners(game, app._gameData.files, 'OtherOptions', { ...services, missionOptions: new Uint8Array(87) }), /같은 Native 건설 전역/);
    assert.equal(storage.borrowed, false); storage.dispose();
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

test('제품 Native 원격 수입은 호출 시점의 장기 헤더를 읽어 전송한다', () => {
    const app = makeApp({ nativeClientDevices: true }); app._canMultiplayer = () => true;
    const storage = initStorage(app), connections = app._clientConnections, previous = connections.sendMutableNative, sent = [];
    try {
        const aux = app._clientGameplay.gameAux();
        const allocations = []; // 호출별 최초 입력과 이후 전송 바이트의 관계를 확인한다.
        const header = aux.contentIncomeHeader, devices = buildProductNativeClientDevices(app, storage, bytes => { allocations.push(bytes.length); bytes.fill(0xa5 + allocations.length); });
        assert.deepEqual(header, { message: 0x5a, protocol: 1, length: 5 }); // 제품 장기 소유자의 실제 초기값을 요구한다.
        connections.sendMutableNative = (target, packet, records) => { sent.push({ target, bytes: [...packet], sameRecords: records === app._clientPlayers.records() }); };
        devices.content.effects.remoteNotice(1);
        Object.assign(header, { message: 0xab, protocol: 0xf2, length: 0x1234 }); devices.content.effects.remoteNotice(2);
        Object.assign(header, { message: 0x36, protocol: 0x80, length: 3 }); devices.content.effects.remoteNotice(3);
        assert.deepEqual(sent.map(row => [row.target, row.bytes.length, row.bytes.slice(0, 4), row.sameRecords]), [
            [1, 8, [1, 0x5a, 5, 0], true], [2, 8, [0x72, 0xab, 0x34, 0x12], true], [3, 8, [0, 0x36, 3, 0], true],
        ]); // 선언 길이는 최소4로 보정하지 않는다.
        assert.deepEqual(allocations, [8, 8, 8]);
        assert.deepEqual(sent.map(row => row.bytes.slice(4)), [[0xa6, 0xa6, 0xa6, 0xa6], [0xa7, 0xa7, 0xa7, 0xa7], [0xa8, 0xa8, 0xa8, 0xa8]]);
    } finally { connections.sendMutableNative = previous; storage.dispose(); }
});

// 실제 E2303 최초 할당 입력을 제품 장치의 헤더 작성 이전에 공급한다. 자연 게임 재생은 별도다.
test('C++ 수입 할당 대여는 같은 제품 설치와 실제 기록의 남은 바이트를 사용하고 설치 함수를 복원한다', () => {
    const client = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2303/', import.meta.url))).clients[0];
    const row = client.incomeAllocation.rows[0], where = { frame: row.frame, phase: row.phase, offset: row.offset };
    const source = new CppIncomeAllocationTapeSource(client.incomeAllocation, () => where), app = makeApp({ nativeClientDevices: true });
    app._canMultiplayer = () => true;
    const prototype = RawSurfaceStorage.prototype, original = prototype.bindContentDevices, connections = app._clientConnections, previousSend = connections.sendMutableNative;
    let installed = null, storage = null, lease = null; const sent = []; // 설치 실제 장치와 전송 원문을 읽기만 한다.
    prototype.bindContentDevices = function (devices) { installed = devices; return original.call(this, devices); };
    try {
        lease = installCppIncomeReplay(app, source, () => initStorage(app)); storage = lease.result;
        assert.equal(prototype.bindContentDevices === original, false); // 바깥 관측 장치가 복구됐다.
        connections.sendMutableNative = (target, packet) => sent.push({ target, packet: Buffer.from(packet) });
        installed.effects.remoteNotice(2);
        assert.equal(sent[0].target, 2); assert.equal(sent[0].packet.toString('hex'), '015a050041030000');
        source.assertComplete();
        assert.throws(() => installed.effects.remoteNotice(2), /불일치/u);
        lease.release(); installed.effects.remoteNotice(2); // 반납 뒤에는 기록이 아니라 원래 JS 할당 장치를 쓴다.
        assert.equal(sent[1].packet.toString('hex'), '015a050000000000');
    } finally { lease?.release(); connections.sendMutableNative = previousSend; storage?.dispose(); prototype.bindContentDevices = original; }
});

// 실패한 설치도 prototype을 돌려놓아 다른 Client를 오염시키지 않는다.
test('C++ 수입 대여는 설치 오류와 미설치 반환 뒤 원래 메서드를 복구한다', () => {
    const original = RawSurfaceStorage.prototype.bindContentDevices, app = makeApp(), source = { fill() {} };
    assert.throws(() => installCppIncomeReplay(app, source, () => { throw new Error('설치 실패'); }), /설치 실패/u);
    assert.equal(RawSurfaceStorage.prototype.bindContentDevices, original);
    assert.throws(() => installCppIncomeReplay(app, source, () => 1), /설치 누락/u);
    assert.equal(RawSurfaceStorage.prototype.bindContentDevices, original);
});

test('원격 수입은 최초 할당 입력이 헤더를 바꾸어도 할당 전 값을 보낸다', () => {
    const app = makeApp({ nativeClientDevices: true }); app._canMultiplayer = () => true;
    const storage = initStorage(app), connections = app._clientConnections, previous = connections.sendMutableNative, sent = [];
    try {
        const header = app._clientGameplay.gameAux().contentIncomeHeader;
        const devices = buildProductNativeClientDevices(app, storage, bytes => { bytes.fill(0xa5); Object.assign(header, { message: 0xab, protocol: 2, length: 7 }); });
        connections.sendMutableNative = (_target, packet) => { sent.push([...packet]); };
        devices.content.effects.remoteNotice(1); devices.content.effects.remoteNotice(1);
        assert.deepEqual(sent, [[1, 0x5a, 5, 0, 0xa5, 0xa5, 0xa5, 0xa5], [2, 0xab, 7, 0, 0xa5, 0xa5, 0xa5, 0xa5]]);
    } finally { connections.sendMutableNative = previous; storage.dispose(); }
});
