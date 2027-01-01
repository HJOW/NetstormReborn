// 끊김 감시→서버 장애 저장→재접속 읽기→takeover 인계를 한 프로세스 두 Client로 검사한다. 창은 실행하지 않는다. (2026-12-09 WB04-E1874)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { gzipSync } from 'node:zlib';
import path from 'node:path'; // 시험 전용 사용자 저장 경로의 부모만 만든다.
import { createRequire } from 'node:module';
import { MessageChannel } from 'node:worker_threads';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { createElectronPlatform } from '../src/platform/game-platform.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { RawTerrainStamp } from '../../webpj/www/core/raw-terrain-stamp.js'; // 실제 첫 프레임의 장기 캐시 생성 전후만 관측한다.
import { nameHash } from '../../webpj/www/assets/type-flags.js'; // 시험 Fort의 TypeNames는 현재 실제 TYPE 이름 해시로 작성한다.
import { RawNormalTerrainWorldBinding } from '../../webpj/www/core/raw-normal-terrain-world-binding.js'; // 실제 지형 상위 호출의 수명만 관측한다.
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js'; // 실제 선택된 Fort Deck 입력을 관찰한다.
import { FortTypeConversionStorage } from '../../webpj/www/core/fort-type-conversion-storage.js'; // 저장 Deck이 실제로 사용한 변환표만 관측한다.
import { RawProductionDeck } from '../../webpj/www/core/raw-production-deck.js'; // 생산 재계산의 실제 Deck 호출만 관측한다.
import { RawCampaignProductionBindings } from '../../webpj/www/core/raw-campaign-production-bindings.js'; // 저장 Deck 복원 직후 실제 생산 재계산을 관측한다.
import { CrtRandom, GameRandom } from '../../webpj/www/core/random.js'; // 실제 재시드·난수 호출의 소유자와 결과만 관측한다.
import { makeClientSavedStateReader } from '../../webpj/www/editor/client-saved-state-reader.js';
import { ClientLanRecovery } from '../src/network/client-lan-recovery.js';
import { deleteLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { readLanRecoveryCheckpoint } from '../src/network/lan-recovery-store.js';
import { acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { chooseLobbyPort, untilLobby } from './lan-battle-lobby-support.mjs';
import { AppState } from '../../webpj/www/netstorm.js';
import { ClientPhase } from '../../webpj/www/core/client-state.js'; // 안내 표시 뒤 실제 공통 호스트 단계를 확인한다.
import { ModGameHost } from '../../webpj/www/modding/mod-game-host.js';
import { ModManager } from '../../webpj/www/modding/mod-manager.js';
import { ModStore } from '../../webpj/www/modding/mod-store.js';
import { readModPackage } from '../../webpj/www/modding/mod-package.js';
import { RawUberRootLookup } from '../../webpj/www/ui/raw-uber-root-lookup.js';
import { checkStartupState } from '../../webpj/www/editor/startup-state-check.js';
import { makeNetstormStartupUi } from '../../webpj/www/editor/netstorm-startup-ui.js';
import { requestLanBattleReconnect, pollLanBattleReconnect } from '../src/network/netstorm-lan-reconnect.js';
import { lobbyPeerText } from '../src/network/lan-lobby-wire.js'; // 실제 제어 연결의 typed 주소를 원문 저장 문자열로 표시한다.
// CommonJS 모듈인 LAN 세션, 저장 파일, Root 소켓 장치와 파서를 불러온다.
const require = createRequire(import.meta.url), { LanSocketSession } = require('../main/lan-socket-session.js'), { SavedStateFile } = require('../main/saved-state-file.js'), { RootSocketDevice } = require('../main/root-socket-device.js'), { parse } = require('../../webpj/node_modules/acorn');
// Node MessageChannel 사건의 data만 Electron과 같은 외형으로 전달한다.
function mainPort(port, observe = null) { const listeners = new Map(); return { on: (name, fn) => { const wrapped = name === 'message' ? (data) => { observe?.(data); fn({ data }); } : fn; listeners.set(fn, wrapped); port.on(name, wrapped); }, off: (name, fn) => { const wrapped = listeners.get(fn); if (wrapped) { port.off(name, wrapped); listeners.delete(fn); } }, start: () => port.start(), postMessage: (value) => port.postMessage(value), close: () => port.close() }; }
// 격리된 시험 Fort의 TypeNames와 Deck 두 섹션만 교체하고 나머지 바이트를 보존한다.
function makeConvertedDeckFort(original, types) {
    if (original[0] !== 0x46 || types.length < 154 || types.length > 255) throw new Error('시험 Fort 또는 TYPE 입력 오류');
    const names = Buffer.alloc(1 + 4 * types.length); names[0] = types.length;
    // 각 저장 인덱스에 실제 현재 TYPE 이름 해시를 쓴다.
    for (let index = 0; index < types.length; index++) names.writeUInt32LE(nameHash(types[index]), 1 + index * 4);
    let storedType = 153;
    if (process.env.NETSTORM_THREE_SWAPPED_DECK === '1') {
        // 사용하지 않는 저장 인덱스와 Mog 이름을 교환해 비항등 변환 입력을 만든다.
        const first = names.readUInt32LE(1 + 150 * 4); names.writeUInt32LE(names.readUInt32LE(1 + 153 * 4), 1 + 150 * 4); names.writeUInt32LE(first, 1 + 153 * 4); storedType = 150;
    }
    const deck = Buffer.from([2, storedType, 1, 1, 255, 133, 2, 1, 255]), parts = [original.subarray(0, 2)]; let at = 2;
    // 원본 35섹션의 길이를 검증하고 선택된 두 본문만 바꾼다.
    for (let index = 0; index < 35; index++) {
        if (at + 2 > original.length) throw new Error('시험 Fort 섹션 길이 부족');
        const length = original.readUInt16LE(at); if (length < 2 || at + length > original.length) throw new Error('시험 Fort 섹션 범위 오류');
        const body = index === 7 ? names : index === 11 ? deck : original.subarray(at + 2, at + length), prefix = Buffer.alloc(2);
        prefix.writeUInt16LE(body.length + 2); parts.push(prefix, body); at += length;
    }
    parts.push(original.subarray(at)); return Buffer.concat(parts);
}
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
    const native = netstormEditorClientScene(t, { platform, ...options }), app = native.app, sessions = [], lanOperations = []; // 실제 소켓 생성·종료 종류만 읽기 전용으로 보관한다.
    app._mods = manager(t, app);
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280; app._root.ownerDocument.createElement = () => ({ style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => {} }); app._root.appendChild = () => {};
    const listeners = new Map(), view = { crypto: globalThis.crypto, location: { origin: 'netstorm-app://game' }, addEventListener: (name, listener) => { if (!listeners.has(name)) listeners.set(name, new Set()); listeners.get(name).add(listener); }, removeEventListener: (name, listener) => listeners.get(name)?.delete(listener), requestAnimationFrame: (callback) => setImmediate(() => callback(performance.now())) };
    app._root.ownerDocument.defaultView = view;
    // LAN 포트 열기를 MessageChannel 세션에 잇고 LAN 작업 종류를 기록한다.
    host.lan.open = async token => { const { port1, port2 } = new MessageChannel(); sessions.push(new LanSocketSession(mainPort(port1, data => { if (['listen', 'listenClient', 'connect', 'beginConnect', 'udpOpen', 'close'].includes(data?.op)) lanOperations.push(data.op); }))); for (const listener of listeners.get('message') ?? []) listener({ source: view, origin: view.location.origin, data: { type: 'netstorm:lan-port', token }, ports: [port2] }); };
    finish = async () => { await Promise.all(sessions.map(session => session.dispose())); };
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', subscriber); app._gameData.set('newFort', 'Default'); app._gameData.set('handle', 'StateSix'); app._clientLocal.state().phase[0] = 3;
    const network = app.platform.extensions.invoke('client.ready', () => assert.fail('실제 Client 준비 미연결'), app);
    reader = makeClientSavedStateReader({ local: app._clientLocal, coreData: app._clientCoreData, players: app._clientPlayers, fort: app._clientFort, gameplay: app._clientGameplay, fileNames: new RawFileName(), device: savedState });
    return { ...io, ...native, host, network, savedState, requests, results, listeners, lanOperations, poll: () => app.platform.extensions.invoke('state.poll', () => assert.fail('실제 State Poll 미연결'), app), finish: async () => { await app.platform.extensions.invoke('client.dispose', () => {}, app); await finish(); } };
}
// 같은 Client의 단조 시각·현재 시계·고정 프레임·동기화 표본을 읽기만 한다.
function observeThreeClock(side) {
    const app = side.app, clock = app._gameClock, local = app._clientLocal, samples = local.clockSamples(), before = performance.now();
    const value = { milliseconds: clock.milliseconds(), wall: clock.wallSeconds(), game: clock.gameSeconds(), frame: clock.time().game, ticks: local.gameTicks().value, sent: samples.sent, received: samples.received, replyMode: local.clockSynchronization().replyMode };
    return { before, ...value, after: performance.now() };
}
// 각 Client 장기 난수와 현재 지형 99캐시를 전진시키지 않고 복사한다.
function observeThreeTerrain(side) {
    const app = side.app, variants = app._clientGameplay.terrainStamp().variants;
    return { gameRandom: app._clientRandom.game.state, crtRandom: app._clientRandom.crt.state, variants: variants ? [...variants] : null };
}
// 경로·줄 번호 없이 현재 호출 함수 이름만 진단에 보존한다.
function threeTerrainCallers() { return String(new Error().stack).split('\n').slice(2, 9).map(line => { const name = line.trim().replace(/\s+\([^)]*\)$/u, ''); return name.startsWith('at file:') ? 'at <익명>' : name; }); }
// 원래 난수 함수를 그대로 실행하면서 각 객체의 최근 재시드와 이후 호출만 관찰한다.
function traceThreeTerrainRandom(t, scenes, scope) {
    const crtRecords = new WeakMap(), gameRecords = new WeakMap(), crtSet = CrtRandom.prototype.setState, gameSet = GameRandom.prototype.setState, gameNext = GameRandom.prototype.next;
    const traceIntervals = process.env.NETSTORM_THREE_BATTLE_TERRAIN_TRACE === '1', intervals = new WeakMap();
    // 지형 생성 사이의 실제 호출을 객체별로 제한된 순서에 보존한다.
    const recordInterval = (random, event) => { const interval = intervals.get(random); if (!interval) return; interval.count++; if (interval.events.length < 8192) interval.events.push(event); else interval.dropped++; };
    scope.finishGeneration = random => { if (traceIntervals) intervals.set(random, { count: 0, dropped: 0, events: [] }); };
    CrtRandom.prototype.setState = function (value) {
        const beforeWall = Date.now(), callers = threeTerrainCallers(), result = crtSet.call(this, value);
        crtRecords.set(this, { value, beforeWall, afterWall: Date.now(), initialize: callers.some(name => name.includes('GameRandomSeed.initialize')), reseed: callers.some(name => name.includes('GameRandomSeed.reseed')), callers }); return result;
    };
    GameRandom.prototype.setState = function (value) {
        const before = this.state, callers = threeTerrainCallers(), result = gameSet.call(this, value);
        if (traceIntervals && !scope.current) recordInterval(this, { type: 'set', before, value, after: this.state, callers });
        gameRecords.set(this, { value: this.state, initialize: callers.some(name => name.includes('GameRandomSeed.initialize')), callers, calls: [], count: 0 }); return result;
    };
    GameRandom.prototype.next = function (limit) {
        const before = this.state, generation = scope.current;
        if (generation) {
            const side = scenes.find(item => item.app._clientRandom.game === this);
            if (side && generation.side && generation.side !== side) throw new Error('한 지형 생성에서 다른 Client 난수 사용');
            if (side && !generation.side) { generation.side = side; generation.appState = side.app.state; generation.phase = side.app._clientLocal.state().phase[0]; generation.initial = observeThreeTerrain(side); const interval = intervals.get(this); if (interval) generation.interval = { count: interval.count, dropped: interval.dropped, events: interval.events.map(event => ({ ...event })) }; }
            if (side) generation.randomCalls++;
        }
        const result = gameNext.call(this, limit), record = gameRecords.get(this);
        if (traceIntervals && !generation && intervals.has(this)) recordInterval(this, { type: 'next', before, limit, result, after: this.state, callers: threeTerrainCallers() });
        if (record) { record.count++; if (record.calls.length < 64) record.calls.push({ before, limit, result, after: this.state, callers: threeTerrainCallers() }); }
        return result;
    };
    t.after(() => { CrtRandom.prototype.setState = crtSet; GameRandom.prototype.setState = gameSet; GameRandom.prototype.next = gameNext; });
    // 호출 직전 소유자와 개수만 빌리고 실제 캐시가 생긴 경우에만 기록을 복사한다.
    return random => {
        const crt = crtRecords.get(random.crt), game = gameRecords.get(random.game);
        const count = game?.count ?? 0;
        return () => ({ crt: crt ? { ...crt } : null, game: game ? { ...game, count, calls: game.calls.slice(0, count).map(call => ({ ...call })) } : null });
    };
}
// 실제 앱들의 대기실/시작을 준비한다. 보존 검사는 두 Fort 수신과 실제 큐·월드의 안정까지 기다린다.
async function twoBattle(t, peerOnlyReady = false, lobbyOnly = false, settleForts = false, clientCount = 2) {
    const scenes = [], usedPorts = new Set(); // 각 제품 Client의 저장 경로와 실제 listener 포트를 분리한다.
    const generationScope = { current: null, unassigned: [] }, randomTrace = process.env.NETSTORM_THREE_INITIAL_TRACE_TERRAIN === '1' ? traceThreeTerrainRandom(t, scenes, generationScope) : null;
    // 요청한 수만큼 제품 Client 장면을 만든다.
    for (let index = 0; index < clientCount; index++) {
        const side = await scene(t, 12345 + index, index === 0 && clientCount === 2 ? {} : { nativeClientDevices: true });
        if (process.env.NETSTORM_THREE_INITIAL_TRACE_CLOCK === '1') side.initialClock = observeThreeClock(side);
        if (process.env.NETSTORM_THREE_INITIAL_TRACE_TERRAIN === '1') side.initialTerrain = observeThreeTerrain(side);
        scenes.push(side);
    }
    if (process.env.NETSTORM_THREE_DECK_TRACE === '1') {
        const originalSelect = CampaignTemplateStorage.prototype.selectSection, originalAccess = CampaignTemplateStorage.prototype.accessSection, selected = new WeakMap();
        const originalConversion = FortTypeConversionStorage.prototype.bytes, originalRefresh = RawCampaignProductionBindings.prototype.refresh, originalActivate = RawProductionDeck.prototype.activate, originalCompact = RawProductionDeck.prototype.compact; let activeDeck = null, activeRefresh = null;
        // 실제 생산 재계산 중 선택된 같은 Deck의 호출 인수만 보존한다.
        RawProductionDeck.prototype.activate = function (token, type, increment) { if (activeRefresh) activeRefresh.push({ op: 'activate', type, increment }); return originalActivate.call(this, token, type, increment); };
        RawProductionDeck.prototype.compact = function (token) { if (activeRefresh) activeRefresh.push({ op: 'compact' }); return originalCompact.call(this, token); };
        // Deck 항목 읽기 안에서 실제로 빌린 변환표만 복사하며 반환은 바꾸지 않는다.
        FortTypeConversionStorage.prototype.bytes = function (token) {
            const bytes = originalConversion.call(this, token); if (activeDeck) activeDeck.conversion = Buffer.from(bytes).toString('hex'); return bytes;
        };
        // 실제 생산 재계산 전후의 같은 할당을 관측한다. 조회는 이미 생성된 Deck에만 한다.
        RawCampaignProductionBindings.prototype.refresh = function (owner) {
            const side = scenes.find(item => item.app._campaignWorld?.session()?.production() === this), input = side?.deckSelections?.findLast(value => value.phase === 14 && value.slot === owner);
            if (!input || input.beforeRefresh !== undefined) return originalRefresh.call(this, owner);
            const deck = this.deck, token = deck.get(owner); input.beforeRefresh = Buffer.from(deck.bytes(token)).toString('hex'); input.beforeRefreshRandom = side.app._clientRandom.game.state;
            if (process.env.NETSTORM_THREE_REFRESH_TRACE === '1') {
                // 실제 재계산이 참조하는 Factory 목록과 각 현재 원시 슬롯을 변경 없이 복사한다.
                const surface = side.app._surfaceStorage, factories = surface.postPopState.currentFactories(), count = factories.readCount();
                input.refreshInputs = { owner, fort: surface.ownerMode.fort, battle: surface.ownerMode.battle, fullDeck: side.app._clientGameplay.fullDeck().value, config: side.app._gameData.readInt('getTeleportTechFree', 0).value, calls: [], factories: [...factories.storage().slice(0, count)].map(sid => ({ sid, raw: Buffer.from(surface.pool.slot(sid)).toString('hex') })) };
            }
            const previousRefresh = activeRefresh; activeRefresh = input.refreshInputs?.calls ?? null; let result;
            try { result = originalRefresh.call(this, owner); } finally { activeRefresh = previousRefresh; }
            input.afterRefresh = Buffer.from(deck.bytes(token)).toString('hex'); input.afterRefreshRandom = side.app._clientRandom.game.state; return result;
        };
        // 실제 소비자가 빌린 Deck stream의 필드 진행만 복사한다.
        CampaignTemplateStorage.prototype.accessSection = function (stream, operation) {
            const input = selected.get(stream);
            if (!input) return originalAccess.call(this, stream, operation);
            return originalAccess.call(this, stream, (fields, memory) => {
                const view = new DataView(fields.buffer, fields.byteOffset, fields.byteLength), before = view.getUint32(4, true);
                const previous = activeDeck; activeDeck = input;
                try { const result = operation(fields, memory); input.accesses.push({ before, after: view.getUint32(4, true), end: view.getUint32(8, true) }); return result; }
                finally { activeDeck = previous; }
            });
        };
        // 본래 선택의 동기 반환 뒤 현재 Deck stream의 실제 입력만 복사한다.
        CampaignTemplateStorage.prototype.selectSection = function (slot, name, writable) {
            const stream = originalSelect.call(this, slot, name, writable), callers = threeTerrainCallers();
            const side = scenes.find(item => item.app._clientTemplates === this);
            if (side && name === 'Deck' && callers.some(value => value.includes('readSessionFortDeck'))) {
                let input;
                this.accessSection(stream, (fields, memory) => {
                    const view = new DataView(fields.buffer, fields.byteOffset, fields.byteLength), pointer = view.getUint32(0, true), position = view.getUint32(4, true), end = view.getUint32(8, true), capacity = view.getUint32(12, true);
                    const bytes = pointer ? memory.buffer(pointer) : null;
                    input = { slot, position, end, capacity, bytes: bytes ? Buffer.from(bytes.subarray(0, end)).toString('hex') : null, accesses: [], gameRandom: side.app._clientRandom.game.state, phase: side.app._clientLocal.state().phase[0] };
                });
                if (process.env.NETSTORM_THREE_TYPE_NAMES_TRACE === '1') {
                    // 같은 실제 manager의 TypeNames와 현재 TYPE 내부 이름을 변경 없이 복사한다.
                    input.typeNamesBytes = Buffer.from(this.template(slot).sections[7]).toString('hex');
                    input.typeNames = side.app._surfaceStorage.types.map(type => type.name);
                }
                selected.set(stream, input); (side.deckSelections ??= []).push(input);
            }
            return stream;
        };
        t.after(() => { CampaignTemplateStorage.prototype.selectSection = originalSelect; CampaignTemplateStorage.prototype.accessSection = originalAccess; FortTypeConversionStorage.prototype.bytes = originalConversion; RawCampaignProductionBindings.prototype.refresh = originalRefresh; RawProductionDeck.prototype.activate = originalActivate; RawProductionDeck.prototype.compact = originalCompact; });
    }
    if (process.env.NETSTORM_THREE_INITIAL_TRACE_TERRAIN === '1') {
        const original = RawTerrainStamp.prototype.frameAt, originalGenerate = RawNormalTerrainWorldBinding.prototype.generateOriginal, frameOwners = new WeakMap(), traceFrames = process.env.NETSTORM_THREE_INITIAL_TRACE_FRAMES === '1', traceBattle = process.env.NETSTORM_THREE_BATTLE_TERRAIN_TRACE === '1';
        // 실제 첫 캐시 생성 전후의 각 Client 난수만 관찰하고 반환 프레임과 인수는 바꾸지 않는다.
        RawTerrainStamp.prototype.frameAt = function (x, y) {
            const known = frameOwners.get(this);
            if (known) {
                const random = known.app._clientRandom, beforeGame = random.game.state, beforeCrt = random.crt.state, frame = original.call(this, x, y);
                known.terrainFrames.push({ x, y, frame, beforeGame, afterGame: random.game.state, beforeCrt, afterCrt: random.crt.state }); return frame;
            }
            const pending = scenes.filter(side => !side.app._clientGameplay.terrainStamp().variants).map(side => ({ side, before: observeThreeTerrain(side), appState: side.app.state, phase: side.app._clientLocal.state().phase[0], readRandomTrace: randomTrace(side.app._clientRandom) }));
            const frame = original.call(this, x, y);
            // 이번 호출에서 실제로 캐시가 생긴 Client만 기록한다.
            for (const entry of pending) if (entry.side.app._clientGameplay.terrainStamp().variants) {
                const after = observeThreeTerrain(entry.side);
                entry.side.terrainInit = { x, y, frame, appState: entry.appState, phase: entry.phase, before: entry.before, randomTrace: entry.readRandomTrace(), after };
                if (traceFrames) { frameOwners.set(this, entry.side); entry.side.terrainFrames = [{ x, y, frame, beforeGame: entry.before.gameRandom, afterGame: after.gameRandom, beforeCrt: entry.before.crtRandom, afterCrt: after.crtRandom }]; }
            }
            return frame;
        };
        if (traceBattle) {
            const firstFrame = RawTerrainStamp.prototype.frameAt;
            // 지형 상위 수명 안에서만 원래 FrameAt 반환과 현재 난수 상태를 관찰한다.
            RawTerrainStamp.prototype.frameAt = function (x, y) {
                const generation = generationScope.current, beforeGame = generation?.side?.app._clientRandom.game.state ?? null;
                const frame = firstFrame.call(this, x, y), afterGame = generation?.side?.app._clientRandom.game.state ?? null;
                if (generation) generation.frames.push({ x, y, frame, beforeGame, afterGame });
                return frame;
            };
            // 실제 generateOriginal 한 호출의 난수 객체와 단계·좌표를 하나의 순서로 보존한다.
            RawNormalTerrainWorldBinding.prototype.generateOriginal = function (owner, bounds, region) {
                const previous = generationScope.current, generation = { owner, bounds: { ...bounds }, region, side: null, appState: null, phase: null, initial: null, randomCalls: 0, frames: [] };
                generationScope.current = generation;
                try { return originalGenerate.call(this, owner, bounds, region); }
                finally {
                    generationScope.current = previous;
                    const side = generation.side, { side: unused, ...record } = generation; void unused;
                    if (side) { (side.terrainGenerations ??= []).push({ ...record, final: observeThreeTerrain(side) }); generationScope.finishGeneration?.(side.app._clientRandom.game); }
                    else generationScope.unassigned.push(record);
                }
            };
        }
        t.after(() => { RawTerrainStamp.prototype.frameAt = original; if (traceBattle) RawNormalTerrainWorldBinding.prototype.generateOriginal = originalGenerate; });
    }
    const [host, peer, remote] = scenes;
    if (process.env.NETSTORM_THREE_CONVERTED_DECK === '1') {
        // 각 격리 사용자 파일의 실제 로그인 Fort 재적재 직전에만 시험 TypeNames/Deck을 기록한다.
        for (const side of scenes) {
            const original = side.device.file.bind(side.device); let installed = false;
            side.device.file = (request) => {
                let loginReload = false;
                if (!installed && ['read', 'tryRead'].includes(request.op) && /default\.fort$/iu.test(request.path)) {
                    const limit = Error.stackTraceLimit; try { Error.stackTraceLimit = 40; loginReload = String(new Error().stack).includes('loadCurrentFort'); } finally { Error.stackTraceLimit = limit; }
                }
                if (loginReload) {
                    const bytes = original(request), types = side.app._surfaceStorage.types;
                    if (!(bytes instanceof Uint8Array)) throw new Error('실제 LocalFort 시험 사본 누락');
                    original({ op: 'writeAtomic', path: request.path, bytes: makeConvertedDeckFort(Buffer.from(bytes), types.map(type => type.name)) }); installed = true;
                }
                return original(request);
            };
            t.after(() => { delete side.device.file; });
        }
    }
    // 두 Client가 실제 일반 Fort 상태에 들어간 뒤 같은 대기실을 연다.
    for (const s of scenes) {
        s.app._state = AppState.MAIN_MENU;
        s.app._runScriptCommand({ name: 'Connect', argument: '0' });
        s.app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), s.app);
        await s.poll();
        acceptPlayerName(s.app, 'GeneralOwner');
        if (process.env.NETSTORM_THREE_POPULATED_DECK === '1') {
            // 시험 사용자 Fort에 제품 설정의 무료 기술을 부여하고 실제 전체 저장 경로로 Deck을 기록한다.
            s.app._gameData.setInt('getTeleportTechFree', 1);
            s.network.saveCurrentFort(false);
            if (process.env.NETSTORM_THREE_DECK_INSPECT === '1') {
                // 같은 격리 작업 루트의 실제 저장 파일과 현재 섹션 크기만 관측한다.
                const slot = s.app._clientGameplay.player.templateOwner, template = s.app._clientTemplates.template(slot);
                console.info('저장 덱 검사 입력', JSON.stringify({ current: s.app._clientFort.current(), slot, name: template?.name, sections: template?.sections?.map(value => value.length), files: fs.readdirSync(s.workRoot, { recursive: true }) }));
            }
        }
        let lobbyPort, gamePort; // 실제 listener끼리 포트가 겹치지 않도록 선택한다.
        // 아직 쓰지 않은 로비 포트를 고른다.
        do { lobbyPort = await chooseLobbyPort(); } while (usedPorts.has(lobbyPort));
        // 로비 포트와 겹치지 않는 미사용 게임 포트를 고른다.
        do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort || usedPorts.has(gamePort));
        usedPorts.add(lobbyPort); usedPorts.add(gamePort);
        s.app._gameData.setInt('lanLobbyPort', lobbyPort); s.app._gameData.setInt('gameServerPort', gamePort); s.app._clientGameplay.gameServerPort().value = gamePort;
    }
    // 나머지 Client가 호스트의 로비 포트와 로컬 주소를 쓰도록 설정한다.
    for (const side of scenes.slice(1)) { side.app._gameData.setInt('lanLobbyPort', host.app._gameData.readInt('lanLobbyPort', 6800).value); side.app._gameData.set('lanServerAddress', '127.0.0.1'); }
    // 첫 Client는 Host, 나머지는 Join 메뉴를 선택한다.
    for (const [index, s] of scenes.entries()) { s.app._state = AppState.MAIN_MENU; s.app._runScriptCommand({ name: 'Connect', argument: '1' }); s.app._runCampaignInputFrame(); s.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: String(index === 0 ? 2 : 3) }); s.app._runCampaignInputFrame(); }
    // 모든 Client의 대기실 참가자 수가 채워질 때까지 진행한다.
    await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.lanLobby().current()?.participants().length === clientCount); });
    host.app._mainMenu.dialog.onCommand({ name: 'Connect', argument: '5' }); host.app._runCampaignInputFrame();
    // 모든 Client에 전투 인계가 대기할 때까지 진행한다.
    await untilLobby(async () => { for (const s of scenes) { s.app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); } return scenes.every(s => s.network.pendingLanBattle()); });
    if (lobbyOnly) return { host, peer, remote, scenes, generationScope };
    if (process.env.NETSTORM_THREE_INITIAL_TRACE === '1') {
        // 일반 전투 전환 전에 같은 장기 Host의 Regular 생성 호출만 읽기 전용으로 감싼다.
        for (const side of scenes) {
            const storage = side.app._surfaceStorage, host = storage.processes.host, original = host.attachRegular, traceClock = process.env.NETSTORM_THREE_INITIAL_TRACE_CLOCK === '1'; side.regularTrace = [];
            host.attachRegular = function (process, parent, ...rest) {
                const before = storage.processes.state.now, clock = traceClock ? observeThreeClock(side) : null, result = original.call(this, process, parent, ...rest), after = storage.processes.state.now;
                if (parent >= 15000 && [0, 1, 3, 602].includes(process.event)) side.regularTrace.push({ parent, event: process.event, before, after, form: result?.form ?? 0, pid: result?.pid ?? 0, time: result?.time ?? null, payloadBits: result?.payloadBits ?? null, ...(clock ? { clock } : {}) });
                return result;
            };
            side.restoreRegularTrace = () => { delete host.attachRegular; }; // 현재 장면이 소유한 관측만 반납한다.
        }
    }
    // 장면마다 프레임 Poll을 한 번 돌린다.
    for (const side of scenes) await side.poll();
    const fortOwners = new Set(); // 실제 수신기가 정상 처리한 참가자 Fort만 기록한다.
    if (settleForts) {
        const session = peer.app._campaignWorld.session(), receive = session.receiveFixedLoginPacket.bind(session); // 같은 실제 Session 수신기다.
        session.receiveFixedLoginPacket = (entry, sender, connection, packet) => {
            const result = receive(entry, sender, connection, packet);
            if (entry === 0x004b3d30) fortOwners.add(new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint32(4, true));
            return result;
        };
    }
    // 참가자의 최소 전투 인원 설정을 1로 낮춘다.
    for (const side of scenes.slice(1)) side.app._gameData.setInt('minBattlePlayers', 1);
    let stableSince = 0, signature = ''; // 실제 큐가 비고 상태가 일정한 시간을 관찰한다.
    // 접속이 준비되고 상태가 안정될 때까지 최대 600프레임을 진행한다.
    for (let frame = 0; frame < 600; frame += 1) {
        // 모든 Client의 접속 Poll·Pump와 로그인 타이머를 한 번씩 돌린다.
        for (const s of scenes) { s.app._gameClock.captureFrame(); await s.poll(); const session = s.app._campaignWorld.session(); await session.pollLocalConnectionStateAsync(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); }
        const ready = peer.app._campaignWorld.session().localConnectionReady() && (peerOnlyReady || scenes.every(side => side.app._campaignWorld.session().localConnectionReady()));
        if (!settleForts && ready) break;
        const owners = scenes.map(side => side.app._clientGameplay.player.battleOwner); // 각 실제 참가자의 현재 배틀 소유자다.
        if (ready && owners[0] > 0 && owners[1] > 0 && owners[0] !== owners[1] && owners.every(owner => fortOwners.has(owner))) {
            const session = peer.app._campaignWorld.session(), peerLink = session.sharedConnectionTransport().connection(9), hostLink = host.app._campaignWorld.session().sharedConnectionTransport().connection(owners[1]);
            const pending = !peerLink?.delayQueue || !hostLink?.delayQueue || peerLink.delayQueue.pending() || hostLink.delayQueue.pending(); // 두 실제 지연 FIFO를 읽는다.
            const current = [allocatedWorldSnapshot(session).digest, peer.app._clientRandom.game.state, peer.app._clientLocal.clockSynchronization().gameTicks].join(':');
            if (pending || current !== signature) { signature = current; stableSince = 0; }
            else if (!stableSince) stableSince = performance.now();
            else if (performance.now() - stableSince >= 250) break; // 기본 지연 상한 99ms를 넘겨 늦은 실제 수신도 확인한다.
        }
        await new Promise(resolve => setTimeout(resolve, 10));
    }
    if (settleForts) assert.ok(stableSince && performance.now() - stableSince >= 250, `Fort 수신/안정 누락: ${[...fortOwners]}`);
    assert.equal(peer.app._campaignWorld.session().localConnectionReady(), true);
    assert.equal(peer.app._clientLocal.state().phase[0], 14);
    return { host, peer, remote, scenes, generationScope };
}

