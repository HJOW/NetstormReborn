// 실제 원본 fort와 독립 섹션 읽기로 분류/목록의 Template·State 연결을 검증한다. 원본 파일에는 쓰지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { SoloMapCatalog, SoloMapFileSpec } from '../../webpj/www/editor/solo-map-catalog.js';
import { createSoloMapListState } from '../../webpj/www/editor/raw-solo-map-list.js';

// 전체 지형 파서/제품 메타를 사용하지 않고 고정35개 길이 레코드만 읽는다.
function sections(bytes) {
    assert.equal(bytes[0], 70); const result = []; let position = 2;
    for (let index = 0; index < 35; index++) { // 원시 State/Subscriber의 독립 기대 입력을 얻는다.
        const length = bytes.readUInt16LE(position); assert.ok(length >= 2 && position + length <= bytes.length); result.push(bytes.subarray(position + 2, position + length)); position += length;
    }
    return result;
}
// 메타 조회가 해석할 필요 없는 Chaff/TypeNames는 일부러 불완전하게 둔 명시 입력이다.
function fileImage(state) {
    const parts = [Buffer.from([70, 0])];
    for (let index = 0; index < 35; index++) { // Subscriber·State 이외에는 월드가 없어도 목록을 읽어야 한다.
        const data = index === 0 ? Buffer.from([1, 0, 0, 0, 2, 0, 77, 101]) : index === 1 ? Buffer.from(state) : index === 4 || index === 7 ? Buffer.from([255]) : Buffer.alloc(0), length = Buffer.alloc(2); length.writeUInt16LE(data.length + 2); parts.push(length, data);
    }
    return Buffer.concat(parts);
}
// 외부 입력만 공급한다. 분류·flags·캐시의 기대 결과는 제품에 공급하지 않는다.
function effects(files, { allocation = () => {}, spec = new SoloMapFileSpec() } = {}) {
    return { pathSpec: (key, name) => `${key}/${name}.fort`, fileSpecKey: () => spec.current(), enumeratePaths: () => [...files.keys()].map((name) => `d/${name}.fort`),
        readFile: (file) => files.get(file.split('/').at(-1).slice(0, -5)) ?? null, mayEditMissions: () => 0, typeCount: () => 188, allocationBytes: (bytes) => { allocation(); bytes.fill(0xa7); }, userName: () => 'mE', translate: (text) => text };
}

test('보호 원본의 모든 loose fort 종류를 독립 State+17과 대조하고 읽기 전후 바이트가 같다', () => {
    const directory = new URL('../../assets/original-maps/d/', import.meta.url), files = new Map(), expected = new Map();
    for (const name of fs.readdirSync(directory).filter((value) => /\.fort$/iu.test(value))) { // 실제 파일들은 읽기만 하며 경로를 생성/수정하지 않는다.
        const bytes = fs.readFileSync(new URL(name, directory)), raw = sections(bytes), stem = name.slice(0, -5); files.set(stem, bytes); expected.set(stem, raw[1][17] ?? 0);
    }
    assert.ok(files.size > 0); assert.equal(expected.get('TEST01'), 2);
    const catalog = new SoloMapCatalog(effects(files), { state: createSoloMapListState({ limit: 0x7fffffff }) });
    try {
        for (const [name, kind] of expected) assert.equal(catalog.kind(name), kind, name); // 모든 실제 원본 종류를 독립 기대 값으로 확인한다.
        const editNames = [...expected].filter(([, kind]) => kind === 2).map(([name]) => name); assert.equal(catalog.refresh(2), editNames.length);
        assert.deepEqual(catalog.cached.names.slice(0, editNames.length), editNames);
        for (const [name, bytes] of files) assert.deepEqual(fs.readFileSync(new URL(name + '.fort', directory)), bytes); // 원본은 조회 뒤에도 같은 바이트다.
    } finally { catalog.dispose(); }
});

