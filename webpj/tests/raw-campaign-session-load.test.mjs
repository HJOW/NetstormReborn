// 실제 TheWarBegins 저장 자료의 Session Load를 검사한다. 플레이·포획·희생·공중 유닛 전용 행동은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { RawCampaignSession } from '../www/core/raw-campaign-session.js';
import { Netstorm } from '../www/netstorm.js';
import { synchronizeProductionControlContents } from '../www/core/client-production-sync.js';
import { runClientBridgeDecay } from '../www/core/client-bridge-decay.js';
import { pollClientBattleCompletion } from '../www/core/client-battle-completion.js';
import { pollClientConnectionHealth } from '../www/core/client-connection-health.js';
import { ClientTraceGlobals, traceClientObject, writeClientProcessSummary } from '../www/core/client-diagnostics.js';
import { captureSessionDumpBase, captureSessionStateDump, formatSessionStateDump, sessionDumpHash } from '../www/core/session-state-dump.js';
import { ProductionMaintenanceGlobals, ProductionMaintenancePanel } from '../www/core/raw-production-maintenance.js';
import { ProductionControlContext } from '../www/core/production-control-context.js';
import { ClientColorSortInput } from '../www/core/client-color-sort-input.js';
import { countContained } from '../www/core/raw-contained-finder.js';
import { CampaignSessionAssets } from '../www/core/raw-campaign-session-owners.js';
import { PriestPlacementAssets } from '../www/core/priest-placement-assets.js';
import { RawSurfaceStorage } from '../www/core/raw-surface-storage.js';
import { Kernel } from '../www/core/kernel.js';
import { InputCode, InputQueue } from '../www/core/input-queue.js';
import { CampaignUserInput } from '../www/core/campaign-user-input.js';
import { bindCampaignUserInputServices } from '../www/core/campaign-user-input-services.js';
import { clearClientUserSelection } from '../www/core/client-user-selection-cleanup.js';
import { resetClientClockSynchronization, resetClientStateZone, resetClientStateWorldStorage, resetClientSquidPool, clearClientMetaZoneRecords } from '../www/core/client-state-storage-cleanup.js';
import { StateWorldCleanupEffect } from '../www/core/raw-state-world-cleanup.js';
import { ClientStateRuntimeRetirement } from '../www/core/client-state-runtime-retirement.js';
import { cancelClientStateCursor, cleanupClientStateWorld, makeClientStateWorldHooks } from '../www/core/client-state-world-cleanup.js';
import { SoundPlayer, createSoundState } from '../www/audio/sound-player.js';
import { formatPlayerMenuText } from '../www/core/raw-player-menu.js';
import { ClientFactoryMenu } from '../www/ui/client-factory-menu.js';
import { bindClientStateWorldGlobals } from '../www/core/client-state-world-globals.js';
import { ClientKencloudGlobals } from '../www/core/client-kencloud-globals.js';
import { ClientHtmlWindowGlobals } from '../www/core/client-html-window-globals.js';
import { ClientNsInfoGlobals } from '../www/core/client-ns-info-globals.js';
import { ClientRandomGlobals } from '../www/core/random.js';
import { ClientFrameClock } from '../www/core/client-frame-clock.js';
import { ClientTimeSource } from '../www/core/client-time-source.js';
import { ClientSpGlobals } from '../www/core/client-sp-globals.js';
import { ScrambledSpStore } from '../www/core/sp-store.js';
import { RawChatChannels } from '../www/core/raw-chat-channels.js';
import { QuickHelpPopupState } from '../www/ui/quick-help-popup-state.js';
import { GameAssets } from '../www/assets/game-assets.js';
import { GamePalette } from '../www/assets/palette.js';
import { buildMenuResources } from '../www/assets/menu-assets.js';
import { SECTION_NAMES, fortSection, parseFort, refreshFortObjectRecords } from '../www/assets/fort.js';
import { TypeFlag1, TypeFlag2 } from '../www/assets/type-flags.js';
import { ARCHIVE_PATH, GameData, SETUP_PATH } from '../www/assets/game-data.js';
import { TaffArchive } from '../www/assets/taff.js';
import { decodeOriginalText, decodeWindows1252, encodeOriginalText } from '../www/assets/text-encoding.js';
import { displayTextCodec } from '../www/assets/display-text.js';
import { XlatTable } from '../www/assets/xlat.js';
import { createFortTypes } from '../www/assets/type-flags.js';
import { TypeTable } from '../www/assets/type-table.js';
import { layoutFort, pieceFrameCodes } from '../www/assets/territory.js';
import { terrainFrameCandidates } from '../www/assets/terrain-tiles.js';
import { SoundList } from '../www/audio/sound-list.js';
import { CampaignTemplateStorage } from '../www/core/campaign-template-storage.js';
import { ClientPlayerRecords } from '../www/core/client-player-records.js';
import { ClientCoreDataGlobals } from '../www/core/client-core-data-globals.js';
import { ClientSubscriberGlobals } from '../www/core/client-subscriber-globals.js';
import { captureMissionFortZone, createMissionFortLoadRequest, writeMissionFortRequest } from '../www/core/mission-fort-request.js';
import { RawMissionAiSettings } from '../www/core/raw-mission-ai-settings.js';
import { RawCampaignMissionStartBindings } from '../www/core/raw-campaign-mission-start-bindings.js';
import { RawCampaignTutorialOneBindings } from '../www/core/raw-campaign-tutorial-one-bindings.js';
import { CampaignGameWorld } from '../www/core/campaign-game-world.js';
import { makeCampaignMissionStartEffects, bindCampaignAiClientServices, bindCampaignClientInputServices, bindCampaignOwnershipTheme, bindCampaignLoginProgressServices, prepareCampaignMissionStarting, captureCampaignMissionStarting, runCampaignMissionStarting } from '../www/core/campaign-client-services.js';
import { RawCampaignFactoryDisplay } from '../www/render/raw-campaign-factory-display.js';
import { IndexedPresenter } from '../www/render/presenter.js';
import { IndexedSurface } from '../www/render/indexed-surface.js';
import { MainMenuScreen } from '../www/ui/main-menu.js';
import { projectCameraCoordinates } from '../www/render/camera-view.js';
import { cursorDisplayLogicalPalette } from '../www/render/raw-campaign-cursor-display.js';
import { buildPaletteColorTable } from '../www/core/palette-colors.js';
import { createMissionFrameGateState, RawMissionFrameGate } from '../www/core/raw-mission-frame-gate.js';
import { createMissionStartState } from '../www/core/raw-mission-start.js';
import { MissionScript, createGuideMissionScript } from '../www/core/mission-script.js';
import { CampaignGuideRuntime, releaseCampaignGuideMission } from '../www/core/campaign-guide-release.js';
import { ClientState } from '../www/core/client-state.js';
import { ClientFortCurrentName } from '../www/core/client-fort-current-name.js';
import { PacketConnection, RawPacketDispatch } from '../www/core/raw-packet-dispatch.js';
import { ClientGameplayGlobals } from '../www/core/client-gameplay-globals.js';
import { ClientConnectionGlobals } from '../www/core/client-connection-globals.js';
import { ClientChatWindowGlobals } from '../www/core/client-chat-window-globals.js';
import { ClientConnectionActivityGlobals } from '../www/core/client-connection-activity-globals.js';
import { installClientPacketDefaults } from '../www/core/client-campaign-transport.js';
import { ClientUserSelectionGlobals } from '../www/core/client-user-selection-globals.js';
import { RawUserHighlight } from '../www/core/raw-user-highlight.js';
import { ClientLocalStateGlobals } from '../www/core/client-local-state-globals.js';
import { createCameraHomeState } from '../www/core/camera-home.js';
import { DaisProcess, writeDaisProcessData } from '../www/core/raw-dais-process-data.js';
import { GunProcess } from '../www/core/raw-gun-process.js';
import { findAttachedProcess } from '../www/core/raw-wind-aviary-process.js';
import { RawPathProcess } from '../www/core/raw-path-process.js';
import { realCaptureAssets } from './capture-assets-support.mjs';
import { DATA_ROOT, loadOriginalForts, readData, readDataMap, REPO_ROOT } from './helpers.mjs';

// 보호된 실제 TYPE·SHP·팔레트와 TheWarBegins Fort를 읽는다.
const data = realCaptureAssets(), game = new GameAssets(data.table, data.database, GamePalette.parse(readData('d/GIFCLOUD.COL')));
const archive = new TaffArchive(readData(ARCHIVE_PATH));
const entry = loadOriginalForts(archive).find((candidate) => /thewarbegins.fort$/i.test(candidate.source));
const fort = parseFort(entry.bytes, createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)));
// 예상하지 않은 외부 장치는 호출된 자리에서 중단한다.
const forbidden = (name) => () => { throw new Error(`외부 장치 미연결: ${name}`); };

// 실제 앱 State 정리가 사용하는 SoundPlayer를 설치한다. 재생하지 않는 시험이 장치를 선택하면 명시적으로 실패한다.
function prepareAppStateSound(app) {
    const hooks = Object.fromEntries(['status', 'play', 'setPosition', 'setVolume', 'setPan', 'stop', 'duplicate', 'load'].map((name) => [name, forbidden(name)]));
    app._clientSoundPlayer = new SoundPlayer(app._clientSoundNames, createSoundState(), hooks);
}

// 직접 World를 설치하는 시험도 State 취소가 사용하는 실제 Renderer·강조 저장소를 연결한다.
function prepareAppStateCursor(app, session) {
    const selectCursor = (number) => { app._campaignCursor = number; }, highlight = new RawUserHighlight(app._clientGameplay.selection.highlightState(), { selectCursor });
    session.cursor().setEffects({ placement: { invalidate: (rect, flags) => app._clientRenderer.invalidate(rect, flags) }, lifecycle: { selectCursor, highlight: (mode) => highlight.highlight(mode) } });
}

// 게임 논리는 실제 몸체로 실행하고 UI·음향은 관찰하며 명령은 실제 원본 큐에 담는다.
function scene(overrides = {}, savedFort = fort) {
    const trace = [], queue = new InputQueue();
    const s = new RawCampaignSession(game, { read: forbidden('파일') }, savedFort, overrides.missionName ?? 'thewarbegins', {
        unixSeconds: overrides.unixSeconds ?? (() => 1700000000), soundNames: overrides.soundNames ?? new SoundList(), carrierRequest: overrides.carrierRequest ?? forbidden('전송'), deletion: { selected: () => 0, ...overrides.deletion },
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => trace.push('config'), refreshWindowTitle: () => trace.push('title'), resetCamera: () => trace.push('camera'), ...overrides.install },
        ownership: { refreshProduction: () => trace.push('production'), themeMode: () => 0, ...overrides.ownership },
        assets: { postPop: { playImpactSound: () => trace.push('impact') }, queueCommand: (...args) => queue.pushCommand(...args) },
        templateStorage: overrides.templateStorage, playerRecords: overrides.playerRecords, coreDataGlobals: overrides.coreDataGlobals, subscriberGlobals: overrides.subscriberGlobals, missionFortRequest: overrides.missionFortRequest, missionSubscriber: overrides.missionSubscriber, missionOptions: overrides.missionOptions, missionRestrictions: overrides.missionRestrictions, fortMission: overrides.fortMission, fortBadges: overrides.fortBadges, production: overrides.production, newTechnology: overrides.newTechnology, localLogin: overrides.localLogin,
        ownerColorTables: overrides.ownerColorTables, gameplayGlobals: overrides.gameplayGlobals, surfaceStorage: overrides.surfaceStorage, processKernel: overrides.processKernel, localStateGlobals: overrides.localStateGlobals, connectionActivityGlobals: overrides.connectionActivityGlobals, connectionFrameNumber: overrides.connectionFrameNumber, connectionRegistry: overrides.connectionRegistry, cameraScreenSize: overrides.cameraScreenSize, cameraCommit: overrides.cameraCommit, developerQueue: overrides.developerQueue, motion: overrides.motion, randomGlobals: overrides.randomGlobals, spGlobals: overrides.spGlobals,
        developerHeapTrace: overrides.developerHeapTrace, developerQueryDirectDraw: overrides.developerQueryDirectDraw, developerRecordLabel: overrides.developerRecordLabel,
        battlePeers: overrides.battlePeers, sound: { wallSeconds: () => 0, play: forbidden('소리'), playOnceAt: forbidden('위치 소리'), playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false, ...overrides.sound },
        player: { log: overrides.playerLog ?? (() => trace.push('log')) }, construction: overrides.construction, missionOutcome: overrides.missionOutcome, factoryTell: overrides.factoryTell,
        ai: { assertion: forbidden('AI 진단'), ...overrides.ai },
    });
    return { s, trace, queue };
}

// 아크 스파이어가 워크샾 파괴로 나온 발자국0×0 Dude까지 연쇄 빔으로 처리하는지 실제 Session에서 확인한다.
test('Vicious 실제 Kernel: 두 스파이어와 적 워크샾 파괴 뒤 Dude 빔이150초 동안 중단되지 않는다', () => {
    const source = loadOriginalForts(archive).find((candidate) => /vicious.fort$/iu.test(candidate.source)); // 원래 캠페인3-3의 저장 지도를 읽는다.
    const saved = parseFort(source.bytes, createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)));
    let zaps = 0, gameTime = 0; const names = new SoundList(); // 빔 음향 요청과 실제 Kernel의 입력 시각만 관찰/공급한다.
    const { s } = scene({ missionName: 'Vicious', soundNames: names, sound: { play: () => 0, playOnceAt: (_x, _y, sound) => { if (sound === names.lookup('shortZap.wav')) zaps += 1; return 0; }, playLoopAt: () => 0, stop: () => {}, isPlaying: () => false } }, saved);
    try {
        s.load(); const core = s.core(), world = s.world(), victims = []; core.processState.bindNow(() => gameTime); // 같은 실제 Session의 시계 장치다.
        const first = world.create(149, 2), second = world.create(149, 2); core.owner.set(first, 1); core.owner.set(second, 1); world.pop(first, 180, 240, 0); world.pop(second, 224, 240, 0);
        // 발자국이 겹치지 않는 실제 워크샾 두 채와 건물형 유닛을 배치한다.
        for (const [type, x] of [[86, 194], [86, 208], [75, 216]]) { const sid = world.create(type, 2); core.owner.set(sid, 2); world.pop(sid, x, 240, 0); assert.equal(core.pool.slot(sid)[11] & 4, 0); victims.push(sid); }
        // 체력/사망 결과를 쓰지 않고 실제 프레임의 정기 예약·피해·Dude 생성·빔·삭제를 진행한다.
        for (let number = 1; number <= 6000; number += 1) { gameTime = number * 0.025; s.runFrame({ game: gameTime, wall: 100 + gameTime, delta: 0.025, number }, false); }
        // 워크샾/건물의 자연 파괴와 이후에도 남아 있는 두 정기 예약을 확인한다.
        for (const sid of victims) assert.ok(core.pool.slot(sid)[11] & 1);
        assert.ok(core.processes.findEvent(first, 0).count > 100); assert.ok(core.processes.findEvent(second, 0).count > 100); assert.ok(zaps > 100);
    } finally { s.dispose(); }
});

// State 주소 접근은 실제 장기 전역을 공유하며 읽기 전용과 bool 경계를 지킨다.
test('Client State 전역: 연결 활동·Client DWORD와 모드 별칭', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const nsInfo = new ClientNsInfoGlobals(), kencloud = new ClientKencloudGlobals(), players = new ClientPlayerRecords(), templates = new CampaignTemplateStorage(), random = new ClientRandomGlobals(), popupState = new QuickHelpPopupState();
    const context = { gameplay, local, activity, storage, nsInfo, kencloud, players, templates, random, popupState, currentStorage: storage }, globals = bindClientStateWorldGlobals(context);
    // 22칸의 마지막 값은 인접 Zone stamp를 건드리지 않는다.
    activity.activeStamp().value = 11; globals.write32(0x5c853c, 0xfedcba98);
    assert.equal(globals.read32(0x5c853c), 0xfedcba98); assert.equal(activity.frames()[21], 0xfedcba98); assert.equal(activity.activeStamp().value, 11);
    globals.write32(0x542534, 0x80000001); assert.equal(local.cachedPeerIndex().value, 0x80000001); local.cachedPeerIndex().value = 17; assert.equal(globals.read32(0x542534), 17);
    globals.write32(0x54db14, 0xffffffff); assert.equal(gameplay.fullDeck().value, 0xffffffff);
    globals.write32(0x594fb8, 1); assert.equal(storage.ownerMode.fort, true); assert.equal(gameplay.player.fortMode, true);
    globals.write32(0x594fbc, 1); assert.equal(storage.ownerMode.battle, true); assert.equal(storage.links.battle, true);
    globals.write32(0x540bc0, 0); globals.write32(0x5c85d4, 1); assert.equal(gameplay.server().value, false); assert.equal(local.savedGame().value, true);
    globals.write32(0x595088, 0xffffffff); assert.equal(gameplay.gameAux().resourcePool, -1); assert.equal(globals.read32(0x595088), 0xffffffff);
    globals.write32(0x595124, 0x80000000); assert.equal(gameplay.gameAux().incomePrimed, 0x80000000);
    globals.write32(0x568afc, 0x7fc01234); globals.write32(0x568b00, 0x80000000);
    assert.equal(globals.read32(0x568afc), 0x7fc01234); assert.equal(globals.read32(0x568b00), 0x80000000);
    globals.write32(0x54c8a0, 7); assert.equal(storage.chunks.mode, 7);
    const free = storage.pool.freeCount; globals.write32(0x5424b0, 0xfedcba98);
    assert.equal(storage.pool.predictableCursor, 0xfedcba98); assert.equal(storage.pool.freeCount, free);
    globals.write32(0x5c848c, 0x7fc01234); globals.write32(0x5c8490, 0x80000000);
    assert.equal(globals.read32(0x5c848c), 0x7fc01234); assert.equal(globals.read32(0x5c8490), 0x80000000);
    globals.write32(0x5467b8, 42); globals.write32(0x59a8b0, 9); assert.equal(nsInfo.zone, 42); assert.equal(kencloud.worldRedraw().value, 9);
    random.fortCoreSeed = 0xabcd1234; globals.write16(0x5c89b4, 0x5678); assert.equal(random.fortCoreSeed, 0xabcd5678);
    assert.throws(() => globals.write16(0x5c89b6, 1), /미등록/); assert.equal(globals.players().length, 0);
    players.initialize(() => {}); assert.equal(globals.players(), players.records());
    const headers = templates.headers(); new DataView(headers.buffer, headers.byteOffset).setUint32(20, 0x87654321, true);
    assert.equal(globals.templateManager(1), 0x87654321); assert.throws(() => globals.templateManager(9), /슬롯 범위/);
    const cost = globals.typeDefault(85); cost.value = 1 / 3; assert.equal(storage.types[85].cost, Math.fround(1 / 3));
    storage.types[85].cost = 17; assert.equal(cost.value, 17); assert.throws(() => globals.typeDefault(188), /TYPE 범위/);
    const nanBits = 0x7ff8000000001234n; globals.write64Bits(0x5950b8, nanBits); globals.write64Bits(0x5c85f0, nanBits);
    assert.equal(gameplay.gameAux().readWideBits('geyserDeadline'), nanBits); assert.equal(local.loginEnd().bits, nanBits);
    globals.write64Bits(0x5c8610, 0x4024000000000000n); assert.equal(local.reconnectSaveEnd().value, 10);
    assert.throws(() => globals.write64Bits(0x565e68, 0n), /음향 장치 미연결/); assert.throws(() => globals.write64Bits(0, 0n), /미등록/);
    let songBits = null; bindClientStateWorldGlobals({ ...context, audio: { writeSongEndBits: (bits) => { songBits = bits; } } }).write64Bits(0x565e68, nanBits); assert.equal(songBits, nanBits);
    popupState.mark(7, Uint8Array.of(65, 66)); globals.write32(0x5ca938, 0);
    assert.equal(globals.read32(0x5ca938), 0); assert.deepEqual([...popupState.argumentBytes()], [65, 66]);
    assert.throws(() => globals.write32(0x594fb8, 2), /정상0\/1/); assert.equal(storage.ownerMode.fort, true);
    assert.throws(() => globals.write32(0x540c70, 1), /미등록/); assert.throws(() => globals.read32(0x5c8540), /미등록/);
    assert.throws(() => bindClientStateWorldGlobals({ ...context, gameplay: new ClientGameplayGlobals() }), /owner 필요/);
});

// State 효과가 같은 Client 전역·저장소·Runtime 장치에 도달한 순서대로 분배된다.
test('Client State 효과: 실제 장기 소유자와 선택된 외부 장치', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), players = new ClientPlayerRecords(), coreData = new ClientCoreDataGlobals();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const kernel = new Kernel(); storage.processes.bindDevices(kernel, { game: 0 }); players.bindCoreData(coreData); players.initialize(() => {});
    const connections = new ClientConnectionGlobals(local), templates = new CampaignTemplateStorage(), random = new ClientRandomGlobals(), events = [];
    const sp = new ScrambledSpStore(random.game, () => 1); sp.bindTrackingOffset({ value: 0 }); sp.initialize();
    const chat = new RawChatChannels(new Uint8Array(4800), () => 0);
    const client = { paused: () => false, popGamePause: () => events.push('resume'), resetGameClock: () => events.push('clock'),
        wallSeconds: () => 42, interpretStateOptions: () => events.push('options') };
    const audio = { popMute: () => events.push('mute'), startScene: (battle) => events.push(['music', battle]), sounds: () => ({ stopLoops: () => events.push('stop') }) };
    const context = { gameplay, storage, local, players, coreData, kernel, connections, templates, sp, chat, audio, client, currentStorage: storage, gameTime: () => 10 };
    const runtime = new ClientStateRuntimeRetirement(context), hooks = makeClientStateWorldHooks(context, { cancelInitialCursor: () => events.push('cursor'), refreshSp: () => events.push('sp') }, runtime);
    const E = StateWorldCleanupEffect; local.synchronizationConnection().value = 8; local.zoneWords().fill(0xffffffff);
    hooks.effect(E.CloseAllConnections); hooks.effect(E.EndConnections); hooks.disconnect(1); hooks.effect(E.Clear446e70); hooks.effect(E.Clear4c1f20); hooks.effect(E.Clear42b1b0);
    assert.equal(local.synchronizationConnection().value, 0); assert.equal(local.metaFirstReset().value, 0);
    gameplay.selection.selected = 5; gameplay.selection.multipleCount = -1; hooks.effect(E.ClearCursor); assert.equal(gameplay.selection.selected, 0);
    hooks.setSp(1, 15.5); assert.equal(new DataView(Uint32Array.of(sp.get(1)).buffer).getFloat32(0, true), 15.5);
    hooks.resetOtherPlayer(2, 20); assert.equal(new DataView(Uint32Array.of(sp.get(2)).buffer).getFloat32(0, true), 20);
    hooks.effect(E.ClearTemplates); hooks.effect(E.Clear445140);
    storage.priestOwnerState[1] = 99; hooks.resetPriest(1); assert.equal(storage.priestOwnerState[1], 0);
    hooks.resetAi(1); hooks.effect(E.ClearPlayerLinks); hooks.effect(E.ClearKernel); hooks.resetPool(0);
    hooks.effect(E.Clear43b540); hooks.effect(E.Reset422490); assert.equal(storage.bridgeDecayScan.next, 20);
    hooks.effect(E.ResetZone); assert.deepEqual([...local.zoneWords()], [0, 0xffff0000]);
    hooks.effect(E.MapMode); hooks.effect(E.ResumeGame); hooks.effect(E.ResumeAudio); hooks.effect(E.ResetClock); hooks.effect(E.RefreshSp);
    hooks.effect(E.SceneMusic); hooks.effect(E.Clear4a9e50); hooks.effect(E.InterpretOptions);
    assert.deepEqual(events, ['cursor', 'resume', 'mute', 'clock', 'sp', ['music', false], 'stop', 'options']);
    assert.throws(() => hooks.effect(E.KillGumps), /외부 장치 누락/); assert.throws(() => hooks.effect(0xffffffff), /미등록 Effect/);
});

// 첫 메뉴의 전체 State 부모는 실제 장기 물리를 순서대로 정리한다.
test('Client State 부모: Session 없는 실제 장기 소유자 정리', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals();
    const players = new ClientPlayerRecords(), coreData = new ClientCoreDataGlobals(), kernel = new Kernel(), random = new ClientRandomGlobals();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const clock = { game: 12 }; storage.processes.bindDevices(kernel, clock); players.bindCoreData(coreData); players.initialize(() => {});
    const connections = new ClientConnectionGlobals(local), templates = new CampaignTemplateStorage(), popupState = new QuickHelpPopupState();
    const sp = new ScrambledSpStore(random.game, () => 1); sp.bindTrackingOffset({ value: 0 }); sp.initialize();
    const chat = new RawChatChannels(new Uint8Array(4800), () => 0), events = [];
    const audio = { popMute: () => events.push('mute'), writeSongEndBits: (bits) => events.push(['song', bits]),
        startScene: (battle) => events.push(['music', battle]), sounds: () => ({ stopLoops: () => events.push('stop') }) };
    const client = { paused: () => false, popGamePause: () => events.push('resume'), resetGameClock: () => { clock.game = 0; events.push('clock'); },
        wallSeconds: () => 42, interpretStateOptions: () => events.push('options') };
    const context = { gameplay, local, activity, storage, currentStorage: storage, players, coreData, kernel, random, connections, templates, sp, chat, audio, client,
        popupState, nsInfo: new ClientNsInfoGlobals(), kencloud: new ClientKencloudGlobals(), gameTime: () => clock.game };
    const devices = { cancelInitialCursor: () => events.push('cursor'), refreshSp: () => events.push('sp'), selectCursor: () => events.push('selectCursor'),
        killGumps: () => events.push('kill'), cleanupGumps: () => events.push('cleanup'), replaceUber: () => events.push('uber') };
    activity.frames().fill(9); local.zoneWords().set([0xffffffff, 0xaabbccdd]); popupState.mark(7, Uint8Array.of(65));
    random.fortCoreSeed = 0xabcd1234; storage.spots[12] = 9;
    cleanupClientStateWorld(0, context, devices);
    assert.ok(activity.frames().every((value) => value === 0)); assert.deepEqual([...local.zoneWords()], [0, 0xaabb0000]);
    assert.equal(popupState.command, 0); assert.deepEqual([...popupState.argumentBytes()], [65]);
    assert.equal(random.fortCoreSeed, 0xabcd0000); assert.equal(storage.spots[12], 0); assert.equal(local.reconnectSaveEnd().value, 52);
    assert.equal(storage.borrowed, false); assert.equal(gameplay.borrowed(), false); assert.equal(gameplay.server().value, false);
    assert.ok(events.includes('cursor') && events.includes('kill') && events.includes('cleanup') && events.includes('uber') && events.includes('options'));
    assert.ok(events.some((entry) => Array.isArray(entry) && entry[0] === 'song' && entry[1] === 0n));
});

// 실제 Fort를 적재한 Session의 자식과 장기 소유자를 State 부모가 함께 반납한다.
test('Client State 부모: 적재된 실제 Session 정리', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals();
    const players = new ClientPlayerRecords(), coreData = new ClientCoreDataGlobals(), kernel = new Kernel(), random = new ClientRandomGlobals();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const clock = { game: 12 }; storage.processes.bindDevices(kernel, clock); players.bindCoreData(coreData);
    const connections = new ClientConnectionGlobals(local), templates = new CampaignTemplateStorage(), popupState = new QuickHelpPopupState();
    const sp = new ScrambledSpStore(random.game, () => 1); sp.bindTrackingOffset({ value: 0 }); sp.initialize();
    const chat = new RawChatChannels(new Uint8Array(4800), () => 0), events = [];
    const audio = { popMute: () => events.push('mute'), writeSongEndBits: () => {}, startScene: () => {}, sounds: () => ({ stopLoops: () => {} }) };
    const client = { paused: () => false, popGamePause: () => {}, resetGameClock: () => { clock.game = 0; }, wallSeconds: () => 42, interpretStateOptions: () => {} };
    const context = { gameplay, local, activity, storage, currentStorage: storage, players, coreData, kernel, random, connections, templates, sp, chat, audio, client,
        popupState, nsInfo: new ClientNsInfoGlobals(), kencloud: new ClientKencloudGlobals(), gameTime: () => clock.game };
    const { s } = scene({ gameplayGlobals: gameplay, surfaceStorage: storage, playerRecords: players, coreDataGlobals: coreData, processKernel: kernel });
    try {
        s.load(); gameplay.bindRuntimeOwner(s, {});
        s.cursor().setEffects({ placement: { invalidate: () => {} }, lifecycle: { selectCursor: () => {}, highlight: () => {} } });
        assert.ok(storage.borrowed); assert.ok(s.core().pool.freeCount < 65535);
        const devices = { cancelInitialCursor: () => {}, refreshSp: () => {}, selectCursor: () => {}, killGumps: () => events.push('kill'),
            cleanupGumps: () => events.push('cleanup'), replaceUber: () => events.push('uber'), retireRuntime: () => { events.push('retire'); s.dispose(); } };
        cleanupClientStateWorld(0, context, devices);
        assert.equal(gameplay.borrowed(), false); assert.equal(storage.borrowed, false);
        assert.deepEqual(events, ['kill', 'cleanup', 'uber', 'retire']);
        assert.equal(local.reconnectSaveEnd().value, 52); assert.equal(players.records().length, 9 * 180);
    } finally { s.dispose(); }
});

// 로그인과 미션 시작으로 만든 실제 AI까지 같은 State 부모에서 반납한다.
test('Client State 부모: 로그인과 AI 미션 시작 뒤 정리', () => {
    const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
    const gameData = GameData.build({ files, language: 'english' });
    gameData.configuration.assign('missionSpec="d/{local.1}.english"\nfortSpec="d/{local.1}.fort"\n[END]\n');
    const script = new MissionScript(gameData, 'GuardMyBack');
    const input = parseFort(script.readFortImage(script.fortName()), createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)));
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals();
    const players = new ClientPlayerRecords(), coreData = new ClientCoreDataGlobals(), kernel = new Kernel(), random = new ClientRandomGlobals();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const clock = { game: 12 }; storage.processes.bindDevices(kernel, clock); players.bindCoreData(coreData);
    const connections = new ClientConnectionGlobals(local), templates = new CampaignTemplateStorage(), popupState = new QuickHelpPopupState();
    const spGlobals = new ClientSpGlobals(random, () => 1700000000), sp = spGlobals.store(); sp.initialize();
    const chatBytes = new Uint8Array(4800), chat = new RawChatChannels(chatBytes, () => 0), events = [], difficultySelections = [];
    const audio = { popMute: () => {}, writeSongEndBits: () => {}, startScene: () => {}, sounds: () => ({ stopLoops: () => {} }) };
    const client = { paused: () => false, popGamePause: () => {}, resetGameClock: () => { clock.game = 0; }, wallSeconds: () => 42, interpretStateOptions: () => {} };
    const context = { gameplay, local, activity, storage, currentStorage: storage, players, coreData, kernel, random, connections, templates, sp, chat, audio, client,
        popupState, nsInfo: new ClientNsInfoGlobals(), kencloud: new ClientKencloudGlobals(), gameTime: () => clock.game };
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100.25, clock: () => 100250, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const ai = { allocationBytes: (bytes) => bytes.fill(0xa7) };
    gameData.setInt('difficulty', 1);
    bindCampaignAiClientServices({ configuration: () => gameData, languageNumber: () => 1, translate: (text) => text, encodeDisplayText: encodeOriginalText, decodeDisplayText: decodeWindows1252, chatChannels: () => chat }, ai);
    const difficulty = ai.difficulty; ai.difficulty = (owner, enemy) => { const value = difficulty(owner, enemy); difficultySelections.push([owner, enemy, value]); return value; };
    const { s } = scene({ missionName: script.fortName(), localLogin, ai, missionOutcome: { demo: () => 0 }, gameplayGlobals: gameplay, surfaceStorage: storage, playerRecords: players, coreDataGlobals: coreData, processKernel: kernel, randomGlobals: random, spGlobals }, input);
    try {
        assert.equal(s.productionContext().sp, spGlobals);
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true); gameplay.bindRuntimeOwner(s, {});
        const gate = createMissionFrameGateState(), state = createMissionStartState();
        const effects = { settingsBytes: (_owner, bytes) => bytes.fill(0xa7), gameSeconds: () => 123.5, refreshSp: () => {}, refreshCommandGump: () => {}, resetCamera: () => {}, randomGeysers: forbidden('예상하지 않은 간헐천') };
        new RawCampaignMissionStartBindings(s, script, gate, state, s.missionStartSettings(), s.missionAiSettings(), effects).start();
        assert.equal(gate.started, 1); assert.ok(s.participation().brain(2)); assert.equal(s.sp(1), 2200); // 쉬움이라 대본 1200에 1000을 더한다(2026-12-27 E3038).
        assert.ok(difficultySelections.some(([, enemy, value]) => enemy && value === 1)); assert.ok(chatBytes.some((value) => value !== 0));
        s.cursor().setEffects({ placement: { invalidate: () => {} }, lifecycle: { selectCursor: () => {}, highlight: () => {} } });
        const devices = { cancelInitialCursor: () => {}, refreshSp: () => {}, selectCursor: () => {}, killGumps: () => events.push('kill'), cleanupGumps: () => events.push('cleanup'),
            replaceUber: () => events.push('uber'), retireRuntime: () => { events.push('retire'); s.dispose(); } };
        cleanupClientStateWorld(0, context, devices);
        assert.equal(gameplay.borrowed(), false); assert.equal(storage.borrowed, false);
        assert.equal(new DataView(Uint32Array.of(sp.get(1)).buffer).getFloat32(0, true), 0);
        assert.deepEqual(events, ['kill', 'cleanup', 'uber', 'retire']);
    } finally { s.dispose(); script.dispose(); }
});

// 실제 장기 Client·표면의 선택된 물리만 정리하고 World 대여 관문을 지킨다.
test('Client State 저장소 정리: 장기 전역과 대여 관문', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const context = { gameplay, local, storage, currentStorage: null, gameTime: () => 11.25 }, E = StateWorldCleanupEffect;
    local.synchronizationConnection().value = 4; local.synchronizationReplyMode().value = 5; local.gameTicks().value = 6;
    resetClientClockSynchronization(local); assert.deepEqual([local.synchronizationConnection().value, local.synchronizationReplyMode().value, local.gameTicks().value], [0, 0, 0]);
    local.zoneWords().set([0xffffffff, 0xaabbccdd]); resetClientStateZone(local); assert.deepEqual([...local.zoneWords()], [0, 0xaabb0000]);
    storage.links.ownerColors.fill(99); const use = storage.acquirePrepared();
    try {
        resetClientStateWorldStorage(context, E.Clear43b540); assert.deepEqual(storage.links.ownerColors, [0, 1, 2, 3, 4, 5, 6, 7, 8]);
        assert.throws(() => resetClientStateWorldStorage(context, E.Clear4ab940), /대여 반납 필요/);
        assert.throws(() => resetClientSquidPool(context), /대여 반납 필요/);
    } finally { use.release(); }
    const wrong = new ClientGameplayGlobals(); assert.throws(() => resetClientStateWorldStorage({ ...context, gameplay: wrong }, E.Clear43b540), /owner 불일치/);
    storage.sidLists.factories.count = 4; gameplay.selection.multipleCount = 3; storage.totalMade.localCounts[0] = 5; storage.totalMade.localCounts[255] = 9;
    storage.hash.setCell(0, 2, 3, 7); local.playerNoMakeWarnings()[0] = 2; storage.spots[1] = 3; storage.islands[0] = 5;
    storage.chunks.at(0, 0).island = 3; storage.graph.records[1].surfaces = 9;
    // 각 효과는 원본 State의 해당 저장소만 대상으로 호출한다.
    for (const effect of [E.Clear472830, E.Clear4c2450, E.Clear4b2b50, E.Clear4328a0, E.Clear4ab940, E.Reset568b60, E.Reset54c8a0, E.ResetGraph, E.Reset422490]) resetClientStateWorldStorage(context, effect);
    assert.deepEqual([storage.sidLists.factories.count, gameplay.selection.multipleCount, storage.totalMade.localCounts[0], storage.totalMade.localCounts[255]], [0, 0, 0, 9]);
    assert.deepEqual([storage.hash.cell(0, 2, 3), local.playerNoMakeWarnings()[0], storage.spots[1], storage.islands[0], storage.chunks.at(0, 0).island, storage.graph.records[1].surfaces], [0, 0, 0, 0, 127, 0]);
    assert.deepEqual(storage.bridgeDecayScan, { first: 15000, last: 23001, cursor: 15000, next: 21.25 });
    assert.throws(() => resetClientStateWorldStorage(context, 0xffffffff), /미지원/);
    local.metaZoneRecords()[0] = 7; clearClientMetaZoneRecords(context);
    assert.equal(local.metaFirstReset().value, 0); assert.equal(local.metaZoneRecords()[0], 0);
    clearClientMetaZoneRecords(context); assert.equal(gameplay.borrowed(), false);
    const sid = storage.pool.allocate(); storage.pool.release(sid); storage.boardTargetState.invalid.x = 1; storage.boardTargetState.invalid.y = 2;
    resetClientSquidPool(context); assert.deepEqual(storage.boardTargetState.invalid, { x: -10000, y: -10000 });
    assert.ok(storage.pool.deletions(false).every(({ sid: number, type }) => number === 0 && type === 0));
});

// 메타 구역 마커가 있을 때만 실제 현재 Session과 Runtime 고정을 요구한다.
test('Client 메타 구역 정리: 현재 Session 마커 삭제와 Runtime 반납', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals();
    const { s } = scene({ gameplayGlobals: gameplay, deletion: { emit: () => {} } });
    try {
        // 빈 pin 대상 대신 실제 Session 자체를 소유자로 공개한다(CPP1530).
        s.load(); gameplay.bindRuntimeOwner(s, s); const storage = s.world().storage;
        const pin = gameplay.pinCurrentRuntime(s);
        try { assert.equal(pin.owner, s); } finally { pin.release(); }
        const context = { gameplay, local, storage, currentStorage: storage }, records = local.metaZoneRecords(), data = new DataView(records.buffer);
        clearClientMetaZoneRecords(context); const sid = s.world().create(94, 0); assert.ok(sid);
        data.setUint32(0, 1, true); data.setUint32(76, 0x10000, true);
        assert.throws(() => clearClientMetaZoneRecords(context), /SID의 현재 Pool 물리 범위/);
        assert.equal(data.getUint32(76, true), 0x10000); assert.equal(gameplay.runtimeCallActive(s), false);
        data.setUint32(76, sid, true); clearClientMetaZoneRecords(context);
        assert.equal(data.getUint32(76, true), 0); assert.ok(s.core().pool.slot(sid)[11] & 1);
        assert.equal(gameplay.runtimeCallActive(s), false);
    } finally { s.dispose(); }
});

