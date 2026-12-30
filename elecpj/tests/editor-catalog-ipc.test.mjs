// 실제 CommonJS 목록 번들·보호 workspace·IPC 검증의 결합을 검사한다. 파일 경로를 렌더러 API로 공개하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
// 메인 전용 모듈을 Electron 없이 시험한다.
const require = createRequire(import.meta.url), { EditorCatalogDevice, editorCatalogRoots, makeEditorCatalogHandler } = require('../main/editor-catalog-ipc.js');

// 실제 TEST01 원문을 별도 사본에서 종류/손상 입력으로만 바꾼다. 실제 originals에는 쓰지 않는다.
function inputs() {
    const edit = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url)), mission = Buffer.from(edit), state = 2 + edit.readUInt16LE(2) + 2;
    assert.equal(edit[state + 17], 2); mission[state + 17] = 1; mission[state] |= 1; return { edit, mission };
}

test('배포/개발 루트는 설치 입력과 사용자 CustomMaps/Editor를 분리한다', () => {
    const repositoryRoot = path.resolve('/repo'), resourcesPath = path.resolve('/game/resources'), userRoot = path.resolve('/user/Netstorm');
    const dev = editorCatalogRoots({ isPackaged: false, repositoryRoot, resourcesPath, userRoot }), shipped = editorCatalogRoots({ isPackaged: true, repositoryRoot, resourcesPath, userRoot });
    assert.equal(dev.sourceRoot, path.join(repositoryRoot, 'originals')); assert.deepEqual(dev.protectedRoots, ['originals', 'originalCD'].map(name => path.join(repositoryRoot, name)));
    assert.equal(shipped.sourceRoot, path.join(resourcesPath, 'editor-maps')); assert.equal(shipped.workRoot, path.join(userRoot, 'CustomMaps')); assert.equal(shipped.metadataRoot, path.join(userRoot, 'Editor'));
});

// 실제 파일·같은 모델을 단계적으로 이어 사용하고 이관 중 다른 장치 연산은 거부한다.
test('제품 이관 장치:4파일/잔여·동시 요청 거부·마지막 분류와 캐시', (t) => {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-editor-import-')), roots = { sourceRoot: path.join(base, 'source'), workRoot: path.join(base, 'work'), metadataRoot: path.join(base, 'state') }; let device;
    t.after(() => { device?.dispose(); const resolved = path.resolve(base); assert.equal(path.dirname(resolved), path.resolve(os.tmpdir())); assert.match(path.basename(resolved), /^netstorm-editor-import-/u); fs.rmSync(resolved, { recursive: true, force: true }); });
    fs.mkdirSync(path.join(roots.sourceRoot, 'd'), { recursive: true });
    // 출하 TEST01의 같은 실제 메타를 다섯 독립 이름으로 읽는다.
    for (let index = 0; index < 5; index++) fs.writeFileSync(path.join(roots.sourceRoot, 'd/Map' + index + '.fort'), inputs().edit);
    device = new EditorCatalogDevice(roots); assert.equal(device.needsImport(), true);
    assert.deepEqual(device.startImport({}), { done: false, completed: 4, total: 5 });
    assert.throws(() => device.startImport({}), /이관 중/u); assert.throws(() => device.needsImport(), /이관 중/u);
    assert.throws(() => device.list({}), /이관 진행 중/u); assert.throws(() => device.file({ op: 'root' }), /이관 진행 중/u); assert.throws(() => device.userCampaigns('english'), /이관 중/u);
    assert.deepEqual(device.stepImport(), { done: false, completed: 5, total: 5 }); assert.deepEqual(device.stepImport(), { done: true, total: 5 });
    const rows = device.list({ refresh: false }).rows; assert.equal(rows.length, 5); assert.equal(device.needsImport(), false); assert.throws(() => device.stepImport(), /진행 중/u);
    assert.equal(device.startImport({}).done, true); assert.deepEqual(device.list({ refresh: false }).rows, rows);
    device.dispose(); assert.throws(() => device.cancelImport(), /반납/u); assert.throws(() => device.needsImport(), /반납/u);
});

