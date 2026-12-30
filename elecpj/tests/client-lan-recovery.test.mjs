// ClientLanRecovery의 읽기 판정·준비·거절·복구 실패 안내를 검사한다. 월드/소켓을 만들지 않는다. (2026-12-09 WB04-E1863)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { ClientLanRecovery, lanRecoveryFailureBody, LAN_RECOVERY_READ_KINDS } from '../src/network/client-lan-recovery.js';
import { writeLanRecoveryRecord, lanRecoveryDigest } from '../src/network/lan-recovery-store.js';
import { encodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';
import { MOD_API_VERSION } from '../../webpj/www/modding/mod-api.js';

// 이 시험이 만든 절대 임시 경로만 반납한다. 기존 사용자/원본 파일은 사용하지 않는다.
function scene(t, options = {}) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-lan-recovery-'));
    const native = path.join(root, 'Saves', '!state.dat');
    fs.mkdirSync(path.dirname(native), { recursive: true });
    const calls = [];
    const client = new ClientLanRecovery({
        nativeFile: native,
        validatePackage: text => { const value = JSON.parse(text); return { succeeded: true, package: value, normalized: text }; },
        trusted: { api: 'trusted-api', math: 'trusted-math' },
        readLegacy: () => { calls.push('legacy'); return 976; },
        readImage: image => { calls.push(['image', image.length]); return image.length; },
        ...options,
    });
    t.after(() => { client.dispose(); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, native, client, calls };
}
// 지정 소유자와 이름을 가진 976바이트 Native 저장 이미지를 만드는 함수이다.
function nativeImage(owner = 1, name = ' fort') {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer);
    view.setUint32(0, 0x0a004e, true); view.setUint32(260, owner, true);
    bytes.set(new TextEncoder().encode(name).subarray(0, 200), 4);
    // 8명의 플레이어 번호를 86바이트 간격의 기록에 쓴다.
    for (let player = 1; player <= 8; player += 1) view.setUint32(272 + (player - 1) * 86, player, true);
    return bytes;
}
// 주어진 ID들로 동결 MOD 구성 사본을 만드는 함수이다.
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
// 지정 종류의 복구 기록을 조립해 파일에 쓰는 함수이다.
function writeRecord(native, kind, capsule, image) {
    const record = { kind, nonce: new Uint8Array(16).map((_, index) => index + 1), nativeBytes: kind === 0 ? 0 : 976, nativeHash: kind === 0 ? new Uint8Array(32) : lanRecoveryDigest(image ?? nativeImage()), capsule };
    writeLanRecoveryRecord(native, record);
    return record;
}

test('없음·단독 저장은 Native 사본 없이 기존 경로로 간다', t => {
    const s = scene(t);
    assert.equal(s.client.readSaved(), 0);
    assert.equal(s.client.kind, 'Absent'); assert.equal(s.client.absent(), true); assert.equal(s.client.prepared, null);
    assert.deepEqual(s.calls, []);
    fs.writeFileSync(s.native, Buffer.from('옛날 단독 저장'));
    assert.equal(s.client.readSaved(), 976);
    assert.equal(s.client.kind, 'Legacy'); assert.equal(s.client.absent(), false);
    assert.deepEqual(s.calls, ['legacy']);
});

test('차단은 사유를 한 번만 UI에 넘기고 진단을 남긴다', t => {
    const s = scene(t);
    fs.writeFileSync(s.native + '.lan', Buffer.of(1, 2, 3));
    assert.equal(s.client.readSaved(), 0);
    assert.equal(s.client.rejected(), true); assert.equal(s.client.kind, 'Blocked');
    const diagnostics = s.client.diagnostics();
    assert.equal(diagnostics.kind, LAN_RECOVERY_READ_KINDS.Blocked); assert.equal(diagnostics.rejected, true); assert.equal(diagnostics.prepared, false);
    assert.ok(diagnostics.failure.length > 0); assert.equal(diagnostics.saveFailure, '');
    assert.equal(s.client.takeFailure(), diagnostics.failure);
    assert.equal(s.client.takeFailure(), undefined);
    s.client.clearPrepared();
    assert.equal(s.client.takeFailure(), undefined);
    s.client.reject('다시 차단');
    assert.equal(s.client.takeFailure(), '다시 차단');
    s.client.dispose(); s.client.dispose();
    assert.equal(s.client.readSaved(), 0);
    assert.equal(s.client.takeFailure(), undefined);
});

test('일반 저장은 Native 사본을 읽는 쪽에 넘긴다', t => {
    const s = scene(t);
    fs.writeFileSync(s.native, Buffer.from(nativeImage()));
    writeRecord(s.native, 1, new Uint8Array(0), nativeImage());
    assert.equal(s.client.readSaved(), 976);
    assert.equal(s.client.kind, 'Ordinary');
    assert.deepEqual(s.calls, [['image', 976]]);
    assert.equal(s.client.prepared, null);
});

