// CPP 파일 정책과 실제 보호 workspace/IPC/Config의 결합을 검사한다. 게임/대본 명령은 실행하지 않는다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { EditorScenarioFiles, makeEditorScenarioFileHooks, resolveEditorScenarioPaths, resolveEditorScenarioField } from '../src/editor/editor-scenario-files.js';
import { ScenarioDocument } from '../src/editor/scenario-document.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';

// CPP ScenarioMemory와 같은 명시 파일 장치만 제공한다. 보존/저장 정책은 제품 모듈이 실행한다.
function memory() {
    const work = new Map(), archive = new Map(), deleted = new Set(), calls = [];
    const state = { writes: 0, failWrite: false, korean: false };
    const hooks = {
        read: (name) => work.get(name) ?? (deleted.has(name) ? null : archive.get(name) ?? null),
        deleted: (name) => deleted.has(name),
        write: (name, bytes) => { calls.push(name); if (state.failWrite) throw new Error('명시 atomic 실패'); work.set(name, Uint8Array.from(bytes)); state.writes += 1; },
        paths: (map) => ({ requested: 'D/' + map + (state.korean ? '.korean' : '.english'), english: 'D/' + map + '.english' }),
    };
    const put = (name, text, source = false) => (source ? archive : work).set(name, ScenarioDocument.fromUtf8(text).serialize());
    return { work, archive, deleted, calls, state, hooks, put, files: new EditorScenarioFiles(hooks) };
}

// 실제 Config 등록/치환을 사용하며 경로를 공통 함수 안에 하드코딩하지 않는다.
function configuration() {
    const registry = new ConfigRegistry(), config = new Config(registry);
    config.assign('DataDir=D\ncurrentLanguage=korean\nwhere={DataDir}/{local.1}.{currentLanguage}\nmissionSpec={where}\nbase=42\n');
    return { registry, configuration: config };
}

test('시나리오 파일: 부재 English만 생성하고 명시 삭제는 자동 부활시키지 않는다', () => {
    const m = memory(); assert.equal(m.files.ensureEnglish('NEW01'), true); assert.equal(m.state.writes, 1);
    const saved = Uint8Array.from(m.work.get('D/NEW01.english')), opened = m.files.open('NEW01');
    assert.equal(opened.document.raw('myStartMoney'), '5000'); assert.equal(opened.document.raw('myTech'), 'all'); assert.ok(opened.document.section('A.'));
    assert.equal(m.files.ensureEnglish('NEW01'), true); assert.equal(m.state.writes, 1); assert.deepEqual(m.work.get('D/NEW01.english'), saved);
    m.put('D/OLD.english', '[Header]\nmyStartMoney=123\n[A.]\nold\n', true); const original = Uint8Array.from(m.archive.get('D/OLD.english'));
    assert.equal(m.files.ensureEnglish('OLD'), true); assert.equal(m.state.writes, 1);
    m.deleted.add('D/OLD.english'); assert.equal(m.files.ensureEnglish('OLD'), false);
    const removed = m.files.open('OLD'); assert.equal(removed.deleted, true); assert.equal(removed.baseline, null);
    assert.throws(() => m.files.save(removed, removed.document, false), /명시 재작성/); m.files.save(removed, removed.document, true);
    assert.equal(m.state.writes, 2); assert.equal(removed.deleted, false); assert.deepEqual(m.archive.get('D/OLD.english'), original);
});

