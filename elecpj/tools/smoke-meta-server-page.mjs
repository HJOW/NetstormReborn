// 두 elecpj 실제 창(Host 내장 서버·Peer)의 메타에서 서버 명령 페이지(41h) 표시와 페이지 단추의 $Zsend 왕복을 본다(EL-9-68, 2026-12-23 E2972).
// 첫 페이지는 서버 페이지 단추가 쓰는 것과 같은 대화상자 명령 RequestMenu,Guild를 제품 경로로 실행해 연다(환영 창에는 진입 단추가 없음).
// 이어 길드를 만들고 관리 로그인까지 한다(2026-12-25 E3019).
// 사용: node elecpj/tools/smoke-meta-server-page.mjs <새 결과 폴더>. 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다.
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
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-server-page-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 앱과 단계 기록을 담는 보고서다.
const report = { apps: [], stages: [] };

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
async function enter(name, gamePort) {
    const user = path.join(output, name, 'UserData'), app = { name, errors: [], external: [] }; report.apps.push(app);
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: metaLanguage } }));
    const env = { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, 'RootPresence') }; delete env.NODE_OPTIONS;
    app.electron = await electron.launch({ executablePath: require('electron'), args: [root, '--user-data-dir=' + path.join(output, name, 'Profile')], env, timeout: 60000 });
    const page = app.page = await app.electron.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => app.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') app.errors.push(message.text()); });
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
// 현재 열린 대화상자(서버 페이지)의 단추 이름·명령과 화면 위치, 본문 앞부분을 읽는다.
async function dialog(app) {
    return app.page.evaluate(() => {
        const game = window.netstorm, current = game._mainMenu.dialog; if (!current) return null;
        const rect = game.canvas.getBoundingClientRect(), sx = rect.width / game._layout.logicalWidth, sy = rect.height / game._layout.logicalHeight;
        const buttons = (current.buttons ?? []).map(button => ({ label: button.label, command: button.command, x: rect.left + (button.x + button.width / 2) * sx, y: rect.top + (button.y + button.height / 2) * sy }));
        return { buttons };
    });
}
// 서버로 나가는 87h(Zsend·RequestMenu)를 페이지에서 세기 위해 현재 메타 Client의 두 송신 메서드에 기록만 더한다.
async function watchSends(app) {
    await app.page.evaluate(() => {
        const game = window.netstorm, network = game.platform.extensions.invoke('network.client', () => null, game); window.__sends = [];
        // 네트워크의 $Zsend·메타 메뉴 요청 함수를 감싸 인자를 기록한다.
        for (const name of ['sendHtmlZsend', 'requestMetaMenu']) { const original = network[name].bind(network); network[name] = (...args) => { window.__sends.push({ name, args: args.map(value => value instanceof Uint8Array ? String.fromCharCode(...value.subarray(0, value.indexOf(0) < 0 ? value.length : value.indexOf(0))) : String(value)) }); return original(...args); }; }
    });
}