// 정상 복구의 전제인 실제 Begin·사제 갱신·저장을 입력 큐와 현재 타이머로 완료한다.
async function completeBattleForRecovery(host, scenes) {
    for (const side of scenes) assert.equal(side.app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 HUD 공개'), side.app), true); // Ready 이후 실제 완료 부모만 호출한다.
    host.app._clientInputQueue.pushCommand(0x020000f5, 0, 0); host.app._runCampaignInputFrame();
    for (let frame = 0; frame < 600; frame++) { // 각 실제 연결의 Begin 수신과 타이머 후반을 모두 기다린다.
        for (const side of scenes) { // 양쪽 고유 앱의 현재 Session만 진행한다.
            side.app._gameClock.captureFrame(); await side.poll();
            const session = side.app._campaignWorld.session();
            await session.pollLocalConnectionStateAsync(); session.pumpLocalConnection(); session.runConnectionLoginTimer();
            side.app._clientGump.lifetime().cleanup(); side.app._clientGump.idle();
        }
        if (scenes.every(side => side.app._clientLocal.loginEnd().value === 0)) break;
        await new Promise(resolve => setTimeout(resolve, 10));
    }
    for (const side of scenes) { // 파일 존재와 실제 로그인 완료를 함께 확인하며 준비 flag는 쓰지 않는다.
        assert.equal(side.app._clientLocal.loginEnd().value, 0, '실제 시작 타이머 완료');
        assert.equal(side.app._clientLocal.begin().value, 0, '실제 Begin 소비');
        assert.equal(fs.readFileSync(side.savedState.path()).length, 976, '정상 시작의 전체 저장');
    }
}

// 실제 Begin을 진행하고 세 서버 SID와 양끝 FIFO가 안정되는 구간을 확인한다.
async function prepareThreeInitial(host, scenes) {
    const survivors = scenes.slice(1); // 호스트와 각 원격 연결의 양끝을 따로 읽는다.
    for (const s of scenes) assert.equal(s.app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 HUD 공개'), s.app), true); // 각 실제 Ready 뒤에만 현재 입력/HUD를 공개한다.
    host.app._clientInputQueue.pushCommand(0x020000f5, 0, 0); host.app._runCampaignInputFrame(); // 실제 일반 전투의 ForceStart 입력을 통해 초기 로그인 대기를 끝낸다.
    for (let frame = 0; frame < 600; frame++) { // 실제 Begin 방송·일반 전투 초기화·사제/카메라·저장을 모든 Client에서 끝낸다.
        // 로그인이 끝날 때까지 Client들의 프레임과 정리 작업을 반복 진행한다.
        for (const s of scenes) { s.app._gameClock.captureFrame(); await s.poll(); const session = s.app._campaignWorld.session(); await session.pollLocalConnectionStateAsync(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); s.app._clientGump.lifetime().cleanup(); s.app._clientGump.idle(); }
        if (scenes.every(s => s.app._clientLocal.loginEnd().value === 0)) break;
        await new Promise(resolve => setTimeout(resolve, 10));
    }
    for (const s of scenes) assert.equal(s.app._clientLocal.loginEnd().value, 0); // State14만으로 초기 전투 완료를 가정하지 않는다.
    // 공유 서버 SID의 원본 TYPE·소유자·좌표 비트만 순서대로 비교한다. 나머지 BYTE의 일치는 주장하지 않는다.
    const projection = side => {
        const session = side.app._campaignWorld.session(), rows = allocatedWorldSnapshot(session).rows, hash = createHash('sha256'), values = new Uint8Array(13), view = new DataView(values.buffer); let count = 0;
        // 서버 구간 객체의 타입·좌표 등을 해시해 월드 요약을 만든다.
        for (const [sid, raw] of rows) { if (sid < session.core().pool.layout.serverFirst) continue; const data = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); view.setUint16(0, sid, true); values[2] = raw[10]; values[3] = raw[34]; view.setUint32(4, data.getUint32(14, true), true); view.setUint32(8, data.getUint32(18, true), true); values[12] = 0; hash.update(values); count++; }
        return [count, hash.digest('hex')];
    };
    let stableSince = 0, stableKey = '', observed = null;
    for (let frame = 0; frame < 600; frame += 1) { // 실제 프레임을 진행하며 큐와 공유 상태를 안정될 때까지 관측한다.
        // 공유 상태가 일치하고 지연 큐가 빌 때까지 최대 600프레임을 관측한다.
        for (const side of scenes) { const app = side.app; app._gameClock.captureFrame(); await side.poll(); const session = app._campaignWorld.session(); await session.pollLocalConnectionStateAsync(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); app._clientGump.lifetime().cleanup(); app._clientGump.idle(); }
        const projections = scenes.map(projection), links = [];
        // 생존 Client마다 자신과 호스트 쪽의 연결 객체를 모은다.
        for (const side of survivors) { const owner = side.app._clientGameplay.player.battleOwner; links.push(side.app._campaignWorld.session().sharedConnectionTransport().connection(9), host.app._campaignWorld.session().sharedConnectionTransport().connection(owner)); }
        const queues = links.map(link => link?.delayQueue?.pending() ?? null), key = JSON.stringify(projections), same = projections.every(value => JSON.stringify(value) === JSON.stringify(projections[0])); observed = { projections, queues };
        if (!same || queues.some(value => value !== 0) || key !== stableKey) { stableKey = key; stableSince = 0; }
        else if (!stableSince) stableSince = performance.now(); else if (performance.now() - stableSince >= 250) break;
        await new Promise(resolve => setTimeout(resolve, 10));
    }
    assert.ok(stableSince && performance.now() - stableSince >= 250, '세 Client 초기 공유/큐 안정 실패: ' + JSON.stringify(observed));
    const counts = scenes.map(side => [...allocatedWorldSnapshot(side.app._campaignWorld.session()).rows].filter(([sid, raw]) => sid >= side.app._campaignWorld.session().core().pool.layout.serverFirst && raw[10] === 122).length); // 실제 현재 간헐천도 각 풀에서 확인한다.
    assert.ok(counts.every(count => count > 0), JSON.stringify(counts));
    assert.ok(observed.projections[0][0] > 0);
}

// 세 실제 Native Client가 같은 서버 SID의 TYPE·소유자·좌표와 양끝 FIFO에서 안정되는지 확인한다.
test('세 Client 초기 전투: 공유 서버 객체와 실제 지연 큐가 안정된다', { timeout: 180000 }, async t => {
    const { host, scenes, generationScope } = await twoBattle(t, false, false, false, 3);
    try {
        await prepareThreeInitial(host, scenes);
        if (process.env.NETSTORM_THREE_POPULATED_DECK === '1') {
            // 세 실제 전투가 각자 저장한 한 항목을 읽고 같은 내용물을 재계산 뒤 유지했는지 확인한다.
            for (const [index, side] of scenes.entries()) {
                const deck = side.deckSelections?.find(value => value.phase === 14);
                assert.ok(deck, '실제 전투 Deck 관측 누락'); assert.equal(deck.slot, index + 1);
                if (process.env.NETSTORM_THREE_CONVERTED_DECK === '1') {
                    assert.equal(deck.bytes, process.env.NETSTORM_THREE_SWAPPED_DECK === '1' ? '02960101ff850201ff' : '02990101ff850201ff'); assert.ok(deck.conversion); assert.deepEqual(deck.accesses.map(value => [value.before, value.after]), [[0, 0], [0, 1], [1, 5], [5, 9]]);
                    if (process.env.NETSTORM_THREE_SWAPPED_DECK === '1') { const table = Buffer.from(deck.conversion, 'hex'); assert.equal(table[150], 153); assert.equal(table[153], 150); }
                    const bytes = Buffer.from(deck.beforeRefresh, 'hex'); assert.equal(bytes.readUInt32LE(332), 2); assert.deepEqual([...bytes.subarray(0, 10)], [153, 1, 1, 255, 0, 133, 2, 1, 255, 0]);
                } else {
                    assert.equal(deck.bytes, '01990101ff'); assert.equal(deck.conversion, undefined); assert.deepEqual(deck.accesses.map(value => [value.before, value.after]), [[0, 0], [0, 1], [1, 5]]);
                    assert.equal(deck.beforeRefresh, deck.afterRefresh); const bytes = Buffer.from(deck.beforeRefresh, 'hex'); assert.equal(bytes.length, 352); assert.equal(bytes.readUInt32LE(332), 1); assert.deepEqual([...bytes.subarray(0, 4)], [153, 1, 1, 255]);
                }
                assert.equal(deck.beforeRefreshRandom, deck.afterRefreshRandom);
            }
        }
        // 명시 관측 요청에서만 세 실제 풀과 현재 난수·시각을 읽고 새 압축 파일에 보존한다.
        if (process.env.NETSTORM_THREE_INITIAL_CAPTURE) {
            const output = path.resolve(process.env.NETSTORM_THREE_INITIAL_CAPTURE), allowed = path.resolve('extracted') + path.sep;
            if (!output.toLowerCase().startsWith(allowed.toLowerCase())) throw new Error('초기 관측은 extracted 내부 새 파일만 허용');
            const clients = scenes.map(side => { const app = side.app, session = app._campaignWorld.session(), snapshot = allocatedWorldSnapshot(session), core = session.core(), pool = core.pool, processes = [];
                // 각 실제 ProcessForm이 가리키는 현재 Kernel 프로세스의 읽기 전용 필드도 보존한다.
                for (const [sid, raw] of snapshot.rows) {
                    const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); if (view.getUint32(0, true) !== 0x512098) continue;
                    const process = core.processes.fromForm(sid); processes.push({ sid, parent: view.getUint16(16, true), type: raw[10], storedPid: view.getUint32(18, true), process: process ? { kind: process.constructor.name, pid: process.pid, form: process.form, parent: process.parent, event: process.event, payloadBits: process.payloadBits, count: process.count, time: process.time, shared: process.shared } : null });
                }
                return { ...(side.deckSelections ? { deckSelections: side.deckSelections } : {}), owner: app._clientGameplay.player.battleOwner, seed: app._clientRandom.game.state, ticks: app._clientLocal.clockSynchronization().gameTicks, serverFirst: pool.layout.serverFirst, predictableFirst: pool.layout.predictableFirst, digest: snapshot.digest, processes, regularTrace: side.regularTrace ?? [], ...(side.initialClock ? { initialClock: side.initialClock, finalClock: observeThreeClock(side) } : {}), ...(side.initialTerrain ? { initialTerrain: side.initialTerrain, terrainInit: side.terrainInit ?? null, finalTerrain: observeThreeTerrain(side), ...(side.terrainFrames ? { terrainFrames: side.terrainFrames } : {}), ...(side.terrainGenerations ? { terrainGenerations: side.terrainGenerations } : {}) } : {}), rows: [...snapshot.rows].map(([sid, raw]) => [sid, Buffer.from(raw).toString('hex')]) }; });
            fs.writeFileSync(output, gzipSync(Buffer.from(JSON.stringify({ format: 1, clients, ...(process.env.NETSTORM_THREE_BATTLE_TERRAIN_TRACE === '1' ? { unassignedGenerations: generationScope.unassigned } : {}) }))), { flag: 'wx' });
        }
    }
    // 장면을 만든 순서의 반대로 돌며 일반 추적 장치를 되돌리고 각 장면을 반납한다.
    finally { for (const side of scenes.slice().reverse()) { side.restoreRegularTrace?.(); await side.finish(); } }
});

