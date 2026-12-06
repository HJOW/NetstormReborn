// 실제 메뉴/일반 Fort·대기실 예약과 같은 제품 준비 API의 World/OS/State7~8 경계를 검사한다. 창은 실행하지 않는다.
import test from 'node:test';
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { MessageChannel } from 'node:worker_threads';
import { createRequire } from 'node:module';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { ClientLoginWindowPresenter } from '../src/network/client-login-window-presenter.js';
import { IndexedSurface } from '../../webpj/www/render/indexed-surface.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { AppState } from '../../webpj/www/netstorm.js';
import { RawUberRootLookup } from '../../webpj/www/ui/raw-uber-root-lookup.js';
import { HtmlWindowGumpNode } from '../../webpj/www/ui/html-window-gump.js';
import { ModGameHost } from '../../webpj/www/modding/mod-game-host.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
// 같은 제품 main의 TCP/포트와 실제 패키지 구문 검증기만 제공한다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { RootSocketDevice } = require('../main/root-socket-device.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node의 event 인자만 Electron MessageEvent 외형으로 바꾼다.
function mainPort(port) { const listeners = new Map(); return { on: (name, listener) => { const wrapped = name === 'message' ? data => listener({ data }) : listener; listeners.set(listener, wrapped); port.on(name, wrapped); }, off: (name, listener) => port.off(name, listeners.get(listener)), start: () => port.start(), postMessage: value => port.postMessage(value), close: () => port.close() }; }
// 빈 구성도 실제 검증 관리자를 거치며 guest 실행은 선택하지 않는다.
function manager(t, app) { const values = new Map(), store = new ModStore({ storage: { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }, validatePackage: text => readModPackage(text, { parse }) }), owner = new ModManager({ store, host: new ModGameHost(app), source: app._modTimeSource, createWorker: () => assert.fail('대기실 고정 중 guest 실행') }); t.after(() => owner.dispose()); return owner; }
// 같은 입력/보호 포트/main을 사용해 실제 next7/소유 Zone을 예약한다. World/known/Ready 성공을 직접 쓰지 않는다.
async function scene(t, reserve = true) {
    let finish; t.after(() => finish?.()); const s = multiplayerFortScene(t), app = s.app, sessions = []; app._mods = manager(t, app);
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

// 실제 OS/패킷/State/타이머를 반복하며 Ready를 기다린다. Player/phase/ready 값을 직접 성공으로 쓰지 않는다.
async function readyScene(t) {
    const s = await scene(t), app = s.app; app._state = AppState.MAIN_MENU; await s.start(); const world = app._campaignWorld, session = world.session();
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('일반 완료 API'), app), false); assert.equal(world.connecting, true);
    app._gameData.setInt('minBattlePlayers', 1);
    // 실제 슬롯의 로그인/전송/타이머가 원래 성공 경로로 phase14를 만들 때까지 기다린다.
    for (let count = 0; count < 400 && !session.localConnectionReady(); count += 1) { app._gameClock.captureFrame(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
    assert.equal(session.localConnectionReady(), true); assert.equal(app._clientLocal.state().phase[0], 14); assert.equal(app._clientGameplay.player.playerKnown, 1); assert.equal(world.connecting, true); assert.equal(app._campaignUserInput, null); return { ...s, world, session };
}

test('같은 일반 World의 실제 로그인 Ready 뒤 제품 완료 API가 HUD/입력/표시와 정상 저장/종료를 공개한다', { timeout: 30000 }, async t => {
    const s = await readyScene(t), { app, world, session } = s, forms = app._clientGump.formHost();
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('일반 완료 API'), app), true); assert.equal(app._campaignWorld, world); assert.equal(world.connecting, false); assert.ok(app._campaignUserInput); assert.equal(app._campaignProduction.worldBound, true); assert.equal(app._campaignProduction.session, session); assert.ok(app._campaignProduction.maintenance); assert.equal(app._clientGuide.current(), null); assert.equal(app._campaignDisplayActive(), true); assert.equal(app._clientGump.formHost(), forms); assert.equal(forms, session.gumpFormHost());
    const reconnect = fs.readFileSync(s.host.savedState.path()); assert.equal(reconnect.length, 976); assert.equal(reconnect.readUInt32LE(0), 0x0a004e); assert.ok(fs.existsSync(path.join(s.workRoot, 'd', 'GeneralStart.fort')));
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('일반 완료 API'), app), false); await s.finish(); assert.equal(app._campaignWorld, null); assert.equal(app._clientHtml.window.instances, 0); assert.equal(app._clientGameplay.borrowed(), false); assert.equal(app._surfaceStorage.borrowed, false); assert.throws(() => s.network.client(), /반납/u);
});

