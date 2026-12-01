// 실제 Electron의 처리된/프레임/전역 오류, renderer 충돌, main 예외/Promise 종료 로그를 확인한다.
// 사용: npm --prefix elecpj run build 후 node elecpj/tools/smoke-logging.mjs. AGENTS 창 실행 규칙을 먼저 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { setTimeout as pause } from 'node:timers/promises';

// 실제 사용자 자료와 분리한 각 사례의 루트와 실제 앱/파일 저장소다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(import.meta.url);
const { _electron: electron } = createRequire(path.join(root, '..', 'webpj', 'package.json'))('playwright');
const { OptionsFileStore } = require('../main/options-file-store.js');
const executablePath = require('electron');
const output = fs.mkdtempSync(path.join(root, 'out', 'logging-'));
const report = { output, cases: [], ok: false };
let application, page;

// 정해진 이름의 로그만 읽고 파일명/UTF-8 BOM을 검사한다. 실제 사용자 logs는 열지 않는다.
function logs(dataRoot) {
    const directory = path.join(dataRoot, 'logs');
    if (!fs.existsSync(directory)) return { files: [], text: '' };
    const files = fs.readdirSync(directory).filter((name) => name.endsWith('.log'));
    const contents = files.map((name) => { assert.match(name, /^\d{14}\.log$/u); const text = fs.readFileSync(path.join(directory, name), 'utf8'); assert.equal(text.charCodeAt(0), 0xfeff); return text; });
    return { files, text: contents.join('\n') };
}

// 비동기 renderer 전송이 디스크에 반영될 때까지만 기다린다. 각 대기는100ms이며 전체 상한은40초다.
async function waitLog(dataRoot, needles) {
    const deadline = Date.now() + 40000;
    while (Date.now() < deadline) { const result = logs(dataRoot); if (needles.every((needle) => result.text.includes(needle))) return result; await pause(100); }
    throw new Error('필요한 로그가 없습니다: ' + needles.join(', '));
}

// 같은 제품으로 네 가지 독립 오류 사례를 실행한다. 저장 내용은 이 도구의 새 루트만 바꾼다.
async function launch(name) {
    const dataRoot = path.join(output, name, 'UserData');
    new OptionsFileStore(dataRoot).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, language: 1 } }));
    const result = { name, dataRoot, pageErrors: [] }; report.cases.push(result);
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => result.pageErrors.push(String(error)));
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    return result;
}

try {
    const recoverable = await launch('recoverable');
    await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    const before = await page.evaluate(() => {
        const app = window.netstorm, clock = app._gameClock, original = clock.captureFrame;
        console.error('EL4_HANDLED_PROBE', { phase: 'handled-probe' }, new Error('EL4_DETAIL', { cause: new Error('EL4_ROOT_CAUSE') }));
        // 실제 _onFrame 안의 시계 캡처 한 번만 실패시켜 기존 프레임 복귀 경로를 탄다.
        clock.captureFrame = function () { clock.captureFrame = original; throw new Error('EL4_FRAME_PROBE', { cause: new Error('EL4_FRAME_CAUSE') }); };
        window.setTimeout(() => { throw new Error('EL4_RENDERER_PROBE'); }, 0);
        return clock.time().number;
    });
    await page.waitForFunction((frame) => window.netstorm._gameClock.time().number > frame + 2, before);
    const recovered = await waitLog(recoverable.dataRoot, ['EL4_HANDLED_PROBE', 'EL4_ROOT_CAUSE', 'EL4_FRAME_PROBE', 'EL4_FRAME_CAUSE', 'EL4_RENDERER_PROBE', 'renderer.uncaught', '"phase":"frame"', 'productVersion', 'startup']);
    assert.ok(recovered.text.includes('stack')); assert.ok(recovered.text.includes('mainMenu'));
    assert.ok(recoverable.pageErrors.some((error) => error.includes('EL4_RENDERER_PROBE')));
    recoverable.files = recovered.files; recoverable.continued = true;
    await application.close(); application = null; recoverable.ok = true;

    const renderer = await launch('renderer-gone'), rendererProcess = application.process();
    const rendererClosed = application.waitForEvent('close', { timeout: 30000 });
    await application.evaluate(({ BrowserWindow }) => { BrowserWindow.getAllWindows()[0].webContents.forcefullyCrashRenderer(); });
    await rendererClosed; application = null;
    const rendererLog = await waitLog(renderer.dataRoot, ['renderer.gone', 'FATAL', 'reason', 'exitCode']);
    renderer.files = rendererLog.files; renderer.exitCode = rendererProcess.exitCode; assert.equal(renderer.exitCode, 1); renderer.ok = true;

    // 실제 main 예외와 Promise 거부는 각각 새 프로세스에서 기록 후1로 종료해야 한다.
    for (const name of ['main-uncaught', 'main-rejection']) {
        const result = await launch(name), child = application.process(), closed = application.waitForEvent('close', { timeout: 30000 });
        await application.evaluate((electronModule, kind) => {
            setTimeout(() => { if (kind === 'main-uncaught') throw new Error('EL4_MAIN_PROBE', { cause: new Error('EL4_MAIN_CAUSE') }); else Promise.reject(new Error('EL4_REJECTION_PROBE')); }, 300);
            return true;
        }, name);
        await closed; application = null;
        const logged = await waitLog(result.dataRoot, name === 'main-uncaught' ? ['main.uncaught', 'EL4_MAIN_PROBE', 'EL4_MAIN_CAUSE', 'FATAL', 'stack'] : ['main.unhandled-rejection', 'EL4_REJECTION_PROBE', 'FATAL', 'stack']);
        result.files = logged.files; result.exitCode = child.exitCode; assert.equal(result.exitCode, 1); result.ok = true;
    }
    report.ok = true;
} catch (error) { report.failure = error.stack || String(error); process.exitCode = 1; }
finally { if (application) await application.close().catch(() => {}); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n'); console.log(JSON.stringify(report)); }
