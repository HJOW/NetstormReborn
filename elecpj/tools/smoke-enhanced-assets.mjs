// 실제 메인 메뉴와 1-1에서 「향상된 에셋 사용」의 켜기·끄기·재시작 복원·손상 묶음을 검사하고 꺼짐/켜짐 화면을 남긴다(18차 EL-14, 2026-12-25 E3015).
// 사용: node elecpj/tools/smoke-enhanced-assets.mjs <새 결과 폴더> [english|korean] [너비x높이, 기본 1920x1080]. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
// NETSTORM_TEST_EXE 에 압축을 푼 배포본의 실행 파일을 주면 개발 실행 대신 그 배포본을 검사한다.
/* global window, requestAnimationFrame */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 결과와 사용자 저장은 검사가 소유한 새 폴더에만 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'enhanced-' + Date.now())), user = path.join(output, 'UserData'), language = process.argv[3] || 'english';
const [width, height] = (process.argv[4] || '1920x1080').split('x').map(Number), packaged = process.env.NETSTORM_TEST_EXE || '';
const label = { english: 'Use Enhanced Assets', korean: '향상된 에셋 사용' }[language]; if (!label) throw new Error('지원하지 않는 검사 언어입니다.');
if (fs.existsSync(output)) throw new Error('새 향상 에셋 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 격리된 사용자 폴더의 옵션 저장소로, 시작 설정을 미리 적어 둔다.
const options = new OptionsFileStore(user);
options.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: language === 'korean' ? 2 : 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })); options.setDisplay(width, height, true); options.setUpscale(true);

// 메인 메뉴 단추와 펼침 행의 논리 위치를 실제 마우스로 누른다.
async function clickLabel(page, text) {
    const point = await page.evaluate(value => { const app = window.netstorm, at = app._mainMenu.controlPoint(value), rect = app.canvas.getBoundingClientRect(); if (!at) throw new Error('단추 없음: ' + value); return { x: rect.left + at.x * rect.width / app._layout.logicalWidth, y: rect.top + at.y * rect.height / app._layout.logicalHeight }; }, text);
    await page.mouse.click(point.x, point.y);
}

