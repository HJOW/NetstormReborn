// 기존 편집 맵의 아이스 타워·받침과 선택적인 실제 삭제를 관찰한다. 새 객체는 배치하지 않는다.
// 사용: node elecpj/tools/smoke-editor-existing-ice.mjs <새 결과 폴더> [맵 이름] [--delete]. NETSTORM_EXPECT_ICE_CLEANUP=1이면 받침을, NETSTORM_ICE_ORDINARY=1이면 일반 표면 보존을, NETSTORM_ICE_SAVE_REOPEN=1이면 저장·재열기를 검증한다.
/* global window */
import assert from 'node:assert/strict';
import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 제품 창과 사용자 자료는 새 폴더에 격리하고 원본 fort는 해시만 확인한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'existing-ice-' + Date.now())), name = process.argv[3] || 'KQ2', deleting = process.argv[4] === '--delete';
if (fs.existsSync(output) || !/^[A-Za-z0-9_]+$/u.test(name) || (process.argv[4] && !deleting)) throw new Error('새 결과 폴더와 단순한 기존 맵 이름이 필요합니다.');
// 결과 폴더와 사용자 폴더, 읽기만 할 원본 fort 경로를 정한다.
fs.mkdirSync(output, { recursive: true }); const user = path.join(output, 'UserData'), original = path.join(root, '..', 'originals', 'd', name + '.fort');
// 원본 fort의 SHA-256을 구해 변경되지 않았는지 확인하는 데 쓴다.
const hash = () => crypto.createHash('sha256').update(fs.readFileSync(original)).digest('hex');
// 원본 해시, 오류, 타워 정보를 담는 보고서와 앱·페이지 참조다.
const report = { name, sourceHashBefore: hash(), errors: [], external: [], towers: [] }; let application, page;

