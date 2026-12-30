// 실제 Electron 창의 Save as·재열기·Game ▸ Main Menu의 Cancel/No/Yes 복귀를 검사한다. 실행 전 AGENTS.md의 창 실행 규칙을 적용한다.
// 사용: node elecpj/tools/smoke-editor-menus.mjs [결과 폴더]. 사용자 파일은 해당 폴더의 별도 UserData에만 쓴다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { savedStateImage, putSavedDword } from '../tests/saved-state-read-support.mjs';
import { TYPE_LOAD_ORDER } from '../../webpj/www/assets/type-table.js';
import { projectCameraCoordinates } from '../../webpj/www/render/camera-view.js';

// 기존 개발 설치의 Electron/Playwright와 실제 제품 진입점을 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'editor-menus-' + Date.now())), dataRoot = path.join(output, 'UserData');
const report = { errors: [], consoleErrors: [], requests: [], stages: [], output }; // 실제 페이지 오류/요청과 두 번의 설치 결과만 기록한다.
let application, page; // 마지막 반납과 실패 화면에 같은 실제 창을 사용한다.
fs.mkdirSync(output, { recursive: true });
// 원본 복사본에서 만든 명시 맵은 별도 사용자 경로에만 복사한다.
if (process.argv[3] === '--production-grid-existing') {
    // 비교에 쓸 맵 경로와 허용되는 extracted 폴더 경로다.
    const source = path.resolve(process.argv[4] || ''), allowed = path.resolve(root, '../extracted') + path.sep;
    if (!source.startsWith(allowed) || path.basename(source).toLowerCase() !== 'grid.fort') throw new Error('비교 맵은 extracted의 grid.fort만 허용한다');
    // 맵을 격리된 사용자 CustomMaps 폴더로 복사한다.
    const directory = path.join(dataRoot, 'CustomMaps', 'd'); fs.mkdirSync(directory, { recursive: true }); fs.copyFileSync(source, path.join(directory, 'grid.fort'));
}
// 교차 검사는 직전 실제 cpppj 실행의 입력/저장본을 독립 사용자 경로로 복사한다. 원본과 CPP 결과는 덮어쓰지 않는다.
const crossReport = process.argv[3] === '--cross' ? JSON.parse(fs.readFileSync(path.resolve(process.argv[4]), 'utf8')) : null;
if (crossReport) {
    // 교차 검사에서 상대 구현의 저장 파일을 넣어 둘 커스텀 맵 D 폴더 경로다.
    const directory = path.join(dataRoot, 'CustomMaps', 'd'); fs.mkdirSync(directory, { recursive: true });
    // 양방향의 실제 저장 파일과 같은 시나리오를 각기 다른 이름으로 그대로 전달한다.
    for (const [name, source] of [['ElectronCross', crossReport.source], ['CppCross', crossReport.saved]]) {
        fs.copyFileSync(source, path.join(directory, name + '.fort')); fs.copyFileSync(source.replace(/\.fort$/iu, '.english'), path.join(directory, name + '.english'));
    }
}

// 실제 UI 배치가 제공한 버튼 좌표를 기다려 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction((label) => Boolean(window.netstorm?._mainMenu.controlPoint(label)), label, { timeout: 15000 });
    const point = await page.evaluate((label) => { const app = window.netstorm, p = app._mainMenu.controlPoint(label), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 같은 실제 가로/세로 MenuGump 항목의 저장된 위치를 실제 브라우저 마우스 좌표로 바꿔 누른다.
async function clickMenuRow(token, row) {
    const point = await page.evaluate(({ token, row }) => {
        const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(), horizontal = (node.menuFlags & 0x40000) !== 0;
        const x = bounds.left + (horizontal ? node.itemWidth * (row + 0.5) : 20), y = bounds.top + (horizontal ? (bounds.bottom - bounds.top) / 2 : node.offsets[row] + node.heights[row] / 2);
        return { child: node.items[row].childId ? root.createState().entries[node.items[row].childId] : 0, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight };
    }, { token, row });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y, { delay: 60 });
    if (point.child) await page.waitForFunction((token) => { const node = window.netstorm._clientGump.node(token); return node && (node.flags & 1) && !node.expanding; }, point.child);
    return point.child;
}

// 편집 화면의 실제 Options 메뉴에서 해상도를 선택하고 새 논리 화면을 기다린다.
async function selectEditorResolution(width, height) {
    if (!(await page.evaluate(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen()))) await page.locator('[data-netstorm="game-menu-button"]').click();
    const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
    const optionsIndex = bar.rows.indexOf('Options'); assert.ok(optionsIndex >= 0); const options = await clickMenuRow(bar.token, optionsIndex);
    const resolutionIndex = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf('Resolution'), options);
    assert.ok(resolutionIndex >= 0); const resolutions = await clickMenuRow(options, resolutionIndex);
    const sizeIndex = await page.evaluate(({ token, label }) => window.netstorm._campaignProduction.ui.gameMenu().labels(token).indexOf(label), { token: resolutions, label: `${width} by ${height}` });
    assert.ok(sizeIndex >= 0); await clickMenuRow(resolutions, sizeIndex);
    await page.waitForFunction(({ width, height }) => window.netstorm._layout.logicalWidth === width && window.netstorm._layout.logicalHeight === height, { width, height });
    await page.evaluate(() => new Promise((resolve) => window.requestAnimationFrame(() => window.requestAnimationFrame(resolve))));
    // 논리 크기 적용 뒤 실제 Canvas의 CSS 배치도 끝나야 마우스 좌표가 달라지지 않는다.
    await page.waitForFunction(() => { const app = window.netstorm, rect = app.canvas.getBoundingClientRect(), layout = app._layout;
        return Math.abs(rect.width - layout.cssWidth) < 1 && Math.abs(rect.height - layout.cssHeight) < 1; });
}

// 실제 Edit 목록을 페이지별로 읽고 목표 맵을 마우스로 선택한다. 명령/State를 직접 호출하지 않는다.
async function openMap(name) {
    await clickLabel('Edit'); let selected = null;
    // 최초 이관의 비동기 로딩창이 닫히고 실제 목록이 게시된 뒤 행을 읽는다.
    await page.waitForFunction(() => window.netstorm?._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'readfort'));
    // 실제50행 목록을 다음 단추로 넘기며 목표 행을 찾는다.
    for (let index = 0; index < 30; index++) {
        const current = await page.evaluate((name) => {
            const app = window.netstorm, menu = app._mainMenu.dialog.menu, items = menu.items;
            const text = (item) => item?.fragments.map((fragment) => String.fromCharCode(...fragment.bytes)).join(''); // 실제 표시 글자로 단추 좌표를 조회한다.
            const target = items.find((item) => item.command?.name?.toLowerCase() === 'readfort' && item.command.argument.toLowerCase() === name.toLowerCase());
            let point = null; // 표시 제목이 같아도 실제 ReadFort 인자가 일치하는 한 행만 누른다.
            if (target) {
                menu.controlPoint(text(target)); const column = menu.columns.find((column) => column.items.includes(target)), index = column.items.indexOf(target), bounds = column.bounds(), rect = app.canvas.getBoundingClientRect();
                point = { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth,
                    y: rect.top + (column.y + (column.offsets[index] + column.heights[index] * 0.5) * column.scale) * rect.height / app._layout.logicalHeight };
            }
            return { point,
                next: text(items.find((item) => item.command?.name?.toLowerCase() === 'scrollmaplist' && Number(item.command.argument) > 0)) };
        }, name);
        if (current.point) { selected = current.point; break; } if (!current.next) break; await clickLabel(current.next);
    }
    assert.ok(selected, '실제 편집 목록의 ' + name + ' 행'); await page.mouse.click(selected.x, selected.y, { delay: 60 });
    await page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld?.session().loaded && app._clientLocal.state().phase[0] === 4; });
    const actual = await page.evaluate(() => window.netstorm._clientFort.current()); console.info('실제 목록 선택', { requested: name, actual }); assert.equal(actual.toLowerCase(), name.toLowerCase()); await observe(name);
}

// 실제 Game 메뉴의 원문 확인창에서 단추를 고른다. 정리/상태 확정은 자연 프레임이 실행한다.
async function leaveEditor(choice, startup = false) {
    await page.locator('[data-netstorm="game-menu-button"]').click();
    await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), rows: menu.labels(menu.token()) }; });
    const game = await clickMenuRow(bar.token, bar.rows.indexOf('Game'));
    const rows = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), game);
    await clickMenuRow(game, rows.indexOf('Main Menu')); await page.waitForFunction((choice) => Boolean(window.netstorm._mainMenu.controlPoint(choice)), choice);
    await page.screenshot({ path: path.join(output, 'Leave-' + choice + '.png') }); await clickLabel(choice);
    if (choice === 'Cancel') { await page.waitForFunction(() => !window.netstorm._mainMenu.dialog); return; }
    await page.waitForFunction(() => { const app = window.netstorm; return !app._campaignWorld && !app._clientGameplay.world.editor && app._clientLocal.state().phase[0] === 4; });
    const state = await page.evaluate(() => { const app = window.netstorm; return { choice: null, world: Boolean(app._campaignWorld), borrowed: app._surfaceStorage.borrowed, phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], fort: app._clientFort.current(), pending: app._clientFort.pending(), editor: app._clientGameplay.world.editor, guide: Boolean(app._clientGuide.current()), firstMenu: app._firstMenuPending, worldBound: app._campaignProduction.worldBound, musicBattle: app._clientSceneMusicState.battle, sceneDriver: Boolean(app._sceneMusic), sceneActive: Boolean(app._sceneMusic?.active), menuActivity: { ...app._mainMenuActivity, pointer: { ...app._mainMenuActivity.pointer } }, wall: app._gameClock.wallSeconds() }; });
    state.choice = choice; report.stages.push(state); assert.equal(state.borrowed, false); assert.equal(state.fort, ''); if (!startup) assert.equal(state.pending, ''); assert.equal(state.next, 0); assert.equal(state.guide, false); assert.equal(state.worldBound, false); assert.equal(state.musicBattle, 0); if (state.sceneDriver) assert.equal(state.sceneActive, true); // Native 메뉴가 결과 곡 감독을 유지하는 정상 경로도 허용한다.
    // Native 메인 부모가 실제 벽시계로45초 기한을 만들었는지 확인한다. 표시용 UI 초를 대신 쓰면 이 조건을 통과하지 못한다.
    assert.equal(state.menuActivity.armed, true); assert.ok(state.menuActivity.deadline > state.wall && state.menuActivity.deadline <= state.wall + 45);
    await page.screenshot({ path: path.join(output, 'MainMenu-' + choice + '.png') });
}

// 빈 신규 맵에서 자동으로 열린 섬 창은 실제 Done 버튼으로 닫는다. 다른 모달을 성공으로 간주하거나 배치 입력을 만들지 않는다.
async function closeInitialIslandDialog() {
    const opened = await page.evaluate(() => { const root = window.netstorm._clientGump; return root.node(root.lifetimeState().currentDialog)?.vtable; });
    if (opened === undefined) return;
    assert.equal(opened, 0x50d308);
    await page.waitForFunction(() => { const root = window.netstorm._clientGump, node = root.node(root.lifetimeState().currentDialog); return node?.vtable === 0x50d308 && node.ready && !node.interaction.drag; });
    const point = await page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), bounds = root.collection().bounds(node.layout.done), rect = app.canvas.getBoundingClientRect();
        return { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight };
    });
    await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction(() => window.netstorm._clientGump.lifetimeState().currentDialog === 0);
    report.stages.push({ stage: 'InitialIslandDialogClosed', point });
}

// 시험 전용 사용자 루트의 실제 고정 checkpoint에 현재 게임 시계90초 전 기록만 작성한다.
async function writeRecentCheckpoint() {
    const target = await page.evaluate(() => { const app = window.netstorm; return { file: window.netstormHost.savedState.path(), now: app._gameClock.wallSeconds(),
        geysers: new DataView(app._clientGameplay.gameAux().savedGeyserCountBytes().buffer, app._clientGameplay.gameAux().savedGeyserCountBytes().byteOffset, 4).getUint32(0, true), source: app._clientLocal.sourceType().value, ticks: app._clientLocal.gameTicks().value }; });
    assert.ok(path.resolve(target.file).startsWith(path.resolve(dataRoot) + path.sep)); fs.mkdirSync(path.dirname(target.file), { recursive: true });
    const image = savedStateImage(0, 2, 0, ((Math.floor(target.now) - 90) | 0) || 1); // 원본 reader fixture의 임의 음수 ticks 대신 실제 앱의 현재 세 전역을 Native 파일 꼬리에 기록한다.
    putSavedDword(image, 960, target.geysers); putSavedDword(image, 964, target.source); putSavedDword(image, 968, target.ticks);
    fs.writeFileSync(target.file, image); await page.evaluate(() => window.netstorm._gameData.set('startupStateCheck', 1)); return target.file;
}

// 자동 표시된 같은 Html 질문의 실제 No 단추를 누르고 자연 프레임의 파일 삭제·상태/World 보존을 관측한다.
async function dismissStartup(file, stage) {
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.some((button) => button.command?.name === 'StateReconnect'));
    assert.equal(fs.existsSync(file), true); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld);
    const before = await page.evaluate(() => { const app = window.netstorm; return { blocks: Object.fromEntries(Object.entries(app._clientLocal.state()).map(([key, bytes]) => [key, Array.from(bytes)])), paused: app._gameClock.paused(), pending: app._clientFort.pending() }; });
    await page.screenshot({ path: path.join(output, stage + '-Question.png') }); await clickLabel('No'); await page.waitForFunction(() => window.netstormHost.savedState.exists() === 0);
    const after = await page.evaluate((world) => { const app = window.netstorm; return { blocks: Object.fromEntries(Object.entries(app._clientLocal.state()).map(([key, bytes]) => [key, Array.from(bytes)])), paused: app._gameClock.paused(), pending: app._clientFort.pending(), sameWorld: app._campaignWorld === world, dialog: Boolean(app._mainMenu.dialog), node: { process: typeof window.process, require: typeof window.require } }; }, world);
    assert.deepEqual(after.blocks, before.blocks); assert.equal(after.paused, before.paused); assert.equal(after.pending, before.pending); assert.equal(after.sameWorld, true); assert.equal(after.dialog, false); assert.deepEqual(after.node, { process: 'undefined', require: 'undefined' }); assert.equal(fs.existsSync(file), false);
    report.stages.push({ stage, sameWorld: after.sameWorld, sameBlocks: true, paused: after.paused, pending: after.pending, removed: true, dialog: after.dialog }); await world.dispose(); await page.screenshot({ path: path.join(output, stage + '-No.png') });
}

