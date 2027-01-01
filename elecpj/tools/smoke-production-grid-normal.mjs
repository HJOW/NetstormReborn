// 실제 Electron 스커미시의 자연 덱과 시험 덱에서 생산 격자·클릭·반납을 검사한다.
// 사용: node elecpj/tools/smoke-production-grid-normal.mjs <새 결과 폴더>. 사용자 자료는 해당 폴더에 격리한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 실제 Electron과 같은 저장소의 Playwright를 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright');
const executablePath = createRequire(path.join(root, 'package.json'))('electron');
const output = path.resolve(process.argv[2] || path.join(root, 'out', `production-normal-${Date.now()}`));
// 캠페인 1-1 선택 시 시작·대기만 확인하고 시험 덱은 넣지 않는다.
const campaign = process.argv.includes('--campaign-start');
const report = { output, stages: [], errors: [], consoleErrors: [], requests: [] };
// 검사 중 실행한 Electron 앱과 페이지의 참조다.
let application, page;
fs.mkdirSync(output, { recursive: true });

// 실제 메뉴의 라벨 좌표를 찾아 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction((text) => Boolean(window.netstorm?._mainMenu?.controlPoint(text)), label);
    const point = await page.evaluate((text) => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
        return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
}

// 현재 실제 유닛 격자의 내용물과 슬롯 배치를 읽는다.
async function snapshot() {
    return page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), pool = session.core().pool, node = root.node(app._campaignProduction.ui.node().teleport), items = [];
        // 현재 격자 자식을 실제 SID·종류·재고와 함께 순회한다.
        for (let token = node.child; token; token = root.node(token).next) { const item = root.node(token), raw = pool.slot(item.content);
            items.push({ sid: item.content, slot: raw[23], kind: raw[18] | (raw[19] << 8), stock: raw[30], x: item.x, y: item.y }); }
        return { width: node.width, baseWidth: node.baseWidth, baseHeight: node.baseHeight, cellWidth: node.cellWidth, cellHeight: node.cellHeight, items };
    });
}

// 표시 중인 슬롯의 불투명 픽셀을 찾아 실제 클릭과 Escape 반납을 확인한다.
async function takeAndReturn(slot, field = 'teleport') {
    const target = await page.evaluate(({ slot, field }) => {
        const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), pool = session.core().pool, grid = root.node(app._campaignProduction.ui.node()[field]);
        let token = grid.child;
        // 요청 슬롯을 실제 격자에서 찾는다.
        while (token && pool.slot(root.node(token).content)[23] !== slot) token = root.node(token).next;
        if (!token) throw new Error('일반 생산 슬롯 누락');
        const item = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
        // 제품의 읽기 전용 적중 조회로 실제 이미지 픽셀만 찾는다.
        for (let y = Math.ceil(bounds.top); y < bounds.bottom; y++) for (let x = Math.ceil(bounds.left); x < bounds.right; x++) {
            const hit = root.longPressAt({ x, y });
            if (hit.token === token && hit.rightEffect) return { sid: item.content, stock: pool.slot(item.content)[30], x: rect.left + (x + 0.5) * rect.width / app._layout.logicalWidth,
                y: rect.top + (y + 0.5) * rect.height / app._layout.logicalHeight };
        }
        throw new Error('일반 생산 항목 불투명 픽셀 누락');
    }, { slot, field });
    await page.mouse.click(target.x, target.y, { delay: 60 });
    await page.waitForFunction((sid) => window.netstorm._campaignWorld.session().cursorDropSettings().preview === sid, target.sid, { timeout: 15000 });
    await page.keyboard.press('Escape'); await page.waitForFunction(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview === 0);
    assert.equal(await page.evaluate((sid) => window.netstorm._campaignWorld.session().core().pool.slot(sid)[30], target.sid), target.stock);
    return { sid: target.sid, stock: target.stock };
}

