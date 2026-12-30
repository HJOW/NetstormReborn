// LAN 복구 저장소의 기록 고정 바이트·파일 거래·검증을 검사한다. 소켓/VM/RNG를 실행하지 않는다. (2026-12-09 WB04-E1861)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {
    LAN_RECOVERY_RECORD_MAX_BYTES,
    encodeLanRecoveryRecord, decodeLanRecoveryRecord, checkLanRecoveryNative, lanRecoveryDigest,
    lanRecoveryMetadataPaths, removeLanRecoveryMetadata, deleteLanRecoveryCheckpoint,
    writeLanRecoveryRecord, hasLanRecoveryArtifacts, readLanRecoveryCheckpoint,
    checkLanRecoveryContinuity, randomLanRecoveryNonce, LanRecoveryStore,
} from '../src/network/lan-recovery-store.js';
import { encodeLanRecoveryCapsule, decodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';
import { MOD_API_VERSION } from '../../webpj/www/modding/mod-api.js';

// 이 시험이 만든 절대 임시 경로만 반납한다. 기존 사용자/원본 파일은 사용하지 않는다.
function scene(t) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-lan-recovery-'));
    const native = path.join(root, 'Saves', '!state.dat');
    t.after(() => fs.rmSync(root, { recursive: true, force: true }));
    return { root, native };
}
// 검증된 단일 패키지의 고정 스냅샷과 실제 캡슐을 만든다.
function frozen(names = ['a']) {
    const packages = names.map((id, index) => {
        const manifest = { id, version: `1.0.${index}`, apiVersion: MOD_API_VERSION };
        const normalized = JSON.stringify({ manifest });
        return { succeeded: true, package: JSON.parse(normalized), normalized };
    });
    return freezeModLanSnapshot(packages, { api: 'trusted-api', math: 'trusted-math' });
}
// 경로·MOD 구성·전투 ID를 담은 복구 캡슐을 만드는 함수이다.
function capsuleFor(fixed, routes = [[1, 80]], battleId = 42, seed = 5, faultedIds = []) {
    return encodeLanRecoveryCapsule({ routes: new LanBattleRoutes(routes), frozen: fixed, battleId, seed, faultedIds });
}
// 최소 안전 조건을 만족하는 Native 976바이트를 만든다.
function nativeImage(owner = 1, name = ' fort') {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer);
    view.setUint32(0, 0x0a004e, true); view.setUint32(260, owner, true);
    const nameBytes = new TextEncoder().encode(name); bytes.set(nameBytes.subarray(0, 200), 4);
    // 8명의 플레이어 번호를 86바이트 간격의 기록에 쓴다.
    for (let player = 1; player <= 8; player += 1) view.setUint32(272 + (player - 1) * 86, player, true);
    return bytes;
}

test('기록 고정 바이트: magic·버전·종류·nonce·해시·자료 뒤 digest를 확인한다', () => {
    const nonce = new Uint8Array(16).map((_, index) => index), hash = new Uint8Array(32).map((_, index) => 255 - index);
    const record = encodeLanRecoveryRecord({ kind: 3, nonce, nativeBytes: 976, nativeHash: hash, capsule: Uint8Array.of(9, 9) });
    assert.deepEqual([...record.subarray(0, 8)], [78, 83, 76, 82, 69, 67, 48, 49]);
    const view = new DataView(record.buffer, record.byteOffset, record.byteLength);
    assert.equal(view.getUint32(8, true), 1); assert.equal(view.getUint32(12, true), 3);
    assert.deepEqual([...record.subarray(16, 32)], [...nonce]);
    assert.equal(view.getUint32(32, true), 976);
    assert.deepEqual([...record.subarray(36, 68)], [...hash]);
    assert.equal(view.getUint32(68, true), 2);
    assert.deepEqual([...record.subarray(72, 74)], [9, 9]);
    const body = record.subarray(0, record.length - 32);
    // 본문 다이제스트의 각 바이트가 기록 끝부분에 그대로 붙었는지 확인한다.
    let offset = 0; for (const byte of lanRecoveryDigest(body)) assert.equal(record[body.length + offset++], byte);
    const back = decodeLanRecoveryRecord(record);
    assert.equal(back.kind, 3); assert.deepEqual([...back.nonce], [...nonce]); assert.equal(back.nativeBytes, 976);
    assert.deepEqual([...back.nativeHash], [...hash]); assert.deepEqual([...back.capsule], [9, 9]);
});

