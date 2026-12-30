// 두 elecpj 실제 창이 같은 내장 서버의 메타에서 같은 링에 앉아 준비(Ready)·방장 Start로 전투를 시작하는지 본다(EL-9-88, 2026-12-23 E2969).
// 사용: node elecpj/tools/smoke-meta-start.mjs <새 결과 폴더>. 사용자 자료와 서버 존재 자료는 결과 폴더 아래로 격리한다.
// 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다. 전투 진입까지만 보고 공격·포획 조작은 하지 않는다.
// 두 컴퓨터 확인: NETSTORM_META_HOST_CDP에 다른 OS에서 --remote-debugging-port로 이미 띄운 방장 앱의 주소(http://localhost:포트), NETSTORM_META_HOST_ADDRESS에 그 컴퓨터의 IP를 준다.
// 방장이 연 서버에 이 PC의 참가자가 주소로 들어가며 두 앱 모두 기본 게임 포트를 쓴다. NETSTORM_META_ROOT_PORT는 서버 포트(기본 18980)다. (2026-12-28 EL-9-65·88)
// NETSTORM_META_EXTERNAL_HOST에 방장 이름을 주면 이 도구가 조작하지 않는 방장(다른 컴퓨터의 dotnetpj 등, 자기 예약 입력으로 착석·준비·시작)의 방에 참가자 하나만 들어간다. NETSTORM_META_HOST_ADDRESS와 서버 포트가 필요하다.
// NETSTORM_META_EXTERNAL_PEER에 참가자 이름을 주면 방장만 조작하고, 스스로 들어와 앉아 준비하는 외부 참가자를 기다려 전투를 시작한다. 다른 OS의 방장이면 NETSTORM_META_HOST_CDP도 준다.
// NETSTORM_META_RETURN=1이면 전투를 12초 유지한 뒤 참가자·방장이 차례로 퇴각하고, 결과 창의 계속 단추로 돌아가 같은 서버의 메타에 다시 들어간다(EL-9-82).
// NETSTORM_META_TYPING=1이면 준비한 뒤 두 앱의 채팅 입력줄에 글자를 쓰다 만 채 전투를 시작하고, 전투에서 입력줄이 닫히고 비었는지 본다(EL-CP1518-1).
// NETSTORM_META_RECOVER=1이면 전투 중 이 PC의 참가자를 강제 종료하고 다시 실행해 복구 안내의 예를 누른 뒤, 같은 전투로 돌아온 참가자의 소켓과 종료 뒤 반납을 기록한다(EL-9-13).
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { execFileSync } from 'node:child_process';

// 두 앱은 서로 다른 사용자 폴더와 Chromium 프로필, 같은 서버 존재 자료를 쓴다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-start-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 앱과 단계 기록을 담는 보고서다.
const report = { apps: [], stages: [] };
// 두 컴퓨터 확인의 방장 연결 주소·IP·서버 포트다. remoteCdp가 없으면 기존처럼 이 PC에서 두 앱을 띄운다.
const remoteCdp = process.env.NETSTORM_META_HOST_CDP || null, remoteAddress = process.env.NETSTORM_META_HOST_ADDRESS || null, rootPort = Number(process.env.NETSTORM_META_ROOT_PORT) || 18980;
const externalHost = process.env.NETSTORM_META_EXTERNAL_HOST || null, byAddress = Boolean(remoteCdp || externalHost); // 참가자가 주소로 들어가는 두 컴퓨터 확인인지다.
if (byAddress && !remoteAddress) throw new Error('방장 컴퓨터의 IP(NETSTORM_META_HOST_ADDRESS)가 필요합니다.');

