// 세 실제 Client의 압축 초기 풀 관측을 검증하고 영역별 SID·50바이트 차이를 요약한다.
// 사용: node elecpj/tools/analyze-three-initial.mjs 입력.json.gz 출력.json. 기존 출력은 덮어쓰지 않는다.
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';

// 실제 저장 형식과 같은 SID·50바이트 전체 해시를 재계산한다.
function readClient(client) {
    if (!client || !Array.isArray(client.rows) || !Number.isInteger(client.serverFirst) || !Number.isInteger(client.predictableFirst)) throw new Error('초기 풀 관측 형식 오류');
    const rows = new Map(), hash = createHash('sha256'), key = Buffer.alloc(4); let previous = 0;
    // 저장 순서·중복·실제 슬롯 폭과 자유 비트를 먼저 확인한다.
    for (const [sid, hex] of client.rows) {
        if (!Number.isInteger(sid) || sid <= previous || typeof hex !== 'string' || !/^[0-9a-f]{100}$/u.test(hex)) throw new Error('초기 풀 SID·50바이트 오류');
        const raw = Buffer.from(hex, 'hex'); if (raw[11] & 1) throw new Error('초기 풀에 반납 슬롯 포함');
        previous = sid; rows.set(sid, raw); key.writeUInt32LE(sid); hash.update(key); hash.update(raw);
    }
    if (hash.digest('hex') !== client.digest) throw new Error('초기 풀 해시 불일치');
    return rows;
}

// 두 클라이언트에서 실제 SID 유무와 일치 SID의 각 바이트 차이를 따로 센다.
function compare(left, right, layout) {
    const names = ['client', 'server', 'predictable'], result = Object.fromEntries(names.map(name => [name, { leftOnly: 0, rightOnly: 0, sameSid: 0, equal: 0, different: 0, offsets: Array(50).fill(0), types: {}, examples: [] }]));
    const region = sid => sid < layout.serverFirst ? 'client' : sid < layout.predictableFirst ? 'server' : 'predictable';
    const ids = [...new Set([...left.keys(), ...right.keys()])].sort((a, b) => a - b);
    // 한 SID를 한 번만 비교하고 누락은 값 차이와 합치지 않는다.
    for (const sid of ids) {
        const a = left.get(sid), b = right.get(sid), row = result[region(sid)];
        if (!a) { row.rightOnly += 1; continue; } if (!b) { row.leftOnly += 1; continue; }
        row.sameSid += 1; if (a.equals(b)) { row.equal += 1; continue; }
        row.different += 1; const key = `${a[10]}/${b[10]}`, offsets = []; row.types[key] = (row.types[key] ?? 0) + 1;
        // 현재 50바이트를 모두 검사해 차이 위치를 누적한다.
        for (let index = 0; index < 50; index += 1) if (a[index] !== b[index]) { row.offsets[index] += 1; offsets.push(index); }
        if (row.examples.length < 5) row.examples.push({ sid, leftType: a[10], rightType: b[10], offsets, left: a.toString('hex'), right: b.toString('hex') });
    }
    return result;
}

// 관측 파일만 읽고 정해진 새 출력 파일에 결과를 저장한다.
const [input, output] = process.argv.slice(2); if (!input || !output) throw new Error('초기 관측 입력·새 출력 경로가 필요합니다');
const capture = JSON.parse(gunzipSync(fs.readFileSync(input)).toString('utf8')); if (capture.format !== 1 || capture.clients?.length !== 3) throw new Error('세 Client 관측 형식 오류');
const clients = capture.clients, rows = clients.map(readClient), first = clients[0];
if (!clients.every(value => value.serverFirst === first.serverFirst && value.predictableFirst === first.predictableFirst)) throw new Error('초기 풀 영역 불일치');
const summary = { format: 1, clients: clients.map((value, index) => ({ owner: value.owner, seed: value.seed, ticks: value.ticks, count: rows[index].size, digest: value.digest })), pairs: [] };
// 호스트와 각 피어 및 두 피어를 모두 대조한다.
for (const [a, b] of [[0, 1], [0, 2], [1, 2]]) summary.pairs.push({ leftOwner: clients[a].owner, rightOwner: clients[b].owner, regions: compare(rows[a], rows[b], first) });
fs.writeFileSync(output, JSON.stringify(summary, null, 2) + '\n', { flag: 'wx' });
