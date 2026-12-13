// 한 C++ 실행의 패킷·Fort·checkpoint·전체 덤프를 검증해 후속 JS 재생 입력으로 읽는다.
// 사용: readCppLanReplayInput(fixture 폴더). 게임·시계·시드·ACK는 생성하거나 수정하지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import { gunzipSync } from 'node:zlib';
import { createHash } from 'node:crypto';
import { parseSessionDump } from '../../webpj/tools/session-dump-compare.mjs';
import { parseCppPacketRecords, nativeBeginPackets } from './cpp-packet-records.mjs';
import { parseCppTimeTape } from './cpp-time-tape.mjs'; // 선택된 같은 실행의 시각 호출도 정상 마감까지 검증한다.
import { parseCppFrameTable } from './cpp-frame-table.mjs'; // 실제 캡처 프레임과 전진 호출을 구별하는 같은 실행의 표다.

// 압축 전후의 원래 바이트를 식별한다.
export function replayInputHash(bytes) { return createHash('sha256').update(bytes).digest('hex'); }

// 선언된 단일 실행만 읽고 반환 사본의 변경이 fixture 파일에 영향을 주지 않게 한다.
export function readCppLanReplayInput(folder) {
    const manifest = JSON.parse(fs.readFileSync(path.join(folder, 'manifest.json'), 'utf8'));
    if (manifest.format !== 1 || !/^E[1-9][0-9]*$/u.test(manifest.capture) || manifest.roles?.join(',') !== 'host,peer,remote') throw new Error('C++ 재생 입력 실행 선언 오류');
    // 파일명은 fixture 바로 아래만 허용하고 실제 전체 해시를 매번 검증한다.
    const read = name => {
        if (path.basename(name) !== name || !/^[a-z0-9.-]+$/u.test(name)) throw new Error('C++ 재생 입력 파일명 오류');
        const bytes = fs.readFileSync(path.join(folder, name));
        if (replayInputHash(bytes) !== manifest.files[name]) throw new Error('C++ 재생 입력 해시 불일치: ' + name);
        return bytes;
    };
    const result = JSON.parse(read('result.json'));
    if (!result.passed || result.exeSha256 !== manifest.exeSha256 || result.clients?.length !== 3 || result.clients.some((row, index) => row.role !== manifest.roles[index] || result.exitCodes[row.role] !== 0)) throw new Error('C++ 재생 입력의 실제 세 창 수명 불일치');
    // 각 Client의 원래 패킷 순서·자기 owner·동일 실행 전체 장면을 함께 보관한다.
    const clients = result.clients.map((source, index) => {
        const role = source.role, packets = parseCppPacketRecords(read(role + '.dat')), begin = nativeBeginPackets(packets).filter(row => !row.outgoing);
        if (begin.length !== 1 || begin[0].owner !== index + 1) throw new Error('C++ 재생 입력의 자기 LoginBegin 불일치');
        const snapshots = {};
        // 서로 다른 두 관측 시점을 합치거나 시계 차이를 삭제하지 않는다.
        for (const label of ['begin', 'settled']) {
            const bytes = gunzipSync(read(role + '.' + label + '.tsv.gz')), dump = parseSessionDump(bytes.toString('utf8')), expected = source[label];
            if (replayInputHash(bytes) !== expected.sha256 || bytes.length !== expected.bytes || dump.rows.get('edition')[1] !== 'originals' || dump.rows.get('world')[1] !== '1') throw new Error('C++ 재생 입력의 실행별 Session 불일치');
            if (dump.rows.get('frame').slice(1).join(',') !== expected.frame.join(',') || dump.rows.get('random').slice(1).join(',') !== expected.random.join(',') || dump.rows.get('pool').slice(1).join(',') !== expected.pool.join(',')) throw new Error('C++ 재생 입력의 시계·난수·풀 불일치');
            const slots = [...dump.rows.values()].filter(row => row[0] === 'slot');
            if (slots.length !== expected.slots || slots.some(row => !/^[0-9a-f]{100}$/u.test(row[2]))) throw new Error('C++ 재생 입력의 전체 슬롯 폭·수 불일치');
            const player = dump.rows.get('player:' + (index + 1));
            if (!player || Buffer.from(player[2], 'hex').readUInt32LE(44) !== 0x610001 + index) throw new Error('C++ 재생 입력의 실제 참가자 불일치');
            snapshots[label] = { text: bytes.toString('utf8'), dump };
        }
        const fort = read(role + '.fort'), checkpoint = read(role + '.state.dat'), options = read(role + '.options.cfg');
        if (fort[0] !== 0x46 || checkpoint.length !== 976) throw new Error('C++ 재생 입력 Fort·checkpoint 형식 오류');
        const timeName = role + '.time.dat.gz', timeTape = Object.hasOwn(manifest.files, timeName) ? gunzipSync(read(timeName)) : null; // 시각 기록이 없는 옛 관측은 없는 그대로 유지한다.
        if (timeTape) parseCppTimeTape(timeTape);
        const frameName = role + '.frames.tsv.gz', frameTable = Object.hasOwn(manifest.files, frameName) ? parseCppFrameTable(gunzipSync(read(frameName)).toString('utf8'), timeTape) : null; // 옛 관측에 프레임 경계를 합성하지 않는다.
        return { role, owner: index + 1, packets, begin: begin[0], snapshots, fort, checkpoint, options, timeTape, frameTable };
    });
    const sent = nativeBeginPackets(clients[0].packets).filter(row => row.outgoing);
    if (sent.length !== 3 || clients.some(client => sent.filter(row => row.owner === client.owner && row.packet === client.begin.packet).length !== 1)) throw new Error('C++ 재생 입력의 호스트/수신 LoginBegin 불일치');
    // 패킷의 프레임 사이에는 원래 프레임 시각·입력 사건이 없으므로 전체 시계 재생 완료로 간주하지 않는다.
    return { manifest, result, clients, clockTapeAvailable: clients.every(client => client.timeTape !== null), frameScheduleAvailable: clients.every(client => client.frameTable !== null) };
}