test('공유 프레임은 실제 일반 Ready를 Guide 미션 부모 대신 호스트 완료로 전달한다', { timeout: 30000 }, async t => {
    const s = await readyScene(t), { app, world, session } = s; app._startFrameLoop = () => {}; // rAF 재예약만 생략하고 입력/음향/Kernel/표시는 실제 제품 프레임을 수행한다.
    app._onFrameAfterNetworkPump(performance.now(), true); assert.equal(world.connecting, false); assert.equal(app._campaignProduction.worldBound, true); assert.equal(app._campaignWorld, world); assert.equal(app._clientGuide.current(), null); assert.equal(app._campaignProduction.session, session); await s.finish();
});

// 실제 메뉴 표시·돌 버튼 좌표·raw 큐·Gump 경로만 사용하며 일반 Cancel 소비는 후속 부모에 남긴다.
test('일반 대기 화면은 실제 Gump를 합성하고 메뉴 뒤 버튼을 막으며 같은 큐에 Cancel을 예약한다', async t => {
    const s = await scene(t), app = s.app; await s.start(); const dialog = app._mainMenu.dialog, world = app._campaignWorld;
    assert.ok(dialog instanceof ClientLoginWindowPresenter); assert.equal(world.connecting, true); assert.equal(app._campaignUserInput, null); const background = new IndexedSurface(app._layout.logicalWidth, app._layout.logicalHeight); app._mainMenu.renderBackground(background); app._mainMenu.render(app._surface); assert.ok(app._surface.pixels.some((byte, index) => byte !== background.pixels[index]));
    const point = app._mainMenu.controlPoint('Cancel'); assert.ok(point); assert.equal(app._clientInputQueue.empty, true); const before = app._clientLocal.blocks().map(block => block.slice()); app._mainMenu.pointerDown(point.x, point.y); assert.equal(app._clientInputQueue.peek().code & InputCode.command, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 대기 Gump 입력'), app);
    assert.equal(app._clientInputQueue.peek().code, 0x020000c5); assert.equal(app._clientInputQueue.peek().y, 3); assert.deepEqual(app._clientLocal.blocks(), before); assert.equal(app._campaignWorld, world); assert.equal(app._clientHtml.window.instances, 1); app.platform.extensions.invoke('battle.idleWaiting', () => assert.fail('실제 대기 Idle'), app); assert.equal(app._clientHtml.window.instances, 0); assert.equal(app._mainMenu.dialog, dialog); assert.equal(world.connecting, true); await s.finish(); assert.equal(app._mainMenu.dialog, null);
});

test('대기 창의 화면비 변경은 같은 Native HTML Fit/실제 버튼/픽셀 장치를 사용한다', async t => {
    const s = await scene(t), app = s.app; await s.start(); const dialog = app._mainMenu.dialog, serial = app._clientHtml.window.transientSerial;
    // 제품 Root/보기와 메뉴 크기를 각각 실제 resize API에 적용한다.
    for (const [width, height] of [[1024, 768], [1280, 720], [1280, 800]]) { app._layout.logicalWidth = width; app._layout.logicalHeight = height; app._clientGump.resize(width, height); app._mainMenu.resize(width, height); const surface = new IndexedSurface(width, height); app._mainMenu.render(surface); const point = dialog.controlPoint('Cancel'); assert.ok(point.x >= 0 && point.x < width && point.y >= 0 && point.y < height); assert.ok(surface.pixels.some(byte => byte !== 0)); assert.equal(app._clientHtml.window.transientSerial, serial); assert.equal(app._clientHtml.window.instances, 1); }
    await s.finish();
});
