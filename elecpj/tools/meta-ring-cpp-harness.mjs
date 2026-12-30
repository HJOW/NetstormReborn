// 메타 링 착석 뒤 화면(PlayerInfo 단추 등)을 cpppj와 elecpj에서 함께 보기 위한 대화식 하네스다(EL-9-46, 2026-12-23 E2984).
// elecpj가 검색 실패 뒤 내장 서버가 되어 메타에 들어가면, cpppj Netstorm.exe를 stdio MCP 모드(--mcp, 4차 분석 기능)로 띄운다.
// 그 뒤 <결과 폴더>/cmd.jsonl 에 한 줄씩 JSON 명령을 덧붙이면 차례로 실행하고 결과를 log.jsonl(과 shot-N.png)에 남긴다.
//   {"cpp":{"tool":"netstorm_input","args":{...}}}  : CPP MCP 도구 호출(그림 결과는 shot-N.png로 저장)
//   {"elec":"<식>"}                                   : elecpj 페이지에서 식을 평가해 JSON 결과를 남긴다
//   {"elecShot":"<이름>"}                             : elecpj 화면을 <이름>.png로 저장한다
//   {"elecMouse":{"x":0,"y":0,"button":"left"}}       : elecpj 논리 좌표를 누른다
//   {"quit":true}                                     : 두 앱을 닫고 끝낸다
// 사용: node elecpj/tools/meta-ring-cpp-harness.mjs <새 결과 폴더>. 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다.
/* global window */
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// elecpj 루트·프로젝트 루트와 Playwright Electron, 옵션 파일 저장소다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), project = path.resolve(root, '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
// 결과 폴더와 포트다. 다른 시험과 겹치지 않게 CROSS_BASE_PORT로 바꿀 수 있다.
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-ring-' + Date.now()));
const basePort = Number(process.env.CROSS_BASE_PORT || 18760), broadcastPort = basePort + 1;
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// cpppj 게임과 R.exe 서버 실행 파일의 경로이다.
const cppExe = path.join(project, 'cpppj/build/bin/Release/Netstorm.exe'), cppRoot = path.join(project, 'cpppj/build/bin/Release/R.exe');
// 지정한 밀리초만큼 기다리는 Promise를 돌려준다.
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
// 명령 결과를 한 줄씩 덧붙이는 기록 파일 경로다.
const logFile = path.join(output, 'log.jsonl');
// 두 앱 상태와 콘솔 오류 기록 수(넘치면 앞 20개만 남긴다)다.
let elec = null, cpp = null, consoleErrors = 0;
// 결과 한 줄을 log.jsonl에 덧붙인다.
const log = entry => fs.appendFileSync(logFile, JSON.stringify({ at: Date.now(), ...entry }) + '\n', 'utf8');
process.on('unhandledRejection', error => log({ unhandled: String(error?.message ?? error) }));

// 게임 자료 사본을 만들고 CPP가 쓸 포트 설정(d/user.cfg)을 쓴다. 원본 폴더는 바꾸지 않는다.
function prepareGame() {
    const game = path.join(output, 'game');
    fs.cpSync(path.join(project, 'originals'), game, { recursive: true, filter: source => !/[\\/](options\.cfg|fullScreenStateFile\.dat)$/iu.test(source) });
    fs.copyFileSync(cppRoot, path.join(game, 'R.exe'));
    fs.writeFileSync(path.join(game, 'd', 'user.cfg'), `rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort=${basePort}\nrootServerBroadcastPort=${broadcastPort}\nrootServerThrowExceptionOnAssert=1\nrootServerTraceLevel=29\nrootServerTraceToStdErr=1\nrootServerFlushAfterTrace=1\n`, 'utf8');
    return game;
}

