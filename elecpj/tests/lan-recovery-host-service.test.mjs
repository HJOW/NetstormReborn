// 메인 복구 서비스의 제한 IPC·실제 Native 파일·늦은 완료와 잠금 반납을 창 없이 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { LanRecoveryHostService, makeLanRecoveryHandler } from '../src/host/lan-recovery-service.js';
import { readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { makeSavedStateFileWriteHooks } from '../src/network/saved-state-file-writer.js';
import { observeSavedStateWrite } from '../../webpj/www/core/raw-saved-state-write.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
// 기존 보호 FILE을 직접 사용하고 임의 메모리 파일의 성공값으로 대체하지 않는다.
const require = createRequire(import.meta.url), { SavedStateFile } = require('../main/saved-state-file.js'), { ErrorLog } = require('../main/error-log.js');

// 시험이 만든 절대 임시 루트만 정리한다. 원본·실제 사용자 홈은 접근하지 않는다.
function scene(t, Service = LanRecoveryHostService, options = {}) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-recovery-host-')), file = new SavedStateFile(root), service = new Service(file, options);
    const handler = makeLanRecoveryHandler({ service, isTrustedSender: event => event.trusted === true });
    const send = request => { const event = { trusted: true }; handler(event, structuredClone(request)); if (!event.returnValue.ok) throw new Error(event.returnValue.error); return structuredClone(event.returnValue.value); };
    t.after(() => { service.dispose(); file.dispose(); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, file, service, handler, send, native: file.path() };
}
// 원문 writer의 Native 고정8행과 정상 헤더를 만든다.
function image() {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer); view.setUint32(0, 0xa004e, true); view.setUint32(260, 1, true);
    bytes.set(new TextEncoder().encode(' test'), 4);
    for (let owner = 1; owner < 9; owner++) view.setUint32(272 + (owner - 1) * 86, owner, true); // 각 Player 행은 자기 owner를 보관한다.
    return bytes;
}
// 실제 writer의 관찰·guard만 IPC로 보내고 Native FILE은 기존 고정 장치가 다룬다.
function writer(s, client = s.send({ op: 'create' })) {
    const session = s.send({ op: 'newSession', client }), writer = s.send({ op: 'newWriter', client, session }), target = { client, session, writer };
    const hooks = makeSavedStateFileWriteHooks(new RawFileName(), s.file, () => new TextEncoder().encode('test\0'), {
        observer: report => s.send({ op: 'observe', ...target, report }), guard: () => s.send({ op: 'guard', ...target }),
    });
    return { ...target, hooks };
}
// 실제 원문 관찰 부모와256BYTE 이하의 파일 요청으로 정상 완료를 만든다.
function save(hooks) {
    observeSavedStateWrite(hooks, () => {
        hooks.open(2, 1); const bytes = image();
        for (let offset = 0; offset < bytes.length; offset += 256) hooks.write(bytes.subarray(offset, offset + 256), -1); // 고정 FILE 장치의 순차 요청 상한을 지킨다.
        hooks.close();
    });
}

test('메인 IPC의 Ordinary 저장·이미지 읽기·반납 뒤 삭제가 실제 거래와 같다', t => {
    const s = scene(t), w = writer(s);
    assert.equal(fs.existsSync(path.join(s.root, 'Saves')), false);
    save(w.hooks);
    assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Ordinary');
    const read = s.send({ op: 'read', client: w.client }); assert.equal(read.kind, 'Ordinary'); assert.deepEqual(read.image, image()); assert.equal(read.capsule, null);
    s.send({ op: 'retire', client: w.client, session: w.session });
    assert.equal(s.send({ op: 'delete', client: w.client }), 0);
    save(w.hooks); assert.equal(fs.existsSync(s.native), false); assert.equal(fs.existsSync(s.native + '.lan'), false);
});

test('다른 출처·추가 인수·경로·다른 Session writer·오래된 Client를 거절한다', t => {
    const s = scene(t), w = writer(s), other = s.send({ op: 'newSession', client: w.client });
    const event = { trusted: false }; s.handler(event, { op: 'create' }); assert.equal(event.returnValue.ok, false);
    const extra = { trusted: true }; s.handler(extra, { op: 'create' }, 1); assert.equal(extra.returnValue.ok, false);
    assert.throws(() => s.send({ op: 'create', path: s.native }), /필드/);
    assert.throws(() => s.send({ op: 'guard', client: w.client, session: other, writer: w.writer }), /다른 복구 writer/);
    s.send({ op: 'create' }); assert.throws(() => s.send({ op: 'newSession', client: w.client }), /반납/);
    assert.equal(fs.existsSync(s.native), false);
});

test('잘못된 관찰 완료는 pending을 보존하고 자기 잠금을 반납한다', t => {
    const s = scene(t), w = writer(s);
    w.hooks.observationBegin(); w.hooks.open(2, 1); w.hooks.write(image().subarray(0, 256), -1); w.hooks.close();
    assert.equal(fs.existsSync(s.native + '.lan.lock'), true);
    assert.throws(() => s.send({ op: 'observe', client: w.client, session: w.session, writer: w.writer, report: { finished: true } }), /필드/);
    assert.equal(fs.existsSync(s.native + '.lan.lock'), false);
    assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Blocked');
    w.hooks.observationEnd(true); assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Blocked');
});

