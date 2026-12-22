// 실제 앱 장기 소유자를 공통 State 정리 부모에 연결한다. 앱의 State7과 미션 이탈에서 사용한다.
import { cleanupClientStateWorld } from './client-state-world-cleanup.js';
import { invokeHostExtension } from '../platform/host-extensions.js'; // 웹 기본 오류와 Electron 현재 Client의 메타 이탈을 구분한다.
import { cancelClientCursorForState } from './client-cursor-state-cleanup.js';
import { ProductionMaintenancePanel } from './raw-production-maintenance.js';
import { writeSceneMusicSongEndBits } from '../audio/scene-music.js';

// 새 HUD는 유지하고 이전 World의 비소유 입력·표시 참조와 실제 Runtime만 반납한다.
export function retireNetstormStateWorld(app) {
    const world = app._campaignWorld;
    if (!world || world.session().connectionCallbackActive()) throw new Error('State Runtime 반납의 실제 World 수명 오류');
    world.session().retireRecovery(); // Native 저장·자식 정리가 끝난 Runtime 반납 위치에서 같은 저장 세대를 닫는다.
    app.platform?.extensions?.invoke('battle.retireContext', () => undefined, app, world); // 호스트의 같은 LAN 전투만 반납하며 웹 기본 경로에는 효과가 없다.
    app._rememberClientWorldName(); // 실제 게임 World의 현재 이름을 반납 전에 별도 메뉴 사본으로 남긴다.
    app._clientGump.releaseFormHost();
    app._campaignWorld = null; app._campaignWorldMissionToken = 0; app._campaignUserInput = null;
    world.dispose();
}

// 현재 Client·표면·시계·UI·음향을 빌려 전체 정리를 실행한다. saveFort는 Fort snapshot, saveBattle은 일반 전투 phase14의 실제 저장 장치다. saveFort 생략 시 기존 Session snapshot을 사용한다.
export function cleanupNetstormStateWorld(app, reason, { saveFort, saveBattle } = {}) {
    // 모드 DOM이 빌린 정지를 원래 부모의 정지/Runtime 정리보다 먼저 돌려준다.
    app._closeModPanel?.(false);
    // 비동기 종료에는 마지막 공개 상태 사본만 남긴다. 원래 Runtime 반납 순서는 그대로 이어간다.
    app._mods?.end(reason === 1 ? 'replace' : 'leave');
    const clock = app._gameClock, storage = app._surfaceStorage, gameplay = app._clientGameplay, gump = app._clientGump;
    if (!clock || !storage || !gameplay || !gump || !app._clientSoundPlayer) throw new Error('앱 전체 State 정리의 실제 장기 수명 누락');
    // 기존 Gump 일괄 삭제보다 먼저 추가 안내의 serial 등록과 자기 줄을 반납한다.
    app._clearCampaignTutorialObjective();
    // 실제 앱은 구동기 전후에도 같은 Client 기한을 보유한다. 독립 호출자는 자신이 제공한 실제 구동기의 기한을 쓴다.
    const audio = {
        writeSongEndBits: (bits) => { if (app._clientSceneMusicState) writeSceneMusicSongEndBits(app._clientSceneMusicState, bits); else if (app._sceneMusic) app._sceneMusic.writeSongEndBits(bits); },
        popMute: () => { app._clientSoundPlayer.popMute(); app._audio?.popMute(); },
        startScene: (battle) => app._startClientSceneMusicForState(Boolean(battle)),
        sounds: () => app._clientSoundPlayer,
    };
    // 각 장치는 현재 실제 Client 저장소를 사용하며 조회용 대체 Session을 만들지 않는다.
    const client = {
        paused: () => clock.paused(), popGamePause: () => clock.popGamePause(), resetGameClock: () => clock.resetGameClock(),
        wallSeconds: () => clock.wallSeconds(), interpretStateOptions: () => app._interpretClientStateOptions(),
    };
    const context = {
        gameplay, storage, currentStorage: storage, local: app._clientLocal, players: app._clientPlayers,
        coreData: app._clientCoreData, kernel: app._clientKernel, connections: app._clientConnections,
        sp: app._clientSp.store(), templates: app._clientTemplates, chat: app._clientChatChannels,
        activity: app._clientConnectionActivity, random: app._clientRandom, popupState: app._clientHelpPopup,
        nsInfo: app._clientNsInfo, kencloud: app._clientKencloud, audio, client, gameTime: () => clock.time().game,
    };
    cleanupClientStateWorld(reason, context, {
        saveFort, saveBattle,
        assertion: (line) => { throw new Error(`원문 State 중복 모드 진단: ${line}`); },
        cancelInitialCursor: () => cancelClientCursorForState({ gameplayGlobals: () => gameplay, getRenderer: () => app._clientRenderer }, storage),
        refreshSp: () => app._refreshCampaignStormPower(), selectCursor: (number) => { app._campaignCursor = number; app._applyCursor(); },
        leaveMetamap: () => invokeHostExtension(app.platform?.extensions, 'state.leaveMetamap', () => { throw new Error('전체 State 정리의 선택된 실제 외부 장치 누락'); }, app),
        killGumps: () => gump.lifetime().killExceptType(() => 11),
        cleanupGumps: () => {
            app._gameMenuButton?.destroy(); app._gameMenuButton = null; app._rotateButton?.destroy(); app._rotateButton = null;
            app._campaignProduction?.knowledge?.dispose(); app._campaignProduction?.ui?.close(); app._campaignProduction?.hud?.close();
            gump.lifetime().cleanup(); gump.releaseFormHost(); app._campaignProduction = null;
        },
        replaceUber: () => {
            app._campaignProduction = { session: null, panel: new ProductionMaintenancePanel(), maintenance: null, ui: null, worldBound: false };
            app._createCampaignProductionHud(app._campaignProduction);
        },
        retireRuntime: () => retireNetstormStateWorld(app),
    });
    // 실제 부모가 모두 해제한 메뉴 정지 깊이의 호스트 보유 표식도 반납한다.
    app._menuPauseDepth = 0; app._menuMuteDepth = 0;
}
