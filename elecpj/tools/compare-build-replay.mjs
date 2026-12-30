// 같은 .rec의 실제 C++/Electron 요청·제단·등록·SP를 비교하고 전체 Session 차이는 별도로 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { parseCppPacketRecords } from './cpp-packet-records.mjs';
import { parseSessionDump, compareSessionDumps } from '../../webpj/tools/session-dump-compare.mjs';

// 기록 재생의 실제 25바이트 요청을 해독한다. float 좌표와 미작성 자리도 원문 비트로 보존한다.
export function buildReplayRequestFields(packet) {
    if (!(packet instanceof Uint8Array) || packet.length !== 25) throw new Error('건설 기록 요청의 25바이트 필요');
    const raw = Buffer.from(packet);
    if (raw[0] !== 1 || raw[1] !== 0x3e || raw.readUInt16LE(2) !== 25) throw new Error('건설 기록 요청 머리 불일치');
    return { type: raw[4], xBits: raw.readUInt32LE(5), yBits: raw.readUInt32LE(9), argument: raw.readUInt16LE(13), direction: raw[15], quality: raw[16], timeBits: raw.subarray(17, 25).toString('hex'), raw: raw.toString('hex') };
}

// 동일 파일 원문을 식별하며 개행이나 경로를 정규화하지 않는다.
const sha = bytes => createHash('sha256').update(bytes).digest('hex');

// 실제 덤프에서 해당 SID의 전체 물리와 참조를 읽는다. 없는 값을 성공으로 만들지 않는다.
function daisState(text, sid) {
    const { rows } = parseSessionDump(text), entry = rows.get('slot:' + sid), player = rows.get('player:1'), sp = rows.get('sp');
    if (!entry || !player || !sp) throw new Error('실제 제단·Player·SP 덤프 누락');
    const raw = Buffer.from(entry[2], 'hex'), players = Buffer.from(player[2], 'hex');
    if (raw.length !== 50 || raw[10] !== 165 || raw[34] !== 1) throw new Error('실제 제단 종류/소유자/슬롯 폭 불일치');
    return { sid, raw: raw.toString('hex'), vtable: raw.readUInt32LE(0), next: raw.readUInt16LE(4), child: raw.readUInt16LE(6), flags: raw[40], hp: raw.readUInt32LE(26), xBits: raw.readUInt32LE(14), yBits: raw.readUInt32LE(18), registered: [0x8c, 0x90, 0x94, 0x98].map(offset => players.readUInt32LE(offset)), ownerSpBits: Number(sp[4]) };
}

// 차이의 모든 행은 별도 결과에 유지하고 이 요약에서는 종류별 수만 센다.
function differenceCounts(differences) {
    const result = {};
    // 원래 행 키별로 세며 데이터가 다른 행을 제외하지 않는다.
    for (const value of differences) { const kind = value.key.split(':', 1)[0]; result[kind] = (result[kind] ?? 0) + 1; }
    return result;
}

