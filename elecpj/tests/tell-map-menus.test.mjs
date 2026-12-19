// 기존 독립 x86 관측의 부모 효과와 새 무제한 목록의 페이지/포인터 계약을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { appendTellMapMenus } from '../src/editor/tell-map-menus.js';
import { createEditorCatalogExtensions } from '../src/platform/editor-catalog.js';
import { MenuColumns } from '../src/editor/menu-columns.js';
import { createMainMenuButtons } from '../../webpj/www/ui/main-menu.js';
import { createTellWindow } from '../../webpj/www/ui/tell-window.js';
import { DATA_ROOT, readDataMap } from '../../webpj/tests/helpers.mjs';
import { GameData } from '../../webpj/www/assets/game-data.js';
import { buildMenuResources } from '../../webpj/www/assets/menu-assets.js';
import { IndexedSurface } from '../../webpj/www/render/indexed-surface.js';

test('원본 x86 TellMapMenus 관측 전체의 열 생성·현재 count·dirty·키·호출 순서가 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/tell-map-menus-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#'));
    assert.ok(rows.length >= 80);
    for (const line of rows) { // 기대값은 TSV의 독립 관측 열에서만 읽는다.
        const row = line.split('\t'), menus = { value: Number(row[2]) }, trace = [];
        let dirty = Number(row[3]), key = row[4], count = Number(row[5]), begins = 0, appended = 0;
        const handled = appendTellMapMenus(row[1], menus, {
            beginVertical: (flags) => { trace.push('begin:' + flags); if (!begins++ && row[6] === 'begin-menus') menus.value = 5; },
            invalidate: () => { dirty = 1; }, selectFileSpec: (solo) => { key = solo ? 'SOLOSpec' : 'fortSpec'; },
            refresh: (mode) => { trace.push(`refresh:${mode}:${key}:${dirty}`); dirty = 0; }, count: () => count,
            appendRow: (index) => { trace.push('row:' + index); if (index >= count) return false; if (!appended++) { if (row[6] === 'row-count') count = 32; if (row[6] === 'row-state') { key = 'changed!'; dirty = 7; } } return true; },
        });
        assert.deepEqual([Number(handled), menus.value, dirty, key, trace.join(';')], [Number(row[7]), Number(row[8]), Number(row[9]), row[10], row[11]], row[0]);
    }
});

test('원문 없는 별칭·선택되지 않은 장치·실패 뒤 부분 효과를 보존한다', () => {
    const menus = { value: 0 }; let key = 'initial', dirty = 0;
    assert.equal(appendTellMapMenus('ordinary', menus, { beginVertical: () => {} }), false); assert.equal(menus.value, 1);
    assert.equal(appendTellMapMenus('*FORTS*', menus, {}), false);
    assert.throws(() => appendTellMapMenus('*SOLOLIST*', menus, { invalidate: () => { dirty = 1; }, selectFileSpec: (solo) => { key = solo ? 'solo' : 'fort'; }, refresh: () => { dirty = 0; }, appendRow: () => { throw new Error('행 실패'); } }), /행 실패/u);
    assert.equal(key, 'solo'); assert.equal(dirty, 0);
});

// 실제 글꼴/메뉴 자원을 읽어 가짜 크기 계산으로 열/행 누락을 감추지 않는다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path));
const resources = buildMenuResources(files);

