// 22차 편집 맵 저장소와 목록을 실제 메인 파일 장치·IPC·임시 폴더로 검사한다. 게임 창은 열지 않는다. cpppj EditorMapStoreTests와 같은 경우를 본다. (2026-12-31 EL-NSMAP-2)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { EditorMapStore } from '../../webpj/www/editor/editor-map-store.js';
import { createNsmapDocument, decodeNsmap, encodeNsmap, expandNsmap } from '../../webpj/www/editor/nsmap-document.js';
import { ScenarioDocument } from '../../webpj/www/editor/scenario-document.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';

const ENGLISH = '[Header]\r\ntitle="Old"\r\nmyStartMoney=100\r\n[A.]\r\nHello\r\n$Button=Go!,DoNothing,0\r\n[END]\r\n'; // 기존 영어 대본이다.
const GERMAN = '[Header]\r\ntitle="Alt"\r\nmyStartMoney=999\r\n[A.]\r\nHallo\r\n$Button=Los!,DoNothing,0\r\n[END]\r\n'; // 자금이 다른 기존 독일어 대본이다.
// 구역 35개가 있는 작은 지도다. 4번 지도 구역과 10번 자금 구역만 바꿀 수 있다.
function fort(chaff, money = 0) { return Uint8Array.from([0x46, 0, ...Array.from({ length: 35 }, (_, index) => { const body = index === 0 ? new Array(6).fill(0) : index === 1 ? [0, ...new Array(16).fill(0), 2, ...new Array(10).fill(0)] : index === 4 ? [chaff] : index === 10 ? [money, 0, 0, 0] : []; return [body.length + 2, 0, ...body]; }).flat()]); }
// 게임 폴더와 사용자 폴더가 있는 한 벌의 저장소다.
function scene(t) {
    const base = editorFileIpcScene(t), state = { editing: true, merged: 0 }, game = (name) => path.join(base.sourceRoot, 'd', name), user = (name) => path.join(base.workRoot, 'd', name);
    const store = new EditorMapStore(base.files, { fortPath: (name) => 'd/' + name + '.fort', editing: () => state.editing, language: () => 'korean', merged: () => { state.merged++; }, log: () => {} }), work = store.files.work;
    const put = (file, bytes) => { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, bytes); }; // 시험 자료를 실제 파일로 둔다.
    fs.rmSync(path.join(base.sourceRoot, 'd'), { recursive: true, force: true });
    return { ...base, state, store, work, game, user, put, write: (name, bytes) => work.writer().write(base.files.resolve('d/' + name), bytes), userFiles: () => fs.existsSync(user('')) ? fs.readdirSync(user('')).sort() : [], saved: (name) => decodeNsmap(fs.readFileSync(user(name))) };
}

test('기존 맵은 열기만 해서는 파일이 생기지 않고 지도가 바뀌거나 저장할 때 nsmap이 생긴다', (t) => {
    const s = scene(t), { store } = s; s.put(s.game('OLD.fort'), fort(1)); s.put(s.game('OLD.english'), ENGLISH); s.put(s.game('OLD.german'), GERMAN);
    store.open('OLD'); assert.ok(!store.stored && store.document.texts.has('german')); s.write('OLD.fort', fort(1, 7)); store.finishOpening(); s.write('OLD.fort', fort(1, 9)); assert.deepEqual(s.userFiles(), []); store.throwFailure();
    s.write('OLD.fort', fort(2, 9)); store.throwFailure(); assert.deepEqual(s.userFiles(), ['OLD.nsmap']); assert.equal(s.state.merged, 1);
    const saved = s.saved('OLD.nsmap'); assert.deepEqual(saved.fort, fort(2, 9)); assert.match(expandNsmap(saved, 'german'), /myStartMoney=100[^]*Hallo/u); assert.deepEqual(new Uint8Array(fs.readFileSync(s.game('OLD.fort'))), fort(1));
    s.write('OLD.fort', fort(3)); assert.deepEqual(s.saved('OLD.nsmap').fort, fort(3)); assert.equal(s.state.merged, 1); store.close(); store.open('OLD'); assert.ok(store.stored); store.close();
    fs.rmSync(s.user('OLD.nsmap')); store.open('OLD'); assert.ok(!store.stored); assert.deepEqual(store.document.fort, fort(1)); store.finishOpening(); store.save(); assert.deepEqual(s.saved('OLD.nsmap').fort, fort(1)); // 지우면 기존 맵이 다시 열린다.
});

