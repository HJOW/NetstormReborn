// 전투 저장 hooks 결선(e2c3c)을 실제 제품 프레임·전송·파일로 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1869)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import { MessageChannel } from 'node:worker_threads';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { createElectronPlatform } from '../src/platform/game-platform.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { ClientLanRecovery } from '../src/network/client-lan-recovery.js';
import { readLanRecoveryCheckpoint, lanRecoveryDigest, decodeLanRecoveryRecord } from '../src/network/lan-recovery-store.js';
import { decodeLanRecoveryCapsule } from '../src/network/mod-lan-recovery-capsule.js'; // 실제 LAN 광고 경로가 기록된 캡슐도 함께 검증한다.
import { acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { AppState } from '../../webpj/www/netstorm.js';
import { ModGameHost } from '../../webpj/www/modding/mod-game-host.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
// CommonJS 모듈인 LAN 소켓 세션, 저장 상태 파일, acorn 파서를 불러온다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { SavedStateFile } = require('../main/saved-state-file.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node MessageChannel 사건의 data만 Electron과 같은 외형으로 전달한다.
function mainPort(port) { const listeners = new Map(); return { on: (name, fn) => { const wrapped = name === 'message' ? (data) => fn({ data }) : fn; listeners.set(fn, wrapped); port.on(name, wrapped); }, off: (name, fn) => port.off(name, listeners.get(fn)), start: () => port.start(), postMessage: (value) => port.postMessage(value), close: () => port.close() }; }
// 빈 구성도 실제 검증 관리자를 거치며 guest 실행은 선택하지 않는다.
function manager(t, app) { const values = new Map(), store = new ModStore({ storage: { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }, validatePackage: text => readModPackage(text, { parse }), }), owner = new ModManager({ store, host: new ModGameHost(app), source: app._modTimeSource, createWorker: () => assert.fail('대기실 고정 중 guest 실행') }); t.after(() => owner.dispose()); return owner; }
// 실제 복구 Client 공장을 주입한 제품 장면이다. Native 파일 경로는 같은 사용자 저장 장치 경로를 쓴다.
function scene(t, subscriber = 12345) {
    const io = editorFileIpcScene(t), savedState = new SavedStateFile(io.metadataRoot);
    let finish;
    t.after(() => { try { savedState.dispose(); } catch { void 0; } finish?.(); });
    // 제품 Client의 복구 owner가 같은 Native 경로로 실제 세션을 열게 한다. 읽기는 저장 결선에서 쓰지 않는다.
    const createLanRecovery = () => new ClientLanRecovery({ nativeFile: savedState.path() });
    const requests = [], results = [], unused = () => { throw new Error('이 일반 Fort 검사에서 선택하지 않은 OS/네트워크'); };
    const host = { ...io.host, screenMode: undefined, savedState, createLanRecovery, editorCatalog: { list: (input) => { requests.push({ ...input }); const value = io.device.list(input); results.push(value); return value; }, needsImport: () => io.device.needsImport(), startImport: (input) => io.device.startImport(input), stepImport: () => io.device.stepImport(), cancelImport: () => io.device.cancelImport() }, storage: { getItem: unused, setItem: unused, removeItem: unused }, resetAll: unused, quit: unused, display: { read: () => ({ width: 1280, height: 720 }), apply: unused }, lan: { open: unused }, rootServers: { load: unused, save: unused }, packetRecord: { open: unused, write: unused, close: unused } };
    const platform = { ...createElectronPlatform(host), createColorMapFiles: () => new MemoryColorMapFiles() };
    const native = netstormEditorClientScene(t, { platform }), app = native.app, sessions = [];
    app._mods = manager(t, app);
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280; app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => {} }); app._root.appendChild = () => {};
    const listeners = new Map(), view = { crypto: globalThis.crypto, location: { origin: 'netstorm-app://game' }, addEventListener: (name, listener) => { if (!listeners.has(name)) listeners.set(name, new Set()); listeners.get(name).add(listener); }, removeEventListener: (name, listener) => listeners.get(name)?.delete(listener), requestAnimationFrame: (callback) => setImmediate(() => callback(performance.now())) };
    app._root.ownerDocument.defaultView = view;
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 });
    // 게임이 LAN 포트를 열면 MessageChannel과 메인 세션을 잇는 대역을 설치한다.
    host.lan.open = async token => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of listeners.get('message') ?? []) listener({ source: view, origin: view.location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); };
    finish = async () => { await Promise.all(sessions.map(session => session.dispose())); };
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', subscriber); app._gameData.set('newFort', 'Default'); app._gameData.set('handle', 'StateSix'); app._clientLocal.state().phase[0] = 3;
    const network = app.platform.extensions.invoke('client.ready', () => assert.fail('실제 Client 준비 미연결'), app);
    assert.equal(typeof network.lanRecovery, 'function');
    return { ...io, ...native, host, network, savedState, requests, results, listeners, poll: () => app.platform.extensions.invoke('state.poll', () => assert.fail('실제 State Poll 미연결'), app), finish: async () => { await app.platform.extensions.invoke('client.dispose', () => {}, app); await finish(); } };
}
// 실제 메뉴 Connect 선택/Host/Start와 OS ACK를 통해 자동 Poll의 Promise를 받는다.
async function startFromMenu(s) {
    const app = s.app; app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll(); acceptPlayerName(app, 'GeneralOwner');
    // 로비 포트와 다른 게임 포트를 고를 때까지 다시 고른다.
    const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
    app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
    app._runScriptCommand({ name: 'Connect', argument: '1' }); app._runCampaignInputFrame();
    app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '2' }); app._runCampaignInputFrame();
    await untilLobby(async () => { app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); return app._mainMenu.dialog?.buttons?.some(button => button.command.argument === '5'); });
    app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); app._runCampaignInputFrame();
    let pending;
    await untilLobby(async () => { app._gameClock.captureFrame(); const value = s.poll(); if (value?.then) pending = value; else await s.network.pumpState(); return Boolean(pending); });
    assert.equal(typeof pending.then, 'function'); await pending; return app._campaignWorld;
}

