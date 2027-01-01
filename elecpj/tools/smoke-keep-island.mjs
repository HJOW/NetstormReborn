// 21차 캠페인 "Twisted Tide" 를 실제 Electron 창에서 확인한다: 와이드 배치·가려진 구역·MCP 조작·향상된 에셋의 적 표시·승리·options.cfg 저장·재시작 뒤 잠금 해제·cpppj 재저장·종료 시간.
// 사용: node elecpj/tools/smoke-keep-island.mjs <새 결과 폴더> [너비x높이, 기본 1920x1080] [endless]. endless 를 주면 승리까지 가지 않고 패배 연출·실적·무한 모드만 본다(약 1분). 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다. 사용자 폴더 대신 결과 폴더의 user 하위만 쓴다.
// NETSTORM_TEST_PACKAGE=<elecpj 압축 해제 폴더>를 주면 배포 실행 파일로, NETSTORM_OPTIONS_ORACLE=<options-oracle.exe>를 주면 cpppj 저장 코드로 다시 저장한 뒤의 값까지 본다.
// (2026-12-29 E3058 에서 추가, 2027-01-01 E3093: endless)
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

// 이 도구의 상위 폴더(elecpj)와 그 패키지 기준의 require 함수를 준비한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
// webpj의 Playwright에서 Electron 실행기를, elecpj에서 옵션 파일 저장소를 불러온다.
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2]) throw new Error('새 결과 폴더가 필요합니다.');
// 결과 폴더, 사용자 폴더, 창 크기(기본 1920×1080)를 인자에서 정한다.
const output = path.resolve(process.argv[2]), user = path.join(output, 'user'), [width, height] = (process.argv[3] || '1920x1080').split('x').map(Number);
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// 배포판 경로, cpppj 설정 검사 도구 경로, 사용자 폴더의 옵션 저장소를 준비한다.
const packaged = process.env.NETSTORM_TEST_PACKAGE, oracle = process.env.NETSTORM_OPTIONS_ORACLE, options = new OptionsFileStore(user);
options.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 2, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })); options.setDisplay(width, height, true); options.setUpscale(true); options.setEnhanced(true);
// 배포판 여부, 오류, 종료 시간을 모으는 보고서와 앱 핸들이다.
const report = { output, packaged: Boolean(packaged), errors: [], external: [], closeMilliseconds: [], ok: false }; let application = null;

