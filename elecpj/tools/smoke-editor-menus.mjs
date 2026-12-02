// 실제 Electron 창의 Save as·재열기·Game ▸ Main Menu의 Cancel/No/Yes 복귀를 검사한다. 실행 전 AGENTS.md의 창 실행 규칙을 적용한다.
// 사용: node elecpj/tools/smoke-editor-menus.mjs [결과 폴더]. 사용자 파일은 해당 폴더의 별도 UserData에만 쓴다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { savedStateImage, putSavedDword } from '../tests/saved-state-read-support.mjs';

// 기존 개발 설치의 Electron/Playwright와 실제 제품 진입점을 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'editor-menus-' + Date.now())), dataRoot = path.join(output, 'UserData');
const report = { errors: [], consoleErrors: [], requests: [], stages: [], output }; // 실제 페이지 오류/요청과 두 번의 설치 결과만 기록한다.
let application, page; // 마지막 반납과 실패 화면에 같은 실제 창을 사용한다.
fs.mkdirSync(output, { recursive: true });
// 교차 검사는 직전 실제 cpppj 실행의 입력/저장본을 독립 사용자 경로로 복사한다. 원본과 CPP 결과는 덮어쓰지 않는다.
const crossReport = process.argv[3] === '--cross' ? JSON.parse(fs.readFileSync(path.resolve(process.argv[4]), 'utf8')) : null;
if (crossReport) {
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

// 실제 Edit 목록을 페이지별로 읽고 목표 맵을 마우스로 선택한다. 명령/State를 직접 호출하지 않는다.
async function openMap(name) {
    await clickLabel('Edit'); let selected = null;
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
    const state = await page.evaluate(() => { const app = window.netstorm; return { choice: null, world: Boolean(app._campaignWorld), borrowed: app._surfaceStorage.borrowed, phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], fort: app._clientFort.current(), pending: app._clientFort.pending(), editor: app._clientGameplay.world.editor, guide: Boolean(app._clientGuide.current()), firstMenu: app._firstMenuPending, worldBound: app._campaignProduction.worldBound, musicBattle: app._clientSceneMusicState.battle, sceneDriver: Boolean(app._sceneMusic) }; });
    state.choice = choice; report.stages.push(state); assert.equal(state.borrowed, false); assert.equal(state.fort, ''); if (!startup) assert.equal(state.pending, ''); assert.equal(state.next, 0); assert.equal(state.guide, false); assert.equal(state.worldBound, false); assert.equal(state.musicBattle, 0); assert.equal(state.sceneDriver, false);
    await page.screenshot({ path: path.join(output, 'MainMenu-' + choice + '.png') });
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
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => { report.errors.push(error.stack ?? error.message); console.error('실제 페이지 오류', error.stack ?? error.message); });
    page.on('console', (message) => { if (message.type() === 'error') { report.consoleErrors.push(message.text()); console.error('실제 console 오류', message.text()); } });
    page.on('request', (request) => report.requests.push(request.url()));
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.goto('netstorm-app://game/index.html?lang=english&aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    if (crossReport) {
        // SID 재배정은 허용하되 모든 실제 객체의 TYPE/owner/float32 위치와 다리 프레임을 비교한다.
        for (const [name, label] of [['ElectronCross', 'opened'], ['CppCross', 'reopened']]) {
            await openMap(name);
            const actual = await page.evaluate(() => {
                const core = window.netstorm._campaignWorld.session().core(), objects = [], bridges = [];
                // CPP Report와 같은 실제 World의 살아 있는 자산 조회를 사용한다. ProcessForm의 겹치는 바이트를 좌표로 해석하지 않는다.
                for (const { object } of window.netstorm._campaignWorld.session().world().objects()) {
                    objects.push([object.type, object.owner, object.x, object.y]); if (object.type === core.bridgeState.bridgeType) bridges.push([object.owner, object.x, object.y, object.frame]);
                }
                return { objects, bridges };
            });
            const expected = crossReport.worlds[label], raw = Object.values(expected.rawObjects), bridge = Object.values(expected.objects).filter((row) => row[0] === 'bridge');
            assert.deepEqual(actual.objects.sort(), raw.map((row) => [Number(row[0]), Number(row[1]), Math.fround(Number(row[3])), Math.fround(Number(row[4]))]).sort());
            assert.deepEqual(actual.bridges.sort(), bridge.map((row) => [Number(row[1]), Number(row[5]), Number(row[6]), Number(row[7])]).sort());
            report.stages.push({ stage: 'CppCrossEqual', name, objects: actual.objects.length, bridges: actual.bridges.length, allTypeOwnerPositionsEqual: true, allBridgeFramesEqual: true });
            await page.screenshot({ path: path.join(output, name + '-Equal.png') }); await leaveEditor('No');
        }
    } else if (process.argv[3] === '--startup') {
        const entry = await writeRecentCheckpoint(); await openMap('TEST01'); await dismissStartup(entry, 'State1');
        const exit = await writeRecentCheckpoint(); await leaveEditor('No', true); await dismissStartup(exit, 'State3');
    } else if (process.argv[3] === '--destroy') {
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), before = await destroySnapshot(point.sid), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        // 실제 우클릭으로 Hard를 적용하고 같은 단단한 다리의 Destroy를 고른다. 모델/상태를 직접 바꾸지 않는다.
        for (const [label, command] of [['Hard', 0x02000127], ['Destroy', 0x03000015]]) {
            await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
            await page.waitForFunction(({ sid, command }) => { const root = window.netstorm._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid) && !root.node(token).expanding); }, { sid: point.sid, command });
            const menu = await page.evaluate(({ sid, command }) => { const root = window.netstorm._clientGump, token = Array.from(root.createState().entries).find((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid)); return { token, row: root.node(token).items.findIndex((item) => item.command === command && item.parameter === sid) }; }, { sid: point.sid, command });
            await page.screenshot({ path: path.join(output, 'Destroy-' + label + '-Menu.png') }); await clickMenuRow(menu.token, menu.row);
            if (label === 'Hard') {
                await page.waitForFunction((sid) => { const core = window.netstorm._campaignWorld.session().core(), raw = core.pool.physical(sid), frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); return (core.frames[raw[10]].codes[frame].flags & 0x40) !== 0; }, point.sid);
                await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction((sid) => window.netstorm._clientGameplay.selection.selected === sid, point.sid); await page.screenshot({ path: path.join(output, 'Destroy-HardSelected.png') });
            }
        }
        await page.waitForFunction((sid) => { const core = window.netstorm._campaignWorld.session().core(), raw = core.pool.physical(sid); return (raw[11] & 3) || raw[10] !== core.bridgeState.bridgeType; }, point.sid);
        const first = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 40, first);
        const after = await destroySnapshot(point.sid); assert.equal(after.bridges, before.bridges - 1); assert.equal(after.target.activeBridge, false); assert.equal(after.selected, 0); assert.equal(after.menus, 0); assert.equal(after.phase, 4); assert.equal(after.next, 0);
        assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
        report.stages.push({ before, after, sid: point.sid }); await page.screenshot({ path: path.join(output, 'Destroyed.png') });
        await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
        const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; });
        const edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit); await clickMenuRow(edit, labels.indexOf('Save as...'));
        await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0); await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('DeletedBridgeCopy', { delay: 30 }); await page.keyboard.press('Enter');
        await observe('DeletedBridgeCopy'); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world, world), true); await leaveEditor('No'); await openMap('DeletedBridgeCopy');
        const reopened = await destroySnapshot(point.sid); assert.equal(reopened.bridges, after.bridges); assert.equal(reopened.phase, 4); assert.equal(reopened.next, 0); assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld !== world, world), true);
        report.stages.push({ stage: 'SavedDeletionReopened', bridges: reopened.bridges, phase: reopened.phase, next: reopened.next, frame: reopened.frame }); await page.screenshot({ path: path.join(output, 'Destroyed-Reopened.png') }); await world.dispose();
    } else if (process.argv[3] === '--owner') {
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction((sid) => window.netstorm._clientGameplay.selection.selected === sid, point.sid);
        await openBridgeOwner(point); await page.screenshot({ path: path.join(output, 'OwnerChoices.png') }); await clickLabel('Cancel'); await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
        assert.equal(await page.evaluate((sid) => window.netstorm._campaignWorld.session().core().pool.physical(sid)[34], point.sid), point.owner);
        // 같은 다리를 매번 실제 선택한 뒤 원문 Html 메뉴/No Owner 단추로2→1→0을 적용한다.
        for (const [label, target, local] of [['Computer #1', 2, 2], ['Human Player', 1, 1], ['No Owner', 0, 1]]) {
            await page.mouse.click(point.x, point.y, { delay: 60 }); await page.waitForFunction((sid) => window.netstorm._clientGameplay.selection.selected === sid, point.sid); // 후속 UI가 선택을 정리했어도 실제 왼쪽 클릭으로 다음 입력 대상을 다시 고른다.
            await openBridgeOwner(point); await clickLabel(label); await page.waitForFunction(({ sid, target, local }) => { const app = window.netstorm; return app._campaignWorld.session().core().pool.physical(sid)[34] === target && app._clientGameplay.player.battleOwner === local; }, { sid: point.sid, target, local });
            const observed = await page.evaluate((sid) => { const app = window.netstorm, core = app._campaignWorld.session().core(), raw = core.pool.physical(sid); return { selected: app._clientGameplay.selection.selected, owner: raw[34], local: app._clientGameplay.player.battleOwner, templateOwner: app._clientGameplay.player.templateOwner, frame: new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true), phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], gameFrame: app._gameClock.time().number }; }, point.sid);
            assert.equal(observed.templateOwner, 1); assert.equal(observed.frame, point.frame); assert.equal(observed.phase, 4); assert.equal(observed.next, 0);
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            report.stages.push({ label, ...observed }); await page.screenshot({ path: path.join(output, 'Owner-' + target + '.png') });
        }
        await world.dispose();
    } else if (process.argv[3] === '--single-bridge') {
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point, '실제 화면의 자기 다리'); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), initial = await bridgeStats(), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        // 실제 다리 우클릭 메뉴의 세 항목을 마우스로 고른다. 큐/선택/프레임을 직접 쓰지 않는다.
        for (const [label, command, expected] of [['Hard', 0x02000127, 0x40], ['Cracked', 0x02000125, 0x20], ['Normal', 0x02000126, 0]]) {
            await page.mouse.click(point.x, point.y, { button: 'right', delay: 60 });
            await page.waitForFunction(({ sid, command }) => { const app = window.netstorm, root = app._clientGump; return Array.from(root.createState().entries).some((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid) && !root.node(token).expanding); }, { sid: point.sid, command });
            const menu = await page.evaluate(({ sid, command }) => { const root = window.netstorm._clientGump, token = Array.from(root.createState().entries).find((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items?.some((item) => item.command === command && item.parameter === sid)); const node = root.node(token); return { token, row: node.items.findIndex((item) => item.command === command && item.parameter === sid), object: node.object, items: node.items.slice(0, node.itemCount).filter((item) => item.command >= 0x02000125 && item.command <= 0x02000127).map((item) => ({ command: item.command, sid: item.parameter, disabled: Boolean(item.flags & 0x200) })) }; }, { sid: point.sid, command });
            assert.equal(menu.items.length, 3); assert.ok(menu.items.every((item) => item.sid === point.sid && !item.disabled)); await page.screenshot({ path: path.join(output, 'Single-' + label + '-Menu.png') }); await clickMenuRow(menu.token, menu.row);
            await page.waitForFunction(({ sid, expected }) => { const core = window.netstorm._campaignWorld.session().core(), raw = core.pool.physical(sid), frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); return (core.frames[raw[10]].codes[frame].flags & 0x60) === expected; }, { sid: point.sid, expected });
            const after = await bridgeStats(), target = after.rows.find((row) => row.sid === point.sid); assert.ok(target); assert.equal(after.phase, 4); assert.equal(after.next, 0);
            assert.deepEqual(after.rows.filter((row) => row.sid !== point.sid).map((row) => [row.sid, row.frame]), initial.rows.filter((row) => row.sid !== point.sid).map((row) => [row.sid, row.frame]));
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            report.stages.push({ label, sid: point.sid, menu, target, otherBridges: after.rows.length - 1, phase: after.phase, next: after.next, gameFrame: after.frame }); await page.screenshot({ path: path.join(output, 'Single-' + label + '.png') });
        }
        await world.dispose();
    } else if (process.argv[3] === '--primary') {
        await openMap('TEST01'); const point = await ownBridgePoint(); assert.ok(point, '실제 화면의 자기 보통 다리'); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort')));
        // 일반 클릭과 실제 Control 키+마우스만 사용한다. 선택/프레임/상태는 자연 입력 루프가 갱신한다.
        for (const [label, expected] of [['NormalSelect', 0], ['CtrlHard', 0x40], ['CtrlCracked', 0x20], ['CtrlNormal', 0]]) {
            if (label !== 'NormalSelect') await page.keyboard.down('Control');
            await page.mouse.click(point.x, point.y, { delay: 60 }); if (label !== 'NormalSelect') await page.keyboard.up('Control');
            await page.waitForFunction(({ sid, expected }) => { const app = window.netstorm, core = app._campaignWorld.session().core(), raw = core.pool.physical(sid), frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); return app._clientGameplay.selection.selected === sid && (core.frames[raw[10]].codes[frame].flags & 0x60) === expected; }, { sid: point.sid, expected });
            const observed = await page.evaluate((sid) => { const app = window.netstorm, core = app._campaignWorld.session().core(), raw = core.pool.physical(sid); return { selected: app._clientGameplay.selection.selected, owner: raw[34], local: app._clientGameplay.player.battleOwner, templateOwner: app._clientGameplay.player.templateOwner, redraw: app._clientKencloud.worldRedraw().value, frame: new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true), phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], gameFrame: app._gameClock.time().number }; }, point.sid);
            assert.equal(observed.owner, point.owner); assert.equal(observed.local, point.owner); assert.equal(observed.templateOwner, 1); assert.equal(observed.phase, 4); assert.equal(observed.next, 0); if (label === 'NormalSelect') assert.equal(observed.frame, point.frame);
            assert.equal(await page.evaluate((world) => window.netstorm._campaignWorld === world && world.session().loaded, world), true); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))), saved);
            report.stages.push({ label, ...observed }); await page.screenshot({ path: path.join(output, label + '.png') });
        }
        await world.dispose();
    } else if (process.argv[3] === '--bridge') {
        await openMap('TEST01'); const world = await page.evaluateHandle(() => window.netstorm._campaignWorld), saved = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/TEST01.fort'))); let before = await bridgeStats();
        assert.ok(before.rows.length > 0);
        // 실제 Edit 하위 메뉴의 Hard→Normal→Cracked를 마우스로 선택한다. 명령/프레임을 직접 실행하지 않는다.
        for (const label of ['Hard', 'Normal', 'Cracked']) {
            await page.locator('[data-netstorm="game-menu-button"]').click(); await page.waitForFunction(() => window.netstorm._campaignProduction.ui.gameMenu().isOpen());
            const bar = await page.evaluate(() => { const menu = window.netstorm._campaignProduction.ui.gameMenu(); return { token: menu.token(), labels: menu.labels(menu.token()) }; });
            const edit = await clickMenuRow(bar.token, bar.labels.indexOf('Edit')), editRows = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
            const bridge = await clickMenuRow(edit, editRows.indexOf('Set All Bridge')), labels = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), bridge);
            await clickMenuRow(bridge, labels.indexOf(label)); const selected = await page.evaluate(() => window.netstorm._gameClock.time().number); await page.waitForFunction((first) => window.netstorm._gameClock.time().number >= first + 40, selected);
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
    const bar = await page.evaluate(() => { const current = window.netstorm._campaignProduction.ui.gameMenu(); return { token: current.token(), rows: current.labels(current.token()) }; });
    assert.deepEqual(bar.rows, ['Game', 'Edit', 'View', 'Options', 'About']);
    const edit = await clickMenuRow(bar.token, bar.rows.indexOf('Edit'));
    const rows = await page.evaluate((token) => window.netstorm._campaignProduction.ui.gameMenu().labels(token), edit);
    assert.deepEqual(rows, ['Save as...', 'Add Island', 'Set All Bridge']); await page.screenshot({ path: path.join(output, 'EditorMenus.png') });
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
    const beforeNo = await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/LiveSavedCopy.fort'))), currentWorld = await page.evaluateHandle(() => window.netstorm._campaignWorld);
    await leaveEditor('Cancel'); report.sameWorldOnCancel = await page.evaluate((world) => window.netstorm._campaignWorld === world, currentWorld); assert.equal(report.sameWorldOnCancel, true); await currentWorld.dispose();
    await leaveEditor('No'); assert.deepEqual(await page.evaluate(() => Array.from(window.netstormHost.editorFiles.read('d/LiveSavedCopy.fort'))), beforeNo);
    await openMap('LiveSavedCopy'); await leaveEditor('Yes'); await openMap('LiveSavedCopy');
    // 실제 새 맵도 목록 단추와 이름 키 입력으로 만들고, 저장 복귀 뒤 목록에서 다시 연다.
    await leaveEditor('No'); await clickLabel('Edit'); await clickLabel('Create New Map');
    await page.waitForFunction(() => window.netstorm._campaignInputDialogOpen() !== 0);
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift');
    await page.keyboard.type('LiveExitFresh', { delay: 40 }); await page.keyboard.press('Enter'); await observe('LiveExitFresh');
    await leaveEditor('Yes'); await openMap('LiveExitFresh'); await leaveEditor('No');
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.requests.filter((url) => /^https?:/iu.test(url)), []);
    console.log(JSON.stringify({ stages: report.stages, errors: report.errors, consoleErrors: report.consoleErrors }, null, 2));
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1;
    if (page && !page.isClosed()) report.nativeFailure = await page.evaluate(() => { const app = window.netstorm, state = app?._clientLocal?.state(); return { state: app?.state, phase: state?.phase[0], next: state?.next[0], current: state?.current[0], world: Boolean(app?._campaignWorld), fort: app?._clientFort?.current(), editor: app?._clientGameplay?.world.editor, queue: app?._clientInputQueue?.peek(), frame: app?._gameClock?.time().number, dialog: Boolean(app?._mainMenu?.dialog) }; }).catch(() => null);
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
    console.error(report.failure);
} finally {
    if (application) await application.close().catch(() => {});
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
}