test('기록 해독: 길이·digest·magic·버전·상태·필드 조합·뒤따름을 거부한다', () => {
    const good = () => encodeLanRecoveryRecord({ kind: 1, nonce: new Uint8Array(16), nativeBytes: 976, nativeHash: new Uint8Array(32), capsule: new Uint8Array(0) });
    assert.throws(() => decodeLanRecoveryRecord(new Uint8Array(103)), /길이/);
    assert.throws(() => decodeLanRecoveryRecord(new Uint8Array(LAN_RECOVERY_RECORD_MAX_BYTES + 1)), /길이/);
    const magic = good(); magic[0] ^= 0xff;
    assert.throws(() => decodeLanRecoveryRecord(magic), /지원하지 않|digest/);
    const version = good(); version[8] ^= 0xff;
    assert.throws(() => decodeLanRecoveryRecord(version), /지원하지 않|digest/);
    const broken = good(); broken[40] ^= 0x01;
    assert.throws(() => decodeLanRecoveryRecord(broken), /digest/);
    const kind = good(); kind[12] = 9;
    assert.throws(() => decodeLanRecoveryRecord(refix(kind)), /상태/);
    const pending = encodeLanRecoveryRecord({ kind: 0, nonce: new Uint8Array(16), nativeBytes: 0, nativeHash: new Uint8Array(32), capsule: new Uint8Array(0) });
    const pendingBad = pending.slice(); new DataView(pendingBad.buffer, pendingBad.byteOffset, pendingBad.byteLength).setUint32(32, 4, true);
    assert.throws(() => decodeLanRecoveryRecord(refix(pendingBad)), /필드 조합/);
    const ordinary = good(); const withCapsule = new Uint8Array(ordinary.length - 32 + 1 + 32);
    withCapsule.set(ordinary.subarray(0, ordinary.length - 32)); withCapsule[ordinary.length - 32] = 7;
    assert.throws(() => decodeLanRecoveryRecord(refix(withCapsule)), /뒤따름|필드/);
    // 본문을 바꾼 기록의 끝 32바이트 다이제스트를 다시 계산해 넣고 돌려준다.
    function refix(bytes) {
        const body = bytes.subarray(0, bytes.length - 32);
        // 새로 계산한 다이제스트 32바이트를 기록 끝에 덮어쓴다.
        for (let index = 0; index < 32; index += 1) bytes[bytes.length - 32 + index] = lanRecoveryDigest(body)[index];
        return bytes;
    }
});

test('Native 최소 조건: 976바이트·버전·owner·이름·Player 순서를 검사한다', () => {
    assert.doesNotThrow(() => checkLanRecoveryNative(nativeImage()));
    assert.throws(() => checkLanRecoveryNative(new Uint8Array(975)), /976/);
    const version = nativeImage(); new DataView(version.buffer).setUint32(0, 1, true);
    assert.throws(() => checkLanRecoveryNative(version), /버전/);
    const owner = nativeImage(); new DataView(owner.buffer).setUint32(260, 9, true);
    assert.throws(() => checkLanRecoveryNative(owner), /owner/);
    const name = nativeImage(); name.fill(65, 4, 260);
    assert.throws(() => checkLanRecoveryNative(name), /이름/);
    const order = nativeImage(); new DataView(order.buffer).setUint32(272 + 3 * 86, 9, true);
    assert.throws(() => checkLanRecoveryNative(order), /Player/);
});

