// sandbox preload의 제한 복구 통로가 실제 메인 서비스와 값만 교환하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { LanRecoveryHostService, makeLanRecoveryHandler } from '../src/host/lan-recovery-service.js';
import { RemoteLanRecovery } from '../src/network/remote-lan-recovery.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { observeSavedStateWrite } from '../../webpj/www/core/raw-saved-state-write.js';
import { readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
// 고정 사용자 Native FILE만 메인이 보유한다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

// 시험 전용 홈과 실제 preload 코드를 준비한다. 다른 사용자 데이터는 읽거나 삭제하지 않는다.
function scene(t) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-recovery-preload-')), file = new SavedStateFile(root), service = new LanRecoveryHostService(file), calls = [];
    let host, writable = true;
    const handler = makeLanRecoveryHandler({ service, isTrustedSender: () => true, canRequest: op => writable || op === 'dispose' });
    const ipcRenderer = { on: () => {}, sendSync: (channel, value) => { calls.push(channel); assert.equal(channel, 'netstorm:lan-recovery'); const event = {}; handler(event, structuredClone(value)); return structuredClone(event.returnValue); } };
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (name, value) => { host = value; } } }), window: {}, console });
    t.after(() => { service.dispose(); file.dispose(); fs.rmSync(root, { recursive: true, force: true }); });
    return { host, file, service, calls, block: () => { writable = false; service.dispose(); } };
}
// 정상 헤더·고정8행의 Native 이미지다. 게임 World 검사는 별도 제품 집중 검사에 있다.
function image() {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer); view.setUint32(0, 0xa004e, true); view.setUint32(260, 1, true);
    for (let owner = 1; owner < 9; owner++) view.setUint32(272 + (owner - 1) * 86, owner, true); // 원문 owner 행 순서를 지킨다.
    return bytes;
}

test('실제 preload와 renderer 대리는 메인 Native/기록 파일을 게시하고 검증 사본만 읽는다', t => {
    const s = scene(t), images = [], recovery = new RemoteLanRecovery(s.host.lanRecovery, { read: () => assert.fail('Ordinary를 Legacy로 읽음'), readImage: bytes => { images.push(bytes); return 7; } });
    assert.equal(Object.isFrozen(s.host.lanRecovery), true); assert.deepEqual(Object.keys(s.host.lanRecovery), ['request']);
    const lease = recovery.newSession(), hooks = lease.hooks({ fileNames: new RawFileName(), device: s.file, currentFort: () => Uint8Array.of(0) }).hooks;
    observeSavedStateWrite(hooks, () => { hooks.open(2, 1); const bytes = image(); for (let offset = 0; offset < bytes.length; offset += 256) hooks.write(bytes.subarray(offset, offset + 256), -1); hooks.close(); }); // 작은 순차 FILE 요청과 관찰 완료를 사용한다.
    assert.equal(recovery.readSaved(), 7); assert.deepEqual(images, [image()]); assert.equal(recovery.kind, 'Ordinary');
    const broken = fs.readFileSync(s.file.path()); broken[260] = 8; fs.writeFileSync(s.file.path(), broken);
    assert.equal(recovery.readSaved(), 0); assert.equal(recovery.rejected(), true); assert.equal(images.length, 1);
    assert.equal(typeof recovery.takeFailure(), 'string'); assert.equal(recovery.takeFailure(), undefined);
    lease.retire(); assert.equal(recovery.deleteCheckpoint(), 0); assert.equal(readLanRecoveryCheckpoint(s.file.path()).kind, 'Absent');
    recovery.dispose(); recovery.dispose(); assert.equal(recovery.diagnostics().disposed, true);
    assert.ok(s.calls.every(channel => channel === 'netstorm:lan-recovery'));
});

test('preload는 임의 경로/연산을 전달해도 메인에서 거부하며 초기화 뒤 새 게시를 차단한다', t => {
    const s = scene(t), recovery = new RemoteLanRecovery(s.host.lanRecovery, { read: () => 0, readImage: () => 0 });
    assert.throws(() => s.host.lanRecovery.request({ op: 'create', path: 'other' }), /필드/);
    assert.throws(() => s.host.lanRecovery.request({ op: 'openOtherFile' }), /연산/);
    s.block(); assert.throws(() => recovery.newSession(), /초기화/); assert.doesNotThrow(() => recovery.dispose());
    assert.equal(fs.existsSync(s.file.path()), false);
});
