// CPP RawSurfaceStorage 장기 기본 Regular 다리·방어 5VT 관측을 고정한다. (2026-12-08 WB04-E1832)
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
    throw new Error('사용법: bridge-defense-regular-oracle.mjs EXE 새TSV');
}

// 창 없는 독립 C++ 검사만 실행하며 원본 자산은 읽기 전용으로 조회한다.
const result = spawnSync(path.resolve(executable), [path.join(root, 'originals')], {
    encoding: 'utf8',
    windowsHide: true,
    maxBuffer: 4 * 1024 * 1024,
});
if (result.error) throw result.error;
if (result.status !== 0) throw new Error('CPP 장기 다리·방어 Regular 관측 실패: ' + result.stderr);

// 플랫폼 줄바꿈만 정규화한 실제 TSV와 행 수/출처 해시 표다.
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n'));
const rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n');
const sources = {};

// 실제 연결 본문·정적 VT·하위 장치와 관측 도구를 모두 현재 바이트로 기록한다.
for (const name of [
    'cpppj/src/client/RawSurfaceStorage.cpp',
    'cpppj/src/client/RawSurfaceLifetime.cpp',
    'cpppj/src/client/RawSurfaceAttack.cpp',
    'cpppj/src/client/RawSurfaceIce.cpp',
    'cpppj/src/client/RawSurfaceFence.cpp',
    'cpppj/src/o/RawBridgeEvents.cpp',
    'cpppj/src/o/RawArcSpire.cpp',
    'cpppj/src/o/RawAcidFence.cpp',
    'cpppj/src/o/RawIceTower.cpp',
    'cpppj/src/o/RawFenceRegular.cpp',
    'cpppj/src/o/RawSquidFinder.cpp',
    'cpppj/src/o/RawDaisDeletion.cpp',
    'cpppj/src/o/RawFrameAdvance.cpp',
    'cpppj/src/client/RawSurfaceWorld.h',
    'cpppj/src/o/SquidProcess.cpp',
    'cpppj/src/o/RawGameAuxState.h',
    'originals/netstorm.tarc',
    'originals/d/_shapes.shp',
    'cpppj/build/lib/Release/netstorm.lib',
    'elecpj/tools/asset-deletion-probe.cpp',
    'elecpj/tools/bridge-defense-regular-probe.cpp',
    'elecpj/tools/bridge-defense-regular-oracle.mjs',
    'elecpj/tools/bridge-defense-regular-oracle/CMakeLists.txt',
    'elecpj/tests/bridge-defense-regular.test.mjs',
    'webpj/www/core/raw-surface-storage.js',
    'webpj/www/core/raw-bridge-events.js',
    'webpj/www/core/raw-arc-spire.js',
    'webpj/www/core/raw-acid-fence.js',
    'webpj/www/core/raw-acid-zap.js',
    'webpj/www/core/raw-ice-tower.js',
    'webpj/www/core/raw-fence-regular.js',
    'webpj/www/core/raw-frame-advance.js',
    'webpj/www/core/raw-squid-finder.js',
    'webpj/www/core/raw-dais-deletion.js',
]) {
    sources[name] = sha(fs.readFileSync(path.join(root, name)));
}

// 실행 환경·실제 관측/디코더/출처 바이트를 연결하는 재현 메타데이터다.
const metadata = {
    kind: 'CPP public RawSurfaceStorage default Regular bridge defense (five VTs, bridge arc acid ice fence) oracle',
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
