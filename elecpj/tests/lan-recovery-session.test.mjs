// LAN 복구 세션의 guard 게시·완료·refresh·반납을 실제 파일로 검사한다. 소켓/VM/RNG를 실행하지 않는다. (2026-12-09 WB04-E1862)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { observeSavedStateWrite } from '../../webpj/www/core/raw-saved-state-write.js';
import { LanRecoveryStore, readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { encodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';
import { MOD_API_VERSION } from '../../webpj/www/modding/mod-api.js';
import { createRequire } from 'node:module';
// main 프로세스의 저장 상태 파일 클래스를 CommonJS로 불러올 require와 그 결과이다.
const require = createRequire(import.meta.url), { SavedStateFile } = require('../main/saved-state-file.js');

// 이 시험이 만든 절대 임시 경로만 반납한다. 기존 사용자/원본 파일은 사용하지 않는다.
function scene(t, { capture = null } = {}) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-lan-recovery-')), user = path.join(root, 'user');
    const native = path.join(user, 'Saves', '!state.dat'), device = new SavedStateFile(user, {});
    const store = new LanRecoveryStore(native), session = store.newSession(capture);
    const names = new RawFileName(), currentFort = () => Uint8Array.of(116, 101, 115, 116, 0);
    t.after(() => { device.dispose(); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, user, native, device, store, session, hooks: () => session.hooks({ fileNames: names, device, currentFort }) };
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
// 최소 조건을 만족하는 Native 976바이트를 만든다.
function nativeImage(owner = 1, name = ' fort') {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer);
    view.setUint32(0, 0x0a004e, true); view.setUint32(260, owner, true);
    bytes.set(new TextEncoder().encode(name).subarray(0, 200), 4);
    // 8명의 플레이어 번호를 86바이트 간격의 기록에 쓴다.
    for (let player = 1; player <= 8; player += 1) view.setUint32(272 + (player - 1) * 86, player, true);
    return bytes;
}
// 같은 파일 장치로 실제 선행 저장→쓰기→완료를 실행한다. 장치의 순차 폭(256바이트) 단위로 나눈다.
function saveNative(bundle, image = nativeImage()) {
    const hooks = bundle.hooks ?? bundle, bytes = Uint8Array.from(image);
    observeSavedStateWrite(hooks, () => {
        hooks.open(2, 1);
        // 저장할 바이트를 256바이트씩 나눠 관찰 중인 writer에 쓴다.
        for (let at = 0; at < bytes.length; at += 256) hooks.write(bytes.subarray(at, Math.min(at + 256, bytes.length)), -1);
        hooks.close();
    });
}

test('일반 저장은 pending→완료 게시로 !state.dat와 Ordinary 기록을 묶는다', t => {
    const s = scene(t);
    saveNative(s.hooks());
    assert.deepEqual(fs.readFileSync(s.native), Buffer.from(nativeImage()));
    const back = readLanRecoveryCheckpoint(s.native);
    assert.equal(back.kind, 'Ordinary'); assert.deepEqual([...back.nativeImage], [...nativeImage()]); assert.equal(back.capsule.length, 0);
    assert.equal(s.store.lastFailure(), '');
    assert.equal(fs.existsSync(s.native + '.lan.lock'), false);
});

test('LAN 저장은 캡슐을 묶어 LanEmpty/LanMods로 게시하고 읽기가 Native와 묶는다', t => {
    // 모드가 없는 경우와 있는 경우를 돌며 LAN 저장이 LanEmpty/LanMods로 게시되고 다시 읽히는지 확인한다.
    for (const [names, seed, kind] of [[[], 0, 'LanEmpty'], [['a'], 5, 'LanMods']]) {
        const fixed = frozen(names);
        const s = scene(t, { capture: () => ({ routes: new LanBattleRoutes([[1, 80]]), frozen: fixed, battleId: 42, seed, faultedIds: [] }) });
        saveNative(s.hooks());
        const back = readLanRecoveryCheckpoint(s.native);
        assert.equal(back.kind, kind);
        assert.deepEqual([...back.capsule], [...encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 80]]), frozen: fixed, battleId: 42, seed, faultedIds: [] })]);
        assert.deepEqual([...back.nativeImage], [...nativeImage()]);
        assert.equal(s.store.lastFailure(), '');
    }
});

test('guard 거부는 파일을 건드리지 않고 정상 취소로 소비한다', t => {
    // 예외를 던지거나 깨진 값을 주는 캡처 공급자를 돌며 저장이 파일을 만들지 않고 정상 소비되는지 확인한다.
    for (const capture of [() => { throw new Error('공급자 실패'); }, () => ({ broken: true })]) {
        const s = scene(t, { capture });
        const before = s.store.lastFailure();
        assert.doesNotThrow(() => saveNative(s.hooks()));
        assert.equal(fs.existsSync(s.native), false); assert.equal(fs.existsSync(s.native + '.lan'), false);
        assert.notEqual(s.store.lastFailure(), before); assert.ok(s.store.lastFailure().includes('Native 저장 준비 차단'));
        assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Absent');
    }
});

test('반납·세대·소유자 검사는 이후 guard를 모두 거절하고 파일을 건드리지 않는다', t => {
    const s = scene(t);
    s.session.retire();
    assert.doesNotThrow(() => saveNative(s.hooks()));
    assert.equal(fs.existsSync(s.native), false); assert.equal(s.store.lastFailure(), '');
    const s2 = scene(t); s2.store.dispose();
    assert.doesNotThrow(() => saveNative(s2.hooks()));
    assert.equal(fs.existsSync(s2.native), false);
    const s3 = scene(t), stale = s3.session, fresh = s3.store.newSession(null);
    assert.notEqual(stale.serial, fresh.serial);
    assert.throws(() => stale.setCapture(() => null), /context 변경/);
    assert.doesNotThrow(() => saveNative(s3.hooks()));
    assert.equal(fs.existsSync(s3.native), false);
    void fresh;
});

