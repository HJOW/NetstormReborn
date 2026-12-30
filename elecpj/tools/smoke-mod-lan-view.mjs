// 실제 LAN 일반 World와 격리 Worker의 고정 실행/오류 refresh를 독립 사용자 홈에서 검사한다.
// 사용: node elecpj/tools/smoke-mod-lan-view.mjs 새결과폴더 [--leave|--quit-fault|--reset-fault]. AGENTS 실제 창 실행 규칙을 적용한다.
/* global window */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { once } from 'node:events';
import { spawn } from 'node:child_process'; // 실제 Electron PID를 직접 소유해 Playwright의 cmd 래퍼와 구별한다.
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';
import { readNativeTestWindow, closeNativeTestWindow } from './native-test-window.mjs';
import { readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { decodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js'; // 시험 결과도 메인과 같은 정적 codec으로 대조한다.

// 실제 설치된 Electron과 동일한 preload/main을 사용한다. 사용자/원본 자료는 이 새 결과 폴더 밖에서 바꾸지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(import.meta.url), { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('../main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'mod-lan-view-' + Date.now())), user = path.join(output, 'UserData'), native = path.join(user, 'Saves', '!state.dat');
const terminal = process.argv.includes('--quit-fault') || process.argv.includes('--reset-fault'), reset = process.argv.includes('--reset-fault'); // 활성 VM의 최종 종료/초기화 마지막 오류를 검사한다.
const leave = process.argv.includes('--leave'); // 메뉴 복귀의 실제 sessionEnd 오류 경로와 기존 tick 오류 경로를 구분한다.
const report = { output, leave, terminal, reset, errors: [], consoleErrors: [], warnings: [], logs: [], external: [], ok: false }; // 화면/OS 반납·실제 파일 결과만 기록한다.
const { RootSocketDevice } = require('../main/root-socket-device.js'); // 시험이 고른 임시 포트만 제품 설정으로 전달한다.
let child, browser, page; // 실패 시에도 이 시험이 직접 연 실제 프로세스만 반납한다.
let rejectFrame; const frameFailure = new Promise((resolve, reject) => { rejectFrame = reject; }); void frameFailure.catch(() => {}); // 첫 실제 프레임 오류를 수집하고 같은 실패에서 대기를 중단한다.
if (fs.existsSync(output)) throw new Error('새 복구 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: 1 } }));

// 실제 OS에서 빈 포트를 선택하고 시험용 임시 소켓은 제품 시작 전에 반납한다.
async function choosePort() {
    const socket = new RootSocketDevice(); assert.equal(await socket.listen(0), true);
    const address = socket.localAddress(), port = (address[2] << 8) | address[3]; socket.close(); await socket.waitClosed(); return port;
}

// 같은 제품 HTML 버튼의 중심을 실제 포인터로 누른다.
async function click(label) {
    await page.waitForFunction(text => Boolean(window.netstorm._mainMenu.controlPoint(text)), label);
    const point = await page.evaluate(text => { const app = window.netstorm, p = app._mainMenu.controlPoint(text), r = app.canvas.getBoundingClientRect(); return { x: r.left + p.x * r.width / app._layout.logicalWidth, y: r.top + p.y * r.height / app._layout.logicalHeight }; }, label);
    await page.mouse.click(point.x, point.y, { delay: 70 });
}

// 현재 Multiplayer 옵션 Gump의 실제 Connect 버튼 경계를 읽어 원래 마우스 입력으로 선택한다.
async function connectOptions() {
    const point = await page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump;
        const token = [...root.createState().entries].find(value => value && root.node(value)?.constructor.name === 'MultiplayerOptionsWindowNode' && !(root.node(value).flags & 0x10004));
        if (!token) throw new Error('실제 Multiplayer 옵션 창 없음');
        const node = root.node(token), box = root.collection().bounds(node.connect), r = app.canvas.getBoundingClientRect();
        return { x: r.left + (box.left + box.right) * .5 * r.width / app._layout.logicalWidth, y: r.top + (box.top + box.bottom) * .5 * r.height / app._layout.logicalHeight };
    });
    await page.mouse.click(point.x, point.y, { delay: 70 });
}

// 실제 OS 종료를 요청하기 전에 exit를 구독하고 30초 안의 자기 프로세스 정상 종료를 확인한다.
async function closeApplication(reset) {
    const exited = once(child, 'exit'), started = performance.now();
    await page.evaluate(reset => reset ? window.netstorm._resetAll() : window.netstorm.quit(), reset).catch(error => { if (!/closed|destroyed/iu.test(error.message)) throw error; });
    let timer;
    try { const [code, signal] = await Promise.race([exited, new Promise((resolve, reject) => { timer = setTimeout(() => reject(new Error('복구 시험 정상 종료30초 초과')), 30000); })]); report.exit = { code, signal, milliseconds: performance.now() - started }; assert.equal(code, 0); }
    finally { clearTimeout(timer); }
}

try {
    // 격리한 사용자 폴더를 가리키는 자식 앱 환경이며, 디버깅을 막는 NODE_OPTIONS는 지운다.
    const env = { ...process.env, NETSTORM_USER_DATA: user }; delete env.NODE_OPTIONS;
    let resolveEndpoint, rejectEndpoint; // 실제 자식의 CDP 준비와 조기 종료를 구별한다.
    // 자식 앱의 DevTools 접속 주소가 나오면 완료되고 시간 초과나 조기 종료면 실패하는 약속이다.
    const endpoint = new Promise((resolve, reject) => { resolveEndpoint = resolve; rejectEndpoint = reject; });
    child = spawn(require('electron'), ['--remote-debugging-port=0', root], { env, windowsHide: false, stdio: ['ignore', 'pipe', 'pipe'] });
    // 60초 안에 CDP 접속 주소가 나오지 않으면 시작 대기를 실패 처리하는 타이머이다.
    const readyTimer = setTimeout(() => rejectEndpoint(new Error('실제 복구 앱 CDP 준비 기한 초과')), 60000);
    report.stdout = ''; report.stderr = '';
    child.stdout.on('data', bytes => { report.stdout = (report.stdout + bytes).slice(-65536); });
    child.stderr.on('data', bytes => { report.stderr = (report.stderr + bytes).slice(-65536); const match = report.stderr.match(/DevTools listening on (ws:\/\/[^\s]+)\r?\n/u); if (match) { clearTimeout(readyTimer); resolveEndpoint(match[1]); } });
    child.once('error', error => { clearTimeout(readyTimer); rejectEndpoint(error); });
    child.once('exit', code => { clearTimeout(readyTimer); rejectEndpoint(new Error('복구 앱 조기 종료:' + code)); });
    browser = await chromium.connectOverCDP(await endpoint);
    // CDP로 연결한 앱의 기본 컨텍스트이며, 여기서 게임 창 페이지를 얻는다.
    const context = browser.contexts()[0]; page = context.pages()[0] || await context.waitForEvent('page'); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') { if (report.consoleErrors.length < 100) report.consoleErrors.push(message.text()); rejectFrame(new Error(message.text())); } if (message.type() === 'warning') report.warnings.push(message.text()); if (message.text().includes('[mod:')) report.logs.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    report.window = await readNativeTestWindow(child); assert.ok(report.window.running && report.window.handle !== '0');
    // 로비용과 게임용으로 비어 있는 TCP 포트를 하나씩 고른 값이다.
    const ports = { lobby: await choosePort(), game: await choosePort() }; report.ports = ports;
    await page.evaluate(async ({ ports, leave, terminal }) => {
        const app = window.netstorm;
        const source = leave || terminal ? "export default function(api){let n=0;api.on('sessionStart',()=>api.log('info','lan-start:'+api.getState().mission));api.on('tick',()=>api.log('info','lan-tick:'+ ++n));api.on('sessionEnd',()=>{throw new Error('lan-view-end-fault');});}" : "export default function(api){let n=0;api.on('sessionStart',()=>api.log('info','lan-start:'+api.getState().mission));api.on('tick',()=>{api.log('info','lan-tick:'+ ++n);if(n===4)throw new Error('lan-view-fault');});}";
        const pkg = { format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.lan-view', name: 'LAN view', version: '1.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': source } };
        await app._mods.store.install(JSON.stringify(pkg)); await app._mods.store.setEnabled(pkg.manifest.id, true);
        app._gameData.set('lastMultiplayerFort', 'LanModProbe'); app._gameData.setInt('minBattlePlayers', 1);
        app._gameData.setInt('lanLobbyPort', ports.lobby); app._gameData.setInt('gameServerPort', ports.game); app._clientGameplay.gameServerPort().value = ports.game;
    }, { ports, leave, terminal });
    await click('Multiplayer');
    await page.waitForFunction(() => Boolean(window.netstorm._campaignInputDialogOpen()));
    await page.keyboard.press('Home'); await page.keyboard.down('Shift'); await page.keyboard.press('End'); await page.keyboard.up('Shift'); await page.keyboard.type('LanModProbe'); await page.keyboard.press('Enter');
    await page.waitForFunction(() => window.netstorm._clientLocal.state().phase[0] === 6);
    await connectOptions();
    await click('Host Local Battle'); await click('Start Battle');
    await Promise.race([frameFailure, page.waitForFunction(() => { const app = window.netstorm; return app._campaignWorld && !app._campaignWorld.connecting && app._campaignWorld.session().localConnectionReady(); })]);
    // 빌드된 앱에서 LAN 복구 캡슐 해독에 쓰는 검증 객체를 가져온다.
    const validation = require('../app/dist/recovery-host.cjs').builtLanRecoveryValidation();
    // 오류를 일으키기 전 LAN 복구 체크포인트이며 뒤의 결과와 비교하는 기준이다.
    const first = readLanRecoveryCheckpoint(native); assert.equal(first.kind, 'LanMods');
    const nativeStamp = fs.statSync(native).mtimeMs; // 오류 metadata 갱신 중 Native 파일의 실제 재작성 여부도 확인한다.
    const capsule = decodeLanRecoveryCapsule(first.capsule, validation); assert.deepEqual(capsule.faultedIds, []);
    report.started = await page.evaluate(async () => {
        const app = window.netstorm, context = app.platform.extensions.invoke('network.client', () => null, app).lanBattleContext();
        window.__lanModOriginalBattle = context.modBattle; // 관찰용 당시 owner만 보유하며 현재 전투/Ready/오류 값을 변경하지 않는다.
        // 다음 설치본은 현재 고정 VM/구성을 바꾸지 않고, 이전 원문의 오류가 새 설치본을 끄지도 못해야 한다.
        const pkg = { format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.lan-view', name: 'Next LAN view', version: '2.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': "export default function(api){api.on('sessionStart',()=>api.log('info','wrong-next-package'));}" } };
        await app._mods.store.install(JSON.stringify(pkg), { replace: true }); await app._mods.store.setEnabled(pkg.manifest.id, true);
        return { guide: app._clientGuide.current(), seed: context.modBattle.seed(), battleId: context.battleId, known: app._clientGameplay.player.playerKnown, node: typeof window.process, require: typeof window.require };
    });
    assert.equal(report.started.guide, null); assert.equal(report.started.known, 1); assert.equal(report.started.seed, capsule.seed); assert.equal(report.started.battleId, capsule.battleId);
    assert.equal(report.started.node, 'undefined'); assert.equal(report.started.require, 'undefined');
    if (terminal) {
        for (let attempt = 0; attempt < 100 && !report.logs.some(line => line.includes('lan-tick:2')); attempt++) await page.waitForTimeout(50); // 실제 VM이 활성인 두 tick 뒤에 종료/초기화한다.
        assert.ok(report.logs.some(line => line.includes('lan-tick:2')));
        report.next = await page.evaluate(() => window.netstorm._mods.store.list());
        await page.screenshot({ path: path.join(output, reset ? 'BeforeReset.png' : 'BeforeQuit.png') });
        await closeApplication(reset);
        assert.ok(report.warnings.some(line => line.includes('sessionEnd: scriptError: lan-view-end-fault')));
        assert.equal(report.logs.some(line => line.includes('wrong-next-package')), false);
        if (reset) {
            // 초기화 뒤 저장 폴더의 항목 목록과 options.cfg 크기를 확인용으로 기록한다.
            const saves = path.join(user, 'Saves'); report.resetResult = { entries: fs.readdirSync(saves), configBytes: fs.statSync(path.join(saves, 'options.cfg')).size };
            assert.deepEqual(report.resetResult.entries, ['options.cfg']); assert.equal(report.resetResult.configBytes, 0); assert.equal(fs.existsSync(native), false);
            report.capsule = { deleted: true, originalBattleId: capsule.battleId, originalSeed: capsule.seed };
        } else {
            // MOD 오류를 처리한 뒤의 LAN 복구 체크포인트를 다시 읽는다.
            const after = readLanRecoveryCheckpoint(native); assert.equal(after.kind, 'LanMods');
            // 갱신된 체크포인트의 캡슐을 해독해 오류 MOD 기록과 전투 정보를 확인한다.
            const changed = decodeLanRecoveryCapsule(after.capsule, validation);
            assert.deepEqual(changed.faultedIds, ['test.lan-view']); assert.equal(changed.battleId, capsule.battleId); assert.equal(changed.seed, capsule.seed); assert.equal(changed.frozen.config.sha256, capsule.frozen.config.sha256); assert.deepEqual(changed.routes.entries(), capsule.routes.entries());
            assert.deepEqual(after.nativeImage, first.nativeImage); assert.equal(fs.statSync(native).mtimeMs, nativeStamp);
            report.native = { bytes: after.nativeImage.length, mtimeMs: nativeStamp }; report.capsule = { battleId: changed.battleId, seed: changed.seed, faultedIds: changed.faultedIds, configSha256: changed.frozen.config.sha256 };
            // 저장소에 남은 MOD 목록을 읽어 다음 판본이 켜진 상태로 보존됐는지 확인한다.
            const saved = JSON.parse(new OptionsFileStore(user).getItem('netstorm.mods.v0')); assert.equal(saved.mods[0].enabled, true); assert.equal(JSON.parse(saved.mods[0].package).manifest.version, '2.0.0');
            report.savedNext = { enabled: saved.mods[0].enabled, version: JSON.parse(saved.mods[0].package).manifest.version };
        }
    } else {
        if (leave) {
            for (let attempt = 0; attempt < 100 && !report.logs.some(line => line.includes('lan-tick:2')); attempt++) await page.waitForTimeout(50); // 실제 Worker 두 tick 뒤에만 원래 이탈 입력을 예약한다.
            assert.ok(report.logs.some(line => line.includes('lan-tick:2')));
            await page.evaluate(() => window.netstorm._clientInputQueue.pushCommand(0x020000c5, 2, 2));
            await Promise.race([frameFailure, page.waitForFunction(() => window.netstorm.platform.extensions.invoke('network.client', () => null, window.netstorm).lanBattleContext() === null)]);
            report.retired = await page.evaluate(() => window.__lanModOriginalBattle.diagnostics());
            assert.equal(report.retired.disposed, true); assert.deepEqual(report.retired.faultedIds, ['test.lan-view']);
        } else await page.waitForFunction(() => window.netstorm.platform.extensions.invoke('network.client', () => null, window.netstorm).lanBattleContext().modBattle.faulted().includes('test.lan-view'));
        await page.evaluate(() => window.netstorm._mods.whenIdle());
        // MOD 작업이 끝난 뒤의 체크포인트와 해독한 캡슐을 함께 읽는다.
        const after = readLanRecoveryCheckpoint(native), changed = decodeLanRecoveryCapsule(after.capsule, validation);
        assert.equal(after.kind, 'LanMods');
        if (!leave) { assert.deepEqual(after.nativeImage, first.nativeImage); assert.equal(fs.statSync(native).mtimeMs, nativeStamp); }
        report.native = { bytes: after.nativeImage.length, beforeMtimeMs: nativeStamp, afterMtimeMs: fs.statSync(native).mtimeMs }; // 메뉴 정리의 원래 Native 저장은 허용하고 캡슐과 함께 검증한다.
        assert.deepEqual(changed.faultedIds, ['test.lan-view']); assert.equal(changed.seed, capsule.seed); assert.equal(changed.frozen.config.sha256, capsule.frozen.config.sha256); assert.deepEqual(changed.routes.entries(), capsule.routes.entries());
        report.next = await page.evaluate(() => window.netstorm._mods.store.list()); assert.equal(report.next[0].manifest.version, '2.0.0'); assert.equal(report.next[0].enabled, true);
        assert.ok(report.logs.some(line => line.includes('lan-start:LAN'))); assert.ok(report.logs.some(line => line.includes(leave ? 'lan-tick:2' : 'lan-tick:3'))); assert.equal(report.logs.some(line => line.includes('wrong-next-package')), false);
        report.capsule = { battleId: changed.battleId, seed: changed.seed, faultedIds: changed.faultedIds, configSha256: changed.frozen.config.sha256 };
        await page.screenshot({ path: path.join(output, 'LanModFault.png') });
        await closeApplication(false);
    }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []); report.ok = true;
    console.log(JSON.stringify({ started: report.started, capsule: report.capsule, exit: report.exit }));
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1; console.error(report.failure);
    if (page && !page.isClosed()) report.debug = await page.evaluate(() => {
        const app = window.netstorm, root = app._clientGump;
        return { sizes: window.__lanViewSizes, blocks: app._clientLocal.blocks().map(value => [...value]), logical: [app._layout.logicalWidth, app._layout.logicalHeight], guide: Boolean(app._clientGuide.current()), world: Boolean(app._campaignWorld), connecting: app._campaignWorld?.connecting, nodes: [...root.createState().entries].filter(Boolean).map(value => { const n = root.node(value); return { token: value, type: n?.constructor.name, vt: n?.vtable, x: n?.x, y: n?.y, width: n?.width, height: n?.height, baseWidth: n?.baseWidth, baseHeight: n?.baseHeight, flags: n?.flags, align: n?.alignFlags }; }).filter(n => n.vt === 0x50d51c), minimum: app._gameData.get('minBattlePlayers') };
    }).catch(() => null);
    if (page && !page.isClosed()) await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {});
} finally {
    if (child && child.exitCode === null && child.signalCode === null) {
        report.cleanup = '실패 뒤 자기 창 정상 닫기';
        // 실패 뒤 정리에 쓸 자식 앱의 실제 창 정보이며, 읽지 못하면 null이다.
        const identity = await readNativeTestWindow(child).catch(() => null);
        if (identity?.running && identity.handle !== '0') await closeNativeTestWindow(child, identity).catch(() => {});
        await new Promise(resolve => setTimeout(resolve, 2000));
        if (child.exitCode === null && child.signalCode === null) { report.cleanup = '실패 뒤 자기 프로세스 강제 반납(성공 아님)'; child.kill(); }
    }
    await browser?.close().catch(() => {});
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
}