// 메인 메뉴/창 단추의 실제 화면 위치를 마우스로 누른다.
async function click(app, label) {
    // 현재 언어의 번역 라벨을 먼저 찾는다(한국어 등 실행, E2961). 없으면 원문 라벨이다.
    const shown = await app.page.evaluate(text => { const t = window.netstorm._resources?.translate?.(text); return typeof t === 'string' && t ? t : text; }, label);
    await app.page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), shown); label = shown;
    const point = await app.page.evaluate(text => { const game = window.netstorm, p = game._mainMenu.controlPoint(text), rect = game.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / game._layout.logicalWidth, y: rect.top + p.y * rect.height / game._layout.logicalHeight }; }, label);
    await app.page.mouse.click(point.x, point.y, { delay: 70 });
}
// 현재 참가자/전투 요약을 읽고 화면을 저장한다.
async function observe(app, name) {
    const row = await app.page.evaluate(() => {
        const game = window.netstorm, state = game._clientLocal.state(), client = game.platform.extensions.invoke('network.client', () => null, game)?.client(), cs = client?.challengeGlobals(), participants = [];
        // 참가자 칸 40개를 돌며 사용 중인 참가자의 이름·전투·좌석·플래그를 읽는다.
        if (cs?.current) for (let index = 0; index < 40; index += 1) { const record = cs.participant(index), view = new DataView(record.buffer, record.byteOffset, record.byteLength); if (!(record[0x64] & 1)) continue; const end = record.indexOf(0, 0x26); participants.push({ index, name: String.fromCharCode(...record.subarray(0x26, end)), battle: view.getUint32(0xa4, true), seat: view.getUint32(0xa8, true), flags: view.getUint32(0x64, true), address: Array.from(record.subarray(0x1a0, 0x1a0 + 44)) }); }
        return { phase: state.phase[0], current: state.current[0], next: state.next[0], challenge: Boolean(game._surfaceStorage?.ownerMode.challenge), owner: game._clientGameplay.player.battleOwner, participants, dialog: game._mainMenu.dialog ? game._mainMenu.dialog.buttons?.map(button => button.label) ?? ['input'] : null };
    });
    report.stages.push({ app: app.name, name, ...row }); await app.page.screenshot({ path: path.join(output, `${app.name}-${name}.png`) }); return row;
}
// 메타 장면의 표시 언어다. NETSTORM_META_TEST_LANGUAGE(1 영어 기본, 2 한국어 등 options 언어 번호)로 고른다. (2026-12-23 E2961 EL-9-83)
const metaLanguage = Number.parseInt(process.env.NETSTORM_META_TEST_LANGUAGE ?? '1', 10) || 1;
// 새 앱을 띄워 멀티 Fort까지 진행한 뒤 next19로 메타에 들어가 환영 창을 닫는다.
async function enter(name, gamePort, reopen = false) { // reopen이면 강제 종료한 앱의 같은 사용자 자료로 다시 띄워 복구 안내에서 멈춘다.
    const user = path.join(output, name, 'UserData'), app = { name, errors: [], external: [] }; report.apps.push(app);
    if (!reopen) new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: metaLanguage } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, 'RootPresence') }; delete env.NODE_OPTIONS;
    const remote = Boolean(remoteCdp) && name === 'Host'; // 방장만 다른 컴퓨터의 앱이다.
    if (remote) app.browser = await chromium.connectOverCDP(remoteCdp);
    else app.electron = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 });
    const page = app.page = remote ? app.browser.contexts()[0].pages()[0] : await app.electron.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => app.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') app.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) app.external.push(request.url()); });
    if (reopen) { await enterMainMenu(page); return app; }
    await enterMainMenu(page);
    // 같은 PC의 두 Client는 서로 다른 게임 포트를 듣는다.
    await page.evaluate(({ fort, port, root }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', fort); game._gameData.set('passedDiags', '1'); if (port) game._gameData.setInt('gameServerPort', port); if (root) { game._gameData.setInt('rootServerBasePort', root); game._gameData.setInt('rootServerBroadcastPort', root + 1); } game.platform.extensions.invoke('client.optionsInterpreted', () => null, game); }, { fort: 'Meta' + name, port: gamePort, root: byAddress ? rootPort : 0 });
    await click(app, 'Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type(name, { delay: 45 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
    if (byAddress && !remote) { // 다른 네트워크의 방장은 검색되지 않으므로 실제 메뉴에서 주소를 입력한다.
        await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'Connect', argument: '1' })); await page.waitForTimeout(1500);
        await click(app, 'Connect to Multiplayer Server'); await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
        await page.keyboard.press('End'); for (let count = 0; count < 40; count += 1) await page.keyboard.press('Backspace'); // 입력창의 이전 주소를 지운다.
        await page.keyboard.type(`${remoteAddress}:${rootPort}`); await page.keyboard.press('Enter');
    } else await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x44 / 4] = 0xffffffff; });
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33 && window.netstorm._mainMenu.dialog?.buttons?.length > 0);
    await click(app, 'OK'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); await page.waitForTimeout(2000);
    return app;
}
// 카메라는 앱마다 자기 섬 기준이므로 링(전투 객체)의 화면 중심은 실제 Pick으로 구한다. battle이 있으면 그 전투의 링을 고른다.
async function ringCenter(app, battle) {
    return app.page.evaluate(battle => {
        const game = window.netstorm, cs = game.platform.extensions.invoke('network.client', () => null, game).client().challengeGlobals(), world = game._campaignWorld, pool = world.session().core().pool, view = world.mapView(), found = new Map();
        // 지도 화면을 4픽셀 격자로 훑어 전투 링 객체를 전투 번호별로 모은다.
        for (let y = view.top; y < view.bottom; y += 4) for (let x = view.left; x < view.right; x += 4) {
            const sid = world.pick(x, y); if (!sid) continue; const raw = pool.slot(sid); if (raw[10] !== cs.battleType) continue;
            const id = raw[0xc] | raw[0xd] << 8; if (!found.has(id)) found.set(id, sid);
        }
        // 링 객체의 원점은 메타 좌석 판정과 같은 카메라 투영을 쓴다. 화면 밖으로 잘린 링도 원점은 정확하다.
        const id = battle ?? Math.min(...found.keys()), sid = found.get(id); if (!sid) return null;
        const raw = pool.slot(sid), bytes = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), point = game._clientGameplay.camera().snapshot().project(bytes.getFloat32(0xe, true), bytes.getFloat32(0x12, true)), rect = game.canvas.getBoundingClientRect(), scale = rect.width / game._layout.logicalWidth;
        return { battle: id, x: rect.left + point.x * scale, y: rect.top + point.y * scale };
    }, battle);
}

