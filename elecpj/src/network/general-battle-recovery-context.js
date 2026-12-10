// 실제 World의 고정 LAN 전투 사본을 저장 공급자와 재접속 소비자에 연결한다.
import { makeModLanBattleForRequest } from './mod-lan-battle.js';
import { freezeModLanSnapshot } from './mod-lan-snapshot.js';

const contexts = new WeakMap(); // World가 반납되면 불변 전투 사본도 별도 장부 없이 해제한다.

// 준비 중에도 같은 전투를 강하게 보유한다. 저장 콜백은 MOD 전투를 약하게 빌리고 설치 목록은 읽지 않는다.
export function installGeneralBattleRecoveryContext(world, request, lease) {
    if (contexts.has(world)) throw new Error('같은 World의 LAN 복구 문맥 중복 설치');
    const modBattle = makeModLanBattleForRequest(request), routes = request.routes ?? null;
    const battleId = routes ? (request.modBattleId ?? request.battleId ?? 0) >>> 0 : 0;
    const context = Object.freeze({ routes, battleId, modBattle });
    contexts.set(world, context);
    if (lease && routes) {
        const frozen = request.mods ?? freezeModLanSnapshot([], {}), active = frozen.packages.length > 0;
        const weakBattle = modBattle ? new WeakRef(modBattle) : null;
        lease.setCapture(() => {
            const current = weakBattle?.deref(); // 합의 전/반납 전투의 seed를 추측하지 않는다.
            if (active && (!current?.ready() || current.seed() === null)) throw new Error('LAN recovery context/seed is not ready');
            return { routes, frozen, battleId, seed: active ? current.seed() : 0, faultedIds: active ? current.faulted() : [] };
        });
        if (modBattle) {
            const weakLease = new WeakRef(lease); // 오류 통지는 이전 저장 세대를 다시 소유하지 않는다.
            modBattle.onFaultChanged(() => weakLease.deref()?.refresh());
        }
    }
    return context;
}

// 현재 World의 설치 사본만 조회한다. 조회 때문에 새 복구 세대/소켓/MOD를 만들지 않는다.
export function generalBattleRecoveryContext(world) { return world ? contexts.get(world) ?? null : null; }

// MOD 마지막 사건과 lease 반납 뒤 현재 전투의 약한 입장/오류 콜백을 닫는다. 복구 요청이 캡처한 오류 값은 보존한다.
export function retireGeneralBattleRecoveryContext(world) {
    const context = generalBattleRecoveryContext(world); if (!context) return false;
    contexts.delete(world); context.modBattle?.dispose(); return true;
}

// CPP처럼 밀도 초기화가 끝난 실제 RNG 상태를 읽기만 한다. 복구 seed는 다시 고정하지 않는다.
export function freezePreparedGeneralBattleSeed(context, host, randomState) {
    const battle = context?.modBattle;
    if (host && battle && battle.seed() === null) battle.freezeHostSeed(randomState());
}
