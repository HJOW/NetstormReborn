// 실제 제품 화면의 생산 메뉴·재고·배치 입력으로 TYPE 단가 경계를 검사한다.
/* global window */
import assert from 'node:assert/strict';

// 고정 시계에서 비동기 적재와 실제 입력 프레임을 함께 진행한다.
export async function until(page, predicate, argument = null, limit = 2000) {
    // 적재가 아직 끝나지 않았으면 다음 프레임과 이벤트 루프를 허용한다.
    for (let frame = 0; frame < limit; frame += 1) {
        if (await page.evaluate(predicate, argument)) return;
        await page.evaluate(() => window.netstorm?.stepFixedFrames(1));
        if (frame % 20 === 0) await page.waitForTimeout(10);
    }
    throw new Error('생산 검사 대기 조건의 프레임 제한을 넘었습니다.');
}

// 현재 논리 화면의 마우스 입력을 제품 큐가 처리하도록 몇 프레임 진행한다.
export async function tick(page, count = 5) { await page.evaluate(count => window.netstorm.stepFixedFrames(count), count); }

// 실제 메뉴 행을 누르고 하위 메뉴 토큰을 반환한다.
export async function clickRow(page, token, index) {
    const point = await page.evaluate(({ token, index }) => {
        const app = window.netstorm, root = app._clientGump, node = root.node(token), bounds = root.collection().bounds(token), rect = app.canvas.getBoundingClientRect();
        return { child: node.items[index].childId ? root.createState().entries[node.items[index].childId] : 0,
            x: rect.left + (bounds.left + 8) * rect.width / app._layout.logicalWidth,
            y: rect.top + (bounds.top + node.offsets[index] + node.heights[index] / 2) * rect.height / app._layout.logicalHeight };
    }, { token, index });
    await page.mouse.move(point.x, point.y); await page.mouse.click(point.x, point.y); await tick(page, 15);
    return point.child;
}

// 실제 돌 버튼의 현재 라벨을 찾아 누른다.
export async function clickLabel(page, label) {
    const point = await page.evaluate(label => {
        const app = window.netstorm, point = app._mainMenu.controlPoint(label), rect = app.canvas.getBoundingClientRect();
        if (!point) throw new Error(`돌 버튼 누락: ${label}`);
        return { x: rect.left + point.x * rect.width / app._mainMenu.width, y: rect.top + point.y * rect.height / app._mainMenu.height };
    }, label);
    await page.mouse.click(point.x, point.y); await tick(page);
}

