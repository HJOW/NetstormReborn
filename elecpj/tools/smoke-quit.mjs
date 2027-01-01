// 실제 메뉴/창/OS 종료·해상도 적용과 저장 재실행을 검사한다. 목표 수행·승리 조작 없이 캠페인1-1 진입과 메뉴만 진행한다.
// 사용: node elecpj/tools/smoke-quit.mjs [결과 폴더]. NETSTORM_QUIT_CASES로 알려진 사례 ID 일부만 선택할 수 있다.
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
import { spawn } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { createConnection } from 'node:net';
import os from 'node:os';
import * as codec from '../src/host/options-codec.js';

// 자기 Electron과 기존 Playwright만 쓰고 각 실행은 독립 사용자 루트를 갖는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { chromium } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(import.meta.url)('../main/options-file-store.js');
// 처음 받은 소스에서도 기본 결과 디렉터리의 부모가 있어야 한다.
fs.mkdirSync(path.join(root, 'out'), { recursive: true });
// 결과 폴더를 정하고 실행할 수 있는 전체 종료 검사 경우의 이름을 나열한다.
const output = path.resolve(process.argv[2] || fs.mkdtempSync(path.join(root, 'out/quit-'))), allCases = ['en-main', 'ko-main', 'en-mission', 'ko-mission', 'native-close', 'native-app', 'en-reset', 'ko-reset'];
// 환경 변수로 고른 검사 경우만 돌리며, 지정하지 않으면 전체를 돈다.
const cases = (process.env.NETSTORM_QUIT_CASES || allCases.join(',')).split(',');
// 해상도 검사는 같은 실제 PID/모드 준비/창 닫기 드라이버를 재사용하되 기본 종료8경우와 구분한다.
assert.ok(cases.length && cases.every((id) => [...allCases, 'en-display', 'ko-display', 'en-fullscreen', 'ko-fullscreen'].includes(id))); fs.mkdirSync(output, { recursive: true });
// 검사 결과를 경우별로 모으는 보고서 객체이다.
const report = { output, cases: [] };

// Node inspector 없이 제품 진입점을 실행하는 임시 검사 부트스트랩이다. 두 고정 닫기 명령만 부모의 로컬 pipe에서 받는다.
const bootstrapFile = path.join(root, `.quit-probe-${randomUUID()}.cjs`);
// 실제 모드 저장소의 초기 적재 결과만 읽는다. 게임 상태/시각/미션을 변경하지 않는다.
const readyExpression = "new Promise((resolve) => { const deadline = Date.now() + 20000; const check = () => { const app = window.netstorm; if (app?._mods && (app._mods.store.loaded || app._mods.error || Date.now() > deadline)) resolve({ modsReady: app._mods.store.loaded, error: app._mods.error }); else setTimeout(check, 25); }; check(); })";
fs.writeFileSync(bootstrapFile, `// 실제 제품 진입점과 부모의 로컬 고정 종료 명령만 연결하는 임시 검사 파일이다.\nconst { app, BrowserWindow } = require('electron');\n// 초기 Worker 검증이 끝난 뒤 CDP를 붙이도록 실제 읽기 전용 준비 관측을 보낸다.\napp.on('will-quit', () => console.info('NETSTORM_DRIVER_WILL_QUIT')); app.on('quit', () => console.info('NETSTORM_DRIVER_QUIT')); app.on('browser-window-created', (event, window) => { window.on('closed', () => console.info('NETSTORM_DRIVER_WINDOW_CLOSED')); window.webContents.on('will-prevent-unload', () => console.info('NETSTORM_DRIVER_UNLOAD_BLOCKED')); window.webContents.on('did-fail-load', (event, code, description, url) => console.error('NETSTORM_DRIVER_LOAD_FAILED', code, description, url)); setTimeout(() => { if (!window.isDestroyed()) console.info('NETSTORM_DRIVER_NAV ' + JSON.stringify({url:window.webContents.getURL(),loading:window.webContents.isLoading(),visible:window.isVisible(),fullScreen:window.isFullScreen()})); }, 10000).unref(); window.webContents.once('did-finish-load', () => { window.webContents.executeJavaScript(${JSON.stringify(readyExpression)}).then((state) => console.info('NETSTORM_DRIVER_READY ' + JSON.stringify(state)), (error) => console.error(error)); }); });\n// 외부 TCP 없이 검사마다 다른 Named Pipe/Unix socket만 연다.\nconst server = require('node:net').createServer((socket) => {\nlet input = ''; // 완성되지 않은 한 줄만 보관한다.\nsocket.setEncoding('utf8'); socket.on('error', () => {});\n// 임의 코드/경로를 해석하지 않고 두 정해진 동작만 수행한다.\nsocket.on('data', (chunk) => { input += chunk; let end; while ((end = input.indexOf('\\n')) >= 0) { const command = input.slice(0, end); input = input.slice(end + 1); if (command === 'close-window') BrowserWindow.getAllWindows()[0]?.close(); else if (command === 'quit-app') app.quit(); socket.destroy(); } });\n});\n// 검사 전용 pipe가 앱의 종료를 붙잡지 않게 명시적으로 반납한다.\nserver.listen(process.env.NETSTORM_QUIT_CONTROL); server.unref(); app.once('will-quit', () => server.close());\nrequire('./main/main.js');\n`, { flag: 'wx', encoding: 'utf8' });
process.once('exit', () => { assert.equal(path.dirname(bootstrapFile), root); assert.ok(path.basename(bootstrapFile).startsWith('.quit-probe-')); try { fs.unlinkSync(bootstrapFile); } catch (error) { if (error.code !== 'ENOENT') throw error; } });

