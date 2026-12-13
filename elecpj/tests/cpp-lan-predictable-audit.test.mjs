// 같은 C++ 전체 실행의 예측 지형 갱신을 원문 프레임 코드·새 서버 배치 기하로 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { auditCppLanPredictableChanges } from '../tools/cpp-lan-predictable-audit.mjs';

// 검증된 같은 실행과 실제 Fringe 프레임 코드/TYPE 발자국이다.
const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2238', import.meta.url))), assets = realCaptureAssets();
const devices = { types: assets.types, fringeCodes: assets.table.definitions[102-70].clusters.map(cluster => cluster.code) };

test('예측 전체 변화는 Host 추가1643개·각 표면6개와 실제 장식 프레임 코드에 대응한다', () => {
    const report = auditCppLanPredictableChanges(input, devices);
    assert.deepEqual(report.clients.map(client => [client.existing,client.unchanged,client.added.length,client.removed.length]), [[5484,5477,1643,0],[7127,7111,0,0],[7127,7114,0,0]]);
    // 기존 객체는 세 종류의 검증된 변화만 있고 표면/Graph 변경의 실제 원천은 같은 두 간헐천이다.
    for (const [index, client] of report.clients.entries()) {
        assert.deepEqual(['residence-decoration','building-side','occupied-graph'].map(kind => client.changes.filter(change=>change.kind===kind).length), [[1,4,2],[10,4,2],[7,4,2]][index]);
        assert.deepEqual([...new Set(client.changes.filter(change=>change.actor).map(change=>change.actor))].sort((a,b)=>a-b), [15126,15177]);
    }
    const types = Object.groupBy(report.clients[0].added, object => object.type);
    assert.deepEqual(Object.fromEntries(Object.entries(types).map(([type,objects])=>[type,objects.length])), {97:1384,102:129,121:130});
    assert.deepEqual(auditCppLanPredictableChanges(input, devices), report);
});

test('실제 프레임 코드와 배치 기하 및 관심 필드 밖 원문 손상을 정상 변화로 숨기지 않는다', () => {
    const client = input.clients[0], snapshot = client.snapshots.settled;
    // 손상된 한 슬롯만 별도 Map으로 만들고 원문 fixture는 수정하지 않는다.
    const damaged = (sid, offset, value) => {
        const rows = new Map(snapshot.dump.rows), key = 'slot:'+sid, row = rows.get(key), bytes = Buffer.from(row[2], 'hex'); bytes[offset] = value;
        rows.set(key,[row[0],row[1],bytes.toString('hex')]);
        return { ...input, clients: [{ ...client, snapshots: { ...client.snapshots, settled: { ...snapshot, dump: { ...snapshot.dump, rows } } } }, ...input.clients.slice(1)] };
    };
    assert.throws(() => auditCppLanPredictableChanges(damaged(28445,36,69),devices), /프레임 코드 불일치/u);
    assert.throws(() => auditCppLanPredictableChanges(damaged(23602,12,4),devices), /옆면 WORD 불일치/u);
    assert.throws(() => auditCppLanPredictableChanges(damaged(23603,30,253),devices), /Graph 해제 불일치/u);
    assert.throws(() => auditCppLanPredictableChanges(damaged(23602,49,1),devices), /미분류 바이트 차이/u);
    assert.throws(() => auditCppLanPredictableChanges(damaged(15126,17,0),devices), /발자국 불일치/u);
});