// 실제 정상 종료 자료만 비교한다. 반환의 pathEquivalent와 전체 Session 동일성을 구분한다.
export function compareBuildReplay(cppRoot, webRoot) {
    const cpp = JSON.parse(fs.readFileSync(path.join(cppRoot, 'result.json'), 'utf8')), web = JSON.parse(fs.readFileSync(path.join(webRoot, 'report.json'), 'utf8'));
    if (!cpp.passed || cpp.exitCode !== 0 || web.failure || web.exit?.code !== 0 || web.errors.length || web.external.length) throw new Error('실제 정상 종료한 양쪽 결과가 필요합니다');
    const cppRecord = fs.readFileSync(path.join(cppRoot, 'UserData/Captures/BuildRecords/d/0.rec')), webRecord = fs.readFileSync(path.join(webRoot, 'UserData/Captures/BuildRecords/d/0.rec'));
    if (!cppRecord.equals(webRecord) || sha(cppRecord) !== cpp.recordSha256 || sha(webRecord) !== web.record.sha256) throw new Error('양쪽 실제 기록 원문 불일치');
    const records = parseCppPacketRecords(fs.readFileSync(path.join(cppRoot, 'UserData/Diagnostics/lan-scene-packets.dat'))).filter(value => value.packet[1] === 0x3e);
    const outgoing = records.filter(value => value.outgoing), incoming = records.filter(value => !value.outgoing);
    if (outgoing.length !== 1 || incoming.length !== 1 || web.packets.length !== 1 || outgoing[0].sender !== 9 || web.packets[0].target !== 9) throw new Error('단일 기록 요청의 실제 송수신 개수/대상 불일치');
    const requests = { cpp: buildReplayRequestFields(outgoing[0].packet), received: buildReplayRequestFields(incoming[0].packet), web: buildReplayRequestFields(Uint8Array.from(web.packets[0].bytes)) };
    const cppText = fs.readFileSync(path.join(cppRoot, 'after.session.tsv'), 'utf8'), webText = fs.readFileSync(path.join(webRoot, 'settled.session.tsv'), 'utf8');
    const cppState = daisState(cppText, cpp.built.sid), webState = daisState(webText, web.after.built.sid);
    const cppReport = fs.readFileSync(path.join(cppRoot, 'report.tsv'), 'utf8').trim().split(/\r?\n/u).filter(value => value.startsWith('selected\t')).at(-1);
    const cppSelected = Number(cppReport?.split('\t')[1]);
    const invariants = {
        requestBytes: requests.cpp.raw === requests.web.raw && requests.cpp.raw === requests.received.raw,
        finalRaw: cppState.raw === webState.raw,
        hpProgress: cpp.observations.initial.objects.some(value => value.sid === cppState.sid && value.hp === 0 && (value.flags & 1)) && cppState.hp === web.construction.final.hp && web.construction.initial.hp === 0,
        registered: cppState.registered.every(value => value === cppState.sid) && webState.registered.every(value => value === webState.sid),
        selected: cppSelected === cppState.sid && web.after.selected === webState.sid && web.settled.selected === webState.sid,
        localSp: cppState.ownerSpBits === webState.ownerSpBits && Number(cpp.observations.before.sp[4]) === cppState.ownerSpBits && web.before.sp === web.after.sp,
    };
    const before = compareSessionDumps(fs.readFileSync(path.join(cppRoot, 'before.session.tsv'), 'utf8'), fs.readFileSync(path.join(webRoot, 'before.session.tsv'), 'utf8'));
    const after = compareSessionDumps(cppText, webText);
    return { recordSha256: sha(cppRecord), cppExeSha256: cpp.exeSha256, requests, cpp: cppState, web: webState, cppSelected,
        pathEquivalent: Object.values(invariants).every(Boolean), invariants,
        wholeSession: { equivalent: after.differences.length === 0, ignored: after.ignored, before: { count: before.differences.length, counts: differenceCounts(before.differences) }, after: { count: after.differences.length, counts: differenceCounts(after.differences) }, hashes: { cpp: sha(cppText), web: sha(webText) } },
        differences: { before: before.differences, after: after.differences } };
}

// 기존 결과를 덮지 않는 CLI이며 전체 Session 차이가 있으면 원문 차이도 새 파일에 남긴다.
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
    // 명령 인수로 받은 CPP 폴더, Electron 폴더, 출력 JSON 경로이다.
    const [cppRoot, webRoot, output] = process.argv.slice(2);
    if (!cppRoot || !webRoot || !output) throw new Error('사용법: compare-build-replay.mjs CPP폴더 Electron폴더 새JSON');
    // 명령 인수로 받은 두 폴더의 재생 기록을 비교한 결과이다.
    const result = compareBuildReplay(path.resolve(cppRoot), path.resolve(webRoot));
    fs.writeFileSync(path.resolve(output), JSON.stringify(result, null, 2) + '\n', { flag: 'wx' });
    console.log(JSON.stringify({ output, ...result, differences: undefined }));
    if (!result.pathEquivalent) process.exitCode = 1;
}
