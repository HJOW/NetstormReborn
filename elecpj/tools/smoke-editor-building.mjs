// 기존 편집 맵의 사제로 신전을 완공하고 저장·재열기를 검사한다. 유닛·다리는 배치하지 않는다.
// 사용: node elecpj/tools/smoke-editor-building.mjs <기존 격리 맵.fort> <새 결과 폴더>.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 주어진 맵을 새 사용자 폴더에 복사하고 원본과 다른 게임 파일은 바꾸지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2] || !process.argv[3]) throw new Error('기존 맵과 새 결과 폴더가 필요합니다.');
// 기존 맵, 결과 폴더, 사용자 데이터 폴더 경로다.
const source = path.resolve(process.argv[2]), output = path.resolve(process.argv[3]), user = path.join(output, 'UserData');
if (!fs.existsSync(source) || fs.existsSync(output)) throw new Error('기존 맵 또는 새 결과 폴더가 올바르지 않습니다.');
fs.mkdirSync(path.join(user, 'CustomMaps', 'd'), { recursive: true });
fs.copyFileSync(source, path.join(user, 'CustomMaps', 'd', 'EditorBuilding.fort'), fs.constants.COPYFILE_EXCL);
// 맵과 짝인 english 파일이 있으면 함께 복사한다.
const language = source.replace(/\.fort$/iu, '.english'); if (fs.existsSync(language)) fs.copyFileSync(language, path.join(user, 'CustomMaps', 'd', 'EditorBuilding.english'), fs.constants.COPYFILE_EXCL);
// 오류, 외부 접속, 단계 기록을 모으는 보고서와 앱·페이지 참조다.
const report = { errors: [], external: [], stages: [] }; let application, page;