test('메타데이터 경로: 절대 파일 이름만 받고 고정 4이름을 돌려준다', () => {
    assert.throws(() => lanRecoveryMetadataPaths('상대.dat'), /절대/);
    assert.throws(() => lanRecoveryMetadataPaths(''), /절대/);
    const native = path.join(path.resolve('r'), 'Saves', '!state.dat');
    assert.deepEqual(lanRecoveryMetadataPaths(native), [native + '.lan', native + '.lan.next', native + '.lan.prev', native + '.lan.lock']);
});

test('읽기 종류: 없음·단독 Native·완료 기록을 구별한다', t => {
    const { native } = scene(t);
    fs.mkdirSync(path.dirname(native), { recursive: true });
    assert.equal(readLanRecoveryCheckpoint(native).kind, 'Absent');
    fs.writeFileSync(native, Buffer.from('옛날 단독 저장'));
    assert.equal(readLanRecoveryCheckpoint(native).kind, 'Legacy');
    const record = { kind: 1, nonce: randomLanRecoveryNonce(), nativeBytes: 976, nativeHash: lanRecoveryDigest(nativeImage()), capsule: new Uint8Array(0) };
    fs.writeFileSync(native, Buffer.from(nativeImage()));
    writeLanRecoveryRecord(native, record);
    const back = readLanRecoveryCheckpoint(native);
    assert.equal(back.kind, 'Ordinary'); assert.deepEqual([...back.nativeImage], [...nativeImage()]); assert.equal(back.capsule.length, 0);
});

test('읽기 종류: LAN 기록은 내부 capsule을 최소 검증하고 Native와 묶는다', t => {
    // capsule 유무에 따른 두 LAN 기록 종류를 돌며 읽기 검증과 Native 묶음을 확인한다.
    for (const [kind, names, seed] of [[2, [], 0], [3, ['a'], 5]]) {
        const { native } = scene(t);
        fs.mkdirSync(path.dirname(native), { recursive: true });
        const fixed = frozen(names);
        const capsule = capsuleFor(fixed, [[1, 80]], 42, seed, []);
        fs.writeFileSync(native, Buffer.from(nativeImage()));
        writeLanRecoveryRecord(native, { kind, nonce: randomLanRecoveryNonce(), nativeBytes: 976, nativeHash: lanRecoveryDigest(nativeImage()), capsule });
        const back = readLanRecoveryCheckpoint(native);
        assert.equal(back.kind, kind === 2 ? 'LanEmpty' : 'LanMods');
        assert.deepEqual([...back.capsule], [...capsule]);
        assert.deepEqual([...back.nativeImage], [...nativeImage()]);
    }
});

test('읽기 차단: 잔여물·손상·불일치·pending·반납을 Blocked로 보고한다', t => {
    const { native } = scene(t);
    fs.mkdirSync(path.dirname(native), { recursive: true });
    const record = { kind: 1, nonce: randomLanRecoveryNonce(), nativeBytes: 976, nativeHash: lanRecoveryDigest(nativeImage()), capsule: new Uint8Array(0) };
    fs.writeFileSync(native, Buffer.from(nativeImage()));
    writeLanRecoveryRecord(native, record);
    fs.writeFileSync(native + '.lan.next', Buffer.of(1));
    const artifacts = readLanRecoveryCheckpoint(native); assert.equal(artifacts.kind, 'Blocked'); assert.equal(artifacts.nativeImage.length, 0); assert.ok(artifacts.error);
    fs.rmSync(native + '.lan.next');
    const main = native + '.lan', bytes = Buffer.from(fs.readFileSync(main)); bytes[20] ^= 0xff; fs.writeFileSync(main, bytes);
    const corrupt = readLanRecoveryCheckpoint(native); assert.equal(corrupt.kind, 'Blocked'); assert.ok(corrupt.error);
    writeLanRecoveryRecord(native, record);
    const other = nativeImage(); other[0] ^= 0xff; fs.writeFileSync(native, Buffer.from(other));
    const mismatch = readLanRecoveryCheckpoint(native); assert.equal(mismatch.kind, 'Blocked'); assert.ok(mismatch.error);
    writeLanRecoveryRecord(native, { kind: 0, nonce: randomLanRecoveryNonce(), nativeBytes: 0, nativeHash: new Uint8Array(32), capsule: new Uint8Array(0) });
    fs.writeFileSync(native, Buffer.from(nativeImage()));
    const pending = readLanRecoveryCheckpoint(native); assert.equal(pending.kind, 'Blocked'); assert.ok(pending.error);
    const store = new LanRecoveryStore(native); store.dispose();
    const retired = readLanRecoveryCheckpoint(native, store); assert.equal(retired.kind, 'Blocked'); assert.equal(retired.error, '반납한 복구 Store');
});

