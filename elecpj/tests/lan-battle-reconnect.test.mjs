// 끊김 감시→서버 장애 저장→재접속 읽기→takeover 인계를 한 프로세스 두 Client로 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1874)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import { MessageChannel } from 'node:worker_threads';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { createElectronPlatform } from '../src/platform/game-platform.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { makeClientSavedStateReader } from '../src/editor/client-saved-state-reader.js';
import { ClientLanRecovery } from '../src/network/client-lan-recovery.js';
import { deleteLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { AppState } from '../../webpj/www/netstorm.js';
import { ModGameHost } from '../../webpj/www/modding/mod-game-host.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
import { requestLanBattleReconnect, pollLanBattleReconnect } from '../src/network/netstorm-lan-reconnect.js';
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { SavedStateFile } = require('../main/saved-state-file.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node MessageChannel 사건의 data만 Electron과 같은 외형으로 전달한다.
function mainPort(port) { const listeners = new Map(); return { on: (name, fn) => { const wrapped = name === 'message' ? (data) => fn({ data }) : fn; listeners.set(fn, wrapped); port.on(name, wrapped); }, off: (name, fn) => { const wrapped = listeners.get(fn); if (wrapped) { port.off(name, wrapped); listeners.delete(fn); } }, start: () => port.start(), postMessage: (value) => port.postMessage(value), close: () => port.close() }; }
// 빈 구성도 실제 검증 관리자를 거치며 guest 실행은 선택하지 않는다.
function manager(t, app) { const values = new Map(), store = new ModStore({ storage: { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }, validatePackage: text => readModPackage(text, { parse }), }), owner = new ModManager({ store, host: new ModGameHost(app), source: app._modTimeSource, createWorker: () => assert.fail('대기 고정 중 guest 실행') }); t.after(() => owner.dispose()); return owner; }
// 실제 복구 거래 장치를 주입한 제품 장면이다. Native 파일 경로는 같은 사용자 저장 장치 경로를 쓴다. reader는 장면 조립 뒤에 연결한다.
function scene(t, subscriber = 12345, options = {}) {
    const io = editorFileIpcScene(t), savedState = new SavedStateFile(io.metadataRoot);
    let finish, reader = null;
    t.after(() => { try { savedState.dispose(); } catch { void 0; } finish?.(); });
    const createLanRecovery = () => new ClientLanRecovery({ nativeFile: savedState.path(), readLegacy: () => reader.read(), readImage: (image) => reader.readImage(image) });
    const requests = [], results = [], unused = () => { throw new Error('이 일반 Fort 검사에서 선택하지 않은 OS/네트워크'); };
    const host = { ...io.host, screenMode: undefined, savedState, createLanRecovery, deleteLanRecoveryCheckpoint, editorCatalog: { list: (input) => { requests.push({ ...input }); const value = io.device.list(input); results.push(value); return value; }, needsImport: () => io.device.needsImport(), startImport: (input) => io.device.startImport(input), stepImport: () => io.device.stepImport(), cancelImport: () => io.device.cancelImport() }, storage: { getItem: unused, setItem: unused, removeItem: unused }, resetAll: unused, quit: unused, display: { read: () => ({ width: 1280, height: 720 }), apply: unused }, lan: { open: unused }, rootServers: { load: unused, save: unused }, packetRecord: { open: unused, write: unused, close: unused } };
    const platform = { ...createElectronPlatform(host), createColorMapFiles: () => new MemoryColorMapFiles() };
    const native = netstormEditorClientScene(t, { platform, ...options }), app = native.app, sessions = [];
    app._mods = manager(t, app);
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280; app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => {} }); app._root.appendChild = () => {};
    const listeners = new Map(), view = { crypto: globalThis.crypto, location: { origin: 'netstorm-app://game' }, addEventListener: (name, listener) => { if (!listeners.has(name)) listeners.set(name, new Set()); listeners.get(name).add(listener); }, removeEventListener: (name, listener) => listeners.get(name)?.delete(listener), requestAnimationFrame: (callback) => setImmediate(() => callback(performance.now())) };
    app._root.ownerDocument.defaultView = view;
    host.lan.open = async token => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of listeners.get('message') ?? []) listener({ source: view, origin: view.location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); };
    finish = async () => { await Promise.all(sessions.map(session => session.dispose())); };
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', subscriber); app._gameData.set('newFort', 'Default'); app._gameData.set('handle', 'StateSix'); app._clientLocal.state().phase[0] = 3;
    const network = app.platform.extensions.invoke('client.ready', () => assert.fail('실제 Client 준비 미연결'), app);
    reader = makeClientSavedStateReader({ local: app._clientLocal, coreData: app._clientCoreData, players: app._clientPlayers, fort: app._clientFort, gameplay: app._clientGameplay, fileNames: new RawFileName(), device: savedState });
    return { ...io, ...native, host, network, savedState, requests, results, listeners, poll: () => app.platform.extensions.invoke('state.poll', () => assert.fail('실제 State Poll 미연결'), app), finish: async () => { await app.platform.extensions.invoke('client.dispose', () => {}, app); await finish(); } };
}
// 두 실제 앱을 같은 대기실에 입장시키고 Host Start 뒤 양쪽 World를 준비한다. peerOnlyReady가 참이면 peer Ready까지만 진행한다.
async function twoBattle(t, peerOnlyReady = false) {
    const host = await scene(t, 12345), peer = await scene(t, 12346, { nativeClientDevices: true }), scenes = [host, peer];
    // 두 Client가 실제 일반 Fort 상태에 들어간 뒤 같은 대기실을 연다.
    for (const s of scenes) {
        s.app._state = AppState.MAIN_MENU;
        s.app._runScriptCommand({ name: 'Connect', argument: '0' });
        s.app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), s.app);
        await s.poll();
        acceptPlayerName(s.app, 'GeneralOwner');
        const lobbyPort = await chooseLobbyPort(); let gamePort;
        do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
        s.app._gameData.setInt('lanLobbyPort', lobbyPort); s.app._gameData.setInt('gameServerPort', gamePort); s.app._clientGameplay.gameServerPort().value = gamePort;
    }
    peer.app._gameData.setInt('lanLobbyPort', host.app._gameData.readInt('lanLobbyPort', 6800).value); peer.app._gameData.set('lanServerAddress', '127.0.0.1');
    for (const [s, choice] of [[host, 2], [peer, 3]]) { s.app._state = AppState.MAIN_MENU; s.app._runScriptCommand({ name: 'Connect', argument: '1' }); s.app._runCampaignInputFrame(); s.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: String(choice) }); s.app._runCampaignInputFrame(); }
    await untilLobby(() => { for (const s of scenes) { s.app._gameClock.captureFrame(); s.network.pollState(); } return scenes.every(s => s.network.lanLobby().current()?.participants().length === 2); });
    host.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); host.app._runCampaignInputFrame();
    await untilLobby(() => { for (const s of scenes) { s.app._gameClock.captureFrame(); s.network.pollState(); } return scenes.every(s => s.network.pendingLanBattle()); });
    await host.poll(); await peer.poll();
    peer.app._gameData.setInt('minBattlePlayers', 1);
    for (let frame = 0; frame < 600; frame += 1) {
        for (const s of scenes) { s.app._gameClock.captureFrame(); await s.poll(); const session = s.app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); }
        if (peer.app._campaignWorld.session().localConnectionReady() && (peerOnlyReady || host.app._campaignWorld.session().localConnectionReady())) break;
        await new Promise(resolve => setTimeout(resolve, 10));
    }
    assert.equal(peer.app._campaignWorld.session().localConnectionReady(), true);
    assert.equal(peer.app._clientLocal.state().phase[0], 14);
    return { host, peer };
}

