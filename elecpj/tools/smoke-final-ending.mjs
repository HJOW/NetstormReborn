// 최종 미션 성공 안내 확인 → 전체 화면 엔딩 → 종료 입력 → 메인 메뉴 → 완료 파일 저장/재실행을 실제 Electron 창에서 확인한다(EL-END-01).
// 사용: node elecpj/tools/smoke-final-ending.mjs <새 결과 폴더> [--language korean]. 배포본은 NETSTORM_TEST_PACKAGE 에 압축 해제 폴더를 지정한다.
// 승패는 실제 판정기가 읽는 적 Player 활성 플래그를 바꿔 만든다. 자연 최종 승리(EL-END-02, 사용자 확인)와는 구별한다.
// 창을 띄우므로 AGENTS.md 의 예외 호스트이거나 실행 확인을 받은 곳에서만 실행하며 사용자 자료는 결과 폴더 아래로 격리한다.
// (2026-12-18 WB04-E2798: 공유 엔딩 흐름의 Electron 확인 추가)
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

// 제품 루트의 Electron·저장 장치를 빌린다. renderer 에 Node 권한을 켜지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json')), webRequire = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = webRequire('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const korean = process.argv.includes('--language') && process.argv[process.argv.indexOf('--language') + 1] === 'korean';
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'final-ending-' + Date.now()));
const packageDirectory = process.env.NETSTORM_TEST_PACKAGE || '';
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 시험이 실제 사용자 설정을 건드리지 않도록 쓰는 결과 폴더 안의 사용자 데이터 경로이다.
const user = path.join(output, 'UserData');
// 결과 보고 객체이며 끝에 report.json 으로 남긴다.
const report = { output, language: korean ? 'korean' : 'english', packageDirectory: packageDirectory || null, errors: [], external: [], configurations: [], ok: false };
// 검사에서 띄우는 Electron 앱 핸들이다.
let application;

