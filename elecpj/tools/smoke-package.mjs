// 실제 배포 게임을 독립 사용자 루트로 실행해 로컬 자료·미션·저장·정상 종료를 확인한다.
// 사용: node elecpj/tools/smoke-package.mjs <완성된 배포 폴더> [새 결과 폴더]. AGENTS 실제 창 실행 규칙을 따른다.
// Linux 선택 검사: NETSTORM_TEST_LINUX_LAUNCHER=1은 실행 도우미, LINUX_X11=1은 XWayland,
// NETSTORM_TEST_LINUX_ICON=1은 실제 창 아이콘 비교, LINUX_DESKTOP=1은 장식 포함 캡처다(모두 NETSTORM_TEST_ 접두사).
/* global window, location, document */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawn, execFile } from 'node:child_process';
import { promisify } from 'node:util';
import { createRequire } from 'node:module';
import assert from 'node:assert/strict';
import { verifyPackage } from './package.mjs';

// 설치한 Playwright와 순수 cfg 변환기만 부모 검사 프로세스가 사용한다. 대상 게임의 Node debugger는 켜지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(import.meta.url);
const { chromium } = createRequire(path.join(root, '..', 'webpj', 'package.json'))('playwright'), { OptionsFileStore } = require('../main/options-file-store.js');
const directory = path.resolve(process.argv[2] || ''), verified = verifyPackage(directory, process.platform);
const output = path.resolve(process.argv[3] || fs.mkdtempSync(path.join(root, 'out', 'package-smoke-'))), userRoot = path.join(output, 'UserData');
assert.equal(fs.existsSync(userRoot), false, '새 검사 결과 폴더를 지정하십시오.'); fs.mkdirSync(output, { recursive: true });
const store = new OptionsFileStore(userRoot); // 실제 사용자/설치 폴더를 수정하지 않는 격리 cfg다.
const korean = process.env.NETSTORM_TEST_LANGUAGE === 'korean'; // 독립 프로세스/사용자 폴더로 각 언어를 실제 적재한다.
store.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: korean ? 2 : 1 } }));
const testFsr = process.env.NETSTORM_TEST_FSR === '1'; // 선택적 검사는 격리 설정으로 큰 해상도와 FSR을 복원한다.
if (testFsr) store.setDisplay(1920, 1080, true);
// 선택한 편집 목록 시험은 실제 원본의 사본70개를 이번 사용자 폴더에만 준비한다.
const testEditor = process.env.NETSTORM_TEST_EDITOR_CATALOG === '1', customDirectory = path.join(userRoot, 'CustomMaps', 'd');
if (testEditor) {
    fs.mkdirSync(customDirectory, { recursive: true });
    for (let index = 0; index < 70; index++) fs.copyFileSync(path.join(root, '..', 'originals', 'd', 'TEST01.fort'), path.join(customDirectory, `IPC${String(index).padStart(3, '0')}.fort`)); // 원본은 읽고 격리된 작업본에만 쓴다.
}
const report = { verified, output, errors: [], ok: false }; // 실패도 같은 결과 파일에 보존한다.

