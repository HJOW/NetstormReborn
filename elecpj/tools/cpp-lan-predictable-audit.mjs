// 같은 실제 실행의 예측 슬롯 변화에서 미수신/추가 생성과 기존 표면·Fringe 갱신을 구분한다.
import { effectiveGenus } from '../../webpj/www/core/squid-space.js';
import { SquidHash } from '../../webpj/www/core/squid-hash.js';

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

// 실제 SHP 크기와 원문 체인으로 예측 객체의 해시 단계/후속을 검증한다.
function validatePredictableHash(slots, types, shapes) {
    // 각 예측 머리에서 끝까지 확인하므로 순환·서버/예측 혼합 뒤의 잘못된 버킷도 발견한다.
    for (const [root, first] of slots) {
        if (root < PREDICTABLE_FIRST) continue;
        const shape = shapes[first[10]]?.frames[first.readUInt32LE(36)], level = first[33];
        if (!shape || level !== SquidHash.objectLevel(types[first[10]].flags2, shape.cellWidth, shape.cellHeight)) throw new Error('예측 프레임의 실제 SHP/해시 단계 불일치');
        const bucket = SquidHash.bucketIndex(level,first.readFloatLE(14),first.readFloatLE(18)), visited = new Set(); let sid = root;
        // 현재 슬롯 번호 순서를 유지하고 같은 버킷의 실제 링크만 허용한다.
        while (sid) {
            if (visited.has(sid)) throw new Error('예측 공간 링크 순환'); visited.add(sid);
            const raw = slots.get(sid);
            if (!raw || (raw[11]&8) || raw[33] !== level || SquidHash.bucketIndex(level,raw.readFloatLE(14),raw.readFloatLE(18)) !== bucket) throw new Error('예측 공간 링크의 실제 단계/버킷 불일치');
            sid = raw.readUInt16LE(4);
        }
    }
}

// 실제 J 프레임 구간은 원문 3×3 좌표/네 장식 선택 공식을 만족해야 한다. 구간 밖은 경계 프레임이다.
function interiorChoice(raw, first) {
    const frame = raw.readInt32LE(36);
    if (frame <= first || frame > first+36) return null;
    const x = raw.readFloatLE(14), y = raw.readFloatLE(18), choice = (frame-first-1-(y%3)*3-x%3)/9;
    if (!Number.isInteger(x) || !Number.isInteger(y) || !Number.isInteger(choice) || choice < 0 || choice > 3) throw new Error('예측 내부 지형의 실제 3x3/네 선택 공식 불일치');
    return choice;
}

// Client 간 다른 물리 바이트를 세고 프레임의 방향/변형·장식과 현재 SHP 해시를 따로 판정한다.
export function auditCppLanPredictableFramePairs(input, { types, shapes, codes, interiorFirst }) {
    if (input?.clients?.map(client=>client.role).join(',') !== 'host,peer,remote' || types?.length !== 188 || shapes?.length !== 188 || !codes || !Number.isInteger(interiorFirst)) throw new TypeError('예측 프레임 쌍의 실제 TYPE/SHP/코드 장치 필요');
    const clients = input.clients.map(client=>({role:client.role,slots:objects(client.snapshots.settled)})), pairs = [];
    // 역할마다 다른 SHP 크기/링크를 자신의 실제 슬롯에서 검증한다.
    for (const client of clients) validatePredictableHash(client.slots,types,shapes);
    // 세 Client 쌍을 각각 비교하며 다른 프레임/링크를 한 Client의 값으로 덮지 않는다.
    for (const [left,right] of [[0,1],[0,2],[1,2]]) {
        const a=clients[left],b=clients[right],fields=Array(50).fill(0),byType={},frameChanges=[];let count=0,different=0;
        const keysA=[...a.slots.keys()].filter(sid=>sid>=PREDICTABLE_FIRST),keysB=[...b.slots.keys()].filter(sid=>sid>=PREDICTABLE_FIRST);
        if (keysA.join(',')!==keysB.join(',')) throw new Error('Client 간 실제 예측 SID 집합 불일치');
        // 원문50BYTE 전부를 검사하고 알려진 물리 필드 밖 차이는 숨기지 않는다.
        for (const sid of keysA) {
            const x=a.slots.get(sid),y=b.slots.get(sid);count++;let changed=false;
            // +4 링크·+33 단계·+36 프레임의 차이도 실제 건수로 보존한다.
            for (let at=0;at<50;at++) if(x[at]!==y[at]) {
                if (![4,5,33,36,37,38,39].includes(at)) throw new Error('Client 간 예측 원문의 미분류 필드 차이');
                fields[at]++;changed=true;
            }
            if(changed)different++;
            const type=x[10],frameA=x.readInt32LE(36),frameB=y.readInt32LE(36);
            if(frameA===frameB)continue;
            const p=codes[type]?.[frameA],q=codes[type]?.[frameB];
            if(!p||!q||p.side!==q.side||p.variant!==q.variant)throw new Error('Client 간 지형 방향/변형 코드 불일치');
            if((p.flags^q.flags)&~0x18)throw new Error('Client 간 장식 교대 밖 프레임 flags 차이');
            const tally=byType[type]??={frames:0,number:0,flags:0,interior:0};tally.frames++;if(p.number!==q.number)tally.number++;if(p.flags!==q.flags)tally.flags++;
            const choices=type===ISLE?[interiorChoice(x,interiorFirst),interiorChoice(y,interiorFirst)]:[null,null];
            if(choices[0]!==null||choices[1]!==null){if(choices.some(value=>value===null))throw new Error('Client 간 내부/경계 프레임 분류 불일치');tally.interior++;}
            frameChanges.push({sid,type,left:frameA,right:frameB,leftLevel:x[33],rightLevel:y[33],choices});
        }
        pairs.push({left:a.role,right:b.role,count,different,fields,byType,frameChanges});
    }
    return {pairs};
}
