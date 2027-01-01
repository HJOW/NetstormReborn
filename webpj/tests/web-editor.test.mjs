// 웹 판의 커스텀 맵 편집 연결(platform/web-editor.js)이 편집 전의 게임을 바꾸지 않는지와 단추 명령의 경계를 본다.
// 사용: node --test tests/web-editor.test.mjs. 실제 창·파일 선택·내려받기는 e2e/map-editor.spec.js가 본다. (2027-01-01 WB04-E3090, WB-CMAP-4)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { readData } from './helpers.mjs';
import { TaffArchive } from '../www/assets/taff.js';
import { decodeOriginalText } from '../www/assets/text-encoding.js';
import { createWebEditorPlatform } from '../www/platform/web-editor.js';
import { AppState } from '../www/netstorm.js';

// 게임이 확장 없이 쓰는 기본값이다. 인자는 게임이 넘기는 것과 같다.
const DEFAULTS = { 'client.dispose': null, 'client.prepareQuit': undefined, 'title.complete': false, 'title.frameExclusive': false, 'title.suspendFrame': undefined, 'frame.continueCapture': false, 'editor.command': false, 'input.dialog': 0, 'input.frame': false, 'input.command': null, 'gameMenu.parents': null, 'state.poll': false };

test('편집을 시작하기 전에는 모든 확장이 게임의 기본값과 같고 앱을 건드리지 않는다', () => {
    const { capabilities, extensions } = createWebEditorPlatform(), app = new Proxy({ _frameSeconds: 12.5 }, { set() { throw new Error('앱의 값을 바꿨다'); } }); assert.deepEqual(capabilities, { hasEditor: true });
    for (const [name, value] of Object.entries(DEFAULTS)) assert.equal(extensions[name](app, { name: 'MissionBegin', argument: 0 }), value, name);
    assert.equal(extensions['mainMenu.activityNow'](app), 12.5); for (const name of ['LoadEditable', 'TestBattle', 'SaveAs', 'Tell', 'SaveGoMain', '']) assert.equal(extensions['editor.command'](app, { name, argument: 0 }), false, name); // 편집 화면의 명령은 편집을 시작한 뒤에만 받는다.
});

test('게임이 쓰는 기본값이 위 표와 같다', () => {
    const source = fs.readFileSync(new URL('../www/netstorm.js', import.meta.url), 'utf8'), written = { null: 'null', false: 'false', undefined: 'undefined|\\{\\}', 0: '0' };
    for (const [name, value] of Object.entries(DEFAULTS)) { const calls = [...source.matchAll(new RegExp(`invoke\\('${name.replace('.', '\\.')}', \\(\\) => ([^,]+),`, 'gu'))].map((match) => match[1]); assert.ok(calls.length > 0, name); for (const call of calls) assert.match(call, new RegExp(`^(?:${written[String(value)]})$`, 'u'), name); } // 게임 쪽 기본값이 바뀌면 웹 연결도 함께 고치게 한다.
});

test('메인 메뉴가 아니거나 자료가 없으면 세 선택지를 열지 않는다', () => {
    const { extensions } = createWebEditorPlatform(), menu = { _state: AppState.MAIN_MENU, _campaignWorld: null, _mainMenu: {}, _resources: {}, _gameData: {} };
    for (const change of [{ _state: AppState.TITLE }, { _campaignWorld: {} }, { _mainMenu: null }, { _resources: null }, { _gameData: null }]) assert.equal(extensions['editor.openList']({ ...menu, ...change }), false);
});

test('나가기 창은 한국어일 때만 웹이 번역한다', () => {
    const present = createWebEditorPlatform().extensions['presentation.editor'], korean = present('원문', 'LeaveEditMode', 'korean'); assert.match(korean, /\$Button=예,/u); assert.match(korean, /\$Button=아니오,/u);
    const original = decodeOriginalText(new TaffArchive(readData('netstorm.tarc')).read('\\d\\tell.english')).split(/\[LeaveEditMode\]/iu)[1].split(/\n\[/u)[0], commands = (body) => [...body.matchAll(/\$Button=[^,]*,([^\r\n]*)/gu)].map((match) => match[1].trim()); assert.deepEqual(commands(korean), commands(original)); // 단추가 하는 일은 원문과 같다.
    assert.equal(present('원문', 'LeaveEditMode', 'japanese'), '원문'); assert.equal(present('원문', 'Credits', 'korean'), '원문');
});
