// 실제 목록 workspace와 고정 preload·renderer 파일 어댑터·실제 Session checkpoint의 연결을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { createRequire } from 'node:module';
import { EditorFortFileDevices } from '../../webpj/www/editor/editor-fort-file-devices.js';
import { decodeEditorManagerName } from '../../webpj/www/editor/new-fort-manager-devices.js';
import { editorCheckpointScene } from './editor-session-support.mjs';
import { editorFileIpcScene as scene } from './editor-files-ipc-support.mjs';

// Electron 창 없이 실제 메인 장치와 요청 검증을 사용한다.
const require = createRequire(import.meta.url), { makeEditorFilesHandler, normalizeEditorFileRequest } = require('../main/editor-files-ipc.js'), { MAX_EDITOR_FILE_BYTES } = require('../main/editor-files.js');
test('경로 조회는 파일/장부를 만들지 않고 Native 게임 root와 source 절대 경로를 같은 사용자 작업본으로 대응한다', (t) => {
    const s = scene(t); assert.equal(s.files.work.root, s.workRoot); s.files.resolve(path.join(s.sourceRoot, 'd/TEST01.fort')); s.files.resolve('\\D\\TEST01.fort'); assert.equal(fs.existsSync(s.workRoot), false); assert.equal(fs.existsSync(s.metadataRoot), false);
    const working = s.files.prepare('\\D\\TEST01.fort'); assert.deepEqual(s.files.work.read(working), Uint8Array.from(s.original)); assert.equal(Buffer.isBuffer(s.files.work.read(working)), false); assert.equal(s.files.resolve(path.join(s.sourceRoot, 'd/TEST01.fort')), working); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/TEST01.fort')), s.original); assert.equal(Object.isFrozen(s.host.editorFiles), true);
});
test('Template tail 보존·시나리오 전체 교체·배타 준비와 완료 삭제 표식은 같은 workspace에서 유지된다', (t) => {
    const s = scene(t), file = s.files.prepare('d/TEST01.fort'), writer = s.files.work.writer(); writer.permissions(file, 0x180); writer.write(file, Uint8Array.of(70, 0)); assert.deepEqual(s.files.work.read(file).subarray(2), Uint8Array.from(s.original.subarray(2)));
    s.files.work.writeAtomic('d/New.english', new TextEncoder().encode('긴 초기 내용')); s.files.work.writeAtomic('d/New.english', Uint8Array.of(65)); s.files.work.prepare('d/New.english', Uint8Array.of(66, 67)); assert.deepEqual(s.files.work.read('d/New.english'), Uint8Array.of(65)); assert.deepEqual(s.files.source.tryRead('d/New.english'), Uint8Array.of(65));
    assert.equal(s.files.work.remove(file), true); assert.equal(s.files.deleted('d/TEST01.fort'), true); s.files.prepare('d/TEST01.fort'); assert.equal(s.files.work.read(file), null); assert.equal(s.files.source.tryRead('d/TEST01.fort'), null); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/TEST01.fort')), s.original);
});
test('같은 실제 목록 owner의 저장/삭제는 목록 캐시도 갱신하고 반납 뒤 파일 요청을 거부한다', (t) => {
    const s = scene(t); assert.equal(s.device.list({}).total, 1); s.files.work.prepare('d/New.fort', s.original); assert.equal(s.device.list({ refresh: false }).total, 2); s.files.work.remove('d/New.fort'); assert.equal(s.device.list({ refresh: false }).total, 1); s.device.dispose(); assert.throws(() => s.files.work.read('d/TEST01.fort'), /반납/u);
});

