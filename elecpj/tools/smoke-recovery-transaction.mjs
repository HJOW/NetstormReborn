// 빌드된 Electron renderer의 실제 복구 대리/FILE/메인 거래를 독립 사용자 홈에서 검사한다. 게임 World/승리 상태는 만들지 않는다.
// 사용: node elecpj/tools/smoke-recovery-transaction.mjs 새결과폴더. AGENTS 실제 창 실행 규칙을 적용한다.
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
import { readLanRecoveryCheckpoint, writeLanRecoveryRecord, lanRecoveryDigest, LAN_RECOVERY_KINDS } from '../src/network/lan-recovery-store.js';
import { decodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js'; // 시험 결과도 메인과 같은 정적 codec으로 대조한다.

// 실제 설치된 Electron과 동일한 preload/main을 사용한다. 사용자/원본 자료는 이 새 결과 폴더 밖에서 바꾸지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(import.meta.url), { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright'), { OptionsFileStore } = require('../main/options-file-store.js');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'recovery-transaction-' + Date.now())), user = path.join(output, 'UserData'), native = path.join(user, 'Saves', '!state.dat');
const report = { output, errors: [], consoleErrors: [], external: [], ok: false }; // 화면/OS 반납·실제 파일 결과만 기록한다.
let child, browser, page; // 실패 시에도 이 시험이 직접 연 실제 프로세스만 반납한다.
if (fs.existsSync(output)) throw new Error('새 복구 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0, language: 1 } }));

// 실제 CPP 호환 Native 구조의 독립 파일 시험 입력이다. 게임 상태 성공값을 주입하는 자료가 아니다.
const image = new Uint8Array(976), view = new DataView(image.buffer); view.setUint32(0, 0xa004e, true); view.setUint32(260, 1, true);
for (let owner = 1; owner <= 8; owner++) view.setUint32(272 + (owner - 1) * 86, owner, true); // 원문 Player8행 순서를 지킨다.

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
    page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
    await enterMainMenu(page);
    report.window = await readNativeTestWindow(child); assert.ok(report.window.running && report.window.handle !== '0');
    report.saved = await page.evaluate(bytes => {
        const app = window.netstorm, network = app.platform.extensions.invoke('network.client', () => { throw new Error('현재 제품 Client 없음'); }, app), recovery = network.lanRecovery();
        const lease = recovery.newSession(), hooks = lease.hooks({ fileNames: network.client().files().fileNameOwner(), device: window.netstormHost.savedState, currentFort: () => app._clientFort.currentBytes() }).hooks;
        window.__recoveryTransactionProbe = { network, recovery, lease, hooks }; // 같은 실제 lease의 늦은 callback만 다음 단계에서 다시 사용한다.
        hooks.observationBegin();
        try { hooks.open(2, 1); const image = Uint8Array.from(bytes); for (let offset = 0; offset < image.length; offset += 256) hooks.write(image.subarray(offset, offset + 256), -1); hooks.close(); hooks.observationEnd(true); } // 기존 FILE의 요청 상한을 지킨다.
        catch (error) { hooks.observationEnd(false); throw error; }
        recovery.readSaved();
        return { real: network.hasRealLanRecovery(), kind: recovery.kind, rejected: recovery.rejected(), restoreOwner: app._clientLocal.restoreOwner().value, node: typeof window.process, require: typeof window.require, world: Boolean(app._campaignWorld) };
    }, [...image]);
    assert.deepEqual(report.saved, { real: true, kind: 'Ordinary', rejected: false, restoreOwner: 1, node: 'undefined', require: 'undefined', world: false });
    assert.equal(readLanRecoveryCheckpoint(native).kind, 'Ordinary'); assert.deepEqual(fs.readFileSync(native), Buffer.from(image));
    report.deleted = await page.evaluate(() => {
        const app = window.netstorm, { network, recovery, lease, hooks } = window.__recoveryTransactionProbe;
        lease.retire();
        const result = network.deleteSavedStateCheckpoint(network.client().files().fileNameOwner(), window.netstormHost.savedState);
        let refused = false; hooks.observationBegin();
        try { hooks.open(2, 1); } catch { refused = true; } finally { hooks.observationEnd(false); }
        return { result, refused, exists: window.netstormHost.savedState.exists(), diagnostics: recovery.diagnostics(), world: Boolean(app._campaignWorld) };
    });
    assert.equal(report.deleted.result, 0); assert.equal(report.deleted.refused, true); assert.equal(report.deleted.exists, 0); assert.equal(report.deleted.world, false);
    assert.equal(readLanRecoveryCheckpoint(native).kind, 'Absent'); assert.equal(fs.existsSync(native + '.lan.lock'), false);
    // 선택한 캡슐 fixture는 main/renderer의 정적 재검증 뒤 실제 새 lease에서 다시 저장·refresh한다. 관리 목록/World는 만들지 않는다.
    if (process.argv[3]) {
        // 명령줄로 받은 LAN 복구 캡슐 fixture 파일의 바이트이다.
        const capsule = new Uint8Array(fs.readFileSync(path.resolve(process.argv[3])));
        fs.writeFileSync(native, image);
        writeLanRecoveryRecord(native, { kind: LAN_RECOVERY_KINDS.LanMods, nonce: new Uint8Array(16).fill(1), nativeBytes: image.length, nativeHash: lanRecoveryDigest(image), capsule });
        report.captured = await page.evaluate(bytes => {
            const app = window.netstorm, { network, recovery } = window.__recoveryTransactionProbe;
            recovery.readSaved(); const prepared = recovery.prepared;
            if (!prepared || recovery.rejected()) throw new Error('실제 빌드의 MOD 복구 정적 검증 실패');
            let faults = [...prepared.faultedIds];
            const lease = recovery.newSession(() => ({ routes: prepared.routes, frozen: prepared.frozen, battleId: prepared.battleId, seed: prepared.seed, faultedIds: faults }));
            const hooks = lease.hooks({ fileNames: network.client().files().fileNameOwner(), device: window.netstormHost.savedState, currentFort: () => app._clientFort.currentBytes() }).hooks;
            hooks.observationBegin();
            try { hooks.open(2, 1); const image = Uint8Array.from(bytes); for (let offset = 0; offset < image.length; offset += 256) hooks.write(image.subarray(offset, offset + 256), -1); hooks.close(); hooks.observationEnd(true); } // 기존 Native FILE의 순차 요청 상한을 지킨다.
            catch (error) { hooks.observationEnd(false); throw error; }
            const entry = prepared.frozen.packages[0]; faults = [entry.id ?? entry.package.manifest.id];
            const refreshed = lease.refresh(); lease.retire();
            return { kind: recovery.kind, battleId: prepared.battleId, seed: prepared.seed, packages: prepared.frozen.packages.length, faultedIds: faults, refreshed, world: Boolean(app._campaignWorld) };
        }, [...image]);
        // 렌더러 거래 뒤의 체크포인트를 읽어 LAN MOD 형식인지 확인한다.
        const back = readLanRecoveryCheckpoint(native); assert.equal(back.kind, 'LanMods'); assert.equal(report.captured.refreshed, true); assert.equal(report.captured.world, false);
        // 입력 캡슐과 갱신된 캡슐을 해독해 전투 번호와 설정이 보존됐는지 비교한다.
        const validation = require('../app/dist/recovery-host.cjs').builtLanRecoveryValidation(), before = decodeLanRecoveryCapsule(capsule, validation), after = decodeLanRecoveryCapsule(back.capsule, validation);
        assert.equal(after.battleId, before.battleId); assert.equal(after.seed, before.seed); assert.equal(after.frozen.config.sha256, before.frozen.config.sha256); assert.deepEqual(after.routes.entries(), before.routes.entries()); assert.deepEqual(after.faultedIds, report.captured.faultedIds);
        assert.deepEqual(fs.readFileSync(native), Buffer.from(image)); assert.equal(fs.existsSync(native + '.lan.lock'), false);
    }
    await page.screenshot({ path: path.join(output, 'MainMenu.png') });
    // 앱의 종료 사건을 기다릴 약속과 종료에 걸린 시간을 잴 시작 시각이다.
    const exited = once(child, 'exit'), started = performance.now();
    await page.evaluate(() => { delete window.__recoveryTransactionProbe; return window.netstorm.quit(); }).catch(error => { if (!/closed|destroyed/iu.test(error.message)) throw error; });
    // 30초 종료 제한 타이머의 핸들이며 검사 뒤 해제한다.
    let timer;
    // 30초 안에 종료하는지 기다려 종료 코드, 신호, 걸린 시간을 기록한다.
    try { const [code, signal] = await Promise.race([exited, new Promise((resolve, reject) => { timer = setTimeout(() => reject(new Error('복구 시험 정상 종료30초 초과')), 30000); })]); report.exit = { code, signal, milliseconds: performance.now() - started }; assert.equal(code, 0); }
    finally { clearTimeout(timer); }
    assert.deepEqual(report.errors, []); assert.deepEqual(report.consoleErrors, []); assert.deepEqual(report.external, []); report.ok = true;
    console.log(JSON.stringify({ saved: report.saved, deleted: report.deleted.result, captured: report.captured, exit: report.exit }));
} catch (error) {
    report.failure = error.stack ?? String(error); process.exitCode = 1; console.error(report.failure);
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
