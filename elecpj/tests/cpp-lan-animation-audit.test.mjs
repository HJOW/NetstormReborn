// 실제 C++ 전체 Session/Native 기록의 갱신 횟수와 수신 프레임을 같은 원문으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { runNativeGeyserRegular } from '../../webpj/www/core/raw-asset-regular.js';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { auditCppLanAnimationFields } from '../tools/cpp-lan-animation-audit.mjs';

// 같은 실행 입력과 원본188 TYPE의 실제 비용/기본 압축 TYPE다.
const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2238', import.meta.url))), assets = realCaptureAssets();
const devices = { types: assets.types, defaultType: assets.table.find('bridge') };

// 원문 fixture를 보존하며 Host의 현재 슬롯 하나만 바꾼 판독 사본이다.
function damagedSlot(sid, offset, value) {
    const client = input.clients[0], snapshot = client.snapshots.settled, rows = new Map(snapshot.dump.rows), key = 'slot:' + sid, row = rows.get(key), raw = Buffer.from(row[2], 'hex');
    raw.writeInt32LE(value, offset); rows.set(key, [row[0],row[1],raw.toString('hex')]);
    return { ...input, clients: [{ ...client, snapshots: { ...client.snapshots, settled: { ...snapshot, dump: { ...snapshot.dump, rows } } } }, ...input.clients.slice(1)] };
}

test('실제 간헐천117개의 프레임은 각 Client의 정기 횟수와 같고 다음 Native 사건도 같은 주기를 쓴다', () => {
    const report = auditCppLanAnimationFields(input, devices);
    assert.deepEqual(report.clients.map(client => [client.geysers.length,client.typeCost]), [[39,3000],[39,3000],[39,3000]]);
    assert.deepEqual(report.clients.map(client => { const row = client.geysers.find(value => value.sid === 15015); return [row.count,row.frame]; }), [[163,10],[171,1],[203,16]]);
    // 현재 C++ 슬롯 사본에 다음 실제 JS 사건0을 적용해 직접 쓰기·두 표시 통지·다음 payload를 검증한다.
    for (const [index, client] of report.clients.entries()) {
        // 실제 Options 패킷으로 파생한 비용을 별도 TYPE 사본에 적용해 현재 제품 장치 입력으로 사용한다.
        const types = devices.types.map(record => ({...record})); types[122].cost = client.typeCost;
        // 모든 실제 간헐천의 다음 프레임을 원문 슬롯 사본에서 검사한다.
        for (const geyser of client.geysers) {
            const raw = Buffer.from(input.clients[index].snapshots.settled.dump.rows.get('slot:'+geyser.sid)[2], 'hex'), notifications = [];
            const pool = { slot: () => raw, physical: () => raw };
            const result = runNativeGeyserRegular(pool, types, geyser.sid, 0, geyser.count+1, 0, (...args) => notifications.push(args), (_sid,_event,_count,payload) => payload);
            assert.equal(raw.readInt32LE(36), (geyser.frame+1)%17); assert.equal(result, Math.fround(0.03));
            assert.deepEqual(notifications, [[geyser.sid,0],[geyser.sid,0]]);
        }
    }
});

test('실제 Residence의 잔여 값은 최초 수신 프레임에서 생기며 압축 임시 data0과 구별된다', () => {
    const report = auditCppLanAnimationFields(input, devices), rows = report.clients.map(client => client.residences.find(row => row.sid === 15001));
    assert.deepEqual(rows.map(row => [row.frame,row.base,row.beginBase]), [[1,0,0],[1,1,1],[1,1,1]]);
    assert.deepEqual(rows.map(row => row.packets.map(packet => [packet.outgoing,packet.currentFrame,packet.decodedData])), [[[true,1,0],[true,1,0]],[[false,1,0]],[[false,1,0]]]);
    assert.equal(JSON.stringify(auditCppLanAnimationFields(input, devices)), JSON.stringify(report));
});

test('실제 프레임/잔여 값과 비용 패킷의 손상은 Client 시각 차이로 숨기지 않는다', () => {
    assert.throws(() => auditCppLanAnimationFields(damagedSlot(15015,36,11), devices), /정기 횟수 불일치/u);
    assert.throws(() => auditCppLanAnimationFields(damagedSlot(15001,42,2), devices), /잔여 값 불일치/u);
    // Native Options를 다른 유효한 선택으로 바꿔도 현재 결정량과 맞지 않으면 거부해야 한다.
    const client = input.clients[0], packets = client.packets.map(record => {
        if (record.packet[1] !== 0x67) return record;
        const packet = Buffer.from(record.packet); packet[7+0x10] = 0; return { ...record, packet };
    });
    assert.throws(() => auditCppLanAnimationFields({ ...input, clients: [{ ...client, packets }, ...input.clients.slice(1)] }, devices), /결정량/u);
});
