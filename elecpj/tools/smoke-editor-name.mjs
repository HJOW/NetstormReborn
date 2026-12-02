// 실제 Electron 창에서 편집 목록의 실제 이름 생성/중복/취소→State1/4→신규 맵 대기을 검사한다. 실행 전 AGENTS.md의 창 실행 규칙을 적용한다.
// 사용: node elecpj/tools/smoke-editor-name.mjs [결과 폴더]. 사용자 파일은 해당 폴더의 별도 UserData에만 쓴다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 기존 개발 설치의 Electron/Playwright와 실제 제품 진입점을 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'editor-name-' + Date.now())), dataRoot = path.join(output, 'UserData');
const report = { errors: [], consoleErrors: [], requests: [], stages: [], output }; // 실제 페이지 오류/요청과 두 번의 설치 결과만 기록한다.
let application, page; // 마지막 반납과 실패 화면에 같은 실제 창을 사용한다.
fs.mkdirSync(output, { recursive: true });

// 실제 UI 배치가 제공한 버튼 좌표를 기다려 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction((label) => Boolean(window.netstorm?._mainMenu.controlPoint(label)), label, { timeout: 15000 });
    const point = await page.evaluate((label) => { const app = window.netstorm, p = app._mainMenu.controlPoint(label), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 같은 실제 World/State·Kernel의 자연 프레임 진행을 관측한다. loaded/프레임/승패를 쓰지 않는다.
async function observe(name) {
    await page.waitForFunction((name) => { const app = window.netstorm; return app._campaignDisplayActive() && app._campaignWorld?.session().loaded && app._clientFort.current() === name && app._clientLocal.state().phase[0] === 4; }, name);
    const first = await page.evaluate(() => window.netstorm._gameClock.time().number);
    await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 40, first);
    const state = await page.evaluate(() => { const app = window.netstorm; return { state: app.state, fort: app._clientFort.current(), editor: app._clientGameplay.world.editor, phase: app._clientLocal.state().phase[0], loaded: app._campaignWorld.session().loaded, worldBound: app._campaignProduction.worldBound, frame: app._gameClock.time().number, node: { process: typeof window.process, require: typeof window.require } }; });
    assert.equal(state.editor, 1); assert.equal(state.worldBound, true); assert.deepEqual(state.node, { process: 'undefined', require: 'undefined' }); report.stages.push(state);
    await page.screenshot({ path: path.join(output, name + '.png') });
}

try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    page.on('request', (request) => report.requests.push(request.url()));
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.goto('netstorm-app://game/index.html?lang=english&aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    await clickLabel('Edit');
    await clickLabel('Create New Map');
    await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
    await clickLabel('Cancel');
    await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() === 0);
    await clickLabel('Create New Map');
    await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
    // 기존 이름은 실제 Tell 질문을 열며 World/파일을 교체하지 않는다.
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift');
    await page.keyboard.type('TEST01', { delay: 40 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => window.netstorm._gameData.currentTell.toLowerCase() === 'namerequired');
    await page.screenshot({ path: path.join(output, 'NameRequired.png') });
    assert.equal(await page.evaluate(() => window.netstorm._campaignWorld === null && window.netstorm._campaignInputDialogOpen() !== 0), true);
    await clickLabel('OK');
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift');
    await page.keyboard.type('LiveNameFresh', { delay: 40 }); await page.keyboard.press('Enter');
    await observe('LiveNameFresh');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.requests.filter((url) => /^https?:/iu.test(url)), []);
    console.log(JSON.stringify({ stages: report.stages, errors: report.errors, consoleErrors: report.consoleErrors }, null, 2));
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1;
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
    console.error(report.failure);
} finally {
    if (application) await application.close().catch(() => {});
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
}
