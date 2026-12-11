// 장기 건설 본체가 빌리는 Client 게임·SP·Player·옵션 owner의 정체성을 보관한다.
// 사용: const backing = new ClientConstructionBacking(gameplay); backing.bind(sp, players, gameplay.battleOptionsOwner()); backing.owners().
import { ClientGameplayGlobals } from './client-gameplay-globals.js';
import { ClientPlayerRecords } from './client-player-records.js';
import { ClientSpGlobals } from './client-sp-globals.js';
import { RawSurfaceStorage } from './raw-surface-storage.js';
import { RawCampaignConstructionBindings, RawCampaignConstructionState, bindConstructionRuntime } from './raw-campaign-construction-bindings.js';

// CPP ClientConstructionGlobals::BindBacking의 결합 부분이다. Player·SP·난수를 초기화하지 않는다.
export class ClientConstructionBacking {
    // Client의 실제 게임 전역과 한 번 결합한 나머지 장기 owner다.
    #gameplay; #sp = null; #players = null; #options = null;

    // 건설 owner가 사용하는 실제 게임 전역만 보유한다.
    constructor(gameplay) {
        if (!(gameplay instanceof ClientGameplayGlobals)) throw new TypeError('장기 건설 backing의 실제 게임 owner 필요');
        this.#gameplay = gameplay;
    }

    // 같은 SP·Player·게임 옵션을 결합한다. 다른 owner는 기존 결합을 바꾸기 전에 거부한다.
    bind(sp, players, options) {
        if (!(sp instanceof ClientSpGlobals) || !(players instanceof ClientPlayerRecords) || options !== this.#gameplay.battleOptionsOwner()) throw new TypeError('장기 건설 backing의 같은 실제 owner 필요');
        if ((this.#sp && this.#sp !== sp) || (this.#players && this.#players !== players) || (this.#options && this.#options !== options)) throw new Error('장기 건설 backing의 다른 owner 재결합 금지');
        this.#sp = sp; this.#players = players; this.#options = options;
    }

    // 모두 결합된 같은 실제 owner만 반환한다. 사본 값이나 Player 기록은 만들지 않는다.
    owners() {
        if (!this.#sp || !this.#players || !this.#options) throw new Error('장기 건설 backing 미결합');
        return { gameplay: this.#gameplay, sp: this.#sp, players: this.#players, options: this.#options };
    }
}

// 같은 Native 물리와 backing에 건설 본체 하나를 고정한다. 상태·Bounds·장치의 제품 수명 결선은 호출자가 제공한다.
export class ClientConstructionBodyOwner {
    // 실제 장기 owner와 호출자가 준비한 동일 물리의 상태·범위·효과다.
    #storage; #backing; #state; #bounds; #effects; #gameplayEffects; #body = null;

    // 다른 Client의 물리나 가짜 상태·범위는 받아들이지 않는다. World·Player를 조회하지 않는다.
    constructor(storage, gameplay, state, bounds, effects, gameplayEffects = {}) {
        if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices() || !(gameplay instanceof ClientGameplayGlobals)
            || storage.authority !== gameplay.authority() || storage.gameAux !== gameplay.gameAux() || !(state instanceof RawCampaignConstructionState)
            || bounds?.ownerMode !== storage.ownerMode || !effects || typeof effects !== 'object' || !gameplayEffects || typeof gameplayEffects !== 'object') {
            throw new TypeError('장기 건설 본체의 같은 실제 Client 물리/상태/장치 필요');
        }
        this.#storage = storage; this.#backing = new ClientConstructionBacking(gameplay); this.#state = state; this.#bounds = bounds;
        this.#effects = effects; this.#gameplayEffects = gameplayEffects;
    }

    // 같은 backing만 결합하고 최초 구성 성공 후에만 본체를 공개한다. 실패한 구성은 재시도할 수 있다.
    body(sp, players, options) {
        this.#backing.bind(sp, players, options);
        if (this.#body) return this.#body;
        const storage = this.#storage, metadata = storage.placementAssets;
        const runtime = { ...bindConstructionRuntime(storage), players: () => players.records() };
        const body = new RawCampaignConstructionBindings(runtime, storage.reward, sp.store(), storage.rewardState, metadata.frames, storage.chunks,
            null, null, this.#state, this.#bounds, storage.recentGeysers, storage.sidLists.geysers, this.#effects, this.#gameplayEffects);
        this.#body = body;
        return body;
    }

    // 명시 구성 전에는 임시 본체를 성공 대용으로 만들지 않는다.
    currentBody() {
        if (!this.#body) throw new Error('Client의 장기 건설 본체 미구성');
        return this.#body;
    }
}
