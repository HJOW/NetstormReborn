// 실제 세 Client의 초기 프로세스 부착 시각과 관측 당시 상태를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { threeInitialClockInput } from '../tools/three-initial-clock-input.mjs';

// 보존한 서로 다른 두 전투 관측의 실제 부착 순서와 시계를 확인한다.
test('세 Client 초기 Regular는 각 부착 호출 뒤의 현재 시각을 사용한다', () => {
    // 각 Node 버전에서 별도로 기록한 무작위 장면을 검사한다.
    for (const version of [26, 22]) {
        const file = new URL(`./fixtures/three-initial-clock-e2008-node${version}.json.gz`, import.meta.url);
        const data = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8'));
        assert.equal(data.clients.length, 3);
        // 각 Client의 사제 두 명과 거주 구역에서 생성된 프로세스를 확인한다.
        for (const client of data.clients) {
            const trace = client.regularTrace.filter(row => [15003, 15004, 15005].includes(row.parent));
            assert.deepEqual(trace.map(row => [row.parent, row.event]), [[15003, 602], [15004, 602], [15005, 0], [15005, 1], [15005, 3]]);
            // 실제 Form과 PID로 현재 Kernel 상태를 찾아 부착 직후 값과 비교한다.
            for (const row of trace) {
                assert.equal(row.before, row.after);
                assert.equal(row.time, row.after);
                const matches = client.processes.filter(value => value.parent === row.parent && value.process?.form === row.form && value.process?.pid === row.pid);
                assert.equal(matches.length, 1);
                assert.equal(matches[0].process.event, row.event);
                assert.equal(matches[0].process.time, row.time);
                assert.equal(matches[0].process.count, 0);
                assert.equal(matches[0].process.payloadBits, row.payloadBits);
            }
        }
    }
});

// 동일한 비트 입력을 실제 C++ Host에 부착한 결과와 원래 웹 관측을 비교한다.
test('세 Client 초기 Regular 부착은 동일 시각 입력의 C++ 결과와 같다', () => {
    const rows = threeInitialClockInput();
    const cpp = fs.readFileSync(new URL('./fixtures/three-initial-clock-cpp-e2009.tsv', import.meta.url), 'utf8').trim().split(/\r?\n/);
    assert.equal(rows.length, 30);
    assert.equal(cpp.length, rows.length);
    // 시간 double과 payload float는 반올림 없이 원래 비트로 비교한다.
    for (const [index, row] of rows.entries()) assert.deepEqual(cpp[index].split('\t'), [row.timeBits, String(row.event), String(row.payloadBits), '0']);
});