test('저장 없는 시작 질문 읽기는 거절로 끝나고 상태를 되돌린다', async t => {
    const s = await scene(t), app = s.app;
    try {
        const file = s.host.savedState.path();
        for (const suffix of ['', '.lan', '.lan.next', '.lan.prev']) try { fs.rmSync(file + suffix); } catch { void 0; }
        const before = app._clientLocal.state().current.slice();
        const out = requestLanBattleReconnect({ app, network: s.network, world: null, savedState: { fileNames: new RawFileName(), device: s.host.savedState }, devices: { closeAll: () => {}, takeServerRun: () => assert.fail('단독 없음 인계') } });
        assert.equal(out.remote, false);
        assert.equal(out.rejected, true);
        assert.equal(out.failure, 'missingNativeCheckpoint');
        assert.deepEqual(app._clientLocal.state().current, before);
        assert.equal(app._clientLocal.state().next[0], 0);
    } finally { await s.finish(); }
});

test('살아 있는 전투는 끊김 없이 인계를 요청하지 않는다', async t => {
    const s = await scene(t), app = s.app;
    try {
        app._state = AppState.MAIN_MENU;
        app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll();
        acceptPlayerName(app, 'GeneralOwner');
        const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
        app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
        await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true);
        await untilLobby(() => { app._gameClock.captureFrame(); s.network.pollState(); return s.network.lanLobby().battleRequest(); });
        await s.poll();
        const world = app._campaignWorld;
        // 살아 있는 연결에서는 Session의 서버 인수 경로가 호출되면 안 된다(EL-9e3c1a: 주입 대신 실제 Session 메서드 감시).
        world.session().takeServerForState = () => assert.fail('살아 있는 인계');
        const out = pollLanBattleReconnect({ app, network: s.network, world, devices: { status: () => assert.fail('살아 있는 연결 안내') } });
        assert.equal(out.triggered, false);
        assert.equal(out.requested, null);
        assert.notEqual(app._campaignWorld, null);
    } finally { await s.finish(); }
});