// 격리된 새 페이지에서 Tutorial5 진입 후 생산 등록·가격 표시·부족/성공/차감을 확인한다. 시작 잔액만 시험 입력으로 설정한다.
export async function runUnitCostUi(page, { url, type, amount, screenshot, onHeld }) {
    await page.goto(url);
    await page.waitForFunction(() => ['title', 'clickToStart'].includes(window.netstorm?.state), null, { timeout: 120000 });
    await until(page, () => window.netstorm.state === 'clickToStart');
    await page.locator('canvas').click({ position: { x: 1, y: 1 } });
    await until(page, () => window.netstorm.state === 'mainMenu');
    // 미션 선택만 검사 설정으로 바로 지정하며 이후 생산은 실제 UI 입력을 사용한다.
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial5'));
    await until(page, () => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1);
    // 초기 안내가 순차적으로 나타나므로 시계가 흐르기까지 실제 마지막 버튼을 누른다.
    for (let attempt = 0; attempt < 20; attempt += 1) {
        await tick(page, 10);
        const state = await page.evaluate(() => ({ label: window.netstorm._mainMenu.dialog?.buttons.at(-1)?.label, paused: window.netstorm._gameClock.paused() }));
        if (state.label) await clickLabel(page, state.label);
        else if (!state.paused) break;
    }
    // 실제 TYPE 정보 명령의 정보창에서 화면에 표시되는 Cost 행을 읽는다.
    await page.evaluate(type => window.netstorm._clientInputQueue.pushCommand(0x02000017, 0, type), type);
    await until(page, () => Boolean(window.netstorm._mainMenu.dialog?.information));
    const information = await page.evaluate(() => window.netstorm._mainMenu.dialog.information.softLines.map(line => line.fragments.map(fragment => String.fromCharCode(...fragment.bytes)).join('')).join('\n'));
    const cost = type === 71 ? 200 : 300;
    assert.match(information, new RegExp(`Cost in Storm Power:\\s*${cost}(?:\\D|$)`));
    if (screenshot) await screenshot(`type-${type}-information`);
    await clickLabel(page, 'OK');
    // 픽셀 적중 조회로 실제 내 Sun Workshop의 보이는 위치를 찾는다.
    const factory = await page.evaluate(() => {
        const app = window.netstorm, world = app._campaignWorld, session = world.session(), sid = session.world().objects().find(({ object }) => object.owner === 1 && object.type === 85).sid, hits = [], rect = app.canvas.getBoundingClientRect();
        // 지도 영역에서 실제 보이는 공장 픽셀만 후보로 모은다.
        for (let y = 10; y < 750; y += 3) for (let x = 90; x < 1010; x += 3) if (world.pick(x, y, 0) === sid) hits.push([x, y]);
        if (!hits.length) throw new Error('보이는 Sun Workshop 없음');
        const hit = hits[hits.length >> 1];
        return { sid, x: rect.left + hit[0] * rect.width / app._layout.logicalWidth, y: rect.top + hit[1] * rect.height / app._layout.logicalHeight };
    });
    await page.mouse.click(factory.x, factory.y, { button: 'right' }); await tick(page, 15);
    // 객체 메뉴 목록에서 해당 공장의 메뉴 토큰을 찾아 온다.
    const menu = await page.evaluate(sid => { const root = window.netstorm._clientGump; for (let token = root.root().child; token; token = root.node(token).next) if (root.node(token).command === 26 && root.node(token).object === sid) return token; return 0; }, factory.sid);
    assert.ok(menu, '실제 공장 우클릭 메뉴');
    const knowledge = await clickRow(page, menu, 1);
    const row = await page.evaluate(({ token, type }) => { const node = window.netstorm._clientGump.node(token); return node.items.slice(0, node.itemCount).findIndex(item => item.command === 0x03000080 && item.parameter >>> 16 === type); }, { token: knowledge, type });
    assert.ok(row >= 0, '생산 등록할 실제 지식 행'); await clickRow(page, knowledge, row);
    await until(page, type => { const app = window.netstorm, root = app._clientGump, pool = app._campaignWorld.session().core().pool; for (let token = root.node(app._campaignProduction.ui.node().teleport).child; token; token = root.node(token).next) { const raw = pool.slot(root.node(token).content); if ((raw[18] | raw[19] << 8) === type && raw[30]) return true; } return false; }, type);
    // 실제 재고 항목의 불투명 적중 픽셀을 선택한다.
    const item = await page.evaluate(type => {
        const app = window.netstorm, root = app._clientGump, session = app._campaignWorld.session(), rect = app.canvas.getBoundingClientRect();
        // 현재 생산 재고를 순회해 요청 TYPE의 클릭 가능한 그림을 찾는다.
        for (let token = root.node(app._campaignProduction.ui.node().teleport).child; token; token = root.node(token).next) {
            const node = root.node(token), raw = session.core().pool.slot(node.content); if ((raw[18] | raw[19] << 8) !== type) continue;
            const bounds = root.collection().bounds(token);
            // 그림의 투명한 가장자리를 피한다.
            for (let y = Math.ceil(bounds.top); y < bounds.bottom; y += 1) for (let x = Math.ceil(bounds.left); x < bounds.right; x += 1) {
                const hit = root.longPressAt({ x, y });
                if (hit.token === token && hit.rightEffect) return { x: rect.left + (x + 0.5) * rect.width / app._layout.logicalWidth, y: rect.top + (y + 0.5) * rect.height / app._layout.logicalHeight };
            }
        }
        throw new Error('생산 재고의 실제 적중 픽셀 없음');
    }, type);
    await page.evaluate(amount => window.netstorm._campaignWorld.session().setSp(1, amount), amount); await tick(page);
    await page.mouse.click(item.x, item.y); await tick(page);
    const held = await page.evaluate(() => window.netstorm._campaignWorld.session().cursorDropSettings().preview);
    if (amount < cost) {
        assert.equal(held, 0, '부족하면 재고를 쥘 수 없음');
    } else {
        assert.ok(held, '정확/초과 잔액에서 재고 취득');
        // 커서에 재고를 쥔 순간을 관측하려는 호출자(2026-12-23 WB04-E2944 회전 버튼 확인)에게 페이지를 넘긴다.
        if (onHeld) await onHeld(page);
        let spot = null;
        // 원본 Tutorial5 생산 검사 위치 주위에서 제품 커서가 허용하는 첫 칸을 찾는다.
        for (let radius = 0; radius < 14 && !spot; radius += 1) for (let dx = -radius; dx <= radius && !spot; dx += 1) for (const dy of radius ? [-radius, radius] : [0]) {
            const point = await page.evaluate(({ x, y }) => { const app = window.netstorm, camera = app._clientGameplay.camera().snapshot().pixels, rect = app.canvas.getBoundingClientRect(); return { x: rect.left + (x * 16 - camera.x) * rect.width / app._layout.logicalWidth, y: rect.top + (y * 11 - camera.y) * rect.height / app._layout.logicalHeight }; }, { x: 136 + dx, y: 94 + dy });
            if (point.x < 90 || point.x >= 1010 || point.y < 10 || point.y >= 750) continue;
            await page.mouse.move(point.x, point.y); await tick(page, 3);
            if (await page.evaluate(() => { const drop = window.netstorm._campaignWorld.session().cursorDropSettings(); return drop.legal && !drop.legalGump; })) { spot = point; break; }
        }
        assert.ok(spot, '실제 커서가 허용한 배치 위치'); await page.mouse.click(spot.x, spot.y); await tick(page, 15);
        await until(page, type => { const session = window.netstorm._campaignWorld.session(); return session.world().objects().some(({ sid, object }) => object.owner === 1 && object.type === type && !(session.core().pool.slot(sid)[40] & 1)); }, type, 500);
    }
    const result = await page.evaluate(type => { const session = window.netstorm._campaignWorld.session(); return { balance: session.sp(1), count: session.world().objects().filter(({ object }) => object.owner === 1 && object.type === type).length, preview: session.cursorDropSettings().preview }; }, type);
    assert.equal(result.balance, amount < cost ? amount : amount - cost, '실제 SP 차감');
    assert.equal(result.count, amount < cost ? 0 : 1, '미리보기와 구별한 실제 월드 유닛');
    if (screenshot) await screenshot(`type-${type}-sp-${amount}`);
    return { type, amount, cost, information, ...result };
}
