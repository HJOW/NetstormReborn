// CPP 공개 파생 writer의 실제 출력 전체와 연결 출처를 새 gzip TSV에만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { gzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';
// 재관측은 기존 고정 파일을 덮어쓰지 않으며 새 출력 경로만 받는다.
const [executable, output] = process.argv.slice(2), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), sha = bytes => createHash('sha256').update(bytes).digest('hex');
if (!executable || !output?.endsWith('.gz') || fs.existsSync(output) || fs.existsSync(output + '.json')) throw new Error('사용법: native-process-write-oracle.mjs EXE 새TSV.gz');
const result = spawnSync(path.resolve(executable), [], { encoding: 'utf8', windowsHide: true, maxBuffer: 8 * 1024 * 1024 }); if (result.error) throw result.error; if (result.status !== 0) throw new Error('CPP 파생 writer 관측 실패: ' + result.stderr);
const raw = Buffer.from(result.stdout.replace(/\r\n/gu, '\n')), packed = gzipSync(raw, { level: 9, mtime: 0 }), rows = raw.toString('utf8').trimEnd().split('\n'), sources = {};
// 직접 연결한 모든 현재 writer/생성자·장기 owner와 실제 컴파일/독립 입력의 BYTE를 함께 기록한다.
for (const name of ['cpppj/src/client/RawSurfaceStorage.cpp', 'cpppj/src/client/RawSurfaceWorld.h', 'cpppj/src/o/RawGameAuxState.h', 'cpppj/src/o/RawDaisProcessData.cpp', 'cpppj/src/o/RawConstructionProcess.cpp', 'cpppj/src/o/RawConstructionData.cpp', 'cpppj/src/o/RawGunProcess.cpp', 'cpppj/src/o/RawFlyerProcess.cpp', 'cpppj/src/o/RawSunAviaryProcess.cpp', 'cpppj/src/o/RawWindAviaryProcess.cpp', 'cpppj/src/o/RawRainAviaryProcess.cpp', 'cpppj/src/o/RawBombEffectTimer.cpp', 'cpppj/src/o/RawBombTimerPacket.cpp', 'cpppj/src/o/RawPathProcess.cpp', 'cpppj/src/o/RawPathRuntime.cpp', 'cpppj/src/o/RawPathData.cpp', 'cpppj/src/o/RawGunAnimation.cpp', 'cpppj/src/o/RawCannonFire.cpp', 'cpppj/src/o/RawArcherAnimation.cpp', 'cpppj/src/o/RawCrossbowAnimation.cpp', 'cpppj/src/o/RawIceCannonFire.cpp', 'cpppj/build/lib/Release/netstorm.lib', 'elecpj/tools/native-process-write-probe.cpp', 'elecpj/tools/native-process-write-oracle.mjs', 'elecpj/tools/native-process-write-oracle/CMakeLists.txt', 'elecpj/tests/native-process-write.test.mjs', 'elecpj/tests/native-process-write-support.mjs']) sources[name] = sha(fs.readFileSync(path.join(root, name)));
const metadata = { kind: 'CPP public SerializeProcessForm actual fourteen derived classes, unknown/foreign Pool, current headers, force DWORD, first failure/full buffer/fields/trace', host: process.env.COMPUTERNAME, node: process.version, rows: rows.length, rawBytes: raw.length, rawSha256: sha(raw), sha256: sha(packed), executableSha256: sha(fs.readFileSync(executable)), decoderSha256: sha(fs.readFileSync(path.join(path.dirname(executable), 'NetstormSmacker.dll'))), sources };
fs.writeFileSync(output, packed, { flag: 'wx' }); fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' }); console.log(JSON.stringify({ rows: rows.length, rawBytes: raw.length, packedBytes: packed.length, sha256: metadata.sha256, rawSha256: metadata.rawSha256 }));
