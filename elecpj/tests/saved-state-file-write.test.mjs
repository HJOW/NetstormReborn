// 실제 한글 사용자 파일·엄격한 main/preload·같은 Session writer의 전체/부분 파일을 검사한다. 창/게임 루프는 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { gunzipSync } from 'node:zlib';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { makeSavedStateFileWriteHooks } from '../src/network/saved-state-file-writer.js';
import { generalReconnectWriteScene } from './general-battle-reconnect-write-support.mjs';
import { GeneralBattleSessionLoginFront } from '../src/network/general-battle-session-login-front.js';
import { savedStateReadScene } from './saved-state-read-support.mjs';
import { makeSavedStateFileReadHooks } from '../../webpj/www/editor/saved-state-file-reader.js';
import { readSavedState } from '../../webpj/www/editor/saved-state-read.js';
// 관측 원문에서 기록한 실제 CPP 정상 파일과 같은 전체 Client 입력이다. 기대 파일을 JS writer로 만들지 않는다.
const rows = gunzipSync(fs.readFileSync(new URL('./fixtures/general-battle-reconnect-write-cpp-20261206.jsonl.gz', import.meta.url))).toString('utf8').trimEnd().split('\n').map(line => JSON.parse(line)), expected = Buffer.from(rows[0].result.file, 'hex');
// 메인 전용 장치를 직접 노출하지 않고 실제 handler/preload를 시험에 연결한다.
const { SavedStateFile, makeSavedStateFileHandler } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 이 시험이 만든 절대 임시 경로만 반납한다. 기존 사용자/원본 파일은 사용하지 않는다.
function scene(t, io = fs) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-saved-writer-')), user = path.join(root, '한글 사용자'), file = path.join(user, 'Saves', '!state.dat'), device = new SavedStateFile(user, { io });
    t.after(() => { device.dispose(); assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-saved-writer-')); fs.rmSync(root, { recursive: true }); });
    const handler = makeSavedStateFileHandler({ file: device, isTrustedSender: event => event.trusted }); let host;
    const ipcRenderer = { sendSync: (channel, request) => { assert.equal(channel, 'netstorm:saved-state'); const event = { trusted: true }; handler(event, structuredClone(request)); return event.returnValue; } }; // 실제 Electron 구조 복사처럼 main realm의 요청 사본만 전달한다.
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (name, value) => { assert.equal(name, 'netstormHost'); host = value; } } }), console });
    return { root, user, file, device, api: host.savedState, handler };
}
// 실제 CPP 입력의 같은 Session/현재 전역을 사용하고 File 장치만 실제 고정 디스크로 연결한다.
function native(t, files, row = rows[0], api = files.api) {
    const s = generalReconnectWriteScene(row.input, row.id), names = new RawFileName(), hooks = makeSavedStateFileWriteHooks(names, api, s.hooks.currentFort); Object.assign(s.hooks, hooks); t.after(() => s.dispose());
    return { ...s, names, fileHooks: hooks };
}
// 파일 장치 자체의 카운터를 제외한 모든 현재 Client/Session 물리는 CPP 관측과 그대로 대조한다.
function assertGlobals(s, row = rows[0]) {
    const wanted = { ...row.result }, actual = { ...s.snapshot() }; delete wanted.file; delete wanted.writes; delete actual.file; delete actual.writes; assert.deepEqual(actual, wanted);
}

test('실제 preload/main과 같은 Session은 CPP의65요청/976BYTE·전체 전역을 한글 사용자 파일에 쓴다', t => {
    const calls = [], io = { ...fs, openSync: (name, mode) => { calls.push(['open', name, mode]); return fs.openSync(name, mode); }, writeSync: (...args) => { calls.push(['write', args[3]]); return fs.writeSync(...args); } }, files = scene(t, io), s = native(t, files);
    assert.equal(fs.existsSync(files.user), false); assert.equal(s.names.index, 0); assert.equal(Object.isFrozen(files.api), true); s.run();
    assert.deepEqual(fs.readFileSync(files.file), expected); assert.equal(calls.filter(call => call[0] === 'write').length, 65); assert.deepEqual(calls[0], ['open', files.file, 'w+']); assert.equal(s.names.index, 2); assertGlobals(s);
    const reader = savedStateReadScene('1,0,2,0,1,976,0,none'); readSavedState(reader.scratch, reader.globals, { ...reader.hooks, ...makeSavedStateFileReadHooks(reader.scratch, s.names, files.api, () => {}) }); // 전체976BYTE 입력이 모든 read target을 제공하므로 새 미정 할당 입력을 만들지 않는다.
    const fort = expected.subarray(4, 260); assert.equal(reader.pending(), fort.subarray(0, fort.indexOf(0)).toString('hex')); assert.equal(reader.calls.metadata, 8); assert.equal(s.names.index, 4); assert.deepEqual(fs.readFileSync(files.file), expected);
    const token = files.api.open(); assert.deepEqual(files.api.read(token, 4), Uint8Array.of(0x4e, 0, 0x0a, 0)); files.api.close(token); assert.equal(files.api.remove(), 0); assert.equal(fs.existsSync(files.file), false);
});

