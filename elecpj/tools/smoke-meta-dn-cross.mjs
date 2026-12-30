// 단독 Node 서버의 메타에서 dotnetpj Client가 elecpj 참가자의 추가·제거·재추가 패킷을 받고, 그 섬을 오른쪽 클릭해 메타 객체 메뉴를 여는지 본다
// (dotnetpj H-1f3a2·H-1f3a3c2를 elecpj와 함께 확인, 2026-12-24 DN 2.416).
// 사용: node elecpj/tools/smoke-meta-dn-cross.mjs [결과폴더]
//   1) elecpj/server/netstorm-server.cjs를 격리 폴더로 띄운다(19차 단독 서버).
//   2) dotnetpj Release를 실제 시계로 띄워 Multiplayer → 이름 → 2.412 시험 입력(test-local-server-search,local)으로 메타에 들어간다.
//   3) elecpj가 같은 서버를 검색해 메타에 들어온다(참가자 추가) → 앱을 정상 종료한다(참가자 제거) → 같은 사용자 자료로 다시 띄워 들어온다(재추가).
//   4) DN은 DN_PICKS=프레임:x,y;프레임:x,y 의 각 시점에 그 화면 좌표를 오른쪽 클릭하고 +60·+180에 화면을 남긴 뒤 +240에 ESC를 누른다(elecpj 섬 위치는 첫 실행 화면으로 정한다).
//   DN 화면은 DN_SHOT_EVERY 프레임마다 남긴다. 실제 창 두 개를 띄우는 검사다(AGENTS 실행 확인 규칙: 예외 호스트에서만 자율 실행).
//   DN_CASE=sail-error: elecpj가 DN 섬에 가장 가까운 링의 ELEC_SEAT_OFFSET 좌석(기본 오른쪽 +80,+5)에 앉고(방장), DN이 DN_SEAT 프레임에 다른 좌석(DN_SEAT_POINT, 기본 링 오른쪽 아래)을 누르면
//   elecpj가 DN을 추방(이름 오른쪽 클릭 → Yes)하고, DN이 DN_RESEAT 프레임에 같은 좌석을 다시 눌러 서버 거절(25h)의 객체 안내를 받는지 본다(H-1f3a2, DN 2.417).
// 환경 변수: DN_CASE, DN_SEAT(기본 2300), DN_RESEAT(기본 3300), DN_SEAT_POINT(기본 295,102), ELEC_SEAT_OFFSET(기본 80,5), DN_FRAMES(기본 9000), DN_SHOT_EVERY(기본 600), DN_PICKS, ELEC_STAY(첫 합류 유지 밀리초, 기본 70000), CROSS_BASE_PORT(기본 18960, 검색 UDP +1).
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
// dotnetpj Release 빌드의 폴더와 실행 파일 경로다.
const dnDir = path.join(project, 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0'), dnExe = path.join(dnDir, 'Netstorm.exe');
// 항해 오류 사례의 설정이다(DN 화면 800×600의 좌석 좌표는 보정 실행 화면으로 정했다).
const dnCase = process.env.DN_CASE || 'join-leave', seatFrame = Number(process.env.DN_SEAT || 2300), reseatFrame = Number(process.env.DN_RESEAT || 3300), seatPoint = (process.env.DN_SEAT_POINT || '295,102').split(',').map(Number), elecSeat = (process.env.ELEC_SEAT_OFFSET || '80,5').split(',').map(Number);
const report = { dnCase, basePort, broadcastPort, dnFrames, picks, elecStay, stages: [], apps: [], processes: [] };
// 지정한 밀리초만큼 기다리는 Promise를 돌려준다.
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

// elecpj 화면의 참가자 요약(이름·전투·좌석)이다. 읽기만 한다.
function participants(app) {
    return app.page.evaluate(() => {
        const game = window.netstorm, cs = game.platform.extensions.invoke('network.client', () => null, game)?.client()?.challengeGlobals(), rows = [];
        // 메타 참가자 칸 40개를 돌며 사용 중인 참가자의 이름·전투·좌석을 읽는다.
        if (cs?.current) for (let index = 0; index < 40; index += 1) { const record = cs.participant(index), view = new DataView(record.buffer, record.byteOffset, record.byteLength); if (!(record[0x64] & 1)) continue; const end = record.indexOf(0, 0x26); rows.push({ index, name: String.fromCharCode(...record.subarray(0x26, end)), battle: view.getUint32(0xa4, true), seat: view.getUint32(0xa8, true), object: view.getUint32(0xb8, true) }); }
        return rows;
    });
}
// 항해 오류 사례의 elecpj(방장) 쪽: DN 섬에 가장 가까운 보이는 링의 지정 좌석에 앉고, DN이 같은 링에 앉으면 이름 오른쪽 클릭 → Yes로 추방한다.
async function sailErrorElec(app) {
    await app.page.waitForTimeout(8000); // 진입 카메라 하강(CameraRig)이 끝난 뒤의 투영으로 좌석 좌표를 구한다.
    const ring = await app.page.evaluate(() => {
        const game = window.netstorm, cs = game.platform.extensions.invoke('network.client', () => null, game).client().challengeGlobals(), world = game._campaignWorld, pool = world.session().core().pool, view = world.mapView(), found = new Map();
        let dn = null; // DN 참가자 섬 객체의 월드 좌표다.
        for (let index = 0; index < 40; index += 1) { const record = cs.participant(index); if (!(record[0x64] & 1)) continue; const end = record.indexOf(0, 0x26); if (String.fromCharCode(...record.subarray(0x26, end)) !== 'DnPick') continue; const sid = new DataView(record.buffer, record.byteOffset).getUint32(0xb8, true), raw = pool.slot(sid), bytes = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); dn = { x: bytes.getFloat32(0xe, true), y: bytes.getFloat32(0x12, true) }; }
        for (let y = view.top; y < view.bottom; y += 4) for (let x = view.left; x < view.right; x += 4) { const sid = world.pick(x, y); if (!sid) continue; const raw = pool.slot(sid); if (raw[10] !== cs.battleType) continue; const id = raw[0xc] | raw[0xd] << 8; if (!found.has(id)) found.set(id, sid); } // 보이는 링을 번호별로 모은다.
        let best = null; // DN 섬에 가장 가까운 링이다.
        // 모은 링 가운데 DN 섬에서 가장 가까운 것을 골라 화면점을 구한다.
        for (const [id, sid] of found) { const raw = pool.slot(sid), bytes = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), wx = bytes.getFloat32(0xe, true), wy = bytes.getFloat32(0x12, true), d = dn ? (wx - dn.x) ** 2 + (wy - dn.y) ** 2 : 0, point = game._clientGameplay.camera().snapshot().project(wx, wy), rect = game.canvas.getBoundingClientRect(), scale = rect.width / game._layout.logicalWidth; if (!best || d < best.d) best = { battle: id, d, x: rect.left + point.x * scale, y: rect.top + point.y * scale }; }
        return best;
    });
    report.elecRing = ring; assert.ok(ring, 'elecpj 화면의 링');
    await app.page.mouse.click(ring.x + elecSeat[0], ring.y + elecSeat[1], { delay: 80 }); await app.page.waitForTimeout(4000); // 링이 왼쪽 패널 가장자리면 왼쪽 좌석이 가려지므로 기본은 오른쪽 좌석이다.
    report.stages.push({ name: 'elec-seated', time: Date.now(), participants: await participants(app) });
    // DN이 같은 링에 앉을 때까지 기다린다.
    await until(async () => (await participants(app)).some(row => row.name === 'DnPick' && row.battle === ring.battle), 120000, 500, 'DN 착석');
    report.stages.push({ name: 'dn-seated', time: Date.now(), participants: await participants(app) }); await app.page.screenshot({ path: path.join(output, 'elec-dn-seated.png') });
    // 방장 패널 둘째 행(DN 이름)을 오른쪽 클릭 → 추방 확인의 Yes(첫 행)를 누른다(smoke-meta-kick.mjs와 같은 좌표·방법).
    await app.page.mouse.click(78, 86, { button: 'right', delay: 120 }); await app.page.waitForTimeout(1500);
    // 열린 메뉴의 첫 행 위치를 구해 추방 확인의 Yes 클릭점으로 쓴다.
    const yes = await app.page.evaluate(() => { const game = window.netstorm, root = game._clientGump, rect = game.canvas.getBoundingClientRect(); for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (!(node?.items && (node.flags & 1) && node.offsets)) continue; const bounds = root.collection().bounds(token); return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / game._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[0] + node.heights[0] / 2) * rect.height / game._layout.logicalHeight }; } return null; });
    report.kickMenu = yes; assert.ok(yes, '추방 확인 메뉴');
    await app.page.mouse.click(yes.x, yes.y, { delay: 80 }); await app.page.waitForTimeout(4000);
    report.stages.push({ name: 'dn-kicked', time: Date.now(), participants: await participants(app) }); await app.page.screenshot({ path: path.join(output, 'elec-dn-kicked.png') });
}

