import '../../webpj/tests/nan-exact.mjs';
// 실제 x86 NewFort의 manager48·자료1248·부재26/78 관측을 외부 장치 입력만 재생해 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createNewFortManager, createNewFortData, installMissingNewFort } from '../../webpj/www/editor/raw-new-fort.js';
import { constructTemplateDataManager, templateDataManagerFileName } from '../../webpj/www/core/raw-template-load.js';

// 문자열/물리 BYTE 뷰를 fixture와 같은 소문자hex로 표시한다.
const hex = (bytes) => Buffer.from(typeof bytes === 'string' ? Buffer.from(bytes, 'latin1') : bytes).toString('hex');
// 입력은 저장된 TSV 그대로이며 기대 결과를 다시 만들지 않는다.
const rowsFor = (name) => fs.readFileSync(new URL('../../cpppj/tests/fixtures/' + name + '.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')).map((line) => line.split('\t'));
// 현재 BYTE 문자열의 종료점만 찾아 길이를 미리 고정하지 않는다.
const cString = (bytes) => bytes.subarray(0, bytes.indexOf(0));
// 실제 float32 비트를 Number로 빌린다. NaN 부호/페이로드는 첫 부작용 import로 최적화 변형을 막는다.
function floatFrom(bits) { const raw = new DataView(new ArrayBuffer(4)); raw.setUint32(0, bits, true); return raw.getFloat32(0, true); }
// callback에 전달된 실제 float32 비트를 fixture와 비교한다.
function floatBits(value) { const raw = new DataView(new ArrayBuffer(4)); raw.setFloat32(0, value, true); return raw.getUint32(0, true); }

test('NewFort manager48행은 실제 공통 ctor의 전체276BYTE·20BYTE header·할당 실패 경계가 같다', () => {
    const rows = rowsFor('new-fort-manager-x86'); assert.equal(rows.length, 48);
    for (const row of rows) { // 명시된 두 allocation 입력과 실제 manager ctor만 장치로 제공한다.
        const header = new Uint8Array(20).fill(0xa5), view = new DataView(header.buffer), version = new Uint8Array(4), versionView = new DataView(version.buffer), allocations = [0x10006000, 0x10006200], managers = [new Uint8Array(276).fill(0xa5), new Uint8Array(276).fill(0xa5)], trace = []; let allocationIndex = 0;
        view.setUint32(0, Number(row[0]), true); versionView.setUint32(0, 0xdeadbeef, true);
        const manager = (token) => { const bytes = managers[allocations.indexOf(token)]; assert.ok(bytes); return bytes; };
        const hooks = {
            assertion: (line) => trace.push('assert:' + line), exists: (name) => { trace.push('exists:' + hex(name)); return Number(row[1]); },
            allocate: (size) => { trace.push('allocate:' + size); const index = allocationIndex++; return row[3][index] === '1' ? allocations[index] : 0; },
            construct: (token, name) => { trace.push(`construct:${token}:${hex(name)}`); constructTemplateDataManager(manager(token), name, version); return token; },
            fileName: (token) => { trace.push('fileName:' + token); return templateDataManagerFileName(manager(token)); }, erase: (name) => trace.push('erase:' + hex(name)), destroy: (token) => trace.push('destroy:' + token), release: (token) => trace.push('release:' + token),
            initialize: (token) => { assert.equal(view.getUint32(0, true), token); trace.push('initialize:' + token); if (!token) throw new RangeError('NULL read'); },
        };
        let completed = true; try { createNewFortManager(header, 'd/NewFort.fort', Number(row[2]), hooks); } catch (error) { if (!(error instanceof RangeError)) throw error; completed = false; }
        assert.equal(Number(completed), Number(row[4])); assert.equal(row[5], completed ? '0x0' : trace.at(-1) === 'initialize:0' ? '0x44d875' : '0x4bfbff'); assert.equal(hex(header), row[6]); assert.equal(versionView.getUint32(0, true), Number(row[7])); assert.equal(managers.map(hex).join(','), row[8]); assert.equal(trace.join(';'), row[9]);
    }
});