test('Edit 제공자만 단추를 켜고503행의 첫/다음/끝/이전 창과 재진입 캐시를 실제 Tell에서 처리한다', () => {
    assert.equal(createMainMenuButtons()[4], null); assert.ok(createMainMenuButtons(undefined, false, { canEdit: true })[4]);
    assert.deepEqual(createEditorCatalogExtensions({}), {});
    const requests = [], rows = Array.from({ length: 503 }, (_, index) => ({ label: 'Map' + index, name: 'Map' + index, checked: index === 2, enabled: index !== 3 }));
    const extensions = createEditorCatalogExtensions({ editorCatalog: { list: (request) => { requests.push(request); return { total: rows.length, rows }; } } });
    const data = GameData.build({ files, language: 'english' }), screen = { width: 1024, height: 768 }; let dialog;
    const app = { _gameData: data, _resources: resources, _layout: { logicalWidth: screen.width, logicalHeight: screen.height }, _openTell: (name) => { dialog = createTellWindow({ gameData: data, resources, name, screen, hooks: extensions['editor.tellHooks'](app, name) }).window; return Boolean(dialog); } };
    assert.equal(extensions['editor.openList'](app), true); assert.equal(requests.at(-1).refresh, true);
    assert.ok(dialog.menu instanceof MenuColumns); assert.equal(dialog.menu.items.length, 51); assert.deepEqual(dialog.menu.columns.map((column) => column.items.length), [25, 26]);
    dialog.menu.draw(new IndexedSurface(1024, 768), resources);
    assert.equal(dialog.menu.controlPoint('Map3'), null); assert.ok(dialog.menu.controlPoint('Map2'));
    const point = dialog.menu.controlPoint('Map49'); assert.deepEqual(dialog.menu.pointerDown(point.x, point.y), { name: 'ReadFort', argument: 'Map49' });
    assert.equal(extensions['editor.command'](app, { name: 'ScrollMapList', argument: '50' }), true); assert.equal(requests.at(-1).refresh, false);
    assert.ok(dialog.menu.controlPoint('Map50')); assert.equal(dialog.menu.controlPoint('Map0'), null); assert.equal(dialog.menu.items.length, 52);
    // 마지막 창은 원본처럼 겹치는50행으로 끝에 맞추며 이전은 그 첫 행에서50을 뺀다.
    extensions['editor.command'](app, { name: 'ScrollMapList', argument: '10000' }); assert.ok(dialog.menu.controlPoint('Map453')); assert.ok(dialog.menu.controlPoint('Map502')); assert.equal(dialog.menu.items.length, 51);
    extensions['editor.command'](app, { name: 'ScrollMapList', argument: '-50' }); assert.ok(dialog.menu.controlPoint('Map403'));
    extensions['editor.openList'](app); assert.equal(requests.at(-1).refresh, true); assert.ok(dialog.menu.controlPoint('Map0'));
    assert.ok(dialog.y >= 0 && dialog.y + dialog.height <= screen.height, JSON.stringify(dialog.bounds()));
    screen.width = 640; screen.height = 480; app._layout.logicalWidth = 640; app._layout.logicalHeight = 480;
    extensions['editor.openList'](app); assert.ok(dialog.y >= 0 && dialog.y + dialog.height <= screen.height, '640×480: ' + JSON.stringify(dialog.bounds()));
    assert.equal(dialog.menu.controlPoint('Map49'), null); assert.equal(dialog.wheel(100), true);
    for (let step = 0; step < 8; step++) dialog.wheel(100); // 전체50행을 줄이거나 축소하지 않고 아래쪽 행까지 이동한다.
    dialog.menu.draw(new IndexedSurface(640, 480), resources); const lastPoint = dialog.menu.controlPoint('Map49'); assert.ok(lastPoint); assert.deepEqual(dialog.menu.pointerDown(lastPoint.x, lastPoint.y), { name: 'ReadFort', argument: 'Map49' });
    assert.equal(dialog.menu.pointerDown(lastPoint.x, dialog.menu.y + dialog.menu.height + 2), null);
    rows[0].label = 'Wide' + 'W'.repeat(500); extensions['editor.openList'](app); assert.ok(dialog.x >= 0 && dialog.x + dialog.width <= screen.width);
});

// 새 이관 경로도 같은 Tell/목록을 사용하고 중복 Edit를 새 파일 작업으로 바꾸지 않는다.
test('Edit 로딩 연결: 같은 작업 대여·완료 캐시·무이관 재진입', async () => {
    const requests = [], calls = [], rows = [{ label: 'Map', name: 'Map', checked: false, enabled: true }]; let needed = true, step = 0;
    const host = { editorCatalog: { list: (request) => { requests.push(request); return { total: 1, rows }; }, needsImport: () => needed,
        startImport: async () => { calls.push('start'); return { done: false, completed: 4, total: 5 }; }, stepImport: async () => { if (++step === 1) return { done: false, completed: 5, total: 5 }; needed = false; return { done: true, total: 1 }; }, cancelImport: async () => calls.push('cancel') } };
    const extensions = createEditorCatalogExtensions(host), data = GameData.build({ files, language: 'english' }), screen = { width: 1024, height: 768 };
    const view = { addEventListener: () => {}, removeEventListener: () => {}, requestAnimationFrame: (callback) => queueMicrotask(callback) };
    const app = { _gameData: data, _resources: resources, _view: () => view, _frameSeconds: 1, showMenuLoading: (text) => calls.push(text), closeMenuLoading: () => calls.push('close'), _render: () => {},
        _openTell: (name) => Boolean(createTellWindow({ gameData: data, resources, name, screen, hooks: extensions['editor.tellHooks'](app, name) }).window) };
    const pending = extensions['editor.openList'](app); assert.equal(extensions['editor.openList'](app), pending); assert.equal(await pending, true);
    assert.equal(requests.at(-1).refresh, false); assert.equal(calls.filter((text) => text === 'start').length, 1); assert.equal(calls.at(-1), 'close');
    // 이관 뒤의 재진입은 새 복사 없이 안내를 먼저 그리고 목록을 다시 읽는다. 중복 요청은 같은 작업이다.
    const before = calls.length, again = extensions['editor.openList'](app); assert.equal(extensions['editor.openList'](app), again); assert.equal(await again, true);
    assert.equal(requests.at(-1).refresh, true); assert.deepEqual(calls.slice(before), ['Loading\nPlease Wait', 'close', 'close']);
});