// 같은 Runtime의 Player·AI·Kernel 증빙을 모두 확인한 뒤 외곽 소유자를 반납한다.
test('Client State Runtime 반납: 실제 Session 자식 증빙과 소유자', () => {
    const gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), coreData = new ClientCoreDataGlobals(), kernel = new Kernel();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    storage.processes.bindDevices(kernel, { game: 0 }); players.bindCoreData(coreData);
    const { s } = scene({ gameplayGlobals: gameplay, surfaceStorage: storage, playerRecords: players, coreDataGlobals: coreData, processKernel: kernel });
    try {
        // 실제 자식 증빙이 반납할 Session을 그대로 Runtime owner로 사용한다.
        s.load(); gameplay.bindRuntimeOwner(s, s);
        const retirement = new ClientStateRuntimeRetirement({ gameplay, storage, players, kernel, coreData, currentStorage: storage });
        assert.equal(s.playerRecords(), players.records()); assert.equal(s.connectionCallbackActive(), false);
        assert.throws(() => retirement.resetAi(0), /owner1\.\.8/);
        const pin = gameplay.pinCurrentRuntime(s);
        try { assert.equal(s.connectionCallbackActive(), true); assert.throws(() => retirement.clearKernel(), /콜백 실행 중/);
            assert.throws(() => cleanupClientStateWorld(0, { gameplay, storage }), /콜백 실행 중/); } finally { pin.release(); }
        gameplay.player.playerKnown = 0; coreData.active = 0; coreData.current = null;
        assert.throws(() => retirement.retire(() => {}), /Player 링크 증빙/);
        retirement.clearPlayerLinks();
        // 중립 Player를 제외한 여덟 AI를 각각 정리한다.
        for (let owner = 1; owner < 9; owner += 1) retirement.resetAi(owner);
        assert.throws(() => retirement.retire(() => {}), /Kernel Clear 증빙/);
        retirement.clearKernel(); assert.throws(() => retirement.clearKernel(), /중복 생성/);
        assert.throws(() => retirement.retire(() => {}), /대여를 반납하지 않음/);
        retirement.retire(() => s.dispose()); assert.equal(gameplay.borrowed(), false); assert.equal(storage.borrowed, false);
        const bytes = players.records(), view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        view.setUint32(180 + 0xb0, 9, true); assert.throws(() => retirement.resetAi(1), /brain의 실제 Runtime/);
        view.setUint32(180 + 0xb0, 0, true); retirement.resetAi(1); retirement.clearPlayerLinks(); retirement.clearKernel();
        assert.doesNotThrow(() => retirement.retire());
    } finally { s.dispose(); }
});

// Session이 없을 때도 빈 선택을 정리하고 실제 다중 선택 효과에서만 같은 Session을 요구한다.
test('Client 선택 정리: 빈 메뉴와 실제 Session의 같은 선택 전역', () => {
    const gameplay = new ClientGameplayGlobals(), assets = new CampaignSessionAssets(game, { read: forbidden('파일') });
    const metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const owner = gameplay.selection; owner.selected = 0xfedcba98; owner.mouseType = 0x89abcdef; owner.multipleCount = -7;
    clearClientUserSelection(gameplay, storage); assert.equal(owner.selected, 0); assert.equal(owner.multipleCount, 0); assert.equal(owner.mouseType, 0x89abcdef);
    owner.enabled = 0; owner.mode = 5; owner.selected = 42; owner.multipleCount = -3;
    clearClientUserSelection(gameplay, storage, forbidden('비활성 커서')); assert.deepEqual([owner.mode, owner.selected, owner.multipleCount], [5, 42, -3]);
    owner.enabled = 1; owner.mode = 4; owner.mouseType = 71;
    assert.throws(() => clearClientUserSelection(gameplay, storage, () => { throw new Error('커서 실패'); }), /커서 실패/);
    assert.deepEqual([owner.multipleCount, owner.selected, owner.mode, owner.mouseType], [0, 0, 0, 0]);
    const { s } = scene({ gameplayGlobals: gameplay, surfaceStorage: storage });
    try {
        s.load(); const core = s.core(), sid = s.world().create(94, 0), raw = core.pool.allocated(sid), cursors = [];
        assert.ok(sid, '정리할 실제 객체가 생성되어야 한다');
        raw[40] |= 4; owner.enabled = 1; owner.multiple[0] = sid; owner.multipleCount = 1; owner.selected = sid; owner.mode = 2; owner.mouseType = 71;
        assert.equal(raw[11] & 3, 0, `생성한 대상 상태 ${raw[11]}`);
        const other = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game });
        const otherRaw = other.pool.physical(sid); otherRaw[11] = 0;
        assert.throws(() => clearClientUserSelection(gameplay, other), /Session\/Pool 불일치/);
        assert.deepEqual([owner.multipleCount, owner.selected, owner.mode], [1, sid, 2]);
        clearClientUserSelection(gameplay, storage, (value) => cursors.push(value));
        assert.equal(raw[40] & 4, 0); assert.deepEqual([owner.multipleCount, owner.selected, owner.mode, owner.mouseType], [0, 0, 0, 0]);
        assert.deepEqual(cursors, [1]);
    } finally { s.dispose(); }
    owner.mouseType = 0x89abcdef; clearClientUserSelection(gameplay, storage); assert.equal(owner.mouseType, 0x89abcdef);
});

// 실제 건설 표시·진행 프로세스만 실행해 완공 시 HP와 상태를 확인한다.
test('CampaignSession TheWarBegins: 실제 건설 진행과 완료', () => {
    const events = [], { s } = scene({ construction: { refresh: () => events.push('refresh') }, sound: { play: () => 1, playOnceAt: () => 1 } });
    try {
        assert.throws(() => s.startConstruction(1, 0.6), /미설치/);
        s.load(); const core = s.core(), priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === 1);
        assert.ok(priest); const target = s.world().create(76, 0); core.owner.set(target, 1);
        const raw = core.pool.allocated(target); raw[40] |= 1; new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(26, 1, true);
        s.world().pop(target, priest.object.x, priest.object.y, 0); s.startConstruction(target, 0.6);
        const form = findAttachedProcess(core.pool, target, 30), visualForm = findAttachedProcess(core.pool, target, 17);
        const process = core.processes.fromForm(form), visual = core.processes.fromForm(visualForm);
        assert.ok(process && visual); assert.equal(process.fields.end, process.fields.start + Math.fround(0.6));
        const start = process.fields.start, end = process.fields.end;
        s.prepareFrame({ game: start, wall: 100, delta: 0, number: 1 }, true); process.runFrame();
        assert.equal(core.pool.slot(target)[40] & 1, 1);
        // 다른 미션 프로세스는 실행하지 않고 같은 실제 건설 진행만 종료 시각까지 진행한다.
        s.prepareFrame({ game: end + 0.001, wall: 101, delta: end - start, number: 2 }, true); process.runFrame();
        assert.equal(core.processes.fromForm(form), null); assert.equal(core.pool.slot(target)[40] & 1, 0);
        assert.equal(new DataView(core.pool.slot(target).buffer, core.pool.slot(target).byteOffset).getUint32(26, true), core.types[76].maxHitPoints);
        visual.runFrame(); assert.equal(core.processes.fromForm(visualForm), null); assert.ok(events.includes('refresh'));
    } finally { s.dispose(); }
});

// 실제 건설 운반 경로의 도착은 같은 대상의 진행·표시를 부착한다.
test('CampaignSession TheWarBegins: 건설 운반 도착과 실제 진행 부착', () => {
    const { s } = scene({ construction: { refresh: () => {} }, sound: { play: () => 1, playOnceAt: () => 1 } });
    try {
        assert.throws(() => s.startConstructionMovement({ parent: 1 }), /미설치/);
        s.load(); const core = s.core(), priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === 1);
        assert.ok(priest); const x = priest.object.x, y = priest.object.y, target = s.world().create(76, 0);
        core.owner.set(target, 1); const raw = core.pool.allocated(target); raw[40] |= 1;
        new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(26, 1, true); s.world().pop(target, x, y, 0);
        const builder = s.world().create(134, 2); core.owner.set(builder, 1); s.world().pop(builder, x, y, 0);
        const path = s.startConstructionMovement({ parent: builder, destination: { x, y }, replaceStart: 1, helper: 0, tailWord: 0, tailByte: 0, reserved: 0 });
        assert.ok(path); const pid = core.kernel.find(path);
        // 다른 미션 프로세스 없이 실제 경로가 도착해 자기 삭제될 때까지 진행한다.
        for (let frame = 0; frame < 2000 && core.kernel.get(pid); frame += 1) { core.processState.now = frame * 0.02; path.runFrame(); }
        assert.equal(core.kernel.get(pid), null); assert.ok(core.pool.slot(builder)[11] & 3);
        const form = findAttachedProcess(core.pool, target, 30), visual = findAttachedProcess(core.pool, target, 17);
        assert.ok(form && visual); const process = core.processes.fromForm(form), drawing = core.processes.fromForm(visual); assert.ok(process && drawing);
        const start = process.fields.start, end = process.fields.end; assert.equal(end, start + Math.fround(0.6));
        s.prepareFrame({ game: start, wall: 100, delta: 0, number: 1 }, true); process.runFrame();
        assert.equal(core.pool.slot(target)[40] & 1, 1);
        s.prepareFrame({ game: end + 0.001, wall: 101, delta: end - start, number: 2 }, true); process.runFrame();
        assert.equal(core.processes.fromForm(form), null); assert.equal(core.pool.slot(target)[40] & 1, 0);
        assert.equal(new DataView(core.pool.slot(target).buffer, core.pool.slot(target).byteOffset).getUint32(26, true), core.types[76].maxHitPoints);
        drawing.runFrame(); assert.equal(core.processes.fromForm(visual), null);
    } finally { s.dispose(); }
});

// 실제 운반체와 Dude의 공개 이동이 같은 Session의 경로와 Kernel에 부착되는지 확인한다.
test('CampaignSession TheWarBegins: 운반체와 Dude의 공개 이동 경계', () => {
    // 각 종류가 별도 Session의 실제 객체와 수명을 사용한다.
    for (const [kind, method, movement] of [[133, 'startCarrierMovement', 40], [70, 'startDudeMovement', 24]]) {
        const { s } = scene({ sound: { play: () => 1, playOnceAt: () => 1 } });
        try {
            assert.throws(() => s[method]({ parent: 1 }), /미설치/);
            s.load(); const core = s.core(), priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === 1);
            assert.ok(priest); const { x, y } = priest.object, parent = s.world().create(kind, 2);
            core.owner.set(parent, 1); s.world().pop(parent, x, y, 0);
            const path = s[method]({ parent, destination: { x: x + 4, y }, replaceStart: 1, helper: 0, tailWord: 0, tailByte: 0, reserved: 0 });
            assert.ok(path instanceof RawPathProcess); assert.equal(core.processes.fromForm(findAttachedProcess(core.pool, parent, movement)), path);
            assert.equal(core.kernel.get(core.kernel.find(path)), path);
            assert.throws(() => s[method]({ parent: priest.sid, destination: { x, y } }), /실제 부모/);
        } finally { s.dispose(); }
        assert.throws(() => s[method]({ parent: 1 }), /반납/);
    }
});

// 같은 월드의 Dude 최초 Pop과 도착 삭제가 공개된 부모의 인구 목록을 갱신한다.
test('CampaignSession TheWarBegins: Dude 부모와 통지의 실제 월드 수명', () => {
    const { s } = scene();
    try {
        assert.throws(() => s.dudeBehavior(), /미설치/); assert.throws(() => s.dudes(), /미설치/);
        s.load(); const core = s.core(), behavior = s.dudeBehavior(), notice = s.dudes(), population = behavior.population, before = population.count;
        assert.equal(behavior, s.dudeBehavior()); assert.equal(notice, s.dudes());
        assert.equal(behavior.pool, core.pool); assert.equal(notice.pool, core.pool);
        const dude = s.world().create(70, 0); core.owner.set(dude, 1); s.world().pop(dude, 100, 111, 0);
        assert.equal(behavior.handles(dude), true); assert.equal(population.count, before + 1);
        assert.equal(new DataView(core.pool.slot(dude).buffer, core.pool.slot(dude).byteOffset).getUint16(12, true), 0x5101);
        assert.equal(behavior.arrival(dude), 1001); assert.equal(core.pool.slot(dude)[11] & 3, 3); assert.equal(population.count, before);
    } finally { s.dispose(); }
    assert.throws(() => s.dudeBehavior(), /반납/); assert.throws(() => s.dudes(), /반납/);
});

// 실제 지도에서 Dude 통지의 경로 재사용·속도 시간표·도착 삭제를 확인한다.
test('CampaignSession TheWarBegins: Dude 통지의 경로와 속도 및 도착', () => {
    const { s } = scene();
    try {
        s.load(); const core = s.core(); let source = null;
        // 원본 지도에서 다섯 연속 칸의 표면·점유·해시를 차례로 확인한다.
        for (let y = 32; y < 220 && !source; y += 1) {
            // 아직 찾지 못한 줄에서 가능한 시작점을 확인한다.
            for (let x = 32; x < 215 && !source; x += 1) {
                let clear = true;
                // 시작점과 목적지 사이의 실제 칸을 확인한다.
                for (let dx = 0; dx < 5; dx += 1) if (!(core.spots[y * 256 + x + dx] & 6) || (core.spots[y * 256 + x + dx] & 8) || !core.hash.cell(0, x + dx, y)) clear = false;
                if (clear) source = [x, y];
            }
        }
        assert.ok(source); const dude = s.world().create(70, 0); core.owner.set(dude, 1); s.world().pop(dude, ...source, 0);
        const target = [source[0] + 3, source[1]], notice = s.dudes();
        assert.equal(notice.move(dude, target, false), true);
        const form = findAttachedProcess(core.pool, dude, 24), path = core.processes.fromForm(form);
        assert.ok(path instanceof RawPathProcess); const before = Uint8Array.from(path.runtime.bytes);
        assert.equal(notice.move(dude, target, true), true); assert.equal(core.processes.fromForm(form), path); assert.deepEqual(path.runtime.bytes, before);
        const slow = Array.from({ length: path.runtime.count }, (_, index) => ({ point: path.runtime.point(index), direction: path.runtime.direction(index), time: path.runtime.time(index) }));
        core.processes.kill(path, 0); assert.equal(notice.move(dude, target, true), true);
        const fastForm = findAttachedProcess(core.pool, dude, 24), fast = core.processes.fromForm(fastForm); assert.ok(fast instanceof RawPathProcess);
        assert.equal(fast.runtime.count, slow.length); let moving = 0;
        // 직진 구간의 시간은 최초 속도 1.5와 정수 복원 뒤 빠른 속도 2를 따른다.
        for (let index = 1; index < slow.length; index += 1) {
            const point = fast.runtime.point(index), previous = slow[index - 1].point;
            assert.deepEqual(point, slow[index].point); assert.equal(fast.runtime.direction(index), slow[index].direction);
            if ((point.x !== previous.x || point.y !== previous.y) && slow[index].direction === slow[index - 1].direction) {
                const distance = Math.hypot(point.x - previous.x, point.y - previous.y);
                assert.ok(Math.abs(slow[index].time - slow[index - 1].time - distance * 0.6666666865348816) < 1e-10);
                assert.ok(Math.abs(fast.runtime.time(index) - fast.runtime.time(index - 1) - distance * 0.5) < 1e-10); moving += 1;
            }
        }
        assert.ok(moving); const raw = core.pool.allocated(dude); new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint16(12, 0x5107, true);
        assert.ok(core.processes.addRegular(dude, 0x5107, 5, 0x50)); const began = core.processState.now; let steps = 0;
        // 현재 경로만 전진하며 도착 삭제 뒤 반환된 프로세스를 다시 사용하지 않는다.
        while (core.processes.fromForm(fastForm) && steps < 2000) {
            core.processState.now = began + (++steps) * 0.025; core.processes.fromForm(fastForm).runFrame();
        }
        assert.ok(steps > 0 && steps < 2000); assert.equal(core.processes.fromForm(fastForm), null); assert.equal(core.pool.slot(dude)[11] & 3, 3);
    } finally { s.dispose(); }
});

// 실제 Fort 사제의 선택 진단이 같은 Pool과 Client 로그를 사용한다.
test('CampaignSession TheWarBegins: Client 객체 진단의 실제 사제', () => {
    const gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay }), lines = [], diagnostics = new ClientTraceGlobals();
    try {
        s.load(); const priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === 1); assert.ok(priest);
        const client = { surfaceStorage: () => s.world().storage, gameplayGlobals: () => gameplay };
        traceClientObject(client, diagnostics, priest.sid, { info: (line) => lines.push(line) });
        assert.ok(lines.some((line) => line.includes('Base type='))); assert.ok(lines.some((line) => line.includes('Main(')));
        assert.equal(diagnostics.depth.value, 0); assert.equal(diagnostics.log.indent, 0);
    } finally { s.dispose(); }
});

// 실제 Session에 붙은 Regular 프로세스의 Form과 부모 TYPE를 Client 요약이 같은 풀에서 읽는다.
test('CampaignSession TheWarBegins: Client 프로세스 요약의 실제 Regular', () => {
    const { s } = scene();
    try {
        s.load();
        const core = s.core(), parent = core.factory.create(6, 2);
        assert.ok(core.processes.addRegular(parent, 6700, 0.25));
        const lines = [];
        writeClientProcessSummary(core.kernel, s.world().storage, (line) => lines.push(line));
        assert.ok(lines.some((line) => line.includes('pType=regularProcessType') && line.includes(`sid=${parent},`)));
    } finally { s.dispose(); }
});

// 실제 Session에 부착된 Regular의 PID·Form·부모와 같은 Client 난수 상태를 덤프 앞부분에서 읽는다.
test('CampaignSession TheWarBegins: 덤프 공통 수집의 실제 Regular', () => {
    const random = new ClientRandomGlobals(), { s } = scene({ randomGlobals: random });
    try {
        s.load();
        const core = s.core(), parent = core.factory.create(6, 2), process = core.processes.addRegular(parent, 6700, 0.25);
        assert.ok(process && process.pid && process.form);
        const before = [random.game.state, random.crt.state, core.kernel.size];
        const input = captureSessionDumpBase('patch1078', { number: 12, game: 1.5 }, random, core.kernel);
        assert.deepEqual([random.game.state, random.crt.state, core.kernel.size], before);
        const row = input.processes.find((entry) => entry.pid === process.pid);
        assert.deepEqual([row.form, row.parent, row.event, row.payloadBits], [process.form, parent, 6700, 0x3e800000]);
        assert.ok(formatSessionStateDump(input).includes(`process\t${process.pid}\t${process.form}\t${parent}\nregular\t${process.pid}\t6700\t0\t1048576000\t`));
    } finally { s.dispose(); }
});

// 앱이 공통 시작에서 만든 SP·난수·시계를 실제 Session에 빌리고 반납 뒤에도 원래 값과 소유자를 유지한다.
test('Netstorm Client 공통 수명: 실제 Session이 앱의 난수와 SP를 대여한다', () => {
    const app = new Netstorm(); assert.throws(() => app._campaignSharedServices(), /공통 수명/);
    app._initializeClientRuntime(false); const shared = app._campaignSharedServices(), sp = shared.spGlobals.store();
    assert.equal(sp.initialized, true); assert.equal(shared.spGlobals.randomGlobals(), shared.randomGlobals);
    sp.set(1, 0x42c80000); const before = [sp.offset, sp.get(1)];
    const { s } = scene(shared, parseFort(entry.bytes, createFortTypes(game.typeTable)));
    try {
        assert.equal(s.randomGlobals(), shared.randomGlobals); assert.equal(s.spStorage(), sp);
        assert.equal(s.productionContext().sp, shared.spGlobals); assert.deepEqual([sp.offset, sp.get(1)], before);
        assert.equal(shared.frameTime(), app._gameClock.time()); assert.equal(shared.paused(), false);
    } finally { s.dispose(); }
    assert.equal(app._campaignSharedServices().spGlobals.store(), sp); assert.deepEqual([sp.offset, sp.get(1)], before);
});

// 공통 Player·Core·Template·Subscriber와 효과음 이름표는 Session 교체를 지나 유지된다.
test('Netstorm Client 공통 수명: 실제 Session 교체와 Player·Template 소유자', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false); const shared = app._campaignSharedServices();
    const { playerRecords: players, coreDataGlobals: core, templateStorage: templates, subscriberGlobals: subscriber, gameplayGlobals: gameplay } = shared;
    assert.equal(players.initialized(), true); assert.equal(players.records().length, 1620); assert.equal(players.boundCoreData(), core); assert.equal(core.players, players.records());
    assert.equal(gameplay.subscribers(), subscriber); subscriber.mySubscriber().value = 77;
    const headers = templates.headers(), firstBase = players.base(), sounds = shared.soundNames, firstFree = sounds.firstFree;
    assert.equal(sounds.name(sounds.fallback), 'nonexistant.wav');
    const first = scene(shared, parseFort(entry.bytes, createFortTypes(game.typeTable))).s;
    try { assert.equal(first.playerRecords(), players.records()); assert.equal(core.players, players.records()); assert.notEqual(players.base(), firstBase); assert.ok(sounds.firstFree > firstFree); }
    finally { first.dispose(); }
    assert.equal(gameplay.borrowed(), false); assert.equal(templates.headers(), headers); assert.equal(subscriber.mySubscriber().value, 77);
    const second = scene(shared, parseFort(entry.bytes, createFortTypes(game.typeTable))).s;
    try { assert.equal(second.playerRecords(), players.records()); assert.equal(core.players, players.records()); assert.equal(templates.headers(), headers); assert.equal(subscriber.mySubscriber().value, 77); }
    finally { second.dispose(); }
    assert.equal(gameplay.borrowed(), false); assert.equal(app._campaignSharedServices().playerRecords, players); assert.equal(app._campaignSharedServices().soundNames, sounds);
});

// 연속 두 실제 Session이 같은 앱의 Template·월드 물리·Kernel을 빌리고 반납한다(CPP1530/1540).
test('Netstorm Client 월드 저장소: 실제 Session 적재와 반납', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    // 실제 앱처럼 설정을 먼저 설치해 월드 생성의 튜토리얼 가격 연결도 같은 Config에 기록한다.
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._initializeClientWorldStorage(game, { read: forbidden('파일') });
    assert.throws(() => app._initializeClientWorldStorage(game, { read: forbidden('파일') }), /중복/);
    const shared = app._campaignSharedServices(), storage = shared.surfaceStorage, kernel = shared.processKernel;
    assert.equal(app._gameData.readInt('global.crossbowCost', 0).value, storage.types[game.typeTable.find('windArcher')].cost);
    assert.equal(storage.source, game); assert.equal(storage.authority, shared.gameplayGlobals.authority());
    assert.equal(storage.processes.usesKernel(kernel), true); assert.equal(storage.borrowed, false);
    // 다음 Session도 최초 장기 Template과 같은 Pool/Hash/TYPE을 사용해야 한다.
    const template = shared.templateStorage, pool = storage.pool, hash = storage.hash, types = storage.types;
    try {
        // Fort의 원시 저장 입력은 매번 새로 읽고 같은 실제 Client 서비스만 다시 빌린다.
        for (let index = 0; index < 2; index += 1) {
            const current = app._campaignSharedServices();
            assert.equal(current.templateStorage, template);
            const { s } = scene(current, parseFort(entry.bytes, createFortTypes(game.typeTable)));
            try {
                assert.equal(s.world().storage, storage); assert.equal(s.core().kernel, kernel);
                assert.equal(s.core().pool, pool); assert.equal(storage.hash, hash); assert.equal(storage.types, types);
                s.load(); assert.equal(s.loaded, true); assert.equal(storage.borrowed, true); assert.ok(s.world().objects().length > 1000);
                assert.equal(storage.generation, index + 1);
            } finally { s.dispose(); }
            assert.equal(storage.borrowed, false); assert.equal(app._campaignSharedServices().surfaceStorage, storage);
            assert.equal(app._campaignSharedServices().processKernel, kernel);
            assert.equal(app._campaignSharedServices().templateStorage, template);
        }
    } finally { storage.dispose(); }
});

// 실제 Session 생성이 중간(옵션 단계)에서 실패해도 같은 앱의 Template·월드 물리·Kernel·Gameplay·Player 기록은 그대로 남고, 다음 Session이 같은 물리 owner를 다시 빌린다. (2026-12-22 WB/EL-CP1530-2: 부분 생성 실패 뒤 전체 조합 대조)
test('Netstorm Client 월드 저장소: Session 생성 실패 뒤에도 장기 Template·물리·Kernel·Gameplay가 보존되고 다음 Session이 다시 빌린다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._initializeClientWorldStorage(game, { read: forbidden('파일') });
    const shared = app._campaignSharedServices(), storage = shared.surfaceStorage, kernel = shared.processKernel, template = shared.templateStorage, gameplay = shared.gameplayGlobals, players = shared.playerRecords;
    const pool = storage.pool, hash = storage.hash, types = storage.types, headers = template.headers(), rows = players.records();
    try {
        assert.throws(() => scene({ ...shared, missionOptions: new Uint8Array(86) }, parseFort(entry.bytes, createFortTypes(game.typeTable))), /87BYTE/); // 옵션 단계의 생성 중 실패다.
        assert.equal(storage.borrowed, false); assert.equal(gameplay.borrowed(), false); assert.equal(kernel.size, 0);
        assert.equal(storage.generation, 1, '실패한 생성도 대여 세대 한 번을 쓰고 반납한다');
        const current = app._campaignSharedServices(); // 실패 뒤에도 같은 장기 owner다.
        assert.equal(current.surfaceStorage, storage); assert.equal(current.processKernel, kernel); assert.equal(current.templateStorage, template);
        assert.equal(current.gameplayGlobals, gameplay); assert.equal(current.playerRecords, players);
        assert.equal(storage.pool, pool); assert.equal(storage.hash, hash); assert.equal(storage.types, types); assert.equal(template.headers(), headers); assert.equal(players.records(), rows);
        const { s } = scene(current, parseFort(entry.bytes, createFortTypes(game.typeTable)));
        try {
            s.load(); assert.equal(s.loaded, true); assert.equal(storage.borrowed, true); assert.equal(storage.generation, 2); assert.equal(s.core().kernel, kernel); assert.equal(s.core().pool, pool);
            assert.throws(() => scene(current, parseFort(entry.bytes, createFortTypes(game.typeTable))), /중복|대여/); // 대여 중에는 잘못된 두 번째 Session을 거부한다.
            assert.equal(storage.generation, 2, '거부된 중복 생성은 세대를 올리지 않는다');
        } finally { s.dispose(); }
        assert.equal(storage.borrowed, false); assert.equal(gameplay.borrowed(), false);
    } finally { storage.dispose(); }
});

// 실제 앱이 선택한 Tutorial1 스크립트의 Fort를 같은 장기 저장소의 Session에 적재한다.
test('Netstorm Client 미션 자산: Tutorial1 스크립트와 실제 Session 적재', () => {
    const app = new Netstorm(); assert.throws(() => app._prepareCampaignMission('Tutorial1'), /자산 미설치/);
    app._initializeClientRuntime(false);
    app._gameData = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._initializeClientWorldStorage(game, app._gameData.files);
    const mission = app._prepareCampaignMission('Tutorial1');
    try {
        assert.equal(mission.script.loaded, true); assert.equal(mission.script.name, 'Tutorial1'); assert.equal(mission.script.fortName(), 'BridgeTheGap');
        const { s } = scene({ ...app._campaignSharedServices(), missionName: mission.script.fortName() }, mission.fort);
        try { s.load(); assert.equal(s.loaded, true); assert.equal(s.world().storage, app._surfaceStorage); assert.equal(s.core().kernel, app._clientKernel); }
        finally { s.dispose(); }
    } finally { mission.dispose(); }
    assert.throws(() => mission.script, /반납/); assert.throws(() => mission.fort, /반납/); mission.dispose();
    assert.throws(() => app._prepareCampaignMission('NoSuchMission_4773'), /미션 스크립트 없음/);
    const again = app._prepareCampaignMission('Tutorial1'); assert.equal(again.script.fortName(), 'BridgeTheGap'); again.dispose();
});

// 실제 앱 Client와 살아 있는 Session을 빌린 Tutorial Guide의 전역·AI·Config 해제를 확인한다.
test('Netstorm Client Guide: 실제 Session을 유지하며 Tutorial 전역을 반납한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._initializeClientWorldStorage(game, data.files);
    const shared = app._campaignSharedServices(), gameplay = shared.gameplayGlobals, storage = shared.surfaceStorage;
    const { s } = scene(shared, parseFort(entry.bytes, createFortTypes(game.typeTable)));
    const nativeMission = { get value() { return storage.links.mission; }, set value(value) { storage.links.mission = Boolean(value); } };
    const mission = { value: createGuideMissionScript(data, 'Tutorial1', nativeMission) }, runtime = { value: new CampaignGuideRuntime(mission.value, 0, 0, 1) };
    const owned = { mission, runtime, request: { value: null }, restrictions: new Uint32Array(256), missionNumber: { value: 7 }, worldMissionToken: { value: 1 }, nativeMission };
    const client = { gameplayGlobals: () => gameplay, playerRecords: () => shared.playerRecords, configuration: () => data };
    gameplay.denySalvage().value = 9; gameplay.denyAscend().value = -1; runtime.value.gate.tutorialNumber = 3; runtime.value.gate.stage = 5;
    try {
        releaseCampaignGuideMission(client, new ClientState(), owned);
        assert.equal(gameplay.denySalvage().value, 0); assert.equal(gameplay.denyAscend().value, 0);
        assert.equal(owned.missionNumber.value, 0); assert.equal(owned.runtime.value, null); assert.equal(owned.mission.value, null);
        assert.equal(storage.links.mission, false); assert.equal(gameplay.requireSession(), s); assert.equal(storage.borrowed, true);
    } finally { mission.value?.dispose(); s.dispose(); storage.dispose(); }
});

// World가 없는 앱도 실제 Player 기록을 검사하고 예약된 Fort 요청과 같은 Client 전역을 반납한다.
test('Netstorm Client Guide: World 없는 실제 Client 전역과 지연 요청 반납', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._initializeClientWorldStorage(game, data.files);
    const shared = app._campaignSharedServices(), gameplay = shared.gameplayGlobals, storage = shared.surfaceStorage;
    const nativeMission = { get value() { return storage.links.mission; }, set value(value) { storage.links.mission = Boolean(value); } };
    const mission = { value: createGuideMissionScript(data, 'Tutorial1', nativeMission) }, runtime = { value: new CampaignGuideRuntime(mission.value, 0, 0, 2) };
    const pending = new ClientState(); pending.post({ command: 'LoadMissionFort' });
    const owned = { mission, runtime, request: { value: { fort: 'BridgeTheGap' } }, restrictions: new Uint32Array(256), missionNumber: { value: 3 }, worldMissionToken: { value: 2 }, nativeMission };
    const client = { gameplayGlobals: () => gameplay, playerRecords: () => shared.playerRecords, configuration: () => data };
    gameplay.denySalvage().value = 4; gameplay.denyAscend().value = 5;
    try {
        releaseCampaignGuideMission(client, pending, owned);
        assert.equal(gameplay.denySalvage().value, 0); assert.equal(gameplay.denyAscend().value, 0);
        assert.equal(pending.pending(), false); assert.equal(owned.request.value, null); assert.equal(owned.runtime.value, null); assert.equal(storage.links.mission, false);
    } finally { mission.value?.dispose(); storage.dispose(); }
});

// 실제 앱 Client의 Guide가 Script 교체·상태 반납을 수행하고 Session은 같은 금지 표를 빌린다.
test('Netstorm Client Guide: 실제 미션 생성·교체와 공통 금지 표', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    assert.throws(() => app._initializeClientGuide(), /중복/);
    const guide = app._clientGuide, shared = app._campaignSharedServices();
    assert.equal(guide.current(), null); assert.equal(shared.missionRestrictions, guide.restrictions());
    guide.begin('Tutorial1', 1, 0); const first = guide.current();
    assert.equal(first.script.fortName(), 'BridgeTheGap'); assert.equal(first.runtime.guided, true); assert.equal(first.runtime.gate.demo, 1);
    assert.equal(app._surfaceStorage.links.mission, true); assert.equal(data.get('global.inMission'), '1');
    const { s } = scene(shared, parseFort(entry.bytes, createFortTypes(game.typeTable)));
    try {
        assert.equal(s.world().storage, app._surfaceStorage);
        shared.missionRestrictions[97] = 1; assert.equal(s.production().allowed(97), false);
        shared.gameplayGlobals.denySalvage().value = 7; shared.gameplayGlobals.denyAscend().value = 9;
        guide.begin('Tutorial2');
        assert.equal(shared.gameplayGlobals.denySalvage().value, 0); assert.equal(shared.gameplayGlobals.denyAscend().value, 0);
        assert.equal(s.production().allowed(97), true);
        assert.equal(guide.current().script.name, 'Tutorial2'); assert.equal(guide.current().runtime.gate.demo, 0); assert.equal(guide.current().runtime.saveToken, 2);
        assert.equal(shared.gameplayGlobals.requireSession(), s);
    } finally { guide.dispose(); s.dispose(); app._surfaceStorage.dispose(); }
    assert.equal(data.get('global.inMission'), '0'); assert.equal(app._surfaceStorage.links.mission, false);
    assert.throws(() => guide.current(), /반납/); guide.dispose();
});

// 실제 Guide Init이 만든 요청과 공통 옵션을 실제 Session 로그인까지 전달한다.
test('Netstorm Client Guide: Tutorial Init에서 Fort 요청과 실제 Session 로그인', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._root = { ownerDocument: { title: 'before' } }; app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    const guide = app._clientGuide; let s;
    try {
        guide.begin('Tutorial1'); guide.initializeTutorial();
        const current = guide.current(), request = guide.fortRequest(), shared = app._campaignSharedServices();
        assert.equal(current.runtime.gate.tutorialNumber, 1); assert.equal(current.runtime.state.flags & 1, 1);
        assert.equal(app._clientFort.current(), 'BridgeTheGap'); assert.equal(request.fort, 'BridgeTheGap');
        assert.equal(request.next[0], 7); assert.equal(request.next[32], 1); assert.equal(request.zone.length, 86);
        assert.equal(request.sequence, app._clientLocal.zonePending().value);
        assert.deepEqual(guide.pending().take(), { command: 'LoadMissionFort', argument: 'BridgeTheGap' });
        assert.equal(shared.missionFortRequest, request); assert.equal(shared.missionOptions, app._clientGameplay.battleOptionsOwner());
        const savedFort = parseFort(current.script.readFortImage(request.fort), createFortTypes(game.typeTable));
        const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
        ({ s } = scene({ ...shared, missionName: request.fort, localLogin, ai: { participation: { addChat: () => {}, clearChat: () => {} } } }, savedFort));
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.loaded, true); assert.equal(s.localConnectionReady(), true);
        assert.equal(request.consumed, true); assert.equal(request.zone.length, 0); assert.equal(s.world().storage, app._surfaceStorage);
    } finally { guide.dispose(); s?.dispose(); app._surfaceStorage.dispose(); }
});

// 실제 Guide 반복기가 창과 Native State 요청을 기다린 뒤 Tutorial Init을 실행한다.
test('Netstorm Client Guide: 원본 반복기의 창·State 대기와 Tutorial Init', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._root = { ownerDocument: { title: 'before' } }; app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    const guide = app._clientGuide; app._mainMenu = { dialog: {} };
    try {
        guide.begin('Tutorial1'); const state = guide.current().runtime.state, gate = guide.current().runtime.gate;
        guide.run(); assert.equal(state.sequence, 0); assert.equal(state.flags, 0); assert.equal(guide.fortRequest(), null);
        app._mainMenu.dialog = null; app._clientLocal.state().next[0] = 3;
        guide.run(); assert.equal(state.sequence, 0); assert.equal(guide.fortRequest(), null);
        app._clientLocal.state().next[0] = 0; app._campaignWorld = { connecting: true }; app._campaignWorldMissionToken = guide.current().runtime.saveToken;
        guide.run(); assert.equal(state.sequence, 0); assert.equal(state.flags, 0);
        app._campaignWorld = null; guide.run(); assert.equal(state.sequence, 0); assert.equal(state.flags & 1, 1);
        guide.run(); assert.equal(state.sequence, 1); assert.equal(state.flags & 1, 1); assert.equal(guide.fortRequest().fort, 'BridgeTheGap');
        assert.equal(guide.pending().pending(), true); assert.equal(gate.tutorialNumber, 1);
        guide.run(); assert.equal(state.sequence, 1); assert.equal(guide.pending().pending(), true);
        guide.close(); assert.equal(guide.pending().pending(), false); assert.equal(guide.fortRequest(), null);
    } finally { guide.dispose(); app._surfaceStorage.dispose(); }
});

// 실제 앱 프레임이 Guide를 호출하고 창 및 지연 요청 관문을 보존하는지 확인한다.
test('Netstorm Client Guide: 앱 프레임에서 Tutorial 단계와 지연 요청', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._root = { ownerDocument: { title: 'before' } }; app._canvas = {};
    app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    app._render = () => {}; app._startFrameLoop = () => {};
    const guide = app._clientGuide; app._mainMenu = { dialog: {} };
    try {
        guide.begin('Tutorial1'); const state = guide.current().runtime.state;
        app._onFrame(0); assert.equal(state.flags, 0); assert.equal(guide.fortRequest(), null);
        app._mainMenu.dialog = null;
        app._onFrame(16); assert.equal(state.flags & 1, 1); assert.equal(guide.fortRequest(), null);
        app._onFrame(32); assert.equal(state.sequence, 1); assert.equal(guide.fortRequest().fort, 'BridgeTheGap');
        app._onFrame(48); assert.equal(state.sequence, 1); assert.equal(guide.pending().pending(), true);
        guide.close(); app._onFrame(64); assert.equal(guide.pending().pending(), false);
    } finally { guide.dispose(); app._surfaceStorage.dispose(); }
});