// 현재 게임의 실제 버튼 위치를 포인터로 누른다.
async function clickLabel(label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('버튼 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 원래 게임 메뉴의 행 좌표를 읽어 누르고 자식 메뉴를 기다린다.
async function clickMenuRow(token, row) {
    assert.ok(row >= 0, '게임 메뉴 행');
    const point = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (row + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, row });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction(child => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}
try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'EditorBuilding' }));
    await page.waitForFunction(() => { const app = window.netstorm; return app._campaignDisplayActive() && app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; });
    // 불러온 편집 맵에서 1번 소유자의 사제를 찾는다.
    const priest = await page.evaluate(() => { const app = window.netstorm, types = app._gameAssets.types(); return app._campaignWorld.session().world().objects().find(({ object }) => object.owner === 1 && types[object.type - 70]?.assetName === 'priest') ?? null; });
    assert.ok(priest, '기존 맵의 아군 사제');
    // 현재 사제 위치를 카메라에 담으며 객체를 생성하거나 옮기지 않는다.
    await page.evaluate(sid => { const app = window.netstorm, session = app._campaignWorld.session(), raw = session.core().pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); app._clientGameplay.camera().requestCenter(view.getFloat32(14, true), view.getFloat32(18, true), app._layout.logicalWidth, app._layout.logicalHeight, app._clientGameplay.mapRevision()); session.commitRequestedCamera(app._layout.logicalWidth, app._layout.logicalHeight); app._campaignWorld.cameraApplied(); }, priest.sid);
    await page.waitForTimeout(1500);
    // 사제를 누르면 그 사제가 선택되는 가장 안쪽 화면 좌표를 찾는다.
    const point = await page.evaluate(sid => { const app = window.netstorm, world = app._campaignWorld, bounds = world.mapView(), rect = app.canvas.getBoundingClientRect(); let best = null, margin = -1;
        // 현재 지도에서 원래 Pick이 같은 사제를 반환하는 안전한 화면점만 찾는다.
        for (let y = bounds.top; y < bounds.bottom; y += 4) for (let x = bounds.left; x < bounds.right; x += 4) { const distance = Math.min(x - bounds.left, bounds.right - x, y - bounds.top, bounds.bottom - y); if (distance > margin && world.pick(x, y, 0) === sid) { margin = distance; best = { x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; } }
        return best;
    }, priest.sid);
    assert.ok(point, '사제 화면점'); report.priest = { sid: priest.sid, point, object: priest.object };
    await page.screenshot({ path: path.join(output, 'before-click.png') }); await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
    await page.waitForFunction(() => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some(token => token && root.node(token)?.command === 26 && !(root.node(token).flags & 0x10000)); }, null, { timeout: 10000 });
    report.stages.push(await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
        // 현재 사제 팝업의 표시 글자와 명령만 읽는다.
        for (let token = root.root().child; token; token = root.node(token).next) { const node = root.node(token); if (node.command !== 26 || (node.flags & 0x10000)) continue; return { token, object: node.object, items: node.items.slice(0, node.itemCount).map(item => { let styled = ''; for (let head = item.styled; head;) { const fragment = fragments.get(head); styled += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; } return { command: item.command, flags: item.flags, childId: item.childId, label: String.fromCharCode(...item.label).split('\0')[0], styled }; }) }; }
        return null;
    }));
    await page.screenshot({ path: path.join(output, 'priest-menu.png') }); assert.equal(report.stages[0]?.object, priest.sid);
    // 실제 메뉴의 Construct 행만 눌러 건물 목록을 연다.
    const row = report.stages[0].items.findIndex(item => item.styled === 'Construct'); assert.ok(row >= 0);
    const menuPoint = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + 20) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[row] + node.heights[row] / 2) * rect.height / app._layout.logicalHeight }; }, { token: report.stages[0].token, row });
    assert.ok(menuPoint.child); await page.mouse.move(menuPoint.x, menuPoint.y); await page.mouse.click(menuPoint.x, menuPoint.y, { delay: 60 });
    await page.waitForFunction(token => { const node = window.netstorm._clientGump.node(token); return node && (node.flags & 1) && !node.expanding; }, menuPoint.child);
    // 열린 건설 메뉴의 항목 글자와 상태를 보고서에 남긴다.
    report.stages.push(await page.evaluate(token => { const app = window.netstorm, root = app._clientGump, node = root.node(token), fragments = app._clientChatWindows.uiOwner.text.styleState().fragments; return { token, object: node.object, items: node.items.slice(0, node.itemCount).map(item => { let styled = ''; for (let head = item.styled; head;) { const fragment = fragments.get(head); styled += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; } return { command: item.command, flags: item.flags, childId: item.childId, styled }; }) }; }, menuPoint.child));
    await page.screenshot({ path: path.join(output, 'construct-menu.png') });
    // 건물 범주의 Temple 하위 메뉴만 열며 아직 건설 위치를 선택하지 않는다.
    const templeRow = report.stages[1].items.findIndex(item => item.styled === 'Temple'); assert.ok(templeRow >= 0);
    const templePoint = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + 20) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[row] + node.heights[row] / 2) * rect.height / app._layout.logicalHeight }; }, { token: menuPoint.child, row: templeRow });
    assert.ok(templePoint.child); await page.mouse.move(templePoint.x, templePoint.y); await page.mouse.click(templePoint.x, templePoint.y, { delay: 60 });
    await page.waitForFunction(token => { const node = window.netstorm._clientGump.node(token); return node && (node.flags & 1) && !node.expanding; }, templePoint.child);
    // 열린 건설 메뉴의 항목 글자와 상태를 보고서에 남긴다.
    report.stages.push(await page.evaluate(token => { const app = window.netstorm, root = app._clientGump, node = root.node(token), fragments = app._clientChatWindows.uiOwner.text.styleState().fragments; return { token, object: node.object, items: node.items.slice(0, node.itemCount).map(item => { let styled = ''; for (let head = item.styled; head;) { const fragment = fragments.get(head); styled += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; } return { command: item.command, flags: item.flags, childId: item.childId, styled }; }) }; }, templePoint.child));
    await page.screenshot({ path: path.join(output, 'temple-menu.png') });
    // 유닛이나 다리가 아닌 Wind Temple 건물 명령만 선택한다.
    const windRow = report.stages[2].items.findIndex(item => item.styled.trim() === 'Build Wind Temple for 5000'); assert.ok(windRow >= 0);
    const windPoint = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + 20) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[row] + node.heights[row] / 2) * rect.height / app._layout.logicalHeight }; }, { token: templePoint.child, row: windRow });
    await page.mouse.click(windPoint.x, windPoint.y, { delay: 60 });
    await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview !== 0, null, { timeout: 10000 });
    report.preview = await page.evaluate(() => { const app = window.netstorm, session = app._campaignWorld.session(), drop = session.cursorDropSettings(); return { preview: drop.preview, type: drop.type, asset: app._gameAssets.types()[drop.type - 70]?.assetName, legal: drop.legal, lockDepth: drop.lockDepth }; });
    await page.screenshot({ path: path.join(output, 'temple-preview.png') });
    assert.equal(report.preview.asset, 'windVortex', 'Wind Temple 건물 미리보기 종류');
    // 건물을 놓을 수 있는 화면 위치를 담을 변수다.
    let destination = null;
    // 원래 포인터 판정이 허용한 섬 위 위치만 찾고 다른 종류는 배치하지 않는다.
    for (const [x, y] of [[540, 450], [480, 450], [600, 500], [500, 520], [620, 430], [420, 400], [700, 500], [400, 520], [540, 580], [760, 450]]) {
        // 커서를 옮기기 전의 게임 프레임 번호다.
        const frame = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.mouse.move(x, y);
        await page.waitForFunction(first => window.netstorm._gameClock.time().number >= first + 3, frame);
        // 현재 커서 위치의 배치 판정 결과를 읽는다.
        const drop = await page.evaluate(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return { x: d.x, y: d.y, type: d.type, legal: d.legal, gump: d.legalGump }; });
        if (drop.legal && !drop.gump && drop.type === report.preview.type) { destination = { x, y, drop }; break; }
    }
    assert.ok(destination, 'Wind Temple의 실제 합법 위치'); report.destination = destination;
    await page.mouse.click(destination.x, destination.y, { delay: 60 });
    // 미리보기 객체를 완성된 건물로 오인하지 않고 실제 놓기 완료를 기다린다.
    try { await page.waitForFunction(() => { const drop = window.netstorm._campaignWorld.session().cursorDropSettings(); return drop.lockDepth > 0 && drop.preview === 0; }, null, { timeout: 20000 }); }
    catch (error) { report.dropFailure = await page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), d = session.cursorDropSettings(); return { type: d.type, preview: d.preview, lockDepth: d.lockDepth, legal: d.legal, gump: d.legalGump, costFlags: d.costFlags, money: session.sp(1) }; }); throw error; }
    await page.waitForFunction(() => window.netstorm._campaignWorld.session().world().objects().some(({ object }) => object.type === 123 && object.owner === 1), null, { timeout: 20000 });
    // 사제가 실제 건설을 마쳐 임시 건설 표식이 사라질 때까지 자연 프레임을 기다린다.
    await page.waitForFunction(() => { const session = window.netstorm._campaignWorld.session(), core = session.core(); return session.world().objects().some(({ sid, object }) => object.type === 123 && object.owner === 1 && !(core.pool.physical(sid)[40] & 9)); }, null, { timeout: 120000 });
    report.building = await page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), core = session.core(); return session.world().objects().filter(({ object }) => object.type === 123 && object.owner === 1).map(({ sid, object }) => { const raw = core.pool.physical(sid); return { sid, object, state: raw[11], flags: raw[40], money: session.sp(1) }; }); });
    await page.screenshot({ path: path.join(output, 'temple-built.png') });
    // 실제 편집 메뉴의 Save as로 건물을 새 맵에 저장한다.
    await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    // 열린 게임 메뉴의 토큰과 줄 라벨을 읽는다.
    let bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
    // Edit 하위 메뉴를 열고 줄 라벨을 읽는다.
    const edit = await clickMenuRow(bar.token, bar.rows.indexOf('Edit')), editRows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
    await clickMenuRow(edit, editRows.indexOf('Save as...')); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('EditorBuilt', { delay: 30 }); await page.keyboard.press('Enter');
    await page.waitForFunction(() => window.netstorm._clientFort.current().toLowerCase() === 'editorbuilt');
    // 새 이름으로 저장한 맵 파일 경로이며 존재를 확인한다.
    const saved = path.join(user, 'CustomMaps', 'd', 'EditorBuilt.nsmap'); assert.ok(fs.existsSync(saved), '새 맵 저장 파일');
    // 실제 Game → Main Menu 확인창을 거쳐 편집 World를 반납한다.
    await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
    // Game 하위 메뉴를 열어 줄 라벨을 읽는다.
    const game = await clickMenuRow(bar.token, bar.rows.indexOf('Game')), gameRows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), game);
    await clickMenuRow(game, gameRows.indexOf('Main Menu')); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.controlPoint('No'))); await clickLabel('No');
    await page.waitForFunction(() => !window.netstorm._campaignWorld && !window.netstorm._clientGameplay.world.editor);
    // 편집 목록을 실제로 넘겨 저장한 맵의 행을 선택한다.
    await clickLabel('Edit'); await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some(item => item.command?.name?.toLowerCase() === 'readfort'));
    // 편집 목록에서 찾은 저장 맵 행의 화면 좌표다.
    let selected = null;
    // 저장한 맵이 보일 때까지 편집 목록의 다음 쪽을 넘긴다.
    for (let index = 0; index < 30; index++) {
        // 현재 쪽에서 저장한 맵의 행 좌표와 다음 쪽 단추 라벨을 찾는다.
        const current = await page.evaluate(() => { const app = window.netstorm, menu = app._mainMenu.dialog.menu, items = menu.items, text = item => item?.fragments.map(fragment => String.fromCharCode(...fragment.bytes)).join(''); const target = items.find(item => item.command?.name?.toLowerCase() === 'readfort' && item.command.argument.toLowerCase() === 'editorbuilt'); let point = null; if (target) { menu.controlPoint(text(target)); const column = menu.columns.find(column => column.items.includes(target)), row = column.items.indexOf(target), bounds = column.bounds(), rect = app.canvas.getBoundingClientRect(); point = { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (column.y + (column.offsets[row] + column.heights[row] * 0.5) * column.scale) * rect.height / app._layout.logicalHeight }; } return { point, next: text(items.find(item => item.command?.name?.toLowerCase() === 'scrollmaplist' && Number(item.command.argument) > 0)) }; });
        if (current.point) { selected = current.point; break; } if (!current.next) break; await clickLabel(current.next);
    }
    assert.ok(selected, '저장한 맵 목록 행'); await page.mouse.click(selected.x, selected.y, { delay: 60 });
    await page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientFort.current().toLowerCase() === 'editorbuilt' && app._clientLocal.state().phase[0] === 4; });
    report.reopened = await page.evaluate(() => window.netstorm._campaignWorld.session().world().objects().filter(({ object }) => object.type === 123 && object.owner === 1));
    // 저장 전 신전 객체이며 다시 연 맵의 좌표와 비교한다.
    const original = report.building[0].object; assert.ok(report.reopened.some(({ object }) => object.x === original.x && object.y === original.y), '신전 저장 후 재열기');
    await page.screenshot({ path: path.join(output, 'temple-reopened.png') });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ output, stages: report.stages, failure: report.failure }, null, 2)); }