test('전투 저장 hooks는 Native 976바이트와 완료 기록을 함께 게시한다', { timeout: 180000 }, async t => {
    const s = await scene(t), app = s.app; let failure, cleanupFailure;
    try {
        app._state = AppState.MAIN_MENU;
        await startFromMenu(s); app._gameData.setInt('minBattlePlayers', 1);
        app._clientInputQueue.pushCommand(0x020000f5, 0, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 강제 시작'), app);
        // 로컬 접속이 준비될 때까지 최대 400번 접속 상태와 타이머를 진행시킨다.
        for (let count = 0; count < 400 && !app._campaignWorld.session().localConnectionReady(); count += 1) { app._gameClock.captureFrame(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
        assert.equal(app._campaignWorld.session().localConnectionReady(), true);
        assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app), true);
        const file = s.host.savedState.path();
        try { fs.rmSync(file); } catch { void 0; }
        // 이전 실행에서 남은 복구 기록 파일들을 지운다.
        for (const suffix of ['.lan', '.lan.next', '.lan.prev']) try { fs.rmSync(file + suffix); } catch { void 0; }
        const local = app._clientLocal;
        local.reconnectSaveEnd().value = 0;
        const before = app._gameClock.wallSeconds();
        app._runCampaignKernelFrame();
        assert.equal(fs.existsSync(file), true);
        const bytes = fs.readFileSync(file); assert.equal(bytes.length, 976); assert.equal(bytes.readUInt32LE(0), 0x0a004e);
        assert.ok(local.reconnectSaveEnd().value >= before + 10);
        const checkpoint = readLanRecoveryCheckpoint(file);
        assert.equal(checkpoint.kind, 'LanEmpty');
        assert.equal(checkpoint.nativeImage.length, 976);
        assert.deepEqual(checkpoint.nativeImage, new Uint8Array(bytes));
        const record = decodeLanRecoveryRecord(fs.readFileSync(file + '.lan'));
        assert.deepEqual(record.nativeHash, lanRecoveryDigest(new Uint8Array(bytes)));
        const capsule = decodeLanRecoveryCapsule(checkpoint.capsule), context = s.network.lanBattleContext();
        assert.equal(capsule.battleId, context.battleId); assert.equal(capsule.seed, 0);
        assert.deepEqual(capsule.routes.entries(), context.routes.entries()); assert.equal(capsule.frozen.packages.length, 0);
        const stamp = fs.statSync(file).mtimeMs, deadline = local.reconnectSaveEnd().value;
        app._runCampaignKernelFrame();
        assert.equal(local.reconnectSaveEnd().value, deadline);
        assert.equal(fs.statSync(file).mtimeMs, stamp);
        assert.equal(readLanRecoveryCheckpoint(file).kind, 'LanEmpty');
    } catch (error) { failure = error; }
    finally { try { await s.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

test('쓰기 실패는 pending 기록을 보존하고 완료 게시를 건너뛴다', { timeout: 180000 }, async t => {
    const s = await scene(t), app = s.app; let failure, cleanupFailure;
    const device = s.host.savedState, originalWrite = device.write.bind(device);
    try {
        app._state = AppState.MAIN_MENU;
        await startFromMenu(s); app._gameData.setInt('minBattlePlayers', 1);
        app._clientInputQueue.pushCommand(0x020000f5, 0, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 강제 시작'), app);
        // 로컬 접속이 준비될 때까지 최대 400번 접속 상태와 타이머를 진행시킨다.
        for (let count = 0; count < 400 && !app._campaignWorld.session().localConnectionReady(); count += 1) { app._gameClock.captureFrame(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
        assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app), true);
        const file = s.host.savedState.path();
        const local = app._clientLocal;
        local.reconnectSaveEnd().value = 0;
        device.write = () => 0;
        app._runCampaignKernelFrame();
        device.write = originalWrite;
        const checkpoint = readLanRecoveryCheckpoint(file);
        assert.equal(checkpoint.kind, 'Blocked');
        assert.match(checkpoint.error, /pending/);
    } catch (error) { failure = error; }
    finally { try { device.write = originalWrite; } catch { void 0; } try { await s.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});