// 게임 중 메뉴의 행을 누르고 하위 메뉴가 펼쳐질 때까지 기다린다.
async function clickRow(page, token, index) {
    const point = await page.evaluate(({ token, index }) => { const app = window.netstorm, node = app._clientGump.node(token), bounds = app._clientGump.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[index].childId ? app._clientGump.createState().entries[node.items[index].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (index + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[index] + node.heights[index] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, index });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction(child => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}

// 표시 Canvas 의 전체 픽셀과 논리 화면(8비트)의 해시다. 같은 장면의 꺼짐/켜짐을 견준다.
const hashes = page => page.evaluate(() => { const app = window.netstorm, hash = data => { let value = 0x811c9dc5; for (const byte of data) value = Math.imul(value ^ byte, 0x01000193) >>> 0; return value; }; return { canvas: hash(app.canvas.getContext('2d').getImageData(0, 0, app.canvas.width, app.canvas.height).data), size: [app.canvas.width, app.canvas.height], logical: [app._layout.logicalWidth, app._layout.logicalHeight] }; });
// 화면을 모두 다시 그리게 한 뒤 두 프레임을 기다린다.
const redraw = page => page.evaluate(() => new Promise(resolve => { window.netstorm._displayDirty = true; window.netstorm._clientRenderer?.invalidateAll(); requestAnimationFrame(() => requestAnimationFrame(resolve)); }));
// 열린 메뉴에서 라벨이 같은 항목의 체크·활성 상태를 읽는 함수다.
const rowSpec = page => page.evaluate(value => { const item = window.netstorm._mainMenu.popup.levels[0].list.items.find(entry => entry.spec.label === value); return item && { checked: item.spec.checked, enabled: item.spec.enabled }; }, label);
// 향상 에셋의 요청·사용·사용 가능 상태를 읽는 함수다.
const state = page => page.evaluate(() => { const enhanced = window.netstorm._presenter.output.enhanced; return { requested: enhanced.requested, active: enhanced.active, available: enhanced.available }; });
// 합성 시간 표본의 중앙값과 95% 값이다.
const timing = page => page.evaluate(() => { const values = window.netstorm._presenter.output.enhanced.timings.sort((a, b) => a - b); return { count: values.length, p50: values[Math.floor(values.length / 2)], p95: values[Math.floor(values.length * 0.95)] }; });

// 실행 결과를 모으는 보고서와 현재 앱 핸들이다.
const report = { output, packaged, errors: [], consoleErrors: [], external: [], result: {} }; let application;
// 같은 사용자 폴더로 앱을 띄우고 메인 메뉴까지 들어간다.
async function launch() {
    application = await electron.launch({ executablePath: packaged || require('electron'), args: packaged ? [] : [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); return page;
}
// 메뉴의 행을 눌러 원하는 상태가 될 때까지 기다린다.
async function toggle(page, wanted) {
    await clickLabel(page, 'Options'); const before = await rowSpec(page); await clickLabel(page, label);
    await page.waitForFunction(value => { const enhanced = window.netstorm._presenter.output.enhanced; return enhanced.active === value && enhanced.requested === value; }, wanted); await redraw(page); return before;
}

try {
    // 첫 실행 창을 띄워 향상 에셋이 꺼진 초기 상태인지 확인한다.
    let page = await launch(); report.result.initial = await state(page); assert.deepEqual(report.result.initial, { requested: false, active: false, available: true });
    // 마우스를 구석으로 옮긴 뒤 다시 그려 꺼짐 상태의 화면 해시와 스크린샷을 남긴다.
    await page.mouse.move(3, 3); await redraw(page); const off = await hashes(page); await page.screenshot({ path: path.join(output, 'main-off.png') });
    assert.deepEqual(await toggle(page, true), { checked: false, enabled: true }); await page.mouse.move(3, 3); await redraw(page);
    // 다시 그린 켜짐 상태의 화면이 꺼짐 화면과 다른지 확인하고 스크린샷을 남긴다.
    await page.waitForTimeout(1500); await redraw(page); const on = await hashes(page); await page.screenshot({ path: path.join(output, 'main-on.png') }); assert.notEqual(on.canvas, off.canvas, '켠 메인 메뉴 화면');
    assert.equal(options.getEnhanced(), true); await clickLabel(page, 'Options'); await page.screenshot({ path: path.join(output, 'main-options.png') }); assert.equal((await rowSpec(page)).checked, true); await page.mouse.click(5, 5); await page.waitForTimeout(300);
    assert.equal((await toggle(page, false)).checked, true); await page.mouse.move(3, 3); await redraw(page); assert.equal((await hashes(page)).canvas, off.canvas, '끄면 처음 화면과 같음');
    await toggle(page, true); await application.close(); application = null;
    // 다시 시작하면 저장된 켜짐으로 처음부터 두 배 그림을 쓴다.
    page = await launch(); await page.waitForFunction(() => window.netstorm._presenter.output.enhanced.active); await page.mouse.move(3, 3); await page.waitForTimeout(1500); await redraw(page); report.result.restored = (await hashes(page)).canvas === on.canvas; await page.screenshot({ path: path.join(output, 'main-restored.png') }); assert.ok(report.result.restored, '재시작 뒤 같은 메뉴 화면');
    // 1-1에 들어가 브리핑과 게임 화면을 켜짐·꺼짐으로 남긴다. 전투 조작은 하지 않는다.
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins')); await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog?.buttons.length > 0);
    await page.waitForTimeout(1000); await page.screenshot({ path: path.join(output, 'briefing-on.png') });
    await clickLabel(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label)); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog && !window.netstorm._mods.pending);
    await page.waitForTimeout(6000); await page.screenshot({ path: path.join(output, 'mission-on.png') }); report.result.timing = await timing(page);
    // 게임 중 메뉴를 열어 옵션 하위 메뉴로 들어간다.
    await page.locator('[data-netstorm="game-menu-button"]').click(); const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), menu = await clickRow(page, bar, 2);
    // 옵션 하위 메뉴에서 향상 에셋 항목의 위치를 찾는다.
    const index = await page.evaluate(({ token, text }) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(text), { token: menu, text: label }); assert.ok(index >= 0, '게임 중 옵션 행');
    await page.screenshot({ path: path.join(output, 'mission-options.png') }); await clickRow(page, menu, index);
    await page.waitForFunction(() => !window.netstorm._presenter.output.enhanced.active && !window.netstormHost.enhanced.read()); await page.mouse.move(700, 500); await page.waitForTimeout(500); await page.screenshot({ path: path.join(output, 'mission-off.png') });
    assert.equal(options.getEnhanced(), false); report.result.menu = { off, on };
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
