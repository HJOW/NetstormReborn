// 실제 CPP 저장소와 Electron 저장소가 서로 만든 임시 Native·.lan 파일을 읽고 차단 사례를 비교한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { createRequire } from 'node:module';
import { readModPackage } from '../../../webpj/www/modding/mod-package.js';
import { decodeLanRecoveryCapsule } from '../../src/network/mod-lan-recovery-capsule.js';
import { ClientLanRecovery } from '../../src/network/client-lan-recovery.js';
import { makeClientSavedStateReader } from '../../../webpj/www/editor/client-saved-state-reader.js';
import { ClientLocalStateGlobals } from '../../../webpj/www/core/client-local-state-globals.js';
import { ClientCoreDataGlobals } from '../../../webpj/www/core/client-core-data-globals.js';
import { ClientPlayerRecords } from '../../../webpj/www/core/client-player-records.js';
import { ClientGameplayGlobals } from '../../../webpj/www/core/client-gameplay-globals.js';
import { ClientFortGlobals } from '../../../webpj/www/core/client-fort-globals.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { initializeClientPlayerRecords } from '../../../webpj/www/core/client-player-runtime.js';
import { LanBattleRoutes } from '../../src/network/lan-battle-routes.js';
import { freezeModLanSnapshot } from '../../src/network/mod-lan-snapshot.js';
import { lanRecoveryDigest, readLanRecoveryCheckpoint, writeLanRecoveryRecord } from '../../src/network/lan-recovery-store.js';

const binary = path.resolve(process.argv[2] ?? ''); // 별도 빌드한 실제 CPP 검사 도구다.
if (!process.argv[2] || !fs.statSync(binary).isFile()) throw new Error('CPP recovery_cross 실행 파일 경로가 필요합니다.');
const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-recovery-cross-')); // 이 실행만 소유하는 검증 가능한 임시 루트다.
if (path.dirname(path.resolve(root)) !== parent || !path.basename(root).startsWith('netstorm-recovery-cross-')) throw new Error('임시 검사 경로가 올바르지 않습니다.');
const kinds = ['Absent', 'Legacy', 'Ordinary', 'LanEmpty', 'LanMods', 'Blocked']; // CPP 열거 순서와 Electron 결과를 대응한다.

// 검사에 새로 만든 빈 하위 디렉터리만 제공한다.
function directory(name) { const dir = path.join(root, name); fs.mkdirSync(dir); return dir; }
// CPP 도구의 실제 종료 코드와 출력만 받는다. 콘솔 창은 열지 않는다.
function invoke(mode, target) { return execFileSync(binary, [mode, target], { encoding: 'utf8', windowsHide: true, maxBuffer: 8 * 1024 * 1024 }).trim(); }
// 같은 Native 경로를 양쪽 저장소로 읽어 종류와 검증된 전체 사본을 대조한다.
function compare(native, expected) {
    const js = readLanRecoveryCheckpoint(native), [kindText, imageText, capsuleText] = invoke('read', native).split(/\s+/u), kind = kinds[Number(kindText)];
    assert.equal(js.kind, expected); assert.equal(kind, expected);
    if (['Ordinary', 'LanEmpty', 'LanMods'].includes(expected)) {
        assert.deepEqual(Buffer.from(js.nativeImage), Buffer.from(imageText, 'hex'));
        assert.deepEqual(Buffer.from(js.capsule), capsuleText === '-' ? Buffer.alloc(0) : Buffer.from(capsuleText, 'hex'));
    }
}