// 초기화된 실제 SP 저장소와 동기화 시각을 읽으며 관찰 과정에서 게임 난수를 소비하지 않는다.
function threeBattleFundsAndClock(side) {
    const app = side.app, session = app._campaignWorld.session(); // 현재 World의 같은 저장소를 읽는다.
    assert.equal(session.spStorage().initialized, true);
    return { owner: app._clientGameplay.player.battleOwner, funds: Array.from({ length: 9 }, (_, owner) => session.spStorage().get(owner)), ticks: app._clientLocal.clockSynchronization().gameTicks };
}

// 단계14와 별개로 원래 SP 수신 본문·압축 객체 배송이 모두 끝났는지 판정한다.
function reconnectRestoreDeliveryComplete(sent, received, spPackets) {
    return sent.length > 0 && spPackets.length > 0 && received.length === sent.reduce((sum, item) => sum + item.ids.length, 0);
}

// 실제 복원 비교가 Ready 또는 일부 객체만 보고 앞당겨지지 않게 관문의 독립 조건을 고정한다.
test('재접속 복원 비교는 SP 패킷과 압축 객체 배송을 모두 요구한다', () => {
    const sent = [{ owner: 3, ids: [15000, 15001] }], sp = [{}];
    assert.equal(reconnectRestoreDeliveryComplete([], [], sp), false);
    assert.equal(reconnectRestoreDeliveryComplete(sent, [15000, 15001], []), false);
    assert.equal(reconnectRestoreDeliveryComplete(sent, [15000], sp), false);
    assert.equal(reconnectRestoreDeliveryComplete(sent, [15000, 15001], sp), true);
    assert.equal(reconnectRestoreDeliveryComplete(sent, [15000, 15001, 15002], sp), false);
});

