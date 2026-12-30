// 패키지 설치 경로와 격리된 사용자 저장소를 실제로 이동해 Edit 목록과 재시작을 확인한다.
// 사용: node elecpj/tools/smoke-editor-relocation.mjs <새 결과 폴더> <검사 전용 패키지 폴더>
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 개발 의존성은 웹 프로젝트에서 사용하고 모든 결과는 새 전용 폴더에 보관한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const require = createRequire(path.join(root, 'webpj/package.json'));
const { _electron: electron } = require('playwright');
const output = path.resolve(process.argv[2] ?? '');
const input = path.resolve(process.argv[3] ?? '');
if (!process.argv[2] || !process.argv[3] || fs.existsSync(output)) throw new Error('새 결과 폴더와 검사 전용 패키지를 지정해야 합니다.');
if (!fs.existsSync(path.join(input, 'Netstorm.exe'))) throw new Error('검사 전용 패키지에 Netstorm.exe가 없습니다.');
fs.mkdirSync(output, { recursive: true });
// 패키지를 이동하기 전후의 설치 폴더 경로다.
const firstInstall = path.join(output, 'install-before'), movedInstall = path.join(output, 'install-after');
// 이동 전후의 사용자 저장 폴더 경로다.
const firstUser = path.join(output, 'user-before'), movedUser = path.join(output, 'user-after');
// 원본 패키지를 건드리지 않고 이동할 사본만 생성한다.
fs.cpSync(input, firstInstall, { recursive: true, errorOnExist: true, force: false });
// 실행 결과와 오류를 모으는 보고서와, 현재 띄운 앱·화면 변수다.
const report = { runs: [], errors: [] }; let application, page;

// 실제 독립 앱을 시작하고 시작 관문과 메인 메뉴를 통과한다.
async function launch(install, user) {
    application = await electron.launch({ executablePath: path.join(install, 'Netstorm.exe'), env: { ...process.env, NETSTORM_USER_DATA: user, NETSTORM_ROOT_PRESENCE_DATA: path.join(output, 'root-presence') }, timeout: 120000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0 } })));
    await page.goto('netstorm-app://game/index.html?title=1&mute&aspect=4:3&lang=english');
    await enterMainMenu(page, { timeout: 120000 });
}
// 표시 중인 메뉴의 실제 명령 위치를 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction((value) => Boolean(window.netstorm?._mainMenu.controlPoint(value)), label);
    const point = await page.evaluate((value) => { const app = window.netstorm, p = app._mainMenu.controlPoint(value), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 50 });
}
// Edit 메뉴에 진입하고 실제 표시 목록을 읽는다.
async function edit(label) {
    await clickLabel(await page.evaluate(() => window.netstorm._mainMenu.buttons.find((button) => button.command.type === 'edit').label));
    await page.waitForFunction(() => { const app = window.netstorm; return !app._menuLoadingWindow && app._mainMenu.dialog?.menu?.items.some((item) => item.command?.name?.toLowerCase() === 'readfort'); });
    const rows = await page.evaluate(() => { const app = window.netstorm; return window.netstormHost.editorCatalog.list({ refresh: false, includeMissions: Number(app._gameData.get('mayEditMissions') ?? 0) !== 0, userName: String(app._gameData.get('handle') ?? ''), corruptFormat: app._resources.translate('%s (~rCORRUPT~.)') }).rows; });
    report.runs.push({ label, count: rows.length }); return rows;
}
// 종료 후 lease가 반납되어야 다음 프로세스가 같은 장부를 열 수 있다.
async function close(user) {
    await application.close(); application = null;
    assert.equal(fs.existsSync(path.join(user, 'Editor/electron-catalog.lock')), false);
}
try {
    // 이동 전 위치에서 Edit 목록을 얻고 앱을 닫아 비교 기준을 남긴다.
    await launch(firstInstall, firstUser); const before = await edit('before'); assert.ok(before.length > 1); await close(firstUser);
    // 실제 사용자 작업 파일을 수정·삭제하고 장부를 보존한 채 설치와 저장소 전체를 이동한다.
    const ledgerPath = path.join(firstUser, 'Editor/electron-catalog-v1.json'), ledger = JSON.parse(fs.readFileSync(ledgerPath, 'utf8'));
    const entries = ledger.entries.filter(([name, stage]) => stage === 2 && name.endsWith('.fort') && fs.existsSync(path.join(firstUser, 'CustomMaps', name)));
    assert.ok(entries.length >= 2); const [modified, deleted] = entries;
    const changed = path.join(firstUser, 'CustomMaps', modified[0]), removed = path.join(firstUser, 'CustomMaps', deleted[0]);
    const contents = fs.readFileSync(changed); fs.appendFileSync(changed, Buffer.from('relocation-check')); fs.unlinkSync(removed);
    fs.renameSync(firstInstall, movedInstall); fs.renameSync(firstUser, movedUser);
    // 이동한 설치·저장소로 다시 실행해 삭제한 맵만 목록에서 빠졌는지 확인한다.
    await launch(movedInstall, movedUser); const after = await edit('moved-first'); assert.equal(after.length, before.length - 1);
    assert.deepEqual(fs.readFileSync(path.join(movedUser, 'CustomMaps', modified[0])), Buffer.concat([contents, Buffer.from('relocation-check')]));
    assert.equal(fs.existsSync(path.join(movedUser, 'CustomMaps', deleted[0])), false);
    // 이동 뒤 갱신된 카탈로그 장부를 읽어 경로는 바뀌고 항목은 그대로인지 확인한다.
    const updated = JSON.parse(fs.readFileSync(path.join(movedUser, 'Editor/electron-catalog-v1.json'), 'utf8'));
    assert.notEqual(updated.source, ledger.source); assert.notEqual(updated.work, ledger.work); assert.deepEqual(updated.entries, ledger.entries);
    await clickLabel('Cancel'); assert.deepEqual(await edit('moved-reentry'), after); await close(movedUser);
    await launch(movedInstall, movedUser); assert.deepEqual(await edit('moved-restart'), after); await close(movedUser);
    assert.deepEqual(report.errors, []); report.passed = true;
} catch (error) { report.error = error.stack ?? String(error); process.exitCode = 1; }
finally {
    if (application) await application.close().catch(() => {});
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
    console.info(JSON.stringify(report));
}
