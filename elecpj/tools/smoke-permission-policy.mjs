// 실제 Electron 최상위와 격리 프레임에서 표시 권한 및 거부 경계를 확인한다.
// 사용: node elecpj/tools/smoke-permission-policy.mjs <새 결과 폴더>
/* global window, document */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// elecpj 최상위 폴더와 webpj 기준 require 함수다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
// Playwright의 Electron 실행기, Electron 실행 파일, 옵션 저장소를 불러온다.
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron'), { OptionsFileStore } = createRequire(path.join(root, 'package.json'))('./main/options-file-store.js');
// 권한 검사 결과 폴더와 격리 사용자 자료 폴더의 경로이다.
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'permission-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 권한 검사 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 페이지 오류와 외부 요청을 모으는 보고서와 앱 핸들이다.
const report = { output, errors: [], external: [], ok: false }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 실행한 앱의 첫 게임 창이며 대기 시간을 30초로 정한다.
    const page = await application.firstWindow(); page.setDefaultTimeout(30000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    // 제품과 같은 정책 함수를 감싼 실제 Electron 콜백에서 인자와 판정만 기록한다.
    await application.evaluate(({ BrowserWindow, session }, modulePath) => {
        const { makePermissionPolicy } = process.getBuiltinModule('module').createRequire(modulePath)(modulePath), policy = makePermissionPolicy(() => BrowserWindow.getAllWindows()[0]); globalThis.__permissionTrace = [];
        session.defaultSession.setPermissionRequestHandler((contents, permission, callback, details) => policy.request(contents, permission, result => { globalThis.__permissionTrace.push({ kind: 'request', permission, details, result }); callback(result); }, details));
        session.defaultSession.setPermissionCheckHandler((contents, permission, origin, details) => { const result = policy.check(contents, permission, origin, details); globalThis.__permissionTrace.push({ kind: 'check', permission, origin, details, result }); return result; });
    }, path.join(root, 'main', 'permission-policy.js'));
    await page.evaluate(() => {
        const button = document.createElement('button'); button.id = 'permission-test'; button.textContent = 'permission'; button.style.cssText = 'position:fixed;left:10px;top:10px;z-index:2147483647'; document.body.append(button);
        button.addEventListener('click', () => { void button.requestFullscreen().catch(error => { window.__permissionError = error.message; }); });
    });
    await page.locator('#permission-test').click(); await page.waitForFunction(() => Boolean(document.fullscreenElement));
    report.fullscreen = await page.evaluate(async () => { const value = Boolean(document.fullscreenElement); await document.exitFullscreen(); return value; });
    await page.evaluate(() => { const button = document.querySelector('#permission-test'); button.replaceWith(button.cloneNode(true)); document.querySelector('#permission-test').addEventListener('click', () => document.body.requestPointerLock()); });
    await page.locator('#permission-test').click(); await page.waitForFunction(() => Boolean(document.pointerLockElement));
    report.pointerLock = await page.evaluate(() => { const value = Boolean(document.pointerLockElement); document.exitPointerLock(); return value; });
    report.permissionQuery = await page.evaluate(async () => ({ clipboardRead: (await navigator.permissions.query({ name: 'clipboard-read' })).state, clipboardWrite: (await navigator.permissions.query({ name: 'clipboard-write' })).state, geolocation: (await navigator.permissions.query({ name: 'geolocation' })).state }));
    assert.equal(report.permissionQuery.clipboardRead, 'granted'); assert.equal(report.permissionQuery.clipboardWrite, 'granted'); assert.equal(report.permissionQuery.geolocation, 'denied');
    await page.evaluate(() => { const frame = document.createElement('iframe'); frame.id = 'permission-child'; frame.style.cssText = 'position:fixed;left:200px;top:50px;z-index:2147483647'; frame.sandbox = 'allow-scripts allow-pointer-lock'; frame.allow = 'fullscreen'; frame.allowFullscreen = true; frame.srcdoc = '<button id="child">test</button><script>document.querySelector("button").onclick=()=>document.body.requestPointerLock().catch(()=>{})</script>'; document.body.append(frame); });
    // 격리 프레임 안의 대상 요소를 눌러 포인터 잠금이 일어나는지 시험한다.
    const child = page.frameLocator('#permission-child').locator('#child'); await child.click(); await page.waitForTimeout(500);
    report.childLocked = await page.frameLocator('#permission-child').locator('body').evaluate(() => Boolean(document.pointerLockElement)); assert.equal(report.childLocked, false);
    report.trace = await application.evaluate(() => globalThis.__permissionTrace);
    assert.ok(report.trace.some(row => row.permission === 'fullscreen' && row.result === true));
    assert.ok(report.trace.some(row => row.permission === 'pointerLock' && row.result === true));
    assert.ok(report.trace.some(row => row.permission === 'pointerLock' && row.details?.isMainFrame === false && row.result === false));
    assert.deepEqual(report.errors, []); assert.deepEqual(report.external, []); report.ok = true;
} catch (error) { report.error = error.stack ?? String(error); if (application) report.trace = await application.evaluate(() => globalThis.__permissionTrace ?? []).catch(() => []); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
