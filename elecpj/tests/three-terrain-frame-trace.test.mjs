// 실제 최초 지형 생성기 하나의 호출 순서와 이후 예측 슬롯 차이를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';

// 관측한 전체 슬롯의 SID·바이트 해시를 검증한다.
function readRows(client) {
    const rows = new Map(), hash = createHash('sha256'), key = Buffer.alloc(4); let previous = 0;
    // 슬롯은 원래 SID 순서와 50바이트를 보존한다.
    for (const [sid, hex] of client.rows) { assert.ok(sid > previous); assert.match(hex, /^[0-9a-f]{100}$/u); key.writeUInt32LE(sid); const raw = Buffer.from(hex, 'hex'); hash.update(key); hash.update(raw); rows.set(sid, raw); previous = sid; }
    assert.equal(hash.digest('hex'), client.digest); return rows;
}

test('같은 시드의 최초 생성기는 같은 호출을 했지만 이후 전투 프레임 차이는 남는다', () => {
    // 두 독립 실행에서 같은 시드인 Client 쌍만 선택한다.
    for (const [version, left, right, length, finalDifferences] of [[26, 0, 1, 681, 1335], [22, 1, 2, 663, 81]]) {
        const file = new URL(`./fixtures/three-terrain-frames-e2038-node${version}.json.gz`, import.meta.url);
        const sample = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8')), clients = sample.clients, maps = clients.map(readRows);
        assert.equal(clients.length, 3);
        // 첫 인스턴스의 단계·첫 호출·행 우선 순서와 CRT 갱신을 각각 확인한다.
        for (const client of clients) {
            const init = client.terrainInit, trace = client.terrainFrames;
            assert.equal(init.appState, 'mainMenu'); assert.equal(init.phase, 3); assert.ok(trace.length > 0);
            assert.deepEqual([trace[0].x, trace[0].y, trace[0].frame], [init.x, init.y, init.frame]);
            assert.equal(trace[0].beforeCrt, init.before.crtRandom); assert.equal(trace[0].afterCrt, init.after.crtRandom);
            assert.equal(trace.filter(row => row.beforeCrt !== row.afterCrt).length, 1);
            // 실제 Stamp는 Y 외부·X 내부로 좌표를 방문한다.
            for (let index = 1; index < trace.length; index++) assert.ok(trace[index].y > trace[index - 1].y || (trace[index].y === trace[index - 1].y && trace[index].x > trace[index - 1].x));
        }
        const a = clients[left], b = clients[right];
        assert.equal(a.terrainInit.randomTrace.crt.value, b.terrainInit.randomTrace.crt.value);
        assert.deepEqual(a.finalTerrain.variants, b.finalTerrain.variants);
        assert.equal(a.terrainFrames.length, length); assert.deepEqual(a.terrainFrames, b.terrainFrames);
        let different = 0;
        // 이후 실제 전투의 같은 예측 SID·TYPE·좌표와 프레임을 별도로 센다.
        for (const [sid, raw] of maps[left]) {
            if (sid < a.predictableFirst) continue;
            const other = maps[right].get(sid); assert.ok(other); assert.equal(raw[10], other[10]); assert.deepEqual(raw.subarray(14, 22), other.subarray(14, 22));
            if (raw.readUInt32LE(36) !== other.readUInt32LE(36)) different++;
        }
        assert.equal(different, finalDifferences);
    }
});