// 앱이 현재 Guide Fort와 실제 공유 소유자로 GameWorld를 설치하고 Session 반납까지 관리한다.
test('Netstorm Client World: 실제 Guide Fort 설치와 로컬 로그인 수명', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    prepareAppStateSound(app);
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((item) => item.bundle === 'menu').map((item) => item.path));
    const data = GameData.build({ files, language: 'english' });
    app._gameData = data; app._root = { ownerDocument: { title: 'before' } }; app._resources = buildMenuResources(files);
    app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    const guide = app._clientGuide; let world;
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    app._layout = { logicalWidth: 1024, logicalHeight: 768, visible: false }; app._surface = new IndexedSurface(1024, 768); app._presenter = new IndexedPresenter(null);
    app._mainMenu = new MainMenuScreen({ resources: app._resources }); app._mainMenu.resize(1024, 768);
    app._initializeClientPalette(game); app._initializeClientPaletteCache(game); app._initializeClientGump(); app._initializeClientRendererView();
    const services = { localLogin, carrierRequest: forbidden('전송'),
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {}, resetCamera: () => {} },
        assets: { postPop: { playImpactSound: () => {} } },
        sound: { wallSeconds: () => 0, play: forbidden('소리'), playOnceAt: forbidden('위치 소리'), playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false },
        ai: { assertion: forbidden('AI 진단'), participation: { addChat: () => {}, clearChat: () => {} } } };
    try {
        assert.throws(() => app._installCampaignWorld(services, { x: 1024, y: 768 }), /Guide/);
        guide.begin('Tutorial1'); guide.initializeTutorial(); const request = guide.fortRequest();
        assert.throws(() => app._installCampaignWorld({ ...services, localLogin: null }, { x: 1024, y: 768 }), /로그인 장치/);
        assert.equal(app._campaignWorld, null); assert.equal(app._surfaceStorage.borrowed, false);
        world = app._installCampaignWorld(services, { x: 1024, y: 768 });
        assert.equal(app._campaignWorld, world); assert.equal(app._campaignWorldMissionToken, guide.current().runtime.saveToken);
        assert.equal(world.session().world().storage, app._surfaceStorage); assert.throws(() => app._installCampaignWorld(services, { x: 1024, y: 768 }), /단독 수명/);
        world.startLocalConnection(); assert.ok(app._mainMenu.dialog);
        const session = world.session(); session.pumpLocalConnection(); session.pollLocalConnectionState(); session.pumpLocalConnection();
        prepareAppStateCursor(app, session);
        assert.equal(world.completeLocalConnection(), true); assert.equal(session.localConnectionReady(), true); assert.equal(request.consumed, true);
        assert.equal(app._clientRenderer.cameraRedraw.value, 1); assert.equal(app._mainMenu.dialog, null);
        guide.dispose(); app._releaseCampaignWorld(); assert.equal(app._campaignWorld, null); assert.equal(app._campaignWorldMissionToken, 0); assert.equal(app._surfaceStorage.borrowed, false);
    } finally { app._closeMissionLoading(); guide.dispose(); app._releaseCampaignWorld(); app._surfaceStorage.dispose(); }
});

// 실제 앱 Client State7 부모와 State8 접속이 같은 Guide·World·연결표를 사용한다.
test('Netstorm Client World: 실제 앱 State7 부모와 State8 로컬 로그인', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    prepareAppStateSound(app);
    const source = new ClientTimeSource(); source.enableFixed({ frameMilliseconds: 100 });
    app._gameClock = new ClientFrameClock(source, app._clientLocal.gameTicks());
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter((item) => item.bundle === 'menu').map((item) => item.path));
    const data = GameData.build({ files, language: 'english' });
    const xlat = new XlatTable(fs.readFileSync(path.join(REPO_ROOT, 'webpj/translations/xlat.korean'), 'utf8'));
    app._gameData = data; app._root = { ownerDocument: { title: 'before' } }; app._resources = { ...buildMenuResources(files), translate: (text) => xlat.translate(text) }; app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    const guide = app._clientGuide; let world;
    const localLogin = { startingProgress: () => {}, progress: () => {}, closeProgress: () => {} };
    app._layout = { logicalWidth: 1024, logicalHeight: 768, visible: false }; app._surface = new IndexedSurface(1024, 768); app._presenter = new IndexedPresenter(null); app._syncClientCloudOptions(); app._initializeClientGump();
    // 교체될 가짜 HUD 대신 같은 실제 입력 트리로 들어오는 모드 통지를 관찰한다.
    const hudModes = [], input = app._clientGump.input(), route = input.route.bind(input);
    input.route = (...args) => { hudModes.push(args.slice(0, 2)); return route(...args); };
    app._initializeClientPalette(game); app._initializeClientPaletteCache(game);
    const sharedColors = app._campaignSharedServices();
    assert.equal(sharedColors.colorSortInput, app._clientColorSort); assert.equal(sharedColors.ownerColorTables, app._clientColorSort.ownerTables);
    assert.equal(sharedColors.screenPalette(), app._clientPaletteScreen.palette());
    const services = { localLogin, carrierRequest: forbidden('전송'),
        fortMission: { current: () => 0 }, production: { allocationBytes: (bytes) => bytes.fill(0xa5), effects: { configInt: () => 0 } },
        cameraCommit: (context) => { const pixels = context.camera.target().pixels; context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); },
        surfaceDisplay: { suppressed: () => false, invalidate: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 1 }, assets: { postPop: { playImpactSound: () => {} }, queueCommand: () => {} },
        sound: { wallSeconds: () => 0, play: forbidden('소리'), playOnceAt: forbidden('위치 소리'), playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false },
        ai: { assertion: forbidden('AI 진단'), participation: { addChat: () => {}, clearChat: () => {} } } };
    try {
        guide.begin('Tutorial1'); guide.initializeTutorial(); const request = guide.fortRequest();
        assert.deepEqual(guide.pending().take(), { command: 'LoadMissionFort', argument: 'BridgeTheGap' });
        app._runCampaignState7(services, { x: 1024, y: 768 }); world = app._campaignWorld;
        const session = world.session(), state = app._clientLocal.state(), fortNameHooks = session.bindFortCurrentName();
        assert.throws(() => fortNameHooks.snapshot(), /설치 외곽 수명/);
        assert.throws(() => fortNameHooks.notify(1), /설치 외곽 수명/);
        assert.ok(app._clientKencloud.globals().cache); assert.equal(new TextDecoder().decode(app._clientKencloud.paletteName().subarray(0, 8)), 'gifcloud');
        assert.equal(state.phase[0], 8); assert.equal(state.next[0], 9); assert.equal(request.consumed, true); assert.equal(world.connecting, true);
        assert.deepEqual([...app._clientGameplay.camera().target().limits], [3072, 2048]);
        // 공통 State 부모와 실제 HUD 생성의 갱신 통지가 기존 로그인 갱신보다 먼저 적용된다.
        assert.equal(app._clientKencloud.worldRedraw().value, 1); assert.equal(app._clientGameplay.mapRevision().value, 3);
        assert.equal(session.world().storage, app._surfaceStorage);
        app._canvas = {}; app._render = () => {}; app._startFrameLoop = () => {};
        const order = [], poll = session.pollLocalConnectionState.bind(session), pump = session.pumpLocalConnection.bind(session), runGuide = guide.run.bind(guide);
        session.pollLocalConnectionState = () => { order.push('state'); return poll(); };
        session.pumpLocalConnection = () => { order.push('packet'); return pump(); };
        guide.run = () => { order.push('guide'); return runGuide(); };
        // 실제 비동기 연결이 준비될 때까지 앱 프레임만 진행한다.
        for (let frame = 0; frame < 10 && !session.localConnectionReady(); frame += 1) {
            app._onFrame(frame * 16);
            assert.deepEqual(order.splice(0), ['state', 'packet', 'guide']);
        }
        assert.equal(session.localConnectionReady(), true); assert.equal(world.connecting, true);
        prepareAppStateCursor(app, session);
        // 같은 앱 전역의 표본을 실제 Session 전송 프레임에서 처리하고 다음 프레임의 시계에 반영한다.
        const sync = app._clientLocal.clockSynchronization(), samples = app._clientLocal.clockSamples();
        // Guide 미션은 월드에 들어서며 게임이 멈춘 채(PauseMissionWorldEntry) 첫 안내 창을 기다린다. 시계 보정이 게임 시각에 반영되는 모습을 보도록 그 한 단계를 풀고(관문의 자기 정지 표식 포함), 보정 전의 시계 차이를 기준으로 삼는다. (2026-11-23 WB04-E1282)
        const entryGate = guide.current().runtime.gate; assert.equal(app._gameClock.paused(), true); assert.equal(entryGate.scriptPaused, 1);
        app._gameClock.popGamePause(); entryGate.scriptPaused = 0; app._onFrame(950);
        const baseGap = app._gameClock.time().wall - app._gameClock.time().game;
        sync.replyMode = 0; sync.connection = 1; samples.next = 0;
        const sample = new DataView(samples.samples[0].buffer);
        sample.setFloat64(8, 0.125, true); sample.setFloat64(16, 0.125, true); sample.setFloat64(24, 0.375, true);
        app._onFrame(1000); assert.equal(sync.gameTicks, 125);
        app._onFrame(1100); assert.ok(Math.abs(app._gameClock.time().wall - app._gameClock.time().game - baseGap - 0.125) < 1e-9);
        resetClientClockSynchronization(app._clientLocal); app._onFrame(1200);
        assert.ok(Math.abs(app._gameClock.time().wall - app._gameClock.time().game - baseGap) < 1e-9);
        assert.equal(data.get('fort.mySubHandle'), '당신');
        const owner = app._clientGameplay.player.battleOwner, record = app._clientPlayers.records().subarray(owner * 180 + 12, owner * 180 + 52);
        assert.equal(displayTextCodec.decode(record.subarray(0, record.indexOf(0))), '당신');
        assert.equal(world.completeLocalConnection(), true); assert.equal(session.localConnectionReady(), true);
        assert.ok(hudModes.some(([event, mode]) => event === app._clientLocal.hudModeCommand().value && mode === 2));
        assert.ok(hudModes.some(([event, mode]) => event === app._clientLocal.hudModeCommand().value && mode === 3));
        assert.equal(session.productionContext().ownerColorTables, app._clientColorSort.ownerTables);
        assert.equal(session.cursor().display.settings().sharedOwnerMaps, app._clientColorSort.ownerTables.tokens);
        // 실제 Session의 현재 슬롯 State·읽기 전용 통지와 Battle 저장을 같은 앱 이름 장치가 사용한다.
        const headers = new DataView(app._clientTemplates.headers().buffer), slot = app._clientGameplay.player.templateOwner;
        headers.setUint32(slot * 20 + 8, 1, true);
        const stateBytes = fortNameHooks.state(slot);
        assert.equal(stateBytes.buffer, app._clientTemplates.state(slot).bytes.buffer);
        fortNameHooks.notify(slot); fortNameHooks.snapshot();
        assert.equal(fortSection(app._clientTemplates.template(slot), 'Money').length, 4);
        // 쓰기 가능한 manager에서는 이름 변경이 실제 저장을 먼저 호출하고 미션 통지에서 중단한다.
        headers.setUint32(slot * 20 + 8, 0, true);
        const money = app._clientTemplates.createSection(slot, 'Money'); app._clientTemplates.writeSection(money, Uint8Array.of(0xff));
        assert.throws(() => app._selectCampaignFort('BridgeTheGap'), /RawCampaignSession.cpp:1246/);
        assert.equal(fortSection(app._clientTemplates.template(slot), 'Money').length, 4);
        headers.setUint32(slot * 20 + 8, 1, true);
        assert.throws(() => app._selectCampaignFort('BridgeTheGap'), /RawCampaignSession.cpp:1246/);
        assert.equal(app._clientFort.current(), 'BridgeTheGap'); assert.equal(headers.getUint32(slot * 20 + 8, true), 0);
        headers.setUint32(slot * 20 + 8, 1, true);
        guide.dispose(); app._releaseCampaignWorld(); assert.equal(app._campaignWorld, null); assert.equal(app._campaignWorldMissionToken, 0); assert.equal(app._surfaceStorage.borrowed, false);
        assert.throws(() => fortNameHooks.snapshot(), /반납/);
    } finally { guide.dispose(); app._releaseCampaignWorld(); app._clientGump.dispose(); app._surfaceStorage.dispose(); }
});

// 누락된 미션 공장은 등록 설정을 반납하고 동일 Guide를 다시 사용할 수 있게 한다.
test('Netstorm Client Guide: 없는 미션과 다음 정상 생성', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    const guide = app._clientGuide;
    try {
        assert.throws(() => guide.begin('NoSuchMission_4773'), /미션 스크립트 없음/);
        assert.equal(guide.current(), null); assert.equal(app._surfaceStorage.links.mission, false); assert.equal(data.get('global.inMission'), '0');
        guide.begin('Tutorial1'); assert.equal(guide.current().script.name, 'Tutorial1');
    } finally { guide.dispose(); app._surfaceStorage.dispose(); }
});

// 실제 앱의 Client 이름 물리·설정·Guide·문서 제목을 단독 미션 경로로 연결한다.
test('Netstorm Client Fort 이름: 실제 Guide와 창 제목', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._root = { ownerDocument: { title: 'before' } }; app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    const guide = app._clientGuide, names = app._clientFort; guide.begin('Tutorial1');
    try {
        const title = guide.current().script.get('title'), before = names.catalogDirty().value;
        app._selectCampaignFort('BridgeTheGap');
        assert.equal(names.current(), 'BridgeTheGap'); assert.equal(names.catalogDirty().value, before + 1);
        assert.equal(app._root.ownerDocument.title, data.pathSpec('missionWindowName', title));
        assert.equal(guide.current().script.fortName(), 'BridgeTheGap');
    } finally { guide.dispose(); app._surfaceStorage.dispose(); }
});

// World가 없을 때 선택된 통지만 거부하고 그 전의 원본 이름·경로 쓰기는 유지한다.
test('Netstorm Client Fort 이름: World 없이 선택된 통지는 실패 접두를 보존한다', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._root = { ownerDocument: { title: 'before' } }; app._initializeClientWorldStorage(game, data.files); app._initializeClientGuide();
    const templates = app._clientTemplates, names = app._clientFort, slot = 1;
    app._clientGameplay.player.templateOwner = slot;
    templates.install(slot, { sections: Array.from({ length: SECTION_NAMES.length }, () => new Uint8Array()) }, 'd/Old.fort');
    const headers = new DataView(templates.headers().buffer); headers.setUint32(slot * 20 + 8, 1, true);
    names.currentBytes().set(Uint8Array.of(79, 108, 100, 0));
    try {
        assert.throws(() => app._selectCampaignFort('New'), /실제 Session 미설치/);
        assert.equal(names.current(), 'New'); assert.equal(templates.name(slot), data.pathSpec('fortSpec', 'New'));
        assert.equal(headers.getUint32(slot * 20 + 8, true), 0); assert.equal(app._root.ownerDocument.title, 'before');
    } finally { app._clientGuide.dispose(); templates.clearAll(); app._surfaceStorage.dispose(); }
});

// 실제 Client Template manager에 같은 경로를 쓰고 선택된 Notify·Snapshot만 전달한다.
test('Netstorm Client Fort 이름: 실제 Template manager 경로와 읽기 전용 선택', () => {
    const app = new Netstorm(); app._initializeClientRuntime(false);
    const data = GameData.build({ files: new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]), language: 'english' });
    app._gameData = data; app._initializeClientWorldStorage(game, data.files);
    const templates = app._clientTemplates, names = app._clientFort, gameplay = app._clientGameplay, calls = [];
    gameplay.player.templateOwner = 1; templates.install(1, { sections: Array.from({ length: SECTION_NAMES.length }, () => new Uint8Array()) }, 'd/Old.fort');
    new DataView(templates.headers().buffer).setUint32(20 + 8, 1, true); names.currentBytes().set(Uint8Array.of(79, 108, 100, 0));
    const device = new ClientFortCurrentName(names, templates, data, gameplay, app._surfaceStorage,
        { refreshTitle: () => calls.push('title'), snapshot: () => calls.push('snapshot'), notify: (slot) => calls.push(`notify:${slot}`), assertion: (line) => calls.push(`assert:${line}`) });
    try {
        device.set('New'); assert.equal(names.current(), 'New'); assert.equal(templates.name(1), data.pathSpec('fortSpec', 'New'));
        assert.deepEqual(calls, ['notify:1', 'snapshot', 'title']); assert.equal(names.catalogDirty().value, 2);
    } finally { templates.clearAll(); app._surfaceStorage.dispose(); }
});

// 실제 월드 전체를 관측하고 Session이 초기화한 SP와 현재 원문·장부를 바꾸지 않는다.
test('CampaignSession TheWarBegins: 덤프의 실제 풀·Player·SP·Graph', () => {
    const random = new ClientRandomGlobals(), { s } = scene({ randomGlobals: random });
    try {
        const core = s.core(), frame = { number: 42, game: 1.5 };
        assert.equal(s.spStorage().initialized, true);
        const seed = [random.game.state, random.crt.state];
        const blank = captureSessionStateDump('patch1078', frame, random, core.kernel, s);
        assert.equal(blank.world, true); assert.equal(blank.spInitialized, true); assert.deepEqual([random.game.state, random.crt.state], seed);
        assert.equal(blank.graph.length, 255); assert.equal(blank.graph[254].surfaces, 0x7dfd);
        s.load(); s.setSp(1, 100);
        const before = core.pool.bytes(), previous = [random.game.state, random.crt.state, core.kernel.size];
        const captured = captureSessionStateDump('patch1078', frame, random, core.kernel, s);
        const text = formatSessionStateDump(captured);
        assert.deepEqual(core.pool.bytes(), before); assert.deepEqual([random.game.state, random.crt.state, core.kernel.size], previous);
        assert.equal(captured.spInitialized, true); assert.equal(captured.players.length, 1620);
        assert.equal(captured.graph.length, 255); assert.ok(text.includes(`\nsp\t1\t${captured.spOffset}\t`));
        assert.equal(text.split('\n').filter((line) => line.startsWith('graph\t')).length, 255);
        assert.ok(text.includes(`\t${sessionDumpHash(before).toString(16)}\nslot\t0\t`));
        assert.equal(captured.poolCapacity, core.pool.capacity); assert.equal(captured.totalLocal.length, 256);
        assert.throws(() => captureSessionStateDump('patch1078', frame, new ClientRandomGlobals(), core.kernel, s), /같은 Kernel·난수/);
        assert.throws(() => captureSessionStateDump('patch1078', frame, random, new Kernel(), s), /같은 Kernel·난수/);
        core.pool.allocated(core.factory.create(6, 2))[34] = 7;
        assert.deepEqual(captured.poolBytes, before);
    } finally { s.dispose(); }
});

// 실제 120BYTE 섬과 저장 객체를 적재한 다음에만 loaded를 공개한다.
test('CampaignSession TheWarBegins: 실제 저장 객체·Graph와 커서까지 Load', () => {
    const { s, trace, queue } = scene();
    try {
        assert.equal(s.loaded, false); s.load(); assert.equal(s.loaded, true);
        const objects = s.world().objects(), priest = objects.find(({ object }) => object.type === 158 && object.owner === 1);
        assert.ok(priest && priest.sid >= 15000); assert.ok(objects.length > 1000); assert.ok(queue.size > 0);
        assert.deepEqual(trace.slice(0, 2), ['config', 'title']); assert.equal(trace.at(-1), 'camera'); assert.ok(trace.includes('production'));
        assert.throws(() => s.load(), /반복|중복/); assert.equal(s.loaded, true);
    } finally { s.dispose(); }
    assert.throws(() => s.load(), /반납/);
});

// 실제 선택 표시와 로컬 전송·경로·Kernel을 같은 Session에서 사제·골렘·벌룬에 연결한다.
test('CampaignSession TheWarBegins: 선택 해제와 세 운반 유닛의 실제 이동', () => {
    // 각 유닛은 독립 Session과 현재 선택 상태를 사용한다.
    for (const [kind, movement, startPoint, destination] of [[158, 54, null, { x: 90, y: 108 }], [133, 40, [94, 108], { x: 90, y: 108 }], [111, 42, [98, 122], { x: 102, y: 122 }]]) {
        const ui = new ClientUserSelectionGlobals(), state = ui.selectionState(), highlight = new RawUserHighlight(ui.highlightState(), {}), received = [], dumps = [];
        let demo = 0, selection;
        const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
            observePacket: (_sender, _boss, _local, packet) => { if (packet[1] === 0x40) received.push(packet.slice()); } };
        const steps = [];
        const { s } = scene({ localLogin, deletion: { selected: () => state.selected }, missionOutcome: { demo: () => demo }, sound: { playOnceAt: () => {} }, motion: { path: { stepSound: (...args) => steps.push(args) } }, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
        try {
            assert.throws(() => s.makeUserSelection(state), /설치 전/);
            s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
            assert.equal(s.localConnectionReady(), true); const core = s.core();
            const parent = startPoint ? s.world().create(kind, 2) : s.world().objects().find(({ object }) => object.type === kind && object.owner === 1).sid;
            if (startPoint) { s.world().pop(parent, ...startPoint, 0); core.owner.set(parent, 1); }
            selection = s.makeUserSelection(state, { paused: () => 0, enabled: () => 1, dump: (sid) => dumps.push(sid), highlight: (mode) => highlight.highlight(mode), assertion: forbidden('선택 진단'), previewAssertion: forbidden('미리보기 진단') });
            assert.equal(selection.select(parent, 0, 0), parent); assert.equal(state.selected, parent); assert.equal(core.pool.slot(parent)[40] & 4, 4); assert.deepEqual(dumps, [parent]);
            demo = 1; assert.equal(selection.select(0, 0, 1), 0); assert.equal(state.selected, parent); demo = 0;
            assert.equal(findAttachedProcess(core.pool, parent, movement), 0); const money = s.sp(1);
            s.requestCarrierMove(parent, destination); assert.equal(state.selected, 0); assert.equal(core.pool.slot(parent)[40] & 4, 0); assert.equal(received.length, 0);
            s.pumpLocalConnection(); assert.equal(received.length, 1); const packet = new DataView(received[0].buffer, received[0].byteOffset, received[0].byteLength);
            assert.deepEqual([...received[0].subarray(0, 4)], [1, 0x40, 18, 0]); assert.equal(packet.getUint16(4, true), parent); assert.deepEqual([packet.getFloat32(6, true), packet.getFloat32(10, true)], [destination.x, destination.y]);
            const form = findAttachedProcess(core.pool, parent, movement), path = core.processes.fromForm(form); assert.ok(path instanceof RawPathProcess);
            const bytes = new DataView(path.runtime.bytes.buffer, path.runtime.bytes.byteOffset, path.runtime.bytes.byteLength);
            s.requestCarrierMove(parent, { x: bytes.getFloat32(0x186dc, true), y: bytes.getFloat32(0x186e0, true) }); s.pumpLocalConnection(); assert.equal(received.length, 1);
            const begin = core.processState.now, end = path.runtime.time(path.runtime.count - 1);
            // 목적지와 결과를 직접 쓰지 않고 실제 프레임으로 자연 종료를 기다린다.
            for (let frame = 0; frame < 3000 && core.processState.now < end + 0.25; frame += 1) {
                const now = begin + frame * 0.025; s.pumpLocalConnection(); s.runFrame({ game: now, wall: 100 + now - begin, delta: frame ? 0.025 : 0, number: frame }, false);
                if (!core.processes.fromForm(form)) break;
            }
            assert.equal(core.processes.fromForm(form), null); const arrived = s.world().objects().find(({ sid }) => sid === parent);
            assert.deepEqual([arrived.object.x, arrived.object.y], [destination.x, destination.y]); assert.equal(s.sp(1), money);
            assert.deepEqual([core.destroy.preDepth, core.destroy.postDepth, core.bookkeeping.depth], [0, 0, 0]);
        } finally { s.dispose(); }
        assert.throws(() => selection.select(0, 0, 1), /반납/);
    }
});

// 실제 Client의 Player/Core/Subscriber 소유자를 공유한 로그인은 현재 Core 포인터를 같은 Player 행으로 갱신한다.
test('CampaignSession TheWarBegins: 공유 Client Core의 실제 로그인 재선택', () => {
    const subscriber = new ClientSubscriberGlobals(), gameplay = new ClientGameplayGlobals(subscriber);
    const players = new ClientPlayerRecords(), coreData = new ClientCoreDataGlobals(); players.bindCoreData(coreData);
    subscriber.mySubscriber().value = subscriber.loginSubscriber().value;
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ localLogin, playerRecords: players, coreDataGlobals: coreData, subscriberGlobals: subscriber, gameplayGlobals: gameplay,
        ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        coreData.current = null;
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true); assert.equal(subscriber.mySubscriber().value, 1);
        const rows = players.records();
        assert.equal(coreData.players, rows); assert.equal(coreData.current.buffer, rows.buffer);
        assert.equal(coreData.current.byteOffset - rows.byteOffset, 180 + 0x6c); assert.equal(coreData.active, 0);
    } finally { s.dispose(); }
});

// Init의 실제 Zone 이미지와 subscriber를 세션이 소비하고 다시 생성하지 않는지 확인한다.
test('CampaignSession TheWarBegins: Init 요청의 Zone으로 실제 로그인', () => {
    const request = createMissionFortLoadRequest(), sequence = { value: 0 };
    writeMissionFortRequest('thewarbegins', { next: request.next, sequence, localAddress: Uint8Array.of(122, 108, 111, 99, 97, 108, 44, 42, 0), port: 6799 }, {
        selectFort: (name) => { request.fort = name; }, duplicate: (packet) => captureMissionFortZone(request, packet),
    });
    request.sequence = sequence.value; new DataView(request.zone.buffer, request.zone.byteOffset).setUint32(16, 7, true);
    const players = new ClientPlayerRecords(), gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), cloud = new ClientKencloudGlobals(), html = new ClientHtmlWindowGlobals();
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ localLogin, localStateGlobals: local, playerRecords: players, gameplayGlobals: gameplay, missionFortRequest: request, missionSubscriber: 7,
        ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        assert.equal(request.consumed, false); assert.equal(request.zone.length, 86);
        local.state().next.set(request.next); local.zonePending().value = request.sequence; html.text.background[0] = 88;
        prepareCampaignMissionStarting({ edition: () => 'patch1078', localStateGlobals: () => local, gameplayGlobals: () => gameplay, kencloudGlobals: () => cloud, htmlWindowGlobals: () => html }, request);
        assert.equal(request.starting.zonePending, 1); assert.equal(local.state().current[0], 7); assert.equal(html.text.background[0], 0);
        local.state().current[2] = 0x12345678;
        s.startLocalConnection(); assert.equal(local.state().current[2], 0x12345678); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true); assert.equal(gameplay.world.mySubscriber, 7);
        assert.equal(new DataView(players.records().buffer, players.records().byteOffset).getUint32(180 + 0x2c, true), 7);
        assert.equal(request.consumed, true); assert.equal(request.zone.length, 0); assert.equal(request.next[0], 7); assert.equal(request.sequence, 1);
    } finally { s.dispose(); }
});

// 실제 Client State7 부모가 같은 장기 물리에서 새 GameWorld를 설치하고 State8 연결을 진행한다.
test('CampaignGameWorld TheWarBegins: 실제 State7 부모와 지연 내부 로그인', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), cloud = new ClientKencloudGlobals(), html = new ClientHtmlWindowGlobals(), players = new ClientPlayerRecords(), queue = new InputQueue(), events = [];
    const activity = new ClientConnectionActivityGlobals(), connections = new ClientConnectionGlobals(local);
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    gameplay.camera().initializeNativeRenderer(1024, 768, 256, { value: 0 }, { value: 0 });
    const time = { game: 0, wall: 100, number: 17 }, client = { edition: () => 'patch1078', surfaceStorage: () => storage, localStateGlobals: () => local, gameplayGlobals: () => gameplay, kencloudGlobals: () => cloud, htmlWindowGlobals: () => html, time: () => time, wallSeconds: () => 100,
        connectionActivityGlobals: () => activity, connectionGlobals: () => connections, playerRecords: () => players,
        menu: () => ({ showLoginProgress: (kind) => events.push(kind), showLoginWaiting: () => 1 }), translate: (text) => text, encodeDisplayText: encodeOriginalText, decodeDisplayText: decodeWindows1252 };
    const request = createMissionFortLoadRequest(), state = local.state();
    writeMissionFortRequest('thewarbegins', { next: state.next, sequence: local.zonePending(), localAddress: Uint8Array.of(122, 108, 111, 99, 97, 108, 44, 42, 0), port: 6799 }, {
        selectFort: (name) => { request.fort = name; }, duplicate: (packet) => captureMissionFortZone(request, packet),
    });
    request.next.set(state.next); request.sequence = local.zonePending().value; new DataView(request.zone.buffer, request.zone.byteOffset).setUint32(16, 7, true);
    state.next[2] = 0x12345678; state.phase[0] = 4; const previous = state.phase.slice();
    const localLogin = { frameLoginTimer: true, configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
        initializeRenderer: () => events.push('renderer'), uiMode: (mode) => events.push(`mode${mode}`), startingProgress: () => events.push('progress'), battlePalette: () => events.push('palette') };
    bindCampaignLoginProgressServices(client, { menus: () => ({ closeMissionLoading: () => events.push('close'), closeHtmlSerial: (serial) => { events.push('closeTimer'); serial.value = 0; } }) }, localLogin);
    const services = { gameplayGlobals: gameplay, localStateGlobals: local, surfaceStorage: storage, playerRecords: players, connectionActivityGlobals: activity, connectionRegistry: connections,
        connectionFrameNumber: () => time.number, missionFortRequest: request, missionSubscriber: 7, localLogin,
        unixSeconds: () => 1700000000, soundNames: new SoundList(), carrierRequest: forbidden('전송'), install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 0 }, assets: { postPop: { playImpactSound: () => {} }, queueCommand: (...args) => queue.pushCommand(...args) },
        sound: { wallSeconds: () => 100, play: () => 1, playOnceAt: () => {}, playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false },
        ai: { assertion: forbidden('AI 진단'), participation: { addChat: () => {}, clearChat: () => {} } }, surfaceDisplay: { suppressed: () => false, invalidate: () => {} },
        cameraCommit: (context) => { const pixels = context.camera.target().pixels; context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); } };
    let world;
    try {
        runCampaignMissionStarting(client, () => {
            assert.equal(state.current[0], 7); assert.deepEqual(state.phase, previous); captureCampaignMissionStarting(client, request); state.current[2] = 0xfaceb00c;
            world = new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', services, { x: 1024, y: 768 }); world.prepareLocalConnectionForState();
            assert.equal(world.connecting, true); assert.equal(state.immediate[0], 8); assert.deepEqual(state.phase, previous);
        }, (address, port) => { assert.equal(state.phase[0], 7); assert.equal(state.current[0], 8); assert.equal(state.current[2], 0x12345678); world.session().connectLocalConnectionForState(address, port); });
        assert.equal(state.phase[0], 8); assert.equal(state.next[0], 9); assert.equal(request.consumed, true); assert.equal(world.session().loaded, false);
        world.session().pollLocalConnectionState(); world.session().pumpLocalConnection(); assert.equal(world.completeLocalConnection(), true); assert.equal(world.session().localConnectionReady(), true);
        assert.ok(events.includes('progress') && events.includes('palette') && events.includes('mode2'));
        assert.ok(events.includes('MissionTransferring') && events.includes('close')); assert.ok(local.loginEnd().value > 0); assert.equal(events.includes('closeTimer'), false);
        pollClientConnectionHealth(client, () => world); assert.equal(local.loginEnd().value, 0); assert.ok(events.includes('closeTimer')); assert.equal(activity.heartbeatEnd().value, 103);
    } finally { world?.dispose(); }
    assert.equal(gameplay.borrowed(), false); assert.equal(storage.borrowed, false);
});

// 내부 전송 수신의 실제 등록 세대가 Session 정리 관문을 유지하고 예외에도 대여를 복구한다.
test('CampaignSession 내부 전송: 수신 중 Session 정리 금지와 정상·예외 복귀', () => {
    // 정상 로그인과 관찰기 예외를 각각 독립된 실제 Session에서 확인한다.
    for (const fail of [false, true]) {
        const gameplay = new ClientGameplayGlobals(), observed = []; let session;
        const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234,
            log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
            observePacket: () => {
                observed.push(session.connectionCallbackActive());
                assert.throws(() => cleanupClientStateWorld(0, { gameplay, storage: session.world().storage }), /콜백 실행 중/);
                if (fail) throw new Error('관찰기 중단');
            } };
        ({ s: session } = scene({ localLogin, gameplayGlobals: gameplay, ai: { participation: { addChat: () => {}, clearChat: () => {} } } }));
        try {
            session.startLocalConnection(); assert.equal(session.connectionCallbackActive(), false);
            session.pumpLocalConnection(); session.pollLocalConnectionState();
            if (fail) assert.throws(() => session.pumpLocalConnection(), /관찰기 중단/);
            else { session.pumpLocalConnection(); assert.equal(session.localConnectionReady(), true); }
            assert.ok(observed.length > 0); assert.ok(observed.every(Boolean)); assert.equal(session.connectionCallbackActive(), false);
        } finally { session.dispose(); }
        assert.equal(gameplay.borrowed(), false);
    }
});

// 실제 외곽 Session은 내부 로그인에서 같은 월드와 수신기를 설치하고 Player·Ready까지 왕복한다.
test('CampaignSession TheWarBegins: 로컬 로그인과 실제 게임 수신 등록 왕복', () => {
    const events = [], logs = [], gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords();
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: (text) => logs.push(text), refresh: () => events.push(['refresh']), playerUiBusy: () => false, playerNotice: (...args) => events.push(['notice', ...args]) };
    const { s } = scene({ localLogin, playerRecords: players, gameplayGlobals: gameplay, ai: { participation: { addChat: (...args) => events.push(['chat', ...args]), clearChat: (...args) => events.push(['clearChat', ...args]) } } });
    try {
        assert.equal(s.localConnectionReady(), false); assert.equal(s.pollLocalConnectionState(), false);
        assert.equal(s.localConnectionPhase(), 0); assert.deepEqual(s.localConnectionPackets(), []); assert.equal(players.records()[180 + 0x50] & 0x43, 0);
        s.startLocalConnection(); assert.equal(s.localConnectionPhase(), 8); assert.equal(s.loaded, false);
        s.pumpLocalConnection(); assert.equal(s.pollLocalConnectionState(), true); assert.equal(s.localConnectionPhase(), 10);
        s.pumpLocalConnection();
        assert.equal(s.loaded, true); assert.equal(s.localConnectionPhase(), 14); assert.equal(s.localConnectionReady(), true);
        assert.equal(s.localOwner(), 1); assert.equal(s.playerKnown(), 1); assert.equal(gameplay.world.mySubscriber, 1);
        assert.deepEqual(s.localConnectionPackets(), [0x27, 0x29, 0x67, 0x2b, 0x2b, 0x2b, 0x28, 0x81, 0x84, 0x2a, 0x32, 0x6e]);
        assert.equal(events.filter(([kind]) => kind === 'clearChat').length, 6);
        assert.equal(events.filter(([kind]) => kind === 'notice').length, 6);
        assert.ok(events.some(([kind]) => kind === 'refresh'));
        assert.ok(events.some((event) => event[0] === 'chat' && event[1] === 1 && event[2] === 'You' && event[3] === 0x20));
        assert.equal(new DataView(players.records().buffer, players.records().byteOffset).getUint32(180 + 0x2c, true), 1);
        assert.equal(players.records()[180 + 0x50] & 0x43, 0x43);
        assert.deepEqual(logs.filter((line) => line.startsWith('로컬 미션 상태 ')), ['로컬 미션 상태 8\n', '로컬 미션 상태 9\n', '로컬 미션 상태 10\n', '로컬 미션 상태 13\n', '로컬 미션 상태 14\n']);
        // 실제 67h 수신 뒤 원본 기본값과 파생 에너지 설정을 같은 소유자에서 읽는다.
        assert.deepEqual(Array.from({ length: 22 }, (_, index) => s.battleOption(index)), [0, 2, 2, 0, 3, 0, 2, 1, 1, 0, 0, 1, 0, 1, 1, 2, 2, 1, 2, 2, 0, 0]);
        assert.equal(gameplay.energy.radiusSquared, 900); assert.equal(s.core().types[122].cost, 3000);
        const packets = s.localConnectionPackets();
        s.pumpLocalConnection(); assert.equal(s.localConnectionReady(), true); assert.deepEqual(s.localConnectionPackets(), packets);
        const core = s.core(), priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === 1);
        assert.ok(priest); assert.deepEqual([core.destroy.preDepth, core.destroy.postDepth, core.bookkeeping.depth], [0, 0, 0]);
        const destination = { x: 90, y: 108 }, money = s.sp(1); assert.equal(findAttachedProcess(core.pool, priest.sid, 54), 0);
        s.requestCarrierMove(priest.sid, destination); assert.equal(findAttachedProcess(core.pool, priest.sid, 54), 0);
        s.pumpLocalConnection(); assert.equal(s.localConnectionPackets().at(-1), 0x40);
        const form = findAttachedProcess(core.pool, priest.sid, 54), path = core.processes.fromForm(form);
        assert.ok(path instanceof RawPathProcess); const start = core.processState.now, end = path.runtime.time(path.runtime.count - 1);
        // 같은 로그인과 실제 Kernel을 유지하며 원본처럼 사제 경로의 자연 종료까지 시각만 전진시킨다.
        for (let frame = 0; frame < 1000 && core.processState.now < end + 0.25; frame += 1) {
            const now = start + frame * 0.025; s.pumpLocalConnection();
            s.runFrame({ game: now, wall: 100.25 + now - start, delta: frame ? 0.025 : 0, number: frame }, false);
            if (!core.processes.fromForm(form)) break;
        }
        assert.equal(core.processes.fromForm(form), null);
        const arrived = s.world().objects().find(({ sid }) => sid === priest.sid);
        assert.deepEqual([arrived.object.x, arrived.object.y], [90, 108]); assert.equal(s.sp(1), money);
        assert.deepEqual([core.destroy.preDepth, core.destroy.postDepth, core.bookkeeping.depth], [0, 0, 0]);
        assert.throws(() => s.startLocalConnection(), /새 수명/);
    } finally { s.dispose(); }
    assert.throws(() => s.pumpLocalConnection(), /반납/);
});

// Client 프레임 타이머는 전송 Pump와 분리되며 같은 실제 로그인 기한을 완료한다.
test('CampaignSession TheWarBegins: 로그인 타이머의 프레임 분리', () => {
    const local = new ClientLocalStateGlobals(), events = [];
    const localLogin = { frameLoginTimer: true, configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234,
        log: () => {}, refresh: () => events.push('refresh'), playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ localLogin, localStateGlobals: local, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        s.runConnectionLoginTimer(); s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true); assert.ok(local.loginEnd().value > 0);
        const pending = local.loginEnd().value, before = events.length; s.pumpLocalConnection();
        assert.equal(local.loginEnd().value, pending); assert.equal(events.length, before);
        s.runConnectionLoginTimer(); assert.equal(local.loginEnd().value, 0); assert.ok(events.length > before);
        const completed = events.length; s.runConnectionLoginTimer(); assert.equal(events.length, completed);
    } finally { s.dispose(); }
    assert.throws(() => s.runConnectionLoginTimer(), /반납/);
});

