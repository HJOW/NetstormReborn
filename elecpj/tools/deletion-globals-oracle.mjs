// CPP 공통 자산 삭제의 현재 공유 전역/실제 SP/Graph·최초 비용 view와 전체 부분 상태를 새 관측에 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
// 외부 입력은 실행 파일과 새 TSV 경로뿐이며 기존 관측은 덮어쓰지 않는다.
const [executable, output] = process.argv.slice(2), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), sha = bytes => createHash('sha256').update(bytes).digest('hex');
if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) throw new Error('사용법: deletion-globals-oracle.mjs EXE 새TSV');
const result = spawnSync(path.resolve(executable), [], { encoding: 'utf8', windowsHide: true, maxBuffer: 4 * 1024 * 1024 }); if (result.error) throw result.error; if (result.status !== 0) throw new Error('CPP 공통 자산 삭제 공유 전역 관측 실패: ' + result.stderr);
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n')), rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n'), sources = {};
// 제품 본문/라이브러리와 실제 컴파일·독립 JS 입력을 함께 고정한다.
for (const name of ["cpppj/src/o/SquidDestroyLifecycle.cpp", "cpppj/src/o/SquidDestroyLifecycle.h", "cpppj/src/o/RawSquidDestroy.cpp", "cpppj/src/o/RawSquidDestroy.h", "cpppj/src/o/SidPool.cpp", "cpppj/src/o/SidPool.h", "cpppj/src/o/SquidPostPop.cpp", "cpppj/src/o/SquidPostPop.h", "cpppj/src/o/SquidReward.cpp", "cpppj/src/o/SquidReward.h", "cpppj/src/o/SpStore.cpp", "cpppj/src/o/SpStore.h", "cpppj/src/o/RawGraph.cpp", "cpppj/src/o/RawGraph.h", "cpppj/build/lib/Release/netstorm.lib", "elecpj/tools/deletion-globals-probe.cpp", "elecpj/tools/deletion-globals-oracle.mjs", "elecpj/tools/deletion-globals-oracle/CMakeLists.txt", "elecpj/tests/deletion-globals.test.mjs"]) sources[name] = sha(fs.readFileSync(path.join(root, name)));
const metadata = { kind: 'CPP public common deletion typed/native current shared loading/fort/silent/surface DWORD and suppression, actual refund/SP/RNG, value-owned current loaded cost views, selected Graph H range and public validate, full partial slot-book-depth state', host: process.env.COMPUTERNAME, node: process.version, rows: rows.length, sha256: sha(bytes), executableSha256: sha(fs.readFileSync(executable)), decoderSha256: sha(fs.readFileSync(path.join(path.dirname(executable), 'NetstormSmacker.dll'))), sources };
fs.writeFileSync(output, bytes, { flag: 'wx' }); fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' }); console.log(JSON.stringify({ rows: rows.length, sha256: metadata.sha256 }));
