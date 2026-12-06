// CPP 공개 Form 장치/약한 통지 등록과 현재 Content 전역의 전체 BYTE·출처를 새 파일에만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
// 외부 입력은 실행 파일과 새 TSV 경로뿐이며 기존 관측은 덮어쓰지 않는다.
const [executable, output] = process.argv.slice(2), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), sha = bytes => createHash('sha256').update(bytes).digest('hex');
if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) throw new Error('사용법: form-devices-oracle.mjs EXE 새TSV');
const result = spawnSync(path.resolve(executable), [], { encoding: 'utf8', windowsHide: true, maxBuffer: 4 * 1024 * 1024 }); if (result.error) throw result.error; if (result.status !== 0) throw new Error('CPP Form 장치 관측 실패: ' + result.stderr);
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n')), rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n'), sources = {};
// 제품 본문/라이브러리와 실제 컴파일·독립 JS 입력을 함께 고정한다.
for (const name of ["cpppj/src/client/RawSurfaceDepend.cpp", "cpppj/src/client/RawSurfaceGump.cpp", "cpppj/src/client/RawSurfaceContent.cpp", "cpppj/src/client/RawSurfaceStorage.cpp", "cpppj/src/client/RawSurfaceWorld.h", "cpppj/src/o/ContentFormLifetime.h", "cpppj/src/o/RawAuthorityState.h", "cpppj/src/o/RawGameAuxState.h", "cpppj/build/lib/Release/netstorm.lib", "elecpj/tools/form-devices-probe.cpp", "elecpj/tools/form-devices-oracle.mjs", "elecpj/tools/form-devices-oracle/CMakeLists.txt", "elecpj/tests/form-devices.test.mjs"]) sources[name] = sha(fs.readFileSync(path.join(root, name)));
const metadata = { kind: 'CPP public RawSurfaceStorage four weak Form runtime registrations/content first devices/current ContentState and full DWORD aliases/no selected external effects', host: process.env.COMPUTERNAME, node: process.version, rows: rows.length, sha256: sha(bytes), executableSha256: sha(fs.readFileSync(executable)), decoderSha256: sha(fs.readFileSync(path.join(path.dirname(executable), 'NetstormSmacker.dll'))), sources };
fs.writeFileSync(output, bytes, { flag: 'wx' }); fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' }); console.log(JSON.stringify({ rows: rows.length, sha256: metadata.sha256 }));