// 서버, DN, elecpj 핸들이다.
let server, dn, elec;
try {
    // 1) 단독 Node 서버.
    server = launch('server', process.execPath, [path.join(root, 'server', 'netstorm-server.cjs'), '--port', String(basePort), '--broadcast-port', String(broadcastPort), '--user-data', path.join(output, 'server-user')], root, {});
    await until(() => { if (server.entry.exit !== null) throw new Error('서버 조기 종료'); return fs.readFileSync(path.join(output, 'server.stdout.log'), 'utf8').includes('준비 완료'); }, 30000, 200, '서버 준비');
    // 2) DN Client(실제 시계). 메타 진입 뒤 화면을 주기적으로 남기고, 좌표가 있으면 오른쪽 클릭한다.
    const steps = ['300\tclick\tMultiplayer', '560\ttext\tDnPick', '580\tkey\tenter', '700\tscript-command\ttest-local-server-search,local', '1000\tclick-if\tOK'];
    // DN 대본에 일정 간격의 화면 저장 명령을 추가한다.
    for (let frame = 1200; frame < dnFrames; frame += shotEvery) steps.push(`${frame}\tsnapshot\t${path.join(output, `dn-${frame}.bmp`)}`);
    if (dnCase === 'sail-error') for (const frame of [seatFrame, reseatFrame]) { // 좌석 클릭 → 짧은 간격 화면(안내는 수 초 안에 사라진다)이다.
        steps.push(`${frame}\tclick\tscreen:${seatPoint[0]},${seatPoint[1]}`);
        // 좌석 클릭 뒤 짧은 간격으로 화면을 저장하는 명령을 추가한다.
        for (const after of [10, 25, 45, 70, 120, 240]) steps.push(`${frame + after}\tsnapshot\t${path.join(output, `dn-seat-${frame}-${after}.bmp`)}`);
    }
    for (const pick of picks) steps.push(`${pick.frame}\tright\tscreen:${pick.x},${pick.y}`, `${pick.frame + 60}\tsnapshot\t${path.join(output, `dn-pick-${pick.frame}-60.bmp`)}`, `${pick.frame + 180}\tsnapshot\t${path.join(output, `dn-pick-${pick.frame}-180.bmp`)}`, `${pick.frame + 240}\tesc\t`, `${pick.frame + 300}\tsnapshot\t${path.join(output, `dn-pick-${pick.frame}-esc.bmp`)}`); // 오른쪽 클릭 → 메뉴 화면 → ESC → 닫힌 화면이다.
    steps.sort((left, right) => Number(left.split('\t')[0]) - Number(right.split('\t')[0]));
    fs.writeFileSync(path.join(output, 'dn-script.txt'), steps.join('\n') + '\n', 'utf8');
    dn = launch('dn', dnExe, ['--window', '--frames', String(dnFrames), '--mute-audio', '--set', `welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;rootServerBasePort=${basePort};rootServerBroadcastPort=${broadcastPort};gameServerPort=6899`, '--ui-script', path.join(output, 'dn-script.txt')], dnDir, { NETSTORM_USER_DATA: path.join(output, 'dn-user') });
    await until(() => { if (dn.entry.exit !== null) throw new Error('DN 조기 종료: ' + dn.entry.exit); return serverLog().includes('Login by "DnPick"'); }, 120000, 300, 'DN 로그인');
    report.stages.push({ name: 'dn-login', time: Date.now() });
    // 3) elecpj 합류 → 종료 → 재합류.
    elec = await openElec('Elec', 1); report.stages.push({ name: 'elec-join-1', time: Date.now() });
    if (dnCase === 'sail-error') await sailErrorElec(elec);
    else {
        await sleep(elecStay);
        await closeElec(elec); report.stages.push({ name: 'elec-leave', time: Date.now(), code: elec.exitCode }); await sleep(12000);
        elec = await openElec('Elec', 2); report.stages.push({ name: 'elec-join-2', time: Date.now() });
    }
    await until(() => dn.entry.exit !== null, dnFrames / 30 * 1000 + 120000, 500, 'DN 실행 끝');
    report.stages.push({ name: 'dn-exit', time: Date.now(), code: dn.entry.exit });
    await closeElec(elec);
    report.serverLogins = serverLog().split(/\r?\n/u).filter(line => /Log(in|out) by/u.test(line));
    report.dnLog = (() => { const folder = path.join(output, 'dn-user', 'logs'); return fs.existsSync(folder) ? fs.readdirSync(folder) : []; })();
    assert.equal(dn.entry.exit, 0, 'DN 정상 종료'); assert.deepEqual(report.apps.flatMap(app => app.errors), []); assert.deepEqual(report.apps.flatMap(app => app.external), []);
    report.passed = true;
} catch (error) { report.failure = error.stack ?? String(error); report.passed = false; process.exitCode = 1; }
finally {
    // 아직 종료 코드가 없는 elecpj 앱 핸들을 닫는다.
    for (const app of report.apps) if (app.handle && app.exitCode === undefined) await app.handle.close().catch(() => {});
    if (dn && dn.entry.exit === null) { dn.child.kill(); dn.entry.forced = true; }
    if (server && server.entry.exit === null) { server.child.stdin.write('stop\n'); await until(() => server.entry.exit !== null, 15000, 200, '서버 정지').catch(() => { server.child.kill(); server.entry.forced = true; }); }
    // 보고서에 쓸 수 없는 앱 핸들과 페이지를 지운다.
    for (const app of report.apps) { delete app.handle; delete app.page; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ passed: report.passed, stages: report.stages.map(stage => stage.name + (stage.code !== undefined ? ':' + stage.code : '')), logins: report.serverLogins, failure: report.failure?.split('\n')[0] ?? null }));
}
