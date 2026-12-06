// CPP 공개 장기 storage 송신 API의 최초 계약/같은 버퍼/부분 실패를 창 없이 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { FrameCodeTable } from '../../webpj/www/assets/terrain-tiles.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { observeCompressedSquid } from '../../webpj/www/core/raw-squid-compressed-receive.js';
// 명시 초안 경로가 없으면 Git에 고정한 전체 CPP 출력만 사용한다.
const file = process.env.NETSTORM_NATIVE_SQUID_FIXTURE ?? new URL('./fixtures/native-squid-transmission-cpp-20261206.tsv', import.meta.url), bytes = fs.readFileSync(file), metadata = JSON.parse(fs.readFileSync(file instanceof URL ? new URL(file.href + '.json') : file + '.json', 'utf8')), rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n').map(line => line.split('\t')), selected = kind => rows.filter(row => row[0] === kind), hex = bytes => Buffer.from(bytes).toString('hex') || '-';
// CPP와 같은188개 빈 프레임/셰이프·TYPE이며 실제 장기 Pool/Factory/전송을 사용한다.
function storage() { const types = Array.from({ length: 188 }, () => ({ maxHitPoints: 100, flags1: 0, flags2: 0, zOrder: 0 })), frames = types.map(() => new FrameCodeTable([])), shapes = types.map(() => ({ frameCount: 0 })), result = new RawSurfaceStorage(types, frames, shapes); result.links.bridgeType = 0; return result; }

test('CPP Native 장기 송신의 최초 등록·실제 callable 복사/재결합/대여 거부가 같다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(rows.length, metadata.rows);
    // 각 독립 입력에서 첫 getter/장치 검사의 실패 순서와 Native 선택만 대조한다.
    for (const [, mode, expectedNative, expectedEvents, expectedError] of selected('bind')) { const owner = storage(); let events = '', error = '', lease; const devices = { broadcast: () => { events += 'B'; }, connected: () => { events += 'C'; return true; }, send: () => { events += 'S'; } }; assert.equal(owner.usesNativeTransmissionDevices(), false); if (mode === 'noBroadcast') devices.broadcast = null; if (mode === 'noConnected') devices.connected = null; if (mode === 'noSend') devices.send = null;
        try { if (mode === 'writerFirst') void owner.transmission; if (mode === 'processesFirst') void owner.processes; if (mode === 'factoryFirst') void owner.factory; if (mode === 'borrowed') lease = owner.acquire(); owner.bindTransmissionDevices(devices); if (mode === 'replace') owner.bindTransmissionDevices(devices); if (mode === 'copyInput') devices.broadcast = null; } catch (cause) { error = cause.message; } finally { lease?.release(); }
        assert.deepEqual([Number(owner.usesNativeTransmissionDevices()), events || '-', error || '-'], [Number(expectedNative), expectedEvents, expectedError], mode); owner.dispose();
    }
});

test('CPP Native 같은2048BYTE writer의 일반/압축·대상/NULL 연결·첫 예외 전체 BYTE가 같다', () => {
    // 같은 실제 슬롯/writer와 외부 관찰기만 사용하며 패킷 길이를 시험에서 보정하지 않는다.
    for (const [, mode, expectedEvents, expectedError, expectedPacket, expectedBuffer] of selected('send')) { const owner = storage(), state = owner.gameAux.squidTransmission; state.buffer.fill(0xa5); state.compress = mode.includes('compressed') ? 1 : 0; const sid = owner.pool.allocate(0), raw = owner.pool.allocated(sid); raw.fill(0); new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(0, 0x00501ea0, true); let events = '', error = '', packet = new Uint8Array();
        owner.bindTransmissionDevices({ broadcast: bytes => { events += 'B:' + bytes.length + ':' + Number(bytes === state.buffer) + ';'; if (mode === 'throwBroadcast') throw new Error('broadcast stop'); if (bytes[1] === 0x7a) observeCompressedSquid(bytes, 1); packet = bytes.slice(); }, connected: target => { events += 'C:' + target + ';'; return mode !== 'notConnected'; }, send: (target, bytes) => { events += 'S:' + target + ':' + bytes.length + ':' + Number(bytes === state.buffer) + ';'; if (mode === 'throwSend') throw new Error('send stop'); if (bytes[1] === 0x7a) observeCompressedSquid(bytes, 1); packet = bytes.slice(); } });
        try { owner.transmission.transmit(sid, mode.includes('Broadcast') ? -1 : 3, -3, 1, 1); } catch (cause) { error = cause.message; }
        assert.deepEqual([events || '-', error || '-', hex(packet), hex(state.buffer)], [expectedEvents, expectedError, expectedPacket, expectedBuffer], mode); owner.dispose();
    }
});

test('CPP ProcessForm 방송은 길이 범위→Native 장치→양수 관문을 같은 순서로 검사한다', () => {
    // 길이0도 Native 장치를 먼저 요구하며 양수는 반환 길이 대신 같은 전체 예약을 전달한다.
    for (const [, native, length, expectedEvents, expectedError] of selected('processBroadcast')) { const owner = storage(); let events = '', error = ''; if (Number(native)) owner.bindTransmissionDevices({ broadcast: bytes => { assert.equal(bytes, owner.gameAux.squidTransmission.buffer); events = 'B:' + bytes.length; }, connected: () => true, send: () => {} }); try { owner.broadcastProcessForm(Number(length)); } catch (cause) { error = cause instanceof RangeError ? 'range' : cause.message; } assert.deepEqual([events || '-', error || '-'], [expectedEvents, expectedError], native + '/' + length); owner.dispose(); }
});