// 실제 OS TCP 포트의 사용 여부를 별도 임시 장치로 확인하고 그 장치를 반드시 반납한다.
async function probeTcpPort(port) {
    const device = new RootSocketDevice(); // 제품 listener와 독립된 실제 OS 장치다.
    try { const open = await device.listen(port); return { open, error: device.lastError() }; }
    finally { device.close(); await device.waitClosed(); }
}

// 세 실제 Client에서 호스트 종료 뒤 자동 선출과 다른 Client의 새 World 재입장을 확인한다.
test('세 Client 원격 입장: 실제 호스트 종료 뒤 선출과 새 World가 전투14로 복귀한다', { timeout: 180000 }, async t => {
    const { host, scenes } = await twoBattle(t, false, false, false, 3);
    const survivors = scenes.slice(1).sort((a, b) => a.app._clientGameplay.player.battleOwner - b.app._clientGameplay.player.battleOwner), [peer, remote] = survivors; // 실제 owner 순서의 선출 후보를 사용한다.
    const ports = [...new Set([host.app._gameData.readInt('lanLobbyPort', 0).value, ...scenes.map(side => side.app._clientGameplay.gameServerPort().value)])]; // 각 실제 Client에 설정한 대기실·게임 포트다.
    assert.ok(ports.every(port => port > 0));
    try {
        await prepareThreeInitial(host, scenes);
        const oldPeerWorld = peer.app._campaignWorld, oldRemoteWorld = remote.app._campaignWorld; // 실제 교체와 유지 여부를 조회한다.
        const battleSeed = 0x12345678; // 기본 0과 구별되는 실제 전투 seed 입력이며 성공 신호를 쓰지 않는다.
        peer.app._clientGameplay.gameAux().storeResourcePoolBits(battleSeed);
        const beforeFundsAndClock = survivors.map(threeBattleFundsAndClock); // 실제 사용자별 SP 전체와 게임 시각을 보관한다.
        const terrainCaches = survivors.map(side => side.app._clientGameplay.terrainStamp().variants); // 각 실제 Client의 장기99개 프레임 캐시다.
        for (const cache of terrainCaches) assert.ok(cache instanceof Int32Array && cache.length === 99); // 생성된 실제 캐시만 비교한다.
        const terrainValues = terrainCaches.map(cache => cache.slice()); // 재생성 뒤 동일 내용인지 확인할 사본이다.
        const sent = [], received = [], beginSeeds = [], residences = [], spPackets = []; let watchedSession = null; // 실제 동기화 writer와 배송의 완료만 기록한다.
        const surface = oldPeerWorld.session().world(), sync = surface.synchronizePeer.bind(surface);
        surface.synchronizePeer = owner => { // 같은 writer가 반환한 압축 객체 SID를 원래 순서대로 보관한다.
            const writer = surface.storage.transmission, write = writer.write.bind(writer), ids = [];
            writer.write = (sid, argument) => { const size = write(sid, argument); if (size > 0 && writer.state.buffer[1] === 0x7a) ids.push(sid); return size; };
            try { const result = sync(owner); sent.push({ owner, ids }); return result; }
            finally { delete writer.write; }
        };
        const watch = session => { // 새 실제 Session의 압축 객체 본문이 정상 반환된 경우만 기록한다.
            if (session === watchedSession) return;
            watchedSession = session; const receive = session.receiveFixedGameplayPacket.bind(session);
            session.receiveFixedGameplayPacket = (entry, packet) => { // 압축 객체의 생성 전후를 읽고 원래 수신 본문을 그대로 실행한다.
                const compressed = entry === 0x00434080, sid = compressed ? new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint16(4, true) : 0;
                const before = compressed ? session.core().pool.slot(sid)[11] : 0, result = receive(entry, packet);
                if (compressed) {
                    received.push(sid); const raw = session.core().pool.slot(sid); // 실제 정상 배송 직후 같은 물리를 읽는다.
                    if (raw[10] === 89 && (before & 1)) { const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); residences.push({ sid, frame: view.getInt32(36, true), nibble: raw[12] & 15, base: view.getInt32(42, true), saved: remote.app._clientLocal.savedGame().value }); }
                }
                return result;
            };
            const login = session.receiveFixedLoginPacket.bind(session); // 실제 LoginBegin의 패킷과 원본 본문을 그대로 쓴다.
            session.receiveFixedLoginPacket = (entry, sender, connection, packet) => {
                const result = login(entry, sender, connection, packet);
                if (entry === 0x004b3b40) beginSeeds.push(new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint32(30, true));
                if (entry === 0x004b3e90) spPackets.push({ frame: remote.app._gameClock.time().number, packet: Buffer.from(packet).toString('hex'), after: threeBattleFundsAndClock(remote) });
                return result;
            };
        };
        for (const side of survivors) side.app._clientConnectionActivity.autoRestart().value = 1; // 제품 자동 재접속 옵션만 켠다.
        await host.finish(); // 실제 호스트 소켓과 제품 Client를 종료한다.
        const states = []; let restored = false; // 실제 전환만 기록하며 성공 신호를 쓰지 않는다.
        for (let frame = 0; frame < 800; frame++) { // 제품 프레임·TCP와 감시를 수행하여 실제 재입장을 기다린다.
            for (const side of survivors) { // 각 독립 Client의 동일 제품 처리 순서다.
                const app = side.app; app._gameClock.captureFrame(); await side.poll();
                const world = app._campaignWorld; if (!world) throw new Error('원격 재접속 중 현재 World 누락:' + JSON.stringify(states));
                const session = world.session(); if (side === remote && world !== oldRemoteWorld) watch(session); await session.pollLocalConnectionStateAsync(); session.pumpLocalConnection();
                await app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('세 Client 실제 감시'), app);
                if (world.connecting && session.localConnectionReady()) app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('재입장 실제 HUD'), app);
                app._clientGump.lifetime().cleanup(); app._clientGump.idle();
            }
            const item = survivors.map(side => { const app = side.app, session = app._campaignWorld.session(), wire = session.sharedConnectionTransport(); return { phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], role: wire.role, ready: session.localConnectionReady(), own9: wire.exists(9), changed: app._campaignWorld !== (side === peer ? oldPeerWorld : oldRemoteWorld), command: app._clientGuide.pending().pendingCommand() }; }); // 실제 상태·역할·현재 World만 읽는다.
            if (JSON.stringify(states.at(-1)) !== JSON.stringify(item)) states.push(item);
            if (item[0].role === 'LanHost' && item[1].role === 'LanClient' && item.every(value => value.phase === 14 && value.ready && value.own9) && item[1].changed) { restored = true; break; }
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.equal(restored, true, JSON.stringify(states));
        assert.equal(peer.app._campaignWorld, oldPeerWorld); assert.notEqual(remote.app._campaignWorld, oldRemoteWorld);
        assert.throws(() => oldRemoteWorld.session(), /반납/); // 교체된 이전 World의 장치는 더 이상 사용할 수 없다.
        assert.deepEqual(beginSeeds, [battleSeed]); // 실제 LoginBegin +30에 선출된 호스트의 비영 seed가 들어 있다.
        assert.equal(peer.app._clientGameplay.gameAux().resourcePoolBits, battleSeed);
        assert.equal(remote.app._clientGameplay.gameAux().resourcePoolBits, battleSeed);
        const fundsAtReady = survivors.map(threeBattleFundsAndClock); // 단계14 관측 시점과 뒤늦은 패킷 적용을 구별한다.
        for (const [index, side] of survivors.entries()) { // World 교체 뒤에도 같은 Client 캐시의 객체와 99개 원소가 유지된다.
            const cache = side.app._clientGameplay.terrainStamp().variants;
            assert.equal(cache, terrainCaches[index]); assert.deepEqual(cache, terrainValues[index]);
        }
        // 원래 후속 프레임에서 SP 수신 본문과 모든 압축 객체의 실제 배송 완료를 기다린다.
        for (let frame = 0; frame < 300 && !reconnectRestoreDeliveryComplete(sent, received, spPackets); frame++) {
            // 살아남은 Client마다 시계를 갱신하고 Poll, 지연 큐 전달, 로그인 타이머를 한 프레임씩 진행한다.
            for (const side of survivors) { const app = side.app; app._gameClock.captureFrame(); await side.poll(); const session = app._campaignWorld.session(); await session.pollLocalConnectionStateAsync(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); }
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.equal(reconnectRestoreDeliveryComplete(sent, received, spPackets), true, 'SP/압축 객체의 실제 수신 완료 누락');
        const fundsAfterDelivery = survivors.map(threeBattleFundsAndClock); // 원래 복원 패킷을 모두 소비한 시점의 비트와 시각이다.
        if (process.env.NETSTORM_RECONNECT_SP_TRACE === '1') console.info('재접속 SP 시점 진단', JSON.stringify({ beforeFundsAndClock, fundsAtReady, after: fundsAfterDelivery, spPackets, sent: sent.map(value => ({ owner: value.owner, count: value.ids.length })), received: received.length }));
        assert.deepEqual(fundsAfterDelivery, beforeFundsAndClock); // 아홉 소유자 SP 원본 비트와 게임 시각의 동일성 조건은 완화하지 않는다.
        assert.deepEqual(sent.map(item => item.owner), [remote.app._clientGameplay.player.battleOwner]);
        assert.ok(sent[0].ids.length > 0); assert.deepEqual(received, sent[0].ids); // writer와 실제 정상 배송의 SID 및 순서가 모두 같아야 한다.
        assert.ok(residences.length > 0); // 실제 새로 생성된 거주 구역이 저장 게임 경로를 거친다.
        for (const item of residences) { // C++ RawAssetPostPop::Residence의 현재 frame·주민 nibble 계산과 비교한다.
            assert.equal(item.saved, true); const value = Math.trunc(item.frame / 2) * 2 + item.nibble, group = value < 6 ? 0 : value < 12 ? 1 : value < 18 ? 2 : 3;
            assert.equal(item.base, value - group * 6, '거주 구역 SID ' + item.sid);
        }

        const active = []; // 종료 전 실제 listener가 점유한 포트가 있는지 확인한다.
        // 포트마다 TCP 열기를 시험해 점유 여부를 모으고, 열리지 않으면 주소 사용 중(10048) 오류인지 확인한다.
        for (const port of ports) { const result = await probeTcpPort(port); active.push(result); if (!result.open) assert.equal(result.error, 10048); }
        assert.ok(active.some(result => !result.open), JSON.stringify({ ports, active }));
    // 장면을 만든 역순으로 모두 반납해 소켓이 닫히게 한다.
    } finally { for (const side of scenes.slice().reverse()) await side.finish(); }
    // 모든 실제 Client 반납이 끝난 뒤 같은 OS 포트를 재바인드하여 실제 해제를 확인한다.
    for (const port of ports) assert.deepEqual(await probeTcpPort(port), { open: true, error: 0 }, '반납되지 않은 TCP 포트: ' + port);
    const operations = scenes.flatMap(side => side.lanOperations); // 모든 실제 Client 문서의 소켓 요청을 합친다.
    assert.ok(operations.includes('listenClient')); assert.ok(operations.some(op => op === 'connect' || op === 'beginConnect'));
    assert.ok(operations.includes('close')); assert.equal(operations.includes('udpOpen'), false); // 이 TCP 대기실·재접속 경로에서는 UDP bind가 발생하지 않았다.
});

