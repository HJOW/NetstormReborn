// 자연 승리로 만든 격리 진행 파일을 다시 읽고, 1-2의 실제 브리핑까지 확인한다.
// 사용: node elecpj/tools/smoke-ally-unlock.mjs <승리 검사의 UserData> <새 결과 폴더>.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

// 과거의 자연 승리 파일과 이번의 새 증거를 따로 지정한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
// webpj의 Playwright에서 Electron 실행기를, elecpj에서 옵션 파일 저장소를 불러온다.
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2] || !process.argv[3]) throw new Error('勝利検査のUserDataと新しい結果フォルダが必要です。');
// 승리 검사에 썼던 UserData 폴더와 새 결과 폴더 경로다.
const user = path.resolve(process.argv[2]), output = path.resolve(process.argv[3]);
if (!fs.existsSync(path.join(user, 'Saves', 'options.cfg')) || fs.existsSync(output)) throw new Error('既存の勝利設定または新しい結果フォルダが必要です。');
// 기존 설정을 읽는 저장소와 오류·외부 접속 보고서를 준비한다.
fs.mkdirSync(output, { recursive: true }); const store = new OptionsFileStore(user), report = { errors: [], external: [] }; let application;

// 현재의 실제 메뉴 항목을 포인터로 누른다.
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('ボタン 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

try {
    report.before = store.getItem('netstorm.progress');
    // 저장된 진행 JSON에서 1-1 완료 키의 값을 대소문자 무시로 찾는다.
    const completed = text => Object.entries(JSON.parse(text ?? '{}').values ?? {}).find(([key]) => key.toLowerCase() === 'donethewarbegins')?.[1];
    assert.equal(String(completed(report.before)), '1');
    application = process.env.NETSTORM_TEST_PACKAGE ? await launchPackagedTest(process.env.NETSTORM_TEST_PACKAGE, user) : await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 긴 게임 진행을 견디도록 제한 시간을 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await clickLabel(page, 'Campaign'); await clickLabel(page, 'Struggle For Freedom');
    // 캠페인 메뉴에서 Master of Whirligigs 미션을 시작하는 항목의 라벨을 찾는다.
    const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.menu?.items?.find(item => item.command?.name === 'MissionBegin' && item.command.argument.toLowerCase() === 'masterofwhirligigs')?.label);
    assert.ok(label); await clickLabel(page, label);
    // 1-2는 진입과 첫 안내만 확인하며 시작 버튼은 누르지 않는다.
    await page.waitForFunction(() => { const app = window.netstorm; return app._clientGuide?.current()?.script.name.toLowerCase() === 'masterofwhirligigs' && Boolean(app._campaignWorld?.session().localConnectionReady()) && app._campaignDisplayActive() && Boolean(app._mainMenu.dialog); });
    report.briefing = await page.evaluate(() => ({ mission: window.netstorm._clientGuide.current().script.name, buttons: window.netstorm._mainMenu.dialog.buttons.map(button => button.label) }));
    await page.screenshot({ path: path.join(output, 'mission-1-2-briefing.png') });
    report.after = store.getItem('netstorm.progress'); assert.equal(report.after, report.before); assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ output, briefing: report.briefing, failure: report.failure }, null, 2)); }
