// CPP의 동기 MOD End를 Worker 완료 장벽으로 옮겨 State7 정리보다 먼저 끝낸다.
const BLOCKS = ['old', 'phase', 'immediate', 'current', 'next']; // 기다림 전후 같은 Native 물리만 허용한다.

// 작업 없는 종료는 null이다. 실제 종료가 있으면 마지막 오류/설정 저장까지 기다리고 낡은 World로 진행하지 않는다.
export function endGeneralBattleModsForState(app) {
    const local = app._clientLocal, state = local.state(), world = app._campaignWorld, mods = app._mods;
    if (state.current[0] !== 7 || world?.session().connectionCallbackActive()) throw new Error('MOD 종료의 실제 State7/비수신 계약');
    const blocks = BLOCKS.map(name => state[name]), pending = mods?.end('replace');
    if (!pending) return null;
    return Promise.resolve(pending).then(() => {
        if (app._clientLocal !== local || app._campaignWorld !== world || app._mods !== mods || mods.disposed || local.state() !== state || state.current[0] !== 7 || BLOCKS.some((name, index) => state[name] !== blocks[index])) throw new Error('MOD 종료 완료 뒤 Client/World/State 소유자 교체');
        if (world) void world.session().loaded; // 반납된 실제 Session도 다음 정리/생성에 사용하지 않는다.
    });
}