test('원자 게시: next→main 교체를 검증하고 잔여물을 남기지 않는다', t => {
    const { native } = scene(t);
    fs.mkdirSync(path.dirname(native), { recursive: true });
    const first = { kind: 0, nonce: randomLanRecoveryNonce(), nativeBytes: 0, nativeHash: new Uint8Array(32), capsule: new Uint8Array(0) };
    writeLanRecoveryRecord(native, first);
    assert.equal(hasLanRecoveryArtifacts(native), false);
    assert.deepEqual([...decodeLanRecoveryRecord(fs.readFileSync(native + '.lan')).nonce], [...first.nonce]);
    const second = { kind: 0, nonce: randomLanRecoveryNonce(), nativeBytes: 0, nativeHash: new Uint8Array(32), capsule: new Uint8Array(0) };
    writeLanRecoveryRecord(native, second);
    assert.deepEqual([...decodeLanRecoveryRecord(fs.readFileSync(native + '.lan')).nonce], [...second.nonce]);
    assert.equal(hasLanRecoveryArtifacts(native), false);
    assert.equal(fs.existsSync(native + '.lan.prev'), false);
});

test('메타데이터 제거: Native는 두고 3종만 지우며 부모 없으면 가만둔다', t => {
    const { root, native } = scene(t);
    fs.mkdirSync(path.dirname(native), { recursive: true });
    assert.doesNotThrow(() => removeLanRecoveryMetadata(path.join(root, '없음', '!state.dat')));
    fs.writeFileSync(native, Buffer.from('본문'));
    // 제거 대상이 될 LAN 복구 보조 파일 세 개를 미리 만든다.
    for (const suffix of ['.lan', '.lan.next', '.lan.prev']) fs.writeFileSync(native + suffix, Buffer.of(7));
    removeLanRecoveryMetadata(native);
    assert.equal(fs.readFileSync(native, 'utf8'), '본문');
    assert.equal(fs.existsSync(native + '.lan'), false); assert.equal(fs.existsSync(native + '.lan.next'), false); assert.equal(fs.existsSync(native + '.lan.prev'), false);
});

test('checkpoint 삭제: 부모 없으면 그대로 위임하고 Native 소멸 때만 메타데이터를 지운다', t => {
    const { root, native } = scene(t);
    let called = 0;
    assert.equal(deleteLanRecoveryCheckpoint(path.join(root, '없음', '!state.dat'), () => { called += 1; return 7; }), 7);
    assert.equal(called, 1);
    assert.throws(() => deleteLanRecoveryCheckpoint(native, null), TypeError);
    fs.mkdirSync(path.dirname(native), { recursive: true });
    fs.writeFileSync(native, Buffer.from('본문'));
    // 제거 대상이 될 LAN 복구 보조 파일 세 개를 미리 만든다.
    for (const suffix of ['.lan', '.lan.next', '.lan.prev']) fs.writeFileSync(native + suffix, Buffer.of(7));
    assert.equal(deleteLanRecoveryCheckpoint(native, () => 0), 0);
    assert.ok(fs.existsSync(native)); assert.ok(fs.existsSync(native + '.lan'));
    assert.equal(deleteLanRecoveryCheckpoint(native, () => { fs.rmSync(native); return 0; }), 0);
    assert.equal(fs.existsSync(native), false); assert.equal(fs.existsSync(native + '.lan'), false);
});

