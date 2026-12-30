// 서버 장애 저장(e2c3 앞단)을 실제 LAN 전투 World·Session·Login·파일로 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1859)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import { MessageChannel } from 'node:worker_threads';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { AppState } from '../../webpj/www/netstorm.js';
import { ModGameHost } from '../../webpj/www/modding/mod-game-host.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
// CommonJS 모듈인 LAN 소켓 세션과 acorn 파서를 불러온다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node MessagePort 사건의 data만 Electron과 같은 외형으로 전달한다.
function mainPort(port) { const listeners = new Map(); return { on: (name, fn) => { const wrapped = name === 'message' ? (data) => fn({ data }) : fn; listeners.set(fn, wrapped); port.on(name, wrapped); }, off: (name, fn) => port.off(name, listeners.get(fn)), start: () => port.start(), postMessage: (value) => port.postMessage(value), close: () => port.close() }; }
// 빈 구성도 실제 검증 관리자를 거치며 guest 실행은 선택하지 않는다.
function manager(t, app) { const values = new Map(), store = new ModStore({ storage: { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }, validatePackage: text => readModPackage(text, { parse }) }), owner = new ModManager({ store, host: new ModGameHost(app), source: app._modTimeSource, createWorker: () => assert.fail('대기실 고정 중 guest 실행') }); t.after(() => owner.dispose()); return owner; }
// 같은 입력/보호 포트/main을 사용해 실제 next7/소유 Zone을 예약한다. World/known/Ready 성공을 직접 쓰지 않는다.
async function scene(t, subscriber = 12345) {
    let finish; t.after(() => finish?.()); const s = multiplayerFortScene(t), app = s.app, sessions = []; app._mods = manager(t, app);
    // LAN 포트 열기를 MessageChannel과 메인 세션으로 연결하는 대역을 설치한다.
    s.host.lan.open = async token => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of s.listeners.get('message') ?? []) listener({ source: app._view(), origin: app._view().location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); };
    finish = async () => { await s.finish(); await Promise.all(sessions.map(session => session.dispose())); };
    app._gameData.set('registeredSubId', subscriber); app._gameData.set('lastMultiplayerFort', 'GeneralStart'); app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll(); acceptPlayerName(app, 'GeneralOwner');
    // 로비 포트와 다른 게임 포트를 고를 때까지 다시 고른다.
    const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
    app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
    return { ...s, sessions, gamePort, finish };
}
// 실제 메뉴 Connect 선택/Host/Start와 OS ACK를 통해 자동 Poll의 Promise를 받는다.
async function startFromMenu(s) {
    const app = s.app; app._runScriptCommand({ name: 'Connect', argument: '1' }); app._runCampaignInputFrame();
    app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '2' }); app._runCampaignInputFrame();
    await untilLobby(async () => { app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); return s.network.lanLobby().current() && app._mainMenu.dialog?.buttons?.some(button => button.command.argument === '5'); });
    app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); app._runCampaignInputFrame();
    let pending;
    await untilLobby(async () => { app._gameClock.captureFrame(); const value = s.poll(); if (value?.then) pending = value; else await s.network.pumpState(); return Boolean(pending); });
    assert.equal(typeof pending.then, 'function'); await pending; return app._campaignWorld;
}
// 실제 강제 시작·로그인/타이머로 Ready까지 진행한다. Ready 합성은 하지 않는다.
async function readyWorld(s) {
    const app = s.app; app._state = AppState.MAIN_MENU; await startFromMenu(s); app._gameData.setInt('minBattlePlayers', 1);
    app._clientInputQueue.pushCommand(0x020000f5, 0, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 강제 시작'), app);
    // 로컬 접속이 준비될 때까지 최대 400번 접속 상태와 타이머를 진행시킨다.
    for (let count = 0; count < 400 && !app._campaignWorld.session().localConnectionReady(); count += 1) { app._gameClock.captureFrame(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
    assert.equal(app._campaignWorld.session().localConnectionReady(), true);
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app), true);
    return app._campaignWorld;
}
// 같은 실제 파일 경로를 시험마다 비우고 !state.dat 바이트만 본다.
function cleanFile(s) { const file = s.host.savedState.path(); try { fs.rmSync(file); } catch { /* 이전 단계의 실제 저장과 무관하게 이 검사의 쓰기만 본다. */ } return file; }

test('서버 장애 저장은 Ready 전투의 flags를 정리하고 실제 !state.dat 976바이트를 쓴다', { timeout: 180000 }, async t => {
    const s = await scene(t); let failure, cleanupFailure;
    try {
        const world = await readyWorld(s), app = s.app, session = world.session();
        const file = cleanFile(s);
        const players = app._clientPlayers.records(), view = new DataView(players.buffer, players.byteOffset, players.byteLength);
        const before = view.getUint32(2 * 180 + 0x50, true);
        view.setUint32(2 * 180 + 0x50, (before | 0x49) >>> 0, true);
        session.saveServerFailure();
        assert.equal(view.getUint32(2 * 180 + 0x50, true), (((before | 0x49) & 0xffffffbe) | 0x100) >>> 0);
        assert.equal(fs.existsSync(file), true);
        const bytes = fs.readFileSync(file); assert.equal(bytes.length, 976); assert.equal(bytes.readUInt32LE(0), 0x0a004e);
        assert.equal(app._clientLocal.restoreOwner().value, app._clientGameplay.player.battleOwner >>> 0);
        assert.equal(app._clientLocal.restoreSubscriber().value, app._clientSubscriber.mySubscriber().value >>> 0);
    } catch (error) { failure = error; }
    finally { try { await s.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

test('연결 중 World의 서버 장애 저장은 flags만 정리하고 파일을 건드리지 않는다', { timeout: 180000 }, async t => {
    const s = await scene(t); let failure, cleanupFailure;
    try {
        const app = s.app; app._state = AppState.MAIN_MENU; await startFromMenu(s);
        const session = app._campaignWorld.session();
        assert.equal(app._clientGameplay.player.playerKnown, 0);
        const file = cleanFile(s);
        const players = app._clientPlayers.records(), view = new DataView(players.buffer, players.byteOffset, players.byteLength);
        const before = view.getUint32(3 * 180 + 0x50, true);
        view.setUint32(3 * 180 + 0x50, (before | 0x48) >>> 0, true);
        assert.doesNotThrow(() => session.saveServerFailure());
        assert.equal(view.getUint32(3 * 180 + 0x50, true), (((before | 0x48) & 0xffffffbe) | 0x100) >>> 0);
        assert.equal(fs.existsSync(file), false);
    } catch (error) { failure = error; }
    finally { try { await s.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});
