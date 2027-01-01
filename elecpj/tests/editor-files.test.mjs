// 실제 임시 파일로 원본 보호·무제한 열거·복사 보존·저장 실패·링크 교체를 검사한다. 게임 창은 띄우지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
// 메인 프로세스의 순수 파일 장치만 불러온다.
const { EditorFiles, MAX_EDITOR_FILE_BYTES } = createRequire(import.meta.url)('../main/editor-files.js');

// 이번 시험이 생성한 고유 임시 루트만 정리한다. 원본과 실제 사용자 저장은 쓰지 않는다.
function environment(t) {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-editor-files-'));
    t.after(() => { const resolved = path.resolve(base); assert.equal(path.dirname(resolved), path.resolve(os.tmpdir())); assert.match(path.basename(resolved), /^netstorm-editor-files-/u); fs.rmSync(resolved, { recursive: true, force: true }); });
    const legacy = path.join(base, 'install', 'd'), work = path.join(base, '사용자', 'CustomMaps'); fs.mkdirSync(legacy, { recursive: true });
    return { base, legacy, work, source: new EditorFiles(legacy, { readOnly: true }), files: new EditorFiles(work, { protectedRoots: [legacy] }) };
}

test('원본 바이트를 사용자 작업본에 최초 복사하고 기존 수정·설치 입력·UTF-8 경로를 보존한다', (t) => {
    const env = environment(t), original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url));
    fs.writeFileSync(path.join(env.legacy, '한글 TEST01.fort'), original);
    assert.equal(fs.existsSync(env.work), false); assert.deepEqual(env.files.enumerate(), []); assert.equal(fs.existsSync(env.work), false);
    env.files.copyMissing(env.source, '한글 TEST01.fort'); assert.deepEqual(env.files.read('한글 TEST01.fort'), original);
    const changed = Buffer.from([70, 254, 0, 255, 1]); env.files.writeAtomic('한글 TEST01.fort', changed);
    env.files.copyMissing(env.source, '한글 TEST01.fort'); assert.deepEqual(env.files.read('한글 TEST01.fort'), changed);
    assert.deepEqual(env.source.read('한글 TEST01.fort'), original);
    for (const operation of [() => env.source.ensureDirectory('new'), () => env.source.prepare('new.fort', changed), () => env.source.writeAtomic('한글 TEST01.fort', changed), () => env.source.writeTemplate('한글 TEST01.fort', changed), () => env.source.remove('한글 TEST01.fort')]) { // 모든 쓰기 진입점이 설치 입력을 먼저 거부한다.
        assert.throws(operation, /읽기 전용/u);
    }
    assert.equal(fs.existsSync(path.join(env.legacy, 'new')), false);
});

// 대소문자를 구분하지 않는 파일 시스템(Windows·맥 기본)에서는 같은 파일의 다른 표기를 받고, 구분하는 곳에서는 없는 파일로 본다. (2027-01-02 E3096, EL-MAC-01)
test('폴더와 파일 이름의 대소문자·한글 표기가 달라도 같은 파일을 읽고 링크 이탈은 거부한다', (t) => {
    const env = environment(t), bytes = Buffer.from([1, 2, 3]); env.files.writeAtomic('d/IsleA.nsmap', bytes);
    const aliased = fs.existsSync(path.join(env.work, 'D', 'islea.nsmap')); // 이 시험을 돌리는 실제 파일 시스템의 성질이다.
    // 폴더만, 파일만, 둘 다 다른 표기를 각각 확인한다.
    for (const name of ['D/IsleA.nsmap', 'd/islea.nsmap', 'D/ISLEA.NSMAP']) assert.deepEqual(env.files.read(name), aliased ? bytes : null, name);
    if (process.platform === 'darwin') { // Finder나 압축 해제가 만든 조합형 이름을 게임의 완성형 이름으로 찾는다.
        fs.writeFileSync(path.join(env.work, 'd', '한글섬.nsmap'.normalize('NFD')), bytes); assert.deepEqual(env.files.read('d/한글섬.nsmap'.normalize('NFC')), bytes);
    }
    if (process.platform !== 'win32') { // 표기를 접어도 다른 폴더로 나가는 링크는 계속 막는다.
        fs.symlinkSync(env.legacy, path.join(env.work, 'outside')); assert.throws(() => env.files.read('outside/a.nsmap'), /링크/u); assert.throws(() => env.files.read('OUTSIDE/a.nsmap'), aliased ? /링크/u : /./u);
    }
});

test('50개를 넘는 실제 파일과 대소문자 확장자를 제한 없이 열거하고 폴더/미일치 파일은 빼 준다', (t) => {
    const { files } = environment(t); files.ensureDirectory();
    for (let index = 0; index < 127; index++) files.prepare(`맵${index}.${index % 2 ? 'FORT' : 'fort'}`, Uint8Array.of(index)); // 원본50개 제한을 넘는127개 작업본을 만든다.
    files.ensureDirectory('디렉터리.fort'); files.prepare('메모.english', Uint8Array.of(65));
    const names = files.enumerate(); assert.equal(names.length, 127); assert.equal(names.includes('디렉터리.fort'), false); assert.equal(names.includes('메모.english'), false);
    assert.equal(files.enumerate('맵?.fort').length, 10); assert.throws(() => files.enumerate('*/x.fort'), /폴더 와일드카드/u);
});