// 현재 게임 메뉴의 실제 행을 누르고 하위 메뉴가 펼쳐질 때까지 기다린다.
async function clickMenuRow(token, row) {
    assert.ok(row >= 0, '게임 메뉴 항목이 없습니다.');
    const point = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = Boolean(node.menuFlags & 0x40000); return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + (bounds.left + (horizontal ? node.itemWidth * (row + 0.5) : 20)) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2)) * rect.height / app._layout.logicalHeight }; }, { token, row });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction(child => { const node = window.netstorm._clientGump.node(child); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}

// 현재 Tell의 실제 단추를 누른다.
async function clickLabel(label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}
try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(90000); page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await page.evaluate(value => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: value }), name);
    await page.waitForFunction(value => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientGameplay.world.editor && app._clientFort.current().toLowerCase() === value.toLowerCase() && app._clientLocal.state().phase[0] === 4; }, name);
    report.towers = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), core = session.core(), rows = [];
        // 저장 지도에서 자연 로딩된 타워와 같은 위치의 현재 표면만 읽는다.
        for (const { sid, object } of session.world().objects()) {
            if (![147, 150].includes(object.type)) continue;
            const raw = core.pool.physical(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), x = view.getFloat32(14, true), y = view.getFloat32(18, true), surface = core.hash.cell(0, Math.trunc(x), Math.trunc(y));
            rows.push({ sid, type: object.type, table: view.getUint32(0, true), owner: object.owner, x, y, surface, surfaceType: surface ? core.pool.physical(surface)[10] : null });
        }
        return rows;
    });
    assert.ok(report.towers.length, '실제 로딩된 아이스 타워가 없습니다.'); await page.screenshot({ path: path.join(output, 'loaded.png') });
    if (deleting) {
        // 환경 변수로 일반 표면 위의 타워를 대상으로 할지 정한다.
        const ordinary = process.env.NETSTORM_ICE_ORDINARY === '1';
        // 조건에 맞는 완성된 아이스 타워를 삭제 대상으로 고른다.
        const target = report.towers.find(row => row.type === 147 && (ordinary ? row.surfaceType !== null && row.surfaceType !== 157 : row.surfaceType === 157)); assert.ok(target, '요청한 기존 표면 위 완성 타워가 없습니다.');
        // 실제 후처리 호출의 인자만 기록하고 원래 메서드를 그대로 실행한다.
        await page.evaluate(() => {
            const app = window.netstorm, ice = app._surfaceStorage.iceTower, previous = ice.postDestroy;
            window.__iceDeletionTrace = []; ice.postDestroy = function (object, flags) { window.__iceDeletionTrace.push({ sid: object, flags }); return previous.call(this, object, flags); };
            const session = app._campaignWorld.session(), world = session.world(), core = session.core(), destroy = world.destroy;
            world.destroy = function (object, flags) { const raw = core.pool.physical(object); window.__iceDeletionTrace.push({ stage: 'world.destroy', sid: object, type: raw[10], flags }); return destroy.call(this, object, flags); };
        });
        // 시작 화면의 가장자리 클릭이 지도 스크롤을 계속 유발하지 않게 포인터를 지도 안쪽에 둔다.
        const center = await page.evaluate(() => { const app = window.netstorm, bounds = app._campaignWorld.mapView(), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight }; });
        await page.mouse.move(center.x, center.y);
        // 원래 방향키 입력으로 기존 타워가 지도 화면 안에 들어올 때까지 카메라를 이동한다.
        report.cameraSamples = [];
        // 대상 타워가 화면 안에 들어올 때까지 방향키로 카메라를 옮긴다.
        for (let step = 0; step < 600; step++) {
            // 카메라 영역과 타워의 지도·화면 좌표를 읽는다.
            const camera = await page.evaluate(sid => { const app = window.netstorm, raw = app._campaignWorld.session().core().pool.physical(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), camera = app._clientGameplay.camera().rendererView().pixels, x = view.getFloat32(14, true), y = view.getFloat32(18, true); return { camera, target: [x, y], projected: [Math.trunc(x * 16 + 0.5) - camera.x, Math.trunc(y * 11 + 0.5) - camera.y], view: app._campaignWorld.mapView(), frame: app._gameClock.time().number }; }, target.sid);
            // 현재 카메라 표본에서 타워의 화면 좌표와 보이는 영역을 꺼낸다.
            report.camera = camera; if (step % 50 === 0) report.cameraSamples.push({ step, ...camera }); const [x, y] = camera.projected, bounds = camera.view;
            // 타워가 가장자리 밖인 방향의 화살표 키를 정하며 안이면 null이다.
            const key = x < bounds.left + 100 ? 'ArrowLeft' : x > bounds.right - 100 ? 'ArrowRight' : y < bounds.top + 120 ? 'ArrowUp' : y > bounds.bottom - 100 ? 'ArrowDown' : null;
            if (!key) break; await page.keyboard.press(key); await page.waitForFunction(first => window.netstorm._gameClock.time().number > first, camera.frame);
        }
        // 타워가 실제로 선택되는 화면 좌표를 페이지에서 찾는다.
        const point = await page.evaluate(sid => {
            const app = window.netstorm, world = app._campaignWorld, bounds = world.mapView(), rect = app.canvas.getBoundingClientRect(), raw = world.session().core().pool.physical(sid), position = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), camera = app._clientGameplay.camera().snapshot().pixels, px = Math.trunc(position.getFloat32(14, true) * 16 + 0.5) - camera.x, py = Math.trunc(position.getFloat32(18, true) * 11 + 0.5) - camera.y; let best = null, margin = -1;
            // 일반 선택과 Ctrl 강제 선택에서 실제 Pick이 타워를 가리키는 화면점만 사용한다.
            for (const force of [0, 1]) {
                // 타워 주변 화면점을 훑어 가장자리에서 가장 먼 선택 가능 점을 고른다.
                for (let y = Math.max(bounds.top, py - 180); y < Math.min(bounds.bottom, py + 100); y += 3) for (let x = Math.max(bounds.left, px - 120); x < Math.min(bounds.right, px + 120); x += 3) {
                    const distance = Math.min(x - bounds.left, bounds.right - x, y - bounds.top, bounds.bottom - y);
                    if (distance > margin && world.pick(x, y, force) === sid) { margin = distance; best = { force, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; }
                }
                if (best) break;
            }
            return best;
        }, target.sid);
        report.point = point; assert.ok(point, '기존 아이스 타워의 화면점'); await page.screenshot({ path: path.join(output, 'before-delete.png') });
        if (point.force) await page.keyboard.down('Control'); await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 }); if (point.force) await page.keyboard.up('Control');
        await page.waitForFunction(sid => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some(token => token && root.node(token)?.command === 26 && root.node(token)?.object === sid && !(root.node(token).flags & 0x10000)); }, target.sid);
        // 타워를 우클릭해 열린 객체 메뉴의 토큰과 항목을 읽는다.
        const popup = await page.evaluate(sid => {
            const app = window.netstorm, root = app._clientGump, fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
            const token = Array.from(root.createState().entries).find(value => value && root.node(value)?.command === 26 && root.node(value)?.object === sid && !(root.node(value).flags & 0x10000));
            // 메뉴 노드의 각 항목 라벨과 명령을 문자열로 모은다.
            const node = root.node(token), items = node.items.slice(0, node.itemCount).map(item => { let label = ''; for (let head = item.styled; head;) { const fragment = fragments.get(head); label += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; } return { label, command: item.command }; });
            return { token, items };
        }, target.sid);
        report.popup = popup; await page.screenshot({ path: path.join(output, 'tower-menu.png') });
        // 타워 메뉴에서 Destroy 줄 번호를 찾는다.
        const row = popup.items.findIndex(item => item.label.trim() === 'Destroy'); assert.ok(row >= 0, '타워의 실제 Destroy 메뉴');
        // Destroy 줄 가운데의 화면 좌표를 계산한다.
        const menuPoint = await page.evaluate(({ token, row }) => { const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + 20) * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + node.offsets[row] + node.heights[row] / 2) * rect.height / app._layout.logicalHeight }; }, { token: popup.token, row });
        await page.mouse.click(menuPoint.x, menuPoint.y, { delay: 60 });
        await page.waitForFunction(sid => !window.netstorm._campaignWorld.session().world().objects().some(value => value.sid === sid), target.sid, { timeout: 20000 });
        report.after = await page.evaluate(({ x, y }) => { const session = window.netstorm._campaignWorld.session(), core = session.core(), surface = core.hash.cell(0, Math.trunc(x), Math.trunc(y)); return { surface, surfaceType: surface ? core.pool.physical(surface)[10] : null, towers: session.world().objects().filter(({ object }) => [147, 150].includes(object.type)).map(({ object }) => ({ type: object.type, x: object.x, y: object.y })), trace: window.__iceDeletionTrace }; }, target);
        if (process.env.NETSTORM_EXPECT_ICE_CLEANUP === '1') {
            assert.notEqual(report.after.surfaceType, 157, '삭제한 타워 아래 NoIsland 잔류');
            assert.ok(report.after.trace.some(entry => entry.sid === target.sid && (entry.flags & 0x08000000)), '타워의 섬 정리 플래그');
            assert.equal(report.after.trace.filter(entry => entry.type === 157 && (entry.flags & 0x08000000)).length, 9, '기존 NoIsland 아홉 조각');
            // 선택하지 않은 기존 타워는 같은 좌표와 TYPE으로 남아야 한다.
            for (const other of report.towers.filter(row => row.sid !== target.sid)) assert.ok(report.after.towers.some(row => row.type === other.type && row.x === other.x && row.y === other.y), '다른 타워 보존');
        }
        if (ordinary) { assert.equal(report.after.surfaceType, target.surfaceType); assert.ok(report.after.trace.some(entry => entry.sid === target.sid && entry.flags === 0)); }
        await page.screenshot({ path: path.join(output, 'after-delete.png') });
        if (process.env.NETSTORM_ICE_SAVE_REOPEN === '1') {
            // 실제 Save as로 사용자 작업본만 만들고 편집 World는 일반 메뉴 경로로 반납한다.
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 열린 게임 메뉴의 토큰과 줄 라벨을 읽는다.
            let bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
            // Edit 하위 메뉴를 열고 줄 라벨을 읽는다.
            const edit = await clickMenuRow(bar.token, bar.rows.indexOf('Edit')), editRows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
            await clickMenuRow(edit, editRows.indexOf('Save as...')); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
            await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('IceCleanupCheck', { delay: 25 }); await page.keyboard.press('Enter');
            await page.waitForFunction(() => window.netstorm._clientFort.current().toLowerCase() === 'icecleanupcheck');
            assert.ok(fs.existsSync(path.join(user, 'CustomMaps', 'd', 'IceCleanupCheck.nsmap')), '저장된 격리 맵');
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
            // Game 하위 메뉴를 열어 줄 라벨을 읽는다.
            const game = await clickMenuRow(bar.token, bar.rows.indexOf('Game')), gameRows = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), game);
            await clickMenuRow(game, gameRows.indexOf('Main Menu')); await clickLabel('No'); await page.waitForFunction(() => !window.netstorm._campaignWorld && !window.netstorm._clientGameplay.world.editor);
            // 같은 실제 ReadFort 명령으로 새 작업본을 다시 열어 좌표의 객체·표면을 확인한다.
            await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'IceCleanupCheck' }));
            await page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientFort.current().toLowerCase() === 'icecleanupcheck' && app._clientLocal.state().phase[0] === 4; });
            report.reopened = await page.evaluate(({ x, y }) => { const session = window.netstorm._campaignWorld.session(), core = session.core(), surface = core.hash.cell(0, Math.trunc(x), Math.trunc(y)), towers = session.world().objects().filter(({ object }) => [147, 150].includes(object.type)).map(({ object }) => ({ type: object.type, x: object.x, y: object.y })); return { surface, surfaceType: surface ? core.pool.physical(surface)[10] : null, tower: towers.some(object => object.type === 147 && object.x === x && object.y === y), towers }; }, target);
            assert.equal(report.reopened.tower, false); assert.notEqual(report.reopened.surfaceType, 157); await page.screenshot({ path: path.join(output, 'reopened.png') });
            // 저장·재열기 뒤에도 선택하지 않은 기존 타워의 실제 좌표를 보존한다.
            for (const other of report.towers.filter(row => row.sid !== target.sid)) assert.ok(report.reopened.towers.some(row => row.type === other.type && row.x === other.x && row.y === other.y), '재열기 뒤 다른 타워 보존');
        }
    }
    report.sourceHashAfter = hash(); assert.equal(report.sourceHashAfter, report.sourceHashBefore); assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ name, towers: report.towers, after: report.after && { surfaceType: report.after.surfaceType, deletedPieces: report.after.trace.length }, reopened: report.reopened, failure: report.failure }, null, 2)); }
