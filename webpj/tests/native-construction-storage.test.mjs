// Native 건설의 장기 Source/Core/Runtime을 실제 자산·물리로 대조한다. 게임/창을 실행하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { GameAssets } from '../www/assets/game-assets.js';
import { CampaignSessionAssets } from '../www/core/raw-campaign-session-owners.js';
import { bindConstructionCore, bindConstructionRuntime } from '../www/core/raw-campaign-construction-bindings.js';
import { RawSurfaceStorage } from '../www/core/raw-surface-storage.js';
import { RawSurfaceWorld } from '../www/core/raw-surface-world.js';
import { BridgeConnectState } from '../www/core/raw-bridge-connect.js';
import { FortSerializationGlobals } from '../www/core/fort-serialization-globals.js';
import { ScrambledSpStore } from '../www/core/sp-store.js';
import { GameRandom } from '../www/core/random.js';
import { realCaptureAssets } from './capture-assets-support.mjs';

// 실제 10.78 자산의 장기 Source와 원래 로딩 TYPE/프레임 표다.
const data = realCaptureAssets(), game = new GameAssets(data.table, data.database);
// 선택하지 않은 외부 파일/장치는 성공으로 대체하지 않는다.
function forbidden() { throw new Error('장기 건설 검사에서 선택하지 않은 효과'); }
// 같은 자산 자료는 공유하되 실제 물리는 검사마다 새 저장소가 소유한다.
const assets = new CampaignSessionAssets(game, { read: forbidden });
// 첫 World 전에 Native 전송 장치만 연결한 실제 저장소다.
function storage(source = game, broadcast = forbidden) {
    const s = new RawSurfaceStorage(assets.types, assets.frames, data.shapes, { source });
    s.bindTransmissionDevices({ broadcast, connected: forbidden, send: forbidden });
    s.bindSerializationGlobals(new FortSerializationGlobals());
    s.bindRewardDevices({ sp: new ScrambledSpStore(new GameRandom(55), () => 123), editor: { value: 0 }, refreshSp: forbidden, creditWallet: forbidden });
    s.bindPostPopDevices({ aiNotice: forbidden, localOwner: forbidden, recheckSelection: forbidden });
    s.bindDeletionDevices({ unitLost: forbidden, rememberPlacement: forbidden });
    s.bindDisplayDevices({ view: () => ({ cameraX: 0, cameraY: 0, zoom: 65536, viewport: { left: 0, top: 0, right: 1024, bottom: 768 } }),
        suppressed: () => true, invalidate: forbidden, metaRefresh: forbidden });
    return s;
}

test('Native 건설 자산: Source 단일 소유·진단 갱신과 대여 없는 조회', () => {
    const s = storage(), before = s.pool.bytes();
    let checking = 3; const reports = [];
    s.bindChecking(() => checking);
    s.bindDisplayDiagnostics({ value: '' }, (...args) => reports.push(args));
    const metadata = s.placementAssets;
    assert.equal(s.placementAssets, metadata);
    assert.deepEqual(metadata.frames[122].frames, game.typeTable.definitions[52].clusters.map(cluster => cluster.code));
    assert.equal(metadata.geometry.decoderDiagnostics.checking, 3);
    checking = 7; s.bindChecking(() => checking);
    assert.equal(metadata.geometry.decoderDiagnostics.checking, 7);
    metadata.geometry.decoderDiagnostics.assertion('current', 'file', 23);
    assert.deepEqual(reports, [['current', 'file', 23]]);
    assert.deepEqual([s.borrowed, s.generation], [false, 0]);
    assert.deepEqual(s.pool.bytes(), before);
    const use = s.acquirePrepared(); use.release();
    assert.equal(s.placementAssets, metadata);
    assert.throws(() => storage(null).placementAssets, /Source/);
    const typed = new RawSurfaceStorage(assets.types, assets.frames, data.shapes, { source: game });
    assert.throws(() => typed.placementAssets, /Source/);
    assert.throws(() => bindConstructionCore(typed), /Native/);
    assert.throws(() => bindConstructionRuntime(typed), /Native/);
});

test('Native 건설 Runtime: 같은13부품과 반납된 World를 참조하지 않는 실제 방송', () => {
    const packets = [], s = storage(game, packet => packets.push(packet)), before = s.pool.bytes(), runtime = bindConstructionRuntime(s), core = runtime.core;
    assert.deepEqual([core.pool, core.hash, core.spots, core.types, core.frames, core.bookkeeping, core.ownerMode, core.factory,
        core.owner, core.building, core.virtualDestroy, core.surfaces, core.bridgeState],
    [s.pool, s.hash, s.spots, s.types, s.frames, s.postPopState, s.ownerMode, s.factory,
        s.owner, s.building, s.virtualDestroy, s.surfaceLifetime, s.links]);
    assert.deepEqual([s.borrowed, s.generation], [false, 0]); assert.deepEqual(s.pool.bytes(), before);
    const links = Object.assign(new BridgeConnectState(), { bridgeType: 82, islandType: 94, stalagType: 95, connectorType: 155, noIslandType: 157 });
    const world = new RawSurfaceWorld(s.types, s.frames, s.shapes, links, 97, { storage: s });
    const borrowed = bindConstructionRuntime(world);
    world.dispose();
    // 짧은 World의 메서드는 더 이상 호출될 수 없어야 한다. Native 선택은 장기 저장소의 실제 장치만 사용한다.
    world.create = forbidden; world.pop = forbidden; world.destroy = forbidden;
    assert.equal(borrowed.storage, s);
    const sid = borrowed.create(75, 0), packet = new Uint8Array(8);
    assert.equal(s.pool.slot(sid)[10], 75);
    borrowed.broadcast(packet); assert.equal(packets[0], packet);
    assert.equal(s.borrowed, false);
});