// Inspector의 Worker 자동 부착 없이 Runtime 읽기만 수행한다. 모드 Worker 준비 뒤 Playwright를 연결한다.
async function waitForRenderer(endpoint, child) {
    const socket = new WebSocket(endpoint), pending = new Map(); let sequence = 0; // 부모만 아는 로컬 CDP 연결이다.
    await new Promise((resolve, reject) => { socket.addEventListener('open', resolve, { once: true }); socket.addEventListener('error', reject, { once: true }); });
    socket.addEventListener('message', (event) => { const message = JSON.parse(event.data), entry = pending.get(message.id); if (!entry) return; pending.delete(message.id); message.error ? entry.reject(new Error(message.error.message)) : entry.resolve(message.result); });
    // 개별 읽기도 제한 시간/종료를 가지며 임의 외부 주소/OS 명령을 받지 않는다.
    const request = (method, params = {}, sessionId) => new Promise((resolve, reject) => {
        const id = ++sequence, timer = setTimeout(() => { pending.delete(id); reject(new Error('CDP 준비 조회 시간 초과: ' + method)); }, 60000);
        pending.set(id, { resolve: (result) => { clearTimeout(timer); resolve(result); }, reject: (error) => { clearTimeout(timer); reject(error); } });
        socket.send(JSON.stringify({ id, method, params, ...(sessionId ? { sessionId } : {}) }));
    });
    try {
        const deadline = Date.now() + 180000;
        // 처음 문서 적재 중에는 실행 문맥이 바뀔 수 있어 같은 창을 다시 조회한다.
        while (Date.now() < deadline && child.exitCode === null) {
            const targets = await request('Target.getTargets'), page = targets.targetInfos.find((target) => target.type === 'page' && (!target.url || target.url.startsWith('netstorm-app://game/')));
            if (page) {
                const { sessionId } = await request('Target.attachToTarget', { targetId: page.targetId, flatten: true });
                try {
                    const result = await request('Runtime.evaluate', { expression: "({ready:Boolean(window.netstorm?._mods?.store?.loaded),error:window.netstorm?.state==='error'?String(window.netstorm?._loadError?.message):null})", returnByValue: true }, sessionId);
                    const state = result.result?.value; if (state?.error) throw new Error(state.error); if (state?.ready) return;
                } catch (error) {
                    if (!/context.*destroyed|context.*not found|navigat/iu.test(error.message)) throw error; // 처음 문서에서 앱 문서로 바뀌는 동안의 문맥 소멸만 다시 관측한다.
                } finally { await request('Target.detachFromTarget', { sessionId }); }
            }
            await new Promise((resolve) => setTimeout(resolve, 250));
        }
        throw new Error('배포 게임 renderer 준비 시간 초과');
    } finally { socket.close(); }
}

