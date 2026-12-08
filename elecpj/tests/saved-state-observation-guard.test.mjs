// SavedStateFileWrite의 선택 관찰/guard를 실제 파일·CPP 입력으로 검사한다. 창/게임 루프는 실행하지 않는다. (2026-12-09 WB04-E1858)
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
import { observeSavedStateWrite, SavedStateGuardCancelled } from '../../webpj/www/core/raw-saved-state-write.js';
import { generalReconnectWriteScene } from './general-battle-reconnect-write-support.mjs';
// 관측 원문에서 기록한 실제 CPP 정상 파일과 같은 전체 Client 입력이다. 기대 파일을 JS writer로 만들지 않는다.
const rows = gunzipSync(fs.readFileSync(new URL('./fixtures/general-battle-reconnect-write-cpp-20261206.jsonl.gz', import.meta.url))).toString('utf8').trimEnd().split('\n').map(line => JSON.parse(line)), expected = Buffer.from(rows[0].result.file, 'hex');
// 메인 전용 장치를 직접 노출하지 않고 실제 handler/preload를 시험에 연결한다.
const { SavedStateFile, makeSavedStateFileHandler } = createRequire(import.meta.url)('../main/saved-state-file.js');
// 이 시험이 만든 절대 임시 경로만 반납한다. 기존 사용자/원본 파일은 사용하지 않는다.
function scene(t, io = fs) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-saved-observe-')), user = path.join(root, '한글 사용자'), file = path.join(user, 'Saves', '!state.dat'), device = new SavedStateFile(user, { io });
    t.after(() => { device.dispose(); assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-saved-observe-')); fs.rmSync(root, { recursive: true }); });
    const handler = makeSavedStateFileHandler({ file: device, isTrustedSender: event => event.trusted }); let host;
    const ipcRenderer = { sendSync: (channel, request) => { assert.equal(channel, 'netstorm:saved-state'); const event = { trusted: true }; handler(event, structuredClone(request)); return event.returnValue; } };
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer, contextBridge: { exposeInMainWorld: (name, value) => { assert.equal(name, 'netstormHost'); host = value; } } }), console });
    return { root, user, file, device, api: host.savedState, handler };
}
// 실제 CPP 입력의 같은 Session/현재 전역을 사용하고 File 장치만 실제 고정 디스크로 연결한다. selection으로 관찰/guard를 선택한다.
function native(t, files, selection, row = rows[0], api = files.api) {
    const s = generalReconnectWriteScene(row.input, row.id), names = new RawFileName(), hooks = makeSavedStateFileWriteHooks(names, api, s.hooks.currentFort, selection); Object.assign(s.hooks, hooks); t.after(() => s.dispose());
    return { ...s, names, fileHooks: hooks };
}
// 관찰 보고서를 순서대로 보관한다.
function capture() { const reports = []; return { reports, observer: report => { reports.push({ ...report, image: Buffer.from(report.image) }); } }; }

test('선택 관찰의 전체 성공은 976바이트 이미지·규칙과 함께 게시하고 파일을 먼저 만들지 않는다', t => {
    const files = scene(t), seen = capture(), existedAtBegin = [];
    const tapped = { ...seen, observer: report => { if (!report.finished) existedAtBegin.push(fs.existsSync(files.file)); seen.observer(report); } };
    const s = native(t, files, { observer: tapped.observer });
    s.run();
    assert.deepEqual(fs.readFileSync(files.file), expected);
    assert.equal(existedAtBegin.length, 1); assert.equal(existedAtBegin[0], false);
    assert.equal(seen.reports.length, 2);
    const [begin, end] = seen.reports;
    assert.equal(begin.finished, false); assert.equal(begin.attempt, 1); assert.equal(begin.opened, false);
    assert.equal(end.finished, true); assert.equal(end.normalReturn, true); assert.equal(end.success, true);
    assert.equal(end.opened, true); assert.equal(end.closed, true); assert.equal(end.allWritesComplete, true); assert.equal(end.streamError, false); assert.equal(end.closeResult, 0);
    assert.equal(end.requestedBytes, 976); assert.deepEqual(end.image, expected);
    assert.equal(end.captureHealthy, true); assert.equal(end.observerHealthy, true); assert.equal(end.attempt, 1);
});

