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
import { ModRuntime } from '../../webpj/www/modding/mod-api.js'; // 실제 마지막 사건 오류와 직렬 저장 장벽을 재사용한다.
import { NATIVE_GAMEPLAY_RECEIVERS } from '../src/network/native-gameplay-packet-receivers.js'; // 같은 제품 장기26F를 대조한다.
import { NATIVE_LOGIN_RECEIVERS } from '../src/network/native-login-packet-receivers.js'; // 제품 공장이 설치한 같은 실제 기본표를 대조한다.
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
import { generalBattleRecoveryContext } from '../src/network/general-battle-recovery-context.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
// 같은 제품 main의 TCP/포트와 실제 패키지 구문 검증기만 제공한다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { RootSocketDevice } = require('../main/root-socket-device.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node의 event 인자만 Electron MessageEvent 외형으로 바꾼다.
function mainPort(port) { const listeners = new Map(); return { on: (name, listener) => { const wrapped = name === 'message' ? data => listener({ data }) : listener; listeners.set(listener, wrapped); port.on(name, wrapped); }, off: (name, listener) => port.off(name, listeners.get(listener)), start: () => port.start(), postMessage: value => port.postMessage(value), close: () => port.close() }; }
// 빈 구성도 실제 검증 관리자를 거치며 guest 실행은 선택하지 않는다.
function manager(t, app, createWorker = () => assert.fail('대기실 고정 중 guest 실행')) { const values = new Map(), store = new ModStore({ storage: { getItem: key => values.get(key) ?? null, setItem: (key, value) => values.set(key, value), removeItem: key => values.delete(key) }, validatePackage: text => readModPackage(text, { parse }) }), owner = new ModManager({ store, host: new ModGameHost(app), source: app._modTimeSource, createWorker }); t.after(() => owner.dispose()); return owner; }
// 같은 입력/보호 포트/main을 사용해 실제 next7/소유 Zone을 예약한다. World/known/Ready 성공을 직접 쓰지 않는다. options는 장면에 그대로 전달한다(Native 제품 전송 검사용). (2026-12-09 WB04-E1842)
async function scene(t, reserve = true, subscriber = 12345, options = {}) {
    let finish; t.after(() => finish?.()); const s = multiplayerFortScene(t, options), app = s.app, sessions = []; app._mods = manager(t, app);
    s.host.lan.open = async token => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of s.listeners.get('message') ?? []) listener({ source: app._view(), origin: app._view().location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); }; // 성공/접속 결과는 실제 main 장치만 결정한다.
    finish = async () => { await s.finish(); await Promise.all(sessions.map(session => session.dispose())); };
    app._gameData.set('registeredSubId', subscriber); app._gameData.set('lastMultiplayerFort', 'GeneralStart'); app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll(); acceptPlayerName(app, 'GeneralOwner');
    const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort); // 실제 OS에서 두 독립 포트를 고른다.
    app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
    let request = null;
    if (reserve) { await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true); await untilLobby(async () => { app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); return s.network.lanLobby().battleRequest(); }); request = s.network.lanLobby().battleRequest(); }
    return { ...s, sessions, request, gamePort, finish, start: () => app.platform.extensions.invoke('battle.startLan', () => assert.fail('제품 일반 준비 API'), app, request) };
}

test('실제 대기실 요청은 같은 제품 World/전송·현재 파일 장치로 State7/8을 준비하고 Ready를 앞당기지 않는다', async t => {
    const s = await scene(t), app = s.app, local = app._clientLocal, state = local.state(), before = app._campaignWorld;
    const pending = s.start(); assert.throws(() => s.start(), /재진입/u); assert.throws(() => app.platform.extensions.invoke('client.assertCanDispose', () => {}, app), /callback/u); await pending;
    assert.notEqual(app._campaignWorld, before); assert.equal(state.phase[0], 8); assert.equal(state.old[0], 7); assert.equal(state.next[0], 9); assert.equal(state.current[0], 0); assert.equal(s.request.consumed, true); assert.equal(s.request.zoneToken, 0); assert.equal(local.zonePackets().size, 0);
    const world = app._campaignWorld, session = world.session(), wire = session.sharedConnectionTransport(); assert.equal(world.connecting, true); assert.equal(session.loaded, true); assert.equal(session.localConnectionReady(), false); assert.equal(app._clientGameplay.player.playerKnown, 0); assert.equal(wire.role, 'LanHost'); assert.equal(wire.globalsLifetime.players, app._clientPlayers); assert.equal(wire.globalsLifetime.game, app._clientGameplay); assert.equal(wire.globalsLifetime.clock, app._gameClock); assert.equal(session.hasCursorRuntimeForState(), true); assert.equal(app._campaignUserInput, null); assert.equal(app._campaignProduction.worldBound, false);
    const battleContext = s.network.lanBattleContext(); assert.equal(battleContext, generalBattleRecoveryContext(world)); assert.equal(battleContext.routes, s.request.routes); assert.equal(battleContext.battleId, s.request.battleId); assert.equal(battleContext.modBattle, null);
    const hud = app._campaignProduction.hud, mini = app._clientGump.node(hud.node().minimap);
    assert.equal(mini.baseHeight, 75); assert.equal(mini.y, app._layout.logicalHeight - 75); // 비동기 준비 중 y400/과대 높이로 bitmap 밖을 읽지 않는다.
    app._mainMenu.render(new IndexedSurface(app._layout.logicalWidth, app._layout.logicalHeight));
    const progress = new RawUberRootLookup(app._clientGump).reference(app._clientHtml.window.transientSerial); assert.ok(app._clientGump.node(progress) instanceof HtmlWindowGumpNode); assert.equal(app._clientHtml.window.instances, 1); assert.equal(app._missionLoadingWindow, null);
    await s.finish(); assert.equal(app._clientHtml.window.instances, 0); assert.equal(app._surfaceStorage.borrowed, false); assert.equal(app._clientGameplay.borrowed(), false);
});

test('실제 게임 listener bind 실패는 이전 Fort 정리 뒤의 부분 World/Zone/current7을 보존하고 phase8을 쓰지 않는다', async t => {
    const s = await scene(t), app = s.app, before = app._campaignWorld, known = app._clientGameplay.player.playerKnown, busy = new RootSocketDevice(); assert.equal(await busy.listen(s.gamePort), true);
    try { await assert.rejects(s.start(), /listen|bind|포트/iu); const state = app._clientLocal.state(); assert.notEqual(app._campaignWorld, before); assert.equal(state.phase[0], 6); assert.equal(state.current[0], 7); assert.notEqual(state.next[0], 9); assert.equal(s.request.consumed, false); assert.equal(app._campaignWorld.connecting, true); assert.equal(app._campaignWorld.session().localConnectionReady(), false); assert.equal(app._clientGameplay.player.playerKnown, known); } // 실제 Serve 실패는 BeginGeneral의 known0 쓰기보다 앞이므로 기존 값을 보존한다.
    finally { busy.close(); await busy.waitClosed(); await s.finish(); }
});

test('제품 State7의 MOD seed는 실제 밀도 초기화 뒤 RNG 상태이며 전송 정책과 같은 owner를 보유한다', async t => {
    const s = await scene(t), app = s.app;
    // 준비 API가 받는 검증 완료 고정 패키지 값이다. 이 검사는 guest VM을 실행하지 않는다.
    const pkg = { manifest: { id: 'test.seed', version: '1.0.0', apiVersion: '0.1.0' } };
    s.request.mods = freezeModLanSnapshot([{ succeeded: true, package: pkg, normalized: JSON.stringify(pkg) }], { api: 'trusted-api', math: 'trusted-math' });
    const before = app._clientRandom.game.state; await s.start();
    const context = s.network.lanBattleContext(), after = app._clientRandom.game.state;
    assert.notEqual(after, before); assert.equal(context.modBattle.seed(), after);
    assert.equal(context.modBattle, s.request.modBattle); assert.equal(context.modBattle.battleId(), s.request.battleId);
    assert.equal(context.modBattle.policy().offer(true).seed, after); assert.equal(context.modBattle.ready(), true);
    await s.finish();
});

