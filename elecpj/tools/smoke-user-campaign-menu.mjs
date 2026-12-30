// 실제 Electron에서 사용자 캠페인 목록·본문 링크·뒤로 복귀를 마우스로 확인한다.
// 사용: node elecpj/tools/smoke-user-campaign-menu.mjs <새 결과 폴더> [english|korean]. NETSTORM_LONG_CAMPAIGN_TITLE=1이면 긴 제목을 사용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 게임 실행과 새 사용자 파일은 결과 폴더로만 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
const { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'campaign-menu-' + Date.now())), language = process.argv[3] || 'english';
if (!['english', 'korean'].includes(language) || fs.existsSync(output)) throw new Error('새 결과 폴더와 english 또는 korean이 필요합니다.');
// 격리 사용자 폴더 안에 사용자 캠페인을 둘 폴더를 만든다.
const user = path.join(output, 'UserData'), custom = path.join(user, 'CustomMaps', 'd'); fs.mkdirSync(custom, { recursive: true });
// 시험 캠페인 제목이며, 환경 변수를 주면 언어에 맞는 아주 긴 제목을 쓴다.
const title = process.env.NETSTORM_LONG_CAMPAIGN_TITLE === '1' ? (language === 'korean' ? '긴제목'.repeat(100) : 'LongCampaign'.repeat(25)) : 'Smoke Campaign';
fs.writeFileSync(path.join(custom, 'Guide000Smoke.english'), `title="${title}"\n[Overview]\nSmoke campaign body.\n$Button=Back,Tell,offical6.overview\n`, { flag: 'wx' });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 언어별 오류와 결과를 담는 보고서와 앱, 페이지 핸들이다.
const report = { language, errors: [], consoleErrors: [], external: [], result: null }; let application, page;

// 표시된 실제 단추 또는 목록 행을 현재 논리 좌표에서 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

try {
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.goto(`netstorm-app://game/index.html?lang=${language}`);
    await enterMainMenu(page); assert.equal(await page.evaluate(() => window.netstorm._gameData.language), language);
    // Campaign 단추 문구를 현재 언어로 얻어 눌러 캠페인 창을 연다.
    const campaign = await page.evaluate(() => window.netstorm._resources.translate('Campaign')); await clickLabel(campaign);
    // 캠페인 창에서 offical6.overview로 가는 항목의 표시 문구를 찾는다.
    const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.menu?.items.find(item => item.command?.argument?.toLowerCase() === 'offical6.overview')?.label);
    assert.ok(label, '사용자 캠페인 행이 없습니다.'); await clickLabel(label);
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.links?.destinations?.some(value => value.toLowerCase() === 'cmd:tell,guide000smoke.overview'));
    report.list = await page.evaluate(() => ({ count: window.netstorm._mainMenu.dialog.links.destinations.length, title: window.netstorm._gameData.currentTell, bounds: window.netstorm._mainMenu.dialog.bounds(), screen: { width: window.netstorm._mainMenu.width, height: window.netstorm._mainMenu.height } }));
    if (process.env.NETSTORM_LONG_CAMPAIGN_TITLE === '1') {
        assert.ok(report.list.bounds.left > 0 && report.list.bounds.right < report.list.screen.width, '긴 제목 목록이 화면 전체를 넘지 않아야 합니다.');
    }
    await page.screenshot({ path: path.join(output, 'list.png') });
    // 본문의 실제 hitTest에서 시험 링크의 보이는 픽셀을 찾아 같은 포인터로 누른다.
    const link = await page.evaluate(() => {
        const app = window.netstorm, dialog = app._mainMenu.dialog, body = dialog.body, tag = dialog.links.destinations.findIndex(value => value.toLowerCase() === 'cmd:tell,guide000smoke.overview') + 1;
        body.ensureLayout(); const bounds = body.bounds(), rect = app.canvas.getBoundingClientRect();
        // 표시 영역만 순회하며 실제 링크 조각의 태그가 일치하는 점을 찾는다.
        for (let y = bounds.top + 1; y < bounds.bottom; y += 2) for (let x = bounds.left + 1; x < bounds.right; x += 2) {
            if (body.hitTest(x, y)?.tag === tag) return { x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight };
        }
        return null;
    });
    assert.ok(link, '사용자 캠페인 링크의 표시 좌표가 없습니다.'); await page.mouse.click(link.x, link.y);
    await page.waitForFunction(() => window.netstorm._gameData.currentTell.toLowerCase() === 'guide000smoke.overview');
    report.selected = await page.evaluate(() => ({ title: window.netstorm._gameData.currentTell, text: window.netstorm._mainMenu.dialog.content.styleText }));
    assert.match(report.selected.text, /Smoke campaign body/u); await page.screenshot({ path: path.join(output, 'selected.png') });
    await clickLabel('Back'); await page.waitForFunction(() => window.netstorm._gameData.currentTell.toLowerCase() === 'offical6.overview');
    assert.ok(await page.evaluate(() => window.netstorm._mainMenu.dialog.links.destinations.some(value => value.toLowerCase() === 'cmd:tell,guide000smoke.overview')));
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []); report.result = 'ok';
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