test('시나리오 파일: 현재 언어 override·요청 범위 English 대체·빈 파일과 손상/읽기 실패', () => {
    const m = memory(); m.state.korean = true; m.put('D/MAP.english', '[Header]\nmyStartMoney=10\n[A.]\nEnglish\n');
    assert.deepEqual(m.files.readForMission('MAP', 'D/MAP.korean'), m.work.get('D/MAP.english')); assert.equal(m.files.open('MAP').path, 'D/MAP.english');
    assert.equal(m.files.readForMission('MAP', 'D/MAP.fort'), null);
    m.put('D/MAP.korean', '[Header]\nmyStartMoney=20\n[A.]\n한국어\n');
    const opened = m.files.open('MAP'), changed = opened.document.clone(); changed.setLiteral('myStartMoney', '300'); m.files.save(opened, changed, true);
    assert.equal(opened.path, 'D/MAP.korean'); assert.equal(ScenarioDocument.fromBytes(m.files.readForMission('MAP', 'D/MAP.korean')).raw('myStartMoney'), '300');
    assert.equal(ScenarioDocument.fromBytes(m.work.get('D/MAP.english')).raw('myStartMoney'), '10');
    m.work.set('D/MAP.korean', new Uint8Array(0)); assert.equal(m.files.open('MAP').document.text, '');
    m.work.set('D/MAP.korean', Uint8Array.of(0)); assert.throws(() => m.files.open('MAP'), /NUL/);
    const broken = new EditorScenarioFiles({ ...m.hooks, read: () => { throw new Error('실제 EACCES'); } }); assert.throws(() => broken.open('MAP'), /EACCES/);
    assert.throws(() => m.files.ensureEnglish('../BAD'), /ASCII/);
});

test('시나리오 파일: atomic 실패/동시 수정은 baseline·보류 문서·이전 파일을 보존한다', () => {
    const m = memory(); m.put('D/MAP.english', '[Header]\nmyStartMoney=7\n[A.]\nkeep\n');
    const opened = m.files.open('MAP'), changed = opened.document.clone(), baseline = Uint8Array.from(opened.baseline); changed.setLiteral('myStartMoney', '9');
    m.state.failWrite = true; assert.throws(() => m.files.save(opened, changed, true), /atomic 실패/);
    assert.deepEqual(opened.baseline, baseline); assert.equal(changed.changed, true); assert.equal(opened.document.raw('myStartMoney'), '7');
    m.state.failWrite = false; m.put('D/MAP.english', '[Header]\nmyStartMoney=99\n');
    assert.throws(() => m.files.save(opened, changed, true), /다른 곳에서 변경/); assert.deepEqual(opened.baseline, baseline); assert.equal(m.state.writes, 0);
    m.work.delete('D/MAP.english'); assert.throws(() => m.files.save(opened, changed, true), /삭제/);
});

test('시나리오 파일: Save as는 모든 충돌을 먼저 확인하고 부분 성공 뒤 재시도한다', () => {
    const m = memory(); m.state.korean = true;
    m.put('D/OLD.english', '[A.]\n$Repeat=DoNotChange\n'); m.put('D/OLD.korean', '[A.]\n한국어\n'); m.put('D/NEW.korean', 'conflict');
    assert.throws(() => m.files.copyAs('OLD', 'NEW'), /이미 있습니다/); assert.equal(m.state.writes, 0); assert.equal(m.work.has('D/NEW.english'), false);
    m.work.delete('D/NEW.korean');
    const failed = new EditorScenarioFiles({ ...m.hooks, write: (name, bytes) => { if (name.endsWith('.korean')) throw new Error('두 번째 파일 실패'); m.hooks.write(name, bytes); } });
    assert.throws(() => failed.copyAs('OLD', 'NEW'), /두 번째/); assert.equal(m.work.has('D/NEW.english'), true); assert.equal(m.work.has('D/NEW.korean'), false);
    m.files.copyAs('OLD', 'NEW'); assert.equal(m.state.writes, 2);
    assert.deepEqual(m.work.get('D/NEW.english'), m.work.get('D/OLD.english')); assert.deepEqual(m.work.get('D/NEW.korean'), m.work.get('D/OLD.korean'));
    const count = m.calls.length; m.files.copyAs('NEW', 'new'); assert.equal(m.calls.length, count);
});

