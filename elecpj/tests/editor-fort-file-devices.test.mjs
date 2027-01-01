// 현재 Fort 경로/실제 Config·읽기/이관·보호 경계·원문 LoadFile과 UTF-8을 함께 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { createRequire } from 'node:module';
import { EditorFortFileDevices, existingEditorTemplateValid, normalizeEditorGamePath } from '../../webpj/www/editor/editor-fort-file-devices.js';
import { decodeEditorManagerName } from '../../webpj/www/editor/new-fort-manager-devices.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';
import { GameData } from '../../webpj/www/assets/game-data.js';
import { DATA_ROOT, REPO_ROOT, readDataMap } from '../../webpj/tests/helpers.mjs';

// 실파일 장치는 주 프로세스 소유이며 순수 경로 모델에만 빌린다.
const require = createRequire(import.meta.url), { EditorFiles } = require('../main/editor-files.js');
// 이관 장부와 경로 장치가 같은 사용자 작업본을 공유하는지 확인한다.
const { EditorCatalogWorkspace } = require('../main/editor-catalog-workspace.js');
// 실제 메뉴 Config를 사용해 별도 PathSpec 문자열 대체기로 기대를 만들지 않는다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8')), configFiles = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path));

// 검사 전용 source/work와 같은 실제 Config/현재 이름/키를 준비하고 자기 절대 leaf만 정리한다.
function environment(t) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-fort-paths-')), sourceRoot = path.join(root, 'source'), workRoot = path.join(root, '작업 폴더'); fs.mkdirSync(sourceRoot);
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-fort-paths-')); fs.rmSync(root, { recursive: true }); });
    const work = new EditorFiles(workRoot, { protectedRoots: [sourceRoot] }), source = new EditorFiles(sourceRoot, { readOnly: true }), config = GameData.build({ files: configFiles, language: 'english' }), current = { name: 'One', key: 'fortSpec' }, assertions = []; let selects = 0;
    config.set('fortSpec', 'd/{local.1}.fort'); config.set('SOLOSpec', 'maps/{local.1}.fort');
    const effects = { currentName: () => current.name, selectFileSpec: () => { selects++; }, fileSpecKey: () => current.key, assertion: (line) => assertions.push(line) }, devices = new EditorFortFileDevices(work, source, config, effects);
    return { root, sourceRoot, workRoot, work, source, config, current, effects, devices, assertions, selects: () => selects };
}

test('현재 이름/고정 키/실제 Config를 다시 읽되 경로 조회만으로 파일·장부를 만들지 않는다', (t) => {
    const env = environment(t), first = env.devices.currentPath(); assert.equal(first, env.work.resolvePath('d/one.fort')); assert.equal(env.devices.exists(first), 0); assert.equal(fs.existsSync(env.workRoot), false);
    env.current.name = 'Two'; env.current.key = 'SOLOSpec'; assert.equal(env.devices.currentPath(), env.work.resolvePath('maps/two.fort')); assert.equal(env.selects(), 2); assert.deepEqual(env.assertions, []); assert.equal(env.devices.read(first).length, 0);
    env.current.name = ''; env.effects.assertion = (line) => { env.assertions.push(line); env.current.name = 'Repaired'; }; env.effects.selectFileSpec = () => { env.current.key = 'SOLOSpec'; };
    assert.equal(env.devices.currentPath(), env.work.resolvePath('maps/repaired.fort')); assert.deepEqual(env.assertions, [39]);
    assert.equal(normalizeEditorGamePath('.\\D\\Ä한글.fort'), 'd/Ä한글.fort');
});

test('명시 준비만 원본을 복사하고 수정한 작업본·mtime을 보존하며 일반 읽기는 원본으로 fallback하지 않는다', (t) => {
    const env = environment(t), original = fs.readFileSync(path.join(REPO_ROOT, 'assets', 'original-maps', 'd', 'TEST01.fort')); fs.mkdirSync(path.join(env.sourceRoot, 'd')); fs.writeFileSync(path.join(env.sourceRoot, 'd', 'one.fort'), original);
    const file = env.devices.currentPath(); assert.equal(env.devices.read(file).length, 0); assert.throws(() => env.devices.readOnly(file)); assert.deepEqual(env.assertions, [0x48e]);
    assert.equal(env.devices.prepareCurrent(), file); assert.equal(env.devices.exists(file), 5); assert.deepEqual(Buffer.from(env.devices.read(file)), original);
    const edited = Buffer.from(original); edited[edited.length - 1] ^= 1; env.work.writeAtomic(file, edited); const time = fs.statSync(file).mtimeMs;
    assert.equal(env.devices.prepareCurrent(), file); assert.deepEqual(Buffer.from(env.devices.read(file)), edited); assert.equal(fs.statSync(file).mtimeMs, time); assert.deepEqual(fs.readFileSync(path.join(env.sourceRoot, 'd', 'one.fort')), original);
    env.current.name = 'Absent'; const missing = env.devices.prepareCurrent(); assert.equal(env.devices.exists(missing), 0); assert.equal(env.devices.read(missing).length, 0);
});

