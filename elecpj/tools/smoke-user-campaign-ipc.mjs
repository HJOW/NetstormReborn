// 실제 Electron preload에서 사용자 캠페인 고정 언어 IPC와 임의 경로 거부를 확인한다.
// 사용: node elecpj/tools/smoke-user-campaign-ipc.mjs <새 결과 폴더>.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 생성한 Electron과 사용자 폴더만 소유한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json'));
const { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'campaign-ipc-' + Date.now()));
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
// 오류와 외부 요청, IPC 검사 결과를 담는 보고서와 앱 핸들이다.
const report = { errors: [], consoleErrors: [], external: [], result: null }; let application;
try {
    application = await electron.launch({ executablePath: require('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') }, timeout: 60000 });
    // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
    const page = await application.firstWindow(); page.setDefaultTimeout(90000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    report.result = await page.evaluate(() => {
        const api = window.netstormHost.editorCatalog, records = api.userCampaigns('english');
        let rejected = false; try { api.userCampaigns('../english'); } catch { rejected = true; }
        return { count: records.length, paths: records.map(record => record.path), allBytes: records.every(record => record.bytes instanceof Uint8Array && record.bytes.length > 0), rejected, process: typeof window.process, require: typeof window.require };
    });
    assert.ok(report.result.count > 0); assert.ok(report.result.paths.every(name => /^d\/guide[^/]*\.english$/iu.test(name)));
    assert.equal(report.result.allBytes, true); assert.equal(report.result.rejected, true); assert.equal(report.result.process, 'undefined'); assert.equal(report.result.require, 'undefined');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2));
}