test('실제 next7 없는 준비 API는 기존 Fort/Player/상태를 변경하지 않는다', async t => {
    const s = await scene(t, false), app = s.app, world = app._campaignWorld, players = app._clientPlayers.records().slice(), state = app._clientLocal.blocks().map(block => block.slice()); assert.throws(() => s.start(), /next7/u); assert.equal(app._campaignWorld, world); assert.deepEqual(app._clientPlayers.records(), players); assert.deepEqual(app._clientLocal.blocks(), state); await s.finish();
});

// 실제 OS/패킷/State/타이머를 반복하며 Ready를 기다린다. Player/phase/ready 값을 직접 성공으로 쓰지 않는다.
async function readyScene(t, options = {}, prepare = () => {}) {
    const s = await scene(t, true, 12345, options), app = s.app; prepare(s); app._state = AppState.MAIN_MENU; await s.start(); const world = app._campaignWorld, session = world.session();
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('일반 완료 API'), app), false); assert.equal(world.connecting, true);
    app._gameData.setInt('minBattlePlayers', 1);
    // 실제 슬롯의 로그인/전송/타이머가 원래 성공 경로로 phase14를 만들 때까지 기다린다.
    for (let count = 0; count < 400 && !session.localConnectionReady(); count += 1) { app._gameClock.captureFrame(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
    assert.equal(session.localConnectionReady(), true); assert.equal(app._clientLocal.state().phase[0], 14); assert.equal(app._clientGameplay.player.playerKnown, 1); assert.equal(world.connecting, true); assert.equal(app._campaignUserInput, null); return { ...s, world, session };
}

test('Guide 없는 실제 LAN World의 MOD 호스트는 Ready 뒤 고정 전투/seed를 공개하고 원문 오류만 전달한다', async t => {
    const pkg = { manifest: { id: 'test.view', version: '1.0.0', apiVersion: '0.1.0' } }, normalized = JSON.stringify(pkg);
    const frozen = freezeModLanSnapshot([{ succeeded: true, package: pkg, normalized }], { api: 'trusted-api', math: 'trusted-math' });
    const s = await readyScene(t, {}, value => { value.request.mods = frozen; }), { app, world } = s, host = new ModGameHost(app);
    try {
        assert.equal(host.snapshot().state.sessionId, null); // 실제 World 완료 전에는 VM을 시작하지 않는다.
        app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app);
        const snapshot = host.snapshot(), context = s.network.lanBattleContext(), settings = host.sessionSettings();
        assert.equal(app._clientGuide.current(), null); assert.equal(snapshot.state.mission, 'LAN'); assert.ok(snapshot.state.sessionId);
        assert.equal(host.sessionSeed(), context.modBattle.seed()); assert.deepEqual(settings.packages, frozen.packages);
        settings.fault('test.view', normalized + ' '); assert.deepEqual(context.modBattle.faulted(), []);
        settings.fault('test.view', normalized); assert.deepEqual(context.modBattle.faulted(), ['test.view']);
        assert.deepEqual(host.sessionSettings().packages, []); assert.equal(app._campaignWorld, world);
    } finally { host.dispose(); await s.finish(); }
});

test('실제 LAN 메뉴 복귀는 마지막 MOD 오류/저장 뒤 World·전투 정책을 반납한다', async t => {
    // 이 집중 장치는 실제 공개 Runtime을 사용한다. 격리 Worker의 제품 실행은 별도 실물 시험으로 확인한다.
    const pkg = { format: 'netstorm-mod-package', formatVersion: 1, manifest: { id: 'test.leave', name: 'Leave', version: '1.0.0', apiVersion: '0.1.0', entry: 'main.js' }, modules: { 'main.js': 'export default function() {}' } };
    const normalized = JSON.stringify(readModPackage(JSON.stringify(pkg), { parse })), frozen = freezeModLanSnapshot([{ succeeded: true, package: JSON.parse(normalized), normalized }], { api: 'a', math: 'm' });
    let releaseGuest, releaseDisk, enteredGuest, enteredDisk;
    const guest = new Promise(resolve => { releaseGuest = resolve; }), disk = new Promise(resolve => { releaseDisk = resolve; }), entered = new Promise(resolve => { enteredGuest = resolve; }), saving = new Promise(resolve => { enteredDisk = resolve; });
    const s = await readyScene(t, {}, value => { value.request.mods = frozen; }), { app, world } = s; let pending;
    try {
        app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app);
        await app._mods.dispose();
        app._mods = manager(t, app, async () => {
            let runtime; return { register(value, seed) { runtime = new ModRuntime({ modId: value.manifest.id, sessionSeed: seed }); return runtime.register(api => api.on('sessionEnd', () => { throw new Error('마지막 이탈 오류'); })); }, async dispatch(event, snapshot) { if (event.name === 'sessionEnd') { enteredGuest(); await guest; } return runtime.dispatch(event, snapshot); }, dispose() { runtime?.dispose(); } };
        });
        await app._mods.load(); await app._mods.store.install(JSON.stringify(pkg)); await app._mods.store.setEnabled(pkg.manifest.id, true);
        app._mods.afterFrame(); await app._mods.whenIdle();
        const save = app._mods.store.setEnabled.bind(app._mods.store);
        app._mods.store.setEnabled = async (...args) => { enteredDisk(); await disk; return save(...args); };
        const context = s.network.lanBattleContext();
        app._clientInputQueue.pushCommand(0x020000c5, 2, 2); app._runCampaignInputFrame(); assert.equal(app._clientLocal.state().next[0], 3);
        pending = s.poll(); assert.equal(typeof pending.then, 'function'); await entered;
        assert.equal(app._campaignWorld, world); assert.equal(context.modBattle.diagnostics().disposed, false);
        assert.throws(() => s.poll(), /재진입/); assert.throws(() => app.platform.extensions.invoke('client.assertCanDispose', () => {}, app), /callback/);
        releaseGuest(); await saving;
        assert.deepEqual(context.modBattle.faulted(), ['test.leave']); assert.equal(context.modBattle.diagnostics().disposed, false); assert.equal(app._campaignWorld, world);
        releaseDisk(); await pending;
        assert.notEqual(app._campaignWorld, world); assert.equal(generalBattleRecoveryContext(world), null);
        assert.equal(context.modBattle.diagnostics().disposed, true); assert.equal(context.modBattle.policy().offer(true), null);
        assert.deepEqual(context.modBattle.faulted(), ['test.leave']); // 다음 복구가 이미 캡처한 최종 오류는 반납 후에도 값으로 유지한다.
    } finally { releaseGuest(); releaseDisk(); await pending?.catch(() => {}); await s.finish(); }
});