// 현재 실제 다리의 SID/WORD/프레임만 관측한다. 품질 계산이나 슬롯 쓰기는 하지 않는다.
async function bridgeStats() {
    return page.evaluate(() => {
        const app = window.netstorm, core = app._campaignWorld.session().core(), rows = [];
        // 원문 전체 순회의 실제 비free 다리만 보고한다.
        for (let sid = 2; sid < core.pool.capacity; sid++) { const raw = core.pool.physical(sid); if (!(raw[11] & 1) && raw[10] === core.bridgeState.bridgeType) { const frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); rows.push({ sid, life: raw[12] & 0x78, frame, flags: core.frames[raw[10]].codes[frame].flags }); } }
        return { rows, random: app._clientRandom.game.state, free: core.pool.freeCount, frame: app._gameClock.time().number, phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0] };
    });
}

// 실제 픽셀 hit이 반환하는 자기 보통 다리의 화면점 하나를 찾는다. 선택/owner/프레임을 쓰지 않는다.
async function ownBridgePoint() {
    return page.evaluate(() => {
        const app = window.netstorm, world = app._campaignWorld, core = world.session().core(), view = world.mapView(), local = app._clientGameplay.player.battleOwner, rect = app.canvas.getBoundingClientRect();
        // 실제 보이는 지도 안의 점만 원문 픽셀 판독기로 검사한다.
        for (let y = view.top + 8; y < Math.min(view.bottom - 8, 550); y += 7) {
            // 생산 패널/메뉴를 제외한 현재 지도 영역이다.
            for (let x = view.left + 8; x < Math.min(view.right - 8, 750); x += 7) {
                const sid = world.pick(x, y, 0); if (!sid) continue; const raw = core.pool.physical(sid);
                if (raw[10] !== core.bridgeState.bridgeType || raw[34] !== local) continue;
                const frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); if (core.frames[raw[10]].codes[frame].flags & 0x60) continue;
                return { sid, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight, owner: local, frame };
            }
        }
        return null;
    });
}

// 같은 SID의 현재 실제 픽셀 hit들 중 몸체 중심에 가까운 화면점을 찾는다. 움직임/애니메이션을 쓰거나 고정하지 않는다.
async function currentObjectPoint(point) {
    return page.evaluate((point) => {
        const { sid } = point;
        const app = window.netstorm, world = app._campaignWorld, view = world.mapView(), rect = app.canvas.getBoundingClientRect(), hits = []; // 현재 화면점만 수집한다.
        // 현재 보이는 지도만 읽으며 위치/프레임/선택을 바꾸지 않는다.
        for (let y = view.top + 8; y < Math.min(view.bottom - 8, 550); y += 5) {
            // 같은 SID의 몸체 영역을 찾아 얇은 외곽 픽셀 대신 안정적인 내부점을 사용한다.
            for (let x = view.left + 8; x < Math.min(view.right - 8, 750); x += 5) if (world.pick(x, y, 0) === sid) hits.push({ x, y });
        }
        if (!hits.length) return null; const center = hits.reduce((sum, p) => ({ x: sum.x + p.x / hits.length, y: sum.y + p.y / hits.length }), { x: 0, y: 0 });
        hits.sort((a, b) => ((a.x - center.x) ** 2 + (a.y - center.y) ** 2) - ((b.x - center.x) ** 2 + (b.y - center.y) ** 2));
        return { ...point, x: rect.left + hits[0].x * rect.width / app._layout.logicalWidth, y: rect.top + hits[0].y * rect.height / app._layout.logicalHeight };
    }, point);
}

// 현재 편집 월드의 실제 종류와 Pick을 읽어 화면 가장자리에서 먼 적중점을 고른다.
async function longPressObjectPoint(name) {
    const candidates = await page.evaluate((assetName) => { const app = window.netstorm, types = app._gameAssets.types(); return app._campaignWorld.session().world().objects().filter(({ object }) => types[object.type - 70]?.assetName === assetName).map(({ sid }) => sid); }, name);
    // 화면 밖인 각 실제 객체는 같은 카메라 이동 장치로 중앙에 가져온다.
    for (const sid of candidates) {
        await page.evaluate(target => { const app = window.netstorm, world = app._campaignWorld, session = world.session(), raw = session.core().pool.slot(target), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); app._clientGameplay.camera().requestCenter(view.getFloat32(14, true), view.getFloat32(18, true), app._layout.logicalWidth, app._layout.logicalHeight, app._clientGameplay.mapRevision()); session.commitRequestedCamera(app._layout.logicalWidth, app._layout.logicalHeight); world.cameraApplied(); }, sid);
        await page.waitForTimeout(200);
        const point = await page.evaluate(target => {
            const app = window.netstorm, world = app._campaignWorld, bounds = world.mapView(), rect = app.canvas.getBoundingClientRect(); let best = null, margin = -1;
            // 현재 지도 안에서 Pick이 실제 대상 SID를 반환하는 위치만 고른다.
            for (let y = bounds.top; y < bounds.bottom; y += 4) for (let x = bounds.left; x < bounds.right; x += 4) {
                const current = Math.min(x - bounds.left, bounds.right - x, y - bounds.top, bounds.bottom - y);
                if (current > margin && world.pick(x, y, 0) === target) { margin = current; best = { sid: target, logicalX: x, logicalY: y, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; }
            }
            return best;
        }, sid);
        if (point) return point;
    }
    return null;
}

// 현재 실제 객체·생산 팝업의 대상과 명령/문구를 토큰 할당과 무관하게 읽는다.
async function longPressMenu() {
    return page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump, fragments = app._clientChatWindows.uiOwner.text.styleState().fragments;
        // 원래 Root의 살아 있는 최상위 메뉴만 검사한다.
        for (let token = root.root().child; token; token = root.node(token).next) {
            const node = root.node(token);
            if (node.command === 26 && !(node.flags & 0x10000)) return { object: node.object, title: Boolean(node.title), form: Boolean(node.form), items: node.items.slice(0, node.itemCount).map(item => {
                let styled = ''; // 현재 표시 조각을 원래 순서로 잇는다.
                // 항목의 표시 조각 연결 목록을 따라가며 화면에 보이는 글자를 순서대로 이어 붙인다.
                for (let head = item.styled; head;) { const fragment = fragments.get(head); styled += String.fromCharCode(...fragment.text).split('\0')[0]; head = fragment.next; }
                return { command: item.command, flags: item.flags, label: String.fromCharCode(...item.label).split('\0')[0], styled };
            }) };
        }
        return null;
    });
}

// 실제 우클릭과 마우스/신뢰된 터치 길게 누르기의 같은 메뉴를 비교한다.
async function compareLongPress(point, name, cdp, object = true) {
    await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
    await page.waitForFunction(() => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some(token => token && root.node(token)?.command === 26 && !(root.node(token).flags & 0x10000)); });
    const reference = await longPressMenu(); assert.ok(reference?.items.length, name); if (object) assert.equal(reference.object, point.sid);
    for (const kind of ['mouse', 'touch']) { // 실제 벽시계 기한까지 같은 화면점을 누른다.
        await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.waitForTimeout(150);
        if (object) assert.equal(await page.evaluate(p => window.netstorm._campaignWorld.pick(p.logicalX, p.logicalY, 0), point), point.sid, `${name}/${kind} 실제 대상`);
        if (kind === 'mouse') { await page.mouse.move(point.x, point.y); await page.mouse.down(); }
        else await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: point.x, y: point.y, id: 1 }] });
        await page.waitForTimeout(1800); assert.deepEqual(await longPressMenu(), reference, `${name}/${kind} 누름`);
        if (kind === 'mouse') await page.mouse.up(); else await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
        await page.waitForTimeout(100); assert.deepEqual(await longPressMenu(), reference, `${name}/${kind} 뗌`);
    }
    report.stages.push({ stage: 'LongPress', name, point, menu: reference });
    await page.evaluate(() => window.netstorm._closeCampaignPopups()); await page.waitForTimeout(150);
}

// 같은 다리의 원본 객체 메뉴에서 Tell SetOwner 항목을 마우스로 선택한다. Html을 직접 열거나 선택을 주입하지 않는다.
async function openBridgeOwner(point) {
    await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
    await page.waitForFunction((sid) => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === 0x02000127 && item.parameter === sid) && !root.node(token).expanding); }, point.sid);
    const menu = await page.evaluate((sid) => { const root = window.netstorm._clientGump, token = Array.from(root.createState().entries).find((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === 0x02000127 && item.parameter === sid)); return { token, row: root.node(token).items.findIndex((item) => item.command === 0x02000095) }; }, point.sid);
    assert.ok(menu.row >= 0); await clickMenuRow(menu.token, menu.row);
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'setowner'));
}

// 삭제 뒤 free/dead 슬롯과 살아 있는 다리를 구별하고 현재 선택/메뉴 참조만 관측한다.
async function destroySnapshot(sid) {
    return page.evaluate((sid) => {
        const app = window.netstorm, core = app._campaignWorld.session().core(), root = app._clientGump, raw = core.pool.physical(sid); let bridges = 0;
        // 현재 실제 활성 다리만 센다. Link와 파편은 제외한다.
        for (let current = 2; current < core.pool.capacity; current++) { const bytes = core.pool.physical(current); if (!(bytes[11] & 3) && bytes[10] === core.bridgeState.bridgeType) bridges++; }
        return { bridges, target: { type: raw[10], state: raw[11], activeBridge: !(raw[11] & 3) && raw[10] === core.bridgeState.bridgeType }, selected: app._clientGameplay.selection.selected,
            menus: Array.from(root.createState().entries).filter((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === 0x02000127 && item.parameter === sid)).length,
            phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], frame: app._gameClock.time().number };
    }, sid);
}

// 실제 섬 목록 선택·포인터 미리보기·클릭만 사용한다. 빈 신규 맵은 거부 위치 없이 첫 합법 섬만 놓을 수 있다.
async function dropIslandThroughUi(requireRejected = true) {
    const snapshot = () => page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), bytes = app._surfaceStorage.islands;
        return { islands: new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(0, true), revision: app._clientGameplay.mapRevision().value, drag: node.interaction.drag, choices: root.node(node.layout.list).count, frame: app._gameClock.time().number };
    });
    const before = await snapshot(); let legal = null, rejected = null;
    // 각 실제 후보는 원문 목록의 셀 중심으로 선택한다. 임의 record를 주입하지 않는다.
    for (let candidate = 0; candidate < 21 && !(legal && (rejected || !requireRejected)); candidate++) {
        legal = null; rejected = null; // 같은 후보에서 합법/거부 위치 한 쌍을 찾아 다른 모양의 좌표를 섞지 않는다.
        const cell = await page.evaluate((index) => {
            const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), list = root.node(node.layout.list), b = root.collection().bounds(node.layout.list), rect = app.canvas.getBoundingClientRect();
            return { x: rect.left + (b.left + (index % 4 + 0.5) * list.cellWidth) * rect.width / app._layout.logicalWidth, y: rect.top + (b.top + (Math.floor(index / 4) + 0.5) * list.cellHeight) * rect.height / app._layout.logicalHeight };
        }, candidate);
        await page.mouse.click(cell.x, cell.y, { delay: 60 }); await page.waitForFunction(() => { const root = window.netstorm._clientGump; return root.node(root.lifetimeState().currentDialog)?.interaction.drag; });
        // 지도 내부의14×14 배치 원점만 자연 Motion으로 조회하며 실제 colorMode 판정을 기다린다.
        for (let y = 0; y < 14 && !(legal && (rejected || !requireRejected)); y++) {
            // 각 X/Y는 화면 입력 후보다. 실제 CanPlace나 Drop을 진단 코드에서 호출하지 않는다.
            for (let x = 0; x < 14; x++) {
                const point = await page.evaluate(({ x, y }) => {
                    const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), drag = root.node(node.interaction.drag), b = root.collection().bounds(node.layout.map), rect = app.canvas.getBoundingClientRect(), px = b.left + x * 16 + drag.baseWidth / 2 + 1, py = b.top + y * 16 + drag.baseHeight / 2 + 1;
                    return { inside: px < b.right && py < b.bottom, x: rect.left + px * rect.width / app._layout.logicalWidth, y: rect.top + py * rect.height / app._layout.logicalHeight, frame: app._gameClock.time().number };
                }, { x, y });
                if (!point.inside) continue; await page.mouse.move(point.x, point.y);
                await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 2, point.frame);
                const preview = await page.evaluate(() => { const root = window.netstorm._clientGump, node = root.node(root.lifetimeState().currentDialog); return { color: root.node(node.interaction.drag).colorMode, record: Array.from(node.interaction.record) }; });
                if (preview.color && !rejected) rejected = { ...point, ...preview };
                if (!preview.color && !legal) legal = { ...point, ...preview };
                if (legal && (rejected || !requireRejected)) break;
            }
        }
        if (!(legal && (rejected || !requireRejected))) await page.mouse.click(cell.x, cell.y, { delay: 60 }); // 목록으로 돌아가 현재 드래그만 취소한다.
    }
    assert.ok(legal, '실제 Motion의 합법 위치'); if (requireRejected) assert.ok(rejected, '실제 Motion의 배치 거부 위치');
    report.stages.push({ stage: 'IslandDropInput', before, legal, rejected }); console.info('실제 섬 배치 입력', { before, legal, rejected });
    let denied = null; // 신규 빈 맵의 성공 전용 검사는 거부를 재현했다고 세지 않는다.
    if (requireRejected && rejected) {
        await page.mouse.move(rejected.x, rejected.y); await page.mouse.click(rejected.x, rejected.y, { delay: 60 });
        denied = await snapshot(); assert.equal(denied.islands, before.islands); assert.equal(denied.revision, before.revision); assert.ok(denied.drag); await page.screenshot({ path: path.join(output, 'Island-Rejected.png') });
    }
    await page.mouse.move(legal.x, legal.y); await page.mouse.click(legal.x, legal.y, { delay: 60 });
    await page.waitForFunction((previous) => {
        const app = window.netstorm, bytes = app._surfaceStorage.islands, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog);
        // mapRevision은 미니맵이 같은 프레임에 소비/초기화하는 갱신 표시이므로 증가 카운터로 기다리지 않는다.
        return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(0, true) === previous.islands + 1 && node.interaction.drag === 0 && node.ready && !node.interaction.dirty;
    }, before);
    const after = await snapshot(); report.stages.push({ stage: 'IslandDrop', before, denied, after, legal, rejected }); await page.screenshot({ path: path.join(output, 'Island-Dropped.png') });
}