test('미완료 FILE을 가진 메인 Client 반납은 디스크 잠금을 풀고 늦은 완료를 차단한다', t => {
    const s = scene(t), w = writer(s);
    w.hooks.observationBegin(); w.hooks.open(2, 1); w.hooks.write(image().subarray(0, 256), -1);
    assert.equal(fs.existsSync(s.native + '.lan.lock'), true);
    s.service.dispose(); assert.equal(fs.existsSync(s.native + '.lan.lock'), false);
    assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Blocked');
    w.hooks.observationEnd(true); assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Blocked');
    const next = writer(s); save(next.hooks); assert.equal(readLanRecoveryCheckpoint(s.native).kind, 'Ordinary');
});

test('빌드된 CommonJS 메인 서비스도 실제 FILE을 Ordinary 기록과 함께 게시한다', t => {
    const { LanRecoveryHostService: BuiltService } = createRequire(import.meta.url)('../app/dist/recovery-host.cjs');
    const s = scene(t, BuiltService), w = writer(s); save(w.hooks);
    const read = s.send({ op: 'read', client: w.client }); assert.equal(read.kind, 'Ordinary'); assert.deepEqual(read.image, image());
    s.send({ op: 'retire', client: w.client, session: w.session }); assert.equal(s.send({ op: 'delete', client: w.client }), 0);
});

// 실제 메인 복구 서비스의 차단 읽기와 부분 Native 저장이 각각 사용자 오류 로그에 남는다.
test('복구 거절과 저장 실패는 실제 오류 로그에 사유를 남긴다', t => {
    const { LanRecoveryHostService: BuiltService } = require('../app/dist/recovery-host.cjs');
    for (const Service of [LanRecoveryHostService, BuiltService]) { // 원본 모듈과 실제 메인 번들 모두 같은 파일 장치를 사용한다.
        let readLog; // 임시 사용자 루트 생성 뒤 같은 실제 ErrorLog를 연결한다.
        const blocked = scene(t, Service, { onFailure: (scope, message) => readLog.record('error', scope, message) });
        readLog = new ErrorLog({ root: blocked.root });
        const client = blocked.send({ op: 'create' }); fs.mkdirSync(path.dirname(blocked.native), { recursive: true }); fs.writeFileSync(blocked.native + '.lan', Buffer.of(1, 2, 3));
        const read = blocked.send({ op: 'read', client });
        assert.equal(read.kind, 'Blocked'); assert.ok(read.diagnostics.failure); assert.ok(readLog.currentFile);
        const readText = fs.readFileSync(readLog.currentFile, 'utf8'); assert.match(readText, /MOD recovery/); assert.ok(readText.includes(read.diagnostics.failure));
        assert.equal(blocked.send({ op: 'failure', client }), read.diagnostics.failure); assert.equal(blocked.send({ op: 'failure', client }), undefined); // 기존 한 번 안내 계약이다.

        let writeLog; // 다른 임시 저장소에서 실제 불완전 Native 쓰기를 발생시킨다.
        const incomplete = scene(t, Service, { onFailure: (scope, message) => writeLog.record('error', scope, message) });
        writeLog = new ErrorLog({ root: incomplete.root }); const w = writer(incomplete);
        w.hooks.observationBegin(); w.hooks.open(2, 1); w.hooks.write(image().subarray(0, 256), -1); w.hooks.close(); w.hooks.observationEnd(true);
        const diagnostics = incomplete.send({ op: 'diagnostics', client: w.client }); assert.ok(diagnostics.saveFailure); assert.ok(writeLog.currentFile);
        const writeText = fs.readFileSync(writeLog.currentFile, 'utf8'); assert.match(writeText, /LAN recovery/); assert.ok(writeText.includes(diagnostics.saveFailure));
        assert.equal(readLanRecoveryCheckpoint(incomplete.native).kind, 'Blocked'); // 로그 기록이 pending 보호를 바꾸지 않는다.
    }
});

// 로그 장치의 예외가 실제 복구 거절과 일회성 안내를 가리지 않는다.
test('복구 오류 로그 장치가 실패해도 실제 차단 결과를 보존한다', t => {
    const s = scene(t, LanRecoveryHostService, { onFailure: () => { throw new Error('로그 장치 오류'); } }), client = s.send({ op: 'create' });
    fs.mkdirSync(path.dirname(s.native), { recursive: true }); fs.writeFileSync(s.native + '.lan', Buffer.of(1, 2, 3));
    const result = s.send({ op: 'read', client }); assert.equal(result.kind, 'Blocked'); assert.ok(result.diagnostics.failure);
    assert.equal(s.send({ op: 'failure', client }), result.diagnostics.failure); assert.equal(s.send({ op: 'failure', client }), undefined);
    const partial = scene(t, LanRecoveryHostService, { onFailure: () => { throw new Error('로그 장치 오류'); } }), w = writer(partial);
    w.hooks.observationBegin(); w.hooks.open(2, 1); w.hooks.write(image().subarray(0, 256), -1); w.hooks.close(); w.hooks.observationEnd(true);
    assert.ok(partial.send({ op: 'diagnostics', client: w.client }).saveFailure); assert.equal(readLanRecoveryCheckpoint(partial.native).kind, 'Blocked');
});

// 정상 Native 거래의 오류 지우기는 오류 로그나 파일을 만들지 않는다.
test('정상 복구 저장은 오류 기록을 만들지 않는다', t => {
    const events = [], s = scene(t, LanRecoveryHostService, { onFailure: (scope, message) => events.push([scope, message]) }), w = writer(s);
    save(w.hooks); assert.deepEqual(events, []); assert.equal(s.send({ op: 'diagnostics', client: w.client }).saveFailure, '');
});