test('저장 없는 시작 질문 읽기는 거절로 끝나고 상태를 되돌린다', async t => {
    const s = await scene(t), app = s.app;
    try {
        const file = s.host.savedState.path();
        // 저장 파일 옆의 LAN 복구 보조 파일들을 지우며, 없어서 나는 오류는 무시한다.
        for (const suffix of ['', '.lan', '.lan.next', '.lan.prev']) try { fs.rmSync(file + suffix); } catch { void 0; }
        const before = app._clientLocal.state().current.slice();
        const out = requestLanBattleReconnect({ app, network: s.network, world: null, savedState: { fileNames: new RawFileName(), device: s.host.savedState }, devices: { closeAll: () => {}, takeServerRun: () => assert.fail('단독 없음 인계') } });
        assert.equal(out.remote, false);
        assert.equal(out.rejected, true);
        assert.equal(out.failure, 'missingNativeCheckpoint');
        assert.deepEqual(app._clientLocal.state().current, before);
        assert.equal(app._clientLocal.state().next[0], 0);
        const queue=app._clientGuide.pending();
        assert.equal(queue.pendingCommand(),'ModRecoveryFailed');assert.equal(s.network.existingLanRecovery().takeFailure(),undefined);
        // 실제 다음 Native Poll에서 같은 메뉴/Tell을 만들며 세부 오류 문자열을 본문에 노출하지 않는다.
        await s.poll();const dialog=app._mainMenu.dialog;
        assert.ok(dialog);assert.match(dialog.content.styleText,/MOD LAN/);assert.doesNotMatch(dialog.content.styleText,/missingNativeCheckpoint/);assert.equal(queue.pending(),false);
        assert.equal(queue.phase,ClientPhase.Dialog);assert.equal(dialog.buttons.length,1);assert.equal(dialog.buttons[0].command.name,'Tell');assert.equal(dialog.buttons[0].command.argument,'Blank');
        await s.poll();assert.equal(app._mainMenu.dialog,dialog);assert.equal(queue.pending(),false);
    } finally { await s.finish(); }
});

test('거절 안내: 다른 공통 전환 뒤에 실제 저장 실패를 게시하고 다음 Poll에 한 번만 표시한다',async t=>{
    const s=await scene(t),app=s.app,queue=app._clientGuide.pending();
    try{
        const recovery=s.network.lanRecovery();recovery.reject('실제 저장 분류 거절');queue.post({command:'Tell',argument:'keep'});
        await s.poll();assert.equal(queue.pendingCommand(),'Tell');assert.deepEqual(queue.take(),{command:'Tell',argument:'keep'});
        const previous=app._mainMenu.dialog;await s.poll();assert.equal(queue.pendingCommand(),'ModRecoveryFailed');assert.equal(app._mainMenu.dialog,previous);
        await s.poll();const dialog=app._mainMenu.dialog;assert.ok(dialog);assert.notEqual(dialog,previous);assert.equal(queue.pending(),false);assert.equal(recovery.takeFailure(),undefined);
        await s.poll();assert.equal(app._mainMenu.dialog,dialog);assert.equal(queue.pending(),false);
    }finally{await s.finish();}
});

test('거절 안내: 실제 Fort 설치의 차단 저장 읽기도 다음 공통 Tick에서 같은 메뉴 안내로 복귀한다',async t=>{
    const s=await scene(t),app=s.app,queue=app._clientGuide.pending();
    try{
        const file=s.savedState.path();fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file+'.lan',Buffer.of(1,2,3));
        app._gameData.set('startupStateCheck',1);app._state=AppState.MAIN_MENU;
        app._runScriptCommand({name:'Connect',argument:'0'});app.platform.extensions.invoke('input.frame',()=>assert.fail('실제 입력'),app);
        await s.poll();assert.ok(app._campaignWorld);assert.equal(queue.pendingCommand(),'ModRecoveryFailed');
        await s.poll();const dialog=app._mainMenu.dialog;assert.equal(app._campaignWorld,null);assert.ok(dialog);assert.match(dialog.content.styleText,/MOD LAN/);assert.equal(queue.pending(),false);
        await s.poll();assert.equal(app._mainMenu.dialog,dialog);assert.equal(queue.pending(),false);
    }finally{await s.finish();}
});

test('살아 있는 전투는 끊김 없이 인계를 요청하지 않는다', async t => {
    const s = await scene(t), app = s.app;
    try {
        app._state = AppState.MAIN_MENU;
        app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll();
        acceptPlayerName(app, 'GeneralOwner');
        // 로비 포트와 다른 게임 포트를 고를 때까지 다시 고른다.
        const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
        app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
        await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true);
        await untilLobby(async () => { app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); return s.network.lanLobby().battleRequest(); });
        await s.poll();
        const world = app._campaignWorld;
        // 살아 있는 연결에서는 Session의 서버 인수 경로가 호출되면 안 된다(EL-9e3c1a: 주입 대신 실제 Session 메서드 감시).
        world.session().takeServerForState = () => assert.fail('살아 있는 인계');
        const out = await pollLanBattleReconnect({ app, network: s.network, world, devices: { status: () => assert.fail('살아 있는 연결 안내') } });
        assert.equal(out.triggered, false);
        assert.equal(out.requested, null);
        assert.notEqual(app._campaignWorld, null);
    } finally { await s.finish(); }
});

