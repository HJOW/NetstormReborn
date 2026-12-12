// 실제 TCP Client에서 복사한 TypeNames 섹션과 현재 내부 TYPE 이름을 C++ 관측기에 전달한다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';

// Node별 관측 파일의 Client 순서를 유지한다.
for (const [index, filename] of process.argv.slice(2).entries()) {
    const sample = JSON.parse(gunzipSync(fs.readFileSync(filename)).toString('utf8'));
    // 같은 실제 로드가 선택한 섹션과 이름만 출력한다.
    for (const [client, value] of sample.clients.entries()) {
        const deck = value.deckSelections.find(entry => entry.phase === 14);
        if (!deck?.typeNamesBytes || !Array.isArray(deck.typeNames) || !deck.conversion || deck.typeNames.some(name => [...name].some(char => char.charCodeAt(0) > 255))) throw new Error('실제 TypeNames 관측 누락');
        const names = deck.typeNames.map(name => Buffer.from(name, 'latin1').toString('hex') || '-');
        console.log([`sample${index + 1}`, client + 1, deck.slot, deck.typeNamesBytes, names.length, ...names].join('\t'));
    }
}
