// 실제 메뉴의 Connect 흐름이 만든 멀티 Fort로 자연 상태 분배기의 State19 메타 World 설치를 검사한다(E2768). 창은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { MessageChannel } from 'node:worker_threads';
import { createRequire } from 'node:module';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { NetstormNetworkClient } from '../src/network/netstorm-network-client.js';
import { LanSocketPort } from '../src/network/lan-socket-port.js';
import { AppState } from '../../webpj/www/netstorm.js';
import { retireNetstormStateWorld } from '../../webpj/www/core/netstorm-state-world.js';
// 메인 프로세스의 실제 소켓 세션만 Node MessagePort로 연결한다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js');
// Node의 event 인자를 Electron MessageEvent 외형으로 바꾼다.
function mainPort(port) { const listeners = new Map(); return { on: (name, listener) => { const wrapped = name === 'message' ? data => listener({ data }) : listener; listeners.set(listener, wrapped); port.on(name, wrapped); }, off: (name, listener) => port.off(name, listeners.get(listener)), start: () => port.start(), postMessage: value => port.postMessage(value), close: () => port.close() }; }

test('자연 상태 분배기의 State19는 Connect가 만든 Fort/Core로 메타 World를 설치한다', { timeout: 60000 }, async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), { app } = scene, { port1, port2 } = new MessageChannel(), channel = new LanSocketPort(port2), hostSession = new LanSocketSession(mainPort(port1));
    let network;
    try {
        app._gameData.set('lastMultiplayerFort', 'MetaStateScene');
        app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail(), app); scene.poll(); acceptPlayerName(app, 'Owner');
        scene.host.rootServers.load = () => null;
        network = new NetstormNetworkClient(app, scene.host, { openChannel: async () => channel });
        app._state = AppState.MAIN_MENU;
        const client = network.client(), seen = [];
        // 19 확정 뒤 원문이 고른 21 로그인의 첫 진행 표시에서 메타 World를 관찰하고 네트워크 진행을 멈춘다.
        const stop = new Error('21 첫 진행 표시에서 관찰 종료');
        const ui = Object.fromEntries(['request', 'processState', 'tell', 'refreshInfo', 'recreateHud', 'battleState', 'chatReceive'].map(name => [name, () => { throw new Error('선택하지 않은 메타 UI: ' + name); }]));
        ui.progress = () => { const state = app._clientLocal.state(); seen.push({ current: state.current[0], world: app._campaignWorld, challenge: app._surfaceStorage.ownerMode.challenge, server: app._clientGameplay.server().value, boss: app._clientGameplay.boss().value, cs: client.challengeGlobals().current, known: app._clientGameplay.player.playerKnown, loaded: app._campaignWorld?.session().loaded }); throw stop; };
        const driver = await network.activateState(ui), state = app._clientLocal.state();
        state.current[0] = 19;
        await assert.rejects(driver.run(), error => error === stop);
        assert.equal(seen.length, 1);
        const [observed] = seen;
        assert.equal(observed.current, 21, '19 확정 뒤 원문 21 요청');
        assert.ok(observed.world, '메타 World 설치');
        assert.equal(observed.challenge, true);
        assert.equal(observed.server, false);
        assert.equal(observed.boss, false);
        assert.ok(observed.cs, '메타 CS 준비');
        assert.equal(observed.known, 0);
        assert.equal(observed.loaded, false);
        // 메타 World는 메인 메뉴 상태의 게임 표시 대상이며 뒤 프레임이 World를 교체하거나 오류 없이 진행해야 한다.
        assert.equal(app._campaignDisplayActive(), true);
        ui.progress = () => {}; app._canvas = {}; app._render = () => {}; app._startFrameLoop = () => {};
        let stamp = 0;
        // 메타 World가 설치된 뒤 5프레임을 더 진행한다.
        for (let index = 0; index < 5; index += 1) { app._onFrame(stamp += 25); await new Promise(resolve => setImmediate(resolve)); }
        assert.equal(app._campaignWorld, observed.world);
        assert.equal(app._errorReport ?? null, null);
        // 다른 State가 World를 정리하는 같은 경로로 메타 World·입력을 반납한 뒤에도 프레임이 진행해야 한다.
        retireNetstormStateWorld(app);
        assert.equal(app._campaignWorld ?? null, null);
        assert.equal(app._campaignUserInput ?? null, null);
        // World를 반납한 뒤에도 2프레임이 문제없이 진행되는지 돌려 본다.
        for (let index = 0; index < 2; index += 1) { app._onFrame(stamp += 25); await new Promise(resolve => setImmediate(resolve)); }
    } finally {
        await network?.dispose(); channel.dispose(); await hostSession.dispose(); await scene.finish();
    }
});

