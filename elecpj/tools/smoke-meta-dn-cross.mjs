// 단독 Node 서버의 메타에서 dotnetpj Client가 elecpj 참가자의 추가·제거·재추가 패킷을 받고, 그 섬을 오른쪽 클릭해 메타 객체 메뉴를 여는지 본다
// (dotnetpj H-1f3a2·H-1f3a3c2를 elecpj와 함께 확인, 2026-12-24 DN 2.416).
// 사용: node elecpj/tools/smoke-meta-dn-cross.mjs [결과폴더]
//   1) elecpj/server/netstorm-server.cjs를 격리 폴더로 띄운다(19차 단독 서버).
//   2) dotnetpj Release를 실제 시계로 띄워 Multiplayer → 이름 → 2.412 시험 입력(test-local-server-search,local)으로 메타에 들어간다.
//   3) elecpj가 같은 서버를 검색해 메타에 들어온다(참가자 추가) → 앱을 정상 종료한다(참가자 제거) → 같은 사용자 자료로 다시 띄워 들어온다(재추가).
//   4) DN은 DN_PICKS=프레임:x,y;프레임:x,y 의 각 시점에 그 화면 좌표를 오른쪽 클릭하고 +60·+180에 화면을 남긴 뒤 +240에 ESC를 누른다(elecpj 섬 위치는 첫 실행 화면으로 정한다).
//   DN 화면은 DN_SHOT_EVERY 프레임마다 남긴다. 실제 창 두 개를 띄우는 검사다(AGENTS 실행 확인 규칙: 예외 호스트에서만 자율 실행).
// 환경 변수: DN_FRAMES(기본 9000), DN_SHOT_EVERY(기본 600), DN_PICKS, ELEC_STAY(첫 합류 유지 밀리초, 기본 70000), CROSS_BASE_PORT(기본 18960, 검색 UDP +1).
/* global window */
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 저장소 경로·Playwright·결과 폴더·포트와 DN 예약 설정이다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), project = path.resolve(root, '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-dn-cross-' + Date.now()));
const basePort = Number(process.env.CROSS_BASE_PORT || 18960), broadcastPort = basePort + 1;
const dnFrames = Number(process.env.DN_FRAMES || 9000), shotEvery = Number(process.env.DN_SHOT_EVERY || 600), elecStay = Number(process.env.ELEC_STAY || 70000);
// 오른쪽 클릭 예약 목록이다. 각 항목은 { frame, x, y }다.
const picks = (process.env.DN_PICKS || '').split(';').filter(Boolean).map(item => { const [frame, point] = item.split(':'); const [x, y] = point.split(',').map(Number); return { frame: Number(frame), x, y }; });
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
const dnDir = path.join(project, 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0'), dnExe = path.join(dnDir, 'Netstorm.exe');
const report = { basePort, broadcastPort, dnFrames, picks, elecStay, stages: [], apps: [], processes: [] };
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

// 조건이 참이 될 때까지 step 간격으로 다시 읽고, ms를 넘기면 실패한다.
async function until(predicate, ms, step, what) {
    const deadline = Date.now() + ms;
    while (Date.now() < deadline) { if (await predicate()) return true; await sleep(step); } // 매 반복은 실제 프로세스·파일 상태를 다시 읽는다.
    throw new Error('시간 초과: ' + what);
}
// 자식 프로세스를 띄우고 출력을 결과 폴더 로그에 남긴다. stdin은 서버 정지 명령용으로 연다.
function launch(name, file, args, cwd, env) {
    const out = fs.openSync(path.join(output, name + '.stdout.log'), 'w'), err = fs.openSync(path.join(output, name + '.stderr.log'), 'w');
    const child = spawn(file, args, { cwd, env: { ...process.env, ...env }, stdio: ['pipe', out, err], windowsHide: true });
    const entry = { name, pid: child.pid, exit: null }; report.processes.push(entry);
    child.on('exit', (code, signal) => { entry.exit = code ?? signal; });
    return { child, entry };
}
// 단독 서버 로그(사용자 루트 logs 아래 마지막 파일)의 본문이다.
function serverLog() {
    const folder = path.join(output, 'server-user', 'logs'); if (!fs.existsSync(folder)) return '';
    const files = fs.readdirSync(folder).sort(); return files.length ? fs.readFileSync(path.join(folder, files.at(-1)), 'utf8') : '';
}
// 메인 메뉴·창 단추를 실제 마우스로 누른다. 현재 언어의 번역 라벨을 먼저 찾는다(이 PC 기본 언어가 한국어일 수 있음).
async function click(page, raw) {
    const label = await page.evaluate(text => { const t = window.netstorm._resources?.translate?.(text); return typeof t === 'string' && t ? t : text; }, raw);
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const game = window.netstorm, p = game._mainMenu.controlPoint(text), rect = game.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / game._layout.logicalWidth, y: rect.top + p.y * rect.height / game._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 70 });
}
// elecpj를 띄워 같은 서버를 검색해 메타(33)에 들어가 환영 창을 닫는다. 같은 name이면 같은 사용자 자료를 다시 쓴다.
async function openElec(name, round) {
    const user = path.join(output, name, 'UserData'), app = { name, round, errors: [], external: [] }; report.apps.push(app);
    if (round === 1) new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, name, 'RootPresence') }; delete env.NODE_OPTIONS;
    app.handle = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 });
    const page = app.page = await app.handle.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => app.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') app.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) app.external.push(request.url()); });
    await enterMainMenu(page);
    await page.evaluate(({ base, broadcast }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', 'ElecPick'); game._gameData.set('passedDiags', '1'); game._gameData.setInt('gameServerPort', 6799); game._gameData.setInt('rootServerBasePort', base); game._gameData.setInt('rootServerBroadcastPort', broadcast); game.platform.extensions.invoke('client.optionsInterpreted', () => null, game); }, { base: basePort, broadcast: broadcastPort });
    await click(page, 'Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()) || window.netstorm._campaignWorld?.session().loaded === true);
    if (await page.evaluate(() => Boolean(window.netstorm._campaignInputDialogOpen()))) { await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('ElecPick'); await page.keyboard.press('Enter'); }
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
    await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x40 / 4] = 0; next[0x44 / 4] = 0xffffffff; });
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33, null, { timeout: 120000 });
    if (await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog?.buttons?.length))) { await click(page, 'OK'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); }
    return app;
}
// elecpj를 제품의 정상 종료 요청으로 닫고 종료를 기다린다.
async function closeElec(app) {
    const exited = new Promise(resolve => app.handle.process().once('exit', code => resolve(code)));
    await app.page.evaluate(() => window.netstorm.quit()).catch(() => {});
    app.exitCode = await Promise.race([exited, sleep(30000).then(() => 'timeout')]);
    if (app.exitCode === 'timeout') await app.handle.close().catch(() => {});
}

