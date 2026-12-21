// 실제 웹/Electron 게임의 AI 예산 경계와 정상 완공을 같은 제품 호출로 확인한다.
/* global window */
import assert from 'node:assert/strict';
import { buildSkirmishLaunch, createSkirmishSettings } from '../../webpj/www/core/skirmish-setup.js';

// 고정 시계의 입력/비동기 준비를 처리하며 선택한 제품 조건을 기다린다.
async function until(page, predicate, argument = null, limit = 3000) {
    for (let frame = 0; frame < limit; frame += 1) { // 준비되지 않은 자산에는 이벤트 루프도 양보한다.
        if (await page.evaluate(predicate, argument)) return;
        await page.evaluate(() => window.netstorm?.stepFixedFrames(1));
        if (frame % 20 === 0) await page.waitForTimeout(10);
    }
    throw new Error('AI 생산 실제 게임 준비 프레임 한도');
}
// 화면의 돌 단추를 실제 마우스로 누른다.
async function clickLabel(page, label) {
    const point = await page.evaluate(label => { const app = window.netstorm, p = app._mainMenu.controlPoint(label), r = app.canvas.getBoundingClientRect(); if (!p) throw new Error('AI 검사 단추 없음: ' + label); return { x: r.left + p.x * r.width / app._mainMenu.width, y: r.top + p.y * r.height / app._mainMenu.height }; }, label);
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(5));
}
// 다른 실제 AI 검사도 같은 고정 프레임/화면 클릭 경계를 사용한다.
export { until as waitForAiUi, clickLabel as clickAiUiLabel };
// 실제 현재 MayPlace가 허용하는 위치를 고른다. 성공 응답이나 배치 상태를 주입하지 않는다.
async function point(page, type) {
    return page.evaluate(type => {
        const session = window.netstorm._campaignWorld.session(), priest = session.world().objects().find(row => row.object.type === 158 && row.object.owner === 2)?.object;
        if (!priest) throw new Error('AI2 실제 사제 없음');
        for (let y = Math.max(1, Math.floor(priest.y) - 35); y < Math.min(254, priest.y + 35); y += 1) { // 자기 시작 섬 주변을 조회한다.
            for (let x = Math.max(1, Math.floor(priest.x) - 35); x < Math.min(254, priest.x + 35); x += 1) { // 경계 안의 합법 위치만 사용한다.
                if (session.mayPlaceConstruction({ type, argument: 0, x, y, flags: 0, owner: 2, mode: 0 })) return { x, y };
            }
        }
        throw new Error('AI 실제 게임의 합법 배치 위치 없음: ' + type);
    }, type);
}
// 선택한 실제 객체의 건설이 끝날 때까지 원래25ms 프레임을 실행한다.
async function complete(page, sid) {
    for (let frames = 0; frames < 20000; frames += 50) { //500초의 게임 시각 한도를 두고 실제 프레임만 진행한다.
        const status = await page.evaluate(sid => { const raw = window.netstorm._surfaceStorage.pool.slot(sid); return { free: Boolean(raw[11] & 1), building: Boolean(raw[40] & 1) }; }, sid);
        assert.equal(status.free, false, '완공 전에 실제 객체 반납'); if (!status.building) return frames;
        await page.evaluate(() => window.netstorm.stepFixedFrames(50));
    }
    throw new Error('AI 실제 게임의 건설 완공500초 한도');
}

