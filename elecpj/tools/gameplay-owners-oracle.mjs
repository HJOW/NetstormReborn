// 창 없는 실제 C++ Gameplay 하위 관측과 소스 출처를 새 파일에만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { parseCppGameplayOwners } from './cpp-gameplay-owners.mjs';

// 실행 파일과 새 출력 경로만 받으며 기존 독립 관측을 덮어쓰지 않는다.
const [executable, output] = process.argv.slice(2), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
// 입력 파일의 정확한 BYTE를 기록하는 SHA-256이다.
const sha = bytes => createHash('sha256').update(bytes).digest('hex');
if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) throw new Error('사용법: gameplay-owners-oracle.mjs EXE 새TSV');
// 창 없는 프로브의 실제 stdout만 입력으로 삼는다.
const result = spawnSync(path.resolve(executable), [], { encoding: 'utf8', windowsHide: true, maxBuffer: 1024 * 1024 });
if (result.error) throw result.error;
if (result.status !== 0) throw new Error('Gameplay C++ 관측 실패: ' + result.stderr);
// Windows 텍스트 개행만 정규화하며 두 관측의 필드·배열은 그대로 보존한다.
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n')), parts = bytes.toString('utf8').split('netstorm_gameplay_owners\t1\n'), sources = {};
if (parts.shift() !== '' || parts.length !== 2) throw new Error('Gameplay C++ 두 관측 누락');
for (const part of parts) parseCppGameplayOwners('netstorm_gameplay_owners\t1\n' + part); // 초기/명시 입력 모두 원래 폭을 검사한다.
for (const name of ['cpppj/src/client/ClientGameplayGlobals.h', 'cpppj/src/client/ClientGameplayGlobals.cpp', 'cpppj/src/client/ClientCursorGlobals.h', 'cpppj/src/client/RawCursorDrop.h', 'cpppj/src/client/RawCursorLifecycle.h', 'cpppj/src/client/RawCursorPlacement.h', 'cpppj/src/client/ClientUserSelectionGlobals.h', 'cpppj/src/client/ClientCameraGlobals.h', 'cpppj/src/client/ClientAiDebugGlobals.h', 'cpppj/build/lib/Release/netstorm.lib', 'elecpj/tools/lan-scene-oracle/observed-gameplay-owners.cpp', 'elecpj/tools/lan-scene-oracle/observed-gameplay-owners.h', 'elecpj/tools/gameplay-owners-probe.cpp', 'elecpj/tools/gameplay-owners-oracle/CMakeLists.txt']) sources[name] = sha(fs.readFileSync(path.join(root, name))); // 현재 원천/실제 링크 라이브러리의 출처다.
// 합성 입력의 관측기 검증이며 실제 LAN 전역 수집과 구별한다.
const metadata = { kind: 'CPP Gameplay owners observer initial and explicit input; no game window or LAN scene', host: process.env.COMPUTERNAME, node: process.version, observations: parts.length, sha256: sha(bytes), executableSha256: sha(fs.readFileSync(executable)), sources };
fs.writeFileSync(output, bytes, { flag: 'wx' }); fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' });
console.log(JSON.stringify({ observations: parts.length, sha256: metadata.sha256 }));
