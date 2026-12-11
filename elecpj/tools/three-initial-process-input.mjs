// 세 초기 Client의 서로 다른 서버 종속 머리를 실제 ProcessForm·Kernel 내용으로 추적한다.
// 사용: node elecpj/tools/three-initial-process-input.mjs > 결과.json. 입력은 보존된 두 관측이다.
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { pathToFileURL } from 'node:url';

// 각 Client의 현재 슬롯과 Kernel 프로세스 사본을 SID별로 읽는다.
function readCapture(name) {
    const capture = JSON.parse(gunzipSync(fs.readFileSync(new URL(`../tests/fixtures/three-initial-process-e2007-${name}.json.gz`, import.meta.url))).toString('utf8'));
    if (capture.format !== 1 || capture.clients?.length !== 3) throw new Error('세 Client 프로세스 관측 형식 오류');
    return capture.clients.map(client => ({ ...client, rows: new Map(client.rows.map(([sid, value]) => [sid, Buffer.from(value, 'hex')])), processes: new Map(client.processes.map(value => [value.sid, value])) }));
}

// 같은 부모의 실제 종속 체인을 현재 next 순서로 따라가며 ProcessForm과 Kernel을 확인한다.
function chain(client, parent) {
    const root = client.rows.get(parent); if (!root) throw new Error('서버 종속 부모 누락');
    const output = [], visited = new Set(); let sid = root.readUInt16LE(6);
    // 순환과 미할당 참조는 성공으로 바꾸지 않는다.
    while (sid) {
        if (visited.has(sid)) throw new Error('서버 종속 체인 순환'); visited.add(sid);
        const raw = client.rows.get(sid), form = client.processes.get(sid); if (!raw || !form?.process) throw new Error('현재 종속 ProcessForm/Kernel 누락');
        const process = form.process, pid = raw.readUInt32LE(18);
        if (raw.readUInt32LE(0) !== 0x512098 || form.parent !== parent || raw.readUInt16LE(16) !== parent || form.storedPid !== pid || process.pid !== pid || process.form !== sid || process.parent !== parent) throw new Error('현재 ProcessForm/Kernel 연결 불일치');
        output.push({ sid, type: raw[10], pid, kind: process.kind, event: process.event, payloadBits: process.payloadBits, count: process.count, time: process.time, shared: process.shared }); sid = raw.readUInt16LE(4);
    }
    return output;
}

// 각 관측에서 같은 서버 SID의 +6 머리가 달라진 모든 부모와 세 실제 종속 체인을 반환한다.
export function threeInitialProcesses() {
    const output = [];
    // 두 관측은 독립 장면으로 각각 계산한다.
    for (const name of ['node26', 'node22']) {
        const clients = readCapture(name), parents = new Set();
        // 세 쌍의 서버 머리 차이를 중복 없이 수집한다.
        for (const [left, right] of [[0, 1], [0, 2], [1, 2]]) {
            const a = clients[left], b = clients[right];
            // 서버 SID가 빠지면 관측 누락으로 거부한다.
            for (const [sid, raw] of a.rows) {
                if (sid < a.serverFirst || sid >= a.predictableFirst) continue;
                const other = b.rows.get(sid); if (!other) throw new Error('서버 SID 누락');
                if (raw.readUInt16LE(6) !== other.readUInt16LE(6)) parents.add(sid);
            }
        }
        // 각 부모마다 세 Client의 실제 목록과 시간을 그대로 기록한다.
        for (const sid of [...parents].sort((a, b) => a - b)) output.push({ sample: name, sid, type: clients[0].rows.get(sid)[10], clients: clients.map(client => ({ owner: client.owner, chain: chain(client, sid) })) });
    }
    return output;
}

// 직접 실행에서만 읽기 전용 결과를 표준 출력한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) process.stdout.write(JSON.stringify(threeInitialProcesses(), null, 2) + '\n');
