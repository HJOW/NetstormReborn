// 실제 임시 디스크로 최초 이관·삭제 표식·중단/손상·lease·archive-only와 현재 work 읽기를 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { execFileSync } from 'node:child_process';
// 메인 파일 장치만 불러오며 게임 창은 생성하지 않는다.
const require = createRequire(import.meta.url), { EditorCatalogWorkspace, EDITOR_LEDGER, EDITOR_LEASE } = require('../main/editor-catalog-workspace.js');
// 원문과 같은 ASCII 비교/장부 구분자만 사용해 독립 입력을 만든다.
const fold = (value) => value.replaceAll('\\', '/').replace(/[A-Z]/gu, (letter) => letter.toLowerCase());

// 이번 시험의 고유 임시 루트만 정리한다. 실제 사용자 저장/원본에는 쓰지 않는다.
function environment(t) {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-editor-workspace-')), sourceRoot = path.join(base, 'install'), workRoot = path.join(base, '사용자', 'CustomMaps'), metadataRoot = path.join(base, '사용자', 'Editor'), owners = [];
    fs.mkdirSync(path.join(sourceRoot, 'd'), { recursive: true });
    t.after(() => { for (const owner of owners) owner.dispose(); const resolved = path.resolve(base); assert.equal(path.dirname(resolved), path.resolve(os.tmpdir())); assert.match(path.basename(resolved), /^netstorm-editor-workspace-/u); fs.rmSync(resolved, { recursive: true, force: true }); }); // 자기 owner를 반납한 뒤 확인한 임시 폴더만 삭제한다.
    const options = { sourceRoot, workRoot, metadataRoot }, open = (extra = {}) => { const owner = new EditorCatalogWorkspace({ ...options, ...extra }); owners.push(owner); return owner; };
    const seed = (name, value = '원본') => { const file = path.join(sourceRoot, name); fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, value); return file; };
    return { base, ...options, options, open, seed };
}
// 제품 writer/parser를 호출하지 않고 특정 중단/손상 장부를 독립 입력한다.
function seedLedger(env, owner, entries, changes = {}) {
    fs.mkdirSync(env.metadataRoot, { recursive: true });
    const bytes = Buffer.from(JSON.stringify({ version: 1, source: fold(fs.realpathSync(env.sourceRoot)), work: fold(owner.files.root), entries, ...changes }), 'utf8'); fs.writeFileSync(path.join(env.metadataRoot, EDITOR_LEDGER), bytes); return bytes;
}

test('127개 최초 이관은 실제 work OS 순서이고 기존 수정·새 저장·한글/공백 이름을 보존한다', (t) => {
    const env = environment(t), owner = env.open(); assert.equal(fs.existsSync(env.metadataRoot), false); assert.equal(fs.existsSync(env.workRoot), false);
    for (let index = 0; index < 127; index++) env.seed(`d/맵 ${index}.fort`, `원본${index}`); // 원본50개 제한을 넘는 실제 파일을 준비한다.
    owner.files.prepare('d/맵 0.fort', Buffer.from('사용자 수정')); owner.files.prepare('d/새 저장.fort', Buffer.from('신규'));
    const listed = owner.enumerate('D/*.FORT'); assert.deepEqual(listed, owner.files.enumerate('d/*.fort')); assert.equal(listed.length, 128);
    assert.equal(owner.read('d/맵 0.fort').toString(), '사용자 수정'); assert.equal(fs.readFileSync(path.join(env.sourceRoot, 'd/맵 0.fort'), 'utf8'), '원본0');
    owner.files.writeAtomic('d/맵 1.fort', Buffer.from('현재 변경')); assert.equal(owner.read('d/맵 1.fort').toString(), '현재 변경');
});

