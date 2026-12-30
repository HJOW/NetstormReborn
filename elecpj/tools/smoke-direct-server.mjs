// elecpj의 멀티플레이어 서버 IPv4[:포트] 직접 접속(EL-MPIP-1)을 실제 창으로 확인한다(cpppj CP1561·dotnetpj 2.439와 같은 흐름).
// 사용: node elecpj/tools/smoke-direct-server.mjs <결과폴더> [node|refused|timeout|invalid|udp|root|remote]
//   node    : elecpj/server/netstorm-server.cjs를 격리 폴더로 띄우고 LAN 선택 창 → Connect to Multiplayer Server → 주소 입력으로 메타(33)에 들어가는지 본다.
//             설정 rootServerBasePort는 일부러 다른 값(+50)으로 두어 입력한 포트가 쓰이는지 확인하고, 정상 종료 뒤 options.cfg의 multiplayerServerAddress와 재실행 입력창을 본다.
//   refused : 서버 없는 포트로 접속해 메인 메뉴 실패 안내를 본다. timeout: 연결만 받고 응답하지 않는 소켓으로 15초 기한 뒤 같은 안내를 본다.
//   invalid : 포트 70000을 넣어 형식 안내 → OK로 같은 입력 유지 → 입력창 취소 → LAN 선택 복귀를 본다.
//   udp     : 같은 Node 서버를 기본 포트로 두고 Find Multiplayer Server(기존 UDP 검색)로 메타에 들어가는지 본다.
//   root    : R_EXE(기본 DN 배포 ZIP 동봉 R.exe)를 게임 자료 사본에서 `lan`으로 주소 입력 직전에 띄우고(약 15초 안에 로그인이 없으면 R이 스스로 끝남) 직접 접속한다.
//   remote  : 이미 열려 있는 다른 컴퓨터·OS의 서버(DIRECT_HOST, DIRECT_PORT)에 접속한다. dotnetpj Linux가 연 방 확인에 썼다(2026-12-28).
// 실제 창을 띄우는 검사다(AGENTS 실행 확인 규칙: 예외 호스트에서만 자율 실행). 2026-12-24 EL-MPIP-1에서 추가했다.
/* global window */
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import net from 'node:net';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 저장소 경로·Playwright·결과 폴더·사례·포트다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'direct-server-' + Date.now())), mode = process.argv[3] || 'node';
const port = Number(process.env.DIRECT_PORT || 27580), host = mode === 'remote' ? process.env.DIRECT_HOST : '127.0.0.1'; // 접속할 포트와 주소다.
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 진행 단계, 오류, 외부 접속을 모으는 보고서와 대기 함수다.
const report = { mode, port, stages: [], errors: [], external: [] }, sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

// 조건이 참이 될 때까지 step 간격으로 다시 읽고, ms를 넘기면 실패한다.
async function until(predicate, ms, step, what) {
    const deadline = Date.now() + ms;
    while (Date.now() < deadline) { if (await predicate()) return true; await sleep(step); } // 매 반복은 실제 창 상태를 다시 읽는다.
    throw new Error('시간 초과: ' + what);
}
// 번역 라벨을 먼저 찾아 메인 메뉴·HTML 창 단추를 실제 마우스로 누른다.
async function click(page, raw) {
    const label = await page.evaluate(text => { const t = window.netstorm._resources?.translate?.(text); return typeof t === 'string' && t ? t : text; }, raw);
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const game = window.netstorm, p = game._mainMenu.controlPoint(text), rect = game.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / game._layout.logicalWidth, y: rect.top + p.y * rect.height / game._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 70 });
}
// 현재 State·화면·대화 상자 유무를 기록하고 화면을 남긴다.
async function observe(page, name) {
    const state = await page.evaluate(() => { const game = window.netstorm, local = game._clientLocal.state(); return { phase: local.phase[0], next: local.next[0], screen: game._state, world: Boolean(game._campaignWorld), input: Boolean(game._campaignInputDialogOpen()), dialog: Boolean(game._mainMenu.dialog) }; });
    await page.screenshot({ path: path.join(output, name + '.png') }); report.stages.push({ name, time: Date.now(), ...state }); return state;
}
// 격리 사용자 자료로 elecpj를 띄워 메인 메뉴까지 들어간다.
async function openApp(name, first) {
    const user = path.join(output, name, 'UserData');
    if (first) new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, name, 'RootPresence') }; delete env.NODE_OPTIONS;
    const handle = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 });
    const page = await handle.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    await page.evaluate(({ base, mode }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', 'DirectElec'); game._gameData.set('passedDiags', '1'); game._gameData.setInt('rootServerBasePort', mode === 'udp' ? base : base + 50); game._gameData.setInt('rootServerBroadcastPort', base + 1); }, { base: port, mode });
    return { handle, page, user };
}
// Multiplayer → 이름(있으면) → 일반 Fort → LAN 선택 창(Connect,1)을 연다.
async function openChoice(page) {
    await click(page, 'Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()) || window.netstorm._campaignWorld?.session().loaded === true);
    if (await page.evaluate(() => Boolean(window.netstorm._campaignInputDialogOpen()))) { await page.keyboard.type('DirectElec'); await page.keyboard.press('Enter'); }
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
    await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'Connect', argument: '1' })); await sleep(1500);
    return observe(page, 'choice');
}
// 입력창의 기존 값을 모두 지우고 새 주소를 넣는다.
async function typeAddress(page, text) {
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('End'); for (let i = 0; i < 40; i++) await page.keyboard.press('Backspace'); // 이전 값(마지막 주소)을 지운다.
    await page.keyboard.type(text); await page.keyboard.press('Enter');
}