test('새 맵은 여는 순간 기본 시나리오가 든 파일 하나만 생기고 대본 없는 맵도 같은 시나리오로 시작한다', (t) => {
    const s = scene(t); s.store.open('NEW'); s.write('NEW.fort', fort(1)); assert.deepEqual(s.userFiles(), []); s.store.finishOpening(); assert.deepEqual(s.userFiles(), ['NEW.nsmap']);
    const saved = s.saved('NEW.nsmap'); assert.deepEqual(saved.fort, fort(1)); assert.equal(saved.texts.get('english').get('title'), 'NEW'); assert.match(expandNsmap(saved, 'korean'), /myStartMoney=5000/u);
    s.put(s.game('BARE.fort'), fort(1)); s.store.open('BARE'); assert.equal(s.store.document.texts.get('english').get('title'), 'BARE');
});

test('같은 이름은 목록에 한 번만 나오고 손상되거나 새 버전이면 기존 맵을 대신 열지 않는다', (t) => {
    const s = scene(t), bytes = encodeNsmap(createNsmapDocument({ fort: fort(5), scenario: '[A.]', texts: new Map([['english', new Map()]]) })); for (const name of ['AAA', 'MMM', 'ZZZ']) s.put(s.game(name + '.fort'), fort(1)); // 기존 맵 세 개다.
    s.put(s.user('mmm.nsmap'), bytes); s.put(s.user('NEW.nsmap'), bytes); s.put(s.user('ZZZ.nsmap'), '{broken'); s.put(s.user('ZZZ2.nsmap'), encodeNsmap(createNsmapDocument({ fort: Uint8Array.of(0x46, 0, 2, 0), scenario: '[A.]', texts: new Map([['english', new Map()]]) }))); const warn = console.warn; console.warn = () => {}; t.after(() => { console.warn = warn; });
    const rows = s.device.list({}).rows; assert.deepEqual(rows.map((row) => row.name.toUpperCase()), ['AAA', 'MMM', 'NEW', 'ZZZ', 'ZZZ2']); assert.match(rows[3].label, /CORRUPT/u); assert.match(rows[4].label, /CORRUPT/u); // 구역이 모자란 지도도 목록 전체를 막지 않는다.
    assert.deepEqual(s.store.readForList('d/MMM.fort'), fort(5)); assert.deepEqual(s.store.readForList('d/AAA.fort'), fort(1)); assert.notDeepEqual(s.store.readForList('d/ZZZ.fort'), fort(1));
    assert.throws(() => s.store.check('ZZZ'), { code: 'badJson' }); assert.throws(() => s.store.open('ZZZ'), { code: 'badJson' }); assert.throws(() => s.store.check('ZZZ2'), { code: 'badMap' }); assert.ok(!s.store.active); s.put(s.user('NEW.nsmap'), new TextDecoder().decode(bytes).replace('"formatVersion": 1', '"formatVersion": 2')); assert.throws(() => s.store.check('NEW'), { code: 'newerVersion' }); s.store.check('AAA');
    assert.ok(s.store.taken('aaa') && s.store.taken('NEW') && s.store.takenPath('C:\\x\\d\\NEW.fort') && !s.store.taken('FREE')); assert.ok(s.device.list({ listMode: 0 }).rows.every((row) => row.name.toUpperCase() !== 'NEW')); // 멀티플레이 요새 목록은 nsmap을 보지 않는다.
});

