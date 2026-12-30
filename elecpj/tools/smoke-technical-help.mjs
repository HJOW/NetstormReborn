// 실제 Electron 메인·1-1 게임 메뉴에서 기술 도움말을 열고 닫는다.
// 사용: NETSTORM_HELP_LANGUAGE=english|korean node elecpj/tools/smoke-technical-help.mjs <새 결과 폴더>
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// elecpj 최상위 폴더와 webpj 기준 require 함수다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
// Playwright의 Electron 실행기, Electron 실행 파일, 옵션 저장소를 불러온다.
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
// 결과 폴더, 사용자 자료 폴더, 시험 언어를 정한다.
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'technical-help-' + Date.now())), user = path.join(output, 'UserData'), language = process.env.NETSTORM_HELP_LANGUAGE || 'english';
if (!['english', 'korean'].includes(language) || fs.existsSync(output)) throw new Error('새 결과 폴더와 지원 시험 언어가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: language === 'korean' ? 2 : 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 오류와 외부 요청을 모으는 보고서와 앱, 페이지 핸들이다.
const report = { output, language, errors: [], external: [], ok: false }; let application, page;

// 메인 메뉴·Tell이 제공한 현재 화면 좌표를 실제 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction(label => Boolean(window.netstorm?._mainMenu.controlPoint(label)), label, { timeout: 30000 });
    const point = await page.evaluate(label => { const app = window.netstorm, p = app._mainMenu.controlPoint(label), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}
// 게임 메뉴 행의 실제 Gump 좌표와 하위 창 수명을 사용한다.
async function clickMenuRow(token, row) {
    const point = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000), x = bounds.left + (horizontal ? node.itemWidth * (row + .5) : 20), y = bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; }, { token, row });
    await page.mouse.click(point.x, point.y, { delay: 60 }); if (point.child) await page.waitForFunction(token => { const node = window.netstorm._clientGump.node(token); return node && (node.flags & 1) && !node.expanding; }, point.child); return point.child;
}
// 기술 창의 본문·버튼을 기록하고 실제 버튼으로 닫는다.
async function checkDialog(stage) {
    const expected = language === 'korean' ? '기술 도움말' : 'Technical Help', button = language === 'korean' ? '확인' : 'OK';
    await page.waitForFunction(text => window.netstorm._mainMenu.dialog?.content.styleText.includes(text), expected);
    const text = await page.evaluate(() => window.netstorm._mainMenu.dialog.content.styleText); assert.ok(text.includes('NetStorm 11.01')); assert.ok(text.includes('.netstorm/logs')); report[stage] = text; await page.screenshot({ path: path.join(output, stage + '.png') }); await clickLabel(button); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
}

try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 }); page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    // 메인 메뉴의 도움말과 기술 도움말 항목 문구를 현재 언어로 얻는다.
    await enterMainMenu(page); const help = await page.evaluate(() => window.netstorm._resources.translate('Help')), technical = await page.evaluate(() => window.netstorm._resources.translate('Technical Help'));
    await clickLabel(help); await clickLabel(technical); await checkDialog('main');
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
    // 실제 브리핑과 최초 안내만 닫고 미션을 시작한다.
    for (let attempt = 0; attempt < 180; attempt += 1) {
        // 미션의 연결 준비 상태와 현재 대화창의 마지막 단추 이름을 읽는다.
        const state = await page.evaluate(() => ({ ready: Boolean(window.netstorm._campaignWorld?.session().localConnectionReady()), label: window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null }));
        if (state.label && !/^(Cancel|취소)$/u.test(state.label)) await clickLabel(state.label);
        if (state.ready && !state.label) break; await page.waitForTimeout(500); if (attempt === 179) throw new Error('미션 준비 시간 초과');
    }
    await page.evaluate(() => { window.__technicalWorld = window.netstorm._campaignWorld; }); await page.locator('[data-netstorm="game-menu-button"]').click();
    // 게임 메뉴의 토큰, 항목 이름, About 항목 문구를 함께 읽는다.
    const bar = await page.evaluate(() => { const app = window.netstorm, menu = app._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()), about: app._resources.translate('About') }; });
    // 게임 메뉴에서 About 행의 위치를 찾아 눌러 하위 메뉴를 연다.
    const index = bar.rows.indexOf(bar.about); assert.ok(index >= 0); const about = await clickMenuRow(bar.token, index);
    // About 하위 메뉴에서 기술 도움말 행을 눌러 열린 창을 검사한다.
    const techIndex = await page.evaluate(({ token, label }) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(label), { token: about, label: technical }); assert.ok(techIndex >= 0); await clickMenuRow(about, techIndex); await checkDialog('mission');
    report.sameWorld = await page.evaluate(() => window.__technicalWorld === window.netstorm._campaignWorld && window.netstorm._campaignWorld.session().localConnectionReady()); assert.equal(report.sameWorld, true);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); report.ok = true;
} catch (error) { report.error = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