test('실제 General Front의 완료 저장은 같은 File 장치를 사용하고 반납 뒤 파일을 다시 열지 않는다', t => {
    const files = scene(t), s = native(t, files), dispatch = s.effects.transport.dispatch, lease = dispatch.registrations.bindSession(s.session); let front;
    try {
        const transport = { ...s.effects.transport, detachSession: () => lease.detach(), callbacksActive: () => dispatch.registrations.connectionCallbackActive() };
        front = new GeneralBattleSessionLoginFront(s.owner, { ...s.effects, transport, reconnectFile: s.hooks }, s.session, s.request); const save = front.timer.hooks.saveReconnect; save(); assert.deepEqual(fs.readFileSync(files.file), expected); assertGlobals(s);
        front.dispose(); assert.throws(save, /반납한 일반 Login/u); assert.deepEqual(fs.readFileSync(files.file), expected); assert.equal(s.names.index, 2);
    } finally { front?.dispose(); lease.detach(); }
});

test('post/미known 조기 반환은 실제 파일·폴더·이름 고리를 만들거나 기존 파일을 절삭하지 않는다', t => {
    const files = scene(t);
    for (const row of [rows[1], rows[2]]) { const s = native(t, files, row); s.run(); assert.equal(s.names.index, 0); assert.equal(fs.existsSync(files.user), false); assertGlobals(s, row); } // 두 원문 관문은 파일 장치 선택 전이다.
    fs.mkdirSync(path.dirname(files.file), { recursive: true }); fs.writeFileSync(files.file, '이전 저장'); const s = native(t, files, rows[1]); s.run(); assert.equal(fs.readFileSync(files.file, 'utf8'), '이전 저장');
});

test('w+b는 이전 큰 파일만 절삭하고 이웃 options/파일을 보존하며 입력 BYTE 뷰 밖은 쓰지 않는다', t => {
    const files = scene(t); fs.mkdirSync(path.dirname(files.file), { recursive: true }); fs.writeFileSync(files.file, Buffer.alloc(3000, 0xcc)); const other = path.join(path.dirname(files.file), 'options.cfg'); fs.writeFileSync(other, '보존');
    const s = native(t, files); s.run(); assert.deepEqual(fs.readFileSync(files.file), expected); assert.equal(fs.readFileSync(other, 'utf8'), '보존');
    const token = files.api.openWrite(), guarded = Uint8Array.of(0xa5, 1, 2, 3, 0xa5); assert.equal(files.api.write(token, guarded.subarray(1, 4)), 3); assert.equal(files.api.close(token), 0); assert.deepEqual(fs.readFileSync(files.file), Buffer.from([1, 2, 3])); assert.deepEqual(guarded, Uint8Array.of(0xa5, 1, 2, 3, 0xa5));
});

test('실제 두 번째 짧은 쓰기는975BYTE를 남기고 재시도 없이65회 끝까지 진행한다', t => {
    let writes = 0; const files = scene(t, { ...fs, writeSync: (fd, bytes, at, length, position) => fs.writeSync(fd, bytes, at, ++writes === 2 ? length - 1 : length, position) }), s = native(t, files); s.run();
    assert.equal(writes, 65); assert.deepEqual(fs.readFileSync(files.file), Buffer.concat([expected.subarray(0, 259), expected.subarray(260)])); assertGlobals(s);
});

test('실제 OS 쓰기 오류는 CRT처럼0/ferror이며 Native 쓰기·전역·한 번 close는 계속된다', t => {
    let writes = 0, closes = 0, errored = false; const files = scene(t, { ...fs, writeSync: (...args) => { if (++writes === 2) throw Object.assign(new Error('디스크 거부'), { code: 'ENOSPC' }); return fs.writeSync(...args); }, closeSync: fd => { closes++; fs.closeSync(fd); } }), api = { ...files.api, write: (token, bytes) => { const result = files.api.write(token, bytes); errored ||= files.api.error(token); return result; } }, s = native(t, files, rows[0], api); s.run();
    assert.equal(writes, 65); assert.equal(closes, 1); assert.equal(errored, true); assert.deepEqual(fs.readFileSync(files.file), Buffer.concat([expected.subarray(0, 4), expected.subarray(260)])); assertGlobals(s);
});

