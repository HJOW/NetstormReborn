// 시나리오 편집 웹 창이 쓰는 입구가 게임 안 화면과 같은 파일을 만드는지 견준다. 목록 규칙과 여섯 언어 문구도 본다. (2027-01-01 EL-E3095, EL-PANEL-1)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import test from 'node:test';
import { EditorMapStore } from '../../webpj/www/editor/editor-map-store.js';
import { EditorScenarioController, ScenarioPage } from '../../webpj/www/editor/editor-scenario-controller.js';
import { EditorScenarioModel } from '../../webpj/www/editor/editor-scenario-model.js';
import { SCENARIO_PANEL_PHRASES } from '../../webpj/www/editor/scenario-panel-text.js';
import { PANEL_TABLES, panelPhrase, skirmishPhrase } from '../../webpj/www/ui/web-panel-text.js';
import { abilityOn, hasTechnology, isAllowed, setAbility, setAllowed, setAlly, splitList, toggleTechnology } from '../../webpj/www/editor/scenario-lists.js';
import { convertNsmap, decodeNsmap, encodeNsmap, normalizeNsmapNewlines, NSMAP_LANGUAGES } from '../../webpj/www/editor/nsmap-document.js';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';

const root = path.resolve(import.meta.dirname, '../..'); // 저장소 루트다.
const KNOWN = new Set(['bulf', 'sunarcher', 'suncannon', 'rainfence', 'outpost', 'bombheal']); // 시험에서 아는 유닛이다.
// 빈 지도의 새 맵을 연 저장소다. make는 같은 파일에서 시작하는 제어기를 따로 만든다.
function scene(t, language = 'korean') {
    const s = editorFileIpcScene(t), store = new EditorMapStore(s.files, { fortPath: (name) => 'd/' + name + '.fort', editing: () => true, language: () => language, merged: () => {}, log: () => {} }), fort = Uint8Array.from([0x46, 0, ...Array.from({ length: 35 }, () => [2, 0]).flat()]);
    store.open('MAP'); store.files.work.writer().write(s.files.resolve('d/MAP.fort'), fort); store.finishOpening(); return { store, make: () => new EditorScenarioController(store, { knownTechnology: (name) => KNOWN.has(name.toLowerCase()) }, language) };
}
// 게임 안 화면에서 글자로 시작하는 행이다.
const row = (screen, page, label) => { const found = screen.page(page).find((item) => item.label.startsWith(label)); assert.ok(found, label); return found.parameter; };

