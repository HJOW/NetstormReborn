// cpppj와 elecpj가 메타(로컬 서버 검색·로그인) 경로로 서로 만나는지 실제 창으로 확인한다(EL-9-38·39, 2026-12-23 E2965).
// 사용: node elecpj/tools/smoke-meta-cpp-cross.mjs <새 결과 폴더>
//   CROSS_CASE=cpp-server-first  : CPP R.exe를 먼저 띄운 뒤 elecpj가 검색해 발견·로그인한다(EL-9-38 서버 선기동).
//   CROSS_CASE=elec-search-first : elecpj가 검색을 시작한(UDP를 먼저 연) 뒤 CPP R.exe를 띄운다(EL-9-38 Client 선기동).
//   CROSS_CASE=elec-server-first : elecpj가 검색 실패 뒤 내장 서버가 되고 나서 CPP Netstorm.exe가 검색한다(EL-9-39 서버 선기동).
//   CROSS_CASE=cpp-search-first  : 두 Client가 거의 동시에 검색한다(elecpj 먼저, CPP 약 1초 뒤). 원본 규칙대로 토큰이 작은 쪽이 서버가 되고 다른 쪽이 그 서버를 찾아야 한다(EL-9-39 Client 선기동).
//   CROSS_CASE=search-frames     : R.exe 선기동 뒤 elecpj 검색의 프레임별 State 다섯 블록(old·phase·immediate·current·next 첫 DWORD) 전환을 기록한다(EL-9-36).
//   CROSS_CASE=search-quit       : 서버 없이 검색(35) 중 게임의 정상 종료를 요청해 종료 시간·코드와 UDP 반납을 본다(EL-9-36·EL-5-01).
//   CROSS_CASE=search-cancel     : 서버 없이 검색(35) 중 진행 창 Cancel(원문 LeaveBattle,3)을 눌러 cpppj처럼 State3→4로 메인 메뉴에 돌아가는지 보고, R.exe를 띄워 다시 Multiplayer→검색→메타까지 재시도한다(EL-9-36).
// 게임 자료는 originals를 결과 폴더 안으로 복사해 쓴다(원본은 읽기만 한다). 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다.
// 메타 링 전투 Start는 이 도구의 범위 밖이다(검색·로그인·메타 진입과 상대 표시까지).
/* global window */
import assert from 'node:assert/strict';
import { spawn, execFileSync } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

// elecpj 루트·프로젝트 루트와 Playwright Electron, 옵션 파일 저장소다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), project = path.resolve(root, '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
// 결과 폴더·사례·포트다. 포트는 다른 시험과 겹치지 않게 CROSS_BASE_PORT로 바꿀 수 있다.
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-cpp-cross-' + Date.now()));
// NETSTORM_META_PACKAGE가 있으면 개발 실행 대신 그 배포 폴더(package.mjs 출력)의 실행 파일로 elecpj를 띄운다(EL-9-36 배포 확인).
const packaged = process.env.NETSTORM_META_PACKAGE ? path.resolve(process.env.NETSTORM_META_PACKAGE) : null;
const crossCase = process.env.CROSS_CASE || 'cpp-server-first', basePort = Number(process.env.CROSS_BASE_PORT || 18760), broadcastPort = basePort + 1;
const CASES = new Set(['cpp-server-first', 'elec-search-first', 'elec-server-first', 'cpp-search-first', 'search-frames', 'search-quit', 'search-cancel']);
if (!CASES.has(crossCase)) throw new Error('알 수 없는 CROSS_CASE: ' + crossCase);
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
const report = { case: crossCase, packaged, basePort, broadcastPort, stages: [], apps: [], processes: [] };
const cppExe = path.join(project, 'cpppj/build/bin/Release/Netstorm.exe'), cppRoot = path.join(project, 'cpppj/build/bin/Release/R.exe');
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
// 창을 닫는 정리 중 Playwright가 늦게 내는 거부가 보고서를 쓴 뒤 도구를 비정상 종료시키지 않게 기록만 한다.
process.on('unhandledRejection', error => { console.warn('정리 중 처리되지 않은 거부:', error?.message ?? error); });

// 조건이 참이 될 때까지 기다린다. 시간이 지나면 설명과 함께 실패한다.
async function until(predicate, ms, step, what) {
    const deadline = Date.now() + ms;
    while (Date.now() < deadline) { if (await predicate()) return true; await sleep(step); } // 매 반복은 실제 프로세스·창 상태를 다시 읽는다.
    throw new Error('시간 초과: ' + what);
}

