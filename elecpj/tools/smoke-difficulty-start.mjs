// 난이도별 시작 자금·적 채취 목표·동맹 AI 전략을 실제 Electron 창에서 확인한다.
// 사용: node elecpj/tools/smoke-difficulty-start.mjs <새 결과 폴더>. 사용자 폴더 대신 결과 폴더의 user 하위만 쓴다.
// NETSTORM_TEST_PACKAGE=<elecpj 압축 해제 폴더>는 배포 실행 파일로, NETSTORM_TEST_WEB=<webpj 압축 해제 폴더>는 웹 배포본을 Chromium으로 확인한다.
// 다섯 난이도의 1-1·스커미시·튜토리얼 1~6 시작 값, 숨김 난이도의 목록과 잠긴 값, 메뉴 선택 저장과 Reset All을 차례로 검사한다(2026-12-28 WB-DIFF-5·EL-DIFF-3).
// 2026-12-27 E3038 AGENTS.md 11차 변경(쉬움 계열의 플레이어·동맹 지원, 아주 어려움 채취 +2) 확인용으로 추가했다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

// 이 도구의 상위 폴더(elecpj)와 그 패키지 기준의 require 함수를 준비한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
// webpj의 Playwright에서 Electron 실행기를, elecpj에서 옵션 파일 저장소를 불러온다.
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2]) throw new Error('새 결과 폴더가 필요합니다.');
// 새 결과 폴더와 난이도별 결과를 모을 보고서다.
const output = path.resolve(process.argv[2]), report = { errors: [], external: [], rows: [] };
fs.mkdirSync(output, { recursive: true });

// 난이도 번호별 기대 값이다: 플레이어 1-1, 1-1 적의 시작 자금·채취, 스커미시 플레이어·동맹, 동맹 전략이다. 스커미시의 적은 자기 난이도(보통)를 쓴다.
const expected = { 1: [4000, 1, 6000, 'legacy'], 2: [3000, 1, 5000, 'legacy'], 3: [3000, 2, 5000, 'legacy'], 4: [5000, 1, 7000, 'improved'], 5: [3000, 3, 5000, 'legacy'] };
const packaged = process.env.NETSTORM_TEST_PACKAGE, web = process.env.NETSTORM_TEST_WEB; // 둘 다 없으면 elecpj 개발 실행이다.
let server = null; // 웹 배포본을 여는 로컬 정적 서버다.

// 설정을 넣고 한 판본을 띄워 메인 메뉴까지 간다. persistent는 웹의 저장을 다시 여는 데 쓰는 브라우저 컨텍스트다.
async function open(user, values, persistent = null) {
    const settings = JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, ...values } });
    let page, close;
    if (web) {
        const { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
        const browser = persistent?.browser ?? await chromium.launch(), context = persistent?.context ?? await browser.newContext({ viewport: { width: 1024, height: 768 }, locale: 'en-US' });
        if (values) await context.addInitScript((text) => { if (!window.localStorage.getItem('test.seeded')) { window.localStorage.setItem('test.seeded', '1'); window.localStorage.setItem('netstorm.settings', text); } }, settings);
        page = await context.newPage(); close = async (keep) => { await page.close(); if (!keep) await browser.close(); return { browser, context }; };
    } else {
        if (values) new OptionsFileStore(user).setItem('netstorm.settings', settings);
        const application = packaged ? await launchPackagedTest(packaged, user) : await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
        page = await application.firstWindow(); close = async () => { await application.close(); return null; };
    }
    page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', (request) => { if (/^https?:/iu.test(request.url()) && !request.url().startsWith('http://127.0.0.1:') && !/fonts\.(?:googleapis|gstatic)\.com/u.test(request.url())) report.external.push(request.url()); });
    await page.goto(web ? 'http://127.0.0.1:9814/?fixed=25&mute&lang=en&aspect=4:3' : 'netstorm-app://game/index.html?fixed=25&mute&lang=en&aspect=4:3');
    await enterMainMenu(page); return { page, close };
}

