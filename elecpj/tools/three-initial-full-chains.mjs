// 보존된 세 Client 관측에서 모든 종속 머리와 전체 연결을 원래 SID·50바이트로 추출한다.
// 사용: node elecpj/tools/three-initial-full-chains.mjs. C++ 대조에 전달할 TSV를 출력한다.
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gunzipSync } from 'node:zlib';
import { pathToFileURL } from 'node:url';

// 한 Client의 정렬된 원본 50바이트와 ProcessForm·Kernel 관측을 검증한다.
function readClient(client) {
    const rows = new Map(), processes = new Map(), hash = createHash('sha256'), key = Buffer.alloc(4); let previous = 0;
    // 저장한 모든 SID와 물리 바이트를 해시 순서 그대로 검사한다.
    for (const [sid, hex] of client.rows) {
        if (!Number.isInteger(sid) || sid <= previous || typeof hex !== 'string' || !/^[0-9a-f]{100}$/u.test(hex)) throw new Error('초기 풀 SID·50바이트 오류');
        const raw = Buffer.from(hex, 'hex'); if (raw[11] & 1) throw new Error('초기 풀의 반납 슬롯');
        previous = sid; rows.set(sid, raw); key.writeUInt32LE(sid); hash.update(key); hash.update(raw);
    }
    if (hash.digest('hex') !== client.digest) throw new Error('초기 풀 해시 불일치');
    // PID·부모·Form의 관측은 중복 없이 해당 실제 슬롯과 대조한다.
    for (const form of client.processes) {
        const raw = rows.get(form.sid), process = form.process;
        if (processes.has(form.sid) || !raw || !process || raw.readUInt32LE(0) !== 0x512098 || raw[10] !== form.type || raw.readUInt16LE(16) !== form.parent || raw.readUInt32LE(18) !== form.storedPid || process.pid !== form.storedPid || process.form !== form.sid || process.parent !== form.parent) throw new Error('초기 ProcessForm·Kernel 연결 오류');
        processes.set(form.sid, form);
    }
    return { rows, processes };
}

// 두 독립 관측의 각 Client에서 모든 실제 종속 체인을 원래 순서로 보존한다.
export function threeInitialFullChains() {
    const groups = [];
    // 두 파일은 서로 다른 장면이므로 같은 맵으로 합치지 않는다.
    for (const sample of ['node26', 'node22']) {
        const capture = JSON.parse(gunzipSync(fs.readFileSync(new URL(`../tests/fixtures/three-initial-process-e2007-${sample}.json.gz`, import.meta.url))).toString('utf8'));
        if (capture.format !== 1 || capture.clients?.length !== 3) throw new Error('세 Client 관측 형식 오류');
        // 각 Client의 풀과 프로세스는 서로 별도인 실제 저장소다.
        for (const client of capture.clients) {
            const { rows, processes } = readClient(client), chains = [], seenForms = new Set();
            // 모든 현재 객체의 +6 종속 머리를 검사한다.
            for (const [root, raw] of rows) {
                let sid = raw.readUInt16LE(6); if (!sid) continue;
                const visited = new Set(), children = [];
                // 다음 +4 링크를 실제 순서로 따르며 순환·누락·부적합 객체를 거부한다.
                while (sid) {
                    if (visited.has(sid)) throw new Error('초기 종속 체인 순환'); visited.add(sid);
                    const child = rows.get(sid), form = processes.get(sid);
                    if (!child || (child[11] & 1) || (!(child[11] & 8) && child[10] >= 70)) throw new Error('초기 종속 객체 누락·상태 오류');
                    if (form && form.parent !== root) throw new Error('초기 프로세스 부모 불일치');
                    if (form) seenForms.add(sid);
                    children.push({ sid, raw: child.toString('hex'), type: child[10], process: form?.process ?? null }); sid = child.readUInt16LE(4);
                }
                chains.push({ root, raw: raw.toString('hex'), type: raw[10], children });
            }
            if (seenForms.size !== processes.size) throw new Error('종속 목록에서 도달하지 못한 프로세스');
            groups.push({ sample, owner: client.owner, serverFirst: client.serverFirst, predictableFirst: client.predictableFirst, chains });
        }
    }
    return groups;
}

// C++ 실제 풀에는 관측한 머리와 자식의 원래 물리 바이트만 전달한다.
export function threeInitialChainTsv(groups = threeInitialFullChains()) {
    const lines = [];
    // 각 풀을 따로 초기화할 수 있도록 그룹과 행을 분리한다.
    for (const group of groups) {
        const rows = new Map();
        // 같은 슬롯이 여러 목록에 나타나면 다른 값을 조용히 덮지 않는다.
        for (const chain of group.chains) {
            // 체인의 머리와 자식을 모두 돌며 SID별 원시 바이트를 모으고 충돌을 검사한다.
            for (const item of [{ sid: chain.root, raw: chain.raw }, ...chain.children]) {
                if (rows.has(item.sid) && rows.get(item.sid) !== item.raw) throw new Error('초기 종속 슬롯 중복 불일치');
                rows.set(item.sid, item.raw);
            }
        }
        lines.push(`BEGIN\t${group.sample}\t${group.owner}`);
        // C++의 물리 슬롯은 SID 오름차순으로 한 번씩 보낸다.
        for (const [sid, raw] of [...rows].sort((a, b) => a[0] - b[0])) lines.push(`ROW\t${sid}\t${raw}`);
        // 종속 머리는 원래 관측 순서대로 대조한다.
        for (const chain of group.chains) lines.push(`ROOT\t${chain.root}`);
        lines.push('END');
    }
    return lines.join('\n') + '\n';
}

// 직접 실행에서만 같은 실제 입력을 표준 출력한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) process.stdout.write(threeInitialChainTsv());
