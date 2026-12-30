// 고정 사용자 기록 경로의 실제 파일 선택과 제한된 IPC를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import crypto from 'node:crypto';
import { createRequire } from 'node:module';
// CommonJS 모듈을 불러오기 위한 require 함수이다.
const require = createRequire(import.meta.url);
// 시험 대상인 건설 기록 파일 장치와 IPC 처리기이다.
const { BuildReplayFile, makeBuildReplayHandler, windowsTextBytes } = require('../main/build-replay-file.js');

// 새 임시 루트만 만들고 각 검사 종료에 해당 루트만 반납한다.
function scene(t) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-build-replay-'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-build-replay-')); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, directory: path.join(root, 'Captures', 'BuildRecords', 'd'), file: new BuildReplayFile(root) };
}

// 번호 공백 뒤 기록은 더 최신이더라도 고르지 않으며 빈 기록도 실제 파일이다.
test('건설 기록은 첫 빈 번호 앞 파일을 읽고 파일/폴더를 생성하지 않는다', t => {
    const { root, directory, file } = scene(t);
    assert.equal(file.loadLatest(), null); assert.deepEqual(fs.readdirSync(root), []);
    fs.mkdirSync(directory, { recursive: true }); fs.writeFileSync(path.join(directory, '1.rec'), 'later');
    assert.equal(file.loadLatest(), null); fs.writeFileSync(path.join(directory, '0.rec'), 'first\r\nnext\x1aignored');
    assert.equal(Buffer.from(file.loadLatest()).toString('latin1'), 'later'); // 0과 1이 연속이면 1을 고른다.
    fs.unlinkSync(path.join(directory, '1.rec')); fs.writeFileSync(path.join(directory, '2.rec'), 'gap');
    assert.equal(Buffer.from(file.loadLatest()).toString('latin1'), 'first\nnext');
    fs.unlinkSync(path.join(directory, '2.rec')); fs.writeFileSync(path.join(directory, '1.rec'), ''); assert.deepEqual([...file.loadLatest()], []);
});

// 종류 오류와 I/O 오류를 부재나 빈 기록으로 위장하지 않는다.
test('건설 기록의 고정 부모·선택 파일 종류와 I/O 오류를 구분한다', t => {
    const { root, directory, file } = scene(t); fs.mkdirSync(directory, { recursive: true });
    fs.mkdirSync(path.join(directory, '0.rec')); assert.throws(() => file.loadLatest(), /파일 열기 실패/);
    const forbidden = new BuildReplayFile(root, { io: { lstatSync: () => { const error = new Error('읽기 거부'); error.code = 'EACCES'; throw error; } } });
    assert.throws(() => forbidden.loadLatest(), /읽기 거부/);
    const linked = new BuildReplayFile(root, { io: { lstatSync: () => ({ isDirectory: () => true, isSymbolicLink: () => true }) } });
    assert.throws(() => linked.loadLatest(), /디렉터리 종류/);
});

// 바이너리 중 CRLF만 바꾸고 단독 CR·첫 Ctrl-Z 이전의 다른 바이트는 유지한다.
test('건설 기록 텍스트 변환은 실제 C++ FILE의 CRLF와 Ctrl-Z 경계를 따른다', () => {
    const fixture = JSON.parse(fs.readFileSync(new URL('./fixtures/build-replay-text-cpp-20261214.json', import.meta.url), 'utf8'));
    const source = fs.readFileSync(new URL('../../' + fixture.source, import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
    assert.equal(crypto.createHash('sha256').update(source, 'utf8').digest('hex'), fixture.source_sha256);
    // 각 입력의 전체 반환 바이트를 Windows CRT가 실제 소비한 값과 비교한다.
    for (const row of fixture.cases) assert.deepEqual([...windowsTextBytes(Uint8Array.from(row.input))], row.output, row.name);
});

// IPC는 인수·호출자를 먼저 검사하고 신뢰된 호출에만 고정 읽기를 실행한다.
test('건설 기록 IPC는 신뢰된 최상위 문서의 인수 없는 읽기만 허용한다', () => {
    let calls = 0, trusted = true; const handler = makeBuildReplayHandler({ isTrustedSender: () => trusted, getFile: () => ({ loadLatest: () => { calls += 1; return Uint8Array.of(1, 2); } }) });
    const event = {}; handler(event, 'path'); assert.equal(event.returnValue.ok, false); assert.equal(calls, 0);
    trusted = false; handler(event); assert.equal(event.returnValue.ok, false); assert.equal(calls, 0);
    trusted = true; handler(event); assert.equal(event.returnValue.ok, true); assert.deepEqual([...event.returnValue.value], [1, 2]); assert.equal(calls, 1);
});

// 실제 sandbox preload의 고정 통로와 읽기 요청·오류 응답을 검사한다.
test('건설 기록 preload는 고정된 통로와 읽기 응답 오류를 보존한다', () => {
    let host, fail = false; const calls = [];
    const handler = makeBuildReplayHandler({ isTrustedSender: () => true, getFile: () => ({ loadLatest: () => { if (fail) throw new Error('실제 읽기 실패'); return Uint8Array.of(7, 8); } }) });
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), {
        require: () => ({ contextBridge: { exposeInMainWorld: (_name, value) => { host = value; } }, ipcRenderer: { sendSync: (channel, ...args) => { calls.push([channel, args]); const event = {}; handler(event, ...args); return event.returnValue; } } }), console,
    });
    assert.equal(Object.isFrozen(host.buildReplay), true); assert.deepEqual(Object.keys(host.buildReplay), ['loadLatest', 'openLatest', 'release', 'startRecord', 'appendRecord', 'stopRecord']);
    assert.deepEqual([...host.buildReplay.loadLatest()], [7, 8]); assert.deepEqual(calls, [['netstorm:build-replay', []]]);
    fail = true; assert.throws(() => host.buildReplay.loadLatest(), /실제 읽기 실패/);
});

