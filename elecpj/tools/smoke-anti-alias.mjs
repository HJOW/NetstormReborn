// 실제 메인 메뉴와 캠페인 1-1의 Options에서 안티앨리어싱 토글과 화면 적용·재시작 복원을 검사한다(8차, 2026-12-17 E2759).
// 사용: node elecpj/tools/smoke-anti-alias.mjs <새 결과 폴더> [english|korean]. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
/* global window, requestAnimationFrame */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 결과와 사용자 저장은 검사가 소유한 새 폴더에만 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'anti-alias-' + Date.now())), user = path.join(output, 'UserData'), language = process.argv[3] || 'english';
if (!['english', 'korean'].includes(language)) throw new Error('지원하지 않는 검사 언어입니다.');
// 검사 언어에 맞는 안티앨리어싱 메뉴 항목 이름이다.
const label = language === 'korean' ? '안티앨리어싱' : 'Anti-Aliasing';
if (fs.existsSync(output)) throw new Error('새 AA 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: language === 'korean' ? 2 : 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));

// 메인 버튼과 펼침 행의 실제 논리 위치를 물리 마우스 좌표로 바꾼다.
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, point = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!point) throw new Error('단추 없음: ' + text); return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

// 실제 게임 메뉴 토큰의 가로/세로 행을 누르고 하위가 열릴 때까지 기다린다.
async function clickRow(page, token, index) {
    const point = await page.evaluate(({ token, index }) => { const app = window.netstorm, node = app._clientGump.node(token), bounds = app._clientGump.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[index].childId ? app._clientGump.createState().entries[node.items[index].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (index + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[index] + node.heights[index] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, index });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction(child => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}

// 표시 Canvas의 픽셀을 읽어 AA 적용 여부를 비교한다.
const canvasBytes = page => page.evaluate(() => { const app = window.netstorm, data = app.canvas.getContext('2d').getImageData(0, 0, app.canvas.width, app.canvas.height).data; let hash = 0x811c9dc5; for (const value of data) hash = Math.imul(hash ^ value, 0x01000193) >>> 0; return { hash, width: app.canvas.width, height: app.canvas.height, logical: [app._layout.logicalWidth, app._layout.logicalHeight] }; });
// 화면을 모두 다시 그리게 한 뒤 두 프레임을 기다린다.
const redraw = page => page.evaluate(() => new Promise(resolve => { window.netstorm._displayDirty = true; window.netstorm._clientRenderer?.invalidateAll(); requestAnimationFrame(() => requestAnimationFrame(resolve)); }));
// 열린 메뉴에서 라벨이 같은 항목의 정의(체크·활성 상태)를 찾는다.
const rowSpec = (page, text) => page.evaluate(value => window.netstorm._mainMenu.popup.levels[0].list.items.map(item => item.spec).find(item => item.label === value), text);

// 오류, 외부 접속, 결과를 모으는 보고서와 앱 참조다.
const report = { output, errors: [], consoleErrors: [], external: [], result: {} }; let application;
// 격리한 설정으로 앱을 켜고 메인 메뉴까지 진입한 페이지를 돌려준다.
async function launch() {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); return page;
}
try {
    // 현재 검사 중인 페이지이며 재시작하면 새로 바뀐다.
    let page = await launch(); await clickLabel(page, 'Options');
    // 처음에는 항목이 꺼져 있고 선택할 수 있는지 확인한다.
    const before = await rowSpec(page, label); assert.equal(before.checked, false); assert.equal(before.enabled, true); await page.mouse.click(5, 5);
    // 안티앨리어싱을 끈 상태의 메뉴 화면 해시와 그림을 남긴다.
    await redraw(page); const menuOff = await canvasBytes(page); await page.screenshot({ path: path.join(output, 'main-off.png') });
    await clickLabel(page, 'Options'); await clickLabel(page, label);
    await page.waitForFunction(() => window.netstorm._presenter.output.antiAliasingRequested && window.netstormHost.display.readAntiAlias());
    // 켠 뒤 화면을 다시 그려 끈 화면과 달라지는지 비교한다.
    await redraw(page); const menuOn = await canvasBytes(page); await page.screenshot({ path: path.join(output, 'main-on.png') });
    assert.notEqual(menuOn.hash, menuOff.hash);
    // Options를 다시 열어 항목이 체크됐는지 확인한다.
    await clickLabel(page, 'Options'); const after = await rowSpec(page, label); assert.equal(after.checked, true); await page.screenshot({ path: path.join(output, 'main-options.png') }); await page.mouse.click(5, 5);
    // 프로세스를 다시 시작해 options.cfg의 antiAliasing 값 복원을 확인한다.
    await application.close(); application = null;
    assert.equal(new OptionsFileStore(user).getAntiAlias(), true);
    page = await launch(); assert.equal(await page.evaluate(() => window.netstorm._presenter.output.antiAliasingRequested), true);
    // 재시작 뒤 화면이 켰을 때의 메뉴 화면과 같은지 확인한다.
    await redraw(page); const restored = await canvasBytes(page); assert.equal(restored.hash, menuOn.hash, '재시작 뒤 같은 메뉴 화면');
    // 1-1에 진입하고 브리핑만 닫은 뒤 게임 Options에서 끈다. 전투 조작은 하지 않는다.
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins')); await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog?.buttons.length > 0);
    await clickLabel(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label)); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog && !window.netstorm._mods.pending);
    await page.screenshot({ path: path.join(output, 'mission-on.png') });
    // 게임 메뉴를 열어 Options 하위 메뉴로 들어간다.
    await page.locator('[data-netstorm="game-menu-button"]').click(); const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), options = await clickRow(page, bar, 2);
    // 게임 Options에서 안티앨리어싱 줄 번호를 찾는다.
    const index = await page.evaluate(({ token, text }) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(text), { token: options, text: label }); assert.ok(index >= 0);
    await page.screenshot({ path: path.join(output, 'mission-options.png') }); await clickRow(page, options, index);
    await page.waitForFunction(() => !window.netstorm._presenter.output.antiAliasingRequested && !window.netstormHost.display.readAntiAlias());
    await redraw(page); await page.screenshot({ path: path.join(output, 'mission-off.png') });
    report.result = { before: before.checked, after: after.checked, canvas: menuOn, missionRow: index, persisted: new OptionsFileStore(user).getAntiAlias() };
    assert.equal(report.result.persisted, false);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
