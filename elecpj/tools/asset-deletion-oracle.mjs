// CPP RawSurfaceStorage 장기 자산 삭제·수명·통지·피해 분배 관측을 고정한다. (2026-12-07 WB04-E1819)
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
    throw new Error('사용법: asset-deletion-oracle.mjs EXE 새TSV');
}

// 창 없는 독립 C++ 검사만 실행하며 원본 자산은 읽기 전용으로 조회한다.
const result = spawnSync(path.resolve(executable), [path.join(root, 'originals')], {
    encoding: 'utf8',
    windowsHide: true,
    maxBuffer: 4 * 1024 * 1024,
});
if (result.error) throw result.error;
if (result.status !== 0) throw new Error('CPP 장기 자산 삭제 관측 실패: ' + result.stderr);

// 플랫폼 줄바꿈만 정규화한 실제 TSV와 행 수/출처 해시 표다.
const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n'));
const rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n');
const sources = {};

// 실제 연결 본문·정적 VT·하위 장치와 관측 도구를 모두 현재 바이트로 기록한다.
for (const name of [
    'cpppj/src/client/RawSurfaceStorage.cpp',
    'cpppj/src/client/AssetDeletionVtables.inc',
    'cpppj/src/client/RawSurfaceAssetDeletion.cpp',
    'cpppj/src/client/RawSurfaceAssetNotice.cpp',
    'cpppj/src/client/RawSurfaceDamageable.cpp',
    'cpppj/src/client/RawSurfaceBalloon.cpp',
    'cpppj/src/client/RawSurfaceFence.cpp',
    'cpppj/src/client/RawSurfaceIce.cpp',
    'cpppj/src/client/RawSurfaceDaisDeletion.cpp',
    'cpppj/src/client/RawSurfacePriestDeletion.cpp',
    'cpppj/src/client/RawSurfaceRegistryDeletion.cpp',
    'cpppj/src/client/RawSurfacePriest.cpp',
    'cpppj/src/client/RawSurfaceLifetime.cpp',
    'cpppj/src/client/RawSurfaceWorld.h',
    'cpppj/src/o/RawDamageablePreDestroy.cpp',
    'cpppj/src/o/RawDamageableRelease.cpp',
    'cpppj/src/o/RawDamageablePostDestroy.cpp',
    'cpppj/src/o/RawCarrierPreDestroy.cpp',
    'cpppj/src/o/RawBalloonBody.cpp',
    'cpppj/src/o/RawBombPreDestroy.cpp',
    'cpppj/src/o/RawFlyerPreDestroy.cpp',
    'cpppj/src/o/RawGeyserLifetime.cpp',
    'cpppj/src/o/RawIceTower.cpp',
    'cpppj/src/o/RawFenceNeighbors.cpp',
    'cpppj/src/o/RawFenceLine.cpp',
    'cpppj/src/o/RawFenceCreate.cpp',
    'cpppj/src/o/RawFenceMarkerClear.cpp',
    'cpppj/src/o/RawFenceRebuild.cpp',
    'cpppj/src/o/RawFencePostPop.cpp',
    'cpppj/src/o/RawFenceLifetime.cpp',
    'cpppj/src/o/RawDaisDeletion.cpp',
    'cpppj/src/o/RawPriestForcefield.cpp',
    'cpppj/src/o/RawPriestPreDestroy.cpp',
    'cpppj/src/o/RawPriestParticipation.cpp',
    'cpppj/src/o/RawPlayerWorld.cpp',
    'cpppj/src/o/RawDudeBehavior.cpp',
    'cpppj/src/o/RawOutpostLifecycle.cpp',
    'cpppj/src/o/RawSurfaceLifecycle.cpp',
    'cpppj/src/o/RawGameAuxState.h',
    'originals/netstorm.tarc',
    'originals/d/_shapes.shp',
    'cpppj/build/lib/Release/netstorm.lib',
    'elecpj/tools/asset-deletion-probe.cpp',
    'elecpj/tools/asset-deletion-oracle.mjs',
    'elecpj/tools/asset-deletion-oracle/CMakeLists.txt',
    'elecpj/tests/asset-deletion.test.mjs',
    'elecpj/tests/postpop-storage.test.mjs',
    'webpj/www/core/raw-surface-storage.js',
    'webpj/www/core/game-aux-state.js',
    'webpj/www/core/raw-carrier-pre-destroy.js',
    'webpj/www/core/raw-player-world.js',
    'webpj/www/core/raw-dude-behavior.js',
    'webpj/www/core/raw-wind-aviary-process.js',
    'webpj/www/core/raw-geyser-lifetime.js',
]) {
    sources[name] = sha(fs.readFileSync(path.join(root, name)));
}

// 실행 환경·실제 관측/디코더/출처 바이트를 연결하는 재현 메타데이터다.
const metadata = {
    kind: 'CPP public RawSurfaceStorage AssetDeletion, AssetNotice, Damageable, Balloon, Fence, Ice, DaisDeletion, PriestDeletion, RegistryDeletion, Priest, and SurfaceLifetime oracle',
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
