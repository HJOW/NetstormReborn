// ProductLanRecoveryOwner의 지연 생성·반납 차단·진단 무I/O를 검사한다. 월드/소켓을 만들지 않는다. (2026-12-09 WB04-E1868)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { ProductLanRecoveryOwner } from '../src/network/product-lan-recovery.js';
import { ClientLanRecovery } from '../src/network/client-lan-recovery.js';
import { NetstormNetworkClient } from '../src/network/netstorm-network-client.js';

// 이 시험이 만든 절대 임시 경로만 사용한다. 기존 사용자/원본 파일은 사용하지 않는다.
function tempNative(t) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-product-lan-recovery-'));
    const native = path.join(root, 'Saves', '!state.dat');
    t.after(() => { fs.rmSync(root, { recursive: true, force: true }); });
    return { root, native };
}

// 같은 부모의 미완료 artifact가 하나라도 있으면 안 된다.
function artifacts(native) {
    return [native + '.lan', native + '.lan.next', native + '.lan.prev'].filter((file) => fs.existsSync(file));
}

test('생성 자체는 파일을 만들지 않고 지연 생성 전 진단은 새 파일을 만들지 않는다', (t) => {
    const { native } = tempNative(t);
    const owner = new ProductLanRecoveryOwner(() => new ClientLanRecovery({ nativeFile: native }));
    assert.equal(owner.existingLanRecovery(), null);
    assert.equal(owner.closed, false);
    const before = artifacts(native);
    assert.deepEqual(before, []);
    const diagnostics = owner.diagnostics();
    assert.equal(diagnostics.prepared, false);
    assert.deepEqual(artifacts(native), []);
});

test('첫 lanRecovery 호출에 실제 Client가 생기고 같은 사본을 돌려준다', (t) => {
    const { native } = tempNative(t);
    let created = 0;
    const owner = new ProductLanRecoveryOwner(() => { created += 1; return new ClientLanRecovery({ nativeFile: native }); });
    const first = owner.lanRecovery();
    assert.equal(created, 1);
    assert.equal(owner.existingLanRecovery(), first);
    assert.equal(owner.lanRecovery(), first);
    assert.equal(created, 1);
    assert.deepEqual(artifacts(native), []);
});

test('반납 뒤 게시/쓰기가 거부되고 진단은 반납 상태를 보인다', (t) => {
    const { native } = tempNative(t);
    const owner = new ProductLanRecoveryOwner(() => new ClientLanRecovery({
        nativeFile: native,
        readLegacy: () => 976,
        readImage: (image) => image.length,
    }));
    const client = owner.lanRecovery();
    const session = client.newSession();
    assert.ok(session === null || typeof session === 'object');
    owner.disposeLanRecovery();
    assert.equal(owner.closed, true);
    assert.throws(() => client.newSession(), /반납/);
    assert.equal(client.readSaved(), 0);
    assert.equal(client.rejected(), true);
    const diagnostics = owner.diagnostics();
    assert.equal(diagnostics.disposed, true);
    assert.deepEqual(artifacts(native), []);
});

test('닫힌 뒤 생성은 즉시 반납된 사본을 돌려준다', (t) => {
    const { native } = tempNative(t);
    const owner = new ProductLanRecoveryOwner(() => new ClientLanRecovery({ nativeFile: native }));
    owner.disposeLanRecovery();
    const client = owner.lanRecovery();
    assert.equal(owner.existingLanRecovery(), client);
    assert.throws(() => client.newSession(), /반납/);
    assert.deepEqual(artifacts(native), []);
});

test('공장 없는 Legacy 경로는 원래 파일 factory용 null 세션을 돌려준다', (t) => {
    const owner = new ProductLanRecoveryOwner();
    const client = owner.lanRecovery();
    assert.equal(client.newSession(), null);
    assert.equal(owner.diagnostics().prepared, false);
    owner.disposeLanRecovery();
    assert.throws(() => client.newSession(), /반납/);
});

test('제품 Client는 복구 owner 조회·반납·진단·실제 공장 여부·시각을 제공한다', () => {
    // Client 프로토타입이 LAN 복구 owner의 조회, 반납, 진단 메서드를 모두 제공하는지 확인한다.
    for (const name of ['lanRecovery', 'existingLanRecovery', 'disposeLanRecovery', 'lanRecoveryDiagnostics', 'hasRealLanRecovery', 'time']) {
        assert.equal(typeof NetstormNetworkClient.prototype[name], 'function');
    }
});