test('완료 후 삭제는 재시작·대소문자 별칭·source 절대 경로·prepare에서도 부활하지 않는다', (t) => {
    const env = environment(t), original = env.seed('d/Deleted.fort'); let archiveReads = 0;
    const owner = env.open({ archiveOnly: () => { archiveReads++; return Buffer.from('아카이브'); } }); owner.prepare('d/Deleted.fort'); owner.files.remove('d/Deleted.fort');
    assert.equal(owner.read(original), null); assert.equal(owner.read('D/DELETED.FORT'), null); assert.equal(owner.deleted('d/deleted.fort'), true); assert.equal(fs.existsSync(owner.prepare(original)), false); assert.deepEqual(owner.enumerate('d/*.fort'), []); assert.equal(archiveReads, 0);
    owner.dispose(); const next = env.open(); assert.equal(next.read('d/Deleted.fort'), null); assert.equal(next.deleted('d/DELETED.fort'), true); assert.equal(fs.readFileSync(original, 'utf8'), '원본');
});

test('원본 readonly 속성·기존 사용자 readonly 내용은 최초 복사와 재열거에서 보존한다', (t) => {
    const env = environment(t), source = env.seed('d/ReadOnly.fort'), owner = env.open(); fs.chmodSync(source, 0o444);
    try { owner.enumerate('d/*.fort'); assert.equal(owner.files.readOnly('d/ReadOnly.fort'), true); assert.equal(owner.read('d/ReadOnly.fort').toString(), '원본'); assert.equal(owner.enumerate('d/*.fort').length, 1); }
    finally { fs.chmodSync(source, 0o666); const target = owner.resolve('d/ReadOnly.fort'); if (fs.existsSync(target)) fs.chmodSync(target, 0o666); }
});

test('Pending 작업본 있음은 완료로 복구하고 Pending missing은 원본을 다시 복사하지 않는다', (t) => {
    const env = environment(t), owner = env.open(); env.seed('d/Pending.fort'); owner.files.prepare('d/Pending.fort', Buffer.from('중단 뒤 보존')); seedLedger(env, owner, [['d/pending.fort', 1]]);
    assert.equal(owner.read('d/Pending.fort').toString(), '중단 뒤 보존'); owner.dispose();
    const next = env.open(); assert.equal(next.read('d/Pending.fort').toString(), '중단 뒤 보존'); next.files.remove('d/Pending.fort'); next.dispose();
    const broken = env.open(); seedLedger(env, broken, [['d/pending.fort', 1]]); assert.throws(() => broken.read('d/Pending.fort'), /Pending/u); assert.equal(fs.existsSync(path.join(env.workRoot, 'd/Pending.fort')), false);
});

test('손상/다른 root/경로 이탈 장부는 그대로 보존하고 source 복사로 성공 처리하지 않는다', (t) => {
    const env = environment(t); env.seed('d/Keep.fort');
    for (const changes of [{ version: 2 }, { source: '다른 설치' }, { entries: [['../outside.fort', 2]] }, { entries: [['d/keep.fort', 7]] }, { entries: [['d/keep.fort', 2], ['d/keep.fort', 2]] }]) { // 각 독립 손상 입력은 파일 복사 전에 거부한다.
        const owner = env.open(), bytes = seedLedger(env, owner, [], changes);
        assert.throws(() => owner.read('d/Keep.fort')); assert.deepEqual(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER)), bytes); assert.equal(fs.existsSync(env.workRoot), false); owner.dispose();
    }
});

