// 스커미시 설정과 시나리오 편집 웹 창을 실제 Electron 창의 여러 해상도와 전체화면에서 확인한다: 잘림, 글꼴, 누름 위치, 저장, 외부 접속.
// 사용: node elecpj/tools/smoke-web-panels.mjs <새 결과 폴더> [해상도 하나, 예: 1920x1080]. 해상도를 빼면 다섯 가지를 두 창씩 나눠 본다. 사용자 폴더는 결과 폴더 안에 둔다.
// NETSTORM_TEST_PACKAGE=<elecpj 압축 해제 폴더>를 주면 배포 실행 파일로 확인한다. 게임 창이 뜨므로 AGENTS.md의 실행 확인 규칙을 따른다. (2027-01-01 EL-E3095, EL-PANEL-1)
/* global window, document */
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json')), { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2]) throw new Error('새 결과 폴더가 필요합니다.');
const output = path.resolve(process.argv[2]), selected = process.argv[3], SIZES = ['640x480', '1280x720', '1280x1024', '1920x1080', '3840x2160']; // 가장 작은 화면, 와이드, 세로가 긴 화면, 업스케일링하는 두 화면이다.

// 한 해상도의 창 하나를 연다. 끝날 때 창을 닫고 실패 수를 준다.
async function run(size) {
    const folder = path.join(output, size), user = path.join(folder, 'UserData'), [width, height] = size.split('x').map(Number), options = new OptionsFileStore(user), errors = [], external = []; let failed = 0; if (fs.existsSync(folder)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(user, { recursive: true });
    const check = (name, passed, detail = '') => { failed += !passed; console.log(`${passed ? '통과' : '실패'} ${size} ${name} ${passed ? '' : JSON.stringify(detail)}`); }; // 확인 하나의 결과를 적는다.
    options.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 2, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })); options.setDisplay(width, height, true); options.setUpscale(width > 1280);
    const packaged = process.env.NETSTORM_TEST_PACKAGE, application = packaged ? await launchPackagedTest(packaged, user) : await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    try {
        const page = await application.firstWindow(); page.setDefaultTimeout(30000); page.on('pageerror', (error) => errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') errors.push(message.text()); }); page.on('request', (request) => { if (/^https?:/iu.test(request.url())) external.push(request.url()); });
        await page.goto('netstorm-app://game/index.html?mute&lang=ko'); await enterMainMenu(page); const shot = (name) => page.screenshot({ path: path.join(folder, name + '.png') });
        // 창이 화면을 벗어나거나 글자가 잘리는지 본다. 표와 목록은 안에서 스크롤한다.
        const clipped = (panel) => panel.evaluate((node) => { const box = node.getBoundingClientRect(), bad = []; for (const item of node.querySelectorAll('button,h2,h3,p,label>span')) { if (item.closest('.nsp-scroll,.nsp-list')) continue; const rect = item.getBoundingClientRect(); if (rect.left < box.left - 1 || rect.right > box.right + 1 || item.clientWidth && item.scrollWidth > item.clientWidth + 1) bad.push(item.textContent.slice(0, 30)); } const body = node.querySelector('.nsp-body'), save = node.querySelector('.nsp-foot .nsp-primary').getBoundingClientRect(); if (body.scrollWidth > body.clientWidth + 1) bad.push('가로 스크롤'); if (save.bottom > window.innerHeight + 1) bad.push('아래 단추'); return bad; });
        const skirmish = page.locator('[data-netstorm-panel=skirmish]'), open = () => page.evaluate(() => window.netstorm._openTell('Patch1101.Skirmish')); await open(); await skirmish.locator('[role=dialog]').waitFor(); await page.waitForTimeout(300); await shot('skirmish');
        check('글꼴은 게임의 글꼴이다', await page.evaluate(() => document.fonts.check('12px Galmuri11')) && /Galmuri11/u.test(await skirmish.evaluate((node) => window.getComputedStyle(node).fontFamily))); let bad = await clipped(skirmish); check('스커미시 창이 잘리지 않는다', !bad.length, bad);
        await skirmish.locator('[data-action=add-ally]').click(); await skirmish.locator('[data-unit=outpost]').click(); await page.keyboard.press('Escape'); await skirmish.waitFor({ state: 'detached' }); const values = JSON.parse(new OptionsFileStore(user).getItem('netstorm.settings')).values; check('고른 값이 options.cfg에 남는다', String(values.skirmishAiCount) === '2' && values.skirmishBans === 'outpost', values);
        await page.keyboard.press('Alt+Enter'); await page.waitForFunction(() => window.netstorm._hostScreenMode()?.fullScreen === true); await page.waitForTimeout(700); await open(); await skirmish.locator('[role=dialog]').waitFor(); await page.waitForTimeout(300); await shot('skirmish-fullscreen'); bad = await clipped(skirmish); check('전체화면에서도 잘리지 않는다', !bad.length, bad); await skirmish.locator('[data-action=cancel]').click(); await page.locator('canvas').first().focus(); await page.keyboard.press('Alt+Enter'); await page.waitForFunction(() => window.netstorm._hostScreenMode()?.fullScreen === false); await page.waitForTimeout(700);
        await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'TEST01' })); await page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; }, null, { timeout: 90000 }); await page.waitForTimeout(500);
        await page.evaluate(() => window.netstorm.platform.extensions.invoke('input.command', () => null, window.netstorm, { code: 0x0300e100, x: 0, y: 0 })?.()); const scenario = page.locator('[data-netstorm-panel=scenario]'); await scenario.locator('[role=dialog]').waitFor(); // 메뉴의 Scenario와 같은 명령이다.
        for (const tab of ['General', 'PlayerTab', 'Units', 'AiTab', 'Allies', 'Messages', 'Translate']) { await scenario.locator(`[data-tab=${tab}]`).click(); await page.waitForTimeout(120); await shot('scenario-' + tab); bad = await clipped(scenario); check(`시나리오 ${tab} 탭이 잘리지 않는다`, !bad.length, bad); }
        await scenario.locator('[data-tab=PlayerTab]').click(); await scenario.locator('[data-key=myStartMoney]').fill('6789'); await scenario.locator('[data-action=save]').click(); await scenario.waitFor({ state: 'detached' }); const file = ['D', 'd'].map((folder) => path.join(user, 'CustomMaps', folder, 'TEST01.nsmap')).find((name) => fs.existsSync(name)); check('저장한 파일이 생긴다', Boolean(file) && fs.readFileSync(file, 'utf8').includes('6789')); // 리눅스는 폴더 이름의 대소문자를 구별한다.
        check('오류와 외부 접속이 없다', !errors.length && !external.length, [...errors, ...external]);
    } finally { await application.close(); }
    return failed;
}

if (selected) process.exitCode = await run(selected).catch((error) => { console.log('중단 ' + selected + ' ' + (error.stack ?? error)); return 1; }) ? 1 : 0;
else {
    const queue = [...SIZES]; let failed = 0; const worker = async () => { for (let size = queue.shift(); size; size = queue.shift()) failed += await new Promise((done) => { spawn(process.execPath, [fileURLToPath(import.meta.url), output, size], { stdio: 'inherit' }).on('exit', (code) => done(code ? 1 : 0)); }); }; // 두 창씩 나눠 연다.
    await Promise.all([worker(), worker()]); console.log(failed ? '실패한 해상도 ' + failed : '모두 통과'); process.exitCode = failed ? 1 : 0;
}
