// Native Client 최초 설치: 장기 장치를 첫 Factory/Host/World 앞에 CPP 순서대로 묶는다. (2026-12-09 WB04-E1838)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { ClientSpGlobals } from '../../webpj/www/core/client-sp-globals.js';
import { GameRandom } from '../../webpj/www/core/random.js';
import { installNativeClientDevices, NATIVE_CLIENT_INSTALL_ORDER } from '../../webpj/www/core/native-client-device-install.js';

// 시험에 쓰는 실제 게임 자산 표와 데이터베이스이다.
const real = realCaptureAssets();
// 자산 삭제를 시험할 GameAssets 객체이다.
const assets = new GameAssets(real.table, real.database);

// 자산의 타입 표와 프레임 코드로 새 RawSurfaceStorage를 만든다.
function makeStorage() {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 실제 자산의 타입마다 프레임 코드 표를 해당 블록 칸에 채운다.
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    return new RawSurfaceStorage(types, frames, real.shapes, { source: assets });
}

// Native Client 설치에 넘길 시험용 장치들을 만들고 호출을 log에 기록한다.
function makeDevices(log) {
    const randomGlobals = new ClientRandomGlobals(), spGlobals = new ClientSpGlobals(randomGlobals, () => 321);
    const gameRandom = new GameRandom(1, 2);
    return {
        graphTrace: (level, text) => { log.push(`trace:${level}`); },
        postPop: { aiNotice: (...args) => { log.push(`ai:${args.join(',')}`); }, localOwner: () => 1, recheckSelection: () => { log.push('recheck'); } },
        transmission: { broadcast: packet => { log.push(`tx:${packet.length}`); }, connected: target => target === 1, send: (target, packet) => { log.push(`send:${target}:${packet.length}`); } },
        playerState: { battleOwner: 1, templateOwner: 1 },
        resource: { random: () => gameRandom, carrierCheck: () => {}, geyserRegistration: () => {}, damageableRegular: () => 0, startConstruction: () => {}, destroy: () => false },
        process: { selected: () => 0, clearSelection: () => {} },
        flare: { suppression: { value: 0 }, sound: () => {} },
        mana: { camera: { project: () => [0, 0] }, sound: () => {} },
        reward: { sp: spGlobals.store(), editor: { value: 0 }, refreshSp: () => {}, creditWallet: () => {} },
        deletion: { rememberPlacement: () => {}, unitLost: () => {} },
        damageable: { finder: { currentBoss: null }, allowedGenus: { value: 0 }, collapse: () => {}, explosion: () => {}, sound: () => {}, spawnPriest: () => {}, dropDude: () => {}, dropIsland: () => {} },
        daisFinish: () => {},
        savedGame: { value: false },
        content: { cursor: { value: 0 }, localOwner: { value: 1 }, contentType: { value: 0 }, effects: { cancelCursor: () => {}, localNotice: () => {}, remoteNotice: () => {}, sound: () => {} } },
        contentCommand: (code, x, y) => { log.push(`cmd:${code},${x},${y}`); },
        carrierReplenishment: () => { log.push('replenish'); },
        buriedResource: { random: new GameRandom(3, 4), choose: () => 0 },
        alliances: (row, column) => (row === 1 && column === 2 ? 1 : 0),
        records: new Uint8Array(9 * 0xb4),
        residence: { terrain: { fringeType: 102 }, theme: () => 0 },
        vortex: { ascend: () => true, foreignIslands: () => 0, islandNumber: () => 0 },
        region: { vortexOwner: () => {}, vortexPre: () => {}, regionChanged: () => {} },
        attackSound: { names: { lookup: () => 7 }, play: () => {} },
        allocationDiagnostics: { dump: () => ({}), tell: () => {} },
    };
}

test('Native Client 최초 설치는 CPP 분기와 같은 순서로 묶는다', () => {
    const storage = makeStorage();
    try {
        const order = [];
        const originals = new Map();
        const names = ['bindGraphTrace', 'bindPostPopDevices', 'bindTransmissionDevices', 'bindPlayerRegularState', 'bindResourceDevices', 'bindProcessDevices', 'bindFlareDevices', 'bindManaDevices', 'bindRewardDevices', 'bindDeletionDevices', 'bindDamageableDevices', 'bindDaisFinish', 'bindSavedGame', 'bindContentDevices', 'bindContentCommand', 'bindCarrierReplenishment', 'bindBuriedResource', 'bindFenceAlliances', 'bindPlayerRecords', 'bindResidenceDevices', 'bindVortexDevices', 'bindRegionLifecycle', 'bindAttackSound', 'bindAllocationDiagnostics'];
        // 설치에 쓰이는 bind 메서드를 감싸 호출 순서를 order에 기록한다.
        for (const name of names) {
            const original = storage[name].bind(storage);
            originals.set(name, original);
            storage[name] = (...args) => { order.push(name); return original(...args); };
        }
        try {
            installNativeClientDevices(storage, makeDevices([]));
        } finally {
            // 감쌌던 저장소의 bind 메서드를 원래 함수로 되돌린다.
            for (const [name, original] of originals) storage[name] = original;
        }
        assert.deepEqual(order, [...NATIVE_CLIENT_INSTALL_ORDER]);
    } finally { storage.dispose(); }
});

test('Native Client 최초 설치의 두 번째 시도는 저장소 대여 전에 거부된다', () => {
    const storage = makeStorage();
    try {
        installNativeClientDevices(storage, makeDevices([]));
        assert.throws(() => installNativeClientDevices(storage, makeDevices([])), /Native Client 장치의 중복 설치/);
    } finally { storage.dispose(); }
});

test('Native Client 최초 설치 뒤 전송·소유자 장치가 같은 버퍼·값을 쓴다', () => {
    const storage = makeStorage();
    try {
        const log = [];
        installNativeClientDevices(storage, makeDevices(log));
        assert.equal(storage.usesNativeTransmissionDevices(), true);
        storage.broadcastAssetPacket(new Uint8Array([5, 6]));
        assert.deepEqual(log, ['tx:2']);
        assert.equal(storage.processes.host.findEvent(9, 9), null);
    } finally { storage.dispose(); }
});
