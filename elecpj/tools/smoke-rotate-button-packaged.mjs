// 새 배포 실행 파일의 실제 창에서 조각 회전 버튼의 표시·회전·숨김과 해상도/전체화면 변경 뒤 위치를 확인한다.
// 사용: node elecpj/tools/smoke-rotate-button-packaged.mjs <압축 해제 폴더> <새 결과 폴더>. AGENTS 의 실제 창 실행 규칙을 따른다.
// 다리는 Tutorial1(한국어)에서 생산 격자를 실제로 눌러 집고, 회전하지 않는 유닛(Tutorial5)과 회전하는 썬더 캐논(데모 1번)을 생산 흐름에서 집어 버튼을 관측한다.
// (2026-12-23 WB04-E2944, EL-LPRC-3)
/* global window, document */
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { runUnitCostUi, until, tick, clickRow, clickLabel } from '../../tools/testing/unit-cost-ui.mjs';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { TYPE_LOAD_ORDER, FIRST_ASSET_TYPE_NUMBER } from '../../webpj/www/assets/type-table.js';

// 호출자가 명시한 배포판과 아직 없는 결과 폴더만 사용한다.
const [directoryArgument, outputArgument] = process.argv.slice(2);
if (!directoryArgument || !outputArgument) throw new Error('압축 해제 폴더와 새 결과 폴더를 지정하세요.');
// 배포판 폴더와 새 결과 폴더의 절대 경로다.
const directory = path.resolve(directoryArgument), output = path.resolve(outputArgument);
fs.mkdirSync(output);
// 게임 저장 폴더는 사례마다 새로 만들고 안내·소리만 미리 끈다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js');
const report = { directory, bridge: null, units: [], cannon: null, errors: [], externalHttp: [], normalExits: 0 };

// 격리 사용자 폴더로 배포 게임을 띄우고 오류·외부 요청 수집기를 붙인다.
async function launch(name, language) {
    const caseDirectory = path.join(output, name), user = path.join(caseDirectory, 'UserData');
    fs.mkdirSync(caseDirectory);
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0, language } }));
    const application = await launchPackagedTest(directory, user), page = await application.firstWindow();
    page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.externalHttp.push(request.url()); });
    return { application, page, caseDirectory };
}

// 커서의 현재 집은 조각 상태를 읽는다.
const cursor = page => page.evaluate(() => { const drop = window.netstorm._campaignWorld.session().cursorDropSettings(); return { preview: drop.preview, direction: drop.direction, legal: drop.legal }; });

// 버튼의 표시 여부와 Canvas 오른쪽·아래 모서리에서의 간격, 문구를 읽는다.
const button = page => page.evaluate(() => {
    const element = document.querySelector('[data-netstorm="rotate-button"]');
    if (!element || element.style.display === 'none') return { visible: false };
    const box = element.getBoundingClientRect(), canvas = window.netstorm.canvas.getBoundingClientRect();
    return { visible: true, label: element.getAttribute('aria-label'), right: Math.round(canvas.right - box.right), bottom: Math.round(canvas.bottom - box.bottom), x: box.left + box.width / 2, y: box.top + box.height / 2,
        logical: [window.netstorm._layout.logicalWidth, window.netstorm._layout.logicalHeight], inner: [window.innerWidth, window.innerHeight] };
});

// 조건이 참이 될 때까지 실제 시계로 기다린다.
const wait = (page, predicate, argument) => page.waitForFunction(predicate, argument, { timeout: 120000 });

// 실제 돌 버튼의 현재 라벨 위치를 눌러 안내를 닫는다.
async function pressLabel(page, label) {
    const point = await page.evaluate(label => {
        const app = window.netstorm, control = app._mainMenu.controlPoint(label), rect = app.canvas.getBoundingClientRect();
        return { x: rect.left + control.x * rect.width / app._mainMenu.width, y: rect.top + control.y * rect.height / app._mainMenu.height };
    }, label);
    await page.mouse.click(point.x, point.y, { delay: 60 });
    await page.waitForTimeout(300);
}

