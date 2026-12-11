// E2005의 실제 세 Client 관측에서 서버 객체의 다른 공간 해시 링크와 각 끝점 원본 비트를 추출한다.
// 사용: node elecpj/tools/three-initial-hash-input.mjs > 입력.tsv. 순서는 두 관측, 세 쌍, SID 오름차순이다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { pathToFileURL } from 'node:url';

// 관측 하나의 각 풀을 SID와 원래 50바이트에 매핑한다.
function readCapture(file) {
    const capture = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8'));
    if (capture.format !== 1 || capture.clients?.length !== 3) throw new Error('세 Client 초기 관측 형식 오류');
    return capture.clients.map(client => ({ ...client, rows: new Map(client.rows.map(([sid, value]) => [sid, Buffer.from(value, 'hex')])) }));
}

// 두 저장 관측의 차이가 난 서버 링크와 실제 두 대상의 수준·좌표 비트를 원본 순서로 반환한다.
export function threeInitialHashRows() {
    const files = ['node26', 'node22'], output = [];
    // 각 관측은 서로 독립된 맵이다.
    for (const [sample, name] of files.entries()) {
        const clients = readCapture(new URL(`../tests/fixtures/three-initial-e2005-${name}.json.gz`, import.meta.url));
        // 세 Client의 모든 쌍을 비교한다.
        for (const [left, right] of [[0, 1], [0, 2], [1, 2]]) {
            const a = clients[left], b = clients[right];
            // 서버 영역에서 양쪽의 같은 SID만 현재 링크와 비교한다.
            for (const [sid, first] of a.rows) {
                if (sid < a.serverFirst || sid >= a.predictableFirst) continue;
                const second = b.rows.get(sid); if (!second) throw new Error('서버 SID 누락');
                const firstNext = first.readUInt16LE(4), secondNext = second.readUInt16LE(4); if (firstNext === secondNext) continue;
                const nextA = a.rows.get(firstNext), nextB = b.rows.get(secondNext); if (!nextA || !nextB) throw new Error('실제 해시 다음 SID 누락');
                if (first[33] !== second[33] || first.readUInt32LE(14) !== second.readUInt32LE(14) || first.readUInt32LE(18) !== second.readUInt32LE(18)) throw new Error('같은 서버 객체의 해시 입력 불일치');
                output.push([sample + 1, a.owner, b.owner, sid, firstNext, secondNext, first[33], first.readUInt32LE(14), first.readUInt32LE(18), nextA[33], nextA.readUInt32LE(14), nextA.readUInt32LE(18), nextB[33], nextB.readUInt32LE(14), nextB.readUInt32LE(18)]);
            }
        }
    }
    return output;
}

// 직접 실행일 때만 원본 비트 입력을 C++ 도구의 표준 입력 파일 형식으로 출력한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) process.stdout.write(threeInitialHashRows().map(row => row.join('\t')).join('\n') + '\n');
