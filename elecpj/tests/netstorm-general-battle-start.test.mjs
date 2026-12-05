// 실제 메뉴/일반 Fort·대기실 예약과 같은 제품 준비 API의 World/OS/State7~8 경계를 검사한다. 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { MessageChannel } from 'node:worker_threads';
import { createRequire } from 'node:module';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { RawUberRootLookup } from '../../webpj/www/ui/raw-uber-root-lookup.js';
import { HtmlWindowGumpNode } from '../../webpj/www/ui/html-window-gump.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
// 같은 제품 main의 TCP/포트와 실제 패키지 구문 검증기만 제공한다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { RootSocketDevice } = require('../main/root-socket-device.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node의 event 인자만 Electron MessageEvent 외형으로 바꾼다.
function mainPort(port) { const listeners = new Map(); return { on: (name, listener) => { const wrapped = name === 'message' ? data => listener({ data }) : listener; listeners.set(listener, wrapped); port.on(name, wrapped); }, off: (name, listener) => port.off(name, listeners.get(listener)), start: () => port.start(), postMessage: value => port.postMessage(value), close: () => port.close() }; }
// 빈 구성도 실제 검증 관리자를 거치며 guest 실행은 선택하지 않는다.
function manager(t) { const values = new Map(), store = new ModStore({ storage: { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }, validatePackage: text => readModPackage(text, { parse }) }), owner = new ModManager({ store, host: { dispose: () => {} }, source: {}, createWorker: () => assert.fail('대기실 고정 중 guest 실행') }); t.after(() => owner.dispose()); return owner; }
// 같은 입력/보호 포트/main을 사용해 실제 next7/소유 Zone을 예약한다. World/known/Ready 성공을 직접 쓰지 않는다.
async function scene(t, reserve = true) {
    let finish; t.after(() => finish?.()); const s = multiplayerFortScene(t), app = s.app, sessions = []; app._mods = manager(t);
    s.host.lan.open = async token => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of s.listeners.get('message') ?? []) listener({ source: app._view(), origin: app._view().location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); }; // 성공/접속 결과는 실제 main 장치만 결정한다.
    finish = async () => { await s.finish(); await Promise.all(sessions.map(session => session.dispose())); };
    app._gameData.set('lastMultiplayerFort', 'GeneralStart'); app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll(); acceptPlayerName(app, 'GeneralOwner');
    const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort); // 실제 OS에서 두 독립 포트를 고른다.
    app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
    let request = null;
    if (reserve) { await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true); await untilLobby(() => { app._gameClock.captureFrame(); s.network.pollState(); return s.network.lanLobby().battleRequest(); }); request = s.network.lanLobby().battleRequest(); }
    return { ...s, sessions, request, gamePort, finish, start: () => app.platform.extensions.invoke('battle.startLan', () => assert.fail('제품 일반 준비 API'), app, request) };
}

test('실제 대기실 요청은 같은 제품 World/전송·현재 파일 장치로 State7/8을 준비하고 Ready를 앞당기지 않는다', async t => {
    const s = await scene(t), app = s.app, local = app._clientLocal, state = local.state(), before = app._campaignWorld;
    const pending = s.start(); assert.throws(() => s.start(), /재진입/u); assert.throws(() => app.platform.extensions.invoke('client.assertCanDispose', () => {}, app), /callback/u); await pending;
    assert.notEqual(app._campaignWorld, before); assert.equal(state.phase[0], 8); assert.equal(state.old[0], 7); assert.equal(state.next[0], 9); assert.equal(state.current[0], 0); assert.equal(s.request.consumed, true); assert.equal(s.request.zoneToken, 0); assert.equal(local.zonePackets().size, 0);
    const world = app._campaignWorld, session = world.session(), wire = session.sharedConnectionTransport(); assert.equal(world.connecting, true); assert.equal(session.loaded, true); assert.equal(session.localConnectionReady(), false); assert.equal(app._clientGameplay.player.playerKnown, 0); assert.equal(wire.role, 'LanHost'); assert.equal(wire.globalsLifetime.players, app._clientPlayers); assert.equal(wire.globalsLifetime.game, app._clientGameplay); assert.equal(wire.globalsLifetime.clock, app._gameClock); assert.equal(session.hasCursorRuntimeForState(), true); assert.equal(app._campaignUserInput, null); assert.equal(app._campaignProduction.worldBound, false);
    const progress = new RawUberRootLookup(app._clientGump).reference(app._clientHtml.window.transientSerial); assert.ok(app._clientGump.node(progress) instanceof HtmlWindowGumpNode); assert.equal(app._clientHtml.window.instances, 1); assert.equal(app._missionLoadingWindow, null);
    await s.finish(); assert.equal(app._clientHtml.window.instances, 0); assert.equal(app._surfaceStorage.borrowed, false); assert.equal(app._clientGameplay.borrowed(), false);
});

test('실제 게임 listener bind 실패는 이전 Fort 정리 뒤의 부분 World/Zone/current7을 보존하고 phase8을 쓰지 않는다', async t => {
    const s = await scene(t), app = s.app, before = app._campaignWorld, known = app._clientGameplay.player.playerKnown, busy = new RootSocketDevice(); assert.equal(await busy.listen(s.gamePort), true);
    try { await assert.rejects(s.start(), /listen|bind|포트/iu); const state = app._clientLocal.state(); assert.notEqual(app._campaignWorld, before); assert.equal(state.phase[0], 6); assert.equal(state.current[0], 7); assert.notEqual(state.next[0], 9); assert.equal(s.request.consumed, false); assert.equal(app._campaignWorld.connecting, true); assert.equal(app._campaignWorld.session().localConnectionReady(), false); assert.equal(app._clientGameplay.player.playerKnown, known); } // 실제 Serve 실패는 BeginGeneral의 known0 쓰기보다 앞이므로 기존 값을 보존한다.
    finally { busy.close(); await busy.waitClosed(); await s.finish(); }
});

test('실제 next7 없는 준비 API는 기존 Fort/Player/상태를 변경하지 않는다', async t => {
    const s = await scene(t, false), app = s.app, world = app._campaignWorld, players = app._clientPlayers.records().slice(), state = app._clientLocal.blocks().map(block => block.slice()); assert.throws(() => s.start(), /next7/u); assert.equal(app._campaignWorld, world); assert.deepEqual(app._clientPlayers.records(), players); assert.deepEqual(app._clientLocal.blocks(), state); await s.finish();
});