test('끊긴 서버는 같은 Client의 서버 인수 장치까지 요청한다', { timeout: 240000 }, async t => {
    const { host, peer } = await twoBattle(t, true);
    let failure, cleanupFailure;
    try {
        await completeBattleForRecovery(host, [host, peer]);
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
        takeSession.takeServerForState = (...args) => { calls.push(['takeServer', true]); return takeOriginal(...args); };
        const out = await pollLanBattleReconnect({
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
        assert.equal(readLanRecoveryCheckpoint(file).kind, 'LanEmpty'); // 실제 LAN 전투는 광고 경로 캡슐을 보관한다.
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
        // 로비 포트와 다른 게임 포트를 고를 때까지 다시 고른다.
        const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort);
        app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
        await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true);
        await untilLobby(async () => { app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); return s.network.lanLobby().battleRequest(); });
        await s.poll();
        app._gameData.setInt('minBattlePlayers', 1);
        // 로컬 접속이 준비될 때까지 최대 400번 접속 상태와 타이머를 진행시킨다.
        for (let count = 0; count < 400 && !app._campaignWorld.session().localConnectionReady(); count += 1) { app._gameClock.captureFrame(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); await new Promise(resolve => setTimeout(resolve, 10)); }
        assert.equal(app._campaignWorld.session().localConnectionReady(), true);
        app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('전투 완료 API'), app);
        const file = s.host.savedState.path();
        try { fs.rmSync(file); } catch { void 0; }
        // 이전 실행에서 남은 복구 기록 파일들을 지운다.
        for (const suffix of ['.lan', '.lan.next', '.lan.prev']) try { fs.rmSync(file + suffix); } catch { void 0; }
        app._clientLocal.reconnectSaveEnd().value = 0;
        app._runCampaignKernelFrame();
        assert.equal(readLanRecoveryCheckpoint(file).kind, 'LanEmpty'); // 빈 MOD도 일반 단독 저장과 구별한다.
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


// 실제 대기실 취소가 next/Zone을 지우더라도 원격 요청의 전체 Native 블록을 복원해야 한다.
test('원격 게시: 실제 대기실 반납 뒤 next와 Zone을 보존하고 다른 호스트 전환은 거부한다', { timeout: 120000 }, async t => {
    // 두 제품 Client가 실제 ACK로 예약한 미소비 대기실 요청이다.
    const { host, peer } = await twoBattle(t, false, true);
    try {
        // peer 요청은 Zone 할당을 소유하지 않아 실제 취소가 next7/Zone만 반납한다.
        const app = peer.app, local = app._clientLocal, state = local.state(), queue = app._clientGuide.pending(), routes = peer.network.pendingLanBattle().routes;
        local.zonePending().value = 71; state.next[33] = 1; state.next[34] = 123;
        // 같은36DWORD의 원격 포트만 광고 경로로 해석될 수 있다.
        const expected = state.next.slice(); expected[31] = routes.resolve(12345, expected[31]);
        queue.post({ command: 'Tell', argument: 'keep' });
        assert.throws(() => peer.network.postReconnectBattleWorld({ routes, remoteSubscriber: 12345 }), /다른 호스트 전환/);
        assert.equal(peer.network.lanLobby().current(), null);
        assert.deepEqual(state.next, expected); assert.equal(local.zonePending().value, 71);
        assert.equal(queue.pendingCommand(), 'Tell'); assert.deepEqual(queue.take(), { command: 'Tell', argument: 'keep' });
        // 유효한 실제 복구의 Zone은0이며 이 반납 순서 검사의 불투명 표식은 다음 설치로 보내지 않는다.
        local.zonePending().value = 0; state.next[0] = 0;
    } finally { await peer.finish(); await host.finish(); }
});

// 다음 Tick 소비는 관찰용 성공 callback이 아니라 실제 State7/8·TCP/World 부모를 실행해야 한다.
// 일반 Fort와 기존 Ready 전투의 서로 다른 정리 경로 모두 실제 새 World로 교체한다.
for (const fromBattle of [false, true]) {
test(`원격 게시: 공통 큐의 다음 Poll이 ${fromBattle ? 'Ready 전투' : '일반 Fort'}에서 실제 새 World와 Native 복구 시작을 한 번 설치한다`, { timeout: 120000 }, async t => {
    // 실제 두 대기실이 제공한 명단/광고 주소를 사용한다.
    const { host, peer } = await twoBattle(t, false, !fromBattle);
    try {
        // host의 원래 전투 준비가 실제 게임 포트를 듣도록 한다.
        if (!fromBattle) await host.poll();
        // peer의 같은 Native 요청을 복구 표식으로 인계한다. 주소/Zone/Player 명단은 새로 만들지 않는다.
        const app = peer.app, state = app._clientLocal.state(), previous = app._campaignWorld, queue = app._clientGuide.pending(), routes = peer.network.pendingLanBattle().routes;
        state.next[0] = 7; state.next[33] = 1; state.next[34] = Math.trunc(previous.session().sp(1)) >>> 0;
        // 실제 복구 읽기(readSaved)가 pending에 넣는 같은 전투 Fort 이름이다. 복구 State7은 이 pending 이름을 현재 Fort로 고른다(CPP SelectReconnectFortForState, 2026-12-23 EL-9-85).
        app._clientFort.pendingBytes().fill(0).set(app._clientFort.currentBytes().subarray(0, app._clientFort.pendingBytes().length - 1));
        // RawBattleReconnect가 복사하는 저장 주소는 typed20이 아니라 실제 상대 주소 문자열이다.
        const address = lobbyPeerText(peer.network.pendingLanBattle().serverAddress, routes.resolve(12345, state.next[31]));
        new Uint8Array(state.next.buffer, state.next.byteOffset, state.next.byteLength).set(new TextEncoder().encode(address + '\0'), 0x54);
        // 실제 Native Poll 도중 새 게시가 생기는 입력을 전달한다. 원래 Poll의 반환값은 그대로 유지한다.
        const nativePoll = peer.network.pollState.bind(peer.network);
        let posted = null;
        peer.network.pollState = () => {
            // 실제 제어/Native Poll을 먼저 실행하며 관찰용 성공값을 반환하지 않는다.
            const result = nativePoll();
            posted = peer.network.postReconnectBattleWorld({ routes, remoteSubscriber: 12345 });
            assert.equal(app._campaignWorld, previous);
            return result;
        };
        await peer.poll(); peer.network.pollState = nativePoll;
        // 이번 Poll에서 새로 게시한 요청은 다음 Poll까지 원래 World와 함께 남아 있어야 한다.
        assert.equal(app._campaignWorld, previous); assert.equal(queue.pendingCommand(), 'LoadLanBattleWorld'); assert.equal(posted.request.consumed, false);
        assert.equal(await peer.poll(), true); // 비동기 설치 완료는 같은 프레임의 실제 소비 완료를 반환한다.
        assert.notEqual(app._campaignWorld, previous); assert.equal(posted.request.consumed, true); assert.equal(posted.request.starting.zonePending, 0);
        assert.equal(app._clientLocal.savedGame().value, true); assert.equal(queue.pending(), false);
        // 같은 게시를 두 번째로 실행하지 않고 새 World의 원래 연결 상태만 진행한다.
        const installed = app._campaignWorld;
        await peer.poll(); assert.equal(app._campaignWorld, installed); assert.equal(queue.pending(), false);
    } finally { await peer.finish(); await host.finish(); }
});
}

// 실제 시작 질문과 같은 HTML 명령 부모가 게시한 입력을 실제 World/Gump 뒤에서 실행한다.
test('제품 일반 입력: StateReconnect는 저장 서버 첫 후보를 실제 큐로 게시하고 뗌은 연결을 닫지 않는다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t);
    try {
        await completeBattleForRecovery(host, [host, peer]);
        const app = peer.app, state = app._clientLocal.state(), world = app._campaignWorld, connections = app._clientConnections.cleanup().transceivers.slice();
        const release = app.platform.extensions.invoke('input.command', () => assert.fail('실제 일반 입력 미연결'), app, { code: 0x820000ab, x: 0, y: 0 });
        release(); assert.deepEqual(app._clientConnections.cleanup().transceivers, connections); assert.equal(app._clientGuide.pending().pending(), false);
        app._runDialogCommand({ name: 'StateReconnect', argument: '0' }); app._runCampaignInputFrame();
        assert.equal(app._campaignWorld, world); assert.equal(app._clientGuide.pending().pendingCommand(), 'LoadLanBattleWorld');
        assert.equal(state.next[0], 7); assert.equal(state.next[33], 1); assert.ok(state.next[31] > 0);
        assert.equal(app._gameData.get('fort.mySubHandle'), 'GeneralOwner');
        assert.equal(peer.network.existingLanRecovery().rejected(), false);
        app._clientConnectionActivity.autoRestart().value = 1; app._gameClock.captureFrame();
        app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('수동 재접속 뒤 감시'), app);
        assert.equal(app._clientGuide.pending().pendingCommand(), 'LoadLanBattleWorld'); assert.equal(state.next[0], 7); // 입력이 게시한 실제 요청을 같은 프레임 감시가 덮어쓰지 않는다.
    } finally { await peer.finish(); await host.finish(); }
});

test('제품 시작 질문 Yes의 메뉴 입력은 저장 없음 거절을 실제 공통 큐에 게시한다', async t => {
    const s = await scene(t), app = s.app;
    try {
        app._state = AppState.MAIN_MENU;
        assert.equal(checkStartupState({ ...makeNetstormStartupUi(app), configInt: () => 1, readSavedState: () => 900, wallSeconds: () => 960 }), 1);
        const question = app._mainMenu.dialog; assert.equal(question.buttons[0].command.name, 'StateReconnect');
        app._onDialogCommand(question.buttons[0].command);
        assert.equal(app._clientInputQueue.peek().code, 0x020000ab);
        app.platform.extensions.invoke('input.frame', () => assert.fail('실제 메뉴 입력 미연결'), app);
        assert.equal(app._clientGuide.pending().pendingCommand(), 'ModRecoveryFailed'); assert.equal(app._clientLocal.state().next[0], 0);
        await s.poll(); assert.match(app._mainMenu.dialog.content.styleText, /MOD LAN/);
    } finally { await s.finish(); }
});

// 강제 장애도 실제 CloseAll·복구 reader·현재 Session의 State15 경로를 끝까지 사용한다.
test('제품 ForceServerDeath는 실제 저장 뒤 자기 후보를 인수하고 같은 World의 State15를 실행한다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t);
    try {
        await completeBattleForRecovery(host, [host, peer]);
        const app = peer.app, world = app._campaignWorld;
        app._runDialogCommand({ name: 'ForceServerDeath', argument: '0' });
        app._runCampaignInputFrame();
        await app.platform.extensions.invoke('client.awaitCallbacks', () => undefined, app); // 실제 입력이 시작한 OS 인수를 기다린 뒤 같은 상태를 확인한다.
        assert.equal(app._campaignWorld, world); assert.equal(app._clientLocal.state().old[0], 15); assert.equal(app._clientLocal.state().phase[0], 16);
        assert.equal(world.session().core().processState.server, true); assert.equal(peer.network.existingLanRecovery().rejected(), false);
    } finally { await peer.finish(); await host.finish(); }
});