let server, dn, elec;
try {
    // 1) 단독 Node 서버.
    server = launch('server', process.execPath, [path.join(root, 'server', 'netstorm-server.cjs'), '--port', String(basePort), '--broadcast-port', String(broadcastPort), '--user-data', path.join(output, 'server-user')], root, {});
    await until(() => { if (server.entry.exit !== null) throw new Error('서버 조기 종료'); return fs.readFileSync(path.join(output, 'server.stdout.log'), 'utf8').includes('준비 완료'); }, 30000, 200, '서버 준비');
    // 2) DN Client(실제 시계). 메타 진입 뒤 화면을 주기적으로 남기고, 좌표가 있으면 오른쪽 클릭한다.
    const steps = ['300\tclick\tMultiplayer', '560\ttext\tDnPick', '580\tkey\tenter', '700\tscript-command\ttest-local-server-search,local', '1000\tclick-if\tOK'];
    for (let frame = 1200; frame < dnFrames; frame += shotEvery) steps.push(`${frame}\tsnapshot\t${path.join(output, `dn-${frame}.bmp`)}`);
    for (const pick of picks) steps.push(`${pick.frame}\tright\tscreen:${pick.x},${pick.y}`, `${pick.frame + 60}\tsnapshot\t${path.join(output, `dn-pick-${pick.frame}-60.bmp`)}`, `${pick.frame + 180}\tsnapshot\t${path.join(output, `dn-pick-${pick.frame}-180.bmp`)}`, `${pick.frame + 240}\tesc\t`, `${pick.frame + 300}\tsnapshot\t${path.join(output, `dn-pick-${pick.frame}-esc.bmp`)}`); // 오른쪽 클릭 → 메뉴 화면 → ESC → 닫힌 화면이다.
    steps.sort((left, right) => Number(left.split('\t')[0]) - Number(right.split('\t')[0]));
    fs.writeFileSync(path.join(output, 'dn-script.txt'), steps.join('\n') + '\n', 'utf8');
    dn = launch('dn', dnExe, ['--window', '--frames', String(dnFrames), '--mute-audio', '--set', `welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;rootServerBasePort=${basePort};rootServerBroadcastPort=${broadcastPort};gameServerPort=6899`, '--ui-script', path.join(output, 'dn-script.txt')], dnDir, { NETSTORM_USER_DATA: path.join(output, 'dn-user') });
    await until(() => { if (dn.entry.exit !== null) throw new Error('DN 조기 종료: ' + dn.entry.exit); return serverLog().includes('Login by "DnPick"'); }, 120000, 300, 'DN 로그인');
    report.stages.push({ name: 'dn-login', time: Date.now() });
    // 3) elecpj 합류 → 종료 → 재합류.
    elec = await openElec('Elec', 1); report.stages.push({ name: 'elec-join-1', time: Date.now() }); await sleep(elecStay);
    await closeElec(elec); report.stages.push({ name: 'elec-leave', time: Date.now(), code: elec.exitCode }); await sleep(12000);
    elec = await openElec('Elec', 2); report.stages.push({ name: 'elec-join-2', time: Date.now() });
    await until(() => dn.entry.exit !== null, dnFrames / 30 * 1000 + 120000, 500, 'DN 실행 끝');
    report.stages.push({ name: 'dn-exit', time: Date.now(), code: dn.entry.exit });
    await closeElec(elec);
    report.serverLogins = serverLog().split(/\r?\n/u).filter(line => /Log(in|out) by/u.test(line));
    report.dnLog = (() => { const folder = path.join(output, 'dn-user', 'logs'); return fs.existsSync(folder) ? fs.readdirSync(folder) : []; })();
    assert.equal(dn.entry.exit, 0, 'DN 정상 종료'); assert.deepEqual(report.apps.flatMap(app => app.errors), []); assert.deepEqual(report.apps.flatMap(app => app.external), []);
    report.passed = true;
} catch (error) { report.failure = error.stack ?? String(error); report.passed = false; process.exitCode = 1; }
finally {
    for (const app of report.apps) if (app.handle && app.exitCode === undefined) await app.handle.close().catch(() => {});
    if (dn && dn.entry.exit === null) { dn.child.kill(); dn.entry.forced = true; }
    if (server && server.entry.exit === null) { server.child.stdin.write('stop\n'); await until(() => server.entry.exit !== null, 15000, 200, '서버 정지').catch(() => { server.child.kill(); server.entry.forced = true; }); }
    for (const app of report.apps) { delete app.handle; delete app.page; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ passed: report.passed, stages: report.stages.map(stage => stage.name + (stage.code !== undefined ? ':' + stage.code : '')), logins: report.serverLogins, failure: report.failure?.split('\n')[0] ?? null }));
}