test('guard 거부는 파일을 만들거나 절삭하지 않고 이전 파일·전역을 보존한 채 정상 취소로 소비한다', t => {
    const files = scene(t), seen = capture(), paths = [];
    const before = Buffer.alloc(3000, 0xcc);
    const s = native(t, files, { observer: seen.observer, guard: path => { paths.push(path); return false; } });
    assert.doesNotThrow(() => s.run());
    assert.equal(fs.existsSync(files.file), false); assert.equal(fs.existsSync(path.dirname(files.file)), false);
    assert.equal(paths.length, 1); assert.equal(typeof paths[0], 'string'); assert.ok(paths[0].includes('!state.dat'));
    assert.equal(seen.reports.length, 2); assert.equal(seen.reports[0].finished, false);
    const end = seen.reports[1]; assert.equal(end.finished, true); assert.equal(end.normalReturn, false); assert.equal(end.success, false); assert.equal(end.opened, false); assert.equal(end.requestedBytes, 0); assert.equal(end.image.length, 0);
    fs.mkdirSync(path.dirname(files.file), { recursive: true }); fs.writeFileSync(files.file, before);
    const snapshot = s.snapshot(); s.run();
    assert.deepEqual(fs.readFileSync(files.file), before);
    const after = s.snapshot(); assert.deepEqual(after, snapshot);
    assert.equal(seen.reports.length, 4); assert.equal(seen.reports[3].success, false);
});

test('guard 예외는 그대로 전파하고 끝 관찰 뒤 파일을 건드리지 않는다', t => {
    const files = scene(t), seen = capture(), before = Buffer.from('이전 저장');
    fs.mkdirSync(path.dirname(files.file), { recursive: true }); fs.writeFileSync(files.file, before);
    const failure = new Error('정책 거부');
    const s = native(t, files, { observer: seen.observer, guard: () => { throw failure; } });
    assert.throws(() => s.run(), error => error === failure);
    assert.deepEqual(fs.readFileSync(files.file), before);
    assert.equal(seen.reports.length, 2); assert.equal(seen.reports[1].success, false); assert.equal(seen.reports[1].normalReturn, false);
});

test('실제 OS 쓰기 오류는 CRT처럼0/ferror이며 관찰은 실패로 게시하고 Native 쓰기는 계속된다', t => {
    let writes = 0, errored = false;
    const files = scene(t, { ...fs, writeSync: (...args) => { if (++writes === 2) throw Object.assign(new Error('디스크 거부'), { code: 'ENOSPC' }); return fs.writeSync(...args); } });
    const seen = capture(), api = { ...files.api, write: (token, bytes) => { const result = files.api.write(token, bytes); errored ||= files.api.error(token); return result; } };
    const s = native(t, files, { observer: seen.observer }, rows[0], api); s.run();
    assert.equal(writes, 65); assert.equal(errored, true);
    assert.deepEqual(fs.readFileSync(files.file), Buffer.concat([expected.subarray(0, 4), expected.subarray(260)]));
    const end = seen.reports.at(-1); assert.equal(end.normalReturn, true); assert.equal(end.success, false); assert.equal(end.streamError, true); assert.equal(end.allWritesComplete, false); assert.equal(end.requestedBytes, 976);
});

test('실제 두 번째 짧은 쓰기는975바이트를 남기고 관찰 실패로 게시한다', t => {
    let writes = 0;
    const files = scene(t, { ...fs, writeSync: (fd, bytes, at, length, position) => fs.writeSync(fd, bytes, at, ++writes === 2 ? length - 1 : length, position) });
    const seen = capture(), s = native(t, files, { observer: seen.observer }); s.run();
    assert.equal(writes, 65); assert.deepEqual(fs.readFileSync(files.file), Buffer.concat([expected.subarray(0, 259), expected.subarray(260)]));
    const end = seen.reports.at(-1); assert.equal(end.normalReturn, true); assert.equal(end.success, false); assert.equal(end.allWritesComplete, false); assert.equal(end.streamError, false); assert.equal(end.requestedBytes, 976); assert.equal(end.image.length, 976);
});

