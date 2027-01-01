// 시나리오 편집 화면의 페이지·입력·메시지·번역을 실제 맵 저장소와 임시 폴더로 검사한다. cpppj EditorScenarioScreen 시험과 같은 경우를 본다. (2026-12-31 EL-NSMAP-3)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { EditorMapStore } from '../../webpj/www/editor/editor-map-store.js';
import { EditorScenarioCommand, EditorScenarioController, isEditorScenarioCommand, SCENARIO_STAY, ScenarioPage } from '../../webpj/www/editor/editor-scenario-controller.js';
import { SCENARIO_PHRASES, scenarioLanguageName, scenarioPhrase } from '../../webpj/www/editor/editor-scenario-text.js';
import { decodeNsmap, expandNsmap, NSMAP_LANGUAGES } from '../../webpj/www/editor/nsmap-document.js';
import { displayTextCodec } from '../../webpj/www/assets/display-text.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';

const PAGES = [0, 1, 2, 4, 10, 12, 0x1000000, 0x2000000, 0x3000000, 0x3000001, 0x4000000, 0x4000002, 0x5000000]; // 새 맵에서 열 수 있는 모든 종류의 페이지다.
// 새 맵 MAP을 연 저장소와 화면을 만든다. 구역이 모두 빈 작은 지도를 쓴다.
function scene(t, language = 'korean', context = {}) {
    const s = editorFileIpcScene(t), store = new EditorMapStore(s.files, { fortPath: (name) => 'd/' + name + '.fort', editing: () => true, language: () => language, merged: () => {}, log: () => {} }), fort = Uint8Array.from([0x46, 0, ...Array.from({ length: 35 }, () => [2, 0]).flat()]);
    store.open('MAP'); store.files.work.writer().write(s.files.resolve('d/MAP.fort'), fort); store.finishOpening(); const make = (name = language) => new EditorScenarioController(store, { knownTechnology: (item) => item === 'Priest', ...context }, name), screen = make();
    const find = (page, label) => { const row = screen.page(page).find((item) => item.label.startsWith(label)); assert.ok(row, label); return row; }; // 화면에 보이는 글자로 행을 고른다.
    return { ...s, store, screen, make, find, file: path.join(s.workRoot, 'd', 'MAP.nsmap'), saved: () => decodeNsmap(fs.readFileSync(path.join(s.workRoot, 'd', 'MAP.nsmap'))) };
}

test('여섯 언어의 모든 페이지가 40행 안에 들고 게임 글꼴로 나타낼 수 있다', (t) => {
    const s = scene(t); assert.ok(Object.values(SCENARIO_PHRASES).every((row) => row.length === 6 && row.every(Boolean))); assert.equal(scenarioPhrase('Save', 'klingon'), 'Save'); assert.equal(scenarioLanguageName('klingon'), 'klingon');
    for (const language of NSMAP_LANGUAGES) { const screen = s.make(language); for (const page of PAGES) { const rows = screen.page(page); assert.ok(rows.length && rows.length <= 40); for (const row of rows) assert.ok(row.label && displayTextCodec.encode(row.label).length); } } // 언어마다 모든 페이지를 만들어 본다.
    assert.throws(() => s.screen.page(3), RangeError); assert.throws(() => s.screen.page(0x6000000), RangeError);
    for (const code of Object.values(EditorScenarioCommand)) assert.ok(isEditorScenarioCommand(code)); assert.ok(!isEditorScenarioCommand(EditorScenarioCommand.Open - 1) && !isEditorScenarioCommand(EditorScenarioCommand.Action + 1)); // 확장 명령만 기존 관문을 지난다.
});

test('첫 화면은 로컬 플레이어와 사제 배치를 구별하고 고정 필드는 원시 값을 입력 초기값으로 쓴다', (t) => {
    const s = scene(t, 'korean', { localOwner: 3 }), asked = [], rows = s.screen.page(0, (owner) => { asked.push(owner); return owner === 2; }); assert.deepEqual(asked, [1, 2, 4, 5, 6, 7, 8]);
    assert.equal(rows.find((row) => row.parameter === 13).enabled, false); assert.ok(rows.some((row) => row.label === 'AI 2 (사제 있음)')); assert.ok(rows.some((row) => row.label === '파일: MAP.nsmap' && !row.enabled)); assert.ok(!s.screen.dirty());
    assert.equal(s.screen.edit(4).initial, '5000'); assert.equal(s.screen.apply(4, '5000'), SCENARIO_STAY); assert.ok(!s.screen.dirty()); s.screen.apply(0x205, '1'); s.screen.apply(69, '3'); s.screen.inherit(69); assert.equal(s.screen.edit(69).initial, ''); assert.throws(() => s.screen.inherit(4), TypeError);
});

