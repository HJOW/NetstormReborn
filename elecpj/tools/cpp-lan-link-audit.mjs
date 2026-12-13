// 같은 C++ 실행의 전체 Session에서 Client별 공간/종속 링크를 읽는다. 원문 차이를 지우거나 제품 상태를 변경하지 않는다.
import { SquidHash } from '../../webpj/www/core/squid-hash.js';

// PATCH의 실제 SID 영역 경계다. 예측 지형을 서버 객체와 합치지 않는다.
const SERVER_FIRST = 15000, PREDICTABLE_FIRST = 23001;

// 검증된 덤프의 할당 슬롯만 복사하고 서버 자산 목록을 별도로 보존한다.
function scene(client, label) {
    const rows = client.snapshots[label]?.dump.rows, slots = new Map(), server = [];
    if (!(rows instanceof Map)) throw new TypeError('링크 판정의 실제 전체 Session 관측 필요');
    // 예약 슬롯/반납 슬롯은 실제 링크 대상으로 사용하지 않는다.
    for (const [key, row] of rows) {
        if (!key.startsWith('slot:')) continue;
        const sid = Number(key.slice(5)), bytes = Buffer.from(row[2], 'hex');
        if (bytes.length !== 50) throw new Error('링크 판정의 원문50BYTE 부족');
        if (sid < 5 || (bytes[11] & 1)) continue;
        slots.set(sid, bytes);
        if (sid >= SERVER_FIRST && sid < PREDICTABLE_FIRST && bytes[10] >= 70) server.push(sid);
    }
    return { role: client.role, rows, slots, server };
}

// 현재 비정렬 좌표와 해시 단계로 실제 공간 버킷을 계산한다.
function bucket(raw) { return SquidHash.bucketIndex(raw[33], raw.readFloatLE(14), raw.readFloatLE(18)); }

// 원래 +4 체인을 끝까지 따라가며 같은 단계/버킷과 수명·순환을 검증한다.
function hashChain(current, root) {
    const first = current.slots.get(root), level = first[33], expected = bucket(first), visited = new Set(), chain = [];
    let sid = root;
    // 다음 SID를 교체하거나 정렬하지 않고 실제 연결 순서를 보존한다.
    while (sid) {
        if (visited.has(sid)) throw new Error('공간 링크 순환'); visited.add(sid);
        const raw = current.slots.get(sid);
        if (!raw || (raw[11] & 8) || raw[33] !== level || bucket(raw) !== expected) throw new Error('공간 링크의 현재 수명/단계/버킷 불일치');
        chain.push({ sid, type: raw[10], level, xBits: raw.readUInt32LE(14), yBits: raw.readUInt32LE(18) });
        sid = raw.readUInt16LE(4);
    }
    return chain;
}

// +6 머리와 +4 형제의 실제 Form·부모·Kernel 연결을 검증한다. 예약 시각/횟수/payload는 그대로 결과에 남긴다.
function dependentChain(current, root) {
    const visited = new Set(), chain = [];
    let sid = current.slots.get(root).readUInt16LE(6);
    // 공통 삭제기가 사용할 같은 순서이며 유효한 로컬 Form을 서버 자산으로 해석하지 않는다.
    while (sid) {
        if (visited.has(sid)) throw new Error('종속 링크 순환'); visited.add(sid);
        const raw = current.slots.get(sid);
        if (!raw || ![3, 6, 46].includes(raw[10]) || raw.readUInt16LE(16) !== root) throw new Error('종속 링크의 실제 Form/부모 불일치');
        const process = raw[10] === 46 ? current.rows.get('process:' + raw.readUInt32LE(18)) : null;
        if (raw[10] === 46 && (!process || Number(process[2]) !== sid || Number(process[3]) !== root)) throw new Error('종속 Form의 실제 Kernel 연결 불일치');
        const regular = process ? current.rows.get('regular:' + process[1]) : null;
        chain.push({ sid, type: raw[10], parent: root, pid: process ? Number(process[1]) : null,
            regular: regular ? { event: Number(regular[2]), count: Number(regular[3]), payloadBits: regular[4], timeBits: regular[5] } : null });
        sid = raw.readUInt16LE(4);
    }
    return chain;
}

// 각 쌍의 다른 +4/+6을 원문 값과 실제 체인으로 설명한다. 프레임/데이터/시각 차이는 이 도구의 정상화 대상이 아니다.
export function auditCppLanLinkFields(input, label = 'settled') {
    if (!input || input.clients?.map(client => client.role).join(',') !== 'host,peer,remote' || !['begin', 'settled'].includes(label)) throw new TypeError('링크 판정의 같은 실행/역할/관측 필요');
    const clients = input.clients.map(client => scene(client, label)), pairs = [];
    // 세 역할의 모든 쌍을 서로 다른 관측 시점 그대로 비교한다.
    for (const [left, right] of [[0, 1], [0, 2], [1, 2]]) {
        const a = clients[left], b = clients[right], hashLinks = [], dependentHeads = [];
        if (a.server.join(',') !== b.server.join(',')) throw new Error('같은 서버 SID 집합 불일치');
        // 서버 객체별 공간/종속 필드를 독립 판정한다. 다른 필드는 원문 fixture와 전체 Session 검사에서 보존한다.
        for (const sid of a.server) {
            const rawA = a.slots.get(sid), rawB = b.slots.get(sid);
            if (rawA[10] !== rawB[10]) throw new Error('같은 서버 SID TYPE 불일치');
            if (rawA.readUInt16LE(4) !== rawB.readUInt16LE(4)) hashLinks.push({ sid, type: rawA[10], left: hashChain(a, sid), right: hashChain(b, sid) });
            if (rawA.readUInt16LE(6) !== rawB.readUInt16LE(6)) dependentHeads.push({ sid, type: rawA[10], left: dependentChain(a, sid), right: dependentChain(b, sid) });
        }
        pairs.push({ left: a.role, right: b.role, serverCount: a.server.length, hashLinks, dependentHeads });
    }
    return { label, frames: clients.map(client => ({ role: client.role, frame: Number(client.rows.get('frame')[1]) })), pairs };
}
