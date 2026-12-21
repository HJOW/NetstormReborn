// 고정 HTML 파일의 실제 OS/IPC/UTF-8·실패 접두와 지역 FILE 반납을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { createHelpListWriter } from '../src/platform/help-list-file.js';

// 제품 main 장치와 같은 고정 파일 이름/상한이다.
const { HelpListFile, makeHelpListHandler, makeHelpListOpenHandler, HELP_LIST_NAME, MAX_WRITE_BYTES } = createRequire(import.meta.url)('../main/help-list-file.js');

// 임시 루트만 소유하며 삭제 전 실제 절대 부모와 고유 접두를 검사한다.
function scene(t, io = fs) {
    const parent = fs.realpathSync(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-piece-list-'));
    const file = new HelpListFile(root, { io });
    t.after(() => { file.dispose(); const actual = fs.realpathSync(root); assert.equal(path.dirname(actual), parent); assert.ok(path.basename(actual).startsWith('netstorm-piece-list-')); fs.rmSync(actual, { recursive: true, force: true }); });
    return { root, file, output: path.join(root, 'Cache', HELP_LIST_NAME) };
}

test('목록 파일: 지연 생성·UTF-8·명시 닫기·새 대여의 r+b 꼬리 보존', t => {
    const s = scene(t); assert.deepEqual(fs.readdirSync(s.root), []);
    let token = s.file.open(); const text = '<html>한글 日本語 é\n</html>'; s.file.write(token, new TextEncoder().encode(text)); s.file.close(token);
    const original = fs.readFileSync(s.output); assert.equal(original.toString('utf8'), text); assert.equal(s.file.existingPath(), s.output);
    token = s.file.open(); s.file.write(token, Uint8Array.of(65, 10)); s.file.close(token); s.file.dispose();
    assert.deepEqual(fs.readFileSync(s.output), Buffer.concat([Buffer.from('A\n'), original.subarray(2)]));
    assert.throws(() => s.file.write(token, Uint8Array.of(66)), /대여/u);
});

test('목록 파일: 중복/다른 토큰·과대 쓰기·미완료 파일 열기를 거부하고 dispose 뒤 재사용한다', t => {
    const s = scene(t); assert.throws(() => s.file.existingPath(), /완료/u); const token = s.file.open();
    assert.throws(() => s.file.open(), /중복/u); assert.throws(() => s.file.existingPath(), /완료/u);
    assert.throws(() => s.file.write('foreign', Uint8Array.of(1)), /대여/u); assert.throws(() => s.file.close('foreign'), /대여/u);
    assert.throws(() => s.file.write(token, new Uint8Array(MAX_WRITE_BYTES + 1)), /범위/u); assert.equal(fs.statSync(s.output).size, 0);
    s.file.dispose(); s.file.dispose(); const next = s.file.open(); assert.notEqual(next, token); s.file.close(next);
});

test('목록 파일: 실제 쓰기 예외 전 접두를 보존하고 반납/재시도가 가능하다', t => {
    let fail = false; const io = { ...fs, writeSync: (...args) => { if (fail) throw new Error('디스크 쓰기 실패'); return fs.writeSync(...args); } };
    const s = scene(t, io), token = s.file.open(); s.file.write(token, Buffer.from('<html>')); fail = true;
    assert.throws(() => s.file.write(token, Buffer.from('lost')), /디스크/u); s.file.dispose(); assert.equal(fs.readFileSync(s.output, 'utf8'), '<html>');
    fail = false; const next = s.file.open(); s.file.write(next, Buffer.from('OK')); s.file.close(next); assert.equal(fs.readFileSync(s.output, 'utf8'), 'OKtml>');
});

test('목록 파일: 원문 한 번의 짧은 쓰기는 재시도/롤백 없이 실제 접두만 남긴다', t => {
    let writes = 0; const io = { ...fs, writeSync: (fd, bytes) => { writes += 1; return fs.writeSync(fd, bytes.subarray(0, 2)); } };
    const s = scene(t, io), token = s.file.open(); s.file.write(token, Buffer.from('ABCDE')); s.file.close(token);
    assert.equal(writes, 1); assert.equal(fs.readFileSync(s.output, 'utf8'), 'AB');
});

test('목록 파일: 실패한 열기 뒤에도 지역 장치를 다시 사용할 수 있다', t => {
    let fail = true; const modes = [], io = { ...fs, openSync: (...args) => { modes.push(args[1]); if (fail) throw Object.assign(new Error('open denied'), { code: 'EACCES' }); return fs.openSync(...args); } };
    const s = scene(t, io); assert.throws(() => s.file.open(), /denied/u); assert.deepEqual(modes, ['r+', 'w+']);
    fail = false; const token = s.file.open(); s.file.close(token); assert.equal(fs.statSync(s.output).size, 0);
});

test('목록 파일: Cache 링크·고정 파일 폴더/하드링크를 따라 쓰지 않는다', t => {
    const s = scene(t), outside = path.join(s.root, 'Other'); fs.mkdirSync(outside); fs.symlinkSync(outside, path.join(s.root, 'Cache'), 'junction');
    assert.throws(() => s.file.open(), /디렉터리/u); assert.deepEqual(fs.readdirSync(outside), []); fs.unlinkSync(path.join(s.root, 'Cache')); fs.mkdirSync(path.join(s.root, 'Cache'));
    fs.mkdirSync(s.output); assert.throws(() => s.file.open(), /종류/u); fs.rmdirSync(s.output);
    const protectedFile = path.join(outside, 'keep.html'); fs.writeFileSync(protectedFile, 'KEEP'); fs.linkSync(protectedFile, s.output);
    assert.throws(() => s.file.open(), /종류/u); assert.equal(fs.readFileSync(protectedFile, 'utf8'), 'KEEP');
});

test('목록 IPC: 신뢰/종료 관문·필드·인수와 실제 OS 오류를 검증한다', t => {
    const s = scene(t), event = {}, errors = [];
    makeHelpListHandler({ file: s.file, isTrustedSender: () => false })(event, { get op() { return assert.fail('권한보다 먼저 요청 읽기'); } }); assert.equal(event.returnValue.ok, false);
    const handler = makeHelpListHandler({ file: s.file, isTrustedSender: () => true, onError: error => errors.push(error.message) });
    for (const args of [[], [{ op: 'open', path: '/other' }], [{ op: 'write' }], [{ op: 'open' }, {}], [[1]]]) { handler(event, ...args); assert.equal(event.returnValue.ok, false); } // 경로/추가 인수/불완전 대여는 FILE을 만들지 않는다.
    handler(event, { op: 'open' }); assert.equal(event.returnValue.ok, true); const token = event.returnValue.value;
    handler(event, { op: 'write', token, bytes: 'text' }); assert.equal(event.returnValue.ok, false);
    handler(event, { op: 'write', token, bytes: Uint8Array.of(65) }); assert.equal(event.returnValue.ok, true);
    const stopped = makeHelpListHandler({ file: s.file, isTrustedSender: () => true, canRequest: op => op === 'close' }); stopped(event, { op: 'write', token, bytes: Uint8Array.of(66) }); assert.equal(event.returnValue.ok, false);
    stopped(event, { op: 'close', token }); assert.equal(event.returnValue.ok, true); assert.equal(fs.readFileSync(s.output, 'utf8'), 'A'); assert.ok(errors.length >= 6);
});

test('목록 열기 IPC: 인수 없는 완료 파일만 선택하고 실제 뷰어 오류를 전달한다', async t => {
    const s = scene(t), calls = []; const open = makeHelpListOpenHandler({ file: s.file, isTrustedSender: () => true, openPath: async file => { calls.push(file); return ''; } });
    assert.equal((await open({}, '/other')).ok, false); assert.equal((await open({})).ok, false); const token = s.file.open(); s.file.write(token, Buffer.from('<html></html>')); s.file.close(token);
    assert.equal((await open({})).ok, true); assert.deepEqual(calls, [s.output]);
    const failed = makeHelpListOpenHandler({ file: s.file, isTrustedSender: () => true, openPath: async () => '뷰어 실행 실패' }); assert.match((await failed({})).error, /뷰어/u);
});

test('목록 preload·지역 writer: 같은 실제 파일 왕복과 분할 UTF-8·중복 소멸을 확인한다', t => {
    const s = scene(t), calls = []; let host;
    const handler = makeHelpListHandler({ file: s.file, isTrustedSender: () => true });
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ contextBridge: { exposeInMainWorld: (_name, value) => { host = value; } }, ipcRenderer: { sendSync: (channel, request) => { assert.equal(channel, 'netstorm:help-list'); calls.push(request.op); const event = {}; handler(event, structuredClone(request)); return structuredClone(event.returnValue); } } }), console });
    assert.ok(Object.isFrozen(host.pieceList)); const writer = createHelpListWriter(host), text = '한글'.repeat(20000); assert.deepEqual(calls, []);
    writer.open(); writer.write(text); writer.close(); writer.dispose(); writer.dispose(); assert.equal(fs.readFileSync(s.output, 'utf8'), text); assert.deepEqual(calls, ['open', 'write', 'write', 'close']);
    assert.throws(() => writer.write('x'), /열려/u); assert.throws(() => writer.open(), /수명/u);
});
