// 실제 Electron 창의 제한 preload/main 삭제 API를 별도 UserData의 시험 파일로 검사한다. 실행 전 AGENTS.md의 창 실행 규칙을 적용한다.
// 사용: node elecpj/tools/smoke-saved-state-delete.mjs [결과 폴더]. 원래 사용자 파일/원본 게임에는 접근하지 않는다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 개발 설치의 실제 Electron/Playwright와 이번 시험 전용 경로다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright'), executablePath = createRequire(path.join(root, 'package.json'))('electron');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'saved-state-delete-' + Date.now())), user = path.join(output, 'UserData'), file = path.join(user, 'Saves', '!state.dat'), neighbor = path.join(user, 'Saves', 'delete-neighbor.dat');
const report = { errors: [], consoleErrors: [], requests: [], results: [], output }; // 장치 반환과 외부 요청/오류만 기록한다.
let application, page; // 정상/실패 경로에서 같은 실제 창을 한 번 닫는다.
fs.mkdirSync(path.dirname(file), { recursive: true }); if (fs.existsSync(file) || fs.existsSync(neighbor)) throw new Error('기존 시험 파일을 덮어쓰지 않습니다');
fs.writeFileSync(file, '삭제 시험'); fs.writeFileSync(neighbor, '주변 파일 보존');

try {
    application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(60000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    page.on('request', (request) => report.requests.push(request.url()));
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    // preload가 노출한 저장 상태 API의 경로, 동결 여부, Node 객체 노출 여부를 읽는다.
    const api = await page.evaluate(() => ({ path: window.netstormHost.savedState.path(), frozen: Object.isFrozen(window.netstormHost.savedState), process: typeof window.process, require: typeof window.require }));
    assert.equal(api.path, file); assert.equal(api.frozen, true); assert.equal(api.process, 'undefined'); assert.equal(api.require, 'undefined'); report.api = api;
    report.results.push(await page.evaluate(() => window.netstormHost.savedState.remove())); assert.equal(report.results.at(-1), 0); assert.equal(fs.existsSync(file), false);
    report.results.push(await page.evaluate(() => window.netstormHost.savedState.remove())); assert.equal(report.results.at(-1), -1);
    fs.writeFileSync(file, 'readonly 보존'); fs.chmodSync(file, 0o444);
    report.results.push(await page.evaluate(() => window.netstormHost.savedState.remove())); assert.equal(report.results.at(-1), -1); assert.equal(fs.readFileSync(file, 'utf8'), 'readonly 보존');
    fs.chmodSync(file, 0o600); report.results.push(await page.evaluate(() => window.netstormHost.savedState.remove())); assert.equal(report.results.at(-1), 0);
    // 실제 메뉴의 대화 명령 진입점은 다음 자연 입력 프레임까지 삭제를 지연한다. 새 World/상태 요청을 만들지 않는다.
    await page.locator('canvas').click(); await page.waitForFunction(() => window.netstorm?.state === 'mainMenu');
    fs.writeFileSync(file, '제품 명령 삭제');
    // 상태 파일 삭제 명령을 게임의 명령 큐에 넣고 넣기 직전의 상태를 받는다.
    const queued = await page.evaluate(() => {
        const app = window.netstorm, state = app._clientLocal.state(), before = Object.fromEntries(Object.entries(state).map(([key, value]) => [key, Array.from(value)]));
        app._runDialogCommand({ name: 'DelStateFile', argument: '0' }); return { before, code: app._clientInputQueue.peek()?.code, exists: window.netstormHost.savedState.exists() };
    });
    assert.equal(queued.code, 0x020000ac); assert.equal(queued.exists, 1);
    await page.waitForFunction(() => window.netstormHost.savedState.exists() === 0);
    // 삭제 처리 뒤의 로컬 상태와 월드, 안내 창 존재 여부를 읽는다.
    const after = await page.evaluate(() => { const app = window.netstorm; return { state: Object.fromEntries(Object.entries(app._clientLocal.state()).map(([key, value]) => [key, Array.from(value)])), world: Boolean(app._campaignWorld), guide: Boolean(app._clientGuide.current()) }; });
    assert.deepEqual(after.state, queued.before); assert.equal(after.world, false); assert.equal(after.guide, false); report.product = { queuedCode: queued.code, existedWhenQueued: queued.exists, world: after.world, guide: after.guide, phase: after.state.phase[0], next: after.state.next[0] };
    assert.equal(fs.readFileSync(neighbor, 'utf8'), '주변 파일 보존'); assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.requests.filter((url) => /^https?:/iu.test(url)), []);
    await page.screenshot({ path: path.join(output, 'MainMenu.png') }); console.log(JSON.stringify({ results: report.results, product: report.product }));
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1; console.error(report.failure);
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    if (fs.existsSync(file)) fs.chmodSync(file, 0o600); if (application) await application.close().catch(() => {});
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
}