// 같은 실제 World/State·Kernel과 UI/Native 최초 메뉴·Client 음악 상태의 자연 프레임 진행을 관측한다. loaded/프레임/승패를 쓰지 않는다.
async function observe(name) {
    await page.waitForFunction((name) => { const app = window.netstorm; return app._campaignDisplayActive() && app._campaignWorld?.session().loaded && app._clientFort.current().toLowerCase() === name.toLowerCase() && app._clientLocal.state().phase[0] === 4; }, name);
    const first = await page.evaluate(() => window.netstorm._gameClock.time().number);
    await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 40, first);
    const state = await page.evaluate(() => { const app = window.netstorm; return { state: app.state, fort: app._clientFort.current(), editor: app._clientGameplay.world.editor, phase: app._clientLocal.state().phase[0], loaded: app._campaignWorld.session().loaded, worldBound: app._campaignProduction.worldBound, frame: app._gameClock.time().number, firstMenu: app._firstMenuPending, nativeFirstMenu: app._clientLocal.firstMenuPending().value, clientMusic: { result: app._clientSceneMusicState.resultState, songEnd: app._clientSceneMusicState.songEnd }, hasSceneDriver: Boolean(app._sceneMusic), node: { process: typeof window.process, require: typeof window.require } }; });
    assert.equal(state.editor, 1); assert.equal(state.worldBound, true); assert.equal(state.firstMenu, false); assert.equal(state.nativeFirstMenu, 0); assert.equal(state.clientMusic.result, 0); assert.ok(Number.isFinite(state.clientMusic.songEnd) && state.clientMusic.songEnd >= 0); assert.deepEqual(state.node, { process: 'undefined', require: 'undefined' }); report.stages.push(state);
    await page.screenshot({ path: path.join(output, name + '.png') });
}

