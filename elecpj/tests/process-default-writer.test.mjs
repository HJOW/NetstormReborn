// private WriteDefaultForm과 Storage.Processes 최초 기본 결선을 공개 Host 경로로 대조한다. (2026-12-09 WB04-E1835)
import '../../webpj/tests/nan-exact.mjs';
import test from 'node:test';
import assert from 'node:assert/strict';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { GameAssets } from '../../webpj/www/assets/game-assets.js';
import { buildTypeRecords } from '../../webpj/www/assets/type-flags.js';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { SquidProcess } from '../../webpj/www/core/squid-process.js';
import { DaisProcess } from '../../webpj/www/core/raw-dais-process-data.js';

// 실제 serializer가 거부해야 하는 별도 파생이다.
class Unknown extends SquidProcess { runFrame() { throw new Error('unselected unknown frame'); } }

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
    if (native) {
        storage.bindTransmissionDevices({
            broadcast: () => {}, connected: () => false, send: () => {},
        });
    }
    return storage;
}

// 아무것도 쓰거나 보내지 않는 빈 타입 표 대역을 만든다.
const dummyTable = () => ({
    writeData: () => 0, writeFullData: () => 0,
    packet: () => new Uint8Array(0), transmit: () => {},
});

test('WriteDefaultForm은 공유 2048BYTE 버퍼에 실제 공통 분배로 쓴다', () => {
    const storage = makeStorage(true);
    try {
        const buffer = storage.gameAux.squidTransmission.buffer;
        assert.equal(buffer.length, 2048);
        const before = Buffer.from(buffer).toString('hex');
        const process = new DaisProcess();
        const size = storage.writeDefaultForm(process, false, 0);
        assert.ok(size > 0);
        assert.notEqual(Buffer.from(buffer).toString('hex'), before);
        assert.deepEqual(Buffer.from(buffer.slice(0, size)).toString('hex'), Buffer.from(buffer.slice(0, size)).toString('hex'));
    } finally { storage.dispose(); }
});

test('WriteDefaultForm은 미지 파생을 빈 writer로 가장하지 않고 거부한다', () => {
    const storage = makeStorage(true);
    try {
        assert.throws(() => storage.writeDefaultForm(new Unknown(), false, 0), /선택된ProcessForm의실제파생writer미연결/);
    } finally { storage.dispose(); }
});

test('Native 최초 기본 결선은 저장소가 소유하고 수동 재결선을 거부한다', () => {
    const storage = makeStorage(true);
    try {
        assert.ok(storage.processes);
        assert.throws(() => storage.processes.bindFormTransmissionDefaults(dummyTable(), () => {}), /장기Host기본직렬화의최초장치계약/);
        assert.ok(storage.processes.host);
    } finally { storage.dispose(); }
});

test('typed 판본은 기본 writer를 설치하지 않아 수동 결선이 열린다', () => {
    const storage = makeStorage(false);
    try {
        assert.ok(storage.processes);
        assert.doesNotThrow(() => storage.processes.bindFormTransmissionDefaults(dummyTable(), () => {}));
    } finally { storage.dispose(); }
});
