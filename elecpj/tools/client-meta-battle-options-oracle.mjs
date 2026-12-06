// 실제 CPP Client67h 공개 관측만 새 압축 자료와 소스 BYTE 근거로 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { gzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
// 기존 자료를 덮어쓰지 않고 입력·제품 라이브러리의 SHA를 함께 보존한다.
const [executable, output] = process.argv.slice(2), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), sha = bytes => createHash('sha256').update(bytes).digest('hex');
if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) throw new Error('사용법: client-meta-battle-options-oracle.mjs EXE 새TSV.gz');
const result = spawnSync(path.resolve(executable), [], { encoding: 'utf8', windowsHide: true, maxBuffer: 16 * 1024 * 1024 }); if (result.error) throw result.error; if (result.status !== 0) throw new Error('CPP Client67h 관측 실패: ' + result.stderr);
const lines = result.stdout.replace(/\r\n/gu, '\n').trimEnd().split('\n'), rows = lines.filter(row => row.startsWith('case\t')), diagnostics = lines.filter(row => !row.startsWith('case\t')), bytes = Buffer.from(rows.join('\n') + '\n'), packed = gzipSync(bytes, { level: 9 }), sources = {};
if (rows.length !== 32) throw new Error('CPP Client67h 관측 행 수 불일치');
// 원문 부모/메타 하위·옵션 함수와 관측 코드/독립 JS 입력의 실제 BYTE를 읽는다.
for (const name of ['cpppj/src/client/ClientMetaPacketReceivers.cpp', 'cpppj/src/client/NativeMetaBattleOptions.cpp', 'cpppj/src/o/RawStateBattleOptions.cpp', 'cpppj/src/o/RawMissionBattleOptions.cpp', 'cpppj/build/lib/Release/netstorm.lib', 'elecpj/tools/client-meta-battle-options-probe.cpp', 'elecpj/tools/client-meta-battle-options-oracle.mjs', 'elecpj/tools/client-meta-battle-options-oracle/CMakeLists.txt', 'elecpj/tests/client-meta-battle-options-support.mjs']) sources[name] = sha(fs.readFileSync(path.join(root, name)));
const metadata = { kind: 'CPP actual public Client67h NoWorld globals/options/all TYPE costs/full CS/partial failures', host: process.env.COMPUTERNAME, node: process.version, cases: rows.length, diagnostics, sha256: sha(packed), rawSha256: sha(bytes), rawBytes: bytes.length, executableSha256: sha(fs.readFileSync(executable)), sources };
fs.writeFileSync(output, packed, { flag: 'wx' }); fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' }); console.log(JSON.stringify({ cases: rows.length, rawBytes: bytes.length, packedBytes: packed.length, sha256: metadata.sha256 }));
