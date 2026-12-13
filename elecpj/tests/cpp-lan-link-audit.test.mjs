// 실제 C++ 전체 관측의 공간/종속 링크를 검증하고 손상된 체인을 정상 차이로 숨기지 않는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fileURLToPath } from 'node:url';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';
import { auditCppLanLinkFields } from '../tools/cpp-lan-link-audit.mjs';

// 한 실행의 출처/해시가 검증된 독립 세 Client 입력이다.
const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2238', import.meta.url)));

// 원문 fixture 행은 보존하고 선택한 슬롯만 손상시킨 별도 판독 결과를 만든다.
function damaged(role, sid, mutate) {
    return { ...input, clients: input.clients.map(client => {
        if (client.role !== role) return client;
        const snapshot = client.snapshots.settled, rows = new Map(snapshot.dump.rows), row = rows.get('slot:' + sid), bytes = Buffer.from(row[2], 'hex');
        mutate(bytes); rows.set('slot:' + sid, [row[0], row[1], bytes.toString('hex')]);
        return { ...client, snapshots: { ...client.snapshots, settled: { ...snapshot, dump: { ...snapshot.dump, rows } } } };
    }) };
}

test('C++ 세 Client의 다른 공간 링크는 같은 버킷이고 종속 Form은 실제 부모/Kernel에 연결된다', () => {
    const before = input.clients.map(client => client.snapshots.settled.text), report = auditCppLanLinkFields(input);
    assert.deepEqual(report.frames, [{role:'host',frame:2240},{role:'peer',frame:1519},{role:'remote',frame:788}]);
    assert.deepEqual(report.pairs.map(pair => [pair.serverCount, pair.hashLinks.length, pair.dependentHeads.length]), [[378,2,4],[378,3,2],[378,3,4]]);
    // 같은 사건 순서를 보존하되 각 역할의 실제 시각/횟수/payload는 원문 결과로 남아 있어야 한다.
    for (const pair of report.pairs) {
        // 공간 차이의 첫 후속 객체는 원래 예측 영역 SID여야 한다.
        for (const link of pair.hashLinks) assert.ok([link.left[1],link.right[1]].every(next => next.sid >= 23001));
        // 종속 목록의 사건 순서와 원문 시각을 각 서버 부모별로 보존한다.
        for (const heads of pair.dependentHeads) {
            assert.deepEqual(heads.left.map(form => [form.type,form.regular?.event]), heads.right.map(form => [form.type,form.regular?.event]));
            assert.ok(heads.left.every(form => form.regular && /^\d+$/u.test(form.regular.timeBits)));
        }
    }
    assert.deepEqual(input.clients.map(client => client.snapshots.settled.text), before);
    assert.deepEqual(auditCppLanLinkFields(input), report);
});

test('공간 링크의 다른 버킷과 순환은 정상 Client 차이로 처리하지 않는다', () => {
    assert.throws(() => auditCppLanLinkFields(damaged('host',27914,bytes=>bytes.writeFloatLE(0,14))), /버킷 불일치/u);
    assert.throws(() => auditCppLanLinkFields(damaged('host',27914,bytes=>bytes.writeUInt16LE(15015,4))), /공간 링크 순환/u);
});

test('종속 목록의 부모/Kernel 손상과 순환은 원문 연결 오류로 남긴다', () => {
    assert.throws(() => auditCppLanLinkFields(damaged('host',17,bytes=>bytes.writeUInt16LE(15004,16))), /부모 불일치/u);
    assert.throws(() => auditCppLanLinkFields(damaged('host',17,bytes=>bytes.writeUInt32LE(39999,18))), /Kernel 연결 불일치/u);
    assert.throws(() => auditCppLanLinkFields(damaged('host',17,bytes=>bytes.writeUInt16LE(17,4))), /종속 링크 순환/u);
});
