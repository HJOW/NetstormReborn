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

test('손상/상대 root/경로 이탈 장부는 그대로 보존하고 source 복사로 성공 처리하지 않는다', (t) => {
    const env = environment(t); env.seed('d/Keep.fort');
    for (const changes of [{ version: 2 }, { source: '다른 설치' }, { entries: [['../outside.fort', 2]] }, { entries: [['d/keep.fort', 7]] }, { entries: [['d/keep.fort', 2], ['d/keep.fort', 2]] }]) { // 각 독립 손상 입력은 파일 복사 전에 거부한다.
        const owner = env.open(), bytes = seedLedger(env, owner, [], changes);
        assert.throws(() => owner.read('d/Keep.fort')); assert.deepEqual(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER)), bytes); assert.equal(fs.existsSync(env.workRoot), false); owner.dispose();
    }
});

// 설치와 사용자 저장소를 함께 이동해도 수정본·삭제 표식·복구 대기 상태를 유지한다.
test('장부 이동은 전체 검증 뒤 identity만 갱신하고 재시작에서도 상태를 보존한다', (t) => {
    const env = environment(t), owner = env.open();
    for (const name of ['Keep', 'Deleted', 'Pending']) env.seed(`d/${name}.fort`); // 서로 다른 이관 상태를 준비한다.
    owner.prepare('d/Keep.fort'); owner.files.writeAtomic('d/Keep.fort', Buffer.from('수정본'));
    owner.prepare('d/Deleted.fort'); owner.files.remove('d/Deleted.fort');
    owner.files.prepare('d/Pending.fort', Buffer.from('복구본'));
    seedLedger(env, owner, [['d/keep.fort', 2], ['d/deleted.fort', 2], ['d/pending.fort', 1]]); owner.dispose();
    const movedSource = path.join(env.base, 'moved-install'), movedUser = path.join(env.base, 'moved-user');
    fs.renameSync(env.sourceRoot, movedSource); fs.renameSync(path.dirname(env.workRoot), movedUser);
    const moved = { sourceRoot: movedSource, workRoot: path.join(movedUser, 'CustomMaps'), metadataRoot: path.join(movedUser, 'Editor') };
    const next = env.open(moved); assert.equal(next.read('d/Keep.fort').toString(), '수정본'); assert.equal(next.read('d/Deleted.fort'), null);
    const record = JSON.parse(fs.readFileSync(path.join(moved.metadataRoot, EDITOR_LEDGER), 'utf8'));
    assert.equal(record.source, fold(fs.realpathSync(movedSource))); assert.equal(record.work, fold(next.files.root)); assert.deepEqual(record.entries.find(([key]) => key === 'd/pending.fort'), ['d/pending.fort', 1]);
    assert.equal(next.read('d/Pending.fort').toString(), '복구본'); next.dispose();
    const restarted = env.open(moved); assert.equal(restarted.read('d/Keep.fort').toString(), '수정본'); assert.equal(restarted.read('d/Deleted.fort'), null); assert.equal(restarted.read('d/Pending.fort').toString(), '복구본');
});

// 이동 장부의 손상과 게시 실패는 이전 바이트를 보존하고 이관을 허용하지 않는다.
test('이동 장부의 항목 손상과 원자 교체 실패는 기존 장부를 보존한다', (t) => {
    const env = environment(t); env.seed('d/Keep.fort');
    const owner = env.open(), oldSource = fold(path.join(env.base, 'old-install'));
    const corrupt = seedLedger(env, owner, [['../outside', 2]], { source: oldSource });
    assert.throws(() => owner.read('d/Keep.fort')); assert.deepEqual(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER)), corrupt); owner.dispose();
    const io = Object.create(fs); io.renameSync = () => { throw new Error('이동 장부 게시 거부'); };
    const blocked = env.open({ io }), before = seedLedger(env, blocked, [['d/keep.fort', 2]], { source: oldSource });
    assert.throws(() => blocked.read('d/Keep.fort'), /이동 장부 게시 거부/u); assert.throws(() => blocked.read('d/Keep.fort'), /재사용 금지/u);
    assert.deepEqual(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER)), before); assert.equal(fs.existsSync(env.workRoot), false);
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