// 생산 격자의 slot 번째(기본 첫) 다리 칸을 마우스로 눌러 집는다.
async function takeBridge(page, slot = 0) {
    await wait(page, () => { const app = window.netstorm, root = app._clientGump, panel = app._campaignProduction.ui.node(); const token = root.node(panel.bridge)?.child; return Boolean(token && root.node(token).content); });
    const item = await page.evaluate(slot => {
        const app = window.netstorm, root = app._clientGump, panel = app._campaignProduction.ui.node();
        let token = root.node(panel.bridge).child;
        // 요청한 칸까지 형제 칸을 따라간다(칸이 적으면 마지막 칸).
        for (let index = 0; index < slot && root.node(token).next; index += 1) token = root.node(token).next;
        const bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
        return { x: rect.left + (bounds.left + bounds.right) / 2 * rect.width / app._layout.logicalWidth, y: rect.top + (bounds.top + bounds.bottom) / 2 * rect.height / app._layout.logicalHeight };
    }, slot);
    await page.mouse.click(item.x, item.y, { delay: 60 });
    await wait(page, () => window.netstorm._campaignWorld.session().cursorDropSettings().preview > 0);
}

// 실제 마우스를 화면 격자 위로 옮기며 게임의 배치 판정을 읽고, 놓을 수 있는 첫 칸을 눌러 배치한다.
// 방향마다 맞는 곳이 다르므로 회전 버튼으로 네 방향을 시도한다. 놓을 곳이 없으면 false 다.
async function placeHeld(page) {
    // 버튼으로 한 번씩 돌리며 놓을 수 있는 칸을 찾는다.
    for (let turn = 0; turn < 4; turn += 1) {
        const area = await page.evaluate(() => { const rect = window.netstorm.canvas.getBoundingClientRect(); return { left: rect.left, top: rect.top, width: rect.width, height: rect.height }; });
        // 왼쪽 생산 패널과 아래 회전 버튼 자리를 피한다.
        for (let y = area.top + 60; y < area.top + area.height - 140; y += 24) {
            // 한 줄을 왼쪽에서 오른쪽으로 훑는다.
            for (let x = area.left + 130; x < area.left + area.width - 100; x += 32) {
                await page.mouse.move(x, y); await page.waitForTimeout(60);
                if (!await page.evaluate(() => { const drop = window.netstorm._campaignWorld.session().cursorDropSettings(); return Boolean(drop.legal && !drop.legalGump); })) continue;
                await page.mouse.click(x, y, { delay: 60 });
                await page.waitForTimeout(500);
                if ((await cursor(page)).preview === 0) return true;
            }
        }
        const state = await button(page); await page.mouse.click(state.x, state.y); await page.waitForTimeout(300);
    }
    return false;
}

// 위치가 정해진 간격(오른쪽 16, 아래 40 CSS 픽셀)인지 확인하고 기록한다.
function assertPlaced(state, name) {
    assert.equal(state.visible, true, `${name}: 버튼 표시`);
    assert.ok(Math.abs(state.right - 16) <= 1 && Math.abs(state.bottom - 40) <= 1, `${name}: 버튼 위치 ${state.right},${state.bottom}`);
}

