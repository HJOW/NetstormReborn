// 실제 Netstorm 앱의 장기 Client와 편집 준비 부모를 연결한다. 새로운 Player/World/난수/설정 사본은 만들지 않는다.
import { cleanupNetstormStateWorld } from '../../../webpj/www/core/netstorm-state-world.js';
import { sendBattleLeaveForState } from '../../../webpj/www/core/raw-battle-leave.js';

// 같은 실제 앱을 Native Fort 준비/서비스 조립이 사용하는 명시 context와 선택 UI 장치로 보인다.
export function makeNetstormEditorClient(app, editor) {
    if (!editor || typeof editor !== 'object') throw new TypeError('편집 앱의 같은 장기 Editor owner 필요');
    const shared = app._campaignSharedServices(), storage = shared.surfaceStorage, clock = app._gameClock;
    if (!storage || !shared.processKernel || !app._clientGump || !app._clientRenderer || !app._layout) throw new Error('편집 앱의 실제 Client 표면/Kernel/Gump/Renderer 수명 미설치');
    const surface = { ownerMode: storage.ownerMode, gameAux: () => storage.gameAux, usesNativeTransmissionDevices: () => storage.usesNativeTransmissionDevices(), assertDisplay: (...args) => storage.assertDisplay(...args) }; // 공통 Client getter 계약에 같은 표면/진단만 빌린다.
    const client = {
        ...app._campaignChatClient(),
        surfaceStorage: () => surface, playerRecords: () => app._clientPlayers, connectionGlobals: () => app._clientConnections, localStateGlobals: () => app._clientLocal, connectionActivityGlobals: () => app._clientConnectionActivity,
        screenWidth: () => app._layout.logicalWidth, screenHeight: () => app._layout.logicalHeight,
        paused: () => clock.paused(), popGamePause: () => clock.popGamePause(), resetGameClock: () => clock.resetGameClock(), wallSeconds: () => clock.wallSeconds(), interpretStateOptions: () => app._interpretClientStateOptions(),
    };
    // CPP EditorRuntime::Hooks와 같은 선택적 기록/로컬 장치 경계다. 실제 양끝 반납은 전송/등록표가 처리한다.
    editor.hooks = () => ({ now: () => clock.wallSeconds() >>> 0, record: () => {}, terminate: (node) => app._clientConnections.disconnect(node.sender | 0), close: () => {}, release: () => {} });
    const context = {
        editor, client, storage, currentStorage: storage, gameplay: shared.gameplayGlobals, local: shared.localStateGlobals, players: shared.playerRecords, coreData: shared.coreDataGlobals,
        random: shared.randomGlobals, spGlobals: shared.spGlobals, sp: shared.spGlobals.store(), kernel: shared.processKernel, connections: shared.connectionRegistry, activity: shared.connectionActivityGlobals,
        templates: shared.templateStorage, subscribers: shared.subscriberGlobals, kencloud: shared.kencloudGlobals, html: shared.htmlWindowGlobals, missionOptions: shared.gameplayGlobals.battleOptionsOwner(),
    };
    const devices = {
        cleanupWorld: (reason) => cleanupNetstormStateWorld(app, reason),
        // 같은 State 정리가 만든 HUD에 초기화된 현재 다리 옵션을 반영한다.
        syncProductionOptions: () => { if (!app._campaignProduction?.ui) throw new Error('편집 다리 옵션의 실제 HUD 누락'); app._campaignProduction.ui.syncBridgeSlots(); },
        commandGump: () => app._clientChatWindows.window.current,
        bubbleGump: (target, event, first, second) => app._clientGump.events().bubble(target, event, first, second),
        leaveBattle: () => {
            const world = app._campaignWorld; if (!world) throw new Error('Native Editor 앞단의 이전 Battle 실제 World 누락');
            sendBattleLeaveForState(world.session());
        },
    };
    return { context, devices };
}