// 필요 여부 조회는 복사/장부 등록을 하지 않으며 완료 삭제·빈 입력은 안내 대상으로 되살리지 않는다.
test('이관 필요 조회: 빈 입력·미등록 작업본·완료 삭제와 장부 불변', (t) => {
    const env = environment(t), owner = env.open(); assert.equal(owner.needsImport('d/*.fort'), false);
    assert.equal(fs.existsSync(path.join(env.metadataRoot, EDITOR_LEDGER)), false); assert.equal(fs.existsSync(env.workRoot), false);
    env.seed('d/Keep.fort'); owner.files.prepare('d/Keep.fort', Buffer.from('사용자 수정'));
    assert.equal(owner.needsImport('d/*.fort'), true); assert.equal(fs.existsSync(path.join(env.metadataRoot, EDITOR_LEDGER)), false);
    assert.deepEqual([...owner.importSteps('d/*.fort')], []); assert.equal(owner.read('d/Keep.fort').toString(), '사용자 수정');
    owner.files.remove('d/Keep.fort'); const before = fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER));
    assert.equal(owner.needsImport('d/*.fort'), false); assert.deepEqual([...owner.importSteps('d/*.fort')], []);
    assert.deepEqual(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER)), before); assert.equal(fs.existsSync(owner.resolve('d/Keep.fort')), false);
});

// 실제 9개 복사는4/8/9개 완료에서 양보하며 마지막 화면 확인 뒤에만 기존 장부를 한 번 게시한다.
test('이관 배치: 실제 OS 복사 순서·4개/잔여 진행·마지막 게시', (t) => {
    const env = environment(t), copies = [], io = Object.create(fs);
    io.copyFileSync = (source, target, ...args) => { fs.copyFileSync(source, target, ...args); copies.push(path.basename(source)); };
    // 정렬 정책을 새로 만들지 않도록 원본과 대상 OS 순서를 직접 대조한다.
    for (let index = 0; index < 9; index++) env.seed('d/Map' + index + '.fort', '자료' + index);
    const owner = env.open({ io }), iterator = owner.importSteps('d/*.fort');
    assert.equal(owner.needsImport('d/*.fort'), true);
    assert.deepEqual(iterator.next(), { done: false, value: { completed: 4, total: 9 } }); assert.equal(copies.length, 4);
    assert.deepEqual(iterator.next().value, { completed: 8, total: 9 }); assert.deepEqual(iterator.next().value, { completed: 9, total: 9 });
    assert.equal(fs.existsSync(path.join(env.metadataRoot, EDITOR_LEDGER)), false); assert.equal(iterator.next().done, true);
    assert.deepEqual(copies, fs.readdirSync(path.join(env.sourceRoot, 'd'))); assert.equal(owner.needsImport('d/*.fort'), false);
    const ledger = JSON.parse(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER), 'utf8')); assert.equal(ledger.entries.length, 9); assert.ok(ledger.entries.every((entry) => entry[1] === 2));
});

// 기존 작업본·Pending 복구·완료 삭제는 실제 복사 분모에 들어가지 않는다.
test('이관 진행 분모: 사용자 작업본·중단 복구·완료 삭제 제외', (t) => {
    const env = environment(t), owner = env.open();
    // 같은 source snapshot에 복사하지 않을 세 종류와 실제 신규 다섯 파일을 함께 둔다.
    for (const name of ['Existing', 'Pending', 'Deleted', 'A', 'B', 'C', 'D', 'E']) env.seed('d/' + name + '.fort');
    owner.files.prepare('d/Existing.fort', Buffer.from('사용자')); owner.files.prepare('d/Pending.fort', Buffer.from('복구'));
    seedLedger(env, owner, [['d/pending.fort', 1], ['d/deleted.fort', 2]]);
    assert.deepEqual([...owner.importSteps('d/*.fort')], [{ completed: 4, total: 5 }, { completed: 5, total: 5 }]);
    assert.equal(owner.read('d/Existing.fort').toString(), '사용자'); assert.equal(owner.read('d/Pending.fort').toString(), '복구'); assert.equal(owner.read('d/Deleted.fort'), null);
});

// 화면 작업이 취소/종료돼도 완료된 부분의 장부를 게시하고 다음 owner가 나머지만 진행한다.
test('이관 중단: 생성기 return 뒤 부분 게시·재시작', (t) => {
    const env = environment(t), owner = env.open();
    // 첫 양보 뒤에도 원본 파일은 그대로 남는다.
    for (let index = 0; index < 9; index++) env.seed('d/Map' + index + '.fort');
    const iterator = owner.importSteps('d/*.fort'); assert.equal(iterator.next().value.completed, 4); iterator.return();
    const ledger = JSON.parse(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER), 'utf8')); assert.equal(ledger.entries.length, 4);
    owner.dispose(); const next = env.open(); assert.equal(next.needsImport('d/*.fort'), true);
    assert.deepEqual([...next.importSteps('d/*.fort')], [{ completed: 4, total: 5 }, { completed: 5, total: 5 }]); assert.equal(next.needsImport('d/*.fort'), false);
});

