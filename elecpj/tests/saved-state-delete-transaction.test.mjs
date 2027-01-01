// 삭제 거래(e2c3d)를 실제 파일·기록·장치로 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1870)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { MessageChannel } from 'node:worker_threads';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { createElectronPlatform } from '../src/platform/game-platform.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { deleteClientSavedState } from '../../webpj/www/editor/client-saved-state-delete.js';
import { ClientLanRecovery } from '../src/network/client-lan-recovery.js';
import { writeLanRecoveryRecord, readLanRecoveryCheckpoint, deleteLanRecoveryCheckpoint, lanRecoveryDigest } from '../src/network/lan-recovery-store.js';
import { acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { AppState } from '../../webpj/www/netstorm.js';
import { ModGameHost } from '../../webpj/www/modding/mod-game-host.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
import { observeSavedStateWrite } from '../../webpj/www/core/raw-saved-state-write.js';
import { cleanupNetstormStateWorld } from '../../webpj/www/core/netstorm-state-world.js';
import { LanRecoveryHostService, makeLanRecoveryHandler } from '../src/host/lan-recovery-service.js';
// CommonJS 모듈인 LAN 소켓 세션, 저장 상태 파일, acorn 파서를 불러온다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { SavedStateFile } = require('../main/saved-state-file.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node MessageChannel 사건의 data만 Electron과 같은 외형으로 전달한다.
function mainPort(port) { const listeners = new Map(); return { on: (name, fn) => { const wrapped = name === 'message' ? (data) => fn({ data }) : fn; listeners.set(fn, wrapped); port.on(name, wrapped); }, off: (name, fn) => { const wrapped = listeners.get(fn); if (wrapped) { port.off(name, wrapped); listeners.delete(fn); } }, start: () => port.start(), postMessage: (value) => port.postMessage(value), close: () => port.close() }; }
// 빈 구성도 실제 검증 관리자를 거치며 guest 실행은 선택하지 않는다.
function manager(t, app) { const values = new Map(), store = new ModStore({ storage: { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }, validatePackage: text => readModPackage(text, { parse }), }), owner = new ModManager({ store, host: new ModGameHost(app), source: app._modTimeSource, createWorker: () => assert.fail('대기 고정 중 guest 실행') }); t.after(() => owner.dispose()); return owner; }

// 이 시험이 만든 절대 임시 경로만 사용한다. 기존 사용자/원본 파일은 사용하지 않는다.
function tempNative(t) {
    const root = fs.mkdtempSync(path.join(path.resolve(os.tmpdir()), 'netstorm-saved-state-delete-'));
    const native = path.join(root, 'Saves', '!state.dat');
    fs.mkdirSync(path.dirname(native), { recursive: true });
    t.after(() => { fs.rmSync(root, { recursive: true, force: true }); });
    return { root, native };
}
// 저장 파일 이름을 다루는 새 RawFileName 객체를 만든다.
function fileNames() { return new RawFileName(); }
// 같은 부모의 미완료 artifact까지 포함한 복구 파일 목록이다.
function artifacts(native) {
    return [native, native + '.lan', native + '.lan.next', native + '.lan.prev'].filter((file) => fs.existsSync(file));
}
// 지정 소유자와 이름을 가진 976바이트 Native 저장 이미지를 만드는 함수이다.
function nativeImage(owner = 1, name = ' fort') {
    const bytes = new Uint8Array(976), view = new DataView(bytes.buffer);
    view.setUint32(0, 0x0a004e, true); view.setUint32(260, owner, true);
    bytes.set(new TextEncoder().encode(name).subarray(0, 200), 4);
    // 8명의 플레이어 번호를 86바이트 간격의 기록에 쓴다.
    for (let player = 1; player <= 8; player += 1) view.setUint32(272 + (player - 1) * 86, player, true);
    return bytes;
}
// 저장 파일의 경로 조회와 삭제만 하는 장치를 만들며, 파일이 없으면 -1을 돌려준다.
function removeDevice(native) {
    return {
        path: () => native,
        remove: () => { try { fs.unlinkSync(native); return 0; } catch (error) { if (error?.code === 'ENOENT') return -1; throw error; } },
    };
}

test('성공 시 Native와 기록을 함께 지우고 retire·clearPrepared를 먼저 호출한다', (t) => {
    const { native } = tempNative(t);
    const image = nativeImage(); fs.writeFileSync(native, Buffer.from(image));
    writeLanRecoveryRecord(native, { kind: 1, nonce: new Uint8Array(16).map((_, index) => index + 1), nativeBytes: 976, nativeHash: lanRecoveryDigest(image), capsule: new Uint8Array(0) });
    assert.deepEqual(artifacts(native).sort(), [native, native + '.lan'].sort());
    const calls = [], names = fileNames(), format = names.format.bind(names), device = removeDevice(native);
    names.format = (...args) => { calls.push('format'); return format(...args); };
    const result = deleteClientSavedState(names, { path: () => { calls.push('path'); return device.path(); }, remove: () => { calls.push('remove'); return device.remove(); } }, {
        deleteCheckpoint: deleteLanRecoveryCheckpoint,
        retireRecovery: () => calls.push('retire'),
        clearPrepared: () => calls.push('clear'),
    });
    assert.equal(result, 0);
    assert.deepEqual(calls, ['retire', 'clear', 'format', 'path', 'remove']);
    assert.deepEqual(artifacts(native), []);
});

test('Native가 남으면 기록도 남긴다', (t) => {
    const { native } = tempNative(t);
    const image = nativeImage(); fs.writeFileSync(native, Buffer.from(image));
    writeLanRecoveryRecord(native, { kind: 1, nonce: new Uint8Array(16).map((_, index) => index + 3), nativeBytes: 976, nativeHash: lanRecoveryDigest(image), capsule: new Uint8Array(0) });
    const result = deleteClientSavedState(fileNames(), removeDevice(native), {
        deleteCheckpoint: (file, remove) => deleteLanRecoveryCheckpoint(file, () => -1),
    });
    assert.equal(result, -1);
    assert.deepEqual(artifacts(native).sort(), [native, native + '.lan'].sort());
    assert.equal(readLanRecoveryCheckpoint(native).kind, 'Ordinary');
});

test('회복 거래가 없으면 원래 직접 삭제를 유지한다', (t) => {
    const { native } = tempNative(t);
    fs.writeFileSync(native, Buffer.from('옛날 단독 저장'));
    assert.equal(deleteClientSavedState(fileNames(), removeDevice(native)), 0);
    assert.deepEqual(artifacts(native), []);
    assert.equal(deleteClientSavedState(fileNames(), removeDevice(native)), -1);
});

test('회복 계약 위반은 삭제 전에 거부한다', (t) => {
    const { native } = tempNative(t);
    fs.writeFileSync(native, Buffer.from('옛날 단독 저장'));
    assert.throws(() => deleteClientSavedState(fileNames(), removeDevice(native), 'checkpoint'), /계약 위반/);
    assert.deepEqual(artifacts(native), [native]);
});

// 실제 복구 거래 장치를 주입한 제품 장면이다. Native 파일 경로는 같은 사용자 저장 장치 경로를 쓴다.
function scene(t, subscriber = 12345, remote = false) {
    const io = editorFileIpcScene(t), savedState = new SavedStateFile(io.metadataRoot);
    let finish;
    t.after(() => { try { savedState.dispose(); } catch { void 0; } finish?.(); });
    const recoveryLeases = []; // 제품 일반 시작이 만든 실제 lease를 보관해 늦은 게시 권한을 관찰한다.
    // 만든 lease를 모아 두는 LAN 복구 객체를 생성해 돌려준다.
    const createLanRecovery = () => {
        const recovery = new ClientLanRecovery({ nativeFile: savedState.path() }), newSession = recovery.newSession.bind(recovery);
        recovery.newSession = (...args) => { const lease = newSession(...args); if (lease) recoveryLeases.push(lease); return lease; };
        return recovery;
    };
    const requests = [], results = [], unused = () => { throw new Error('이 일반 Fort 검사에서 선택하지 않은 OS/네트워크'); };
    const host = { ...io.host, screenMode: undefined, savedState, createLanRecovery, deleteLanRecoveryCheckpoint, editorCatalog: { list: (input) => { requests.push({ ...input }); const value = io.device.list(input); results.push(value); return value; }, needsImport: () => io.device.needsImport(), startImport: (input) => io.device.startImport(input), stepImport: () => io.device.stepImport(), cancelImport: () => io.device.cancelImport() }, storage: { getItem: unused, setItem: unused, removeItem: unused }, resetAll: unused, quit: unused, display: { read: () => ({ width: 1280, height: 720 }), apply: unused }, lan: { open: unused }, rootServers: { load: unused, save: unused }, packetRecord: { open: unused, write: unused, close: unused } };
    if (remote) {
        const service = new LanRecoveryHostService(savedState), handler = makeLanRecoveryHandler({ service, isTrustedSender: () => true });
        delete host.createLanRecovery; delete host.deleteLanRecoveryCheckpoint;
        host.lanRecovery = { request: request => { const event = {}; handler(event, structuredClone(request)); if (!event.returnValue.ok) throw new Error(event.returnValue.error); return structuredClone(event.returnValue.value); } };
        t.after(() => service.dispose());
    }
    const platform = { ...createElectronPlatform(host), createColorMapFiles: () => new MemoryColorMapFiles() };
    const native = netstormEditorClientScene(t, { platform }), app = native.app, sessions = [];
    app._mods = manager(t, app);
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280; app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => {} }); app._root.appendChild = () => {};
    const listeners = new Map(), view = { crypto: globalThis.crypto, location: { origin: 'netstorm-app://game' }, addEventListener: (name, listener) => { if (!listeners.has(name)) listeners.set(name, new Set()); listeners.get(name).add(listener); }, removeEventListener: (name, listener) => listeners.get(name)?.delete(listener), requestAnimationFrame: (callback) => setImmediate(() => callback(performance.now())) };
    app._root.ownerDocument.defaultView = view;
    // 게임이 LAN 포트를 열면 MessageChannel과 메인 세션을 잇는 대역을 설치한다.
    host.lan.open = async token => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of listeners.get('message') ?? []) listener({ source: view, origin: view.location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); };
    finish = async () => { await Promise.all(sessions.map(session => session.dispose())); };
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', subscriber); app._gameData.set('newFort', 'Default'); app._gameData.set('handle', 'StateSix'); app._clientLocal.state().phase[0] = 3;
    const network = app.platform.extensions.invoke('client.ready', () => assert.fail('실제 Client 준비 미연결'), app);
    assert.equal(typeof network.deleteSavedStateCheckpoint, 'function');
    return { ...io, ...native, host, network, savedState, recoveryLeases, requests, results, listeners, poll: () => app.platform.extensions.invoke('state.poll', () => assert.fail('실제 State Poll 미연결'), app), finish: async () => { await app.platform.extensions.invoke('client.dispose', () => {}, app); await finish(); } };
}