// CPP를 stdio MCP 모드로 띄우고 줄 단위 JSON-RPC 호출 함수를 돌려준다.
function startCppMcp(game) {
    const settings = `welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;edgeScroll=0;SCREENW=1024;SCREENH=768;currentLanguage=english;registeredSubId=6357011;gameServerPort=6999;rootServerBasePort=${basePort};rootServerBroadcastPort=${broadcastPort};rootServerExe=R.exe;lastMultiplayerFort=CppMeta;tracelevel=29`;
    const err = fs.openSync(path.join(output, 'cpp.stderr.log'), 'w');
    const child = spawn(cppExe, ['--run', game, '--mcp', '--window', '--no-audio', '--set', settings], { cwd: game, env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'cpp-user') }, stdio: ['pipe', 'pipe', err], windowsHide: true });
    const waiting = new Map(); let buffer = '', nextId = 1;
    child.stdout.setEncoding('utf8');
    // 응답 줄을 id별 대기자에게 넘긴다.
    child.stdout.on('data', chunk => { buffer += chunk; for (let index = buffer.indexOf('\n'); index >= 0; index = buffer.indexOf('\n')) { const line = buffer.slice(0, index).trim(); buffer = buffer.slice(index + 1); if (!line) continue; let message; try { message = JSON.parse(line); } catch { log({ cppRaw: line.slice(0, 400) }); continue; } const resolve = waiting.get(message.id); if (resolve) { waiting.delete(message.id); resolve(message); } } });
    // CPP가 끝나면 남은 대기자를 오류 응답으로 풀어 하네스가 멈추지 않게 한다('--mcp'를 첫 인자로 주면 휴대 배치 모드가 되어 곧바로 끝난다).
    child.once('exit', code => { for (const [id, resolve] of waiting) resolve({ id, error: { message: 'CPP 종료 ' + code } }); waiting.clear(); });
    const call = (method, params) => new Promise(resolve => { if (child.exitCode !== null) { resolve({ error: { message: 'CPP 종료 ' + child.exitCode } }); return; } const id = nextId++; waiting.set(id, resolve); child.stdin.write(JSON.stringify({ jsonrpc: '2.0', id, method, params }) + '\n'); });
    return { child, call };
}

// 메인 메뉴/창 단추의 실제 화면 위치를 마우스로 누른다.
async function click(page, label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const game = window.netstorm, p = game._mainMenu.controlPoint(text), rect = game.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / game._layout.logicalWidth, y: rect.top + p.y * rect.height / game._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 70 });
}

// elecpj를 띄워 멀티 Fort → 검색 → 내장 서버 메타(33)까지 진행한다.
async function openElecMeta() {
    const user = path.join(output, 'Elec', 'UserData');
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, 'Elec', 'RootPresence') }; delete env.NODE_OPTIONS;
    const app = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, 'Elec', 'Profile')], env, timeout: 60000 });
    elec = { app, page: null }; // 실패해도 finally에서 닫도록 먼저 잡아 둔다.
    const page = elec.page = await app.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => log({ elecPageError: error.stack ?? error.message })); page.on('console', message => { if (message.type() === 'error' && consoleErrors++ < 20) log({ elecConsoleError: message.text().slice(0, 600) }); });
    await enterMainMenu(page);
    await page.evaluate(({ base, broadcast }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', 'ElecMeta'); game._gameData.set('passedDiags', '1'); game._gameData.setInt('gameServerPort', 6799); game._gameData.setInt('rootServerBasePort', base); game._gameData.setInt('rootServerBroadcastPort', broadcast); game.platform.extensions.invoke('client.optionsInterpreted', () => null, game); }, { base: basePort, broadcast: broadcastPort });
    await click(page, 'Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()) || window.netstorm._campaignWorld?.session().loaded === true);
    if (await page.evaluate(() => Boolean(window.netstorm._campaignInputDialogOpen()))) { await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('ElecMeta', { delay: 45 }); await page.keyboard.press('Enter'); }
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
    await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x40 / 4] = 0; next[0x44 / 4] = 0xffffffff; }); // 로컬 서버 검색(next19) 예약이다.
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33, null, { timeout: 120000 });
    await page.waitForTimeout(1500);
    // 메타 환영 창이 있으면 첫 단추(번역 라벨)를 누른다. 단추 이름은 창마다 다를 수 있어 실제 라벨을 읽는다.
    const first = await page.evaluate(() => { const button = window.netstorm._mainMenu.dialog?.buttons?.[0]; return button ? (button.label ?? button.text ?? String(button)) : null; });
    if (first) { await click(page, first); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); }
    return { app, page };
}


