// 실제 한국어 Edit 메뉴·사람 이름·Test Battle 복귀 문구를 읽는다. 유닛/다리를 배치하지 않는다.
// 사용: node elecpj/tools/smoke-editor-korean.mjs <새 결과 폴더>. AGENTS 실제 창 규칙을 따른다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { displayTextCodec } from '../../webpj/www/assets/display-text.js';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 실제 개발 실행본과 격리 사용자 자료/화면/보고 위치다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] ?? path.join(root, 'out/editor-korean-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
// 오류/외부 요청과 실제 메뉴의 표시 문자열만 수집한다.
const report = { errors: [], external: [], menus: {} }; let application, page;
// 번역을 마친 현재 돌 단추 위치를 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction(label => Boolean(window.netstorm._mainMenu.controlPoint(label)), label);
    const point = await page.evaluate(label => { const app = window.netstorm, p = app._mainMenu.controlPoint(label), r = app.canvas.getBoundingClientRect(); return { x: r.left + p.x * r.width / app._layout.logicalWidth, y: r.top + p.y * r.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}
// 현재 언어의 기존 번역 장치를 조회한다.
async function tr(key) { return page.evaluate(key => window.netstorm._resources.translate(key), key); }
// 실제 Gump 메뉴 행을 클릭하고 하위 메뉴의 펼침이 끝나기를 기다린다.
async function clickRow(token, row) {
    assert.ok(row >= 0);
    const point = await page.evaluate(({ token, row }) => {
        const app = window.netstorm, root = app._clientGump, node = root.node(token), b = root.collection().bounds(token), r = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000);
        const x = b.left + (horizontal ? node.itemWidth * (row + 0.5) : 20), y = b.top + (horizontal ? (b.bottom - b.top) / 2 : node.offsets[row] + node.heights[row] / 2);
        return { x: r.left + x * r.width / app._layout.logicalWidth, y: r.top + y * r.height / app._layout.logicalHeight, child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0 };
    }, { token, row });
    await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction(token => { const node = window.netstorm._clientGump.node(token); return node && (node.flags & 1) && !node.expanding; }, point.child, { timeout: 15000 });
    return point.child;
}
// 실제 게임 메뉴를 열어 요청한 최상위 하위 메뉴를 돌려준다.
async function openMenu(key) {
    await page.waitForTimeout(250); // 앞선 Escape의 실제 큐 소비와 메뉴 수명 정리를 기다린다.
    if (!(await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()))) await page.locator('[data-netstorm="game-menu-button"]').click();
    await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; });
    return clickRow(bar.token, bar.labels.indexOf(await tr(key)));
}
// 현재 메뉴 문자열과 실제 화면을 함께 보존한다.
async function observe(token, name) {
    const rows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), token);
    report.menus[name] = rows; console.info(name, rows); await page.screenshot({ path: path.join(output, name + '.png') }); return rows;
}

