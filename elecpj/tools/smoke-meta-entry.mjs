// 실제 창의 멀티 Fort에서 원문 전투 하강이 예약하는 next19를 넣어 메타 진입·표시·반납을 관찰한다(3차 LAN 메타, 2026-12-18 E2769).
// 사용: node elecpj/tools/smoke-meta-entry.mjs <새 결과 폴더>. 사용자 자료는 결과 폴더 아래로 격리한다.
// 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다. 전투·공격·포획 조작은 하지 않는다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 결과와 사용자 저장은 검사가 소유한 새 폴더에만 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'meta-entry-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 오류, 외부 요청, 로그, 단계 기록과 앱 핸들이다.
const report = { errors: [], external: [], logs: [], stages: [] }; let application;

// 메인 메뉴 단추의 실제 화면 위치를 마우스로 누른다.
async function click(page, label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 70 });
}
// 열린 메뉴 Gump의 항목 문자열을 읽기만 한다.
async function menus(page) {
    // 열려 있는 메뉴들의 종류와 항목 글자를 읽어 돌려준다.
    return page.evaluate(() => { const root = window.netstorm._clientGump, rows = []; for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (node?.items && (node.flags & 1)) rows.push({ kind: node.constructor.name, items: node.items.slice(0, node.itemCount).map(item => String(item.text ?? item.label ?? '')) }); } return rows; });
}
// 현재 상태 다섯 블록과 World/메타 표시 여부를 읽기만 한다.
async function observe(page, name) {
    const row = await page.evaluate(() => { const app = window.netstorm, state = app._clientLocal.state(); return { phase: state.phase[0], current: state.current[0], next: state.next[0], world: Boolean(app._campaignWorld), challenge: Boolean(app._surfaceStorage?.ownerMode.challenge), loaded: app._campaignWorld?.session().loaded ?? null }; });
    report.stages.push({ name, ...row }); await page.screenshot({ path: path.join(output, name + '.png') }); return row;
}