test('작업 루트/원본 중첩·경로 이탈·ADS/장치 이름·폴더·과대 입력을 쓰기 전에 거부한다', (t) => {
    const env = environment(t);
    assert.throws(() => new EditorFiles(env.legacy, { protectedRoots: [env.legacy] }), /겹칩니다/u);
    assert.throws(() => new EditorFiles(env.base, { protectedRoots: [env.legacy] }), /겹칩니다/u);
    for (const name of ['../밖.fort', 'a.fort:stream', 'CON.fort', 'NUL', 'COM1.fort', 'a.fort.', 'a.fort ', 'a\0.fort', path.join(env.legacy, 'x.fort')]) { // Windows 별칭도 휴대 가능한 파일 이름으로 허용하지 않는다.
        assert.throws(() => env.files.prepare(name, Uint8Array.of(1)), /경로|이름/u);
    }
    assert.equal(fs.existsSync(env.work), false);
    assert.throws(() => env.files.prepare('large.fort', new Uint8Array(MAX_EDITOR_FILE_BYTES + 1)), /크기/u);
    assert.throws(() => env.files.prepare('text.english', 'abc'), /바이트/u);
    env.files.ensureDirectory('folder'); assert.throws(() => env.files.read('folder'), /종류/u); assert.throws(() => env.files.remove('folder'), /종류/u);
});

test('열거 뒤 생긴 junction/심볼릭 링크는 다음 읽기·복사·쓰기·삭제 때 다시 거부한다', (t) => {
    const env = environment(t); env.files.ensureDirectory(); fs.writeFileSync(path.join(env.legacy, 'keep.fort'), '보호');
    fs.symlinkSync(env.legacy, path.join(env.work, '링크'), process.platform === 'win32' ? 'junction' : 'dir');
    for (const operation of [() => env.files.read('링크/keep.fort'), () => env.files.writeAtomic('링크/keep.fort', Uint8Array.of(9)), () => env.files.remove('링크/keep.fort'), () => env.files.ensureDirectory('링크/new')]) { // 원본을 가리키는 부모 링크를 파일 접근 전에 거부한다.
        assert.throws(operation, /링크|보호/u);
    }
    assert.equal(fs.readFileSync(path.join(env.legacy, 'keep.fort'), 'utf8'), '보호'); assert.equal(fs.existsSync(path.join(env.legacy, 'new')), false);
});

test('원자 게시/최초 쓰기 실패는 기존 바이트를 보존하고 자기 임시 파일만 반납한다', (t) => {
    const env = environment(t); env.files.prepare('keep.fort', Uint8Array.of(1, 2, 3));
    const renameIO = Object.create(fs); renameIO.renameSync = () => { throw new Error('rename 거부'); };
    const refused = new EditorFiles(env.work, { protectedRoots: [env.legacy], io: renameIO });
    assert.throws(() => refused.writeAtomic('keep.fort', Uint8Array.of(9)), /rename 거부/u); assert.deepEqual(env.files.read('keep.fort'), Buffer.from([1, 2, 3]));
    assert.deepEqual(fs.readdirSync(env.work), ['keep.fort']);
    const writeIO = Object.create(fs); writeIO.writeFileSync = () => { throw new Error('write 거부'); };
    const broken = new EditorFiles(env.work, { io: writeIO }); assert.throws(() => broken.prepare('new.fort', Uint8Array.of(4)), /write 거부/u);
    assert.deepEqual(fs.readdirSync(env.work), ['keep.fort']); assert.equal(env.files.remove('missing.fort'), false);
});

test('Template 저장은 원본 r+b처럼 tail을 보존하고 일반 원자 저장은 요청한 길이로 교체한다', (t) => {
    const { files } = environment(t); files.prepare('map.fort', Uint8Array.of(1, 2, 3, 4, 5));
    files.writeTemplate('map.fort', Uint8Array.of(8, 9)); assert.deepEqual(files.read('map.fort'), Buffer.from([8, 9, 3, 4, 5]));
    files.writeAtomic('map.fort', Uint8Array.of(6)); assert.deepEqual(files.read('map.fort'), Buffer.from([6]));
    files.writeTemplate('new.fort', Uint8Array.of(70, 254)); assert.deepEqual(files.read('new.fort'), Buffer.from([70, 254]));
    const inaccessible = Object.create(fs); inaccessible.readFileSync = () => { const error = new Error('읽기 권한 거부'); error.code = 'EACCES'; throw error; };
    assert.throws(() => new EditorFiles(files.root, { io: inaccessible }).read('map.fort'), /읽기 권한 거부/u);
    assert.equal(files.remove('new.fort'), true); assert.equal(files.exists('new.fort'), false);
});

test('끊어진 링크를 새 경로로 오인하지 않고 정규식 기호가 든 실제 파일명도 그대로 열거한다', (t) => {
    const env = environment(t); env.files.prepare('a[b](c)+.fort', Uint8Array.of(70));
    assert.deepEqual(env.files.enumerate('a[b](c)+.fort'), ['a[b](c)+.fort']);
    const missing = path.join(env.base, '없는 외부 폴더'); fs.symlinkSync(missing, path.join(env.work, 'broken'), process.platform === 'win32' ? 'junction' : 'dir');
    assert.throws(() => env.files.ensureDirectory('broken/new')); assert.throws(() => env.files.prepare('broken/a.fort', Uint8Array.of(1)));
    assert.equal(fs.existsSync(missing), false);
});
