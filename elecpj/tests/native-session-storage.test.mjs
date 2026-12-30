// Native Session 결선의 저장소 측 장기 장치(공유 spawns·방송·주문 본문)를 대조한다. (2026-12-09 WB04-E1837)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { RawBombRegular } from '../../webpj/www/core/raw-bomb-regular.js';
import { typeNumber } from '../../webpj/www/assets/type-table.js';

// 시험에 쓰는 실제 게임 자산 표와 데이터베이스이다.
const real = realCaptureAssets();
// 자산 삭제를 시험할 GameAssets 객체이다.
const assets = new GameAssets(real.table, real.database);

// 타입 표와 프레임 코드로 RawSurfaceStorage를 만들며 native로 Native 장치 설치 여부를 고른다.
function makeStorage(native = true) {
    const types = buildTypeRecords(assets.typeTable.definitions);
    const frames = types.map(() => new FrameCodeTable([]));
    // 실제 자산의 타입마다 프레임 코드 표를 해당 블록 칸에 채운다.
    for (const type of assets.types()) frames[70 + type.block] = FrameCodeTable.fromDefinition(type.definition);
    const storage = new RawSurfaceStorage(types, frames, real.shapes, { source: assets });
    if (native) storage.bindTransmissionDevices({ broadcast: () => {}, connected: () => false, send: () => {} });
    return storage;
}

test('장기 Bomb spawns는 최초 로드 뒤 같은 Int32Array를 공유한다', () => {
    const storage = makeStorage(true);
    try {
        const first = storage.bombSpawns();
        assert.ok(first instanceof Int32Array);
        assert.equal(first.length, 188);
        assert.equal(storage.bombSpawns(), first);
        // 타입마다 spawns 값이 폭탄 개수 표의 해당 자리에 들어 있는지 확인한다.
        for (const asset of assets.types()) {
            assert.equal(first[70 + asset.block], Math.trunc(typeNumber(asset.definition, 'spawns') ?? 0));
        }
    } finally { storage.dispose(); }
});

test('장기 Bomb spawns는 typed 판본에서 거부된다', () => {
    const storage = makeStorage(false);
    try {
        assert.throws(() => storage.bombSpawns(), /장기 Bomb의 같은 실제 spawns TYPE owner 미연결/);
    } finally { storage.dispose(); }
});

test('장기 자산 방송은 Native 방송 장치에 같은 버퍼를 직접 넘긴다', () => {
    const storage = makeStorage(false);
    const got = [];
    storage.bindTransmissionDevices({ broadcast: packet => { got.push(packet); }, connected: () => true, send: () => {} });
    try {
        const packet = new Uint8Array([9, 9, 9]);
        storage.broadcastAssetPacket(packet);
        assert.deepEqual(got, [packet]);
    } finally { storage.dispose(); }
    const typed = makeStorage(false);
    try {
        assert.throws(() => typed.broadcastAssetPacket(new Uint8Array(1)), /장기 건설의 실제 Native mutable 방송 미연결/);
    } finally { typed.dispose(); }
});

test('장기 주문 본문은 Native에서 같은 객체를 빌리고 typed에서 거부된다', () => {
    const storage = makeStorage(true);
    try {
        assert.ok(storage.bombRegular instanceof RawBombRegular);
        assert.equal(storage.bombRegular, storage.bombRegular);
    } finally { storage.dispose(); }
    const typed = makeStorage(false);
    try {
        assert.throws(() => typed.bombRegular, /장기 Bomb의 실제 PATCH Client 장치 미연결/);
    } finally { typed.dispose(); }
});
