// 두 실제 창이 같은 내장 서버의 메타에 들어가 참가자 표시·항해·같은 링 전투 참가·이탈을 관찰한다(3차 LAN 메타, 2026-12-18 E2774).
// 사용: node elecpj/tools/smoke-meta-two.mjs <새 결과 폴더>. 사용자 자료와 서버 존재 자료는 결과 폴더 아래로 격리한다.
// 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙(예외 호스트는 자율)을 따른다. 전투 시작·공격·포획 조작은 하지 않는다.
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

// 화면에 보이는 영역 표지(zoneGlyph) 객체의 중심을 실제 Pick으로 구한다. 없으면 null이다.
async function zoneGlyph(app) {
    return app.page.evaluate(() => {
        const game = window.netstorm, cs = game.platform.extensions.invoke('network.client', () => null, game).client().challengeGlobals(), world = game._campaignWorld, pool = world.session().core().pool, view = world.mapView(), rect = game.canvas.getBoundingClientRect(), scale = rect.width / game._layout.logicalWidth;
        // 화면을 훑어 첫 영역 표지의 화면 좌표를 돌려준다.
        for (let y = view.top; y < view.bottom; y += 6) for (let x = view.left; x < view.right; x += 6) { const sid = world.pick(x, y); if (sid && pool.slot(sid)[10] === cs.zoneGlyphType) return { x: rect.left + x * scale, y: rect.top + y * scale }; }
        return null;
    });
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
    // 방장이 링 메뉴의 둘째 행(Change Description...)을 골라 문구를 바꾸면 두 창의 전투 기록에 반영된다.
    await host.page.mouse.click(hostRing.x, hostRing.y, { button: 'right', delay: 80 }); await host.page.waitForTimeout(1500);
    // 열린 링 메뉴에서 둘째 행(설명 변경)의 화면 좌표를 구한다.
    const row = await host.page.evaluate(() => { const game = window.netstorm, root = game._clientGump, rect = game.canvas.getBoundingClientRect(); for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (!(node?.items && (node.flags & 1) && node.offsets)) continue; const bounds = root.collection().bounds(token), index = node.itemCount === 2 ? 1 : -1; if (index >= 0) return { count: node.itemCount, x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / game._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[index] + node.heights[index] / 2) * rect.height / game._layout.logicalHeight }; } return {}; });
    report.ringMenu = row; assert.ok(row.x, '설명 변경 항목');
    await host.page.mouse.click(row.x, row.y, { delay: 80 }); await host.page.waitForTimeout(1500); await observe(host, 'description-dialog');
    await host.page.keyboard.press('Home'); await host.page.keyboard.down('Shift'); await host.page.keyboard.press('End'); await host.page.keyboard.up('Shift'); await host.page.keyboard.type('Reborn ring', { delay: 45 }); await host.page.keyboard.press('Enter'); await host.page.waitForTimeout(3000); await observe(host, 'description-host'); await observe(peer, 'description-peer');
    // 전투 기록의 설명 문구를 읽는 함수다.
    const describe = app => app.page.evaluate(battle => { const game = window.netstorm, bytes = game.platform.extensions.invoke('network.client', () => null, game).client().challengeGlobals().bytes(), at = battle * 0x124 + 0x101; let end = at; while (end < bytes.length && bytes[end]) end += 1; return String.fromCharCode(...bytes.subarray(at, end)); }, hostRing.battle);
    report.descriptions = [await describe(host), await describe(peer)];
    // 메타 채팅은 상대 화면의 로그에도 나와야 한다. 화면은 사람이 확인한다.
    await host.page.keyboard.type('hello meta', { delay: 45 }); await host.page.keyboard.press('Enter'); await host.page.waitForTimeout(3000); await observe(host, 'chat-host'); await observe(peer, 'chat-peer');
    // 방장이 정보창의 Map Size 행을 눌러 옵션 메뉴를 열고 다른 값을 고르면 두 창의 전투 옵션 바이트가 같이 바뀐다.
    const options = app => app.page.evaluate(battle => Array.from(window.netstorm.platform.extensions.invoke('network.client', () => null, window.netstorm).client().challengeGlobals().battle(battle).subarray(0x59, 0x59 + 87)), hostRing.battle);
    report.optionsBefore = await options(host);
    // 옵션 행의 왼쪽 태그 클릭이 값 선택 메뉴를 연다. 첫 항목을 고르면 두 창의 전투 옵션이 함께 바뀐다.
    await host.page.mouse.click(85, 482, { delay: 120 }); await host.page.waitForTimeout(1500); await host.page.screenshot({ path: path.join(output, 'Host-option-menu.png') });
    // 열린 옵션 값 메뉴의 항목 수와 첫 항목 위치를 구한다.
    const choice = await host.page.evaluate(() => { const game = window.netstorm, root = game._clientGump, rect = game.canvas.getBoundingClientRect(); for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (!(node?.items && (node.flags & 1) && node.offsets)) continue; const bounds = root.collection().bounds(token); return { count: node.itemCount, x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / game._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[0] + node.heights[0] / 2) * rect.height / game._layout.logicalHeight }; } return null; });
    report.optionMenu = choice; assert.ok(choice, '옵션 메뉴');
    await host.page.mouse.click(choice.x, choice.y, { delay: 80 }); await host.page.waitForTimeout(3000); await host.page.screenshot({ path: path.join(output, 'Host-option-after.png') }); await peer.page.screenshot({ path: path.join(output, 'Peer-option-after.png') });
    report.optionsAfter = [await options(host), await options(peer)];
    // 금지 유닛 추가(Click To Add)도 같은 패널 메뉴로 처리한다.
    await host.page.mouse.click(40, 617, { delay: 120 }); await host.page.waitForTimeout(1500); await host.page.screenshot({ path: path.join(output, 'Host-exclude-menu.png') });
    // 금지 유닛 메뉴의 항목 수와 선택 위치를 구한다.
    const exclude = await host.page.evaluate(() => { const game = window.netstorm, root = game._clientGump, rect = game.canvas.getBoundingClientRect(); for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (!(node?.items && (node.flags & 1) && node.offsets)) continue; const bounds = root.collection().bounds(token); return { count: node.itemCount, x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / game._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[0] + node.heights[0] / 2) * rect.height / game._layout.logicalHeight }; } return null; });
    report.excludeMenu = exclude; assert.ok(exclude, '금지 메뉴');
    await host.page.mouse.click(exclude.x, exclude.y, { delay: 80 }); await host.page.waitForTimeout(3000); await host.page.screenshot({ path: path.join(output, 'Host-exclude-after.png') });
    // 첫 분류의 하위 메뉴 첫 유닛(Bombardment)을 고른다.
    await host.page.mouse.click(235, 470, { delay: 80 }); await host.page.waitForTimeout(3000); await host.page.screenshot({ path: path.join(output, 'Host-excluded.png') }); report.optionsExcluded = await options(host);
    // 참가자 화면에서 방장과 같은 전투의 링 위치를 찾는다.
    const peerRing = await ringCenter(peer, hostRing.battle); report.peerRing = peerRing; assert.ok(peerRing, 'Peer 화면의 같은 전투 링');
    await peer.page.mouse.click(peerRing.x + 80, peerRing.y + 5, { delay: 80 }); await peer.page.waitForTimeout(8000); await observe(peer, 'peer-join'); await observe(host, 'host-sees-peer');
    // 상대가 참가한 뒤에는 두 창의 전투 옵션이 같다.
    report.optionsJoined = [await options(host), await options(peer)];
    // 정렬 메뉴(Sort By)에서 첫 항목(바뀐 옵션만 보기)을 골라 패널이 다시 만들어지는지 확인한다.
    await host.page.mouse.click(115, 422, { delay: 120 }); await host.page.waitForTimeout(1500); await host.page.screenshot({ path: path.join(output, 'Host-sort-menu.png') });
    // 정렬 메뉴의 항목 수와 첫 항목 위치를 구한다.
    const sort = await host.page.evaluate(() => { const game = window.netstorm, root = game._clientGump, rect = game.canvas.getBoundingClientRect(); for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (!(node?.items && (node.flags & 1) && node.offsets)) continue; const bounds = root.collection().bounds(token); return { count: node.itemCount, x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / game._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[0] + node.heights[0] / 2) * rect.height / game._layout.logicalHeight }; } return null; });
    report.sortMenu = sort; assert.ok(sort, '정렬 메뉴');
    await host.page.mouse.click(sort.x, sort.y, { delay: 80 }); await host.page.waitForTimeout(3000); await host.page.screenshot({ path: path.join(output, 'Host-sorted.png') });
    // 참가자 목록 이름의 왼쪽 클릭은 그 섬으로 중심 이동, 오른쪽 클릭은 참가자 메뉴이다.
    await host.page.mouse.click(78, 45, { delay: 120 }); await host.page.waitForTimeout(1500); await host.page.screenshot({ path: path.join(output, 'Host-roster-left.png') });
    await host.page.mouse.click(78, 86, { button: 'right', delay: 120 }); await host.page.waitForTimeout(1500); report.rosterMenu = await host.page.evaluate(() => { const root = window.netstorm._clientGump, menus = []; for (const token of root.createState().entries) { if (!token) continue; const node = root.node(token); if (node?.items && (node.flags & 1)) menus.push(node.itemCount); } return menus; }); await host.page.screenshot({ path: path.join(output, 'Host-roster-right.png') }); await host.page.keyboard.press('Escape'); await host.page.waitForTimeout(800);
    // Peer가 빈 바다를 클릭해 전투 이탈 질문을 받고 나간다.
    await peer.page.mouse.click(650, 500, { delay: 80 }); await peer.page.waitForTimeout(3000);
    // 참가자에게 뜬 전투 이탈 질문을 관찰한다.
    const question = await observe(peer, 'leave-question');
    if (question.dialog?.length) { await click(peer, question.dialog[0]); await peer.page.waitForTimeout(5000); }
    await observe(peer, 'left'); await observe(host, 'peer-left');
    // Peer 창을 닫으면 Host의 참가자 목록에서 빠진다.
    const peerProcess = peer.electron.process(); await peer.electron.close(); peer.exitCode = peerProcess.exitCode; peer.electron = null;
    await host.page.waitForTimeout(8000); await observe(host, 'peer-closed');
    // Host도 빈 바다를 눌러 전투를 나가고 영역 표지를 눌러 하강 질문에 답한다.
    await host.page.mouse.click(650, 500, { delay: 80 }); await host.page.waitForTimeout(3000);
    // 방장에게 뜬 이탈 질문을 관찰하고 첫 단추로 답한 뒤 5초 기다린다.
    const hostQuestion = await observe(host, 'host-leave-question'); if (hostQuestion.dialog?.length) { await click(host, hostQuestion.dialog[0]); await host.page.waitForTimeout(5000); }
    await observe(host, 'host-left');
    // 메타 영역 표 51칸을 돌며 사용 중인 영역 정보를 읽는다.
    report.zoneInfo = await host.page.evaluate(() => { const game = window.netstorm, client = game.platform.extensions.invoke('network.client', () => null, game).client(), cs = client.challengeGlobals(), records = client.localStateGlobals().metaZones().records, view = new DataView(records.buffer, records.byteOffset, records.byteLength), zones = []; for (let index = 0; index < 51; index += 1) { const at = index * 144; if (view.getUint32(at, true) || view.getUint32(at + 4, true)) zones.push({ index, id: view.getUint32(at, true), locked: view.getUint32(at + 0x84, true), x: view.getUint32(at + 0x88, true), y: view.getUint32(at + 0x8c, true) }); } const pool = game._campaignWorld.session().core().pool; let glyphs = 0; for (let sid = 1; sid < pool.capacity; sid += 1) if (pool.slot(sid)[10] === cs.zoneGlyphType) glyphs += 1; return { type: cs.zoneGlyphType, glyphs, zones: zones.slice(0, 12) }; });
    // 지도에서 영역 표지의 화면 위치를 찾는다.
    const zone = await zoneGlyph(host); report.zone = zone;
    // 영역 표지가 있으면 눌러 하강 질문에 답하고 결과를 관찰한다.
    if (zone) { await host.page.mouse.click(zone.x, zone.y, { delay: 80 }); await host.page.waitForTimeout(3000); const asked = await observe(host, 'descend-question'); if (asked.dialog?.length) { await click(host, asked.dialog[0]); await host.page.waitForTimeout(15000); } await observe(host, 'descended'); }
    assert.ok(report.rosterMenu.length, '참가자 메뉴'); assert.deepEqual(report.descriptions, ['Reborn ring', 'Reborn ring']);
    assert.notDeepEqual(report.optionsAfter[0], report.optionsBefore); assert.deepEqual(report.optionsJoined[0], report.optionsJoined[1]); assert.notDeepEqual(report.optionsExcluded, report.optionsAfter[0]); assert.deepEqual(report.optionsJoined[0], report.optionsExcluded);
    assert.deepEqual(report.apps.flatMap(app => app.errors), []); assert.deepEqual(report.apps.flatMap(app => app.external), []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // 앱마다 닫아 종료 코드를 남기고 핸들을 지운다.
    for (const app of report.apps) { if (app.electron) { const process = app.electron.process(); try { await app.electron.close(); } catch (error) { app.closeError = String(error); } app.exitCode = process.exitCode; } delete app.electron; delete app.page; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify({ sortMenu: report.sortMenu, rosterMenu: report.rosterMenu, optionMenu: report.optionMenu, excludeMenu: report.excludeMenu, failure: report.failure ?? null, ringMenu: report.ringMenu, descriptions: report.descriptions, rings: [report.hostRing, report.peerRing], exits: report.apps.map(app => app.exitCode), errors: report.apps.flatMap(app => app.errors.map(error => error.slice(0, 300))).slice(0, 6), stages: report.stages.map(row => `${row.app}:${row.name}:${row.phase}:${row.participants.map(p => `${p.name}(${p.battle}/${p.seat})`).join(',')}`) }, null, 2));
}
