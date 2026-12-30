// 실제 1-1 대기 화면의 FSR 표시 호출 간격을 세 해상도에서 관찰한다.
// 사용: node elecpj/tools/smoke-fsr-mission-frames.mjs <새 결과 폴더>. 유닛 조작이나 목표 수행은 하지 않는다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 실제 앱 설정과 관측 결과는 새 사용자 폴더에 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'fsr-frames-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 오류·외부 요청·측정 행을 담는 보고서와 앱 핸들이다.
const report = { errors: [], external: [], rows: [] }; let application;

// 현재 대화상자의 실제 버튼을 누른다.
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('버튼 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 게임 메뉴의 실제 행과 하위 메뉴를 마우스로 누른다.
async function clickRow(page, token, row) {
    assert.ok(row >= 0, '게임 메뉴 행');
    const point = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (row + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, row });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction(child => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}

// 같은 미션 World에서 제품 Options → Resolution을 선택한다.
async function selectResolution(page, width, height, enabled) {
    await page.locator('[data-netstorm="game-menu-button"]').click();
    const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), options = await clickRow(page, bar, 2);
    const resolution = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(window.netstorm._resources.translate('Resolution')), options);
    const list = await clickRow(page, options, resolution), row = await page.evaluate(({ token, width, height }) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(window.netstorm._resources.translate(`${width} by ${height}`)), { token: list, width, height });
    await clickRow(page, list, row);
    await page.waitForFunction(({ width, height, enabled }) => { const app = window.netstorm, display = window.netstormHost.display.read(), output = app._presenter.output; return display.width === width && display.height === height && app._root.clientWidth === width && app._root.clientHeight === height && output.selected === enabled && (!enabled || output.state === 'supported'); }, { width, height, enabled });
}

try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 긴 게임 진행을 견디도록 제한 시간을 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
    await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog?.buttons.length > 0);
    await clickLabel(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label)); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog && !window.netstorm._mods.pending);
    await page.evaluate(() => { window.fsrObservedWorld = window.netstorm._campaignWorld; window.fsrObservedSession = window.fsrObservedWorld.session(); });
    // 기본 1280 출력과 세 FSR 크기를 같은 미션 화면에서 각각 5초 관찰한다.
    for (const [width, height, enabled] of [[1280, 720, false], [1920, 1080, true], [2560, 1440, true], [3840, 2160, true]]) {
        await selectResolution(page, width, height, enabled);
        await page.evaluate(() => { const app = window.netstorm, presenter = app._presenter, output = presenter.output, original = presenter.present, originalOutput = output.present; window.fsrFrameTrace = { start: performance.now(), gameStart: app._gameClock.gameSeconds(), times: [], durations: [], handled: 0, original, originalOutput }; output.present = function (...args) { const handled = originalOutput.apply(this, args); if (handled) window.fsrFrameTrace.handled++; return handled; }; presenter.present = function (...args) { const start = performance.now(); try { return original.apply(this, args); } finally { const trace = window.fsrFrameTrace; trace.times.push(start); trace.durations.push(performance.now() - start); } }; });
        await page.waitForTimeout(5000);
        // 표시 호출 간격과 게임 시각을 모으고 가로챈 함수를 원래대로 되돌린다.
        const row = await page.evaluate(() => { const app = window.netstorm, trace = window.fsrFrameTrace, elapsedMs = performance.now() - trace.start; app._presenter.present = trace.original; app._presenter.output.present = trace.originalOutput; const intervals = trace.times.slice(1).map((time, index) => time - trace.times[index]); return { elapsedMs, gameStart: trace.gameStart, gameEnd: app._gameClock.gameSeconds(), calls: trace.times.length, handled: trace.handled, callsPerSecond: trace.times.length * 1000 / elapsedMs, maxIntervalMs: intervals.length ? Math.max(...intervals) : null, maxPresentMs: trace.durations.length ? Math.max(...trace.durations) : null, selected: app._presenter.output.selected, state: app._presenter.output.state, sameWorld: window.fsrObservedWorld === app._campaignWorld, sameSession: window.fsrObservedSession === app._campaignWorld.session(), canvas: [app._layout.canvasWidth, app._layout.canvasHeight] }; });
        assert.ok(row.calls > 0); assert.equal(row.handled > 0, enabled); assert.ok(row.gameEnd > row.gameStart, '미션 게임 시각 진행'); assert.equal(row.selected, enabled); if (enabled) assert.equal(row.state, 'supported'); assert.equal(row.sameWorld, true); assert.equal(row.sameSession, true); report.rows.push({ width, height, ...row });
    }
    await page.screenshot({ path: path.join(output, 'mission-4k.png') }); assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