// 같은 사용자 폴더로 창을 띄우고 메인 메뉴까지 간다. 화면은 고정 시각(프레임마다 25ms)으로만 진행한다.
async function open() {
    application = packaged ? await launchPackagedTest(packaged, user) : await electron.launch({ executablePath: require('electron'), args: [root, '--netstorm-mcp'], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', (request) => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&mute&lang=ko'); await enterMainMenu(page); return page;
}
// 창을 닫고 걸린 시간을 남긴다(EL-5-01: 간헐 종료 지연의 재현 기록).
async function close() { const started = Date.now(); await application.close(); application = null; report.closeMilliseconds.push(Date.now() - started); }
// 고정 프레임을 진행한다.
const step = (page, frames) => page.evaluate((count) => { window.netstorm.stepFixedFrames(count); }, frames);
// 메뉴의 항목이나 단추를 실제 마우스로 누른다.
async function click(page, label) {
    // 창은 자료를 받은 뒤 열리므로 단추가 나타날 때까지 조금씩 진행하며 기다린다.
    for (let attempt = 0; attempt < 100 && !await page.evaluate((text) => Boolean(window.netstorm._mainMenu.controlPoint(text)), label); attempt += 1) { await step(page, 5); await page.waitForTimeout(50); }
    const point = await page.evaluate((text) => { const app = window.netstorm, found = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!found) throw new Error('단추 없음: ' + text);
        return { x: rect.left + found.x * rect.width / app._layout.logicalWidth, y: rect.top + found.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y); await step(page, 20);
}
// 스테이지가 시작될 때까지 프레임을 진행한다.
async function waitStage(page, name) {
    for (let attempt = 0; attempt < 200; attempt += 1) { // 자료를 비동기로 받는 동안 조금씩 기다린다.
        if (await page.evaluate((stage) => { const app = window.netstorm, current = app._clientGuide?.current(); return current?.script.name === stage && app._campaignDisplayActive() && current.runtime.gate.started === 1; }, name)) return;
        await step(page, 5); await page.waitForTimeout(50);
    }
    throw new Error('스테이지 시작 시간 초과: ' + name);
}
// 지정한 이름의 스크린샷을 결과 폴더에 남기는 함수다.
const shot = (page, name) => page.screenshot({ path: path.join(output, name + '.png') });

// 무한 모드의 목록·시작·웨이브·기록과 패배 연출·실적 창을 보고, 다시 시작한 뒤 최고 웨이브가 options.cfg 에서 읽히는지 본다. (2027-01-01 E3093)
async function endless() {
    options.setItem('netstorm.progress', JSON.stringify({ version: 1, values: { DoneKeepIsland1: '1' } })); let page = await open();
    for (let attempt = 0; attempt < 100 && !await page.evaluate(() => window.netstorm._presenter.output.enhanced.active); attempt += 1) await page.waitForTimeout(100);
    await click(page, '캠페인'); await click(page, '뒤틀린 물결'); await shot(page, 'endless-list'); await click(page, '7 끝없는 물결'); await waitStage(page, 'KeepIsland7'); await click(page, '미션 시작'); await step(page, 40); await shot(page, 'endless-start');
    report.start = await page.evaluate(() => [window.netstorm._keepIslandGump.text().split('\n')[0], window.netstorm._campaignWorld.session().sp(1)]); assert.deepEqual(report.start, ['웨이브 1', 2000]);
    for (let wave = 1; wave <= 42; wave += 1) for (let round = 0; round < 20; round += 1) { // 나온 적을 바로 지워 자료의 40번째를 넘긴다.
        const next = await page.evaluate((count) => { const app = window.netstorm, session = app._campaignWorld.session(), island = session.keepIsland(); if (island.waves.wave >= count) return true; island.startNow(); island.waves.advance(200); session.runScriptBody((owner) => { for (const sid of island.enemies) owner.world.destroy(sid, 0); }); app.stepFixedFrames(2); return island.waves.wave >= count; }, wave); if (next) break;
    }
    await page.evaluate(() => { const app = window.netstorm; app._openTell('Patch1101.KeepIslandNextWave'); app.stepFixedFrames(400); }); report.wave = await page.evaluate(() => window.netstorm._keepIslandGump.text()); assert.match(report.wave, /^웨이브 43\n남은 적: \d+$/u); await shot(page, 'endless-43');
    await page.evaluate(() => { const app = window.netstorm, session = app._campaignWorld.session(), island = session.keepIsland(); session.runScriptBody((owner) => owner.developerDamage(island.temple, 1000000, 1, 0)); app._campaignWorld.centerOnObject(island.temple); app.stepFixedFrames(44); }); assert.equal(await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog)), false); await shot(page, 'endless-falling'); // 유닛이 부서지는 동안에는 창이 없다.
    report.dialogFrames = 44; while (report.dialogFrames < 400 && !await page.evaluate(() => Boolean(window.netstorm._mainMenu.dialog))) { await step(page, 4); report.dialogFrames += 4; } // 신전이 무너진 뒤 창이 뜰 때까지의 프레임(25ms)이다.
    await step(page, 20); report.lost = await page.evaluate(() => { const app = window.netstorm, { phase, wave, money } = app._campaignWorld.session().keepIsland().waves; return { phase, wave, money, dialog: Boolean(app._mainMenu.dialog), best: app._gameData.getInt('DoneKeepIsland7') }; }); assert.equal(report.lost.dialog, true); assert.ok(report.dialogFrames >= 60 && report.dialogFrames <= 320, '패배 창 프레임 ' + report.dialogFrames); assert.deepEqual([report.lost.phase, report.lost.wave, report.lost.best], ['lost', 42, 43]); assert.ok(report.lost.money >= 2000); await shot(page, 'endless-failed'); await close();
    const saved = Object.entries(JSON.parse(new OptionsFileStore(user).getItem('netstorm.progress')).values).filter(([key]) => /^donekeepisland7$/iu.test(key)).map(([, value]) => value); assert.deepEqual(saved, ['43']);
    if (oracle) { const cfg = path.join(user, 'Saves', 'options.cfg'), resaved = path.join(output, 'cpp-resaved.cfg'); execFileSync(oracle, ['resave', cfg, resaved], { windowsHide: true, timeout: 60000 }); fs.copyFileSync(resaved, cfg); report.cppResaved = true; } // 이 값을 모르는 cpppj 가 다시 저장해도 남아야 한다.
    page = await open(); await click(page, '캠페인'); await click(page, '뒤틀린 물결'); await shot(page, 'endless-best'); report.best = await page.evaluate(() => Boolean(window.netstorm._mainMenu.controlPoint('7 끝없는 물결 (최고 웨이브 43)'))); assert.equal(report.best, true); await close();
}
// 시작부터 승리와 다음 스테이지까지 모두 본다.
async function everything() {
    // 앱을 열고 향상된 에셋이 활성화될 때까지 최대 10초 기다린다.
    let page = await open(); for (let attempt = 0; attempt < 100 && !await page.evaluate(() => window.netstorm._presenter.output.enhanced.active); attempt += 1) await page.waitForTimeout(100);
    await click(page, '캠페인'); await shot(page, 'campaign'); await click(page, '뒤틀린 물결'); await shot(page, 'stages');
    await click(page, '1 첫 발소리'); await waitStage(page, 'KeepIsland1'); await click(page, '미션 시작'); await step(page, 40);
    // 와이드 화면에서 표시 줄은 지도 가운데 위에 있고, 카메라는 가려진 구역에 닿지 않는다.
    report.start = await page.evaluate(() => { const app = window.netstorm, view = app._campaignWorld.mapView(), camera = app._clientGameplay.camera(); app._campaignWorld.centerCamera(136, 0); app.stepFixedFrames(40);
        return { enhanced: app._presenter.output.enhanced.active, logical: [app._layout.logicalWidth, app._layout.logicalHeight], view, text: app._keepIslandGump.text(), top: camera.snapshot().pixels.y + view.top, limit: app._keepIslandPlan.stage.hiddenRows * 11, sp: app._campaignWorld.session().sp(1) }; });
    assert.equal(report.start.enhanced, true); assert.equal(report.start.sp, 2000); assert.match(report.start.text, /^웨이브 1\/10\n/u); assert.ok(report.start.top >= report.start.limit); await shot(page, 'top');
    // 개발 실행에서는 로컬 MCP 가 쓰는 조작으로 다리를 집어 하얀 다리 옆에 놓는다. 후보에는 가려진 구역의 칸이 없어야 한다.
    if (!packaged) {
        // 로컬 MCP 조작 함수를 이름과 입력으로 호출한다.
        const agent = (name, input) => page.evaluate(([tool, value]) => window.netstormAgent[tool](value), [name, input]); report.mcp = { state: (await agent('netstorm_get_state')).state };
        // World의 다리(TYPE 82) 객체 수를 세는 함수로, 배치 전 수를 기준으로 남긴다.
        const bridges = () => page.evaluate(() => window.netstorm._campaignWorld.session().world().objects().filter((row) => row.object.type === 82).length), before = await bridges();
        await agent('netstorm_input', { type: 'pointer', action: 'click', x: 20, y: 43 }); await step(page, 20);
        // 화면 위쪽(가려진 구역의 바로 아래)과 신전 옆에서 차례로 후보를 찾는다. 붉은 다리는 이어진 방향 말고는 옆이 닫혀 있어 위쪽 후보는 없을 수 있다. (2026-12-30 E3080: 둘째 자리를 섬으로 옮김)
        const at = async (y) => { const x = await page.evaluate(() => { const app = window.netstorm, pixels = app._clientGameplay.camera().snapshot().pixels; return Math.round(app._keepIslandPlan.stage.temple[0] * 16 - pixels.x); });
            await agent('netstorm_input', { type: 'pointer', action: 'move', x, y }); await step(page, 10); return agent('netstorm_placement_candidates', { radius: 24, limit: 200 }); };
        // 가려진 구역 아래와 신전 옆 두 곳에서 다리 배치 후보를 조회한다.
        const upper = await at(30); await page.evaluate(() => { const app = window.netstorm, temple = app._keepIslandPlan.stage.temple; app._campaignWorld.centerCamera(temple[0], temple[1]); app.stepFixedFrames(40); }); const lower = await at(330), rows = [...upper.candidates, ...lower.candidates]; report.mcp.candidates = [upper.candidates.length, lower.candidates.length, Math.min(...rows.map((row) => row.cellY))];
        assert.equal(upper.holding, true); assert.ok(lower.candidates.length > 0); assert.ok(rows.every((row) => row.cellY >= report.start.limit / 11));
        await agent('netstorm_input', { type: 'pointer', action: 'click', x: lower.candidates[0].x, y: lower.candidates[0].y }); await step(page, 40); report.mcp.placed = await bridges() - before; assert.ok(report.mcp.placed > 0); await shot(page, 'mcp-bridge');
    }
    // 아처 하나를 최고 레벨까지 올리고 단계별 가격과 마지막 배율을 본다. 건설 과정은 이 확인의 대상이 아니다. (2026-12-30 E3076)
    report.upgrade = await page.evaluate(async () => {
        const app = window.netstorm, session = app._campaignWorld.session(), upgrades = session.keepIsland().upgrades, before = session.sp(1), prices = []; let base = 0;
        const sid = session.runScriptBody((owner) => { const made = owner.world.create(app._gameAssets.typeTable.find('sunArcher'), 0); owner.ownership.setOwner(made, 1); owner.world.pop(made, 60, 200, 0); owner.hp.addSp(1, 20000); base = owner.hp.maxHitPoints(made); return made; });
        // 한 단계는 4초(160프레임)다. 올릴 수 없는 상태가 되면 멈춘다.
        while (upgrades.state(sid).reason === 'ready') { prices.push(upgrades.state(sid).cost); upgrades.request(sid); await app.stepFixedFrames(170); }
        return session.runScriptBody((owner) => {
            const result = { prices, level: upgrades.level(sid), reason: upgrades.state(sid).reason, ratio: Math.round(owner.hp.maxHitPoints(sid) / base * 100) / 100, range: upgrades.rangeScale(sid), refund: owner.hp.plan(sid, 1, true).refund };
            owner.world.destroy(sid, 0); owner.hp.addSp(1, Math.fround(before - session.sp(1))); return result;
        });
    });
    assert.deepEqual(report.upgrade, { prices: [200, 240, 288, 346, 415, 498, 597, 717, 860], level: 10, reason: 'max', ratio: 5.16, range: 1.2, refund: 1090 }); // 건설 200과 업그레이드 4,161을 더한 4,361의 25%다.
    // 가로로 이어진 아크 스파이어 두 기의 레벨을 다르게 올리며 사이에 선 적이 한 번에 받는 피해를 잰다. 둘 중 낮은 레벨을 따라야 한다. (2026-12-30 E3080)
    report.arc = await page.evaluate(async () => {
        const app = window.netstorm, session = app._campaignWorld.session(), upgrades = session.keepIsland().upgrades, types = app._gameAssets.typeTable, before = session.sp(1), hits = [];
        const [left, right, enemy] = session.runScriptBody((owner) => { owner.hp.addSp(1, 20000); return [['thunderFence', 60, 1], ['thunderFence', 72, 1], ['bulf', 66, 2]].map(([name, x, who]) => { const sid = owner.world.create(types.find(name), 0); owner.ownership.setOwner(sid, who); owner.world.pop(sid, x, 200, 0); return sid; }); });
        const hp = () => session.runScriptBody((owner) => { const raw = owner.core.pool.slot(enemy); return new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getInt32(26, true); });
        const zap = async () => { const start = hp(); for (let frame = 0; frame < 120; frame += 1) { await app.stepFixedFrames(1); if (hp() < start) return start - hp(); } return 0; }; // 첫 방전이 준 피해다.
        const raise = async (sid) => { upgrades.request(sid); await app.stepFixedFrames(170); };
        hits.push(await zap()); await raise(left); hits.push(await zap()); await raise(right); hits.push(await zap());
        const refund = session.runScriptBody((owner) => { const value = owner.hp.plan(left, 1, true).refund; for (const sid of [left, right, enemy]) owner.world.destroy(sid, 0); owner.hp.addSp(1, Math.fround(before - session.sp(1))); return value; });
        return { hits, refund };
    });
    assert.deepEqual(report.arc, { hits: [45, 45, 47], refund: 400 });
    // 첫 웨이브의 적이 보이는 곳까지 나왔을 때의 모습을 향상된 에셋으로 남긴다.
    await page.evaluate(() => window.netstorm._openTell('Patch1101.KeepIslandNextWave')); 
    // 선두가 하얀 다리의 보이는 부분을 12칸 넘게 걸을 때까지 진행한다.
    for (let round = 0; round < 200; round += 1) {
        if (await page.evaluate(() => { const app = window.netstorm, session = app._campaignWorld.session(), island = session.keepIsland(), hidden = app._keepIslandPlan.stage.hiddenRows; app.stepFixedFrames(20);
            return session.runScriptBody((owner) => island.enemies.some((sid) => { const raw = owner.core.pool.slot(sid); return new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getFloat32(18, true) > hidden + 12; })); })) break;
    }
    await shot(page, 'enemies');
    // 모든 웨이브를 끝까지 진행한다. 카운트다운만 건너뛰고, 보이는 적은 실제 피해로 없앤다.
    for (let round = 0; round < 1200; round += 1) {
        // 카운트다운을 건너뛰고 보이는 적에게 피해를 준 뒤 60프레임 진행해 웨이브 상태를 읽는다.
        const phase = await page.evaluate(() => { const app = window.netstorm, session = app._campaignWorld.session(), island = session.keepIsland(); island.startNow(); session.runScriptBody((owner) => { for (const sid of island.enemies) owner.developerDamage(sid, 1000000, 1, 0); }); app.stepFixedFrames(60); return island.waves.phase; });
        if (phase === 'won' || phase === 'lost') break;
    }
    await step(page, 60); report.won = await page.evaluate(() => { const waves = window.netstorm._campaignWorld.session().keepIsland().waves; return { phase: waves.phase, kills: waves.kills, dialog: Boolean(window.netstorm._mainMenu.dialog) }; });
    assert.deepEqual(report.won, { phase: 'won', kills: 285, dialog: true }); await shot(page, 'won'); await click(page, '미션 나가기'); await step(page, 40); await close();
    // 저장 파일에 완료 값이 있고, cpppj 의 저장 코드가 다시 저장해도 남는다.
    const cfg = path.join(user, 'Saves', 'options.cfg'), done = () => Object.entries(JSON.parse(new OptionsFileStore(user).getItem('netstorm.progress')).values).filter(([key]) => /^donekeepisland1$/iu.test(key)).map(([, value]) => value);
    assert.deepEqual(done(), ['1']);
    // cpppj 도구로 options.cfg를 다시 저장해도 클리어 기록이 남는지 확인한다.
    if (oracle) { const resaved = path.join(output, 'cpp-resaved.cfg'); execFileSync(oracle, ['resave', cfg, resaved], { windowsHide: true, timeout: 60000 }); fs.copyFileSync(resaved, cfg); assert.deepEqual(done(), ['1']); report.cppResaved = true; }
    // 다시 시작하면 클리어 표시가 있고 둘째 스테이지가 열려 있다.
    page = await open(); await click(page, '캠페인'); await click(page, '뒤틀린 물결'); await shot(page, 'stages-after');
    report.unlocked = await page.evaluate(() => [2, 3].map((number) => Boolean(window.netstorm._mainMenu.controlPoint({ 2: '2 굽이진 길', 3: '3 긴 행군' }[number])))); assert.deepEqual(report.unlocked, [true, false]);
    await click(page, '2 굽이진 길'); await waitStage(page, 'KeepIsland2'); await close();
}

try {
    if (process.argv[4] === 'endless') await endless(); else await everything();
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); report.ok = true;
} catch (error) { report.failure = error.stack || String(error); process.exitCode = 1; }
finally { if (application) await application.close().catch(() => {}); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n'); console.log(JSON.stringify(report)); }
