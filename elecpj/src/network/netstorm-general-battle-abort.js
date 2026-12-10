// 실제 일반 Client의 중단/이탈 상태와 고정 사용자 저장 삭제를 원문 부모에 연결한다.
import { finalizeNetstormBattleLeave } from './netstorm-battle-leave-finalize.js';
import { prepareBattleAbortState, prepareBattleLeaveState } from '../../../webpj/www/core/raw-battle-leave.js';

// 현재 Client의 같은 상태·결과·모드만 빌리며 저장/상태 성공을 선행하지 않는다.
function globals(app, context) {
    if (app._clientLocal !== context.local || app._clientGameplay !== context.gameplay || app._surfaceStorage !== context.storage || !app._clientSceneMusicState) throw new Error('일반 중단의 같은 실제 Client/결과 수명 누락');
    const music = app._clientSceneMusicState;
    return { state: context.local.state(), abortPending: context.local.abortPending(), outcome: { get value() { return music.resultState; }, set value(value) { music.resultState = value >>> 0; } },
        missionPost: () => context.gameplay.world.missionPost, editor: () => context.gameplay.world.editor, metamap: () => context.storage.ownerMode.challenge, battle: () => context.storage.ownerMode.battle };
}
// 타이머 Abort는 원문 중단/+84 store/삭제 순서만 실행한다. World 반납은 다음 State Poll에 남긴다.
export function abortNetstormGeneralBattle(app, context, deleteSaved) { return prepareBattleAbortState(globals(app, context), deleteSaved); }
// 양수 LeaveBattle의 이유2/3/9 및 두 삭제를 같은 상태에 실행한다. 원격 패널티는 선택된 실제 Session만 허용한다.
export function leaveNetstormGeneralBattle(app, context, reason, deleteSaved) {
    return prepareBattleLeaveState(reason, { abort: globals(app, context), scriptBreak: context.local.scriptBreak(), sourceType: context.local.sourceType(), playerKnown: () => context.gameplay.player.playerKnown }, deleteSaved, () => {
        const network = app.platform.extensions.invoke('network.client', () => { throw new Error('일반 이탈의 실제 Native 저장 Client 미연결'); }, app);
        finalizeNetstormBattleLeave(app, network, reason);
    });
}