test('시나리오 파일: 실제 Config 순서/이름 없는 객체/전역을 보존한 경로와 staged 필드 치환', () => {
    const config = configuration(), text = config.configuration.text, objects = config.registry.objects;
    const local = new Config(config.registry, 'local'); local.assign('1=ORIGINAL\n'); const before = config.registry.objects;
    assert.deepEqual(resolveEditorScenarioPaths(config, 'MAP'), { requested: 'D/MAP.korean', english: 'D/MAP.english' });
    const document = ScenarioDocument.fromUtf8('[Header]\nmyStartMoney={base}\n'); assert.equal(resolveEditorScenarioField(config, document, 'myStartMoney'), '42');
    document.setLiteral('myStartMoney', '500'); assert.equal(resolveEditorScenarioField(config, document, 'myStartMoney'), '500');
    assert.equal(config.configuration.text, text); assert.deepEqual(config.registry.objects, before); assert.equal(local.text, '1=ORIGINAL\n'); assert.equal(before.length, objects.length + 1);
    const missing = configuration(); missing.configuration.assign('missionSpec=\n'); assert.throws(() => resolveEditorScenarioPaths(missing, 'MAP'), /경로가 비었습니다/);
});

test('실제 workspace/IPC는 기본 English를 사용자 경로에 만들고 이관 삭제·명시 재작성을 공유한다', (t) => {
    const s = editorFileIpcScene(t), config = configuration(), files = new EditorScenarioFiles(makeEditorScenarioFileHooks(s.files, config));
    assert.equal(files.ensureEnglish('NEW01'), true); const bytes = s.files.work.read('D/NEW01.english');
    assert.deepEqual(Array.from(bytes.subarray(0, 3)), [239, 187, 191]); assert.equal(ScenarioDocument.fromBytes(bytes).raw('myStartMoney'), '5000');
    const source = Buffer.from('[Header]\r\nmyStartMoney=123\r\n[A.]\r\noriginal\r\n', 'latin1'); fs.writeFileSync(path.join(s.sourceRoot, 'd/OLD.english'), source);
    assert.equal(files.ensureEnglish('OLD'), true); assert.deepEqual(s.files.work.read('D/OLD.english'), Uint8Array.from(source));
    s.files.work.remove('D/OLD.english'); assert.equal(s.files.deleted('D/OLD.english'), true); assert.equal(files.ensureEnglish('OLD'), false);
    const opened = files.open('OLD'); assert.equal(opened.deleted, true); assert.throws(() => files.save(opened, opened.document, false), /명시/);
    files.save(opened, opened.document, true); assert.equal(ScenarioDocument.fromBytes(s.files.work.read('D/OLD.english')).raw('myStartMoney'), '5000');
    assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/OLD.english')), source); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'd/TEST01.fort')), s.original);
});

test('실제 workspace/IPC의 언어 저장·짧은 전체 교체·동시 수정과 보호 범위 오류를 보존한다', (t) => {
    const s = editorFileIpcScene(t), config = configuration(), files = new EditorScenarioFiles(makeEditorScenarioFileHooks(s.files, config));
    s.files.work.writeAtomic('D/MAP.english', ScenarioDocument.fromUtf8('[Header]\nmyStartMoney=10\n[A.]\nEnglish\n').serialize());
    s.files.work.writeAtomic('D/MAP.korean', ScenarioDocument.fromUtf8('[Header]\nmyStartMoney=20\n[A.]\n긴 기존 안내\n').serialize());
    const opened = files.open('MAP'), changed = opened.document.clone(); changed.setSection('A.', '짧음'); files.save(opened, changed, true);
    assert.equal(ScenarioDocument.fromBytes(files.readForMission('MAP', 'D/MAP.korean')).section('A.'), '짧음\n');
    assert.equal(ScenarioDocument.fromBytes(s.files.work.read('D/MAP.english')).raw('myStartMoney'), '10');
    const baseline = Uint8Array.from(opened.baseline); s.files.work.writeAtomic('D/MAP.korean', ScenarioDocument.fromUtf8('external=1').serialize());
    assert.throws(() => files.save(opened, changed, true), /다른 곳/); assert.deepEqual(opened.baseline, baseline);
    config.configuration.assign('missionSpec=../escape.{currentLanguage}\ncurrentLanguage=korean\n'); assert.throws(() => files.ensureEnglish('MAP'));
});
