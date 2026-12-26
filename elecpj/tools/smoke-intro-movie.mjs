// 실제 창에서 첫 실행 인트로, 건너뛰기, 봤음 저장, 메인 메뉴 Intro 단추를 검사하고 화면을 남긴다. (2026-12-26 E3035)
// 사용: node elecpj/tools/smoke-intro-movie.mjs <새 결과 폴더> [english|german|korean] [full] [너비x높이]. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
//   full을 주면 건너뛰지 않고 끝까지(약 2분 6초) 재생해 자연 종료를 확인한다. NETSTORM_TEST_EXE에 배포본 실행 파일을 주면 그 배포본을 검사한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 결과와 사용자 저장은 검사가 소유한 새 폴더에만 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'intro-' + Date.now())), user = path.join(output, 'UserData'), language = process.argv[3] || 'english', full = process.argv.includes('full'), packaged = process.env.NETSTORM_TEST_EXE || '';
const size = process.argv.find(value => /^\d+x\d+$/u.test(value)), number = { english: 1, korean: 2, german: 4 }[language]; if (!number) throw new Error('지원하지 않는 검사 언어입니다.');
if (fs.existsSync(output)) throw new Error('새 인트로 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
const options = new OptionsFileStore(user); options.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: number, welcomeGiven: 1, tellTips: 0, autoDemo: 1 } }));
if (size) { const [width, height] = size.split('x').map(Number); options.setDisplay(width, height, true); if (width > 1280) options.setUpscale(true); }

const report = { output, language, full, packaged, size: size || '', errors: [], consoleErrors: [], external: [], result: {} }; let application;
// 앱을 띄우고 '클릭하여 시작'까지 기다린다. 자동화 실행도 첫 인트로를 틀게 한다.
async function launch() {
    application = await electron.launch({ executablePath: packaged || require('electron'), args: packaged ? [] : [root], env: { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_PLAY_INTRO: '1' }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/u.test(request.url())) report.external.push(request.url()); });
    // 시작 그림은 클릭으로 건너뛰지 않고 자연히 지나가게 둔다.
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); return page;
}
const status = page => page.evaluate(() => window.netstorm.platform.extensions.invoke('intro.status', () => null, window.netstorm));
const reach = (page, frame) => page.waitForFunction(value => (window.netstorm.platform.extensions.invoke('intro.status', () => null, window.netstorm)?.frame ?? -1) >= value, frame);
const ended = page => page.waitForFunction(() => !window.netstorm.platform.extensions.invoke('intro.active', () => false, window.netstorm) && window.netstorm.state === 'mainMenu');
const canvas = page => page.locator('canvas:not([aria-hidden="true"])').first();
// 메인 메뉴 단추를 실제 마우스로 누른다.
async function clickButton(page, slot) {
    const point = await page.evaluate(index => { const app = window.netstorm, button = app._mainMenu.slots[index], box = button.bounds(), rect = app.canvas.getBoundingClientRect(), x = box.left !== undefined ? (box.left + box.right) / 2 : box.x + box.width / 2, y = box.top !== undefined ? (box.top + box.bottom) / 2 : box.y + box.height / 2; return { x: rect.left + x * rect.width / app._mainMenu.width, y: rect.top + y * rect.height / app._mainMenu.height }; }, slot);
    await page.mouse.click(point.x, point.y);
}
const labels = page => page.evaluate(() => window.netstorm._mainMenu.slots.map(slot => slot?.label ?? null));

try {
    let page = await launch(); const clicked = Date.now(); await canvas(page).click();
    if (language === 'korean') { await ended(page); assert.equal((await labels(page))[5], null); await page.screenshot({ path: path.join(output, 'menu.png') }); }
    else {
        await reach(page, 0); report.result.openMs = Date.now() - clicked; assert.equal(options.getIntroSeen(), true); await reach(page, 170);
        const first = await status(page), at = Date.now(); await page.screenshot({ path: path.join(output, 'intro.png') }); await page.waitForTimeout(4000);
        const second = await status(page), elapsed = (Date.now() - at) / 1000; report.result.play = { first, second, elapsed, moved: second.position - first.position }; assert.equal(second.clock, 'audio'); assert.ok(Math.abs(second.position - first.position - elapsed) < 0.35, '소리 시계와 실제 시간');
        assert.equal(await page.evaluate(() => window.netstorm.state), 'clickToStart'); assert.equal(await page.evaluate(() => window.netstorm._audio.musicMuteDepth), 1);
        if (full) { await page.waitForFunction(() => !window.netstorm.platform.extensions.invoke('intro.active', () => false, window.netstorm), null, { timeout: 150000 }); report.result.naturalMs = Date.now() - clicked; }
        else await page.keyboard.press('Escape');
        await ended(page); assert.deepEqual(await labels(page), ['Campaign', 'Multiplayer', 'Demo', 'Help', 'Edit', 'Intro', 'Credits', 'Options', 'Quit']);
        await page.mouse.move(3, 3); await page.waitForTimeout(2500); assert.equal(await page.evaluate(() => Boolean(window.netstorm._campaignWorld)), false, '영상 뒤 데모가 바로 시작되지 않음'); await page.screenshot({ path: path.join(output, 'menu.png') });
        assert.deepEqual(await page.evaluate(() => [window.netstorm._audio.musicMuteDepth, window.netstorm._audio.currentMusic !== null, window.netstorm._gameClock.paused()]), [0, true, false]);
        await clickButton(page, 5); await reach(page, 20); const again = await status(page); assert.equal(again.phase, 'playing'); await page.mouse.click(400, 300, { button: 'right' }); await ended(page);
        await page.waitForTimeout(300); await clickButton(page, 7); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.popup)); await page.screenshot({ path: path.join(output, 'menu-options.png') }); // 끝낸 뒤 메뉴가 입력을 받는다.
    }
    await application.close(); application = null;
    page = await launch(); await canvas(page).click(); await page.waitForFunction(() => window.netstorm.state === 'mainMenu'); assert.equal(await status(page), null, '두 번째 실행은 자동 재생하지 않음'); assert.equal(options.getIntroSeen(), true);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
