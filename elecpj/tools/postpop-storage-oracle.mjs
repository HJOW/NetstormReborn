// CPP RawSurfaceStorage 장기 PostPop·Surface·Connections·Pop·Frame·Owner·자원 분배 관측을 고정한다. (2026-12-07 WB04-E1818)
import fs from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';

const [executable, output] = process.argv.slice(2);
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const sha = (bytes) => createHash('sha256').update(bytes).digest('hex');

if (!executable || !output || fs.existsSync(output) || fs.existsSync(output + '.json')) {
    throw new Error('사용법: postpop-storage-oracle.mjs EXE 새TSV');
}

const result = spawnSync(path.resolve(executable), [path.join(root, 'originals')], {
    encoding: 'utf8',
    windowsHide: true,
    maxBuffer: 4 * 1024 * 1024,
});
if (result.error) throw result.error;
if (result.status !== 0) throw new Error('CPP 장기 PostPop 관측 실패: ' + result.stderr);

const bytes = Buffer.from(result.stdout.replace(/\r\n/gu, '\n'));
const rows = bytes.toString('utf8').replace(/\n$/u, '').split('\n');
const sources = {};

for (const name of [
    'cpppj/src/client/RawSurfaceStorage.cpp',
    'cpppj/src/client/RawSurfaceWorld.h',
    'cpppj/src/client/RawSurfaceWorld.cpp',
    'cpppj/src/client/RawSurfaceBomb.cpp',
    'cpppj/src/client/RawSurfaceDudeRegular.cpp',
    'cpppj/src/client/RawSurfaceFactoryRegular.cpp',
    'cpppj/src/client/RawSurfaceIce.cpp',
    'cpppj/src/client/GameAssets.cpp',
    'cpppj/src/client/GameAssets.h',
    'cpppj/src/o/SquidPostPop.cpp',
    'cpppj/src/o/SquidPostPop.h',
    'cpppj/src/o/SquidFrame.cpp',
    'cpppj/src/o/SquidFrame.h',
    'cpppj/src/o/SquidFrameBinding.cpp',
    'cpppj/src/o/SquidPop.cpp',
    'cpppj/src/o/SquidPop.h',
    'cpppj/src/o/SquidOwner.cpp',
    'cpppj/src/o/SquidOwner.h',
    'cpppj/src/o/RawBuildingSpace.cpp',
    'cpppj/src/o/RawBuildingSpace.h',
    'cpppj/src/o/RawBridgeConnect.cpp',
    'cpppj/src/o/RawBridgeConnect.h',
    'cpppj/src/o/RawIslandPostPop.cpp',
    'cpppj/src/o/RawIslandPostPop.h',
    'cpppj/src/o/RawCarrierPostPop.cpp',
    'cpppj/src/o/RawCarrierPostPop.h',
    'cpppj/src/o/RawAssetPostPop.cpp',
    'cpppj/src/o/RawAssetPostPop.h',
    'cpppj/src/o/RawForcefieldLifecycle.cpp',
    'cpppj/src/o/RawForcefieldLifecycle.h',
    'cpppj/src/o/RawBombPostPop.cpp',
    'cpppj/src/o/RawBombPostPop.h',
    'cpppj/src/o/RawNuggetPostPop.cpp',
    'cpppj/src/o/RawNuggetPostPop.h',
    'cpppj/src/o/RawBuriedPostPop.cpp',
    'cpppj/src/o/RawBuriedPostPop.h',
    'cpppj/src/o/RawDudeSpawn.cpp',
    'cpppj/src/o/RawDudeSpawn.h',
    'cpppj/src/o/RawIceTower.cpp',
    'cpppj/src/o/RawIceTower.h',
    'cpppj/src/o/RawFactoryPostPop.cpp',
    'cpppj/src/o/RawFactoryPostPop.h',
    'cpppj/src/o/SquidProcess.cpp',
    'cpppj/src/o/SquidProcess.h',
    'cpppj/src/o/SidPool.cpp',
    'cpppj/src/o/SidPool.h',
    'cpppj/src/o/RawGameAuxState.h',
    'cpppj/src/o/FortSerializationGlobals.h',
    'originals/netstorm.tarc',
    'originals/d/_shapes.shp',
    'cpppj/build/lib/Release/netstorm.lib',
    'elecpj/tools/postpop-storage-probe.cpp',
    'elecpj/tools/postpop-storage-oracle.mjs',
    'elecpj/tools/postpop-storage-oracle/CMakeLists.txt',
    'elecpj/tests/postpop-storage.test.mjs',
    'webpj/www/core/raw-surface-storage.js',
    'webpj/www/core/squid-frame.js',
    'webpj/www/core/squid-space.js',
]) {
    sources[name] = sha(fs.readFileSync(path.join(root, name)));
}

const metadata = {
    kind: 'CPP public RawSurfaceStorage PostPop, BindSavedGame, Surface, Connections, Building, Frame, Owner, Pop, BindResourceDevices and DefaultResourcePostPop oracle',
    host: process.env.COMPUTERNAME,
    node: process.version,
    rows: rows.length,
    sha256: sha(bytes),
    executableSha256: sha(fs.readFileSync(executable)),
    decoderSha256: sha(fs.readFileSync(path.join(path.dirname(executable), 'NetstormSmacker.dll'))),
    sources,
};

fs.writeFileSync(output, bytes, { flag: 'wx' });
fs.writeFileSync(output + '.json', JSON.stringify(metadata, null, 2) + '\n', { flag: 'wx' });
console.log(JSON.stringify({ rows: rows.length, sha256: metadata.sha256 }));