test('같은 일반 World의 실제 로그인 Ready 뒤 제품 완료 API가 HUD/입력/표시와 정상 저장/종료를 공개한다', { timeout: 30000 }, async t => {
    const s = await readyScene(t), { app, world, session } = s, forms = app._clientGump.formHost();
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('일반 완료 API'), app), true); assert.equal(app._campaignWorld, world); assert.equal(world.connecting, false); assert.ok(app._campaignUserInput); assert.equal(app._campaignProduction.worldBound, true); assert.equal(app._campaignProduction.session, session); assert.ok(app._campaignProduction.maintenance); assert.equal(app._clientGuide.current(), null); assert.equal(app._campaignDisplayActive(), true); assert.equal(app._clientGump.formHost(), forms); assert.equal(forms, session.gumpFormHost());
    const reconnect = fs.readFileSync(s.host.savedState.path()); assert.equal(reconnect.length, 976); assert.equal(reconnect.readUInt32LE(0), 0x0a004e); assert.ok(fs.readdirSync(path.join(s.workRoot, 'd')).some((name) => name.toLowerCase() === 'generalstart.fort'));
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('일반 완료 API'), app), false); await s.finish(); assert.equal(app._campaignWorld, null); assert.equal(app._clientHtml.window.instances, 0); assert.equal(app._clientGameplay.borrowed(), false); assert.equal(app._surfaceStorage.borrowed, false); assert.throws(() => s.network.client(), /반납/u);
});

test('제품 일반 World는 설치 뒤 연결한 실제 Login으로 사제 이동 요청을 송신한다', { timeout: 30000 }, async t => {
    const s = await readyScene(t), { app, world, session } = s;
    try {
        assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('일반 완료 API'), app), true);
        const sid = session.findPriestParticipation(session.localOwner()); assert.ok(sid > 0);
        const slot = session.core().pool.slot(sid), raw = new DataView(slot.buffer, slot.byteOffset, slot.byteLength), before = session.localConnectionPackets().length;
        session.requestCarrierMove(sid, { x: raw.getFloat32(14, true) + 2, y: raw.getFloat32(18, true) });
        session.pumpLocalConnection(); assert.ok(session.localConnectionPackets().slice(before).includes(0x40));
        assert.equal(app._campaignWorld, world);
    } finally { await s.finish(); }
});

test('공유 프레임은 실제 일반 Ready를 Guide 미션 부모 대신 호스트 완료로 전달한다', { timeout: 30000 }, async t => {
    const s = await readyScene(t), { app, world, session } = s; app._startFrameLoop = () => {}; // rAF 재예약만 생략하고 입력/음향/Kernel/표시는 실제 제품 프레임을 수행한다.
    app._onFrameAfterNetworkPump(performance.now(), true); assert.equal(world.connecting, false); assert.equal(app._campaignProduction.worldBound, true); assert.equal(app._campaignWorld, world); assert.equal(app._clientGuide.current(), null); assert.equal(app._campaignProduction.session, session); await s.finish();
});

// 실제 메뉴 표시·raw 큐·Gump·중단/삭제와 다음 Native State6 복귀를 사용한다.
test('일반 대기의 실제 Cancel은 두 저장 삭제/next6을 예약하고 Fort 복귀 뒤 같은 게임 포트를 반납한다', async t => {
    const s = await scene(t), app = s.app; await s.start(); const dialog = app._mainMenu.dialog, world = app._campaignWorld;
    assert.ok(dialog instanceof ClientLoginWindowPresenter); assert.equal(world.connecting, true); assert.equal(app._campaignUserInput, null); const background = new IndexedSurface(app._layout.logicalWidth, app._layout.logicalHeight); app._mainMenu.renderBackground(background); app._mainMenu.render(app._surface); assert.ok(app._surface.pixels.some((byte, index) => byte !== background.pixels[index]));
    const file = s.host.savedState.path(); fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, new Uint8Array(976)); const remove = s.host.savedState.remove.bind(s.host.savedState); let deletions = 0; s.host.savedState.remove = () => { deletions += 1; return remove(); }; // 실제 삭제 효과만 관측한다.
    const point = app._mainMenu.controlPoint('Cancel'); assert.ok(point); assert.equal(app._clientInputQueue.empty, true); const phase = app._clientLocal.state().phase[0]; app._mainMenu.pointerDown(point.x, point.y); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 대기 Gump 입력'), app);
    assert.equal(app._clientInputQueue.empty, true); assert.equal(app._clientLocal.state().next[0], 6); assert.equal(app._clientLocal.state().phase[0], phase); assert.equal(app._clientLocal.abortPending().value, 1); assert.equal(app._clientSceneMusicState.resultState, 3); assert.equal(deletions, 2); assert.equal(fs.existsSync(file), false); assert.equal(app._campaignWorld, world); app.platform.extensions.invoke('battle.idleWaiting', () => assert.fail('실제 대기 Idle'), app); assert.equal(app._clientHtml.window.instances, 0);
    assert.equal(s.poll(), true); assert.notEqual(app._campaignWorld, world); assert.equal(app._clientLocal.state().phase[0], 6); assert.equal(app._surfaceStorage.ownerMode.fort, true); assert.equal(app._campaignWorld.connecting, false); assert.equal(app._clientHtml.window.instances, 0);
    await new Promise(resolve => setTimeout(resolve, 20)); const check = new RootSocketDevice(); try { assert.equal(await check.listen(s.gamePort), true); } finally { check.close(); await check.waitClosed(); } await s.finish();
});

test('대기 창의 화면비 변경은 같은 Native HTML Fit/실제 버튼/픽셀 장치를 사용한다', async t => {
    const s = await scene(t), app = s.app; await s.start(); const dialog = app._mainMenu.dialog, serial = app._clientHtml.window.transientSerial;
    // 제품 Root/보기와 메뉴 크기를 각각 실제 resize API에 적용한다.
    for (const [width, height] of [[1024, 768], [1280, 720], [1280, 800]]) { app._layout.logicalWidth = width; app._layout.logicalHeight = height; app._clientGump.resize(width, height); app._mainMenu.resize(width, height); const surface = new IndexedSurface(width, height); app._mainMenu.render(surface); const point = dialog.controlPoint('Cancel'); assert.ok(point.x >= 0 && point.x < width && point.y >= 0 && point.y < height); assert.ok(surface.pixels.some(byte => byte !== 0)); assert.equal(app._clientHtml.window.transientSerial, serial); assert.equal(app._clientHtml.window.instances, 1); }
    await s.finish();
});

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

test('메뉴 Host/Start의 Poll은 실제 비동기 시작을 끝내고 Cancel 복귀 뒤 같은 포트에서 다시 Ready가 된다', { timeout: 30000 }, async t => {
    const s = await scene(t, false), app = s.app; app._state = AppState.MAIN_MENU;
    const first = await startFromMenu(s); assert.equal(first.connecting, true); assert.equal(s.network.pendingLanBattle().consumed, true);
    const point = app._mainMenu.controlPoint('Cancel'); app._mainMenu.pointerDown(point.x, point.y); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 Cancel'), app); app._mainMenu.pointerUp(point.x, point.y); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 뗌'), app);
    assert.equal(app._clientLocal.state().next[0], 6); assert.equal(s.poll(), true); assert.notEqual(app._campaignWorld, first);
    const picture = [...app._clientGump.createState().entries].filter(Boolean).map((token) => app._clientGump.node(token)).filter((node) => node.width === app._mainMenu.titleImage.width && node.height === app._mainMenu.titleImage.height); assert.equal(picture.length, 1); // 결과 창 뒤에는 자기 섬이 아니라 제목 그림이 있다(cpppj State6의 titleMenu, E3044).
    const returned = app._mainMenu.dialog; assert.ok(returned?.buttons?.length); returned.onCommand(returned.buttons[0].command); // 실제 BattleOver3의 확인 버튼으로 다음 메뉴 입력을 연다.
    // CPP1551: BattleOver의 Continue(`GoMultiplayer,1`)는 옵션 Connect와 같은 번호로 큐에 올라 LAN 선택 창(Local TCP/IP Battle)을 연다. (2026-12-24 E2993, EL-CP1551-1)
    assert.equal(String(returned.buttons[0].command.name).toLowerCase(), 'gomultiplayer');
    const queued = []; while (!app._clientInputQueue.empty) queued.push(app._clientInputQueue.pop(false)); // 이 시험은 Host/Start를 다시 쓰므로 LAN 선택 창은 열지 않고 큐에 오른 명령만 본다.
    assert.ok(queued.some(event => (event.code & 0x03ffffff) === 0x020000c4 && event.y === 1), 'Continue는 Connect(인자1)로 큐에 오른다');
    app._gameData.setInt('minBattlePlayers', 1); const second = await startFromMenu(s), session = second.session(); assert.notEqual(second, first);
    // 이전 listener/연결표를 되살리지 않고 새 실제 TCP/타이머의 Ready를 기다린다.
    for (let count = 0; count < 400 && !session.localConnectionReady(); count += 1) { app._gameClock.captureFrame(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
    assert.equal(session.localConnectionReady(), true); assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), app), true); assert.equal(app._campaignProduction.worldBound, true); assert.equal(app._campaignWorld, second); await s.finish();
});