// 저장 진행에서 완료 값을 대소문자 무시로 읽는다.
const completed = (text) => Object.entries(JSON.parse(text ?? '{}').values ?? {}).find(([key]) => key.toLowerCase() === 'donefinalconfrontation')?.[1];
// 지정한 배포판 또는 개발 실행을 같은 격리 사용자 자료로 연다.
async function launch() {
    application = packageDirectory ? await launchPackagedTest(packageDirectory, user) : await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(180000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', (request) => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); return page;
}
// 현재 버튼의 논리 좌표를 실제 마우스로 누른다.
async function clickLabel(page, label) {
    await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
    const point = await page.evaluate((text) => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}
// 열린 안내 창을 주 단추로 닫고 게임 시계가 흐를 때까지 반복한다.
async function closeDialogs(page) {
    // 안내 창이 열려 있으면 마지막 단추로 닫으며 게임 시계가 흐를 때까지 최대 40번 반복한다.
    for (let index = 0; index < 40; index += 1) {
        const state = await page.evaluate(() => ({ button: window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null, paused: window.netstorm._gameClock.paused() }));
        if (state.button !== null) { await clickLabel(page, state.button); await page.waitForTimeout(500); continue; }
        if (!state.paused) { await page.waitForTimeout(400); if (!(await page.evaluate(() => window.netstorm._gameClock.paused() || Boolean(window.netstorm._mainMenu.dialog)))) return; continue; }
        await page.waitForTimeout(500);
    }
    await page.waitForFunction(() => !window.netstorm._gameClock.paused());
}
// 논리 화면 색 번호와 화면 크기에 최근접으로 늘린 원본 승리 그림의 불일치 픽셀 수를 센다.
async function compare(page, image) {
    // 논리 화면의 색 번호와 승리 화면 상태를 브라우저에서 base64로 가져온다.
    const surface = await page.evaluate(() => { const s = window.netstorm._surface; let text = ''; for (let i = 0; i < s.pixels.length; i += 32768) text += String.fromCharCode(...s.pixels.subarray(i, i + 32768)); return { width: s.width, height: s.height, data: btoa(text), active: window.netstorm._finalEnding.active, layout: [window.netstorm._layout.logicalWidth, window.netstorm._layout.logicalHeight, window.netstorm._layout.canvasWidth, window.netstorm._layout.canvasHeight], upscale: window.netstorm._presenter.output?.selected ?? null, fullScreen: window.netstorm._hostScreenMode()?.fullScreen ?? false }; });
    const pixels = Buffer.from(surface.data, 'base64'); let mismatches = 0;
    // 화면의 각 줄을 돌며 최근접 확대한 원본 그림과 색 번호가 다른 픽셀을 센다.
    for (let y = 0; y < surface.height; y += 1) {
        const row = Math.floor((y * image.height) / surface.height) * image.width;
        // 한 줄의 픽셀을 돌며 확대한 원본 그림의 색 번호와 다른 것을 센다.
        for (let x = 0; x < surface.width; x += 1) if (pixels[y * surface.width + x] !== image.indices[row + Math.floor((x * image.width) / surface.width)]) mismatches += 1;
    }
    return { ...surface, data: undefined, mismatches };
}

try {
    // 원본 승리 그림을 읽을 GIF 해석기를 불러온다.
    const { decodeBackgroundGif } = await import('../../webpj/www/assets/gif.js');
    // 원본 victory.gif를 해석해 비교 기준 그림을 만든다.
    const image = decodeBackgroundGif(new Uint8Array(fs.readFileSync(path.join(root, '../webpj/www/data/d/victory.gif'))));
    // 격리한 사용자 폴더의 옵션 저장소를 만들어 시작 설정을 쓴다.
    const store = new OptionsFileStore(user);
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: korean ? 2 : 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    // 최종 미션이 열리도록 튜토리얼 6개를 완료 값으로 채운다.
    const done = {}; for (const name of ['Tutorial1', 'Tutorial2', 'Tutorial3', 'Tutorial4', 'Tutorial5', 'Tutorial6']) done[`Done${name}`] = '1';
    store.setItem('netstorm.progress', JSON.stringify({ version: 1, values: done }));
    // 준비한 사용자 폴더로 앱을 띄운 첫 화면이다.
    let page = await launch();
    await page.evaluate(() => window.netstorm._runDialogCommand({ name: 'MissionBegin', argument: 'finalconfrontation' }));
    await page.waitForFunction(() => window.netstorm._campaignWorld && window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1);
    await closeDialogs(page);
    // 상대 소유자 2~5의 플레이어 기록 값을 0으로 만들어 승리 조건을 성립시킨다.
    await page.evaluate(() => { const records = window.netstorm._campaignWorld.session().playerRecords(); for (const owner of [2, 3, 4, 5]) records[owner * 180 + 0x50] = 0; });
    await page.waitForFunction(() => window.netstorm._finalEnding.armed && window.netstorm._mainMenu.dialog?.buttons?.length);
    report.beforeConfirm = store.getItem('netstorm.progress'); assert.equal(String(completed(report.beforeConfirm)), '1', '성공 대본이 완료 값을 파일에 기록');
    await clickLabel(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label));
    await page.waitForFunction(() => window.netstorm._finalEnding.active);
    // 지원 화면비와 FSR 해상도, 전체화면/창 전환마다 같은 그림이 다시 맞춰지는지 확인한다. 표시 방식은 사용자 전환만 적용한다.
    const configurations = [['4x3', null], ['16x9', [1280, 720]], ['16x10', [1280, 800]], ['fsr-1920x1080', [1920, 1080]], ['fsr-2560x1440', [2560, 1440]]];
    // 지원 화면비와 FSR 해상도마다 화면을 바꿔 가며 승리 그림을 비교한다.
    for (const [name, size] of configurations) {
        if (size) await page.evaluate(([w, h]) => window.netstorm._applyDisplaySize(w, h), size);
        await page.waitForTimeout(700);
        // 현재 해상도의 그림 비교 결과를 이름과 함께 보고서에 추가한다.
        const row = { name, ...(await compare(page, image)) }; report.configurations.push(row);
        assert.equal(row.active, true, name); assert.equal(row.mismatches, 0, `${name} 승리 그림 불일치`);
        await page.screenshot({ path: path.join(output, `${name}.png`) });
    }
    // 전체화면 전환(Alt+Enter)은 엔딩을 끝내지 않고 새 화면에 그대로 다시 맞춘다. 끝낸 뒤 창으로 되돌린다.
    await page.keyboard.press('Alt+Enter'); await page.waitForFunction(() => window.netstorm._hostScreenMode()?.fullScreen === true); await page.waitForTimeout(700);
    // 전체화면 상태에서의 그림 비교 결과를 보고서에 추가한다.
    const full = { name: 'fullscreen', ...(await compare(page, image)) }; report.configurations.push(full);
    assert.equal(full.active, true); assert.equal(full.mismatches, 0); await page.screenshot({ path: path.join(output, 'fullscreen.png') });
    await page.keyboard.press('Alt+Enter'); await page.waitForFunction(() => window.netstorm._hostScreenMode()?.fullScreen === false); await page.waitForTimeout(500);
    assert.equal(await page.evaluate(() => window.netstorm._finalEnding.active), true, '창 전환 뒤에도 엔딩 유지');
    // 새 입력으로 종료하면 메인 메뉴가 복원된다. 영어는 Esc, 한국어는 왼쪽 클릭이다.
    if (korean) { const box = await page.locator('canvas:not([aria-hidden="true"])').boundingBox(); await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2, { delay: 80 }); }
    else await page.keyboard.press('Escape');
    await page.waitForFunction(() => !window.netstorm._campaignWorld && !window.netstorm._campaignDisplayActive() && window.netstorm.state === 'mainMenu' && !window.netstorm._finalEnding.active);
    report.after = await page.evaluate(() => ({ dialog: Boolean(window.netstorm._mainMenu.dialog), paused: window.netstorm._gameClock.paused(), title: document.title }));
    assert.equal(report.after.dialog, false); assert.equal(report.after.paused, false);
    assert.ok(!report.after.title.includes('Final Confrontation') && !report.after.title.includes('최후의 대결'), '메인 메뉴 창 제목');
    await page.screenshot({ path: path.join(output, 'menu.png') });
    report.saved = store.getItem('netstorm.progress'); assert.equal(String(completed(report.saved)), '1');
    assert.ok(fs.existsSync(path.join(user, 'Saves', 'options.cfg')), 'Saves/options.cfg 저장'); fs.copyFileSync(path.join(user, 'Saves', 'options.cfg'), path.join(output, 'options-after.cfg'));
    await application.close(); application = null;
    // 같은 사용자 파일로 다시 시작해 완료 값과 목록 표시가 남는지 확인한다.
    page = await launch();
    report.reloaded = new OptionsFileStore(user).getItem('netstorm.progress'); assert.equal(String(completed(report.reloaded)), '1');
    await clickLabel(page, await page.evaluate(() => window.netstorm._menuLabel('Campaign')));
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.length);
    report.campaignItems = await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.map((item) => ({ label: item.label, command: item.command })));
    // 캠페인 목록에서 Complete Victory 분류(offical5) 항목을 찾는다.
    const category = report.campaignItems.find((item) => JSON.stringify(item.command ?? '').toLowerCase().includes('offical5'));
    assert.ok(category, 'Complete Victory 분류');
    await clickLabel(page, category.label);
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name === 'MissionBegin'));
    report.completedItem = await page.evaluate(() => window.netstorm._mainMenu.dialog.menu.items.filter((item) => item.command?.name === 'MissionBegin' && item.command.argument.toLowerCase() === 'finalconfrontation').map((item) => ({ label: item.label, checked: item.checked }))[0] ?? null);
    assert.equal(report.completedItem?.checked, true, '재실행 뒤 완료 표시');
    await page.screenshot({ path: path.join(output, 'reloaded-list.png') });
    // 엔딩 중 앱 닫기는 정상 종료 경로를 유지한다(같은 조건 안내 뒤 확인하고 quit, 종료 코드 0).
    await page.evaluate(() => { window.netstorm._onDialogCommand({ name: 'DoNothing' }); window.netstorm._runDialogCommand({ name: 'MissionBegin', argument: 'finalconfrontation' }); });
    await page.waitForFunction(() => window.netstorm._campaignWorld && window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1);
    await closeDialogs(page);
    // 상대 소유자 2~5의 플레이어 기록 값을 0으로 만들어 승리 조건을 성립시킨다.
    await page.evaluate(() => { const records = window.netstorm._campaignWorld.session().playerRecords(); for (const owner of [2, 3, 4, 5]) records[owner * 180 + 0x50] = 0; });
    await page.waitForFunction(() => window.netstorm._finalEnding.armed && window.netstorm._mainMenu.dialog?.buttons?.length);
    await clickLabel(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label));
    await page.waitForFunction(() => window.netstorm._finalEnding.active);
    if (!packageDirectory) {
        // 엔딩 재생 중 종료를 관찰하려고 앱 프로세스와 종료 약속을 잡는다.
        const child = application.process(), exit = new Promise((resolve) => child.once('exit', (code, signal) => resolve({ code, signal })));
        // 종료 요청부터 프로세스가 끝날 때까지의 시간을 재기 위한 시작 시각이다.
        const started = performance.now(); await page.evaluate(() => window.netstorm.quit()).catch((error) => { if (!/closed|destroyed/u.test(error.message)) throw error; });
        report.quitDuringEnding = await Promise.race([exit, new Promise((resolve) => setTimeout(() => resolve(null), 30000))]); report.quitDuringEndingMs = performance.now() - started;
        assert.equal(report.quitDuringEnding?.code, 0, '엔딩 중 종료'); application = null;
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); report.ok = true;
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ output, ok: report.ok, failure: report.failure?.split('\n')[0], configurations: report.configurations.map((row) => `${row.name}:${row.mismatches}`), completed: report.completedItem }));
}