// 별도로 띄운 서버 프로세스, 무응답 서버, 게임 앱의 참조다.
let server = null, silent = null, app = null;
try {
    if (mode === 'node' || mode === 'udp') {
        // node 서버의 출력을 받을 로그 파일을 연다.
        const out = fs.openSync(path.join(output, 'server.log'), 'w');
        server = spawn(process.execPath, [path.join(root, 'server', 'netstorm-server.cjs'), '--port', String(port), '--broadcast-port', String(port + 1), '--user-data', path.join(output, 'server-user')], { stdio: ['pipe', out, out], windowsHide: true });
        await sleep(1500);
    }
    if (mode === 'timeout') { silent = net.createServer(() => {}); await new Promise(resolve => silent.listen(port, '127.0.0.1', resolve)); } // 연결은 받지만 응답하지 않는다.
    // elecpj 창을 열고 접속 방법 선택 화면까지 간다.
    app = await openApp('elec', true); const page = app.page;
    await openChoice(page);
    if (mode === 'udp') {
        await click(page, 'Find Multiplayer Server');
        await until(async () => (await page.evaluate(() => window.netstorm._clientLocal.state().phase[0])) === 33, 60000, 300, 'UDP 검색 메타33 진입');
        await sleep(2000); report.meta = await observe(page, 'meta'); await app.handle.close(); app = null; report.passed = true; throw Object.assign(new Error('done'), { done: true });
    }
    if (mode === 'root') {
        // 게임 자료를 결과 폴더로 복사해 R.exe 서버를 돌릴 작업 폴더를 만든다.
        const data = path.join(output, 'rdata'); fs.cpSync(path.join(root, '..', 'assets', 'game-data'), data, { recursive: true });
        fs.copyFileSync(process.env.R_EXE || path.join(root, '..', 'extracted', 'dn2437-zip', 'x', 'NetstormReborn-dotnetpj', 'R.exe'), path.join(data, 'R.exe'));
        fs.writeFileSync(path.join(data, 'd', 'user.cfg'), `rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort=${port}\nrootServerBroadcastPort=${port + 1}\n`);
        // node 서버의 출력을 받을 로그 파일을 연다.
        const out = fs.openSync(path.join(output, 'server.log'), 'w');
        server = spawn(path.join(data, 'R.exe'), ['lan'], { cwd: data, env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'server-user') }, stdio: ['pipe', out, out], windowsHide: true }); await sleep(2000);
    }
    await click(page, 'Connect to Multiplayer Server'); await sleep(800); await observe(page, 'input');
    await typeAddress(page, mode === 'invalid' ? '127.0.0.1:70000' : host + ':' + port);
    if (mode === 'node' || mode === 'root' || mode === 'remote') {
        await until(async () => (await page.evaluate(() => window.netstorm._clientLocal.state().phase[0])) === 33, 60000, 300, '메타33 진입');
        await sleep(2000); report.meta = await observe(page, 'meta');
    } else if (mode === 'invalid') {
        await sleep(1200); await observe(page, 'invalid'); await click(page, 'OK'); await sleep(1200); report.retained = await observe(page, 'retained');
        // 입력창의 실제 취소 단추 serial을 같은 공통 취소 부모로 누른다(elecpj 시험 cancelInput과 같은 경로).
        await page.evaluate(() => { const game = window.netstorm, root = game._clientGump, token = game._campaignInputDialogOpen(), node = root.node(token); root.handle(token, 0x0200002c, root.node(node.cancel).serial, 0); game.platform.extensions.invoke('input.frame', () => null, game); });
        await sleep(1500); report.cancelled = await observe(page, 'cancelled');
    } else {
        await until(async () => (await page.evaluate(() => window.netstorm._state)) === 'mainMenu' && !(await page.evaluate(() => window.netstorm._campaignWorld)), mode === 'timeout' ? 40000 : 20000, 300, '메인 메뉴 복귀');
        await sleep(1500); report.failed = await observe(page, 'failed');
    }
    await app.handle.close(); app = null;
    // 정상 종료 뒤 options.cfg의 마지막 주소를 읽는다(cpppj·dotnetpj와 같은 키).
    const lan = new OptionsFileStore(path.join(output, 'elec', 'UserData')).getItem('netstorm.lan'); report.savedLan = lan ? JSON.parse(lan).values : null;
    if (mode === 'node') {
        app = await openApp('elec', false); await openChoice(app.page); await click(app.page, 'Connect to Multiplayer Server'); await sleep(1000); await observe(app.page, 'restart-input');
        await app.handle.close(); app = null;
    }
    report.passed = true;
} catch (error) { if (!error.done) { report.error = error.stack ?? String(error); report.passed = false; } }
finally {
    if (app) await app.handle.close().catch(() => {});
    if (server && server.exitCode === null) { if (mode === 'root') server.kill(); else { server.stdin.write('stop\n'); await sleep(2000); if (server.exitCode === null) server.kill(); } }
    if (mode === 'root') report.rootLogin = fs.existsSync(path.join(output, 'server.log')) && /Login by "DirectElec"/u.test(fs.readFileSync(path.join(output, 'server.log'), 'latin1')); // R은 대기 중 진단을 수백만 줄 쓰므로 파일 전체에서 찾는다.
    if (silent) silent.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify({ mode, passed: report.passed, error: report.error?.split('\n')[0], savedLan: report.savedLan, errors: report.errors.length, external: report.external.length, stages: report.stages.map(stage => stage.name + ':' + stage.phase + '/' + stage.screen) }));
}
