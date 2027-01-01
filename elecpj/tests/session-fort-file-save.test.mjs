// 같은 실제 Session State의 Notify에서 보호 파일 저장·현재 정책·실패 복구를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { bindSessionFortFileSave } from '../../webpj/www/editor/session-fort-file-save.js';
import { makeExistingEditorWorldInstall } from '../../webpj/www/editor/existing-editor-world-install.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';

// 파일 장치만 시험 Node에서 사용하며 렌더러에는 Node API를 노출하지 않는다.
const { EditorFiles } = createRequire(import.meta.url)('../main/editor-files.js');
// 실제 .fort의35개 레코드를 제품 파서와 독립적으로 읽어 State와 끝을 찾는다.
function stateBytes(bytes) { let at = 2, state; for (let i = 0; i < 35; i++) { const length = bytes.readUInt16LE(at); if (i === 1) state = bytes.subarray(at + 2, at + length); at += length; } return { state, end: at }; }
// 이번 시험의 절대 임시 루트와 원본 읽기 전용 사본/작업본만 사용한다.
function scene(t) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-session-fort-save-')), source = path.join(root, 'protected'), work = path.join(root, '작업본'); fs.mkdirSync(source); fs.mkdirSync(work);
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-session-fort-save-')); fs.rmSync(root, { recursive: true }); });
    const original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url)); fs.writeFileSync(path.join(source, 'original.fort'), original); const files = new EditorFiles(work, { protectedRoots: [source] }), file = files.resolvePath('한글 지도.fort'), tail = Buffer.from([91, 92, 93]); files.prepare(file, Buffer.concat([original, tail]));
    const extension = makeExistingEditorWorldInstall(), o = campaignOwners({ worldInstall: extension }); o.templateStorage.installFile(1, { sections: [] }, original, Buffer.from(file, 'utf8').toString('latin1'));
    return { o, original, source, files, file, tail };
}

test('실제 State Notify는 같은 현재 Template를 UTF-8 작업 경로에 저장하고 원본/파일 꼬리를 보존한다', (t) => {
    const { o, original, source, files, file, tail } = scene(t), policy = { value: 0 };
    try {
        bindSessionFortFileSave(o, policy, files.writer()); o.templateState.get(1)[12] = 77; o.templateState.changed(1);
        const saved = files.read(file), result = stateBytes(saved); assert.equal(result.state[12], 77); assert.deepEqual(saved.subarray(result.end), tail); assert.deepEqual(fs.readFileSync(path.join(source, 'original.fort')), original); assert.equal(o.loaded, false); assert.equal(o.runtime, null);
        let writes = 0; const writer = files.writer(); bindSessionFortFileSave(o, policy, { permissions: writer.permissions, write: () => { writes++; throw new Error('실제 파일 쓰기 중단'); } }); o.templateState.get(1)[12] = 88;
        assert.throws(() => o.templateState.changed(1), /실제 파일 쓰기 중단/u); assert.equal(writes, 1); assert.equal(o.templateState.get(1)[12], 88); assert.equal(stateBytes(files.read(file)).state[12], 77);
        bindSessionFortFileSave(o, policy, files.writer()); o.templateState.changed(1); assert.equal(stateBytes(files.read(file)).state[12], 88);
    } finally { o.dispose(); }
});

test('readOnly/현재 localOwner의 hidden 관문은 이미지 뒤에 읽고 저장 억제 시 파일 장치를 요구하지 않는다', (t) => {
    const { o, files, file } = scene(t), reads = []; let readOnly = 1;
    try {
        const policy = { get value() { reads.push(o.templateStorage.currentSection(1)); return readOnly; } }; bindSessionFortFileSave(o, policy, null); assert.deepEqual(reads, []); const before = files.read(file); o.templateState.get(1)[12] = 99; o.templateState.changed(1);
        assert.deepEqual(reads, ['Terr19']); assert.deepEqual(files.read(file), before);
        readOnly = 0; o.playerState.battleOwner = 2; o.hiddenPlayers[2] = 1; o.templateState.changed(1); assert.deepEqual(reads, ['Terr19', 'Terr19']); assert.deepEqual(files.read(file), before);
        o.hiddenPlayers[2] = 0; assert.throws(() => o.templateState.changed(1), /파일 장치/u); assert.equal(o.templateState.get(1)[12], 99); assert.equal(o.loaded, false);
    } finally { o.dispose(); }
});
