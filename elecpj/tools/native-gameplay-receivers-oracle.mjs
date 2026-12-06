// 실제 CPP 공개 등록/observer/NoWorld 수신의 원문과 출처를 새 경로에만 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
// 기존 관측 자료는 덮어쓰지 않는다.
const [executable, output] = process.argv.slice(2), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), sha = bytes => createHash('sha256').update(bytes).digest('hex');
if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) throw new Error('사용법: native-gameplay-receivers-oracle.mjs EXE 새TSV');
const result = spawnSync(path.resolve(executable), [], { encoding: 'utf8', windowsHide: true, maxBuffer: 4 * 1024 * 1024 }); if (result.error) throw result.error; if (result.status !== 0) throw new Error('CPP Native Gameplay 관측 실패: ' + result.stderr);
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n')), rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n'), sources = {};
// 실제 연결한 본문/장기 전역·관측 코드·독립 JS 입력의 버전을 함께 보존한다.
for (const name of ['cpppj/src/client/NativeGameplayPacketReceivers.cpp', 'cpppj/src/client/RawCampaignSession.cpp', 'cpppj/src/o/RawPathData.cpp', 'cpppj/src/o/RawDeveloperCommandPacket.cpp', 'cpppj/src/o/RawRemoteTellPacket.cpp', 'cpppj/src/o/RawSquidMutationReceive.cpp', 'cpppj/src/o/RawSquidCompressedReceive.cpp', 'cpppj/src/client/ClientGameplayGlobals.cpp', 'cpppj/build/lib/Release/netstorm.lib', 'elecpj/tools/native-gameplay-receivers-probe.cpp', 'elecpj/tools/native-gameplay-receivers-oracle.mjs', 'elecpj/tools/native-gameplay-receivers-oracle/CMakeLists.txt', 'elecpj/tests/native-gameplay-packet-receivers.test.mjs']) sources[name] = sha(fs.readFileSync(path.join(root, name)));
const metadata = { kind: 'CPP public Native Gameplay26F/26rows, binding, NoWorld, 26 observers', host: process.env.COMPUTERNAME, node: process.version, rows: rows.length, sha256: sha(bytes), executableSha256: sha(fs.readFileSync(executable)), decoderSha256: sha(fs.readFileSync(path.join(path.dirname(executable), 'NetstormSmacker.dll'))), sources };
fs.writeFileSync(output, bytes, { flag: 'wx' }); fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' }); console.log(JSON.stringify({ rows: rows.length, sha256: metadata.sha256 }));