test('출하 IPC 경로의 제품 World는 실제 LanEmpty 저장·Native 읽기·삭제를 수행한다', { timeout: 180000 }, async t => {
    const s = scene(t, 12345, true), app = s.app;
    try {
        app._state = AppState.MAIN_MENU; await startFromMenu(s); app._gameData.setInt('minBattlePlayers', 1);
        app._clientInputQueue.pushCommand(0x020000f5, 0, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 강제 시작'), app);
        for (let count = 0; count < 400 && !app._campaignWorld.session().localConnectionReady(); count += 1) { app._gameClock.captureFrame(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); } // 실제 ACK/Ready까지 기다리고 임의 상태를 쓰지 않는다.
        assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app), true);
        app._clientLocal.reconnectSaveEnd().value = 0; app._runCampaignKernelFrame();
        const native = s.savedState.path(), recovery = s.network.lanRecovery();
        assert.equal(s.network.hasRealLanRecovery(), true); assert.equal(readLanRecoveryCheckpoint(native).kind, 'LanEmpty');
        const savedOwner = fs.readFileSync(native).readUInt32LE(260); app._clientLocal.restoreOwner().value = 8;
        recovery.readSaved(); assert.equal(recovery.kind, 'LanEmpty'); assert.equal(recovery.rejected(), false);
        assert.equal(app._clientLocal.restoreOwner().value, savedOwner);
        assert.equal(s.network.deleteSavedStateCheckpoint(new RawFileName(), s.savedState), 0); assert.deepEqual(artifacts(native), []);
    } finally { await s.finish(); }
});

