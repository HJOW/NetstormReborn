// 실제 TCP Client의 공장 없는 생산 재계산 입력을 C++ 관측기에 전달한다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

// Node별 관측의 Client 순서를 그대로 유지한다.
for (const [index, filename] of process.argv.slice(2).entries()) {
    // 압축된 Client 관측 JSON을 풀어 읽는다.
    const sample = JSON.parse(gunzipSync(fs.readFileSync(filename)).toString('utf8'));
    // 실제 제품이 재계산한 Deck과 현재 설정만 출력한다.
    for (const [client, value] of sample.clients.entries()) {
        // 전투 단계(14)의 Deck 선택과 그때의 재계산 입력을 꺼낸다.
        const deck = value.deckSelections.find(entry => entry.phase === 14), refresh = deck?.refreshInputs;
        if (!refresh || refresh.owner !== deck.slot || refresh.fort || !refresh.battle || refresh.fullDeck !== 0 || refresh.config !== 1 || refresh.factories.length || !deck.beforeRefresh || !deck.afterRefresh) throw new Error('공장 없는 실제 생산 입력 누락');
        console.log([`sample${index + 1}`, client + 1, deck.slot, refresh.config, deck.beforeRefresh].join('\t'));
    }
}
