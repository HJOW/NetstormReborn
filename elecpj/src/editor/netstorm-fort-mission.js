// 같은 실제 Fort를 반납하고 현재 Guide 요청으로 미션 State7/8을 설치하는 공통 앱 부모다.
import { pauseMissionWorldEntry } from '../../../webpj/www/core/mission-lifecycle.js';
import { pauseMissionFrameForDialog } from '../../../webpj/www/core/raw-mission-frame-gate.js';
import { captureCampaignMissionStarting, runCampaignMissionStarting } from '../../../webpj/www/core/campaign-client-services.js';
import { cleanupNetstormStateWorld } from '../../../webpj/www/core/netstorm-state-world.js';

// capture는 정리 전에, 새 음악/정지/실제 World는 State7 몸체에서 실행한다. cleanupDevices는 현재 Fort 범위가 제공한 저장 장치만 전달한다.
export function runNetstormFortMissionStarting(app, request, cleanupDevices) {
    const previous = app._campaignWorld, guide = app._clientGuide; // 같은 이전 World와 장기 Client를 호출 동안 빌린다.
    if (!previous || !guide?.current() || guide.fortRequest() !== request) throw new Error('Fort 미션 State7의 실제 이전 World/Guide 요청 계약');
    const client = app._campaignStateClient(); // 수명 관문 뒤 선택된 실제 State 장치를 빌린다.
    runCampaignMissionStarting(client, () => {
        captureCampaignMissionStarting(client, request);
        cleanupNetstormStateWorld(app, 1, cleanupDevices); app._beginSceneMusic();
        pauseMissionWorldEntry(() => Boolean(app._clientGuide.current()), () => pauseMissionFrameForDialog(app._clientGuide.current().runtime.gate, () => app._gameClock.paused(), () => app._gameClock.pushGamePause()));
        const world = app._installCampaignWorld({}, { x: app._layout.logicalWidth, y: app._layout.logicalHeight }); // 현재 요청이 가진 Fort/Zone을 사용하는 새 실제 미션이다.
        world.prepareLocalConnectionForState();
    }, (address, port) => {
        if (!app._campaignWorld || app._campaignWorld === previous) throw new Error('Fort 미션 State8의 새 실제 World 누락');
        app._campaignWorld.session().connectLocalConnectionForState(address, port);
    });
}