// 사전 분모 계산이 실제 실패를 앞당기지 않으며 앞선 완료와 실패한 Pending을 기존처럼 남긴다.
test('이관 복사 실패: 양보 뒤 원래 오류·부분 장부 보존', (t) => {
    const env = environment(t), io = Object.create(fs); let count = 0;
    // 다섯 번째 실제 파일 복사만 실패시켜 첫4개의 진행 화면은 정상 입력으로 남긴다.
    io.copyFileSync = (...args) => { if (++count === 5) throw new Error('다섯 번째 복사 거부'); return fs.copyFileSync(...args); };
    // 복사 실패 시험용 맵 파일 아홉 개를 준비한다.
    for (let index = 0; index < 9; index++) env.seed('d/Map' + index + '.fort');
    const owner = env.open({ io }), iterator = owner.importSteps('d/*.fort'); assert.equal(iterator.next().value.completed, 4);
    assert.throws(() => iterator.next(), /다섯 번째 복사 거부/u);
    const ledger = JSON.parse(fs.readFileSync(path.join(env.metadataRoot, EDITOR_LEDGER), 'utf8')); assert.equal(ledger.entries.filter((entry) => entry[1] === 2).length, 4); assert.equal(ledger.entries.filter((entry) => entry[1] === 1).length, 1);
});

// 마지막100% 뒤 장부 오류도 성공으로 반환하지 않는다. 기존 owner 재사용 금지와 반납을 유지한다.
test('이관 장부 실패: 마지막 진행 뒤 오류·owner 재사용 거부', (t) => {
    const env = environment(t), io = Object.create(fs); io.renameSync = () => { throw new Error('최종 장부 거부'); };
    // 장부 저장 실패 시험에 쓸 맵 파일 다섯 개를 준비한다.
    for (let index = 0; index < 5; index++) env.seed('d/Map' + index + '.fort');
    const owner = env.open({ io }), iterator = owner.importSteps('d/*.fort'); assert.equal(iterator.next().value.completed, 4); assert.deepEqual(iterator.next().value, { completed: 5, total: 5 });
    assert.throws(() => iterator.next(), /최종 장부 거부/u); assert.throws(() => owner.needsImport('d/*.fort'), /재사용 금지/u);
});

// cpppj 장부의 바이트를 제품 코드 없이 만든다. (2026-12-25 E3022)
function nativeLedger(entries) {
    const word = (value) => { const bytes = Buffer.alloc(4); bytes.writeUInt32LE(value); return bytes; }, text = (value) => { const bytes = Buffer.from(value, 'utf8'); return Buffer.concat([word(bytes.length), bytes]); };
    return Buffer.concat([Buffer.from('NSEFORT'), Buffer.from([1]), text('c:/old'), text('c:/work'), word(entries.length), ...entries.flatMap(([name, state]) => [text(name), word(state)])]);
}
test('처음 여는 사용자 폴더는 cpppj 장부의 삭제 기록을 이어받고 자기 장부가 생긴 뒤에는 읽지 않는다', (t) => {
    const env = environment(t); for (const name of ['d/Deleted.fort', 'd/Half.fort', 'd/New.fort', 'd/한글.fort']) env.seed(name); // 지운 맵, 복사 도중, cpppj가 모르는 맵, 한글 이름이다.
    fs.mkdirSync(env.metadataRoot, { recursive: true }); const file = path.join(env.metadataRoot, 'catalog-v1.dat'), bytes = nativeLedger([['d/deleted.fort', 2], ['d/half.fort', 1], ['d/한글.fort', 2]]); fs.writeFileSync(file, bytes);
    const owner = env.open(); assert.deepEqual(owner.enumerate('d/*.fort').map((name) => path.basename(name)).sort(), ['Half.fort', 'New.fort']); assert.equal(owner.deleted('d/Deleted.fort'), true); assert.deepEqual(fs.readFileSync(file), bytes); owner.dispose();
    fs.writeFileSync(file, nativeLedger([['d/new.fort', 2]])); env.seed('d/Later.fort'); const next = env.open(); assert.equal(next.enumerate('d/*.fort').length, 3); assert.equal(next.read('d/Deleted.fort'), null);
});
test('손상된 cpppj 장부는 고치지 않고 새로 이관한다', (t) => {
    const env = environment(t); env.seed('d/Keep.fort'); fs.mkdirSync(env.metadataRoot, { recursive: true }); const file = path.join(env.metadataRoot, 'catalog-v1.dat'); t.mock.method(console, 'warn', () => {});
    for (const bytes of [Buffer.from([1, 2, 3]), nativeLedger([['d/keep.fort', 2]]).subarray(0, -2), Buffer.concat([nativeLedger([['d/keep.fort', 2]]), Buffer.from([0])])]) { // 서명, 잘린 끝, 남는 바이트다.
        fs.rmSync(path.join(env.metadataRoot, EDITOR_LEDGER), { force: true }); fs.rmSync(env.workRoot, { recursive: true, force: true }); fs.writeFileSync(file, bytes);
        const owner = env.open(); assert.equal(owner.enumerate('d/*.fort').length, 1); assert.deepEqual(fs.readFileSync(file), bytes); owner.dispose();
    }
});