test('다른 이름으로 저장하면 새 파일만 생기고 원래 맵은 그대로다', (t) => {
    const s = scene(t), { store } = s; store.open('ONE'); s.write('ONE.fort', fort(1)); store.finishOpening(); const before = fs.readFileSync(s.user('ONE.nsmap'));
    const rename = () => { s.write('ONE.fort', fort(8)); s.write('TWO.fort', fort(8)); s.work.remove(s.files.resolve('d/ONE.fort')); }; assert.throws(() => store.saveAs('one', null, rename), { code: 'nameTaken' });
    assert.throws(() => store.saveAs('TWO', null, () => { throw new Error('이름 변경 실패'); }), /이름 변경 실패/u); assert.equal(store.name, 'ONE'); // 이름을 바꾸지 못하면 원래 맵으로 돌아온다.
    store.saveAs('TWO', null, rename); assert.equal(store.name, 'TWO'); assert.deepEqual(s.saved('TWO.nsmap').fort, fort(8)); assert.deepEqual(fs.readFileSync(s.user('ONE.nsmap')), before); assert.deepEqual(s.userFiles(), ['ONE.nsmap', 'TWO.nsmap']);
});

test('Test Battle의 지도는 저장하지 않고 다른 프로그램이 바꾼 파일은 덮어쓰지 않는다', (t) => {
    const s = scene(t), { store } = s, file = s.files.resolve('d/MAP.fort'); store.open('MAP'); s.write('MAP.fort', fort(1)); store.finishOpening(); s.state.editing = false; s.write('MAP.fort', fort(4)); assert.deepEqual(s.saved('MAP.nsmap').fort, fort(1)); s.state.editing = true;
    assert.deepEqual(s.work.tryRead(file), fort(1)); assert.equal(s.work.existsReadable(file), 5); assert.equal(s.work.exists(file), true); assert.equal(s.work.readOnly(file), false); s.work.writer().permissions(file, 0x180); s.work.remove(file); assert.ok(fs.existsSync(s.user('MAP.nsmap')));
    const other = s.saved('MAP.nsmap'); other.texts.get('english').set('title', 'Changed'); const bytes = encodeNsmap(other); s.put(s.user('MAP.nsmap'), bytes); s.write('MAP.fort', fort(6)); assert.throws(() => store.throwFailure(), { code: 'changedOutside' }); assert.throws(() => store.save(), { code: 'changedOutside' }); assert.deepEqual(new Uint8Array(fs.readFileSync(s.user('MAP.nsmap'))), bytes);
    store.close(); s.write('MAP.fort', fort(7)); assert.deepEqual(new Uint8Array(fs.readFileSync(s.user('MAP.fort'))), fort(7)); assert.deepEqual(new Uint8Array(fs.readFileSync(s.user('MAP.nsmap'))), bytes); // 멀티플레이 요새의 저장이다.
});

test('미션은 지도와 대본을 같은 파일에서 읽고 도중에 파일이 바뀌어도 처음 내용을 쓴다', (t) => {
    const s = scene(t), { store } = s; s.put(s.game('OLD.fort'), fort(1)); s.put(s.game('OLD.english'), ENGLISH); store.open('MAP'); s.write('MAP.fort', fort(2)); store.finishOpening(); const read = store.testReader(), raw = (bytes, key) => ScenarioDocument.fromBytes(Uint8Array.from(bytes)).raw(key);
    assert.deepEqual(read('d/MAP.fort'), fort(2)); assert.equal(raw(read('D\\MAP.korean'), 'title'), 'MAP'); s.write('MAP.fort', fort(3)); assert.deepEqual(read('D\\MAP.fort'), fort(2)); assert.deepEqual(store.testReader()('d/MAP.fort'), fort(3));
    assert.deepEqual(new Uint8Array(read('d/OLD.fort')), fort(1)); assert.equal(raw(read('d/OLD.korean'), 'title'), 'Old'); assert.equal(read('d/NONE.fort'), null); let asked = 0; const mission = store.missionReader(() => { asked++; return null; });
    assert.ok(mission('d/MAP.german')); assert.equal(asked, 0); assert.equal(mission('d/MAP.gif'), null); assert.equal(mission('d/OLD.fort'), null); assert.equal(asked, 2); assert.ok(store.hasMission('map') && !store.hasMission('OLD')); s.put(s.user('BAD.nsmap'), '{'); assert.throws(() => mission('d/BAD.fort'), { code: 'badJson' });
});
