// JoinTestBattle·ViewMeta의 실제 제품 입력 caller를 검사한다. Fort 무월드 장면의 Guide/Gump 우선·선행 저장·이름 관문·Source 선택·서버 검증을 실제 장면으로 대조하며 World 생성 합성은 하지 않는다. (2026-12-09 WB04-E1856)
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { MessageChannel } from 'node:worker_threads';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { SECTION_NAMES } from '../../webpj/www/assets/fort.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { prepareNativeFortState } from '../../webpj/www/editor/native-fort-state.js';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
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

// NoWorld의 같은 실제 Fort 저장 물리를 준비하고 조인 저장 파일명을 고정한다.
function prepareNoWorld(s, name = 'product-join-input.fort') {
    const { app } = s;
    prepareNativeFortState(false, s.context, s.devices);
    const templates = app._clientTemplates, storage = app._surfaceStorage, game = app._clientGameplay, local = app._clientLocal, slot = game.player.templateOwner >>> 0, records = new Uint8Array(120);
    records.set([2, 1, 3, 4, 5, 6]);
    const sections = SECTION_NAMES.map(() => new Uint8Array()); sections[SECTION_NAMES.indexOf('State')] = new Uint8Array(28); sections[SECTION_NAMES.indexOf('State')][17] = 1; sections[SECTION_NAMES.indexOf('Territory')] = records;
    templates.install(slot, { sections, territory: records }, name); game.player.battleOwner = 1; app._gameData.setInt('readOnlyForts', 0); app.platform.extensions.invoke('client.optionsInterpreted', () => assert.fail('실제 옵션 해석 미연결'), app);
    const islands = storage.islands, view = new DataView(islands.buffer, islands.byteOffset, islands.byteLength); view.setUint32(0, 1, true); view.setUint32(8, 1, true); view.setUint32(12, 0, true); islands[16] = 0; storage.chunks.at(0, 0).island = 0;
    return { app, templates, storage, game, local, slot };
}
// 실제 제품 입력 루프와 같은 확장 호출로 분기를 선택한다.
function caller(app, event) { return app.platform.extensions.invoke('input.command', () => null, app, event); }

test('제품 입력 caller는 JoinTestBattle·ViewMeta만 실제 분기로 연결하고 나머지는 기존 부모에 남긴다', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        assert.equal(typeof caller(app, { code: 0x0200002b, x: 0, y: 0 }), 'function');
        assert.equal(typeof caller(app, { code: 0x02000013, x: 0, y: 7 }), 'function');
        assert.equal(caller(app, { code: 0x0200002a, x: 0, y: 0 }), null);
    } finally { s.finish(); }
});

test('제품 JoinTestBattle 뗌은 저장·이름·Source를 전혀 선택하지 않는다', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        const { local } = prepareNoWorld(s), before = local.blocks().map((words) => words.slice()), random = app._clientRandom.game.state;
        assert.equal(caller(app, { code: 0x0200002b | InputCode.release, x: 0, y: 0 })(), true);
        assert.equal(s.files.work.read('product-join-input.fort'), null);
        assert.deepEqual(local.blocks().map((words) => words.slice()), before);
        assert.equal(app._clientRandom.game.state, random);
        assert.equal(app._campaignWorld, null);
    } finally { s.finish(); }
});

test('제품 JoinTestBattle 거부 이름은 실제 전체 저장 뒤 이름 관문에서 멈추고 Source를 선택하지 않는다', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        const { local, game } = prepareNoWorld(s), before = local.blocks().map((words) => words.slice());
        app._clientSubscriber.handle().fill(0); app._clientSubscriber.handle().set(Buffer.from('visitor'));
        const action = caller(app, { code: local.joinTestBattleCommand().value, x: 0, y: 0 });
        assert.equal(action(), true);
        const file = s.files.work.read('product-join-input.fort'); assert.equal(file[0], 0x46);
        assert.deepEqual(local.blocks().map((words) => words.slice()), before);
        assert.equal(app._campaignWorld, null);
        assert.equal(game.server().value, true);
    } finally { s.finish(); }
});

test('제품 JoinTestBattle 허용 이름은 NoWorld에서 실제 저장·phase29·current7 뒤 Meta Source 부재를 기록한다', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        const { local } = prepareNoWorld(s);
        app._clientSubscriber.handle().fill(0); app._clientSubscriber.handle().set(Buffer.from('zsimpson'));
        local.testBattleAddress().fill(0); local.testBattleAddress().set(Buffer.from('tcp,127.0.0.1:6799,c'));
        const action = caller(app, { code: local.joinTestBattleCommand().value, x: 0, y: 0 });
        assert.throws(() => action(), /실제 TCP\/Meta Source 미연결/);
        const file = s.files.work.read('product-join-input.fort'); assert.equal(file[0], 0x46);
        assert.equal(local.state().phase[0], 29); assert.equal(local.state().current[0], 7);
        assert.equal(app._campaignWorld, null);
    } finally { s.finish(); }
});