// 데모 1번 The Storm Rages!(DemoStormRages)는 썬더 워크샾(타입 88)과 넉넉한 스톰파워를 갖고 시작한다. 썬더 캐논을 생산 등록해 집고
// 버튼 표시·네 번 회전·취소를 확인한다. 게임 상태는 바꾸지 않고 화면 입력만 쓴다. (2026-12-23 사용자 지정 미션)
async function takeThunderCannon(page, caseDirectory) {
    await page.goto('netstorm-app://game/index.html?fixed=25&aspect=4:3&lang=english');
    await page.waitForFunction(() => ['title', 'clickToStart'].includes(window.netstorm?.state), null, { timeout: 120000 });
    await until(page, () => window.netstorm.state === 'clickToStart');
    await page.locator('canvas').click({ position: { x: 1, y: 1 } });
    await until(page, () => window.netstorm.state === 'mainMenu');
    await page.evaluate(() => window.netstorm._beginCampaignDemo('DemoStormRages'));
    // 데모는 고정 시계를 진행해야 적재되고 안내 창이 뜬다.
    for (let attempt = 0; attempt < 40; attempt += 1) {
        await tick(page, 10); await page.waitForTimeout(100);
        if (await page.evaluate(() => window.netstorm._campaignDisplayActive() && Boolean(window.netstorm._mainMenu.dialog))) break;
    }
    // 안내를 마지막 단추로 닫아 시계가 흐르게 한다.
    for (let attempt = 0; attempt < 20; attempt += 1) {
        await tick(page, 10);
        const state = await page.evaluate(() => ({ label: window.netstorm._mainMenu.dialog?.buttons.at(-1)?.label, paused: window.netstorm._gameClock.paused() }));
        if (state.label) await clickLabel(page, state.label);
        else if (!state.paused) break;
    }
    // 내 Thunder Workshop 의 보이는 픽셀을 찾아 우클릭한다.
    const factory = await page.evaluate(() => {
        const app = window.netstorm, world = app._campaignWorld, session = world.session(), rect = app.canvas.getBoundingClientRect();
        const own = session.world().objects().filter(({ object }) => object.owner === 1 && object.type === 88).map(({ sid }) => sid);
        // 두 워크샾 가운데 화면에 보이는 것을 고른다.
        for (const sid of own) {
            const hits = [];
            // 지도 영역에서 실제 보이는 픽셀만 후보로 모은다.
            for (let y = 10; y < 750; y += 3) for (let x = 90; x < 1010; x += 3) if (world.pick(x, y, 0) === sid) hits.push([x, y]);
            if (hits.length) { const hit = hits[hits.length >> 1]; return { sid, x: rect.left + hit[0] * rect.width / app._layout.logicalWidth, y: rect.top + hit[1] * rect.height / app._layout.logicalHeight }; }
        }
        return null;
    });
    assert.ok(factory, '시작 화면에 보이는 Thunder Workshop');
    await page.mouse.click(factory.x, factory.y, { button: 'right' }); await tick(page, 15);
    // 화면에 열린 gump 목록에서 해당 워크샾의 우클릭 메뉴 토큰을 찾는다.
    const menu = await page.evaluate(sid => { const root = window.netstorm._clientGump; for (let token = root.root().child; token; token = root.node(token).next) if (root.node(token).command === 26 && root.node(token).object === sid) return token; return 0; }, factory.sid);
    assert.ok(menu, '실제 워크샾 우클릭 메뉴');
    const cannonType = TYPE_LOAD_ORDER.indexOf('thunderCannon') + FIRST_ASSET_TYPE_NUMBER;
    const knowledge = await clickRow(page, menu, 1);
    const row = await page.evaluate(({ token, type }) => { const node = window.netstorm._clientGump.node(token); return node.items.slice(0, node.itemCount).findIndex(item => item.command === 0x03000080 && item.parameter >>> 16 === type); }, { token: knowledge, type: cannonType });
    assert.ok(row >= 0, '썬더 캐논 지식 행'); await clickRow(page, knowledge, row);
    await until(page, type => { const app = window.netstorm, root = app._clientGump, pool = app._campaignWorld.session().core().pool; for (let token = root.node(app._campaignProduction.ui.node().teleport).child; token; token = root.node(token).next) { const raw = pool.slot(root.node(token).content); if ((raw[18] | raw[19] << 8) === type && raw[30]) return true; } return false; }, cannonType);
    // 재고 그림의 불투명 적중 픽셀을 눌러 집는다.
    const item = await page.evaluate(type => {
        const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), rect = app.canvas.getBoundingClientRect();
        // 생산 재고를 순회해 요청 타입의 클릭 가능한 픽셀을 찾는다.
        for (let token = root.node(app._campaignProduction.ui.node().teleport).child; token; token = root.node(token).next) {
            const node = root.node(token), raw = session.core().pool.slot(node.content); if ((raw[18] | raw[19] << 8) !== type) continue;
            const bounds = root.collection().bounds(token);
            // 투명 가장자리를 피한다.
            for (let y = Math.ceil(bounds.top); y < bounds.bottom; y += 1) for (let x = Math.ceil(bounds.left); x < bounds.right; x += 1) {
                const hit = root.longPressAt({ x, y });
                if (hit.token === token && hit.rightEffect) return { x: rect.left + (x + 0.5) * rect.width / app._layout.logicalWidth, y: rect.top + (y + 0.5) * rect.height / app._layout.logicalHeight };
            }
        }
        throw new Error('썬더 캐논 재고의 적중 픽셀 없음');
    }, cannonType);
    await page.mouse.click(item.x, item.y); await tick(page, 5);
    const result = { sid: factory.sid, type: cannonType, held: (await cursor(page)).preview, rotatable: await page.evaluate(() => window.netstorm._campaignWorld.session().heldPieceRotates()) };
    assert.ok(result.held, '재고 취득'); assert.equal(result.rotatable, true, '썬더 캐논은 회전 가능');
    result.button = await button(page); assertPlaced(result.button, '썬더 캐논');
    // 실제 화면에서 그림이 방향을 따라 바뀌는지 볼 수 있게 커서를 지도 가운데에 둔다.
    await page.mouse.move(520, 300); await tick(page, 5);
    await page.screenshot({ path: path.join(caseDirectory, 'held-0.png') });
    // 버튼을 네 번 누르면 방향이 2씩 늘어 처음으로 돌아온다.
    result.directions = [(await cursor(page)).direction];
    // 회전 버튼을 네 번 누르며 매번 방향을 기록하고 화면을 저장한다.
    for (let press = 1; press <= 4; press += 1) {
        await page.mouse.click(result.button.x, result.button.y); await tick(page, 3);
        result.directions.push((await cursor(page)).direction);
        await page.mouse.move(520, 300); await tick(page, 5);
        await page.screenshot({ path: path.join(caseDirectory, `held-${press}.png`) });
    }
    assert.deepEqual(result.directions.map(direction => (direction - result.directions[0] + 8) % 8), [0, 2, 4, 6, 0]);
    await page.keyboard.press('Escape'); await tick(page, 5);
    assert.equal((await cursor(page)).preview, 0, '취소'); assert.equal((await button(page)).visible, false, '취소 뒤 숨김');
    return result;
}

