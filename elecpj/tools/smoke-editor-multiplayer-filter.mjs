// 실제 Electron에서 멀티 fort의 편집 목록 분류와 직접 ReadFort 경로를 관찰한다.
// 사용: node elecpj/tools/smoke-editor-multiplayer-filter.mjs <새 결과 폴더>. NETSTORM_EXPECT_FILTER=1이면 직접 열기도 거부돼야 한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 이전 실제 LAN 시험에서 생성한 fort의 복사본만 새 사용자 폴더에 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'editor-mp-filter-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
// 격리된 사용자 폴더와 커스텀 맵 D 폴더 경로를 만든다.
const user = path.join(output, 'UserData'), directory = path.join(user, 'CustomMaps', 'd'); fs.mkdirSync(directory, { recursive: true });
// 멀티플레이 분류를 확인할 생성된 멀티 Fort 고정 자료를 읽는다.
const source = fs.readFileSync(path.join(root, 'tests/fixtures/nb14-generated-multiplayer.fort'));
// Fort의 상태 구역 시작 위치를 계산해 17번째 바이트가 0인지 확인한다.
const state = 2 + source.readUInt16LE(2) + 2; assert.equal(source[state + 17], 0);
fs.writeFileSync(path.join(directory, 'NB14Multiplayer.fort'), source, { flag: 'wx' });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 오류, 외부 접속, 결과를 모으는 보고서와 앱·페이지 참조다.
const report = { errors: [], external: [], result: null }; let application, page;

// 실제 메뉴 단추의 논리 좌표를 마우스로 누른다.
async function click(label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

try {
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    report.multiplayer = await page.evaluate(() => window.netstormHost.editorCatalog.list({ listMode: 0 }).rows.some(row => row.name.toLowerCase() === 'nb14multiplayer'));
    await click('Edit'); await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some(item => item.command?.name === 'ReadFort'));
    report.edit = await page.evaluate(() => ({ listed: window.netstormHost.editorCatalog.list({ listMode: 2 }).rows.some(row => row.name.toLowerCase() === 'nb14multiplayer'), visible: window.netstorm._mainMenu.dialog.menu.items.some(item => item.command?.argument?.toLowerCase() === 'nb14multiplayer') }));
    assert.equal(report.multiplayer, true); assert.deepEqual(report.edit, { listed: false, visible: false }); await page.screenshot({ path: path.join(output, 'edit-list.png') });
    // 사용자 목록에 없는 이름을 명령으로 직접 전달한 뒤 실제 State가 무엇을 설치하는지만 관찰한다.
    await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'NB14Multiplayer' }));
    await page.waitForTimeout(5000);
    report.direct = await page.evaluate(() => ({ world: Boolean(window.netstorm._campaignWorld), loaded: Boolean(window.netstorm._campaignWorld?.session().loaded), fort: window.netstorm._clientFort.current(), phase: window.netstorm._clientLocal.state().phase[0] }));
    if (process.env.NETSTORM_EXPECT_FILTER === '1') { assert.equal(report.direct.world, false); assert.equal(report.direct.loaded, false); assert.notEqual(report.direct.fort.toLowerCase(), 'nb14multiplayer'); }
    assert.deepEqual(report.external, []); report.result = 'observed';
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