// 같은 장기 Client 연결 감시가 활동 방송 뒤 같은 Session 타이머를 실행한다.
test('CampaignSession TheWarBegins: Client 연결 감시와 프레임 타이머 순서', () => {
    const local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals(), gameplay = new ClientGameplayGlobals();
    const connections = new ClientConnectionGlobals(local), players = new ClientPlayerRecords(), events = [], peers = Array(9).fill(null);
    peers[2] = (packet) => events.push(['heartbeat', [...packet]]);
    const localLogin = { frameLoginTimer: true, configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234,
        log: () => {}, refresh: () => events.push(['refresh']), playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ localLogin, localStateGlobals: local, connectionActivityGlobals: activity, connectionRegistry: connections,
        gameplayGlobals: gameplay, playerRecords: players, battlePeers: peers, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    const client = { edition: () => 'patch1078', gameplayGlobals: () => gameplay, localStateGlobals: () => local, connectionActivityGlobals: () => activity,
        connectionGlobals: () => connections, playerRecords: () => players, wallSeconds: () => 100, time: () => ({ wall: 100, number: 17 }) };
    const world = { session: () => s };
    try {
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection(); assert.equal(s.localConnectionReady(), true);
        assert.ok(local.loginEnd().value > 0); players.records()[2 * 180 + 0x50] |= 1; activity.heartbeatEnd().value = 100; events.length = 0;
        pollClientConnectionHealth(client, () => world);
        assert.deepEqual(events[0], ['heartbeat', [1, 0x64, 5, 0, 0]]); assert.ok(events.some(([kind]) => kind === 'refresh'));
        assert.equal(activity.heartbeatEnd().value, 103); assert.equal(local.loginEnd().value, 0);
    } finally { s.dispose(); }
});

// 같은 실제 Login의 서버 송신과 Player 방송은 원본 활동 패킷을 전달한다.
test('CampaignSession TheWarBegins: 연결 활동 패킷의 서버 송신과 방송', () => {
    const received = [], broadcasts = [], peers = Array(9).fill(null), local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals();
    peers[2] = (packet) => broadcasts.push([...packet]);
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234,
        log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
        observePacket: (_sender, _boss, _local, packet) => { if (packet[1] === 0x64) received.push([...packet]); } };
    const { s } = scene({ localLogin, localStateGlobals: local, battlePeers: peers, connectionActivityGlobals: activity, connectionFrameNumber: () => 17, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        assert.throws(() => s.sendConnectionHeartbeat(false), /Login 없음/);
        s.loadLocalConnection(); assert.equal(s.localConnectionReady(), true);
        s.sendConnectionHeartbeat(false); assert.deepEqual(received, []); s.pumpLocalConnection();
        assert.deepEqual(received, [[1, 0x64, 5, 0, 0]]); assert.ok(activity.frames().includes(17));
        s.playerRecords()[2 * 180 + 0x50] |= 1; s.sendConnectionHeartbeat(true);
        assert.deepEqual(broadcasts, [[1, 0x64, 5, 0, 0]]);
        s.playerRecords()[2 * 180 + 0x50] &= 0xfe; s.sendConnectionHeartbeat(true); assert.equal(broadcasts.length, 1);
    } finally { s.dispose(); }
    assert.throws(() => s.sendConnectionHeartbeat(false), /반납/);
});

// 같은 실제 로그인·Player·동맹·사제 상태를 일반 전투 종료 판정이 조회한다.
test('CampaignSession TheWarBegins: 실제 로그인과 일반 전투 종료 관문', () => {
    const gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), local = new ClientLocalStateGlobals();
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: players, localStateGlobals: local, localLogin, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        assert.equal(s.battleFinished(), false);
        gameplay.world.missionPost = false; s.core().ownerMode.battle = true; local.scriptBreak().value = 0;
        assert.throws(() => s.battleFinished(), /실제 서버 연결 조회 미연결/);
        gameplay.world.missionPost = true;
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true); assert.equal(s.battleFinished(), false);
        gameplay.world.missionPost = false; local.scriptBreak().value = 0; local.loginEnd().value = 0;
        const rows = players.records(), view = new DataView(rows.buffer, rows.byteOffset, rows.byteLength), alliances = players.alliances();
        view.setUint32(180 + 0x2c, 1, true); view.setUint32(2 * 180 + 0x2c, 2, true);
        rows[180 + 0x50] = 0x23; rows[2 * 180 + 0x50] = 0x23;
        assert.equal(s.missionPriestDead(1), false); assert.equal(s.missionPriestDead(2), false); assert.equal(s.battleFinished(), false);
        alliances[1 * 9 + 2] = 1; assert.equal(s.battleFinished(), false);
        alliances[2 * 9 + 1] = 1; assert.equal(s.battleFinished(), true);
        alliances[2 * 9 + 1] = 0; rows[2 * 180 + 0x50] = 1; assert.equal(s.missionPriestDead(2), true); assert.equal(s.battleFinished(), true);
        local.scriptBreak().value = 1; assert.equal(s.battleFinished(), false);
    } finally { s.dispose(); }
    assert.throws(() => s.battleFinished(), /반납/);
});

// World가 없는 메뉴에서도 같은 Player의 진단만 실행하고 Session을 요구하지 않는다.
test('Client 전투 종료 프레임: World 없는 메뉴의 현재 Player 진단', () => {
    const gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), local = new ClientLocalStateGlobals(), connections = new ClientConnectionGlobals(local), calls = [];
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    players.initialize(() => {}); storage.bindDisplayDiagnostics({ value: '' }, (...args) => calls.push(args));
    const rows = players.records(), view = new DataView(rows.buffer, rows.byteOffset, rows.byteLength);
    view.setUint32(180 + 0x7c, 12, true); view.setUint32(180 + 0x80, 0, true);
    const client = { edition: () => 'patch1078', gameplayGlobals: () => gameplay, localStateGlobals: () => local, surfaceStorage: () => storage,
        playerRecords: () => players, connectionGlobals: () => connections, time: () => ({ game: 0 }), wallSeconds: () => 100 };
    pollClientBattleCompletion(client);
    assert.deepEqual(calls, [['p->firstTempleSid == p->debugFirstTempleSid', '.\\Dais.cpp', 0x69e]]);
    assert.equal(gameplay.borrowed(), false); assert.equal(gameplay.gameAux().battleFinishFrames, 0);
});

// 실제 Client 장기 소유자와 내부 로그인 뒤 같은 입력 고리에 전투 종료를 예약한다.
test('Client 전투 종료 프레임: 실제 소유자와 내부 로그인 결과', () => {
    const gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), local = new ClientLocalStateGlobals(), connections = new ClientConnectionGlobals(local), queue = new InputQueue();
    const assets = new CampaignSessionAssets(game, { read: forbidden('파일') }), metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const time = { game: 20, wall: 100 }, events = [], resultState = { value: 99 };
    const client = { edition: () => 'patch1078', gameplayGlobals: () => gameplay, localStateGlobals: () => local, surfaceStorage: () => storage,
        playerRecords: () => players, connectionGlobals: () => connections, input: () => queue, time: () => time, wallSeconds: () => 100 };
    const devices = { resultState, currentDialog: () => { events.push('dialog'); return 0; }, deleteSavedState: () => events.push('delete'), rejectDraw: forbidden('무승부') };
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: players, localStateGlobals: local, connectionRegistry: connections, surfaceStorage: storage, localLogin, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        pollClientBattleCompletion(client); assert.equal(gameplay.gameAux().battleFinishFrames, 0);
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true); assert.notEqual(connections.cleanup().transceivers[9], 0);
        gameplay.world.missionPost = false; local.scriptBreak().value = 0; local.loginEnd().value = 0;
        const rows = players.records(), view = new DataView(rows.buffer, rows.byteOffset, rows.byteLength), alliances = players.alliances();
        view.setUint32(180 + 0x2c, 1, true); view.setUint32(2 * 180 + 0x2c, 2, true);
        rows[180 + 0x50] = 0x23; rows[2 * 180 + 0x50] = 0x22; alliances[1 * 9 + 2] = 1; alliances[2 * 9 + 1] = 1;
        gameplay.gameAux().battleFinishFrames = 4; pollClientBattleCompletion(client, devices);
        assert.equal(gameplay.gameAux().battleFinishFrames, 5); assert.deepEqual(events, []);
        pollClientBattleCompletion(client, devices);
        assert.equal(gameplay.gameAux().battleFinishFrames, 0); assert.equal(resultState.value, 1); assert.deepEqual(events, ['dialog', 'delete']);
        assert.deepEqual(queue.pop(false), { code: 0x020000c5, x: 1, y: 1 });
    } finally { s.dispose(); }
});

// 실제 Session의 6fh 거절은 현재 flags 정리 뒤 같은 패킷을 방송한다.
test('Client 전투 종료 프레임: Session의 실제 무승부 거절과 방송', () => {
    const gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), local = new ClientLocalStateGlobals(), connections = new ClientConnectionGlobals(local), queue = new InputQueue(), events = [];
    let failTell = false;
    const peers = new Array(9).fill(null); peers[2] = (packet) => events.push(['broadcast', [...packet]]);
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: players, localStateGlobals: local, connectionRegistry: connections, battlePeers: peers, localLogin,
        factoryTell: (text) => { if (failTell) throw new Error('Tell 실패'); events.push(['tell', text]); }, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    const client = { edition: () => 'patch1078', gameplayGlobals: () => gameplay, localStateGlobals: () => local, surfaceStorage: () => s.world().storage,
        playerRecords: () => players, connectionGlobals: () => connections, input: () => queue, time: () => ({ game: 20 }), wallSeconds: () => 100 };
    try {
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection(); assert.equal(s.localConnectionReady(), true);
        gameplay.world.missionPost = false; local.scriptBreak().value = 0; local.loginEnd().value = 0;
        const rows = players.records(), view = new DataView(rows.buffer, rows.byteOffset, rows.byteLength), alliances = players.alliances();
        view.setUint32(180 + 0x2c, 1, true); view.setUint32(2 * 180 + 0x2c, 2, true);
        rows[180 + 0x50] = 0xa3; rows[2 * 180 + 0x50] = 0x23; alliances[1 * 9 + 2] = 0; alliances[2 * 9 + 1] = 0;
        gameplay.gameAux().battleFinishFrames = 5; gameplay.gameAux().scheduledDrawDeadline = 20;
        pollClientBattleCompletion(client);
        assert.equal(gameplay.gameAux().scheduledDrawDeadline, 0); assert.equal(rows[180 + 0x50] & 0x80, 0);
        assert.deepEqual(events, [['tell', 'DrawNotAccepted'], ['broadcast', [1, 0x6f, 6, 0, 0, 0]]]); assert.equal(queue.empty, true);
        rows[180 + 0x50] |= 0x80; failTell = true;
        assert.throws(() => s.rejectDraw(), /Tell 실패/); assert.notEqual(rows[180 + 0x50] & 0x80, 0); assert.equal(events.length, 2);
    } finally { s.dispose(); }
    assert.throws(() => s.rejectDraw(), /반납/);
});

// 로그인된 실제 내부 전송은 사제 이동 요청을 지연 송신해 같은 Host의 경로로 연결한다.
test('CampaignSession TheWarBegins: 실제 로그인 전송의 사제 이동 요청', () => {
    const received = [];
    // 관찰기는 실제 내부 전송이 수신한 이동 패킷과 송신자만 복사한다.
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
        observePacket: (sender, _boss, _local, packet) => { if (packet[1] === 0x40) received.push([sender, packet.slice()]); } };
    const { s } = scene({ localLogin, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        assert.throws(() => s.requestCarrierMove(50, { x: 90, y: 108 }), /미설치/);
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true);
        const priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === 1);
        assert.ok(priest);
        const core = s.core(), before = s.localConnectionPackets(), destination = { x: 90, y: 108 }, movement = 54;
        assert.equal(findAttachedProcess(core.pool, priest.sid, movement), 0);
        s.requestCarrierMove(priest.sid, destination);
        assert.deepEqual(s.localConnectionPackets(), before); assert.equal(findAttachedProcess(core.pool, priest.sid, movement), 0);
        s.pumpLocalConnection();
        assert.equal(s.localConnectionPackets().at(-1), 0x40);
        assert.equal(received.length, 1); assert.equal(received[0][0], 1);
        const packet = received[0][1], packetView = new DataView(packet.buffer, packet.byteOffset, packet.byteLength);
        assert.deepEqual([...packet.subarray(0, 4)], [1, 0x40, 18, 0]); assert.equal(packetView.getUint16(4, true), priest.sid);
        assert.equal(packetView.getFloat32(6, true), destination.x); assert.equal(packetView.getFloat32(10, true), destination.y); assert.equal(packetView.getUint32(14, true), 0);
        const form = findAttachedProcess(core.pool, priest.sid, movement), path = core.processes.fromForm(form);
        assert.ok(form); assert.ok(path instanceof RawPathProcess);
        const view = new DataView(path.runtime.bytes.buffer, path.runtime.bytes.byteOffset, path.runtime.bytes.byteLength);
        const storedDestination = { x: view.getFloat32(0x186dc, true), y: view.getFloat32(0x186e0, true) };
        assert.deepEqual(storedDestination, { x: 89.5, y: 107.5 });
        const packets = s.localConnectionPackets();
        // 원본 float 인자에서 같은 값이 되는 미세한 double 차이도 중복 목적지로 처리한다.
        s.requestCarrierMove(priest.sid, { x: storedDestination.x + 1e-7, y: storedDestination.y }); s.pumpLocalConnection();
        assert.deepEqual(s.localConnectionPackets(), packets); assert.equal(findAttachedProcess(core.pool, priest.sid, movement), form);
        const start = core.processState.now, arrival = path.runtime.time(path.runtime.count - 1), beforeSp = s.sp(1);
        s.runFrame({ game: start, wall: 100, delta: 0, number: 0 }, true);
        assert.equal(findAttachedProcess(core.pool, priest.sid, movement), form);
        // 실제 Kernel을 일정 간격으로 진행하며 경로가 자연스럽게 끝나는 순간까지만 검사한다.
        for (let frame = 0; frame < 1000 && core.processes.fromForm(form); frame += 1) {
            const now = start + frame * 0.025;
            if (now > arrival + 2) break;
            s.pumpLocalConnection(); s.runFrame({ game: now, wall: 100 + now - start, delta: frame ? 0.025 : 0, number: frame }, false);
        }
        assert.equal(core.processes.fromForm(form), null);
        const arrived = s.world().objects().find(({ sid }) => sid === priest.sid);
        assert.deepEqual([arrived.object.x, arrived.object.y], [90, 108]); assert.equal(s.sp(1), beforeSp);
    } finally { s.dispose(); }
    assert.throws(() => s.requestCarrierMove(50, { x: 90, y: 108 }), /반납/);
});

// 외부 상태8 연결과 장기 전송의 기록은 현재 Login 수명에만 위임한다.
test('CampaignSession TheWarBegins: 현재 Login의 외부 연결·패킷 기록', () => {
    const received = [], localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
        observePacket: (...args) => received.push(args) };
    const { s } = scene({ localLogin, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    try {
        const connection = { sender: 17 }, packet = Uint8Array.of(1, 0x31, 4, 0);
        assert.throws(() => s.connectLocalConnectionForState(new Uint8Array(20), 6799), /로그인 없는/);
        s.recordConnectionPacket(connection, new Uint8Array()); assert.deepEqual(received, []);
        s.startLocalConnection(); const before = s.localConnectionPackets();
        assert.throws(() => s.connectLocalConnectionForState(new Uint8Array(19), 6799), /주소20BYTE/);
        assert.throws(() => s.recordConnectionPacket(connection, new Uint8Array(3)), /헤더 부족/);
        s.recordConnectionPacket(connection, packet);
        assert.deepEqual(s.localConnectionPackets(), [...before, 0x31]);
        assert.equal(received.at(-1)[0], 17); assert.equal(received.at(-1)[3], packet);
    } finally { s.dispose(); }
    assert.throws(() => s.recordConnectionPacket({}, new Uint8Array()), /반납/);
});

// 편의 로그인 뒤 같은 실제 mutable 송신 관찰기와 원격 Tell 수신을 연속 검증한다.
test('CampaignSession TheWarBegins: 편의 로그인과 mutable 송신·Tell', () => {
    const gameplay = new ClientGameplayGlobals(), received = [], tells = [];
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
        observePacket: (_sender, _boss, _local, packet) => { if (packet[1] === 0x31 || packet[1] === 0x70) received.push(packet.slice()); } };
    const { s } = scene({ gameplayGlobals: gameplay, localLogin, factoryTell: (text) => tells.push(text), ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    const text = 'shm 1', packet = new Uint8Array(9 + text.length); packet.set([1, 0x31, 4, 0]);
    new DataView(packet.buffer).setUint32(4, text.length + 1, true); packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
    try {
        assert.throws(() => s.sendMutableLocalPacket(9, packet), /설치 전/);
        s.loadLocalConnection(); assert.equal(s.localConnectionReady(), true);
        s.sendMutableLocalPacket(9, packet); assert.equal(packet[2] | (packet[3] << 8), packet.length);
        assert.equal(received.length, 0); packet[8] = 0x7a;
        s.sendPlayerTell(9, 'TestSection', false); assert.deepEqual(tells, []);
        s.pumpLocalConnection(); assert.equal(gameplay.gameAux().missionSettings()[1], 1);
        assert.deepEqual(received.map((item) => item[1]), [0x31, 0x70]); assert.deepEqual(tells, ['TestSection']);
    } finally { s.dispose(); }
    assert.throws(() => s.sendMutableLocalPacket(9, packet), /반납/);
    const independent = scene().s;
    try { independent.load(); assert.throws(() => independent.sendMutableLocalPacket(9, packet), /로컬 전송 없는/); } finally { independent.dispose(); }
});

// UI의 원본 패킷은 같은 로그인 전송에 복사되며 Pump 전에는 수신되지 않는다.
test('CampaignSession TheWarBegins: 실제 로컬 패킷 송신과 지연 수신', () => {
    const gameplay = new ClientGameplayGlobals(), received = [];
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
        observePacket: (sender, _boss, _local, packet) => { if (packet[1] === 0x31) received.push([sender, packet.slice()]); } };
    const { s } = scene({ gameplayGlobals: gameplay, localLogin, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    const text = 'shm 1', packet = new Uint8Array(9 + text.length);
    packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
    packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8); const original = packet.slice();
    try {
        assert.throws(() => s.sendLocalPacket(9, packet), /설치 전/);
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        const before = s.localConnectionPackets(); s.sendLocalPacket(9, packet);
        assert.deepEqual(s.localConnectionPackets(), before); assert.equal(gameplay.gameAux().missionSettings()[1], 0); assert.equal(received.length, 0);
        packet[8] = 0x7a; s.pumpLocalConnection();
        assert.equal(gameplay.gameAux().missionSettings()[1], 1); assert.equal(received.length, 1);
        assert.equal(received[0][0], 1); assert.deepEqual(received[0][1], original); assert.equal(s.localConnectionPackets().at(-1), 0x31);
    } finally { s.dispose(); }
    assert.throws(() => s.sendLocalPacket(9, original), /반납/);
    const independent = scene().s;
    try { independent.load(); assert.throws(() => independent.sendLocalPacket(9, original), /Login 전송 없는/); } finally { independent.dispose(); }
});

// 공유 Client 시각은 입력 스냅샷이 덮어쓰지 않으며 준비와 정지 실행은 Kernel을 돌리지 않는다.
test('CampaignSession: 공유 시각과 준비·정지·단일 Kernel 실행', () => {
    const gameplay = new ClientGameplayGlobals(), assets = new CampaignSessionAssets(game, { read: forbidden('파일') });
    const metadata = new PriestPlacementAssets(game.typeTable, game.shapes, assets.loadedTypes);
    const storage = new RawSurfaceStorage(assets.types, assets.frames, metadata.shapes, { source: game, authority: gameplay.authority(), gameAux: gameplay.gameAux() });
    const kernel = new Kernel(), clock = { game: 17.25 }, visits = []; storage.processes.bindDevices(kernel, clock);
    const { s } = scene({ gameplayGlobals: gameplay, surfaceStorage: storage, processKernel: kernel }), core = s.core();
    try {
        s.load();
        const probe = core.kernel.add({ runFrame: () => visits.push(core.processState.now) });
        s.prepareFrame({ game: 1, wall: 100, delta: 0, number: 1 }, false);
        assert.equal(clock.game, 17.25); assert.equal(core.processState.now, 17.25); assert.deepEqual(visits, []);
        s.runFrame({ game: 2, wall: 100, delta: 0, number: 2 }, true);
        assert.equal(clock.game, 17.25); assert.deepEqual(visits, []);
        clock.game = 17.5; s.runFrame({ game: 3, wall: 100.25, delta: 0.25, number: 3 }, false);
        assert.equal(clock.game, 17.5); assert.deepEqual(visits, [17.5]); core.kernel.remove(probe);
    } finally { s.dispose(); }
    assert.throws(() => s.prepareFrame({ game: 0, wall: 0, delta: 0, number: 0 }, true), /반납/);
});

// 원본 캠페인 Fort 두 종류를 실제 내부 전송으로 설치하고 각각 독립된 로그인 수명을 확인한다.
test('CampaignSession: GuardMyBack과 DissolvedAlliance 실제 Fort 로그인', () => {
    const candidates = loadOriginalForts(archive), types = createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText));
    // 두 Fort는 데모와 캠페인이 공유하지만 여기서는 데모 Start·AI 행동을 실행하지 않는다.
    for (const name of ['guardmyback', 'dissolvedalliance']) {
        const source = candidates.find((item) => item.source.toLowerCase() === `tarc:\\d\\${name}.fort`);
        assert.ok(source, `${name} 원본 Fort 누락`);
        const input = parseFort(source.bytes, types), players = new ClientPlayerRecords();
        const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
        const { s } = scene({ missionName: name, localLogin, playerRecords: players, ai: { participation: { addChat: () => {}, clearChat: () => {} } } }, input);
        try {
            s.startLocalConnection(); s.pumpLocalConnection(); assert.equal(s.pollLocalConnectionState(), true); s.pumpLocalConnection();
            assert.equal(s.loaded, true, name); assert.equal(s.localConnectionReady(), true, name); assert.equal(s.localConnectionPhase(), 14, name);
            assert.equal(new DataView(players.records().buffer, players.records().byteOffset).getUint32(180 + 0x2c, true), 1, name);
            assert.ok(s.world().objects().length > 0, name);
            const received = s.localConnectionPackets(); assert.equal(received[0], 0x27, name); assert.equal(received.at(-1), 0x6e, name);
            assert.ok(received.includes(0x29) && received.includes(0x28) && received.includes(0x67), name);
        } finally { s.dispose(); }
    }
});

// 실제 GuardMyBack 대본·Fort·로그인에서 같은 Session의 시작 자금과 AI를 설치한다.
test('CampaignSession GuardMyBack: 실제 로그인 뒤 미션 시작과 동맹', () => {
    const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
    const gameData = GameData.build({ files, language: 'english' });
    gameData.configuration.assign('missionSpec="d/{local.1}.english"\nfortSpec="d/{local.1}.fort"\n[END]\n');
    // 일반 미션과 데모는 각각 독립된 실제 Session에서 시작한다.
    for (const demo of [0, 1]) {
        const script = new MissionScript(gameData, 'GuardMyBack'), events = [], packets = [], allocations = [];
        const input = parseFort(script.readFortImage(script.fortName()), createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)));
        const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100.25, clock: () => 100250, log: () => {}, refresh: () => events.push('login'), playerUiBusy: () => false, playerNotice: () => {},
            observePacket: (_sender, _boss, _local, packet) => { if (packet[1] === 0x3d) packets.push(packet.slice()); } };
        const ai = { allocationBytes: (bytes) => bytes.fill(0xa7), defaultName: () => 'AI', participation: { addChat: () => events.push('chat'), clearChat: () => events.push('chat') } };
        const { s } = scene({ missionName: script.fortName(), localLogin, ai }, input);
        try {
            s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
            assert.equal(s.localConnectionReady(), true); assert.equal(s.sp(1), 0);
            const gate = createMissionFrameGateState(), state = createMissionStartState(); gate.demo = demo;
            const effects = { settingsBytes: (owner, bytes) => { allocations.push(owner); bytes.fill(0xa7); }, gameSeconds: () => 123.5, refreshSp: () => events.push('sp'), refreshCommandGump: () => events.push('commands'),
                resetCamera: () => events.push('camera'), randomGeysers: forbidden('예상하지 않은 간헐천') };
            const start = new RawCampaignMissionStartBindings(s, script, gate, state, s.missionStartSettings(), s.missionAiSettings(), effects);
            start.start();
            assert.equal(gate.started, 1); assert.equal(state.sequence, 1); assert.equal(gate.startSeconds, 123.5); assert.equal(gate.demoEndSeconds, 483.5);
            assert.equal(s.sp(1), 1200); assert.ok(s.findTechnology(1, 133));
            assert.equal(s.missionStartSettings().shared.ordinaryGeysers.value, 1); assert.ok(allocations.length >= 3);
            assert.ok(s.participation().brain(2)); assert.ok(s.participation().brain(3)); assert.ok(s.participation().brain(4));
            assert.equal(Boolean(s.participation().brain(1)), demo !== 0); assert.deepEqual(events.filter((item) => ['sp', 'commands', 'camera'].includes(item)), ['sp', 'commands', 'camera']);
            assert.equal(packets.length, 0); s.pumpLocalConnection(); assert.ok(packets.length > 0); assert.ok(events.includes('chat'));
            // 지연 송신된 동맹 패킷은 실제 9바이트 형식이다.
            for (const packet of packets) assert.deepEqual([...packet.subarray(0, 4)], [1, 0x3d, 9, 0]);
            assert.equal(s.localConnectionReady(), true);
            // AI가 참가한 각 Player의 자신에 대한 동맹 비트를 같은 장부에서 확인한다.
            for (const owner of [2, 3, 4]) assert.equal(s.alliances()[owner * 9 + owner], 1);
        } finally { s.dispose(); script.dispose(); }
    }
});

// 실제 로그인·배치 뒤 격리 실행 또는 전체 Kernel 실행으로 워크샾 완공을 검사한다.
function runWorkshopConstruction(natural) {
    const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
    const gameData = GameData.build({ files, language: 'english' });
    gameData.configuration.assign('missionSpec="d/{local.1}.english"\nfortSpec="d/{local.1}.fort"\n[END]\n');
    const script = new MissionScript(gameData, 'TheWarBegins'), events = [], packets = [], researchPackets = [], mouse = { x: 0, y: 0 }; let wall = 100;
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => wall, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
        observePacket: (sender, _boss, _local, packet) => { if (packet[1] === 0x3e) packets.push([sender, packet.slice()]); if (packet[1] === 0x58) researchPackets.push(packet.slice()); } };
    const ai = { allocationBytes: (bytes) => bytes.fill(0xa7), bridgeScratchBytes: (bytes) => bytes.fill(0), defaultName: () => 'AI', names: { language: () => 1, translate: (text) => text, substitute: (text) => text }, participation: { addChat: () => {}, clearChat: () => {} } };
    let session;
    const { s } = scene({ localLogin, ai, carrierRequest: (target, packet) => session.sendLocalPacket(target, packet), missionOutcome: { demo: () => 0 }, production: { allocationBytes: (bytes) => bytes.fill(0xa7), effects: { configInt: () => 0 } },
        construction: { refresh: () => events.push(['construction-refresh']), wallSeconds: () => wall }, motion: { path: { stepSound: (...args) => events.push(['step', ...args]) } },
        sound: { wallSeconds: () => wall, playOnceAt: (...args) => events.push(['sound', ...args]), play: (...args) => { events.push(['sound', ...args]); return 1; },
            playLoopAt: (x, y, current, sound) => { events.push(['loop', x, y, current, sound]); return current || 1; }, stop: (handle) => events.push(['stop', handle]) } });
    session = s;
    try {
        assert.throws(() => s.cursor(), /설치 전/); assert.throws(() => s.makePriestMenu(), /설치 전/);
        s.startLocalConnection(); s.pumpLocalConnection(); s.pollLocalConnectionState(); s.pumpLocalConnection();
        const gate = createMissionFrameGateState(), state = createMissionStartState();
        const effects = { settingsBytes: (_owner, bytes) => bytes.fill(0xa7), gameSeconds: () => 123.5, refreshSp: () => {}, refreshCommandGump: () => {},
            resetCamera: () => {}, randomGeysers: forbidden('예상하지 않은 간헐천') };
        new RawCampaignMissionStartBindings(s, script, gate, state, s.missionStartSettings(), s.missionAiSettings(), effects).start();
        assert.equal(s.sp(1), 3000);
        const cursor = s.cursor(); cursor.snapToGrid.value = 1;
        cursor.setEffects({ lifecycle: { highlight: (value) => events.push(['highlight', value]), selectCursor: (value) => events.push(['cursor', value]), closePopups: () => events.push(['close']),
            translate: (text) => text, measure: (text) => [text.length * 8, 16], mouse: () => mouse },
        placement: { gumpAt: () => 0, invalidate: (...args) => events.push(['dirty', ...args]) },
        drop: { showSp: (...args) => events.push(['sp', ...args]), battleRefresh: () => events.push(['battle']), refresh: (...args) => events.push(['refresh', ...args]), closeGump: (...args) => events.push(['closeGump', ...args]) },
        send: (target, packet) => s.sendLocalPacket(target, packet) });
        const priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === 1);
        assert.ok(priest); const menu = s.makePriestMenu({ tell: forbidden('건설 실패 안내') });
        assert.equal(menu.selectBuild(85, priest.sid), true); assert.ok(s.cursorDropSettings().preview); assert.equal(s.cursorDropSettings().costFlags, 0x160);
        assert.equal(s.sp(1), 3000); assert.ok(cursor.lifecycle.previewCount > 0);
        const drop = s.cursorDropSettings(), placement = cursor.placement; let target = null;
        // 공급과 전체 배치 판정이 허용한 현재 지면만 실제 커서 위치에 전달한다.
        for (let y = 4; y < 248 && !target; y += 1) {
            // 허용 여부와 좌표는 같은 현재 월드의 판정을 사용한다.
            for (let x = 4; x < 248; x += 1) {
                if (!s.energySupply().evaluate('', x, y, drop.type, drop.localPlayer).value) continue;
                if (!s.mayPlaceConstruction({ type: drop.type, argument: drop.argument, x, y, flags: drop.direction, owner: drop.localPlayer, mode: 1 })) continue;
                mouse.x = x * 16 - placement.screenOriginX() - placement.hotspotX + Math.trunc(placement.imageWidth / 2);
                mouse.y = y * 11 - placement.screenOriginY() - placement.hotspotY + Math.trunc(placement.imageHeight / 2);
                cursor.update(mouse.x, mouse.y); if (drop.legal) { target = { x, y }; break; }
            }
        }
        assert.ok(target, '현재 실제 커서 허용 위치 없음'); assert.deepEqual([drop.x, drop.y], [target.x, target.y]);
        const before = s.localConnectionPackets(); cursor.drop(); assert.equal(s.sp(1), 2200); assert.deepEqual(s.localConnectionPackets(), before); assert.equal(packets.length, 0);
        s.pumpLocalConnection(); assert.ok(s.localConnectionPackets().slice(before.length).includes(0x3e));
        assert.equal(packets.length, 1); assert.equal(packets[0][0], 1); assert.deepEqual([...packets[0][1].subarray(0, 5)], [1, 0x3e, 25, 0, 85]);
        const workshops = s.world().objects().filter(({ object }) => object.type === 85 && object.owner === 1 && object.x === target.x && object.y === target.y);
        assert.equal(workshops.length, 1); assert.equal(s.core().pool.slot(workshops[0].sid)[40] & 1, 1);
        const core = s.core(), workshop = workshops[0].sid, pathForm = findAttachedProcess(core.pool, priest.sid, 54), path = core.processes.fromForm(pathForm);
        assert.ok(path instanceof RawPathProcess); const begin = core.processState.now, arrival = path.runtime.time(path.runtime.count - 1);
        if (natural) {
            let frame = 0;
            // 같은 Kernel의 모든 프로세스를 순서대로 실행해 건설 재시도와 완공을 기다린다.
            for (; frame < 4000 && (core.pool.slot(workshop)[40] & 1); frame += 1) {
                const now = begin + frame * 0.025; wall = 100 + now - begin; s.pumpLocalConnection();
                s.runFrame({ game: now, wall, delta: frame ? 0.025 : 0, number: frame }, false);
            }
            assert.ok(frame > 1 && frame < 4000); assert.equal(core.pool.slot(workshop)[40] & 1, 0);
            assert.equal(new DataView(core.pool.slot(workshop).buffer, core.pool.slot(workshop).byteOffset).getUint32(26, true), core.types[85].maxHitPoints);
            assert.equal(findAttachedProcess(core.pool, workshop, 30), 0); assert.equal(s.sp(1), 2200);
            // 완공 뒤 후속 프레임에서 표시·반복 소리 Form도 자연스럽게 반납한다.
            for (let extra = 0; extra < 10; extra += 1) {
                const now = begin + (frame + extra) * 0.025; wall = 100 + now - begin; s.pumpLocalConnection();
                s.runFrame({ game: now, wall, delta: 0.025, number: frame + extra }, false);
            }
            assert.equal(findAttachedProcess(core.pool, workshop, 17), 0); assert.equal(findAttachedProcess(core.pool, workshop, 47), 0);
            assert.ok(events.some((event) => event[0] === 'loop')); assert.ok(events.some((event) => event[0] === 'stop'));
            // 완공된 실제 워크샾의 메뉴는 같은 기술·Deck·비용을 조회해 연구 명령을 만든다.
            if (!s.findTechnology(1, 128)) s.addTechnology(1, core.types[128].name);
            const factoryEntries = [], factoryBase = []; let factoryMenuToken = 1;
            const factoryMenu = s.makeFactoryMenu({ description: (type) => core.types[type].description, helpWord: () => 'Help',
                format: formatPlayerMenuText, beginFancy: () => {}, title: () => {}, header: () => {}, takeMenu: () => factoryMenuToken++,
                submenu: () => {}, item: (label, command, parameter, include, enabled) => factoryEntries.push({ label, command, parameter, include, enabled }),
                baseMenu: (sid) => factoryBase.push(sid) });
            factoryMenu.open(workshop); assert.deepEqual(factoryBase, [workshop]);
            assert.ok(factoryEntries.some((entry) => entry.command === 0x03000080 && entry.parameter === ((128 << 16) | workshop) && entry.include && entry.enabled));
            // 같은 실제 Session을 Client 작성기에 연결하고 같은 연구 행·기본 메뉴를 확인한다.
            const clientEntries = [], clientBase = []; let clientToken = 1;
            const writer = { beginFancy: () => {}, title: () => {}, header: () => {}, takeCurrent: () => clientToken++, submenu: () => {},
                entry: (label, command, parameter, include, enabled) => clientEntries.push({ label, command, parameter, include, enabled }) };
            const clientFactory = new ClientFactoryMenu(s, writer, { openDamageable: (sid) => clientBase.push(sid) },
                { translate: (value) => value, helpWord: () => 'Help', staticText: (value) => value === 'researchHelp' ? 0x71000000 : 0 });
            clientFactory.open(workshop); assert.deepEqual(clientBase, [workshop]);
            assert.ok(clientEntries.some((entry) => entry.command === 0x03000080 && entry.parameter === ((128 << 16) | workshop) && entry.include && entry.enabled));
            assert.ok(clientEntries.some((entry) => entry.command === 0x02000017 && entry.parameter === 0x71000000));
            assert.equal(s.production().contains(128), false); const prior = s.localConnectionPackets().length;
            assert.equal(s.selectFactoryKnowledge(workshop, 0x03000080, ((128 << 16) | workshop) >>> 0), 1);
            const predicted = s.priests().carrier.findContained(workshop, 16, 128, 0);
            assert.ok(predicted >= 5 && predicted < 15000); assert.equal(s.production().contains(128), true); assert.equal(s.localConnectionPackets().length, prior);
            s.pumpLocalConnection(); const actual = s.priests().carrier.findContained(workshop, 16, 128, 0);
            assert.ok(actual >= 15000 && actual !== predicted); assert.equal(researchPackets.length, 1);
            assert.deepEqual([...researchPackets[0].subarray(0, 8)], [1, 0x58, 16, 0, workshop & 255, workshop >>> 8, 128, 0]);
            assert.ok(core.pool.slot(predicted)[11] & 1); assert.equal(s.production().appendFactoryProducts(workshop, 0), 1);
            const dirty = core.bookkeeping.productionDirty; assert.notEqual(dirty, 0);
            core.ownerMode.challenge = true; assert.equal(s.updateProductionContents(), false); assert.equal(core.bookkeeping.productionDirty, dirty);
            core.ownerMode.challenge = false; assert.equal(s.updateProductionContents(), true); assert.equal(core.bookkeeping.productionDirty, 0);
            const technology = s.currentTechnologyParent(); assert.ok(technology); const product = s.priests().carrier.findContained(technology, 8, 128, 0);
            assert.ok(product >= 5 && product < 15000); assert.equal(core.pool.slot(product)[20], 8); assert.equal(core.pool.slot(product)[30], 3);
            assert.equal(s.updateProductionContents(), false);
            // 같은 실제 클라이언트 풀에서 연구 플레어만 찾아 현재 수명을 관찰한다.
            const liveFlares = () => {
                const result = [];
                // 원본 클라이언트 SID 범위에서 활성 플레어의 현재 슬롯만 읽는다.
                for (let sid = 5; sid < 15000; sid += 1) { const raw = core.pool.slot(sid); if (!(raw[11] & 3) && raw[10] === 106) result.push(sid); }
                return result;
            };
            const initial = liveFlares(); assert.equal(initial.length, 12); let peak = initial.length;
            // 연구 효과는 같은 워크샾보다 한 단계 뒤의 실제 깊이로 만들어진다.
            for (const flare of initial) { const raw = core.pool.slot(flare); assert.equal(raw[34], 0); assert.ok(raw[40] & 8); assert.equal(raw[35], (core.pool.slot(workshop)[35] - 1) & 255); }
            const researchTime = core.processState.now, researchWall = wall;
            // 실제 Session Kernel을 진행해 후속 플레어 생성과 자연 삭제를 기다린다.
            for (let step = 1; step <= 360; step += 1) {
                const now = researchTime + step / 60; wall = researchWall + step / 60;
                s.runFrame({ game: now, wall, delta: 1 / 60, number: 10000 + step }, false); peak = Math.max(peak, liveFlares().length);
            }
            assert.ok(peak > initial.length); assert.equal(liveFlares().length, 0); assert.equal(s.sp(1), 2200);
            assert.equal(s.production().contains(128), true); assert.equal(s.priests().carrier.findContained(workshop, 16, 128, 0), actual);
            assert.equal(s.selectFactoryKnowledge(workshop, 0x03000080, ((128 << 16) | workshop) >>> 0), 1); s.pumpLocalConnection();
            assert.equal(researchPackets.length, 2); assert.equal(liveFlares().length, 0); assert.equal(s.priests().carrier.findContained(workshop, 16, 128, 0), actual);
            assert.equal(core.bookkeeping.depth, 0); assert.equal(core.destroy.preDepth, 0); assert.equal(core.destroy.postDepth, 0);
            // 현재 생산 패널은 같은 Session의 실제 기술 부모에 다리 조각을 공급한다.
            const maintenanceGlobals = new ProductionMaintenanceGlobals(), panel = new ProductionMaintenancePanel(), refreshes = [];
            maintenanceGlobals.stockEnabled = 0; maintenanceGlobals.forcedPattern = 12;
            const finder = s.productionFinder(), existing = countContained(core.pool, finder, technology, 0x40, 0);
            panel.slots = existing + 1; const maintenance = s.makeProductionMaintenance(maintenanceGlobals, panel, () => wall, (mask) => refreshes.push(mask));
            maintenance.run(); assert.equal(countContained(core.pool, finder, technology, 0x40, 0), existing + 1);
            assert.equal(maintenanceGlobals.sequence, 1); assert.equal(panel.oldMoney, 2200); assert.deepEqual(refreshes, [1, 2]);
            const bridge = s.priests().carrier.findContained(technology, 0x40, 82, existing); assert.ok(bridge);
            assert.equal(new DataView(core.pool.slot(bridge).buffer, core.pool.slot(bridge).byteOffset).getUint16(12, true), 12);
            maintenance.run(); assert.equal(countContained(core.pool, finder, technology, 0x40, 0), existing + 1); assert.equal(maintenanceGlobals.sequence, 1);
            s.setSp(1, 2100); core.ownerMode.challenge = true; maintenance.run(); assert.equal(panel.oldMoney, 2200);
            core.ownerMode.challenge = false; maintenance.run(); assert.equal(panel.oldMoney, 2100); assert.equal(maintenanceGlobals.sequence, 1);
            return;
        }
        // 다른 AI·미션 프로세스는 실행하지 않고 실제 사제 경로만 도착까지 진행한다.
        for (let frame = 0; frame < 3000 && core.processes.fromForm(pathForm); frame += 1) {
            const now = begin + frame * 0.025; if (now > arrival + 2) break;
            s.prepareFrame({ game: now, wall: 100 + now - begin, delta: frame ? 0.025 : 0, number: frame }, true); path.runFrame();
        }
        assert.equal(core.processes.fromForm(pathForm), null);
        const retry = core.processes.findEvent(workshop, 6700); assert.ok(retry);
        const retryTime = Math.max(core.processState.now, retry.time) + 0.001;
        s.prepareFrame({ game: retryTime, wall: 200, delta: 0, number: 3001 }, true); retry.runFrame();
        const form = findAttachedProcess(core.pool, workshop, 30), visual = findAttachedProcess(core.pool, workshop, 17);
        assert.ok(form && visual); const construction = core.processes.fromForm(form), drawing = core.processes.fromForm(visual);
        const start = construction.fields.start, end = construction.fields.end;
        assert.equal(end - start, 10); assert.ok(findAttachedProcess(core.pool, workshop, 47));
        s.prepareFrame({ game: start, wall: 200, delta: 0, number: 3001 }, true); construction.runFrame();
        assert.equal(core.pool.slot(workshop)[40] & 1, 1);
        s.prepareFrame({ game: start + 5, wall: 200.5, delta: 5, number: 3002 }, true); construction.runFrame();
        const hp = new DataView(core.pool.slot(workshop).buffer, core.pool.slot(workshop).byteOffset).getUint32(26, true);
        assert.ok(hp > 0 && hp < core.types[85].maxHitPoints);
        s.prepareFrame({ game: end + 0.001, wall: 201, delta: 5, number: 3003 }, true); construction.runFrame();
        assert.equal(core.processes.fromForm(form), null); assert.equal(core.pool.slot(workshop)[40] & 1, 0);
        assert.equal(new DataView(core.pool.slot(workshop).buffer, core.pool.slot(workshop).byteOffset).getUint32(26, true), core.types[85].maxHitPoints);
        assert.equal(findAttachedProcess(core.pool, workshop, 47), 0); drawing.runFrame(); assert.equal(core.processes.fromForm(visual), null);
    } finally { s.dispose(); script.dispose(); }
}

