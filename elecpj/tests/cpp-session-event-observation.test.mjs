// Session 사건이 같은 덤프의 별도 소유자 값으로 보존되는지 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
import { parseCppClientGlobals } from '../tools/cpp-client-globals.mjs';
import { readCppLanSocketInput } from '../tools/cpp-lan-socket-input.mjs';

// 기존 실제 판번호5 관측을 복사해 새 판번호의 합성 사건 행만 덧붙인다.
const original = gunzipSync(fs.readFileSync(new URL('./fixtures/cpp-lan-socket-input-e2267/host.begin.globals.tsv.gz', import.meta.url))).toString('utf8');
// 각 검사에 독립적인 사건 행을 만든다.
function observation(row) { return original.replace('netstorm_client_globals\t5\n', 'netstorm_client_globals\t6\n') + row + '\n'; }

test('Session 사건은 표면 사건과 별도로 실제 DWORD 또는 부재를 보존한다', () => {
    const present = parseCppClientGlobals(observation('sessionEvent\t1\t33554489'));
    assert.equal(present.sessionEvent, 0x02000039); assert.ok(Array.isArray(present.ownerValues));
    assert.equal(parseCppClientGlobals(observation('sessionEvent\t1\t0')).sessionEvent, 0);
    assert.equal(parseCppClientGlobals(observation('sessionEvent\t0')).sessionEvent, null);
    assert.equal(Object.hasOwn(parseCppClientGlobals(original), 'sessionEvent'), false);
});

test('Session 사건은 잘못된 폭·표식·행 순서와 미완성 원문을 거부한다', () => {
    for (const row of ['sessionEvent\t1', 'sessionEvent\t0\t0', 'sessionEvent\t2\t5', 'sessionEvent\t1\t4294967296', 'sessionEvent\t1\t01', 'other\t1\t5']) { // 각 손상을 독립적으로 거부한다.
        assert.throws(() => parseCppClientGlobals(observation(row)), /Client/u);
    }
    assert.throws(() => parseCppClientGlobals(observation('sessionEvent\t1\t5').slice(0, -1)), /Client/u);
});

test('E2286 실제 세 Client의 같은 요청은 Session 사건과 호출 0 수입 관측을 보존한다', () => {
    const input = readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2286', import.meta.url)));
    assert.equal(input.manifest.sessionEvent, true); assert.equal(input.manifest.incomeAllocation, true);
    for (const client of input.clients) { // 각 역할의 서로 다른 시작·안정화 요청을 분리한다.
        assert.equal(client.incomeAllocation.calls, 0);
        // 두 요청의 세션 사건 값이 기대한 번호인지 확인한다.
        for (const label of ['begin', 'settled']) assert.equal(client.clientGlobals[label].data.sessionEvent, 0x02000039);
    }
});