// 현재 앱의 자기 PlayerInfo 패널(참가자 행)의 준비·Start 단추 화면 중심과 상태를 읽는다. 없으면 null이다.
async function ownPanel(app) {
    return app.page.evaluate(() => {
        const game = window.netstorm, root = game._clientGump, rect = game.canvas.getBoundingClientRect(), sx = rect.width / game._layout.logicalWidth, sy = rect.height / game._layout.logicalHeight;
        const owner = game._clientGameplay.player.battleOwner >>> 0; // 메타의 자기 참가자 번호(localOwner)는 전투 owner 전역과 같다.
        const center = token => { const bounds = root.collection().bounds(token); return bounds ? { x: rect.left + (bounds.left + bounds.right) / 2 * sx, y: rect.top + (bounds.top + bounds.bottom) / 2 * sy, visible: Boolean(root.node(token)?.flags & 1) } : null; };
        for (const token of root.createState().entries) { // 살아 있는 Gump 노드 중 PlayerInfo 패널만 고른다.
            if (!token) continue; const node = root.node(token);
            if (!node || !('start' in node) || !('button' in node) || !('master' in node) || (node.player >>> 0) !== owner || !node.player) continue;
            return { owner, ready: center(node.button), start: center(node.start), readyValue: root.node(node.button)?.value ?? null, startEnabled: root.node(node.start)?.enabled ?? null };
        }
        return { owner, panel: null };
    });
}
// 전투 진입 상태(일반 전투 phase14·World 로드·연결 완료)를 읽는다.
const battleState = app => app.page.evaluate(() => { const game = window.netstorm, state = game._clientLocal.state(); return { phase: state.phase[0], next: state.next[0], loaded: Boolean(game._campaignWorld?.session().loaded), battle: Boolean(game._surfaceStorage?.ownerMode.battle), owner: game._clientGameplay.player.battleOwner }; });

