// 실제 Electron 창에서 GPU 한도에 든 크기의 승인·변경·문서 교체 후 폐기를 확인한다.
// 사용: node elecpj/tools/smoke-upscale-capabilities.mjs <새 결과 폴더>. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 실제 설정 파일과 결과를 이 검사만 사용하는 새 사용자 폴더에 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'upscale-capabilities-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 고해상도 승인 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 오류, 외부 접속, 결과를 모으는 보고서와 앱 참조다.
const report = { output, errors: [], consoleErrors: [], external: [], result: {} }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    report.result.changed = await page.evaluate(() => { const display = window.netstormHost.display, device = window.netstorm._presenter.output, supported = device.supportsOutput(1920, 1080); if (!supported) throw new Error('검사 대상 해상도 미지원'); display.setUpscaleModes([{ width: 1920, height: 1080 }]); const chosen = display.applyUpscale(1920, 1080), enabled = display.readUpscale(); display.apply(1024, 768); display.writeUpscale(false); return { supported, chosen, enabled, restored: display.read() }; });
    assert.deepEqual(report.result.changed, { supported: true, chosen: { width: 1920, height: 1080 }, enabled: true, restored: { width: 1024, height: 768 } });
    await page.reload(); await enterMainMenu(page);
    report.result.afterReload = await page.evaluate(() => { const display = window.netstormHost.display; let denied = false; try { display.applyUpscale(1920, 1080); } catch { denied = true; } return { denied, current: display.read(), enabled: display.readUpscale() }; });
    assert.deepEqual(report.result.afterReload, { denied: true, current: { width: 1024, height: 768 }, enabled: false });
    assert.deepEqual(new OptionsFileStore(user).getDisplay(), { width: 1024, height: 768 }); assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