// 현재 Client 전역·두 handle·9개 State는 장면 소유이며 callback 재진입은 원본 관측 입력과 같다.
function replay({ initialEditor = 1, known = 1, owner = 1, spBits = 0, seed = 0xa55a6789, random254 = 0, randoms = [], mutation = 0, stateFill = 0xa5 } = {}) {
    const handle = new Uint8Array(256).fill(0xa5), other = new Uint8Array(256).fill(0xa5), core = new Uint8Array(16).fill(0xa5), states = new Uint8Array(288).fill(stateFill), trace = [], counts = new Map(), territory = new Uint8Array(120), alternate = { value: 0xabcdef01 };
    handle.set(Buffer.from('Before\0')); other.set(Buffer.from('Other\0'));
    let editor = initialEditor, localOwner = 1, otherSelected = false, randomIndex = 0; // 원본 callback이 바꾸는 현재 전역이다.
    const currentHandle = () => otherSelected ? other : handle;
    const globals = { subscriber: 123, coreActive: 0x12345678, coreSeed: seed, handle: currentHandle, editor: () => editor, playerKnown: () => known, localOwner: () => localOwner, templateOwner: () => owner };
    // 호출 이름을 기록하고, mutation 값에 따라 특정 호출 시점에 현재 선택·편집·소유자 값을 바꾼다.
    const event = (name) => {
        trace.push(name); const key = name.split(':')[0], count = (counts.get(key) ?? 0) + 1; counts.set(key, count);
        if (mutation === 1 && key === 'translate') otherSelected = true;
        if (mutation === 2 && key === 'title' && count === 1) editor = 1 - editor;
        if (mutation === 3 && key === 'sp') owner = 2;
        if (mutation === 4 && key === 'core') owner = 3;
        if (mutation === 5 && key === 'prepare' && count === 1) globals.coreSeed = (0xbbbb0000 | (globals.coreSeed & 0xffff)) >>> 0;
        if (mutation === 6 && key === 'next' && name.startsWith('next:65536') && count === 1 + Number(initialEditor === 0)) globals.coreSeed = (0x77770000 | (globals.coreSeed & 0xffff)) >>> 0;
        if (mutation === 7 && key === 'subscriber') owner = 4;
        if (mutation === 8 && key === 'money') editor = 1;
        if (mutation === 9 && key === 'state') { owner = 5; editor = 1 - editor; }
        if (mutation === 10 && key === 'config' && count === 2) otherSelected = true;
        if (mutation === 11 && key === 'register') localOwner = 3;
        if (mutation === 12 && key === 'coreWrite') globals.coreSeed = 0xdeadffff;
    };
    const common = { configure: (key, value) => event(`config:${key}:${hex(value)}`), title: () => event('title'), state: (slot) => { const result = states.subarray(slot * 32, (slot + 1) * 32); event('state:' + slot); return result; }, notify: (slot) => event('notify:' + slot) };
    const data = {
        ...common, translate: (name) => { assert.equal(name, 'Unnamed'); assert.equal(globals.subscriber, 0xffffffff); event('translate'); return Buffer.from('Unnamed'); }, registerSubscriber: () => { event('register'); globals.subscriber = 0xfedcba98; },
        sp: (slot) => { event('sp:' + slot); return floatFrom(spBits); }, addSp: (amount) => event(`addSp:${floatBits(amount)}:${localOwner}`), coreData: () => { event('core'); return core; }, coreWrite: (slot) => event('coreWrite:' + slot), prepareRandom: () => event('prepare'),
        nextRandom: (bound) => { event('next:' + bound); if (bound === 254) return random254; assert.ok(randomIndex < randoms.length); return randoms[randomIndex++]; },
        subscriber: (slot, id, value) => event(`subscriber:${slot}:${id}:${hex(cString(value))}`), territory: (slot, records) => { territory.set(records); event(`territory:${slot}:${hex(territory)}`); }, money: (slot) => event('money:' + slot),
    };
    const missing = {
        ...common, path: () => { event('path'); return 'd/NewFort.fort'; }, exists: (name) => { event('exists:' + hex(name)); return 0; }, owner: () => owner,
        manager: (slot, name, argument) => event(`manager:${slot}:${hex(name)}:${argument}`), data: () => { assert.equal(alternate.value, 0xabcdef01); event('data'); },
        subscriber: (slot) => { assert.equal(alternate.value, 1); event(`subscriberLoad:${slot}:5508212:${hex(cString(currentHandle()))}`); }, handle: () => cString(currentHandle()),
    };
    return { globals, data, missing, handle, other, core, states, territory, alternate, trace, randomIndex: () => randomIndex };
}

test('NewFort 자료1248행은 float32 SP·현재 handle/owner·0 seed 재시도·전체 상태/호출 순서가 같다', () => {
    const rows = rowsFor('new-fort-data-x86'); assert.equal(rows.length, 1248);
    for (const row of rows) { // 결과 State/handle/seed는 원본의 출력 열과 직접 비교한다.
        const randoms = row[5].split(',').map(Number), scene = replay({ initialEditor: Number(row[0]), known: Number(row[1]), spBits: Number(row[2]), seed: Number(row[3]), random254: Number(row[4]), randoms, mutation: Number(row[6]) });
        createNewFortData(scene.globals, scene.data); assert.equal(scene.randomIndex(), randoms.length); assert.equal(scene.globals.subscriber, Number(row[7])); assert.equal(hex(scene.handle.subarray(0, 16)), row[8]); assert.equal(hex(scene.other.subarray(0, 16)), row[9]); assert.equal(scene.globals.coreActive, Number(row[10])); assert.equal(hex(scene.core), row[11]); assert.equal(scene.globals.coreSeed, Number(row[12])); assert.equal(hex(scene.states), row[13]); assert.equal(hex(scene.territory), row[14]); assert.equal(scene.trace.join(';'), row[15]);
    }
});

test('파일 부재26/78관측은 State bit0·현재 owner·alternate 공개 시점·호출 순서를 보존한다', () => {
    for (const [fixture, bits, count] of [['new-fort-missing-x86', false, 26], ['new-fort-missing-bits-x86', true, 78]]) { // 두 독립 관측의 모든 행을 누락 없이 비교한다.
        const rows = rowsFor(fixture); assert.equal(rows.length, count);
        for (const row of rows) { // 부재 부모의 하위는 원본과 같은 장치 입력이며 새 manager/자료 부모를 대신 계산하지 않는다.
            const scene = replay({ owner: Number(row[0]), mutation: Number(row[1]), stateFill: bits ? Number(row[2]) : 0xa5 }); assert.equal(installMissingNewFort(scene.alternate, scene.missing), true); const out = bits ? 3 : 2;
            assert.equal(scene.alternate.value, Number(row[out])); assert.equal(hex(scene.states), row[out + 1]); assert.equal(scene.trace.join(';'), row[out + 2]);
        }
    }
    const alternate = { value: 17 }; assert.equal(installMissingNewFort(alternate, { path: () => 'existing', exists: () => -1 }), false); assert.equal(alternate.value, 17);
});