// 게임 자료 사본을 만들고 CPP 서버/Client가 쓸 포트 설정(d/user.cfg)을 쓴다. 원본 폴더는 바꾸지 않는다.
function prepareGame() {
    const game = path.join(output, 'game');
    fs.cpSync(path.join(project, 'originals'), game, { recursive: true, filter: source => !/[\\/](options\.cfg|fullScreenStateFile\.dat)$/iu.test(source) });
    fs.copyFileSync(cppRoot, path.join(game, 'R.exe'));
    fs.writeFileSync(path.join(game, 'd', 'user.cfg'), `rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort=${basePort}\nrootServerBroadcastPort=${broadcastPort}\nrootServerThrowExceptionOnAssert=1\nrootServerTraceLevel=29\nrootServerTraceToStdErr=1\nrootServerFlushAfterTrace=1\n`, 'utf8');
    return game;
}

// netstat 한 번의 TCP/UDP 행을 {proto, local, remote, state, pid}로 읽는다.
function sockets() {
    const text = execFileSync('netstat', ['-ano'], { encoding: 'utf8', windowsHide: true }), rows = [];
    for (const line of text.split(/\r?\n/u)) { // 머리 행과 빈 행은 형식이 맞지 않아 건너뛴다.
        const cells = line.trim().split(/\s+/u);
        if (cells[0] === 'TCP' && cells.length === 5) rows.push({ proto: 'TCP', local: cells[1], remote: cells[2], state: cells[3], pid: Number(cells[4]) });
        else if (cells[0] === 'UDP' && cells.length === 4) rows.push({ proto: 'UDP', local: cells[1], remote: cells[2], state: '', pid: Number(cells[3]) });
    }
    return rows;
}
// 주소 문자열의 포트 번호다.
const portOf = address => Number(address.slice(address.lastIndexOf(':') + 1));

// 자식 프로세스를 띄우고 출력을 결과 폴더의 로그에 남긴다.
function launch(name, file, args, cwd, env) {
    const out = fs.openSync(path.join(output, name + '.stdout.log'), 'w'), err = fs.openSync(path.join(output, name + '.stderr.log'), 'w');
    const child = spawn(file, args, { cwd, env: { ...process.env, ...env }, stdio: ['ignore', out, err], windowsHide: true });
    const entry = { name, pid: child.pid, exit: null }; report.processes.push(entry);
    child.on('exit', (code, signal) => { entry.exit = code ?? signal; });
    return { child, entry };
}

// CPP R.exe를 lan 모드로 띄우고 실제 UDP 검색 포트 bind를 기다린다.
async function startRoot(game) {
    const server = launch('root', path.join(game, 'R.exe'), ['lan'], game, { NETSTORM_USER_DATA: path.join(output, 'root-user') });
    await until(() => { if (server.entry.exit !== null) throw new Error('R.exe가 준비 전에 종료: ' + server.entry.exit); return sockets().some(row => row.proto === 'UDP' && row.pid === server.child.pid && portOf(row.local) === broadcastPort); }, 20000, 200, 'R.exe UDP bind');
    report.rootSockets = sockets().filter(row => row.pid === server.child.pid);
    return server;
}