// 시작 섬/초기 예산/다른 AI 주기만 시험 입력으로 고정하고 실제 AI 배치·재고·건설 결과를 관찰한다.
export async function runAiProductionUi(page, { url, type, amount, screenshot }) {
    await page.goto(url); await page.waitForFunction(() => ['title', 'clickToStart'].includes(window.netstorm?.state), null, { timeout: 120000 });
    await until(page, () => window.netstorm.state === 'clickToStart'); await page.locator('canvas').click({ position: { x: 1, y: 1 } });
    await until(page, () => window.netstorm.state === 'mainMenu');
    const launch = buildSkirmishLaunch(createSkirmishSettings(), 7);
    launch.islands = [{ fort: 'LCA', territory: 0 }, { fort: 'LCA', territory: 1 }]; launch.central = Array.from(launch.central);
    await page.evaluate(launch => window.netstorm._beginSkirmish(launch), launch);
    await until(page, () => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1);
    const preparation = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), token = session.participation().brain(2), bytes = session.aiMemory().bytes(token), view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        for (const at of [0x220, 0x224, 0x228]) view.setFloat32(at, 100000, true); // 시험 중 다른 생산 판단/재고 보충을 오래 기다리게 한다.
        view.setInt32(0x24c, 0, true); // 시각 경계의 정기 추가 예산은 초기 입력에서 제외한다.
        session.creditAiWallet(2, 20000 - view.getInt32(0x2d8, true)); session.setSp(2, 20000);
        const records = session.playerRecords(), technology = new DataView(records.buffer, records.byteOffset, records.byteLength).getUint32(2 * 180 + 0x9c, true);
        return { token, technology, wallet: view.getInt32(0x2d8, true), enemy: session.alliances()[1 * 9 + 2] === 0, demo: app._clientGuide.current().runtime.gate.demo };
    });
    assert.equal(preparation.enemy, true); assert.equal(preparation.demo, 0); assert.equal(preparation.wallet, 20000);
    // 브리핑 단추는 실제 표시된 마지막 단추를 사용한다.
    for (let attempt = 0; attempt < 20; attempt += 1) {
        const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.at(-1)?.label ?? null);
        if (label) await clickLabel(page, label);
        await page.evaluate(() => window.netstorm.stepFixedFrames(5));
        if (await page.evaluate(() => !window.netstorm._mainMenu.dialog && !window.netstorm._gameClock.paused())) break;
    }
    assert.equal(await page.evaluate(() => window.netstorm._gameClock.paused()), false);
    const foundation = [];
    for (const kind of [123, 85]) { // 실제 충분한 예산으로 신전 뒤 Sun Workshop을 건설한다.
        let sid = await page.evaluate(kind => window.netstorm._campaignWorld.session().world().objects().find(row => row.object.type === kind && row.object.owner === 2)?.sid ?? 0, kind);
        if (!sid) {
            const at = await point(page, kind);
            const placed = await page.evaluate(({ kind, at }) => { const session = window.netstorm._campaignWorld.session(), accepted = session.deployAi(2, kind, at.x, at.y, 0, 0); return { accepted, sid: session.world().objects().find(row => row.object.type === kind && row.object.owner === 2)?.sid ?? 0 }; }, { kind, at });
            assert.equal(placed.accepted, true); assert.ok(placed.sid); sid = placed.sid;
        }
        const frames = await complete(page, sid); foundation.push({ type: kind, sid, frames });
    }
    await page.evaluate(sid => { const app = window.netstorm; app._campaignWorld.centerOnObject(sid); app._clientRenderer.invalidateAll(); app._displayDirty = true; }, foundation.at(-1).sid);
    await page.evaluate(() => window.netstorm.stepFixedFrames(5));
    await screenshot('foundation');
    const stock = await page.evaluate(({ type, technology }) => {
        const session = window.netstorm._campaignWorld.session(), shop = session.world().objects().find(row => row.object.type === 85 && row.object.owner === 2).sid;
        if (!session.priests().carrier.findContained(shop, 0x10, type, 0)) session.createContained(shop, type, 0, 0x10, 0x10, 0);
        return session.priests().carrier.findContained(technology, 8, type, 0) || session.createContained(technology, type, 0, 8, 0x10, 0);
    }, { type, technology: preparation.technology });
    const at = await point(page, type);
    const result = await page.evaluate(({ type, amount, at, token, stock }) => {
        const session = window.netstorm._campaignWorld.session(), core = session.core(), bytes = session.aiMemory().bytes(token), view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        session.creditAiWallet(2, amount - view.getInt32(0x2d8, true)); session.setSp(2, amount);
        const beforePool = core.pool.bytes().slice(), beforeBrain = bytes.slice(), beforeKernel = core.kernel.size;
        const accepted = session.deployAi(2, type, at.x, at.y, 0, 0), made = session.world().objects().filter(row => row.object.type === type && row.object.owner === 2);
        return { type, amount, cost: core.types[type].cost, accepted, wallet: view.getInt32(0x2d8, true), displayed: session.sp(2), count: made.length, sid: made[0]?.sid ?? 0, stock, stockFree: Boolean(core.pool.slot(stock)[11] & 1), poolSame: core.pool.bytes().every((value, index) => value === beforePool[index]), brainSame: bytes.every((value, index) => value === beforeBrain[index]), kernelSame: core.kernel.size === beforeKernel };
    }, { type, amount, at, token: preparation.token, stock });
    if (amount < result.cost) {
        assert.equal(result.accepted, false); assert.equal(result.count, 0); assert.equal(result.wallet, amount); assert.equal(result.displayed, amount);
        assert.equal(result.stockFree, false); assert.equal(result.poolSame, true); assert.equal(result.brainSame, true); assert.equal(result.kernelSame, true);
    } else {
        assert.equal(result.accepted, true); assert.equal(result.count, 1); assert.equal(result.wallet, amount - result.cost); assert.equal(result.stockFree, true);
        result.completionFrames = await complete(page, result.sid);
        const after = await page.evaluate(({ sid, token }) => { const session = window.netstorm._campaignWorld.session(), bytes = session.aiMemory().bytes(token); return { wallet: new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getInt32(0x2d8, true), live: !(session.core().pool.slot(sid)[11] & 1), building: Boolean(session.core().pool.slot(sid)[40] & 1) }; }, { sid: result.sid, token: preparation.token });
        assert.deepEqual(after, { wallet: amount - result.cost, live: true, building: false }); result.completed = after;
    }
    await page.evaluate(sid => { const app = window.netstorm; app._campaignWorld.centerOnObject(sid); app._clientRenderer.invalidateAll(); app._displayDirty = true; }, result.sid || foundation.at(-1).sid);
    await page.evaluate(() => window.netstorm.stepFixedFrames(5)); await screenshot('result');
    return { preparation, foundation, ...result };
}