// 전투의 스톰 파워·연결·World 수를 읽는다. 유지 시간 동안 연결이 이어지는지 본다.
const battleSummary = app => app.page.evaluate(() => { const game = window.netstorm, session = game._campaignWorld?.session(); return { phase: game._clientLocal.state().phase[0], sp: session?.stormPower?.() ?? null, frames: game._frameNumber ?? null }; });
// 전투를 떠나 결과 창의 계속 단추로 LAN 선택 창에 돌아온다. 상대가 떠나 이미 결과 창이 열렸으면 그 창을 쓴다. (2026-12-28 EL-9-82)
async function leave(app) {
    await app.page.bringToFront().catch(() => {});
    if (!await app.page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog?.buttons?.length))) await app.page.evaluate(() => window.netstorm._clientInputQueue.pushCommand(0x020000c5, 1, 1));
    await app.page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.buttons?.length), null, { timeout: 60000 }); await observe(app, 'battle-over');
    const button = await app.page.evaluate(() => { const found = window.netstorm._mainMenu.dialog.buttons.find(item => String(item.command?.name ?? '').toLowerCase() === 'gomultiplayer'); return found ? String(found.label) : null; });
    assert.ok(button, app.name + ' 결과 창의 계속 단추'); await click(app, button);
    const find = await app.page.evaluate(() => window.netstorm._resources?.translate?.('Find Multiplayer Server') || 'Find Multiplayer Server');
    await app.page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), find, { timeout: 60000 }); await observe(app, 'choice');
}
// 다시 열린 LAN 선택 창에서 메타에 들어간다. 방장은 자기 서버를 검색하고 참가자는 주소를 입력한다.
async function rejoin(app) {
    if (byAddress && app.name === 'Peer') {
        await click(app, 'Connect to Multiplayer Server'); await app.page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
        await app.page.keyboard.press('End'); for (let count = 0; count < 40; count += 1) await app.page.keyboard.press('Backspace'); // 기억된 주소를 지우고 같은 주소를 다시 넣는다.
        await app.page.keyboard.type(`${remoteAddress}:${rootPort}`); await app.page.keyboard.press('Enter');
    } else await click(app, 'Find Multiplayer Server');
    await app.page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33, null, { timeout: 90000 }); await app.page.waitForTimeout(3000); return observe(app, 'meta-again');
}

// 입장 직후에는 카메라가 천천히 움직이므로 링 위치가 1초 동안 그대로일 때의 값을 돌려준다.
async function settledRing(app, battle) {
    // 링 위치가 1초 사이에 거의 그대로일 때까지 최대 40번 다시 읽는다.
    let ring = null; for (let count = 0; count < 40; count += 1) { const next = await ringCenter(app, battle); if (ring && next && Math.hypot(ring.x - next.x, ring.y - next.y) < 0.5) break; ring = next; await app.page.waitForTimeout(1000); }
    return ring;
}
// 외부 방장이 링에 앉으면 같은 링의 다른 좌석에 앉아 준비하고, 방장이 시작한 전투에 들어가 20초 유지한 뒤 떠난다. (2026-12-28 E3043, dotnetpj 교차)
async function joinExternal(name) {
    const app = await enter('Peer', 0), other = () => app.page.evaluate(wanted => { const cs = window.netstorm.platform.extensions.invoke('network.client', () => null, window.netstorm).client().challengeGlobals(); for (let index = 0; index < 40; index += 1) { const record = cs.participant(index), view = new DataView(record.buffer, record.byteOffset, record.byteLength); if ((record[0x64] & 1) && String.fromCharCode(...record.subarray(0x26, record.indexOf(0, 0x26))) === wanted) return { battle: view.getUint32(0xa4, true), seat: view.getUint32(0xa8, true), flags: view.getUint32(0x64, true) }; } return null; }, name);
    let row; for (let second = 0; second < 240 && !(row = await other())?.battle; second += 1) await app.page.waitForTimeout(1000); // 방장이 앉을 때까지 1초마다 본다.
    assert.ok(row?.battle, '외부 방장 착석'); const ring = await settledRing(app, row.battle); report.peerRing = ring; assert.ok(ring, '방장의 링이 화면에 보임');
    const [dx, dy] = (process.env.NETSTORM_META_PEER_SEAT || '80,5').split(',').map(Number); await app.page.mouse.click(ring.x + dx, ring.y + dy, { delay: 80 }); await app.page.waitForTimeout(6000); await observe(app, 'peer-join');
    const panel = await ownPanel(app); assert.ok(panel?.ready, '자기 준비 단추'); await app.page.mouse.click(panel.ready.x, panel.ready.y, { delay: 80 }); await app.page.waitForTimeout(3000); await observe(app, 'ready');
    let state; for (let second = 0; second < 240; second += 1) { state = await battleState(app); if (state.phase === 14 && state.loaded && state.battle) break; await app.page.waitForTimeout(1000); } // 외부 방장의 시작을 기다린다.
    report.battle = [state]; await observe(app, 'battle'); assert.ok(state.phase === 14 && state.loaded && state.battle, '전투 진입');
    await app.page.waitForTimeout(20000); await observe(app, 'held'); await leave(app); return app;
}

