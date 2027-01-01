// 웹 판의 메모리 맵 파일 장치와 편집 맵 저장소, 불러온 파일의 이름 규칙을 본다.
// 사용: node --test tests/memory-map-files.test.mjs. 저장소의 경우는 elecpj/tests/editor-map-store.test.mjs와 같은 규칙을 따른다. (2027-01-01 WB04-E3090, WB-CMAP-3)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { EditorMapStore } from '../www/editor/editor-map-store.js';
import { createNsmapDocument, decodeNsmap, encodeNsmap, expandNsmap, NsmapError } from '../www/editor/nsmap-document.js';
import { ABSENT_SAVED_STATE, MemoryMapFiles } from '../www/platform/memory-map-files.js';
import { mapNameFromFile } from '../www/platform/web-editor.js';

const SAMPLES = new URL('../../shared/nsmap/', import.meta.url); // 세 판본이 함께 쓰는 표본이다.
// 구역 35개가 있는 작은 지도다. value는 지도 구역을, money는 저장할 때마다 바뀌는 자금 구역을 정한다.
function fort(value, money = 0) { return Uint8Array.from([0x46, 0, ...Array.from({ length: 35 }, (_, index) => { const body = index === 0 ? new Array(6).fill(0) : index === 4 ? [value] : index === 10 ? [money] : [0]; return [body.length + 2, 0, ...body]; }).flat()]); }
// 메모리 장치를 쓰는 저장소 한 벌이다.
function scene() {
    const memory = new MemoryMapFiles(), state = { editing: true }, raw = memory.files();
    const store = new EditorMapStore(raw, { fortPath: (name) => '\\D\\' + name + '.fort', editing: () => state.editing, language: () => 'korean', merged: () => {}, log: () => {} });
    return { memory, raw, state, store, write: (name, bytes) => store.files.work.writer().write(raw.resolve('d/' + name), bytes), saved: (name) => decodeNsmap(memory.read('d/' + name + '.nsmap')) };
}

test('메모리 파일은 대소문자와 구분자를 가리지 않고 찾으며 바이트를 따로 보관한다', () => {
    const files = new MemoryMapFiles(), bytes = Uint8Array.of(1, 2, 3), { work, peek, source, deleted } = files.files(); files.put('\\D\\My Map.nsmap', bytes); bytes[0] = 9;
    const path = files.resolve('d/my map.nsmap'); assert.equal(files.resolve(path), path); assert.deepEqual([...files.read('d/MY MAP.nsmap')], [1, 2, 3]); files.read('d/my map.nsmap')[0] = 7; assert.equal(files.read('d/my map.nsmap')[0], 1); // 넣은 쪽과 꺼낸 쪽의 수정이 번지지 않는다.
    files.put('d/my map.nsmap', Uint8Array.of(4)); assert.deepEqual(files.paths(), ['/netstorm-maps/D/My Map.nsmap']); assert.deepEqual([...peek('d/My Map.nsmap')], [4]); assert.deepEqual([...source.tryRead('d/My Map.nsmap')], [4]); // 처음 쓴 표기가 남는다.
    assert.equal(work.existsReadable('d/my map.nsmap'), 5); assert.equal(work.existsReadable('d/other.nsmap'), 0); assert.equal(work.readOnly('d/my map.nsmap'), false); assert.throws(() => work.readOnly('d/other.nsmap'), /편집 파일이 없습니다/); assert.equal(deleted('d/other.nsmap'), false);
    work.writer().write('d/my map.nsmap', Uint8Array.of(8, 8)); work.writer().write('d/my map.nsmap', Uint8Array.of(5)); assert.deepEqual([...work.read('d/my map.nsmap')], [5, 8]); // 원본 Template 저장처럼 뒷부분을 남긴다.
    work.prepare('d/my map.nsmap', Uint8Array.of(1)); assert.deepEqual([...work.read('d/my map.nsmap')], [5, 8]); assert.equal(work.remove('D/MY MAP.NSMAP'), true); assert.equal(work.remove('d/my map.nsmap'), false); assert.equal(work.tryRead('d/my map.nsmap'), null);
    files.put('d/a.nsmap', bytes); files.clear(); assert.deepEqual(files.paths(), []);
});

test('메모리 파일은 폴더 밖과 쓸 수 없는 이름, 너무 큰 내용을 거부한다', () => {
    const files = new MemoryMapFiles();
    for (const path of ['', '../x', 'd/../../x', 'd/a:b', 'd/a*', 'd/a.', 'd/a ', 'd/a\u0001', 'd/a\0', null]) assert.throws(() => files.resolve(path), undefined, String(path)); // 데스크톱 장치가 거부하는 이름들이다.
    assert.throws(() => files.put('d/a', 'text'), TypeError); assert.throws(() => files.put('d/a', new Uint8Array(16 * 1024 * 1024 + 1)), TypeError); assert.throws(() => files.put('/', new Uint8Array(1)), /이름이 없습니다/);
    assert.equal(ABSENT_SAVED_STATE.exists(), 0); assert.equal(ABSENT_SAVED_STATE.remove(), -1); assert.throws(() => ABSENT_SAVED_STATE.open(), /저장 상태가 없습니다/);
});

