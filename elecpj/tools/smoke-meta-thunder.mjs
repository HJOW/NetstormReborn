// 실제 메타 창의 채팅 .flash 명령이 현재 참가자 부모에 번개 Form을 붙이고 자연 종료하는지 관찰한다.
// 사용: node elecpj/tools/smoke-meta-thunder.mjs <새 결과 폴더>. 사용자 자료는 결과 폴더 아래로 격리한다.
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
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-thunder-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 오류, 외부 요청, 로그, 단계 기록과 앱 핸들이다.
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
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); else if (/State |Netstorm/u.test(message.text())) report.logs.push(message.text().slice(0, 200)); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    // 서버 진단 통과(원문 Options › Game)는 로그인 전에 켜야 방장이 될 수 있다.
    await page.evaluate(() => { const app = window.netstorm; app._gameData.set('lastMultiplayerFort', 'MetaEntry'); app._gameData.set('passedDiags', '1'); app.platform.extensions.invoke('client.optionsInterpreted', () => null, app); });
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
    // 로컬 서버 검색·시작·로그인 뒤 33 상태와 환영 창까지 기다린다.
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33, null, { timeout: 120000 });
    await page.waitForTimeout(3000);
    report.dialogs = await page.evaluate(() => { const app = window.netstorm; return { menu: Boolean(app._mainMenu?.dialog), tell: Boolean(app._tellDialog), buttons: (app._mainMenu?.dialog ?? app._tellDialog)?.buttons?.map(button => button.label) ?? [] }; });
    await page.waitForTimeout(1000); await observe(page, 'meta-welcome');
    // 환영 창을 닫고 메타 화면·참가자를 관찰한다.
    await click(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons[0].label));
    await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); await page.waitForTimeout(3000); await observe(page, 'meta-clear');
    // 원래 메서드를 그대로 실행한 직후 결과만 기록한다. 짧은 창 모드 효과를 CDP 폴링으로 놓치지 않기 위한 관찰 장치다.
    await page.evaluate(() => {
        const app = window.netstorm, original = app._startThunderFlash;
        window.__metaThunder = [];
        app._startThunderFlash = function (brightness) {
            const result = original.call(this, brightness);
            const pid = this._thunderProcesses.at(-1), process = this._clientKernel.get(pid), parent = this._clientChallenge.participantObject(this._clientGameplay.player.battleOwner);
            window.__metaThunder.push({ brightness, pid, form: process?.form, parent: process?.parent, expectedParent: parent, type: process ? this._surfaceStorage.pool.slot(process.form)[10] : null, challenge: this._surfaceStorage.ownerMode.challenge });
            return result;
        };
    });
    await page.locator('canvas').focus();
    await page.keyboard.press('Enter');
    await page.waitForFunction(() => window.netstorm._campaignProduction.ui.chat().inputVisible());
    await page.keyboard.type('.flash 64', { delay: 80 });
    await page.keyboard.press('Enter');
    await page.waitForFunction(() => window.__metaThunder.length > 0);
    report.thunder = await page.evaluate(() => window.__metaThunder);
    assert.equal(report.thunder.length, 1);
    // 관측한 번개 효과 기록의 첫 항목이다.
    const flash = report.thunder[0];
    assert.equal(flash.brightness, 64); assert.equal(flash.challenge, true);
    assert.ok(flash.pid > 0); assert.ok(flash.form > 0); assert.ok(flash.parent > 0);
    assert.equal(flash.parent, flash.expectedParent); assert.equal(flash.type, 55);
    await page.waitForFunction(pid => !window.netstorm._clientKernel.get(pid) && window.netstorm._thunderProcesses.length === 0, flash.pid);
    report.retired = await page.evaluate(form => ({ freeForm: Boolean(window.netstorm._surfaceStorage.pool.slot(form)[11] & 1), count: window.netstorm._thunderProcesses.length }), flash.form);
    assert.deepEqual(report.retired, { freeForm: true, count: 0 });
    await observe(page, 'meta-thunder-retired');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // 앱을 닫고 종료 코드를 보고서에 남긴다.
    if (application) { const process = application.process(); await application.close(); report.exitCode = process.exitCode; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ exitCode: report.exitCode, stages: report.stages, thunder: report.thunder, retired: report.retired, errors: report.errors.slice(0, 8), failure: report.failure ?? null }, null, 2));
}