// 중단은 같은 작업본·장부를 반납하고 새 owner가 나머지만 이관한다.
test('제품 이관 장치: 취소·종료 후 재개와 lease 반납', (t) => {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-editor-import-')), roots = { sourceRoot: path.join(base, 'source'), workRoot: path.join(base, 'work'), metadataRoot: path.join(base, 'state') }; let device;
    t.after(() => { device?.dispose(); const resolved = path.resolve(base); assert.equal(path.dirname(resolved), path.resolve(os.tmpdir())); assert.match(path.basename(resolved), /^netstorm-editor-import-/u); fs.rmSync(resolved, { recursive: true, force: true }); });
    fs.mkdirSync(path.join(roots.sourceRoot, 'd'), { recursive: true });
    // 이관 시험에 쓸 맵 파일 아홉 개를 만든다.
    for (let index = 0; index < 9; index++) fs.writeFileSync(path.join(roots.sourceRoot, 'd/Map' + index + '.fort'), inputs().edit);
    device = new EditorCatalogDevice(roots); device.startImport({}); assert.equal(device.cancelImport(), null); assert.equal(device.needsImport(), true);
    device.startImport({}); device.dispose(); assert.equal(fs.existsSync(path.join(roots.metadataRoot, 'electron-catalog.lock')), false);
    device = new EditorCatalogDevice(roots); assert.equal(device.needsImport(), true); assert.deepEqual(device.startImport({}), { done: false, completed: 1, total: 1 }); assert.equal(device.stepImport().total, 9);
});

test('실제 host 번들은 두 루트의64개 맵·캐시/갱신·미션 필터·선택/번역·수정 보존을 연결한다', (t) => {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-editor-ipc-')), sourceRoot = path.join(base, 'source'), workRoot = path.join(base, '사용자', 'CustomMaps'), metadataRoot = path.join(base, '사용자', 'Editor'), { edit, mission } = inputs(); let device;
    t.after(() => { device?.dispose(); const resolved = path.resolve(base); assert.equal(path.dirname(resolved), path.resolve(os.tmpdir())); assert.match(path.basename(resolved), /^netstorm-editor-ipc-/u); fs.rmSync(resolved, { recursive: true, force: true }); });
    fs.mkdirSync(path.join(sourceRoot, 'd'), { recursive: true }); fs.mkdirSync(path.join(workRoot, 'd'), { recursive: true });
    for (let index = 0; index < 63; index++) fs.writeFileSync(path.join(sourceRoot, 'd', 'Map' + String(index).padStart(2, '0') + '.fort'), index === 0 ? mission : edit); // 실제63개 source에 사용자 수정과 새 저장을 더한다.
    fs.writeFileSync(path.join(sourceRoot, 'd/Mission.fort'), mission); fs.writeFileSync(path.join(workRoot, 'd/Map00.fort'), edit); fs.writeFileSync(path.join(workRoot, 'd/NewUser.fort'), edit);
    device = new EditorCatalogDevice({ sourceRoot, workRoot, metadataRoot }); assert.equal(fs.existsSync(metadataRoot), false);
    const first = device.list({ current: 'newuser' }); assert.equal(first.total, 64); assert.equal(first.rows.find((row) => row.name === 'NewUser').checked, true); assert.equal(first.rows.some((row) => row.name === 'Mission'), false);
    fs.writeFileSync(path.join(sourceRoot, 'd/Late.fort'), edit); assert.equal(device.list({ refresh: false }).total, 64); assert.equal(device.list({}).total, 65);
    const inclusive = device.list({ includeMissions: true, corruptFormat: '%s (~r손상~.)' }); assert.equal(inclusive.total, 66); const corrupted = inclusive.rows.find((row) => row.name === 'Mission'); assert.equal(corrupted.flags & 2, 2); assert.equal(corrupted.label, 'Mission (~r손상~.)');
    assert.deepEqual(fs.readFileSync(path.join(sourceRoot, 'd/Map00.fort')), mission); assert.deepEqual(fs.readFileSync(path.join(workRoot, 'd/Map00.fort')), edit);
    device.dispose(); assert.throws(() => device.list({ refresh: false }), /반납/u);
});

