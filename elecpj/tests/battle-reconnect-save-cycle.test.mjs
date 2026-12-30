// 전투 주기 재접속 저장(e2c1)을 실제 제품 프레임·전송·파일로 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1857)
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

test('비전투 Fort 장면의 주기 저장 호출은 거짓으로 끝나고 파일을 건드리지 않는다', async t => {
    const s = await scene(t), app = s.app;
    try {
        assert.equal(app._surfaceStorage.ownerMode.battle, false);
        assert.equal(app.platform.extensions.invoke('battle.pollReconnectSave', () => assert.fail('실제 주기 저장'), app), false);
    } finally { await s.finish(); }
});

test('전투 주기 저장은 Ready 뒤 실제 프레임에서 사용자 !state.dat 976바이트를 쓰고 10초를 예약한다', { timeout: 180000 }, async t => {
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
        try { fs.rmSync(file); } catch { /* 이전 단계의 실제 저장과 무관하게 이 검사의 쓰기만 본다. */ }
        const local = app._clientLocal;
        const aux=app._clientGameplay.gameAux(),finishFrames=aux.battleFinishFrames,captureEnd=local.captureEnd().value;assert.ok(captureEnd>0); // 실제 Reply가 예약한 포획 기한과 아직 판정 전의 대기 프레임이다.
        // 미래 기한이면 실제 wall을 읽되 저장을 건너뛴다.
        local.reconnectSaveEnd().value = 1e12;
        app._runCampaignKernelFrame();
        assert.equal(fs.existsSync(file), false);
        assert.equal(local.reconnectSaveEnd().value, 1e12);
        assert.equal(local.captureEnd().value,captureEnd);assert.equal(aux.battleFinishFrames,finishFrames+1); // 아직 미래인 실제 기한은 유지하고 종료 판정 대기만 진행한다. 승리 강제 재현은 하지 않는다.
        // 만료 기한이면 실제 전투 파일을 쓰고 다음 만료를 10초 뒤로 잡는다.
        local.reconnectSaveEnd().value = 0;
        const before = app._gameClock.wallSeconds();
        app._runCampaignKernelFrame();
        assert.equal(fs.existsSync(file), true);
        const bytes = fs.readFileSync(file); assert.equal(bytes.length, 976); assert.equal(bytes.readUInt32LE(0), 0x0a004e);
        assert.ok(local.reconnectSaveEnd().value >= before + 10);
        // 같은 프레임 위치의 다음 호출은 만료 전이라 다시 쓰지 않는다.
        const stamp = fs.statSync(file).mtimeMs, deadline = local.reconnectSaveEnd().value;
        app._runCampaignKernelFrame();
        assert.equal(local.reconnectSaveEnd().value, deadline);
        assert.equal(fs.statSync(file).mtimeMs, stamp);
        assert.equal(aux.battleFinishFrames,finishFrames+3);
    } catch (error) { failure = error; }
    finally { try { await s.finish(); } catch (error) { cleanupFailure = error; } }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

// 실제 대기 프레임은 아직 알려지지 않은 Player의 파일을 만들지 않으면서 저장 기한은 예약해야 한다.
test('일반 Login 대기 프레임은 Ready 전 저장 없이 실제 10초 기한을 예약하고 유지한다', async t => {
    const s=await scene(t),app=s.app;
    try {
        app._state=AppState.MAIN_MENU;await startFromMenu(s);
        const world=app._campaignWorld,local=app._clientLocal,file=s.host.savedState.path(),before=fs.existsSync(file)?fs.readFileSync(file):null;
        assert.equal(world.connecting,true);assert.equal(app._clientGameplay.player.playerKnown,0);assert.equal(world.session().localConnectionReady(),false);
        local.reconnectSaveEnd().value=0;
        const render=app._render,loop=app._startFrameLoop;app._render=()=>{};app._startFrameLoop=()=>{}; // 최종 Canvas 표시/다음 rAF만 장치 경계에 남기고 실제 주변음·Gump·자원/저장 본문은 실행한다.
        try {
            const now=app._gameClock.wallSeconds();app._onFrameAfterConnectionHealth(0);assert.ok(local.reconnectSaveEnd().value>=now+10);
            const deadline=local.reconnectSaveEnd().value;app._onFrameAfterConnectionHealth(0);assert.equal(local.reconnectSaveEnd().value,deadline);
        } finally {app._render=render;app._startFrameLoop=loop;}
        assert.equal(app._campaignWorld,world);assert.equal(world.connecting,true);assert.equal(app._clientGameplay.player.playerKnown,0);assert.equal(world.session().localConnectionReady(),false);
        assert.deepEqual(fs.existsSync(file)?fs.readFileSync(file):null,before);
    } finally {await s.finish();}
});