test('일반 강제 시작 명령은 실제 Begin만 예약하고 다음 타이머가 로그인 완료를 실행한다', { timeout: 30000 }, async t => {
    const s = await scene(t), app = s.app; await s.start(); const session = app._campaignWorld.session(), state = app._clientLocal.state(), before = state.phase[0];
    app._clientInputQueue.push((0x020000f5 | InputCode.release) >>> 0, 0, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 뗌'), app); assert.equal(app._clientLocal.begin().value, 0); // 명령 예약기의 release 마스킹 대신 입력 큐의 원래 뗌 사건을 사용한다.
    app._clientInputQueue.pushCommand(0x020000f5, 0, 0); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 강제 시작'), app); assert.equal(app._clientLocal.begin().value, 1); assert.equal(state.phase[0], before); assert.equal(session.localConnectionReady(), false);
    app._gameData.setInt('minBattlePlayers', 1);
    // 누름에서 Ready/6e를 합성하지 않고 실제 원래 타이머/패킷이 처리하도록 한다.
    for (let count = 0; count < 400 && !session.localConnectionReady(); count += 1) { app._gameClock.captureFrame(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
    assert.equal(session.localConnectionReady(), true); assert.equal(state.phase[0], 14); await s.finish();
});

test('일반 로그인의 실제 만료 중단은 저장 삭제/next6을 원래 타이머에서 예약한다', { timeout: 30000 }, async t => {
    const s = await scene(t, false), peer = await scene(t, false, 12346), app = s.app;
    peer.app._gameData.setInt('lanLobbyPort', app._gameData.readInt('lanLobbyPort', 6800).value); peer.app._gameData.set('lanServerAddress', '127.0.0.1');
    await s.network.lanLobby().start(true, false); await peer.network.lanLobby().start(false, false);
    await untilLobby(async () => { await s.network.pollState();await s.network.pumpState(); await peer.network.pollState();await peer.network.pumpState(); return s.network.lanLobby().current()?.participants().length === 2; });
    await s.network.lanLobby().start(true, true);
    await untilLobby(async () => { await s.network.pollState();await s.network.pumpState(); await peer.network.pollState();await peer.network.pumpState(); return s.network.pendingLanBattle() && peer.network.pendingLanBattle(); });
    await peer.finish(); app._gameData.setInt('loginTimeout', 0); await app.platform.extensions.invoke('battle.startLan', () => assert.fail('실제 두 참가자 시작'), app, s.network.pendingLanBattle()); const world = app._campaignWorld, session = world.session();
    // 실제 OS 배송과 만료 판단만 사용하고 Begin/로그인/결과를 직접 바꾸지 않는다.
    for (let count = 0; count < 400 && app._clientLocal.state().next[0] !== 6; count += 1) { app._gameClock.captureFrame(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
    assert.equal(app._clientLocal.state().next[0], 6); assert.equal(app._clientLocal.abortPending().value, 1); assert.equal(app._clientSceneMusicState.resultState, 3); assert.equal(app._campaignWorld, world); assert.equal(s.poll(), true); assert.notEqual(app._campaignWorld, world); await s.finish();
});

test('상대 리스너보다 이른 메뉴 Start의 실제 실패/재시도는 비동기 Poll 뒤 TCP 로그인10으로 진행한다', { timeout: 30000 }, async t => {
    const host = await scene(t, false), peer = await scene(t, false, 12346), scenes = [host, peer];
    peer.app._gameData.setInt('lanLobbyPort', host.app._gameData.readInt('lanLobbyPort', 6800).value); peer.app._gameData.set('lanServerAddress', '127.0.0.1');
    // 두 실제 앱의 메뉴/입력 큐에서 Host/Join을 선택한다.
    for (const [s, choice] of [[host, 2], [peer, 3]]) { s.app._state = AppState.MAIN_MENU; s.app._runScriptCommand({ name: 'Connect', argument: '1' }); s.app._runCampaignInputFrame(); s.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: String(choice) }); s.app._runCampaignInputFrame(); }
    // 양쪽의 네트워크 상태를 진행하며 대기실 참가자가 둘이 될 때까지 기다린다.
    await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.lanLobby().current()?.participants().length === 2); });
    host.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); host.app._runCampaignInputFrame();
    await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.pendingLanBattle()); });
    const app = peer.app, local = app._clientLocal, state = local.state(); await peer.poll(); // 상대는 아직 일반 Fort이므로 실제 게임 listener가 없다.
    const world = app._campaignWorld, wire = world.session().sharedConnectionTransport(); assert.equal(state.phase[0], 8); assert.equal(state.next[0], 9); assert.equal(wire.isOpen(9), false); assert.equal(host.app._surfaceStorage.ownerMode.fort, true);
    const failed = peer.poll(); try { assert.equal(typeof failed.then, 'function'); assert.equal(state.current[0], 8); assert.equal(state.next[0], 0); assert.equal(state.phase[0], 9); assert.throws(() => peer.poll(), /재진입/u); assert.throws(() => app.platform.extensions.invoke('client.assertCanDispose', () => {}, app), /callback/u); } finally { await failed; } assert.equal(state.next[0], 9); // State9를 확정한 뒤 즉시8의 OS 완료를 기다리며 실패도 원문 순서로8을 확정한다.
    await host.poll(); const retried = peer.poll(); try { assert.equal(typeof retried.then, 'function'); assert.equal(state.current[0], 8); assert.equal(state.next[0], 0); assert.equal(state.phase[0], 9); } finally { await retried; } assert.equal(state.phase[0], 8); assert.equal(state.next[0], 9); assert.equal(wire.isOpen(9), true);
    assert.equal(await peer.poll(), true); assert.equal(state.phase[0], 10); assert.equal(local.abortPending().value, 0); assert.equal(app._campaignWorld, world); assert.equal(world.connecting, true); assert.equal(world.session().localConnectionReady(), false); assert.equal(app._campaignProduction.worldBound, false); // 지연 Native 로그인 본문/두 Ready는 다음 c3b의 완료 기준이다.
    await host.finish(); await peer.finish();
});

