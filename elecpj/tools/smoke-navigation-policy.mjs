// 실제 게임 창의 외부 탐색·새 창 차단과 허용 링크 전달을 관찰한다.
// 사용: node elecpj/tools/smoke-navigation-policy.mjs <새 결과 폴더>
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'navigation-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 탐색 검사 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
const report = { output, errors: [], opened: [], ok: false }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    const page = await application.firstWindow(); page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); await enterMainMenu(page);
    // 실제 외부 프로그램은 띄우지 않고 shell에 전달된 주소만 기록한다.
    await application.evaluate(({ shell }) => { globalThis.__externalOpens = []; shell.openExternal = async url => { globalThis.__externalOpens.push(url); }; });
    const initial = page.url();
    await page.evaluate(() => { window.open('https://example.invalid/netstorm-popup', '_blank'); });
    await page.waitForTimeout(500); assert.equal(application.windows().length, 1); assert.equal(page.url(), initial);
    await page.evaluate(() => { window.location.href = 'https://example.invalid/netstorm-navigation'; });
    await page.waitForTimeout(500); assert.equal(application.windows().length, 1); assert.equal(page.url(), initial);
    await page.evaluate(() => { window.open('file:///C:/netstorm-forbidden.txt', '_blank'); });
    await page.waitForTimeout(500); assert.equal(application.windows().length, 1); assert.equal(page.url(), initial);
    await page.evaluate(() => { window.open('http://example.invalid/netstorm-link', '_blank'); });
    await page.waitForTimeout(300); assert.equal(application.windows().length, 1); assert.equal(page.url(), initial);
    await page.evaluate(() => { window.open('mailto:netstorm@example.invalid', '_blank'); });
    await page.waitForTimeout(300); assert.equal(application.windows().length, 1); assert.equal(page.url(), initial);
    report.opened = await application.evaluate(() => globalThis.__externalOpens);
    assert.deepEqual(report.opened, ['https://example.invalid/netstorm-popup', 'https://example.invalid/netstorm-navigation', 'http://example.invalid/netstorm-link', 'mailto:netstorm@example.invalid']);
    assert.deepEqual(report.errors, []); report.ok = true;
} catch (error) { report.error = error.stack ?? String(error); if (application) report.opened = await application.evaluate(() => globalThis.__externalOpens ?? []).catch(() => []); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