test('장부 게시 실패는 owner를 중단시키고 기존 삭제 표식/권한 오류를 빈 장부로 바꾸지 않는다', (t) => {
    const env = environment(t); env.seed('d/Keep.fort'); const badIO = Object.create(fs); badIO.renameSync = () => { throw new Error('장부 교체 거부'); };
    const failed = env.open({ io: badIO }); assert.throws(() => failed.prepare('d/Keep.fort'), /장부 교체 거부/u); assert.throws(() => failed.read('d/Keep.fort'), /재사용 금지/u); assert.equal(fs.existsSync(env.workRoot), false); failed.dispose();
    const owner = env.open(); owner.prepare('d/Keep.fort'); owner.files.remove('d/Keep.fort'); owner.dispose(); const before = fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER));
    const blockedIO = Object.create(fs); blockedIO.readFileSync = (file, ...args) => { if (path.basename(String(file)) === EDITOR_LEDGER) { const error = new Error('장부 읽기 권한 거부'); error.code = 'EACCES'; throw error; } return fs.readFileSync(file, ...args); };
    const blocked = env.open({ io: blockedIO }); assert.throws(() => blocked.read('d/Keep.fort'), /장부 읽기 권한 거부/u); assert.deepEqual(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER)), before); assert.equal(fs.existsSync(path.join(env.workRoot, 'd/Keep.fort')), false);
});

test('archive-only 읽기는 목록에 추가하지 않고 명시 prepare 뒤 삭제는 fallback도 막는다', (t) => {
    const env = environment(t); let reads = 0; const owner = env.open({ archiveOnly: () => { reads++; return Buffer.from('TAFF'); } });
    assert.equal(owner.read('d/archive.fort').toString(), 'TAFF'); assert.deepEqual(owner.enumerate('d/*.fort'), []); assert.equal(fs.existsSync(path.join(env.metadataRoot, EDITOR_LEDGER)), false);
    owner.prepare('d/archive.fort'); assert.equal(owner.read('d/archive.fort').toString(), 'TAFF'); assert.equal(reads, 2); owner.files.remove('d/archive.fort');
    assert.equal(owner.read('d/archive.fort'), null); assert.equal(fs.existsSync(owner.prepare('d/archive.fort')), false); assert.equal(reads, 2);
});

test('두 프로세스의 lease는 겹치지 않고 종료된 owner의 같은 lease만 회수한다', (t) => {
    const env = environment(t), owner = env.open(); env.seed('d/Keep.fort'); owner.read('d/Keep.fort');
    const script = "const {EditorCatalogWorkspace}=require(process.argv[1]);const w=new EditorCatalogWorkspace(JSON.parse(process.argv[2]));try{w.read('d/Keep.fort');process.exitCode=2;}catch(e){if(!/다른 owner/.test(e.message))throw e;}finally{w.dispose();}";
    execFileSync(process.execPath, ['-e', script, require.resolve('../main/editor-catalog-workspace.js'), JSON.stringify(env.options)], { windowsHide: true, timeout: 15000 });
    owner.dispose(); fs.writeFileSync(path.join(env.metadataRoot, EDITOR_LEASE), JSON.stringify({ pid: 99999999, token: 'stale' })); const recovered = env.open({ isAlive: () => false }); assert.equal(recovered.read('d/Keep.fort').toString(), '원본');
    fs.writeFileSync(path.join(env.metadataRoot, EDITOR_LEASE), JSON.stringify({ pid: process.pid, token: '다른 토큰' })); recovered.dispose(); assert.equal(JSON.parse(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEASE), 'utf8')).token, '다른 토큰');
});

test('목록 배치의 복사 실패도 Pending을 durable로 남기고 다음 owner가 재복사하지 않는다', (t) => {
    const env = environment(t), source = env.seed('d/Fail.fort'), io = Object.create(fs); io.copyFileSync = () => { throw new Error('원본 최초 복사 거부'); };
    const owner = env.open({ io }); assert.throws(() => owner.enumerate('d/*.fort'), /최초 복사 거부/u);
    const record = JSON.parse(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER), 'utf8')); assert.deepEqual(record.entries, [['d/fail.fort', 1]]); owner.dispose();
    const next = env.open(); assert.throws(() => next.read('d/Fail.fort'), /Pending/u); assert.equal(fs.existsSync(path.join(env.workRoot, 'd/Fail.fort')), false); assert.equal(fs.readFileSync(source, 'utf8'), '원본');
});
