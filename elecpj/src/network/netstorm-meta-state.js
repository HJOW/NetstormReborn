// State19의 실제 Client·Fort·화면 장치를 같은 앱 수명에서 구성하고 메타 World를 설치한다.
// cpppj client/UberMeta.inc의 InstallMetaNativeState와 PrepareMetaWorldRuntime에 대응한다(3차 LAN 메타, 2026-12-18 E2768).
// 사용: installNetstormMetaState(app, context, files, devices, network)를 자연 상태 분배기의 current19에서 한 번 호출한다.
import { CampaignGameWorld } from '../../../webpj/www/core/campaign-game-world.js';
import { loadClientSystemNewsTime, refreshClientChatRankPrefix } from '../../../webpj/www/core/client-chat-runtime.js';
import { installNativeMetaStateAsync } from './native-meta-state.js';
import { makeMetaWorldInstall } from './meta-world-install.js';
import { refreshProductMetaChatMode } from './client-meta-chat.js';
import { registerMetaImageSession } from './session-meta-participant-image.js';
import { loadFortCoreData } from '../../../webpj/www/editor/fort-core-data-load.js';
import { EditorFortFileDevices } from '../../../webpj/www/editor/editor-fort-file-devices.js';
import { SoloMapFileSpec } from '../../../webpj/www/editor/solo-map-catalog.js';

// 원문 Fort 경로의 UTF-8 BYTE를 한 문자당 한 바이트 문자열로 넘긴다.
function rawPath(value) { return String.fromCharCode(...new TextEncoder().encode(value)); }

// 편집 설치가 만든 같은 사용자 Fort 장치를 재사용하고 없으면 같은 보호 workspace로 한 번 만든다.
function fortPaths(app, context, files, diagnostic) {
    const editor = context.editor;
    if (editor.paths) return editor.paths;
    const spec = editor.fileSpec ??= new SoloMapFileSpec();
    editor.paths = new EditorFortFileDevices(files.work, files.source, app._gameData, { currentName: () => app._clientFort.current(), selectFileSpec: () => spec.selectFort(), fileSpecKey: () => spec.current(),
        resolve: name => files.resolve(name), prepare: name => files.prepare(name), assertion: line => diagnostic('file', line) });
    return editor.paths;
}

// 같은 Client의 현재 Fort·Core를 읽어 새 로그인 없이 메타 파생 객체용 World를 게시한다.
function prepareMetaWorld(app, context, client) {
    if (app._campaignWorld || context.local.state().current[0] !== 19) throw new Error('메타 World의 실제 State19·빈 World 계약');
    const install = makeMetaWorldInstall(), configure = install.configureOwner; let owner = null;
    install.configureOwner = current => { configure(current); owner = current; };
    const services = { ...app._campaignGameplayServices(), ...app._campaignSharedServices(), install: app._campaignInstallServices(), localLogin: undefined,
        adoptPreparedWorld: true, adoptInitializedPlayers: true, metaWorld: true, worldInstall: install, missionFortRequest: undefined,
        challengeGlobals: client.challengeGlobals(), templateStorage: context.templates, cameraCommit: camera => app._commitCampaignCamera(camera),
        editorIslandGreen: () => app._clientPaletteScreen.colors().basic[2] }; // 참가자 섬 bitmap 분류의 현재 GREEN 팔레트다(편집 설치와 같은 조회).
    const world = new CampaignGameWorld(app._gameAssets, app._gameData.files, {}, app._clientFort.current(), services, { x: app._layout.logicalWidth, y: app._layout.logicalHeight });
    app._campaignWorld = world; app._campaignWorldMissionToken = 0; // 부분 설치 실패도 기존 World 정리 경로가 반납한다.
    context.gameplay.bindRuntimeOwner(world.session(), world); registerMetaImageSession(world.session(), owner);
    // 원문 metaInput처럼 메타 World의 선택·키 입력을 준비한다. 장면의 포인터 분배는 bindMetaPointer가 이 입력에 결속한다.
    if (app._campaignUserInput) throw new Error('메타 World의 이전 사용자 입력 수명 잔류');
    app._createCampaignUserInput(world);
    // 메타 장면의 Gump Form은 같은 Session의 실제 Form 호스트를 빌린다(cpppj 메타 메뉴가 같은 Form을 쓰는 경계).
    app._clientGump.setFormHost(world.session().gumpFormHost());
    return world;
}