// 기존 검사는 선택한 실제 건설 프로세스만 격리 실행한다.
test('CampaignSession TheWarBegins: 실제 로그인 뒤 사제 메뉴와 커서', () => runWorkshopConstruction(false));
// 전체 Kernel의 프레임에서 같은 워크샾이 자연 완공되는지 확인한다.
test('CampaignSession TheWarBegins: 전체 Kernel의 워크샾 자연 완공', () => runWorkshopConstruction(true));

// 출하된 일반 31미션과 별도 데모 맵의 실제 스크립트가 고른 Fort를 각각 내부 로그인한다.
test('CampaignSession: 출하 미션 32종의 Fort 선택과 내부 로그인', () => {
    const names = [
        'tutorial1', 'tutorial2', 'tutorial3', 'tutorial4', 'tutorial5', 'tutorial6',
        'bc1menu76', 'bc2bridging76', 'bc3acid_bar76', 'bc4bow_rush76', 'bc5walkers76', 'bc6mows76', 'bc7sun_bars76', 'bc8fury76', 'bc9ssun_bars76',
        'thewarbegins', 'masterofwhirligigs', 'savetheisland', 'fragilefortune', 'thunderingpower', 'dissolvedalliance',
        'thenoose', 'rainvsrain', 'runforit', 'guardmyback', 'surrounded', 'breakingthrough', 'totherescue', 'vicious', 'enemyterritory', 'finalconfrontation', 'demostormrages',
    ];
    const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
    const gameData = GameData.build({ files, language: 'english' });
    gameData.configuration.assign('missionSpec="d/{local.1}.english"\nfortSpec="d/{local.1}.fort"\n[END]\n');
    const types = createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText));
    // 각 스크립트와 Session을 사용한 순서대로 반납해 직전 미션의 저장소를 재사용하지 않는다.
    for (const name of names) {
        const script = new MissionScript(gameData, name);
        try {
            assert.equal(script.loaded, true, `${name} 스크립트 누락`);
            const fortName = script.fortName(), input = parseFort(script.readFortImage(fortName), types);
            const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
            const sounds = [];
            const { s } = scene({ missionName: fortName, localLogin, sound: { playOnceAt: (...args) => sounds.push(args) }, ai: { participation: { addChat: () => {}, clearChat: () => {} } } }, input);
            try {
                s.startLocalConnection(); s.pumpLocalConnection(); assert.equal(s.pollLocalConnectionState(), true, name); s.pumpLocalConnection();
                assert.equal(s.localConnectionReady(), true, `${name} / ${fortName}`);
                assert.ok(s.world().objects().length > 0, name);
                const packets = s.localConnectionPackets(); assert.equal(packets[0], 0x27, name); assert.equal(packets.at(-1), 0x6e, name);
            } catch (error) { error.message = `${name} / ${fortName}: ${error.message}`; throw error; } finally { s.dispose(); }
        } finally { script.dispose(); }
    }
});

// 실제 Tutorial1의 BridgeTheGap 전체 Session 지형을 독립 65,536바이트 마스크와 비교한다.
test('CampaignSession Tutorial1: BridgeTheGap 실제 Session 지형', () => {
    const source = loadOriginalForts(archive).find((item) => item.source.toLowerCase() === 'tarc:\\d\\bridgethegap.fort');
    assert.ok(source);
    const input = parseFort(source.bytes, createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText))), sounds = [];
    const { s } = scene({ missionName: 'BridgeTheGap', sound: { playOnceAt: (...args) => sounds.push(args) } }, input);
    try {
        s.load(); const pool = s.core().pool, mask = new Uint8Array(65536).fill(255); let count = 0;
        // 같은 풀의 실제 지면과 edgeFarm에서 현재 영역 번호를 마스크에 쓴다.
        for (const item of s.world().objects()) {
            const raw = pool.slot(item.sid); if (raw[10] !== 97 && raw[10] !== 121) continue;
            const region = new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint16(8, true);
            mask[item.object.y * 256 + item.object.x] = region; count += 1;
        }
        assert.equal(count, 763);
        assert.equal(createHash('sha256').update(mask).digest('hex'), 'e16dd045520434a91d8ba43d078c7a11f56f3b8a87303ab8a6b2fa2496882584');
        const storage = s.world().storage, islands = new DataView(storage.islands.buffer, storage.islands.byteOffset), layout = layoutFort(input, pieceFrameCodes(data.table));
        assert.equal(islands.getUint32(0, true), 1); assert.equal(layout.islands.islands.length, 1);
        // 각 축의 16개 청크에서 실제 섬·방향·영역 레코드·순번을 타입 모델과 대조한다.
        for (let x = 0; x < 16; x += 1) {
            // 같은 열의 모든 행을 순서대로 검사한다.
            for (let y = 0; y < 16; y += 1) {
                const actual = storage.chunks.at(x, y), expected = layout.map.at(x, y);
                // BYTE 방향과 문자 방향을 같은 문자로 정규화한다.
                const side = (value) => typeof value === 'number' ? String.fromCharCode(value) : value;
                assert.deepEqual([actual.island, side(actual.side), Array.from(actual.record), actual.ordinal], [expected.island, side(expected.side), Array.from(expected.record), expected.ordinal], `${x},${y}`);
            }
        }
    } finally { s.dispose(); }
});

// 같은 Tutorial1의 웹 적재 지형과 cpppj 90프레임 월드 원문에서 TYPE·좌표 비트·영역을 비교하고 프레임 차이는 따로 보고한다.
test('CampaignSession Tutorial1: cpppj 오라클의 실제 지형 객체와 영역', (t) => {
    const source = loadOriginalForts(archive).find((item) => item.source.toLowerCase() === 'tarc:\\d\\bridgethegap.fort');
    const input = parseFort(source.bytes, createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)));
    const fixture = path.join(REPO_ROOT, 'webpj', 'tests', 'fixtures', 'cpppj', 'candidate-225553df', 'tutorial1', 'oracle', 'tutorial1', 'load.tsv');
    const lines = fs.readFileSync(fixture, 'utf8').replaceAll('\r\n', '\n').split('\n');
    const slots = new Map(), expected = new Map();
    // cpppj 덤프의 현재 슬롯 이미지를 SID로 찾아 자산 행의 영역 WORD를 함께 읽는다.
    for (const line of lines) {
        const cells = line.split('\t');
        if (cells[0] === 'slot') slots.set(Number(cells[1]), Buffer.from(cells[2], 'hex'));
        if (cells[0] === 'object' && (cells[2] === '97' || cells[2] === '121')) {
            const raw = slots.get(Number(cells[1])); assert.ok(raw);
            const key = `${cells[2]}:${cells[6]}:${cells[7]}:${raw.readUInt16LE(8)}`;
            assert.equal(expected.has(key), false); expected.set(key, Number(cells[5]));
        }
    }
    const { s } = scene({ missionName: 'BridgeTheGap', sound: { playOnceAt: () => {} } }, input);
    try {
        s.load(); const pool = s.core().pool, actual = new Map();
        // 같은 웹 Session의 지면·가장자리 객체를 현재 풀 이미지에서 읽는다.
        for (const item of s.world().objects()) {
            const raw = pool.slot(item.sid); if (raw[10] !== 97 && raw[10] !== 121) continue;
            const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
            const key = `${raw[10]}:${view.getUint32(14, true)}:${view.getUint32(18, true)}:${view.getUint16(8, true)}`;
            assert.equal(actual.has(key), false); actual.set(key, view.getUint32(36, true));
        }
        assert.equal(expected.size, 763); assert.deepEqual([...actual.keys()].sort(), [...expected.keys()].sort());
        const differences = [...actual].filter(([key, frame]) => frame !== expected.get(key));
        t.diagnostic(`지형 프레임 차이 ${differences.length}개; 예: ${differences.slice(0, 3).map(([key, frame]) => `${key} 웹=${frame} cpppj=${expected.get(key)}`).join(', ')}`);
    } finally { s.dispose(); }
});

// 실제 내부 로그인과 Tutorial1 Start 뒤의 지형을 같은 cpppj 관측과 비교한다. 아직 Client 프레임 시계·난수는 완전히 동일하지 않다.
test('CampaignSession Tutorial1: 실제 로그인·Start 뒤 cpppj 지형 프레임 관측', (t) => {
    const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
    const data = GameData.build({ files, language: 'english' });
    data.configuration.assign('missionSpec="d/{local.1}.english"\nfortSpec="d/{local.1}.fort"\n[END]\n');
    const script = new MissionScript(data, 'Tutorial1');
    const input = parseFort(script.readFortImage(script.fortName()), createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)));
    const fixture = path.join(REPO_ROOT, 'webpj', 'tests', 'fixtures', 'cpppj', 'candidate-225553df', 'tutorial1', 'oracle', 'tutorial1', 'load.tsv');
    const expected = new Map();
    // cpppj의 지면·가장자리 TYPE과 좌표 비트로 프레임을 찾는다.
    for (const line of fs.readFileSync(fixture, 'utf8').split('\n')) {
        const cells = line.split('\t');
        if (cells[0] === 'object' && (cells[2] === '97' || cells[2] === '121')) expected.set(`${cells[2]}:${cells[6]}:${cells[7]}`, Number(cells[5]));
    }
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const random = new ClientRandomGlobals(), services = {};
    bindCampaignOwnershipTheme({ configuration: () => data }, services);
    assert.equal(services.ownership.themeMode(), 1);
    const { s } = scene({ missionName: script.fortName(), localLogin, randomGlobals: random, unixSeconds: () => 946684800, sound: { playOnceAt: () => {} }, ownership: services.ownership,
        ai: { participation: { addChat: () => {}, clearChat: () => {} } } }, input);
    try {
        s.startLocalConnection(); s.pumpLocalConnection(); assert.equal(s.pollLocalConnectionState(), true); s.pumpLocalConnection();
        assert.equal(s.localConnectionReady(), true);
        const core = s.core(), pool = core.pool;
        // 현재 지면의 위치별 프레임을 새 표로 수집한다.
        const terrainFrames = () => {
            const result = new Map();
            // 같은 실제 Session의 현재 지면과 가장자리 원문을 읽는다.
            for (const item of s.world().objects()) {
                const raw = pool.slot(item.sid); if (raw[10] !== 97 && raw[10] !== 121) continue;
                const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
                result.set(`${raw[10]}:${view.getUint32(14, true)}:${view.getUint32(18, true)}`, view.getUint32(36, true));
            }
            return result;
        };
        const before = terrainFrames();
        const gate = createMissionFrameGateState(), state = createMissionStartState();
        const effects = { settingsBytes: (_owner, bytes) => bytes.fill(0), gameSeconds: () => 9.2, refreshSp: () => {}, refreshCommandGump: () => {},
            resetCamera: () => {}, randomGeysers: forbidden('예상하지 않은 간헐천') };
        new RawCampaignMissionStartBindings(s, script, gate, state, s.missionStartSettings(), s.missionAiSettings(), effects).start();
        assert.equal(gate.started, 1);
        const actual = terrainFrames();
        assert.equal(expected.size, 763); assert.deepEqual([...actual.keys()].sort(), [...expected.keys()].sort());
        const differences = [...actual].filter(([key, value]) => value !== expected.get(key));
        const changedAtStart = [...actual].filter(([key, value]) => value !== before.get(key)).length;
        const sameCode = differences.filter(([key, value]) => {
            const table = core.frames[Number(key.split(':', 1)[0])].codes;
            const first = table[value], second = table[expected.get(key)];
            return first && second && first.side === second.side && first.variant === second.variant;
        }).length;
        const sameFullCode = differences.filter(([key, value]) => {
            const table = core.frames[Number(key.split(':', 1)[0])].codes;
            const first = table[value], second = table[expected.get(key)];
            return first && second && first.side === second.side && first.variant === second.variant && first.number === second.number && first.flags === second.flags;
        }).length;
        const interior = [...actual].filter(([key, value]) => {
            const code = core.frames[Number(key.split(':', 1)[0])].codes[value];
            return code?.side === 0x41 && code.variant === 0x41;
        });
        assert.equal(interior.length, 613);
        assert.equal(interior.filter(([key, value]) => value !== expected.get(key)).length, 0);
        // 차이가 난 두 프레임이 같은 방향·변형의 현재 원소 후보 범위에 들어가는지 검사한다.
        const candidateMismatches = differences.filter(([key, value]) => {
            const table = core.frames[Number(key.split(':', 1)[0])];
            const code = table.codes[value];
            if (!code) return true;
            const { candidates } = terrainFrameCandidates(table, String.fromCharCode(code.side), String.fromCharCode(code.variant));
            const quarter = Math.trunc(candidates.length / 4);
            const low = quarter * 2 + 1, high = quarter * 3;
            if (high <= low) return !candidates.includes(value) || !candidates.includes(expected.get(key));
            const eligible = candidates.slice(low, high);
            return !eligible.includes(value) || !eligible.includes(expected.get(key));
        });
        t.diagnostic(`서로 같은 원소 후보 범위 밖의 프레임 차이 ${candidateMismatches.length}개`);
        assert.deepEqual(candidateMismatches, []);
        const deltas = new Map();
        // 같은 위치에서 cpppj 프레임과 웹 프레임의 차이를 집계한다.
        for (const [key, value] of differences) {
            const delta = expected.get(key) - value;
            deltas.set(delta, (deltas.get(delta) ?? 0) + 1);
        }
        const commonDeltas = [...deltas].sort((first, second) => second[1] - first[1]).slice(0, 5);
        const temples = s.world().objects().filter(({ object }) => object.type === 123).map(({ sid, object }) => ({ sid, owner: object.owner, theme: core.types[object.type].theme }));
        t.diagnostic(`로그인·Start 뒤 지형 프레임 차이 ${differences.length}개, Start 중 변경 ${changedAtStart}개, 방향·변형 코드 일치 ${sameCode}개, 전체 코드 일치 ${sameFullCode}개, 난수 game=${random.game.state} crt=${random.crt.state}`);
        t.diagnostic(`cpppj−웹 프레임 차이 상위: ${JSON.stringify(commonDeltas)}`);
        t.diagnostic(`웹 TYPE 123 객체: ${JSON.stringify(temples)}`);
    } finally { s.dispose(); script.dispose(); }
});

// 같은 Client가 소유한 실제 설정을 매 호출 읽고, 키 누락의 기본 1과 부호 없는 원문 해석을 보존한다.
test('CampaignClient 지역 테마: 실제 설정의 기본값과 현재 변경 조회', () => {
    const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
    const data = GameData.build({ files, language: 'english' }); data.configuration.clear();
    const services = { ownership: { marker: 7 } }; let current = data;
    bindCampaignOwnershipTheme({ configuration: () => current }, services);
    assert.equal(services.ownership.marker, 7); assert.equal(services.ownership.themeMode(), 1);
    data.set('theammode', '0'); assert.equal(services.ownership.themeMode(), 0);
    data.set('theammode', '-1'); assert.equal(services.ownership.themeMode(), 0xffffffff);
    data.set('theammode', 'not-a-number'); assert.equal(services.ownership.themeMode(), 0);
    current = GameData.build({ files, language: 'english' }); current.configuration.clear();
    assert.equal(services.ownership.themeMode(), 1);
});

// 외곽 등록은 설치 전에 닫고 Load 뒤 같은 Session 연구 본체만 분배기에 연결한다.
test('CampaignSession TheWarBegins: 설치된 연구 수신 등록', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        assert.throws(() => s.registerFactoryResearchCommands(dispatch), /미설치/); s.load(); s.registerFactoryResearchCommands(dispatch);
        const entry = dispatch.registration(0x58); assert.equal(typeof entry.receive, 'function'); assert.equal(entry.length, 16); assert.equal(entry.version, 1);
    } finally { s.dispose(); }
    assert.throws(() => s.registerFactoryResearchCommands(dispatch), /반납/);
});

// 건설 등록은 같은 Session의 실제 SP와 안내를 사용하며 비활성 정기 소득은 가산하지 않는다.
test('CampaignSession TheWarBegins: 건설 수신과 실제 SP 통지', () => {
    const notices = [], { s } = scene({ localLogin: { status: (...values) => notices.push(values) } });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        assert.throws(() => s.registerConstructionCommands(dispatch), /미설치/); s.load(); s.registerConstructionCommands(dispatch); s.setSp(1, 100);
        // 원본의 건설·통지·상태·회수·승천·거부·SP 등록이 같은 표에 있다.
        for (const type of [0x3e, 0x3f, 0x37, 0x54, 0x51, 0x2f, 0x6c]) assert.equal(typeof dispatch.registration(type).receive, 'function');
        const packet = Uint8Array.of(1, 0x6c, 11, 0, 1, 1, 0, 50, 0, 0, 0);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true); assert.equal(s.sp(1), 150); assert.deepEqual(notices, [[4, 1, 50]]);
        s.setSp(2, 100); packet[5] = 2; assert.equal(dispatch.dispatch(new PacketConnection({ sender: 2 }), packet), true);
        assert.equal(s.sp(1), 200); assert.equal(s.sp(2), 50); assert.deepEqual(notices[1], [4, 2, 50]);
        packet[6] = 2; assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true); assert.equal(s.sp(1), 200); assert.equal(notices.length, 2);
    } finally { s.dispose(); }
    assert.throws(() => s.registerConstructionCommands(dispatch), /반납/);
});

// 직접 수신 등록은 실제 Session의 Player와 현재 Tell 장치를 사용한다.
test('CampaignSession TheWarBegins: 동맹 요청 직접 수신', () => {
    const records = new ClientPlayerRecords(), tells = [], { s } = scene({ playerRecords: records, factoryTell: (text) => tells.push(text) });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        assert.throws(() => s.registerAllianceNegotiationCommands(dispatch), /미설치/); s.load(); s.registerAllianceNegotiationCommands(dispatch);
        // 원본 세 종류는 직접 수신과 6BYTE 길이를 공유한다.
        for (const type of [0x77, 0x79, 0x6f]) { const entry = dispatch.registration(type); assert.equal(typeof entry.directReceive, 'function'); assert.equal(entry.length, 6); }
        const players = records.records(); players.set(Buffer.from('Bob\0'), 2 * 180 + 12); new DataView(players.buffer, players.byteOffset, players.byteLength).setUint32(2 * 180 + 44, 123, true);
        dispatch.invokeDirect(0x77, 2, null, Uint8Array.of(1, 0x77, 6, 0, 2, 1)); assert.deepEqual(tells, ['AllianceRequested(~r,Bob,2)']);
    } finally { s.dispose(); }
    assert.throws(() => s.registerAllianceNegotiationCommands(dispatch), /반납/);
});

// 지연 GameWorld는 같은 Session·카메라·표시기를 소유하고 실제 로컬 로그인을 준비한다.
test('CampaignGameWorld TheWarBegins: 지연 생성과 실제 로그인 준비', () => {
    const gameplay = new ClientGameplayGlobals(), queue = new InputQueue(), commits = [], views = [], dirty = [], sounds = [];
    const local = new ClientLocalStateGlobals(), source = new ClientTimeSource();
    source.enableFixed({ frameMilliseconds: 25 }); const clock = new ClientFrameClock(source, local.gameTicks());
    // 원본 Client처럼 각 프레임에서 먼저 고정 시각을 전진시킨다.
    for (let frame = 0; frame < 5; frame += 1) clock.captureFrame();
    let worldPaused = false, frameRequests = 0;
    gameplay.camera().initializeNativeRenderer(640, 480, 256, { value: 0 }, { value: 0 });
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const services = {
        gameplayGlobals: gameplay, localStateGlobals: local, localLogin, unixSeconds: () => 1700000000, soundNames: new SoundList(), carrierRequest: forbidden('전송'),
        frameTime: () => { frameRequests += 1; return clock.time(); }, paused: () => worldPaused,
        deletion: { selected: () => 0 }, install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 0 }, assets: { postPop: { playImpactSound: () => {} }, queueCommand: (...args) => queue.pushCommand(...args) },
        sound: { wallSeconds: () => 0, play: (...args) => { sounds.push(args); return 1; }, playOnceAt: () => {}, playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false },
        construction: { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, refresh: () => {}, negativeQuantity: () => {}, boundsAssertion: () => {} }, // 전투 자원 프레임·간헐천 배치의 Config·벽시각·표시·진단 장치(E1232)
        missionOutcome: { demo: () => 0 }, player: { log: () => {} }, ai: { assertion: forbidden('AI 진단'), participation: { addChat: () => {}, clearChat: () => {} } },
        surfaceDisplay: { suppressed: () => false, invalidate: (...args) => dirty.push(args) }, soundViewChanged: (view) => views.push({ ...view }),
        cameraCommit: (context) => { commits.push(context); const pixels = context.camera.target().pixels; context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); },
    };
    assert.throws(() => new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', services, { x: 0, y: 480 }), /화면 크기/);
    assert.throws(() => new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', { ...services, localLogin: null }, { x: 640, y: 480 }), /지연 로그인 장치/);
    assert.equal(gameplay.borrowed(), false);
    const world = new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', services, { x: 640, y: 480 });
    let oldCarrier;
    try {
        const session = world.session(); assert.equal(gameplay.requireSession(), session); assert.equal(world.cameraGlobals(), gameplay.camera());
        assert.ok(world.factoryDisplay() instanceof RawCampaignFactoryDisplay); assert.equal(session.loaded, false); assert.equal(world.connecting, false);
        assert.deepEqual(world.mapView(), { left: 0, top: 28, right: 640, bottom: 480 });
        // 실제 앱 외곽의 미연결 효과도 같은 현재 Pool/SID/TYPE로 진단하고 객체는 기존 삭제기로 반납한다(CP1447, E1731).
        {
            const core = session.core(), sid = session.world().create(108, 2), free = core.pool.freeCount;
            try {
                assert.throws(() => core.forms.hooks().emit({ sid, flags: 0, effect: 'unbound-effect' }), new RegExp(`GameWorld의 다른 파생 삭제 효과 미연결: effect=unbound-effect sid=${sid} type=108$`, 'u'));
                assert.equal(core.pool.freeCount, free); assert.equal(core.pool.slot(sid)[11] & 1, 0);
            } finally { session.world().destroy(sid, 0x10); }
            assert.equal(core.pool.freeCount, free + 1);
        }
        // 아직 로그인하지 않은 같은 World도 창 크기 변경에 현재 표면을 갱신할 수 있다.
        world.resize(800, 600); assert.deepEqual(world.mapView(), { left: 0, top: 28, right: 800, bottom: 600 });
        world.resize(640, 480); views.length = 0; dirty.length = 0; world.takeChanged();
        assert.equal(world.completeLocalConnection(), false); assert.deepEqual(world.objects(), []);
        assert.throws(() => session.makeCarrierInput(), /설치 전/);
        assert.throws(() => world.clearSelection(), /미설치/); assert.throws(() => world.bindUserSelection(), /설치 전/);
        const palette = new Uint8Array(1024); palette.set([255, 255, 255, 0], 8); palette.set([0, 255, 255, 0], 12);
        const expectedPalette = palette.slice(), factoryPalettes = [], factory = world.factoryDisplay(), factorySetPalette = factory.setPalette.bind(factory);
        factory.setPalette = (...args) => { factoryPalettes.push(args[0].slice()); factorySetPalette(...args); };
        world.setPalette(palette); assert.deepEqual(factoryPalettes, [expectedPalette]); palette.fill(0);
        assert.equal(world.takeChanged(), true); assert.equal(world.takeChanged(), false);
        world.startLocalConnection(); assert.equal(world.connecting, true); assert.equal(world.completeLocalConnection(), false);
        world.runFrame(); world.prepareKernelFrame(); world.finishKernelFrame(); world.step(-1); assert.equal(frameRequests, 0);
        // 로그인 전에는 생성하지 않지만 보충 기한을 예약한다. connecting으로 호출을 막으면 bc7에서 로그인 직후 간헐천이 하나 늘어난다.
        const pendingAux = gameplay.gameAux(); pendingAux.ordinaryGeysers = 0; pendingAux.secondaryGeyserDeadline = 0;
        world.runBattleResources(); assert.ok(pendingAux.secondaryGeyserDeadline > 0);
        const reservedDeadline = pendingAux.secondaryGeyserDeadline; world.runBattleResources(); assert.equal(pendingAux.secondaryGeyserDeadline, reservedDeadline);
        session.pumpLocalConnection(); session.pollLocalConnectionState(); session.pumpLocalConnection();
        assert.equal(session.localConnectionReady(), true); assert.equal(session.loaded, true); assert.ok(session.world().objects().length > 1000);
        const cursor = session.cursor(), cursorPalettes = [], cursorSetPalette = cursor.setPalette.bind(cursor);
        cursor.setPalette = (...args) => { cursorPalettes.push(args[0].slice()); cursorSetPalette(...args); };
        assert.equal(world.completeLocalConnection(), true); assert.equal(world.connecting, false); assert.equal(world.completeLocalConnection(), false);
        const frameVisits = [], core = session.core(), probe = core.kernel.add({ runFrame: () => frameVisits.push(core.processState.now) });
        // 다리 붕괴 검사(원본 RunClientBridgeDecay)는 원문 위치(미니맵·Gump 정리 앞)에서 runBridgeDecay 가 정확히 한 번 부르고 Kernel 준비는 부르지 않는다. (2026-11-22 WB04-E1230, 2026-11-23 WB04-E1266: 호출을 분리)
        const decayCalls = [], decayOriginal = session.scanBridgeDecay.bind(session); session.scanBridgeDecay = (time, paused) => { decayCalls.push([time.game, paused]); decayOriginal(time, paused); };
        world.runBridgeDecay(); assert.deepEqual(decayCalls, [[0.125, false]]);
        world.prepareKernelFrame(); assert.equal(core.processState.now, 0.125); assert.deepEqual(frameVisits, []);
        assert.deepEqual(decayCalls, [[0.125, false]]); delete session.scanBridgeDecay;
        core.kernel.runFrame(); world.finishKernelFrame(); assert.deepEqual(frameVisits, [0.125]);
        // 실제 공유 Client 시계를 다음 125ms까지 전진시킨다.
        for (let frame = 0; frame < 5; frame += 1) clock.captureFrame();
        worldPaused = true; world.runFrame(); assert.deepEqual(frameVisits, [0.125]);
        worldPaused = false; world.runFrame(); assert.deepEqual(frameVisits, [0.125, 0.25]); core.kernel.remove(probe);
        // 전투 자원 프레임(원문 PollBattleResources): 일반 간헐천 모드(기본 1)에서는 아무 일도 없고, 보충 모드(0)에서는 30초 주기로 부족할 때 간헐천 하나를 더한다. (2026-11-22 WB04-E1232)
        const aux = gameplay.gameAux(), geyserCount = () => session.world().objects().filter(({ object }) => object.type === aux.geyserType).length;
        const geyserSids = session.world().objects().filter(({ object }) => object.type === aux.geyserType).map(({ sid }) => sid); assert.ok(geyserSids.length > 10);
        // 간헐천 10개를 삭제해 보충 조건을 만든다.
        for (const sid of geyserSids.slice(0, 10)) session.world().destroy(sid, 0);
        const reduced = geyserCount(); aux.ordinaryGeysers = 1; aux.secondaryGeyserDeadline = 0; world.runBattleResources(); assert.equal(geyserCount(), reduced);
        aux.ordinaryGeysers = 0; world.runBattleResources(); assert.equal(geyserCount(), reduced + 1); assert.ok(aux.secondaryGeyserDeadline >= core.processState.now + 30);
        world.runBattleResources(); assert.equal(geyserCount(), reduced + 1);
        world.finishKernelFrame(); // 보충된 간헐천이 객체 보기에도 반영된다.
        assert.throws(() => world.step(-1), /시간차 범위/); assert.throws(() => world.step(NaN), /시간차 범위/);
        assert.deepEqual(cursorPalettes, [expectedPalette]);
        const named = buildPaletteColorTable(cursorDisplayLogicalPalette(expectedPalette)); assert.deepEqual([...cursor.display.textColors()], [named.basic[7], named.basic[5]]);
        world.setPalette(expectedPalette); assert.equal(cursorPalettes.length, 2); assert.deepEqual(cursorPalettes[1], expectedPalette); assert.equal(factoryPalettes.length, 2);
        const rawObjects = session.world().objects(), viewsNow = world.objects(); assert.equal(viewsNow.length, rawObjects.length);
        const priest = rawObjects.find(({ object }) => object.type === 158 && object.owner === 1); assert.ok(priest);
        const priestView = viewsNow.find((entry) => entry.id === priest.sid), hp = session.hitPoints();
        assert.deepEqual([priestView.x, priestView.y, priestView.frame, priestView.initialFrame], [priest.object.x, priest.object.y, Math.max(priest.object.frame, 0), Math.max(priest.object.frame, 0)]);
        assert.equal(priestView.mobile, true); assert.equal(priestView.maxHitPoints, hp.maxHitPoints(priest.sid));
        const highlights = [], selection = world.bindUserSelection({ paused: () => 0, dump: () => {}, highlight: (mode) => highlights.push(mode), assertion: forbidden('선택 진단'), previewAssertion: forbidden('미리보기 진단') });
        assert.throws(() => world.bindUserSelection(), /새 수명/);
        assert.equal(selection.select(priest.sid, 0, 0), priest.sid); assert.equal(world.selected(), priest.sid);
        world.refreshCampaignObjects(); assert.equal(world.selected(), priest.sid); world.resetSelection(); assert.equal(world.selected(), 0);
        gameplay.selection.selected = 0x10001; world.refreshCampaignObjects(); assert.equal(world.selected(), 0);
        gameplay.selection.selected = priest.sid; world.clearSelection(); assert.equal(world.selected(), 0); assert.deepEqual(highlights.slice(-2), [0, 0]);
        gameplay.selection.selected = priest.sid; session.core().surfaces.hooks().emit({ effect: 'clearSelection', sid: priest.sid });
        assert.equal(world.selected(), 0); assert.equal(highlights.at(-1), 0);
        const raw = session.core().pool.physical(priest.sid), bytes = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), oldHp = bytes.getInt32(26, true);
        const oldX = bytes.getFloat32(14, true), oldFrame = bytes.getInt32(36, true);
        try {
            bytes.setInt32(26, 17, true); bytes.setFloat32(14, 45.75, true); bytes.setInt32(36, -1, true); world.refreshCampaignObjects();
            const updated = world.objects().find((entry) => entry.id === priest.sid);
            assert.deepEqual([updated.hitPoints, updated.x, updated.cell.x, updated.frame, updated.initialFrame], [17, 45.75, 45, 0, 0]);
            const copy = world.objects(); copy[0].cell.x = -99; copy.length = 0; assert.notEqual(world.objects()[0].cell.x, -99); assert.ok(world.objects().length > 0);
        } finally { bytes.setInt32(26, oldHp, true); bytes.setFloat32(14, oldX, true); bytes.setInt32(36, oldFrame, true); }
        assert.ok(commits.length > 0); assert.equal(commits[0].camera, gameplay.camera()); assert.ok(views.length > 0); assert.ok(dirty.length > 0);
        assert.deepEqual([views[0].left, views[0].top, views[0].right, views[0].bottom], [0, 28, 640, 480]);
        const pixels = gameplay.camera().rendererView().pixels, sprites = world.factoryDisplay().sprites(world.mapView(), pixels.x, pixels.y, session.localOwner());
        assert.ok(sprites.length > 0); assert.ok(sprites.every((sprite) => typeof sprite.procedure.draw === 'function'));
        assert.equal(world.takeChanged(), true); assert.equal(world.takeChanged(), false); assert.throws(() => world.startLocalConnection(), /새 수명/);
        const cursors = [], carrier = session.makeCarrierInput({ multiple: () => 0, selectCursor: (number) => cursors.push(number), assertion: forbidden('운반 입력 진단') }); oldCarrier = carrier;
        carrier.highlight(priest.sid, { x: 90, y: 108 }, 0); carrier.highlight(priest.sid, { x: 90, y: 108 }, 1); assert.deepEqual(cursors, [0x12, 0x12]);
        assert.equal(selection.select(priest.sid, 0, 0), priest.sid); const packets = session.localConnectionPackets();
        carrier.commit(priest.sid, { x: 90, y: 108 }); assert.equal(world.selected(), 0); assert.ok(sounds.length > 0); session.pumpLocalConnection();
        assert.equal(session.localConnectionPackets().length, packets.length + 1); assert.equal(session.localConnectionPackets().at(-1), 0x40);
        // 실제 로그인된 World의 크기 변경은 현재·대기 카메라를 보존하고 한계와 표면 보기를 새로 공개한다.
        world.takeChanged(); const camera = gameplay.camera(), target = [...camera.target().pixels], viewBefore = camera.rendererView().bytes.slice(), snapshot = camera.snapshot().bytes.slice();
        const previousViewCount = views.length, cells = gameplay.worldCells().value;
        world.resize(1024, 768);
        assert.deepEqual(world.mapView(), { left: 0, top: 28, right: 1024, bottom: 768 });
        assert.deepEqual([...camera.target().pixels], target); assert.deepEqual(camera.rendererView().bytes, viewBefore); assert.deepEqual(camera.snapshot().bytes, snapshot);
        assert.deepEqual([...camera.target().limits], [16 * cells - 1024, 11 * cells - 768]);
        assert.equal(views.length, previousViewCount + 1); assert.deepEqual([views.at(-1).right, views.at(-1).bottom], [1024, 768]);
        assert.equal(world.takeChanged(), true); world.resize(1024, 768); assert.equal(views.length, previousViewCount + 2); assert.equal(world.takeChanged(), false);
        assert.throws(() => world.resize(0, 768), /화면 정수 크기/); assert.throws(() => world.resize(1024.5, 768), /화면 정수 크기/);
    } finally { world.dispose(); }
    assert.equal(gameplay.borrowed(), false); assert.throws(() => world.session(), /반납/);
    assert.throws(() => oldCarrier.highlight(5, { x: 90, y: 108 }, 1), /반납/);
});

