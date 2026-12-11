// 실제 CPP 저장소와 Electron 저장소가 서로 만든 임시 Native·.lan 파일을 읽고 차단 사례를 비교한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { createRequire } from 'node:module';
import { readModPackage } from '../../../webpj/www/modding/mod-package.js';
import { decodeLanRecoveryCapsule } from '../../src/network/mod-lan-recovery-capsule.js';
import { lanRecoveryDigest, readLanRecoveryCheckpoint, writeLanRecoveryRecord } from '../../src/network/lan-recovery-store.js';

const binary = path.resolve(process.argv[2] ?? ''); // 별도 빌드한 실제 CPP 검사 도구다.
if (!process.argv[2] || !fs.statSync(binary).isFile()) throw new Error('CPP recovery_cross 실행 파일 경로가 필요합니다.');
const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-recovery-cross-'));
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
    const ordinary = directory('cpp-ordinary'), empty = directory('cpp-empty'), mods = directory('cpp-mods');
    assert.equal(invoke('write-ordinary', ordinary), '2'); assert.equal(invoke('write-empty', empty), '3'); assert.equal(invoke('write-mod', mods), '4');
    const cppNative = path.join(ordinary, '!state.dat'); compare(cppNative, 'Ordinary'); compare(path.join(empty, '!state.dat'), 'LanEmpty'); compare(path.join(mods, '!state.dat'), 'LanMods');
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
    compare(writeCase('js-ordinary', 1), 'Ordinary'); compare(writeCase('js-empty', 2, capsule), 'LanEmpty'); compare(writeCase('js-mods', 3, modCapsule), 'LanMods');
    compare(writeCase('pending', 0), 'Blocked');
    const badNative = writeCase('bad-native', 1); const changed = Buffer.from(image); changed[300] ^= 1; fs.writeFileSync(badNative, changed); compare(badNative, 'Blocked');
    const badRecord = writeCase('bad-record', 1), record = fs.readFileSync(badRecord + '.lan'); record[record.length - 1] ^= 1; fs.writeFileSync(badRecord + '.lan', record); compare(badRecord, 'Blocked');
    const unfinished = writeCase('unfinished', 1); fs.writeFileSync(unfinished + '.lan.next', Buffer.of(1)); compare(unfinished, 'Blocked');
    compare(writeCase('wrong-capsule-kind', 2, modCapsule), 'Blocked');
    process.stdout.write('CPP 생성 3종·Electron 생성 3종·없음/Legacy·차단 5종: 모두 일치\n');
} finally {
    // 처음 검증한 이 검사 전용 임시 루트만 제거한다.
    fs.rmSync(root, { recursive: true, force: true });
}