test('Native 고정 Login F는 실제 현재 Session/전체 Runtime을 빌리고 Fort 복귀 뒤 이전 Login을 보유하지 않는다', { timeout: 30000 }, async t => {
    const s = await readyScene(t, { nativeClientDevices: true }), { app, world, session } = s, game = app._clientGameplay, dispatch = session.sharedConnectionTransport().dispatch;
    assert.equal(session.core().postPop, app._surfaceStorage.postPop); assert.equal(session.core().pop, app._surfaceStorage.pop); assert.equal(session.core().destroy, app._surfaceStorage.baseDestroy); // 현재 World와 장기 건설·전송·삭제가 실제 동일 실행기를 공유한다.
    // 별도 설치 없이 실제 제품 Front의15개 고정 F/길이/observer가 보존됐는지 확인한다.
    for (const [type, entry, length, observer] of NATIVE_LOGIN_RECEIVERS) { const row = dispatch.registration(type); assert.equal(dispatch.snapshotReceiver(type).nativeEntry, entry); assert.equal(row.length, length); assert.equal(row.version, 1); assert.equal(row.mismatch, 0); assert.equal(Boolean(row.packetObserver), observer !== 'empty'); assert.equal(Boolean(row.observer), observer === 'empty'); }
    assert.equal(dispatch.snapshotReceiver(0x32).nativeEntry, 0x0044dc20); // Login의32h도 실제 현재7DWORD 전역 F를 유지한다.
    const fixed = dispatch.snapshotReceiver(0x84), alliance = dispatch.snapshotReceiver(0x78), receive = session.receiveFixedLoginPacket; let calls = 0;
    session.receiveFixedLoginPacket = function (entry, ...args) { calls += 1; assert.equal(entry, 0x004a6f30); assert.equal(game.runtimeCallActive(session), true); return receive.call(this, entry, ...args); }; // 실제 본문은 유지하며 진입값과 배송 구간의 pin만 관측한다.
    try { fixed.invoke(9, null, Uint8Array.of(1, 0x27, 8, 0, 1, 0, 0, 0)); assert.equal(calls, 1); const stamp = game.battleClockStamp().value; assert.equal(game.battleClockOrigin().value, ((stamp | 0) - 1000) >>> 0); assert.equal(game.runtimeCallActive(session), false); assert.throws(() => fixed.invoke(9, null, new Uint8Array()), RangeError); assert.equal(game.runtimeCallActive(session), false); } finally { session.receiveFixedLoginPacket = receive; }
    assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 Ready 공개'), app), true); app._clientInputQueue.pushCommand(0x020000c5, 3, 3); app._runCampaignInputFrame(); assert.equal(await s.poll(), true); const fort = app._campaignWorld; assert.notEqual(fort, world);
    assert.throws(() => fixed.invoke(9, null, Uint8Array.of(1, 0x84, 8, 0, 1, 0, 0, 0)), /실제 현재 Login 미연결/u); assert.equal(game.runtimeCallActive(fort.session()), false); assert.equal(app._campaignWorld, fort);
    assert.throws(() => alliance.invoke(9, null, Uint8Array.of(1, 0x78, 6, 0, 1, 2)), /동맹 통지의 실제 MessageBoard 미연결/u); // CPP localLogin.reset 상태도 동맹 본문 뒤 이 UI 위치에서 실패한다.
    const players = app._clientPlayers.records(), view = new DataView(players.buffer, players.byteOffset, players.byteLength); assert.ok(view.getUint32(180 + 0x54, true) & 4); assert.ok(view.getUint32(360 + 0x54, true) & 2); assert.equal(game.runtimeCallActive(fort.session()), false); await s.finish();
});

test('현재 저장 전투의67h HUD 재생성은 실제 Gump 자식을 교체하고 같은 World를 보존한다', { timeout: 30000 }, async t => {
    const s = await readyScene(t, { nativeClientDevices: true }), { app, world } = s;
    try {
        assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 Ready 공개'), app), true);
        const hud = app._campaignProduction.hud, root = app._clientGump, previous = hud.token, children = Object.values(hud.report().children); app._clientGameplay.battleOptionsOwner()[0xf] = 2;
        const dispatch = world.session().sharedConnectionTransport().dispatch; app._clientLocal.savedGame().value = true; // 실제 Ready 뒤 저장 전투의 선택 조건만 독립 입력으로 둔다.
        dispatch.snapshotReceiver(0x67).invoke(9, null, Uint8Array.of(1, 0x67, 7, 0, 1, 0, 0)); assert.notEqual(hud.token, previous); assert.notEqual(app._campaignProduction.ui.token(), 0); assert.equal(app._clientGameplay.gameAux().refundPercent, 50); assert.equal(root.node(previous), null); assert.equal(root.createState().entries[0], hud.token); assert.equal(app._campaignWorld, world);
        // 실제 기존 자식이 모두 삭제되고 새 HUD가 같은 루트에 도킹되는지 확인한다.
        for (const child of children) assert.equal(root.node(child), null);
        hud.dockForWorld(); assert.ok(hud.node().production); assert.ok(hud.node().minimap);
    } finally { await s.finish(); }
});

// 실제 두 메뉴/OS 소켓과 원래 지연 큐·로그인/타이머에서 서버27h 접두를 확인한다.
test('두 제품 Client의 실제 TCP27h는 원격 Fort를 사용자 작업 namespace에서 준비한다', { timeout: 45000 }, async t => {
    const host = await scene(t, false, 12345, { nativeClientDevices: true }), peer = await scene(t, false, 12346, { nativeClientDevices: true }), scenes = [host, peer], deliveries = []; let failure, cleanupFailure;
    try {
        peer.app._gameData.setInt('lanLobbyPort', host.app._gameData.readInt('lanLobbyPort', 6800).value); peer.app._gameData.set('lanServerAddress', '127.0.0.1');
        // 같은 실제 메뉴 입력으로 대기실 Host/Join을 선택한다.
        for (const [s, choice] of [[host, 2], [peer, 3]]) { s.app._state = AppState.MAIN_MENU; s.app._runScriptCommand({ name: 'Connect', argument: '1' }); s.app._runCampaignInputFrame(); s.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: String(choice) }); s.app._runCampaignInputFrame(); }
        // 양쪽의 네트워크 상태를 진행하며 대기실 참가자가 둘이 될 때까지 기다린다.
        await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.lanLobby().current()?.participants().length === 2); });
        host.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); host.app._runCampaignInputFrame();
        // 모든 Client에 전투 인계가 대기할 때까지 진행한다.
        await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.pendingLanBattle()); });
        await host.poll(); await peer.poll();
        // 실제 Native 수신 외곽의 현재 Runtime pin과 TCP 노드 지연 큐만 관측하고 원래 본문을 그대로 호출한다.
        for (const s of scenes) { const world = s.app._campaignWorld, session = world.session(), tcp = session.sharedConnectionTransport().sharedNetwork().tcp, receive = session.receiveFixedLoginPacket;
            session.receiveFixedLoginPacket = function (entry, sender, connection, packet) { assert.equal(s.app._clientGameplay.runtimeCallActive(session), true); if (connection && tcp.ownsConnection(connection)) { assert.ok(connection.delayQueue); deliveries.push([s === host ? 'host' : 'peer', entry]); } return receive.call(this, entry, sender, connection, packet); };
        }
        // 실제 서버27h가 완료되면 이 접두의 관측을 끝낸다. 다음 gameplay7ah의 고정 F를 우회해 Ready를 만들지 않는다.
        connectionFrames: for (let frame = 0; frame < 1600; frame += 1) {
            // 두 장면의 Poll, 큐, 로그인 타이머를 진행하다 host에 서버 27h 본문이 배달되면 반복을 끝낸다.
            for (const s of scenes) { s.app._gameClock.captureFrame(); await s.poll(); const session = s.app._campaignWorld.session(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); if (deliveries.some(([side, entry]) => side === 'host' && entry === 0x004a7800)) break connectionFrames; }
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.ok(deliveries.some(([side, entry]) => side === 'host' && entry === 0x004a7800));
        const headers = host.app._clientTemplates.headers(), view = new DataView(headers.buffer, headers.byteOffset, headers.byteLength); assert.notEqual(view.getUint32(2 * 20, true), 0);
        assert.equal(scenes.every(s => s.app._campaignWorld.session().localConnectionReady()), false);
        // 같은 실제 World는 아직 연결 중이며 전체 Ready/HUD 공개로 합산하지 않는다.
        for (const s of scenes) assert.equal(s.app._campaignWorld.connecting, true);
    } catch (error) { t.diagnostic('TCP Native deliveries ' + JSON.stringify(deliveries)); failure = error; }
    finally { const results = await Promise.allSettled(scenes.map(s => s.finish())); cleanupFailure = results.find(result => result.status === 'rejected')?.reason; } // 정리 결과를 보관하고 finally 밖에서 첫 오류를 우선 전파한다.
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

