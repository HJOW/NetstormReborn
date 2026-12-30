// 실제 Electron 창의 시작·자료·음향·격리 모드를 검증한다. 실행 전 AGENTS.md의 창 실행 확인/예외 규칙을 적용한다.
// 사용: node elecpj/tools/smoke-electron.mjs [결과 폴더]. 검사 저장소와 화면/보고서는 결과 폴더에만 쓴다.
/* global window, document, devicePixelRatio */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs'; // 시작 관문과 스플래시를 각각 실제 클릭한다.

// 저장소 경로와 webpj가 이미 설치한 실제 Electron 자동화 API다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, '..', 'webpj', 'package.json'));
const { _electron: electron } = require('playwright');
const executablePath = createRequire(path.join(root, 'package.json'))('electron');
// 읽기 전용 설치 복사본을 검사할 때만 진입 폴더를 지정한다. 실행 파일·검사 의존성은 원래 설치를 사용한다.
const applicationRoot = path.resolve(process.env.NETSTORM_SHELL_APP_ROOT || root);
// 읽기 전용 설치 검사는 저장 계약에 집중한다. 모드 Worker/사건은 기본 셸 검사에서 별도로 검증한다.
const storageOnly = process.env.NETSTORM_SHELL_STORAGE_ONLY === '1';
const output = path.resolve(process.argv[2] || path.join(root, 'out', `shell-${Date.now()}`));
const dataRoot = path.join(output, 'UserData');
// 언어별 실제 외장 글꼴 검사를 선택한다. 게임의 저장 언어를 변경하지 않고 주소로만 지정한다.
const language = process.env.NETSTORM_SHELL_LANGUAGE || 'korean';
const report = { platform: process.platform, node: process.version, output, errors: [], consoleErrors: [], requests: [], failedRequests: [], logs: [] };
fs.mkdirSync(output, { recursive: true });

// APPDATA 바로 아래의 새 앱 폴더를 관찰한다. 기존 다른 프로그램의 파일은 변경하지 않는다.
function appDataFolders() { return process.env.APPDATA ? fs.readdirSync(process.env.APPDATA).sort() : []; }
// 실행 전 APPDATA의 폴더 목록으로, 실행 후 새 폴더가 생겼는지 비교하는 기준이다.
const foldersBefore = appDataFolders();
// 검사 중 실행한 Electron 앱과 페이지의 참조다.
let application, page;

// 게임이 제공한 단추 좌표를 실제 마우스 입력으로 누른다. 게임 상태/승패를 직접 바꾸지 않는다.
async function clickLabel(label) {
    const point = await page.evaluate((text) => {
        const app = window.netstorm, point = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect();
        if (!point) throw new Error('단추 없음: ' + text);
        return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight };
    }, label);
    await page.mouse.click(point.x, point.y);
}