// 실제 로그인된 GameWorld와 같은 Session에 Client Start 장치를 연결한다.
test('CampaignGameWorld TheWarBegins: 실제 Client Start 효과와 미션 시작', () => {
    const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
    const gameData = GameData.build({ files, language: 'english' });
    gameData.configuration.assign('missionSpec="d/{local.1}.english"\nfortSpec="d/{local.1}.fort"\n[END]\n');
    const script = new MissionScript(gameData, 'TheWarBegins'), gameplay = new ClientGameplayGlobals(), queue = new InputQueue(), events = [];
    gameplay.camera().initializeNativeRenderer(1024, 768, 256, { value: 0 }, { value: 0 });
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const services = { gameplayGlobals: gameplay, localLogin, unixSeconds: () => 1700000000, soundNames: new SoundList(), carrierRequest: forbidden('전송'),
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 0 }, assets: { postPop: { playImpactSound: () => {} }, queueCommand: (...args) => queue.pushCommand(...args) },
        sound: { wallSeconds: () => 100, play: () => 1, playOnceAt: () => {}, playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false },
        missionOutcome: { demo: () => 0 }, player: { log: () => {} }, ai: { assertion: forbidden('AI 진단'), allocationBytes: (bytes) => bytes.fill(0xa7), defaultName: () => 'AI', participation: { addChat: () => {}, clearChat: () => {} } },
        surfaceDisplay: { suppressed: () => false, invalidate: () => {} }, cameraCommit: (context) => { const pixels = context.camera.target().pixels; context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); events.push('camera'); } };
    const world = new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', services, { x: 1024, y: 768 });
    try {
        const session = world.session(); world.startLocalConnection(); session.pumpLocalConnection(); session.pollLocalConnectionState(); session.pumpLocalConnection(); assert.equal(world.completeLocalConnection(), true);
        const beforeCameras = events.length, time = { game: 123.5 }, client = { time: () => time, renderer: () => ({ invalidateAll: () => events.push('renderer') }), menu: () => ({ refreshStormPower: () => events.push('budget') }) };
        const effects = makeCampaignMissionStartEffects(client, world, () => events.push('gump')), gate = createMissionFrameGateState(), state = createMissionStartState();
        new RawCampaignMissionStartBindings(session, script, gate, state, session.missionStartSettings(), session.missionAiSettings(), effects).start();
        assert.equal(session.sp(1), 3000); assert.equal(gate.started, 1); assert.equal(gate.startSeconds, 123.5); assert.equal(state.sequence, 1);
        assert.deepEqual(events.slice(beforeCameras, beforeCameras + 2), ['budget', 'gump']); assert.ok(events.length > beforeCameras + 2);
    } finally { world.dispose(); script.dispose(); }
});

// 실제 World 입력은 같은 카메라·선택·운반 요청을 조립한다.
test('CampaignGameWorld TheWarBegins: 선택 강조와 미니맵 이동', () => {
    const gameplay = new ClientGameplayGlobals(), queue = new InputQueue(), cursors = [], traces = []; let worldPaused = false;
    let initialCancels = 0; cancelClientStateCursor(gameplay, () => { initialCancels += 1; }); assert.equal(initialCancels, 1);
    assert.throws(() => cancelClientStateCursor(gameplay), /외부 장치 누락/);
    gameplay.camera().initializeNativeRenderer(640, 480, 256, { value: 0 }, { value: 0 });
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const services = {
        gameplayGlobals: gameplay, localLogin, unixSeconds: () => 1700000000, soundNames: new SoundList(), carrierRequest: forbidden('전송'), paused: () => worldPaused,
        install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {} },
        ownership: { refreshProduction: () => {}, themeMode: () => 0 }, assets: { postPop: { playImpactSound: () => {} }, queueCommand: (...args) => queue.pushCommand(...args) },
        sound: { wallSeconds: () => 0, play: () => {}, playOnceAt: () => {}, playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false },
        missionOutcome: { demo: () => 0 }, player: { log: () => {} }, ai: { assertion: forbidden('AI 진단'), participation: { addChat: () => {}, clearChat: () => {} } },
        surfaceDisplay: { suppressed: () => false, invalidate: () => {} }, traceObject: (sid) => traces.push(sid),
        cameraCommit: (context) => { const pixels = context.camera.target().pixels; context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); },
    };
    const world = new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', services, { x: 640, y: 480 });
    try {
        const session = world.session(); assert.throws(() => world.select(1), /미설치/); assert.throws(() => world.bindUserInput(), /설치 전/);
        assert.throws(() => session.cancelCursorForState(), /커서 실행기 미설치/);
        cancelClientStateCursor(gameplay, () => { initialCancels += 1; }); assert.equal(initialCancels, 2);
        assert.throws(() => world.openSelectionMenu(1, {}, false, () => 0), /미설치/); assert.doesNotThrow(() => world.updateMovementCursor());
        world.startLocalConnection(); session.pumpLocalConnection(); session.pollLocalConnectionState(); session.pumpLocalConnection(); assert.equal(world.completeLocalConnection(), true);
        const priest = session.world().objects().find(({ object }) => object.type === 158 && object.owner === 1); assert.ok(priest);
        const cameraPixels = gameplay.camera().snapshot().pixels, screen = projectCameraCoordinates(cameraPixels.x, cameraPixels.y, priest.object.x, priest.object.y);
        let hideReads = 0; world.bindHideBuildings(() => { hideReads += 1; return 0; });
        assert.equal(world.pick(-1, -1), 0); worldPaused = true; assert.equal(world.pick(screen[0], screen[1]), 0); worldPaused = false;
        const display = world.factoryDisplay(), originalHit = display.hit; let hitCalls = 0;
        try {
            display.hit = function (...args) { hitCalls += 1; return originalHit.apply(this, args); };
            assert.equal(world.pick(screen[0] - 16, screen[1] - 11), priest.sid); assert.ok(hideReads > 0); assert.ok(hitCalls > 0);
        } finally { display.hit = originalHit; }
        const origin = gameplay.camera().snapshot().world;
        gameplay.selection.mouse.x = Math.round((90 - origin.x) * 16 - 16); gameplay.selection.mouse.y = Math.round((108 - origin.y) * 11 - 11);
        bindCampaignUserInputServices({ paused: () => worldPaused, traceObject: (sid) => traces.push(sid), drawNativePathMarker: forbidden('이동 진단 표시'), presentNativeCursorClear: forbidden('커서 즉시 출력') },
            world, (number) => cursors.push(number), forbidden('희생 Tell'));
        assert.throws(() => world.bindUserInput(), /새 수명/);
        // 메뉴 앞 선택은 이동 강조를 켜지 않으며 기본 호출은 기존 이동 강조5와 커서0x12를 유지한다.
        world.select(priest.sid, 0); assert.equal(world.selected(), priest.sid); assert.equal(gameplay.selection.mode, 0);
        world.select(priest.sid); assert.equal(world.selected(), priest.sid); assert.equal(gameplay.selection.mode, 5); assert.equal(cursors.at(-1), 0x12);
        const count = cursors.length; world.updateMovementCursor(); assert.equal(cursors.length, count + 1); assert.equal(cursors.at(-1), 0x12);
        let paused = false, pauseReads = 0; const keyQueue = new InputQueue();
        const currentMouse = { ...gameplay.selection.mouse }, reads = [], input = new CampaignUserInput(world, { readInt: (name, current) => { reads.push([name, current]); return { value: name === 'cursorSnapToGrid' ? 1 : -1 }; } }, { paused: () => { pauseReads += 1; return paused; }, queue: keyQueue });
        const beforeOutside = cursors.length; input.updateCursor({ code: InputCode.outside, x: 4, y: 7 }); assert.deepEqual(gameplay.selection.mouse, { x: 4, y: 7 }); assert.equal(cursors.length, beforeOutside); assert.deepEqual(reads, []);
        input.updateCursor({ code: 0, ...currentMouse }); assert.equal(cursors.length, beforeOutside + 1); assert.equal(cursors.at(-1), 0x12); assert.deepEqual(reads, []);
        const cursor = session.cursor(), drop = session.cursorDropSettings(), update = cursor.update, calls = [];
        try {
            drop.lockDepth = 0; cursor.update = (x, y) => calls.push([x, y]); input.updateCursor({ code: 0, x: 25, y: 35 });
            assert.deepEqual(reads, [['cursorSnapToGrid', 0], ['cursorShowCannotPlace', 0]]); assert.equal(cursor.snapToGrid.value, 1); assert.equal(cursor.placement.placementFlags, 0xffffffff); assert.deepEqual(calls, [[25, 35]]);
        } finally { drop.lockDepth = 1; cursor.update = update; gameplay.selection.mouse.x = currentMouse.x; gameplay.selection.mouse.y = currentMouse.y; }
        reads.length = 0; input.event({ code: (InputCode.release | 0x71) >>> 0, x: 0, y: 0 }); assert.equal(pauseReads, 0); assert.deepEqual(reads, []);
        paused = true; input.event({ code: 0x71, x: 0, y: 0 }); assert.equal(pauseReads, 1); assert.deepEqual(reads, []); paused = false;
        const handleInput = cursor.handleInput, handled = []; gameplay.cursorGlobals().rotationMode().value = 0x80000000;
        try {
            cursor.handleInput = (event, mode) => { handled.push([event.code, mode]); return true; }; input.event({ code: 0x71, x: 0, y: 0 });
            assert.deepEqual(handled, [[0x71, 0x80000000]]); assert.equal(keyQueue.empty, true);
        } finally { cursor.handleInput = handleInput; }
        input.event({ code: 0x71, x: 0, y: 0 }); assert.deepEqual(keyQueue.pop(false), { code: 0x020000f4, x: 0, y: 0 });
        input.event({ code: 0x68, x: 0, y: 0 }); assert.deepEqual(keyQueue.pop(false), { code: 0x020000ae, x: 0, y: 0 });
        // Shift 빈 지점은 현재 선택을 유지하고 일반 클릭은 큐 통지 뒤 실제 운반 패킷을 보낸다.
        input.event({ code: (InputCode.leftButton | InputCode.shift) >>> 0, x: -1, y: -1 }); assert.equal(world.selected(), priest.sid);
        const beforeClick = session.localConnectionPackets();
        input.event({ code: InputCode.leftButton, ...currentMouse });
        assert.deepEqual(keyQueue.pop(false), { code: 0x02000044, x: 90, y: 108 });
        session.pumpLocalConnection(); assert.equal(session.localConnectionPackets().length, beforeClick.length + 1); assert.equal(session.localConnectionPackets().at(-1), 0x40);
        assert.equal(world.selected(), 0); world.select(priest.sid);
        assert.equal(input.event({ code: InputCode.rightButton, x: 0, y: 0 }), null); assert.equal(world.selected(), 0); assert.equal(world.inputMode(), 0);
        assert.equal(input.event({ code: InputCode.rightButton, x: screen[0] - 16, y: screen[1] - 11 }), priest.sid); assert.equal(world.selected(), 0);
        assert.equal(input.event({ code: InputCode.rightButton, x: -1, y: -1 }), null);
        input.event({ code: InputCode.leftButton, x: screen[0] - 16, y: screen[1] - 11 }); assert.equal(world.selected(), priest.sid);
        input.event({ code: InputCode.rightButton, x: 0, y: 0 }); gameplay.player.special = 1;
        input.event({ code: (InputCode.leftButton | InputCode.control) >>> 0, x: screen[0] - 16, y: screen[1] - 11 });
        assert.equal(world.selected(), priest.sid); assert.ok(traces.includes(priest.sid)); gameplay.player.special = 0;
        const event = { button: 2 }, menus = []; assert.equal(world.openSelectionMenu(priest.sid, event, false, (sid, current) => { menus.push([sid, current]); return 37; }), 37);
        assert.deepEqual(menus, [[priest.sid, event]]); assert.equal(world.selected(), priest.sid);
        cursor.setEffects({ lifecycle: { highlight: (value) => world.highlight(value), selectCursor: () => {}, closePopups: () => {},
            translate: (text) => text, measure: (text) => [text.length * 8, 16], mouse: () => currentMouse },
        placement: { gumpAt: () => 0, invalidate: () => {} },
        drop: { showSp: () => {}, battleRefresh: () => {}, refresh: () => {}, closeGump: () => {} },
        send: (target, packet) => session.sendLocalPacket(target, packet) });
        session.setSp(1, 3000); session.addTechnology(1, session.core().types[85].name);
        assert.equal(session.makePriestMenu({ tell: (message) => { throw new Error(message); } }).selectBuild(85, priest.sid), true);
        const preview = drop.preview, previewParts = cursor.lifecycle.previews.slice(), beforeCancel = session.localConnectionPackets();
        assert.ok(preview); assert.equal(drop.lockDepth, 0); assert.ok(cursor.lifecycle.previewCount > 0);
        input.event({ code: 0x70, x: 0, y: 0 });
        assert.equal(drop.preview, 0); assert.equal(drop.lockDepth, 1); assert.ok(session.core().pool.slot(preview)[11] & 1);
        // 임시 조각과 그 표시를 반환하고 비용이나 패킷은 만들지 않는다.
        for (const sid of previewParts) if (sid) assert.ok(session.core().pool.slot(sid)[11] & 1);
        assert.equal(session.sp(1), 3000); assert.deepEqual(session.localConnectionPackets(), beforeCancel);
        assert.equal(world.selected(), priest.sid); assert.equal(gameplay.selection.priestSelections, 1);
        input.event({ code: 0x72, x: 0, y: 0 }); assert.deepEqual(keyQueue.pop(false), { code: 0x020000b8, x: 1, y: 1 });
        assert.equal(session.makePriestMenu({ tell: forbidden('건설 실패 안내') }).selectBuild(85, priest.sid), true);
        const statePreview = drop.preview; assert.ok(statePreview); cancelClientStateCursor(gameplay, forbidden('설치된 커서 대체'));
        assert.equal(drop.preview, 0); assert.ok(session.core().pool.slot(statePreview)[11] & 1);
        const core = session.core(), localMovers = session.world().objects().filter(({ object }) => object.owner === 1 && (core.types[object.type].flags2 & 0x30000));
        assert.ok(localMovers.length > 0); assert.ok(localMovers.every(({ object }) => object.type === 158));
        input.event({ code: 0x6e, x: 0, y: 0 }); assert.equal(world.selected(), priest.sid);
        const before = session.localConnectionPackets(); world.moveFromMinimap(90, 108); session.pumpLocalConnection();
        assert.equal(world.selected(), 0); assert.equal(gameplay.selection.mode, 0); assert.equal(cursors.at(-1), 1);
        const after = cursors.length; world.updateMovementCursor(); assert.equal(cursors.length, after);
        assert.equal(session.localConnectionPackets().length, before.length + 1); assert.equal(session.localConnectionPackets().at(-1), 0x40);
    } finally { world.dispose(); }
    assert.equal(gameplay.borrowed(), false); assert.throws(() => world.highlight(0), /반납/);
});

// 실제 로그인된 World 입력부터 같은 Kernel의 자연 도착까지 세 운반 유닛을 검증한다.
test('CampaignGameWorld TheWarBegins: 세 운반 유닛의 선택·호버·클릭과 자연 이동', () => {
    // 각 종류는 독립된 실제 Session과 선택·전송 수명을 사용한다.
    for (const [kind, movement, startPoint, destination] of [[158, 54, null, { x: 90, y: 108 }], [133, 40, [94, 108], { x: 90, y: 108 }], [111, 42, [98, 122], { x: 102, y: 122 }]]) {
        const gameplay = new ClientGameplayGlobals(), queue = new InputQueue(), cursors = [], received = [];
        gameplay.camera().initializeNativeRenderer(1024, 768, 256, { value: 0 }, { value: 0 });
        const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {},
            observePacket: (_sender, _boss, _local, packet) => { if (packet[1] === 0x40) received.push(packet.slice()); } };
        const services = { gameplayGlobals: gameplay, localLogin, unixSeconds: () => 1700000000, soundNames: new SoundList(), carrierRequest: forbidden('전송'), paused: () => false, elapsed: () => 0.025,
            install: { translateYou: () => Uint8Array.of(89, 111, 117, 0), setConfig: () => {}, refreshWindowTitle: () => {} },
            ownership: { refreshProduction: () => {}, themeMode: () => 0 }, assets: { postPop: { playImpactSound: () => {} }, queueCommand: (...args) => queue.pushCommand(...args) },
            sound: { wallSeconds: () => 0, play: () => {}, playOnceAt: () => {}, playLoopAt: forbidden('반복 소리'), stop: forbidden('정지'), isPlaying: () => false },
            motion: { path: { stepSound: () => {} } }, missionOutcome: { demo: () => 0 }, player: { log: () => {} }, ai: { assertion: forbidden('AI 진단'), participation: { addChat: () => {}, clearChat: () => {} } },
            surfaceDisplay: { suppressed: () => false, invalidate: () => {} },
            cameraCommit: (context) => { const pixels = context.camera.target().pixels; context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]); } };
        const world = new CampaignGameWorld(game, { read: forbidden('파일') }, fort, 'thewarbegins', services, { x: 1024, y: 768 });
        try {
            const session = world.session(); world.startLocalConnection(); session.pumpLocalConnection(); session.pollLocalConnectionState(); session.pumpLocalConnection();
            assert.equal(world.completeLocalConnection(), true); const core = session.core();
            assert.throws(() => world.prepareKernelFrame(), /시각 공급자 누락/); assert.throws(() => world.runBridgeDecay(), /시각 공급자 누락/);
            const parent = startPoint ? session.world().create(kind, 2) : session.world().objects().find(({ object }) => object.type === kind && object.owner === 1).sid;
            if (startPoint) { session.world().pop(parent, ...startPoint, 0); core.owner.set(parent, 1); }
            world.bindUserInput({ paused: () => 0, dump: () => {}, assertion: forbidden('선택 진단'), previewAssertion: forbidden('미리보기 진단') },
                { selectCursor: (value) => cursors.push(value) }, { selectCursor: (value) => cursors.push(value), assertion: forbidden('운반 입력 진단') });
            const raw = core.pool.slot(parent), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), origin = gameplay.camera().snapshot().world;
            const screen = (x, y) => [Math.round((x - origin.x) * 16 - 16), Math.round((y - origin.y) * 11 - 11)];
            world.setMousePoint(...screen(view.getFloat32(14, true), view.getFloat32(18, true))); world.select(parent);
            assert.equal(world.selected(), parent); assert.equal(world.inputMode(), 5); assert.equal(core.pool.slot(parent)[40] & 4, 4);
            const target = screen(destination.x, destination.y), before = session.localConnectionPackets().length, money = session.sp(1), clicked = [];
            world.setMousePoint(...target); world.updateMovementCursor(); assert.equal(cursors.at(-1), 18);
            assert.equal(world.moveSelected(...target, (x, y) => clicked.push([x, y])), true);
            assert.deepEqual(clicked, [[destination.x, destination.y]]); assert.equal(world.selected(), 0); assert.equal(world.inputMode(), 0);
            assert.equal(findAttachedProcess(core.pool, parent, movement), 0); assert.equal(session.localConnectionPackets().length, before);
            session.pumpLocalConnection(); assert.equal(received.length, 1); assert.equal(session.localConnectionPackets().length, before + 1); assert.equal(session.localConnectionPackets().at(-1), 0x40);
            const packet = new DataView(received[0].buffer, received[0].byteOffset, received[0].byteLength);
            assert.deepEqual([...received[0].subarray(0, 4)], [1, 0x40, 18, 0]); assert.equal(packet.getUint16(4, true), parent);
            assert.deepEqual([packet.getFloat32(6, true), packet.getFloat32(10, true)], [destination.x, destination.y]);
            const form = findAttachedProcess(core.pool, parent, movement), path = core.processes.fromForm(form); assert.ok(path instanceof RawPathProcess);
            const end = path.runtime.time(path.runtime.count - 1); let frame = 0;
            // 목적지와 결과는 직접 쓰지 않고 실제 GameWorld의 연속 프레임을 실행한다.
            for (; frame < 3000 && core.processState.now < end + 0.5; frame += 1) {
                if (kind === 158) world.runFrame(); else world.step(frame ? 0.025 : 0);
                if (!core.processes.fromForm(form)) break;
            }
            const arrived = session.world().objects().find(({ sid }) => sid === parent);
            assert.ok(frame > 1); assert.equal(core.processes.fromForm(form), null); assert.deepEqual([arrived.object.x, arrived.object.y], [destination.x, destination.y]);
            const displayed = world.objects().find((item) => item.id === parent); assert.deepEqual([displayed.x, displayed.y], [destination.x, destination.y]);
            assert.equal(session.sp(1), money); assert.deepEqual([core.bookkeeping.depth, core.destroy.preDepth, core.destroy.postDepth], [0, 0, 0]);
        } finally { world.dispose(); }
    }
});

// Process 정리 오류는 진단하고 나머지 수명 반납을 계속한다.
test('CampaignSession TheWarBegins: 일반 종료의 Process 정리 오류', () => {
    const gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay }), core = s.core(), errors = [];
    const parent = core.factory.create(6, 2), regular = core.processes.addRegular(parent, 6700, 0.25); let attempts = 0;
    regular.destroy = () => { attempts += 1; if (attempts === 1) throw new Error('일회성 Process 소멸 실패'); };
    const originalError = console.error;
    try {
        console.error = (...args) => errors.push(args);
        assert.doesNotThrow(() => s.dispose());
        assert.equal(attempts, 2); assert.equal(core.kernel.size, 0); assert.equal(gameplay.borrowed(), false);
        assert.equal(errors.length, 1); assert.match(errors[0][0], /Kernel 정리 실패/);
    } finally { console.error = originalError; s.dispose(); }
});

// 일반 종료는 Player 링크와 Deck을 Process 소멸 전에 정리한다.
test('CampaignSession TheWarBegins: 일반 종료의 Player 링크와 Process 순서', () => {
    const players = new ClientPlayerRecords(), production = { allocationBytes: (bytes) => bytes.fill(0) };
    const { s } = scene({ playerRecords: players, production }), core = s.core(), rows = players.records();
    const data = new DataView(rows.buffer, rows.byteOffset, rows.byteLength), observed = [];
    try {
        s.production().contains(71); const owner = s.localOwner(), base = owner * 180, token = data.getUint32(base + 0x68, true);
        assert.ok(token); assert.equal(players.productionDeckMemory().has(token), true);
        data.setUint32(base + 0x9c, 1234, true); data.setUint32(base + 8, 7, true);
        const parent = core.factory.create(6, 2), regular = core.processes.addRegular(parent, 6700, 0.25); assert.ok(regular);
        regular.destroy = () => observed.push([data.getUint32(base + 0x9c, true), data.getUint32(base + 8, true), data.getUint32(base + 0x68, true), players.productionDeckMemory().has(token)]);
        s.dispose(); assert.deepEqual(observed, [[0, 0, 0, false]]);
        assert.equal(core.kernel.size, 0); assert.equal(players.productionDeckMemory().has(token), false);
    } finally { s.dispose(); }
    const badPlayers = new ClientPlayerRecords(), gameplay = new ClientGameplayGlobals(), bad = scene({ playerRecords: badPlayers, gameplayGlobals: gameplay });
    const badRows = badPlayers.records(), badData = new DataView(badRows.buffer, badRows.byteOffset, badRows.byteLength), errors = [];
    const originalError = console.error; let destroyed = false;
    try {
        badData.setUint32(0x9c, 3, true); badData.setUint32(8, 4, true); badData.setUint32(0x68, 0xdead, true);
        const badCore = bad.s.core(), parent = badCore.factory.create(6, 2), regular = badCore.processes.addRegular(parent, 6700, 0.25);
        regular.destroy = () => { destroyed = true; }; console.error = (...args) => errors.push(args);
        bad.s.dispose(); assert.equal(destroyed, true); assert.equal(gameplay.borrowed(), false);
        assert.equal(badData.getUint32(0x9c, true), 0); assert.equal(badData.getUint32(8, true), 0); assert.equal(badData.getUint32(0x68, true), 0xdead);
        assert.equal(errors.length, 1); assert.match(errors[0][0], /Player 링크 정리 실패/);
    } finally { console.error = originalError; bad.s.dispose(); }
});

// 일반 종료는 AI·Player 링크·Deck을 한 Session 종료에서 함께 Process 소멸 전에 정리한다(CPP1530/1540의 실제 Host 자식 관측 통합). (2026-12-22 WB/EL-CP1530-2)
test('CampaignSession TheWarBegins: 일반 종료의 AI·Player 링크·Deck이 Host 자식 Process 소멸 전에 함께 정리된다', () => {
    const players = new ClientPlayerRecords(), production = { allocationBytes: (bytes) => bytes.fill(0) };
    const { s } = scene({ playerRecords: players, production, ai: { allocationBytes: (bytes) => bytes.fill(0x71), participation: { clearChat: () => {}, addChat: () => {} } } }), core = s.core(), rows = players.records();
    const data = new DataView(rows.buffer, rows.byteOffset, rows.byteLength), observed = [];
    try {
        s.load(); const aiToken = s.createAi(2, localAiProfile()), memory = s.aiMemory(), participation = s.participation(); // 종료 뒤에는 Session이 반납돼 미리 빌려 둔다.
        s.production().contains(71); const base = s.localOwner() * 180, token = data.getUint32(base + 0x68, true);
        assert.ok(token); assert.equal(participation.brain(2), aiToken); assert.equal(memory.contains(aiToken), true); assert.equal(players.productionDeckMemory().has(token), true);
        data.setUint32(base + 0x9c, 1234, true); data.setUint32(base + 8, 7, true);
        const parent = core.factory.create(6, 2), regular = core.processes.addRegular(parent, 6700, 0.25); assert.ok(regular);
        regular.destroy = () => observed.push({ brain: participation.brain(2), aiLive: memory.contains(aiToken), link: data.getUint32(base + 0x68, true), pair: [data.getUint32(base + 0x9c, true), data.getUint32(base + 8, true)], deck: players.productionDeckMemory().has(token) });
        s.dispose();
        assert.deepEqual(observed, [{ brain: 0, aiLive: false, link: 0, pair: [0, 0], deck: false }]); // Host 자식이 소멸하는 시점에는 셋 모두 이미 정리돼 있다.
        assert.ok(memory.frees.includes(aiToken)); assert.equal(core.kernel.size, 0);
    } finally { s.dispose(); }
});

// 원시 저장 Terr 레코드(소유자1 거주 구역 89)를 다이스 165 레코드로 바꾼 Fort를 실제 로더가 읽으면 첫 Pop에서 다이스와 제단이 하나씩 생기고 Player 등록값이 채워진다. (2026-12-22 WB/EL-CP1546-2: CPP1534 다이스 시험의 원시 저장 입력 대조)
test('CampaignSession TheWarBegins: 원시 Terr 다이스 레코드가 첫 Pop에서 다이스·제단과 Player 등록값을 만든다', () => {
    const types = createFortTypes(TypeTable.fromArchive(archive, decodeOriginalText)), source = parseFort(entry.bytes, types), dais = game.typeTable.find('dais'), altar = game.typeTable.find('altar');
    const index = SECTION_NAMES.indexOf('Terr00'), section = source.sections[index], version = section[0], flags = types.records[dais];
    const at = section.findIndex((value, position) => position > 4 && value === 0x5e && section[position + 1] === 89 && section[position + 2] === 1); assert.ok(at > 0, '소유자1 거주 구역 원시 레코드');
    const record = [0x5e, dais]; // 위치 바이트와 다이스 저장 번호, 이어서 TYPE 플래그가 요구하는 선택 필드를 현재 버전 폭대로 쓴다.
    if (flags.flags1 & TypeFlag1.saveFrame) record.push(0); if (flags.flags1 & TypeFlag1.saveQA) record.push(0); if (flags.flags1 & TypeFlag1.saveQB) record.push(0, 0);
    if (version > 1 && (flags.flags2 & TypeFlag2.factory)) record.push(0); if (version > 0 && (flags.flags2 & TypeFlag2.ownerSavedMask)) record.push(1);
    const rewritten = new Uint8Array(section.length - 3 + record.length); rewritten.set(section.subarray(0, at), 0); rewritten.set(record, at); rewritten.set(section.subarray(at + 3), at + record.length);
    source.sections[index] = rewritten; refreshFortObjectRecords(source, types);
    const players = new ClientPlayerRecords(), { s } = scene({ playerRecords: players }, source), rows = players.records(), data = new DataView(rows.buffer, rows.byteOffset, rows.byteLength);
    try {
        s.load(); const objects = s.world().objects(), pick = (type) => objects.filter(({ object }) => object.type === type);
        assert.equal(pick(dais).length, 1); assert.equal(pick(altar).length, 1); assert.equal(pick(89).length, 1, '바뀐 거주 구역 하나가 줄어든다');
        const [daisObject] = pick(dais), [altarObject] = pick(altar);
        assert.equal(daisObject.object.owner, 1); assert.equal(altarObject.object.owner, 1); assert.deepEqual([altarObject.object.x, altarObject.object.y], [daisObject.object.x, daisObject.object.y]);
        assert.deepEqual([0, 4, 8, 12].map((offset) => data.getUint32(180 + 0x8c + offset, true)), [daisObject.sid, daisObject.sid, 0, 0]); // 소유자1 Player의 첫 SID 쌍이다.
        assert.deepEqual([0, 4, 8, 12].map((offset) => data.getUint32(360 + 0x8c + offset, true)), [0, 0, 0, 0]); // 다른 Player는 등록되지 않는다.
    } finally { s.dispose(); }
});

// 모든 State 자식 증빙을 반납한 경우에만 공유 Client 상태를 보존한다.
test('CampaignSession TheWarBegins: State 자식 증빙과 공유 상태 반납', () => {
    const prepared = new ClientGameplayGlobals(), incomplete = new ClientGameplayGlobals();
    const first = scene({ gameplayGlobals: prepared }), second = scene({ gameplayGlobals: incomplete });
    try {
        const process = first.s.clearProcessesForState(); first.s.returnProcessBindingsForState(process);
        const players = first.s.clearPlayerLinksForState(); first.s.returnPlayerLinksForState(players);
        // 각 Player의 실제 AI 정리 증빙을 개별로 발급하고 소비한다.
        for (let owner = 1; owner < 9; owner += 1) first.s.returnAiForState(first.s.resetAiForState(owner));
        prepared.player.playerKnown = 7; prepared.cursor.preview = 123; prepared.world.editor = 9;
        assert.equal(prepared.requireSession(), first.s); first.s.dispose();
        assert.deepEqual([prepared.player.playerKnown, prepared.cursor.preview, prepared.world.editor], [7, 123, 9]);
        assert.equal(prepared.borrowed(), false); assert.throws(() => prepared.requireSession(), /미연결/);
        const partialProcess = second.s.clearProcessesForState(); second.s.returnProcessBindingsForState(partialProcess);
        const partialPlayers = second.s.clearPlayerLinksForState(); second.s.returnPlayerLinksForState(partialPlayers);
        // 여덟 번째 Player 증빙만 누락된 경우에는 일반 반납이어야 한다.
        for (let owner = 1; owner < 8; owner += 1) second.s.returnAiForState(second.s.resetAiForState(owner));
        incomplete.player.playerKnown = 7; incomplete.cursor.preview = 123; incomplete.world.editor = 9;
        second.s.dispose(); assert.deepEqual([incomplete.player.playerKnown, incomplete.cursor.preview, incomplete.world.editor], [0, 0, 0]);
        assert.equal(incomplete.borrowed(), false);
    } finally { first.s.dispose(); second.s.dispose(); }
});

// State Process 정리 증빙은 실제 공유 Host를 비운 뒤 같은 대여에서만 소비한다.
test('CampaignSession TheWarBegins: State Process 정리와 Host 반납', () => {
    const first = scene(), second = scene(), legacy = scene({ processKernel: new Kernel() });
    try {
        const core = first.s.core(), parent = core.factory.create(6, 2), before = core.kernel.size;
        core.processes.addRegular(parent, 6700, 0.25); assert.ok(core.kernel.size > before);
        assert.throws(() => first.s.returnProcessBindingsForState({}), TypeError);
        assert.throws(() => legacy.s.clearProcessesForState(), /현재 대여 없는/);
        const pass = first.s.clearProcessesForState(); assert.equal(core.kernel.size, 0);
        assert.throws(() => second.s.returnProcessBindingsForState(pass), /증빙|대여|Host/);
        assert.equal(first.s.world().processBindingsReturned, false); first.s.returnProcessBindingsForState(pass);
        assert.equal(first.s.world().processBindingsReturned, true);
        assert.throws(() => first.s.clearProcessesForState(), /현재 대여 없는/);
        assert.throws(() => first.s.returnProcessBindingsForState(pass), /단일 실제 대여/);
    } finally { first.s.dispose(); second.s.dispose(); legacy.s.dispose(); }
    assert.throws(() => first.s.clearProcessesForState(), /반납/);
});

// State Player 링크 정리는 실제 Deck을 반납하고 같은 Session의 증빙만 소비한다.
test('CampaignSession TheWarBegins: State Player 링크와 실제 Deck 반납', () => {
    const players = new ClientPlayerRecords(), otherPlayers = new ClientPlayerRecords(), production = { allocationBytes: (bytes) => bytes.fill(0) };
    const first = scene({ playerRecords: players, production }), second = scene({ playerRecords: otherPlayers, production });
    try {
        assert.equal(first.s.production().contains(71), false);
        const rows = players.records(), data = new DataView(rows.buffer, rows.byteOffset, rows.byteLength), owners = [];
        // 실제 Player+68의 Deck 포인터가 연결된 행을 찾는다.
        for (let owner = 0; owner < 9; owner += 1) if (data.getUint32(owner * 180 + 0x68, true)) owners.push(owner);
        assert.equal(owners.length, 1); const base = owners[0] * 180, token = data.getUint32(base + 0x68, true);
        assert.equal(players.productionDeckMemory().has(token), true);
        data.setUint32(base + 0x9c, 1234, true); data.setUint32(base + 8, 7, true); data.setUint32(base + 0xa0, 0x12345678, true);
        const pass = first.s.clearPlayerLinksForState();
        assert.equal(players.productionDeckMemory().has(token), false); assert.equal(data.getUint32(base + 0x68, true), 0);
        assert.equal(data.getUint32(base + 0x9c, true), 0); assert.equal(data.getUint32(base + 8, true), 0); assert.equal(data.getUint32(base + 0xa0, true), 0x12345678);
        assert.throws(() => second.s.returnPlayerLinksForState(pass), /같은 실제 Deck/);
        const other = otherPlayers.records(), otherData = new DataView(other.buffer, other.byteOffset, other.byteLength);
        otherData.setUint32(0x9c, 3, true); otherData.setUint32(8, 4, true); otherData.setUint32(0x68, 0xdead, true); otherData.setUint32(180 + 0x9c, 5, true);
        assert.throws(() => second.s.clearPlayerLinksForState(), /반납 블록 누락/);
        assert.equal(otherData.getUint32(0x9c, true), 0); assert.equal(otherData.getUint32(8, true), 0); assert.equal(otherData.getUint32(0x68, true), 0xdead);
        assert.equal(otherData.getUint32(180 + 0x9c, true), 5); otherData.setUint32(0x68, 0, true);
        first.s.returnPlayerLinksForState(pass);
        assert.throws(() => first.s.returnPlayerLinksForState(pass), /같은 실제 Deck/); assert.throws(() => first.s.releasePlayerLinks(), /반복 정리 금지/);
        assert.throws(() => first.s.production().contains(71), /반납된 Player 링크/);
    } finally { first.s.dispose(); second.s.dispose(); }
    assert.throws(() => first.s.clearPlayerLinksForState(), /반납/);
});

// 실제 할당된 AI도 행동 프레임 없이 정리하고 같은 소유자에게 증빙을 반납한다.
test('CampaignSession TheWarBegins: 실제 AI State 정리와 메모리 반납', () => {
    const records = new ClientPlayerRecords(), notices = [];
    const { s } = scene({ playerRecords: records, ai: { allocationBytes: (bytes) => bytes.fill(0x71), participation: { clearChat: () => notices.push('clear'), addChat: () => notices.push('add') } } });
    try {
        s.load(); const token = s.createAi(2, localAiProfile()), memory = s.aiMemory();
        assert.equal(s.participation().brain(2), token); assert.equal(memory.contains(token), true);
        const pass = s.resetAiForState(2); assert.equal(s.participation().brain(2), 0); assert.equal(memory.contains(token), false);
        assert.ok(memory.frees.includes(token)); assert.equal(s.participation().brainReturnedForState(2), false);
        s.returnAiForState(pass); assert.equal(s.participation().brainReturnedForState(2), true);
        assert.throws(() => s.resetAiForState(2), /반복 reset 금지/);
    } finally { s.dispose(); }
});

// State AI 정리 증빙은 발급한 같은 Session의 소유자만 한 번 소비한다.
test('CampaignSession TheWarBegins: State AI 정리와 반납 증빙', () => {
    const first = scene(), second = scene();
    try {
        assert.throws(() => first.s.resetAiForState(0), /owner1\.\.8/); assert.throws(() => first.s.resetAiForState(9), /owner1\.\.8/);
        const pass = first.s.resetAiForState(1);
        assert.throws(() => second.s.returnAiForState(pass), /같은 실제 AI 모듈/);
        assert.equal(first.s.participation().brainReturnedForState(1), false); first.s.returnAiForState(pass);
        assert.equal(first.s.participation().brainReturnedForState(1), true); assert.throws(() => first.s.returnAiForState(pass), /이미 소비/);
        // 비활성 상태의 나머지 일곱 Player도 각각 자기 증빙을 발급하고 반납한다.
        for (let owner = 2; owner < 9; owner += 1) {
            const current = first.s.resetAiForState(owner); first.s.returnAiForState(current);
            assert.equal(first.s.participation().brainReturnedForState(owner), true);
        }
    } finally { first.s.dispose(); second.s.dispose(); }
    assert.throws(() => first.s.resetAiForState(1), /반납/);
});

// 공통 튜토리얼 입력은 승패를 실행하지 않는 관찰 장치와 실제 Session 판정기를 연결한다.
test('CampaignSession TheWarBegins: 튜토리얼 공통 게이트와 실제 판정기', () => {
    const { s } = scene(), state = createMissionFrameGateState(), mission = createMissionStartState(), calls = [];
    const script = { get: forbidden('대본 조회') }, start = { startBody: forbidden('Start 조회') };
    const frame = { gameSeconds: () => 42, paused: () => false, dialogsClear: () => true, knowledgeOpen: () => false, guideOpen: () => false, blockingGumpOpen: () => false,
        endDemo: forbidden('데모 종료'), pause: forbidden('정지'), resume: forbidden('재개') };
    const effects = { frame, tell: forbidden('안내'), closeTransient: forbidden('창 닫기') };
    try {
        s.load(); assert.equal(typeof s.checkMissionOutcome, 'function'); assert.equal(typeof s.missionPriestDead, 'function');
        state.tutorialNumber = 1; state.started = 0; state.lockFrames = 0;
        const tutorial = new RawCampaignTutorialOneBindings(s, script, start, state, mission, effects);
        tutorial.frame(); assert.equal(state.stage, 0x41); assert.deepEqual(calls, []);
        // 제한된 승패 장면은 실행하지 않고 공통 프레임의 호출 순서만 관찰한다.
        s.checkMissionOutcome = () => calls.push('outcome'); state.started = 1;
        tutorial.event({ code: 0x020000ae, x: 0, y: 0 });
        assert.deepEqual(calls, ['outcome']); assert.equal(state.stage, 0x42); assert.equal(state.lockFrames, 10);
        delete s.checkMissionOutcome;
    } finally { s.dispose(); }
    assert.throws(() => s.checkMissionOutcome(), /반납/); assert.throws(() => s.missionPriestDead(1), /반납/);
});

