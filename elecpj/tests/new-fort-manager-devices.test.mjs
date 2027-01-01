// 실제 Template/보호 파일 namespace를 사용하는 신규 manager 장치와 원문 부분 효과를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { createRequire } from 'node:module';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';
import { SECTION_NAMES } from '../../webpj/www/assets/fort.js';
import { createNewEditorFortManager, decodeEditorManagerName } from '../../webpj/www/editor/new-fort-manager-devices.js';

// 주 프로세스 파일 장치만 Node를 쓴다. 제품 렌더러가 직접 import하는 경로가 아니다.
const require = createRequire(import.meta.url), { EditorFiles } = require('../main/editor-files.js');
// 같은 헤더의 지정 DWORD만 관측/입력한다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);

// 원본/사용자 폴더를 건드리지 않는 이번 검사 전용 루트다. 생성한 같은 절대 leaf만 정리한다.
function environment(t) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-new-fort-manager-')), source = path.join(root, 'source'), work = path.join(root, '작업 폴더'); fs.mkdirSync(source); fs.writeFileSync(path.join(source, 'original.fort'), Buffer.from('original'));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-new-fort-manager-')); fs.rmSync(root, { recursive: true }); });
    return { root, source, work, files: new EditorFiles(work, { protectedRoots: [source] }), storage: new CampaignTemplateStorage() };
}

test('신규 파일 부재는 실제35개 섹션을 만들고 stale header/직렬화 전역·UTF-8 이름을 보존한다', (t) => {
    const { files, storage, work } = environment(t), name = files.resolvePath('d/한글 New.fort'), headers = storage.headers(); put(headers, 28, 0xa55a1234); put(headers, 32, 0x1234a55a); storage.serializationVersion = 0xdeadbeef;
    createNewEditorFortManager(storage, files, 1, name, 0x89abcdef);
    assert.equal(get(headers, 20), 1); assert.equal(storage.ownedImages(), 1); assert.equal(get(headers, 24), 0); assert.equal(get(headers, 28), 0xa55a1234); assert.equal(get(headers, 32), 0x1234a55a); assert.equal(get(headers, 36), 0x89abcdef); assert.equal(storage.serializationVersion, 0);
    assert.equal(decodeEditorManagerName(storage.name(1)), name); assert.deepEqual(storage.sectionOrder(1), [...SECTION_NAMES]); assert.equal(storage.currentSection(1), 'Terr19'); assert.equal(fs.existsSync(work), false);
});

test('기존 절대/상대 작업본은 같은 실제 namespace에서만 삭제하고 임시 manager를 반납한다', (t) => {
    const { files, storage, source } = environment(t);
    for (const [slot, relative] of [[1, 'd/Existing.fort'], [2, 'd/한글 Relative.fort']]) { // 상대/절대 이름이 같은 파일 존재/삭제 장치로 들어간다.
        files.prepare(relative, Buffer.from('OLD')); const name = slot === 1 ? files.resolvePath(relative) : relative;
        createNewEditorFortManager(storage, files, slot, name, 0); assert.equal(files.exists(relative), false); assert.equal(decodeEditorManagerName(storage.name(slot)), name); assert.equal(storage.sectionOrder(slot).length, 35);
    }
    assert.equal(get(storage.headers(), 20), 2); assert.equal(get(storage.headers(), 40), 4); assert.equal(storage.ownedImages(), 2); assert.equal(fs.readFileSync(path.join(source, 'original.fort'), 'utf8'), 'original'); storage.clearAll(); assert.equal(storage.ownedImages(), 0);
});

test('보호 경로 실패의 두 헤더 prefix와 기존 manager 진단 이전 상태를 되돌리지 않는다', (t) => {
    const { files, storage, source, work } = environment(t), headers = storage.headers(); put(headers, 24, 0x12345678); put(headers, 28, 0xa5a5a5a5);
    assert.throws(() => createNewEditorFortManager(storage, files, 1, path.join(source, 'original.fort'), 7)); assert.equal(get(headers, 20), 0); assert.equal(get(headers, 24), 0); assert.equal(get(headers, 28), 0xa5a5a5a5); assert.equal(get(headers, 36), 7); assert.equal(storage.ownedImages(), 0); assert.equal(fs.existsSync(work), false);
    createNewEditorFortManager(storage, files, 1, 'd/First.fort', 0); const before = headers.slice(); let line;
    assert.throws(() => createNewEditorFortManager(storage, files, 1, 'd/Other.fort', 9, { templateAssertion: (value) => { line = value; throw new Error('진단 중단'); } }), /진단 중단/u); assert.equal(line, 0x172); assert.deepEqual(headers, before); assert.equal(storage.ownedImages(), 1); assert.equal(storage.name(1), 'd/First.fort'); assert.equal(fs.readFileSync(path.join(source, 'original.fort'), 'utf8'), 'original');
});

test('fopen rb 권한 실패는 기존 작업본을 삭제하지 않고 신규 manager 분기로 전달한다', (t) => {
    const { files, storage, work, source } = environment(t); files.prepare('d/Denied.fort', Buffer.from('OLD'));
    const io = { ...fs, openSync: () => { const error = new Error('read denied'); error.code = 'EACCES'; throw error; } }, restricted = new EditorFiles(work, { protectedRoots: [source], io });
    createNewEditorFortManager(storage, restricted, 1, 'd/Denied.fort', 0); assert.equal(get(storage.headers(), 20), 1); assert.equal(storage.ownedImages(), 1); assert.equal(fs.readFileSync(files.resolvePath('d/Denied.fort'), 'utf8'), 'OLD');
});
