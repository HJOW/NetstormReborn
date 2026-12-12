// 실제 C++ 세 Client의 전체 TSV와 자연 저장 Fort를 검증하고 기존 풀 분석기에 전달한다.
// 사용: node elecpj/tools/finish-cpp-lan-scene.mjs <수집 폴더> <관측용 Netstorm.exe> <extracted 안 새 출력 접두>.
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { gzipSync, gunzipSync } from 'node:zlib';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { parseSessionDump } from '../../webpj/tools/session-dump-compare.mjs';
import { SECTION_NAMES } from '../../webpj/www/assets/fort.js';

// 출처 파일의 해시와 모든 출력의 신규 경로를 검증한다.
const repository = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), [input, executable, prefix] = process.argv.slice(2);
if (!input || !executable || !prefix) throw new Error('수집 폴더·관측 실행본·새 출력 접두가 필요합니다.');
const root = path.resolve(input), exe = path.resolve(executable), output = path.resolve(prefix), relative = path.relative(path.join(repository, 'extracted'), output);
if (!relative || relative.startsWith('..') || path.isAbsolute(relative)) throw new Error('출력은 extracted 하위여야 합니다.');
const hash = bytes => createHash('sha256').update(bytes).digest('hex'); // 전체 바이트를 바꾸지 않고 SHA-256을 구한다.
const result = JSON.parse(fs.readFileSync(path.join(root, 'result.json'), 'utf8'));
if (result.passed !== true || result.clients?.length !== 3 || hash(fs.readFileSync(exe)) !== result.exeSha256 || ['host', 'peer', 'remote'].some(role => result.exitCodes[role] !== 0)) throw new Error('실제 세 Client 성공·정상 종료·실행본 일치가 필요합니다.');
if (['.json.gz', '.summary.json', '.evidence.json'].some(suffix => fs.existsSync(output + suffix))) throw new Error('기존 관측은 덮어쓰지 않습니다.');
// 기존 Node 관측과 같은 선택 규칙(SID5 이상·예측 머리 제외·비free)의 독립 사본이다.
const clients = [], observations = [], fortFiles = [], names = { host: 'SceneHost', peer: 'ScenePeer', remote: 'SceneRemote' };
// 같은 한 번의 실제 실행 안에서 얻은 세 C++ Client를 원래 순서대로 읽는다.
for (const [index, item] of result.clients.entries()) {
    const compressed = fs.readFileSync(path.join(root, item.role, 'settled.session.tsv.gz')), bytes = gunzipSync(compressed);
    if (hash(bytes) !== item.settled.sha256) throw new Error('C++ 전체 TSV 해시 불일치: ' + item.role);
    const parsed = parseSessionDump(bytes.toString('utf8')), pool = parsed.rows.get('pool'), rows = [], digest = createHash('sha256'), key = Buffer.alloc(4);
    if (parsed.rows.get('edition')[1] !== 'originals' || pool[1] !== '32768' || pool[2] !== '50') throw new Error('C++ PATCH 풀 배치 불일치');
    // 원문 전체 슬롯을 검증하고 예약 슬롯만 기존 관측 형식과 같이 제외한다.
    for (const entry of parsed.rows.values()) {
        if (entry[0] !== 'slot') continue;
        const sid = Number(entry[1]), raw = Buffer.from(entry[2], 'hex');
        if (raw.length !== 50 || raw.toString('hex') !== entry[2]) throw new Error('실제 C++ 슬롯 폭/16진수 오류');
        if (sid < 5 || sid === 23001 || (raw[11] & 1)) continue;
        rows.push([sid, entry[2]]); key.writeUInt32LE(sid); digest.update(key); digest.update(raw);
    }
    // 실제 Player 기록의 등록 번호와 이름으로 로컬 참가자 번호를 확인한다.
    const player = [...parsed.rows.values()].find(row => row[0] === 'player' && Buffer.from(row[2], 'hex').readUInt32LE(44) === 0x610001 + index);
    if (!player || Buffer.from(player[2], 'hex').subarray(12, 44).toString('ascii').split('\0', 1)[0] !== names[item.role]) throw new Error('C++ 실제 참가자 식별 불일치');
    clients.push({ owner: Number(player[1]), seed: Number(parsed.rows.get('random')[1]), frameBits: parsed.rows.get('frame').slice(1), serverFirst: 15000, predictableFirst: 23001, digest: digest.digest('hex'), rows });
    observations.push({ role: item.role, ...item.settled, selectedAllocatedSlots: rows.length, gzipSha256: hash(compressed) });
    // 실제 제품이 자연 저장한 Fort의 모든 섹션을 읽되 순서·Deck 바이트를 바꾸지 않는다.
    const fortPath = path.join(root, item.role, 'UserData', 'CustomMaps', 'D', names[item.role] + '.fort'), fort = fs.readFileSync(fortPath), sections = []; let at = 2;
    if (fort[0] !== 0x46) throw new Error('자연 저장 Fort 서명 오류');
    // 원래 35개 섹션의 길이를 순서대로 검증한다.
    for (const name of SECTION_NAMES) {
        if (at + 2 > fort.length) throw new Error('자연 저장 Fort 길이 부족');
        const length = fort.readUInt16LE(at);
        if (length < 2 || at + length > fort.length) throw new Error('자연 저장 Fort 섹션 범위 오류');
        sections.push({ name, bytes: length - 2, ...(name === 'Deck' ? { hex: fort.subarray(at + 2, at + length).toString('hex') } : {}) }); at += length;
    }
    fortFiles.push({ role: item.role, path: path.relative(repository, fortPath), sha256: hash(fort), bytes: fort.length, flag: fort[1], trailingBytes: fort.length - at, sections });
}
fs.writeFileSync(output + '.json.gz', gzipSync(Buffer.from(JSON.stringify({ format: 1, kind: 'actual-cpp-three-client-lan-scene', clients }))), { flag: 'wx' });
// 이미 검증된 50바이트 전체 분석기를 별도 프로세스로 실행한다. 빠진 필드는 마스킹하지 않는다.
const analyzed = spawnSync(process.execPath, [path.join(repository, 'elecpj/tools/analyze-three-initial.mjs'), output + '.json.gz', output + '.summary.json'], { encoding: 'utf8', windowsHide: true });
if (analyzed.error) throw analyzed.error;
if (analyzed.status !== 0) throw new Error(analyzed.stderr || analyzed.stdout || 'C++ 풀 분석 실패');
// 실제로 컴파일한 MCP 사본과 현재 원문·기존 라이브러리의 출처를 보존한다.
const sourceNames = ['cpppj/src/app/main.cpp', 'cpppj/src/app/McpServer.cpp', 'cpppj/src/client/SessionStateDump.cpp', 'cpppj/src/client/SessionStateDump.h', 'tools/cpp_lan_opponent.py', 'webpj/tools/session-dump-compare.mjs', 'webpj/www/assets/fort.js', 'elecpj/tools/analyze-three-initial.mjs', 'elecpj/tools/lan-scene-oracle/CMakeLists.txt', 'elecpj/tools/capture-cpp-lan-scene.py', 'elecpj/tools/finish-cpp-lan-scene.mjs'];
const sources = Object.fromEntries(sourceNames.map(name => [name, hash(Buffer.from(fs.readFileSync(path.join(repository, name), 'utf8').replace(/\r\n/gu, '\n')))]));
const evidence = { kind: 'actual C++ main and netstorm.lib; read-only MCP SessionStateDump bridge only; OS time; three independent windows', node: process.version, exeSha256: result.exeSha256, librarySha256: hash(fs.readFileSync(path.join(repository, 'cpppj/build/lib/Release/netstorm.lib'))), generatedMcpSha256: hash(fs.readFileSync(path.resolve(path.dirname(exe), '../McpServerScene.cpp'))), sources, observations, fortFiles, exitCodes: result.exitCodes };
fs.writeFileSync(output + '.evidence.json', JSON.stringify(evidence, null, 2) + '\n', { flag: 'wx' });
console.log(JSON.stringify({ clients: observations.map(row => ({ role: row.role, slots: row.selectedAllocatedSlots })), forts: fortFiles.map(row => ({ role: row.role, bytes: row.bytes, deck: row.sections.find(section => section.name === 'Deck').hex })) }));
