// 원본 관측의 설치 선택 범위와 손상 파일 재시도의 현재 주소/부분 효과를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { installExistingEditorFile, installExistingEditorFort, installEditorFortFile } from '../../webpj/www/editor/existing-editor-install-outer.js';

// 고정 물리 BYTE의 독립 관측 장치이며 NUL 뒤 데이터도 비교한다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 지정 위치의 DWORD를 읽는 함수이다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// NUL 앞까지의 이름 바이트를 돌려주는 함수이다.
const name = (bytes) => bytes.subarray(0, bytes.indexOf(0));
// NUL로 끝나는 이름을 버퍼에 쓰는 함수이다.
const writeName = (bytes, text) => bytes.set(Buffer.from(text + '\0', 'latin1'));
// ASCII 대문자를 소문자로 접은 문자열을 만드는 함수이다.
const fold = (bytes) => Buffer.from(bytes).toString('latin1').replace(/[A-Z]/gu, (value) => value.toLowerCase());

// 기대 열 없이 초기 입력과 실제 하위의 외부 효과만 제공한다.
function devices(description) {
    const input = description.split(','), names = +input[1], flags = +input[3], mutation = input[8];
    const d = { owner: +input[2], other: +input[2] === 1 ? 8 : 1, battleOwner: 7, subscriber: 17, mission: +input[5], editor: 1, exists: +input[6], valid: +input[7], stateCalls: 0, notifyCalls: 0, nullState: false, headers: Uint8Array.from({ length: 180 }, (_, index) => 0x50 + index), states: new Uint8Array(252), current: new Uint8Array(256).fill(0xee), pending: new Uint8Array(256).fill(0xee), handle: new Uint8Array(256).fill(0xee), configs: new Map(), trace: [] };
    for (let slot = 0; slot < 9; slot++) { // 사용하지 않는 헤더/State의 이웃 BYTE도 보존한다.
        put(d.headers, slot * 20, 0x12007000 + slot * 32);
        for (let byte = 0; byte < 28; byte++) d.states[slot * 28 + byte] = 0x80 + slot + byte * 7; // 각 슬롯은 구별되는 실제 주소다.
        d.states[slot * 28] = flags;
    }
    writeName(d.current, ['Existing', 'Existing', 'Old', '', '.temp'][names]); writeName(d.pending, ['Existing', 'eXiStInG', 'Existing', '', '.TEMP'][names]); writeName(d.handle, 'BeforeSubscriber');
    // 경계의 외부 변화만 재현하며 원문 순서와 owner 선택은 제품이 결정한다.
    const mutate = (boundary) => { if (mutation === boundary + '-owner') d.owner = d.other; else if (mutation === boundary + '-name') writeName(d.current, 'ChangedDuringInstall'); else if (mutation === boundary + '-editor0') d.editor = 0; else if (mutation === boundary + '-stop') throw { cause: boundary }; };
    const effect = (boundary, event) => { d.trace.push(event); mutate(boundary); };
    const outside = (branch) => { throw { cause: 'outside-' + (branch === 'default-name' ? 'new-name' : branch) }; };
    const state = (slot) => { d.stateCalls++; d.trace.push('STATE:' + slot); mutate('state' + d.stateCalls); if (d.stateCalls === 2 && mutation === 'state2-returnother') slot = d.other; if (d.stateCalls === 2 && mutation === 'state2-zero') { d.nullState = true; return new Uint8Array(); } return d.states.subarray(slot * 28, slot * 28 + 28); };
    const notify = (slot) => { d.notifyCalls++; effect('notify' + d.notifyCalls, 'NOTIFY:' + slot); };
    const setConfig = (key, text) => { const copied = Buffer.from(text); d.configs.set(key, copied); effect(key === 'lastEditFort' ? 'lastedit' : 'handleconfig', 'CONFIG:' + hex(Buffer.from(key)) + ':' + hex(copied)); };
    const file = { path: () => { effect('path', 'PATH:456469746f7246696c65732f4578697374696e672e666f7274'); return 'EditorFiles/Existing.fort'; }, exists: () => { effect('exists', 'EXISTS:' + d.exists); return d.exists; }, owner: () => d.owner, load: (slot, path) => effect('load', 'LOAD:' + slot + ':' + hex(Buffer.from(path))), valid: (slot) => { effect('valid', `VALID:${slot}:${d.valid}`); return d.valid; }, manager: (slot) => get(d.headers, slot * 20), assertion: (line) => effect('assert', 'ASSERT:' + line), state, notify, subscriber: (slot) => { d.subscriber = 0x100 + slot; writeName(d.handle, 'Subscriber' + slot); effect('subscriber', `SUBSCRIBER:${slot}:540c74:handle`); }, handle: () => name(d.handle), setConfig, title: () => effect('title', 'TITLE:' + hex(name(d.current)) + ':' + hex(name(d.handle))), outside };
    d.hooks = {
        pendingName: () => name(d.pending), currentName: () => name(d.current), compare: (a, b) => { d.trace.push('COMPARE:' + hex(a) + ':' + hex(b)); return Number(fold(a) !== fold(b)); }, inMission: () => d.mission,
        missionName: (text) => { effect('missionname', 'MISSIONNAME:' + hex(text)); return 0; }, closeGuide: () => { if (mutation === 'guide-clear') d.mission = 0; effect('guide', 'GUIDECLOSE'); }, setName: (text) => { const copy = Buffer.from(text); writeName(d.current, copy.toString('latin1')); effect('name', 'NAME:' + hex(copy)); }, defaultName: () => outside('default-name'),
        file: () => installExistingEditorFile(file), world: () => { effect('player', 'PLAYER:' + d.battleOwner); effect('coreread', 'COREREAD:' + d.owner + ':0'); effect('recover', 'RECOVER:owner=' + d.owner); effect('world', 'WORLD:0'); }, owner: () => d.owner,
        deck: (slot) => effect('deck', 'DECK:' + slot), priests: () => effect('priests', 'PRIESTS'), camera: () => effect('camera', 'CAMERA'), production: () => effect('production', 'PRODUCTION'), coreWrite: (slot) => effect('corewrite', 'COREWRITE:' + slot), snapshot: (slot) => effect('snapshot', 'SNAPSHOT:' + slot), state, notify,
        startupStateCheck: () => { effect('startup', 'STARTUP:editor=' + d.editor); effect('startup-option', 'STARTUP-OPTION:0'); }, editor: () => d.editor, setConfig, editorPlayers: () => effect('editorplayers', 'EDITORPLAYERS:handle=' + hex(name(d.handle))), outside,
    };
    return d;
}