// 외부 관찰 성공 장치를 넣지 않고 실제 저장 Player 입력을 후보 없음 경계로 구성한다.
test('복구 실패 NotRestart의 실제 Return 단추는 Native 이탈 후처리와 다음 Fort 상태까지 진행한다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t);
    try {
        await completeBattleForRecovery(host, [host, peer]);
        const app = peer.app, world = app._campaignWorld, records = app._clientPlayers.records(), data = new DataView(records.buffer, records.byteOffset, records.byteLength);
        // 이 시험 소유의 실제 Player 입력에서 참가 비트만 지워 기존 서버8과 후보 없음의 기록을 만든다.
        for (let owner = 1; owner < 9; owner++) data.setUint32(owner * 180 + 0x50, data.getUint32(owner * 180 + 0x50, true) & ~1, true);
        // 신전 없는 실제 Fort와 부족한 SP 입력으로 원문의 이탈 불허 분기를 고정한다. 사제 패킷 도착 시점에 기대값이 달라지지 않게 한다.
        const localOwner = app._clientGameplay.player.battleOwner, templeCost = world.session().core().types[world.session().stateType(0x541244)].cost;
        assert.equal(data.getUint32(localOwner * 180 + 0x7c, true), 0); assert.ok(templeCost > 0);
        app._clientSp.store().set(localOwner, 0); assert.equal(world.session().sp(localOwner), 0);
        world.session().saveServerFailure();
        app._runDialogCommand({ name: 'ForceServerDeath', argument: '0' }); app._runCampaignInputFrame();
        const serial = app._clientLocal.noRestartSerial().value, root = app._clientGump, lookup = new RawUberRootLookup(root), token = lookup.reference(serial), node = root.node(token);
        assert.ok(serial > 0); assert.ok(token > 0); assert.equal(node.controls[0].command, 0x020000c5); assert.equal(node.controls[0].parameter, 1);
        const coreBefore = app._clientCoreData.read(app._clientGameplay.player, 0).slice(), early = app._clientLocal.captureEnd().value !== 0, offset = early ? 2 : 0, counter = new DataView(coreBefore.buffer, coreBefore.byteOffset, coreBefore.byteLength).getUint16(offset, true);
        assert.equal(world.session().sp(localOwner), 0); // 실제 저장/읽기 뒤에도 같은 이탈 불허 입력이 유지된다.
        root.handle(token, 0x0200002c, root.node(node.controls[0].child).serial, 0); // 실제 돌 단추가 Kill 뒤 같은 큐에 LeaveBattle,1을 게시한다.
        app._runCampaignInputFrame();
        assert.equal(lookup.reference(serial), 0); assert.equal(app._mainMenu.dialog, null); assert.equal(app._clientLocal.state().next[0], 6);
        const coreAfter = app._clientCoreData.read(app._clientGameplay.player, 0); assert.equal(new DataView(coreAfter.buffer, coreAfter.byteOffset, coreAfter.byteLength).getUint16(offset, true), early ? Math.min(counter + 1, 0x7fbc) : Math.max(0, Math.min(counter - 1, 0x7fbc)));
        if (early) assert.ok(app._campaignProduction.ui.warnings().report().includes(app._resources.translate('~E~wGame completed!')));
        assert.equal(fs.existsSync(peer.savedState.path()), false); app._clientConnectionActivity.autoRestart().value = 1; app._gameClock.captureFrame();
        app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('이탈 프레임 감시'), app); assert.equal(fs.existsSync(peer.savedState.path()), false);
        await peer.poll(); assert.notEqual(app._campaignWorld, world);
        assert.equal(app._clientLocal.state().phase[0], 6); // 일반 Fort는 편집 UI4가 아니라 원문 State6에서 안정된다.
        const notice = app._mainMenu.dialog; assert.ok(notice);
        assert.equal(notice.x, Math.fround(app._mainMenu.width - notice.width));
        assert.equal(notice.y, Math.fround(app._mainMenu.height - notice.height));
        assert.equal(notice.body.x, Math.fround(notice.x + notice.bodyLocal.x));
        assert.equal(notice.body.y, Math.fround(notice.y + notice.bodyLocal.y));
        // 실제 창의 각 버튼도 같은 이동된 부모의 지역 좌표를 사용한다.
        for (const [index, button] of notice.buttons.entries()) {
            assert.equal(button.x, Math.fround(notice.x + notice.buttonLocals[index].x));
            assert.equal(button.y, Math.fround(notice.y + notice.buttonLocals[index].y));
        }
    } finally { await peer.finish(); await host.finish(); }
});

// 실제 단독 호스트를 State14/활성 로그인 타이머까지 준비하고 타이머는 프레임 부모에 남긴다.
async function waitingHost(t) {
    const s = await scene(t, 13579, { nativeClientDevices: true }), app = s.app;
    app._state = AppState.MAIN_MENU; app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); await s.poll(); acceptPlayerName(app, 'HealthOwner');
    const lobbyPort = await chooseLobbyPort(); let gamePort; do { gamePort = await chooseLobbyPort(); } while (gamePort === lobbyPort); // 두 실제 소켓에 서로 다른 임시 포트를 선택한다.
    app._gameData.setInt('lanLobbyPort', lobbyPort); app._gameData.setInt('gameServerPort', gamePort); app._clientGameplay.gameServerPort().value = gamePort;
    await s.network.lanLobby().start(true, false); await s.network.lanLobby().start(true, true);
    await untilLobby(async () => { app._gameClock.captureFrame(); await s.network.pollState();await s.network.pumpState(); return s.network.lanLobby().battleRequest(); }); await s.poll();
    for (let frame = 0; frame < 400 && app._clientLocal.state().phase[0] !== 14; frame++) { // 현재 State/실제 소켓만 진행하며 타이머를 별도로 호출하지 않는다.
        app._gameClock.captureFrame(); await s.poll(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); await new Promise(resolve => setTimeout(resolve, 10));
    }
    assert.equal(app._clientLocal.state().phase[0], 14); assert.notEqual(app._clientLocal.loginEnd().value, 0); return s;
}

test('제품 프레임: 패킷 Pump는 타이머를 실행하지 않고 입력 뒤 감시는 같은 프레임 한 번만 실행한다', { timeout: 120000 }, async t => {
    const s = await waitingHost(t), app = s.app, session = app._campaignWorld.session();
    try {
        const root = app._clientGump, lookup = new RawUberRootLookup(root);
        const progress = () => { const serial = app._clientHtml.window.transientSerial, token = lookup.reference(serial); return [app._clientLocal.loginEnd().value, serial, token ? root.node(token).body : 0]; }; // 실제 타이머의 기한/HTML 본문만 관찰한다.
        const before = progress(); session.pumpLocalConnection(); assert.deepEqual(progress(), before);
        const original = session.runConnectionLoginTimer.bind(session); let timers = 0; session.runConnectionLoginTimer = () => { timers++; return original(); }; // 실제 부모를 그대로 실행하며 호출 수만 센다.
        app._gameClock.captureFrame(); const callback = session.connectionCallbackActive; session.connectionCallbackActive = () => true;
        try { assert.throws(() => app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('감시 재진입'), app), /callback 재진입/); } finally { session.connectionCallbackActive = callback; } // 실패 후 같은 프레임의 정상 실제 부모는 아직 실행할 수 있어야 한다.
        const result = app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('실제 프레임 감시 미연결'), app);
        assert.equal(result.triggered, false); assert.equal(timers, 1); assert.notDeepEqual(progress(), before);
        const after = progress(); assert.equal(app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('중복 감시'), app), false); assert.equal(timers, 1); assert.deepEqual(progress(), after);
    } finally { await s.finish(); }
});

test('제품 프레임: 실제 서버 끊김은 장애 저장과 State15 인수를 한 번만 실행한다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t), app = peer.app, session = app._campaignWorld.session();
    try {
        await completeBattleForRecovery(host, [host, peer]);
        app._gameClock.captureFrame(); const alive = app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('생존 감시 미연결'), app); assert.equal(alive.triggered, false);
        await host.finish(); app._clientConnectionActivity.autoRestart().value = 1;
        await untilLobby(() => { app._gameClock.captureFrame(); session.pumpLocalConnection(); return !app._clientConnections.cleanup().transceivers[9]; });
        let saves = 0, timers = 0; const save = session.saveServerFailure.bind(session), timer = session.runConnectionLoginTimer.bind(session);
        session.saveServerFailure = () => { saves++; return save(); }; session.runConnectionLoginTimer = () => { timers++; return timer(); }; // 실제 저장/타이머 효과를 바꾸지 않는 계수다.
        app._gameClock.captureFrame(); const result = await app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('제품 감시 미연결'), app);
        assert.equal(result.triggered, true); assert.equal(result.requested.rejected, false); assert.equal(saves, 1); assert.equal(timers, 1); assert.equal(app._clientLocal.state().old[0], 15);
        assert.equal(app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('중복 감시'), app), false); assert.equal(saves, 1); assert.equal(timers, 1);
    } finally { await peer.finish(); await host.finish(); }
});

// 연결이 끊긴 프레임에서도 사용자가 입력한 직접 메뉴 복귀(next3)는 자동 인수보다 먼저 확정한다.
test('제품 프레임: 끊김 뒤 LeaveBattle2의 메뉴 복귀를 자동 감시가 덮어쓰지 않는다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t), app = peer.app, session = app._campaignWorld.session();
    try {
        await host.finish(); app._clientConnectionActivity.autoRestart().value = 1;
        await untilLobby(() => { app._gameClock.captureFrame(); session.pumpLocalConnection(); return !app._clientConnections.cleanup().transceivers[9]; });
        app._clientInputQueue.pushCommand(0x020000c5, 2, 2); app.platform.extensions.invoke('input.frame', () => assert.fail('직접 메뉴 복귀 입력'), app);
        assert.equal(app._clientLocal.state().next[0], 3); assert.equal(app._clientLocal.abortPending().value, 0);
        app._gameClock.captureFrame(); app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('메뉴 복귀 뒤 감시'), app);
        assert.equal(app._clientLocal.state().next[0], 3);
    } finally { await peer.finish(); await host.finish(); }
});

// 실제 객체 풀의 할당 슬롯과 모든50BYTE를 읽기 전용으로 보존한다. 자유 목록 머리/예약 SID는 게임 객체 비교에서 뺀다.
function allocatedWorldSnapshot(session) {
    const pool = session.core().pool, bytes = pool.bytes(), rows = new Map(), hash = createHash('sha256'), key = new Uint8Array(4), word = new DataView(key.buffer);
    for (let sid = 5; sid < pool.capacity; sid++) { // 현재 할당 객체만 SID 순서로 같은 물리 바이트를 읽는다.
        if (sid === pool.layout.predictableFirst || bytes[sid * 50 + 11] & 1) continue;
        const row = bytes.slice(sid * 50, sid * 50 + 50); rows.set(sid, row); word.setUint32(0, sid, true); hash.update(key); hash.update(row);
    }
    return { rows, digest: hash.digest('hex') };
}

// 상태/전송/Ready/저장 성공을 주입하지 않고 실제 닫힘과 제품 프레임으로 복구 완료까지 진행한다.
test('실제 서버 인수: OS listener 완료 뒤 내부9와 State16을 게시하고 현재 World/SP를 보존한다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t, false, false, true), app = peer.app, world = app._campaignWorld, session = world.session();
    try {
        for (const side of [host, peer]) assert.equal(side.app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 입력/HUD 완료'), side.app), true); // 실제 Ready 부모가 각 World를 공개한다.
        const owner = app._clientGameplay.player.battleOwner, funds = 1234.5;
        session.spStorage().set(owner, new Uint32Array(new Float32Array([funds]).buffer)[0]); // 저장/복원 입력을 기본 자본과 다른 값으로 설정하며 완료 신호는 바꾸지 않는다.
        const before = allocatedWorldSnapshot(session), seed = app._clientRandom.game.state, ticks = app._clientLocal.clockSynchronization().gameTicks;
        assert.ok(before.rows.size > 0); app._clientConnectionActivity.autoRestart().value = 1; await host.finish();
        const states = []; let restored = false;
        for (let frame = 0; frame < 400; frame++) { // 실제 State Poll·TCP/내부 수신·프레임 감시만 진행하고 전환 결과를 관찰한다.
            app._gameClock.captureFrame(); await peer.poll();
            assert.equal(app._campaignWorld, world, JSON.stringify(states)); session.pollLocalConnectionState(); session.pumpLocalConnection();
            await app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('실제 복구 프레임'), app);
            app._clientGump.lifetime().cleanup(); app._clientGump.idle(); // 실제 공통 프레임처럼 이전 HTML/경고를 정리하고 기한을 처리한다.
            const wire = session.sharedConnectionTransport(), item = { phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], role: wire.role, own9: wire.exists(9), ready: session.localConnectionReady(), end: app._clientLocal.loginEnd().value };
            if (JSON.stringify(states.at(-1)) !== JSON.stringify(item)) states.push(item);
            if (wire.role === 'LanHost' && wire.sharedNetwork().tcp.isListening() && wire.exists(9) && item.phase === 16 && !item.ready) { restored = true; break; }
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.equal(restored, true, JSON.stringify(states)); assert.equal(app._clientLocal.savedGame().value, true); assert.equal(session.sp(owner), funds);
        assert.equal(app._clientRandom.game.state, seed); assert.equal(app._clientLocal.clockSynchronization().gameTicks, ticks);
        const after = allocatedWorldSnapshot(session); assert.equal(after.rows.size, before.rows.size); assert.equal(after.digest, before.digest);
        assert.equal(readLanRecoveryCheckpoint(peer.savedState.path()).kind, 'LanEmpty');
    } finally { await peer.finish(); await host.finish(); }
});