test('편집 맵 저장소는 메모리에서도 새 맵·저장·다른 이름·Test Battle 규칙을 지킨다', () => {
    const s = scene(), { store } = s; store.open('NEW'); s.write('NEW.fort', fort(1)); assert.deepEqual(s.memory.paths(), []); store.finishOpening(); assert.deepEqual(s.memory.paths(), ['/netstorm-maps/D/NEW.nsmap']);
    assert.deepEqual(s.saved('NEW').fort, fort(1)); assert.match(expandNsmap(s.saved('NEW'), 'korean'), /myStartMoney=5000/u); s.write('NEW.fort', fort(1, 9)); assert.deepEqual(s.saved('NEW').fort, fort(1)); s.write('NEW.fort', fort(2)); store.throwFailure(); assert.deepEqual(s.saved('NEW').fort, fort(2)); // 자금만 바뀐 지도는 저장하지 않는다.
    s.state.editing = false; s.write('NEW.fort', fort(3)); s.state.editing = true; assert.deepEqual(s.saved('NEW').fort, fort(2)); // 전투 중의 지도는 저장하지 않는다.
    assert.throws(() => store.saveAs('new', null, () => {}), { code: 'nameTaken' }); store.saveAs('TWO', null, () => { s.write('TWO.fort', fort(4)); }); assert.deepEqual(s.saved('TWO').fort, fort(4)); assert.deepEqual(s.saved('NEW').fort, fort(2)); assert.ok(store.taken('two') && store.takenPath('/netstorm-maps/d/NEW.fort') && !store.taken('FREE'));
    store.close(); s.memory.clear(); assert.equal(store.taken('NEW'), false); // 새로 시작하면 앞선 이름을 다시 쓸 수 있다.
});

test('표시한 뒤의 변경만 알리고 저장할 때마다 바뀌는 난수는 변경으로 보지 않는다', () => {
    const map = ({ ground = 1, money = 0, seed = 0, region = 0 } = {}) => Uint8Array.from([0x46, 0, ...Array.from({ length: 35 }, (_, index) => { const body = index === 0 ? new Array(6).fill(0) : index === 4 ? [ground] : index === 6 ? Array.from({ length: 120 }, (_, at) => at === 3 ? seed : at === 7 ? region : 0) : index === 10 ? [money] : [0]; return [body.length + 2, 0, ...body]; }).flat()]);
    const s = scene(), { store } = s; store.open('MARK'); s.write('MARK.fort', map()); store.finishOpening(); const mark = store.mark(), paths = s.memory.paths(); assert.equal(store.changedSince(mark), false);
    s.write('MARK.fort', map({ money: 7, seed: 99 })); assert.equal(store.changedSince(mark), false); // 자금과 없는 섬의 씨앗은 새 난수일 뿐이다.
    for (const change of [{ ground: 2 }, { region: 3 }]) { s.write('MARK.fort', map(change)); assert.equal(store.changedSince(mark), true); s.write('MARK.fort', map()); assert.equal(store.changedSince(mark), false); } // 되돌리면 바뀐 것이 없다.
    const document = { ...store.document, texts: new Map([...store.document.texts].map(([language, table]) => [language, new Map(table)])) }; document.texts.get('english').set('title', '새 제목'); store.saveScenario(document); assert.equal(store.changedSince(mark), true); assert.equal(store.changedSince(store.mark()), false); // 시나리오와 번역의 글자도 본다.
    assert.deepEqual(s.memory.paths(), paths); store.close(); assert.equal(store.changedSince(mark), false); assert.throws(() => store.mark(), /열어 둔 편집 맵이 없습니다/);
});

test('불러온 공통 표본은 그대로 열리고 잘못된 표본은 정한 오류로 거부된다', () => {
    const names = (folder) => fs.readdirSync(new URL(folder + '/', SAMPLES)).filter((name) => name.endsWith('.nsmap')), put = (s, folder, name) => s.memory.put('d/' + name, new Uint8Array(fs.readFileSync(new URL(folder + '/' + name, SAMPLES))));
    for (const name of names('valid')) { // 지도 구역이 모자란 표본은 형식 시험용이므로 여는 쪽에서 badMap이 된다.
        const s = scene(), stem = name.slice(0, -6); put(s, 'valid', name);
        try { s.store.check(stem); s.store.open(stem); assert.equal(s.store.stored, true); } catch (error) { assert.equal(error.code, 'badMap', name); }
    }
    const s = scene(); s.memory.put('d/full.nsmap', encodeNsmap(createNsmapDocument({ fort: fort(5), scenario: '[A.]', texts: new Map([['english', new Map()]]) }))); s.store.check('full'); s.store.open('full'); assert.deepEqual(s.store.document.fort, fort(5));
    for (const name of names('invalid')) { const t = scene(); put(t, 'invalid', name); assert.throws(() => t.store.check(name.slice(0, -6)), NsmapError, name); } // 어떤 잘못된 파일도 다른 종류의 오류로 새지 않는다.
});

test('파일 이름은 맵 이름 창이 받는 글자만 남긴다', () => {
    for (const [file, name] of [['MYMAP.nsmap', 'MYMAP'], ['MYMAP (1).nsmap', 'MYMAP'], ['my_map 2.NSMAP', 'my_map 2'], ['a.b-c.nsmap', 'a b c'], ['한글맵.nsmap', 'MyMap'], ['한글 12.nsmap', '12'], ['.nsmap', 'MyMap'], ['C:\\x\\Deep.nsmap', 'Deep'], ['x'.repeat(60) + '.nsmap', 'x'.repeat(39)]]) assert.equal(mapNameFromFile(file), name, file); // 브라우저가 붙인 번호는 뗀다.
});