// CPP Netstorm.exe를 실제 메뉴·이름 입력 뒤 searchFrame에 로컬 검색을 시작하는 CLI 입력으로 띄운다. 30프레임마다 보고를 남긴다.
// preReports면 검색 120프레임 전부터 10프레임마다 'pre-<프레임>' 보고를 남겨 다른 쪽이 CPP 진행을 따라올 수 있게 한다.
function startCppClient(game, searchFrame, frames, preReports = false) {
    const steps = ['20\tclick\tMultiplayer', '40\ttext\tCppMeta', '55\tclick\tscreen:480,420', '90\treport\tfort'];
    if (preReports) for (let frame = searchFrame - 120; frame < searchFrame; frame += 10) steps.push(`${frame}\treport\tpre-${frame}`); // 검색 직전 진행 표지다.
    steps.push(`${searchFrame}\ttest-local-server-search\tlocal`);
    for (let frame = searchFrame + 30; frame < frames; frame += 30) steps.push(`${frame}\treport\tmeta-${frame}`); // 메타 진입 뒤 상태를 주기적으로 남긴다.
    for (const frame of [searchFrame + 300, searchFrame + 450]) steps.push(`${frame}\tsnapshot\t${path.join(output, `cpp-meta-${frame}.bmp`)}`); // 메타 진입 뒤 화면 대조용(EL-9-46).
    steps.sort((left, right) => Number(left.split('\t')[0]) - Number(right.split('\t')[0]));
    steps.push(`${frames - 5}\tsnapshot\t${path.join(output, 'cpp-meta.bmp')}`);
    fs.writeFileSync(path.join(output, 'cpp-steps.tsv'), steps.join('\n') + '\n', 'utf8');
    const settings = `welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;edgeScroll=0;SCREENW=1024;SCREENH=768;currentLanguage=english;registeredSubId=6357011;gameServerPort=6999;rootServerBasePort=${basePort};rootServerBroadcastPort=${broadcastPort};rootServerExe=R.exe;lastMultiplayerFort=CppMeta;tracelevel=29`;
    return launch('cpp', cppExe, ['--run', game, '--window', '--no-audio', '--set', settings, '--frames', String(frames), '--ui-script', path.join(output, 'cpp-steps.tsv'), '--ui-report', path.join(output, 'cpp-report.tsv')], game, { NETSTORM_USER_DATA: path.join(output, 'cpp-user') });
}
// CPP Client의 stderr에 찍힌 State 전환 순서(중복 제거)다.
function cppStates() {
    const text = fs.existsSync(path.join(output, 'cpp.stderr.log')) ? fs.readFileSync(path.join(output, 'cpp.stderr.log'), 'utf8') : '', states = [];
    for (const line of text.split(/\r?\n/u)) { const match = /^State (\d+)/u.exec(line); if (match && states.at(-1) !== Number(match[1])) states.push(Number(match[1])); } // 같은 State의 반복 기록은 한 번만 센다.
    return states;
}