// 상태/전송/Ready/저장 성공을 주입하지 않고 실제 닫힘과 제품 프레임으로 복구 완료까지 진행한다.
test('현재 World 복원: 실제63h 수신과 타이머로 전투14·Ready 및 객체/SP를 복원한다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t, false, false, true), app = peer.app, world = app._campaignWorld, session = world.session();
    try {
        for (const side of [host, peer]) assert.equal(side.app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 입력/HUD 완료'), side.app), true); // 실제 Ready 부모가 각 World를 공개한다.
        const owner = app._clientGameplay.player.battleOwner, funds = 1234.5;
        session.spStorage().set(owner, new Uint32Array(new Float32Array([funds]).buffer)[0]); // 저장/복원 입력을 기본 자본과 다른 값으로 설정하며 완료 신호는 바꾸지 않는다.
        const candidates = [...allocatedWorldSnapshot(session).rows].filter(([, raw]) => raw[10] >= 70 && raw[34] === owner && !(raw[11] & 7)); // 현재 소유한 실제 게임 객체만 선택 입력 후보로 읽는다.
        const selected = candidates[0]?.[0]; assert.ok(selected, JSON.stringify([...allocatedWorldSnapshot(session).rows].filter(([, raw]) => raw[10] >= 70).slice(0, 20).map(([sid, raw]) => [sid, raw[10], raw[34], raw[11]]))); world.select(selected, 0); assert.equal(app._clientGameplay.selection.selected, selected);
        world.resetCampaignCamera(); const camera = world.cameraGlobals(), homeView = camera.rendererView().bytes.slice(), homeTarget = camera.target().pixels.slice(); // 원문 타이머는 저장 전투라도 마지막에 본섬 카메라를 다시 맞춘다.
        camera.requestPixels(17, 31); camera.applyPixelsToRendererAndSnapshot(17, 31); assert.notDeepEqual(camera.target().pixels, homeTarget); // 정상 카메라 입력을 본섬과 다른 위치에 둔다.
        const before = allocatedWorldSnapshot(session), seed = app._clientRandom.game.state, ticks = app._clientLocal.clockSynchronization().gameTicks;
        assert.ok(before.rows.size > 0); app._clientConnectionActivity.autoRestart().value = 1; await host.finish();
        const states = []; let restored = false;
        for (let frame = 0; frame < 400; frame++) { // 실제 State Poll·TCP/내부 수신·프레임 감시만 진행하고 전환 결과를 관찰한다.
            app._gameClock.captureFrame(); await peer.poll();
            assert.equal(app._campaignWorld, world, JSON.stringify(states)); session.pollLocalConnectionState(); session.pumpLocalConnection();
            await app.platform.extensions.invoke('battle.pollConnectionHealth', () => assert.fail('실제 복구 프레임'), app);
            app._clientGump.lifetime().cleanup(); app._clientGump.idle(); // 실제 공통 프레임처럼 이전 HTML/경고를 정리하고 기한을 처리한다.
            const wire = session.sharedConnectionTransport(), item = { phase: app._clientLocal.state().phase[0], next: app._clientLocal.state().next[0], role: wire.role, own9: wire.exists(9), ready: session.localConnectionReady(), end: app._clientLocal.loginEnd().value };
            if (JSON.stringify(states.at(-1)) !== JSON.stringify(item)) states.push(item);
            if (wire.role === 'LanHost' && wire.sharedNetwork().tcp.isListening() && wire.exists(9) && item.phase === 14 && item.ready && item.end === 0) { restored = true; break; }
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.equal(restored, true, JSON.stringify(states)); assert.equal(app._clientLocal.savedGame().value, true); assert.equal(session.sp(owner), funds);
        assert.equal(app._clientRandom.game.state, seed); assert.equal(app._clientLocal.clockSynchronization().gameTicks, ticks);
        assert.equal(app._clientGameplay.selection.selected, selected); assert.deepEqual(camera.rendererView().bytes, homeView); assert.deepEqual(camera.target().pixels, homeTarget);
        const after = allocatedWorldSnapshot(session); assert.equal(after.rows.size, before.rows.size); assert.equal(after.digest, before.digest);
        assert.equal(readLanRecoveryCheckpoint(peer.savedState.path()).kind, 'LanEmpty');
    } finally { await peer.finish(); await host.finish(); }
});

// 일반 Begin/초기 간헐천은 다음 소비자에서 검증한다. 여기서는 실제 두 소켓의 Commander5번 표본 왕복만 진행한다.
test('제품 시간 수신: 실제 두 Client의 장기5번과 TCP 표본 응답은 같은 현재70표본에 반영된다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t), samples = peer.app._clientLocal.clockSamples();
    try {
        for (let frame = 0; frame < 400 && samples.received === 0; frame++) { // Ready 뒤 로그인 타이머를 새로 돌리지 않고 실제 Poll·시간 송신/응답만 진행한다.
            // 표본을 받을 때까지 최대 400프레임 동안 양쪽의 Poll과 내부 큐 전달을 진행한다.
            for (const s of [host, peer]) { s.app._gameClock.captureFrame(); await s.poll(); const session = s.app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); }
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.ok(samples.sent > 0); assert.ok(samples.received > 0); assert.ok(samples.samples.some(bytes => new DataView(bytes.buffer).getFloat64(24, true) !== 0));
        // 양쪽의 0x5 수신 표에 원본 주소의 스냅숏 수신 함수가 등록됐는지 확인한다.
        for (const s of [host, peer]) { const table = s.app._campaignWorld.session().sharedConnectionTransport().dispatch; assert.equal(table.snapshotReceiver(5).nativeEntry, 0x004c1f60); }
    } finally { await peer.finish(); await host.finish(); }
});

// 실제 받침 건설과 고정3fh FIFO 배송 뒤 상대의 SID/TYPE/좌표를 비교한다. 전체 초기 전투/원격 복원은 후속이다.
test('제품 건설 수신: 실제 받침 확정은 고정3fh로 상대에게 같은9개 SID와 위치를 만든다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t), scenes = [host, peer], type = host.app._campaignWorld.session().core().bridgeState.noIslandType;
    const received = () => peer.network.client().executionLedger().read().nodes.reduce((sum, row) => sum + row.dispatchedByType[0x3f], 0n); // 실제 소켓/지연 진입 장부만 읽으며 관찰 callback을 주입하지 않는다.
    const supports = s => [...allocatedWorldSnapshot(s.app._campaignWorld.session()).rows].filter(([,raw]) => raw[10] === type).map(([sid,raw]) => { const view = new DataView(raw.buffer,raw.byteOffset,50); return [sid,raw[10],view.getFloat32(14,true),view.getFloat32(18,true),raw[34]]; }); // 같은 실제 타입/위치/소유자만 투영하고 성공 상태는 쓰지 않는다.
    try {
        const before = received(), original = supports(host); assert.equal(host.app._campaignWorld.session().confirmSupport(100,100), true); // 실제 Session 건설 본문이9개 서버 객체를 확정하고 통지를 송신한다.
        const expected = supports(host); assert.equal(expected.length, original.length + 9);
        for (let frame = 0; frame < 400; frame++) { // 실제 Native Poll·TCP/내부/지연 큐만 진행하며 로그인 Begin은 별도 후속 검사에 남긴다.
            // 상대가 받침 목록을 모두 받을 때까지 최대 400프레임 동안 양쪽 Poll과 큐를 진행한다.
            for (const s of scenes) { const app = s.app; app._gameClock.captureFrame(); await s.poll(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); }
            if (received() > before && supports(peer).length === expected.length) break;
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.ok(received() > before); assert.deepEqual(supports(peer),expected); assert.equal(peer.app._campaignWorld.session().sharedConnectionTransport().dispatch.snapshotReceiver(0x3f).nativeEntry,0x004441b0);
    } finally { await peer.finish(); await host.finish(); }
});

// 실제 Begin 방송/세계 간헐천 생성과 고정3fh의 실제 FIFO 배송을 확인한다. 전체 원격 상태 일치는 i3a3에서 검증한다.
test('제품 초기 전투: 안정된 두 Client는 고정3fh와 간헐천·공유 객체를 보존한다', { timeout: 120000 }, async t => {
    const { host, peer } = await twoBattle(t, false, false, true), scenes = [host, peer], type = peer.app._clientGameplay.gameAux().geyserType;
    // 양쪽이 실제 Native 물리인지 확인해 typed 대체 경로를 성공으로 세지 않는다.
    for (const side of scenes) assert.equal(side.app._surfaceStorage.usesNativeTransmissionDevices(), true);
    const received = () => peer.network.client().executionLedger().read().nodes.reduce((sum, row) => sum + row.dispatchedByType[0x3f], 0n); // 실제 소켓/지연 진입 장부를 읽으며 관찰 callback을 주입하지 않는다.
    const geysers = () => [...allocatedWorldSnapshot(peer.app._campaignWorld.session()).rows.values()].filter(raw => raw[10] === type).length; // 현재 실제 풀의 간헐천만 세며 성공 표식을 쓰지 않는다.
    try {
        for (const s of scenes) assert.equal(s.app.platform.extensions.invoke('battle.finishConnection', () => assert.fail('실제 HUD 공개'), s.app), true); // 실제 Ready 뒤의 정상 입력/HUD 수명이다.
        host.app._clientInputQueue.pushCommand(0x020000f5, 0, 0); host.app._runCampaignInputFrame();
        for (let frame = 0; frame < 600; frame++) { // 같은 실제 입력/Begin 뒤 Native Poll·패킷·로그인 타이머와 Gump 기한을 진행한다.
            // 로그인이 끝나고 패킷과 간헐천이 도착할 때까지 최대 600프레임 동안 양쪽 접속, 타이머, Gump를 진행한다.
            for (const s of scenes) { const app = s.app; app._gameClock.captureFrame(); await s.poll(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); app._clientGump.lifetime().cleanup(); app._clientGump.idle(); }
            if (scenes.every(s => s.app._clientLocal.loginEnd().value === 0) && received() > 0 && geysers() > 0) break;
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        // 양쪽이 로그인 종료, phase 14, 접속 준비 상태에 도달했는지 확인한다.
        for (const s of scenes) { assert.equal(s.app._clientLocal.loginEnd().value, 0); assert.equal(s.app._clientLocal.state().phase[0], 14); assert.equal(s.app._campaignWorld.session().localConnectionReady(), true); }
        assert.ok(received() > 0); assert.ok(geysers() > 0);
        // 실제 양끝 지연 FIFO가 연속으로 비는 구간까지 정상 프레임을 진행한다.
        const queueSizes = () => {
            const peerOwner = peer.app._clientGameplay.player.battleOwner;
            const peerLink = peer.app._campaignWorld.session().sharedConnectionTransport().connection(9);
            const hostLink = host.app._campaignWorld.session().sharedConnectionTransport().connection(peerOwner);
            if (!peerLink?.delayQueue || !hostLink?.delayQueue) return null;
            return [peerLink.delayQueue.pending(), hostLink.delayQueue.pending()];
        };
        let emptyFrames = 0, queues = null;
        // 양쪽 지연 큐가 연속 5프레임 비워질 때까지 최대 400프레임 진행한다.
        for (let frame = 0; frame < 400; frame += 1) {
            // 두 장면의 Poll, 큐 전달, 로그인 타이머, Gump 정리를 한 프레임씩 진행한다.
            for (const side of scenes) { const app = side.app; app._gameClock.captureFrame(); await side.poll(); const session = app._campaignWorld.session(); session.pollLocalConnectionState(); session.pumpLocalConnection(); session.runConnectionLoginTimer(); app._clientGump.lifetime().cleanup(); app._clientGump.idle(); }
            queues = queueSizes(); emptyFrames = queues?.every(value => value === 0) ? emptyFrames + 1 : 0;
            if (frame >= 20 && emptyFrames >= 5) break;
            await new Promise(resolve => setTimeout(resolve, 10));
        }
        assert.ok(emptyFrames >= 5, `초기 패킷 FIFO 안정 누락: ${JSON.stringify(queues)}`);
        // 서버 SID의 TYPE·소유자·좌표를 같은 물리 비트로 비교하며 로컬 표시 객체는 이 비교에 넣지 않는다.
        const sharedObjects = side => {
            const session = side.app._campaignWorld.session(), first = session.core().pool.layout.serverFirst, result = new Map();
            // 전체 World 스냅숏에서 서버 대역 SID의 객체만 골라 타입, 소유자, 좌표를 모은다.
            for (const [sid, raw] of allocatedWorldSnapshot(session).rows) {
                if (sid < first) continue; const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
                result.set(sid, [raw[10], raw[34], view.getUint32(14, true), view.getUint32(18, true)]);
            }
            return result;
        };
        const expected = sharedObjects(host), actual = sharedObjects(peer), differences = [];
        assert.equal(actual.size, expected.size); assert.equal(host.app._clientGameplay.gameAux().geyserType, type);
        // 차이는 앞쪽 일부 SID만 보고해 실패 원인을 추적할 수 있게 한다.
        for (const [sid, value] of expected) if (JSON.stringify(actual.get(sid)) !== JSON.stringify(value) && differences.length < 8) differences.push([sid, value, actual.get(sid)]);
        assert.deepEqual(differences, []);
        assert.equal(peer.app._campaignWorld.session().sharedConnectionTransport().dispatch.snapshotReceiver(0x3f).nativeEntry, 0x004441b0);
    } finally { await peer.finish(); await host.finish(); }
});
