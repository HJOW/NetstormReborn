// 두 실제 세 Client의 부착 프레임·동기화 표본·현재 시계 관측을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

test('초기 프로세스는 각 Client의 고정 프레임 시각을 표본 수신 전에 사용했다', () => {
    // 서로 다른 두 실제 전투 관측은 합치지 않고 각각 판정한다.
    for (const version of [26, 22]) {
        const file = new URL(`./fixtures/three-client-clock-e2032-node${version}.json.gz`, import.meta.url);
        const sample = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8'));
        assert.equal(sample.format, 1); assert.equal(sample.source, `node${version}`); assert.equal(sample.clients.length, 3);
        const origins = [];
        // 각 Client의 독립 초기 원점과 실제 부착 시각을 읽는다.
        for (const client of sample.clients) {
            const initial = client.initialClock, final = client.finalClock, trace = client.regularTrace;
            assert.equal(initial.ticks, 0); assert.equal(initial.received, 0); assert.equal(trace.length, 51);
            origins.push(initial.milliseconds - Math.round(initial.wall * 1000));
            assert.ok(trace[0].clock.before > initial.after);
            // 실제 생성 전·후와 Kernel 예약은 그 시점의 고정 프레임과 비교한다.
            for (const row of trace) {
                assert.equal(row.before, row.clock.frame); assert.equal(row.after, row.clock.frame); assert.equal(row.time, row.clock.frame);
                assert.equal(row.clock.ticks, 0); assert.equal(row.clock.received, 0);
                assert.ok(row.clock.after >= row.clock.before); assert.ok(Math.abs(row.clock.game - row.clock.wall) <= 0.005);
            }
            assert.ok(trace.some(row => row.clock.game - row.clock.frame > 0.01));
            if (client.owner !== 1) { assert.ok(final.received > 0); assert.notEqual(final.ticks, 0); }
        }
        assert.ok(origins[0] < origins[1] && origins[1] < origins[2]);
        const first = sample.clients.map(client => client.regularTrace.find(row => row.parent === 15000 && row.event === 602));
        assert.ok(first.every(Boolean)); assert.ok(first[0].clock.before < first[1].clock.before && first[1].clock.before < first[2].clock.before);
        assert.ok(first[0].time < first[1].time && first[1].time < first[2].time);
    }
});