try {
    // 게임 자료를 준비한 뒤 elecpj를 메타 화면까지 연다.
    const game = prepareGame();
    await openElecMeta(); log({ stage: 'elec-meta' });
    // HARNESS_NO_CPP=1이면 CPP 없이 elecpj만 메타에 두고 명령을 받는다(elecpj 화면 탐침용, 2026-12-24 EL-9-89).
    if (process.env.HARNESS_NO_CPP === '1') cpp = { child: { exitCode: null, stdin: { write() {}, end() {} }, kill() {} }, call: async () => ({ error: { message: 'CPP 없음' } }) };
    else cpp = startCppMcp(game);
    log({ stage: 'cpp-init', result: await cpp.call('initialize', { protocolVersion: '2024-11-05', capabilities: {}, clientInfo: { name: 'meta-ring-harness', version: '1' } }) });
    cpp.child.stdin.write(JSON.stringify({ jsonrpc: '2.0', method: 'notifications/initialized' }) + '\n');
    // 대화식 명령을 받는 cmd.jsonl 파일을 빈 상태로 만든다.
    const commands = path.join(output, 'cmd.jsonl'); fs.writeFileSync(commands, '');
    // 처리한 명령 줄 수와 명령 순번을 센다.
    let consumed = 0, index = 0;
    // 명령 파일에 새 줄이 생길 때마다 차례로 실행한다. quit 또는 CPP 종료로 끝난다.
    for (let done = false; !done;) {
        if (cpp.child.exitCode !== null) { log({ stage: 'cpp-exited', code: cpp.child.exitCode }); break; }
        // 명령 파일을 다시 읽어 새 줄이 없으면 200ms 기다린다.
        const lines = fs.readFileSync(commands, 'utf8').split('\n'); if (lines.length - 1 <= consumed) { await sleep(200); continue; }
        // 아직 실행하지 않은 완성 줄만 처리한다.
        for (; consumed < lines.length - 1; consumed += 1) {
            // 아직 처리하지 않은 명령 줄을 다듬어 순번을 매기고 JSON 명령으로 해석할 준비를 한다.
            const line = lines[consumed].trim(); if (!line) continue; index += 1; let command;
            try { command = JSON.parse(line); } catch (error) { log({ index, error: 'JSON: ' + error.message }); continue; }
            try {
                if (command.quit) { done = true; break; }
                if (command.cpp) {
                    // cpppj MCP 도구를 호출하고 응답 내용을 꺼내 글 결과를 모을 배열을 마련한다.
                    const response = await cpp.call('tools/call', { name: command.cpp.tool, arguments: command.cpp.args ?? {} }), content = response.result?.content ?? [], texts = [];
                    // 그림 결과는 파일로, 글 결과는 기록으로 남긴다.
                    for (const [part, item] of content.entries()) { if (item.type === 'image') fs.writeFileSync(path.join(output, `shot-${index}-${part}.png`), Buffer.from(item.data, 'base64')); else if (item.type === 'text') texts.push(item.text); }
                    log({ index, cpp: command.cpp.tool, error: response.error ?? response.result?.isError ?? null, text: texts.join('\n').slice(0, 20000) });
                } else if (command.elec !== undefined) log({ index, elec: await elec.page.evaluate(`(async()=>{ return (${command.elec}); })()`) });
                else if (command.elecShot) { await elec.page.screenshot({ path: path.join(output, command.elecShot + '.png') }); log({ index, elecShot: command.elecShot }); }
                else if (command.elecMouse) {
                    // 게임 논리 좌표를 캔버스의 화면 좌표로 바꿔 마우스를 누를 위치를 구한다.
                    const m = command.elecMouse, point = await elec.page.evaluate(({ x, y }) => { const game = window.netstorm, rect = game.canvas.getBoundingClientRect(); return { x: rect.left + x * rect.width / game._layout.logicalWidth, y: rect.top + y * rect.height / game._layout.logicalHeight }; }, m);
                    await elec.page.mouse.click(point.x, point.y, { button: m.button ?? 'left', delay: 80 }); log({ index, elecMouse: m });
                }
            } catch (error) { log({ index, error: error.stack ?? String(error) }); }
        }
    }
} catch (error) { log({ fatal: error.stack ?? String(error) }); process.exitCode = 1; }
finally {
    if (cpp && cpp.child.exitCode === null) { cpp.child.stdin.end(); await sleep(3000); if (cpp.child.exitCode === null) cpp.child.kill(); }
    // 남아 있는 Electron 프로세스 ID를 종료 전에 기록한다.
    for (const pid of [elec?.app?.process()?.pid].filter(Boolean)) log({ elecPid: pid });
    if (elec) await elec.app.close().catch(error => log({ closeError: String(error) }));
    log({ stage: 'end' });
}
