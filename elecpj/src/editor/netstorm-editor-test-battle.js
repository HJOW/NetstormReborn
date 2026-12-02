// 실제 편집 Test Battle의 Guide 교체와 State7 앞단을 같은 앱의 기존 미션 부모에 연결한다.
import { runTutorialMissionStage, pauseMissionWorldEntry } from '../../../webpj/www/core/mission-lifecycle.js';
import { pauseMissionFrameForDialog } from '../../../webpj/www/core/raw-mission-frame-gate.js';
import { captureCampaignMissionStarting, runCampaignMissionStarting } from '../../../webpj/www/core/campaign-client-services.js';
import { cleanupNetstormStateWorld } from '../../../webpj/www/core/netstorm-state-world.js';

// 기존 미션의 실제 종료/반납과 새 공장 뒤 mode64 쓰기를 원문 호출 위치에 제공한다.
export function makeNetstormEditorTestGuide(app, scenario) {
    const guide = app._clientGuide;
    if (!guide) throw new Error('편집 Test Battle의 같은 Client Guide 미연결');
    return {
        current: () => Boolean(guide.current()),
        finish: () => { const current = guide.current(); if (!current) throw new Error('편집 Test Battle의 현재 Guide 종료 계약'); if (current.runtime.guided) runTutorialMissionStage(current.runtime.state, 6, {}); },
        release: () => guide.close(),
        create: (name) => {
            // 사용자 작업본의 Script·별칭 Fort·재시작은 같은 보호 파일 namespace를 계속 사용한다.
            const source = (path) => scenario.readForMission(name, path);
            guide.begin(name, 0, 0, source); app._markSkirmishRun(name);
            app._lastCampaignMission = { name, demo: 0, mode: 1, source }; app._displayDirty = true;
        },
        mode: (value) => { const current = guide.current(); if (!current) throw new Error('편집 Test Battle 공장 뒤 실제 Runtime 누락'); current.runtime.mode64 = value >>> 0; },
    };
}

// 이미 살아 있는 Editor는 State7의 capture 뒤 전체 정리 위치에서 반납한다. World 없는 일반 웹 진입과 분리한다.
export function runNetstormEditorTestBattleStarting(app, request) {
    const previous = app._campaignWorld, current = app._clientGuide?.current();
    if (!previous || !app._clientGameplay.world.editor || !current || current.runtime.mode64 !== 1 || app._clientGuide.fortRequest() !== request) throw new Error('편집 Test Battle State7의 실제 이전 World/Guide 요청 계약');
    const client = app._campaignStateClient();
    runCampaignMissionStarting(client, () => {
        captureCampaignMissionStarting(client, request);
        cleanupNetstormStateWorld(app, 1); app._beginSceneMusic();
        pauseMissionWorldEntry(() => Boolean(app._clientGuide.current()), () => pauseMissionFrameForDialog(app._clientGuide.current().runtime.gate, () => app._gameClock.paused(), () => app._gameClock.pushGamePause()));
        const world = app._installCampaignWorld({}, { x: app._layout.logicalWidth, y: app._layout.logicalHeight });
        world.prepareLocalConnectionForState();
    }, (address, port) => {
        if (!app._campaignWorld || app._campaignWorld === previous) throw new Error('편집 Test Battle State8의 새 실제 World 누락');
        app._campaignWorld.session().connectLocalConnectionForState(address, port);
    });
}