// 메인 메뉴/창 단추의 실제 화면 위치를 마우스로 누른다(현재 언어의 번역 라벨 우선).
async function click(app, label) {
    const shown = await app.page.evaluate(text => { const t = window.netstorm._resources?.translate?.(text); return typeof t === 'string' && t ? t : text; }, label);
    await app.page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), shown);
    const point = await app.page.evaluate(text => { const game = window.netstorm, p = game._mainMenu.controlPoint(text), rect = game.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / game._layout.logicalWidth, y: rect.top + p.y * rect.height / game._layout.logicalHeight }; }, shown);
    await app.page.mouse.click(point.x, point.y, { delay: 70 });
}
// elecpj를 띄워 멀티 Fort까지 진행하고, 페이지 안에서 State 전환을 기록하는 감시를 건다. 검색 시작(next19)은 따로 한다.
async function openElec(name) {
    const user = path.join(output, name, 'UserData'), app = { name, errors: [], external: [] }; report.apps.push(app);
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, ...(process.env.CROSS_LANGUAGE ? { language: Number(process.env.CROSS_LANGUAGE) } : {}) } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, name, 'RootPresence') }; delete env.NODE_OPTIONS;
    if (packaged) { // 배포 실행 파일은 로컬 CDP로 붙는다. 서버 존재 자료 격리는 같은 환경 변수를 물려준다.
        process.env.NETSTORM_ROOT_PRESENCE_DATA = env.NETSTORM_ROOT_PRESENCE_DATA;
        const session = await launchPackagedTest(packaged, user);
        app.handle = { pid: session.pid, exited: session.exited.then(result => ({ code: result.code ?? null, signal: result.signal ?? null })), firstWindow: session.firstWindow, close: session.close };
    } else {
        const launched = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 }), child = launched.process();
        app.handle = { pid: child.pid, exited: new Promise(resolve => { if (child.exitCode !== null) resolve({ code: child.exitCode, signal: null }); else child.once('exit', (code, signal) => resolve({ code, signal })); }), firstWindow: () => launched.firstWindow(), close: () => launched.close() };
    }
    app.pid = app.handle.pid;
    const page = app.page = await app.handle.firstWindow(); page.setDefaultTimeout(120000);
    app.stateLines = []; // 렌더러 콘솔의 'State N' 실행 줄(순서대로)이다.
    page.on('pageerror', error => app.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') app.errors.push(message.text()); const match = /^(?:Netstorm: )?State (\d+)$/u.exec(message.text()); if (match) app.stateLines.push(Number(match[1])); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) app.external.push(request.url()); });
    await enterMainMenu(page);
    await page.evaluate(({ fort, base, broadcast }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', fort); game._gameData.set('passedDiags', '1'); game._gameData.setInt('gameServerPort', 6799); game._gameData.setInt('rootServerBasePort', base); game._gameData.setInt('rootServerBroadcastPort', broadcast); game.platform.extensions.invoke('client.optionsInterpreted', () => null, game); }, { fort: 'ElecMeta', base: basePort, broadcast: broadcastPort });
    await enterFort(app);
    // 30ms마다 State를 읽어 바뀔 때만 기록한다. 게임 상태는 쓰지 않는다.
    await page.evaluate(() => {
        const phases = window.__metaPhases = [], search = window.__metaSearch = [], game = window.netstorm;
        setInterval(() => { // 화면 State와 검색 토큰·만료 시각(바뀔 때만)을 읽기만 한다.
            const phase = game._clientLocal.state().phase[0]; if (phases.at(-1) !== phase) phases.push(phase);
            let local; try { local = game.platform.extensions.invoke('network.client', () => null, game)?.client()?.localStateGlobals?.(); } catch { return; } if (!local) return; // 종료·준비 전에는 네트워크 Client가 없으므로 읽지 않는다.
            const row = { token: local.localServerToken().value >>> 0, searchEnd: local.localServerSearchEnd().value, at: Date.now() }, last = search.at(-1);
            if (!last || last.token !== row.token || last.searchEnd !== row.searchEnd) search.push(row);
        }, 30);
        // 화면 프레임마다 State 다섯 블록의 첫 DWORD(old·phase·immediate·current·next)를 읽어 바뀔 때만 남긴다(EL-9-36). 읽기만 한다.
        const blocks = window.__metaBlocks = [], tick = () => { const state = game._clientLocal.state(), row = [state.old[0], state.phase[0], state.immediate[0], state.current[0], state.next[0]], last = blocks.at(-1); if (!last || last.some((value, index) => value !== row[index])) blocks.push(row); window.requestAnimationFrame(tick); };
        window.requestAnimationFrame(tick);
    });
    return app;
}
// 메인 메뉴에서 Multiplayer → Fort 이름 입력까지 진행해 일반 Fort World가 준비될 때까지 기다린다(첫 진입과 재시도에 같이 쓴다).
async function enterFort(app) {
    const page = app.page;
    await click(app, 'Multiplayer');
    // 처음에는 이름 입력 창이 열리고, 이미 만든 Fort가 있으면(재시도) 이름 창 없이 바로 Fort로 간다.
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()) || window.netstorm._campaignWorld?.session().loaded === true);
    if (await page.evaluate(() => Boolean(window.netstorm._campaignInputDialogOpen()))) { await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('ElecMeta', { delay: 45 }); await page.keyboard.press('Enter'); }
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
}
// elecpj의 로컬 서버 검색(next19)을 시작한다. CPP의 test-local-server-search와 같은 예약이다.
async function startElecSearch(app) {
    await app.page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x40 / 4] = 0; next[0x44 / 4] = 0xffffffff; });
}
// elecpj의 State 전환 순서다. 같은 프레임 안에서 지나가는 State(34→35 등)는 화면 표본으로 놓치므로, 제품이 렌더러 콘솔에 남기는 'State N' 줄을 받아 쓴다(연속 중복 제거).
// 개발 실행은 사용자 로그에도 같은 줄이 남지만, 배포본은 오류가 없으면 로그 파일을 만들지 않아 콘솔 사건을 쓴다.
function elecStates(app) {
    const states = [];
    for (const value of app.stateLines) if (states.at(-1) !== value) states.push(value); // 받은 순서대로 연속 중복만 줄인다.
    return states;
}
// 렌더러 콘솔의 'State N' 실행 줄이 몇 번 나왔는지 센다(같은 State를 여러 프레임 실행하면 그만큼 늘어난다).
function elecStateRuns(app, state) { return app.stateLines.filter(value => value === state).length; }
// 화면 표본(30ms)으로 본 State 순서다. 보조 기록이다.
const elecSampled = app => app.page.evaluate(() => window.__metaPhases.slice());
// elecpj가 메타(33)에 들어가 환영 창을 닫을 때까지 기다린다.
async function elecEnterMeta(app, ms = 90000) {
    await app.page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33, null, { timeout: ms });
    if (await app.page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog?.buttons?.length))) { await click(app, 'OK'); await app.page.waitForFunction(() => !window.netstorm._mainMenu.dialog); }
    await app.page.waitForTimeout(2000);
}
// 메타 참가자 목록의 이름들이다(같은 서버의 상대가 보이는지 확인).
async function metaNames(app) {
    return app.page.evaluate(() => {
        const game = window.netstorm, client = game.platform.extensions.invoke('network.client', () => null, game)?.client(), cs = client?.challengeGlobals(), names = [];
        if (cs?.current) for (let index = 0; index < 40; index += 1) { const record = cs.participant(index); if (!(record[0x64] & 1)) continue; const end = record.indexOf(0, 0x26); names.push(String.fromCharCode(...record.subarray(0x26, end > 0 ? end : 0x26 + 16))); } // 실제 참가자 기록만 읽는다.
        return names;
    });
}
// 두 PID 사이에 서로 맞물린 ESTABLISHED TCP(서버 포트 basePort)가 있는지 본다.
function tcpPaired(clientPids, serverPids) {
    const rows = sockets().filter(row => row.proto === 'TCP' && row.state === 'ESTABLISHED');
    return rows.some(a => clientPids.includes(a.pid) && portOf(a.remote) === basePort && rows.some(b => serverPids.includes(b.pid) && b.local === a.remote && b.remote === a.local));
}
// Electron 앱의 모든 하위 프로세스 PID(내장 서버가 다른 프로세스에 있을 수 있음)다.
function processTree(pid) {
    const text = execFileSync('powershell', ['-NoProfile', '-Command', 'Get-CimInstance Win32_Process | ForEach-Object { "$($_.ProcessId) $($_.ParentProcessId)" }'], { encoding: 'utf8', windowsHide: true });
    const pairs = text.split(/\r?\n/u).map(line => line.trim().split(/\s+/u).map(Number)).filter(pair => pair.length === 2), tree = new Set([pid]);
    for (let changed = true; changed;) { changed = false; for (const [child, parent] of pairs) if (tree.has(parent) && !tree.has(child)) { tree.add(child); changed = true; } } // 자손이 더 없을 때까지 넓힌다.
    return [...tree];
}