try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    page.on('request', (request) => report.requests.push(request.url()));
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.goto('netstorm-app://game/index.html?lang=english&aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    if (campaign) {
        await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
        await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog?.buttons.length > 0);
        await clickLabel(await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label));
    } else {
        await clickLabel('Campaign'); await clickLabel('Skirmish'); await page.click('[data-netstorm-panel=skirmish] [data-action=start]');
        await page.waitForFunction(() => window.netstorm?._clientGuide?.current()?.script.name === 'Skirmish' && window.netstorm._clientGuide.current().runtime.gate.started === 1, null, { timeout: 90000 });
        await clickLabel('Start');
    }
    await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
    await page.waitForFunction(() => window.netstorm._campaignWorld.session().localConnectionReady());
    // 같은 실제 게임 시계가 5초 진행되는 동안 별도 승패 입력 없이 기다린다.
    const startSeconds = await page.evaluate(() => window.netstorm._gameClock.gameSeconds());
    await page.waitForFunction((start) => window.netstorm._gameClock.gameSeconds() >= start + 5, startSeconds, { timeout: 30000 });
    // 다리 생산 칸에 지금 있는 조각의 슬롯 값을 읽으며, 비어 있으면 null이다.
    const bridgeSlot = await page.evaluate(() => { const app = window.netstorm, root = app._clientGump, token = root.node(app._campaignProduction.ui.node().bridge).child;
        return token ? app._campaignWorld.session().core().pool.slot(root.node(token).content)[23] : null; });
    if (bridgeSlot !== null) report.stages.push({ stage: 'NaturalBridgeTake', slot: bridgeSlot, ...(await takeAndReturn(bridgeSlot, 'bridge')) });
    else report.stages.push({ stage: 'NaturalBridgeEmpty' });
    // 시험용 덱을 넣기 전의 자연 상태 덱을 읽어 단계 기록에 남긴다.
    const natural = await snapshot(); report.stages.push({ stage: 'NaturalDeck', ...natural });
    // 자연 항목이 있으면 시험 덱을 넣기 전에 실제 취득과 반납을 확인한다.
    if (natural.items.some((item) => item.stock > 0)) report.stages.push({ stage: 'NaturalTake', ...(await takeAndReturn(natural.items.find((item) => item.stock > 0).slot)) });
    // 제품 Deck API만 시험 입력으로 바꾼 뒤 실제 동기화와 격자 부착을 사용한다.
    for (const count of campaign ? [] : [24, 25, 48, 24, 25]) {
        await page.evaluate((count) => {
            const app = window.netstorm, session = app._campaignWorld.session(), deck = session.production().deck, owner = app._clientGameplay.player.templateOwner, token = deck.get(owner);
            app._clientGameplay.fullDeck().value = 0; deck.clearEntries(token);
            // 편집에서 관측한 종류의 앞부분을 시험용 재고로 입력한다.
            for (const type of [71, 72, 75, 76, 77, 78, 79, 111, 113, 114, 115, 116, 117, 118, 119, 120, 122, 128, 129, 131, 133, 135, 136, 137, 139, 140, 141, 142, 143, 145, 146, 147, 148, 149, 154, 156, 158, 168, 171, 172, 173, 175, 178, 179, 180, 181, 182, 183].slice(0, count)) deck.append(token, type, 1);
            app._campaignProduction.ui.handleHudMode(1); app._campaignProduction.ui.refresh(3);
        }, count);
        // 덱 상태를 읽고 창 비율과 항목 수로 기대 열 수를 계산한다.
        const state = await snapshot(), originalColumns = Math.max(1, Math.ceil(state.baseWidth / state.baseHeight * Math.fround(Math.sqrt(Math.fround(count))))), columns = count > 24 ? Math.max(2, originalColumns) : originalColumns;
        assert.equal(state.items.length, count); assert.equal(state.cellWidth, Math.fround(state.width / columns));
        // 슬롯별 실제 위치가 선택한 열 수와 일치하는지 검사한다.
        for (const item of state.items) { assert.equal(item.x, Math.fround((item.slot % columns) * state.cellWidth)); assert.equal(item.y, Math.fround(Math.floor(item.slot / columns) * state.cellHeight)); }
        report.stages.push({ stage: 'TrialDeck', count, columns });
    }
    if (!campaign) report.stages.push({ stage: 'TrialTake', ...(await takeAndReturn(1)) });
    await page.screenshot({ path: path.join(output, 'production.png') });
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.requests.filter((url) => /^https?:/iu.test(url)), []);
    report.ok = true;
} catch (error) {
    report.ok = false; report.failure = error.stack ?? String(error); process.exitCode = 1;
    if (page && !page.isClosed()) report.failureState = await page.evaluate(() => { const app = window.netstorm, root = app?._clientGump, ui = app?._campaignProduction?.ui;
        return { seconds: app?._gameClock?.gameSeconds(), paused: app?._gameClock?.paused(), gate: app?._clientGuide?.current()?.runtime.gate, bridge: ui && root?.node(ui.node().bridge)?.child,
            ready: app?._campaignWorld?.session().localConnectionReady(), state: app?.state }; }).catch(() => null);
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    if (application) await application.close().catch(() => {});
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
    console.log(JSON.stringify(report, null, 2));
}
