// 격리된 Electron 캠페인 1-1에서 Native 사제 정기 프레임과 Runtime 수명을 확인한다.
// 사용: node elecpj/tools/smoke-native-campaign-pin.mjs 새결과폴더. AGENTS 창 실행 규칙을 먼저 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 실제 Electron과 고유한 검사 사용자 루트다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'campaign-pin-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 새 결과 폴더의 사용자 자료 경로와, 오류·외부 요청·결과 기록, 앱 핸들이다.
const user = path.join(output, 'UserData'), report = { errors: [], external: [], result: null }; let application, page;

// 실제 브리핑의 Play Mission 버튼을 좌표로 누른다.
async function clickLabel(label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('버튼 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(2));
}

try {
    // 첫 안내와 팁, 자동 데모, 소리를 끈 설정을 미리 써서 측정 조건을 고정한다.
    const store = new OptionsFileStore(user); store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=4:3'); await enterMainMenu(page);
    await page.evaluate(async () => { await window.netstorm._prepareCampaignAudio(); await window.netstorm.stepFixedFrames(1); window.netstorm._beginCampaignFromDialog('TheWarBegins'); });
    // 브리핑 창까지 도달했는지 나타낸다.
    let briefing = false;
    // 자연 브리핑이 열릴 때까지 고정된 실제 프레임을 실행한다.
    for (let frame = 0; frame < 1200; frame += 1) {
        briefing = await page.evaluate(async () => { await window.netstorm.stepFixedFrames(1); return window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission') ?? false; });
        if (briefing) break;
    }
    assert.equal(briefing, true); await clickLabel('Play Mission'); await page.evaluate(() => window.netstorm.stepFixedFrames(30));
    report.result = await page.evaluate(() => ({ mission: window.netstorm._clientGuide.current().script.name, frame: window.netstorm._fixedFrameCount }));
    await page.screenshot({ path: path.join(output, 'scene.png') }); assert.equal(report.result.mission.toLowerCase(), 'thewarbegins');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) {
    report.failure = error.stack || String(error); process.exitCode = 1;
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify({ output, result: report.result, failure: report.failure, errors: report.errors }));
}
