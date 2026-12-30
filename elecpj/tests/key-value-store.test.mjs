// 제한된 실제 파일 저장소의 재실행/손상 보존/게시 실패를 검사한다. Electron 창은 띄우지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
// 시험 대상인 파일 기반 키-값 저장소이다.
const { FileKeyValueStore } = createRequire(import.meta.url)('../main/key-value-store.js');

// 이 검사가 독점 생성한 임시 폴더만 정리한다. 재귀 삭제 전 절대 경로가 검사 접두어 안인지 확인한다.
function fixture(t) {
    const prefix = path.join(os.tmpdir(), 'netstorm-electron-store-'), root = fs.mkdtempSync(prefix);
    t.after(() => { assert.ok(path.resolve(root).startsWith(path.resolve(prefix))); fs.rmSync(root, { recursive: true, force: true }); });
    return { root, file: path.join(root, 'Saves', 'electron-user-state.json') };
}

test('파일 저장소는 새 인스턴스와 다른 키의 변경을 보존한다', (t) => {
    const { root } = fixture(t), first = new FileKeyValueStore(root), second = new FileKeyValueStore(root);
    assert.equal(first.getItem('netstorm.settings'), null);
    first.setItem('netstorm.settings', '한국어'); second.setItem('netstorm.progress', '{"DoneX":"1"}');
    assert.equal(first.getItem('netstorm.progress'), '{"DoneX":"1"}'); assert.equal(second.getItem('netstorm.settings'), '한국어');
    second.removeItem('netstorm.settings'); assert.equal(first.getItem('netstorm.settings'), null);
    assert.equal(first.getItem('netstorm.progress'), '{"DoneX":"1"}');
    assert.throws(() => first.getItem('../options.cfg')); assert.throws(() => first.setItem('__proto__', 'bad'));
    assert.throws(() => first.setItem('netstorm.settings', {}));
    assert.throws(() => first.setItem('netstorm.settings', undefined));
});

test('게시 실패는 이전 바이트를 보존하고 자신이 만든 임시 파일만 정리한다', (t) => {
    const { root, file } = fixture(t), store = new FileKeyValueStore(root);
    store.setItem('netstorm.progress', 'old'); const previous = fs.readFileSync(file);
    const failed = new FileKeyValueStore(root, { io: { ...fs, renameSync() { throw new Error('게시 실패'); } } });
    assert.throws(() => failed.setItem('netstorm.progress', 'new'), /게시 실패/);
    assert.deepEqual(fs.readFileSync(file), previous);
    assert.deepEqual(fs.readdirSync(path.dirname(file)), ['electron-user-state.json']);
});

test('손상·알 수 없는 키·큰 파일은 정상 빈 저장소로 덮어쓰지 않는다', (t) => {
    const { root, file } = fixture(t), store = new FileKeyValueStore(root);
    fs.mkdirSync(path.dirname(file), { recursive: true });
    // JSON 구문/형식/불허 키/값 한도를 각각 검사한다.
    for (const text of ['broken', '{}', JSON.stringify({ format: 'netstorm-electron-storage', version: 1, values: { other: 'x' } }), JSON.stringify({ format: 'netstorm-electron-storage', version: 1, values: { 'netstorm.progress': 'x'.repeat(1024 * 1024 + 1) } })]) {
        fs.writeFileSync(file, text); assert.throws(() => store.setItem('netstorm.settings', 'new')); assert.equal(fs.readFileSync(file, 'utf8'), text);
    }
});