test('출하 복구 IPC의 Session 실패를 Legacy 파일 쓰기로 우회하지 않는다', { timeout: 180000 }, async t => {
    const s = scene(t, 12345, true), request = s.host.lanRecovery.request;
    s.host.lanRecovery.request = value => { if (value.op === 'newSession') throw new Error('실제 IPC Session 거절'); return request(value); };
    try {
        s.app._state = AppState.MAIN_MENU;
        await assert.rejects(() => startFromMenu(s), /IPC Session 거절/);
        assert.equal(s.app._campaignWorld, null); assert.equal(fs.existsSync(s.savedState.path() + '.lan'), false);
    } finally { await s.finish(); }
});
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

test('제품 전투 저장 뒤 삭제 거래는 Native와 기록을 함께 지운다', { timeout: 180000 }, async t => {
    const s = await scene(t), app = s.app; let failure, cleanupFailure;
    try {
        app._state = AppState.MAIN_MENU;
        await startFromMenu(s); app._gameData.setInt('minBattlePlayers', 1);
        app._clientInputQueue.pushCommand(0x020000f5, 0, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 강제 시작'), app);
        // 로컬 접속이 준비될 때까지 최대 400번 접속 상태와 타이머를 진행시킨다.
        for (let count = 0; count < 400 && !app._campaignWorld.session().localConnectionReady(); count += 1) { app._gameClock.captureFrame(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
        assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app), true);
        const file = s.host.savedState.path();
        try { fs.rmSync(file); } catch { void 0; }
        // 이전 실행에서 남은 복구 기록 파일들을 지운다.
        for (const suffix of ['.lan', '.lan.next', '.lan.prev']) try { fs.rmSync(file + suffix); } catch { void 0; }
        app._clientLocal.reconnectSaveEnd().value = 0;
        app._runCampaignKernelFrame();
        assert.equal(fs.existsSync(file), true);
        assert.equal(readLanRecoveryCheckpoint(file).kind, 'LanEmpty');
        assert.notEqual(s.network.existingLanRecovery(), null);
        const lease = s.recoveryLeases.at(-1), hooks = lease.hooks({ fileNames: new RawFileName(), device: s.savedState, currentFort: () => app._clientFort.currentBytes() }).hooks;
        assert.equal(lease.retired, false);
        const remove = s.host.savedState.remove.bind(s.host.savedState); // 삭제 장치 진입 시점에도 이미 게시 권한이 닫혔는지 본다.
        s.host.savedState.remove = () => { assert.equal(lease.retired, true); return remove(); };
        const result = s.network.deleteSavedStateCheckpoint(new RawFileName(), s.host.savedState);
        assert.equal(result, 0);
        assert.deepEqual([file, file + '.lan', file + '.lan.next', file + '.lan.prev'].filter((name) => fs.existsSync(name)), []);
        observeSavedStateWrite(hooks, () => { hooks.open(2, 1); hooks.write(nativeImage(), -1); hooks.close(); });
        assert.equal(lease.refresh(), false);
        assert.deepEqual(artifacts(file), []); // 삭제 전 빌린 callback도 Native·기록 파일을 다시 만들 수 없다.
    } catch (error) { failure = error; }
    finally { try { await s.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

// 실제 일반 World의 State 정리와 앱 종료가 MOD 종료 뒤 lease를 닫는지 각각 관찰한다.
for (const mode of ['state', 'world', 'client']) {
    test(`제품 ${mode} 반납은 MOD 종료 뒤 실제 lease의 늦은 게시를 거부한다`, { timeout: 180000 }, async t => {
        const s = scene(t), app = s.app;
        try {
            app._state = AppState.MAIN_MENU;
            await startFromMenu(s);
            const lease = s.recoveryLeases.at(-1), calls = [], retire = lease.retire.bind(lease), end = app._mods.end.bind(app._mods);
            const hooks = lease.hooks({ fileNames: new RawFileName(), device: s.savedState, currentFort: () => app._clientFort.currentBytes() }).hooks;
            lease.retire = () => { calls.push('retire'); retire(); };
            app._mods.end = (...args) => { calls.push('end'); return end(...args); };
            if (mode === 'state') cleanupNetstormStateWorld(app, 0);
            else if (mode === 'world') app._releaseCampaignWorld();
            else await s.finish();
            assert.equal(lease.retired, true);
            assert.ok(calls.indexOf('end') < calls.indexOf('retire'));
            const before = artifacts(s.savedState.path());
            observeSavedStateWrite(hooks, () => { hooks.open(2, 1); hooks.write(nativeImage(), -1); hooks.close(); });
            assert.deepEqual(artifacts(s.savedState.path()), before);
            assert.equal(lease.refresh(), false);
        } finally { await s.finish(); }
    });
}