// 실제 두 Native 메뉴/OS 소켓과 원래 지연 큐·로그인/타이머로 같은 두 Client를 함께 Ready까지 진행한다. c3c의 두 Ready 관측이다. (2026-12-09 WB04-E1842)
test('두 Native 제품 Client는 전체 Login 뒤 함께 Ready가 되고 HUD·반납을 공유한다', { timeout: 180000 }, async t => {
    const host = await scene(t, false, 12345, { nativeClientDevices: true }), peer = await scene(t, false, 12346, { nativeClientDevices: true }), scenes = [host, peer], deliveries = []; let failure, cleanupFailure;
    try {
        peer.app._gameData.setInt('lanLobbyPort', host.app._gameData.readInt('lanLobbyPort', 6800).value); peer.app._gameData.set('lanServerAddress', '127.0.0.1');
        // 같은 실제 메뉴 입력으로 대기실 Host/Join을 선택한다.
        for (const [s, choice] of [[host, 2], [peer, 3]]) { s.app._state = AppState.MAIN_MENU; s.app._runScriptCommand({ name: 'Connect', argument: '1' }); s.app._runCampaignInputFrame(); s.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: String(choice) }); s.app._runCampaignInputFrame(); }
        // 양쪽의 네트워크 상태를 진행하며 대기실 참가자가 둘이 될 때까지 기다린다.
        await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.lanLobby().current()?.participants().length === 2); });
        host.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); host.app._runCampaignInputFrame();
        // 모든 Client에 전투 인계가 대기할 때까지 진행한다.
        await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.pendingLanBattle()); });
        await host.poll(); await peer.poll();
        // 실제 Native 수신 외곽의 현재 Runtime pin과 고정 진입값만 관측하고 원래 본문을 그대로 호출한다.
        for (const s of scenes) { const world = s.app._campaignWorld, session = world.session(), login = session.receiveFixedLoginPacket, gameplay = session.receiveFixedGameplayPacket;
            session.receiveFixedLoginPacket = function (...args) { deliveries.push([s === host ? 'host' : 'peer', 'login', args[0]]); return login.apply(this, args); };
            session.receiveFixedGameplayPacket = function (...args) { deliveries.push([s === host ? 'host' : 'peer', 'gameplay', args[0]]); return gameplay.apply(this, args); };
        }
        // Ready 합성 없이 실제 로그인/타이머가 양쪽 phase14를 만들 때까지 진행한다.
        readyFrames: for (let frame = 0; frame < 600; frame += 1) {
            // 양쪽이 접속 준비 상태가 될 때까지 최대 600프레임 동안 로그인과 타이머를 진행한다.
            for (const s of scenes) { s.app._gameClock.captureFrame(); await s.poll(); const session = s.app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); }
            if (scenes.every(s => s.app._campaignWorld.session().localConnectionReady())) break readyFrames;
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        // 양쪽이 접속 준비, phase 14, 플레이어 확정 상태인지 확인한다.
        for (const s of scenes) { const session = s.app._campaignWorld.session(); assert.equal(session.localConnectionReady(), true); assert.equal(s.app._clientLocal.state().phase[0], 14); assert.equal(s.app._clientGameplay.player.playerKnown, 1); }
        assert.ok(deliveries.some(([side, kind, entry]) => side === 'host' && kind === 'login' && entry === 0x004a7800));
        assert.ok(deliveries.some(([side, kind]) => side === 'peer' && kind === 'login'));
        // 양쪽 월드는 같은 전투 seed를 공유한다. 일반 gameplay 패킷의 고정 F 계약은 Native Gameplay26F 검사에서 대조한다.
        assert.equal(peer.app._clientGameplay.gameAux().resourcePoolBits, host.app._clientGameplay.gameAux().resourcePoolBits);
        // 호스트 Ready 공개는 HUD/입력/표시를 같은 월드에 묶고 반납은 두 앱을 모두 정리한다.
        assert.equal(host.app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), host.app), true);
        assert.equal(host.app._campaignProduction.worldBound, true);
    } catch (error) { t.diagnostic('TCP Native two-ready deliveries ' + JSON.stringify(deliveries.slice(0, 40))); failure = error; }
    finally { const results = await Promise.allSettled(scenes.map(s => s.finish())); cleanupFailure = results.find(result => result.status === 'rejected')?.reason; }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