test('원본258관측 중 선택 범위의 완료/8현재값/전체 물리/설정/trace가 일치한다', (t) => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/existing-editor-install-outer-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); let compared = 0, excluded = 0;
    assert.equal(rows.length, 258);
    for (const line of rows) { // 원문 prefix와 startup 비영 본문은 이 외곽의 소유 범위로 세지 않는다.
        const row = line.split('\t'), input = row[1].split(','); if (input[4] !== '0' || ['poll-stop', 'cleanup-stop'].includes(input[8])) { excluded++; continue; }
        const d = devices(row[1]); let completion;
        try { installExistingEditorFort(d.hooks); completion = 'checkpoint-editor-children-returned'; } catch (error) { if (error.cause) completion = error.cause; else if (error instanceof RangeError && d.nullState) completion = 'state0'; else throw error; }
        const values = [d.editor, d.mission, d.owner, d.battleOwner, d.subscriber, 306184192, 306184704, 306185216].join(','), expected = row[3].split(',');
        assert.equal(completion, row[2], row[1]); assert.equal(values, [3, 5, 8, 9, 10, 18, 19, 20].map((index) => expected[index]).join(','), row[1]);
        assert.equal([d.headers, d.states, d.current, d.pending, d.handle].map(hex).join(':'), row[4].split(':').slice(0, 5).join(':'), row[1]);
        assert.equal([...d.configs].sort(([a], [b]) => a < b ? -1 : a > b ? 1 : 0).map(([key, value]) => hex(Buffer.from(key)) + '=' + hex(value)).join(';'), row[5], row[1]);
        assert.equal(d.trace.join(';'), row[6].slice(row[6].indexOf('COMPARE:')).split(';').filter((event) => !event.startsWith('INSTALL:alternate-before=')).join(';'), row[1]); compared++;
    }
    assert.ok(compared > 100 && excluded > 0); t.diagnostic(`native=${rows.length}, compared=${compared}, excluded=${excluded}`);
});

test('필수 하위 누락/복귀한 밖 분기는 거부하고 미션 요청은 파일 효과 뒤 조기 귀환한다', () => {
    const d = devices('1,0,1,255,0,0,1,1,none'); delete d.hooks.startupStateCheck;
    assert.throws(() => installExistingEditorFort(d.hooks), /startupStateCheck/u); assert.equal(d.states[28], 254); assert.equal(d.notifyCalls, 2); assert.ok(d.configs.has('fort.mySubHandle')); assert.ok(!d.configs.has('lastEditFort'));
    const mission = devices('1,0,1,0,0,1,1,1,none'); let requested = 0; mission.hooks.requestMission = () => requested++;
    assert.equal(installExistingEditorFort(mission.hooks), false); assert.equal(requested, 1); assert.equal(mission.stateCalls, 1); assert.ok(!mission.trace.some((value) => value.startsWith('PLAYER:')));
    mission.exists = 0; mission.hooks.outside = () => {}; assert.throws(() => installExistingEditorFort(mission.hooks));
});

