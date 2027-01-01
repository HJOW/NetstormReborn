// 실제 사용자 파일/메인 IPC/preload/Native reader의 부분 읽기와 같은 fd 수명을 검사한다. Electron 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { readSavedState } from '../../webpj/www/editor/saved-state-read.js';
import { makeSavedStateFileReadHooks } from '../../webpj/www/editor/saved-state-file-reader.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { savedStateReadScene, savedStateImage } from './saved-state-read-support.mjs';
import { deleteClientSavedState } from '../../webpj/www/editor/client-saved-state-delete.js';

// 메인 전용 고정 파일 장치를 Node 시험에서 빌린다.
const { SavedStateFile, makeSavedStateFileHandler } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 시험이 생성한 전용 절대 루트만 반납한다.
function scene(t, options = {}) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-saved-state-file-')), user = path.join(root, '한글 사용자'), file = path.join(user, 'Saves', '!state.dat'), device = new SavedStateFile(user, options);
    t.after(() => { device.dispose(); assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-saved-state-file-')); fs.rmSync(root, { recursive: true }); }); return { root, user, file, device };
}
// 실제 main handler를 통과하는 제한된 preload와 같은 API다. 경로나 OS fd를 요청에 넣지 않는다.
function bridge(file) {
    const handler = makeSavedStateFileHandler({ file, isTrustedSender: (event) => event.trusted });
    const request = (op, fields = {}) => { const event = { trusted: true }; handler(event, { op, ...fields }); if (!event.returnValue.ok) throw new Error(event.returnValue.error); return event.returnValue.value; };
    return { path: () => request('path'), exists: () => request('exists'), remove: () => request('remove'), open: () => request('open'), read: (token, length) => request('read', { token, length }), close: (token) => request('close', { token }) };
}

test('고정 파일 삭제는 같은 원문 이름 고리 한 칸과 실제 IPC를 사용하며 다른 사용자 파일을 보존한다', (t) => {
    const s = scene(t), names = new RawFileName(), api = bridge(s.device);
    assert.equal(deleteClientSavedState(names, api), -1); assert.equal(names.index, 1); assert.equal(fs.existsSync(s.user), false);
    fs.mkdirSync(path.dirname(s.file), { recursive: true }); fs.writeFileSync(s.file, savedStateImage()); const options = path.join(path.dirname(s.file), 'options.cfg'); fs.writeFileSync(options, '보존');
    assert.equal(deleteClientSavedState(names, api), 0); assert.equal(names.index, 2); assert.equal(fs.existsSync(s.file), false); assert.equal(fs.readFileSync(options, 'utf8'), '보존');
    assert.equal(deleteClientSavedState(names, api), -1); assert.equal(names.index, 3);
    const before = names.index; assert.throws(() => deleteClientSavedState(names, { path: () => { throw new Error('실제 경로 실패'); }, remove: () => assert.fail('경로 뒤 삭제') }), /실제 경로 실패/); assert.equal(names.index, before + 1);
    if (process.platform === 'win32') { // 실제 Windows readonly 속성을 해제하지 않고 DeleteFile 실패를 유지한다.
        fs.writeFileSync(s.file, 'readonly 보존'); fs.chmodSync(s.file, 0o444);
        try { assert.equal(s.device.remove(), -1); assert.equal(fs.readFileSync(s.file, 'utf8'), 'readonly 보존'); }
        finally { if (fs.existsSync(s.file)) fs.chmodSync(s.file, 0o600); }
    }
});

test('삭제의 디렉터리/OS 실패는 원문 -1이며 링크는 거부하고 읽기 대여/파일 속성을 임의 변경하지 않는다', (t) => {
    let calls = 0; const s = scene(t, { io: { ...fs, unlinkSync: () => { calls++; throw Object.assign(new Error('삭제 거부'), { code: 'EACCES' }); } } });
    fs.mkdirSync(s.file, { recursive: true }); assert.equal(s.device.remove(), -1); assert.equal(calls, 0); fs.rmdirSync(s.file); fs.writeFileSync(s.file, '원래 내용');
    const token = s.device.open(); assert.equal(s.device.remove(), -1); assert.equal(calls, 1); assert.deepEqual(s.device.read(token, 32), Uint8Array.from(Buffer.from('원래 내용'))); s.device.close(token);
    fs.unlinkSync(s.file); fs.rmdirSync(path.dirname(s.file)); const redirected = path.join(s.root, '다른 Saves'); fs.mkdirSync(redirected); fs.writeFileSync(path.join(redirected, '!state.dat'), '보호'); fs.symlinkSync(redirected, path.dirname(s.file), process.platform === 'win32' ? 'junction' : 'dir');
    assert.throws(() => s.device.remove(), /디렉터리 종류/); assert.equal(calls, 1); assert.equal(fs.readFileSync(path.join(redirected, '!state.dat'), 'utf8'), '보호');
});

test('실제 한글 사용자 파일과 짧은 종료 꼬리를 Native reader에 같은 파일명 고리/fd로 공급한다', (t) => {
    const s = scene(t); fs.mkdirSync(path.dirname(s.file), { recursive: true }); const names = new RawFileName();
    for (const length of [976, 972]) { // 종료 DWORD 부재는 Native reader가 먼저 쓴0을 사용한다.
        const bytes = savedStateImage(0, 2, 0, 0x80000000).subarray(0, length); fs.writeFileSync(s.file, bytes); const before = fs.statSync(s.file).mtimeMs, native = savedStateReadScene('1,0,2,0,2147483648,976,0,none'), start = names.index; let allocated = 0;
        const hooks = { ...native.hooks, ...makeSavedStateFileReadHooks(native.scratch, names, bridge(s.device), (scratch) => { assert.equal(scratch, native.scratch); allocated++; }) };
        assert.equal(readSavedState(native.scratch, native.globals, hooks), -2147483648); assert.equal(native.pending(), Buffer.from('SavedBattle').toString('hex')); assert.equal(native.calls.metadata, 8); assert.equal(allocated, 1); assert.equal(names.index, (start + 2) % 10); const deviceName = names.currentBytes().subarray(0, names.currentBytes().indexOf(0)); assert.equal(Buffer.from(deviceName).toString('latin1'), process.platform === 'win32' ? path.parse(s.file).root.slice(0, 2) : ''); assert.equal(native.handle[0], 'O'.charCodeAt(0));
        assert.deepEqual(fs.readFileSync(s.file), Buffer.from(bytes)); assert.equal(fs.statSync(s.file).mtimeMs, before); const token = s.device.open(); s.device.close(token); assert.throws(() => s.device.read(token, 1), /현재 대여/u);
    }
});
test('부재는 파일/폴더/할당 입력을 만들지 않고 디렉터리·링크·다른 장치 실패를 miss로 숨기지 않는다', (t) => {
    const s = scene(t), scratch = new Uint8Array(392).fill(0xa5), names = new RawFileName(); let allocated = 0;
    const hooks = makeSavedStateFileReadHooks(scratch, names, bridge(s.device), () => { allocated++; }); assert.equal(readSavedState(scratch, {}, hooks), 0); assert.equal(allocated, 0); assert.equal(names.index, 1); assert.equal(fs.existsSync(s.user), false); assert.ok(scratch.every((byte) => byte === 0xa5));
    fs.mkdirSync(s.file, { recursive: true }); assert.equal(s.device.exists(), 1); assert.throws(() => s.device.open(), /일반 파일/u); fs.rmdirSync(s.file); fs.rmdirSync(path.dirname(s.file));
    const redirect = path.join(s.root, 'redirect'); fs.mkdirSync(redirect); fs.writeFileSync(path.join(redirect, '!state.dat'), '보존'); fs.symlinkSync(redirect, path.dirname(s.file), process.platform === 'win32' ? 'junction' : 'dir'); assert.throws(() => s.device.exists(), /디렉터리 종류/u); assert.equal(fs.readFileSync(path.join(redirect, '!state.dat'), 'utf8'), '보존');
});
test('현재 fd의 부분 읽기/세대와 Native 예외 반납을 보존하며 OS read 실패 뒤에도 한 번 닫는다', (t) => {
    let closes = 0, fail = false; const io = { ...fs, readSync: (...args) => { if (fail) throw new Error('실제 read 중단'); return fs.readSync(...args); }, closeSync: (descriptor) => { closes++; fs.closeSync(descriptor); } }, s = scene(t, { io }); fs.mkdirSync(path.dirname(s.file), { recursive: true }); fs.writeFileSync(s.file, Uint8Array.of(1, 2, 3));
    const first = s.device.open(); assert.throws(() => s.device.open(), /반납되지/u); assert.deepEqual(s.device.read(first, 2), Uint8Array.of(1, 2)); assert.deepEqual(s.device.read(first, 4), Uint8Array.of(3)); assert.deepEqual(s.device.read(first, 4), new Uint8Array()); assert.throws(() => s.device.read(first, 257), /폭/u); s.device.close(first); const second = s.device.open(); assert.notEqual(first, second); assert.throws(() => s.device.close(first), /현재 대여/u); s.device.close(second);
    const native = savedStateReadScene('1,0,2,0,1,976,0,none'); fail = true; assert.throws(() => readSavedState(native.scratch, native.globals, { ...native.hooks, ...makeSavedStateFileReadHooks(native.scratch, new RawFileName(), bridge(s.device)) }), /실제 read 중단/u); assert.equal(closes, 3); s.device.dispose(); assert.equal(closes, 3);
});
test('IPC 권한/다중 인수/임의 경로·연산/읽기 폭을 장치 접근 전에 거부하고 원래 예외를 기록한다', () => {
    let calls = 0, logged; const file = { path: () => { calls++; return '/fixed'; }, exists: () => { throw new Error('실제 장치 거부'); } }, handler = makeSavedStateFileHandler({ file, isTrustedSender: (event) => event.trusted, onError: (error) => { logged = error; } });
    const bad = [null, [], {}, { op: 'path', path: '/other' }, { op: 'remove', path: '/other' }, { op: 'read', token: 1 }, { op: 'write' }, Object.create({ op: 'path' })];
    for (const input of bad) { const event = { trusted: true }; handler(event, input); assert.equal(event.returnValue.ok, false); } // 요청 자체가 잘못되면 파일 장치를 호출하지 않는다.
    const untrusted = { trusted: false }; handler(untrusted, { get op() { return assert.fail('권한 전에 입력을 읽음'); } }); assert.equal(untrusted.returnValue.ok, false); const extra = { trusted: true }; handler(extra, { op: 'path' }, {}); assert.equal(extra.returnValue.ok, false); assert.equal(calls, 0);
    const event = { trusted: true }; handler(event, { op: 'path' }); assert.deepEqual(event.returnValue, { ok: true, value: '/fixed' }); handler(event, { op: 'exists' }); assert.equal(event.returnValue.ok, false); assert.equal(logged.message, '실제 장치 거부');
});
test('실제 preload의 고정 API는 Node/임의 채널 없이 같은 요청만 전송하고 실패를 전파한다', () => {
    let host, ok = true; const requests = [], ipcRenderer = { sendSync: (channel, request) => { requests.push([channel, request]); return ok ? { ok: true, value: 7 } : { ok: false, error: '파일 실패' }; } };
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (name, value) => { assert.equal(name, 'netstormHost'); host = value; } } }), console });
    assert.equal(Object.isFrozen(host.savedState), true); assert.equal(host.savedState.path(), 7); host.savedState.exists(); host.savedState.open(); host.savedState.read(7, 4); host.savedState.close(7); assert.equal(host.savedState.remove(), 7); assert.equal(requests.length, 6); assert.ok(requests.every(([channel]) => channel === 'netstorm:saved-state')); assert.deepEqual(JSON.parse(JSON.stringify(requests.map((entry) => entry[1]))), [{ op: 'path' }, { op: 'exists' }, { op: 'open' }, { op: 'read', token: 7, length: 4 }, { op: 'close', token: 7 }, { op: 'remove' }]); ok = false; assert.throws(() => host.savedState.path(), /파일 실패/u); assert.equal(host.require, undefined);
});
