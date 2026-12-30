// 실제 세 Client 지형 첫 호출의 CRT·게임 난수와 좌표를 C++ 입력으로 보낸다.
// 사용: node elecpj/tools/three-terrain-cache-input.mjs | C++ 관측기.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { pathToFileURL } from 'node:url';

// 두 독립 관측의 실제 생성 직전 값만 원래 순서로 반환한다.
export function threeTerrainCacheInput() {
    const result = [];
    // 두 Node 관측은 서로 다른 전투이며 합쳐 재시드하지 않는다.
    for (const version of [26, 22]) {
        const file = new URL(`../tests/fixtures/three-terrain-e2033-node${version}.json.gz`, import.meta.url);
        const capture = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8'));
        if (capture.format !== 1 || capture.clients?.length !== 3) throw new Error('지형 관측 형식 오류');
        // 각 Client의 첫 실제 호출과 현재 장기 CRT 상태를 사용한다.
        for (const client of capture.clients) {
            const item = client.terrainInit, before = item?.before;
            if (!before || before.variants !== null || !Number.isInteger(before.crtRandom) || !Number.isInteger(before.gameRandom) || !Number.isInteger(item.x) || !Number.isInteger(item.y)) throw new Error('지형 첫 호출 관측 오류');
            result.push({ sample: `node${version}`, owner: client.owner, crt: before.crtRandom, game: before.gameRandom, x: item.x, y: item.y, afterCrt: item.after.crtRandom, variants: item.after.variants });
        }
    }
    return result;
}

// 직접 실행에서만 복원 관측기의 원래 입력을 표준 출력한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    // C++ 관측기에 넘길 지형 첫 호출 입력 행들이다.
    const rows = threeTerrainCacheInput();
    // 원본 프레임은 합성 지도가 만들어내지 않으므로 입력에 섞지 않는다.
    for (const row of rows) process.stdout.write([row.sample, row.owner, row.crt, row.game, row.x, row.y].join('\t') + '\n');
}
