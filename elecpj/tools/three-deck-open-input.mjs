// 저장된 실제 관측에서 덱 열기 직전 상태 네 건을 C++ 관측기에 전달한다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

// 독립된 두 실행에서 실제 호출자를 가진 완전한 영역 경계만 읽는다.
for (const version of [26, 22]) {
    const sample = JSON.parse(gunzipSync(fs.readFileSync(new URL(`../tests/fixtures/three-terrain-interval-e2041-node${version}.json.gz`, import.meta.url))).toString('utf8'));
    // 각 원격 Client의 단일 덱 열기 호출을 원래 영역 순서로 출력한다.
    for (const [index, client] of sample.clients.entries()) {
        for (const generation of client.terrainGenerations) {
            const interval = generation.interval;
            if (interval?.count !== 1 || interval.dropped !== 0) continue;
            const [event] = interval.events;
            if (event.type === 'next' && event.callers.includes('at RawDeckDraw.open')) console.log([`node${version}`, index + 1, generation.region, event.before].join('\t'));
        }
    }
}