test('미신뢰 호출자·다중 인수·임의 경로/연산·잘못된 값은 목록 장치 생성 전에 거부한다', () => {
    let created = 0; const handler = makeEditorCatalogHandler({ getCatalog: () => { created++; return { list: (request) => request }; }, isTrustedSender: (event) => event.trusted });
    const bad = [null, [], { path: 'd/TEST01.fort' }, { op: 'read' }, { refresh: 1 }, { includeMissions: 'yes' }, { listMode: 1 }, { listMode: 3 }, { listMode: '0' }, { current: '\0' }, { userName: 'a'.repeat(4097) }, { corruptFormat: '%s %s' }, Object.create({ unexpected: true })];
    for (const input of bad) { const event = { trusted: true }; handler(event, input); assert.equal(event.returnValue.ok, false); } // 불허 값은 파일 장치를 호출하지 않는다.
    const untrusted = { trusted: false }; handler(untrusted, {}); assert.equal(untrusted.returnValue.ok, false); const extra = { trusted: true }; handler(extra, {}, 'extra'); assert.equal(extra.returnValue.ok, false); assert.equal(created, 0);
    const valid = { trusted: true }; handler(valid, { current: '../표시 문자열' }); assert.equal(valid.returnValue.ok, true); assert.equal(valid.returnValue.value.current, '../표시 문자열'); assert.equal(created, 1);
});

test('파일 오류는 공통 로그에 원래 예외를 전달하고 IPC에는 제한된 메시지만 보낸다', () => {
    const original = new Error('실제 목록 읽기 거부'); let logged;
    const handler = makeEditorCatalogHandler({ getCatalog: () => ({ list: () => { throw original; } }), isTrustedSender: () => true, onError: (error) => { logged = error; throw new Error('로그 실패'); } }), event = {};
    handler(event, {}); assert.equal(logged, original); assert.deepEqual(event.returnValue, { ok: false, error: original.message });
});

test('손상된 signed 섹션 길이를 거대한 Template 할당 전에 명시 오류로 거부한다', (t) => {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-editor-ipc-corrupt-')), sourceRoot = path.join(base, 'source'), workRoot = path.join(base, 'work'), metadataRoot = path.join(base, 'metadata'); let device;
    t.after(() => { device?.dispose(); const resolved = path.resolve(base); assert.equal(path.dirname(resolved), path.resolve(os.tmpdir())); assert.match(path.basename(resolved), /^netstorm-editor-ipc-corrupt-/u); fs.rmSync(resolved, { recursive: true, force: true }); });
    fs.mkdirSync(path.join(sourceRoot, 'd'), { recursive: true }); fs.writeFileSync(path.join(sourceRoot, 'd/Overflow.fort'), Buffer.from([70, 0, 255, 255]));
    device = new EditorCatalogDevice({ sourceRoot, workRoot, metadataRoot }); assert.throws(() => device.list({}), /편집 맵 섹션 길이.*Overflow/u);
});

// 같은 실제 원문 사본에서 종류 BYTE만 바꾸며 Fort0/Edit2 목록과 모드 전환 캐시를 검증한다.
test('같은 보호 목록은 Fort0/Edit2의 원래 분류를 선택하고 refresh=false에서도 모드 전환을 다시 분류한다',(t)=>{
    const base=fs.mkdtempSync(path.join(os.tmpdir(),'netstorm-catalog-fort-mode-')),roots={sourceRoot:path.join(base,'source'),workRoot:path.join(base,'work'),metadataRoot:path.join(base,'metadata')},{edit,mission}=inputs(),fort=Buffer.from(edit),state=2+fort.readUInt16LE(2)+2;fort[state+17]=0;let device;
    t.after(()=>{device?.dispose();assert.equal(path.dirname(path.resolve(base)),path.resolve(os.tmpdir()));assert.match(path.basename(base),/^netstorm-catalog-fort-mode-/u);fs.rmSync(base,{recursive:true});});fs.mkdirSync(path.join(roots.sourceRoot,'d'),{recursive:true});for(const [name,bytes] of [['Editable',edit],['Mission',mission],['Multiplayer',fort]])fs.writeFileSync(path.join(roots.sourceRoot,'d',name+'.fort'),bytes); // 다른 실제 메타는 보존한다.
    device=new EditorCatalogDevice(roots);assert.deepEqual(device.list({listMode:0}).rows.map((row)=>row.name),['Multiplayer']);assert.deepEqual(device.list({refresh:false}).rows.map((row)=>row.name),['Editable']);assert.deepEqual(device.list({listMode:0,refresh:false}).rows.map((row)=>row.name),['Multiplayer']);assert.deepEqual(device.list({refresh:false,includeMissions:true}).rows.map((row)=>row.name),['Editable','Mission']);assert.deepEqual(fs.readFileSync(path.join(roots.sourceRoot,'d','Multiplayer.fort')),fort);
});