// 두 Native 제품 Client의 실제 Start/ACK는 State7~10을 거쳐 두 월드 Ready·완료·반납을 공유한다. EL-9e1e·c4a·c4b3 제품 시작 기준이다. (2026-12-09 WB04-E1849)
test('두 Native 제품 Client의 실제 Start/ACK는 State7~10을 거쳐 두 월드 Ready·완료·반납을 공유한다', { timeout: 180000 }, async t => {
    const host = await scene(t, false, 12345, { nativeClientDevices: true }), peer = await scene(t, false, 12346, { nativeClientDevices: true }), scenes = [host, peer];
    let failure, cleanupFailure; const phases = { host: new Set(), peer: new Set() }, hudReplacements = [];
    try {
        peer.app._gameData.setInt('lanLobbyPort', host.app._gameData.readInt('lanLobbyPort', 6800).value); peer.app._gameData.set('lanServerAddress', '127.0.0.1');
        // 같은 실제 메뉴 입력으로 대기실 Host/Join을 선택한다.
        for (const [s, choice] of [[host, 2], [peer, 3]]) { s.app._state = AppState.MAIN_MENU; s.app._runScriptCommand({ name: 'Connect', argument: '1' }); s.app._runCampaignInputFrame(); s.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: String(choice) }); s.app._runCampaignInputFrame(); }
        await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.lanLobby().current()?.participants().length === 2); });
        // 입장·명단 합의가 양쪽에 보인다.
        for (const s of scenes) assert.equal(s.network.lanLobby().current()?.participants().length, 2);
        host.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); host.app._runCampaignInputFrame();
        await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.pendingLanBattle()); });
        // 실제 State7 정리의 HUD 공장 호출 시점과 이전 World·NSInfo 자식을 관측한다.
        for (const [role, s] of [['host', host], ['peer', peer]]) {
            const app = s.app, create = app._createCampaignProductionHud.bind(app), previousWorld = app._campaignWorld;
            app._createCampaignProductionHud = production => { const before = { role, previousWorld, world: app._campaignWorld, phase: app._clientLocal.state().phase[0], current: app._clientLocal.state().current[0] }; const ui = create(production), token = production.hud.node().knowledge; hudReplacements.push({ ...before, token, currentToken: app._clientNsInfo.current, worldBound: production.worldBound, session: production.session, node: app._clientGump.node(token) }); return ui; };
        }
        const note = (name, app) => { const state = app._clientLocal.state(); phases[name].add(`${state.phase[0]}/${state.current[0]}/${state.next[0]}`); };
        // host와 peer의 현재 phase/current/next 조합을 기록한다.
        for (const [name, s] of [['host', host], ['peer', peer]]) note(name, s.app);
        await host.poll(); await peer.poll();
        assert.equal(hudReplacements.length, 2);
        for (const row of hudReplacements) { assert.equal(row.phase, 6); assert.equal(row.current, 7); assert.ok(row.previousWorld); assert.equal(row.world, row.previousWorld); assert.equal(row.worldBound, false); assert.equal(row.session, null); assert.ok(row.token && row.node); assert.equal(row.currentToken, row.token); }
        // State7 인계: 양쪽 요청이 소비되고 서로 다른 일반 World가 준비된다.
        assert.equal(host.network.pendingLanBattle().consumed, true);
        assert.equal(peer.network.pendingLanBattle().consumed, true);
        const hostWorld = host.app._campaignWorld, peerWorld = peer.app._campaignWorld;
        assert.ok(hostWorld && peerWorld); assert.notEqual(hostWorld, peerWorld);
        assert.equal(hostWorld.connecting, true); assert.equal(peerWorld.connecting, true);
        // host와 peer의 현재 phase/current/next 조합을 기록한다.
        for (const [name, s] of [['host', host], ['peer', peer]]) note(name, s.app);
        // State8~10을 거쳐 양쪽 Ready까지 실제 로그인/타이머로만 진행한다.
        readyFrames: for (let frame = 0; frame < 600; frame += 1) {
            // 양쪽 상태를 진행하며 각 단계 뒤의 상태 조합을 기록한다.
            for (const [name, s] of [['host', host], ['peer', peer]]) {
                s.app._gameClock.captureFrame(); note(name, s.app); await s.poll(); note(name, s.app);
                const session = s.app._campaignWorld.session();
                session.pollLocalConnectionState(); note(name, s.app); session.pumpLocalConnection(); note(name, s.app); session.runConnectionLoginTimer();
                note(name, s.app);
                if (s.app._clientLocal.state().phase[0] === 14 && s.app._clientGameplay.player.playerKnown === 1) { /* 이 쪽 Ready */ }
            }
            if (scenes.every(s => s.app._campaignWorld.session().localConnectionReady())) break readyFrames;
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        // 양쪽이 준비 완료, phase 14, 플레이어 확정이며 World가 접속 중 표시를 유지하는지 확인한다.
        for (const s of scenes) {
            assert.equal(s.app._campaignWorld.session().localConnectionReady(), true);
            assert.equal(s.app._clientLocal.state().phase[0], 14);
            assert.equal(s.app._clientGameplay.player.playerKnown, 1);
            assert.equal(s.app._campaignWorld.connecting, true);
        }
        assert.ok([...phases.host].some(key => key.startsWith('8/')) && [...phases.peer].some(key => key.startsWith('8/')));
        assert.ok([...phases.host, ...phases.peer].some(key => key.startsWith('10/')));
        assert.ok(scenes.every(s => [...(s === host ? phases.host : phases.peer)].some(key => key.startsWith('14/'))));
        t.diagnostic('TCP Native two-app phases ' + JSON.stringify({ host: [...phases.host], peer: [...phases.peer] }));
        // 양쪽 완료는 같은 월드를 HUD에 묶고 실제 전체 저장을 남긴다.
        assert.equal(host.app._clientGameplay.gameAux().resourcePoolBits, peer.app._clientGameplay.gameAux().resourcePoolBits);
        // 양쪽의 battle.finishConnection 확장을 호출해 실제 접속 완료 처리가 되는지 확인한다.
        for (const s of scenes) assert.equal(s.app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 완료'), s.app), true);
        for (const [s, world] of [[host, hostWorld], [peer, peerWorld]]) { assert.equal(s.app._campaignWorld, world); assert.equal(world.connecting, false); assert.ok(s.app._campaignUserInput); assert.equal(s.app._campaignProduction.worldBound, true); assert.equal(s.app._campaignProduction.session, world.session()); }
        // HUD 공개와 별개인 실제 Begin·타이머 후반을 정상 입력으로 완료한 뒤 저장을 확인한다.
        host.app._clientInputQueue.pushCommand(0x020000f5, 0, 0); host.app._runCampaignInputFrame();
        for (let frame = 0; frame < 600; frame++) { // 양쪽 원격 전달·현재 타이머를 끝까지 진행한다.
            for (const s of scenes) { // 각 앱의 같은 실제 Session만 진행하고 준비 표식을 대입하지 않는다.
                s.app._gameClock.captureFrame(); await s.poll();
                const session = s.app._campaignWorld.session();
                await session.pollLocalConnectionStateAsync(); session.pumpLocalConnection(); session.runConnectionLoginTimer();
                s.app._clientGump.lifetime().cleanup(); s.app._clientGump.idle();
            }
            if (scenes.every(s => s.app._clientLocal.loginEnd().value === 0)) break;
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        for (const s of scenes) { // phase14의 준비 상태만으로 완료를 가정하지 않는다.
            assert.equal(s.app._clientLocal.loginEnd().value, 0, '실제 시작 타이머 완료');
            assert.equal(s.app._clientLocal.begin().value, 0, '실제 Begin 소비');
        }
        // 양쪽의 전체 저장 파일이 생겼고 크기가 976바이트인지 확인한다.
        for (const s of scenes) { const saved = s.host.savedState.path(); assert.ok(fs.existsSync(saved), '실제 전체 저장'); assert.equal(fs.readFileSync(saved).length, 976); }
    } catch (error) { t.diagnostic('TCP Native two-app phases ' + JSON.stringify({ host: [...phases.host], peer: [...phases.peer] })); failure = error; }
    finally { const results = await Promise.allSettled(scenes.map(s => s.finish())); cleanupFailure = results.find(result => result.status === 'rejected')?.reason; }
    if (failure) throw failure; if (cleanupFailure) throw cleanupFailure;
});

