// 실제 Electron에서 WebGL 미지원 시작과 컨텍스트 손실의 일반 해상도 복구를 모의한다.
// 사용: node elecpj/tools/smoke-upscale-failure.mjs <새 결과 폴더>. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
/* global window, document, HTMLCanvasElement */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 각 사례는 완전히 분리된 새 사용자 설정을 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'upscale-failure-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 업스케일 실패 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });

// 첫 화면 흐름만 생략할 native 설정을 준비한다.
function prepare(user, large = false) {
    const store = new OptionsFileStore(user); store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    if (large) store.setDisplay(1920, 1080, true);
}

// 실제 메뉴의 단추/행을 마우스로 누른다.
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, point = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!point) throw new Error('단추 없음: ' + text); return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

// 오류, 외부 접속, 결과를 모으는 보고서와 앱 참조다.
const report = { output, errors: [], consoleErrors: [], external: [], result: {} }; let application;
// 각 실제 창의 비예상 오류와 외부 요청만 수집한다.
function observe(page) { page.setDefaultTimeout(90000); page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); }); }
try {
    // WebGL을 쓸 수 없는 시작 경우의 사용자 폴더를 만들고 1920x1080 설정을 써 둔다.
    const startupUser = path.join(output, 'startup', 'UserData'); prepare(startupUser, true);
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: startupUser }, timeout: 60000 });
    // 앱의 첫 창에 오류 수집을 걸고 메인 메뉴까지 들어간다.
    let page = await application.firstWindow(); observe(page); await enterMainMenu(page);
    assert.equal(await page.evaluate(() => window.netstormHost.display.read().width), 1920);
    // GPU 비활성 명령줄이 이 호스트에서 무시되어, 다음 문서의 WebGL2 부재를 검사에서 모의한다.
    await page.context().addInitScript(() => { const get = HTMLCanvasElement.prototype.getContext; HTMLCanvasElement.prototype.getContext = function (kind, ...args) { return kind === 'webgl2' ? null : get.call(this, kind, ...args); }; });
    await page.reload(); await enterMainMenu(page);
    report.result.startup = await page.evaluate(() => ({ display: window.netstormHost.display.read(), selected: window.netstorm._presenter.output.selected, state: window.netstorm._presenter.output.state, stored: window.netstormHost.display.readUpscale(), webgl: Boolean(document.createElement('canvas').getContext('webgl2')) }));
    assert.deepEqual(report.result.startup, { display: { width: 1280, height: 720 }, selected: false, state: 'unsupported', stored: false, webgl: false });
    // 옵션 메뉴의 FSR 1.0 항목 상태를 읽어 선택할 수 없는지 확인한다.
    await clickLabel(page, 'Options'); const disabled = await page.evaluate(() => window.netstorm._mainMenu.popup.levels[0].list.items.map(item => item.spec).find(item => item.label === 'FSR 1.0 Upscaling'));
    assert.equal(disabled.checked, false); assert.equal(disabled.enabled, false); await clickLabel(page, await page.evaluate(() => window.netstorm._resources.translate('Resolution')));
    report.result.unsupportedMenu = await page.evaluate(() => { const labels = window.netstorm._mainMenu.popup.levels.at(-1).list.items.map(item => item.spec.label); let denied = false; try { window.netstormHost.display.applyUpscale(1920, 1080); } catch { denied = true; } return { count: labels.length, hasLarge: labels.includes('1920 by 1080'), denied }; });
    assert.deepEqual(report.result.unsupportedMenu, { count: 7, hasLarge: false, denied: true });
    assert.deepEqual(new OptionsFileStore(startupUser).getDisplay(true), { width: 1280, height: 720 }); await application.close();

    // WebGL 컨텍스트 손실 경우에 쓸 별도 사용자 폴더와 설정을 준비한다.
    const lossUser = path.join(output, 'loss', 'UserData'); prepare(lossUser);
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: lossUser }, timeout: 60000 });
    page = await application.firstWindow(); observe(page); await enterMainMenu(page);
    // 검사용으로 WebGL 생성 결과만 빌려 실제 장치의 표준 컨텍스트 손실 확장을 사용한다.
    await page.evaluate(() => { const original = document.createElement; window.__restoreCanvasFactory = () => { document.createElement = original; }; document.createElement = function (...args) { const element = original.apply(this, args); if (String(args[0]).toLowerCase() === 'canvas') { const getContext = element.getContext; element.getContext = function (kind, ...rest) { const context = getContext.call(this, kind, ...rest); if (kind === 'webgl2' && context) window.__testUpscaleGl = context; return context; }; } return element; }; });
    await clickLabel(page, 'Options'); await clickLabel(page, await page.evaluate(() => window.netstorm._resources.translate('Resolution'))); await clickLabel(page, await page.evaluate(() => window.netstorm._resources.translate('1920 by 1080')));
    await page.waitForFunction(() => window.netstormHost.display.read().width === 1920 && window.netstorm._layout.canvasWidth === 1920 && window.netstorm._presenter.output.selected);
    // WebGL 컨텍스트를 강제로 잃게 해 손실 상황을 만든다.
    const lossSupported = await page.evaluate(() => { window.__restoreCanvasFactory(); const extension = window.__testUpscaleGl?.getExtension('WEBGL_lose_context'); if (!extension) return false; extension.loseContext(); return true; }); assert.equal(lossSupported, true);
    await page.waitForFunction(() => window.__testUpscaleGl.isContextLost());
    await page.evaluate(() => { const app = window.netstorm; app._presenter.present(app._ctx, app._surface, app._layout, true); });
    await page.waitForFunction(() => window.netstormHost.display.read().width === 1280 && !window.netstormHost.display.readUpscale() && window.netstorm._presenter.output.state === 'failed');
    report.result.loss = await page.evaluate(() => ({ display: window.netstormHost.display.read(), selected: window.netstorm._presenter.output.selected, state: window.netstorm._presenter.output.state, stored: window.netstormHost.display.readUpscale() }));
    assert.deepEqual(report.result.loss, { display: { width: 1280, height: 720 }, selected: false, state: 'failed', stored: false }); assert.deepEqual(new OptionsFileStore(lossUser).getDisplay(true), { width: 1280, height: 720 });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