test('제품 Native 전투 UI 부모는 고정 Source를 검증하고 1ah 예약은 같은 next7/Zone에서만 유효하다', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        const menu = app.platform.extensions.invoke('network.client', () => assert.fail('실제 자연 Client 미연결'), app).client().menu();
        assert.equal(typeof menu.dispatchNativeBattleStart, 'function');
        assert.throws(() => menu.dispatchNativeBattleStart(null, true), /Source 계약/);
        assert.throws(() => menu.dispatchNativeBattleStart({}, true), /Source 계약/);
        assert.throws(() => menu.dispatchNativeBattleStart({ network: {}, device: {} }, 1), /직접 실행 구분/);
        const network = app.platform.extensions.invoke('network.client', () => assert.fail('실제 자연 Client 미연결'), app), next = app._clientLocal.state().next;
        next[0] = 7; next[32] = 41;
        menu.dispatchNativeBattleStart({ network: {}, device: {} }, false);
        assert.ok(network.pendingNativeBattle());
        next[32] = 42; assert.equal(network.pendingNativeBattle(), null); // 다른 Zone token의 next7에는 옛 Source를 쓰지 않는다.
        next[32] = 41; next[0] = 3; assert.equal(network.pendingNativeBattle(), null);
        next[0] = 0; next[32] = 0;
    } finally { s.finish(); }
});

test('제품 ViewMeta 뗌은 갈고리 없이 소비만 하고 잘못된 서버는 실제 안내 뒤 curServer 0을 쓴다', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        const command = app._clientLocal.viewMetaCommand().value;
        const beforeCur = app._gameData.get('curServer');
        assert.equal(caller(app, { code: command | InputCode.release, x: 0, y: 0 })(), true);
        assert.equal(app._gameData.get('curServer'), beforeCur);
        assert.equal(caller(app, { code: command, x: 0, y: (5 << 16) | 3 })(), true);
        assert.equal(app._gameData.get('curServer'), '0');
    } finally { s.finish(); }
});

test('제품 ViewMeta 유효 서버는 실제 목록 검증 뒤 World 없는 Descend를 거절한다', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        const command = app._clientLocal.viewMetaCommand().value;
        const beforeCur = app._gameData.get('curServer');
        assert.throws(() => caller(app, { code: command, x: 0, y: ((0xffff << 16) | 7) >>> 0 })(), /실제 현재 Session 없음/);
        assert.equal(app._gameData.get('curServer'), beforeCur);
    } finally { s.finish(); }
});

// 단독 대기실 Start로 실제 TCP 전송을 묶은 월드를 준비한다. Ready는 진행하지 않는다.
async function soloBattleWorld(t, holder) {
    const s = multiplayerFortScene(t), app = s.app, sessions = [];
    app._mods = manager(t, app);
    // host의 LAN 포트 열기를 MessageChannel과 LanSocketSession으로 대신해 port를 renderer에 전달한다.
    s.host.lan.open = async (token) => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1))); for (const listener of s.listeners.get('message') ?? []) listener({ source: app._view(), origin: app._view().location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); };
    holder.push({ finish: async () => { await s.finish(); await Promise.all(sessions.map((session) => session.dispose())); } });
    app._gameData.set('registeredSubId', 12345); app._gameData.set('lastMultiplayerFort', 'GeneralStart');
    app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll(); acceptPlayerName(app, 'GeneralOwner');
    // 로비 포트와 다른 게임 포트를 고를 때까지 다시 고른다.
    const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
    app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
    await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true);
    await untilLobby(async () => { app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); return s.network.lanLobby().battleRequest(); });
    await app.platform.extensions.invoke('battle.startLan', () => assert.fail('제품 일반 준비 API'), app, s.network.lanLobby().battleRequest());
    assert.ok(app._campaignWorld); assert.equal(app._campaignWorld.connecting, true);
    return s;
}

test('제품 JoinTestBattle 허용 이름은 실제 TCP Source를 선택하고 current7 없는 직접 인계를 거부한다', { timeout: 120000 }, async (t) => {
    const holder = []; t.after(async () => { await Promise.allSettled(holder.map((s) => s.finish())); });
    const s = await soloBattleWorld(t, holder), { app } = s;
    const wire = app._campaignWorld.session().sharedConnectionTransport();
    assert.ok(wire); assert.ok(wire.sharedNetwork().tcp);
    // 같은 전투 월드의 실제 전송에서 제품 Source 선택 장치가 실물을 돌려준다.
    const editorState = new NetstormEditorState(app, s.files, s.host.savedState);
    const source = editorState.currentNativeBattleSource();
    assert.equal(source.device, wire); assert.ok(source.network.tcp);
    // 1bh 직접 실행은 current7이 아니면 State7 몸체를 시작하지 않고 거부하며 현재 전투 World를 그대로 둔다.
    const menu = app.platform.extensions.invoke('network.client', () => assert.fail('실제 자연 Client 미연결'), app).client().menu(), world = app._campaignWorld;
    await assert.rejects(async () => menu.dispatchNativeBattleStart(source, true), /State7|current7|next7/);
    assert.equal(app._campaignWorld, world);
});

test('메타 장면의 Native 전투 Source는 현재 Meta Runtime의 SharedNetwork를 선택한다(EL-9-18)', (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    const editorState = new NetstormEditorState(app, s.files, s.host.savedState);
    // World·편집 전송이 없으면 원문 Source 부재 오류를 유지한다.
    s.network.metaRuntime = () => null;
    assert.throws(() => editorState.currentNativeBattleSource(), /TCP\/Meta Source 미연결/u);
    // 현재 Meta Runtime이 있으면 같은 객체가 meta·device이고 network는 그 SharedNetwork다.
    const shared = { tcp: {} }, meta = { sharedNetwork: () => shared };
    s.network.metaRuntime = () => meta;
    const source = editorState.currentNativeBattleSource();
    assert.equal(source.network, shared); assert.equal(source.meta, meta); assert.equal(source.device, meta);
});