// 원문 호출 순서는 native-meta-state.js 본문이 지키며 여기서는 실제 장치만 연결한다.
export async function installNetstormMetaState(app, context, files, devices, network, { request, diagnostic = () => {} } = {}) {
    const local = context.local, game = context.gameplay, storage = context.storage, state = local.state();
    const client = network.client();
    if (typeof request !== 'function') throw new TypeError('State19 요청의 실제 상태 부모 필요');
    const paths = fortPaths(app, context, files, diagnostic);
    // 원문 전역을 복사하지 않고 같은 장기 저장소를 조회·쓰기한다.
    const g = {
        state, background: context.html.text.background, player: game.player, challenge: client.challengeGlobals(),
        get cdPresent() { return local.metaCdPresent().value; }, set cdPresent(value) { local.metaCdPresent().value = value >>> 0; },
        get metamap() { return storage.ownerMode.challenge; }, set metamap(value) { storage.ownerMode.challenge = Boolean(value); },
        get server() { return game.server().value; }, set server(value) { game.server().value = Boolean(value); },
        get boss() { return game.boss().value; }, set boss(value) { game.boss().value = Boolean(value); },
        get pending() { return local.metaPending().value; }, set pending(value) { local.metaPending().value = value >>> 0; },
        get hudCommand() { return local.hudModeCommand().value; },
        activity: { set deadline(value) { local.activityEnd().value = value; } },
    };
    const load = { ...paths.bindLoad({ wrongName: () => diagnostic('load', '파일명 불일치'), tooManyTypes: () => diagnostic('load', 'TYPE 개수'), rejectFile: raw => files.work.remove(raw) }),
        typeCount: () => storage.types.length | 0, currentSlot: () => game.player.templateOwner, refreshTitle: () => app._refreshFortWindowTitle() };
    let depth = 0;
    const coreContext = {
        get missionPost() { return game.world.missionPost; }, get editor() { return game.world.editor; }, get metamap() { return storage.ownerMode.challenge; },
        player: game.player, core: context.coreData, get loadingDepth() { return depth; }, set loadingDepth(value) { depth = value >>> 0; },
        seed: () => { const random = context.random; return { get value() { return random.fortCoreSeed; }, set value(value) { random.fortCoreSeed = value >>> 0; } }; },
        assertion: (expression, file, line) => storage.assertDisplay(expression, file, line),
        refreshRank: () => refreshClientChatRankPrefix(client, app._gameAssets, app._surfaceStorage), invalidData: () => { game.patchDiagnostic().value = game.patchSample().value >>> 0; },
    };
    const hooks = {
        fortPalette: () => app._gameData.pathSpec('fortPal'),
        applyPalette: path => app._changeClientFortPalette(path),
        cleanup: reason => devices.cleanupWorld(reason),
        checkCd: () => 0, // Electron 판은 CD 검사를 하지 않으며 다른 State와 같은 0(없음)을 쓴다.
        initializeRenderer: () => game.camera().initializeNativeRenderer(app._layout.logicalWidth, app._layout.logicalHeight, game.worldCells().value, context.kencloud.worldRedraw(), game.mapRevision()),
        assertion: line => storage.assertDisplay('CS->listsInitialized', '.\\State.cpp', line),
        request,
        selectCore: (owner, templateOwner) => context.coreData.select(game.player, storage.ownerMode.challenge ? 1 : 0, owner, templateOwner),
        currentFortPath: () => paths.prepareCurrent(),
        loadFort: (owner, path) => context.templates.loadFile(owner, {}, rawPath(path), load),
        loadCore: (owner, minimum) => { loadFortCoreData(context.templates, owner, minimum, coreContext); prepareMetaWorld(app, context, client); },
        hud: (command, mode) => { app._campaignProduction.ui.routeHudModeCommands(true); app._clientGump.input().route(command, mode, 0, true); },
        wallSeconds: () => app._gameClock.wallSeconds(),
        loadNewsTime: () => loadClientSystemNewsTime(client),
        battleChannel: mode => refreshProductMetaChatMode(app, client, mode),
        inputVisible: visible => app._campaignProduction.ui.chat()?.setInput(visible),
    };
    // 대기 뒤에는 같은 Client와 State19 소유를 다시 확인한다.
    return installNativeMetaStateAsync(g, hooks, () => {
        if (app._clientLocal !== local || local.state() !== state || state.current[0] !== 19) throw new Error('State19 대기 중 Client/State 교체');
    });
}