try {
    application = await electron.launch({ executablePath, args: [applicationRoot], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
    page = await application.firstWindow();
    page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { if (message.type() === 'error') report.consoleErrors.push(message.text()); else if (message.text().includes('[mod:')) report.logs.push(message.text()); });
    page.on('request', (request) => report.requests.push(request.url()));
    page.on('requestfailed', (request) => report.failedRequests.push({ url: request.url(), error: request.failure() }));
    // 메인 프로세스의 요청도 관찰해 Chromium 내부 외부 요청을 놓치지 않는다.
    await application.evaluate(({ session }) => {
        globalThis.netstormSmokeRequests = [];
        session.defaultSession.webRequest.onBeforeRequest((details, callback) => { globalThis.netstormSmokeRequests.push(details.url); callback({}); });
    });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    await page.evaluate(() => window.netstorm.platform.storage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0 } })));
    await page.goto('netstorm-app://game/index.html?title=1&lang=' + encodeURIComponent(language) + '&aspect=4:3');
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    report.startup = await enterMainMenu(page, { timeout: 120000, onState: async (state) => {
        await page.screenshot({ path: path.join(output, state === 'clickToStart' ? 'click-to-start.png' : 'title.png') });
    } });
    await page.screenshot({ path: path.join(output, 'main-menu.png') });
    // 채팅 붙여넣기가 쓰는 실제 읽기 권한만 확인한다. 클립보드를 쓰거나 내용을 보고서에 남기지 않는다.
    report.clipboardRead = await page.evaluate(async () => { try { await navigator.clipboard.readText(); return true; } catch { return false; } });
    assert.equal(report.clipboardRead, true);
    report.host = await page.evaluate(() => window.netstormHost.info());
    report.runtime = await application.evaluate(({ app }) => ({ versions: process.versions, paths: { userData: app.getPath('userData'), sessionData: app.getPath('sessionData'), crashDumps: app.getPath('crashDumps') }, locale: app.getLocale() }));
    assert.equal(report.runtime.paths.userData, path.join(dataRoot, 'ElectronProfile'));
    // 실제 설치/검증 Worker를 사용한다. entry는 Node API가 없는지 검사하고 사건 로그만 남긴다.
    if (!storageOnly) await page.evaluate(async () => {
        const pkg = { format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.electron-shell', name: 'Electron shell', version: '1.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': "export default function(api){api.log('info','authority:'+typeof process+':'+typeof require);api.on('sessionStart',()=>api.log('info','shell-session-start'));api.on('tick',()=>api.log('info','shell-tick'));}" } };
        await window.netstorm._mods.store.install(JSON.stringify(pkg));
        await window.netstorm._mods.store.setEnabled(pkg.manifest.id, true);
    });
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('Tutorial1'));
    await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._campaignWorld?.session().localConnectionReady());
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.buttons?.length === 1);
    await page.screenshot({ path: path.join(output, 'tutorial1-briefing.png') });
    await clickLabel(await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons[0].label));
    await page.waitForFunction(() => window.netstorm._campaignDisplayActive());
    if (!storageOnly) await page.waitForFunction(() => window.netstorm._mods.store.list()[0]?.lastError !== null || document.querySelectorAll('iframe[sandbox]').length > 0);
    // 게임 장벽이 끝난 뒤 실제 Session 시작 결과를 관찰한다. 다음 안내창의 게임 정지는 해제하지 않는다.
    await page.waitForFunction(() => !window.netstorm._mods.pending && window.netstorm._gameClock.gameSeconds() > 15);
    report.game = await page.evaluate(() => {
        const app = window.netstorm;
        return { state: app.state, mission: app._campaignRequest?.fort, language: app._gameData.language, platform: app.platform, fontReady: document.fonts.check(app._gameData.language === 'japanese' ? '12px "Noto Sans JP"' : '12px Galmuri11'), fonts: [...document.fonts].map((font) => ({ family: font.family, status: font.status })), audio: { status: app.audioStatus, context: app._audioContext?.state, sounds: app._audio?.sounds.size, music: app._audio?.music.size, currentMusic: app._audio?.currentMusic, musicSource: Boolean(app._audio?.musicSource) }, mods: app._mods.store.list(), sandboxFrames: [...document.querySelectorAll('iframe[sandbox]')].map((frame) => frame.getAttribute('sandbox')), node: { process: typeof window.process, require: typeof window.require }, screen: { width: app._layout.logicalWidth, height: app._layout.logicalHeight, dpr: devicePixelRatio }, webMcp: typeof navigator.modelContext };
    });
    await page.screenshot({ path: path.join(output, 'tutorial1.png') });
    assert.equal(report.game.fontReady, true);
    assert.equal(report.game.language, language);
    assert.equal(report.game.audio.context, 'running');
    assert.ok(report.game.audio.sounds > 0);
    assert.ok(report.game.audio.music > 0);
    if (!storageOnly) {
        assert.equal(report.game.mods[0].lastError, null);
        assert.ok(report.logs.some((line) => line.includes('authority:undefined:undefined')));
        assert.ok(report.logs.some((line) => line.includes('shell-session-start')));
    }
    assert.deepEqual(report.game.node, { process: 'undefined', require: 'undefined' });
    // 게임의 실제 GIF 내보내기를 실행하고 다운로드 완료 경로를 메인 이벤트로 관찰한다.
    const capture = application.evaluate(({ session }) => new Promise((resolve) => {
        const timer = setTimeout(() => resolve({ state: 'timeout', file: '' }), 15000);
        session.defaultSession.once('will-download', (event, item) => item.once('done', (doneEvent, state) => { clearTimeout(timer); resolve({ state, file: item.getSavePath() }); }));
    }));
    await page.evaluate(() => window.netstorm._saveScreenshot());
    report.capture = await capture;
    assert.equal(report.capture.state, 'completed');
    assert.equal(path.dirname(report.capture.file), path.join(dataRoot, 'Captures'));
    assert.equal(fs.readFileSync(report.capture.file).subarray(0, 6).toString('ascii'), 'GIF87a');
    report.mainRequests = await application.evaluate(() => globalThis.netstormSmokeRequests);
    report.externalRequests = [...new Set([...report.requests, ...report.mainRequests])].filter((url) => /^https?:/i.test(url));
    assert.deepEqual(report.externalRequests, []);
    assert.deepEqual(report.errors, []);
    assert.deepEqual(report.consoleErrors, []);
    // 실제 승리와 구분되는 합성 진행 키로 파일 재실행 왕복만 검사한다. 게임 승패는 바꾸지 않는다.
    await page.evaluate(() => { window.netstorm._settings.set('soundVolume', 4); window.netstorm._progress.set('DoneElectronStorageProbe', 1); });
    await application.close(); application = null;
    application = await electron.launch({ executablePath, args: [applicationRoot], env: { ...process.env, NETSTORM_USER_DATA: dataRoot }, timeout: 60000 });
    page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message));
    page.on('console', (message) => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart');
    report.restartedStorage = await page.evaluate(() => ({ volume: window.netstorm._settings.get('soundVolume'), progress: window.netstorm._progress.get('DoneElectronStorageProbe'), mods: window.netstorm._mods.store.list(), localSettings: localStorage.getItem('netstorm.settings'), localProgress: localStorage.getItem('netstorm.progress'), localMods: localStorage.getItem('netstorm.mods.v0') }));
    assert.equal(report.restartedStorage.volume, 4); assert.equal(report.restartedStorage.progress, '1');
    if (!storageOnly) assert.equal(report.restartedStorage.mods[0].enabled, true);
    assert.equal(report.restartedStorage.localSettings, null); assert.equal(report.restartedStorage.localProgress, null); assert.equal(report.restartedStorage.localMods, null);
    report.nativeOptions = fs.existsSync(path.join(dataRoot, 'Saves', 'options.cfg'));
    assert.equal(report.nativeOptions, true);
    // 게임을 거치며 생성한 native 색표도 설치 폴더 바깥 사용자 Cache의 원본9표 크기다.
    report.colorCacheBytes = fs.statSync(path.join(dataRoot, 'Cache', '!color.dat')).size;
    assert.equal(report.colorCacheBytes, 2304);
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []);
    report.ok = true;
} catch (error) {
    report.ok = false; report.failure = error.stack ?? String(error);
    if (page && !page.isClosed()) {
        await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
        report.failureState = await page.evaluate(() => ({ state: window.netstorm?.state, dialog: window.netstorm?._mainMenu?.dialog?.title, loadError: String(window.netstorm?._loadError ?? ''), mods: window.netstorm?._mods?.store.list() })).catch(() => null);
    }
    process.exitCode = 1;
} finally {
    if (application) await application.close();
    report.newAppDataFolders = appDataFolders().filter((name) => !foldersBefore.includes(name));
    report.hostname = os.hostname();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify({ ok: report.ok, failure: report.failure, output, errors: report.errors, consoleErrors: report.consoleErrors, game: report.game, newAppDataFolders: report.newAppDataFolders }, null, 2));
}