// 방장으로 앉아 준비하고, 외부 참가자가 준비하면 시작해 전투를 20초 유지한 뒤 떠난다. (2026-12-28 E3043, dotnetpj 교차)
async function hostExternal(name) {
    const app = await enter('Host', 0); await app.page.waitForTimeout(3000);
    const ring = await settledRing(app); assert.ok(ring, '방장의 링'); await app.page.mouse.click(ring.x - 80, ring.y + 5, { delay: 80 }); await app.page.waitForTimeout(6000); await observe(app, 'host-join');
    const panel = await ownPanel(app); assert.ok(panel?.ready, '방장의 준비 단추'); await app.page.mouse.click(panel.ready.x, panel.ready.y, { delay: 80 }); console.log('방장 준비');
    let start; for (let second = 0; second < 240; second += 1) { start = await ownPanel(app); if (start?.start?.visible && (await observe(app, 'waiting')).participants.some(item => item.name === name && (item.flags & 2))) break; report.stages.length = Math.min(report.stages.length, 1); await app.page.waitForTimeout(1000); } // 외부 참가자의 준비를 기다린다.
    await observe(app, 'ready'); assert.ok(start?.start?.visible, '시작 단추 표시'); await app.page.mouse.click(start.start.x, start.start.y, { delay: 80 });
    let state; for (let second = 0; second < 120; second += 1) { state = await battleState(app); if (state.phase === 14 && state.loaded && state.battle) break; await app.page.waitForTimeout(1000); } // 전투 진입을 기다린다.
    report.battle = [state]; await observe(app, 'battle'); assert.ok(state.phase === 14 && state.loaded && state.battle, '전투 진입');
    await app.page.waitForTimeout(20000); await observe(app, 'held'); await leave(app); return app;
}

// 채팅 입력줄의 표시 여부와 글자다.
const typed = app => app.page.evaluate(() => { const chat = window.netstorm._campaignProduction?.ui?.chat(); return { visible: Boolean(chat?.inputVisible()), text: chat?.inputText?.() ?? null }; });
// 참가자 앱(Electron 여러 프로세스)이 연 TCP·UDP 소켓 행이다. Chromium 자신의 mDNS(5353)·디버그 포트는 그대로 남겨 구별할 수 있게 한다. (2026-12-28 EL-9-13)
function ownSockets(app) {
    const main = app.electron.process().pid, rows = JSON.parse(execFileSync('powershell', ['-NoProfile', '-Command', 'ConvertTo-Json -Compress @(Get-CimInstance Win32_Process | Select-Object ProcessId,ParentProcessId)'], { encoding: 'utf8', windowsHide: true, maxBuffer: 1 << 24 })), own = new Set([main]);
    for (let grown = true; grown;) { grown = false; for (const row of rows) if (own.has(row.ParentProcessId) && !own.has(row.ProcessId)) { own.add(row.ProcessId); grown = true; } } // 자식 프로세스까지 모은다.
    return execFileSync('netstat', ['-ano'], { encoding: 'utf8', windowsHide: true }).split(/\r?\n/u).filter(line => own.has(Number(line.trim().split(/\s+/u).at(-1))) && /TCP|UDP/u.test(line)).map(line => line.trim().replace(/\s+/gu, ' '));
}
// 전투 중 참가자를 강제 종료하고 같은 사용자 자료로 다시 띄워 같은 전투에 복구한다. (2026-12-28 EL-9-13)
async function recover(old) { // electron.process()는 겉껍질일 수 있어 앱 안에서 읽은 실제 PID를 끝낸다.
    const before = await battleState(old), pid = await old.electron.evaluate(() => process.pid); report.recoverSockets = { battle: ownSockets(old) };
    execFileSync('taskkill', ['/PID', String(pid), '/T', '/F'], { windowsHide: true }); old.killed = true; await new Promise(resolve => setTimeout(resolve, 3000)); report.recoverSockets.killed = execFileSync('netstat', ['-ano'], { encoding: 'utf8', windowsHide: true }).split(/\r?\n/u).filter(line => /:6799\s/u.test(line)).map(line => line.trim().replace(/\s+/gu, ' '));
    const app = await enter('Peer', 0, true); await click(app, 'Multiplayer'); await app.page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.some(button => button.command.name === 'StateReconnect')); await observe(app, 'recover-ask'); await click(app, 'Yes');
    const history = []; let state; // 복구 상태의 변화만 남긴다.
    // 복구 전투에 같은 소유자로 들어갈 때까지 상태 변화를 기록하며 최대 600번 확인한다.
    for (let count = 0; count < 600; count += 1) { state = await battleState(app); if (JSON.stringify(history.at(-1)) !== JSON.stringify(state)) history.push(state); if (state.phase === 14 && !state.next && state.loaded && state.battle && state.owner === before.owner) break; await app.page.waitForTimeout(200); }
    report.recoverHistory = history; await observe(app, 'recovered'); assert.equal(state.phase, 14, '복구한 전투'); assert.equal(state.owner, before.owner, '복구한 owner');
    await app.page.waitForTimeout(12000); report.recoverSockets.recovered = ownSockets(app); report.recoverHeld = [await battleState(host), await battleState(app)]; await observe(app, 'recovered-held'); await observe(host, 'host-after-recover');
    assert.ok(report.recoverHeld.every(value => value.phase === 14 && value.loaded), '복구 뒤 12초 유지'); return app;
}

