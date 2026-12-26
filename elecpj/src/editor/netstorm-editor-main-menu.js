// 편집기 State3의 실제 Client 준비·HUD·이름·Guide·후처리를 기존 Native 부모에 연결한다.
import { installNativeMainMenuState } from '../../../webpj/www/core/native-main-menu-state.js';
import { hostDisplayShadow } from '../platform/host-display-shadow.js'; // CPP 호스트 화면 등록 노드(EL-9-74)다.
import { installNativeIntroState, completeNativeTitleState } from '../../../webpj/www/core/native-intro-state.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { prepareNativeFortState } from './native-fort-state.js';
import { applyExistingEditorAfterCheckpoint } from './existing-editor-after-checkpoint.js';
import { checkRecoveryStartupState } from './startup-recovery-read.js'; // 시작 질문의 복구 읽기와 거절 안내를 부팅 메뉴에 잇는다. (2026-12-09 WB04-E1872)
import { makeClientSavedStateReader } from './client-saved-state-reader.js';
import { deleteClientSavedState } from './client-saved-state-delete.js';
import { makeNetstormFortMusic } from './netstorm-fort-music.js';
import { installSessionEditorPlayers } from './session-editor-players.js';
import { netstormNativeTitle } from './netstorm-native-title.js';
import { prepareNativeMainMenuActivity } from './native-main-menu-activity.js'; // 실제 Blank의 메인 부모 생성 위치다.

// 아직 연결하지 않은 선택 분기는 그 도달 위치에서 거부한다. 앞선 Native 효과를 되돌리거나 성공값으로 덮지 않는다.
function missing(branch) { throw new Error('편집 메인 메뉴의 선택된 실제 장치 미연결:' + branch); }

// Native Tell 뒤 현재 이름 기록→동일 준비 World/실행 중 checkpoint 확인→실제 Player/맵 후처리 순서를 보존한다.
export function reinstallNetstormEditorPlayers(app, active) {
    app._gameData.set('lastEditFort', app._clientFort.current());
    if (!active || active.world !== app._campaignWorld || !active.install.checkpoint.owns(active.owner) || active.world.session().world() !== active.owner.world || !active.install.checkpoint.state.running) throw new Error('Tell 뒤 편집 Player 재설치의 같은 실제 준비 World/checkpoint 범위 누락');
    installSessionEditorPlayers(active.owner, active.install.checkpoint.world.state);
}

// Session이 없어져도 같은 장기 Client의 원문 상태/파일 고리를 사용한다. 이 함수는 World를 생성하지 않는다.
export function installNetstormEditorMainMenu(app, context, devices, state, savedState, controls = {}) {
    const local = context.local, data = app._gameData, music = app._clientSceneMusicState;
    if (!music || !app._mainMenu) throw new Error('편집 메인 메뉴의 실제 Client 음악/표시 수명 누락');
    const reader = makeClientSavedStateReader({ local, coreData: context.coreData, players: context.players, fort: app._clientFort,
        gameplay: context.gameplay, fileNames: context.editor.fileNames ??= new RawFileName(), device: savedState });
    const globals = { state: local.state(), sourceType: local.sourceType(), outcome: { get value() { return music.resultState; }, set value(value) { music.resultState = value; } },
        firstMenu: local.firstMenuPending(), battle: () => context.storage.ownerMode.battle, editor: { get value() { return context.gameplay.world.editor; } },
        background: context.html.text.background, currentName: app._clientFort.currentBytes(), pendingName: app._clientFort.pendingBytes(), tellTips: () => local.tellTips().value,
        referenceValidationNotice: false };
    // 원문 결과 선택→cleanup→메뉴 음악 요청의 잠금을 같은 실제 감독에서 유지한다.
    const audio = makeNetstormFortMusic(app, controls.requestMusic), requestMusic = audio.request;
    const hud = (command) => { app._campaignProduction.ui.routeHudModeCommands(true); app._clientGump.input().route(command, 1, 0, true); };
    return installNativeMainMenuState(globals, {
        configInt: (key) => data.readInt(key, 0).value, request: (selected) => state.request(selected),
        deleteSavedState: () => controls.deleteSavedState ? controls.deleteSavedState() : deleteClientSavedState(context.editor.fileNames, savedState), requestMusic,
        sourceBackground: (type) => {
            const record = context.storage.types[type]; if (!record) throw new RangeError('메인 메뉴 출처 TYPE 범위');
            return data.files.read('d/' + record.name + '.gif') !== null ? record.name : null;
        },
        leaveBattle: devices.leaveBattle,
        prefix: () => { prepareNativeFortState(false, context, devices); hostDisplayShadow(app).openBackgroundGif(context.html.text.background); audio.restore(); }, hudPrefix: () => hud(local.hudModeCommand().value),
        title: () => app._refreshFortWindowTitle(), closeGuide: () => app._clientGuide.close(), tell: (section) => {
            hostDisplayShadow(app).composeMainMenu(); // CPP Tell→Compose→SetControls의 메뉴 묶음 등록 노드(EL-9-74)다.
            if (section === 'Blank') prepareNativeMainMenuActivity(app);
            return app._openTell(section);
        },
        startup: () => checkRecoveryStartupState({ app, startup: { ...controls.startup, configInt: (key) => data.readInt(key, 0).value, readSavedState: () => reader.inspect(), wallSeconds: () => app._gameClock.wallSeconds() } }),
        editorPlayers: () => { if (typeof controls.editorPlayers !== 'function') missing('Tell 뒤 편집 Player 재설치'); controls.editorPlayers(); },
        changedState: () => { if (typeof controls.installPreparedFort !== 'function') missing('같은 준비 Fort 이어 설치'); return controls.installPreparedFort(); },
        tail: () => {
            applyExistingEditorAfterCheckpoint(local, app._clientInputQueue, { hud, wallSeconds: () => app._gameClock.wallSeconds(), requestMusic,
                fortPalette: () => app._changeClientFortPalette(data.pathSpec('fortPal')) });
            app._displayDirty = true; app._mainMenu.dirty = true;
        },
    });
}

