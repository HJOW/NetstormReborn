// 공개 CPP 메타67h의 전체 CS/packet 관측을 새 압축 자료에만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { gzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
// 이미 수집한 자료는 덮어쓰지 않는다.
const [executable, output] = process.argv.slice(2), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), sha = bytes => createHash('sha256').update(bytes).digest('hex');
if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) throw new Error('사용법: native-meta-battle-options-oracle.mjs EXE 새TSV.gz');
const result = spawnSync(path.resolve(executable), [], { encoding: 'utf8', windowsHide: true, maxBuffer: 16 * 1024 * 1024 }); if (result.error) throw result.error; if (result.status !== 0) throw new Error('CPP 메타67h 관측 실패: ' + result.stderr);
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n')), packed = gzipSync(bytes, { level: 9 }), rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n'), sources = {};
// 실제 공개 본문/장기 CS·연결 라이브러리와 외곽 입력의 BYTE를 함께 보존한다.
for (const name of ['cpppj/src/client/NativeMetaBattleOptions.cpp', 'cpppj/src/client/ClientChallengeGlobals.cpp', 'cpppj/src/client/ClientChallengeGlobals.h', 'cpppj/build/lib/Release/netstorm.lib', 'elecpj/tools/native-meta-battle-options-probe.cpp', 'elecpj/tools/native-meta-battle-options-oracle.mjs', 'elecpj/tools/native-meta-battle-options-oracle/CMakeLists.txt', 'elecpj/tests/native-meta-battle-options-support.mjs']) sources[name] = sha(fs.readFileSync(path.join(root, name)));
const metadata = { kind: 'CPP actual public NativeMetaBattleOptions, full prior/current21328BYTE CS, packet/callback overlap and partial failure', host: process.env.COMPUTERNAME, node: process.version, cases: rows.length, sha256: sha(packed), rawSha256: sha(bytes), rawBytes: bytes.length, executableSha256: sha(fs.readFileSync(executable)), decoderSha256: sha(fs.readFileSync(path.join(path.dirname(executable), 'NetstormSmacker.dll'))), sources };
fs.writeFileSync(output, packed, { flag: 'wx' }); fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' }); console.log(JSON.stringify({ cases: rows.length, rawBytes: bytes.length, packedBytes: packed.length, sha256: metadata.sha256 }));
