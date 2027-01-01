// 시작 질문의 복구 읽기와 거절 안내를 사본별로 검사한다. 월드/소켓을 만들지 않는다. (2026-12-09 WB04-E1872)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { checkStartupState } from '../../webpj/www/editor/startup-state-check.js';
import { makeRecoveryReadSavedState, checkRecoveryStartupState } from '../../webpj/www/editor/startup-recovery-read.js';
import { postRecoveryFailureTell } from '../src/network/recovery-failure-tell.js';
import { ClientLanRecovery, lanRecoveryFailureBody as reexportedBody } from '../src/network/client-lan-recovery.js';
import { lanRecoveryFailureBody, LAN_RECOVERY_READ_KINDS } from '../src/network/lan-recovery-text.js';
import { writeLanRecoveryRecord, decodeLanRecoveryRecord, lanRecoveryDigest } from '../src/network/lan-recovery-store.js';
import { encodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { LanBattleRoutes } from '../src/network/lan-battle-routes.js';
import { MOD_API_VERSION } from '../../webpj/www/modding/mod-api.js';

// 이 시험이 만든 절대 임시 경로만 사용한다. 기존 사용자/원본 파일은 사용하지 않는다.
function tempNative(t) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-startup-recovery-'));
    const native = path.join(root, 'Saves', '!state.dat');
    fs.mkdirSync(path.dirname(native), { recursive: true });
    t.after(() => { fs.rmSync(root, { recursive: true, force: true }); });
    return { root, native };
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
// 모드 id 목록으로 manifest 패키지를 갖춘 고정 구성을 만든다.
function frozen(names = []) {
    const packages = names.map((id, index) => {
        const manifest = { id, version: `1.0.${index}`, apiVersion: MOD_API_VERSION };
        const normalized = JSON.stringify({ manifest });
        return { succeeded: true, package: JSON.parse(normalized), normalized };
    });
    return freezeModLanSnapshot(packages, { api: 'trusted-api', math: 'trusted-math' });
}
// 지정 종류의 복구 기록을 조립해 파일에 쓰는 함수이다.
function writeRecord(native, kind, capsule, image) {
    const record = { kind, nonce: new Uint8Array(16).map((_, index) => index + 1), nativeBytes: kind === 0 ? 0 : 976, nativeHash: kind === 0 ? new Uint8Array(32) : lanRecoveryDigest(image ?? nativeImage()), capsule };
    writeLanRecoveryRecord(native, record);
    return record;
}
// 같은 부팅 pass의 질문·거절 Tell을 순서대로 기록한다.
function questionHooks(tells, wallSeconds = 1000000) {
    return {
        configInt: () => 1,
        wallSeconds: () => wallSeconds,
        translate: (key) => key,
        formatButtons: (...args) => args.join('|'),
        formatWarning: (pattern, minutes, buttons) => `${pattern}|${minutes}|${buttons}`,
        tell: (body, width, height) => tells.push([body, width, height]),
    };
}
// network.client 확장만 network를 돌려주는 시험용 app을 만든다.
function fakeApp(network) {
    return { platform: { extensions: { invoke: (name, fallback) => (name === 'network.client' ? network : fallback()) } } };
}
// client 유무에 따라 LAN 복구 조회에 응답하는 네트워크 대역을 만든다.
function fakeNetwork(client) {
    return {
        hasRealLanRecovery: () => client !== null,
        lanRecovery: () => { if (!client) throw new Error('복구 Client 공장 미연결'); return client; },
        existingLanRecovery: () => client,
    };
}
// 읽은 장치 호출을 calls에 기록하고 stamp를 돌려주는 LAN 복구 Client를 만든다.
function recoveryClient(native, calls, stamp) {
    return new ClientLanRecovery({
        nativeFile: native,
        readLegacy: () => { calls.push('legacy'); return stamp; },
        readImage: (image) => { calls.push(['image', image.length]); assert.equal(image.length, 976); return stamp; },
        // 안내용 장치도 같은 외부 읽기 관측을 남기되 Apply와 별도 선택할 수 있게 공급한다.
        inspectLegacy: () => { calls.push('legacy'); return stamp; },
        inspectImage: (image) => { calls.push(['image', image.length]); assert.equal(image.length, 976); return stamp; },
    });
}

test('분리한 본문은 기존 모듈의 재내보내기와 여섯 언어가 같다', (t) => {
    void t;
    // 언어 번호마다 분리한 실패 본문이 재내보낸 함수의 결과와 같은지 확인한다.
    for (const language of [0, 2, 3, 4, 5, 7, 99]) assert.equal(lanRecoveryFailureBody(language), reexportedBody(language));
    assert.deepEqual(LAN_RECOVERY_READ_KINDS, { Absent: 0, Legacy: 1, Ordinary: 2, LanEmpty: 3, LanMods: 4, Blocked: 5 });
});

test('읽기 장치 계약 위반은 시작 전에 거부한다', (t) => {
    void t;
    assert.throws(() => makeRecoveryReadSavedState({ app: fakeApp(null) }), /대체 장치/);
    assert.throws(() => makeRecoveryReadSavedState({ app: fakeApp(null), readLegacy: 'x' }), /대체 장치/);
    assert.throws(() => checkRecoveryStartupState({ app: fakeApp(null), startup: null }), /묶음 누락/);
    assert.equal(postRecoveryFailureTell({ network: fakeNetwork(null), tell: null }), undefined); // 실패 없음이면 Tell 장치보다 먼저 undefined다.
});

test('네트워크 없이는 원래 단독 reader를 사용한다', (t) => {
    void t;
    let legacy = 0;
    const read = makeRecoveryReadSavedState({ app: fakeApp(null), readLegacy: () => { legacy += 1; return 4242; } });
    assert.equal(read(), 4242);
    assert.equal(legacy, 1);
});

test('실제 공장 없이는 복구 reader를 만들지 않는다', (t) => {
    void t;
    let legacy = 0;
    const read = makeRecoveryReadSavedState({ app: fakeApp(fakeNetwork(null)), readLegacy: () => { legacy += 1; return 11; } });
    assert.equal(read(), 11);
    assert.equal(legacy, 1);
});

test('없음 사본은 질문 없이 거절 안내도 없다', (t) => {
    const { native } = tempNative(t);
    const calls = [], stamp = 1000000 - 90;
    const client = recoveryClient(native, calls, stamp);
    const app = fakeApp(fakeNetwork(client));
    const read = makeRecoveryReadSavedState({ app, readLegacy: () => assert.fail('없음 사본의 단독 읽기') });
    assert.equal(read(), 0);
    assert.equal(client.kind, 'Absent'); assert.equal(client.absent(), true);
    const tells = [];
    assert.equal(checkStartupState({ ...questionHooks(tells), readSavedState: read }), 0);
    assert.deepEqual(tells, []);
    assert.equal(postRecoveryFailureTell({ network: fakeNetwork(client), language: 7, tell: () => assert.fail('없음 사본의 거절 안내') }), undefined);
});

test('단독 사본은 최근 기록에 질문하고 거절 안내는 없다', (t) => {
    const { native } = tempNative(t);
    fs.writeFileSync(native, Buffer.from(nativeImage()));
    const stamp = 1000000 - 90, calls = [];
    const client = recoveryClient(native, calls, stamp);
    const app = fakeApp(fakeNetwork(client));
    const tells = [];
    const asked = checkRecoveryStartupState({ app, startup: { ...questionHooks(tells), readSavedState: () => assert.fail('복구 우선이어야 한다') }, language: 7 });
    assert.equal(asked, 1);
    assert.deepEqual(calls, ['legacy']);
    assert.equal(tells.length, 1);
    assert.ok(tells[0][0].includes('StateReconnect'));
    assert.equal(client.rejected(), false);
});

test('오래된 단독 사본은 질문하지 않는다', (t) => {
    const { native } = tempNative(t);
    fs.writeFileSync(native, Buffer.from(nativeImage()));
    const stamp = 1000000 - 3600, calls = [];
    const client = recoveryClient(native, calls, stamp);
    const app = fakeApp(fakeNetwork(client));
    const tells = [];
    assert.equal(checkRecoveryStartupState({ app, startup: { ...questionHooks(tells), readSavedState: () => assert.fail('복구 우선이어야 한다') }, language: 7 }), 0);
    assert.deepEqual(tells, []);
});

test('차단 사본은 시작 질문에서 안내를 앞당기지 않고 실패를 후속 소비자에 남긴다', (t) => {
    const { native } = tempNative(t);
    fs.writeFileSync(native + '.lan', Buffer.of(1, 2, 3));
    const calls = [], client = recoveryClient(native, calls, 0);
    const app = fakeApp(fakeNetwork(client));
    const tells = [];
    assert.equal(checkRecoveryStartupState({ app, startup: { ...questionHooks(tells), readSavedState: () => assert.fail('복구 우선이어야 한다') }, language: 7 }), 0);
    assert.deepEqual(calls, []);
    assert.deepEqual(tells, []);
    // 직접 어댑터도 같은 여섯 언어 안내를 쓸 수 있지만 제품은 공통 호스트 큐에서 다음 Tick에 표시한다.
    postRecoveryFailureTell({network:fakeNetwork(client),language:7,tell:(...args)=>tells.push(args)});
    assert.equal(tells.length, 1);
    assert.deepEqual(tells[0], [lanRecoveryFailureBody(7), 0, 0]);
    assert.equal(client.rejected(), true);
    assert.ok(client.diagnostics().failure.length > 0);
    const again = [];
    assert.equal(postRecoveryFailureTell({ network: fakeNetwork(client), language: 2, tell: (body) => again.push(body) }), undefined);
    assert.deepEqual(again, []);
});

test('거절 안내 Tell 장치가 없으면 실패가 있을 때만 거부한다', (t) => {
    const { native } = tempNative(t);
    fs.writeFileSync(native + '.lan', Buffer.of(9));
    const client = recoveryClient(native, [], 0);
    assert.equal(client.readSaved(), 0);
    assert.throws(() => postRecoveryFailureTell({ network: fakeNetwork(client), language: 7, tell: null }), /Tell 장치 미연결/);
});

test('완료 기록은 Native 이미지를 읽는 쪽에 넘기고 질문한다', (t) => {
    const { native } = tempNative(t);
    const image = nativeImage();
    fs.writeFileSync(native, Buffer.from(image));
    writeRecord(native, 1, new Uint8Array(0), image);
    const stamp = 1000000 - 60, calls = [];
    const client = recoveryClient(native, calls, stamp);
    assert.deepEqual(decodeLanRecoveryRecord(fs.readFileSync(native + '.lan')).nativeHash, lanRecoveryDigest(image));
    const app = fakeApp(fakeNetwork(client));
    const tells = [];
    assert.equal(checkRecoveryStartupState({ app, startup: { ...questionHooks(tells), readSavedState: () => assert.fail('복구 우선이어야 한다') }, language: 7 }), 1);
    assert.deepEqual(calls, [['image', 976]]);
    assert.equal(tells.length, 1);
    assert.equal(client.rejected(), false);
});

test('LAN 빈 기록은 캡슐 검증 뒤 이미지를 읽고 질문한다', (t) => {
    const { native } = tempNative(t);
    const image = nativeImage();
    fs.writeFileSync(native, Buffer.from(image));
    const capsule = encodeLanRecoveryCapsule({ routes: new LanBattleRoutes([[1, 80]]), frozen: frozen([]), battleId: 42, seed: 0, faultedIds: [] });
    writeRecord(native, 2, capsule, image);
    const stamp = 1000000 - 120, calls = [];
    const client = recoveryClient(native, calls, stamp);
    const app = fakeApp(fakeNetwork(client));
    const tells = [];
    assert.equal(checkRecoveryStartupState({ app, startup: { ...questionHooks(tells), readSavedState: () => assert.fail('복구 우선이어야 한다') }, language: 4 }), 1);
    assert.deepEqual(calls, [['image', 976]]);
    assert.equal(client.kind, 'LanEmpty');
    assert.equal(tells.length, 1);
});