// 실제 Electron PID를 직접 소유한다. Chromium CDP만 연결하며 Node debugger는 켜지 않는다.
async function launch(userRoot, record) {
    const control = process.platform === 'win32' ? ['', '', '.', 'pipe', `netstorm-quit-${randomUUID()}`].join('\\') : path.join(os.tmpdir(), `netstorm-quit-${randomUUID().slice(0, 16)}.sock`); // 부모만 아는 로컬 검사 주소다.
    const env = { ...process.env, NETSTORM_USER_DATA: userRoot, NETSTORM_QUIT_CONTROL: control }; delete env.NODE_OPTIONS; // 개인 Node 디버거 옵션을 검사 앱에 상속하지 않는다.
    const child = spawn(executablePath, ['--remote-debugging-port=0', bootstrapFile], { env, stdio: ['ignore', 'pipe', 'pipe'], windowsHide: false });
    let stderr = '', stdout = '', resolveEndpoint, rejectEndpoint, resolveReady, rejectReady, resolveExit; // 시작 주소와 진단만 제한된 길이로 보관한다.
    const endpoint = new Promise((resolve, reject) => { resolveEndpoint = resolve; rejectEndpoint = reject; });
    const ready = new Promise((resolve, reject) => { resolveReady = resolve; rejectReady = reject; });
    const timer = setTimeout(() => rejectEndpoint(new Error('Chromium 시작 시간 초과: ' + stderr)), 60000);
    const readyTimer = setTimeout(() => rejectReady(new Error('앱 초기 적재 대기 시간 초과: ' + stdout + stderr)), 60000);
    const exit = new Promise((resolve) => { resolveExit = resolve; child.once('exit', (code, signal) => { clearTimeout(timer); clearTimeout(readyTimer); rejectEndpoint(new Error('주소 준비 전 종료: ' + code)); rejectReady(new Error('준비 관측 전 종료: ' + code)); if (process.platform !== 'win32') { assert.equal(path.dirname(control), os.tmpdir()); assert.ok(path.basename(control).startsWith('netstorm-quit-')); try { fs.unlinkSync(control); } catch (error) { if (error.code !== 'ENOENT') throw error; } } resolve({ code, signal }); }); });
    child.once('error', (error) => { clearTimeout(timer); clearTimeout(readyTimer); rejectEndpoint(error); rejectReady(error); resolveExit({ error: error.message }); });
    child.stderr.on('data', (chunk) => { stderr = (stderr + chunk).slice(-32768); const match = stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u); if (match) { clearTimeout(timer); resolveEndpoint(match[1]); } });
    child.stdout.on('data', (chunk) => { stdout = (stdout + chunk).slice(-32768); const match = stdout.match(/NETSTORM_DRIVER_READY ([^\r\n]+)\r?\n/u); if (match) { clearTimeout(readyTimer); resolveReady(JSON.parse(match[1])); } });
    let browser;
    try {
        const [address, startup] = await Promise.all([endpoint, ready]); assert.equal(startup.modsReady, true, JSON.stringify(startup));
        browser = await chromium.connectOverCDP(address);
        const context = browser.contexts()[0], page = context.pages()[0] || await context.waitForEvent('page'); // 실제 첫 제품 창이다.
        record.pid = child.pid; (record.pids ??= []).push(child.pid); record.startup = startup; return { child, exit, browser, page, control, diagnostics: () => ({ stdout, stderr }) };
    } catch (error) { child.kill(); await exit; await browser?.close().catch(() => {}); throw error; }
}