// 신전 그림 콜백 뒤에도 같은 현재 슬롯의 프레임을 다시 읽는다.
test('CampaignSession TheWarBegins: 신전 현재 프레임과 상승 소리', () => {
    const sounds = [], { s } = scene({ sound: { play: (...args) => sounds.push(args) } });
    try {
        s.load(); const core = s.core(), rain = s.world().create(124, 2), raw = core.pool.allocated(rain);
        const data = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), frames = [];
        data.setUint32(36, 4, true); raw[12] = 0; raw[13] = 0;
        s.drawTemple(rain, (number) => { frames.push(number); if (frames.length === 1) data.setUint32(36, 7, true); });
        assert.deepEqual(frames, [0, 7]); frames.length = 0; data.setUint32(36, 4, true);
        s.drawRainTemple(rain, (number) => { frames.push(number); if (frames.length === 1) data.setUint32(36, 7, true); });
        assert.deepEqual(frames, [0, 7]); frames.length = 0; data.setUint32(36, 0, true); raw[12] = 1;
        s.drawRainTemple(rain, (number) => frames.push(number));
        assert.deepEqual(frames, [0, 0, core.frames[124].run(0x43).first]);
        assert.equal(sounds.length, 1); assert.deepEqual(sounds[0].slice(1), [0, 0, 0, 0, 0]);
        s.drawBridgeAdditional(999999, 3, 4); // 수명 숫자가 꺼진 원본 경로는 SID를 읽지 않는다.
    } finally { s.dispose(); }
    assert.throws(() => s.drawBridgeAdditional(1, 0, 0), /반납/);
});

// 튜토리얼 4~6의 허용·제작·기술 사건 판정은 현재 Session 저장소를 사용한다.
test('CampaignSession TheWarBegins: 튜토리얼 4~6 현재 옵션과 제작 판정', () => {
    const gameplay = new ClientGameplayGlobals(), state = createMissionFrameGateState(), mission = createMissionStartState();
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ gameplayGlobals: gameplay, localLogin, production: { allocationBytes: (bytes) => bytes.fill(0) }, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    const gateHooks = Object.fromEntries(['checkOutcome', 'dialogsClear', 'knowledgeOpen', 'guideOpen', 'blockingGumpOpen', 'tellStage', 'tellAt', 'endDemo', 'tutorial', 'pause', 'resume'].map((name) => [name, forbidden(name)]));
    gateHooks.gameSeconds = () => 42; gateHooks.paused = () => false; const gate = new RawMissionFrameGate(state, gateHooks);
    const ui = { gameSeconds: () => 42, selected: () => 0, resetSelection: forbidden('선택 초기화'), clearSelection: forbidden('선택 해제'), tell: forbidden('안내'), closeTransientGumps: forbidden('창 닫기') };
    try {
        assert.throws(() => s.makeTutorialLater(gate, mission, ui), /로그인 설치 전/); s.loadLocalConnection();
        const early = s.makeTutorialLater(gate, mission, ui), counts = s.core().bookkeeping;
        state.stage = 0x41; state.lockFrames = 0; early.handle(4, [0, 0, 0]); assert.equal(s.battleOption(2), 2); assert.equal(state.stage, 0x41);
        state.stage = 0x42; counts.globalCounts()[128] = 2; counts.localCounts()[128] = 1; early.handle(4, [0, 0, 0]); assert.equal(state.stage, 0x42);
        counts.localCounts()[128] = 2; early.handle(4, [0, 0, 0]); assert.equal(state.stage, 0x43);
        mission.fieldC0 = 1; mission.fieldC4 = 1; state.stage = 0x41; state.lockFrames = 0;
        early.handle(5, [0x020000b5, 132, 78]); assert.equal(state.stage, 0x42);
        state.stage = 0x42; state.lockFrames = 0; early.handle(6, [0x020000b4, 0, 0]); assert.equal(state.stage, 0x43);
        state.stage = 0x45; state.lockFrames = 0; counts.globalCounts()[71] = 0; counts.globalCounts()[72] = 0; counts.globalCounts()[131] = 0;
        early.handle(6, [0, 0, 0]); assert.equal(state.stage, 0x46);
    } finally { s.dispose(); }
    assert.throws(() => s.makeTutorialLater(gate, mission, ui), /반납/);
});

// 튜토리얼 2는 실제 로그인 옵션·제작 집계·현재 생산 목록과 UI 경계를 함께 사용한다.
test('CampaignSession TheWarBegins: 튜토리얼 2 로그인 옵션과 제작 판정', () => {
    const gameplay = new ClientGameplayGlobals(), events = [], state = createMissionFrameGateState(); let now = 42;
    const localLogin = { configInt: (_key, fallback) => fallback, wallSeconds: () => 100, clock: () => 1234, log: () => {}, refresh: () => {}, playerUiBusy: () => false, playerNotice: () => {} };
    const { s } = scene({ gameplayGlobals: gameplay, localLogin, production: { allocationBytes: (bytes) => bytes.fill(0) }, ai: { participation: { addChat: () => {}, clearChat: () => {} } } });
    const gateHooks = Object.fromEntries(['checkOutcome', 'dialogsClear', 'knowledgeOpen', 'guideOpen', 'blockingGumpOpen', 'tellStage', 'tellAt', 'endDemo', 'tutorial', 'pause', 'resume'].map((name) => [name, forbidden(name)]));
    gateHooks.gameSeconds = () => now; gateHooks.paused = () => false; const gate = new RawMissionFrameGate(state, gateHooks);
    const ui = { gameSeconds: () => now, selected: () => 0, resetSelection: () => events.push('reset'), clearSelection: () => events.push('clear'), tell: forbidden('안내'), closeTransientGumps: forbidden('창 닫기') };
    try {
        assert.throws(() => s.makeTutorialTwo(gate, ui), /로그인 설치 전/); s.loadLocalConnection();
        const early = s.makeTutorialTwo(gate, ui), core = s.core(), counts = core.bookkeeping.localSecondaryCounts(); counts.fill(0);
        state.stage = 0x41; state.lockFrames = 0; early.handle(0);
        assert.equal(s.battleOption(4), 0); assert.equal(s.battleOption(2), 2);
        assert.equal(gameplay.manaRadius().value, gameplay.manaRanges()[0]); assert.equal(gameplay.energy.radiusSquared, Math.fround(gameplay.manaRanges()[0] ** 2));
        const temple = core.types.findIndex((type, index) => index >= 70 && (type.flags2 & 0x200)); assert.ok(temple >= 70);
        counts[temple] = 1; early.handle(0); assert.equal(state.stage, 0x42);
        counts.fill(0); const workshop = core.types.findIndex((type, index) => index >= 70 && (type.flags2 & 0x4000)); assert.ok(workshop >= 70);
        counts[workshop] = 1; state.lockFrames = 0; early.handle(0); assert.equal(state.stage, 0x43); assert.deepEqual(events, ['reset', 'clear']);
        state.lockFrames = 0; early.handle(0); assert.equal(state.stage, 0x43); // 빈 실제 생산 목록에서는 단계를 유지한다.
        state.stage = 0x48; state.lockFrames = 0; state.timerSeconds = 0; gameplay.denySalvage().value = -1;
        early.handle(0x0200005d); assert.equal(gameplay.denySalvage().value, 0); assert.equal(state.timerSeconds, 44);
        now = 44; early.handle(0); assert.equal(state.stage, 0x49);
    } finally { s.dispose(); }
    assert.throws(() => s.makeTutorialTwo(gate, ui), /반납/);
});

// 튜토리얼 1의 단계 조건은 현재 Session 제작 집계와 SP를 읽는다.
test('CampaignSession TheWarBegins: 튜토리얼 1 현재 집계와 자금 판정', () => {
    const records = new ClientPlayerRecords(), { s } = scene({ playerRecords: records }), state = createMissionFrameGateState();
    const hooks = Object.fromEntries(['checkOutcome', 'dialogsClear', 'knowledgeOpen', 'guideOpen', 'blockingGumpOpen', 'tellStage', 'tellAt', 'endDemo', 'tutorial', 'pause', 'resume'].map((name) => [name, forbidden(name)]));
    hooks.gameSeconds = () => 42; hooks.paused = () => false; const gate = new RawMissionFrameGate(state, hooks);
    try {
        assert.throws(() => s.makeTutorialOne(gate), /설치 전/); s.load();
        const early = s.makeTutorialOne(gate), counts = s.core().bookkeeping.localSecondaryCounts(); counts.fill(0);
        state.stage = 0x41; state.lockFrames = 0; assert.equal(early.handle(0x02000008), 1); assert.equal(state.stage, 0x41);
        early.handle(0x020000ae); assert.equal(state.stage, 0x42); assert.equal(state.lockFrames, 10); assert.equal(state.nextStageSeconds, 42.5);
        state.stage = 0x42; state.lockFrames = 0; const bridge = s.core().types.findIndex((type, index) => index >= 70 && (type.flags2 & 4)); assert.ok(bridge >= 70);
        counts[bridge] = 7; early.handle(0); assert.equal(state.stage, 0x42);
        counts[bridge] = 8; early.handle(0); assert.equal(state.stage, 0x43);
        const priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === s.localOwner()); assert.ok(priest);
        const players = records.records(); new DataView(players.buffer, players.byteOffset, players.byteLength).setUint32(s.localOwner() * 180 + 0x7c, priest.sid, true);
        const recent = s.world().storage.recentGeysers; recent.setCount(0); recent.append(priest.sid);
        state.stage = 0x44; state.lockFrames = 0; early.handle(0); assert.equal(state.stage, 0x45);
        state.stage = 0x45; state.lockFrames = 0; s.setSp(s.localOwner(), 199); early.handle(0); assert.equal(state.stage, 0x45);
        s.setSp(s.localOwner(), 200); early.handle(0); assert.equal(state.stage, 0x46);
    } finally { s.dispose(); }
    assert.throws(() => s.makeTutorialOne(gate), /반납/);
});

// 입자와 커서는 같은 현재 카메라·표시 영역을 사용한다.
test('CampaignSession TheWarBegins: 입자 뷰와 커서 영역', () => {
    const gameplay = new ClientGameplayGlobals(), camera = gameplay.camera(), dirty = [], cursorViews = [];
    camera.initializeNativeRenderer(640, 480, 256, { value: 0 }, { value: 0 });
    const { s } = scene({ gameplayGlobals: gameplay });
    const display = { invalidate: (...args) => dirty.push(args) }, view = { cameraX: 40, cameraY: 60, left: 3, top: 4, right: 640, bottom: 480 };
    try {
        s.setParticleView(view, display); assert.deepEqual(camera.snapshot().pixels, { x: 40, y: 60 });
        assert.deepEqual([...camera.target().pixels], [40, 60]); assert.equal(dirty.length, 1);
        s.load(); const cursor = s.cursor(), setView = cursor.setView.bind(cursor);
        cursor.setView = (next) => { cursorViews.push({ ...next }); setView(next); };
        s.setParticleView(view, display); assert.deepEqual(cursorViews, [view]); assert.equal(dirty.length, 1);
        s.setParticleView({ ...view, cameraX: 99, cameraY: 88 }, display, false);
        assert.deepEqual(camera.snapshot().pixels, { x: 40, y: 60 }); assert.deepEqual([...camera.target().pixels], [40, 60]); assert.equal(dirty.length, 1);
        camera.applyPixelsToRendererAndSnapshot(41, 60); s.setParticleView(view, display, false); assert.equal(dirty.length, 2);
        const priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === s.localOwner()); assert.ok(priest);
        s.particles().add(11, priest.sid);
        const core = s.core(), form = findAttachedProcess(core.pool, priest.sid, 11), effect = core.processes.fromForm(form); assert.ok(effect);
        s.prepareFrame({ game: 2, wall: 2, delta: 0, number: 1 }, true); effect.runFrame();
        const clip = { left: 0, top: 0, right: 4096, bottom: 2816 }, sprites = s.particleSprites(clip);
        assert.equal(sprites.length, 1); assert.equal(sprites[0].database, null); assert.equal(typeof sprites[0].procedure.draw, 'function');
    } finally { s.dispose(); }
    assert.throws(() => s.particles(), /반납/);
});

// 초기 시야·Home·사제 조회는 현재 Session의 실제 풀과 로딩 깊이를 사용한다.
test('CampaignSession TheWarBegins: 초기 카메라와 현재 사제 위치', () => {
    const records = new ClientPlayerRecords(), storage = new CampaignTemplateStorage(), local = new ClientLocalStateGlobals();
    const { s } = scene({ playerRecords: records, templateStorage: storage, localStateGlobals: local });
    try {
        s.load(); const core = s.core(), priest = s.world().objects().find(({ object }) => object.type === 158 && object.owner === s.localOwner());
        assert.ok(priest); const raw = core.pool.allocated(priest.sid), state = createCameraHomeState(), applied = [];
        raw[40] = 0; s.world().setLoadingDepth(4); state.suppressionDepth = 99;
        s.resetCamera(state, (x, y) => {
            assert.equal(state.suppressionDepth, 5); assert.equal(storage.serializationGlobals.loadingDepth, 5); applied.push([x, y]);
        });
        assert.equal(applied.length, 1); assert.equal(state.suppressionDepth, 4); assert.equal(storage.serializationGlobals.loadingDepth, 4);
        assert.equal(core.processes.findEvent(priest.sid, 0x491), null);
        assert.throws(() => s.resetCamera(state, () => { throw new Error('화면 적용 실패'); }), /화면 적용 실패/);
        assert.equal(state.suppressionDepth, 4); assert.equal(storage.serializationGlobals.loadingDepth, 4);
        s.world().setLoadingDepth(0); s.viewYourPriest(s.localOwner(), state, (x, y) => applied.push([x, y]));
        assert.equal(applied.length, 2); assert.ok(core.processes.findEvent(priest.sid, 0x491));
        const players = records.records(), data = new DataView(players.buffer, players.byteOffset, players.byteLength), offset = s.localOwner() * 180;
        data.setUint32(offset + 0x7c, priest.sid, true); data.setUint32(offset + 0x84, 0, true);
        s.viewHome(state, (x, y) => applied.push([x, y])); assert.equal(applied.length, 3);
        const alternative = s.world().objects().find(({ sid }) => sid !== priest.sid); assert.ok(alternative);
        data.setUint32(offset + 0x84, alternative.sid, true);
        const status = raw[11]; raw[11] |= 2; s.viewHome(state, () => assert.fail('dead Home 대상은 재선택하지 않는다')); raw[11] = status;
        data.setUint32(offset + 0x7c, 0, true); data.setUint32(offset + 0x84, priest.sid, true);
        s.viewHome(state, (x, y) => applied.push([x, y])); assert.equal(applied.length, 4);
        assert.throws(() => s.centerCameraOn(65536, state, () => {}), /SID 범위/); s.centerCameraOn(0, state, () => assert.fail());
    } finally { s.dispose(); }
});

// 카메라 요청은 실제 적용 장치가 실행되기 전까지 현재 화면을 바꾸지 않는다.
test('CampaignSession TheWarBegins: 공유 카메라 요청과 적용 경계', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals(), calls = [];
    const camera = gameplay.camera(), initialRedraw = { value: 0 }, initialRevision = { value: 0 };
    camera.initializeNativeRenderer(640, 480, 256, initialRedraw, initialRevision);
    const { s } = scene({ gameplayGlobals: gameplay, localStateGlobals: local, cameraCommit: (context) => {
        calls.push(context); const pixels = context.camera.target().pixels;
        context.camera.applyPixelsToRendererAndSnapshot(pixels[0], pixels[1]);
    } });
    try {
        const beforeRenderer = camera.rendererView().bytes.slice(), beforeSnapshot = camera.snapshot().bytes.slice();
        local.metaRebuild().value = 0xffffffff; assert.equal(s.cameraGlobals(), camera);
        s.requestCameraCenter(100.25, 101.75, 640, 480);
        assert.deepEqual([...camera.target().pixels], [1284, 879]); assert.equal(local.metaRebuild().value, 0);
        assert.deepEqual(camera.rendererView().bytes, beforeRenderer); assert.deepEqual(camera.snapshot().bytes, beforeSnapshot);
        assert.equal(calls.length, 0); s.commitRequestedCamera(640, 480);
        assert.equal(calls.length, 1); assert.equal(calls[0].camera, camera); assert.equal(typeof calls[0].worldRedraw.value, 'number');
        assert.equal(calls[0].width, 640); assert.equal(calls[0].height, 480);
        assert.notDeepEqual(camera.rendererView().bytes, beforeRenderer); assert.notDeepEqual(camera.snapshot().bytes, beforeSnapshot);
    } finally { s.dispose(); }
    assert.throws(() => s.cameraGlobals(), /반납/); assert.throws(() => s.requestCameraCenter(0, 0, 640, 480), /반납/);
    const missing = scene();
    try { assert.throws(() => missing.s.commitRequestedCamera(640, 480), /적용 장치 미연결/); }
    finally { missing.s.dispose(); }
});

// Carrier 앞단은 같은 Client 설정과 카메라 목표를 사용하고 예약 SID 위치 통지를 건너뛴다.
test('CampaignSession TheWarBegins: Carrier 앞단 설정과 카메라 수신', () => {
    const gameplay = new ClientGameplayGlobals(), local = new ClientLocalStateGlobals();
    const { s } = scene({ gameplayGlobals: gameplay, localStateGlobals: local, cameraScreenSize: () => ({ x: 800, y: 600 }) });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        assert.throws(() => s.registerCarrierCommandPrefix(dispatch), /미설치/); s.load(); s.registerCarrierCommandPrefix(dispatch);
        // 원본 앞단의 등록과 길이를 같은 분배 표에서 확인한다.
        for (const type of [0x77, 0x79, 0x6f, 0x31, 0x32, 0x33, 0x34, 0x35, 0x30]) assert.equal(typeof dispatch.registration(type).receive, 'function');
        assert.equal(dispatch.registration(0x33).length, 18); assert.equal(dispatch.registration(0x34).length, 12); assert.equal(dispatch.registration(0x35).length, 20);
        const revision = local.metaRebuild().value, camera = Uint8Array.of(1, 0x34, 12, 0, 0, 0, 0, 0, 0, 0, 0, 0), view = new DataView(camera.buffer);
        view.setFloat32(4, 10, true); view.setFloat32(8, 20, true);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), camera), true);
        assert.deepEqual([...gameplay.camera().target().pixels], [-240, -80]); assert.equal(local.metaRebuild().value, (revision + 1) >>> 0);
        const settings = new Uint8Array(32); settings.set([1, 0x32, 32, 0]); new DataView(settings.buffer).setUint32(4, 0x12345678, true);
        dispatch.dispatch(new PacketConnection({ sender: 1 }), settings); assert.equal(gameplay.gameAux().missionSettings()[0], 0x12345678);
        const reserved = new Uint8Array(18); reserved.set([1, 0x33, 18, 0, 5, 0]); assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), reserved), true);
    } finally { s.dispose(); }
    assert.throws(() => s.registerCarrierCommandPrefix(dispatch), /반납/);
});

// 일반 Form 부모에만 Process를 붙여 6ah 신규·기존 수신을 확인하며 사제 행동이나 희생은 실행하지 않는다.
test('CampaignSession TheWarBegins: Dais 데이터의 실제 Process 신규·갱신', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const c = s.core(), parent = c.factory.create(6, 2);
        let form = 15001;
        // 같은 Pool의 실제 비어 있는 서버 Form을 찾는다.
        while (form < c.pool.capacity && !(c.pool.slot(form)[11] & 1)) form += 1;
        assert.ok(form < c.pool.capacity); const source = new DaisProcess(), packet = new Uint8Array(32);
        new DataView(source.fields.bytes.buffer).setBigUint64(32, 0x7ff0123456789abcn, true);
        const length = writeDaisProcessData(source.fields, packet, form, parent, true); source.destroy();
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet.subarray(0, length)), true);
        const current = c.processes.fromForm(form); assert.ok(current instanceof DaisProcess); assert.equal(current.parent, parent); assert.equal(c.pool.slot(form)[10], 58);
        assert.equal(new DataView(current.fields.bytes.buffer).getBigUint64(32, true), 0x7ff0123456789abcn);
        const update = new Uint8Array(17), view = new DataView(update.buffer); update.set([1, 0x6a, 17, 0]); view.setUint32(4, form, true); update[8] = 2; view.setBigUint64(9, 0x3ff4000000000000n, true);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), update), true); assert.equal(c.processes.fromForm(form), current);
        assert.equal(new DataView(current.fields.bytes.buffer).getBigUint64(32, true), 0x3ff4000000000000n);
    } finally { s.dispose(); }
});

// 원본 기본 AI 설정의 같은 600BYTE 입력에 명시 이름·기술·초기 SP만 지정한다.
function localAiProfile() {
    const profile = new Uint8Array(600).fill(0xa7);
    new RawMissionAiSettings({ stuffRefreshRate: 3, startingSp: 2500 }, { get: forbidden('AI 설정') }).initialize(profile);
    profile.set(new TextEncoder().encode('Explicit\0'), 0); profile.set(new TextEncoder().encode('sunCannon\0'), 30); new DataView(profile.buffer).setUint32(0x22c, 777, true);
    return profile;
}

// 실제 두 Player 지역에 생성한 간헐천이 같은 AI 장부에 등록되고 AI를 반납한다.
test('CampaignSession TheWarBegins: 로컬 간헐천과 실제 AI 등록', () => {
    const records = new ClientPlayerRecords(), notices = [];
    const options = {
        playerRecords: records, construction: { wallSeconds: () => 1, configInt: () => 0, refresh: () => notices.push('refresh') }, missionOutcome: { demo: () => 0 },
        ai: { allocationBytes: (bytes) => bytes.fill(0x71), participation: { clearChat: () => notices.push('clear'), addChat: () => notices.push('add') } },
    };
    const { s } = scene(options);
    try {
        s.load(); const token = s.createAi(2, localAiProfile()); records.records()[180 + 0x50] = 2; assert.equal(s.prepareAi(2), true);
        const raw = s.aiMemory().bytes(token), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), before = view.getUint32(0x32c, true);
        const count = s.world().objects().filter(({ object }) => object.type === 122).length; s.generateLocalGeysers();
        assert.equal(view.getUint32(0x32c, true), before + 6); assert.equal(s.world().objects().filter(({ object }) => object.type === 122).length, count + 6);
        assert.equal(records.records()[180 + 0x50], 2); assert.equal(records.records()[360 + 0x50] & 0x22, 0x20); assert.equal(s.participation().brain(2), token);
        assert.equal(notices.filter((item) => item === 'refresh').length, 6); s.removeAi(2); assert.equal(s.participation().brain(2), 0);
    } finally { s.dispose(); }
});

// 전체 생성은 로컬 생성 뒤 현재 옵션의 세계 배치까지 같은 World·AI 장부에 반영한다.
test('CampaignSession TheWarBegins: 세계 간헐천 전체 생성과 AI 등록', () => {
    const records = new ClientPlayerRecords(), options = new Uint8Array(87), notices = []; options[18] = 1;
    const { s } = scene({
        playerRecords: records, missionOptions: options, construction: { wallSeconds: () => 1, configInt: () => 0, refresh: () => notices.push('refresh') }, missionOutcome: { demo: () => 0 },
        ai: { allocationBytes: (bytes) => bytes.fill(0x71), participation: { clearChat: () => notices.push('clear'), addChat: () => notices.push('add') } },
    });
    try {
        s.load(); const token = s.createAi(2, localAiProfile()); records.records()[180 + 0x50] = 2; assert.equal(s.prepareAi(2), true);
        const raw = s.aiMemory().bytes(token), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), before = view.getUint32(0x32c, true);
        const count = s.world().objects().filter(({ object }) => object.type === 122).length; s.generateWorldGeysers();
        assert.equal(view.getUint32(0x32c, true), before + 17); assert.equal(s.world().objects().filter(({ object }) => object.type === 122).length, count + 17);
        assert.equal(s.participation().brain(2), token); assert.ok(notices.includes('refresh')); s.removeAi(2); assert.equal(s.participation().brain(2), 0);
    } finally { s.dispose(); }
});

// 단일 미션은 비미션 보충을 원본 진단에서 중단하며 앞에 객체를 만들지 않는다.
test('CampaignSession TheWarBegins: 비미션 너겟의 단일 미션 진단', () => {
    const { s, queue } = scene({ construction: { wallSeconds: () => 1 } }), diagnostics = [];
    try {
        s.load(); const before = s.world().objects(), pending = queue.size;
        s.world().storage.bindDisplayDiagnostics({ value: '' }, (expression, file, line) => { diagnostics.push([expression, file, line]); throw new Error('단일 미션 진단'); });
        assert.throws(() => s.placeBattleNuggets({ left: 1, top: 1, right: 50, bottom: 50 }, 1), /단일 미션 진단/);
        assert.deepEqual(diagnostics, [['!inSingle', '\\Ns\\O\\Addrandom.cpp', 0xb4]]);
        assert.deepEqual(s.world().objects(), before); assert.equal(queue.size, pending); assert.equal(s.loaded, true);
    } finally { s.dispose(); }
});

// 공개 기술 표시는 실제 생산 부모의 중복 방지와 같은 Battle snapshot을 사용한다.
test('CampaignSession TheWarBegins: Client 기본 69h와 실제 기술 부모', () => {
    const storage = new CampaignTemplateStorage(), gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), registry = new ClientConnectionGlobals(), chat = new ClientChatWindowGlobals(), local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals();
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: players, templateStorage: storage, fortMission: { current: () => 0 }, production: { allocationBytes: (bytes) => bytes.fill(0xa5), effects: { configInt: () => 0 } } });
    const runtime = { session: () => s }, dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); gameplay.bindRuntimeOwner(s, runtime);
        const surface = { gameAux: () => gameplay.gameAux(), assertDisplay: (...args) => s.world().storage.assertDisplay(...args) };
        installClientPacketDefaults({ gameplayGlobals: () => gameplay, surfaceStorage: () => surface, connectionGlobals: () => registry, playerRecords: () => players, chatWindowGlobals: () => chat, localStateGlobals: () => local, connectionActivityGlobals: () => activity }, dispatch);
        const packet = Uint8Array.of(1, 0x69, 7, 0, 2, 128, 0);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(gameplay.runtimeCallActive(s), false); assert.equal(gameplay.gameAux().typeUse()[0], 128);
        s.snapshotBattle(1); assert.deepEqual([...fortSection(storage.template(1), 'Technology')], [1, 128, 4]);
    } finally { s.dispose(); }
});

// 공개 기술 표시는 실제 생산 부모의 중복 방지와 같은 Battle snapshot을 사용한다.
test('CampaignSession TheWarBegins: 공개 기술 표시와 실제 생산 부모', () => {
    const storage = new CampaignTemplateStorage();
    const { s } = scene({ templateStorage: storage, fortMission: { current: () => 0 }, production: { allocationBytes: (bytes) => bytes.fill(0xa5), effects: { configInt: () => 0 } } });
    try {
        s.load(); s.indicateTechnology(128); s.indicateTechnology(128); s.snapshotBattle(1);
        assert.deepEqual([...fortSection(storage.template(1), 'Technology')], [1, 128, 4]);
    } finally { s.dispose(); }
    assert.throws(() => s.indicateTechnology(128), /반납/);
});

// 실제 기술 부모에 같은 종류를 한 번만 넣고 반복 획득에도 현재 Battle snapshot과 안내를 수행한다.
test('CampaignSession TheWarBegins: 실제 기술 획득과 반복 snapshot', () => {
    const storage = new CampaignTemplateStorage(), events = [];
    const options = {
        templateStorage: storage, fortMission: { current: () => 0 }, production: { allocationBytes: (bytes) => bytes.fill(0xa5), effects: { configInt: () => 0 } },
        newTechnology: { name: (type) => game.types()[type - 70].definition.name, configure: (key, value) => events.push([key, value]), format: (pattern, type) => pattern.replace('%d', String(type)), tell: (name) => events.push(['tell', name]) },
    };
    const { s } = scene(options), type = game.typeTable.find('sunCannon');
    try {
        s.load(); assert.equal(type, 128); s.learnNewTechnology(type);
        const first = fortSection(storage.template(1), 'Technology').slice(), firstMoney = fortSection(storage.template(1), 'Money').slice();
        assert.deepEqual([...first], [1, 128, 4]); s.learnNewTechnology(type);
        assert.deepEqual(fortSection(storage.template(1), 'Technology'), first); assert.notDeepEqual(fortSection(storage.template(1), 'Money'), firstMoney);
        assert.deepEqual(events, [['global.newTechName', 'suncannon'], ['global.newTechPic', '<!`"128.*`">'], ['tell', 'NewTech'], ['global.newTechName', 'suncannon'], ['global.newTechPic', '<!`"128.*`">'], ['tell', 'NewTech']]);
    } finally { s.dispose(); }
});

// 실제 Battle snapshot의 저장 자식과 재적재 객체를 같은 자료로 비교한다. SID는 비교하지 않는다.
test('CampaignSession TheWarBegins: 실제 Battle snapshot과 재적재', () => {
    const storage = new CampaignTemplateStorage();
    const options = { templateStorage: storage, fortMission: { current: () => 0 }, production: { allocationBytes: (bytes) => bytes.fill(0xa5), effects: { configInt: () => 0 } } };
    const first = scene(options); let saved, before;
    try {
        first.s.load(); before = first.s.world().objects(); first.s.snapshotBattle(1);
        const value = storage.template(1); assert.ok(fortSection(value, 'Terr00').length > 1); assert.ok(fortSection(value, 'Terr01').length > 1);
        assert.equal(fortSection(value, 'Territory').length, 120); assert.equal(fortSection(value, 'Money').length, 4);
        saved = { ...value, sections: value.sections.map((bytes) => bytes.slice()) };
    } finally { first.s.dispose(); }
    const second = scene({ ...options, templateStorage: new CampaignTemplateStorage() }, saved);
    try {
        second.s.load(); const after = second.s.world().objects();
        // SID는 적재 순서에 좌우되므로 표시 자료의 다중집합을 비교한다.
        const keys = (objects) => objects.map(({ object }) => `${object.type},${object.owner},${object.frame},${object.x},${object.y}`).sort();
        assert.equal(second.s.loaded, true); assert.equal(before.length, 1875); assert.deepEqual(keys(after), keys(before));
    } finally { second.s.dispose(); }
});

// 기술 획득 콜백의 실제 Fort snapshot과 저장 자식 및 재적재를 확인한다.
test('CampaignSession TheWarBegins: 기술 획득으로 실제 Fort 모드 snapshot과 재적재', () => {
    const storage = new CampaignTemplateStorage(), badges = new Uint8Array(28 * 220), gameplay = new ClientGameplayGlobals(), events = [];
    new DataView(badges.buffer).setUint32(0, 7, true); new DataView(badges.buffer).setUint32(216, 3, true);
    const options = { templateStorage: storage, gameplayGlobals: gameplay, fortBadges: { records: () => badges }, fortMission: { current: () => 0 }, production: { allocationBytes: (bytes) => bytes.fill(0xa5), effects: { configInt: () => 0 } },
        newTechnology: { name: (type) => game.types()[type - 70].definition.name, configure: (key, value) => events.push([key, value]), format: (pattern, type) => pattern.replace('%d', String(type)), tell: (name) => events.push(['tell', name]) } };
    const first = scene(options); let saved, before;
    try {
        first.s.core().ownerMode.fort = true; first.s.core().ownerMode.battle = false; gameplay.player.fortMode = true; first.s.world().storage.links.battle = false;
        first.s.load(); before = first.s.world().objects(); first.s.learnNewTechnology(128);
        const value = storage.template(1);
        assert.ok(fortSection(value, 'Terr00').length > 1); assert.equal(fortSection(value, 'Territory').length, 120);
        assert.deepEqual([...fortSection(value, 'Badges')], [1, 7, 3]); assert.deepEqual([...fortSection(value, 'Technology')], [1, 128, 4]);
        assert.equal(fortSection(value, 'Money').length, 4); assert.ok(fortSection(value, 'TypeNames').length > 0);
        assert.deepEqual(events, [['global.newTechName', 'suncannon'], ['global.newTechPic', '<!`"128.*`">'], ['tell', 'NewTech']]);
        saved = { ...value, sections: value.sections.map((bytes) => bytes.slice()) };
    } finally { first.s.dispose(); }
    const secondGameplay = new ClientGameplayGlobals(), second = scene({ ...options, gameplayGlobals: secondGameplay, templateStorage: new CampaignTemplateStorage() }, saved);
    try {
        second.s.core().ownerMode.fort = true; second.s.core().ownerMode.battle = false; secondGameplay.player.fortMode = true; second.s.world().storage.links.battle = false;
        second.s.load(); const after = second.s.world().objects();
        // SID는 재적재 순서에 좌우되므로 타입·소유자·프레임·좌표 다중집합을 비교한다.
        const keys = (objects) => objects.map(({ object }) => `${object.type},${object.owner},${object.frame},${object.x},${object.y}`).sort();
        assert.equal(before.length, 1875); assert.deepEqual(keys(after), keys(before));
    } finally { second.s.dispose(); }
});

// 미적재 관문과 Session 반납 뒤 콜백 수명을 실제 생산 유지 객체로 확인한다.
test('CampaignSession 생산 유지: 미적재 관문과 반납 수명', () => {
    const { s } = scene(), globals = new ProductionMaintenanceGlobals(), panel = new ProductionMaintenancePanel();
    const maintenance = s.makeProductionMaintenance(globals, panel, () => 1, () => {});
    maintenance.run(); assert.equal(globals.stockUntil.length, 0); assert.equal(globals.sequence, 0);
    s.dispose(); assert.throws(() => maintenance.run(), /반납/);
});

// 현재 대여 중인 실제 Session은 미적재 관문을 지킨 뒤 같은 생산 동기화를 실행한다.
test('Client 생산 동기화: 실제 Session 설치 관문과 같은 Deck', () => {
    const gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), options = new Uint8Array(87), colorInput = new ClientColorSortInput();
    colorInput.captureWithPrimary(game.palette.logical); colorInput.ownerTables.initialize(colorInput.primary, 188, 82, { value: 0 }); const colors = colorInput.ownerTables;
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: players, ownerColorTables: colors, missionOptions: options, production: { allocationBytes: (bytes) => bytes.fill(0xa5), effects: { configInt: () => 0 } } });
    const context = s.productionContext(); assert.ok(context instanceof ProductionControlContext);
    assert.equal(context.gameplay, gameplay); assert.equal(context.players, players); assert.equal(context.storage, s.world().storage); assert.equal(context.options, options);
    assert.equal(context.sp, null); assert.equal(context.ownerColorTables, colors); options[1] = 7; assert.equal(context.options[1], 7);
    try {
        assert.throws(() => synchronizeProductionControlContents(context), /설치 전 생산 패널/);
        s.load(); synchronizeProductionControlContents(context);
        const owner = gameplay.player.templateOwner, records = players.records();
        const token = new DataView(records.buffer, records.byteOffset + owner * 180 + 0x68, 4).getUint32(0, true);
        assert.ok(token); assert.equal(players.productionDeckMemory().bytes(token).length, 352);
        synchronizeProductionControlContents(context); assert.equal(new DataView(records.buffer, records.byteOffset + owner * 180 + 0x68, 4).getUint32(0, true), token);
    } finally { s.dispose(); }
    assert.throws(() => s.productionContext(), /반납/); assert.equal(context.options, options);
});

// 같은 실제 Session의 다리 칸을 Client 공통 프레임 스캔으로 전달한다.
test('Client 다리 붕괴: 실제 적재 Session 칸 전달', () => {
    const gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay });
    try {
        s.load(); const world = s.world(), storage = world.storage, core = s.core();
        const bridge = world.objects().find(({ sid, object }) => object.type === 82 && !(core.pool.slot(sid)[40] & 1)); assert.ok(bridge);
        const clock = { game: 50, wall: 50, delta: 1, number: 1 }, scan = storage.bridgeDecayScan;
        Object.assign(scan, { first: bridge.sid, last: bridge.sid + 1, cursor: bridge.sid, next: 0 });
        runClientBridgeDecay({ surfaceStorageIfInitialized: () => storage, gameplayGlobals: () => gameplay, time: () => clock, paused: () => false });
        assert.equal(core.processState.now, 50); assert.equal(scan.cursor, bridge.sid); assert.equal(scan.next, 60);
    } finally { s.dispose(); }
});

// 중간 외부 장치 오류는 loaded를 켜지 않고 원문의 앞선 설치를 보존한다.
test('CampaignSession Load: 실패 접두를 유지하고 완료를 가장하지 않는다', () => {
    const { s } = scene({ install: { translateYou: forbidden('번역') } });
    try { assert.throws(() => s.load(), /번역/); assert.equal(s.loaded, false); assert.throws(() => s.load(), /반복|중복/); }
    finally { s.dispose(); }
});

// WindowTitle 갱신 장치가 Load 도중 실패해도 loaded를 켜지 않고 앞선 설정 쓰기를 보존하며 이후 반납이 정상이다. (2026-12-22 WB/EL-CP1530-2: CPP1540 WindowTitle Load 실패 재현 대조)
test('CampaignSession Load: WindowTitle 갱신 실패는 앞선 설치를 보존하고 완료를 가장하지 않으며 반납은 정상이다', () => {
    const trace = [], gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay, install: { setConfig: () => trace.push('config'), refreshWindowTitle: () => { trace.push('title'); throw new Error('제목 갱신 실패'); } } });
    try {
        assert.throws(() => s.load(), /제목 갱신 실패/);
        assert.equal(s.loaded, false);
        assert.deepEqual(trace, ['config', 'title']); // 제목 앞의 설정 쓰기까지만 진행하고 제목 뒤의 재시도는 없다.
        assert.throws(() => s.load(), /반복|중복/);
    } finally { s.dispose(); }
    assert.equal(gameplay.borrowed(), false); // 실패한 Session의 반납이 공유 Gameplay 대여를 남기지 않는다.
    assert.throws(() => s.core(), /반납|미설치|Session/);
});

// 일반 Form의 검증 패킷을 같은 Session 분배기와 공유 검증 DWORD에 연결한다.
test('CampaignSession TheWarBegins: 공통 객체 검증 수신과 현재 전역', () => {
    const gameplay = new ClientGameplayGlobals(), logs = [], { s } = scene({ gameplayGlobals: gameplay, playerLog: (level, message) => logs.push([level, message]) });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const c = s.core(), sid = c.factory.create(6, 2), before = c.pool.slot(sid), aux = gameplay.gameAux();
        const entry = dispatch.registration(0x2c); assert.equal(entry.length, 35); assert.equal(entry.version, 1); assert.equal(typeof entry.receive, 'function');
        aux.verifySid = sid; const packet = new Uint8Array(35); packet.set([1, 0x2c, 35, 0]);
        new DataView(packet.buffer).setUint16(4, sid, true); packet[16] = before[10] + 1; packet[17] = before[11] & 1; packet[18] = before[34];
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true); assert.equal(aux.verifySid, 0); assert.deepEqual(c.pool.slot(sid), before);
        assert.equal(logs.length, 1); assert.equal(logs[0][0], 0x1d); assert.match(logs[0][1], /VERIFY .*: type /);
    } finally { s.dispose(); }
});

