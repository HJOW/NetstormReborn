// CPP RawSurfaceStorage 장기 기본 Regular Dude·Wind 2VT 관측을 고정한다. (2026-12-08 WB04-E1829)
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';

// 실행 파일/새 관측 경로와 출처 해시의 저장소 기준 경로다.
const [executable, output] = process.argv.slice(2);
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
// 실제 바이트의 SHA-256을 기록해 관측과 실행 파일/소스의 출처를 고정한다.
const sha = (bytes) => createHash('sha256').update(bytes).digest('hex');

if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) {
    throw new Error('사용법: dude-wind-regular-oracle.mjs EXE 새TSV');
}

// 창 없는 독립 C++ 검사만 실행하며 원본 자산은 읽기 전용으로 조회한다.
const result = spawnSync(path.resolve(executable), [path.join(root, 'originals')], {
    encoding: 'utf8',
    windowsHide: true,
    maxBuffer: 4 * 1024 * 1024,
});
if (result.error) throw result.error;
if (result.status !== 0) throw new Error('CPP 장기 Dude·Wind Regular 관측 실패: ' + result.stderr);

// 플랫폼 줄바꿈만 정규화한 실제 TSV와 행 수/출처 해시 표다.
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n'));
const rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n');
const sources = {};

// 실제 연결 본문·정적 VT·하위 장치와 관측 도구를 모두 현재 바이트로 기록한다.
for (const name of [
    'cpppj/src/client/RawSurfaceStorage.cpp',
    'cpppj/src/client/RawSurfaceDudeRegular.cpp',
    'cpppj/src/client/RawSurfaceAttack.cpp',
    'cpppj/src/o/RawDudeRegular.cpp',
    'cpppj/src/o/RawDudeBehavior.cpp',
    'cpppj/src/o/RawDudeTask.cpp',
    'cpppj/src/o/RawWindFlyer.cpp',
    'cpppj/src/client/RawSurfaceWorld.h',
    'cpppj/src/o/SquidProcess.cpp',
    'cpppj/src/o/RawGameAuxState.h',
    'cpppj/src/o/RawContainedLookup.cpp',
    'originals/netstorm.tarc',
    'originals/d/_shapes.shp',
    'cpppj/build/lib/Release/netstorm.lib',
    'elecpj/tools/asset-deletion-probe.cpp',
    'elecpj/tools/dude-wind-regular-probe.cpp',
    'elecpj/tools/dude-wind-regular-oracle.mjs',
    'elecpj/tools/dude-wind-regular-oracle/CMakeLists.txt',
    'elecpj/tests/dude-wind-regular.test.mjs',
    'webpj/www/core/raw-surface-storage.js',
    'webpj/www/core/raw-dude-regular.js',
    'webpj/www/core/raw-dude-behavior.js',
    'webpj/www/core/raw-dude-task.js',
    'webpj/www/core/raw-wind-flyer.js',
    'webpj/www/core/game-aux-state.js',
    'webpj/www/core/raw-contained-lookup.js',
]) {
    sources[name] = sha(fs.readFileSync(path.join(root, name)));
}

// 실행 환경·실제 관측/디코더/출처 바이트를 연결하는 재현 메타데이터다.
const metadata = {
    kind: 'CPP public RawSurfaceStorage default Regular dude wind (two VTs, 450fa0 and 45e8b0) oracle',
    host: process.env.COMPUTERNAME,
    node: process.version,
    rows: rows.length,
    sha256: sha(bytes),
    executableSha256: sha(fs.readFileSync(executable)),
    decoderSha256: sha(fs.readFileSync(path.join(path.dirname(executable), 'NetstormSmacker.dll'))),
    sources,
};
fs.writeFileSync(output, bytes);
fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', 'utf8');
