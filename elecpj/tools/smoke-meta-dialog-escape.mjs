// 메타에서 링에 앉은 뒤 열리는 떠나기 확인 창(QueryLeaveChalBattle)이 지도 영역 가운데에 놓이고, Esc가 게임 메뉴 대신 그 창을 닫는지 실제 창으로 본다.
// 사용: node elecpj/tools/smoke-meta-dialog-escape.mjs <새 결과 폴더>. 사용자 자료와 서버 존재 자료는 결과 폴더 아래로 격리한다.
// cpppj 1579의 메타 안내 수정과 같은 흐름이다: 안내 → Esc → 다시 클릭해 안내 재표시 → Esc → 평상시 Esc로 게임 메뉴 (EL-CP1579-01, 2026-12-26 E3029)
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 앱은 결과 폴더 아래의 새 사용자 폴더와 Chromium 프로필, 서버 존재 자료를 쓴다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-dialog-escape-' + Date.now()));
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
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33); await page.waitForTimeout(3000);
    // 환영 창은 서버 안내가 있을 때만 열리므로 있으면 첫 단추로 닫는다.
    const welcome = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.[0]?.label ?? null); report.welcome = welcome;
    if (welcome) { await click(app, welcome); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); } await page.waitForTimeout(2000);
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

// 안내 창의 논리 화면 사각형과 지도 영역, 게임 메뉴 막대의 열림 여부를 함께 읽는다. 창이 없으면 dialog가 null이다.
const dialogState = app => app.page.evaluate(() => {
    const game = window.netstorm, world = game._campaignWorld, view = world.mapView(), dialog = game._mainMenu.dialog;
    const root = game._clientGump, menuItems = [];
    // 보이는 메뉴 Gump의 항목 글자를 모은다. 게임 메뉴 막대가 열리면 네 제목이 들어 있다.
    for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (node?.items && (node.flags & 1)) menuItems.push(...node.items.slice(0, node.itemCount).map(item => String(item.text ?? item.label ?? ''))); }
    return { phase: game._clientLocal.state().phase[0], view: { left: view.left, top: view.top, right: view.right, bottom: view.bottom }, displayActive: game._campaignDisplayActive(), menuItems,
        dialog: dialog ? { rect: { left: dialog.x, top: dialog.y, width: dialog.width, height: dialog.height }, buttons: dialog.buttons?.map(button => button.label) ?? [] } : null };
});
// 앱 화면을 이름을 붙여 저장하고 같은 시점의 상태를 보고서에 남긴다.
async function record(app, name) { const state = await dialogState(app); report.stages.push({ name, ...state }); await app.page.screenshot({ path: path.join(output, `${name}.png`) }); return state; }

try {
    // 지정 게임 포트로 방장 앱을 메타에 입장시키고 3초 기다린다.
    const host = await enter('Host', 6799); await host.page.waitForTimeout(3000);
    // 입장 직후에는 카메라가 자기 섬으로 옮겨 가므로 같은 링의 위치가 두 번 연속 같을 때까지 다시 읽는다.
    let ring = await ringCenter(host);
    // 카메라가 멈춰 링 위치가 두 번 연속 같아질 때까지 최대 20번 다시 읽는다.
    for (let index = 0; index < 20; index += 1) { await host.page.waitForTimeout(1000); const next = await ringCenter(host); const same = ring && next && ring.battle === next.battle && ring.x === next.x && ring.y === next.y; ring = next; if (same) break; }
    report.ring = ring; assert.ok(ring, '링');
    await host.page.mouse.click(ring.x - 80, ring.y + 5, { delay: 80 });
    // 항해가 끝나 참가자 기록에 전투 번호가 잡힐 때까지 기다린다(앉지 않았으면 떠나기 안내가 열리지 않는다).
    await host.page.waitForFunction(() => { const game = window.netstorm, cs = game.platform.extensions.invoke('network.client', () => null, game).client().challengeGlobals(), record = cs.participant(game._clientGameplay.player.battleOwner); return new DataView(record.buffer, record.byteOffset, record.byteLength).getUint32(0xa4, true) !== 0; }, null, { timeout: 60000 });
    // 좌석에 앉은 뒤 카메라 이동을 기다려 링 위치를 갱신한다.
    await host.page.waitForTimeout(4000); const current = await ringCenter(host, ring.battle); report.seatedRing = current; ring = current ?? ring;
    // 좌석에 앉은 상태를 기록한다.
    const seated = await record(host, '1-seated');
    // 좌석에 앉은 채 지도 빈 곳을 누르면 떠나기 확인 창이 열린다.
    const spot = { x: ring.x + 5, y: ring.y + 130 }; report.spot = spot; // 링 아래의 빈 바다다.
    await host.page.mouse.click(spot.x, spot.y, { delay: 80 }); await host.page.waitForTimeout(1500); const first = await record(host, '2-query');
    await host.page.keyboard.press('Escape', { delay: 80 }); await host.page.waitForTimeout(1500); const closed = await record(host, '3-escape');
    await host.page.mouse.click(spot.x, spot.y, { delay: 80 }); await host.page.waitForTimeout(1500); const again = await record(host, '4-query-again');
    await host.page.keyboard.press('Escape', { delay: 80 }); await host.page.waitForTimeout(1500); const plain = await record(host, '5-escape');
    await host.page.keyboard.press('Escape', { delay: 80 }); await host.page.waitForTimeout(1500); const menu = await record(host, '6-menu');
    assert.ok(first.dialog, '첫 안내 창'); assert.equal(closed.dialog, null, 'Esc로 안내가 닫힘'); assert.ok(again.dialog, '안내 재표시');
    // 창의 가운데가 왼쪽 정보 패널과 아래 채팅 줄을 뺀 지도 영역의 가운데와 같다(정수 배치라 1픽셀까지 허용).
    for (const state of [first, again]) { const { rect } = state.dialog, { view } = state; assert.ok(Math.abs(rect.left + rect.width / 2 - (view.left + view.right) / 2) <= 1 && Math.abs(rect.top + rect.height / 2 - (view.top + view.bottom) / 2) <= 1, '지도 가운데 배치'); }
    assert.deepEqual(plain.menuItems, seated.menuItems, 'Esc로 안내만 닫히고 게임 메뉴는 열리지 않음'); assert.ok(menu.menuItems.length > plain.menuItems.length, '평상시 Esc로 게임 메뉴');
    assert.deepEqual(host.errors, []); assert.deepEqual(host.external, []);
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1;
    try { await report.apps[0]?.page?.screenshot({ path: path.join(output, 'failure.png') }); } catch (shot) { report.shotError = String(shot); }
}
finally {
    // 앱마다 닫으며 종료 코드와 닫기 시간을 남긴다.
    for (const app of report.apps) { if (app.electron) { const process = app.electron.process(), started = Date.now(); try { await app.electron.close(); } catch (error) { app.closeError = String(error); } app.exitCode = process.exitCode; app.closeMs = Date.now() - started; } delete app.electron; delete app.page; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ failure: report.failure?.split('\n')[0] ?? null, exits: report.apps.map(app => app.exitCode), closeMs: report.apps.map(app => app.closeMs) }));
}