// 메인 메뉴의 단추나 펼친 행을 실제 마우스로 누른다.
async function click(page, label) {
    const point = await page.evaluate((text) => { const app = window.netstorm, found = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!found) throw new Error('단추 없음: ' + text);
        return { x: rect.left + found.x * rect.width / app._layout.logicalWidth, y: rect.top + found.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y); await page.evaluate(() => window.netstorm.stepFixedFrames(20));
}

// 옵션의 난이도 목록을 펼쳐 라벨과 표시를 읽는다.
async function choices(page) {
    await click(page, 'Options');
    return page.evaluate(() => window.netstorm._mainMenu.popup.levels[0].list.items.map((item) => item.spec).find((item) => item.label === 'Difficulty').items.map((item) => ({ label: item.label, checked: Boolean(item.checked) })));
}

// 지금 화면에서 미션 하나를 시작해 플레이어·AI의 시작 값을 읽는다. 스커미시의 2번은 동맹, 3번은 적이다.
async function start(page, kind, picture) {
    await page.evaluate((name) => name === 'skirmish' ? window.netstorm._startSkirmish(window.netstorm._loadSkirmishSettings()) : window.netstorm._beginCampaignFromDialog(name), kind);
    // 월드와 로그인이 준비되고 미션 Start가 돌 때까지 원래 고정 프레임을 진행한다.
    for (let frame = 0; frame < 1500; frame += 5) {
        if (await page.evaluate(async () => { await window.netstorm.stepFixedFrames(5); return Boolean(window.netstorm._clientGuide?.current()?.runtime.gate.started) && Boolean(window.netstorm._mainMenu.dialog); })) break;
    }
    const row = await page.evaluate(() => {
        const app = window.netstorm, session = app._campaignWorld.session(), ai = {};
        // 살아 있는 AI마다 지금 자금·대본 시작 자금·채취 목표·전략 이름을 읽는다.
        for (let owner = 1; owner < 9; owner += 1) {
            const token = session.participation().brain(owner); if (!token) continue;
            const raw = session.aiMemory().bytes(token), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
            ai[owner] = { start: view.getInt32(0x22c, true), collectors: view.getInt32(0x234, true), policy: session.aiImprovedObservation(owner).split('\t')[0], priest: session.aiPriestObservation(owner) !== '' }; // priest: 사제 안전 판단이 붙었는지다(E3064).
        }
        return { mission: app._clientGuide.current().script.name, sp: session.sp(1), ai };
    });
    await page.screenshot({ path: path.join(output, picture + '.png') });
    await page.evaluate(async () => { window.netstorm._leaveCampaignMission(); await window.netstorm.stepFixedFrames(20); });
    return row;
}

// 한 난이도로 띄워 1-1, 동맹이 있는 스커미시, 튜토리얼 1~6을 이어서 확인한다.
async function run(level, tutorialBase) {
    const { page, close } = await open(path.join(output, `user-${level}`), { difficulty: level, difficultyVeryEasyUnlocked: 1, difficultyVeryHardUnlocked: 1, skirmishAiCount: 2, skirmishAi2Diff: 2, skirmishAi2Ally: 1, skirmishAi3Diff: 2, skirmishAi3Ally: 0 });
    try {
        const row = { level };
        // 캠페인, 스커미시, 튜토리얼 1~6을 차례로 시작해 결과를 담는다.
        for (const [name, kind] of [['campaign', 'TheWarBegins'], ['skirmish', 'skirmish'], ...[1, 2, 3, 4, 5, 6].map((number) => ['tutorial' + number, 'Tutorial' + number])]) row[name] = await start(page, kind, `${name}-${level}`);
        report.rows.push(row); console.log(JSON.stringify(row));
        const [sp, collectors, skirmish, policy] = expected[level], enemy = Object.values(row.campaign.ai)[0];
        for (const mission of Object.values(row).filter((value) => value.ai)) for (const ai of Object.values(mission.ai)) assert.equal(ai.priest, ai.policy === 'improved'); // 개선 AI에만 사제 안전 판단이 붙는다(E3064).
        assert.equal(row.campaign.sp, sp); assert.equal(enemy.collectors, collectors); assert.equal(row.skirmish.sp, skirmish);
        assert.equal(row.skirmish.ai[2].start, skirmish); assert.equal(row.skirmish.ai[2].policy, policy); assert.equal(row.skirmish.ai[3].start, 5000); assert.equal(row.skirmish.ai[3].policy, 'legacy');
        // 튜토리얼은 어느 난이도에서도 모든 소유자의 시작 자금이 보통과 같다.
        const money = [1, 2, 3, 4, 5, 6].map((number) => { const { mission, sp: own, ai } = row['tutorial' + number]; return { mission, own, ai: Object.fromEntries(Object.entries(ai).map(([owner, value]) => [owner, value.start])) }; });
        if (tutorialBase) assert.deepEqual(money, tutorialBase);
        return money;
    } finally { await close(); }
}

// 숨김 난이도의 목록과 잠긴 값, 메뉴 선택의 저장, Reset All 뒤 초기값을 확인한다.
async function hidden() {
    const user = path.join(output, 'user-hidden'), result = report.hidden = {}; let game = await open(user, { difficulty: 4 });
    result.locked = await choices(game.page); assert.deepEqual(result.locked.map((item) => item.label), ['Easy', 'Normal', 'Hard']); assert.equal(result.locked[1].checked, true);
    await game.page.keyboard.press('Escape'); await game.page.evaluate(() => window.netstorm.stepFixedFrames(20));
    result.lockedSp = (await start(game.page, 'TheWarBegins', 'locked')).sp; assert.equal(result.lockedSp, 3000);
    await game.close();
    const second = path.join(output, 'user-unlocked'); game = await open(second, { difficultyVeryEasyUnlocked: 1, difficultyVeryHardUnlocked: 1 });
    result.unlocked = await choices(game.page); assert.deepEqual(result.unlocked.map((item) => item.label), ['Very Easy', 'Easy', 'Normal', 'Hard', 'Very Hard']);
    await click(game.page, 'Difficulty'); await click(game.page, 'Very Hard');
    let kept = await game.close(true); game = await open(second, null, kept);
    result.saved = await choices(game.page); assert.equal(result.saved.find((item) => item.checked).label, 'Very Hard');
    await game.page.screenshot({ path: path.join(output, 'saved.png') });
    await click(game.page, 'Reset All'); await game.page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.length === 2);
    // elecpj는 초기화 뒤 스스로 종료하고 웹은 같은 페이지를 다시 읽는다. 둘 다 다시 연 화면에서 확인한다.
    await click(game.page, 'Reset All').catch(() => {}); await new Promise((resolve) => setTimeout(resolve, 5000)); kept = await game.close(true).catch(() => null);
    game = await open(second, null, kept); await game.page.evaluate(() => window.netstorm.stepFixedFrames(20));
    result.reset = await game.page.evaluate(() => ({ difficulty: window.netstorm._settings.get('difficulty'), easy: window.netstorm._settings.get('difficultyVeryEasyUnlocked'), hard: window.netstorm._settings.get('difficultyVeryHardUnlocked') }));
    assert.ok(!Number(result.reset.easy) && !Number(result.reset.hard)); assert.ok([undefined, null, 0, 2].includes(result.reset.difficulty));
    await game.close(); console.log(JSON.stringify(result));
}

try {
    if (web) {
        server = createRequire(path.join(root, '../webpj/package.json'))('./server.js').createStaticServer('/', { rootDirectory: path.resolve(web) });
        await new Promise((resolve) => server.listen(9814, '127.0.0.1', resolve));
    }
    // 저장 번호 1 쉬움·2 보통·3 어려움·4 아주 쉬움·5 아주 어려움이다. 보통의 튜토리얼 자금을 나머지의 기준으로 쓴다.
    let base = null; for (const level of [2, 1, 4, 3, 5]) { const money = await run(level, base); base ??= money; }
    await hidden();
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; console.error(report.failure); } finally { server?.close(); }
fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
