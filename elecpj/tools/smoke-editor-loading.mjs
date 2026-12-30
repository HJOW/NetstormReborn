// 실제 Edit 클릭의 첫 로딩·재진입·재시작과 변경 전 파일/장부/목록을 대조한다. AGENTS의 창 실행 확인/예외 규칙을 적용한다.
// 사용: node elecpj/tools/smoke-editor-loading.mjs <새 결과 폴더> <변경 전 resources/app>. NETSTORM_IMPORT_PACKAGE·NETSTORM_IMPORT_LANGUAGE·NETSTORM_IMPORT_ERROR로 검사 대상을 고른다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
// 실제 설치의 Playwright/Electron과 명시한 이전 제품의 파일 장치를 읽는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), repository = path.dirname(root), require = createRequire(path.join(repository, 'webpj/package.json'));
const { _electron: electron } = require('playwright'), frozen = path.resolve(process.argv[3] ?? '');
const { EditorCatalogDevice } = require(path.join(frozen, 'main/editor-catalog-ipc.js'));
const output = path.resolve(process.argv[2] ?? path.join(root, 'out/editor-loading-' + Date.now())), dataRoot = path.join(output, 'UserData');
const packaged = process.env.NETSTORM_IMPORT_PACKAGE ? path.resolve(process.env.NETSTORM_IMPORT_PACKAGE) : null, language = process.env.NETSTORM_IMPORT_LANGUAGE ?? 'english', injectError = process.env.NETSTORM_IMPORT_ERROR === '1';
const sourceRoot = packaged ? path.join(packaged, 'resources/editor-maps') : path.join(repository, 'originals');
const executablePath = packaged ? path.join(packaged, 'Netstorm.exe') : createRequire(path.join(root, 'package.json'))('electron');
const report = { output, language, packaged, injectError, errors: [], consoleErrors: [], warnings: [], runs: [] };
if (fs.existsSync(output)) throw new Error('실제 창 검사는 새로운 결과 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
let application, page; // 정상/실패 모두 같은 실제 앱을 반납한다.

// 파일명·크기·전체 바이트 해시를 비교한다. 링크/장치 파일을 따라가지 않는다.
function snapshot(directory) {
    const rows = [];
    // 제품의 OS 열거는 바꾸지 않고 진단 사본만 정렬한다.
    function visit(current) {
        if (!fs.existsSync(current)) return;
        // 폴더를 재귀로 돌며 파일의 상대 경로, 크기, 해시를 모은다.
        for (const entry of fs.readdirSync(current, { withFileTypes: true })) {
            const file = path.join(current, entry.name);
            if (entry.isDirectory()) visit(file);
            else { assert.equal(entry.isFile(), true); const bytes = fs.readFileSync(file); rows.push([path.relative(directory, file).replaceAll('\\', '/'), bytes.length, createHash('sha256').update(bytes).digest('hex')]); }
        }
    }
    visit(directory); return rows.sort(([left], [right]) => left.localeCompare(right, 'en'));
}
// 디렉터리를 이동하기 전에 두 실제 절대 경로가 이번 출력 폴더 안에 있는지 확인한다.
function moveBaseline(name) {
    const source = path.resolve(dataRoot, name), destination = path.resolve(output, 'Baseline', name);
    // 옮길 원본과 대상이 결과 폴더 안에 있는지 확인한다.
    for (const file of [source, destination]) { const relative = path.relative(output, file); assert.ok(relative && relative !== '..' && !relative.startsWith('..' + path.sep) && !path.isAbsolute(relative)); }
    fs.mkdirSync(path.dirname(destination), { recursive: true }); fs.renameSync(source, destination);
}
// 실제 Canvas의 조작부 위치만 사용해 마우스로 누른다.
async function clickLabel(label) {
    await page.waitForFunction((label) => Boolean(window.netstorm?._mainMenu.controlPoint(label)), label);
    const point = await page.evaluate((label) => { const app = window.netstorm, p = app._mainMenu.controlPoint(label), rect = app.canvas.getBoundingClientRect(); return { x: rect.left + p.x * rect.width / app._layout.logicalWidth, y: rect.top + p.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 50 });
}
// 번역 문자열을 추측하지 않고 실제 Edit 명령을 가진 단추의 라벨을 누른다.
async function clickEdit() { await clickLabel(await page.evaluate(() => window.netstorm._mainMenu.buttons.find((button) => button.command.type === 'edit').label)); }
// 독립 프로필을 같은 실제 앱/설치로 열고 시작 관문과 타이틀을 각각 통과한다.
async function launch() {
    application = await electron.launch({ executablePath, args: packaged ? [] : [root], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 120000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') report.consoleErrors.push(message.text()); else if (message.type() === 'warning') report.warnings.push(message.text()); });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0 } })));
    await page.goto('netstorm-app://game/index.html?title=1&mute&aspect=4:3&lang=' + encodeURIComponent(language)); await enterMainMenu(page, { timeout: 120000 });
    report.actualLanguage = await page.evaluate(() => ({ language: window.netstorm._gameData.language, option: window.netstorm.options.language, edit: window.netstorm._resources.translate('Edit'), fontReady: Boolean(window.netstorm._resources.fonts.unicode), loading: window.netstorm._resources.translate('Loading'), waiting: window.netstorm._resources.translate('Please Wait') }));
    assert.equal(report.actualLanguage.language, language); assert.equal(report.actualLanguage.option, language);
    if (language === 'korean') { assert.equal(report.actualLanguage.edit, '편집'); assert.equal(report.actualLanguage.fontReady, true); assert.equal(report.actualLanguage.loading, '불러오는 중'); assert.equal(report.actualLanguage.waiting, '잠시 기다려 주세요'); }
    // 실제 화면 출력 뒤만 기록한다. 프레임/난수/명령/창 상태를 시험 값으로 바꾸지 않는다.
    await page.evaluate(() => {
        const app = window.netstorm, render = app._render; let previousDialog = null;
        window.netstormImportFrames = [];
        app._render = function (now) {
            const result = render.call(this, now), dialog = this._menuLoadingWindow;
            if (dialog) {
                const text = dialog.content.styleText, percent = Number(/\((\d+)%\)/u.exec(text)?.[1] ?? -1), rows = window.netstormImportFrames;
                if (previousDialog !== dialog) { previousDialog = dialog; rows.push({ text, percent, frame: this._gameClock.time().number, buttons: dialog.buttons.length, png: [0, 50, 100].includes(percent) ? this.canvas.toDataURL('image/png') : null }); }
            }
            return result;
        };
    });
}
// 실제 표시된 전체 목록과 창 관측을 수집한다. 메타 조회는 갱신/복사를 하지 않는다.
async function observe(label) {
    await page.waitForFunction(() => { const app = window.netstorm; return !app._menuLoadingWindow && app._mainMenu.dialog?.menu?.items.some((item) => item.command?.name?.toLowerCase() === 'readfort'); });
    const result = await page.evaluate((label) => { const app = window.netstorm; return { label, frames: window.netstormImportFrames, rows: window.netstormHost.editorCatalog.list({ refresh: false, includeMissions: Number(app._gameData.get('mayEditMissions') ?? 0) !== 0, userName: String(app._gameData.get('handle') ?? ''), corruptFormat: app._resources.translate('%s (~rCORRUPT~.)') }).rows, node: [typeof window.process, typeof window.require], world: Boolean(app._campaignWorld), pendingMission: app._clientGuide.pending().pending() }; }, label);
    // 화면3장은 실제 표시 Canvas의 원래 PNG이며 검사 결과 JSON에 큰 그림 데이터를 넣지 않는다.
    for (const frame of result.frames) { if (frame.png) fs.writeFileSync(path.join(output, label + '-' + frame.percent + '.png'), Buffer.from(frame.png.split(',')[1], 'base64')); delete frame.png; }
    assert.deepEqual(result.node, ['undefined', 'undefined']); assert.equal(result.world, false); assert.equal(Boolean(result.pendingMission), false); report.runs.push(result); return result;
}

// 실제 원본·CD·기존 CPP fixture·지침의 전체 해시를 보존한다.
const protectedBefore = { originals: snapshot(path.join(repository, 'originals')), cd: snapshot(path.join(repository, 'originalCD')), fixtures: snapshot(path.join(repository, 'cpppj/tests/fixtures')), agents: fs.readFileSync(path.join(repository, 'AGENTS.md'), 'utf8') };
try {
    await launch();
    // 목록 요청에 쓸 임무 포함 여부, 사용자 이름, 손상 표시 서식을 게임에서 읽는다.
    const request = await page.evaluate(() => { const app = window.netstorm; return { includeMissions: Number(app._gameData.get('mayEditMissions') ?? 0) !== 0, userName: String(app._gameData.get('handle') ?? ''), corruptFormat: app._resources.translate('%s (~rCORRUPT~.)') }; });
    // 실제 표시 본문도 번역된 두 줄을 유지해야 한다. 원시 LF가 HTML 공백으로 접히는 회귀를 잡는다.
    const message = await page.evaluate(() => window.netstorm._resources.translate('Loading') + '\n' + window.netstorm._resources.translate('Please Wait'));
    // 이전 코드가 같은 절대 source/work identity에서 만든 원본 결과를 별도로 보관한다.
    const baseline = new EditorCatalogDevice({ sourceRoot, workRoot: path.join(dataRoot, 'CustomMaps'), metadataRoot: path.join(dataRoot, 'Editor') });
    // 같은 조건에서 만든 기준 목록 결과를 담는다.
    let expected; try { expected = baseline.list(request); } finally { baseline.dispose(); }
    // 기준 생성 뒤의 맵 파일 스냅숏과 장부 바이트를 보관한다.
    const expectedFiles = snapshot(path.join(dataRoot, 'CustomMaps')), expectedLedger = fs.readFileSync(path.join(dataRoot, 'Editor/electron-catalog-v1.json'));
    moveBaseline('CustomMaps'); moveBaseline('Editor');
    if (injectError) await application.evaluate(() => {
        const fs = process.getBuiltinModule('fs'), original = fs.renameSync;
        fs.renameSync = (...args) => { if (String(args[1]).endsWith('electron-catalog-v1.json')) throw new Error('의도한 이관 장부 쓰기 실패'); return original(...args); };
    });
    await clickEdit();
    await page.waitForFunction(() => Boolean(window.netstorm._menuLoadingWindow));
    // 로딩 중 실제 키/클릭이 도움말·메뉴·미션 요청으로 새거나 종료 뒤 큐에 남지 않아야 한다.
    await page.keyboard.press('F1'); await page.keyboard.press('Escape'); await page.keyboard.press('Enter'); await page.mouse.click(25, 25);
    if (injectError) {
        await page.waitForFunction(() => window.netstormImportFrames.at(-1)?.percent === 100 && !window.netstorm._menuLoadingWindow);
        assert.ok(report.consoleErrors.some((text) => text.includes('의도한 이관 장부 쓰기 실패'))); report.expectedFailure = true;
    } else {
        // 첫 진입의 목록 행이 기준과 같은지 확인한다.
        const first = await observe('first'); assert.deepEqual(first.rows, expected.rows);
        assert.ok(first.frames[0].text.includes(message + ' (0%)'), '실제 두 줄 안내 본문');
        assert.equal(first.frames[0].percent, 0); assert.equal(first.frames.at(-1).percent, 100);
        assert.equal(new Set(first.frames.map((frame) => frame.frame)).size, 1); assert.ok(first.frames.every((frame) => frame.buttons === 0));
        // 복사할 파일 수와 기대하는 진행률 목록의 시작값이다.
        const copyCount = expectedFiles.length, expectedProgress = [0];
        // 4개 파일마다 한 번씩 표시될 진행률을 만든다.
        for (let completed = 4; completed < copyCount; completed += 4) expectedProgress.push(Math.floor(completed * 100 / copyCount));
        expectedProgress.push(100); assert.deepEqual(first.frames.map((frame) => frame.percent), expectedProgress);
        await clickLabel(language === 'korean' ? '취소' : 'Cancel'); await clickEdit();
        // 같은 앱에서 다시 들어간 목록과 진행 표시 횟수를 확인한다.
        const second = await observe('second'); assert.deepEqual(second.rows, expected.rows); assert.equal(second.frames.length, first.frames.length);
        await application.close(); application = null; await launch(); await clickEdit();
        // 재시작 뒤에는 복사 진행 표시 없이 같은 목록이 나오는지 확인한다.
        const restart = await observe('restart'); assert.deepEqual(restart.rows, expected.rows); assert.equal(restart.frames.length, 0);
        assert.deepEqual(snapshot(path.join(dataRoot, 'CustomMaps')), expectedFiles); assert.deepEqual(fs.readFileSync(path.join(dataRoot, 'Editor/electron-catalog-v1.json')), expectedLedger);
        assert.deepEqual(report.consoleErrors, []);
    }
    assert.deepEqual(report.errors, []); report.passed = true;
} catch (error) { report.error = error.stack ?? String(error); process.exitCode = 1; if (page) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); }
finally {
    if (application) await application.close().catch(() => {});
    try {
        assert.deepEqual({ originals: snapshot(path.join(repository, 'originals')), cd: snapshot(path.join(repository, 'originalCD')), fixtures: snapshot(path.join(repository, 'cpppj/tests/fixtures')), agents: fs.readFileSync(path.join(repository, 'AGENTS.md'), 'utf8') }, protectedBefore);
        assert.equal(fs.existsSync(path.join(dataRoot, 'Editor/electron-catalog.lock')), false); report.protectedUnchanged = true;
    } catch (error) { report.protectionError = error.stack ?? String(error); report.passed = false; process.exitCode = 1; }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
}
console.info(JSON.stringify({ output, passed: report.passed ?? false, error: report.error, expectedFailure: report.expectedFailure }, null, 2));
