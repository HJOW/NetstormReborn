// 自然勝利で作られた隔離進行ファイルを再読込し、1-2の実際のブリーフィングまで確認する。
// 使用: node elecpj/tools/smoke-ally-unlock.mjs <勝利検査のUserData> <新しい結果フォルダ>。
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { launchPackagedTest } from './packaged-test-session.mjs';

// 過去の自然勝利ファイルと今回の新しい証拠を別々に指定する。
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('./main/options-file-store.js');
if (!process.argv[2] || !process.argv[3]) throw new Error('勝利検査のUserDataと新しい結果フォルダが必要です。');
const user = path.resolve(process.argv[2]), output = path.resolve(process.argv[3]);
if (!fs.existsSync(path.join(user, 'Saves', 'options.cfg')) || fs.existsSync(output)) throw new Error('既存の勝利設定または新しい結果フォルダが必要です。');
fs.mkdirSync(output, { recursive: true }); const store = new OptionsFileStore(user), report = { errors: [], external: [] }; let application;

// 現在の実際のメニュー項目をポインタで押す。
async function clickLabel(page, label) {
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!p) throw new Error('ボタン 없음: ' + text); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

try {
    report.before = store.getItem('netstorm.progress');
    const completed = text => Object.entries(JSON.parse(text ?? '{}').values ?? {}).find(([key]) => key.toLowerCase() === 'donethewarbegins')?.[1];
    assert.equal(String(completed(report.before)), '1');
    application = process.env.NETSTORM_TEST_PACKAGE ? await launchPackagedTest(process.env.NETSTORM_TEST_PACKAGE, user) : await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    const page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page); await clickLabel(page, 'Campaign'); await clickLabel(page, 'Struggle For Freedom');
    const label = await page.evaluate(() => window.netstorm._mainMenu.dialog?.menu?.items?.find(item => item.command?.name === 'MissionBegin' && item.command.argument.toLowerCase() === 'masterofwhirligigs')?.label);
    assert.ok(label); await clickLabel(page, label);
    // 1-2는 진입과 첫 안내만 확인하며 시작 버튼은 누르지 않는다.
    await page.waitForFunction(() => { const app = window.netstorm; return app._clientGuide?.current()?.script.name.toLowerCase() === 'masterofwhirligigs' && Boolean(app._campaignWorld?.session().localConnectionReady()) && app._campaignDisplayActive() && Boolean(app._mainMenu.dialog); });
    report.briefing = await page.evaluate(() => ({ mission: window.netstorm._clientGuide.current().script.name, buttons: window.netstorm._mainMenu.dialog.buttons.map(button => button.label) }));
    await page.screenshot({ path: path.join(output, 'mission-1-2-briefing.png') });
    report.after = store.getItem('netstorm.progress'); assert.equal(report.after, report.before); assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ output, briefing: report.briefing, failure: report.failure }, null, 2)); }