// 원문 Template9의 원격 Fort 데이터만 같은 사용자 파일 장치로 왕복하고 편집 맵 목록에는 섞지 않는다.
test('원격 player0~8 Fort 데이터는 보호 IPC에서 왕복하며 다른 확장자·루트는 거부한다', t => {
    const s = scene(t), before = s.device.list({}).total;
    // 실제 Template9 범위의 정확한 확장자만 허용한다.
    for (let owner = 0; owner < 9; owner += 1) assert.equal(normalizeEditorFileRequest({ op: 'resolve', path: 'd/LanCache.player' + owner }).path, 'd/LanCache.player' + owner);
    const file = s.files.work.prepare('d/LanCache.player2', s.original); assert.deepEqual(s.files.work.read(file), Uint8Array.from(s.original)); assert.equal(s.device.list({ refresh: false }).total, before);
    assert.throws(() => s.files.resolve(path.join(s.base, 'outside.player2')), /밖/u); s.files.work.remove(file); assert.equal(s.files.work.exists(file), false);
    // 숫자 범위/표기 우회와 실행 확장자는 기존 owner 생성 전 관문에서 거부한다.
    for (const extension of ['player9', 'player01', 'player-1', 'player2.exe', 'js']) assert.throws(() => normalizeEditorFileRequest({ op: 'read', path: 'd/LanCache.' + extension }), /확장자/u);
});
test('권한/다중 인수·잘못된 필드·확장자/권한 모드/바이트는 파일 owner 생성 전에 거부한다', () => {
    let created = 0; const handler = makeEditorFilesHandler({ getCatalog: () => { created++; return {}; }, isTrustedSender: (event) => event.trusted });
    const bad = [null, [], {}, { op: 'root', path: 'd/a.fort' }, { op: 'run', path: 'd/a.fort' }, { op: 'read', path: 'd/evil.js' }, { op: 'permissions', path: 'd/a.fort', mode: 0 }, { op: 'writeTemplate', path: 'd/a.fort', bytes: 'text' }, { op: 'writeAtomic', path: 'd/a.fort', bytes: new Uint8Array(MAX_EDITOR_FILE_BYTES + 1) }, { op: 'read', path: '\0.fort' }];
    for (const input of bad) { const event = { trusted: true }; handler(event, input); assert.equal(event.returnValue.ok, false); } // 잘못된 요청은 getCatalog를 호출하지 않는다.
    const untrusted = { trusted: false }; handler(untrusted, { get op() { return assert.fail('권한 전에 읽은 요청'); } }); const extra = { trusted: true }; handler(extra, { op: 'root' }, {}); assert.equal(untrusted.returnValue.ok, false); assert.equal(extra.returnValue.ok, false); assert.equal(created, 0); assert.throws(() => normalizeEditorFileRequest({ op: 'read', path: 'd/a.exe' }), /확장자/u);
});
test('실제 보호 범위/오류 코드는 preload를 지나도 유지되며 catalog용 손상 fort는 Native 메타 할당 전에 거부한다', (t) => {
    const s = scene(t); assert.throws(() => s.files.work.read(path.join(s.base, 'outside.fort')), /밖/u); assert.throws(() => s.files.work.ensureDirectory(path.join(s.base, 'outside')), /밖/u); s.files.work.prepare('d/Broken.fort', Uint8Array.of(70, 0, 255, 255)); assert.throws(() => s.files.source.tryRead('d/Broken.fort'), /섹션 길이/u);
    const original = Object.assign(new Error('실제 장치 EACCES'), { code: 'EACCES' }); let observed; const handler = makeEditorFilesHandler({ getCatalog: () => ({ file: () => { throw original; } }), isTrustedSender: () => true, onError: (error) => { observed = error; } }), event = {}; handler(event, { op: 'read', path: 'd/a.fort' }); assert.equal(observed, original); assert.equal(event.returnValue.code, 'EACCES');
    let host; vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js', import.meta.url), 'utf8'), { require: () => ({ ipcRenderer: { sendSync: () => event.returnValue }, contextBridge: { exposeInMainWorld: (name, value) => { host = value; } } }), console }); assert.throws(() => host.editorFiles.read('d/a.fort'), (error) => error.code === 'EACCES');
});
test('실제 전체 TEST01 checkpoint는 preload·파일 IPC를 통해 같은 Template/World/저장 장치를 설치한다', (t) => {
    const s = scene(t), world = editorCheckpointScene(t, 'new'); world.names.current = world.names.pending = 'TEST01'; const paths = new EditorFortFileDevices(s.files.work, s.files.source, world.config, { currentName: () => world.names.current, selectFileSpec: () => {}, fileSpecKey: () => 'fortSpec', resolve: s.files.resolve, prepare: s.files.prepare, assertion: (line) => { throw new Error('IPC 파일 진단:' + line); } });
    world.effects.file.path = () => paths.prepareCurrent(); world.effects.file.exists = (name) => paths.exists(name); world.effects.load = paths.bindLoad({ wrongName: () => { throw new Error('IPC 현재 파일명 불일치'); }, tooManyTypes: () => { throw new Error('IPC TYPE 범위'); }, rejectFile: (name) => s.files.work.remove(decodeEditorManagerName(name)) });
    try { assert.equal(world.checkpoint.install(world.effects, { value: 0 }, s.files.work), true); assert.equal(world.owner.loaded, false); assert.equal(world.checkpoint.world.state.ready, true); assert.ok(world.owner.islands.count > 0); assert.ok(s.files.work.read(paths.currentPath()).length); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/TEST01.fort')), s.original); }
    finally { world.session.dispose(); }
});