// 제품 공장의 장기26F는 code entry로 현재 전체 Session을 빌리며 이전 World를 보유하지 않는다.
test('Native Gameplay26F는 실제 제품의 현재 Runtime과 Fort 복귀 뒤 새 Session을 선택한다', { timeout: 30000 }, async t => {
    const s = await readyScene(t, { nativeClientDevices: true }), { app, world, session } = s, game = app._clientGameplay, dispatch = session.sharedConnectionTransport().dispatch, previous = session.receiveFixedGameplayPacket; let calls = 0;
    session.receiveFixedGameplayPacket = function (entry, packet) { calls += 1; assert.equal(game.runtimeCallActive(session), true); return previous.call(this, entry, packet); }; // 실제 기존 본문과 첫 실패를 그대로 유지한다.
    try {
        // 현재 표의26개 metadata와 고정 entry를 확인하고 packet.kind가 다른 짧은 실제 입력을 각 F에 전달한다.
        for (const [type, entry, length, observer] of NATIVE_GAMEPLAY_RECEIVERS) { const row = dispatch.registration(type), fixed = dispatch.snapshotReceiver(type); assert.equal(fixed.nativeEntry, entry); assert.deepEqual([row.length, row.version, row.mismatch, Boolean(row.observer), Boolean(row.packetObserver)], [length, 1, 0, observer === 'empty', !['none', 'empty'].includes(observer)]); let error; try { fixed.invoke(0, null, Uint8Array.of(1, 0xfd, 4, 0)); } catch (cause) { error = cause; } assert.doesNotMatch(error?.message ?? '', /실제 현재 Session|알 수 없는 고정 gameplay/u); assert.equal(game.runtimeCallActive(session), false); }
        assert.equal(calls, 26);
        const packet = Uint8Array.of(1, 0xfd, 12, 0, 0, 0, 0, 0, 0, 0, 0, 0), data = new DataView(packet.buffer), revision = app._clientLocal.metaRebuild(), before = revision.value, snapshot = game.camera().snapshot().bytes.slice(); data.setFloat32(4, 80, true); data.setFloat32(8, 60, true); // 다른 packet.kind여도34h의 불변 F가 실제 카메라 목표를 쓴다.
        dispatch.snapshotReceiver(0x34).invoke(0, null, packet); assert.equal(calls, 27); assert.deepEqual([...game.camera().target().pixels], [640, 300]); assert.equal(revision.value, (before + 1) >>> 0); assert.deepEqual(game.camera().snapshot().bytes, snapshot); assert.equal(game.runtimeCallActive(session), false);
    } finally { session.receiveFixedGameplayPacket = previous; }
    const fixed = dispatch.snapshotReceiver(0x34); assert.equal(app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 Ready 공개'), app), true); app._clientInputQueue.pushCommand(0x020000c5, 3, 3); app._runCampaignInputFrame(); assert.equal(await s.poll(), true); const fort = app._campaignWorld, current = fort.session(), receive = current.receiveFixedGameplayPacket; assert.notEqual(fort, world); let forwarded = 0;
    current.receiveFixedGameplayPacket = function (entry, packet) { forwarded += 1; assert.equal(entry, 0x004333f0); assert.equal(game.runtimeCallActive(current), true); return receive.call(this, entry, packet); }; // 지난 F도 배송 시점의 실제 새 Session을 고른다.
    try { assert.throws(() => fixed.invoke(0, null, Uint8Array.of(1, 0xfd, 4, 0)), RangeError); assert.equal(forwarded, 1); assert.equal(game.runtimeCallActive(current), false); } finally { current.receiveFixedGameplayPacket = receive; }
    await s.finish();
});

test('1ah가 예약한 next7은 대기실 요청 없이 같은 State7/8 부모로 host 전투를 준비한다', async t => {
    // 실제 대기실이 만든 Zone 바이트를 보관한 뒤 대기실은 닫고, 1ah 수신이 쓰는 같은 next7/Zone/주소만 직접 쓴다(2026-12-18 E2801).
    const s = await scene(t), app = s.app, local = app._clientLocal, state = local.state(), before = app._campaignWorld;
    const zone = local.zonePackets().acquire(state.next[32]).slice();
    s.network.closeLobby(); assert.equal(local.zonePackets().size, 0); assert.equal(state.next[0], 0);
    state.next[0] = 7; state.next[31] = s.gamePort; state.next[32] = local.zonePackets().adopt(zone); local.zonePending().value = 1;
    new Uint8Array(state.next.buffer, state.next.byteOffset, state.next.byteLength).set([122, 108, 111, 99, 97, 108, 44, 42, 0], 0x54);
    s.network.client().menu().dispatchNativeBattleStart({ network: {}, meta: null, device: {} }, false);
    assert.ok(s.network.pendingNativeBattle());
    await s.poll();
    assert.equal(s.network.pendingNativeBattle(), null);
    assert.notEqual(app._campaignWorld, before); assert.equal(state.phase[0], 8); assert.equal(state.old[0], 7); assert.equal(state.next[0], 9); assert.equal(state.current[0], 0);
    assert.equal(local.zonePackets().size, 0); assert.equal(app._campaignWorld.connecting, true);
    assert.equal(app._campaignWorld.session().sharedConnectionTransport().role, 'LanHost');
    await s.finish(); assert.equal(app._surfaceStorage.borrowed, false); assert.equal(app._clientGameplay.borrowed(), false);
});

test('일반 Fort에서의 메타 진입 정리는 Native 전체 저장을 거친다', async t => {
    // State19 부모가 World를 반납하기 전에 cpppj처럼 현재 Fort를 저장하는지만 확인한다. 뒤의 메타 설치 성공 여부는 보지 않는다(2026-12-18 E2802).
    const s = await scene(t, false), app = s.app, state = app._clientLocal.state(), saved = [];
    const save = s.network.saveFortSnapshot.bind(s.network);
    s.network.saveFortSnapshot = (slot, battle) => { saved.push(battle); return save(slot, battle); };
    state.current[0] = 19; state.next[0] = 0;
    await Promise.resolve().then(() => app.platform.extensions.invoke('multiplayer.installMetaState', () => assert.fail('State19 부모'), app, s.network, () => {})).catch(() => {});
    assert.deepEqual(saved, [false]);
    await s.finish();
});

// 시작된 LAN 전투(이 장면은 주최 쪽)에서 원문 LeaveBattle(인자1, 퇴각)은 cpppj CP1551처럼 입력 명령 확장(`input.command`)의 일반 이탈 부모가 받아 결과(Outcome3)·abort·next6을 예약한다. (2026-12-24 E2998, EL-9-90)
test('LAN 전투의 LeaveBattle 1(퇴각)은 일반 이탈 부모가 받아 next6을 예약한다(EL-9-90)', { timeout: 30000 }, async t => {
    const s = await scene(t), app = s.app; await s.start(); const session = app._campaignWorld.session(), state = app._clientLocal.state(), world = app._campaignWorld;
    app._gameData.setInt('minBattlePlayers', 1);
    // 로컬 접속이 준비될 때까지 최대 400번 Poll, 큐 전달, 로그인 타이머를 진행한다.
    for (let count = 0; count < 400 && !session.localConnectionReady(); count += 1) { app._gameClock.captureFrame(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
    assert.equal(session.localConnectionReady(), true); assert.equal(state.phase[0], 14);
    const mode = { battle: app._surfaceStorage.ownerMode.battle, fort: app._surfaceStorage.ownerMode.fort, challenge: app._surfaceStorage.ownerMode.challenge, missionPost: app._clientGameplay.world.missionPost, known: app._clientGameplay.player.playerKnown };
    const event = { code: (0x020000c5 | InputCode.command) >>> 0, x: 1, y: 1 }; const run = app.platform.extensions.invoke('input.command', () => null, app, event); const fallback = run === null; if (run) run();
    const after = { fallback, next: state.next[0], world: app._campaignWorld === world, phase: state.phase[0], mode, abort: app._clientLocal.abortPending().value, outcome: app._clientSceneMusicState?.resultState };
    assert.deepEqual({ fallback: after.fallback, next: after.next, world: after.world, phase: after.phase, abort: after.abort, outcome: after.outcome }, { fallback: false, next: 6, world: true, phase: 14, abort: 1, outcome: 3 }); assert.equal(mode.battle, true);
    // 메인 메뉴 창이 열릴 때까지 최대 20번 진행하며 상태 변화를 기록한다.
    const trace = []; for (let count = 0; count < 20 && !app._mainMenu.dialog; count += 1) { const value = s.poll(); if (value?.then) await value; trace.push([state.phase[0], state.next[0], Boolean(app._campaignWorld), Boolean(app._mainMenu.dialog)]); await new Promise(resolve => setTimeout(resolve, 20)); }
    console.log('EL990 trace', JSON.stringify(trace.slice(0, 8)), JSON.stringify(app._mainMenu.dialog?.buttons?.map(button => [button.label, button.command?.name, button.command?.argument])));
    await s.finish();
});
