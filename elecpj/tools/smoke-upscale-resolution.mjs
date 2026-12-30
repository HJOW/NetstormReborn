// 실제 Electron 메뉴에서 큰 해상도를 선택하고 자동 확대와 재시작을 확인한다.
// 사용: node elecpj/tools/smoke-upscale-resolution.mjs <새 결과 폴더>. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 테스트마다 새 사용자 설정과 결과 폴더만 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'upscale-resolution-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 고해상도 메뉴 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 선택적 배율은 Electron/Chromium 강제 배율이며 물리 모니터 DPI 자체를 변경하지 않는다.
const forcedScale = process.env.NETSTORM_TEST_DSF || '';
if (forcedScale && !['1.25', '1.5', '2'].includes(forcedScale)) throw new Error('지원하지 않는 시험 배율입니다.');
// 시험용 화면 배율이 지정되면 배율 강제 인수를 더한 앱 실행 인수이다.
const appArgs = [root, ...(forcedScale ? [`--force-device-scale-factor=${forcedScale}`] : [])];

// 실제 메뉴의 논리 좌표를 화면 Canvas에 투영해 마우스로 누른다.
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, point = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!point) throw new Error('단추 없음: ' + text); return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

// 실제 Options → Resolution 하위 항목을 누르고 표시·장치·파일 값을 읽는다.
async function choose(page, application, width, height) {
    await clickLabel(page, 'Options'); await clickLabel(page, await page.evaluate(() => window.netstorm._resources.translate('Resolution')));
    const labels = await page.evaluate(() => window.netstorm._mainMenu.popup.levels.at(-1).list.items.map(item => item.spec.label)), target = await page.evaluate(({ width, height }) => window.netstorm._resources.translate(`${width} by ${height}`), { width, height });
    assert.ok(labels.includes(target), `${target} 메뉴 누락`); await clickLabel(page, target);
    const logicalHeight = height * 1280 / width;
    await page.waitForFunction(({ width, height, logicalHeight }) => { const app = window.netstorm, selected = window.netstormHost.display.read(); return selected.width === width && selected.height === height && app._layout.logicalWidth === 1280 && app._layout.logicalHeight === logicalHeight && app._presenter.output.selected && app._presenter.output.state === 'supported'; }, { width, height, logicalHeight });
    // OS 창 크기 응답과 렌더러 resize 사건은 별도이므로 실제 Canvas 배치가 목표에 도달할 때까지 기다린다.
    try {
        await page.waitForFunction(({ width, height }) => { const app = window.netstorm, ratio = window.devicePixelRatio || 1; let w = Math.floor(width * ratio + 1e-6), h = Math.floor(height * ratio + 1e-6); if (w * h > app.options.maxCanvasPixels) { const factor = Math.sqrt(app.options.maxCanvasPixels / (w * h)); w = Math.floor(w * factor); h = Math.floor(h * factor); } return app._root.clientWidth === width && app._root.clientHeight === height && app._layout.canvasWidth === w && app._layout.canvasHeight === h; }, { width, height }, { timeout: 30000 });
    } catch (error) {
        // OS 창과 렌더러의 실제 크기를 함께 기록해 시간 초과 원인을 구분한다.
        report.resizeFailure = { requested: [width, height], content: await application.evaluate(({ BrowserWindow }) => BrowserWindow.getAllWindows()[0].getContentSize()), renderer: await page.evaluate(() => ({ root: [window.netstorm._root.clientWidth, window.netstorm._root.clientHeight], layout: window.netstorm._layout, ratio: window.devicePixelRatio, maximum: window.netstorm.options.maxCanvasPixels })) };
        if (process.env.NETSTORM_TEST_SIZE_PROBE === '1') {
            // 검사 전용 창에서 인접한 요청값의 실제 결과만 관측한다.
            report.resizeFailure.neighbors = await application.evaluate(({ BrowserWindow }, { width, height }) => { const window = BrowserWindow.getAllWindows()[0], rows = []; for (const delta of [-2, -1, 0, 1, 2]) { window.setContentSize(width, height + delta); rows.push({ requested: height + delta, actual: window.getContentSize() }); } return rows; }, { width, height });
        }
        throw error;
    }
    const state = await page.evaluate(() => { const app = window.netstorm, output = app._presenter.output, original = output.present.bind(output); let handled = false; output.present = (...args) => { handled = original(...args); return handled; }; try { app._presenter.present(app._ctx, app._surface, app._layout, true); } finally { output.present = original; } return { logical: [app._layout.logicalWidth, app._layout.logicalHeight], canvas: [app._layout.canvasWidth, app._layout.canvasHeight], selected: output.selected, stored: window.netstormHost.display.readUpscale(), handled }; });
    const content = await application.evaluate(({ BrowserWindow }) => BrowserWindow.getAllWindows()[0].getContentSize());
    assert.deepEqual(content, [width, height]); assert.deepEqual(state.logical, [1280, logicalHeight]); assert.equal(state.selected, true); assert.equal(state.stored, true); assert.equal(state.handled, true);
    assert.deepEqual(new OptionsFileStore(user).getDisplay(true), { width, height }); return { width, height, content, ...state };
}