test('연속성: 전투·seed·원문·경로 변경을 거부하고 오류 추가만 허용한다', () => {
    const fixed = frozen(['a', 'b']);
    const base = { routes: new LanBattleRoutes([[1, 80]]), frozen: fixed, battleId: 42, seed: 5, faultedIds: [] };
    const capsule = decodeLanRecoveryCapsule(encodeLanRecoveryCapsule(base), { validatePackage: text => ({ succeeded: true, package: JSON.parse(text), normalized: text }), trusted: { api: 'trusted-api', math: 'trusted-math' } });
    // 주의: 위 재검증기는 테스트 편의를 위한 관대 판정이며 신뢰 원문 대조는 생략한다. 실제 제품은 신뢰 검증기를 쓴다.
    assert.doesNotThrow(() => checkLanRecoveryContinuity(null, null));
    assert.doesNotThrow(() => checkLanRecoveryContinuity(capsule, capsule));
    const added = decodeLanRecoveryCapsule(encodeLanRecoveryCapsule({ ...base, faultedIds: ['a'] }), { validatePackage: text => ({ succeeded: true, package: JSON.parse(text), normalized: text }), trusted: { api: 'trusted-api', math: 'trusted-math' } });
    assert.doesNotThrow(() => checkLanRecoveryContinuity(capsule, added));
    assert.throws(() => checkLanRecoveryContinuity(capsule, null), /구성 변경/);
    assert.throws(() => checkLanRecoveryContinuity(null, added), /구성 변경/);
    const removed = decodeLanRecoveryCapsule(encodeLanRecoveryCapsule({ ...base, faultedIds: ['a', 'b'] }), { validatePackage: text => ({ succeeded: true, package: JSON.parse(text), normalized: text }), trusted: { api: 'trusted-api', math: 'trusted-math' } });
    assert.throws(() => checkLanRecoveryContinuity(removed, capsule), /오류 중지 변경|전투/);
    const moved = decodeLanRecoveryCapsule(encodeLanRecoveryCapsule({ ...base, battleId: 43 }), { validatePackage: text => ({ succeeded: true, package: JSON.parse(text), normalized: text }), trusted: { api: 'trusted-api', math: 'trusted-math' } });
    assert.throws(() => checkLanRecoveryContinuity(capsule, moved), /전투/);
    const reseeded = decodeLanRecoveryCapsule(encodeLanRecoveryCapsule({ ...base, seed: 6 }), { validatePackage: text => ({ succeeded: true, package: JSON.parse(text), normalized: text }), trusted: { api: 'trusted-api', math: 'trusted-math' } });
    assert.throws(() => checkLanRecoveryContinuity(capsule, reseeded), /전투/);
});

test('nonce·진단: 16바이트 OS 난수와 저장소 수명을 확인한다', t => {
    const { native } = scene(t);
    const first = randomLanRecoveryNonce(), second = randomLanRecoveryNonce();
    assert.equal(first.length, 16); assert.equal(second.length, 16);
    assert.ok(!first.every((byte, index) => byte === second[index]));
    const store = new LanRecoveryStore(native);
    assert.equal(store.nativeFile, native); assert.equal(store.disposed, false); assert.equal(store.lastFailure(), '');
    assert.throws(() => new LanRecoveryStore('상대.dat'), /절대/);
    store.failed('x');
    assert.equal(store.lastFailure(), 'x');
    store.dispose();
    assert.equal(store.disposed, true);
});

test('stale 잠금: 해제되지 않은 잠금 파일이 있으면 읽기를 차단한다', t => {
    const { native } = scene(t);
    fs.mkdirSync(path.dirname(native), { recursive: true });
    fs.writeFileSync(native, Buffer.from(nativeImage()));
    fs.writeFileSync(native + '.lan.lock', Buffer.of(1));
    const blocked = readLanRecoveryCheckpoint(native);
    assert.equal(blocked.kind, 'Blocked'); assert.ok(blocked.error);
});