// 실제 AI 시설 관리가58h 요청을 송신하게 하고 원래 수신·예약·정상 완료 뒤 잔액을 확인한다.
export async function runAiUpgradeUi(page, { url, screenshot, pendingTypes = [] }) {
    const production = await runAiProductionUi(page, { url, type: 71, amount: 199, screenshot });
    const sid = production.foundation.find(row => row.type === 85).sid;
    // 요청이 송신되기 전에 시험용 초기 생산 등록/준비 재고만 고른다.
    for (const type of pendingTypes) {
        await page.evaluate(({ sid, technology, type }) => { const session = window.netstorm._campaignWorld.session(); if (!session.priests().carrier.findContained(sid, 0x10, type, 0)) session.createContained(sid, type, 0, 0x10, 0x10, 0); if (!session.priests().carrier.findContained(technology, 8, type, 0)) session.createContained(technology, type, 0, 8, 0x10, 0); }, { sid, technology: production.preparation.technology, type });
    }
    const request = await page.evaluate(({ sid, token }) => {
        const session = window.netstorm._campaignWorld.session(), core = session.core(), body = session.aiMemory().bytes(token), view = new DataView(body.buffer, body.byteOffset, body.byteLength);
        session.creditAiWallet(2, 1200 - view.getInt32(0x2d8, true)); session.setSp(2, 1200);
        view.setUint32(0x2cc, 1, true); view.setUint32(0x314, 0, true); // 초기 생산 선택은 업그레이드 대기 한 건으로 고정한다.
        const queue = session.aiMemory().bytes(view.getUint32(0x318, true));
        new DataView(queue.buffer, queue.byteOffset, queue.byteLength).setUint32(0, sid, true); view.setUint32(0x320, 1, true); view.setFloat64(0x5a8, 0, true);
        const cost = core.types[85].cost;
        session.manageAiFactories(2); // 실제 관리 함수가 원래58h 전송과 event4 예약을 실행한다.
        return { cost, event4: Boolean(core.processes.findEvent(sid, 4)), pending: view.getInt32(0x320, true), wallet: view.getInt32(0x2d8, true) };
    }, { sid, token: production.preparation.token });
    assert.equal(request.cost, 800); assert.equal(request.event4, true); assert.equal(request.pending, 0);
    const pendingProduction = [];
    for (const type of pendingTypes) { // 실제 송신과 수신 사이에 다른 정상 배치가 같은 지갑을 소비한다.
        const at = await point(page, type);
        const result = await page.evaluate(({ type, at, token }) => { const session = window.netstorm._campaignWorld.session(), accepted = session.deployAi(2, type, at.x, at.y, 0, 0), body = session.aiMemory().bytes(token); return { type, cost: session.core().types[type].cost, accepted, wallet: new DataView(body.buffer, body.byteOffset, body.byteLength).getInt32(0x2d8, true) }; }, { type, at, token: production.preparation.token });
        assert.equal(result.accepted, true); pendingProduction.push(result);
    }
    const available = 1200 - pendingProduction.reduce((sum, row) => sum + row.cost, 0);
    let deferred = null;
    if (available < request.cost) {
        await until(page, sid => !window.netstorm._campaignWorld.session().core().processes.findEvent(sid, 4), sid, 100);
        deferred = await page.evaluate(({ sid, token }) => { const session = window.netstorm._campaignWorld.session(), core = session.core(), body = session.aiMemory().bytes(token), view = new DataView(body.buffer, body.byteOffset, body.byteLength); return { wallet: view.getInt32(0x2d8, true), sp: session.sp(2), pending: view.getInt32(0x320, true), level: core.pool.slot(sid)[11] >>> 5, event3: Boolean(core.processes.findEvent(sid, 3)) }; }, { sid, token: production.preparation.token });
        assert.deepEqual(deferred, { wallet: available, sp: available, pending: 1, level: 0, event3: false }); await screenshot('upgrade-deferred');
        // 다시 충분한 초기 예산을 주고 현재 남은 후보를 실제 관리 함수로 재시도한다.
        const retry = await page.evaluate(({ token, sid }) => { const session = window.netstorm._campaignWorld.session(), body = session.aiMemory().bytes(token), view = new DataView(body.buffer, body.byteOffset, body.byteLength); session.creditAiWallet(2, 1200 - view.getInt32(0x2d8, true)); session.setSp(2, 1200); view.setUint32(0x2cc, 1, true); view.setFloat64(0x5a8, 0, true); session.manageAiFactories(2); return Boolean(session.core().processes.findEvent(sid, 4)); }, { token: production.preparation.token, sid });
        assert.equal(retry, true, '자원 확보 선택 입력 뒤 실제 재시도 예약');
    }
    await until(page, sid => Boolean(window.netstorm._campaignWorld.session().core().processes.findEvent(sid, 3)), sid, 100);
    const received = await page.evaluate(token => { const session = window.netstorm._campaignWorld.session(), body = session.aiMemory().bytes(token); return { wallet: new DataView(body.buffer, body.byteOffset, body.byteLength).getInt32(0x2d8, true), sp: session.sp(2) }; }, production.preparation.token);
    assert.deepEqual(received, { wallet: 400, sp: 400 });
    await page.evaluate(() => window.netstorm.stepFixedFrames(700));
    const completed = await page.evaluate(({ sid, token }) => {
        const session = window.netstorm._campaignWorld.session(), core = session.core(), body = session.aiMemory().bytes(token), view = new DataView(body.buffer, body.byteOffset, body.byteLength), raw = core.pool.slot(sid);
        return { wallet: view.getInt32(0x2d8, true), sp: session.sp(2), level: raw[11] >>> 5, live: !(raw[11] & 3), event3: Boolean(core.processes.findEvent(sid, 3)), event4: Boolean(core.processes.findEvent(sid, 4)), registered: view.getInt32(0x314, true) > 0 };
    }, { sid, token: production.preparation.token });
    assert.deepEqual(completed, { wallet: 400, sp: 400, level: 1, live: true, event3: false, event4: false, registered: true });
    await screenshot('upgrade-completed'); return { production, sid, request, pendingProduction, deferred, received, completed };
}