test('실제 close 실패의 EOF는 Native 예외를 만들지 않고 관찰 실패로 게시한다', t => {
    const files = scene(t), seen = capture(), api = { ...files.api, close: () => -1 };
    const s = native(t, files, { observer: seen.observer }, rows[0], api); s.run();
    assert.deepEqual(fs.readFileSync(files.file), expected);
    const end = seen.reports.at(-1); assert.equal(end.normalReturn, true); assert.equal(end.success, false); assert.equal(end.closeResult, -1); assert.equal(end.closed, true);
});

test('중첩 재진입은 같은 실패 관찰에 누적하고 새 성공 사건을 만들지 않는다', t => {
    const files = scene(t), seen = capture(), s = native(t, files, { observer: seen.observer });
    const hooks = s.fileHooks;
    assert.doesNotThrow(() => observeSavedStateWrite(hooks, () => observeSavedStateWrite(hooks, () => {})));
    assert.equal(seen.reports.length, 2);
    assert.equal(seen.reports[0].finished, false); assert.equal(seen.reports[0].attempt, 1);
    const end = seen.reports[1]; assert.equal(end.finished, true); assert.equal(end.success, false); assert.equal(end.captureHealthy, false); assert.equal(end.observerHealthy, false);
    assert.equal(fs.existsSync(files.file), false);
});

test('관찰자 예외는 보고서에만 흡수하고 본문의 정상/예외를 바꾸지 않는다', t => {
    const files = scene(t), seen = capture();
    const throwing = { ...seen, observer: report => { if (!report.finished) throw new Error('관찰자 실패'); seen.observer(report); } };
    const ok = native(t, files, { observer: throwing.observer }); ok.run();
    assert.deepEqual(fs.readFileSync(files.file), expected);
    assert.equal(seen.reports.length, 1);
    const only = seen.reports[0]; assert.equal(only.finished, true); assert.equal(only.normalReturn, true); assert.equal(only.success, false); assert.equal(only.observerHealthy, false);
    const failing = native(t, files, { observer: throwing.observer });
    assert.throws(() => observeSavedStateWrite(failing.fileHooks, () => { throw new Error('본문 실패'); }), /본문 실패/);
    assert.equal(seen.reports.length, 2);
    const end = seen.reports[1]; assert.equal(end.finished, true); assert.equal(end.normalReturn, false); assert.equal(end.success, false); assert.equal(end.observerHealthy, false);
});

test('전체 976바이트가 아니면 정상 꼬리도 성공으로 게시하지 않는다', t => {
    const files = scene(t), seen = capture(), s = native(t, files, { observer: seen.observer });
    observeSavedStateWrite(s.fileHooks, () => { s.fileHooks.open(2, 1); s.fileHooks.write(Uint8Array.from({ length: 100 }, (_, index) => index & 255), -1); s.fileHooks.close(); });
    assert.equal(fs.readFileSync(files.file).length, 100);
    const end = seen.reports.at(-1); assert.equal(end.normalReturn, true); assert.equal(end.success, false); assert.equal(end.requestedBytes, 100);
});

test('선택 계약 위반은 TypeError이며 guard 취소 표시가 없으면 다시 던진다', t => {
    const files = scene(t);
    assert.throws(() => makeSavedStateFileWriteHooks(new RawFileName(), files.api, () => new Uint8Array(), { observer: 7 }), TypeError);
    assert.throws(() => makeSavedStateFileWriteHooks(new RawFileName(), files.api, () => new Uint8Array(), { guard: 'x' }), TypeError);
    const plain = makeSavedStateFileWriteHooks(new RawFileName(), files.api, () => new Uint8Array());
    assert.equal(plain.observationBegin, undefined); assert.equal(plain.observationEnd, undefined);
    assert.ok(new SavedStateGuardCancelled() instanceof Error);
    assert.throws(() => observeSavedStateWrite({}, () => { throw Object.assign(new Error('일반 실패'), { savedStateGuardCancelled: false }); }), /일반 실패/);
    assert.doesNotThrow(() => observeSavedStateWrite({}, () => { throw { savedStateGuardCancelled: true }; }));
});