try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: 1 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); else if (/State |Netstorm/u.test(message.text())) report.logs.push(message.text().slice(0, 200)); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    // 서버 진단 통과(원문 Options › Game)는 로그인 전에 켜야 방장이 될 수 있다.
    await page.evaluate(() => { const app = window.netstorm; app._gameData.set('lastMultiplayerFort', 'MetaEntry'); app._gameData.set('passedDiags', '1'); app.platform.extensions.invoke('client.optionsInterpreted', () => null, app); });
    await click(page, 'Multiplayer');
    // 기본 이름 모달을 실제 키 입력으로 확정하고 일반 Fort 옵션 창까지 기다린다.
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('MetaUser', { delay: 45 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => !window.netstorm._campaignInputDialogOpen() && window.netstorm._campaignWorld?.session().loaded === true, null, { timeout: 90000 });
    await observe(page, 'fort');
    // 원문 RequestFortDescend의 로컬 LAN 선택(-1) 결과와 같은 next19만 쓴다. 이후 흐름은 제품이 진행한다.
    await page.evaluate(() => { const next = window.netstorm._clientLocal.state().next; next[0] = 19; next[0x44 / 4] = 0xffffffff; });
    await page.waitForFunction(() => window.netstorm._surfaceStorage.ownerMode.challenge && window.netstorm._campaignWorld && window.netstorm._campaignWorld.session().loaded === false, null, { timeout: 90000 });
    await observe(page, 'meta-entered');
    // 로컬 서버 검색·시작·로그인 뒤 33 상태와 환영 창까지 기다린다.
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 33, null, { timeout: 120000 });
    await page.waitForTimeout(3000);
    report.dialogs = await page.evaluate(() => { const app = window.netstorm; return { menu: Boolean(app._mainMenu?.dialog), tell: Boolean(app._tellDialog), buttons: (app._mainMenu?.dialog ?? app._tellDialog)?.buttons?.map(button => button.label) ?? [] }; });
    await page.waitForTimeout(1000); await observe(page, 'meta-welcome');
    // 환영 창을 닫고 메타 화면·참가자를 관찰한다.
    await click(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons[0].label));
    await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); await page.waitForTimeout(3000); await observe(page, 'meta-clear');
    // 메타 참가자 1번의 앞 64바이트와 섬 객체 SID를 읽는 함수다.
    const participant = () => page.evaluate(() => { const cs = window.netstorm.platform.extensions.invoke('network.client', () => null, window.netstorm)?.client().challengeGlobals(); if (!cs?.current) return null; const record = cs.participant(1), view = new DataView(record.buffer, record.byteOffset, record.byteLength); return { bytes: Array.from(record.subarray(0, 0x40)), object: view.getUint32(0xb8, true) }; });
    report.beforeSail = await participant();
    // 빈 바다 왼쪽 클릭은 원문 메타 항해 명령이다.
    await page.mouse.click(560, 520, { delay: 80 }); await page.waitForTimeout(4000); await observe(page, 'meta-sail');
    report.afterSail = await participant();
    // 챌린지 링 오른쪽 클릭 메뉴(길게 누르기와 같은 명령)다.
    const ring = { x: Number(process.env.NETSTORM_META_RING_X ?? 347), y: Number(process.env.NETSTORM_META_RING_Y ?? 150) };
    await page.mouse.click(ring.x, ring.y, { button: 'right', delay: 80 }); await page.waitForTimeout(1500); await observe(page, 'meta-ring-right');
    report.rightMenus = await menus(page);
    await page.keyboard.press('Escape'); await page.waitForTimeout(800);
    // 왼쪽 버튼 길게 누르기(기본 1.5초)는 같은 오른쪽 클릭으로 처리한다.
    await page.mouse.move(ring.x, ring.y); await page.mouse.down(); await page.waitForTimeout(1900); await page.mouse.up(); await page.waitForTimeout(1500); await observe(page, 'meta-ring-long');
    report.longMenus = await menus(page);
    await page.keyboard.press('Escape'); await page.waitForTimeout(800);
    // 빈 바다와 내 섬의 오른쪽 클릭·길게 누르기 메뉴를 같은 위치에서 비교한다(EL-LPRC-2-01의 바다 항해·참가자 섬).
    // 내 섬의 화면 위치는 실제 객체 Pick이 참가자 섬 SID를 돌려주는 점을 찾아 구한다.
    const sea = { x: 760, y: 330 };
    // 내 섬의 화면점을 담을 변수다.
    let island = null;
    // 화면을 훑어 내 참가자 섬 SID가 선택되는 점을 찾는 함수다.
    const findIsland = () => page.evaluate(() => { const app = window.netstorm, cs = app.platform.extensions.invoke('network.client', () => null, app).client().challengeGlobals(), record = cs.participant(app._clientGameplay.player.battleOwner), sid = new DataView(record.buffer, record.byteOffset, record.byteLength).getUint32(0xb8, true), world = app._campaignWorld, view = world.mapView(), hits = []; for (let y = view.top; y < view.bottom; y += 4) for (let x = view.left; x < view.right; x += 4) if (world.pick(x, y) === sid) hits.push([x, y]); if (!hits.length) return null; const rect = app.canvas.getBoundingClientRect(), scale = rect.width / app._layout.logicalWidth, mid = hits[Math.floor(hits.length / 2)]; return { sid, x: rect.left + mid[0] * scale, y: rect.top + mid[1] * scale, hits: hits.length }; });
    // 빈 바다와 내 섬을 차례로 우클릭해 뜨는 메뉴를 기록한다.
    for (const name of ['sea', 'island']) {
        if (name === 'island') { island = await findIsland(); report.island = island; if (!island) continue; }
        // 대상 이름에 따라 바다 좌표 또는 섬 좌표를 고른다.
        const point = name === 'sea' ? sea : island;
        await page.mouse.click(point.x, point.y, { button: 'right', delay: 80 }); await page.waitForTimeout(1500); await observe(page, `meta-${name}-right`); report[`${name}Right`] = await menus(page);
        await page.keyboard.press('Escape'); await page.waitForTimeout(800);
        await page.mouse.move(point.x, point.y); await page.mouse.down(); await page.waitForTimeout(1900); await page.mouse.up(); await page.waitForTimeout(1500); await observe(page, `meta-${name}-long`); report[`${name}Long`] = await menus(page);
        await page.keyboard.press('Escape'); await page.waitForTimeout(800);
    }
    // 메뉴 명령을 실제 행 클릭으로 실행한다: 섬의 Player Info, 바다의 Sail to here, 링의 About, 링 좌클릭 정보창.
    const chooseRow = async (name, point, row = 0) => {
        await page.mouse.click(point.x, point.y, { button: 'right', delay: 80 }); await page.waitForTimeout(1200);
        // 열린 메뉴의 지정 행 화면 좌표를 구한다.
        const target = await page.evaluate(row => { const app = window.netstorm, root = app._clientGump, rect = app.canvas.getBoundingClientRect(); for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (node?.items && (node.flags & 1) && node.offsets) { const bounds = root.collection().bounds(token); return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[row] + node.heights[row] / 2) * rect.height / app._layout.logicalHeight }; } } return null; }, row);
        assert.ok(target, name + ' 메뉴'); await page.mouse.click(target.x, target.y, { delay: 80 }); await page.waitForTimeout(3000); await observe(page, name);
    };
    island = await findIsland(); await chooseRow('meta-player-info', island);
    await page.keyboard.press('Escape'); await page.waitForTimeout(800);
    await chooseRow('meta-ring-about', ring);
    // 도움말 창은 실제 OK 단추로 닫는다.
    await click(page, 'OK'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); await page.waitForTimeout(800);
    await chooseRow('meta-sail-menu-move', { x: 420, y: 420 });
    // 링 가운데는 좌석이 없으므로 왼쪽 좌석 위치를 클릭한다.
    await page.mouse.click(ring.x - 80, ring.y + 5, { delay: 80 }); await page.waitForTimeout(3000); await observe(page, 'meta-ring-left');
    // 링 참가(좌클릭) 뒤 항해가 끝나 전투 좌석이 잡히는지 참가자 기록과 화면으로 관찰한다.
    const membership = () => page.evaluate(() => { const app = window.netstorm, cs = app.platform.extensions.invoke('network.client', () => null, app).client().challengeGlobals(), record = cs.participant(app._clientGameplay.player.battleOwner), view = new DataView(record.buffer, record.byteOffset, record.byteLength); return { battle: view.getUint32(0xa4, true), seat: view.getUint32(0xa8, true), dialog: app._mainMenu.dialog ? app._mainMenu.dialog.buttons.map(button => button.label) : null }; });
    report.membership = [];
    for (let index = 0; index < 4; index += 1) { await page.waitForTimeout(5000); report.membership.push(await membership()); await observe(page, 'meta-join-' + index); }
    // F9 참가자 목록을 관찰한다.
    await page.keyboard.press('F9'); await page.waitForTimeout(1500); await observe(page, 'meta-players'); report.playerMenus = await menus(page);
    await page.keyboard.press('Escape'); await page.waitForTimeout(800); await observe(page, 'meta-end');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // 앱을 닫고 종료 코드를 보고서에 남긴다.
    if (application) { const process = application.process(); await application.close(); report.exitCode = process.exitCode; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ exitCode: report.exitCode, stages: report.stages, errors: report.errors.slice(0, 8), failure: report.failure ?? null }, null, 2));
}
