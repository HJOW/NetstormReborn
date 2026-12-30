// 격리 사용자 자료의 실제 Electron에서 확대 설정 IPC와 native 파일 왕복을 검사한다.
// 사용: node elecpj/tools/smoke-upscale-ipc.mjs <새 결과 폴더>. 실제 창 실행 전 AGENTS.md 확인/예외를 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 새 결과 폴더와 격리된 native 사용자 설정 파일만 사용한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'upscale-ipc-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 확대 설정 검사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 오류, 콘솔 오류, 외부 접속, 판정 결과를 모으는 보고서와 앱 참조다.
const report = { output, errors: [], consoleErrors: [], external: [], result: null }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    // 제품 정책이 아직 잠긴 단계의 실제 preload·메인 IPC 거절을 별도로 확인한다.
    if (process.env.NETSTORM_EXPECT_UPSCALE_LOCKED === '1') {
        report.locked = await page.evaluate(() => { const display = window.netstormHost.display, before = display.read(); let denied = false; try { display.applyUpscale(1920, 1080); } catch { denied = true; } return { denied, before, after: display.read(), upscale: display.readUpscale() }; });
        assert.equal(report.locked.denied, true); assert.deepEqual(report.locked.after, report.locked.before); assert.equal(report.locked.upscale, false);
    }
    report.result = await page.evaluate(() => { const display = window.netstormHost.display, initial = display.readUpscale(), written = display.writeUpscale(true), reread = display.readUpscale(); return { initial, written, reread }; });
    assert.deepEqual(report.result, { initial: false, written: true, reread: true }); assert.equal(new OptionsFileStore(user).getUpscale(), true);
    // 같은 격리 파일로 새 앱을 열어 표시 장치가 저장 선택을 복원하는지 확인한다.
    await application.close(); application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 다시 띄운 앱의 게임 창이며 대기 시간을 90초로 늘린다.
    const reopened = await application.firstWindow(); reopened.setDefaultTimeout(90000);
    reopened.on('pageerror', error => report.errors.push(error.stack ?? error.message)); reopened.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); }); reopened.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(reopened); await reopened.waitForFunction(() => ['supported', 'failed', 'unsupported'].includes(window.netstorm?._presenter?.output?.state));
    report.reopened = await reopened.evaluate(() => { const output = window.netstorm._presenter.output, selected = output.selected, state = output.state, changed = output.setSelected(false), persisted = window.netstormHost.display.readUpscale(); return { selected, state, changed, persisted }; });
    assert.deepEqual(report.reopened, { selected: true, state: 'supported', changed: true, persisted: false }); assert.equal(new OptionsFileStore(user).getUpscale(), false);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