let elec = null, rootServer = null, cpp = null;
try {
    const game = prepareGame();
    if (crossCase === 'cpp-server-first' || crossCase === 'elec-search-first') { // EL-9-38: CPP 서버 ↔ elecpj Client.
        elec = await openElec('Elec');
        if (crossCase === 'cpp-server-first') { rootServer = await startRoot(game); report.stages.push({ name: 'root-ready', time: Date.now() }); await startElecSearch(elec); }
        else { await startElecSearch(elec); await elec.page.waitForFunction(() => [34, 35].includes(window.netstorm._clientLocal.state().phase[0]), null, { timeout: 20000 }); report.stages.push({ name: 'elec-searching', time: Date.now(), elecUdp: sockets().filter(row => row.proto === 'UDP' && portOf(row.local) === broadcastPort) }); rootServer = await startRoot(game); report.stages.push({ name: 'root-ready', time: Date.now() }); }
        await elecEnterMeta(elec);
        report.elecSampled = await elecSampled(elec); report.elecStates = elecStates(elec); report.elecNames = await metaNames(elec);
        report.tcpPaired = tcpPaired(processTree(elec.pid), [rootServer.child.pid]);
        await elec.page.screenshot({ path: path.join(output, 'elec-meta.png') });
        assert.ok(report.elecStates.includes(36), 'elecpj가 UDP로 서버를 발견(36)'); assert.ok(!report.elecStates.includes(37), 'elecpj가 내장 서버로 넘어가지 않음(37 없음)');
        for (const state of [34, 35, 26, 28, 29, 33]) assert.ok(report.elecStates.includes(state), 'elecpj State ' + state);
        assert.ok(report.elecNames.includes('ElecMeta'), '메타 참가자에 자기 이름'); assert.ok(report.tcpPaired, 'elecpj ↔ R.exe TCP 양끝 일치');
    } else if (crossCase === 'search-frames') { // EL-9-36: 실제 앱 검색의 프레임별 State 블록과 R.exe의 세 번 응답(중복 수신) 처리.
        elec = await openElec('Elec'); rootServer = await startRoot(game); await startElecSearch(elec); await elecEnterMeta(elec);
        report.blocks = await elec.page.evaluate(() => window.__metaBlocks.slice()); report.elecStates = elecStates(elec); report.elecNames = await metaNames(elec);
        report.tcpPaired = tcpPaired(processTree(elec.pid), [rootServer.child.pid]);
        // 36은 같은 프레임 안에서 처리되므로 phase 열에는 남지 않는다. current=36 프레임 수와 제품 로그의 'State 36' 실행 줄 수로 센다.
        report.state36 = { frames: report.blocks.filter(row => row[3] === 36).length, logRuns: elecStateRuns(elec, 36) };
        assert.deepEqual(report.state36, { frames: 1, logRuns: 1 }, 'R.exe의 세 번 응답에도 36은 한 번'); assert.ok(report.tcpPaired, 'TCP 양끝 일치');
        for (const state of [34, 35, 36, 26, 28, 29, 33]) assert.ok(report.elecStates.includes(state), 'elecpj State ' + state);
    } else if (crossCase === 'search-quit') { // EL-9-36·EL-5-01: 검색 중 정상 종료.
        elec = await openElec('Elec'); await startElecSearch(elec);
        await elec.page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 35, null, { timeout: 20000 });
        report.udpBefore = sockets().filter(row => row.proto === 'UDP' && portOf(row.local) === broadcastPort && processTree(elec.pid).includes(row.pid));
        const started = Date.now(), exited = elec.handle.exited;
        await elec.page.evaluate(() => window.netstorm.quit()).catch(() => {}); // 제품의 정상 종료 요청이다(창 닫기와 같은 경로).
        const result = await Promise.race([exited, sleep(30000).then(() => ({ timeout: true }))]);
        report.quit = { ...result, milliseconds: Date.now() - started }; elec.handle = null;
        report.elecStates = elecStates(elec); report.udpAfter = sockets().filter(row => row.proto === 'UDP' && portOf(row.local) === broadcastPort);
        assert.ok(report.udpBefore.length > 0, '검색 중 elecpj UDP bind'); assert.equal(report.quit.code, 0, '정상 종료 코드0'); assert.ok(!report.quit.timeout, '30초 안 종료'); assert.deepEqual(report.udpAfter, [], '종료 뒤 검색 UDP 반납');
    } else if (crossCase === 'search-cancel') { // EL-9-36: 검색 진행 창 Cancel 뒤 메인 메뉴 복귀와 재시도. 기준은 cpppj의 같은 단추(State3→4)다.
        elec = await openElec('Elec'); await startElecSearch(elec);
        await elec.page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 35 && window.netstorm._mainMenu.dialog?.buttons?.length > 0, null, { timeout: 20000 });
        report.searchDialog = await elec.page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.map(button => button.label ?? button.text ?? String(button)));
        await elec.page.screenshot({ path: path.join(output, 'elec-search-dialog.png') });
        report.beforeCancel = await elec.page.evaluate(() => { const game = window.netstorm, mode = game._surfaceStorage?.ownerMode ?? {}; return { fort: Boolean(mode.fort), battle: Boolean(mode.battle), challenge: Boolean(mode.challenge), editor: Boolean(game._clientGameplay.world.editor), guide: Boolean(game._clientGuide?.current()), world: Boolean(game._campaignWorld) }; });
        await click(elec, report.searchDialog[0]);
        await until(() => { const states = elecStates(elec); return states.lastIndexOf(4) > states.lastIndexOf(35); }, 20000, 100, '취소 뒤 State4');
        await elec.page.waitForTimeout(1500);
        report.afterCancel = await elec.page.evaluate(() => { const game = window.netstorm, state = game._clientLocal.state(); return { phase: state.phase[0], next: state.next[0], world: Boolean(game._campaignWorld), dialog: game._mainMenu.dialog?.buttons?.length ?? 0, multiplayer: Boolean(game._mainMenu.controlPoint(game._resources?.translate?.('Multiplayer') || 'Multiplayer')) }; });
        report.statesAfterCancel = elecStates(elec); report.udpAfterCancel = sockets().filter(row => row.proto === 'UDP' && portOf(row.local) === broadcastPort);
        await elec.page.screenshot({ path: path.join(output, 'elec-after-cancel.png') });
        assert.ok(!report.statesAfterCancel.includes(37), '취소 뒤 내장 서버로 넘어가지 않음'); assert.ok(report.statesAfterCancel.includes(3), '취소 뒤 State3'); assert.deepEqual(report.udpAfterCancel, [], '취소 뒤 검색 UDP 반납');
        assert.ok(report.afterCancel.multiplayer, '메인 메뉴 복귀(Multiplayer 단추)');
        // 재시도: R.exe를 띄운 뒤 같은 앱에서 다시 Multiplayer → 검색 → 메타까지 들어간다.
        rootServer = await startRoot(game); await enterFort(elec); await startElecSearch(elec); await elecEnterMeta(elec);
        report.elecStates = elecStates(elec); report.elecNames = await metaNames(elec); report.tcpPaired = tcpPaired(processTree(elec.pid), [rootServer.child.pid]);
        await elec.page.screenshot({ path: path.join(output, 'elec-retry-meta.png') });
        assert.ok(report.elecStates.lastIndexOf(36) > report.elecStates.lastIndexOf(4), '재시도에서 R.exe 발견'); assert.ok(report.tcpPaired, '재시도 뒤 TCP 양끝 일치'); assert.ok(report.elecNames.includes('ElecMeta'), '재시도 뒤 메타 참가자');
    } else { // EL-9-39: elecpj 내장 서버 ↔ CPP Client.
        elec = await openElec('Elec');
        if (crossCase === 'elec-server-first') {
            await startElecSearch(elec); await elecEnterMeta(elec, 120000); report.stages.push({ name: 'elec-server-meta', time: Date.now() });
            cpp = startCppClient(game, 100, 1100);
        } else {
            // elecpj는 내장 서버가 되기 전 자기 검색 기한(약 5초)을 먼저 쓴다. 그래서 elecpj 검색을 먼저 시작하고 CPP 검색이 1~2초 뒤 시작되게 맞춰,
            // elecpj 내장 서버의 UDP bind(37) 시점에 CPP 검색 소켓이 이미 열려 있게 한다(CPP Client 쪽 UDP 선점). CPP 진행은 검색 전 보고 표지로 따라간다.
            const searchFrame = 400, trigger = `pre-${searchFrame - 60}`, reportFile = path.join(output, 'cpp-report.tsv');
            cpp = startCppClient(game, searchFrame, 2400, true);
            await until(() => { if (cpp.entry.exit !== null) throw new Error('CPP가 검색 전에 종료: ' + cpp.entry.exit); return fs.existsSync(reportFile) && fs.readFileSync(reportFile, 'utf8').includes('\t' + trigger + '\n'); }, 120000, 20, 'CPP 검색 전 표지');
            report.stages.push({ name: 'cpp-near-search', time: Date.now() });
            await startElecSearch(elec);
            await until(() => cppStates().includes(34), 30000, 20, 'CPP 검색 시작'); report.stages.push({ name: 'cpp-searching', time: Date.now(), udp: sockets().filter(row => row.proto === 'UDP' && portOf(row.local) === broadcastPort) });
            await elecEnterMeta(elec, 120000); report.stages.push({ name: 'elec-server-meta', time: Date.now() });
        }
        const elecTree = processTree(elec.pid), cppTree = () => processTree(cpp.child.pid).filter(pid => pid !== cpp.child.pid);
        report.elecStates = elecStates(elec); report.elecSearch = await elec.page.evaluate(() => window.__metaSearch.slice());
        if (crossCase === 'cpp-search-first' && !report.elecStates.includes(37)) {
            // 두 Client가 동시에 검색하면 원본 규칙대로 토큰이 큰 쪽이 12초 더 기다리고 작은 쪽이 서버가 된다(local-server-discovery.js 수신 분기).
            // CPP가 서버(자기 R.exe, State37)가 된 경우: elecpj가 그 R.exe를 발견(36)해 메타에 들어갔는지와 양끝 TCP를 본다.
            // CPP 자신의 R.exe 로그인 응답 대기(27) 멈춤은 CPP 단독 launch 모드에서도 재현되는 CPP 쪽 현상이라 여기서는 기록만 한다(CP 인계, E2965).
            report.server = 'cpp-root';
            await until(() => cppStates().includes(37) && cppTree().length > 0, 30000, 200, 'CPP 자기 R.exe 기동');
            report.cppRootPids = cppTree(); report.tcpPaired = tcpPaired(elecTree, report.cppRootPids); report.cppStates = cppStates();
            report.elecNames = await metaNames(elec); await elec.page.screenshot({ path: path.join(output, 'elec-meta.png') });
            assert.ok(report.elecStates.includes(36) && report.elecStates.includes(33), 'elecpj가 CPP의 R.exe를 발견해 메타 진입');
            assert.ok(report.tcpPaired, 'elecpj ↔ CPP가 띄운 R.exe TCP 양끝 일치'); assert.ok(report.cppStates.includes(37) && report.cppStates.includes(38), 'CPP가 서버 실행(37·38)');
        } else {
            report.server = 'elecpj';
            await until(() => { if (cpp.entry.exit !== null) return true; return cppStates().includes(33) && tcpPaired([cpp.child.pid], elecTree); }, 90000, 300, 'CPP 메타 진입').catch(error => { report.cppWaitError = error.message; });
            report.tcpPaired = tcpPaired([cpp.child.pid], processTree(elec.pid)); report.cppStates = cppStates();
            await elec.page.waitForTimeout(4000); report.elecSampled = await elecSampled(elec); report.elecStates = elecStates(elec); report.elecNames = await metaNames(elec);
            await elec.page.screenshot({ path: path.join(output, 'elec-meta.png') });
            assert.ok(report.elecStates.includes(37) && report.elecStates.includes(38), 'elecpj가 내장 서버를 실행(37·38)');
            for (const state of [34, 35, 36, 26, 28, 29, 33]) assert.ok(report.cppStates.includes(state), 'CPP State ' + state);
            assert.ok(!report.cppStates.includes(37), 'CPP가 자기 R.exe를 띄우지 않음(37 없음)'); assert.ok(report.tcpPaired, 'CPP ↔ elecpj 내장 서버 TCP 양끝 일치');
            assert.ok(report.elecNames.includes('CppMeta'), 'elecpj 메타 참가자에 CPP 이름');
            // EL-9-46 화면 대조: CPP가 메타 진입 뒤 화면을 남길 때까지 기다렸다가 같은 시점의 elecpj 화면도 남긴다.
            const shot = path.join(output, 'cpp-meta-550.bmp');
            if (crossCase === 'elec-server-first') { await until(() => fs.existsSync(shot) && fs.statSync(shot).size > 0, 90000, 200, 'CPP 메타 화면'); await elec.page.screenshot({ path: path.join(output, 'elec-meta-sync.png') }); }
        }
    }
    assert.deepEqual(report.apps.flatMap(app => app.errors), []); assert.deepEqual(report.apps.flatMap(app => app.external), []);
    report.passed = true;
} catch (error) { report.failure = error.stack ?? String(error); report.passed = false; process.exitCode = 1; }
finally {
    if (elec && !report.elecStates) report.elecStates = elecStates(elec);
    if (cpp && !report.cppStates) report.cppStates = cppStates();
    for (const app of report.apps) { if (app.handle) { const started = Date.now(); try { await app.handle.close(); } catch (error) { app.closeError = String(error); } const result = await Promise.race([app.handle.exited, sleep(30000).then(() => ({ timeout: true }))]); app.exitCode = result.code ?? null; app.closeMilliseconds = Date.now() - started; } delete app.handle; delete app.page; } // 종료 코드와 걸린 시간을 남긴다(EL-5-01 기록).
    if (cpp) { // CPP Client가 검색 실패 뒤 스스로 띄운 R.exe(State37)도 이 도구의 자손이므로 함께 정리한다.
        report.cppChildren = processTree(cpp.child.pid).filter(pid => pid !== cpp.child.pid);
        for (const pid of report.cppChildren) try { process.kill(pid); } catch { /* 이미 끝난 자손이다. */ }
    }
    for (const owned of [cpp, rootServer]) if (owned && owned.entry.exit === null) { owned.child.kill(); await sleep(500); owned.entry.forced = true; } // 이 도구가 띄운 자식만 정리한다.
    report.leftover = sockets().filter(row => (row.proto === 'UDP' && portOf(row.local) === broadcastPort) || (row.proto === 'TCP' && row.state === 'LISTENING' && portOf(row.local) === basePort));
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ case: crossCase, passed: report.passed, server: report.server, elecStates: report.elecStates, cppStates: report.cppStates, elecNames: report.elecNames, tcpPaired: report.tcpPaired, failure: report.failure?.split('\n')[0] ?? null, processes: report.processes, leftover: report.leftover }));
}
