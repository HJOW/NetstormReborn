// 세 Client의 실제 TCP 전투에서 관측한 항목 있는 Deck과 직전 난수만 C++ 관측기에 전달한다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

// 호출자가 지정한 Node26·22 관측 파일의 Client 순서를 보존한다.
for (const [index, filename] of process.argv.slice(2).entries()) {
    // 압축된 Client 관측 JSON을 풀어 읽는다.
    const sample = JSON.parse(gunzipSync(fs.readFileSync(filename)).toString('utf8'));
    // 각 Client의 실제 전투 단계 Deck 선택만 출력한다.
    for (const [client, value] of sample.clients.entries()) {
        // 전투 단계(14)의 Deck 선택 기록을 찾아 기대한 내용인지 확인할 대상으로 삼는다.
        const deck = value.deckSelections.find((entry) => entry.phase === 14);
        if (!deck || !['01990101ff', '02990101ff850201ff', '02960101ff850201ff'].includes(deck.bytes) || !deck.beforeRefresh || !deck.afterRefresh || (deck.conversion && deck.conversion.length !== 510)) throw new Error('항목 있는 실제 Deck 관측 누락');
        console.log([`sample${index + 1}`, client + 1, deck.slot, deck.gameRandom, deck.bytes, deck.conversion ?? '-'].join('\t'));
    }
}