try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 120000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?title=1&mute&aspect=4:3&lang=korean');
    await enterMainMenu(page); assert.equal(await page.evaluate(() => window.netstorm._gameData.language), 'korean');
    await clickLabel(await tr('Edit'));
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some(item => item.command?.name?.toLowerCase() === 'readfort'));
    // 편집 목록에서 TEST01을 골랐는지 나타낸다.
    let selected = false;
    // 현재 표시된50행씩 실제 다음 단추로 넘기며 TEST01을 찾는다. 메뉴 상태나 파일 목록을 주입하지 않는다.
    for (let index = 0; index < 40 && !selected; index += 1) {
        // 현재 목록 쪽에서 TEST01 행과 다음 단추를 찾는다.
        const target = await page.evaluate(() => {
            const app = window.netstorm, menu = app._mainMenu.dialog.menu;
            const item = menu.items.find(item => item.command?.name?.toLowerCase() === 'readfort' && item.command.argument.toLowerCase() === 'test01') ?? menu.items.find(item => item.command?.name?.toLowerCase() === 'scrollmaplist' && Number(item.command.argument) > 0);
            if (!item) return null;
            const column = menu.columns.find(column => column.items.includes(item)), index = column.items.indexOf(item), b = column.bounds(), r = app.canvas.getBoundingClientRect();
            return { selected: item.command.name.toLowerCase() === 'readfort', x: r.left + (b.left + b.right) / 2 * r.width / app._layout.logicalWidth, y: r.top + (column.y + (column.offsets[index] + column.heights[index] / 2) * column.scale) * r.height / app._layout.logicalHeight };
        });
        assert.ok(target); await page.mouse.click(target.x, target.y, { delay: 60 }); selected = target.selected;
    }
    assert.equal(selected, true);
    await page.waitForFunction(() => window.netstorm._campaignWorld?.session().loaded && window.netstorm._clientGameplay.world.editor && window.netstorm._clientLocal.state().phase[0] === 4);
    // 첫 사람 플레이어 이름의 바이트를 NUL 앞까지 읽는다.
    const human = await page.evaluate(() => { const bytes = window.netstorm._clientCoreData.players.subarray(0xc0); return Array.from(bytes.subarray(0, bytes.indexOf(0))); });
    report.human = displayTextCodec.decode(Uint8Array.from(human)); assert.equal(report.human, await tr('Human Player')); assert.match(report.human, /[가-힣]/u);
    // Game 메뉴를 열어 줄 글자를 관찰한다.
    const game = await openMenu('Game'), gameRows = await observe(game, 'editor-game');
    for (const key of ['Test Battle', 'Main Menu']) assert.ok(gameRows.includes(await tr(key)), key); // 실제 Game 메뉴의 두 번역을 확인한다.
    await page.keyboard.press('Escape');
    // Edit 메뉴를 열어 줄 글자를 관찰한다.
    const edit = await openMenu('Edit'), editRows = await observe(edit, 'editor-edit');
    for (const key of ['Save as...', 'Add Island', 'Scenario...', 'Set All Bridge']) { const translated = await tr(key); assert.match(translated, /[가-힣]/u); assert.ok(editRows.includes(translated), key); } // 실제 Edit 메뉴의 네 번역을 확인한다.
    const bridge = await clickRow(edit, editRows.indexOf(await tr('Set All Bridge'))), bridgeRows = await observe(bridge, 'editor-bridge-level');
    assert.ok(bridgeRows.includes(await tr('Cracked')));
    await page.keyboard.press('Escape'); await page.keyboard.press('Escape');
    // Game 메뉴를 다시 열어 Test Battle 줄을 누를 준비를 한다.
    const nextGame = await openMenu('Game'), nextRows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), nextGame);
    await clickRow(nextGame, nextRows.indexOf(await tr('Test Battle')));
    await page.waitForFunction(() => window.netstorm._clientGuide.current()?.runtime.mode64 === 1 && !window.netstorm._clientGameplay.world.editor && window.netstorm._campaignWorld?.session().loaded && window.netstorm._clientLocal.state().phase[0] === 14);
    await clickLabel(await tr('Go!')); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
    // 시험 전투 중의 Game 메뉴 줄을 관찰한다.
    const battleGame = await openMenu('Game'), battleRows = await observe(battleGame, 'test-battle-game');
    assert.ok(battleRows.includes(await tr('Return to Editing')));
    await clickRow(battleGame, battleRows.indexOf(await tr('Return to Editing')));
    await page.waitForFunction(() => window.netstorm._clientGameplay.world.editor && window.netstorm._campaignWorld?.session().loaded);
    await page.screenshot({ path: path.join(output, 'returned-editor.png') });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally {
    // 앱을 닫고 종료 코드를 보고서에 남긴다.
    if (application) { const child = application.process(); await application.close(); report.exitCode = child.exitCode; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2));
}