test('같은 값을 넣으면 게임 안 화면과 웹 창이 같은 nsmap을 만든다', (t) => {
    const s = scene(t), menu = s.make(), panel = s.make(), same = (what) => assert.deepEqual(encodeNsmap(panel.document), encodeNsmap(menu.document), what);
    for (const [field, name, value] of [[0, 'title', '첫 "섬" {1}'], [4, 'myStartMoney', '7777'], [5, 'myTech', 'sunArcher;bulf'], [6, 'techAllowed', 'deny;rainFence'], [8, 'denySalvage', '1'], [0x201, 'aiStartMoney', '3000'], [64, 'ai2Name', '님부스'], [68, 'ai2Color', 'red'], [69, 'ai2AllyList', '1;3'], [72, 'ai2Ability', '!BUILD_DAIS'], [75, 'ai2TimeBetweenMoves', '2.5']]) { menu.apply(field, value); panel.setSetting(name, value); same(name); } // 두 입구의 같은 설정이다.
    assert.throws(() => panel.setSetting('myStartMoney', '1.5'), /./u); assert.throws(() => panel.setSetting('ai2Name', 'x'.repeat(40)), /너무 깁니다/u); assert.throws(() => panel.setSetting('myTech', 'sunArcher;nothing'), /./u); same('거부한 값'); // 거부해도 문서는 그대로다.
    const page = menu.act(row(menu, ScenarioPage.Condition, '승리')); assert.equal(panel.addMessage(['Succeeded', 'BadTeamDead']), 1); assert.equal(page, ScenarioPage.Message + 256); same('승리 메시지');
    const body = panel.edits.messages()[1].items[0]; menu.apply(row(menu, row(menu, page, '본문'), '문구 편집'), '<h2>이겼습니다</h2>'); panel.setText(body.id, 'korean', '<h2>이겼습니다</h2>', false); same('본문');
    menu.act(row(menu, ScenarioPage.Button + 1, '지식 보기')); panel.addButton(1, 'Knowledge'); same('지식 버튼'); menu.act(row(menu, ScenarioPage.Button + 1, '미션 나가기')); panel.addButton(1, 'Leave'); same('나가기 버튼'); menu.apply(row(menu, ScenarioPage.Button + 1, '다음 미션'), 'NEXT'); panel.addButton(1, 'NextMission', 'NEXT'); same('다음 미션');
    menu.apply(row(menu, ScenarioPage.Condition, '시작하고 몇 초 뒤'), '45'); assert.equal(panel.addMessage(['@45']), 2); menu.apply(row(menu, ScenarioPage.Condition, '버튼으로 여는'), 'Hint'); panel.addMessage(['Hint']); same('시간과 이름'); menu.act(row(menu, ScenarioPage.Button, '  [Hint]')); panel.addButton(0, 'OpenMessage', 'Hint'); same('다른 메시지 열기');
    menu.act(row(menu, 4, '편집: English')); panel.language = 'english'; menu.apply(row(menu, row(menu, page, '본문'), '문구 편집'), '<h2>You win</h2>'); panel.setText(body.id, 'english', '<h2>You win</h2>', false); same('영어 번역'); menu.act(row(menu, 4, '편집: 한국어')); panel.language = 'korean'; menu.act(row(menu, 4, '기본 언어로 지정')); panel.change((edit) => edit.setDefaultLanguage('korean')); same('기본 언어');
    menu.act(row(menu, page, '모든 언어에서 삭제')); panel.change((edit) => edit.removeMessage(1)); same('메시지 삭제'); assert.throws(() => panel.addMessage(['Hint']), /./u); assert.ok(panel.dirty()); panel.save(); assert.ok(!panel.dirty()); assert.deepEqual(encodeNsmap(s.store.document), encodeNsmap(menu.document));
});

