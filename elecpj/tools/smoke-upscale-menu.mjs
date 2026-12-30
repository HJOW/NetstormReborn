// 실제 메인 메뉴와 캠페인 1-1의 Options에서 확대 선택을 마우스로 검사한다.
// 사용: node elecpj/tools/smoke-upscale-menu.mjs <새 결과 폴더> [english|korean]. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 결과와 사용자 저장은 검사가 소유한 새 폴더에만 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'upscale-menu-' + Date.now())), user = path.join(output, 'UserData'), language = process.argv[3] || 'english';
if (!['english', 'korean'].includes(language)) throw new Error('지원하지 않는 검사 언어입니다.');
// 언어에 맞는 FSR 1.0 업스케일링 메뉴 항목 문구이다.
const label = language === 'korean' ? 'FSR 1.0 업스케일링' : 'FSR 1.0 Upscaling';
if (fs.existsSync(output)) throw new Error('새 확대 메뉴 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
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

// 오류, 외부 접속, 결과를 모으는 보고서와 앱 참조다.
const report = { output, errors: [], consoleErrors: [], external: [], result: {} }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await clickLabel(page, 'Options');
    // 켜기 전 메인 옵션의 업스케일링 항목의 선택·활성 상태를 읽는다.
    const mainBefore = await page.evaluate(text => window.netstorm._mainMenu.popup.levels[0].list.items.map(item => item.spec).find(item => item.label === text), label);
    assert.equal(mainBefore.checked, false); assert.equal(mainBefore.enabled, true); await clickLabel(page, label);
    await page.waitForFunction(() => window.netstorm._presenter.output.selected && window.netstormHost.display.readUpscale());
    // 옵션을 다시 열어 업스케일링 항목에 선택 표시가 생겼는지 읽는다.
    await clickLabel(page, 'Options'); const mainAfter = await page.evaluate(text => window.netstorm._mainMenu.popup.levels[0].list.items.map(item => item.spec).find(item => item.label === text), label);
    assert.equal(mainAfter.checked, true); await page.screenshot({ path: path.join(output, 'main-options.png') }); await page.mouse.click(5, 5);
    // 1-1에 진입하고 브리핑만 닫는다. 유닛 배치·목표 달성·전투 조작은 하지 않는다.
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins')); await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog?.buttons.length > 0);
    await clickLabel(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label)); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog && !window.netstorm._mods.pending);
    // 게임 메뉴를 열어 Options 하위 메뉴로 들어간다.
    await page.locator('[data-netstorm="game-menu-button"]').click(); const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), options = await clickRow(page, bar, 2);
    // 게임 Options에서 안티앨리어싱 줄 번호를 찾는다.
    const index = await page.evaluate(({ token, text }) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(text), { token: options, text: label }); assert.ok(index >= 0);
    await page.screenshot({ path: path.join(output, 'mission-options.png') }); await clickRow(page, options, index);
    await page.waitForFunction(() => !window.netstorm._presenter.output.selected && !window.netstormHost.display.readUpscale());
    report.result = { mainBefore: mainBefore.checked, mainAfter: mainAfter.checked, missionRow: index, finalSelected: await page.evaluate(() => window.netstorm._presenter.output.selected), persisted: new OptionsFileStore(user).getUpscale() };
    assert.deepEqual(report.result, { mainBefore: false, mainAfter: true, missionRow: index, finalSelected: false, persisted: false });
    // 선택적 검사에서는 같은 1-1 월드를 유지한 채 게임 Options의 큰 해상도도 마우스로 고른다.
    if (process.env.NETSTORM_UPSCALE_MISSION_RES === '1') {
        await page.evaluate(() => { window.__upscaleWorld = window.netstorm._campaignWorld; window.__upscaleSession = window.__upscaleWorld.session(); });
        // 게임 메뉴 버튼을 눌러 메뉴를 열고 Options 하위 메뉴를 연다.
        await page.locator('[data-netstorm="game-menu-button"]').click(); const missionBar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), missionOptions = await clickRow(page, missionBar, 2);
        // Options 하위 메뉴에서 해상도 항목의 위치를 찾는다.
        const resolutionIndex = await page.evaluate(token => { const app = window.netstorm; return app._campaignProduction.ui.gameMenu().labels(token).indexOf(app._resources.translate('Resolution')); }, missionOptions); assert.ok(resolutionIndex >= 0);
        // 해상도 하위 메뉴를 열어 1920x1080 항목을 누른다.
        const resolutions = await clickRow(page, missionOptions, resolutionIndex), sizeIndex = await page.evaluate(token => { const app = window.netstorm; return app._campaignProduction.ui.gameMenu().labels(token).indexOf(app._resources.translate('1920 by 1080')); }, resolutions); assert.ok(sizeIndex >= 0); await clickRow(page, resolutions, sizeIndex);
        await page.waitForFunction(() => window.netstormHost.display.read().width === 1920 && window.netstorm._layout.logicalWidth === 1280 && window.netstorm._layout.logicalHeight === 720 && window.netstorm._presenter.output.selected);
        report.missionSize = await page.evaluate(() => ({ sameWorld: window.__upscaleWorld === window.netstorm._campaignWorld, sameSession: window.__upscaleSession === window.netstorm._campaignWorld.session(), display: window.netstormHost.display.read(), selected: window.netstorm._presenter.output.selected, stored: window.netstormHost.display.readUpscale() }));
        assert.deepEqual(report.missionSize, { sameWorld: true, sameSession: true, display: { width: 1920, height: 1080 }, selected: true, stored: true });
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