test('원본252행의 현재 이름·Guide 판정·설정 기본 이름 선택 순서가 일치한다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/editor-default-name-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 252);
    const decode = (value) => value === '-' ? '' : Buffer.from(value, 'hex').toString('latin1'), encode = (value) => hex(Buffer.from(value, 'latin1'));
    for (const line of rows) { // 기대 열은 실제 파일 설치 경계에 도달한 뒤에만 읽는다.
        const row = line.split('\t'); let current = decode(row[0]), mission = +row[3], selected = 0; const pending = decode(row[1]), configured = decode(row[2]), recognized = +row[4], mutation = +row[5], events = [], reached = new Error('file-reached');
        const select = (text) => { events.push('N:' + encode(text)); selected++; current = text; if (selected === 1 && mutation) current = mutation === 1 ? '.fromSetter' : ''; };
        const hooks = { currentName: () => current, pendingName: () => pending, compare: (a, b) => { events.push('C:' + encode(a) + ':' + encode(b)); return Number(fold(Buffer.from(a)) !== fold(Buffer.from(b))); }, inMission: () => mission, missionName: (text) => { events.push('M:' + encode(text)); return recognized; }, closeGuide: () => { events.push('G'); mission = 0; }, setName: select, defaultName: () => { events.push('Q:newFort'); select(configured); }, file: () => { throw reached; } };
        assert.throws(() => installExistingEditorFort(hooks), (error) => error === reached); assert.equal(current ? encode(current) : '-', row[6]); assert.equal(mission, +row[7]); assert.equal(events.join(';'), row[8]);
    }
});

test('손상 파일 반복은 clear 고정 owner·현재 헤더·현재 삭제 경로·부재 신규 경로를 유지한다', () => {
    let owner = 1, fileName = 'bad.fort', exists = 1, valid = 0, reads = 0; const headers = new Uint8Array(180).fill(0xa9), states = new Uint8Array(252), trace = [], alternate = { value: 0 };
    const present = { path: () => fileName, owner: () => owner, load: (slot, path) => { trace.push(`load:${slot}:${path}`); reads++; }, valid: () => valid, manager: () => 1, state: (slot) => states.subarray(slot * 28, slot * 28 + 28), notify: (slot) => trace.push('notify:' + slot), subscriber: (slot) => trace.push('subscriber:' + slot), setConfig: () => {}, handle: () => 'same', title: () => trace.push('title') };
    const missing = { ...present, exists: () => exists, manager: (slot, path, arg) => trace.push(`new:${slot}:${path}:${arg}`), data: () => trace.push('data'), configure: () => {} };
    const invalid = { header: (slot) => headers.subarray(slot * 20, slot * 20 + 20), clear: (slot) => { trace.push('clear:' + slot); assert.equal(get(headers, slot * 20 + 8), 1); owner = 8; }, log: (level, text) => { trace.push(`log:${level}:${text}`); if (text === 'Killing game file.\n') fileName = 'current.fort'; }, isDefaultName: () => 1, erase: (path) => trace.push('erase:' + path), defaultName: () => { exists = 0; fileName = 'new.fort'; } };
    installEditorFortFile(alternate, missing, present, invalid); assert.equal(reads, 1); assert.equal(get(headers, 28), 1); assert.equal(get(headers, 168), 0); assert.equal(alternate.value, 1); assert.equal(states[224], 1); assert.deepEqual(trace, ['load:1:bad.fort', 'clear:1', 'log:29:Game file was invalid.\n', 'log:29:Killing game file.\n', 'erase:current.fort', 'new:8:new.fort:0', 'notify:8', 'data', 'subscriber:8', 'title']);
    owner = 1; exists = 1; valid = 1; trace.length = 0; installEditorFortFile(alternate, missing, present, invalid); assert.deepEqual(trace, ['load:1:new.fort', 'notify:1', 'subscriber:1', 'title']);
    valid = 0; invalid.clear = () => { throw new Error('clear-stop'); }; assert.throws(() => installEditorFortFile(alternate, missing, present, invalid), /clear-stop/u); assert.equal(get(headers, 28), 1);
});
