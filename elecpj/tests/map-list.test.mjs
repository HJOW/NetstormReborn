// 커스텀 맵 목록 창의 계산과 실제 창 조작을 창을 띄우지 않고 검사한다. 기준은 세 판본이 함께 쓰는 shared/editor-map-list 표본이다. (2027-01-01 EL-MAPLIST-1)
import assert from 'node:assert/strict';
import fs from 'node:fs';
import test from 'node:test';
import { MAP_LIST_PHRASES, mapListPageRows, mapListPhrase, mapListView } from '../src/editor/map-list-model.js';
import { NetstormMapListUi } from '../src/editor/netstorm-map-list-ui.js';
import { createEditorCatalogExtensions } from '../src/platform/editor-catalog.js';
import { describeDialog } from '../../webpj/www/platform/agent-view.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { IndexedSurface } from '../../webpj/www/render/indexed-surface.js';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';

// 공통 표본 파일을 읽는다.
const sample = (name) => JSON.parse(fs.readFileSync(new URL('../../shared/editor-map-list/' + name, import.meta.url), 'utf8'));

test('화면 높이별 줄 수와 모든 검색·페이지 표본이 기준 계산과 같다', () => {
    const data = sample('cases.json'); assert.ok(data.cases.length >= 130);
    for (const [height, rows] of data.heights) assert.equal(mapListPageRows(height), rows, String(height)); // 높이와 답의 쌍이다.
    for (const item of data.cases) assert.deepEqual(mapListView(data.lists[item.list], item.query, item.page, item.rows), item.expect, JSON.stringify(item).slice(0, 120)); // 표본마다 한 페이지를 견준다.
});
test('여섯 언어의 문구가 공통 표와 같고 모르는 언어는 영어다', () => {
    const texts = sample('texts.json'), names = { title: 'Title', search: 'Search', empty: 'Empty', create: 'Create', cancel: 'Cancel' }; assert.equal(Object.keys(MAP_LIST_PHRASES).length, 5);
    for (const [language, table] of Object.entries(texts)) for (const [key, name] of Object.entries(names)) assert.equal(mapListPhrase(name, language), table[key], language + ' ' + key); // 언어마다 다섯 문구를 견준다.
    assert.equal(mapListPhrase('Cancel', 'portuguese'), 'Cancel');
});

