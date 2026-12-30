// 실제 웹/Electron의 MOD 호스트가 원본 SP 사본만 정규화하고 사건을 계속 보내는지 검사한다.
// 사용: node elecpj/tools/smoke-mod-sp.mjs [--web] [--empty] <보고서 폴더>. 실제 창 확인 규칙을 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { spawn } from 'node:child_process';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 두 제품을 같은 입력으로 검사하되 사용자 설정은 새 프로필에 격리한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const web = process.argv.includes('--web'), empty = process.argv.includes('--empty');
const output = path.resolve(process.argv.slice(2).find(value => !value.startsWith('--')) || path.join(root, 'out', `mod-sp-${Date.now()}`));
const require = createRequire(path.join(root, '../webpj/package.json'));
const { chromium, _electron: electron } = require('playwright');
const report = { web, empty, output, errors: [], consoleErrors: [], warnings: [], cspViolations: [], logs: [], samples: [] };
// 이 도구가 만든 앱/서버만 반납한다.
let application, browser, server, page;
fs.mkdirSync(output, { recursive: true });

// 원래 Tell 단추의 논리 좌표를 실제 마우스 좌표로 바꾼다.
async function clickLabel(label) {
    const point = await page.evaluate(text => {
        const app = window.netstorm, p = app._mainMenu.controlPoint(text), r = app.canvas.getBoundingClientRect();
        return { x: r.left + p.x * r.width / app._layout.logicalWidth, y: r.top + p.y * r.height / app._layout.logicalHeight };
    }, label);
    await page.mouse.click(point.x, point.y);
}