test('빈/짧은 State는 원본 getter로 따로 생성·확장하고 전체 지형 해석 없이 메타를 읽는다', () => {
    const edit = new Uint8Array(28); edit[17] = 2; let allocations = 0;
    const files = new Map([['empty', fileImage([])], ['short', fileImage([0])], ['edit', fileImage(edit)]]), devices = effects(files, { allocation: () => allocations++ }), catalog = new SoloMapCatalog(devices);
    try {
        assert.equal(catalog.kind('empty'), 0); assert.equal(allocations, 1); assert.equal(catalog.kind('short'), 0); assert.equal(allocations, 1); assert.equal(catalog.kind('edit'), 2);
        assert.equal(catalog.refresh(0), 2); assert.equal(allocations, 3); assert.deepEqual(catalog.cached.names.slice(0, 2), ['empty', 'short']); assert.deepEqual(catalog.cached.flags.slice(0, 2), [2, 0]);
        assert.equal(catalog.row(0, '', 'EMPTY').label, 'empty (~rCORRUPT~.)'); assert.throws(() => catalog.kind('missing'), /State/u);
        devices.mayEditMissions = () => 1; // 이미 빌린 함수 표는 catalog 생성 시 확정되므로 새 catalog에 명시 제공한다.
        catalog.invalidate(); assert.equal(catalog.refresh(2), 1);
    } finally { catalog.dispose(); }
});

test('파일 키는 같은9바이트이며 분류 뒤 바뀐 키를 메타 읽기에서 다시 조회한다', () => {
    const spec = new SoloMapFileSpec(), same = spec.bytes, first = new Uint8Array(28), second = new Uint8Array(28), trace = []; first[17] = 2; second[17] = 1; second[0] = 1;
    spec.selectSolo(); assert.equal(same, spec.bytes); assert.equal(spec.current(), 'SOLOSpec'); spec.selectFort(); assert.equal(same[8], 0);
    const devices = effects(new Map([['map', fileImage(first)]]), { spec }); devices.pathSpec = (key, name) => { trace.push(key); return key + '/' + name + '.fort'; };
    devices.readFile = (file) => { if (file.startsWith('fortSpec/')) { spec.selectSolo(); return fileImage(first); } return fileImage(second); };
    const catalog = new SoloMapCatalog(devices);
    try { assert.equal(catalog.refresh(2), 1); assert.deepEqual(trace, ['fortSpec', 'fortSpec', 'SOLOSpec']); assert.equal(catalog.cached.flags[0], 2); trace.length = 0; assert.equal(catalog.refresh(99), 1); assert.deepEqual(trace, []); }
    finally { catalog.dispose(); }
});

test('첫 점 기준 이름·긴 한글 이름·명시 서명 오류와 미션 편집 필터를 보존한다', () => {
    const mapState = new Uint8Array(28), mission = new Uint8Array(28); mapState[17] = 2; mission[17] = 1;
    const longName = '아주 긴 맵'.repeat(80), files = new Map([['map', fileImage(mapState)], [longName, fileImage(mapState)], ['mission', fileImage(mission)]]); let mayEdit = 0;
    const devices = effects(files); devices.enumeratePaths = () => ['d/map.extra.fort', `d/${longName}.fort`, 'd/mission.fort']; devices.mayEditMissions = () => mayEdit;
    const catalog = new SoloMapCatalog(devices);
    try {
        assert.equal(catalog.refresh(2), 2); assert.deepEqual(catalog.cached.names.slice(0, 2), ['map', longName]); assert.equal(catalog.row(1).label, longName);
        mayEdit = 1; catalog.invalidate(); assert.equal(catalog.refresh(2), 3); assert.equal(catalog.cached.names[2], 'mission');
        files.set('broken', Buffer.from([0, 1, 2])); assert.throws(() => catalog.kind('broken'), (error) => /broken/u.test(error.message) && error.cause instanceof Error);
    } finally { catalog.dispose(); }
});