// State3가 같은 Poll에서 즉시 요청한 인트로도 원문 부모에 맡긴다. 현재 언어의 영상이 없으면 영어 영상을 쓰고(D14), 그것도 없으면 원문의 열기 실패와 같이 재생기 없이 메뉴로 넘어간다.
// 재생 장치는 메인 메뉴 단추와 같은 확장(intro.open·intro.active·intro.mark)이다. (2026-12-26 E3035)
export function installNetstormEditorIntro(app, context, devices, state, controls = {}) {
    const { gameplay, storage, local } = context;
    const title = local.state().current[0] === 42 ? netstormNativeTitle(app, true) : null; // 다른 인트로 상태는 제목 장치를 만들지 않는다.
    const hooks = {
        cleanup: () => devices.cleanupWorld(0), hideChatInput: () => app._campaignProduction.ui.chat().setInput(false),
        hideChat: () => { const command = devices.commandGump(); if (command) devices.bubbleGump(command, 0x02000088, 0, 0); },
        core: () => { gameplay.player.fortMode = true; context.coreData.select(gameplay.player, 0, 1, 1); },
        renderer: () => gameplay.camera().initializeNativeRenderer(context.client.screenWidth(), context.client.screenHeight(), gameplay.worldCells().value, context.kencloud.worldRedraw(), gameplay.mapRevision()),
        hud: () => { app._campaignProduction.ui.routeHudModeCommands(true); app._clientGump.input().route(local.hudModeCommand().value, 1, 0, true); },
        moviePath: () => app._gameData.pathSpec('introMovie'), markIntro: () => { if (!app.platform.extensions.invoke('intro.mark', () => false, app)) app._gameData.set('intro', 1); },
        openMovie: (name) => {
            hostDisplayShadow(app).openIntroMovie(); // CPP RawMovieControls::Open의 등록 노드(EL-9-74)
            if (controls.introMovie?.open) { controls.introMovie.open(name); return; }
            if (app.platform.extensions.has('intro.open')) { app.platform.extensions.invoke('intro.open', () => false, app, name); return; }
            if (app._gameData.files.read(name) !== null) missing('존재하는 인트로 영상 재생 장치');
        },
        movieActive: () => Boolean(controls.introMovie?.active() ?? app.platform.extensions.invoke('intro.active', () => false, app)), request: (selected) => state.request(selected),
        titleSplash: () => title.begin(), restoreTitlePalette: () => title.restorePalette(), titleCursor: (show) => title.cursor(show),
    };
    if (title?.completed()) return completeNativeTitleState(local.state(), hooks);
    return installNativeIntroState({ state: local.state(), fort: { get value() { return storage.ownerMode.fort; }, set value(value) { storage.ownerMode.fort = value; } },
        server: gameplay.server(), boss: gameplay.boss(), pendingName: app._clientFort.pendingBytes() }, hooks);
}
