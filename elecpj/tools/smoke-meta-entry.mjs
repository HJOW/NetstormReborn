// 실제 창의 멀티 Fort에서 원문 전투 하강이 예약하는 next19를 넣어 메타 진입·표시·반납을 관찰한다(3차 LAN 메타, 2026-12-18 E2769).
// 사용: node elecpj/tools/smoke-meta-entry.mjs <새 결과 폴더>. 사용자 자료는 결과 폴더 아래로 격리한다.
// 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다. 전투·공격·포획 조작은 하지 않는다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 결과와 사용자 저장은 검사가 소유한 새 폴더에만 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-entry-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
const report = { errors: [], external: [], logs: [], stages: [] }; let application;

// 메인 메뉴 단추의 실제 화면 위치를 마우스로 누른다.
async function click(page, label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 70 });
}
// 현재 상태 다섯 블록과 World/메타 표시 여부를 읽기만 한다.
async function observe(page, name) {
    const row = await page.evaluate(() => { const app = window.netstorm, state = app._clientLocal.state(); return { phase: state.phase[0], current: state.current[0], next: state.next[0], world: Boolean(app._campaignWorld), challenge: Boolean(app._surfaceStorage?.ownerMode.challenge), loaded: app._campaignWorld?.session().loaded ?? null }; });
    report.stages.push({ name, ...row }); await page.screenshot({ path: path.join(output, name + '.png') }); return row;
}

try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: 1 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); else if (/State |Netstorm/u.test(message.text())) report.logs.push(message.text().slice(0, 200)); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    await page.evaluate(() => window.netstorm._gameData.set('lastMultiplayerFort', 'MetaEntry'));
    await click(page, 'Multiplayer');
    // 기본 이름 모달을 실제 키 입력으로 확정하고 일반 Fort 옵션 창까지 기다린다.
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('MetaUser', { delay: 45 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true, null, { timeout: 90000 });
    await observe(page, 'fort');
    // 원문 RequestFortDescend의 로컬 LAN 선택(-1) 결과와 같은 next19만 쓴다. 이후 흐름은 제품이 진행한다.
    await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x44 / 4] = 0xffffffff; });
    await page.waitForFunction(() => window.netstorm._surfaceStorage.ownerMode.challenge && window.netstorm._campaignWorld && window.netstorm._campaignWorld.session().loaded === false, null, { timeout: 90000 });
    await observe(page, 'meta-entered');
    // 로컬 서버 검색·시작·로그인 흐름이 진행할 시간을 주고 1초 간격으로 관찰한다.
    for (let second = 1; second <= 90; second += 1) {
        await page.waitForTimeout(1000);
        if (second % 15 === 0) await observe(page, 'meta-' + second);
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ stages: report.stages, errors: report.errors.slice(0, 8), failure: report.failure ?? null }, null, 2));
}
