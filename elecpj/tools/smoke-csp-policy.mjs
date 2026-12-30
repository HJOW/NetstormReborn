// 실제 Electron 문서에서 허용되지 않은 로컬 HTTP 연결의 CSP 차단을 확인한다.
// 사용: node elecpj/tools/smoke-csp-policy.mjs <새 결과 폴더>
/* global window */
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
// 결과 폴더와 격리된 사용자 데이터 폴더 경로다.
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'csp-' + Date.now())), user = path.join(output, 'UserData');
if (fs.existsSync(output)) throw new Error('새 CSP 검사 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
// 오류와 차단 결과를 담는 보고서와 앱 참조다.
const report = { output, errors: [], ok: false }; let application;
try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    // 첫 창에서 오류를 수집하며 메인 메뉴까지 진입한다.
    const page = await application.firstWindow(); page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); await enterMainMenu(page);
    report.block = await page.evaluate(async () => {
        const violation = new Promise(resolve => { const timer = setTimeout(() => resolve(null), 5000); window.addEventListener('securitypolicyviolation', event => { clearTimeout(timer); resolve({ directive: event.effectiveDirective, blocked: event.blockedURI }); }, { once: true }); });
        let rejected = false; try { await fetch('http://127.0.0.1:9/netstorm-csp-test'); } catch { rejected = true; }
        return { rejected, violation: await violation };
    });
    assert.equal(report.block.rejected, true); assert.equal(report.block.violation?.directive, 'connect-src'); assert.equal(report.block.violation?.blocked, 'http://127.0.0.1:9/netstorm-csp-test'); assert.deepEqual(report.errors, []); report.ok = true;
} catch (error) { report.error = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