// 일반 Form 부모에만 총 Process를 붙이고 기존 PID의 필드를 갱신한다. 발사·유닛 행동은 실행하지 않는다.
test('CampaignSession TheWarBegins: 총 데이터의 실제 Process 신규·갱신', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const c = s.core(), parent = c.factory.create(6, 2);
        let form = 15001;
        // 같은 Pool의 비어 있는 서버 Form을 선택한다.
        while (form < c.pool.capacity && !(c.pool.slot(form)[11] & 1)) form += 1;
        assert.ok(form < c.pool.capacity); const packet = new Uint8Array(31), view = new DataView(packet.buffer);
        packet.set([1, 0x3a, 31, 0]); view.setUint32(4, form, true); packet[8] = 0xff; view.setUint32(9, parent, true);
        view.setFloat64(13, 12.5, true); view.setUint16(21, 321, true); view.setUint32(23, 5, true); view.setInt32(27, -5, true);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        const current = c.processes.fromForm(form); assert.ok(current instanceof GunProcess); assert.equal(current.parent, parent); assert.equal(c.pool.slot(form)[10], 34);
        assert.deepEqual([current.fields.time, current.fields.target, current.fields.stage, current.fields.group], [12.5, 321, 5, -5]);
        const update = new Uint8Array(13), changed = new DataView(update.buffer); update.set([1, 0x3a, 13, 0]); changed.setUint32(4, form, true); update[8] = 0x10; changed.setInt32(9, 7, true);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), update), true); assert.equal(c.processes.fromForm(form), current); assert.equal(current.fields.group, 7); assert.equal(current.parent, parent);
        const registration = dispatch.registration(0x3a); assert.equal(registration.length, 0xffff); assert.equal(registration.version, 1);
        let unused = form + 1;
        // 실패할 신규 수신은 실제 빈 Form과 Kernel 수명을 유지한다.
        while (unused < c.pool.capacity && !(c.pool.slot(unused)[11] & 1)) unused += 1;
        assert.ok(unused < c.pool.capacity); const count = c.kernel.size, short = new Uint8Array(9);
        short.set([1, 0x3a, 9, 0]); new DataView(short.buffer).setUint32(4, unused, true); short[8] = 0xff;
        assert.throws(() => dispatch.dispatch(new PacketConnection({ sender: 1 }), short), /dirty 필드 부족/);
        assert.equal(c.kernel.size, count); assert.equal(c.pool.slot(unused)[11] & 1, 1);
    } finally { s.dispose(); }
});

// 일반 Form을 부모로 발사·회전 데이터만 수신하며 프레임과 발사는 실행하지 않는다.
test('CampaignSession TheWarBegins: 총 애니메이션 Process 수신', () => {
    const gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const c = s.core(), parent = c.factory.create(6, 2), aux = gameplay.gameAux(); aux.sunCannonType = 6;
        // 두 메시지는 현재 Host에 서로 다른 신규 Form을 부착한다.
        for (const [message, processType] of [[0x3b, aux.fireAnimationProcessType], [0x3c, aux.rotateAnimationProcessType]]) {
            let form = 15001;
            // 현재 비어 있는 서버 Form을 찾는다.
            while (form < c.pool.capacity && !(c.pool.slot(form)[11] & 1)) form += 1;
            assert.ok(form < c.pool.capacity); const packet = new Uint8Array(25), view = new DataView(packet.buffer);
            packet.set([1, message, 25, 0]); view.setUint32(4, form, true); packet[8] = 0xff; view.setUint32(9, parent, true);
            view.setUint16(13, parent, true); view.setUint16(15, 321, true); view.setFloat64(17, 12.5, true);
            const entry = dispatch.registration(message); assert.equal(entry.length, 0xffff); assert.equal(entry.version, 1);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
            const current = c.processes.fromForm(form); assert.equal(current.parent, parent); assert.equal(c.pool.slot(form)[10], processType);
            assert.equal(current.fields.target, 321); assert.equal(current.fields.time, 12.5);
            const update = new Uint8Array(11), changed = new DataView(update.buffer); update.set([1, message, 11, 0]); changed.setUint32(4, form, true); update[8] = 4; changed.setUint16(9, 123, true);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), update), true); assert.equal(c.processes.fromForm(form), current); assert.equal(current.fields.target, 123);
        }
    } finally { s.dispose(); }
});

// 실제 Session 분배기의 두 원격 삭제 등록을 확인하고 비대상 빈 입력만 전달한다.
test('CampaignSession TheWarBegins: 원격 삭제 등록과 빈 수신', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        assert.equal(dispatch.registration(0x53).length, 6); assert.equal(dispatch.registration(0x62).length, 0xffff);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), Uint8Array.of(1, 0x53, 6, 0, 0, 0)), true);
        const none = Uint8Array.of(1, 0x62, 8, 0, 255, 255, 255, 255);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), none), true);
    } finally { s.dispose(); }
});

// 실제 Session의 같은 빈 Form SID로 검증 시작·free 응답과 두 장기 DWORD를 확인한다.
test('CampaignSession TheWarBegins: 객체 검증 등록과 공유 상태', () => {
    const gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const c = s.core(), aux = gameplay.gameAux(); let sid = 15001;
        // 사용하지 않은 서버 슬롯을 고르고 실제 free TYPE을 그대로 보낸다.
        while (sid < c.pool.capacity && !(c.pool.slot(sid)[11] & 1)) sid += 1;
        assert.ok(sid < c.pool.capacity); const view = c.pool.slot(sid), begin = new Uint8Array(6), free = new Uint8Array(7);
        begin.set([1, 0x4b, 6, 0]); new DataView(begin.buffer).setUint16(4, sid, true);
        free.set([1, 0x4a, 7, 0]); new DataView(free.buffer).setUint16(4, sid, true); free[6] = view[10];
        assert.equal(dispatch.registration(0x4a).length, 7); assert.equal(dispatch.registration(0x4b).length, 6);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), begin), true); assert.deepEqual([aux.verifySid, aux.previousVerifySid], [sid, sid]);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), free), true); assert.deepEqual([aux.verifySid, aux.previousVerifySid], [0, sid]);
        assert.deepEqual(c.pool.slot(sid), view);
    } finally { s.dispose(); }
});

// 일반 Form 부모와 내용물 TYPE 0만 사용해 2dh가 같은 Pool의 정렬 부착에 도달하는지 확인한다.
test('CampaignSession TheWarBegins: 일반 Form 내용물 수신', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const c = s.core(), parent = c.factory.create(6);
        assert.ok(parent >= c.pool.layout.serverFirst);
        let form = c.pool.layout.serverFirst;
        // 현재 비어 있는 서버 슬롯을 고른다.
        while (form < c.pool.capacity && !(c.pool.slot(form)[11] & 1)) form += 1;
        assert.ok(form < c.pool.capacity); const packet = new Uint8Array(18), view = new DataView(packet.buffer);
        packet.set([1, 0x2d, 18, 0]); view.setUint16(4, form, true); view.setUint16(14, parent, true); packet[17] = 0x10;
        assert.equal(dispatch.registration(0x2d).length, 18); assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        const child = c.pool.slot(form), childView = new DataView(child.buffer, child.byteOffset, child.byteLength), parentRaw = c.pool.slot(parent);
        assert.equal(child[10], 6); assert.equal(child[11] & 8, 8); assert.equal(childView.getUint16(16, true), parent);
        assert.equal(new DataView(parentRaw.buffer, parentRaw.byteOffset, parentRaw.byteLength).getUint16(6, true), form);
    } finally { s.dispose(); }
});

// 실제 분배기가 현재 Session 공장에 감시 Form을 생성하고 부모에 부착한다.
test('CampaignSession TheWarBegins: 감시 Form 수신', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const c = s.core(), parent = c.factory.create(6);
        let form = c.pool.layout.serverFirst;
        // 같은 서버 Pool의 비어 있는 슬롯을 고른다.
        while (form < c.pool.capacity && !(c.pool.slot(form)[11] & 1)) form += 1;
        assert.ok(form < c.pool.capacity);
        const packet = new Uint8Array(13), view = new DataView(packet.buffer);
        packet.set([1, 0x65, 13, 0]); view.setUint16(4, form, true); view.setUint16(6, parent, true);
        view.setUint16(9, 12, true); view.setUint16(11, 34, true);
        c.processState.server = false;
        assert.equal(dispatch.registration(0x65).length, 13);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        const child = c.pool.slot(form), fields = new DataView(child.buffer, child.byteOffset, child.byteLength);
        assert.equal(child[10], 1); assert.equal(fields.getUint16(16, true), parent);
        assert.deepEqual([fields.getUint16(18, true), fields.getUint16(20, true)], [12, 34]);
    } finally { s.dispose(); }
});

// 빈 감시 슬롯의 삭제 통지는 같은 Session의 로그와 SP 감사까지 도달한다.
test('CampaignSession TheWarBegins: 일반 삭제 수신', () => {
    const logs = [], { s } = scene({ playerLog: (...args) => logs.push(args) });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const c = s.core(); let sid = c.pool.layout.serverFirst;
        // 비어 있는 슬롯을 찾아 중복 삭제 경로만 검증한다.
        while (sid < c.pool.capacity && !(c.pool.slot(sid)[11] & 1)) sid += 1;
        assert.ok(sid < c.pool.capacity); c.pool.physical(sid)[10] = 1;
        const packet = new Uint8Array(8); packet.set([1, 0x2e, 8, 0]); new DataView(packet.buffer).setUint16(4, sid, true);
        c.processState.boss = false; logs.length = 0;
        assert.equal(dispatch.registration(0x2e).length, 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(logs.length, 1); assert.match(logs[0][1], /^destroying /);
    } finally { s.dispose(); }
});

// 공유 예약 수신은 현재 Session의 Host와 같은 부모 체인을 사용한다.
test('CampaignSession TheWarBegins: 공유 Regular 수신', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const c = s.core(), parent = c.factory.create(6), packet = new Uint8Array(28), view = new DataView(packet.buffer);
        packet.set([1, 0x7e, 28, 0]); view.setUint16(6, parent, true); view.setFloat64(8, 123.5, true);
        view.setUint32(16, 0x12345678, true); view.setFloat32(20, 1.25, true); view.setUint32(24, 7, true);
        assert.equal(dispatch.registration(0x7e).length, 28);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        const process = c.processes.findEvent(parent, 0x12345678);
        assert.ok(process); assert.deepEqual([process.time, process.payload, process.count], [123.5, 1.25, 7]);
    } finally { s.dispose(); }
});

// 압축 검증 패킷은 같은 소유자 캐시와 공통 객체 검증 상태를 통과한다.
test('CampaignSession TheWarBegins: 압축 객체 수신', () => {
    const gameplay = new ClientGameplayGlobals(), logs = [], { s } = scene({ gameplayGlobals: gameplay, playerLog: (...args) => logs.push(args) });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const c = s.core(), sid = c.factory.create(6, 2), before = c.pool.slot(sid), aux = gameplay.gameAux();
        aux.verifySid = sid; const packet = new Uint8Array(12), view = new DataView(packet.buffer);
        packet.set([1, 0x7a, 12, 0]); view.setUint16(4, sid, true); view.setUint16(6, 0x130, true);
        packet[8] = 3; packet[9] = before[10] + 1; packet[10] = before[11] & 1; packet[11] = before[34];
        assert.equal(dispatch.registration(0x7a).length, 0xffff);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(aux.verifySid, 0); assert.equal(aux.squidTransmission.lastOwner, before[34]);
        assert.deepEqual(c.pool.slot(sid), before); assert.match(logs.at(-1)[1], /VERIFY .*: type /);
    } finally { s.dispose(); }
});

// 원격 Tell은 현재 소비자에 전달하고 빈 간헐천 슬롯은 부작용 없이 건너뛴다.
test('CampaignSession TheWarBegins: 원격 Tell과 간헐천 채집 등록', () => {
    const messages = [], { s } = scene({ factoryTell: (text) => messages.push(text) });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const tell = new Uint8Array(14); tell.set([1, 0x70, 14, 0, 6, 0, 0, 0, 72, 101, 108, 108, 111, 0]);
        assert.equal(dispatch.registration(0x70).length, 0xffff);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), tell), true); assert.deepEqual(messages, ['Hello']);
        const c = s.core(); let sid = c.pool.layout.serverFirst;
        // 채집 대상이 이미 반환된 빈 슬롯을 찾는다.
        while (sid < c.pool.capacity && !(c.pool.slot(sid)[11] & 1)) sid += 1;
        assert.ok(sid < c.pool.capacity); const mined = new Uint8Array(6); mined.set([1, 0x5b, 6, 0]); new DataView(mined.buffer).setUint16(4, sid, true);
        assert.equal(dispatch.registration(0x5b).version, 1);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), mined), true);
        assert.equal(c.pool.slot(sid)[11] & 1, 1);
    } finally { s.dispose(); }
});

// 반환된 대상의 네 운반 명령은 같은 Session에서 안전하게 수신을 끝낸다.
test('CampaignSession TheWarBegins: 운반 명령 네 종류 등록', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        // typed 등록은 Native 공개 입구가 교체돼도 기존 본문을 사용한다.
        s.receiveFixedCarrierPacket = () => assert.fail('typed 수신에서 Native 공개 입구 선택');
        const c = s.core(); c.processState.server = true; c.processState.boss = true;
        let sid = c.pool.layout.serverFirst;
        // 선택한 슬롯이 네 수신기의 공통 free 관문에 걸리도록 한다.
        while (sid < c.pool.capacity && !(c.pool.slot(sid)[11] & 1)) sid += 1;
        assert.ok(sid < c.pool.capacity);
        // 각 패킷을 해당 원본 고정 길이로 보내며 같은 슬롯이 빈 상태로 남는지 확인한다.
        for (const [type, length] of [[0x40, 18], [0x4f, 9], [0x50, 9], [0x60, 10]]) {
            const packet = new Uint8Array(length), view = new DataView(packet.buffer);
            packet.set([1, type, length, 0]); view.setUint16(4, sid, true); view.setUint16(6, sid, true);
            assert.equal(dispatch.registration(type).length, length);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
            assert.equal(c.pool.slot(sid)[11] & 1, 1);
        }
    } finally { s.dispose(); }
});

// 주문 패킷은 현재 Session의 빈 대상 관문과 타이머 권한 진단으로 전달된다.
test('CampaignSession TheWarBegins: AcidZap과 주문 수신 등록', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const c = s.core(); let sid = c.pool.layout.serverFirst;
        // 반환된 슬롯으로 각 실제 본문의 빈 대상 관문을 확인한다.
        while (sid < c.pool.capacity && !(c.pool.slot(sid)[11] & 1)) sid += 1;
        assert.ok(sid < c.pool.capacity);
        // 효과를 발생시키지 않는 빈 대상 패킷 세 종류를 분배한다.
        for (const [type, length] of [[0x61, 11], [0x5c, 6], [0x5f, 6]]) {
            const packet = new Uint8Array(length); packet.set([1, type, length, 0]); new DataView(packet.buffer).setUint16(4, sid, true);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        }
        assert.equal(dispatch.registration(0x61).length, 11); assert.equal(dispatch.registration(0x5c).length, 6);
        assert.equal(dispatch.registration(0x5f).length, 0xffff); assert.equal(dispatch.registration(0x7d).length, 0xffff);
        c.processState.boss = true;
        const timer = new Uint8Array(6); timer.set([1, 0x7d, 6, 0]); new DataView(timer.buffer).setUint16(4, sid, true);
        assert.throws(() => dispatch.dispatch(new PacketConnection({ sender: 1 }), timer), /타이머 수신 진단/);
    } finally { s.dispose(); }
});

// 의식·기도·Meltdown의 등록과 반환된 슬롯 관문만 확인하고 실제 의식은 실행하지 않는다.
test('CampaignSession TheWarBegins: 의식과 Meltdown 수신 등록', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const c = s.core(); let sid = c.pool.layout.serverFirst;
        // 실제 Pool의 반환된 슬롯을 선택한다.
        while (sid < c.pool.capacity && !(c.pool.slot(sid)[11] & 1)) sid += 1;
        assert.ok(sid < c.pool.capacity); const saved = c.pool.slot(sid), raw = c.pool.physical(sid);
        // 효과가 발생하지 않는 두 반환 슬롯 경로만 분배한다.
        for (const [type, length] of [[0x6b, 10], [0x6d, 8]]) {
            const packet = new Uint8Array(length); packet.set([1, type, length, 0]); new DataView(packet.buffer).setUint16(4, sid, true);
            assert.equal(dispatch.registration(type).length, length);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        }
        raw[11] |= 2;
        const request = new Uint8Array(6); request.set([1, 0x76, 6, 0]); new DataView(request.buffer).setUint16(4, sid, true);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), request), true);
        assert.equal(dispatch.registration(0x75).length, 0xffff); assert.equal(dispatch.registration(0x76).length, 6);
        raw.set(saved);
    } finally { s.dispose(); }
});

// 개발자 패킷의 설정 분기는 같은 Session의 장기 GameAux를 바꾼다.
test('CampaignSession TheWarBegins: 개발자 설정 패킷 수신', () => {
    const gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const text = 'shm 1', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(gameplay.gameAux().missionSettings()[1], 1);
        const missing = new Uint8Array(11); missing.set([1, 0x31, 11, 0, 3, 0, 0, 0, 122, 122, 0]);
        assert.throws(() => dispatch.dispatch(new PacketConnection({ sender: 1 }), missing), /나머지 해석기 미연결/);
    } finally { s.dispose(); }
});

// Client 기본 종료 통지가 현재 실제 Session의 Player 방송까지 같은 기록으로 전달된다.
test('CampaignSession TheWarBegins: Client 연결 종료와 실제 Player 방송', () => {
    const gameplay = new ClientGameplayGlobals(), players = new ClientPlayerRecords(), registry = new ClientConnectionGlobals();
    const local = new ClientLocalStateGlobals(), activity = new ClientConnectionActivityGlobals(), chat = new ClientChatWindowGlobals(), calls = [];
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: players, connectionRegistry: registry, localStateGlobals: local, connectionActivityGlobals: activity });
    const runtime = { session: () => s }, dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); gameplay.bindRuntimeOwner(s, runtime); gameplay.server().value = true; s.core().processState.server = true;
        const bytes = players.records(), view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        view.setUint32(180 + 0x50, 1, true); view.setUint32(2 * 180 + 0x50, 0x43, true); view.setUint32(2 * 180 + 0x2c, 7, true); bytes.set([66, 0], 2 * 180 + 12);
        registry.disconnect = (id) => calls.push(['disconnect', id]); registry.sendMutable = (target, packet) => calls.push(['send', target, packet[1], packet[0x32]]);
        const surface = { gameAux: () => gameplay.gameAux(), assertDisplay: (...args) => s.world().storage.assertDisplay(...args) };
        installClientPacketDefaults({ gameplayGlobals: () => gameplay, surfaceStorage: () => surface, connectionGlobals: () => registry, playerRecords: () => players, chatWindowGlobals: () => chat, localStateGlobals: () => local, connectionActivityGlobals: () => activity }, dispatch);
        activity.frames()[2] = 45; dispatch.registration(2).directReceive(2, null, new Uint8Array());
        assert.equal(view.getUint32(2 * 180 + 0x50, true), 0x102); assert.equal(activity.frames()[2], 0);
        assert.deepEqual(calls, [['disconnect', 2], ['send', 1, 0x2b, 2]]); assert.equal(gameplay.runtimeCallActive(s), false);
    } finally { s.dispose(); }
});

// 실제 Session의 연결 실패 정리와 Player 방송은 같은 현재 기록을 사용한다.
test('CampaignSession TheWarBegins: 연결 실패 정리와 현재 Player 방송', () => {
    const players = new ClientPlayerRecords(), registry = new ClientConnectionGlobals(), gameplay = new ClientGameplayGlobals(), sent = [];
    const { s } = scene({ playerRecords: players, connectionRegistry: registry, gameplayGlobals: gameplay });
    try {
        s.load(); const core = s.core(), bytes = players.records(), view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        view.setUint32(180 + 0x50, 0x49, true); view.setUint32(2 * 180 + 0x50, 1, true); view.setUint32(3 * 180 + 0x50, 1, true);
        view.setUint32(180 + 0x2c, 7, true); bytes.set([65, 0], 180 + 12);
        s.saveServerFailure(); assert.equal(view.getUint32(180 + 0x50, true), 0x108);
        core.processState.server = true;
        registry.sendMutable = (target, packet, current) => { assert.equal(current, bytes); sent.push([target, packet.slice()]); view.setUint32(3 * 180 + 0x50, 0, true); };
        // 메타 지도에는 Login이 없으므로 전투 전 저장은 기록만 남기고 미룬다. (2026-12-28 E3043)
        const play = gameplay.player, saved = [play.playerKnown, gameplay.world.missionPost]; play.playerKnown = 1; gameplay.world.missionPost = false;
        assert.throws(() => s.saveServerFailure(), /Login 없음/); core.ownerMode.challenge = true; assert.doesNotThrow(() => s.saveServerFailure());
        core.ownerMode.challenge = false; [play.playerKnown, gameplay.world.missionPost] = saved;
        s.broadcastConnectionPlayer(1);
        assert.equal(sent.length, 1); assert.equal(sent[0][0], 2); assert.equal(sent[0][1][1], 0x2b); assert.equal(sent[0][1][0x32], 1);
    } finally { s.dispose(); }
    assert.throws(() => s.saveServerFailure(), /반납/);
});

// 실제 31h 분배는 같은 Player 기록과 현재 추적 소비자를 사용한다.
test('CampaignSession TheWarBegins: 개발자 Player 진단 패킷', () => {
    const playerRecords = new ClientPlayerRecords(), logs = [], { s } = scene({ playerRecords });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); s.world().storage.bindGraphTrace((...args) => logs.push(args));
        const players = playerRecords.records(), view = new DataView(players.buffer, players.byteOffset, players.byteLength);
        players.set([65, 0], 180 + 12); view.setUint32(180 + 0x50, 0x23, true);
        const packet = new Uint8Array(11); packet.set([1, 0x31, 11, 0, 3, 0, 0, 0, 100, 112, 0]);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.ok(logs.some(([level, text]) => level === 29 && text === 'id:1 A Logged in\n'));
    } finally { s.dispose(); }
});

// 실제 31h 수신이 같은 월드 저장소의 스캔 주기와 현재 시각을 갱신한다.
test('CampaignSession TheWarBegins: 개발자 다리 스캔 주기 패킷', () => {
    const logs = [], { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const storage = s.world().storage;
        storage.bindGraphClock(() => 12.25); storage.bindGraphTrace((...args) => logs.push(args));
        const text = 'sbkp 1.2', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(storage.bridgeDecayPeriod, Math.fround(1.2));
        assert.deepEqual(storage.bridgeDecayScan, { first: 15000, last: 23001, cursor: 15000, next: 12.25 + Math.fround(1.2) });
        assert.deepEqual(logs, [[29, 'bkPERIOD now 1.200000\nresetting bridge killer\n']]);
    } finally { s.dispose(); }
});

// 캠페인 31h Subscriber 명령은 공유 Client 이름과 ID를 읽고 Fort를 변경하지 않는다.
test('CampaignSession TheWarBegins: 개발자 Subscriber 진단 패킷', () => {
    const subscriber = new ClientSubscriberGlobals(), gameplay = new ClientGameplayGlobals(subscriber), logs = [];
    subscriber.mySubscriber().value = 0xfffffffe; subscriber.handle().set([65, 66, 0]);
    const { s } = scene({ subscriberGlobals: subscriber, gameplayGlobals: gameplay });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); s.world().storage.bindGraphTrace((...args) => logs.push(args));
        subscriber.mySubscriber().value = 0xfffffffe; subscriber.handle().set([65, 66, 0]); // Load 이후 현재 공유 칸을 변경한다.
        const text = 'ssi 3 Name', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(subscriber.mySubscriber().value, 0xfffffffe); assert.deepEqual([...subscriber.handle().subarray(0, 3)], [65, 66, 0]);
        assert.deepEqual(logs, [[29, 'subid = -2 handle = AB\n']]);
    } finally { s.dispose(); }
});

// 동맹 명령은 같은 Player 참여 상태의 방향 비트와 표를 갱신한다.
test('CampaignSession TheWarBegins: 개발자 동맹 변경 패킷', () => {
    const sends = [], playerRecords = new ClientPlayerRecords(), { s } = scene({ playerRecords, ai: { participation: { sendAlliance: (...args) => sends.push(args) } } });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        const players = playerRecords.records(), view = new DataView(players.buffer, players.byteOffset, players.byteLength);
        const allies = playerRecords.alliances(); view.setUint32(180 + 0x54, view.getUint32(180 + 0x54, true) & ~4, true); allies[11] = 0;
        const text = 'cally 1 2', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(view.getUint32(180 + 0x54, true) & 4, 4); assert.equal(allies[11], 1);
        assert.equal(sends.length, 1); assert.equal(sends[0][0], 9); assert.equal(sends[0][1], 1); assert.equal(sends[0][2] & 4, 4);
    } finally { s.dispose(); }
});

// 개발자 그래프 진단은 같은 Session의 현재 그래프 기록을 출력한다.
test('CampaignSession TheWarBegins: 개발자 그래프 진단 패킷', () => {
    const logs = [], { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); s.world().storage.bindGraphTrace((...args) => logs.push(args));
        const record = s.world().storage.graph.records[0]; record.surfaces = 7; record.inUse = 1;
        const text = 'dg 0', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.deepEqual(logs, [[29, 'graph index: 0 numSurface: 7 inUse: 1\n']]);
    } finally { s.dispose(); }
});

// 개발자 삭제 패킷은 같은 Session의 반환된 슬롯을 삭제하지 않는다.
test('CampaignSession TheWarBegins: 개발자 빈 객체 삭제 패킷', () => {
    const { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const c = s.core(); let sid = c.pool.layout.serverFirst;
        // 현재 Pool에서 반환된 서버 슬롯을 선택한다.
        while (sid < c.pool.capacity && !(c.pool.slot(sid)[11] & 1)) sid += 1;
        assert.ok(sid < c.pool.capacity);
        const text = `de ${sid}`, packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(c.pool.slot(sid)[11] & 1, 1);
    } finally { s.dispose(); }
});

// 불완전한 개발자 HP 명령은 월드 변경 전에 같은 추적 장치로 오류를 알린다.
test('CampaignSession TheWarBegins: 개발자 HP 입력 오류 패킷', () => {
    const logs = [], { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); s.world().storage.bindGraphTrace((...args) => logs.push(args));
        const text = 'slhp 5', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.deepEqual(logs, [[29, 'bad command.\n']]);
    } finally { s.dispose(); }
});

// 전투 패널 명령은 같은 GameAux 설정을 바꾸고 현재 입력 큐 장치를 호출한다.
test('CampaignSession TheWarBegins: 개발자 패널 크기 패킷', () => {
    const gameplay = new ClientGameplayGlobals(), queue = new InputQueue(), services = {};
    bindCampaignClientInputServices({ input: () => queue }, services);
    const { s } = scene({ gameplayGlobals: gameplay, developerQueue: services.developerQueue });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); const text = 'cr 2 4', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.deepEqual([...gameplay.gameAux().missionSettings()].slice(5), [2, 4]);
        assert.deepEqual(queue.pop(false), { code: 0x02000065, x: 2, y: 4 }); assert.equal(queue.empty, true);
    } finally { s.dispose(); }
});

// 실제 31h 분배기는 create/scatter를 같은 Session의 Factory·Pool·CRT·World에 연결한다.
test('CampaignSession TheWarBegins: 개발자 생성과 분산 패킷', () => {
    const gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        let previous = s.world().objects();
        const created = [];
        // 두 명령을 실제 패킷 경계로 순서대로 전달하고 새 객체를 모은다.
        for (const text of ['create 154 2', 'scatter 154']) {
            const packet = new Uint8Array(9 + text.length);
            packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
            packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
            const current = s.world().objects();
            created.push(...current.filter(({ sid }) => !previous.some((old) => old.sid === sid))); previous = current;
        }
        assert.equal(created.length, 11); assert.equal(gameplay.gameAux().developerScatterRow, 5);
        assert.deepEqual(created[0].object, { type: 154, owner: 0, frame: 2, x: 20, y: 20 });
        assert.deepEqual(created.slice(1).map(({ object }) => [object.x, object.y]), [[3, 3], [6, 3], [9, 3], [12, 3], [15, 3], [18, 3], [21, 3], [24, 3], [27, 3], [30, 3]]);
    } finally { s.dispose(); }
});

// 실제 31h 분배기는 현재 Client 장치와 기록 관문을 공유한다.
test('CampaignSession TheWarBegins: 개발자 장치 명령 패킷', () => {
    const calls = [], gameplay = new ClientGameplayGlobals(), { s } = scene({ gameplayGlobals: gameplay,
        developerHeapTrace: (value) => calls.push(['heap', value]), developerQueryDirectDraw: () => calls.push(['query']), developerRecordLabel: (label) => calls.push(['label', label]) });
    const dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch);
        // 같은 31h 수신기로 각각 실제 장치 명령을 전달한다.
        for (const text of ['ht -1', 'qdd', 'al ignored']) {
            const packet = new Uint8Array(9 + text.length); packet.set([1, 0x31, packet.length, 0]);
            new DataView(packet.buffer).setUint32(4, text.length + 1, true); packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
            assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        }
        gameplay.cursor.recording = 1;
        const text = 'al named', packet = new Uint8Array(9 + text.length); packet.set([1, 0x31, packet.length, 0]);
        new DataView(packet.buffer).setUint32(4, text.length + 1, true); packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.deepEqual(calls, [['heap', true], ['query'], ['label', 'named']]);
    } finally { gameplay.cursor.recording = 0; s.dispose(); }
});

// 실제 31h 분배기는 도움말을 같은 월드의 추적 장치에 순서대로 전달한다.
test('CampaignSession TheWarBegins: 개발자 도움말 패킷', () => {
    const logs = [], { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); s.world().storage.bindGraphTrace((...args) => logs.push(args));
        const text = 'help', packet = new Uint8Array(9 + text.length);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(logs.length, 32);
        assert.deepEqual(logs[0], [29, 'setOwner(so) sid newowner - sets the owner of sid via server.\n']);
        assert.deepEqual(logs[31], [29, 'getPriest(gp) - sticks a enemy priest next to your priest\n']);
    } finally { s.dispose(); }
});

// 실제 세션의 그림 표와 31h 분배기로 같은 프레임 헤더를 추적한다.
test('CampaignSession TheWarBegins: 개발자 그림 진단 패킷', () => {
    const logs = [], { s } = scene(), dispatch = new RawPacketDispatch({ now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
    try {
        s.load(); s.registerCarrierCommandPrefix(dispatch); s.world().storage.bindGraphTrace((...args) => logs.push(args));
        const shape = s.core().shapes[154], header = shape.frames[0], text = 'dad 154', packet = new Uint8Array(9 + text.length);
        assert.ok(shape.loaded && shape.frameCount > 0 && header);
        packet.set([1, 0x31, packet.length, 0]); new DataView(packet.buffer).setUint32(4, text.length + 1, true);
        packet.set(Uint8Array.from(text, (letter) => letter.charCodeAt(0)), 8);
        assert.equal(dispatch.dispatch(new PacketConnection({ sender: 1 }), packet), true);
        assert.equal(logs.length, shape.frameCount);
        assert.deepEqual(logs[0], [29, `0: hx=${header.hotspotX} hy=${header.hotspotY} w=${header.width} h=${header.height} wx=${header.muzzleX} wy=${header.muzzleY}\n`]);
    } finally { s.dispose(); }
});

test('Session 희생 메뉴: 설치 전에는 거부하고 미션에서는 조용히 돌아오며 비미션에서만 SacrificeMenu Tell 을 연다(E1223)', () => {
    const gameplay = new ClientGameplayGlobals(); const { s } = scene({ gameplayGlobals: gameplay });
    try {
        const tells = []; assert.throws(() => s.showSacrificeMenu(100, (text) => tells.push(text)), /설치 전/);
        s.load(); const sid = s.world().create(83, 0); // 가상 80 의 현재 VT 가 있는 실제 자산이다.
        // 미션(missionPost)에서는 대상이나 Tell 장치가 없어도 레벨/문자열/UI 를 조회하지 않고 돌아온다.
        gameplay.world.missionPost = 1; s.showSacrificeMenu(sid, (text) => tells.push(text)); s.showSacrificeMenu(0, null); assert.deepEqual(tells, []);
        // 비미션: 범위 밖 대상·Tell 없음은 거부하고, 정상이면 `SacrificeMenu(대상,레벨,업그레이드)` 한 줄을 Tell 로 연다.
        gameplay.world.missionPost = 0; assert.throws(() => s.showSacrificeMenu(0, () => {}), /대상 SID 범위/); assert.throws(() => s.showSacrificeMenu(sid, null), /Tell 미연결/);
        s.showSacrificeMenu(sid, (text) => tells.push(text)); assert.equal(tells.length, 1); assert.equal(tells[0], `SacrificeMenu(${sid},0,1)`); // 새 자산은 레벨 0 이라 업그레이드 가능(레벨<3)이다.
    } finally { s.dispose(); }
});

test('Session 객체 메뉴 명령: Cast/Drop·기도는 설치 전 거부하고 설치 뒤 실제 본체로 전달하며 사제가 아니면 거부한다(E1225)', () => {
    const sent = []; const { s } = scene({ carrierRequest: (target, packet) => { sent.push([target, Array.from(packet)]); } });
    try {
        assert.throws(() => s.commandCarrierDrop(100, 0x0300011a, 100), /설치 전/); assert.throws(() => s.commandPriest(100, 0x030000de, 100), /현재 사제\/설치 계약/);
        s.load(); const plain = s.world().create(83, 0);
        // 사제가 아닌 자산(TYPE 83)에는 기도 명령을 거부한다(원문 TYPE 158 + 사제 가상 표 확인).
        assert.throws(() => s.commandPriest(plain, 0x030000de, plain), /현재 사제\/설치 계약/);
        // 현재 사제(TYPE 158·가상 표 0x50f210)의 기도 명령(0x030000de)은 packed 상위 WORD 를 희망 종류로 하는 기도 요청(메시지 0x6d)을 서버(9)로 보내고 1 을 돌려준다.
        const priest = s.world().create(158, 0); const raw = s.core().pool.slot(priest);
        assert.equal(raw[10], 158); assert.equal(new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true), 0x50f210);
        assert.equal(s.commandPriest(priest, 0x030000de, (0x20 << 16) | priest), 1);
        assert.deepEqual(sent, [[9, [1, 0x6d, 8, 0, priest & 0xff, priest >>> 8, 0x20, 0]]]);
        // Cast/Drop: 소유자가 로컬이 아닌 부모는 공통 메뉴로 넘기고 숫자를 돌려준다(예외·전송 없음).
        sent.length = 0; assert.equal(typeof s.commandCarrierDrop(plain, 0x0300011a, plain), 'number'); assert.deepEqual(sent, []);
    } finally { s.dispose(); }
});

// 쉬움 계열의 플레이어·동맹 조회는 적·데모·편집·LAN을 빼고 서비스가 준 난이도를 돌려준다. (2026-12-27 E3038: AGENTS.md 11차 변경)
test('CampaignSession 난이도 자원: 플레이어와 동맹 조회의 제외 경계', () => {
    let demo = 0; const gameplay = new ClientGameplayGlobals(), records = new ClientPlayerRecords();
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: records, missionOutcome: { demo: () => demo }, ai: { difficulty: () => 0, friendlyDifficulty: () => 4 } });
    const profile = localAiProfile(), view = new DataView(profile.buffer); view.setUint32(0x23c, 2, true); // 대본이 로컬 1번을 동맹으로 선언한 AI다.
    try {
        assert.equal(s.friendlyMissionDifficulty(1), 0); s.load(); gameplay.player.battleOwner = 1; gameplay.world.missionPost = true;
        assert.deepEqual([s.friendlyMissionDifficulty(1), s.friendlyMissionDifficulty(2, profile), s.friendlyMissionDifficulty(2)], [4, 4, 0]);
        view.setUint32(0x23c, 0, true); assert.equal(s.friendlyMissionDifficulty(2, profile), 0); view.setUint32(0x23c, 2, true); // 적은 제외한다.
        demo = 1; assert.equal(s.friendlyMissionDifficulty(1), 0); demo = 0;
        gameplay.world.editor = 1; assert.equal(s.friendlyMissionDifficulty(1), 0); gameplay.world.editor = 0;
        gameplay.world.missionPost = false; assert.equal(s.friendlyMissionDifficulty(1), 0); // LAN 일반 전투다.
    } finally { s.dispose(); }
});

// 실제 적 조회는 생성 전 대본 동맹·현재 로컬 마스크·데모·편집을 모두 검사한다.
test('CampaignSession 난이도 자원: 실제 로컬 동맹·데모·편집과 생성 전 설정 경계', () => {
    let demo = 0; const gameplay = new ClientGameplayGlobals(), records = new ClientPlayerRecords(), calls = []; // 별도 실제 Player·게임 전역의 수명을 소유한다.
    const { s } = scene({ gameplayGlobals: gameplay, playerRecords: records, missionOutcome: { demo: () => demo }, ai: { difficulty: (owner, enemy) => { calls.push([owner, enemy]); return 5; } } }); // 자원 조회에서 본체/행동은 생성하지 않는다.
    const profile = localAiProfile(), view = new DataView(profile.buffer); view.setUint32(0x23c, 0, true); // 미션 설정의 명시 동맹만 비운다.
    try {
        assert.equal(s.enemyMissionAiDifficulty(2, profile), 0); s.load(); gameplay.player.battleOwner = 1;
        assert.equal(s.enemyMissionAiDifficulty(2, profile), 5); assert.deepEqual(calls, [[2, true]]);
        view.setUint32(0x23c, 2, true); assert.equal(s.enemyMissionAiDifficulty(2, profile), 0);
        view.setUint32(0x23c, 0, true); new DataView(records.records().buffer).setUint32(180 + 0x54, 1 << 2, true); assert.equal(s.enemyMissionAiDifficulty(2, profile), 0);
        new DataView(records.records().buffer).setUint32(180 + 0x54, 0, true); demo = 1; assert.equal(s.enemyMissionAiDifficulty(2, profile), 0);
        demo = 0; gameplay.world.editor = 1; assert.equal(s.enemyMissionAiDifficulty(2, profile), 0);
        gameplay.world.editor = 0; gameplay.player.battleOwner = 9; assert.equal(s.enemyMissionAiDifficulty(2, profile), 0);
        assert.deepEqual(calls, [[2, true]]);
    } finally { s.dispose(); }
});
