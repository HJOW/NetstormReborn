// 보존한 세 Client 부착 관측을 C++ 관측기의 정수 비트 입력으로 변환한다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { pathToFileURL } from 'node:url';

// 두 실행의 각 Client에서 사제·거주 구역 Regular를 생성 순서대로 반환한다.
export function threeInitialClockInput() {
    const rows = [];
    // 서로 다른 두 장면을 합치지 않고 정해진 순서로 읽는다.
    for (const version of [26, 22]) {
        const file = new URL(`../tests/fixtures/three-initial-clock-e2008-node${version}.json.gz`, import.meta.url);
        const data = JSON.parse(gunzipSync(fs.readFileSync(file)).toString('utf8'));
        // 각 Client의 원본 서버 슬롯 TYPE과 부착 호출을 대조한다.
        for (const client of data.clients) {
            const slots = new Map(client.rows.map(([sid, raw]) => [sid, Buffer.from(raw, 'hex')]));
            // 관측한 두 사제와 거주 구역에 한정한다.
            for (const row of client.regularTrace.filter(value => [15003, 15004, 15005].includes(value.parent))) {
                const raw = slots.get(row.parent); if (!raw) throw new Error('초기 서버 부모 슬롯 누락');
                const bytes = Buffer.alloc(8); bytes.writeDoubleLE(row.after);
                rows.push({ version, owner: client.owner, parent: row.parent, timeBits: bytes.readBigUInt64LE().toString(), type: raw[10], event: row.event, payloadBits: row.payloadBits });
            }
        }
    }
    return rows;
}

// 명령행에서는 C++ 관측기가 읽는 네 정수 열을 출력한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) process.stdout.write(threeInitialClockInput().map(row => `${row.timeBits}\t${row.type}\t${row.event}\t${row.payloadBits}`).join('\n') + '\n');