test('보호 경로/탈출을 쓰기 전에 거부하고 이관 prepare/resolve 효과의 현재 설정을 사용한다', (t) => {
    const env = environment(t); env.config.set('fortSpec', '../escape/{local.1}.fort'); assert.throws(() => env.devices.prepareCurrent()); assert.equal(fs.existsSync(env.workRoot), false);
    env.config.set('fortSpec', path.join(env.sourceRoot, 'one.fort')); assert.throws(() => env.devices.prepareCurrent()); assert.equal(fs.existsSync(env.workRoot), false);
    env.config.set('fortSpec', 'd/{local.1}.fort'); const trace = []; env.effects.resolve = (configured) => { trace.push('resolve:' + configured); return env.work.resolvePath('migrated/one.fort'); }; env.effects.prepare = (configured) => trace.push('prepare:' + configured);
    assert.equal(env.devices.prepareCurrent(), env.work.resolvePath('migrated/one.fort')); assert.deepEqual(trace, ['resolve:d/One.fort', 'prepare:d/One.fort']); assert.equal(env.devices.read(env.work.resolvePath('migrated/one.fort')).length, 0);
});

test('같은 Template LoadFile에 한글 경로를 UTF-8 BYTE로 전달하고 valid는 header DWORD만 읽는다', (t) => {
    const env = environment(t), storage = new CampaignTemplateStorage(), original = fs.readFileSync(path.join(REPO_ROOT, 'assets', 'original-maps', 'd', 'TEST01.fort')); env.current.name = '한글'; fs.mkdirSync(path.join(env.sourceRoot, 'd')); fs.writeFileSync(path.join(env.sourceRoot, 'd', '한글.fort'), original);
    const file = env.devices.prepareCurrent(); let titles = 0;
    env.devices.loadFile(storage, 1, { sections: [] }, file, { typeCount: () => 188, currentSlot: () => 1, refreshTitle: () => titles++, wrongName: () => { throw new Error('이름 불일치'); }, tooManyTypes: () => { throw new Error('TYPE 범위'); }, rejectFile: () => { throw new Error('서명 실패'); } });
    assert.equal(existingEditorTemplateValid(storage, 1), 1); assert.equal(decodeEditorManagerName(storage.name(1)), file); assert.equal(titles, 1);
    storage.headers()[40 + 2] = 0x80; assert.equal(existingEditorTemplateValid(storage, 2), 1); assert.equal(existingEditorTemplateValid(storage, 0), 0); assert.throws(() => existingEditorTemplateValid(storage, 9), /슬롯/u);
    const readonly = env.devices.readOnly(file); assert.equal(readonly, false);
});

test('실제 이관 장부의 완료 삭제를 경로 준비/일반 읽기가 원본으로 되살리지 않는다', (t) => {
    const env = environment(t); fs.mkdirSync(path.join(env.sourceRoot, 'd')); fs.writeFileSync(path.join(env.sourceRoot, 'd', 'one.fort'), Buffer.from('original'));
    const catalog = new EditorCatalogWorkspace({ sourceRoot: env.sourceRoot, workRoot: env.workRoot, metadataRoot: path.join(env.root, 'metadata'), protectedRoots: [env.sourceRoot] });
    env.effects.resolve = (configured) => catalog.resolve(normalizeEditorGamePath(configured)); env.effects.prepare = (configured) => catalog.prepare(normalizeEditorGamePath(configured));
    try { const file = env.devices.prepareCurrent(); assert.equal(Buffer.from(env.devices.read(file)).toString(), 'original'); env.work.remove(file); assert.equal(env.devices.prepareCurrent(), file); assert.equal(env.devices.read(file).length, 0); assert.equal(catalog.deleted('d/one.fort'), true); assert.equal(fs.readFileSync(path.join(env.sourceRoot, 'd', 'one.fort'), 'utf8'), 'original'); }
    finally { catalog.dispose(); } // 임시 루트 정리보다 먼저 자신이 가진 lease를 반납한다.
});

test('실제 readable 조회는 fd를 닫고 권한 실패만 부재로 처리하며 보호/다른 I/O 오류는 유지한다', (t) => {
    const env = environment(t); env.work.ensureDirectory(); fs.writeFileSync(path.join(env.workRoot, 'one.fort'), 'x'); let opens = 0, closes = 0;
    const io = { ...fs, openSync: (...args) => { opens++; return fs.openSync(...args); }, closeSync: (fd) => { closes++; fs.closeSync(fd); } }, files = new EditorFiles(env.workRoot, { protectedRoots: [env.sourceRoot], io });
    assert.equal(files.existsReadable('one.fort'), 5); assert.equal(opens, 1); assert.equal(closes, 1); assert.equal(files.existsReadable('missing.fort'), 0); assert.equal(opens, 1);
    io.openSync = () => { const error = new Error('denied'); error.code = 'EACCES'; throw error; }; assert.equal(files.existsReadable('one.fort'), 0);
    io.readFileSync = () => { const error = new Error('denied'); error.code = 'EACCES'; throw error; }; assert.equal(files.tryRead('one.fort'), null);
    assert.throws(() => files.tryRead(path.join(env.sourceRoot, 'original.fort')));
    io.readFileSync = () => { const error = new Error('device'); error.code = 'EIO'; throw error; }; assert.throws(() => files.tryRead('one.fort'), /device/u);
});
