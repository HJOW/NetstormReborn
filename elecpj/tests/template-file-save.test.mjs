// 같은 Template 이미지와 보호 writer의 실제 디스크 저장/억제/꼬리/UTF-8을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { createRequire } from 'node:module';
import { saveTemplateFile } from '../../webpj/www/editor/template-file-save.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';

// 파일/경로 장치는 검사 주 프로세스만 사용한다.
const { EditorFiles } = createRequire(import.meta.url)('../main/editor-files.js');
// C++ UTF-8 std::string의 manager BYTE 이름과 독립 파일 섹션 관측이다.
const rawName = (text) => Buffer.from(text, 'utf8').toString('latin1');
// 원시35섹션 레코드만 읽어 생산한 State의 기대 바이트를 제품 파서와 독립적으로 확인한다.
function sections(bytes) { const result = []; let position = 2; for (let index = 0; index < 35; index++) { const length = bytes.readUInt16LE(position); assert.ok(length >= 2); result.push(bytes.subarray(position + 2, position + length)); position += length; } return { result, end: position }; }

// 원본은 읽기만 하고 이번 검사 루트의 사본/작업 파일만 쓴다.
function environment(t) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-template-save-')), source = path.join(root, 'source'), work = path.join(root, '사용자 작업본'); fs.mkdirSync(source); fs.mkdirSync(work);
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-template-save-')); fs.rmSync(root, { recursive: true }); });
    const original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url)); fs.writeFileSync(path.join(source, 'original.fort'), original);
    const files = new EditorFiles(work, { protectedRoots: [source] }), storage = new CampaignTemplateStorage(), imageHooks = { typeCount: () => 188, assertion: () => { throw new Error('예상 밖 이미지 진단'); } }, state = { readOnlyForts: 0, localOwner: 1, hiddenPlayers: new Uint8Array(9) };
    return { root, source, work, original, files, storage, imageHooks, state };
}

test('현재35섹션을 UTF-8 작업본에 저장하고 기존 파일 꼬리/원본을 보존하며 같은 Template로 다시 읽는다', (t) => {
    const env = environment(t), file = env.files.resolvePath('한글 지도.fort'), tail = Buffer.from([9, 8, 7, 6]); env.files.prepare(file, Buffer.concat([env.original, tail])); env.storage.installFile(1, { sections: [] }, env.original, rawName(file)); env.storage.state(1).bytes[12] = 77;
    saveTemplateFile(env.storage, 1, env.state, env.imageHooks, env.files.writer());
    const saved = env.files.read(file), raw = sections(saved); assert.equal(raw.result[1][12], 77); assert.deepEqual(saved.subarray(raw.end), tail); assert.equal(saved.length, env.original.length + tail.length); assert.equal(env.storage.currentSection(1), 'Terr19');
    env.storage.installFile(2, { sections: [] }, saved, 'reloaded.fort'); assert.equal(env.storage.state(2).bytes[12], 77); assert.deepEqual(fs.readFileSync(path.join(env.source, 'original.fort')), env.original);
});

test('readOnlyForts/숨김 억제도 이미지를 만들되 파일 장치를 요구하지 않고 현재 타입/서명/current 효과를 유지한다', (t) => {
    const env = environment(t), file = env.files.resolvePath('suppressed.fort'); env.files.prepare(file, env.original); env.storage.installFile(1, { sections: [] }, env.original, rawName(file)); let images = 0;
    const hooks = { ...env.imageHooks, typeCount: () => { images++; return 188; } }; env.state.readOnlyForts = 1; env.state.localOwner = 999; saveTemplateFile(env.storage, 1, env.state, hooks, null); assert.equal(images, 1); assert.equal(env.storage.currentSection(1), 'Terr19'); assert.deepEqual(env.files.read(file), env.original);
    env.state.readOnlyForts = 0; env.state.localOwner = 1; env.state.hiddenPlayers[1] = 1; saveTemplateFile(env.storage, 1, env.state, hooks, null); assert.equal(images, 2); assert.deepEqual(env.files.read(file), env.original);
});

test('이미지 callback이 slot 빌림을 바꿔도 진입 시 고정한 manager의 파일/섹션에 저장한다', (t) => {
    const env = environment(t), first = env.files.resolvePath('first.fort'), second = env.files.resolvePath('second.fort');
    for (const [slot, file] of [[0, first], [2, second]]) { env.files.prepare(file, env.original); env.storage.installFile(slot, { sections: [] }, env.original, rawName(file)); } // 두 실제 Image를 별도 소유한다.
    env.storage.borrow(1, 0); env.storage.state(0).bytes[12] = 31;
    saveTemplateFile(env.storage, 1, env.state, { ...env.imageHooks, typeCount: () => { env.storage.borrow(1, 2); return 188; } }, env.files.writer());
    assert.equal(sections(env.files.read(first)).result[1][12], 31); assert.deepEqual(env.files.read(second), env.original); assert.equal(env.storage.name(1), rawName(second));
});

test('chmod 실패는 뒤 쓰기를 막지 않으며 readonly/원본 보호·파일 실패·다음 저장 수명을 보존한다', (t) => {
    const env = environment(t), file = env.files.resolvePath('retry.fort'); env.files.prepare(file, env.original); env.storage.installFile(1, { sections: [] }, env.original, rawName(file));
    fs.chmodSync(file, 0o400);
    try { assert.equal(env.files.readOnly(file), true); env.files.makeWritable(file, 0x180); assert.equal(env.files.readOnly(file), false); }
    finally { fs.chmodSync(file, 0o600); } // 이번 시험이 잠근 자기 파일만 원래 쓰기 가능 상태로 돌린다.
    const io = { ...fs, chmodSync: () => { const error = new Error('chmod denied'); error.code = 'EPERM'; throw error; } }, files = new EditorFiles(env.work, { protectedRoots: [env.source], io });
    saveTemplateFile(env.storage, 1, env.state, env.imageHooks, files.writer()); assert.deepEqual(files.read(file), env.original);
    assert.throws(() => files.makeWritable(path.join(env.source, 'original.fort'), 0x180)); assert.throws(() => files.makeWritable(file, 7), /권한 모드/u);
    const source = new EditorFiles(env.source, { readOnly: true }); assert.throws(() => source.writer().permissions('original.fort', 0x180), /읽기 전용/u);
    assert.throws(() => saveTemplateFile(env.storage, 1, env.state, env.imageHooks, { permissions: () => {}, write: () => { throw new Error('write-stop'); } }), /write-stop/u);
    saveTemplateFile(env.storage, 1, env.state, env.imageHooks, files.writer()); assert.deepEqual(fs.readFileSync(path.join(env.source, 'original.fort')), env.original); assert.throws(() => saveTemplateFile(env.storage, 9, env.state, env.imageHooks, files.writer()), /슬롯/u);
});
