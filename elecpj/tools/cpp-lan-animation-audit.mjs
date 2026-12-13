// 같은 C++ 기록의 간헐천 정기 횟수와 거주 구역 압축 수신/잔여 프레임을 원문 값으로 판정한다.
import { decodeCompressedSquid } from '../../webpj/www/core/raw-squid-compressed-receive.js';
import { missionOptionTypeCost } from '../../webpj/www/core/raw-mission-battle-options.js';
import { createSquidTransmissionState } from '../../webpj/www/core/raw-squid-transmission.js';

// PATCH의 서버 영역과 이번 관측에 실제 존재하는 간헐천/거주 구역 TYPE다.
const SERVER_FIRST = 15000, PREDICTABLE_FIRST = 23001, GEYSER = 122, RESIDENCE = 89;

// 전체 Session의 지정 슬롯을 별도50BYTE로 읽고 원문 부족을 거부한다.
function slot(rows, sid) {
    const row = rows.get('slot:' + sid), bytes = row ? Buffer.from(row[2], 'hex') : null;
    if (!bytes || bytes.length !== 50) throw new Error('애니메이션 판정의 실제 슬롯50BYTE 부족');
    return bytes;
}

// 실제 간헐천 종속 목록에서 같은 부모/Kernel에 연결된 사건0을 읽는다.
function geyserRegular(rows, sid, raw) {
    let child = raw.readUInt16LE(6); const visited = new Set();
    // 다른 사건의 위치나 Form 번호를 고정하지 않고 실제 형제 목록을 따른다.
    while (child) {
        if (visited.has(child)) throw new Error('간헐천 종속 순환'); visited.add(child);
        const form = slot(rows, child), pid = form.readUInt32LE(18), process = rows.get('process:' + pid), regular = rows.get('regular:' + pid);
        if (form[10] !== 46 || form.readUInt16LE(16) !== sid || Number(process?.[2]) !== child || Number(process?.[3]) !== sid) throw new Error('간헐천 실제 Form/Kernel 부모 불일치');
        if (regular && Number(regular[2]) === 0) return { pid, count: Number(regular[3]), payloadBits: regular[4], timeBits: regular[5] };
        child = form.readUInt16LE(4);
    }
    throw new Error('간헐천 실제 사건0 누락');
}

// 정상 생성부터 항목 있는 다른 상태로 범위를 넓히지 않고 실제 세 역할의 현재 전체 관측을 판정한다.
export function auditCppLanAnimationFields(input, { types, defaultType }) {
    if (input?.clients?.map(client => client.role).join(',') !== 'host,peer,remote' || types?.length !== 188 || !Number.isInteger(defaultType)) throw new TypeError('애니메이션 판정의 실제 세 역할/TYPE 장치 필요');
    const clients = [];
    // 각 역할은 다른 실제 캡처 시각/횟수를 보존한다.
    for (const client of input.clients) {
        const rows = client.snapshots.settled.dump.rows, geysers = [], residences = [];
        // 실제 Native Options의87BYTE에서 제품 비용 조회기를 사용한다. 정적 TYPE 비용을 현재 전투 비용으로 가정하지 않는다.
        const optionPackets = client.packets.filter(record => record.packet[1] === 0x67).map(record => record.packet);
        if (!optionPackets.length || optionPackets.some(packet => packet.length !== 94 || packet.readUInt16LE(5) !== 87)) throw new Error('실제 전투 옵션87BYTE 부족');
        const typeCost = missionOptionTypeCost(optionPackets[0].subarray(7));
        if (optionPackets.some(packet => missionOptionTypeCost(packet.subarray(7)) !== typeCost)) throw new Error('관측 구간의 전투 비용 변경');
        // 서버 자산만 대상으로 하며 예측 지형 프레임은 별도 판정으로 남긴다.
        for (const [key, row] of rows) {
            if (!key.startsWith('object:')) continue;
            const sid = Number(row[1]); if (sid < SERVER_FIRST || sid >= PREDICTABLE_FIRST) continue;
            const raw = slot(rows, sid);
            if (raw[10] === GEYSER) {
                const ratio = raw.readUInt16LE(12) / typeCost, regular = geyserRegular(rows, sid, raw), frame = raw.readInt32LE(36);
                if (!(ratio > 0.75 && ratio <= 1) || regular.payloadBits !== '1022739087' || frame !== regular.count % 17) throw new Error('간헐천 실제 결정량/17프레임/정기 횟수 불일치');
                geysers.push({ sid, frame, ratio, ...regular });
            }
            if (raw[10] !== RESIDENCE) continue;
            const packets = [];
            // 실제 Native 순서를 보존하며 지정 객체의 명시 TYPE/owner 압축 기록만 해독한다.
            for (const record of client.packets) {
                const packet = record.packet;
                if (packet[1] !== 0x7a || packet.readUInt16LE(4) !== sid) continue;
                const mask = packet.readUInt16LE(6);
                if (!(mask & 0x10) || !(mask & 0x100)) throw new Error('거주 구역 압축 기록의 명시 TYPE/owner 필요');
                const image = decodeCompressedSquid(packet, createSquidTransmissionState(), {
                    defaultType: () => defaultType, type: type => types[type], maximumHp: type => type.maxHitPoints,
                    assertion: expression => { throw new Error('실제 압축 기록 진단: ' + expression); },
                });
                const view = new DataView(image.buffer, image.byteOffset, image.byteLength);
                if (image[16] !== RESIDENCE) throw new Error('거주 구역 실제 압축 TYPE 불일치');
                packets.push({ frame: record.frame, outgoing: record.outgoing, mask, currentFrame: view.getInt32(30, true), decodedData: view.getUint32(19, true) });
            }
            // 첫 관측은 아직 전체 수신 중일 수 있으므로 없는 슬롯은 null로 보존한다.
            const beginRows = client.snapshots.begin.dump.rows, base = raw.readInt32LE(42), beginBase = beginRows.has('slot:' + sid) ? slot(beginRows, sid).readInt32LE(42) : null, incoming = packets.find(packet => !packet.outgoing);
            if ((beginBase !== null && base !== beginBase) || (incoming && base !== incoming.currentFrame)) throw new Error('거주 구역 실제 최초 수신 프레임/잔여 값 불일치');
            residences.push({ sid, frame: raw.readInt32LE(36), base, beginBase, packets });
        }
        clients.push({ role: client.role, frame: Number(rows.get('frame')[1]), gameTimeBits: rows.get('frame')[2], typeCost, geysers, residences });
    }
    return { clients };
}