test('LAN 기록은 캡슐을 검증하고 Native 사본과 묶는다', t => {
    for (const [names, seed, kind] of [[[], 0, 'LanEmpty'], [['a'], 5, 'LanMods'], [['a'], 0, 'LanMods']]) { // 알려진 DWORD0 seed도 CPP optional 값과 같다.
        const s = scene(t), fixed = frozen(names);
        const capsule = capsuleFor(fixed, [[1, 80]], 42, seed, []);
        fs.writeFileSync(s.native, Buffer.from(nativeImage()));
        writeRecord(s.native, kind === 'LanEmpty' ? 2 : 3, capsule, nativeImage());
        const expected = kind === 'LanEmpty' ? null : { battleId: 42, configSha256: fixed.config.sha256, hasMods: true, seed, faultedIds: [] };
        assert.equal(s.client.readSaved(expected, 42, new LanBattleRoutes([[1, 80]])), 976);
        assert.equal(s.client.kind, kind);
        assert.deepEqual([...s.client.prepared.frozen.packages.map(entry => entry.package.manifest.id)], names);
        assert.equal(s.client.prepared.battleId, 42); assert.equal(s.client.prepared.seed, seed);
        assert.deepEqual([...s.client.prepared.routes.entries()].map(entry => [entry.subscriber, entry.port]), [[1, 80]]);
        assert.deepEqual(s.calls, [['image', 976]]);
    }
});

test('전투·경로·MOD 선언이 다르면 거절한다', t => {
    const fixed = frozen(['a']);
    const capsule = capsuleFor(fixed, [[1, 80]], 42, 5);
    const expected = { battleId: 42, configSha256: fixed.config.sha256, hasMods: true, seed: 5, faultedIds: [] };
    const routes = () => new LanBattleRoutes([[1, 80]]);
    const s = scene(t);
    fs.writeFileSync(s.native, Buffer.from(nativeImage()));
    writeRecord(s.native, 3, capsule, nativeImage());
    assert.equal(s.client.readSaved(expected, 43, routes()), 0);
    assert.ok(s.client.takeFailure().includes('불일치'));
    assert.equal(s.client.readSaved(expected, 42, new LanBattleRoutes([[1, 81]])), 0);
    assert.ok(s.client.takeFailure().includes('불일치'));
    assert.equal(s.client.readSaved(expected, 42, null), 0);
    assert.ok(s.client.takeFailure());
    const nomods = { battleId: 42, configSha256: fixed.config.sha256, hasMods: false, seed: 5, faultedIds: [] };
    assert.equal(s.client.readSaved(nomods, 42, routes()), 976);
    assert.equal(s.client.takeFailure(), undefined);
    const noseed = { battleId: 42, configSha256: fixed.config.sha256, hasMods: true, seed: 0, faultedIds: [] };
    assert.equal(s.client.readSaved(noseed, 42, routes()), 0);
    assert.equal(s.client.readSaved(expected, 42, routes()), 976);
    assert.equal(s.client.rejected(), false);
});

test('로컬 오류는 이전 checkpoint를 해제하지 않고 합친다', t => {
    const fixed = frozen(['a']);
    const s = scene(t);
    fs.writeFileSync(s.native, Buffer.from(nativeImage()));
    const capsule = capsuleFor(fixed, [[1, 80]], 42, 5, []);
    writeRecord(s.native, 3, capsule, nativeImage());
    const expected = { battleId: 42, configSha256: fixed.config.sha256, hasMods: true, seed: 5, faultedIds: ['a'] };
    assert.equal(s.client.readSaved(expected, 42, new LanBattleRoutes([[1, 80]])), 976);
    assert.deepEqual(s.client.prepared.faultedIds, ['a']);
});

test('MOD 강제 종료·고정 시각·신뢰 누락이면 LAN 복구를 열지 않는다', t => {
    const fixed = frozen(['a']);
    const capsule = capsuleFor(fixed, [[1, 80]], 42, 5);
    const s = scene(t, { modsForcedOff: () => true });
    fs.writeFileSync(s.native, Buffer.from(nativeImage()));
    writeRecord(s.native, 3, capsule, nativeImage());
    assert.equal(s.client.readSaved(null, 0, null), 0);
    assert.ok(s.client.takeFailure().includes('modRecoveryForcedOff'));
    const s2 = scene(t, { fixedTimeEnabled: () => true });
    fs.writeFileSync(s2.native, Buffer.from(nativeImage()));
    writeRecord(s2.native, 3, capsule, nativeImage());
    assert.equal(s2.client.readSaved(null, 0, null), 0);
    assert.ok(s2.client.takeFailure());
    const s3 = scene(t, { validatePackage: null });
    fs.writeFileSync(s3.native, Buffer.from(nativeImage()));
    writeRecord(s3.native, 3, capsule, nativeImage());
    assert.equal(s3.client.readSaved(null, 0, null), 0);
    assert.ok(s3.client.takeFailure().includes('검증'));
    const empty = scene(t);
    fs.writeFileSync(empty.native, Buffer.from(nativeImage()));
    writeRecord(empty.native, 2, capsuleFor(frozen([]), [[1, 80]], 42, 0), nativeImage());
    assert.equal(empty.client.readSaved(null, 0, null), 976);
    assert.equal(empty.client.kind, 'LanEmpty');
});