// 실제 게임이 계산한 단추 좌표를 사용자 포인터로 누른다.
async function clickButton(page, label) {
    const point = await page.evaluate((text) => { const app = window.netstorm, point = app._mainMenu.controlPoint(text), rect = app.canvas.getBoundingClientRect(); if (!point) throw new Error('단추 없음: ' + text); return { x: rect.left + point.x * rect.width / app._layout.logicalWidth, y: rect.top + point.y * rect.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y);
}

// 이번 자식 프로세스 계보에서만 실제 Linux 렌더러의 커널 샌드박스 상태를 읽는다.
function linuxSandboxStatus(parent) {
    const renderers = [], pending = [parent]; // 검사와 무관한 프로세스의 명령행은 읽지 않는다.
    // 자식이 사라지는 종료 경계만 건너뛰며 실제 생성된 렌더러를 모두 확인한다.
    while (pending.length) {
        const pid = pending.pop();
        try {
            const children = fs.readFileSync(`/proc/${pid}/task/${pid}/children`, 'utf8').trim();
            if (children) pending.push(...children.split(/\s+/u).map(Number));
            const command = fs.readFileSync(`/proc/${pid}/cmdline`, 'utf8');
            if (!command.includes('--type=renderer')) continue;
            const status = fs.readFileSync(`/proc/${pid}/status`, 'utf8');
            renderers.push({ pid, seccomp: Number(/^Seccomp:\s+(\d+)/mu.exec(status)?.[1]), noNewPrivs: Number(/^NoNewPrivs:\s+(\d+)/mu.exec(status)?.[1]), namespacePids: /^NSpid:\s+(.+)/mu.exec(status)?.[1].trim().split(/\s+/u).map(Number), disabled: command.includes('--no-sandbox') });
        } catch (error) { if (error.code !== 'ENOENT' && error.code !== 'ESRCH') throw error; }
    }
    assert.ok(renderers.length > 0, '실제 Linux 렌더러가 없습니다.');
    // Node 격리와 별도로 커널의 seccomp 및 권한 상승 금지를 확인한다.
    for (const renderer of renderers) { assert.equal(renderer.seccomp, 2); assert.equal(renderer.noNewPrivs, 1); assert.equal(renderer.disabled, false); }
    return renderers;
}

const env = { ...process.env, NETSTORM_USER_DATA: userRoot }; delete env.NODE_OPTIONS; delete env.ELECTRON_RUN_AS_NODE; // IDE의 Node 실행 모드와 개인 디버거 설정은 게임에 넘기지 않는다.
// Linux 실행 도우미도 같은 메뉴·미션·저장·종료 검사로 확인할 수 있다.
const executable = process.platform === 'linux' && process.env.NETSTORM_TEST_LINUX_LAUNCHER === '1' ? path.join(directory, 'run-netstorm.sh') : verified.executable;
report.launcher = executable;
// Wayland 데스크톱에서도 선택적으로 실제 XWayland 창의 아이콘과 입력을 검사한다.
const arguments_ = ['--remote-debugging-port=0', '--remote-debugging-address=127.0.0.1'];
if (process.platform === 'linux' && process.env.NETSTORM_TEST_LINUX_X11 === '1') arguments_.push('--ozone-platform=x11');
report.arguments = arguments_;
// 준비한 인수와 환경으로 배포 게임을 띄운다. Windows 밖에서는 분리 실행한다.
const child = spawn(executable, arguments_, { env, stdio: ['ignore', 'pipe', 'pipe'], windowsHide: false, detached: process.platform !== 'win32' });
let stderr = '', browser; // 대상의 진단과 자신의 CDP 세션만 소유한다.
// 자식의 종료 결과나 실행 오류 중 먼저 일어난 것을 알려 주는 약속이다.
const exited = new Promise((resolve) => { child.once('exit', (code, signal) => resolve({ code, signal })); child.once('error', (error) => resolve({ error: error.message })); });
child.stdout.on('data', () => {}); // 가득 찬 stdout 파이프가 게임을 막지 않게 계속 소비한다.
try {
    // stderr에서 CDP 접속 주소가 나올 때까지 최대 60초 기다려 받는다.
    const endpoint = await new Promise((resolve, reject) => {
        const timer = setTimeout(() => reject(new Error('배포 게임 CDP 시작 시간 초과: ' + stderr)), 60000);
        child.stderr.on('data', (bytes) => { stderr = (stderr + bytes).slice(-32768); const found = /DevTools listening on (ws:\/\/[^\s]+)/u.exec(stderr); if (found) { clearTimeout(timer); resolve(found[1]); } });
        exited.then((result) => { clearTimeout(timer); reject(new Error('배포 게임 조기 종료: ' + JSON.stringify(result))); });
    });
    await waitForRenderer(endpoint, child); browser = await chromium.connectOverCDP(endpoint);
    // 연결한 앱의 첫 게임 페이지이며 대기 시간을 90초로 늘린다.
    const page = browser.contexts()[0].pages()[0]; page.setDefaultTimeout(90000);
    page.on('pageerror', (error) => report.errors.push(error.stack ?? error.message)); page.on('console', (message) => { if (message.type() === 'error') report.errors.push(message.text()); });
    await page.waitForFunction(() => window.netstorm?.state === 'clickToStart'); await page.locator('canvas:not([aria-hidden="true"])').click();
    await page.waitForFunction(() => ['title', 'mainMenu'].includes(window.netstorm.state));
    if (await page.evaluate(() => window.netstorm.state === 'title')) await page.locator('canvas:not([aria-hidden="true"])').click();
    await page.waitForFunction(() => window.netstorm.state === 'mainMenu' && !window.netstorm._mainMenu.dialog);
    report.host = await page.evaluate(() => window.netstormHost.info());
    report.isolation = await page.evaluate(() => ({ require: typeof window.require, process: typeof window.process, url: location.href }));
    assert.equal(report.isolation.require, 'undefined'); assert.equal(report.isolation.process, 'undefined'); assert.equal(report.host.userDataRoot, userRoot);
    if (process.platform === 'linux') report.linuxSandbox = linuxSandboxStatus(child.pid);
    if (testFsr) {
        // 배포 번들의 실제 장치가 저장된 큰 출력과 FSR 프레임을 처리하는지 확인한다.
        report.fsrBefore = await page.evaluate(() => { const app = window.netstorm; return { display: window.netstormHost.display.read(), layout: app._layout, selected: app._presenter.output.selected, requested: app._presenter.output.requested, state: app._presenter.output.state, source: Boolean(app._presenter.source) }; });
        await page.waitForFunction(() => window.netstorm._layout.canvasWidth === 1920 && window.netstorm._layout.canvasHeight === 1080 && window.netstorm._presenter.output.selected && window.netstorm._presenter.source, null, { timeout: 30000 });
        report.fsr = await page.evaluate(() => { const app = window.netstorm, output = app._presenter.output; return { display: window.netstormHost.display.read(), logical: [app._layout.logicalWidth, app._layout.logicalHeight], selected: output.selected, state: output.state, handled: output.present(app._ctx, app._presenter.source, app._layout) }; });
        assert.deepEqual(report.fsr.display, { width: 1920, height: 1080 }); assert.deepEqual(report.fsr.logical, [1280, 720]); assert.equal(report.fsr.selected, true); assert.equal(report.fsr.state, 'supported'); assert.equal(report.fsr.handled, true);
    }
    if (testEditor) { // 실제 preload→자기 최상위 main IPC→보호 workspace→순수 목록 모델을 확인한다.
        report.editor = { rejected: await page.evaluate(() => { try { window.netstormHost.editorCatalog.list({ path: '../outside.fort' }); return null; } catch (error) { return error.message; } }) };
        assert.match(report.editor.rejected, /허용하지 않은/u); assert.equal(fs.existsSync(path.join(userRoot, 'Editor')), false);
        // 현재 맵을 IPC069로 지정해 처음 읽은 편집용 맵 목록이다.
        const first = await page.evaluate(() => window.netstormHost.editorCatalog.list({ current: 'IPC069' }));
        report.editor.first = { total: first.total, sample: first.rows.filter((row) => row.name.startsWith('IPC')).slice(0, 3).map((row) => row.name) };
        assert.ok(first.total >= 70); assert.equal(first.rows.filter((row) => /^IPC\d{3}$/u.test(row.name)).length, 70); assert.equal(first.rows.find((row) => row.name === 'IPC069').checked, true);
        fs.copyFileSync(path.join(root, '..', 'originals', 'd', 'TEST01.fort'), path.join(customDirectory, 'IPCLate.fort'));
        // 파일을 하나 더 넣은 뒤, 갱신 없이 읽은 목록과 새로 읽은 목록을 비교한다.
        const cached = await page.evaluate(() => window.netstormHost.editorCatalog.list({ refresh: false })), fresh = await page.evaluate(() => window.netstormHost.editorCatalog.list({}));
        assert.equal(cached.total, first.total); assert.equal(fresh.total, first.total + 1); report.editor.counts = { first: first.total, cached: cached.total, fresh: fresh.total }; report.editor.selected = 'IPC069';
        // 길이 정보가 잘못된 맵 파일을 만들어 목록 읽기의 오류 처리를 시험한다.
        const broken = path.join(customDirectory, 'IPCInvalidLength.fort'); fs.writeFileSync(broken, Buffer.from([70, 0, 255, 255]), { flag: 'wx' });
        report.editor.invalidFort = await page.evaluate(() => { try { window.netstormHost.editorCatalog.list({}); return null; } catch (error) { return error.message; } }); assert.match(report.editor.invalidFort, /섹션 길이.*IPCInvalidLength/u);
        assert.equal(path.dirname(broken), customDirectory); fs.unlinkSync(broken); // 이번에 만든 격리 시험의 단일 파일만 지운다.
        // 잘못된 파일을 지운 뒤 목록이 정상으로 돌아오고 메인 메뉴에 남는지 확인한다.
        const recovered = await page.evaluate(() => ({ result: window.netstormHost.editorCatalog.list({}), state: window.netstorm.state })); assert.equal(recovered.result.total, fresh.total); assert.equal(recovered.state, 'mainMenu'); report.editor.recovered = true;
    }
    if (process.env.NETSTORM_TEST_EDITOR_UI === '1') {
        // 실제 메인 메뉴/대화상자의 포인터 입력으로 페이지를 넘긴다. ReadFort/새 편집 세션은 후속 검사의 범위다.
        await clickButton(page, korean ? '편집' : 'Edit');
        await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.menu?.columns));
        // 편집 맵 목록 창의 행, 열, 위치, 화면 크기 등을 읽어 오는 함수이다.
        const snapshot = () => page.evaluate(() => { const app = window.netstorm, dialog = app._mainMenu.dialog; return { rows: dialog.menu.items.filter((row) => row.command?.name === 'ReadFort').map((row) => row.command.argument), columns: dialog.menu.columns.map((column) => column.items.length), bounds: { x: dialog.x, y: dialog.y, width: dialog.width, height: dialog.height }, screen: { width: app._layout.logicalWidth, height: app._layout.logicalHeight }, navigation: dialog.menu.items.filter((row) => row.command?.name === 'ScrollMapList').map((row) => ({ label: row.label.replaceAll('~o', ''), delta: row.command.argument })) }; });
        report.editorUI = { first: await snapshot(), pages: [] }; assert.equal(report.editorUI.first.rows.length, 50); assert.equal(report.editorUI.first.columns.length, 2);
        await page.screenshot({ path: path.join(output, 'edit-first.png') });
        // 목록을 페이지로 넘기며 가장 최근에 읽은 화면 상태를 담는다.
        let current = report.editorUI.first;
        for (let step = 0; step < 30; step++) { // 수백 행의 마지막 페이지까지 실제 다음 행을 누른다.
            // 다음 50행으로 가는 이동 행이며, 없으면 마지막 페이지이므로 반복을 끝낸다.
            const next = current.navigation.find((row) => row.delta === '50'); if (!next) break;
            await clickButton(page, next.label); await page.waitForFunction((old) => window.netstorm._mainMenu.dialog.menu.items.find((row) => row.command?.name === 'ReadFort').command.argument !== old, current.rows[0]); current = await snapshot(); assert.equal(current.rows.length, 50); report.editorUI.pages.push(current.rows);
        }
        assert.ok(report.editorUI.pages.length > 1); assert.equal(current.navigation.some((row) => row.delta === '50'), false); report.editorUI.last = current;
        await page.screenshot({ path: path.join(output, 'edit-last.png') });
        await clickButton(page, current.navigation.find((row) => row.delta === '-50').label); await page.waitForFunction((old) => window.netstorm._mainMenu.dialog.menu.items.find((row) => row.command?.name === 'ReadFort').command.argument !== old, current.rows[0]); report.editorUI.previous = await snapshot(); assert.notDeepEqual(report.editorUI.previous.rows, current.rows);
        await clickButton(page, korean ? '취소' : 'Cancel'); await page.waitForFunction(() => window.netstorm._mainMenu.dialog === null);
        await clickButton(page, korean ? '편집' : 'Edit'); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.menu)); assert.deepEqual((await snapshot()).rows, report.editorUI.first.rows); await clickButton(page, korean ? '취소' : 'Cancel'); await page.waitForFunction(() => window.netstorm._mainMenu.dialog === null);
        await page.evaluate(() => window.netstorm._applyDisplaySize(640, 480)); await page.waitForFunction(() => window.netstorm._layout.logicalWidth === 640);
        await clickButton(page, korean ? '편집' : 'Edit'); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.menu?.slider));
        // 640x480 화면의 목록 창을 읽어 창이 화면 안에 들어가는지 확인한다.
        report.editorUI.small = await snapshot(); const small = report.editorUI.small; assert.ok(small.bounds.y >= 0 && small.bounds.y + small.bounds.height <= small.screen.height);
        for (let step = 0; step < 20; step++) await page.mouse.wheel(0, 100); // 실제 휠 사건으로 아래 행/페이지 이동 행에 접근한다.
        await page.waitForFunction(() => { const slider = window.netstorm._mainMenu.dialog.menu.slider; return slider.position === slider.maximum - slider.page; }); await page.screenshot({ path: path.join(output, 'edit-640-scroll.png') });
        await clickButton(page, small.navigation.find((row) => row.delta === '50').label); await page.waitForFunction((old) => window.netstorm._mainMenu.dialog.menu.items.find((row) => row.command?.name === 'ReadFort').command.argument !== old, small.rows[0]);
        await clickButton(page, korean ? '취소' : 'Cancel'); await page.waitForFunction(() => window.netstorm._mainMenu.dialog === null); await page.evaluate(() => window.netstorm._applyDisplaySize(1024, 768));
    }
    report.favicon = await page.evaluate(async () => { const link = document.querySelector('link[rel="icon"]'); if (!link) throw new Error('favicon 연결 없음'); const response = await fetch(link.href); if (!response.ok) throw new Error('favicon 응답 실패'); return { url: link.href, bytes: Array.from(new Uint8Array(await response.arrayBuffer())) }; });
    assert.deepEqual(Buffer.from(report.favicon.bytes), fs.readFileSync(path.join(root, 'app', 'favicon.ico'))); delete report.favicon.bytes;
    if (process.platform === 'win32') { // 부모 검사만 Windows 창을 읽는다. 게임의 렌더러 권한은 늘리지 않는다.
        // PowerShell 스크립트로 게임 창의 아이콘을 추출해 원본 아이콘과 비교한다.
        const icons = await promisify(execFile)('powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.join(root, 'tools', 'window-icon.ps1'), '-TaskProcessId', String(child.pid), '-OutputDirectory', path.join(output, 'icons'), '-SourceIcon', path.join(root, 'app', 'favicon.ico')], { windowsHide: true, timeout: 30000, encoding: 'utf8' });
        report.icons = JSON.parse(icons.stdout);
    }
    if (process.platform === 'linux' && process.env.NETSTORM_TEST_LINUX_ICON === '1') { // 실제 X11/XWayland 창과 장식의 원본 아이콘을 부모 검사에서만 읽는다.
        // Linux에서 Python 도구로 게임 창의 아이콘을 읽어 온다.
        const icons = await promisify(execFile)('python3', [path.join(root, 'tools', 'linux-window-icon.py'), String(child.pid), verified.executable, path.join(output, 'icons')], { timeout: 30000, encoding: 'utf8' });
        report.icons = JSON.parse(icons.stdout);
    }
    if (process.platform === 'linux' && process.env.NETSTORM_TEST_LINUX_DESKTOP === '1') { // Wayland도 운영체제가 그린 제목 표시줄을 결과로 보존한다.
        report.desktopScreenshot = path.join(output, 'decorated-window.png');
        await promisify(execFile)('spectacle', ['-b', '-n', '-a', '-o', report.desktopScreenshot], { timeout: 20000, encoding: 'utf8' });
    }
    await page.screenshot({ path: path.join(output, 'main-menu.png') });
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins'));
    await page.waitForFunction(() => window.netstorm._campaignDisplayActive() && window.netstorm._clientGuide.current()?.runtime.gate.started === 1 && window.netstorm._mainMenu.dialog?.buttons.length > 0);
    await clickButton(page, await page.evaluate(() => window.netstorm._mainMenu.dialog.buttons.at(-1).label));
    await page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
    await page.evaluate(() => window.netstorm._settings.set('soundVolume', 3));
    report.resources = await page.evaluate(() => performance.getEntriesByType('resource').map((entry) => entry.name).filter((url) => /^https?:/u.test(url))); assert.deepEqual(report.resources, []);
    await page.screenshot({ path: path.join(output, 'mission.png') });
    await page.evaluate(() => window.netstorm.quit()).catch((error) => { if (!/closed|destroyed/u.test(error.message)) throw error; });
    await browser.close(); browser = null;
    report.exit = await Promise.race([exited, new Promise((resolve) => { const timer = setTimeout(() => resolve({ timeout: true }), 30000); exited.then(() => clearTimeout(timer)); })]);
    assert.equal(report.exit.code, 0); assert.equal(JSON.parse(store.getItem('netstorm.settings')).values.soundVolume, 3); assert.deepEqual(report.errors, []);
    if (testEditor) { report.editor.leaseReleased = !fs.existsSync(path.join(userRoot, 'Editor', 'electron-catalog.lock')); assert.equal(report.editor.leaseReleased, true); }
    report.ok = true;
} catch (error) { report.error = error.stack ?? String(error); process.exitCode = 1; }
finally {
    // Linux 도우미의 셸뿐 아니라 이번 검사에서 띄운 게임 자식도 실패 시 함께 정리한다.
    if (child.exitCode === null) {
        if (process.platform === 'win32') child.kill();
        else { try { process.kill(-child.pid, 'SIGTERM'); } catch (error) { if (error.code !== 'ESRCH') { report.cleanupError = error.message; report.ok = false; process.exitCode = 1; } } }
    }
    await exited; await browser?.close().catch(() => {}); report.stderr = stderr;
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2)); console.log(JSON.stringify({ output, ok: report.ok, error: report.error }));
}