test('State19는 현재 Fort 파일이 없으면 19를 확정하지 않고 World를 게시하지 않는다', { timeout: 60000 }, async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), { app } = scene, { port1, port2 } = new MessageChannel(), channel = new LanSocketPort(port2), hostSession = new LanSocketSession(mainPort(port1));
    let network;
    try {
        app._gameData.set('lastMultiplayerFort', 'MetaStateMissing');
        app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail(), app); scene.poll(); acceptPlayerName(app, 'Owner');
        scene.host.rootServers.load = () => null;
        network = new NetstormNetworkClient(app, scene.host, { openChannel: async () => channel });
        app._state = AppState.MAIN_MENU;
        const ui = Object.fromEntries(['progress', 'request', 'processState', 'tell', 'refreshInfo', 'recreateHud', 'battleState', 'chatReceive'].map(name => [name, () => { throw new Error('선택하지 않은 메타 UI: ' + name); }]));
        const driver = await network.activateState(ui), state = app._clientLocal.state();
        app._clientFort.currentBytes().set(Buffer.from('NoSuchMetaFort\0', 'latin1')); // 파일이 없는 현재 이름만 바꾼다.
        state.current[0] = 19;
        await assert.rejects(driver.run(), /편집 파일이 없습니다/u);
        assert.equal(state.current[0], 19, '실패한 준비는 공통 확정하지 않는다');
        assert.equal(app._campaignWorld ?? null, null);
    } finally {
        await network?.dispose(); channel.dispose(); await hostSession.dispose(); await scene.finish();
    }
});

test('전투 하강이 예약한 next19는 제품 프레임에서 자연 상태 분배기를 만들고 메타 장면까지 준비한다', { timeout: 60000 }, async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), { app } = scene, sessions = [], errors = [];
    // 프레임 오류는 앱이 console.error로 보고하므로 모아서 하나도 없어야 한다.
    const original = console.error; console.error = (...args) => { errors.push(args.map(String).join(' ')); original(...args); };
    t.after(() => { console.error = original; });
    // 보호 preload처럼 요청 token의 실제 MessagePort를 같은 창 메시지로 인계한다.
    scene.host.lan.open = async token => { const view = app._view(), { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of [...scene.listeners.get('message') ?? []]) listener({ source: view, origin: view.location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); };
    scene.host.localRoot = { exists: () => false };
    try {
        app._gameData.set('lastMultiplayerFort', 'MetaDescendScene');
        app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail(), app); scene.poll(); acceptPlayerName(app, 'Owner');
        scene.host.rootServers.load = () => null;
        app._state = AppState.MAIN_MENU; app._canvas = {}; app._render = () => {}; app._startFrameLoop = () => {};
        const local = app._clientLocal, next = local.state().next;
        next[0] = 19; next[0x44 / 4] = 0xffffffff; // 원문 RequestFortDescend의 로컬 LAN 선택(-1) 결과다.
        let stamp = 0;
        // 메타 World가 설치될 때까지 최대 40프레임을 진행한다.
        for (let index = 0; index < 40 && !app._campaignWorld; index += 1) { app._onFrame(stamp += 25); await new Promise(resolve => setImmediate(resolve)); }
        // 메타 World가 설치된 뒤 5프레임을 더 진행한다.
        for (let index = 0; index < 5; index += 1) { app._onFrame(stamp += 25); await new Promise(resolve => setImmediate(resolve)); }
        assert.ok(app._campaignWorld, '자연 진입의 메타 World');
        assert.equal(app._surfaceStorage.ownerMode.challenge, true);
        assert.deepEqual(errors, []);
    } finally {
        await scene.finish(); await Promise.all(sessions.map(session => session.dispose()));
    }
});