test('제목의 따옴표와 중괄호는 쓴 그대로 보이고 다시 넣어도 바뀌지 않는다', (t) => {
    const panel = scene(t).make(); panel.setSetting('title', '첫 "섬" {1}'); const before = encodeNsmap(panel.document); assert.match(panel.setting('title').raw, /`"/u); panel.setSetting('title', '첫 "섬" {1}'); assert.deepEqual(encodeNsmap(panel.document), before);
});

test('공통 표본과 원본 대본은 창이 읽기만 하면 그대로다', (t) => {
    const samples = fs.readdirSync(path.join(root, 'shared/nsmap/valid')).filter((name) => name.endsWith('.nsmap')).map((name) => [name, decodeNsmap(fs.readFileSync(path.join(root, 'shared/nsmap/valid', name)))]), data = path.join(root, 'webpj/www/data/d');
    for (const name of fs.readdirSync(data).filter((file) => /^keepisland\d?\.english$/iu.test(file))) samples.push([name, convertNsmap(new Uint8Array(fs.readFileSync(path.join(root, 'assets/game-data/d/sw_m2.fort'))), new Map(['english', 'korean', 'german'].map((language) => [language, normalizeNsmapNewlines(new TextDecoder().decode(fs.readFileSync(path.join(data, name.replace(/english$/u, language))))) ]))).document]); // 여러 언어가 있는 실제 대본이다.
    const { store } = scene(t); assert.ok(samples.length >= 8);
    for (const [name, document] of samples) for (const language of NSMAP_LANGUAGES) { // 창이 여는 모든 값과 본문을 읽는다.
        const panel = new EditorScenarioController({ name: 'MAP', document, stored: true, saveScenario: store.saveScenario }, { knownTechnology: () => true }, language), before = encodeNsmap(panel.document);
        for (const key of ['title', 'missionType', 'myStartMoney', 'myTech', 'techAllowed', 'moreGeysers', 'aiAllyList']) panel.setting(key); for (let owner = 1; owner <= 8; owner += 1) panel.ai(owner); panel.edits.messages().forEach((message, index) => { panel.conditionLabel(message); panel.body(index); });
        assert.deepEqual(encodeNsmap(panel.document), before, `${name} ${language}`); assert.ok(!panel.dirty());
    }
});

test('목록 규칙: 누른 유닛만 바뀌고 모르는 항목과 순서는 남는다', () => {
    const units = [['bulf', true], ['sunArcher', true], ['sunCannon', true], ['outpost', false]].map(([name, common]) => ({ name, common })), [bulf, archer, , outpost] = units;
    assert.ok(hasTechnology('ALL', bulf) && !hasTechnology('all', outpost)); assert.equal(toggleTechnology('all', units, bulf, false), 'sunArcher;sunCannon'); assert.equal(toggleTechnology('priest;all;sunarcher', units, bulf, false), 'priest;sunCannon;sunarcher'); assert.equal(toggleTechnology('all', units, outpost, true), 'all;outpost'); assert.equal(toggleTechnology('SunArcher;priest', units, archer, false), 'priest'); assert.equal(toggleTechnology('all', units, archer, true), 'all');
    assert.ok(isAllowed('', 'bulf') && !isAllowed('deny;bulf', 'BULF') && isAllowed('deny;all;allow;bulf', 'bulf') && !isAllowed('deny;all;allow;bulf', 'sunArcher'));
    assert.equal(setAllowed('', 'bulf', false), 'deny;bulf'); assert.equal(setAllowed('deny;bulf', 'sunArcher', false), 'deny;bulf;sunArcher'); assert.equal(setAllowed('deny;bulf;sunArcher', 'bulf', true), 'deny;sunArcher'); assert.equal(setAllowed('deny;bulf', 'bulf', true), ''); assert.equal(setAllowed('deny;all', 'bulf', true), 'deny;all;allow;bulf'); assert.equal(setAllowed('deny;all;allow;bulf', 'bulf', false), 'deny;all');
    for (let seed = 1; seed <= 300; seed += 1) { let value = seed; const next = (limit) => { value = Math.imul(value, 1103515245) + 12345 >>> 0; return (value >>> 16) % limit; }, names = ['bulf', 'sunArcher', 'priest'], words = [...names, 'allow', 'deny', 'all'], text = Array.from({ length: next(8) }, () => words[next(6)]).join(';'); const name = names[next(3)], on = next(2) === 1, result = setAllowed(text, name, on); assert.equal(isAllowed(result, name), on, text); for (const other of [...names, 'unknown']) if (other !== name) assert.equal(isAllowed(result, other), isAllowed(text, other), `${text} → ${result}`); } // 어떤 목록이든 누른 유닛만 바뀐다.
    assert.equal(setAlly('3;1;3', 3, false), '1'); assert.equal(setAlly('', 2, true), '2'); assert.deepEqual(splitList('a;;b'), ['a']); assert.equal(setAbility('', 'BUILD_DAIS', false, true), '!BUILD_DAIS'); assert.equal(setAbility('!build_dais;COLLECT_STORM_POWER', 'BUILD_DAIS', true, true), 'COLLECT_STORM_POWER'); assert.equal(setAbility('', 'BUILD_DAIS', true, false), 'BUILD_DAIS'); assert.ok(!abilityOn('!BUILD_DAIS', 'build_dais', true) && abilityOn('BUILD_DAIS', 'BUILD_DAIS', false));
});

test('창의 문구가 여섯 언어에 모두 있고 자리표시가 같다', () => {
    for (const [table, phrases] of Object.entries({ ...PANEL_TABLES, SCENARIO: SCENARIO_PANEL_PHRASES })) for (const [name, words] of Object.entries(phrases)) { const marks = words.map((word) => (word.match(/\{\w+\}/gu) ?? []).sort().join()); assert.ok(words.length === 6 && words.every((word) => word.trim()), `${table}.${name}`); assert.ok(marks.every((mark) => mark === marks[0]), `${table}.${name}`); } // 한 언어만 값이 빠지면 수가 보이지 않는다.
    for (const name of [...EditorScenarioModel.aiAbilities(), ...EditorScenarioModel.aiColors()]) assert.ok(SCENARIO_PANEL_PHRASES[name], name); assert.equal(panelPhrase('Close', 'klingon'), 'Close'); assert.equal(skirmishPhrase('Versus', 'korean', { n: 2, m: 3 }), '2 대 3');
});