// 렌더러를 우회해 실제 BrowserWindow.close/app.quit을 호출하도록 자기 검사 pipe에 고정 동작만 보낸다.
function closeNative(application, command) {
    assert.ok(['close-window', 'quit-app'].includes(command));
    return new Promise((resolve, reject) => { const socket = createConnection(application.control); socket.once('error', reject); socket.once('connect', () => socket.end(command + '\n', resolve)); });
}

// 실제 프로세스의 정상 종료를 제한 시간 안에 관찰한다. 도구 종료 뒤 타이머가 프로세스를 붙잡지 않는다.
function exited(application, timeout = 30000) {
    const child = application.child;
    if (child.exitCode !== null) return Promise.resolve({ code: child.exitCode });
    return new Promise((resolve) => { const timer = setTimeout(() => resolve({ timeout: true, pid: child.pid, code: child.exitCode, diagnostics: application.diagnostics() }), timeout); application.exit.then((result) => { clearTimeout(timer); resolve(result); }); });
}

// 게임이 제공한 현재 실제 돌 버튼/대화상자 위치를 사용자 마우스로 누른다.
async function clickLabel(page, label) {
    const point = await page.evaluate((text) => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('단추 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

// 실제 시작 입력으로 클릭 화면과 타이틀을 지나간다. 사용자 설정은 지정한 native cfg에서 읽는다.
async function start(application, record) {
    const page = application.page; page.setDefaultTimeout(90000);
    page.on('pageerror', (error) => record.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { if (message.type() === 'error') record.errors.push(message.text()); if (message.text().includes('QUIT_SESSION_END')) record.endEvents.push(message.text()); if (message.text() === 'QUIT_INSTALL_WAS_PENDING true') record.pendingWriteObserved = true; if (message.text() === 'HOST_CLOSE_DRAIN') record.closeDrained = true; });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas:not([aria-hidden="true"])').click();
    await page.waitForFunction(() => ['title', 'mainMenu'].includes(window.netstorm.state));
    if (await page.evaluate(() => window.netstorm.state === 'title')) await page.locator('canvas:not([aria-hidden="true"])').click();
    await page.waitForFunction(() => window.netstorm.state === 'mainMenu' && !window.netstorm._mainMenu.dialog && window.netstorm._mods.store.loaded);
    return page;
}

// 모드 패키지는 종료 사건을 기록하기만 한다. Session 명령/게임 규칙은 바꾸지 않는다.
const packageText = JSON.stringify({ format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.quit-pending', name: '종료 저장 검사', version: '1.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': "// 종료 사건만 관측하는 검사 모드다.\nexport default function(api){\n// 앱이 보내는 마지막 종료 사유를 기록한다.\napi.on('sessionEnd',(event)=>api.log('info','QUIT_SESSION_END:'+event.reason));\n}" } });

// 현재 원본 메뉴 토큰의 행 가운데를 눌러 자식 메뉴가 완전히 펼쳐지길 기다린다.
async function clickRow(page, token, index) {
    const point = await page.evaluate(({ token, index }) => { const app = window.netstorm, node = app._clientGump.node(token), bounds = app._clientGump.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[index].childId ? app._clientGump.createState().entries[node.items[index].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (index + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[index] + node.heights[index] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, index });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction((token) => { const node = window.netstorm._clientGump.node(token); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}

// UI의 실제 Game → Quit Game 행을 누른다. 번역된 문자열은 자원 묶음에서 얻는다.
async function missionQuit(page) {
    if (!(await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()))) await page.locator('[data-netstorm="game-menu-button"]').click();
    const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token());
    const game = await clickRow(page, bar, 0);
    const index = await page.evaluate((token) => { const app = window.netstorm, rows = app._campaignProduction.ui.gameMenu().labels(token); return rows.indexOf(app._menuLabel('Quit Game')); }, game);
    assert.ok(index >= 0); await clickRow(page, game, index);
}

// 메인과 실제 미션 Options의 해상도 행을 사용자 마우스로 누른다. 게임 명령을 직접 호출하지 않는다.
async function selectResolution(page, width, height, mission) {
    if (!mission) {
        await clickLabel(page, 'Options'); await clickLabel(page, await page.evaluate(() => window.netstorm._resources.translate('Resolution')));
        const labels = await page.evaluate(() => window.netstorm._mainMenu.popup.levels.at(-1).list.items.map((item) => item.spec.label));
        assert.ok([7, 19].includes(labels.length), '해상도 항목 수 ' + labels.length); // 기본 7개이고 FSR을 쓸 수 있으면 큰 해상도 12개가 더 있다. (2027-01-02 E3096)
        await clickLabel(page, await page.evaluate(({width,height}) => window.netstorm._resources.translate(`${width} by ${height}`), {width,height}));
    } else {
        if (!(await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()))) await page.locator('[data-netstorm="game-menu-button"]').click();
        const bar = await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().token()), options = await clickRow(page, bar, 2);
        const index = await page.evaluate((token) => { const app=window.netstorm;return app._campaignProduction.ui.gameMenu().labels(token).indexOf(app._resources.translate('Resolution')); }, options);
        assert.ok(index >= 0); const child = await clickRow(page, options, index);
        const sizeIndex = await page.evaluate(({token,width,height}) => { const app=window.netstorm;return app._campaignProduction.ui.gameMenu().labels(token).indexOf(app._resources.translate(`${width} by ${height}`)); }, {token:child,width,height});
        assert.ok(sizeIndex>=0); await clickRow(page,child,sizeIndex);
    }
    await page.waitForFunction(({width,height}) => window.netstorm._layout.logicalWidth===width&&window.netstorm._layout.logicalHeight===height, {width,height});
}

// 선택한 각 정상 종료 경로를 새 프로세스에서 실행하고 같은 루트의 새 프로세스로 저장값을 다시 읽는다.
for (const id of cases) {
    // 이번 경우의 오류와 종료 사건 기록, 사용자 폴더, 시험 언어를 정한다.
    const record = { id, errors: [], endEvents: [] }, userRoot = path.join(output, id, 'UserData'), language = id.startsWith('ko') ? 'korean' : 'english';
    report.cases.push(record); fs.mkdirSync(path.dirname(userRoot), { recursive: true });
    assert.equal(fs.existsSync(userRoot), false, '기존 검사 결과를 덮지 않도록 새 결과 폴더를 지정하십시오.');
    // 이번 경우의 사용자 폴더에 게임과 같은 코덱으로 설정을 쓰는 저장소를 연다.
    const store = new OptionsFileStore(userRoot, { codec });
    store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: language === 'korean' ? 2 : 1 } }));
    if (id.endsWith('reset')) store.setItem('netstorm.mods.v0', JSON.stringify({ version: 1, mods: [{ package: packageText, enabled: false, lastError: null }] }));
    // 검사 중 실행한 Electron 앱과 페이지의 참조다.
    let application, page;
    try {
        application = await launch(userRoot, record);
        page = await start(application, record);
        record.menu = await page.evaluate(() => window.netstorm._mainMenu.buttons.map((button) => ({ label: button.label, width: button.width, height: button.height })));
        assert.equal(record.menu.length, 9); assert.equal(record.menu.at(-1).label, 'Quit'); /* Intro 단추(E3035)를 포함한 아홉 개다. */ assert.ok(record.menu.every((button) => button.width === (language === 'korean' ? 84 : 75) && button.height === 20));
        await page.screenshot({ path: path.join(output, id, 'main-menu.png') });
        // 실제 사용자 설정과 승리로 세지 않는 합성 저장 키다.
        await page.evaluate(() => { window.netstorm._settings.set('soundVolume', 3); window.netstorm._progress.set('DoneElectronQuitProbe', 1); });
        if (id.endsWith('fullscreen')) {
            // 실제 Options 진입은 마우스로, 전환은 원문 Alt+Enter로 수행한다. 목표 수행/승리 조작은 없다.
            const preview = async () => { await clickLabel(page,'Options');await clickLabel(page,await page.evaluate(()=>window.netstorm._resources.translate('Direct Draw / Full Screen')));await page.waitForFunction(()=>window.netstormHost.screenMode.read().fullScreen&&window.netstormHost.screenMode.read().preview&&window.netstorm._mainMenu.dialog?.buttons.length===2); };
            // 전체화면 확인을 거절할 때 파일이 안 바뀌는지 비교하려고 설정 파일을 읽어 둔다.
            const before=fs.readFileSync(path.join(userRoot,'Saves/options.cfg'));
            await preview();record.confirmText=await page.evaluate(()=>window.netstorm._mainMenu.dialog.content.styleText);assert.deepEqual(fs.readFileSync(path.join(userRoot,'Saves/options.cfg')),before);
            await clickLabel(page,await page.evaluate(()=>window.netstorm._mainMenu.dialog.buttons[1].label));await page.waitForFunction(()=>!window.netstormHost.screenMode.read().fullScreen&&!window.netstorm._mainMenu.dialog);
            await preview();await page.waitForFunction(()=>!window.netstormHost.screenMode.read().fullScreen&&!window.netstormHost.screenMode.read().preview&&!window.netstorm._mainMenu.dialog,null,{timeout:22000});record.timedOut=true;
            await preview();await clickLabel(page,await page.evaluate(()=>window.netstorm._mainMenu.dialog.buttons[0].label));await page.waitForFunction(()=>window.netstormHost.screenMode.read().fullScreen&&!window.netstormHost.screenMode.read().preview&&!window.netstorm._mainMenu.dialog);
            assert.equal(store.getScreenMode().startInFullScreen,true);record.confirmed=store.getScreenMode();await page.screenshot({path:path.join(output,id,'fullscreen-confirmed.png')});
            await page.keyboard.press('Alt+Enter');await page.waitForFunction(()=>!window.netstormHost.screenMode.read().fullScreen);assert.equal(store.getScreenMode().startInFullScreen,false);
            await page.keyboard.press('Alt+Enter');await page.waitForFunction(()=>window.netstormHost.screenMode.read().fullScreen);assert.equal(store.getScreenMode().startInFullScreen,true);
            // 고정 종료 명령과 CDP 반납이 끝난 뒤 실제 PID 종료의 제한 시간을 센다.
            await closeNative(application,'close-window');await application.browser.close();record.exit=await exited(application);assert.equal(record.exit.code,0);application=null;
            application=await launch(userRoot,record);page=await start(application,record);record.restarted=await page.evaluate(()=>({mode:window.netstormHost.screenMode.read(),size:[window.innerWidth,window.innerHeight],monitor:[window.screen.width,window.screen.height]}));assert.equal(record.restarted.mode.fullScreen,true);assert.deepEqual(record.restarted.size,record.restarted.monitor);
            await page.evaluate(()=>window.netstorm._beginCampaignFromDialog('TheWarBegins'));await page.waitForFunction(()=>window.netstorm._campaignDisplayActive()&&window.netstorm._clientGuide.current()?.runtime.gate.started===1&&window.netstorm._mainMenu.dialog?.buttons.length>0);await clickLabel(page,await page.evaluate(()=>window.netstorm._mainMenu.dialog.buttons.at(-1).label));await page.waitForFunction(()=>!window.netstorm._mainMenu.dialog&&!window.netstorm._mods.pending);
            await page.evaluate(()=>{window.__modeWorld=window.netstorm._campaignWorld;window.__modeSession=window.__modeWorld.session();});
            await page.keyboard.press('Alt+Enter');await page.waitForFunction(()=>!window.netstormHost.screenMode.read().fullScreen);await page.keyboard.press('Alt+Enter');await page.waitForFunction(()=>window.netstormHost.screenMode.read().fullScreen);assert.equal(await page.evaluate(()=>window.__modeWorld===window.netstorm._campaignWorld&&window.__modeSession===window.netstorm._campaignWorld.session()),true);record.missionPreserved=true;
            if (process.env.NETSTORM_FULLSCREEN_INPUT === '1') {
                // 같은 실제 1-1 세션에서 모니터 끝 이동과 F12를 검사한다. AI/게임 상태/카메라를 직접 바꾸지 않는다.
                const dimensions=await page.evaluate(()=>({width:window.innerWidth,height:window.innerHeight}));
                await page.mouse.move(dimensions.width/2,dimensions.height/2);
                await page.waitForFunction(()=>window.netstorm._clientPaletteScreen.flags===window.netstormHost.screenMode.read().flags&&Boolean(document.querySelector('[data-netstorm="software-cursor"]')));
                // 저장된 전체화면 작업 플래그 값이며 F12 전환 뒤에도 유지되는지 비교한다.
                const stored=store.getScreenMode().workingFullScreenFlags;
                await page.keyboard.press('F12');await page.waitForFunction(()=>!(window.netstorm._clientPaletteScreen.flags&64)&&!document.querySelector('[data-netstorm="software-cursor"]'));assert.equal(store.getScreenMode().workingFullScreenFlags,stored);
                await page.keyboard.press('F12');await page.waitForFunction(()=>Boolean(window.netstorm._clientPaletteScreen.flags&64)&&Boolean(document.querySelector('[data-netstorm="software-cursor"]')));
                await page.screenshot({path:path.join(output,id,'software-cursor.png')});
                // 마우스를 화면 끝으로 옮기기 전의 카메라 x 위치이다.
                const before=await page.evaluate(()=>window.netstorm._clientGameplay.camera().snapshot().pixels.x);
                await page.mouse.move(dimensions.width-1,dimensions.height/2);await page.waitForFunction((x)=>window.netstorm._clientGameplay.camera().snapshot().pixels.x>x,before);
                record.edge=await page.evaluate(()=>({camera:window.netstorm._clientGameplay.camera().snapshot().pixels.x,pointer:{...window.netstorm._input.pointer},screen:window.netstorm._clientPaletteScreen.flags}));
                await page.mouse.move(dimensions.width/2,dimensions.height/2);await page.waitForTimeout(250);
                // 마우스를 가운데로 옮긴 뒤의 카메라 x 위치이며 더 움직이지 않는지 확인한다.
                const stopped=await page.evaluate(()=>window.netstorm._clientGameplay.camera().snapshot().pixels.x);await page.waitForTimeout(750);assert.equal(await page.evaluate(()=>window.netstorm._clientGameplay.camera().snapshot().pixels.x),stopped);
                await page.evaluate(()=>window.netstorm._settings.set('edgeScroll',0));await page.mouse.move(0,dimensions.height/2);await page.waitForTimeout(750);assert.equal(await page.evaluate(()=>window.netstorm._clientGameplay.camera().snapshot().pixels.x),stopped);
                await page.mouse.move(dimensions.width/2,dimensions.height/2);await page.evaluate(()=>window.netstorm._settings.set('edgeScroll',1));record.inputOk=true;
            }
            await closeNative(application,'close-window');await application.browser.close();assert.equal((await exited(application)).code,0);application=null;assert.deepEqual(record.errors,[]);record.ok=true;continue;
        } else if (id.endsWith('display')) {
            record.sizes=[];
            // 일반7개 항목을 같은 프로세스에 적용하며 해상도 변경으로 종료하지 않는지 확인한다.
            for (const [width,height] of [[640,480],[800,600],[1024,768],[1280,720],[1280,800],[1280,960],[1280,1024]]) {
                await selectResolution(page,width,height,false); assert.equal(application.child.exitCode,null);
                // 해상도 선택 뒤의 논리 크기, 창 크기, 대화창 유무, 선택 표시를 읽는다.
                const state=await page.evaluate(()=>{const app=window.netstorm;return{width:app._layout.logicalWidth,height:app._layout.logicalHeight,window:[window.innerWidth,window.innerHeight],dialog:Boolean(app._mainMenu.dialog),checked:app._displayResolutions().filter((size)=>size.checked)};});
                assert.equal(state.dialog,false);assert.equal(state.checked.length,1);assert.equal(state.checked[0].width,width);assert.equal(state.checked[0].height,height);
                assert.deepEqual(store.getDisplay(),{width,height});record.sizes.push(state);
                await page.screenshot({path:path.join(output,id,`main-${width}x${height}.png`)});
            }
            await page.evaluate(()=>window.netstorm._beginCampaignFromDialog('TheWarBegins'));
            await page.waitForFunction(()=>window.netstorm._campaignDisplayActive()&&window.netstorm._clientGuide.current()?.runtime.gate.started===1&&window.netstorm._mainMenu.dialog?.buttons.length>0);
            await clickLabel(page,await page.evaluate(()=>window.netstorm._mainMenu.dialog.buttons.at(-1).label));
            await page.waitForFunction(()=>!window.netstorm._mainMenu.dialog&&!window.netstorm._mods.pending);
            await page.evaluate(()=>{window.__displayWorld=window.netstorm._campaignWorld;window.__displaySession=window.__displayWorld.session();});
            for(const [width,height] of [[640,480],[1280,720],[1280,800],[1280,960],[1280,1024],[1024,768],[1280,720]]) { // 같은 미션과 Session을 유지한다.
                await selectResolution(page,width,height,true);
                assert.equal(await page.evaluate(()=>window.netstorm._campaignWorld===window.__displayWorld&&window.netstorm._campaignWorld.session()===window.__displaySession),true);
            }
            record.missionPreserved=true; await page.screenshot({path:path.join(output,id,'mission-1280x720.png')});
            // 전체화면 확인을 거절할 때 파일이 안 바뀌는지 비교하려고 설정 파일을 읽어 둔다.
            const before=fs.readFileSync(path.join(userRoot,'Saves/options.cfg'));
            assert.equal(await page.evaluate(()=>{try{window.netstormHost.display.apply(1920,1080);return false;}catch{return true;}}),true);
            assert.deepEqual(fs.readFileSync(path.join(userRoot,'Saves/options.cfg')),before);
            // 고정 종료 명령과 CDP 반납이 끝난 뒤 실제 PID 종료의 제한 시간을 센다.
            await closeNative(application,'close-window');await application.browser.close();record.exit=await exited(application);assert.equal(record.exit.code,0);application=null;
            application=await launch(userRoot,record);page=await start(application,record);
            record.restarted=await page.evaluate(()=>({width:window.netstorm._layout.logicalWidth,height:window.netstorm._layout.logicalHeight,volume:window.netstorm._settings.get('soundVolume'),progress:window.netstorm._progress.get('DoneElectronQuitProbe')}));
            assert.deepEqual(record.restarted,{width:1280,height:720,volume:3,progress:'1'});
            // 저장값을 확인한 앱의 창을 닫아 종료 코드 0으로 끝나는지 확인한다.
            const closed=exited(application);await closeNative(application,'close-window');assert.equal((await closed).code,0);await application.browser.close();application=null;
            assert.deepEqual(record.errors,[]);record.ok=true;continue;
        } else if (id.endsWith('reset')) {
            const reset = language === 'korean' ? '모두 초기화' : 'Reset All', cancel = language === 'korean' ? '취소' : 'Cancel', accept = language === 'korean' ? '초기화' : 'Reset All'; // 기존 초기화 UI의 실제 라벨이다.
            await clickLabel(page, 'Options'); await clickLabel(page, reset); await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons.length === 2);
            record.confirmText = await page.evaluate(() => window.netstorm._mainMenu.dialog.content.styleText);
            assert.ok(record.confirmText.includes(language === 'korean' ? '초기화 후 게임을 종료합니다.' : 'The game will close after resetting.'));
            await clickLabel(page, cancel); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
            record.cancelled = await page.evaluate(() => ({ volume: window.netstorm._settings.get('soundVolume'), progress: window.netstorm._progress.get('DoneElectronQuitProbe'), mods: window.netstorm._mods.store.list().length }));
            assert.deepEqual(record.cancelled, { volume: 3, progress: '1', mods: 1 });
            await clickLabel(page, 'Options'); await clickLabel(page, reset); await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons.length === 2);
            // 초기화를 승인하면 앱이 스스로 정상 종료하는지 기다려 확인한다.
            const ending = exited(application); await clickLabel(page, accept); record.exit = await ending; assert.equal(record.exit.code, 0);
            await application.browser.close(); application = null;
            assert.equal(fs.statSync(path.join(userRoot, 'Saves/options.cfg')).size, 0); assert.equal(fs.existsSync(path.join(userRoot, 'Saves/electron-user-state.json')), false);
            application = await launch(userRoot, record); page = application.page; page.setDefaultTimeout(90000);
            await page.waitForFunction(() => window.netstorm?.state === 'clickToStart' && window.netstorm._mods.store.loaded);
            record.restarted = await page.evaluate(() => ({ volume: window.netstorm._settings.get('soundVolume'), welcome: window.netstorm._settings.get('welcomeGiven'), progress: window.netstorm._progress.snapshot(), mods: window.netstorm._mods.store.list().length }));
            assert.deepEqual(record.restarted, { volume: 5, welcome: 0, progress: {}, mods: 0 });
            // 초기화 검사에서 다시 띄운 앱을 창 닫기로 정상 종료시킨다.
            const closed = exited(application); await closeNative(application, 'close-window'); assert.equal((await closed).code, 0); await application.browser.close(); application = null;
            assert.deepEqual(record.errors, []); record.ok = true; continue;
        } else if (id.endsWith('mission')) {
            await page.evaluate(async (text) => { await window.netstorm._mods.store.install(text); await window.netstorm._mods.store.setEnabled('test.quit-pending', true); }, packageText);
            await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
            await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog?.buttons.length > 0);
            await clickLabel(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label));
            await page.waitForFunction(() => window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && !window.netstorm._mainMenu.dialog && !window.netstorm._mods.pending);
            await missionQuit(page); await page.waitForFunction(() => window.netstorm._gameData.currentTell.toLowerCase() === 'quitabandon' && window.netstorm._mainMenu.dialog);
            record.confirmation = await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.map((button) => button.label));
            await page.screenshot({ path: path.join(output, id, 'quit-confirm.png') });
            await clickLabel(page, record.confirmation[1]); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); assert.equal(application.child.exitCode, null);
            record.cancelled = await page.evaluate(() => ({ mission: window.netstorm._lastCampaignMission.name, pending: window.netstorm._hostQuitPending })); assert.equal(record.cancelled.pending, false);
            await missionQuit(page); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog));
            // 종료 확인 창의 첫 단추를 눌러 앱이 끝나기를 기다린다.
            const ending = exited(application); await clickLabel(page, record.confirmation[0]); record.exit = await ending;
            assert.ok(record.endEvents.length === 1, JSON.stringify(record.endEvents));
            assert.ok(record.endEvents[0].endsWith('QUIT_SESSION_END:destroy'));
        } else if (id.endsWith('main')) {
            // 같은 pointerup의 캡처 단계에서 실제 비동기 설치를 먼저 요청하고 제품 Quit 처리가 그 뒤에 실행되게 한다.
            await page.evaluate((text) => {
                const app = window.netstorm; window.__quitInstallDone = false;
                app.canvas.addEventListener('pointerup', () => { window.__quitInstall = app._mods.store.install(text).then(() => { window.__quitInstallDone = true; }); }, { once: true, capture: true });
                // 제품 pointerup 다음에 관측한다. 브라우저는 각 사건 콜백 사이에도 microtask를 실행할 수 있다.
                app.canvas.addEventListener('pointerup', () => console.info('QUIT_INSTALL_WAS_PENDING', app._hostQuitPending && !window.__quitInstallDone), { once: true });
            }, packageText);
            // 설치 저장이 진행 중일 때 Quit를 눌러 종료 결과를 받는다.
            const ending = exited(application); await clickLabel(page, 'Quit'); record.exit = await ending;
            assert.equal(record.pendingWriteObserved, true);
        } else {
            await page.evaluate(async (text) => window.netstorm._mods.store.install(text), packageText);
            // 메인/OS 닫기가 렌더러 정리를 실제로 통과하는지 관측하며 원래 메서드와 인수를 그대로 호출한다.
            await page.evaluate(() => { const app = window.netstorm, original = app.quit.bind(app); app.quit = (...args) => { console.info('HOST_CLOSE_DRAIN'); return original(...args); }; });
            // 창 닫기나 앱 종료를 보내기 전에 종료 결과를 기다릴 약속을 만든다.
            const ending = exited(application);
            await closeNative(application, id === 'native-close' ? 'close-window' : 'quit-app');
            record.exit = await ending;
            assert.equal(record.closeDrained, true);
        }
        assert.equal(record.exit.code, 0); await application.browser.close(); application = null;
        record.saved = { settings: JSON.parse(store.getItem('netstorm.settings')).values, progress: JSON.parse(store.getItem('netstorm.progress')).values, mods: JSON.parse(store.getItem('netstorm.mods.v0')) };
        assert.equal(record.saved.settings.soundVolume, 3); assert.equal(record.saved.progress.DoneElectronQuitProbe, '1');
        assert.equal(record.saved.mods.mods.length, 1);
        application = await launch(userRoot, record);
        page = application.page; page.setDefaultTimeout(90000); await page.waitForFunction(() => window.netstorm?.state === 'clickToStart' && window.netstorm._mods.store.loaded);
        record.restarted = await page.evaluate(() => ({ volume: window.netstorm._settings.get('soundVolume'), progress: window.netstorm._progress.get('DoneElectronQuitProbe'), mods: window.netstorm._mods.store.list() }));
        assert.equal(record.restarted.volume, 3); assert.equal(record.restarted.progress, '1'); assert.equal(record.restarted.mods.length, 1); assert.equal(record.restarted.mods[0].lastError, null);
        // 다시 띄운 앱의 저장값을 확인한 뒤 창 닫기로 정상 종료시킨다.
        const ending = exited(application); await closeNative(application, 'close-window'); assert.equal((await ending).code, 0); await application.browser.close(); application = null;
        assert.deepEqual(record.errors, []); record.ok = true;
    } catch (error) {
        record.error = error.stack ?? String(error);
        if (page && !page.isClosed()) { try { record.state = await page.evaluate(() => ({ state: window.netstorm?.state, pending: window.netstorm?._hostQuitPending, tell: window.netstorm?._gameData?.currentTell })); await page.screenshot({ path: path.join(output, id, 'failure.png') }); } catch { /* 처음 실패를 유지한다. */ } }
    } finally {
        // 실패한 자기 검사 프로세스만 강제 정리한다. 사용자 게임이나 저장 폴더는 건드리지 않는다.
        if (application) { if (application.child.exitCode === null) application.child.kill(); await application.exit; await application.browser.close().catch(() => {}); }
        fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2));
    }
}

console.log(JSON.stringify({ output, cases: report.cases.map((record) => ({ id: record.id, ok: record.ok, error: record.error })) }));
assert.ok(report.cases.every((record) => record.ok), '실제 게임 검사 실패: ' + output);