// 실제 OS descriptor는 대여 중에만 유효하고 틀린 대여 번호로 닫을 수 없다.
test('건설 기록은 대여 반납·문서 정리까지 실제 파일을 열어 둔다', t => {
    const { root, directory } = scene(t); fs.mkdirSync(directory, { recursive: true });
    fs.writeFileSync(path.join(directory, '0.rec'), 'gun\r\n');
    let descriptor; const file = new BuildReplayFile(root, { io: { ...fs, openSync: (...args) => { descriptor = fs.openSync(...args); return descriptor; } } });
    const lease = file.openLatest(); assert.equal(Buffer.from(lease.bytes).toString(), 'gun\n');
    assert.ok(fs.fstatSync(descriptor).isFile()); assert.throws(() => file.openLatest(), /대여 중/);
    assert.throws(() => file.release('wrong'), /번호 불일치/); assert.ok(fs.fstatSync(descriptor).isFile());
    assert.equal(file.release(lease.token), true); assert.throws(() => fs.fstatSync(descriptor), { code: 'EBADF' });
    assert.throws(() => file.release(lease.token), /번호 불일치/);
    file.openLatest(); assert.ok(fs.fstatSync(descriptor).isFile()); file.dispose(); file.dispose();
    assert.throws(() => fs.fstatSync(descriptor), { code: 'EBADF' });
});

// 열린 뒤 판독이 실패해도 OS 파일은 누수시키지 않고 원래 오류를 전달한다.
test('건설 기록 읽기 실패는 실제 파일을 닫고 다음 시도를 허용한다', t => {
    const { root, directory } = scene(t); fs.mkdirSync(directory, { recursive: true }); fs.writeFileSync(path.join(directory, '0.rec'), 'x');
    let descriptor, fail = true;
    const file = new BuildReplayFile(root, { io: { ...fs,
        openSync: (...args) => { descriptor = fs.openSync(...args); return descriptor; },
        readFileSync: (...args) => { if (fail) throw new Error('읽기 실패'); return fs.readFileSync(...args); },
    } });
    assert.throws(() => file.openLatest(), /읽기 실패/); assert.throws(() => fs.fstatSync(descriptor), { code: 'EBADF' });
    fail = false; const lease = file.openLatest(); assert.equal(Buffer.from(lease.bytes).toString(), 'x'); file.release(lease.token);
});

// 대여 통로도 인수 없는 기존 읽기와 같은 최상위 문서 승인 및 고정 연산만 허용한다.
test('건설 기록 IPC 대여는 경로·추가 인수·다른 호출자를 거부한다', t => {
    const { directory, file } = scene(t); fs.mkdirSync(directory, { recursive: true }); fs.writeFileSync(path.join(directory, '0.rec'), 'x');
    let trusted = true; const handler = makeBuildReplayHandler({ getFile: () => file, isTrustedSender: () => trusted }), event = {};
    handler(event, { op: 'openLatest', path: 'other' }); assert.equal(event.returnValue.ok, false);
    trusted = false; handler(event, { op: 'openLatest' }); assert.equal(event.returnValue.ok, false);
    trusted = true; handler(event, { op: 'openLatest' }); assert.equal(event.returnValue.ok, true);
    const { token, bytes } = event.returnValue.value; assert.deepEqual([...bytes], [120]);
    handler(event, { op: 'release', token, extra: 1 }); assert.equal(event.returnValue.ok, false);
    handler(event, { op: 'release', token: 'wrong' }); assert.equal(event.returnValue.ok, false);
    handler(event, { op: 'release', token }); assert.deepEqual(event.returnValue, { ok: true, value: true });
});