// 해상도별 결과와 오류, 외부 요청을 담는 보고서와 앱 핸들이다.
const report = { output, errors: [], consoleErrors: [], external: [], rows: [] }; let application;
// 새 페이지의 오류와 네트워크 요청만 수집한다.
function observe(page) { page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); }); }
try {
    application = await electron.launch({ executablePath, args: appArgs, env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 앱의 첫 창에 관찰 처리를 걸고 메인 메뉴까지 들어간다.
    let page = await application.firstWindow(); page.setDefaultTimeout(90000); observe(page); await enterMainMenu(page);
    report.devicePixelRatio = await page.evaluate(() => window.devicePixelRatio);
    if (forcedScale) assert.equal(report.devicePixelRatio, Number(forcedScale));
    report.rows.push(await choose(page, application, 1920, 1080)); await clickLabel(page, 'Options');
    // 큰 해상도에서 FSR 1.0 항목이 강제로 켜져 있는지 읽어 온다.
    const forced = await page.evaluate(() => window.netstorm._mainMenu.popup.levels[0].list.items.map(item => item.spec).find(item => item.label === 'FSR 1.0 Upscaling'));
    assert.equal(forced.checked, true); assert.equal(forced.enabled, false); await page.screenshot({ path: path.join(output, 'forced-option.png') });
    // 큰 해상도를 유지한 전체화면 전환과 창 모드 복귀에서도 같은 출력 장치를 사용한다.
    await page.mouse.click(5, 5); await page.keyboard.press('Alt+Enter'); await page.waitForFunction(() => window.netstormHost.screenMode.read().fullScreen && window.netstorm._presenter.output.selected);
    report.fullscreen = await page.evaluate(() => { const app = window.netstorm, output = app._presenter.output, original = output.present.bind(output); let handled = false; output.present = (...args) => { handled = original(...args); return handled; }; try { app._presenter.present(app._ctx, app._surface, app._layout, true); } finally { output.present = original; } return { selected: output.selected, state: output.state, handled, logical: [app._layout.logicalWidth, app._layout.logicalHeight] }; });
    assert.deepEqual(report.fullscreen, { selected: true, state: 'supported', handled: true, logical: [1280, 720] }); await page.keyboard.press('Alt+Enter'); await page.waitForFunction(() => !window.netstormHost.screenMode.read().fullScreen);
    await application.close(); application = await electron.launch({ executablePath, args: appArgs, env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(90000); observe(page); await enterMainMenu(page);
    await page.waitForFunction(() => window.netstorm._root.clientWidth === 1920 && window.netstorm._root.clientHeight === 1080);
    report.reopened = await page.evaluate(() => ({ display: window.netstormHost.display.read(), logical: [window.netstorm._layout.logicalWidth, window.netstorm._layout.logicalHeight], content: [window.netstorm._root.clientWidth, window.netstorm._root.clientHeight], selected: window.netstorm._presenter.output.selected, state: window.netstorm._presenter.output.state }));
    assert.deepEqual(report.reopened, { display: { width: 1920, height: 1080 }, logical: [1280, 720], content: [1920, 1080], selected: true, state: 'supported' });
    // 같은 실제 창에서 나머지 화면비와 목표 크기를 각각 확인한다.
    for (const [width, height] of [[1920, 1200], [1920, 1440], [1920, 1536], [2560, 1440], [2560, 1600], [2560, 1920], [2560, 2048], [3840, 2400], [3840, 2880], [3840, 3072], [3840, 2160]]) report.rows.push(await choose(page, application, width, height));
    await page.screenshot({ path: path.join(output, 'menu-3840x2160.png') });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
