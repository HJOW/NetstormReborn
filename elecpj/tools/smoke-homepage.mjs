// 배포판의 homepage.js 가 실제 Electron 창의 메인 메뉴를 바꾸는지, 없어도 게임이 정상인지 확인한다.
// 사용: node elecpj/tools/smoke-homepage.mjs <압축을 푼 검사용 배포 폴더> <새 결과 폴더>. 배포 폴더의 homepage.js 를 고치고 이름을 바꾸므로 사본만 지정한다. AGENTS 실제 창 실행 규칙을 따른다.
// (2026-12-30 WB04-E3071: EL-HOME-1 확인용으로 추가)
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 저장소의 Electron 자동화 API 와 개발용 실행 파일이다. 배포 폴더에서는 앱 코드와 자료를 쓴다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const { _electron: electron } = createRequire(path.join(root, '..', 'webpj', 'package.json'))('playwright');
const directory = path.resolve(process.argv[2] || ''), output = path.resolve(process.argv[3] || '');
const executablePath = path.join(directory, process.platform === 'win32' ? 'Netstorm.exe' : 'Netstorm'), homepage = path.join(directory, 'resources', 'app', 'app', 'dist', 'homepage.js');
assert.ok(process.argv[3] && !fs.existsSync(output), '새 결과 폴더를 지정하십시오.'); assert.ok(fs.existsSync(executablePath) && fs.existsSync(homepage), '배포 폴더에 실행 파일과 homepage.js 가 있어야 합니다.');
fs.mkdirSync(output, { recursive: true });

// 버튼 하나를 더하고 클릭 두 개를 바꾸는 시험용 스크립트다. Node API 가 보이는지도 함께 기록한다.
const SCRIPT = `window.homepageLog = []; window.netstormHomepage = { setup(menu) {
    window.homepageLog.push(menu.language, typeof require, typeof process);
    menu.addButton({ id: 'news', label: { english: 'News', korean: '소식' }, row: 2, onClick() { window.homepageLog.push('news'); } });
    menu.addButton({ id: 'more', label: 'More', items: [{ label: '공지', onClick() { window.homepageLog.push('notice'); } }, { separator: true }, { label: '링크', items: [{ label: '저장소', onClick() { window.homepageLog.push('repo'); } }] }] });
    menu.overrideButton('Credits', () => { window.homepageLog.push('credits'); });
    menu.overrideButton('Help', (runDefault) => { window.homepageLog.push('help'); runDefault(); });
} };`;

// 한 번 실행해 메인 메뉴의 버튼·로그·오류를 모은다. action 은 메뉴가 뜬 뒤 실제 마우스로 할 일이다.
async function run(name, action) {
    const application = await electron.launch({ executablePath, args: ['--lang=ko'], env: { ...process.env, NETSTORM_USER_DATA: path.join(output, `user-${name}`) }, timeout: 60000 }), consoleErrors = [], errors = [];
    try {
        const page = await application.firstWindow(); page.setDefaultTimeout(60000);
        page.on('pageerror', (error) => errors.push(error.message)); page.on('console', (message) => { if (message.type() === 'error') consoleErrors.push(message.text()); });
        await page.waitForFunction(() => window.netstorm?.state === 'clickToStart' || window.netstorm?.state === 'title');
        await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } })));
        consoleErrors.length = 0; errors.length = 0; // 설정을 쓰려고 연 첫 화면은 세지 않는다.
        await page.goto('netstorm-app://game/index.html?title=0&lang=korean&aspect=4:3'); await enterMainMenu(page);
        await page.waitForTimeout(500);
        // 라벨(추가한 버튼은 고유 이름)의 화면 위치를 실제로 누른다.
        const click = async (label) => {
            const point = await page.evaluate((text) => { const app = window.netstorm, at = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
                return at && { x: rect.left + at.x * rect.width / app._layout.logicalWidth, y: rect.top + at.y * rect.height / app._layout.logicalHeight }; }, label);
            assert.ok(point, '버튼 없음: ' + label); await page.mouse.click(point.x, point.y, { delay: 60 });
        };
        const state = () => page.evaluate(() => ({ labels: window.netstorm._mainMenu.buttons.map((button) => button.label), dialog: Boolean(window.netstorm._mainMenu.dialog), popup: Boolean(window.netstorm._mainMenu.popup), log: window.homepageLog ?? null }));
        await page.screenshot({ path: path.join(output, `${name}.png`) });
        const result = await action({ page, click, state }); return { ...result, consoleErrors, errors };
    } finally { await application.close(); }
}

// homepage.js 구성별 관찰 결과를 담는 보고서다.
const report = {};
// 1. 기본 템플릿: 아무것도 추가하지 않는다.
report.template = await run('template', async ({ state }) => state());
// 2. 시험용 스크립트: 추가한 버튼, 바꾼 클릭, 원래 동작 부르기.
fs.writeFileSync(homepage, SCRIPT);
report.changed = await run('changed', async ({ page, click, state }) => {
    await click('news'); await click('Credits'); const afterCredits = await state(); await click('Help'); const afterHelp = await state(); await page.keyboard.press('Escape');
    // 2차·3차 메뉴를 열어 항목을 실행한다. (2026-12-30 WB04-E3073)
    await click('more'); await click('링크'); await page.screenshot({ path: path.join(output, 'submenu.png') }); await click('저장소'); await click('more'); await click('공지'); const log = (await state()).log;
    return { ...afterHelp, log, creditsDialog: afterCredits.dialog };
});
// 3. 파일 없음: 이름을 바꿔 두면 404 로그만 남고 메뉴는 기본과 같다.
fs.renameSync(homepage, homepage + '.removed');
report.missing = await run('missing', async ({ click, state }) => { const before = await state(); await click('Credits'); return { ...before, dialog: (await state()).dialog }; });
fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2));

assert.deepEqual(report.template.consoleErrors, []); assert.ok(!report.template.labels.includes('news'));
assert.deepEqual(report.changed.labels, [...report.template.labels, 'news', 'more']); assert.deepEqual(report.changed.log, ['korean', 'undefined', 'undefined', 'news', 'credits', 'help', 'repo', 'notice']);
assert.equal(report.changed.creditsDialog, false); assert.equal(report.changed.popup, true); assert.deepEqual(report.changed.consoleErrors, []);
assert.deepEqual(report.missing.labels, report.template.labels); assert.equal(report.missing.dialog, true); assert.equal(report.missing.consoleErrors.length, 1); assert.match(report.missing.consoleErrors[0], /404/u);
// 모든 구성의 페이지 오류가 비어 있는지 확인한다.
for (const [name, value] of Object.entries(report)) assert.deepEqual(value.errors, [], name);
console.log(JSON.stringify({ ok: true, output, labels: report.template.labels }));