// 방장과 참가자 앱 핸들이다.
let host, peer;
try {
    if (process.env.NETSTORM_META_EXTERNAL_PEER) { host = await hostExternal(process.env.NETSTORM_META_EXTERNAL_PEER); assert.deepEqual(host.errors, []); assert.deepEqual(host.external, []); }
    else if (externalHost) { peer = await joinExternal(externalHost); assert.deepEqual(peer.errors, []); assert.deepEqual(peer.external, []); } else {
    host = await enter('Host', remoteCdp ? 0 : 6799); peer = await enter('Peer', remoteCdp ? 0 : 6999); await host.page.waitForTimeout(3000);
    // 같은 링의 서로 다른 좌석에 앉는다(smoke-meta-two와 같은 좌석 위치).
    const hostRing = await ringCenter(host); report.hostRing = hostRing; assert.ok(hostRing, 'Host 링');
    await host.page.mouse.click(hostRing.x - 80, hostRing.y + 5, { delay: 80 }); await host.page.waitForTimeout(6000); await observe(host, 'host-join');
    // 참가자 화면에서 방장과 같은 링의 위치를 찾는다.
    const peerRing = await ringCenter(peer, hostRing.battle); report.peerRing = peerRing; assert.ok(peerRing, 'Peer 화면의 같은 링');
    await peer.page.mouse.click(peerRing.x + 80, peerRing.y + 5, { delay: 80 }); await peer.page.waitForTimeout(8000); await observe(peer, 'peer-join'); await observe(host, 'host-sees-peer');
    // 참가자→방장 게임 포트 접속(연결 9)이 실제로 열렸는지 OS 소켓으로 남긴다(게임 포트 6799·6999 관련 TCP 행).
    report.gameSockets = execFileSync('netstat', ['-ano', '-p', 'TCP'], { encoding: 'utf8', windowsHide: true }).split(/\r?\n/u).filter(line => /:(6799|6999)\s/u.test(line)).map(line => line.trim());
    // 두 앱 모두 자기 행의 준비 단추를 누른다.
    for (const app of [peer, host]) {
        // 자기 PlayerInfo 패널의 준비 단추를 확인한다.
        const panel = await ownPanel(app); report[app.name + 'PanelBefore'] = panel; assert.ok(panel?.ready, app.name + ' 자기 PlayerInfo 준비 단추');
        await app.page.mouse.click(panel.ready.x, panel.ready.y, { delay: 80 }); await app.page.waitForTimeout(3000); await observe(app, 'ready');
        report[app.name + 'PanelReady'] = await ownPanel(app);
    }
    if (process.env.NETSTORM_META_TYPING === '1') { report.typing = {}; // 보내지 않은 글자를 남긴 채 시작한다.
        // 두 앱에서 채팅 입력줄을 열고 보내지 않은 글자를 남긴 채 확인한다.
        for (const app of [peer, host]) { await app.page.bringToFront().catch(() => {}); await app.page.keyboard.press('Enter'); await app.page.waitForTimeout(700); await app.page.keyboard.type('nativepending', { delay: 60 }); await app.page.waitForTimeout(700); report.typing[app.name] = await typed(app); await observe(app, 'typing'); assert.ok(report.typing[app.name].visible && String(report.typing[app.name].text).includes('nativepending'), app.name + ' 시작 전 입력'); }
    }
    await host.page.waitForTimeout(3000);
    // 방장(먼저 앉은 Host)이 Start를 누른다. 모든 참가자가 준비돼야 단추가 보인다.
    const start = await ownPanel(host); report.hostStart = start; await host.page.screenshot({ path: path.join(output, 'Host-before-start.png') });
    assert.ok(start?.start?.visible, 'Host Start 단추 표시');
    await host.page.mouse.click(start.start.x, start.start.y, { delay: 80 });
    // 두 앱이 같은 전투에 들어갈 때까지 기다린다.
    const deadline = Date.now() + 180000; let states;
    // 두 앱이 모두 전투에 들어갈 때까지 1초 간격으로 최대 180초 확인한다.
    while (Date.now() < deadline) { states = [await battleState(host), await battleState(peer)]; if (states.every(value => value.phase === 14 && value.loaded && value.battle)) break; await host.page.waitForTimeout(1000); }
    report.battle = states; await observe(host, 'battle'); await observe(peer, 'battle');
    assert.ok(states.every(value => value.phase === 14 && value.loaded && value.battle), '두 앱 전투 진입');
    assert.notEqual(states[0].owner, states[1].owner, '서로 다른 전투 owner');
    // 전투 진입 뒤 입력줄이 닫히고 글자가 비었는지 확인한다.
    if (report.typing) { await host.page.waitForTimeout(5000); report.typingAfter = { Host: await typed(host), Peer: await typed(peer) }; await observe(host, 'typing-after'); await observe(peer, 'typing-after'); for (const row of Object.values(report.typingAfter)) assert.ok(!row.visible && !row.text, '전투의 입력줄 닫힘·비움'); }
    if (process.env.NETSTORM_META_RECOVER === '1') { await host.page.waitForTimeout(12000); peer = await recover(peer); }
    if (process.env.NETSTORM_META_RETURN === '1') {
        await host.page.waitForTimeout(12000); report.held = [await battleSummary(host), await battleSummary(peer)]; await observe(host, 'held'); await observe(peer, 'held');
        await leave(peer); await host.page.waitForTimeout(3000); await leave(host);
        // 두 앱이 메타로 다시 들어오고 참가자 목록을 확인한다.
        await rejoin(host); const again = await rejoin(peer); await host.page.waitForTimeout(3000); await observe(host, 'meta-both');
        assert.deepEqual(again.participants.map(item => item.name).sort(), ['Host', 'Peer'], '두 앱이 같은 메타로 복귀');
    }
    assert.deepEqual(report.apps.flatMap(app => app.errors), []); assert.deepEqual(report.apps.flatMap(app => app.external), []);
    }
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // 남은 앱과 브라우저 창을 닫고 종료 코드를 남긴다. 강제 종료한 앱은 건너뛴다.
    for (const app of report.apps) { if (app.killed) { app.exitCode = 'killed'; continue; } if (app.electron) { const process = app.electron.process(); try { await app.electron.close(); } catch (error) { app.closeError = String(error); } app.exitCode = process.exitCode; } if (app.browser) { try { await app.page.evaluate(() => window.close()); await new Promise(resolve => setTimeout(resolve, 3000)); } catch (error) { app.closeError = String(error); } await app.browser.close().catch(() => {}); } delete app.browser; delete app.electron; delete app.page; }
    if (report.recoverSockets) { await new Promise(resolve => setTimeout(resolve, 3000)); report.recoverSockets.afterExit = execFileSync('netstat', ['-ano'], { encoding: 'utf8', windowsHide: true }).split(/\r?\n/u).filter(line => /:(6799|1898\d)\s/u.test(line)).map(line => line.trim().replace(/\s+/gu, ' ')); } // 종료 뒤 남은 게임·서버 포트다.
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ failure: report.failure?.split('\n')[0] ?? null, battle: report.battle, hostStart: report.hostStart, exits: report.apps.map(app => app.exitCode) }));
}
