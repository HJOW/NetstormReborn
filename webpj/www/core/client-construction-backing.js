// 장기 건설 본체가 빌리는 Client 게임·SP·Player·옵션 owner의 정체성을 보관한다.
// 사용: const backing = new ClientConstructionBacking(gameplay); backing.bind(sp, players, gameplay.battleOptionsOwner()); backing.owners().
import { ClientGameplayGlobals } from './client-gameplay-globals.js';
import { ClientPlayerRecords } from './client-player-records.js';
import { ClientSpGlobals } from './client-sp-globals.js';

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
