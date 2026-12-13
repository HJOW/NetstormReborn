// 같은 실제 실행의 예측 슬롯 변화에서 미수신/추가 생성과 기존 표면·Fringe 갱신을 구분한다.
import { effectiveGenus } from '../../webpj/www/core/squid-space.js';

// PATCH의 예측 영역 시작과 이번 관측의 실제 지형 TYPE다.
const PREDICTABLE_FIRST = 23001, ISLE = 97, FRINGE = 102, GEYSER = 122;

// 예약/반납 슬롯을 제외한 객체 원문과 좌표를 현재 관측에서 읽는다.
function objects(snapshot) {
    const result = new Map(), rows = snapshot.dump.rows;
    // object 행이 있는 실제 자산만 선택하며 정렬/번호 재배정을 하지 않는다.
    for (const [key, row] of rows) {
        if (!key.startsWith('object:')) continue;
        const sid = Number(row[1]), slot = rows.get('slot:' + sid), raw = slot ? Buffer.from(slot[2], 'hex') : null;
        if (!raw || raw.length !== 50 || (raw[11] & 1) || raw[10] !== Number(row[2])) throw new Error('예측 판정의 실제 자산/50BYTE 불일치');
        result.set(sid, raw);
    }
    return result;
}

// 기존 표면 칸과 겹치는 새 간헐천 발자국을 실제 TYPE 크기/위치로 검증한다.
function birthAt(births, types, raw, side) {
    const x = raw.readFloatLE(14), y = raw.readFloatLE(18), matches = [];
    // 같은 관측에서 처음 보인 실제 서버 간헐천만 후보로 사용한다.
    for (const [sid, actor] of births) {
        const type = types[actor[10]], ax = actor.readFloatLE(14), ay = actor.readFloatLE(18), right = Math.trunc(ax), bottom = Math.trunc(ay), left = right - type.footX + 1, top = bottom - type.footY + 1;
        if (x < left || x > right || y < top || y > bottom) continue;
        if (side ? (x === left || x === right) && y !== top && y !== bottom : Boolean(effectiveGenus(type.flags2, ax, ay, type.footX, type.footY, x, y) & 8)) matches.push(sid);
    }
    if (matches.length !== 1) throw new Error('예측 표면 변경의 실제 새 간헐천 발자국 불일치');
    return matches[0];
}

// 슬롯 전체의 다른 바이트를 보존하면서 알려진 변화의 실제 원인을 좁힌다. 미분류 차이는 거부한다.
export function auditCppLanPredictableChanges(input, { types, fringeCodes }) {
    if (input?.clients?.map(client => client.role).join(',') !== 'host,peer,remote' || types?.length !== 188 || !Array.isArray(fringeCodes)) throw new TypeError('예측 판정의 실제 세 역할/TYPE/프레임 코드 필요');
    const clients = [];
    // 각 Client의 두 관측은 서로 다른 시각이며 다른 역할과 합치지 않는다.
    for (const client of input.clients) {
        const before = objects(client.snapshots.begin), after = objects(client.snapshots.settled), births = [...after].filter(([sid,raw]) => sid >= 15000 && sid < PREDICTABLE_FIRST && raw[10] === GEYSER && !before.has(sid));
        const added = [], removed = [], changes = []; let existing = 0, unchanged = 0;
        // 예측 영역의 실제 기존/새 SID를 원문 순서로 대조한다.
        for (const [sid, raw] of after) {
            if (sid < PREDICTABLE_FIRST) continue;
            const old = before.get(sid);
            if (!old) { added.push({ sid, type: raw[10], frame: raw.readInt32LE(36) }); continue; }
            existing++; const offsets = [];
            // 50BYTE를 모두 확인해 관심 필드 밖의 차이도 숨기지 않는다.
            for (let index = 0; index < 50; index++) if (old[index] !== raw[index]) offsets.push(index);
            if (!offsets.length) { unchanged++; continue; }
            const common = { sid, type: raw[10], offsets };
            if (raw[10] === FRINGE && offsets.join(',') === '36') {
                const previous = old.readInt32LE(36), current = raw.readInt32LE(36), code = fringeCodes[previous], delta = code?.flags & 8 ? 1 : code?.flags & 16 ? -1 : 0;
                if (!delta || current !== previous + delta) throw new Error('예측 Fringe의 실제 거주 구역 장식 프레임 코드 불일치');
                changes.push({ ...common, kind: 'residence-decoration', previous, current, codeFlags: code.flags });
            } else if (raw[10] === ISLE && offsets.join(',') === '12') {
                if (raw[12] !== ((old[12] & 0xfb) | 2)) throw new Error('예측 표면의 실제 건물 옆면 WORD 불일치');
                changes.push({ ...common, kind: 'building-side', previous: old[12], current: raw[12], actor: birthAt(births, types, raw, true) });
            } else if (raw[10] === ISLE && offsets.join(',') === '30') {
                if (old[30] === 254 || raw[30] !== 254) throw new Error('예측 표면의 실제 점유 Graph 해제 불일치');
                changes.push({ ...common, kind: 'occupied-graph', previous: old[30], current: raw[30], actor: birthAt(births, types, raw, false) });
            } else throw new Error('예측 전체 슬롯의 미분류 바이트 차이');
        }
        // 실제 소실은 생성/수정과 다른 결과로 남긴다.
        for (const [sid] of before) if (sid >= PREDICTABLE_FIRST && !after.has(sid)) removed.push(sid);
        clients.push({ role: client.role, frames: [client.snapshots.begin,client.snapshots.settled].map(snapshot => Number(snapshot.dump.rows.get('frame')[1])), existing, unchanged, added, removed, changes });
    }
    return { clients };
}
