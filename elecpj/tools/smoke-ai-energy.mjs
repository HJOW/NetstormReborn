// 실제 웹/Electron 스커미시에서 새 AI 수송 유닛의 Pop 직전 에너지를 관찰한다.
// node elecpj/tools/smoke-ai-energy.mjs [--web] [보고서 디렉토리]. 실제 창 실행 규칙을 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { spawn } from 'node:child_process';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 웹은 로컬 정적 서버/Chromium, Electron은 격리 사용자 폴더의 제품 번들을 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const web = process.argv.includes('--web');
const output = path.resolve(process.argv.slice(2).find(value => !value.startsWith('--')) || path.join(root, 'out', `ai-energy-${web ? 'web' : 'electron'}-${Date.now()}`));
const require = createRequire(path.join(root, '../webpj/package.json'));
const { chromium, _electron: electron } = require('playwright');
const report = { web, errors: [], consoleErrors: [], output, trace: [] };
// Electron 앱 또는 브라우저, 개발 서버, 페이지의 참조다.
let application, browser, server, page;
fs.mkdirSync(output, { recursive: true });
try {
    if (web) {
        server = spawn(process.execPath, ['server.js'], { cwd: path.join(root, '../webpj'), windowsHide: true, stdio: 'ignore' });
        // 이미 점유된 서버도 같은 저장소 제품인지 최종 페이지에서 확인한다.
        for (let attempt = 0; attempt < 100; attempt += 1) {
            try { if ((await fetch('http://localhost:9803/')).ok) break; } catch { /* 서버 준비 동안만 다시 확인한다. */ }
            await new Promise(resolve => setTimeout(resolve, 100));
        }
        browser = await chromium.launch(); page = await browser.newPage({ viewport: { width: 1024, height: 768 } });
    } else {
        // elecpj에 설치된 Electron 실행 파일 경로다.
        const executablePath = createRequire(path.join(root, 'package.json'))('electron');
        application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') }, timeout: 60000 });
        page = await application.firstWindow();
    }
    page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    // 웹 모드면 로컬 debug.html, 아니면 앱 내부 주소를 연다.
    const base = web ? 'http://localhost:9803/debug.html' : 'netstorm-app://game/index.html';
    await page.goto(`${base}?fixed=25&mute&lang=en&aspect=4:3`);
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => (window.netstorm.platform.storage ?? localStorage).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.reload(); await enterMainMenu(page);
    // 첫 메뉴 프레임의 State 확정을 마친 뒤 새 Guide를 예약한다(L2/L3와 같은 시작 순서).
    await page.evaluate(async () => { await window.netstorm._prepareCampaignAudio(); await window.netstorm.stepFixedFrames(1); });
    // AI 한 명의 실제 게임을 고정된 섬 선택 난수로 시작한다. 게임 RNG 자체는 바꾸지 않는다.
    await page.evaluate(async () => {
        const app = window.netstorm, random = Math.random, begin = app._beginSkirmish; let pending;
        try {
            app._beginSkirmish = function (launch) { pending = begin.call(this, launch); return pending; };
            Math.random = () => 0.25;
            const settings = app._loadSkirmishSettings(); settings.aiCount = 3;
            // 세 적의 어려움 설정은 정상 AI 배치 경로를 더 자주 관측하기 위한 시험 입력이다.
            for (const ai of settings.ai) { ai.difficulty = 3; ai.ally = false; }
            if (!app._startSkirmish(settings)) throw new Error('스커미시 시작 실패');
            Math.random = random;
            if (!await pending) throw new Error('스커미시 자료 준비 취소');
        } finally { Math.random = random; app._beginSkirmish = begin; }
    });
    // 실제 로그인과 안내 단추를 처리해 시작 장벽을 통과한다.
    for (let attempt = 0; attempt < 1200; attempt += 1) {
        // 한 프레임 진행한 뒤 캠페인 화면과 시작 관문이 열려 게임 시간이 흐르는지 확인한다.
        const ready = await page.evaluate(async () => { const app = window.netstorm; await app.stepFixedFrames(1); return app._campaignDisplayActive() && app._clientGuide.current()?.runtime.gate.started === 1 && !app._clientGuide.current()?.runtime.gate.scriptPaused && !app._gameClock.paused() && app._gameClock.gameSeconds() > 1; });
        // 떠 있는 대화창의 마지막 단추 라벨을 읽는다.
        const label = await page.evaluate(() => window.netstorm._mainMenu?.dialog?.buttons?.at(-1)?.label ?? null);
        if (attempt < 10 || (label && !/^(Cancel|취소)$/u.test(label))) report.trace.push(await page.evaluate(() => ({ state: window.netstorm.state, gate: window.netstorm._clientGuide.current()?.runtime.gate, buttons: window.netstorm._mainMenu?.dialog?.buttons?.map(button => button.label) })));
        // 로그인 진행 창의 Cancel은 누르지 않고 실제 브리핑만 닫는다.
        if (label && !/^(Cancel|취소)$/u.test(label)) {
            // 단추의 논리 좌표를 캔버스 화면 좌표로 바꾼다.
            const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), r = app.canvas.getBoundingClientRect(); return { x: r.left + p.x * r.width / app._layout.logicalWidth, y: r.top + p.y * r.height / app._layout.logicalHeight }; }, label);
            await page.mouse.click(point.x, point.y);
        }
        if (ready && !label) break;
        if (attempt === 1199) throw new Error('스커미시 시작 장벽 시간 초과: ' + JSON.stringify(await page.evaluate(() => ({ state: window.netstorm.state, gate: window.netstorm._clientGuide.current()?.runtime.gate, dialog: window.netstorm._mainMenu?.dialog?.title }))));
    }
    await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), world = session.world(), original = world.pop;
        window.energyObservation = { placements: [], checks: 0, denied: 0, started: app._gameClock.gameSeconds(), brains: [2, 3, 4].map(owner => session.participation().brain(owner)), types: session.core().types.map((type, index) => ({ index, name: type.name })).filter(type => /walker/iu.test(type.name)) };
        // 송금 후 자금이 충분한 제보 조건을 격리 지갑 입력으로 만든다. AI 판단/난수는 직접 실행하지 않는다.
        for (const owner of [2, 3, 4]) session.creditAiWallet(owner, 5000);
        const supply = session.energySupply(), evaluate = supply.evaluate;
        // 공급 판정 호출은 실제 결과를 그대로 반환하고 검사가 거절한 수만 센다.
        supply.evaluate = function (...args) { const result = evaluate.apply(this, args); if (args[3] === 137) { window.energyObservation.checks += 1; if (!result.value) window.energyObservation.denied += 1; } return result; };
        const seen = new Set(world.objects().map(({ sid }) => sid));
        // 실제 생성 경로의 Pop 전에 조회하며 유닛/명령/난수는 변경하지 않는다.
        world.pop = function (sid, x, y, ...args) {
            const raw = session.core().pool.slot(sid);
            if (!seen.has(sid) && raw[10] >= 70 && (session.core().types[raw[10]].flags2 & 0x30000) && raw[34] > 1) {
                window.energyObservation.placements.push({ sid, type: raw[10], owner: raw[34], x, y, energy: evaluate.call(supply, '', x, y, raw[10], raw[34]).value, time: app._gameClock.gameSeconds() });
                seen.add(sid);
            }
            return original.call(this, sid, x, y, ...args);
        };
    });
    // 짧은 묶음으로 모든 프레임을 실행한다. 전투 결과를 강제로 바꾸지 않는다.
    for (let batch = 0; batch < 110; batch += 1) {
        await page.evaluate(() => window.netstorm.stepFixedFrames(75));
        // 장시간 관측의 실제 게임 시각과 누적 배치 수를 보고한다.
        if (batch % 25 === 24) console.log(JSON.stringify(await page.evaluate(() => ({ seconds: window.netstorm._gameClock.gameSeconds(), placements: window.energyObservation.placements.length, checks: window.energyObservation.checks }))));
    }
    report.observation = await page.evaluate(() => ({ ...window.energyObservation, finished: window.netstorm._gameClock.gameSeconds() }));
    await page.screenshot({ path: path.join(output, 'skirmish.png') });
    assert.ok(report.observation.finished - report.observation.started >= 180);
    assert.ok(report.observation.checks > 0, 'Wind Walker 실제 에너지 검사 미관측');
    assert.ok(report.observation.placements.length > 0, 'AI 수송 유닛 배치 미관측');
    assert.deepEqual(report.observation.placements.filter(item => !item.energy), []);
    assert.deepEqual(report.errors, []);
    assert.deepEqual(report.consoleErrors, []);
    report.ok = true;
} catch (error) { report.ok = false; report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    await application?.close(); await browser?.close(); server?.kill();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify(report, null, 2));
}
