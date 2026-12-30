// 방장이 참가자 이름을 오른쪽 클릭해 추방 확인에서 Yes를 고르면 그 참가자가 전투에서 빠지는지 관찰한다(EL-9-25, 2026-12-18 E2784).
// 사용: node elecpj/tools/smoke-meta-kick.mjs <새 결과 폴더>.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 두 앱은 서로 다른 사용자 폴더와 Chromium 프로필, 같은 서버 존재 자료를 쓴다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-two-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 앱과 단계 기록을 담는 보고서다.
const report = { apps: [], stages: [] };

// 메인 메뉴/창 단추의 실제 화면 위치를 마우스로 누른다.
async function click(app, label) {
    await app.page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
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
// 새 앱을 띄워 멀티 Fort까지 진행한 뒤 next19로 메타에 들어가 환영 창을 닫는다.
async function enter(name, gamePort) {
    const user = path.join(output, name, 'UserData'), app = { name, errors: [], external: [] }; report.apps.push(app);
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: 1 } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, 'RootPresence') }; delete env.NODE_OPTIONS;
    app.electron = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 });
    const page = app.page = await app.electron.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => app.errors.push(error.stack ?? error.message)); page.on('console', message => { (app.log ??= []).push(message.type() + ': ' + message.text().slice(0, 300)); if (message.type() === 'error') app.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) app.external.push(request.url()); });
    await enterMainMenu(page);
    // 같은 PC의 두 Client는 서로 다른 게임 포트를 듣는다.
    await page.evaluate(({ fort, port }) => { const game = window.netstorm; game._gameData.set('lastMultiplayerFort', fort); game._gameData.set('passedDiags', '1'); game._gameData.setInt('gameServerPort', port); game.platform.extensions.invoke('client.optionsInterpreted', () => null, game); }, { fort: 'Meta' + name, port: gamePort });
    await click(app, 'Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type(name, { delay: 45 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true);
    await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x44 / 4] = 0xffffffff; });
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

// 방장과 참가자 앱 핸들이다.
let host, peer;
try {
    host = await enter('Host', 6799); await observe(host, 'entered');
    peer = await enter('Peer', 6999); await observe(peer, 'entered');
    await host.page.waitForTimeout(3000); await observe(host, 'two');
    // 참가자 이동: Peer가 빈 바다로 항해한다.
    await peer.page.mouse.click(650, 450, { delay: 80 }); await peer.page.waitForTimeout(4000); await observe(peer, 'sail'); await observe(host, 'peer-sail');
    // 같은 링의 서로 다른 좌석에 참가한다.
    const hostRing = await ringCenter(host); report.hostRing = hostRing; assert.ok(hostRing, 'Host 링');
    await host.page.mouse.click(hostRing.x - 80, hostRing.y + 5, { delay: 80 }); await host.page.waitForTimeout(6000); await observe(host, 'host-join'); await observe(peer, 'peer-sees-host');
    // 참가자 화면에서 방장과 같은 전투의 링 위치를 찾는다.
    const peerRing = await ringCenter(peer, hostRing.battle); report.peerRing = peerRing; assert.ok(peerRing, 'Peer 화면의 같은 전투 링');
    await peer.page.mouse.click(peerRing.x + 80, peerRing.y + 5, { delay: 80 }); await peer.page.waitForTimeout(8000); await observe(peer, 'peer-join'); await observe(host, 'host-sees-peer');
    // 방장이 참가자 이름을 오른쪽 클릭해 추방 확인(Yes/No)에서 Yes를 고른다.
    const row = app => app.page.evaluate(() => { const game = window.netstorm, root = game._clientGump, rect = game.canvas.getBoundingClientRect(); for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (!(node?.items && (node.flags & 1) && node.offsets)) continue; const bounds = root.collection().bounds(token); return { count: node.itemCount, x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / game._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[0] + node.heights[0] / 2) * rect.height / game._layout.logicalHeight }; } return null; });
    await host.page.mouse.click(78, 86, { button: 'right', delay: 120 }); await host.page.waitForTimeout(1500); await host.page.screenshot({ path: path.join(output, 'Host-kick-question.png') });
    // 열린 메뉴에서 추방 확인 Yes 행 위치를 구해 확인한다.
    const yes = await row(host); report.kickMenu = yes; assert.ok(yes, '추방 확인');
    await host.page.mouse.click(yes.x, yes.y, { delay: 80 }); await host.page.waitForTimeout(5000); await observe(host, 'kicked'); await observe(peer, 'peer-kicked');
    assert.deepEqual(report.stages.find(row => row.app === 'Host' && row.name === 'kicked').participants.map(p => `${p.name}:${p.battle}`), ['Host:7', 'Peer:0']);
    // 추방된 Peer가 같은 링 좌석에 다시 앉으면 서버가 금지 목록으로 거절(25h 상태 1)하고 "You have been kicked off!" 객체 안내가 떠야 한다(EL-9-27, 2026-12-23 E2971).
    await peer.page.evaluate(() => { const ui = window.netstorm._campaignProduction.ui, original = ui.showObjectHint.bind(ui); window.__hints = []; ui.showObjectHint = (...args) => { window.__hints.push(args.map(value => typeof value === 'object' ? JSON.stringify(value) : String(value))); return original(...args); }; }); // 안내 호출 기록만 더한다.
    // 추방된 참가자가 다시 누를 같은 링의 위치를 찾는다.
    const again = await ringCenter(peer, hostRing.battle); report.rejoinRing = again; assert.ok(again, '재참가할 같은 링');
    await peer.page.mouse.click(again.x + 80, again.y + 5, { delay: 80 }); for (const ms of [700, 1500]) { await peer.page.waitForTimeout(ms === 700 ? 700 : 800); await peer.page.screenshot({ path: path.join(output, `Peer-rejoin-${ms}.png`) }); } await peer.page.waitForTimeout(3500); await observe(peer, 'rejoin'); await observe(host, 'host-after-rejoin'); // 안내는 잠시 뒤 사라지므로 클릭 직후 두 번 찍는다.
    report.rejoinHints = await peer.page.evaluate(() => window.__hints.slice());
    assert.ok(report.rejoinHints.length > 0, '항해 거절 객체 안내'); assert.deepEqual(report.stages.find(row => row.app === 'Host' && row.name === 'host-after-rejoin').participants.map(p => `${p.name}:${p.battle}`), ['Host:7', 'Peer:0']);
    report.done = true;
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // 앱마다 닫아 종료 코드를 남기고 핸들을 지운다.
    for (const app of report.apps) { if (app.electron) { const process = app.electron.process(); try { await app.electron.close(); } catch (error) { app.closeError = String(error); } app.exitCode = process.exitCode; } delete app.electron; delete app.page; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ kickMenu: report.kickMenu, rejoinHints: report.rejoinHints, failure: report.failure ?? null, errors: report.apps.flatMap(app => app.errors.map(error => error.slice(0, 600))).slice(0, 6), stages: report.stages.map(row => `${row.app}:${row.name}:${row.phase}:${row.participants.map(p => `${p.name}(${p.battle}/${p.seat})`).join(',')}:${row.dialog}`) }, null, 2));
}