try {
    const ordinary = directory('cpp-ordinary'), empty = directory('cpp-empty'), mods = directory('cpp-mods'), modsZero = directory('cpp-mods-zero');
    assert.equal(invoke('write-ordinary', ordinary), '2'); assert.equal(invoke('write-empty', empty), '3'); assert.equal(invoke('write-mod', mods), '4'); assert.equal(invoke('write-mod-zero', modsZero), '4');
    const cppNative = path.join(ordinary, '!state.dat'); compare(cppNative, 'Ordinary'); compare(path.join(empty, '!state.dat'), 'LanEmpty'); compare(path.join(mods, '!state.dat'), 'LanMods'); compare(path.join(modsZero, '!state.dat'), 'LanMods');
    const { parse } = createRequire(import.meta.url)('../../../webpj/node_modules/acorn'); // 제품과 같은 정적 분석기다.
    const trusted = { api: fs.readFileSync(new URL('../../../cpppj/assets/modding/v0/mod-api.js', import.meta.url), 'utf8'), math: fs.readFileSync(new URL('../../../cpppj/assets/modding/v0/mod-math.js', import.meta.url), 'utf8') };
    const validatePackage = text => { const value = readModPackage(text, { parse }); return { succeeded: true, package: value, normalized: JSON.stringify(value) }; }; // guest를 실행하지 않는다.
    const cppMods = decodeLanRecoveryCapsule(readLanRecoveryCheckpoint(path.join(mods, '!state.dat')).capsule, { validatePackage, trusted });
    assert.equal(cppMods.battleId, 77); assert.equal(cppMods.seed, 5); assert.deepEqual(cppMods.faultedIds, ['lan.tcp-probe']);
    const capsule = readLanRecoveryCheckpoint(path.join(empty, '!state.dat')).capsule;
    const vectors = JSON.parse(fs.readFileSync(new URL('../../../cpppj/tests/fixtures/lan-recovery-capsule-v1.json', import.meta.url), 'utf8'));
    const modCapsule = Uint8Array.from(Buffer.from(vectors.cases[1].wireHex, 'hex'));
    const image = Uint8Array.from(fs.readFileSync(cppNative));
    // 실제 CPP Native 이미지와 지정 캡슐로 Electron 원자 게시를 수행한다.
    function writeCase(name, kind, value = new Uint8Array(0)) {
        const native = path.join(directory(name), '!state.dat'); fs.writeFileSync(native, image);
        const pending = kind === 0;
        writeLanRecoveryRecord(native, { kind, nonce: Uint8Array.from({ length: 16 }, (_, index) => index + 1), nativeBytes: pending ? 0 : 976, nativeHash: pending ? new Uint8Array(32) : lanRecoveryDigest(image), capsule: value });
        return native;
    }
    compare(path.join(directory('absent'), '!state.dat'), 'Absent');
    const legacy = path.join(directory('legacy'), '!state.dat'); fs.writeFileSync(legacy, image); compare(legacy, 'Legacy');
    const jsOrdinary = writeCase('js-ordinary', 1), jsEmpty = writeCase('js-empty', 2, capsule), jsMods = writeCase('js-mods', 3, modCapsule);
    const jsModMatch = writeCase('js-mod-match', 3, readLanRecoveryCheckpoint(path.join(mods, '!state.dat')).capsule), jsModZero = writeCase('js-mod-zero', 3, readLanRecoveryCheckpoint(path.join(modsZero, '!state.dat')).capsule);
    compare(jsOrdinary, 'Ordinary'); compare(jsEmpty, 'LanEmpty'); compare(jsMods, 'LanMods'); compare(jsModMatch, 'LanMods'); compare(jsModZero, 'LanMods');
    compare(writeCase('pending', 0), 'Blocked');
    const badNative = writeCase('bad-native', 1); const changed = Buffer.from(image); changed[300] ^= 1; fs.writeFileSync(badNative, changed); compare(badNative, 'Blocked');
    const badRecord = writeCase('bad-record', 1), record = fs.readFileSync(badRecord + '.lan'); record[record.length - 1] ^= 1; fs.writeFileSync(badRecord + '.lan', record); compare(badRecord, 'Blocked');
    const unfinished = writeCase('unfinished', 1); fs.writeFileSync(unfinished + '.lan.next', Buffer.of(1)); compare(unfinished, 'Blocked');
    compare(writeCase('wrong-capsule-kind', 2, modCapsule), 'Blocked');
    // 각 Client는 별도 임시 사용자 경로와 실제 Native reader를 사용한다.
    const { SavedStateFile } = createRequire(import.meta.url)('../../main/saved-state-file.js');
    function compareClient(source, mode, origin, expectedCapturedTime = null) {
        const user = directory(mode + '-' + origin), saves = path.join(user, 'Saves'); fs.mkdirSync(saves);
        const native = path.join(saves, '!state.dat'); fs.copyFileSync(source, native); fs.copyFileSync(source + '.lan', native + '.lan');
        const cpp = invoke(mode, user).split(/\s+/u);
        const local = new ClientLocalStateGlobals(), coreData = new ClientCoreDataGlobals(), players = new ClientPlayerRecords(), gameplay = new ClientGameplayGlobals(), fort = new ClientFortGlobals(), fileNames = new RawFileName(), device = new SavedStateFile(user);
        players.bindCoreData(coreData); initializeClientPlayerRecords({ gameplayGlobals: () => gameplay, playerRecords: () => players });
        local.restoreOwner().value = 7; local.restoreSubscriber().value = 0x98765432;
        const before = Uint8Array.from(players.records()), beforeCore = Uint8Array.from(coreData.records()), beforeIndex = fileNames.index;
        const reader = makeClientSavedStateReader({ local, coreData, players, fort, gameplay, fileNames, device });
        let checks = 0; // 현재 신뢰 검증기가 실제로 선택된 경우만 기록한다.
        const validator = text => { checks++; return validatePackage(text); };
        const recovery = new ClientLanRecovery({ nativeFile: native, trusted, validatePackage: validator, readLegacy: () => reader.read(), readImage: bytes => reader.readImage(bytes), modsForcedOff: () => mode === 'client-mod-forced', fixedTimeEnabled: () => mode === 'client-mod-fixed' });
        try {
            let routes = new LanBattleRoutes([[0x610001, 16799], [0x610002, mode === 'client-empty-routes' ? 16802 : 16801]]);
            let battleId = mode === 'client-empty-battle' ? 88 : 77; let expected = null;
            // 실제 세 창의 선언을 정상 입력으로 쓰고 잘못된 ID 사례만 명시적으로 바꾼다.
            const captured = mode === 'client-captured' || mode === 'client-captured-wrong';
            if (captured) { const declaration = decodeLanRecoveryCapsule(readLanRecoveryCheckpoint(native).capsule); routes = declaration.routes; battleId = mode === 'client-captured-wrong' ? (declaration.battleId === 1 ? 2 : 1) : declaration.battleId; }
            if (mode.startsWith('client-mod-') && !['client-mod-noexpected', 'client-mod-forced'].includes(mode)) {
                const saved = decodeLanRecoveryCapsule(readLanRecoveryCheckpoint(native).capsule, { validatePackage, trusted });
                expected = { battleId: mode === 'client-mod-battle' ? 88 : 77, configSha256: mode === 'client-mod-config' ? freezeModLanSnapshot([], {}).config.sha256 : saved.frozen.config.sha256, seed: mode === 'client-mod-seed' ? saved.seed + 1 : saved.seed, faultedIds: [] };
            }
            checks = 0; const value = recovery.readSaved(expected, battleId, routes);
            const unchanged = Buffer.from(before).equals(Buffer.from(players.records())) && Buffer.from(beforeCore).equals(Buffer.from(coreData.records())) && local.restoreOwner().value === 7 && local.restoreSubscriber().value === 0x98765432 && fileNames.index === beforeIndex;
            const saved = recovery.prepared; // 실제 Client가 게시한 전투 사본만 비교한다.
            const result = [value, Number(recovery.rejected()), Number(saved !== null), local.restoreOwner().value >>> 0, local.restoreSubscriber().value >>> 0, Number(unchanged), Number(checks > 0), Number(recovery.takeFailure() !== undefined), Number(recovery.takeFailure() !== undefined), fileNames.index, saved?.battleId ?? 0, saved?.seed ?? 0, saved?.frozen.packages.length ?? 0, saved?.faultedIds.length ?? 0, saved?.frozen.config.sha256 ?? '-', saved?.routes.find(0x610001) ?? 0, saved?.routes.find(0x610002) ?? 0, saved?.faultedIds.length ? saved.faultedIds.join(',') : '-', Buffer.from(players.records()).toString('hex'), Buffer.from(coreData.records()).toString('hex')].map(String);
            if (captured) {
                // C++와 같은 세 꼬리 DWORD·세 번째 경로·pending/이전 handle의 실제 문자열을 비교한다.
                const tail = gameplay.gameAux().savedGeyserCountBytes(), previous = local.previousHandle(), end = previous.indexOf(0);
                result.push(String(new DataView(tail.buffer, tail.byteOffset, 4).getUint32(0, true)), String(local.sourceType().value >>> 0), String(local.gameTicks().value >>> 0), String(saved?.routes.find(0x610003) ?? 0), fort.pending() || '-', Buffer.from(previous.subarray(0, end < 0 ? previous.length : end)).toString('hex') || '-');
            }
            assert.deepEqual(result, cpp, mode + ':' + origin);
            // 실제 자료는 로그인 미완료 여부에 따라0도 정상 결과이므로 독립 관측의 기대 반환값을 명시한다.
            if (captured && !Number.isInteger(expectedCapturedTime)) throw new Error('실제 CPP Native reader의 기대 반환값 필요');
            const accepted = mode.endsWith('-ok') || mode === 'client-captured', savedTime = captured ? expectedCapturedTime : 123456;
            assert.equal(recovery.rejected(), !accepted); assert.equal(value, accepted ? savedTime : 0);
            if (recovery.rejected()) assert.equal(unchanged, true, mode + ': Native 반영 전 차단');
        } finally { recovery.dispose(); device.dispose(); }
    }
    // 일치·ID/경로·MOD seed/선언·강제 종료·기록 손상의 실제 판정을 비교한다.
    for (const mode of ['client-empty-ok', 'client-empty-battle', 'client-empty-routes']) { compareClient(path.join(empty, '!state.dat'), mode, 'cpp'); compareClient(jsEmpty, mode, 'js'); }
    for (const mode of ['client-mod-ok', 'client-mod-seed', 'client-mod-battle', 'client-mod-config', 'client-mod-noexpected', 'client-mod-forced', 'client-mod-fixed']) { compareClient(path.join(mods, '!state.dat'), mode, 'cpp'); compareClient(jsModMatch, mode, 'js'); }
    for (const mode of ['client-mod-ok', 'client-mod-seed']) { compareClient(path.join(modsZero, '!state.dat'), mode, 'cpp-zero'); compareClient(jsModZero, mode, 'js-zero'); }
    compareClient(badRecord, 'client-corrupt', 'js'); compareClient(path.join(ordinary, '!state.dat'), 'client-ordinary-expected', 'cpp'); compareClient(jsOrdinary, 'client-ordinary-expected', 'js');
    // 실제 C++ 세 창이 자연 저장한 Native/.lan을 변경 없이 새 사용자 루트에 복사한다.
    for (const role of ['host', 'peer', 'remote']) {
        const captured = directory('captured-' + role), native = path.join(captured, '!state.dat'), fixture = new URL('../../tests/fixtures/cpp-lan-scene-e2193/', import.meta.url);
        fs.copyFileSync(new URL(role + '.state.dat', fixture), native); fs.copyFileSync(new URL(role + '.state.dat.lan', fixture), native + '.lan');
        // E2193은 한 참가자뿐인 host와 로그인 중 표지1의 두 피어라 실제 CPP reader 반환이 모두0이다.
        compareClient(native, 'client-captured', 'early-' + role, 0); compareClient(native, 'client-captured-wrong', 'early-' + role, 0);
    }
    // 12초 자연 대기 뒤 원래 저장 주기가 작성한 완성 checkpoint의 실제 반환 시각도 대조한다.
    const periodicFixture = new URL('../../tests/fixtures/cpp-lan-checkpoint-e2195/', import.meta.url), periodicManifest = JSON.parse(fs.readFileSync(new URL('manifest.json', periodicFixture), 'utf8'));
    for (const role of ['host', 'peer', 'remote']) {
        const periodic = directory('periodic-' + role), native = path.join(periodic, '!state.dat');
        fs.copyFileSync(new URL(role + '.state.dat', periodicFixture), native); fs.copyFileSync(new URL(role + '.state.dat.lan', periodicFixture), native + '.lan');
        compareClient(native, 'client-captured', 'periodic-' + role, periodicManifest.expectedNativeTime[role]); compareClient(native, 'client-captured-wrong', 'periodic-' + role, 0);
    }
    process.stdout.write('CPP·Electron 기록 양방향 및 실제 Client 판정 39건: 모두 일치(기존27·초기 불완전6·주기 저장6)\n');
} finally {
    // 처음 검증한 이 검사 전용 임시 루트만 제거한다.
    fs.rmSync(root, { recursive: true, force: true });
}
