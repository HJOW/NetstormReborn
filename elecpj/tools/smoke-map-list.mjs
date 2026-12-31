// 실제 Electron 창에서 커스텀 맵 목록 창을 마우스와 키보드로 확인한다. tools/editor_map_list_smoke.py(cpppj·dotnetpj)와 같은 순서다. (2027-01-01 EL-MAPLIST-2)
// 사용: node elecpj/tools/smoke-map-list.mjs <새 결과 폴더> [언어=korean] [너비x높이=1280x720]. 사용자 파일은 결과 폴더 안에만 쓴다. NETSTORM_TEST_PACKAGE=<압축 해제 폴더>를 주면 배포 실행 파일로 확인한다.
// 게임 창이 뜨므로 AGENTS.md의 실행 확인 규칙을 따른다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { mapListPageRows, mapListPhrase, mapListView } from '../src/editor/map-list-model.js';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json')), { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2]), language = process.argv[3] ?? 'korean', [width, height] = (process.argv[4] ?? '1280x720').split('x').map(Number), user = path.join(output, 'UserData'), maps = path.join(user, 'CustomMaps', 'd'), errors = []; // 결과 폴더, 언어, 논리 화면, 사용자 맵 폴더, 창에서 나온 오류다.
fs.mkdirSync(maps, { recursive: true }); const source = fs.readFileSync(path.resolve(root, '../assets/game-data/d/sw_m1.fort'));
for (let index = 1; index <= 30; index++) fs.writeFileSync(path.join(maps, `Zz Battle_Map ${String(index).padStart(3, '0')}.fort`), source); // 원래 맵들 뒤에 나오는 사용자 맵이다.
fs.writeFileSync(path.join(maps, 'Zz broken.nsmap'), '{broken');
const store = new OptionsFileStore(user); store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 1, sound: 0, music: 0 } })); store.setDisplay(width, height); // 화면 크기는 게임과 같은 저장 경로로 쓴다.
const packaged = process.env.NETSTORM_TEST_PACKAGE, application = packaged ? await launchPackagedTest(packaged, user) : await electron.launch({ executablePath: require('electron'), args: [root, '--netstorm-mcp'], env: { ...process.env, NETSTORM_USER_DATA: user } });
try {
    const page = await application.firstWindow(); page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.setDefaultTimeout(60000);
    await page.goto('netstorm-app://game/index.html?mute&lang=' + language); await enterMainMenu(page); const text = (name) => mapListPhrase(name, language), picture = (name) => page.screenshot({ path: path.join(output, name + '.png') });
    // 창의 현재 줄, 페이지, 버튼 자리를 읽는다.
    const state = () => page.evaluate((labels) => { const app = window.netstorm, dialog = app._mainMenu.dialog; if (typeof dialog?.rowPoint !== 'function') return null; const found = [], helpers = { listItems: (list, out) => list.items.forEach((item) => out.push({ kind: 'menuItem', name: item.command.argument, enabled: true })), withPoint: (item) => item, tellWindow: () => ({ kind: 'message', buttons: [] }) }, token = dialog.current(), windows = [{ id: app._clientGump.node(token)?.serial >>> 0, buttons: [], inputs: [{}] }]; dialog.describeWindow(windows, helpers); const list = windows.at(-1); for (const button of list.buttons) if (button.kind === 'menuItem') found.push(button.name); return { names: found, page: list.page, pages: list.pages, found: list.found, query: list.inputs[0].value, notice: windows.length > 1, arrows: list.buttons.filter((button) => button.key).map((button) => button.enabled), spots: labels.map((label) => dialog.controlPoint(label)), logical: [app._layout.logicalWidth, app._layout.logicalHeight] }; }, ['Previous Page', 'Next Page', text('Create'), text('Cancel')]);
    // 게임 안 좌표를 화면 좌표로 바꿔 누른다.
    const press = async (point) => { assert.ok(point); const at = await page.evaluate((point) => { const app = window.netstorm, rect = app.canvas.getBoundingClientRect(); return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight }; }, point); await page.mouse.move(at.x, at.y); await page.waitForTimeout(40); await page.mouse.click(at.x, at.y, { delay: 40 }); await page.waitForTimeout(120); };
    const point = (label) => page.evaluate((label) => window.netstorm._mainMenu.controlPoint(label), label), row = (name) => page.evaluate((name) => window.netstorm._mainMenu.dialog.rowPoint(name), name);
    const type = async (value) => { await page.keyboard.type(value); await page.waitForTimeout(150); return state(); }, key = async (name, count = 1) => { for (let index = 0; index < count; index++) await page.keyboard.press(name); await page.waitForTimeout(150); return state(); }; // 글자와 키를 넣고 바뀐 상태를 준다.
    const editLabel = await page.evaluate(() => window.netstorm._resources.translate('Edit')), openList = async () => { await press(await point(editLabel)); await page.waitForFunction(() => typeof window.netstorm._mainMenu.dialog?.rowPoint === 'function'); await page.waitForTimeout(200); return state(); };
    let now = await openList(); await picture('1-first'); const rows = mapListPageRows(now.logical[1]), spots = now.spots, names = [...now.names]; assert.deepEqual(now.logical, [width, height]);
    // 보이는 줄, 페이지, 두 화살표가 기대한 계산과 같은지 본다.
    const check = (value, query, pageNumber, what) => { const want = mapListView(names, query, pageNumber, rows); assert.deepEqual([value.names, value.page, value.pages, value.found, value.arrows, value.spots], [want.rows.map((index) => names[index]), want.page + 1, want.pages, want.found, [want.page > 0, want.page + 1 < want.pages], spots], what); };
    while (now.page < now.pages) { await press(now.spots[1]); now = await state(); assert.deepEqual(now.spots, spots); names.push(...now.names); } // 처음부터 끝까지 넘기며 전체 이름을 모은다.
    fs.writeFileSync(path.join(output, 'names.json'), JSON.stringify(names)); // 다른 판본의 목록과 견줄 때 쓴다.
    assert.equal(names.length, now.found); assert.equal(new Set(names).size, names.length); await picture('2-last'); await press(spots[1]); check(await state(), '', 99, '꺼진 화살표'); for (const spot of spots) assert.ok(spot.x >= 0 && spot.x < width && spot.y >= 0 && spot.y < height);
    await press(spots[0]); check(await state(), '', now.pages - 2, '앞 페이지'); check(await key('PageUp'), '', now.pages - 3, 'Page Up'); check(await key('PageDown'), '', now.pages - 2, 'Page Down');
    let query = ''; for (const part of ['bat', 'TLE', ' m']) { query += part; const value = await type(part); check(value, query, 0, '검색 ' + query); assert.equal(value.query, query); } // 글자를 칠 때마다 걸러진다.
    await picture('3-search'); check(await key('Backspace'), query.slice(0, -1), 0, '한 글자 지움'); check(await key('Backspace', query.length), '', 0, '모두 지움'); check(await type('no such map'), 'no such map', 0, '결과 없음'); await picture('4-empty'); check(await key('Backspace', 12), '', 0, '결과 없음 뒤 지움'); check(await key('Enter'), '', 0, 'Enter');
    await press(spots[2]); await page.waitForFunction(() => typeof window.netstorm._mainMenu.dialog?.rowPoint !== 'function'); await picture('5-create'); await press(await point('Cancel')); await page.waitForFunction(() => typeof window.netstorm._mainMenu.dialog?.rowPoint === 'function'); check(await state(), '', 0, '새 맵 취소'); // 이름 창을 취소하면 목록이 그대로다.
    check(await type('broken'), 'broken', 0, '취소 뒤 검색'); await press(await row('Zz broken')); assert.equal((await state()).notice, true); await picture('6-broken'); await press(await point(await page.evaluate(() => window.netstorm._resources.translate('OK')))); now = await state(); assert.equal(now.notice, false); check(now, 'broken', 0, '손상 안내 뒤');
    await press(spots[3]); assert.equal(await page.evaluate(() => window.netstorm._mainMenu.dialog), null); check(await openList(), '', 0, '다시 열기'); await key('Escape'); assert.equal(await page.evaluate(() => window.netstorm._mainMenu.dialog), null); // 취소와 Esc로 닫힌다.
    // MCP의 창 조회와 버튼 누르기로 같은 창을 다룬다. 배포본 확인에서는 MCP를 켜지 않으므로 건너뛴다.
    if (!packaged) {
        await page.waitForFunction(() => Boolean(window.netstormAgent)); await openList(); const ask = (tool, input = {}) => page.evaluate(([tool, input]) => window.netstormAgent['netstorm_' + tool](input), [tool, input]);
        let shown = (await ask('dialog')).dialogs[0]; const keys = (dialog) => dialog.buttons.filter((button) => button.kind === 'button').map((button) => [button.key, button.enabled]); assert.deepEqual([shown.kind, shown.page, shown.found, shown.inputs[0].value], ['mapList', 1, names.length, '']); assert.deepEqual(keys(shown).slice(0, 2), [['previousPage', false], ['nextPage', true]]); assert.deepEqual(keys(shown).slice(2).map(([key]) => key).sort(), ['cancel', 'ok']); assert.equal(shown.buttons.filter((button) => button.kind === 'menuItem').length, rows);
        shown = (await ask('dialog_click', { key: 'nextPage' })).dialog.dialogs[0]; assert.equal(shown.page, 2); await ask('dialog_click', { key: 'cancel' }); await page.waitForTimeout(200); assert.equal((await ask('dialog')).open, false);
    }
    await openList(); if (process.env.NETSTORM_TEST_IDLE) { await page.waitForTimeout(50000); check(await state(), '', 0, '50초 기다림'); } // 자동 데모가 끼어들지 않는다.
    await type('map 007'); await press(await row('Zz Battle_Map 007')); await page.waitForFunction(() => window.netstorm._campaignWorld?.session().loaded && window.netstorm._clientGameplay.world.editor); assert.equal((await page.evaluate(() => window.netstorm._clientFort.current())).toLowerCase(), 'zz battle_map 007'); await page.waitForTimeout(1500); await picture('7-editor');
    assert.deepEqual(errors, []); console.info(language, width + 'x' + height, names.length + '개 맵', '통과');
} catch (error) { const page = application.windows()[0]; await page?.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); console.error('창 오류:', errors); throw error; // 멈춘 화면을 남긴다.
} finally { await application.close(); }
