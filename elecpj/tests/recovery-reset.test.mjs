// 실제 메인 복구·Native FILE·설정 초기화의 잠금과 늦은 IPC 거절을 검사한다. 게임 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { once } from 'node:events';
import { Worker } from 'node:worker_threads';
import { createRequire } from 'node:module';
import * as codec from '../src/host/options-codec.js';
import { LanRecoveryHostService, makeLanRecoveryHandler } from '../src/host/lan-recovery-service.js';
import { deleteLanRecoveryCheckpoint, readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { RemoteLanRecovery } from '../src/network/remote-lan-recovery.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { observeSavedStateWrite } from '../../webpj/www/core/raw-saved-state-write.js';
// Node 전용 장치·정책만 main에 두며 시험도 같은 실제 클래스를 사용한다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js'), { SavedStateFile, makeSavedStateFileHandler } = require('../main/saved-state-file.js'), { createRecoveryResetBoundary } = require('../main/recovery-reset.js');

// 시험이 만든 절대 사용자 루트만 정리한다. rename 관찰은 실제 fs rename을 그대로 수행한다.
function scene(t, onRename = () => {}) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-recovery-reset-')), native = path.join(root, 'Saves', '!state.dat'), file = new SavedStateFile(root);
    const store = new OptionsFileStore(root, { codec, deleteCheckpoint: deleteLanRecoveryCheckpoint, io: { ...fs, renameSync: (...args) => { onRename(native); return fs.renameSync(...args); } } }), service = new LanRecoveryHostService(file), boundary = createRecoveryResetBoundary({ store, service, file });
    const recoveryHandler = makeLanRecoveryHandler({ service, isTrustedSender: () => true, canRequest: op => boundary.allowsRecovery(op) }), fileHandler = makeSavedStateFileHandler({ file, isTrustedSender: () => true, canRequest: op => boundary.allowsNative(op) });
    const send = (handler, value) => { const event = {}; handler(event, structuredClone(value)); if (!event.returnValue.ok) throw new Error(event.returnValue.error); return structuredClone(event.returnValue.value); };
    const recovery = new RemoteLanRecovery({ request: value => send(recoveryHandler, value) }, { read: () => 0, readImage: () => 0 });
    t.after(() => { service.dispose(); file.dispose(); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, native, file, store, service, boundary, recovery, nativeRequest: value => send(fileHandler, value), recoveryRequest: value => send(recoveryHandler, value) };
}
// 원문 헤더와 고정 Player8행을 갖는 Native 이미지다.
function image() {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer); view.setUint32(0, 0xa004e, true); view.setUint32(260, 1, true);
    for (let owner = 1; owner <= 8; owner++) view.setUint32(272 + (owner - 1) * 86, owner, true); // writer/reader가 사용하는 같은 행 순서다.
    return bytes;
}

test('자기 pending 거래를 먼저 반납하고 초기화 전체를 같은 디스크 잠금으로 보호한다', t => {
    let resetting = false, observed = 0;
    const s = scene(t, native => {
        if (!resetting) return;
        observed++; assert.equal(fs.existsSync(native + '.lan.lock'), true);
        assert.throws(() => deleteLanRecoveryCheckpoint(native, () => assert.fail('초기화 중 다른 거래 진입')), /잠금|진행/);
    });
    s.store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { sound: 1 } }));
    const lease = s.recovery.newSession(), hooks = lease.hooks({ fileNames: new RawFileName(), device: s.file, currentFort: () => Uint8Array.of(0) }).hooks;
    hooks.observationBegin(); hooks.open(2, 1); hooks.write(image().subarray(0, 256), -1);
    assert.equal(fs.existsSync(s.native + '.lan.lock'), true);
    resetting = true; s.boundary.resetAll(); assert.equal(observed, 1);
    assert.deepEqual(fs.readdirSync(path.join(s.root, 'Saves')), ['options.cfg']);
    assert.equal(s.store.isReset(), true); assert.equal(fs.readFileSync(path.join(s.root, 'Saves', 'options.cfg')).length, 0);
    assert.throws(() => s.nativeRequest({ op: 'openWrite' }), /초기화/);
    assert.throws(() => s.recovery.newSession(), /초기화/);
    assert.equal(s.nativeRequest({ op: 'exists' }), 0);
    hooks.observationEnd(true); assert.equal(fs.existsSync(s.native), false); // 옛 완료도 삭제한 파일을 다시 게시하지 못한다.
    assert.doesNotThrow(() => s.recovery.dispose());
});

test('외부 worker의 잠금은 자료를 바꾸지 않고 거절하며 반납 뒤 재시도할 수 있다', async t => {
    const s = scene(t); s.store.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneResetProbe: '1' } }));
    fs.writeFileSync(s.native, image()); const cfg = path.join(s.root, 'Saves', 'options.cfg'), before = fs.readFileSync(cfg);
    const worker = new Worker(`const fs = require('node:fs'); const {parentPort, workerData} = require('node:worker_threads'); const fd = fs.openSync(workerData, 'wx'); parentPort.postMessage('locked'); parentPort.once('message', () => { fs.closeSync(fd); fs.unlinkSync(workerData); });`, { eval: true, workerData: s.native + '.lan.lock' }); // 정적 시험 코드에 경로를 보간하지 않고 workerData로만 전달한다.
    const exit = once(worker, 'exit');
    try {
        await once(worker, 'message'); assert.throws(() => s.boundary.resetAll(), /다른 프로세스/);
        assert.deepEqual(fs.readFileSync(cfg), before); assert.deepEqual(fs.readFileSync(s.native), Buffer.from(image())); assert.equal(s.store.isReset(), false);
        assert.throws(() => s.nativeRequest({ op: 'openWrite' }), /초기화/); // 실패한 초기화도 이전 게시 권한은 되살리지 않는다(CPP 순서).
    } finally { worker.postMessage('release'); await exit; }
    s.boundary.resetAll(); assert.equal(s.store.isReset(), true); assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Absent');
});

test('반납 뒤 진단은 메인의 마지막 실패를 보존하며 닫힌 읽기도 같은 분류로 보고한다', t => {
    const s = scene(t), lease = s.recovery.newSession(), hooks = lease.hooks({ fileNames: new RawFileName(), device: s.file, currentFort: () => Uint8Array.of(0) }).hooks;
    observeSavedStateWrite(hooks, () => { hooks.open(2, 1); hooks.write(Uint8Array.of(1), -1); hooks.close(); });
    s.recovery.dispose(); const closed = s.recovery.diagnostics();
    assert.equal(closed.disposed, true); assert.equal(closed.prepared, false); assert.ok(closed.saveFailure.includes('pending'));
    assert.equal(s.recovery.readSaved(), 0); assert.equal(s.recovery.diagnostics().kind, 5); assert.equal(s.recovery.diagnostics().failure, 'recoveryDisposed');
});