// 지금 실행 중인 배포 게임 핸들이며 검사 뒤 닫는 데 쓴다.
let application = null;
try {
    // 1) 다리: 한국어 Tutorial1 의 실제 창.
    // 저장 언어값은 기본(1)으로 두고 화면 언어는 주소의 lang 으로 고른다.
    let session = await launch('bridge', 1);
    application = session.application; let page = session.page;
    await page.goto('netstorm-app://game/index.html?title=1&mute&aspect=4:3&lang=korean');
    await enterMainMenu(page);
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial1'));
    await wait(page, () => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1);
    await wait(page, () => Boolean(window.netstorm._mainMenu.dialog));
    // 순서대로 나타나는 안내를 마지막 단추로 닫는다.
    for (let index = 0; index < 12; index += 1) {
        // 현재 대화창의 마지막 단추 이름이며, 창이 없으면 null이다.
        const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons.at(-1)?.label ?? null);
        if (label === null) break;
        await pressLabel(page, label);
    }
    await wait(page, () => !window.netstorm._gameClock.paused() && window.netstorm._campaignProduction?.ui?.knowledge());
    // 다리 조각 회전 검사의 기록을 만들며 게임 언어를 담는다.
    const bridge = { language: await page.evaluate(() => window.netstorm._gameData.language) };
    assert.equal(bridge.language, 'korean');
    assert.equal((await button(page)).visible, false, '집기 전에는 숨김');
    await takeBridge(page);
    await wait(page, () => document.querySelector('[data-netstorm="rotate-button"]')?.style.display === 'block');
    bridge.held = await button(page); assertPlaced(bridge.held, '집은 직후'); assert.equal(bridge.held.label, '회전');
    await page.screenshot({ path: path.join(session.caseDirectory, 'held.png') });
    // 버튼을 두 번 누를 때마다 방향이 한 단계(2)씩 늘어난다.
    bridge.directions = [(await cursor(page)).direction];
    // 회전 버튼을 두 번 누르며 매번 방향이 2씩 바뀌기를 기다려 기록한다.
    for (let press = 0; press < 2; press += 1) {
        // 누르기 전 회전 버튼의 위치와 직전 방향 값이다.
        const state = await button(page), before = bridge.directions.at(-1);
        await page.mouse.click(state.x, state.y);
        await wait(page, expected => window.netstorm._campaignWorld.session().cursorDropSettings().direction === expected, (before + 2) % 8);
        bridge.directions.push((await cursor(page)).direction);
    }
    assert.ok((await cursor(page)).preview > 0, '회전 뒤에도 배치 전 상태 유지');
    // 게임 메뉴의 해상도 항목과 같은 적용 경로로 크기를 바꾼 뒤 위치를 다시 잰다.
    await page.evaluate(() => window.netstorm._applyDisplaySize(1280, 720));
    await wait(page, () => window.netstorm._layout.logicalWidth === 1280 && window.netstorm._layout.logicalHeight === 720);
    await page.waitForTimeout(1000);
    bridge.resized = { button: await button(page), cursor: await cursor(page) };
    await page.screenshot({ path: path.join(session.caseDirectory, 'resized-1280x720.png') });
    if (bridge.resized.cursor.preview === 0) await takeBridge(page);
    await wait(page, () => document.querySelector('[data-netstorm="rotate-button"]')?.style.display === 'block');
    bridge.resized.after = await button(page); assertPlaced(bridge.resized.after, '1280x720');
    // Alt+Enter 전체화면에서도 같은 간격을 지키는지 본다.
    await page.keyboard.press('Alt+Enter');
    await wait(page, () => window.netstormHost.screenMode.read().fullScreen);
    await page.waitForTimeout(1500);
    bridge.fullScreen = { cursor: await cursor(page) };
    if (bridge.fullScreen.cursor.preview === 0) await takeBridge(page);
    await wait(page, () => document.querySelector('[data-netstorm="rotate-button"]')?.style.display === 'block');
    bridge.fullScreen.button = await button(page); assertPlaced(bridge.fullScreen.button, '전체화면');
    await page.screenshot({ path: path.join(session.caseDirectory, 'fullscreen.png') });
    await page.keyboard.press('Alt+Enter');
    await wait(page, () => !window.netstormHost.screenMode.read().fullScreen);
    await page.waitForTimeout(1000);
    // 취소(ESC)하면 숨는다.
    if ((await cursor(page)).preview === 0) await takeBridge(page);
    await page.keyboard.press('Escape');
    await wait(page, () => window.netstorm._campaignWorld.session().cursorDropSettings().preview === 0);
    await page.waitForTimeout(500);
    assert.equal((await button(page)).visible, false, '취소 뒤 숨김'); bridge.cancelled = true;
    // 다시 집어 배치하면 숨는다.
    // 다리 조각 모양은 매번 다르므로 놓을 곳이 없으면 취소하고 다음 생산 칸의 조각으로 다시 시도한다.
    let placed = false;
    // 다리 생산 칸을 차례로 집어 놓을 수 있는 조각이 나올 때까지 시도한다.
    for (let slot = 0; slot < 6 && !placed; slot += 1) {
        await takeBridge(page, slot);
        await wait(page, () => document.querySelector('[data-netstorm="rotate-button"]')?.style.display === 'block');
        placed = await placeHeld(page);
        if (placed) bridge.placedSlot = slot;
        else { await page.keyboard.press('Escape'); await wait(page, () => window.netstorm._campaignWorld.session().cursorDropSettings().preview === 0); }
    }
    assert.equal(placed, true, '놓을 수 있는 위치');
    await page.waitForTimeout(500);
    assert.equal((await button(page)).visible, false, '배치 뒤 숨김'); bridge.placed = true;
    await page.screenshot({ path: path.join(session.caseDirectory, 'placed.png') });
    report.bridge = bridge;
    await application.close(); application = null; report.normalExits += 1;
    // 2) 생산 유닛: Tutorial5 에서 재고를 집은 순간의 버튼과 회전 가능 판정을 본다.
    for (const [type, cost] of [[71, 200], [78, 300]]) {
        session = await launch(`unit-${type}`, 1); application = session.application; page = session.page;
        // 게임에 전달해 생산할 유닛의 타입 번호를 담는다.
        const unit = { type };
        await runUnitCostUi(page, { url: 'netstorm-app://game/index.html?fixed=25&aspect=4:3&lang=english', type, amount: cost,
            // 배치하기 전, 커서에 재고를 쥔 상태에서 관측한다.
            onHeld: async held => {
                await held.evaluate(() => window.netstorm.stepFixedFrames(3));
                unit.rotatable = await held.evaluate(() => window.netstorm._campaignWorld.session().heldPieceRotates());
                unit.button = await button(held);
                await held.screenshot({ path: path.join(session.caseDirectory, 'held.png') });
                if (unit.rotatable) {
                    assertPlaced(unit.button, `TYPE${type}`);
                    const before = (await cursor(held)).direction;
                    await held.mouse.click(unit.button.x, unit.button.y); await held.evaluate(() => window.netstorm.stepFixedFrames(3));
                    unit.directions = [before, (await cursor(held)).direction];
                    assert.notEqual(unit.directions[1], before, `TYPE${type}: 회전`);
                } else assert.equal(unit.button.visible, false, `TYPE${type}: 회전 불가 타입은 숨김`);
            } });
        assert.equal((await button(page)).visible, false, `TYPE${type}: 배치 뒤 숨김`);
        report.units.push(unit);
        await application.close(); application = null; report.normalExits += 1;
    }
    assert.ok(report.units.length === 2);
    // 3) 회전 가능한 유닛: 데모 1번 The Storm Rages! 의 썬더 워크샾에서 썬더 캐논을 생산 등록해 집는다.
    session = await launch('thunder-cannon', 1); application = session.application; page = session.page;
    report.cannon = await takeThunderCannon(page, session.caseDirectory);
    await application.close(); application = null; report.normalExits += 1;
    assert.deepEqual(report.errors, []); assert.deepEqual(report.externalHttp, []); assert.equal(report.normalExits, 4);
} catch (error) {
    report.failure = error.stack ?? error.message; throw error;
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
    console.log(JSON.stringify(report, null, 1));
}