test('예상 없는 LAN 요청은 전투 ID·경로만 대조한다', t => {
    const fixed = frozen([]);
    const capsule = capsuleFor(fixed, [[1, 80]], 42, 0, []);
    const s = scene(t);
    fs.writeFileSync(s.native, Buffer.from(nativeImage()));
    writeRecord(s.native, 2, capsule, nativeImage());
    assert.equal(s.client.readSaved(null, 42, new LanBattleRoutes([[1, 80]])), 976);
    assert.equal(s.client.readSaved(null, 43, new LanBattleRoutes([[1, 80]])), 0);
    assert.ok(s.client.takeFailure().includes('불일치'));
    assert.equal(s.client.readSaved(null, 42, new LanBattleRoutes([[1, 81]])), 0);
    assert.ok(s.client.takeFailure().includes('불일치'));
    assert.equal(s.client.readSaved(null, 42, null), 0);
    assert.ok(s.client.takeFailure().includes('불일치'));
    assert.equal(s.client.readSaved(null, 0, new LanBattleRoutes([[9, 9]])), 976);
    // MOD 구성이 있으면 예상 없이 열지 않는다(선언 일치성).
    const modded = scene(t);
    fs.writeFileSync(modded.native, Buffer.from(nativeImage()));
    writeRecord(modded.native, 3, capsuleFor(frozen(['a']), [[1, 80]], 42, 5), nativeImage());
    assert.equal(modded.client.readSaved(null, 42, new LanBattleRoutes([[1, 80]])), 0);
    assert.ok(modded.client.takeFailure().includes('불일치'));
});

test('전투 없는 요청에 LAN checkpoint가 있으면 거절한다', t => {
    const fixed = frozen(['a']);
    const s = scene(t);
    fs.writeFileSync(s.native, Buffer.from(nativeImage()));
    writeRecord(s.native, 3, capsuleFor(fixed, [[1, 80]], 42, 5), nativeImage());
    const ordinary = scene(t);
    fs.writeFileSync(ordinary.native, Buffer.from(nativeImage()));
    writeRecord(ordinary.native, 1, new Uint8Array(0), nativeImage());
    const expected = { battleId: 42, configSha256: fixed.config.sha256, hasMods: true, seed: 5, faultedIds: [] };
    assert.equal(s.client.readSaved(expected, 42, new LanBattleRoutes([[1, 80]])), 976);
    assert.equal(ordinary.client.readSaved(expected, 42, new LanBattleRoutes([[1, 80]])), 0);
    assert.ok(ordinary.client.takeFailure().includes('missingLanCheckpoint'));
    const absent = scene(t);
    assert.equal(absent.client.readSaved(expected, 42, new LanBattleRoutes([[1, 80]])), 0);
    assert.ok(absent.client.takeFailure().includes('missingLanCheckpoint'));
});

test('NewSession·반납·실패 본문·진단을 확인한다', t => {
    const s = scene(t);
    assert.ok(s.client.newSession(() => null));
    s.client.dispose();
    assert.throws(() => s.client.newSession(null), /반납/);
    assert.equal(lanRecoveryFailureBody(0), 'This battle cannot be resumed with its saved configuration. Check the log for details.');
    assert.equal(lanRecoveryFailureBody(1), 'This battle cannot be resumed with its saved configuration. Check the log for details.');
    assert.equal(lanRecoveryFailureBody(7), '저장된 전투 구성으로 복구할 수 없습니다. 로그에서 원인을 확인해 주세요.');
    assert.equal(lanRecoveryFailureBody(2), 'Impossible de reprendre cette bataille avec sa configuration enregistrée. Consultez le journal.');
    assert.equal(lanRecoveryFailureBody(3), 'Diese Schlacht kann mit der gespeicherten Konfiguration nicht fortgesetzt werden. Siehe Protokoll.');
    assert.equal(lanRecoveryFailureBody(4), 'No se puede reanudar esta batalla con la configuración guardada. Consulta el registro.');
    assert.equal(lanRecoveryFailureBody(5), '保存された構成で戦闘を再開できません。ログで原因を確認してください。');
    const diagnostics = s.client.diagnostics();
    assert.equal(diagnostics.disposed, true); assert.equal(diagnostics.prepared, false);
});

test('저장 경로 없이는 단독 저장을 읽고 세션은 비운다', t => {
    const calls = [];
    const client = new ClientLanRecovery({ nativeFile: null, readLegacy: () => { calls.push('legacy'); return 1; }, readImage: () => { calls.push('image'); return 2; } });
    assert.equal(client.newSession(() => null), null);
    assert.equal(client.readSaved(), 1);
    assert.deepEqual(calls, ['legacy']);
    assert.equal(client.kind, 'Legacy');
});