test('실제 close 실패의 EOF는 Native 예외를 만들지 않고 새 lease가 이전 토큰을 재사용하지 않는다', t => {
    let closes = 0, result; const files = scene(t, { ...fs, closeSync: fd => { closes++; fs.closeSync(fd); throw new Error('닫기 EOF'); } }), api = { ...files.api, close: token => result = files.api.close(token) }, s = native(t, files, rows[0], api); s.run();
    assert.equal(result, -1); assert.equal(closes, 1); assert.deepEqual(fs.readFileSync(files.file), expected); assertGlobals(s); files.device.dispose(); assert.equal(closes, 1);
    const old = files.api.openWrite(); assert.equal(files.api.close(old), -1); const current = files.api.openWrite(); assert.notEqual(current, old); assert.throws(() => files.api.write(old, Uint8Array.of(9)), /현재 대여/u); assert.equal(files.api.close(current), -1);
});

test('실제 open 거부는 복구 전역/close를 앞당기지 않고 열린 뒤 Native 예외는 부분 파일을 한 번 닫는다', t => {
    let opens = 0, closes = 0, denied = true; const files = scene(t, { ...fs, openSync: (...args) => { opens++; if (denied) throw Object.assign(new Error('열기 거부'), { code: 'EACCES' }); return fs.openSync(...args); }, closeSync: fd => { closes++; fs.closeSync(fd); } }), s = native(t, files), before = s.snapshot();
    assert.throws(() => s.run(), /열기 거부/u); assert.equal(opens, 1); assert.equal(closes, 0); assert.equal(s.names.index, 2); assert.equal(fs.existsSync(files.file), false); assert.deepEqual(s.snapshot().restore, before.restore); assert.equal(s.snapshot().previous, before.previous);
    denied = false; const failed = native(t, files, rows[30]); assert.throws(() => failed.run(), /hook:fort/u); assert.equal(closes, 1); assert.deepEqual(fs.readFileSync(files.file), Buffer.from(rows[30].result.file, 'hex')); assertGlobals(failed, rows[30]); const token = files.api.open(); files.api.close(token);
});

test('쓰기 lease의 종류·폭·낡은 토큰과 IPC 임의 필드는 실제 IO 전에 거부된다', t => {
    let writes = 0; const files = scene(t, { ...fs, writeSync: (...args) => { writes++; return fs.writeSync(...args); } }), token = files.api.openWrite();
    assert.throws(() => files.api.open(), /반납되지/u); assert.throws(() => files.api.openWrite(), /반납되지/u); assert.throws(() => files.api.read(token, 1), /종류/u);
    for (const bytes of [null, [1], new Uint8Array(), new Uint8Array(257)]) assert.throws(() => files.api.write(token, bytes), /폭\/바이트/u); // 허용하지 않은 값은 한 BYTE도 기록하지 않는다.
    for (const request of [{ op: 'openWrite', path: '/other' }, { op: 'write', token, bytes: Uint8Array.of(1), offset: 0 }, { op: 'error', token, path: '/other' }]) { const event = { trusted: true }; files.handler(event, request); assert.equal(event.returnValue.ok, false); } // 고정 schema를 확장해 임의 파일/seek를 요청할 수 없다.
    const denied = { trusted: false }; files.handler(denied, { get op() { return assert.fail('권한 전에 요청 조회'); } }); assert.equal(denied.returnValue.ok, false); assert.equal(writes, 0); files.api.close(token);
    const reader = files.api.open(); assert.throws(() => files.api.write(reader, Uint8Array.of(1)), /종류/u); assert.throws(() => files.api.error(reader), /종류/u); files.api.close(reader); assert.equal(writes, 0);
});

test('readonly·디렉터리·Saves 링크의 쓰기는 기존 내용/속성을 보존하고 잘못된 열기는 고리를 앞당기지 않는다', t => {
    const files = scene(t); fs.mkdirSync(files.file, { recursive: true }); assert.throws(() => files.api.openWrite(), /종류\/권한/u); fs.rmdirSync(files.file); fs.writeFileSync(files.file, 'readonly 보존'); fs.chmodSync(files.file, 0o444);
    try { assert.throws(() => files.api.openWrite(), /종류\/권한/u); assert.equal(fs.readFileSync(files.file, 'utf8'), 'readonly 보존'); } finally { fs.chmodSync(files.file, 0o600); }
    fs.unlinkSync(files.file); fs.rmdirSync(path.dirname(files.file)); const target = path.join(files.root, '다른 Saves'); fs.mkdirSync(target); const protectedFile = path.join(target, '!state.dat'); fs.writeFileSync(protectedFile, '보호'); fs.symlinkSync(target, path.dirname(files.file), process.platform === 'win32' ? 'junction' : 'dir'); assert.throws(() => files.api.openWrite(), /디렉터리 종류/u); assert.equal(fs.readFileSync(protectedFile, 'utf8'), '보호');
    const names = new RawFileName(), hooks = makeSavedStateFileWriteHooks(names, files.api, () => assert.fail('열기 전 Fort 조회')); assert.throws(() => hooks.open(1, 1), /모드 계약/u); assert.equal(names.index, 0); assert.throws(() => hooks.write(Uint8Array.of(1), -1), /현재 순차/u);
});