try {
    if (web) {
        server = spawn(process.execPath, ['server.js'], { cwd: path.join(root, '../webpj'), windowsHide: true, stdio: 'ignore' });
        // 다른 작업의 서버는 종료하지 않고 현재 주소가 준비될 때까지 기다린다.
        for (let attempt = 0; attempt < 100; attempt += 1) {
            try { if ((await fetch('http://localhost:9803/')).ok) break; } catch { /* 서버 시작 경합 동안만 재확인한다. */ }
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
    page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); if (message.type() === 'warning') report.warnings.push(message.text()); if (message.text().startsWith('[CSP] ')) report.cspViolations.push(message.text()); if (message.text().includes('[mod:')) report.logs.push(message.text()); });
    // 최상위와 모드 프레임에 실제 CSP 위반이 발생하면 그 지시어와 차단 주소를 기록한다.
    await page.addInitScript(() => window.addEventListener('securitypolicyviolation', event => console.warn('[CSP] ' + event.effectiveDirective + ' ' + event.blockedURI)));
    // 웹 모드면 로컬 debug.html, 아니면 앱 내부 주소를 연다.
    const base = web ? 'http://localhost:9803/debug.html' : 'netstorm-app://game/index.html';
    await page.goto(`${base}?mute&lang=en&aspect=4:3&title=0`);
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => (window.netstorm.platform.storage ?? window.localStorage).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
    await page.reload(); await enterMainMenu(page);
    if (!empty) await page.evaluate(async () => {
        const pkg = { format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.mod-sp', name: 'SP snapshot', version: '1.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': "export default function(api){api.on('sessionStart',()=>api.log('info','sp-start:'+(api.getPlayers().find(p=>p.owner===2)?.stormPower??0)));api.on('tick',()=>api.log('info','sp-tick:'+(api.getPlayers().find(p=>p.owner===2)?.stormPower??0)));api.on('sessionEnd',()=>api.log('info','sp-end'));}" } };
        await window.netstorm._mods.store.install(JSON.stringify(pkg)); await window.netstorm._mods.store.setEnabled(pkg.manifest.id, true);
    });
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
    // 로딩 Cancel은 보존하고 브리핑/첫 안내만 실제 클릭한다.
    for (let attempt = 0; attempt < 180; attempt += 1) {
        // 떠 있는 대화창의 마지막 단추 라벨을 읽는다.
        const label = await page.evaluate(() => window.netstorm._mainMenu?.dialog?.buttons?.at(-1)?.label ?? null);
        if (label && !/^(Cancel|취소)$/u.test(label)) await clickLabel(label);
        if (await page.evaluate(() => window.netstorm._campaignWorld?.session().localConnectionReady() && window.netstorm._gameClock.gameSeconds() > 5 && !window.netstorm._mainMenu?.dialog)) break;
        await page.waitForTimeout(500);
        if (attempt === 179) throw new Error('실제 미션 시작 시간 초과');
    }
    // 분산 SP 저장소와 AI 본체·공용 난수의 즉시 조회 전후를 비교한다.
    for (const [raw, expected] of [[-600.5, 0], [775.75, 775], [-0, 0], [5000, 5000], [4294967296, 4294967295], [0.75, 0]]) {
        // 값을 넣기 전까지 쌓인 sp-start 로그 수이며 새 로그를 구별하는 기준이다.
        const starts = report.logs.filter(value => value.includes('sp-start:')).length;
        // 스톰파워 값을 게임 안에 써 넣고 그 전후의 조회 결과를 표본으로 가져온다.
        const sample = await page.evaluate(async value => {
            const app = window.netstorm, session = app._campaignWorld.session(), mods = app._mods;
            app._gameClock.pushGamePause();
            const original = session.sp(2);
            try {
                await mods.whenIdle(); mods.end('replace'); await mods.whenIdle(); session.setSp(2, value);
                const store = session.spStorage(), before = store.pools(), seed = app._clientRandom.game.state;
                const brain = session.aiMemory().bytes(session.participation().brain(2)), brainBefore = brain.slice();
                mods.afterFrame();
                const pure = seed === app._clientRandom.game.state && before.every((word, index) => store.pools()[index] === word) && brainBefore.every((byte, index) => brain[index] === byte);
                const bits = store.get(2); await mods.whenIdle();
                return { raw: value, bits, pure, modes: mods.store.list() };
            } finally { session.setSp(2, original); app._gameClock.popGamePause(); }
        }, raw);
        report.samples.push(sample); assert.equal(sample.pure, true); assert.ok(sample.modes.every(item => item.lastError === null));
        if (!empty) {
            // 새 sessionStart 로그가 해당 사본을 받았는지 검사한다.
            for (let attempt = 0; attempt < 100 && report.logs.filter(value => value.includes('sp-start:')).length <= starts; attempt += 1) await page.waitForTimeout(50);
            // 지금까지 받은 sp-start 로그 전체를 모아 새 사본 값이 있는지 확인한다.
            const values = report.logs.filter(value => value.includes('sp-start:'));
            assert.ok(values.length > starts); assert.ok(values.slice(starts).some(value => value.endsWith('sp-start:' + expected)));
        }
    }
    await page.evaluate(() => {
        const session = window.netstorm._campaignWorld.session(), token = session.participation().brain(2), raw = session.aiMemory().bytes(token);
        const balance = new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getInt32(0x2d8, true);
        session.creditAiWallet(2, -600 - balance); session.setSp(2, -600);
        window.modSpNegativeReads = 0;
        const read = session.sp;
        // 음수 실제 읽기의 횟수만 기록하며 지갑/판정값을 바꾸지 않는다.
        session.sp = function (owner) { const value = read.call(this, owner); if (owner === 2 && value < 0) window.modSpNegativeReads += 1; return value; };
    });
    // 장시간 관찰을 시작하는 시점의 게임 시간(초)이다.
    const started = await page.evaluate(() => window.netstorm._gameClock.gameSeconds());
    // 125게임초 동안 정상 프레임/Worker가 계속 진행되는지 짧은 대기로 관찰한다.
    for (let interval = 0; interval < 5; interval += 1) {
        await page.waitForFunction(begin => window.netstorm._gameClock.gameSeconds() >= begin + 25, started + interval * 25, { timeout: 60000 });
        console.log(JSON.stringify(await page.evaluate(() => ({ seconds: window.netstorm._gameClock.gameSeconds(), negativeReads: window.modSpNegativeReads }))));
    }
    report.observation = await page.evaluate(() => ({ game: window.netstorm._gameClock.gameSeconds(), negativeReads: window.modSpNegativeReads, modes: window.netstorm._mods.store.list() }));
    assert.ok(report.observation.negativeReads > 100); assert.ok(report.observation.modes.every(item => item.lastError === null));
    if (!empty) assert.ok(report.logs.filter(value => value.includes('sp-tick:')).length > 10);
    else assert.deepEqual(report.observation.modes, []);
    await page.screenshot({ path: path.join(output, 'mission.png') });
    await page.evaluate(() => window.netstorm._leaveCampaignMission());
    await page.evaluate(() => window.netstorm._mods.whenIdle());
    if (!empty) assert.ok(report.logs.some(value => value.includes('sp-end')));
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.cspViolations, []); report.ok = true;
} catch (error) {
    report.ok = false; report.failure = error.stack ?? String(error); process.exitCode = 1;
    if (page && !page.isClosed()) report.failureState = await page.evaluate(() => ({ state: window.netstorm?.state, modes: window.netstorm?._mods?.store.list() })).catch(() => null);
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    // 앱의 실제 반납 결과를 기록하며 이전 실패를 정상 종료로 바꾸지 않는다.
    const child = application?.process();
    await application?.close(); await browser?.close(); server?.kill();
    if (child) { report.exitCode = child.exitCode; if (child.exitCode !== 0) { report.ok = false; process.exitCode = 1; } }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify({ ...report, logs: report.logs.slice(-10) }, null, 2));
}