test('끊긴 서버는 같은 Client의 서버 인수 장치까지 요청한다', { timeout: 240000 }, async t => {
    const { host, peer } = await twoBattle(t, true);
    let failure, cleanupFailure;
    try {
        const app = peer.app;
        assert.equal(app._clientLocal.state().phase[0], 14);
        await host.finish();
        // 실제 OS 끊김과 별개로 활동 표를 오래된 수신으로 두고 자동 재시작을 둔다. 임계(8초 안내·20초 저장·프레임 20차)보다 크게 둔다.
        const activity = peer.network.client().connectionActivityGlobals();
        const frame = peer.network.client().frameNumber(), wall = peer.network.time().wall;
        activity.tables().frames[9] = (frame - 100) >>> 0;
        activity.tables().wallSeconds[9] = (Math.floor(wall) - 100) | 0;
        activity.autoRestart().value = 1;
        activity.heartbeatEnd().value = wall + 1000;
        const calls = [];
        // 서버 인수는 실제 Session.takeServerForState를 쓴다. 호출 기록만 남기고 원래 State15 진입을 그대로 실행한다.
        const takeSession = app._campaignWorld.session(), takeOriginal = takeSession.takeServerForState.bind(takeSession);
        takeSession.takeServerForState = () => { calls.push(['takeServer', true]); takeOriginal(); };
        const out = pollLanBattleReconnect({
            app, network: peer.network, world: app._campaignWorld,
            devices: {
                status: (kind, player) => calls.push(['status', kind, player]),
                closeAll: () => calls.push('closeAll'),
                log: (line) => calls.push(['log', String(line).slice(0, 40)]),
            },
        });
        assert.equal(out.triggered, true);
        assert.deepEqual(Object.keys(out.requested).sort(), ['rejected', 'remote']);
        assert.equal(out.requested.remote, false);
        assert.equal(out.requested.rejected, false);
        assert.deepEqual(calls.filter(([name]) => name === 'takeServer').length, 1);
        assert.deepEqual(calls[0][0], 'status');
        assert.ok(calls.indexOf('closeAll') !== -1 && calls.indexOf('closeAll') < calls.findIndex(([name]) => name === 'takeServer'));
        // 실제 Session 경로는 State15를 같은 Run에서 실행한다. 현재15는 확정되어 old로 밀리고, 즉시16이 phase 16으로 남는다(웹 RunBody·CPP RunBody 대조).
        assert.equal(app._clientLocal.state().old[0], 15);
        assert.equal(app._clientLocal.state().phase[0], 16);
        assert.equal(app._clientLocal.state().current[0], 0);
        assert.equal(app._clientLocal.savedGame().value, true);
        assert.equal(takeSession.core().processState.server, true);
        const file = peer.host.savedState.path();
        assert.equal(fs.existsSync(file), true);
        assert.equal(readLanRecoveryCheckpoint(file).kind, 'Ordinary');
        assert.equal(peer.network.existingLanRecovery().rejected(), false);
        assert.notEqual(app._campaignWorld, null);
    } catch (error) { failure = error; }
    finally { try { await peer.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

test('World 없이 인계하면 cold 거절로 끝나고 상태를 되돌린다', async t => {
    const s = await scene(t), app = s.app;
    let failure, cleanupFailure;
    try {
        app._state = AppState.MAIN_MENU;
        app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll();
        acceptPlayerName(app, 'GeneralOwner');
        const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
        app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
        await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true);
        await untilLobby(() => { app._gameClock.captureFrame(); s.network.pollState(); return s.network.lanLobby().battleRequest(); });
        await s.poll();
        app._gameData.setInt('minBattlePlayers', 1);
        for (let count = 0; count < 400 && !app._campaignWorld.session().localConnectionReady(); count += 1) { app._gameClock.captureFrame(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
        assert.equal(app._campaignWorld.session().localConnectionReady(), true);
        app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('전투 완료 API'), app);
        const file = s.host.savedState.path();
        try { fs.rmSync(file); } catch { void 0; }
        for (const suffix of ['.lan', '.lan.next', '.lan.prev']) try { fs.rmSync(file + suffix); } catch { void 0; }
        app._clientLocal.reconnectSaveEnd().value = 0;
        app._runCampaignKernelFrame();
        assert.equal(readLanRecoveryCheckpoint(file).kind, 'Ordinary');
        const before = app._clientLocal.state().current.slice();
        const out = requestLanBattleReconnect({
            app, network: s.network, world: null,
            savedState: { fileNames: new RawFileName(), device: s.host.savedState },
            devices: { closeAll: () => {}, deleteSaved: () => assert.fail('cold 인수 삭제') },
        });
        assert.equal(out.remote, false);
        assert.equal(out.rejected, true);
        assert.equal(out.failure, 'coldRecoveryRequiresLivePeer');
        assert.deepEqual(app._clientLocal.state().current, before);
        assert.equal(app._clientLocal.state().next[0], 0);
    } catch (error) { failure = error; }
    finally { try { await s.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});