test('만든 승리 메시지와 번역이 저장된 파일에 남고 지우면 모든 언어에서 없어진다', (t) => {
    const s = scene(t), { screen, find } = s; assert.equal(screen.apply(4, '9000'), SCENARIO_STAY); assert.equal(screen.apply(0, '첫 섬'), SCENARIO_STAY); assert.ok(screen.dirty());
    const message = screen.act(find(ScenarioPage.Condition, '승리').parameter); assert.equal(message, ScenarioPage.Message + 256); assert.ok(!find(ScenarioPage.Condition, '승리').enabled); const item = find(message, '본문').parameter; assert.equal(screen.apply(find(item, '문구 편집').parameter, '<h2>이겼습니다</h2>'), item);
    screen.act(find(4, '편집: English').parameter); assert.equal(screen.language, 'english'); screen.apply(find(item, '문구 편집').parameter, '<h2>You win</h2>'); const button = find(message, '버튼').parameter; assert.throws(() => screen.apply(find(button, '문구 편집').parameter, 'a,b'), { message: scenarioPhrase('Rejected', 'korean') });
    assert.equal(screen.act(find(ScenarioPage.Button + 1, '지식 보기').parameter), message); screen.save(); assert.ok(!screen.dirty()); const saved = s.saved(), korean = expandNsmap(saved, 'korean'), english = expandNsmap(saved, 'english');
    assert.ok(korean.includes('[Succeeded][BadTeamDead]\n<h2>이겼습니다</h2>\n$Button=미션 나가기,MissionAbort,1\n$Button=Review Knowledge,ShowTechnology,55\n')); assert.ok(english.includes('<h2>You win</h2>') && english.includes('title="MAP"') && korean.includes('title="첫 섬"') && korean.includes('myStartMoney="9000"'));
    assert.equal(screen.act(find(message, '모든 언어에서 삭제').parameter), ScenarioPage.List); screen.save(); assert.ok(!expandNsmap(s.saved(), 'korean').includes('Succeeded'));
});

test('입력으로 만든 메시지는 그 화면으로 이어지고 거부 이유는 화면 언어로 나온다', (t) => {
    const s = scene(t, 'german'), { screen, find } = s, input = (label) => find(ScenarioPage.Condition, label).parameter, phrase = (name) => ({ message: scenarioPhrase(name, 'german') });
    const timed = screen.apply(input(scenarioPhrase('Seconds', 'german')), '090'); assert.equal(timed, ScenarioPage.Message + 256); assert.match(screen.page(timed)[0].label, /90/u); assert.equal(screen.apply(input(scenarioPhrase('Named', 'german')), 'Hint_1'), ScenarioPage.Message + 512); assert.ok(screen.document.scenario.includes('[@90]\n') && screen.document.scenario.includes('[Hint_1]\n'));
    assert.throws(() => screen.apply(input(scenarioPhrase('Seconds', 'german')), '0'), phrase('Invalid')); assert.throws(() => screen.apply(input(scenarioPhrase('Named', 'german')), 'a b'), phrase('Invalid')); assert.throws(() => screen.apply(5, 'Nothing'), phrase('Invalid')); assert.throws(() => screen.apply(64, 'x'.repeat(40)), phrase('TooLong'));
    const body = find(ScenarioPage.Item, scenarioPhrase('EditText', 'german')).parameter; assert.throws(() => screen.apply(body, 'x'.repeat(1001)), phrase('TooLong')); assert.throws(() => screen.apply(body, '[Header]'), phrase('Rejected')); screen.apply(body, Array.from({ length: 7 }, () => 'y'.repeat(1000)).join('\n')); assert.equal(screen.edit(find(ScenarioPage.Item, scenarioPhrase('EditText', 'german')).parameter).initial.length, 7006);
});

test('저장 충돌이면 고친 내용이 화면에 남고 파일을 되돌리면 다시 저장된다', (t) => {
    const s = scene(t), before = fs.readFileSync(s.file); s.screen.apply(4, '9876'); fs.writeFileSync(s.file, Buffer.concat([before, Buffer.from('\n')])); assert.throws(() => s.screen.save(), { code: 'changedOutside' }); assert.ok(s.screen.dirty()); assert.equal(s.screen.edit(4).initial, '9876');
    fs.writeFileSync(s.file, before); s.screen.save(); assert.ok(!s.screen.dirty()); assert.match(expandNsmap(s.saved(), 'english'), /myStartMoney="9876"/u); assert.match(s.screen.page(0).at(-2).label, /^저장$/u);
});
