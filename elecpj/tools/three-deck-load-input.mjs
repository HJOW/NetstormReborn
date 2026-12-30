// 실제 세 Client가 선택한 Deck 입력을 C++ 부모 관측기에 전달한다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

// 두 실제 연결의 각 Client가 전투에서 선택한 입력만 출력한다.
for (const version of [26, 22]) {
    // Node 버전별로 저장된 압축 관측 자료를 풀어 읽는다.
    const sample = JSON.parse(gunzipSync(fs.readFileSync(new URL(`../tests/fixtures/three-deck-load-e2045-node${version}.json.gz`, import.meta.url))).toString('utf8'));
    // 원래 Client와 slot의 순서를 보존한다.
    for (const [index, client] of sample.clients.entries()) {
        // 이 Client의 덱 선택 기록에서 전투 단계(14)의 값을 찾는다.
        const value = client.deckSelections.find(item => item.phase === 14);
        if (!value) throw new Error('전투 Deck 입력 누락');
        console.log([`node${version}`, index + 1, value.slot, value.gameRandom, value.position, value.end, value.capacity, value.bytes].join('\t'));
    }
}