// 실제 앱 장면에 목록 창을 연다. 맵 여는 동작만 시험이 받는다.
function open(t, count = 40) {
    const s = netstormEditorClientScene(t), { app } = s, opened = [], rows = Array.from({ length: count }, (_, index) => ({ name: `Map_${index}`, label: index === 5 ? 'Map_5 (~rCORRUPT~.)' : `Map_${index}`, checked: index === 2, enabled: index !== 3 }));
    const ui = new NetstormMapListUi(app, { open: (name) => { opened.push(name); return name === 'Map_5' ? { opened: false, notice: '<p>손상\n$Button=OK,Tell,Blank\n' } : { opened: true, notice: null }; } }); ui.show(rows);
    const type = (text) => { for (const letter of text) { app._clientInputQueue.push(letter.charCodeAt(0), 0, 0); } ui.frame(); }; // 글자를 실제 입력 큐로 넣는다.
    const click = (point) => { assert.ok(point); ui.pointerMove(point.x, point.y); ui.pointerDown(point.x, point.y); ui.frame(); ui.pointerMove(point.x, point.y); ui.pointerUp(point.x, point.y); ui.frame(); ui.update(0); }; // 누르고 뗀다.
    const window = () => describeDialog(app).dialogs.find((item) => item.kind === 'mapList'), names = () => window().buttons.filter((item) => item.kind === 'menuItem').map((item) => item.key.split(':')[1]);
    return { ...s, ui, opened, type, click, window, names, spots: () => ['Previous Page', 'Next Page', 'Create New Map', 'Cancel'].map((name) => ui.controlPoint(name)) };
}
test('페이지 버튼과 키로 모든 맵이 한 번씩 나오고 버튼 자리는 움직이지 않는다', (t) => {
    const s = open(t, 60), spots = s.spots(), seen = [...s.names()]; assert.equal(s.window().pages, 3); assert.equal(s.names().length, 25);
    while (s.window().page < s.window().pages) { s.click(s.ui.controlPoint('Next Page')); seen.push(...s.names()); assert.deepEqual(s.spots(), spots); } // 마지막 페이지까지 넘긴다.
    assert.deepEqual(seen, Array.from({ length: 60 }, (_, index) => `Map_${index}`)); s.click(s.ui.controlPoint('Next Page')); assert.equal(s.window().page, 3); // 꺼진 버튼은 눌리지 않는다.
    const key = (code) => { s.app._clientInputQueue.push(code, 0, 0); s.app._clientInputQueue.push((code | InputCode.release) >>> 0, 0, 0); s.ui.frame(); }; key(0x210000); assert.equal(s.window().page, 2); key(0x220000); assert.equal(s.window().page, 3); // 키 한 번에 한 페이지다.
    const surface = new IndexedSurface(1280, 720); s.ui.draw(surface); assert.ok(new Set(surface.pixels).size > 20); s.ui.close();
});
test('글자를 칠 때마다 거르고 지우면 전체 목록의 첫 페이지로 돌아온다', (t) => {
    const s = open(t); s.click(s.ui.controlPoint('Next Page')); s.type('map 1'); assert.deepEqual(s.names(), ['Map_1', ...Array.from({ length: 10 }, (_, index) => `Map_1${index}`)]); assert.equal(s.window().inputs[0].value, 'map 1'); assert.equal(s.window().page, 1);
    s.type('zz'); assert.equal(s.window().found, 0); assert.ok(s.window().text.includes('No matching maps')); s.type('\b\b\b\b\b\b\b'); assert.equal(s.window().found, 40); assert.equal(s.window().page, 1); s.type('\r'); assert.deepEqual(s.opened, []); s.ui.close(); // Enter로는 열지 않는다.
});
test('줄을 누르면 맵을 열고, 열 수 없는 맵은 안내 뒤 목록이 남고, 새 맵 명령은 큐에 남긴다', (t) => {
    const s = open(t), { app, ui } = s; s.click(ui.rowPoint('Map_3')); assert.deepEqual(s.opened, []); s.click(ui.rowPoint('Map_5')); assert.deepEqual(s.opened, ['Map_5']); assert.equal(describeDialog(app).dialogs[0].kind, 'message'); assert.equal(s.window().buttons[0].enabled, false);
    s.click(ui.controlPoint('OK')); assert.equal(describeDialog(app).dialogs[0].kind, 'mapList'); s.click(ui.controlPoint('Create New Map')); assert.equal(app._clientInputQueue.peek().code, 0x02000079); app._clientInputQueue.pop(false);
    s.click(ui.rowPoint('Map_7')); assert.deepEqual(s.opened, ['Map_5', 'Map_7']); assert.equal(ui.closed, true); assert.equal(app._mainMenu.dialog, null); assert.equal(app._clientGump.lifetimeState().dialogCount, 0);
});
test('취소와 Esc는 창을 닫고 메인 메뉴로 돌아간다', (t) => {
    const s = open(t), { app, ui } = s; s.click(ui.controlPoint('Cancel')); ui.frame(); assert.equal(app._mainMenu.dialog, null); assert.equal(ui.current(), 0);
    ui.show([{ name: 'A', label: 'A', checked: false, enabled: true }]); assert.deepEqual(s.names(), ['A']); app._clientInputQueue.push(27, 0, 0); ui.frame(); ui.frame(); assert.equal(app._mainMenu.dialog, null);
});
test('전용 창은 메인 메뉴의 Edit에만 쓰고 멀티플레이와 미션은 원래 창을 쓴다', () => {
    const shown = [], told = [], app = { _gameData: { get: () => '', language: 'english' }, _resources: { translate: (text) => text }, _campaignWorld: null, _openTell: (name) => { told.push(name); return true; } };
    const extensions = createEditorCatalogExtensions({ editorCatalog: { list: () => ({ rows: [{ name: 'A' }] }) } }, { mapWindow: (target, rows) => { shown.push(rows.length); return true; } });
    extensions['editor.openList'](app); assert.deepEqual([shown, told], [[1], []]); app._campaignWorld = {}; extensions['editor.openList'](app); assert.deepEqual(told, ['LoadEditable']);
});