// 방장과 참가자 앱 핸들이다.
let host, peer;
try {
    host = await enter('Host', 6799); peer = await enter('Peer', 6999); await host.page.waitForTimeout(2000);
    await watchSends(peer);
    // 1) RequestMenu,Guild → 서버 41h [Guild] 페이지가 Peer 화면에 열린다.
    await peer.page.evaluate(() => window.netstorm._runDialogCommand({ name: 'RequestMenu', argument: 'Guild' }));
    await peer.page.waitForFunction(() => (window.netstorm._mainMenu.dialog?.buttons ?? []).some(button => /Recruiting guilds/u.test(button.label)), null, { timeout: 20000 });
    report.guildPage = await dialog(peer); await observe(peer, 'guild-page');
    // 2) 페이지의 Recruiting guilds 단추(Tell,ZSEND(GUILDJOIN,1,6)) → 87h Zsend → 서버 41h [GuildJoin] 응답 페이지.
    const recruiting = report.guildPage.buttons.find(button => /Recruiting guilds/u.test(button.label)); assert.ok(recruiting, 'Recruiting guilds 단추');
    await peer.page.mouse.click(recruiting.x, recruiting.y, { delay: 80 });
    await peer.page.waitForFunction(() => { const buttons = window.netstorm._mainMenu.dialog?.buttons ?? []; return buttons.length > 0 && !buttons.some(button => /Recruiting guilds/u.test(button.label)); }, null, { timeout: 20000 });
    await peer.page.waitForTimeout(1500); report.joinPage = await dialog(peer); await observe(peer, 'join-page');
    report.sends = await peer.page.evaluate(() => window.__sends.slice());
    // 3) 닫기.
    const close = report.joinPage?.buttons.find(button => button.command?.name === 'DoNothing'); if (close) { await peer.page.mouse.click(close.x, close.y, { delay: 80 }); await peer.page.waitForTimeout(1000); }
    report.closed = await dialog(peer);
    // 4) 길드 만들기: 이름·암호를 $Input 모달에 실제 키보드로 넣고 확인 창의 Yes로 GUILDNEW를 보낸다. 이어 관리 로그인도 같은 모달로 한다. (2026-12-25 E3019)
    const press = async label => { const row = (await dialog(peer))?.buttons.find(button => button.label === label); assert.ok(row, label + ' 단추: ' + JSON.stringify(await dialog(peer))); await peer.page.mouse.click(row.x, row.y, { delay: 80 }); };
    // 입력 모달 하나를 기다려 글자를 넣고 Enter로 확정한다.
    const answer = async (name, text) => { await peer.page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()), null, { timeout: 10000 }); await peer.page.waitForTimeout(400); await peer.page.keyboard.type(text, { delay: 60 }); await observe(peer, name); await peer.page.keyboard.press('Enter'); await peer.page.waitForTimeout(1200); };
    // 서버의 [Guild] 페이지를 다시 연다.
    const guildMenu = async () => { await peer.page.evaluate(() => window.netstorm._runDialogCommand({ name: 'RequestMenu', argument: 'Guild' })); await peer.page.waitForFunction(() => (window.netstorm._mainMenu.dialog?.buttons ?? []).some(button => button.label === 'Create guild'), null, { timeout: 20000 }); };
    await guildMenu(); await press('Create guild'); await answer('guild-name', 'Stormers'); await answer('guild-password', 'pw77'); await observe(peer, 'guild-confirm');
    await press('Yes'); await peer.page.waitForTimeout(3000); report.created = await dialog(peer); await observe(peer, 'guild-created');
    if (report.created) await peer.page.evaluate(() => window.netstorm._runDialogCommand({ name: 'DoNothing', argument: '0' })); await peer.page.waitForTimeout(500);
    await guildMenu(); await press('Guild administration'); await answer('admin-name', 'Stormers'); await answer('admin-password', 'pw77'); await peer.page.waitForTimeout(2500);
    report.admin = await dialog(peer); await observe(peer, 'guild-admin'); assert.ok(report.admin?.buttons.some(button => button.label === 'Recruitment'), '관리 로그인 뒤의 관리 페이지: ' + JSON.stringify(report.admin));
    report.guildSends = await peer.page.evaluate(() => window.__sends.slice()); assert.ok(report.guildSends.some(row => row.args.join() === 'GUILDNEW,Stormers,pw77'), 'GUILDNEW 송신');
    assert.deepEqual(report.sends.map(row => row.name), ['requestMetaMenu', 'sendHtmlZsend']); assert.deepEqual(report.sends[1].args, ['GUILDJOIN', '1', '6']);
    assert.ok(report.joinPage?.buttons.some(button => button.command?.name === 'DoNothing'), '응답 페이지(GuildJoin)의 Close 단추');
    assert.deepEqual(report.apps.flatMap(app => app.errors), []); assert.deepEqual(report.apps.flatMap(app => app.external), []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // 앱마다 닫아 종료 코드를 남기고 핸들을 지운다.
    for (const app of report.apps) { if (app.electron) { const process = app.electron.process(); try { await app.electron.close(); } catch (error) { app.closeError = String(error); } app.exitCode = process.exitCode; } delete app.electron; delete app.page; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ failure: report.failure?.split('\n')[0] ?? null, guild: report.guildPage?.buttons.map(button => button.label), join: report.joinPage?.buttons.map(button => button.label), sends: report.sends, exits: report.apps.map(app => app.exitCode) }));
}