try {
    const verifyAi = process.argv[3] === '--test-battle'; // 기존 TEST01에서 맵 수정 없이 전투 전략까지 확인한다.
    if (verifyAi) {
        // AGENTS 규칙상 설정은 파일에 저장하므로 옵션 저장소 클래스를 불러와 검사용 난이도를 미리 적어 둔다.
        const { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
        // 실제 창 첫 로드에서 아주 어려움이 선택되도록 이 실행만의 옵션을 준비한다.
        new OptionsFileStore(dataRoot).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, difficulty: 5, difficultyVeryHardUnlocked: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
    }
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => { report.errors.push(error.stack ?? error.message); console.error('실제 페이지 오류', error.stack ?? error.message); });
    page.on('console', (message) => { if (message.type() === 'error') { report.consoleErrors.push(message.text()); console.error('실제 console 오류', message.text()); } });
    page.on('request', (request) => report.requests.push(request.url()));
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    if (!verifyAi) await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.goto('netstorm-app://game/index.html?lang=english&aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    if (process.argv[3] === '--long-press') {
        // 길게 누르기 검사에서 터치 입력을 흉내 낼 Chrome DevTools 프로토콜 세션이다.
        await openMap('TEST01'); const cdp = await page.context().newCDPSession(page);
        await cdp.send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 1 });
        const before = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))); // 사용자 사본의 원래 파일 바이트다.
        await page.evaluate(() => { window.__editorLongPressTouches = []; window.netstorm.canvas.addEventListener('pointerdown', event => { if (event.pointerType === 'touch') window.__editorLongPressTouches.push(event.isTrusted); }); });
        // 편집 World에서 사제·바람 워크샾·다리 객체를 최대 20개 골라 SID·소유자·이름을 모은다.
        const inventory = await page.evaluate(() => { const app = window.netstorm, types = app._gameAssets.types(); return app._campaignWorld.session().world().objects().map(({ sid, object }) => ({ sid, owner: object.owner, name: types[object.type - 70]?.assetName })).filter(item => ['priest', 'windFactory', 'bridge'].includes(item.name)).slice(0, 20); });
        report.stages.push({ stage: 'ObjectInventory', inventory });
        for (const name of ['priest', 'windFactory', 'bridge']) { // 실제 편집 Fort가 만든 세 대상이다.
            // 대상 종류별로 화면에서 실제 선택되는 점을 찾아 길게 누르기와 우클릭 결과를 비교한다.
            const point = await longPressObjectPoint(name); assert.ok(point, `${name}: 실제 Pick 대상`); await compareLongPress(point, name, cdp);
        }
        // 생산 HUD의 첫 항목 중심을 화면 좌표로 구해 길게 누르기 대상으로 쓴다.
        const production = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, token = root.node(app._campaignProduction.ui.node().bridge).child; if (!token) return null; const bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) / 2 * rect.height / app._layout.logicalHeight }; });
        assert.ok(production, '생산 HUD의 실제 항목'); await compareLongPress(production, 'production', cdp, false);
        assert.deepEqual(await page.evaluate(() => window.__editorLongPressTouches), [true, true, true, true]);
        assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), before);
        await cdp.detach(); await page.screenshot({ path: path.join(output, 'LongPress.png') });
    } else if (process.argv[3] === '--native-title') {
        await openMap('TEST01'); await leaveEditor('No'); // 실제 제품 State owner를 만든 뒤 정상 메뉴로 돌아온다.
        await page.evaluate(() => {
            const app = window.netstorm, load = app._clientPaletteScreen.loadPalette.bind(app._clientPaletteScreen); // 희귀 Native42 선택만 외곽 시험 입력으로 제공한다.
            app._nativeTitleTrace = [];
            app._clientPaletteScreen.loadPalette = (palette, mode) => { if (app._clientLocal.state().current[0] === 42) app._nativeTitleTrace.push({ frame: { ...app._gameClock.time() }, mode, random: app._clientRandom.game.state, current: 42, next: app._clientLocal.state().next[0], immediate: app._clientLocal.state().immediate[0], prepare: app._clientLocal.state().immediate[35] }); return load(palette, mode); };
            app._clientLocal.state().next[0] = 42; app._clientLocal.state().next[35] = 1;
        });
        await page.waitForFunction(() => window.netstorm.state === 'title');
        const titleState = () => page.evaluate(() => { const app = window.netstorm, blocks = app._clientLocal.state(); return { frame: { ...app._gameClock.time() }, random: app._clientRandom.game.state, phase: Array.from(blocks.phase), old: Array.from(blocks.old), current: Array.from(blocks.current), next: blocks.next[0], prepare: blocks.immediate[35], rootCursor: app._root.style.cursor, cursor: app.canvas.style.cursor }; }); // 표시 중 읽기만 수행한다.
        // 입력을 보내기 전 타이틀 상태의 프레임·난수·State 값을 담아 이후 비교 기준으로 삼는다.
        const before = await titleState(); assert.equal(before.current[0], 42); assert.equal(before.phase[0], 4); assert.equal(before.next, 0); assert.equal(before.prepare, 1); assert.equal(before.cursor, 'none'); assert.equal(before.rootCursor, 'none');
        await page.screenshot({ path: path.join(output, 'Native-Title-1.png') });
        // 세 장의 실제 만료를 기다려 같은 게임 프레임/난수/상태가 유지되는지 확인한다. 고정된 화면이나 가짜 완료를 쓰지 않는다.
        for (const [index, elapsed] of [[2, 3.1], [3, 6.1]]) {
            await page.waitForFunction((elapsed) => { const app = window.netstorm; return app.state === 'title' && app._frameSeconds * 1000 - app._titleStartedAt >= elapsed * 1000; }, elapsed);
            assert.deepEqual(await titleState(), before); await page.screenshot({ path: path.join(output, 'Native-Title-' + index + '.png') });
        }
        await page.waitForFunction(() => { const app = window.netstorm; return app.state === 'mainMenu' && app._clientLocal.state().phase[0] === 4 && app._clientLocal.state().next[0] === 0; });
        // 메인 메뉴에 도착한 뒤의 타이틀 추적, 커서, World 존재, 렌더러의 Node 노출 여부를 읽는다.
        const after = await page.evaluate(() => { const app = window.netstorm; return { trace: app._nativeTitleTrace, cursor: app.canvas.style.cursor, world: Boolean(app._campaignWorld), node: { process: typeof window.process, require: typeof window.require } }; });
        assert.equal(after.trace.length, 1); assert.deepEqual(after.trace[0], { frame: before.frame, mode: 1, random: before.random, current: 42, next: 0, immediate: 41, prepare: 0 }); assert.notEqual(after.cursor, 'none'); assert.equal(after.world, false); assert.deepEqual(after.node, { process: 'undefined', require: 'undefined' });
        report.stages.push({ stage: 'NativeTitleNaturalCompletion', before, after }); await page.screenshot({ path: path.join(output, 'Native-Title-Returned.png') });
        await page.evaluate(() => { window.netstorm._clientLocal.state().next[0] = 42; }); await page.waitForFunction(() => window.netstorm.state === 'title'); await page.keyboard.press('Space');
        await page.waitForFunction(() => { const app = window.netstorm, blocks = app._clientLocal.state(); return app.state === 'mainMenu' && blocks.phase[0] === 4 && blocks.next[0] === 0 && blocks.current[0] === 0; });
        report.stages.push({ stage: 'NativeTitleKeySkipped', restores: await page.evaluate(() => window.netstorm._nativeTitleTrace.length) }); assert.equal(report.stages.at(-1).restores, 2);
    } else if (crossReport) {
        // SID 재배정은 허용하되 모든 실제 객체의 TYPE/owner/float32 위치와 다리 프레임을 비교한다.
        for (const [name, label] of [['ElectronCross', 'opened'], ['CppCross', 'reopened']]) {
            await openMap(name);
            // 열린 World의 객체와 다리를 좌표·소유자 형태로 뽑아 교차 보고서와 비교할 값을 만든다.
            const actual = await page.evaluate(() => {
                const core = window.netstorm._campaignWorld.session().core(), objects = [], bridges = [];
                // CPP Report와 같은 실제 World의 살아 있는 자산 조회를 사용한다. ProcessForm의 겹치는 바이트를 좌표로 해석하지 않는다.
                for (const { object } of window.netstorm._campaignWorld.session().world().objects()) {
                    objects.push([object.type, object.owner, object.x, object.y]); if (object.type === core.bridgeState.bridgeType) bridges.push([object.owner, object.x, object.y, object.frame]);
                }
                return { objects, bridges };
            });
            // 교차 보고서에 기록된 이 맵의 기대 객체 목록과 다리 목록을 꺼낸다.
            const expected = crossReport.worlds[label], raw = Object.values(expected.rawObjects), bridge = Object.values(expected.objects).filter((row) => row[0] === 'bridge');
            assert.deepEqual(actual.objects.sort(), raw.map((row) => [Number(row[0]), Number(row[1]), Math.fround(Number(row[3])), Math.fround(Number(row[4]))]).sort());
            assert.deepEqual(actual.bridges.sort(), bridge.map((row) => [Number(row[1]), Number(row[5]), Number(row[6]), Number(row[7])]).sort());
            report.stages.push({ stage: 'CppCrossEqual', name, objects: actual.objects.length, bridges: actual.bridges.length, allTypeOwnerPositionsEqual: true, allBridgeFramesEqual: true });
            await page.screenshot({ path: path.join(output, name + '-Equal.png') }); await leaveEditor('No');
        }
    } else if (['--test-battle', '--test-battle-new', '--test-battle-return', '--test-battle-new-return'].includes(process.argv[3])) {
        // 새 맵인지, 편집 화면으로 되돌아오는지와 그에 맞는 시험 맵 이름을 인자에서 정한다.
        const fresh = process.argv[3].includes('-new'), returning = process.argv[3].endsWith('-return'), name = fresh ? 'LiveTestFresh' : 'TEST01';
        if (fresh) {
            // 새 맵은 아직 english 파일이 없어야 하므로 만들기 전에 부재를 확인한다.
            const english = path.join(dataRoot, 'CustomMaps', 'd', 'LiveTestFresh.english'); assert.equal(fs.existsSync(english), false);
            await clickLabel('Edit'); await page.waitForFunction(() => window.netstorm?._mainMenu.dialog?.menu?.items?.some((item) => item.command?.name?.toLowerCase() === 'readfort')); await clickLabel('Create New Map'); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
            await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type(name, { delay: 35 }); await page.keyboard.press('Enter'); await observe(name);
            await page.waitForFunction(() => { const root = window.netstorm._clientGump, node = root.node(root.lifetimeState().currentDialog); return node?.vtable === 0x50d308 && node.ready; });
            await dropIslandThroughUi(false);
            // 섬 추가 창의 Done 단추 중심을 화면 좌표로 계산한다.
            const done = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), bounds = root.collection().bounds(node.layout.done), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight }; });
            await page.mouse.click(done.x, done.y, { delay: 60 }); await page.waitForFunction(() => window.netstorm._clientGump.lifetimeState().currentDialog === 0);
            assert.equal(fs.existsSync(english), true); report.stages.push({ stage: 'DefaultEnglishCreated', name });
        } else await openMap(name);
        // 원문 raw+40 &9 제외/F32 정수 좌표의 저장 표현으로만 복귀·재열기를 비교한다.
        const storedAssets = () => page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), core = session.core(); return session.world().objects().filter(({ sid }) => !(core.pool.physical(sid)[40] & 9)).map(({ object }) => [object.type, object.owner, Math.trunc(Math.fround(object.x)) | 0, Math.trunc(Math.fround(object.y)) | 0]).sort(); });
        // 되돌아오기 검사일 때만 시험 전 객체 목록을 남기고, World 교체를 알아보려 현재 World 핸들을 잡는다.
        const expectedAssets = returning ? await storedAssets() : null, previous = await page.evaluateHandle(() => window.netstorm._campaignWorld);
        await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
        // 게임 메뉴의 Game 하위 메뉴를 열어 Test Battle 등 항목 이름을 읽는다.
        const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), game = await clickMenuRow(bar.token, bar.labels.indexOf('Game')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), game);
        await clickMenuRow(game, labels.indexOf('Test Battle'));
        await page.waitForFunction(() => { const app = window.netstorm; return app._clientGuide.current()?.runtime.mode64 === 1 && !app._clientGameplay.world.editor && app._campaignWorld?.session().loaded && app._clientLocal.state().phase[0] === 14; });
        assert.equal(await page.evaluate((previous) => window.netstorm._campaignWorld !== previous, previous), true); await previous.dispose();
        await page.screenshot({ path: path.join(output, 'Test-Battle-Briefing.png') }); await clickLabel('Go!');
        // Go! 뒤 게임 프레임이 90 이상 흐르는 것을 기다리기 위한 시작 프레임 번호다.
        const first = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 90 && !window.netstorm._mainMenu.dialog, first);
        // 시작한 Test Battle의 안내 대본, State, 편집 여부, 초기 자금을 읽어 검증에 쓴다.
        const observed = await page.evaluate(() => { const app = window.netstorm, current = app._clientGuide.current(); return { name: current.script.name, mode: current.runtime.mode64, sequence: current.runtime.state.sequence, phase: app._clientLocal.state().phase[0], editor: app._clientGameplay.world.editor, loaded: app._campaignWorld.session().loaded, worldBound: app._campaignProduction.worldBound, initialMoney: Number(current.script.get('myStartMoney')), money: app._campaignWorld.session().sp(1), frame: app._gameClock.time().number, node: { process: typeof window.process, require: typeof window.require } }; });
        assert.equal(observed.name.toLowerCase(), name.toLowerCase()); assert.equal(observed.mode, 1); assert.equal(observed.sequence, 4); assert.equal(observed.initialMoney, fresh ? 5000 : 50000); assert.equal(observed.editor, 0); assert.equal(observed.phase, 14); assert.equal(observed.loaded, true); assert.equal(observed.worldBound, true); assert.deepEqual(observed.node, { process: 'undefined', require: 'undefined' }); report.stages.push({ stage: 'TestBattleStarted', ...observed }); await page.screenshot({ path: path.join(output, 'Test-Battle-Started.png') });
        if (verifyAi) {
            // 일반 전투에서 개선 전략을 쓰는 난이도로 기존 맵의 두 AI를 확인한다. AI 판본을 덮어쓰지 않는다.
            const observedAi = await page.evaluate(() => {
                const app = window.netstorm, session = app._campaignWorld.session();
                return { difficulty: app._settings.get('difficulty'), policies: [2, 3].map((owner) => session.aiImprovedObservation(owner).split('\t')[0]) };
            });
            assert.deepEqual(observedAi, { difficulty: 5, policies: ['legacy', 'legacy'] });
            report.stages.push({ stage: 'TestBattleAi', ...observedAi });
        }
        if (returning) {
            // 편집으로 되돌아오기 전의 전투 World 핸들과 english 파일 바이트를 보관한다.
            const battle = await page.evaluateHandle(() => window.netstorm._campaignWorld), english = await page.evaluate((name) => Array.from(window.netstormHost.editorFiles.read('d/' + name + '.english')), name);
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 게임 메뉴의 Game 하위 메뉴를 열어 Test Battle 등 항목 이름을 읽는다.
            const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), game = await clickMenuRow(bar.token, bar.labels.indexOf('Game')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), game);
            assert.ok(labels.includes('Return to Editing')); await clickMenuRow(game, labels.indexOf('Return to Editing')); await observe(name);
            assert.equal(await page.evaluate((battle) => window.netstorm._campaignWorld !== battle && window.netstorm._clientGuide.current() === null, battle), true); await battle.dispose(); assert.deepEqual(await storedAssets(), expectedAssets); assert.deepEqual(await page.evaluate((name) => Array.from(window.netstormHost.editorFiles.read('d/' + name + '.english')), name), english);
            // 되돌아온 맵을 다른 이름으로 저장할 때 쓸 사본 이름이다.
            const copy = fresh ? 'ReturnedFreshCopy' : 'ReturnedTestCopy';
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 되돌아온 맵에서 Edit 메뉴를 열어 Save as 항목을 고른다.
            const saveBar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), edit = await clickMenuRow(saveBar.token, saveBar.labels.indexOf('Edit')), editLabels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, editLabels.indexOf('Save as...'));
            await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0); await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type(copy, { delay: 30 }); await page.keyboard.press('Enter'); await observe(copy); await leaveEditor('No'); await openMap(copy); assert.deepEqual(await storedAssets(), expectedAssets);
            report.stages.push({ stage: 'TestBattleReturnSavedReopen', name, copy, assets: expectedAssets.length, storedTypeOwnerPositionsEqual: true, englishUnchangedOnReturn: true }); await page.screenshot({ path: path.join(output, 'Test-Battle-Returned-Saved-Reopened.png') });
        }
    } else if (process.argv[3] === '--new-map-objects') {
        // 이름 창을 거쳐 실제 새 맵을 만들고 원문 섬 후보를 마우스로 배치한다.
        const name = 'LiveObjectMap'; await clickLabel('Edit');
        await page.waitForFunction(() => window.netstorm?._mainMenu.dialog?.menu?.items?.some(item => item.command?.name?.toLowerCase() === 'readfort'));
        await clickLabel('Create New Map'); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
        await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type(name, { delay: 35 }); await page.keyboard.press('Enter'); await observe(name);
        await page.waitForFunction(() => { const root = window.netstorm._clientGump, node = root.node(root.lifetimeState().currentDialog); return node?.vtable === 0x50d308 && node.ready; });
        await dropIslandThroughUi(false);
        // 섬 추가 창의 Done 단추 중심을 화면 좌표로 계산한다.
        const done = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), bounds = root.collection().bounds(node.layout.done), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight }; });
        await page.mouse.click(done.x, done.y, { delay: 60 }); await page.waitForFunction(() => window.netstorm._clientGump.lifetimeState().currentDialog === 0);
        // 섬을 배치한 뒤의 World 객체를 종류별로 세어 관측한다.
        const observed = await page.evaluate(() => {
            const app = window.netstorm, session = app._campaignWorld.session(), core = session.core(), byType = {};
            // 실제 월드 객체의 타입·개수만 읽는다.
            for (const { object } of session.world().objects()) byType[object.type] = (byType[object.type] ?? 0) + 1;
            return { byType, bridge: core.bridgeState.bridgeType, phase: app._clientLocal.state().phase[0], camera: app._clientGameplay.camera().rendererView().pixels, view: app._campaignWorld.mapView(), assets: session.world().objects().filter(({ object }) => object.type === 89 || object.type === 158).map(({ sid, object }) => ({ sid, type: object.type, x: object.x, y: object.y })) };
        });
        report.stages.push({ stage: 'NewMapObjects', ...observed }); console.info('새 맵 객체 관측', observed); await page.screenshot({ path: path.join(output, 'NewMapObjects.png') });
        // 같은 실제 객체를 방향키로 조준 가능한 지도 안쪽에 가져온다.
        const bringIntoView = async (sid) => {
            for (let step = 0; step < 100; step++) { // 화면 좌표가 안쪽 경계에 들어갈 때까지만 카메라를 옮긴다.
                const camera = await page.evaluate(sid => { const app = window.netstorm, object = app._campaignWorld.session().world().objects().find(row => row.sid === sid)?.object; return { point: object && { x: object.x, y: object.y }, camera: app._clientGameplay.camera().rendererView().pixels, view: app._campaignWorld.mapView(), frame: app._gameClock.time().number }; }, sid);
                assert.ok(camera.point, '화면 이동 중 실제 객체'); const [x, y] = projectCameraCoordinates(camera.camera.x, camera.camera.y, camera.point.x, camera.point.y);
                const key = x < camera.view.left + 100 ? 'ArrowLeft' : x > Math.min(camera.view.right - 100, 700) ? 'ArrowRight' : y < camera.view.top + 100 ? 'ArrowUp' : y > Math.min(camera.view.bottom - 100, 500) ? 'ArrowDown' : null;
                if (!key) return; await page.keyboard.press(key); await page.waitForFunction(first => window.netstorm._gameClock.time().number > first, camera.frame);
            }
            throw new Error('실제 객체를 지도 안쪽으로 이동하지 못함');
        };
        // 새 맵의 거주 구역 SID를 찾아 화면 안쪽으로 카메라를 옮긴다.
        const residence = await page.evaluate(() => window.netstorm._campaignWorld.session().world().objects().find(row => row.object.type === 89)?.sid); assert.ok(residence); await bringIntoView(residence);
        // 화면에서 실제 Pick이 거주 구역을 돌려주는 점과 객체 정보를 구한다.
        const target = await page.evaluate(() => { const app = window.netstorm, world = app._campaignWorld, view = world.mapView(), core = world.session().core(), rect = app.canvas.getBoundingClientRect();
            // 실제 선택 함수가 거주 구역을 반환하는 현재 화면점만 찾는다.
            for (let y = view.top + 8; y < view.bottom - 8; y += 5) for (let x = view.left + 8; x < view.right - 8; x += 5) { const sid = world.pick(x, y, 0); if (sid && core.pool.physical(sid)[10] === 89) return { sid, x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight }; } return null;
        });
        // 방향키 이동 뒤의 카메라 픽셀 좌표와 프레임 번호를 읽는다.
        const finalCamera = await page.evaluate(() => ({ camera: window.netstorm._clientGameplay.camera().rendererView().pixels, frame: window.netstorm._gameClock.time().number })); console.info('방향키 이동 후 카메라', finalCamera); report.stages.push({ stage: 'NewMapCamera', ...finalCamera });
        assert.ok(target, '방향키 이동 후 실제 화면의 거주 구역'); report.stages.push({ stage: 'NewMapResidenceVisible', target }); await page.screenshot({ path: path.join(output, 'NewMapResidence.png') });
        // 원문 F8과 실제 마우스로 동일 객체를 들어 다른 합법 위치에 놓는다.
        const source = await page.evaluate(sid => { const app = window.netstorm, row = app._campaignWorld.session().world().objects().find(item => item.sid === sid); return { ...row.object, camera: app._clientGameplay.camera().rendererView().pixels, rect: app.canvas.getBoundingClientRect().toJSON(), width: app._layout.logicalWidth, height: app._layout.logicalHeight, view: app._campaignWorld.mapView() }; }, target.sid);
        await page.keyboard.press('F8'); await page.waitForFunction(() => window.netstorm._campaignWorld.inputMode() === 1); await page.mouse.click(target.x, target.y, { delay: 60 });
        await page.waitForFunction(() => { const drop = window.netstorm._campaignWorld.session().cursorDropSettings(); return drop.lockDepth === 0 && drop.preview !== 0 && (drop.costFlags & 0x100); }, null, { timeout: 12000 });
        // 건물을 놓을 수 있는 화면 위치를 담을 변수다.
        let destination = null;
        // 실제 포인터 판정에서 허용한 원래 위치 외 후보만 선택한다.
        for (const [dx, dy] of [[2, 0], [0, 2], [-2, 0], [0, -2], [3, 2], [-3, 2], [4, 0], [0, 4], [-4, 0], [0, -4], [5, 3], [-5, -3], [6, 0], [0, 6], [8, 8], [-8, -8]]) {
            // 원래 위치 주변 후보 칸을 화면 픽셀로 바꾸고 화면 가장자리 밖이면 건너뛴다.
            const [x, y] = projectCameraCoordinates(source.camera.x, source.camera.y, source.x + dx, source.y + dy); if (x <= source.view.left + 8 || x >= source.view.right - 8 || y <= source.view.top + 8 || y >= source.view.bottom - 8) continue;
            // 후보 칸의 화면 점으로 마우스를 옮기고 3프레임이 지나 배치 판정이 반영되게 한다.
            const point = { x: source.rect.left + x * source.rect.width / source.width, y: source.rect.top + y * source.rect.height / source.height }, frame = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.mouse.move(point.x, point.y); await page.waitForFunction(first => window.netstorm._gameClock.time().number >= first + 3, frame);
            // 커서 배치 설정에서 현재 좌표, 합법 여부, 안내 Gump를 읽는다.
            const drop = await page.evaluate(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return { x: d.x, y: d.y, legal: d.legal, gump: d.legalGump }; });
            if (!drop.gump && drop.legal && (Math.round(drop.x) !== source.x || Math.round(drop.y) !== source.y)) { destination = { point, drop }; break; }
        }
        assert.ok(destination, '새 맵의 다른 합법 위치'); await page.mouse.click(destination.point.x, destination.point.y, { delay: 60 });
        await page.waitForFunction(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return d.lockDepth > 0 && d.preview === 0; });
        // 놓기 뒤 대상 객체의 현재 좌표를 읽어 옮겨졌는지 확인한다.
        const moved = await page.evaluate(sid => window.netstorm._campaignWorld.session().world().objects().find(item => item.sid === sid)?.object, target.sid);
        assert.ok(moved); assert.notDeepEqual([moved.x, moved.y], [source.x, source.y]); report.stages.push({ stage: 'NewMapObjectMoved', source: { type: source.type, owner: source.owner, x: source.x, y: source.y }, moved, destination }); await page.screenshot({ path: path.join(output, 'NewMapMoved.png') });
        // 편집 UI의 Save as를 통해 이동 결과를 저장하고 정상 목록에서 다시 연다.
        await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
        // 옮긴 맵을 저장하려고 Edit 하위 메뉴에서 Save as를 고른다.
        const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, labels.indexOf('Save as...'));
        await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0); await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('LiveMovedObject', { delay: 30 }); await page.keyboard.press('Enter'); await observe('LiveMovedObject');
        await leaveEditor('No'); await openMap('LiveMovedObject');
        // 다시 연 맵의 거주 구역 객체를 모두 뽑아 옮긴 객체가 저장됐는지 본다.
        const reopened = await page.evaluate(() => window.netstorm._campaignWorld.session().world().objects().filter(row => row.object.type === 89).map(row => ({ sid: row.sid, ...row.object })));
        report.stages.push({ stage: 'NewMapMovedReopened', moved, reopened }); console.info('새 맵 이동 재열기', { moved, reopened });
        // 다시 연 객체 가운데 옮긴 위치·소유자와 같은 것을 찾아 저장 유지를 확인한다.
        const restored = reopened.find(object => object.owner === moved.owner && object.x === moved.x && object.y === moved.y); assert.ok(restored, '새 맵 객체 이동의 저장 재열기'); await page.screenshot({ path: path.join(output, 'NewMapMovedReopened.png') });
        // 재열린 실제 객체의 우클릭 메뉴에서 Destroy를 선택한다.
        await bringIntoView(restored.sid); const deletePoint = await currentObjectPoint(restored); assert.ok(deletePoint, '재열린 객체의 실제 화면점'); await page.mouse.click(deletePoint.x, deletePoint.y, { button: 'right', delay: 60 });
        await page.waitForFunction(sid => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some(token => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some(item => item.command === 0x03000015 && item.parameter === sid) && !root.node(token).expanding); }, restored.sid);
        // 재열린 객체의 우클릭 메뉴에서 Destroy 행이 있는 메뉴 토큰과 행 번호를 찾는다.
        const menu = await page.evaluate(sid => { const root = window.netstorm._clientGump, token = Array.from(root.createState().entries).find(value => value && (root.node(value)?.flags & 1) && root.node(value)?.items?.some(item => item.command === 0x03000015 && item.parameter === sid)); return { token, row: root.node(token).items.findIndex(item => item.command === 0x03000015 && item.parameter === sid) }; }, restored.sid);
        assert.ok(menu.row >= 0); await clickMenuRow(menu.token, menu.row); await page.waitForFunction(sid => { const raw = window.netstorm._campaignWorld.session().core().pool.physical(sid); return (raw[11] & 3) || raw[10] !== 89; }, restored.sid);
        // 삭제 후에도 남아야 할 섬 지형과 사제의 저장 표현을 함께 관측한다.
        const remainingMap = () => page.evaluate(() => { const objects = window.netstorm._campaignWorld.session().world().objects(); return { residences: objects.filter(row => row.object.type === 89).map(row => ({ sid: row.sid, ...row.object })), terrain: objects.filter(row => row.object.type === 97).length, priests: objects.filter(row => row.object.type === 158).map(row => [row.object.owner, Math.trunc(Math.fround(row.object.x)), Math.trunc(Math.fround(row.object.y))]).sort() }; });
        // 삭제 직후 옮긴 객체만 사라지고 지형과 사제는 남았는지 확인한다.
        const afterDelete = await remainingMap(); assert.ok(!afterDelete.residences.some(object => object.x === moved.x && object.y === moved.y)); assert.ok(afterDelete.terrain > 0); assert.ok(afterDelete.priests.length > 0);
        report.stages.push({ stage: 'NewMapObjectDeleted', restored, afterDelete }); await page.screenshot({ path: path.join(output, 'NewMapDeleted.png') });
        await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
        // 삭제 결과를 저장하려고 Edit 메뉴에서 Save as를 고른다.
        const deleteBar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), deleteEdit = await clickMenuRow(deleteBar.token, deleteBar.labels.indexOf('Edit')), deleteLabels = await page.evaluate(token => window.netstorm._campaignProduction.ui.gameMenu().labels(token), deleteEdit); await clickMenuRow(deleteEdit, deleteLabels.indexOf('Save as...'));
        await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0); await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('LiveDeletedObject', { delay: 30 }); await page.keyboard.press('Enter'); await observe('LiveDeletedObject');
        await leaveEditor('No'); await openMap('LiveDeletedObject');
        // 삭제 저장본을 다시 연 뒤의 객체 상태를 읽어 비교한다.
        const afterReopen = await remainingMap();
        report.stages.push({ stage: 'NewMapDeletedReopened', restored, afterReopen }); console.info('새 맵 삭제 재열기', { restored, afterReopen }); assert.ok(!afterReopen.residences.some(object => object.x === moved.x && object.y === moved.y), '새 맵 객체 삭제의 저장 재열기'); assert.equal(afterReopen.terrain, afterDelete.terrain, '섬 지형 보존'); assert.deepEqual(afterReopen.priests, afterDelete.priests, '사제 저장 표현 보존'); await page.screenshot({ path: path.join(output, 'NewMapDeletedReopened.png') });
    } else if (['--production-grid', '--production-grid-existing'].includes(process.argv[3])) {
        // 원본에서 만든 같은 빈 맵 또는 이름 창으로 만든 새 맵을 연다.
        if (process.argv[3] === '--production-grid-existing') await openMap('grid');
        else {
            // 생산 격자 검사에서 만들 새 맵의 이름이다.
            const name = 'LiveGridMap'; await clickLabel('Edit');
            await page.waitForFunction(() => window.netstorm?._mainMenu.dialog?.menu?.items?.some(item => item.command?.name?.toLowerCase() === 'readfort'));
            await clickLabel('Create New Map'); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
            await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type(name, { delay: 35 }); await page.keyboard.press('Enter'); await observe(name);
        }
        await page.waitForFunction(() => { const root = window.netstorm._clientGump, node = root.node(root.lifetimeState().currentDialog); return node?.vtable === 0x50d308 && node.ready; });
        await dropIslandThroughUi(false);
        // 섬 추가 창의 Done 단추 중심을 화면 좌표로 계산한다.
        const done = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), bounds = root.collection().bounds(node.layout.done), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight }; });
        await page.mouse.click(done.x, done.y, { delay: 60 }); await page.waitForFunction(() => window.netstorm._clientGump.lifetimeState().currentDialog === 0);
        // 원본처럼 시계에 따라 다리 여섯 칸이 실제로 보충되기를 기다린다.
        await page.waitForFunction(() => { const app = window.netstorm, root = app._clientGump, panel = app._campaignProduction.ui.node(), bridge = root.node(panel.bridge); let count = 0; for (let token = bridge.child; token; token = root.node(token).next) count++; return panel.panel.slots === 6 && count === 6; }, null, { timeout: 30000 });
        // 다리 여섯 칸이 채워진 뒤 생산 패널의 격자 배치와 항목 정보를 읽는다.
        const grid = await page.evaluate(() => {
            const app = window.netstorm, root = app._clientGump, panel = app._campaignProduction.ui.node(), node = root.node(panel.teleport), pool = app._campaignWorld.session().core().pool, items = [];
            // 실제 생산 항목의 슬롯·위치와 현재 셀을 같은 트리에서 읽는다.
            for (let token = node.child; token; token = root.node(token).next) { const item = root.node(token), raw = pool.physical(item.content); items.push({ content: item.content, kind: raw[18] | (raw[19] << 8), slot: raw[23], x: item.x, y: item.y, width: item.width, height: item.height }); }
            // 생산 패널의 자식 토큰을 따라가며 각 항목의 내용 SID·종류·위치를 모은다.
            const bridge = root.node(panel.bridge); let bridgeItems = 0; for (let token = bridge.child; token; token = root.node(token).next) bridgeItems++;
            return { width: node.width, height: node.height, cellWidth: node.cellWidth, cellHeight: node.cellHeight, items, bridge: { count: bridgeItems, slots: panel.panel.slots, option: app._clientGameplay.battleOptionsOwner()[1], height: bridge.height } };
        });
        assert.deepEqual(grid.bridge, { count: 6, slots: 6, option: 2, height: 108 });
        assert.equal(grid.items.length, 48); assert.equal(grid.cellWidth, grid.width / 2); assert.equal(new Set(grid.items.map(item => item.x)).size, 2);
        assert.deepEqual([...grid.items].sort((a, b) => a.slot - b.slot).map(item => item.kind), [71, 72, 75, 76, 77, 78, 79, 111, 113, 114, 115, 116, 117, 118, 119, 120, 122, 128, 129, 131, 133, 135, 136, 137, 139, 140, 141, 142, 143, 145, 146, 147, 148, 149, 154, 156, 158, 168, 171, 172, 173, 175, 178, 179, 180, 181, 182, 183]);
        // 원래 슬롯은 행 우선 순서를 유지하며 두 열 안에 각각 한 번만 표시된다.
        for (const item of grid.items) { assert.equal(item.x, (item.slot % 2) * grid.cellWidth); assert.equal(item.y, Math.fround(Math.floor(item.slot / 2) * grid.cellHeight)); }
        report.stages.push({ stage: 'ProductionGridTwoColumns', ...grid }); await page.screenshot({ path: path.join(output, 'ProductionGrid.png') });
        // 실제 편집 세션을 유지하면서 제품 메뉴로 다섯 화면 크기를 선택한다.
        for (const [width, height] of [[800, 600], [1024, 768], [1280, 720], [1280, 800], [1280, 1024]]) {
            await selectEditorResolution(width, height);
            // 다리 슬롯 옵션 세 값을 같은 패널에 적용하고 유닛 격자를 재관측한다.
            for (const option of [0, 1, 2]) {
                // 다리 슬롯 옵션 값을 패널에 적용한 뒤 유닛 격자를 다시 읽는다.
                const state = await page.evaluate((option) => {
                    const app = window.netstorm, root = app._clientGump, ui = app._campaignProduction.ui, pool = app._campaignWorld.session().core().pool;
                    app._clientGameplay.battleOptionsOwner()[1] = option; ui.syncBridgeSlots();
                    const panel = ui.node(), bridge = root.node(panel.bridge), node = root.node(panel.teleport), items = [];
                    // 현재 유닛 목록의 슬롯과 실제 배치 좌표를 읽는다.
                    for (let token = node.child; token; token = root.node(token).next) { const item = root.node(token); items.push({ sid: item.content, slot: pool.slot(item.content)[23], x: item.x, y: item.y }); }
                    return { slots: panel.panel.slots, bridgeColumns: bridge.minimumColumns, bridgeRows: bridge.minimumRows, bridgeFixed: bridge.fixed,
                        width: node.width, cellWidth: node.cellWidth, cellHeight: node.cellHeight, items };
                }, option);
                // 옵션 값에 따른 다리 슬롯 수(2·4·6)를 기대값으로 두고 패널 격자를 검증한다.
                const slots = option * 2 + 2; assert.equal(state.slots, slots); assert.equal(state.bridgeColumns, 2); assert.equal(state.bridgeRows, slots / 2); assert.equal(state.bridgeFixed, 1);
                assert.equal(state.items.length, 48); assert.equal(state.cellWidth, state.width / 2);
                // 슬롯별 좌표와 첫 열/둘째 열을 실제 부착 결과로 대조한다.
                for (const item of state.items) { assert.equal(item.x, (item.slot % 2) * state.cellWidth); assert.equal(item.y, Math.fround(Math.floor(item.slot / 2) * state.cellHeight)); }
                report.stages.push({ stage: 'ProductionGridResize', width, height, option, slots, cellWidth: state.cellWidth, cellHeight: state.cellHeight, items: state.items.length });
                // 고정 다리 격자의 슬롯0에서 실제 불투명 픽셀을 조회해 취득·반납한다.
                const bridgeTarget = await page.evaluate(() => {
                    const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), pool = session.core().pool, bridge = root.node(app._campaignProduction.ui.node().bridge);
                    let token = bridge.child;
                    // 지원 슬롯 안의 첫 다리만 선택한다.
                    while (token && pool.slot(root.node(token).content)[23] !== 0) token = root.node(token).next;
                    if (!token) throw new Error('편집 생산 다리 슬롯0 누락');
                    const item = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
                    // 읽기 전용 적중 조회로 실제 해당 항목의 그림 픽셀을 찾는다.
                    for (let y = Math.ceil(bounds.top); y < bounds.bottom; y++) for (let x = Math.ceil(bounds.left); x < bounds.right; x++) {
                        const hit = root.longPressAt({ x, y });
                        if (hit.token === token && hit.rightEffect) return { sid: item.content, x: rect.left + (x + 0.5) * rect.width / app._layout.logicalWidth,
                            y: rect.top + (y + 0.5) * rect.height / app._layout.logicalHeight };
                    }
                    throw new Error('편집 생산 다리의 불투명 적중 위치 누락');
                });
                await page.mouse.click(bridgeTarget.x, bridgeTarget.y, { delay: 60 });
                await page.waitForFunction((sid) => window.netstorm._campaignWorld.session().cursorDropSettings().preview === sid, bridgeTarget.sid, { timeout: 5000 });
                await page.keyboard.press('Escape'); await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview === 0);
                await page.waitForFunction((sid) => { const app = window.netstorm, root = app._clientGump, bridge = root.node(app._campaignProduction.ui.node().bridge);
                    // 취소된 실제 다리 SID가 같은 격자에 다시 남아야 한다.
                    for (let token = bridge.child; token; token = root.node(token).next) if (root.node(token).content === sid) return true;
                    return false; }, bridgeTarget.sid, { timeout: 5000 });
                report.stages.push({ stage: 'ProductionBridgeClick', width, height, slots, sid: bridgeTarget.sid });
            }
            // 두 번째 열의 첫 항목에서 제품의 읽기 전용 픽셀 적중 조회로 실제 클릭 위치를 찾는다.
            const target = await page.evaluate(() => {
                const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), pool = session.core().pool, node = root.node(app._campaignProduction.ui.node().teleport);
                let token = node.child;
                // 실제 슬롯1이 두 번째 열의 첫 항목이다.
                while (token && pool.slot(root.node(token).content)[23] !== 1) token = root.node(token).next;
                if (!token) throw new Error('편집 생산 격자 슬롯1 누락');
                const item = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
                // UI 트리와 그림의 실제 불투명 픽셀이 모두 맞는 첫 지점을 조회한다.
                for (let y = Math.ceil(bounds.top); y < bounds.bottom; y++) for (let x = Math.ceil(bounds.left); x < bounds.right; x++) {
                    const hit = root.longPressAt({ x, y });
                    if (hit.token === token && hit.rightEffect) return { sid: item.content, stock: pool.slot(item.content)[30], logicalX: x, logicalY: y, logicalWidth: app._layout.logicalWidth, logicalHeight: app._layout.logicalHeight, canvasWidth: rect.width, canvasHeight: rect.height,
                        x: rect.left + (x + 0.5) * rect.width / app._layout.logicalWidth, y: rect.top + (y + 0.5) * rect.height / app._layout.logicalHeight };
                }
                throw new Error('편집 생산 항목의 불투명 적중 위치 누락');
            });
            await page.mouse.click(target.x, target.y, { delay: 60 });
            try { await page.waitForFunction((sid) => window.netstorm._campaignWorld.session().cursorDropSettings().preview === sid, target.sid, { timeout: 5000 }); } catch (error) {
                report.stages.push({ stage: 'ProductionGridClickFailure', width, height, target, state: await page.evaluate(() => {
                    const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), pool = session.core().pool, grid = root.node(app._campaignProduction.ui.node().teleport);
                    // 생산 격자에서 소유 상태 바이트가 1인 첫 항목까지 자식 토큰을 따라가 클릭 실패 기록에 남긴다.
                    let token = grid.child; while (token && pool.slot(root.node(token).content)[23] !== 1) token = root.node(token).next;
                    return { preview: session.cursorDropSettings().preview, slotSid: token ? root.node(token).content : 0, pointer: { ...app._input.pointer }, lock: session.cursorDropSettings().lockDepth, dialog: root.lifetimeState().currentDialog };
                }) }); throw error;
            }
            await page.keyboard.press('Escape'); await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview === 0);
            assert.equal(await page.evaluate((sid) => window.netstorm._campaignWorld.session().core().pool.slot(sid)[30], target.sid), target.stock);
            report.stages.push({ stage: 'ProductionGridClick', width, height, sid: target.sid, stock: target.stock });
        }
    } else if (['--terrain-discover', '--terrain-delete'].includes(process.argv[3])) {
        await openMap('TEST01');
        // 지형 검사에서 화면에 보이는 지면 객체의 클릭 점과 좌표를 찾는다.
        const point = await page.evaluate(() => {
            const app = window.netstorm, world = app._campaignWorld, core = world.session().core(), view = world.mapView(), rect = app.canvas.getBoundingClientRect();
            // 실제 지도 픽셀의 force0/1 선택만 조회하고 원래 지형/선택/큐에는 쓰지 않는다.
            for (let y = view.top + 12; y < Math.min(view.bottom - 12, 650); y += 8) {
                // HUD를 제외한 실제 X영역에서 표면 TYPE97의 가상 hit 결과를 찾는다.
                for (let x = view.left + 12; x < Math.min(view.right - 12, 900); x += 8) {
                    const sid = world.pick(x, y, 1); if (!sid || core.pool.physical(sid)[10] !== 97) continue;
                    const normal = world.pick(x, y, 0), raw = core.pool.physical(sid), type = core.types[97];
                    const fields = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
                    return { sid, normal, normalType: normal ? core.pool.physical(normal)[10] : 0, flags1: type.flags1, flags2: type.flags2, mark: raw[40], owner: raw[34], worldX: fields.getFloat32(14, true), worldY: fields.getFloat32(18, true),
                        x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight };
                }
            }
            return null;
        });
        assert.ok(point, '실제 Ctrl 선택 가능한 지형'); console.info('실제 지형 선택', point); report.stages.push({ stage: 'TerrainPick', ...point });
        await page.keyboard.down('Control'); await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 }); await page.keyboard.up('Control');
        await page.waitForFunction((sid) => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.parameter === sid) && !root.node(token).expanding); }, point.sid);
        // Control+우클릭 뒤 열린 지형 메뉴의 토큰과 항목을 읽는다.
        const observed = await page.evaluate((sid) => {
            const app = window.netstorm, root = app._clientGump, token = Array.from(root.createState().entries).find((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.parameter === sid)), node = root.node(token);
            return { sid, selected: app._clientGameplay.selection.selected, token, rows: node.items.slice(0, node.itemCount).map((item) => ({ command: item.command, parameter: item.parameter, flags: item.flags })), phase: app._clientLocal.state().phase[0] };
        }, point.sid);
        report.stages.push({ stage: 'TerrainMenu', ...observed }); console.info('실제 지형 메뉴', observed); await page.screenshot({ path: path.join(output, 'Terrain-Menu.png') });
        if (process.argv[3] === '--terrain-delete') {
            // 지면 객체·다리·섬 수를 한 번에 세는 함수로, 삭제 전후 비교에 쓴다.
            const stats = () => page.evaluate(({ worldX, worldY }) => {
                const app = window.netstorm, session = app._campaignWorld.session(), objects = session.world().objects(), ground = objects.filter(({ object }) => object.type === 97), bytes = app._surfaceStorage.islands;
                return { ground: ground.length, targetPresent: ground.some(({ object }) => object.x === worldX && object.y === worldY), bridges: objects.filter(({ object }) => object.type === session.core().bridgeState.bridgeType).length, islands: new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(0, true), phase: app._clientLocal.state().phase[0] };
            }, point);
            // 삭제 전 통계를 남기고 지면 객체를 가리키는 Destroy 행이 있는지 확인한다.
            const before = await stats(), row = observed.rows.findIndex((item) => item.command === 0x03000015 && item.parameter === point.sid); assert.ok(row >= 0); assert.equal(before.targetPresent, true);
            await clickMenuRow(observed.token, row); await page.waitForFunction((sid) => { const raw = window.netstorm._campaignWorld.session().core().pool.physical(sid); return (raw[11] & 3) || raw[10] !== 97; }, point.sid);
            // 삭제 뒤 대상 지면만 없어지고 섬 수는 그대로인지 확인한다.
            const after = await stats(); assert.equal(after.targetPresent, false); assert.equal(after.ground, before.ground - 1); assert.equal(after.islands, before.islands); await page.screenshot({ path: path.join(output, 'Terrain-Deleted.png') });
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 삭제한 지형을 다른 이름으로 저장하려고 게임 메뉴의 Edit → Save as를 연다.
            const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, labels.indexOf('Save as...'));
            await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0); await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('DeletedTerrainCopy', { delay: 30 }); await page.keyboard.press('Enter'); await observe('DeletedTerrainCopy'); await leaveEditor('No'); await openMap('DeletedTerrainCopy');
            // 일반 지형은 Fort의 Territory로 재생성된다. 개별 지형 삭제의 영구 저장을 임의로 보장하지 않는다.
            const reopened = await stats(); assert.equal(reopened.targetPresent, true); assert.equal(reopened.ground, before.ground); assert.equal(reopened.islands, before.islands); report.stages.push({ stage: 'TerrainDeleteSavedReopen', before, after, reopened, point }); console.info('실제 지형 삭제 저장', { before, after, reopened }); await page.screenshot({ path: path.join(output, 'Terrain-Deleted-Reopened.png') });
        }
    } else if (['--island', '--island-drop', '--island-save'].includes(process.argv[3])) {
        // 섬 검사에서 TEST01을 열고 World 핸들과 원본 파일 바이트를 보관한다.
        await openMap('TEST01'); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        // 실제 메뉴→Add Island→Done을 두 번 반복해 같은 Session과 후보/참조 수 반납을 확인한다.
        for (let repeat = 0; repeat < (process.argv[3] === '--island' ? 2 : 1); repeat++) {
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 현재 게임 메뉴의 토큰과 항목 이름을 읽는다.
            const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; });
            // Edit 하위 메뉴를 열고 Add Island 항목을 고른다.
            const edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, labels.indexOf('Add Island'));
            await page.waitForFunction(() => { const root = window.netstorm._clientGump, node = root.node(root.lifetimeState().currentDialog); return node?.vtable === 0x50d308 && node.ready && root.node(node.layout.list).count === 21; });
            // 섬을 배치한 뒤의 World 객체를 종류별로 세어 관측한다.
            const observed = await page.evaluate(() => {
                const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), list = root.node(node.layout.list), bounds = root.collection().bounds(node.layout.done), rect = app.canvas.getBoundingClientRect();
                return { map: [node.currentImage.width(), node.currentImage.height()], choices: list.count, shapeSizes: Array.from(list.images, (token) => root.node(token).image.shape().length), phase: app._clientLocal.state().phase[0], dirty: node.interaction.dirty,
                    done: { x: rect.left + (bounds.left + bounds.right) * 0.5 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) * 0.5 * rect.height / app._layout.logicalHeight } };
            });
            assert.deepEqual(observed.map, [224, 224]); assert.equal(observed.phase, 4); assert.equal(observed.dirty, 0); assert.ok(observed.shapeSizes.every((size) => size > 40));
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            await page.screenshot({ path: path.join(output, 'Island-' + repeat + '.png') }); report.stages.push({ stage: 'IslandWindow', repeat, ...observed });
            if (process.argv[3] !== '--island') { await dropIslandThroughUi(); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved); }
            await page.mouse.click(observed.done.x, observed.done.y, { delay: 60 }); await page.waitForFunction(() => window.netstorm._clientGump.lifetimeState().currentDialog === 0);
        }
        if (process.argv[3] === '--island-save') {
            // 저장 형식으로 남을 객체와 제외되는 객체를 분류해 비교용 요약을 만드는 함수다.
            const contents = () => page.evaluate(() => {
                const app = window.netstorm, core = app._campaignWorld.session().core(), objects = [], excluded = {}, fractional = [];
                // 원문 saveFortObject의 raw+40 &9 제외와 F32→signed 정수 절삭을 적용해 저장 표현을 비교한다.
                for (const { sid, object } of app._campaignWorld.session().world().objects()) {
                    const flags = core.pool.physical(sid)[40]; if (flags & 9) { excluded[object.type] = (excluded[object.type] ?? 0) + 1; continue; }
                    const x = Math.trunc(Math.fround(object.x)) | 0, y = Math.trunc(Math.fround(object.y)) | 0;
                    if (x !== object.x || y !== object.y) fractional.push({ type: object.type, from: [object.x, object.y], saved: [x, y] });
                    objects.push([object.type, object.owner, x, y]);
                }
                const bytes = app._surfaceStorage.islands; return { islands: new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(0, true), objects: objects.sort(), bridges: objects.filter((row) => row[0] === core.bridgeState.bridgeType).length, excluded, fractional };
            });
            // 저장 전의 내용 요약을 남긴 뒤 게임 메뉴를 연다.
            const beforeSave = await contents(); await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 현재 게임 메뉴의 토큰과 항목 이름을 읽는다.
            const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; });
            // Edit → Save as를 골라 섬을 추가한 맵을 다른 이름으로 저장한다.
            const edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, labels.indexOf('Save as...'));
            await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0); await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('LiveIslandCopy', { delay: 40 }); await page.keyboard.press('Enter'); await observe('LiveIslandCopy');
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world, world), true); assert.equal(await page.evaluate(() => window.netstormHost.editorFiles.exists('d/LiveIslandCopy.fort')), true);
            // 저장본을 다시 열어 섬·다리 수와 객체 목록이 저장 전과 같은지 확인한다.
            await leaveEditor('No'); await openMap('LiveIslandCopy'); const afterOpen = await contents(); assert.equal(afterOpen.islands, beforeSave.islands); assert.equal(afterOpen.bridges, beforeSave.bridges); assert.deepEqual(afterOpen.objects, beforeSave.objects);
            report.stages.push({ stage: 'IslandSaveReopen', islands: afterOpen.islands, assets: afterOpen.objects.length, bridges: afterOpen.bridges, sameTypeOwnerStoredPositions: true, excludedBefore: beforeSave.excluded, excludedAfter: afterOpen.excluded, fractionalBefore: beforeSave.fractional, fractionalAfter: afterOpen.fractional, saved: path.join(dataRoot, 'CustomMaps', 'd', 'LiveIslandCopy.fort') });
            await page.screenshot({ path: path.join(output, 'Island-Saved-Reopened.png') });
        }
        await world.dispose();
    } else if (process.argv[3] === '--pickup') {
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), initial = await bridgeStats(); // 실제 픽셀과 같은 World/원본 파일을 보관한다.
        const source = await page.evaluate((sid) => { const app = window.netstorm, row = app._campaignWorld.session().world().objects().find((row) => row.sid === sid); return { ...row.object, camera: app._clientGameplay.camera().rendererView().pixels, rect: app.canvas.getBoundingClientRect().toJSON(), width: app._layout.logicalWidth, height: app._layout.logicalHeight, view: app._campaignWorld.mapView() }; }, point.sid);
        await page.keyboard.press('F8'); await page.waitForFunction(() => window.netstorm._campaignWorld.inputMode() === 1); await page.mouse.click(point.x, point.y, { delay: 60 });
        await page.waitForFunction(() => { const drop = window.netstorm._campaignWorld.session().cursorDropSettings(); return drop.lockDepth === 0 && drop.preview !== 0 && (drop.costFlags & 0x100); }); await page.screenshot({ path: path.join(output, 'Picked.png') });
        let destination = null, rejected = null; // 현재 실제 커서 판정으로만 유효/무효 후보를 고른다.
        // 원래 객체 주변의 실제 월드 칸을 화면으로 투영하고 자연 입력 프레임의 판정을 기다린다.
        for (const [dx, dy] of [[2, 0], [0, 2], [-2, 0], [0, -2], [3, 2], [-3, 2], [4, 0], [0, 4], [-4, 0], [0, -4], [5, 3], [-5, -3], [6, 0], [0, 6]]) {
            // 원래 위치 주변 후보 칸을 화면 픽셀로 바꾸고 화면 밖이면 건너뛴다.
            const [x, y] = projectCameraCoordinates(source.camera.x, source.camera.y, source.x + dx, source.y + dy); if (x <= source.view.left + 8 || x >= Math.min(source.view.right - 8, 750) || y <= source.view.top + 8 || y >= Math.min(source.view.bottom - 8, 550)) continue;
            // 후보 칸의 화면 점으로 마우스를 옮긴 뒤 3프레임이 지나 판정이 반영되게 한다.
            const target = { x: source.rect.left + x * source.rect.width / source.width, y: source.rect.top + y * source.rect.height / source.height }, frame = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.mouse.move(target.x, target.y); await page.waitForFunction((frame) => window.netstorm._gameClock.time().number >= frame + 3, frame);
            // 현재 커서 배치 판정의 좌표, 합법 여부, 미리보기, 잠금 깊이를 읽는다.
            const drop = await page.evaluate(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return { x: d.x, y: d.y, legal: d.legal, gump: d.legalGump, preview: d.preview, lock: d.lockDepth }; });
            report.stages.push({ stage: 'PlacementProbe', dx, dy, drop });
            if (!drop.gump && !drop.legal && !rejected) rejected = { target, drop }; if (!drop.gump && drop.legal && (Math.round(drop.x) !== source.x || Math.round(drop.y) !== source.y)) { destination = { target, drop }; if (rejected) break; }
        }
        assert.ok(destination, '실제 커서가 허용하는 다른 배치 위치');
        if (rejected) {
            await page.mouse.move(rejected.target.x, rejected.target.y); await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().legal === 0); await page.mouse.click(rejected.target.x, rejected.target.y, { delay: 60 });
            assert.equal(await page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().lockDepth), 0); report.stages.push({ stage: 'IllegalPlacementPreservedCursor', preview: rejected.drop.preview });
        }
        await page.mouse.move(destination.target.x, destination.target.y); await page.waitForFunction(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return d.legal !== 0 && d.legalGump === 0; }); await page.screenshot({ path: path.join(output, 'LegalPlacement.png') });
        await page.mouse.click(destination.target.x, destination.target.y, { delay: 60 });
        report.stages.push({ stage: 'AfterPlacementClick', drop: await page.evaluate(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return { lock: d.lockDepth, preview: d.preview, flags: d.inputFlags, legal: d.legal, x: d.x, y: d.y }; }) });
        await page.waitForFunction(() => { const d = window.netstorm._campaignWorld.session().cursorDropSettings(); return d.lockDepth > 0 && d.preview === 0; });
        // 배치 뒤 객체가 종류·소유자를 유지한 채 옮겨졌고 다리 수가 그대로인지 확인한다.
        await observe('TEST01'); const placed = await page.evaluate((sid) => window.netstorm._campaignWorld.session().world().objects().find((row) => row.sid === sid)?.object, point.sid), after = await bridgeStats(); assert.ok(placed); assert.equal(placed.type, source.type); assert.equal(placed.owner, source.owner); assert.notDeepEqual([placed.x, placed.y], [source.x, source.y]); assert.equal(after.rows.length, initial.rows.length); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
        const bridgeSnapshot = () => page.evaluate(() => { const session = window.netstorm._campaignWorld.session(), type = session.core().bridgeState.bridgeType; return session.world().objects().filter(({ object }) => object.type === type).map(({ object }) => [object.owner, object.x, object.y, object.frame]).sort(); }); // 재적재 때 SID 재배정은 허용하고 모든 다리의 소유자/좌표/프레임을 보존한다.
        // 저장 비교를 위해 다리 객체 상태를 남긴 뒤 게임 메뉴를 연다.
        const before = await bridgeSnapshot(); await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
        // 삭제한 지형을 다른 이름으로 저장하려고 게임 메뉴의 Edit → Save as를 연다.
        const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, labels.indexOf('Save as...')); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
        await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('MovedBridgeCopy', { delay: 30 }); await page.keyboard.press('Enter'); await observe('MovedBridgeCopy'); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world, world), true);
        await leaveEditor('No'); await openMap('MovedBridgeCopy'); assert.deepEqual(await bridgeSnapshot(), before); report.stages.push({ stage: 'MovedBridgeSavedReopened', sid: point.sid, original: source, placed, bridges: before.length, allBridgeOwnerPositionsFramesEqual: true }); await page.screenshot({ path: path.join(output, 'Moved-Reopened.png') }); await world.dispose();
    } else if (['--objects-discover', '--objects'].includes(process.argv[3])) {
        await openMap('TEST01');
        // 화면에서 실제로 선택되는 객체와 그 화면 점을 종류별로 모은다.
        const points = await page.evaluate(() => {
            const app = window.netstorm, world = app._campaignWorld, core = world.session().core(), view = world.mapView(), rect = app.canvas.getBoundingClientRect(), points = new Map(); // 현재 화면에서 실제 hit 가능한 객체만 모은다.
            // 메뉴와 생산 패널을 뺀 지도 픽셀을 검사하며 객체의 위치/선택을 쓰지 않는다.
            for (let y = view.top + 8; y < Math.min(view.bottom - 8, 550); y += 5) {
                // 같은 객체의 첫 실제 화면점만 기록한다.
                for (let x = view.left + 8; x < Math.min(view.right - 8, 750); x += 5) {
                    const sid = world.pick(x, y, 0); if (!sid) continue;
                    const raw = core.pool.physical(sid); if (raw[10] === core.bridgeState.bridgeType || (raw[11] & 3)) continue;
                    if (!points.has(raw[10])) points.set(raw[10], { sid, type: raw[10], owner: raw[34], extra: raw[40], x: rect.left + x * rect.width / app._layout.logicalWidth, y: rect.top + y * rect.height / app._layout.logicalHeight });
                }
            }
            return Array.from(points.values());
        });
        // 각 실제 객체 메뉴를 열어 TYPE별 명령과 도움말/소유자 항목을 관측한다.
        for (let point of points) {
            point = await currentObjectPoint(point); assert.ok(point, '현재 실제 TYPE 메뉴 대상');
            if (await page.evaluate(() => window.netstorm._campaignWorld.inputMode() !== 0)) { await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 }); await page.waitForFunction(() => window.netstorm._campaignWorld.inputMode() === 0); }
            await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
            // 이전 메뉴/애니메이션을 새 클릭의 결과로 읽지 않고 현재 TYPE 도움말이 실제 게시될 때까지 기다린다.
            await page.waitForFunction((type) => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && !root.node(token).expanding && root.node(token)?.items?.some((item) => item.command === 0x02000017 && item.parameter === type)); }, point.type);
            // 객체 메뉴가 뜬 뒤 현재 열린 메뉴들의 항목 명령·인자·글자를 모두 읽는다.
            const menus = await page.evaluate(() => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).filter((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items).map((token) => ({ token, items: root.node(token).items.slice(0, root.node(token).itemCount).map((item) => ({ command: item.command, parameter: item.parameter, flags: item.flags, text: item.text })) })); });
            const selection = await page.evaluate(() => { const app = window.netstorm; return { selected: app._clientGameplay.selection.selected, mode: app._clientGameplay.selection.mode, owner: app._clientGameplay.player.battleOwner, template: app._clientGameplay.player.templateOwner }; }); // 실제 메뉴 앞의 선택/owner 전처리도 함께 기록한다.
            report.stages.push({ ...point, name: TYPE_LOAD_ORDER[point.type - 70] || 'builtin', menus, selection });
            if (process.argv[3] === '--objects') {
                assert.ok(menus.flatMap((menu) => menu.items).some((item) => item.command === 0x02000017 && item.parameter === point.type), '실제 TYPE 도움말 ' + point.type);
                assert.equal(selection.template, 1); if (point.owner) assert.equal(selection.owner, point.owner);
                await page.screenshot({ path: path.join(output, 'Object-' + point.type + '-Menu.png') });
            }
            await page.keyboard.press('Escape'); await page.waitForFunction(() => { const root = window.netstorm._clientGump; return !Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === 0x02000017)); });
        }
        if (process.argv[3] === '--objects') {
            const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))); // 저장 전 원본 사용자 사본과 같은 Session을 빌린다.
            // 관측용 wrapper는 원래 명령/큐의 인자·반환·this를 그대로 유지하고 UI에서 선택된 명령만 기록한다.
            await page.evaluate(() => {
                const app = window.netstorm, trace = [], original = app._runDialogCommand, queue = app._clientInputQueue, push = queue.pushCommand; app._editorOwnerTrace = trace;
                app._runDialogCommand = function (...args) { trace.push({ kind: 'dialog', command: args[0], selected: app._clientGameplay.selection.selected }); return original.apply(this, args); };
                queue.pushCommand = function (...args) { trace.push({ kind: 'queue', args, selected: app._clientGameplay.selection.selected }); return push.apply(this, args); };
                const input = app._clientGump.input(), route = input.route; // 같은 실제 Gump 우선 전달의 처리 여부만 관측한다.
                input.route = function (...args) { const result = route.apply(this, args); if ((args[0] & 0x03ffffff) === 0x020000cc) trace.push({ kind: 'gump', args, result, selected: app._clientGameplay.selection.selected }); return result; };
                const world = app._campaignWorld.session().world(), owner = world.setAssetOwner, pool = app._campaignWorld.session().core().pool; // 실제 가상 소유자 호출의 앞뒤 BYTE만 관측한다.
                world.setAssetOwner = function (...args) { const before = pool.physical(args[0])[34], result = owner.apply(this, args); if (before !== pool.physical(args[0])[34]) trace.push({ kind: 'owner', args, before, after: pool.physical(args[0])[34], frame: app._gameClock.time().number }); return result; };
            });
            // 현재 TYPE의 실제 메뉴 항목을 열고 저장된 Gump 좌표로 누른다.
            const chooseObjectCommand = async (point, command) => {
                // 비행 유닛의 애니메이션은 최초 hit 가장자리를 벗어난다. 같은 SID의 현재 실제 hit들 중 중심에 가까운 점을 다시 고른다.
                point = await currentObjectPoint(point);
                assert.ok(point, '현재 화면의 실제 명령 대상');
                // 이동 가능한 유닛의 활성 이동 강조는 원문 우클릭이 먼저 취소한다. 다음 우클릭으로 해당 객체 메뉴를 연다.
                if (await page.evaluate(() => window.netstorm._campaignWorld.inputMode() !== 0)) { await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 }); await page.waitForFunction(() => window.netstorm._campaignWorld.inputMode() === 0); }
                await page.mouse.move(point.x, point.y); let opened = false; // 이동 강조를 취소한 뒤에는 포인터를 다시 움직이지 않고 실제 우클릭만 반복한다.
                // 원문 우클릭의 이동/선택 취소와 메뉴 열기를 최대 세 사건으로 구별한다.
                for (let attempt = 0; attempt < 3 && !opened; attempt++) {
                    await page.mouse.down({ button: 'right' }); await page.mouse.up({ button: 'right' });
                    try {
                        await page.waitForFunction(({ sid, command }) => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && !root.node(token).expanding && root.node(token)?.items?.some((item) => item.command === 0x03000015 && item.parameter === sid) && root.node(token).items.some((item) => item.command === command)); }, { sid: point.sid, command }, { timeout: 2000 }); opened = true;
                    } catch (error) { if (!error.message.includes('Timeout')) throw error; }
                }
                assert.equal(opened, true, '현재 SID의 실제 우클릭 메뉴');
                const menu = await page.evaluate(({ sid, command }) => { const root = window.netstorm._clientGump, token = Array.from(root.createState().entries).find((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === 0x03000015 && item.parameter === sid) && root.node(token).items.some((item) => item.command === command)); return { token, row: root.node(token).items.findIndex((item) => item.command === command) }; }, { sid: point.sid, command });
                await page.screenshot({ path: path.join(output, 'Object-' + point.type + '-Command.png') }); await clickMenuRow(menu.token, menu.row);
            };
            const owned = points.find((point) => TYPE_LOAD_ORDER[point.type - 70] === 'rainBalloon'), victim = points.find((point) => TYPE_LOAD_ORDER[point.type - 70] === 'residence'); // 운반 유닛의 소유자 변경과 건물 삭제를 실제 UI로 검증한다.
            assert.ok(owned && victim); assert.notEqual(owned.owner, 0);
            // 선행 좌클릭 없이2→1→0→1→2를 적용한다. 원문 Fort reader가 owner0을1로 정규화하므로 저장 보존은 유효한 owner2로 검사한다.
            for (const [label, target] of [['Computer #1', 2], ['Human Player', 1], ['No Owner', 0], ['Human Player', 1], ['Computer #1', 2]]) {
                await chooseObjectCommand(owned, 0x02000095); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.controlPoint('No Owner')));
                assert.equal(await page.evaluate(() => window.netstorm._clientGameplay.selection.selected), owned.sid);
                await clickLabel(label); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
                await page.waitForFunction(({ sid, target }) => window.netstorm._campaignWorld.session().core().pool.physical(sid)[34] === target, { sid: owned.sid, target }, { timeout: 15000 });
                report.stages.push({ stage: 'OwnerApplied', target: owned.sid, owner: target });
            }
            report.ownerTrace = await page.evaluate(() => window.netstorm._editorOwnerTrace);
            await chooseObjectCommand(victim, 0x03000015); await page.waitForFunction((sid) => Boolean(window.netstorm._campaignWorld.session().core().pool.physical(sid)[11] & 3), victim.sid);
            await observe('TEST01'); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            // 삭제 때 생기는 임시 particlePlaceHolder와 동적 프레임을 빼고 실제 맵 자산의 TYPE/소유자/좌표를 비교한다.
            const snapshot = () => page.evaluate((transient) => Array.from(window.netstorm._campaignWorld.session().world().objects(), ({ object }) => object).filter((object) => object.type !== transient).map((object) => [object.type, object.owner, object.x, object.y]).sort(), 70 + TYPE_LOAD_ORDER.indexOf('particlePlaceHolder'));
            // 편집 결과 비교를 위해 저장 전의 맵 객체 목록을 남긴다.
            const before = await snapshot();
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 삭제한 지형을 다른 이름으로 저장하려고 게임 메뉴의 Edit → Save as를 연다.
            const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; }), edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
            await clickMenuRow(edit, labels.indexOf('Save as...')); await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
            await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('EditedObjectsCopy', { delay: 30 }); await page.keyboard.press('Enter');
            // 다른 이름으로 저장한 뒤 다시 열어 객체 목록이 편집 직후와 같은지 확인한다.
            await observe('EditedObjectsCopy'); await leaveEditor('No'); await openMap('EditedObjectsCopy'); const after = await snapshot(); assert.deepEqual(after, before);
            report.stages.push({ stage: 'NonBridgeSavedReopened', ownerChanged: owned, destroyed: victim, objects: after.length, allTypeOwnerPositionsEqual: true }); await page.screenshot({ path: path.join(output, 'Objects-Reopened.png') }); await world.dispose();
        }
    } else if (process.argv[3] === '--startup') {
        // 최근 체크포인트를 만들고 TEST01을 연 뒤 State1 시작 창을 닫는다.
        const entry = await writeRecentCheckpoint(); await openMap('TEST01'); await dismissStartup(entry, 'State1');
        // 편집기를 나가며 다시 체크포인트를 만들고 State3 창을 닫는다.
        const exit = await writeRecentCheckpoint(); await leaveEditor('No', true); await dismissStartup(exit, 'State3');
    } else if (process.argv[3] === '--destroy') {
        // 파괴 검사에서 자기 다리의 화면 점, World 핸들, 파괴 전 상태, 원본 파일 바이트를 준비한다.
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), before = await destroySnapshot(point.sid), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        // 실제 우클릭으로 Hard를 적용하고 같은 단단한 다리의 Destroy를 고른다. 모델/상태를 직접 바꾸지 않는다.
        for (const [label, command] of [['Hard', 0x02000127], ['Destroy', 0x03000015]]) {
            await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
            await page.waitForFunction(({ sid, command }) => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid) && !root.node(token).expanding); }, { sid: point.sid, command });
            // 우클릭으로 열린 메뉴에서 해당 명령이 이 객체를 가리키는 행을 찾는다.
            const menu = await page.evaluate(({ sid, command }) => { const root = window.netstorm._clientGump, token = Array.from(root.createState().entries).find((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid)); return { token, row: root.node(token).items.findIndex((item) => item.command === command && item.parameter === sid) }; }, { sid: point.sid, command });
            await page.screenshot({ path: path.join(output, 'Destroy-' + label + '-Menu.png') }); await clickMenuRow(menu.token, menu.row);
            if (label === 'Hard') {
                await page.waitForFunction((sid) => { const core = window.netstorm._campaignWorld.session().core(), raw = core.pool.physical(sid), frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); return (core.frames[raw[10]].codes[frame].flags & 0x40) !== 0; }, point.sid);
                await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction((sid) => window.netstorm._clientGameplay.selection.selected === sid, point.sid); await page.screenshot({ path: path.join(output, 'Destroy-HardSelected.png') });
            }
        }
        await page.waitForFunction((sid) => { const core = window.netstorm._campaignWorld.session().core(), raw = core.pool.physical(sid); return (raw[11] & 3) || raw[10] !== core.bridgeState.bridgeType; }, point.sid);
        // 삭제 뒤 40프레임이 흐르도록 기다리기 위한 시작 프레임 번호다.
        const first = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 40, first);
        // 파괴 후 다리가 하나 줄고 선택·메뉴·State가 정상인지 확인한다.
        const after = await destroySnapshot(point.sid); assert.equal(after.bridges, before.bridges - 1); assert.equal(after.target.activeBridge, false); assert.equal(after.selected, 0); assert.equal(after.menus, 0); assert.equal(after.phase, 4); assert.equal(after.next, 0);
        assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
        report.stages.push({ before, after, sid: point.sid }); await page.screenshot({ path: path.join(output, 'Destroyed.png') });
        await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
        // 현재 게임 메뉴의 토큰과 항목 이름을 읽는다.
        const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; });
        // Edit → Save as를 골라 섬을 추가한 맵을 다른 이름으로 저장한다.
        const edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, labels.indexOf('Save as...'));
        await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0); await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('DeletedBridgeCopy', { delay: 30 }); await page.keyboard.press('Enter');
        await observe('DeletedBridgeCopy'); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world, world), true); await leaveEditor('No'); await openMap('DeletedBridgeCopy');
        // 저장본을 다시 연 뒤에도 다리 수와 State가 같고 World가 새로 만들어졌는지 확인한다.
        const reopened = await destroySnapshot(point.sid); assert.equal(reopened.bridges, after.bridges); assert.equal(reopened.phase, 4); assert.equal(reopened.next, 0); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld !== world, world), true);
        report.stages.push({ stage: 'SavedDeletionReopened', bridges: reopened.bridges, phase: reopened.phase, next: reopened.next, frame: reopened.frame }); await page.screenshot({ path: path.join(output, 'Destroyed-Reopened.png') }); await world.dispose();
    } else if (process.argv[3] === '--owner') {
        // 소유자 변경 검사에서 다리의 화면 점, World 핸들, 원본 파일 바이트를 준비한다.
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction((sid) => window.netstorm._clientGameplay.selection.selected === sid, point.sid);
        await openBridgeOwner(point); await page.screenshot({ path: path.join(output, 'OwnerChoices.png') }); await clickLabel('Cancel'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
        assert.equal(await page.evaluate((sid) => window.netstorm._campaignWorld.session().core().pool.physical(sid)[34], point.sid), point.owner);
        // 같은 다리를 매번 실제 선택한 뒤 원문 Html 메뉴/No Owner 단추로2→1→0을 적용한다.
        for (const [label, target, local] of [['Computer #1', 2, 2], ['Human Player', 1, 1], ['No Owner', 0, 1]]) {
            await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction((sid) => window.netstorm._clientGameplay.selection.selected === sid, point.sid); // 후속 UI가 선택을 정리했어도 실제 왼쪽 클릭으로 다음 입력 대상을 다시 고른다.
            await openBridgeOwner(point); await clickLabel(label); await page.waitForFunction(({ sid, target, local }) => { const app = window.netstorm; return app._campaignWorld.session().core().pool.physical(sid)[34] === target && app._clientGameplay.player.battleOwner === local; }, { sid: point.sid, target, local });
            // 소유자를 바꾼 뒤 선택·소유자·프레임·State 값을 읽어 검증한다.
            const observed = await page.evaluate((sid) => { const app = window.netstorm, core = app._campaignWorld.session().core(), raw = core.pool.physical(sid); return { selected: app._clientGameplay.selection.selected, owner: raw[34], local: app._clientGameplay.player.battleOwner, templateOwner: app._clientGameplay.player.templateOwner, frame: new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true), phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], gameFrame: app._gameClock.time().number }; }, point.sid);
            assert.equal(observed.templateOwner, 1); assert.equal(observed.frame, point.frame); assert.equal(observed.phase, 4); assert.equal(observed.next, 0);
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            report.stages.push({ label, ...observed }); await page.screenshot({ path: path.join(output, 'Owner-' + target + '.png') });
        }
        await world.dispose();
    } else if (process.argv[3] === '--single-bridge') {
        // 단일 다리 검사에서 다리 화면 점, World 핸들, 초기 다리 통계, 원본 파일 바이트를 준비한다.
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point, '실제 화면의 자기 다리'); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), initial = await bridgeStats(), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        // 실제 다리 우클릭 메뉴의 세 항목을 마우스로 고른다. 큐/선택/프레임을 직접 쓰지 않는다.
        for (const [label, command, expected] of [['Hard', 0x02000127, 0x40], ['Cracked', 0x02000125, 0x20], ['Normal', 0x02000126, 0]]) {
            await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
            await page.waitForFunction(({ sid, command }) => { const app = window.netstorm, root = app._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid) && !root.node(token).expanding); }, { sid: point.sid, command });
            // 우클릭 메뉴에서 명령에 해당하는 행과 메뉴 항목의 대상·비활성 여부를 읽는다.
            const menu = await page.evaluate(({ sid, command }) => { const root = window.netstorm._clientGump, token = Array.from(root.createState().entries).find((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid)); const node = root.node(token); return { token, row: node.items.findIndex((item) => item.command === command && item.parameter === sid), object: node.object, items: node.items.slice(0, node.itemCount).filter((item) => item.command >= 0x02000125 && item.command <= 0x02000127).map((item) => ({ command: item.command, sid: item.parameter, disabled: Boolean(item.flags & 0x200) })) }; }, { sid: point.sid, command });
            assert.equal(menu.items.length, 3); assert.ok(menu.items.every((item) => item.sid === point.sid && !item.disabled)); await page.screenshot({ path: path.join(output, 'Single-' + label + '-Menu.png') }); await clickMenuRow(menu.token, menu.row);
            await page.waitForFunction(({ sid, expected }) => { const core = window.netstorm._campaignWorld.session().core(), raw = core.pool.physical(sid), frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); return (core.frames[raw[10]].codes[frame].flags & 0x60) === expected; }, { sid: point.sid, expected });
            // 명령 적용 뒤 대상 다리가 남아 있고 State가 정상인지 통계를 읽어 확인한다.
            const after = await bridgeStats(), target = after.rows.find((row) => row.sid === point.sid); assert.ok(target); assert.equal(after.phase, 4); assert.equal(after.next, 0);
            assert.deepEqual(after.rows.filter((row) => row.sid !== point.sid).map((row) => [row.sid, row.frame]), initial.rows.filter((row) => row.sid !== point.sid).map((row) => [row.sid, row.frame]));
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            report.stages.push({ label, sid: point.sid, menu, target, otherBridges: after.rows.length - 1, phase: after.phase, next: after.next, gameFrame: after.frame }); await page.screenshot({ path: path.join(output, 'Single-' + label + '.png') });
        }
        await world.dispose();
    } else if (process.argv[3] === '--primary') {
        // 기본 다리 검사에서 다리 화면 점, World 핸들, 원본 파일 바이트를 준비한다.
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point, '실제 화면의 자기 보통 다리'); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        // 일반 클릭과 실제 Control 키+마우스만 사용한다. 선택/프레임/상태는 자연 입력 루프가 갱신한다.
        for (const [label, expected] of [['NormalSelect', 0], ['CtrlHard', 0x40], ['CtrlCracked', 0x20], ['CtrlNormal', 0]]) {
            if (label !== 'NormalSelect') await page.keyboard.down('Control');
            await page.mouse.click(point.x, point.y, { delay: 60 }); if (label !== 'NormalSelect') await page.keyboard.up('Control');
            await page.waitForFunction(({ sid, expected }) => { const app = window.netstorm, core = app._campaignWorld.session().core(), raw = core.pool.physical(sid), frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); return app._clientGameplay.selection.selected === sid && (core.frames[raw[10]].codes[frame].flags & 0x60) === expected; }, { sid: point.sid, expected });
            // 소유자를 바꾼 뒤 선택·소유자·프레임·State 값을 읽어 검증한다.
            const observed = await page.evaluate((sid) => { const app = window.netstorm, core = app._campaignWorld.session().core(), raw = core.pool.physical(sid); return { selected: app._clientGameplay.selection.selected, owner: raw[34], local: app._clientGameplay.player.battleOwner, templateOwner: app._clientGameplay.player.templateOwner, redraw: app._clientKencloud.worldRedraw().value, frame: new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true), phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], gameFrame: app._gameClock.time().number }; }, point.sid);
            assert.equal(observed.owner, point.owner); assert.equal(observed.local, point.owner); assert.equal(observed.templateOwner, 1); assert.equal(observed.phase, 4); assert.equal(observed.next, 0); if (label === 'NormalSelect') assert.equal(observed.frame, point.frame);
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            report.stages.push({ label, ...observed }); await page.screenshot({ path: path.join(output, label + '.png') });
        }
        await world.dispose();
    } else if (process.argv[3] === '--bridge') {
        // 전체 다리 검사에서 World 핸들, 파일 바이트, 적용 전 다리 통계를 준비한다.
        await openMap('TEST01'); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))); let before = await bridgeStats();
        assert.ok(before.rows.length > 0);
        // 실제 Edit 하위 메뉴의 Hard→Normal→Cracked를 마우스로 선택한다. 명령/프레임을 직접 실행하지 않는다.
        for (const label of ['Hard', 'Normal', 'Cracked']) {
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            // 현재 게임 메뉴의 토큰과 항목 이름을 읽는다.
            const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; });
            // 게임 메뉴의 Edit 하위 메뉴를 열고 행 이름을 읽는다.
            const edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), editRows = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
            // Set All Bridge 하위 메뉴를 열고 선택 가능한 항목 이름을 읽는다.
            const bridge = await clickMenuRow(edit, editRows.indexOf('Set All Bridge')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), bridge);
            // 강도 항목을 고른 뒤 40프레임이 흐를 때까지 기다린다.
            await clickMenuRow(bridge, labels.indexOf(label)); const selected = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 40, selected);
            // 다리 수와 빈 칸 수, State는 그대로이고 다리 값만 바뀌었는지 확인한다.
            const after = await bridgeStats(); assert.equal(after.rows.length, before.rows.length); assert.equal(after.free, before.free); assert.equal(after.phase, 4); assert.equal(after.next, 0); assert.notDeepEqual(after.rows, before.rows);
            if (label === 'Hard') assert.ok(after.rows.every((row) => (row.flags & 0x40) && row.life === 0)); // 자연40프레임의 다른 소비자도 공유 난수를 쓰므로 명령 단독 난수 계약은 제품 집중 검사에서 대조한다.
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            report.stages.push({ label, ...after }); await page.screenshot({ path: path.join(output, 'Bridge-' + label + '.png') }); before = after;
        }
        await world.dispose();
    } else {
    await openMap('TEST01');
    // 같은 실제 기존 World를 저장 전/후와 재열기 뒤에 비교한다.
    const originalWorld = await page.evaluateHandle(() => window.netstorm._campaignWorld);
    // 실제 화면 메뉴 버튼→Edit→Save as로 같은 제품 명령을 선택한다. 명령을 직접 호출하지 않는다.
    await page.locator('[data-netstorm="game-menu-button"]').click();
    await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
    // 현재 게임 메뉴 바의 토큰과 항목 이름을 읽는다.
    const bar = await page.evaluate(() => { const current = window.netstorm._campaignProduction.ui.gameMenu(); return { token: current.token(), rows: current.labels(current.token()) }; });
    assert.deepEqual(bar.rows, ['Game', 'Edit', 'View', 'Options', 'About']);
    // 메뉴 바의 Edit 항목을 눌러 하위 메뉴를 연다.
    const edit = await clickMenuRow(bar.token, bar.rows.indexOf('Edit'));
    // Edit 하위 메뉴의 항목 이름을 읽어 기대 목록과 비교한다.
    const rows = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
    assert.deepEqual(rows, ['Save as...', 'Add Island', 'Scenario...', 'Set All Bridge']); await page.screenshot({ path: path.join(output, 'EditorMenus.png') });
    await clickMenuRow(edit, rows.indexOf('Save as...'));
    await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
    await page.screenshot({ path: path.join(output, 'SaveAsDialog.png') });
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift');
    await page.keyboard.type('LiveSavedCopy', { delay: 40 }); await page.keyboard.press('Enter');
    await observe('LiveSavedCopy');
    report.sameWorldOnSave = await page.evaluate((world) => window.netstorm._campaignWorld === world, originalWorld); assert.equal(report.sameWorldOnSave, true);
    assert.equal(await page.evaluate(() => window.netstormHost.editorFiles.exists('d/LiveSavedCopy.fort')), true);
    await page.screenshot({ path: path.join(output, 'SaveAsBeforeReload.png') });
    await page.evaluate(() => window.netstorm._runScriptCommand({ name: 'ReadFort', argument: 'LiveSavedCopy' })); await observe('LiveSavedCopy');
    report.newWorldOnReload = await page.evaluate((world) => window.netstorm._campaignWorld !== world, originalWorld); assert.equal(report.newWorldOnReload, true); await originalWorld.dispose();
    // 확인 창에서 취소할 때 비교할 저장 파일 바이트와 현재 World 핸들을 보관한다.
    const beforeNo = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/LiveSavedCopy.fort'))), currentWorld = await page.evaluateHandle(() => window.netstorm._campaignWorld);
    await leaveEditor('Cancel'); report.sameWorldOnCancel = await page.evaluate((world) => window.netstorm._campaignWorld === world, currentWorld); assert.equal(report.sameWorldOnCancel, true); await currentWorld.dispose();
    await leaveEditor('No'); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/LiveSavedCopy.fort'))), beforeNo);
    await openMap('LiveSavedCopy'); await leaveEditor('Yes'); await openMap('LiveSavedCopy');
    // 실제 새 맵도 목록 단추와 이름 키 입력으로 만들고, 저장 복귀 뒤 목록에서 다시 연다.
    await leaveEditor('No'); await clickLabel('Edit'); await clickLabel('Create New Map');
    await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift');
    await page.keyboard.type('LiveExitFresh', { delay: 40 }); await page.keyboard.press('Enter'); await observe('LiveExitFresh');
    await closeInitialIslandDialog(); await leaveEditor('Yes'); await openMap('LiveExitFresh'); await closeInitialIslandDialog(); await leaveEditor('No');
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.requests.filter((url) => /^https?:/iu.test(url)), []);
    console.log(JSON.stringify({ stages: report.stages, errors: report.errors, consoleErrors: report.consoleErrors }, null, 2));
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1;
    if (['--island-drop', '--island-save'].includes(process.argv[3]) && page && !page.isClosed()) report.islandFailure = await page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump, node = root.node(root.lifetimeState().currentDialog), bytes = app._surfaceStorage.islands;
        return { islands: new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(0, true), revision: app._clientGameplay.mapRevision().value, dialog: root.lifetimeState().currentDialog, focus: root.lifetimeState().focus,
            drag: node?.interaction.drag, record: node ? Array.from(node.interaction.record) : null, color: node?.interaction.drag ? root.node(node.interaction.drag)?.colorMode : null, ready: node?.ready, dirty: node?.interaction.dirty, pointer: { ...app._input.pointer }, frame: app._gameClock.time().number };
    }).catch(() => null);
    if (page && !page.isClosed()) report.ownerTrace = await page.evaluate(() => window.netstorm?._editorOwnerTrace).catch(() => null);
    if (page && !page.isClosed()) report.nativeFailure = await page.evaluate(() => { const app = window.netstorm, state = app?._clientLocal?.state(); return { state: app?.state, phase: state?.phase[0], next: state?.next[0], current: state?.current[0], world: Boolean(app?._campaignWorld), fort: app?._clientFort?.current(), editor: app?._clientGameplay?.world.editor, queue: app?._clientInputQueue?.peek(), frame: app?._gameClock?.time().number, dialog: Boolean(app?._mainMenu?.dialog) }; }).catch(() => null);
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
    console.error(report.failure);
} finally {
    if (application) {
        // 실제 편집 창을 반납할 때 종료 지연과 프로세스 잔류를 함께 기록한다.
        const child = application.process(), start = Date.now();
        await application.close().catch((error) => { report.closeError = String(error); process.exitCode = 1; });
        report.exit = { ms: Date.now() - start, code: child.exitCode };
        if (child.exitCode !== 0) process.exitCode = 1;
    }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
}
