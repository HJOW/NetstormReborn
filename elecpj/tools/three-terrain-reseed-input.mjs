// 실제 Fort 재시드·두 게임 난수 호출과 첫 지형 좌표를 C++ 입력으로 보낸다.
// 사용: node elecpj/tools/three-terrain-reseed-input.mjs | C++ 관측기.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { pathToFileURL } from 'node:url';

// 서로 다른 두 전투에서 각 Client의 실제 호출 기록을 원래 순서로 반환한다.
export function threeTerrainReseedInput() {
    const result = [];
    // 두 Node 관측은 독립 장면으로 처리한다.
    for (const version of [26, 22]) {
        const file = new URL(`../tests/fixtures/three-terrain-reseed-e2035-node${version}.json.gz`, import.meta.url);
        const capture = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8'));
        if (capture.format !== 1 || capture.clients?.length !== 3) throw new Error('재시드 관측 형식 오류');
        // 각 실제 재시드와 후속 게임 난수 호출을 그대로 보존한다.
        for (const client of capture.clients) {
            const terrain = client.terrainInit, trace = terrain?.randomTrace, calls = trace?.game?.calls;
            if (!trace?.crt?.reseed || trace.game.count !== 2 || calls?.length !== 2) throw new Error('Fort 재시드 관측 누락');
            result.push({ sample: `node${version}`, owner: client.owner, seed: trace.crt.value, gameSeed: trace.game.value, calls, x: terrain.x, y: terrain.y, before: terrain.before, after: terrain.after });
        }
    }
    return result;
}

// 직접 실행에서만 관측기의 입력 행을 표준 출력한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    // 원래 Unix 초·두 호출 한도·첫 프레임 좌표를 각각 전달한다.
    for (const row of threeTerrainReseedInput()) process.stdout.write([row.sample, row.owner, row.seed, row.calls[0].limit, row.calls[1].limit, row.x, row.y].join('\t') + '\n');
}