test('SetCapture는 사용 전 같은 세션의 공급자만 받고 진행·저장 뒤에는 거부한다', t => {
    const s = scene(t);
    assert.doesNotThrow(() => s.session.setCapture(null));
    assert.doesNotThrow(() => s.session.setCapture(() => null));
    assert.throws(() => s.session.setCapture(7), /공급자 계약/);
    saveNative(s.hooks());
    assert.throws(() => s.session.setCapture(() => null), /context 변경/);
    const retired = scene(t); retired.session.retire();
    assert.throws(() => retired.session.setCapture(() => null), /context 변경/);
});

test('NewSession 계약과 hooks 장치 계약을 검증한다', t => {
    const s = scene(t);
    assert.equal(s.session.serial, 1); assert.equal(s.store.newSession(null).serial, 2);
    assert.throws(() => s.store.newSession(7), /공급자 계약/);
    s.store.dispose();
    assert.throws(() => s.store.newSession(null), /반납/);
    const broken = scene(t);
    assert.throws(() => broken.session.hooks({}), /이름 장치/);
    assert.throws(() => broken.session.hooks({ fileNames: {}, device: {}, currentFort: () => new Uint8Array(0) }), /이름 장치|파일 장치/);
});

test('완료 실패는 pending을 유지하고 Blocked로 보고한다', t => {
    const s = scene(t);
    const short = nativeImage().subarray(0, 100);
    assert.doesNotThrow(() => saveNative(s.hooks(), short));
    assert.equal(fs.readFileSync(s.native).length, 100);
    assert.ok(s.store.lastFailure().includes('pending 기록을 유지'));
    const back = readLanRecoveryCheckpoint(s.native);
    assert.equal(back.kind, 'Blocked');
    assert.equal(fs.existsSync(s.native + '.lan.next'), false);
});

// 게시 권한이 사라진 뒤의 완료도 자기 거래의 잠금만 돌려주며 완료 기록으로 승격하지 않는다.
for (const mode of ['store', 'session']) {
    test(`진행 중 ${mode} 세대 교체 뒤 완료는 pending을 보존하고 잠금을 반납한다`, t => {
        const s = scene(t), hooks = s.hooks().hooks;
        hooks.observationBegin(); hooks.open(2, 1);
        const bytes = nativeImage();
        for (let offset = 0; offset < bytes.length; offset += 256) hooks.write(bytes.subarray(offset, offset + 256), -1); // 정상 전체 쓰기와 세대 반납의 효과를 구별한다.
        hooks.close();
        assert.equal(fs.existsSync(s.native + '.lan.lock'), true);
        if (mode === 'store') s.store.dispose(); else s.store.newSession();
        hooks.observationEnd(true);
        assert.equal(fs.existsSync(s.native + '.lan.lock'), false);
        assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Blocked');
    });
}

test('refresh는 같은 전투의 오류만 단조 추가하고 세대를 갱신한다', t => {
    const fixed = frozen(['a']);
    let faults = [];
    const s = scene(t, { capture: () => ({ routes: new LanBattleRoutes([[1, 80]]), frozen: fixed, battleId: 42, seed: 5, faultedIds: [...faults] }) });
    saveNative(s.hooks());
    const before = fs.readFileSync(s.native + '.lan');
    assert.equal(s.session.refresh(), true);
    assert.deepEqual(fs.readFileSync(s.native + '.lan'), before);
    faults = ['a'];
    assert.equal(s.session.refresh(), true);
    assert.notDeepEqual(fs.readFileSync(s.native + '.lan'), before);
    const back = readLanRecoveryCheckpoint(s.native);
    assert.equal(back.kind, 'LanMods');
    assert.equal(s.session.refresh(), true);
    assert.equal(s.store.lastFailure(), '');
});

test('refresh 거부는 실패를 기록하고 false를 돌려준다', t => {
    const fixed = frozen(['a']);
    const valid = () => ({ routes: new LanBattleRoutes([[1, 80]]), frozen: fixed, battleId: 42, seed: 5, faultedIds: [] });
    let mode = 'valid';
    // 현재 mode에 따라 정상 캡처, 없음, 전투 ID 변경, 공급자 예외를 내는 시험용 캡처 함수이다.
    const capture = () => {
        if (mode === 'valid') return valid();
        if (mode === 'none') return null;
        if (mode === 'moved') return { ...valid(), battleId: 43 };
        throw new Error('공급자 실패');
    };
    const s = scene(t, { capture });
    saveNative(s.hooks());
    assert.equal(s.session.refresh(), true);
    assert.equal(s.store.lastFailure(), '');
    mode = 'none';
    assert.equal(s.session.refresh(), false);
    assert.ok(s.store.lastFailure().includes('덮을 수 없습니다'));
    mode = 'valid';
    assert.equal(s.session.refresh(), true);
    assert.ok(s.store.lastFailure().includes('덮을 수 없습니다')); // 무변경 true는 원문처럼 진단 이력을 지우지 않는다.
    mode = 'moved';
    assert.equal(s.session.refresh(), false);
    assert.ok(s.store.lastFailure().includes('전투/seed/원문'));
    mode = 'throw';
    assert.equal(s.session.refresh(), false);
    assert.ok(s.store.lastFailure().includes('공급자 실패'));
    s.session.retire();
    assert.equal(s.session.refresh(), false);
});
