// 원문0046e0d0/0047fb90의 실제 한 섬 변경 순서를 같은 World/Population/저장 장치에 연결한다.
import { RawIslandBuilder } from '../../../webpj/www/core/raw-island-builder.js';
import { canPlaceIsland } from './raw-island-placement.js';

// 선택된 실제 효과는 호출 위치에서만 요구한다. 늦은 실패의 앞선 변경을 되돌리지 않는다.
function need(effect) { if (typeof effect !== 'function') throw new Error('섬 추가의 실제 하위 장치 미연결'); return effect; }

// UI의 preview/drag 수명과 실제 월드 변경 부모를 구별한다. fort/piece는 현재 값을 읽는 getter다.
export class RawIslandAdd {
    #world; #islands; #frames; #piece; #state; #fort; #population; #assertion; #hooks; // 같은 Pool/월드와 원문 지역 상태를 빌린다.
    // 실제 Population과 IslandRuntime은 같은 풀을 사용해야 한다.
    constructor(world, islands, frames, piece, state, fort, population, assertion, hooks) {
        if (!islands?.pool || islands.pool !== population?.pool) throw new Error('실제 섬 추가의 Pool 불일치');
        this.#world = world; this.#islands = islands; this.#frames = frames; this.#piece = piece; this.#state = state; this.#fort = fort; this.#population = population; this.#assertion = assertion; this.#hooks = hooks;
    }
    // Place의 실제 지역 반환을 지형→Population→Graph(false)→현재 owner Territory 저장까지 전달한다.
    add(record, territory) {
        if (!this.#fort()) need(this.#hooks.fortAssertion)();
        const region = new RawIslandBuilder(this.#world, this.#world, this.#islands, this.#frames, this.#piece, this.#state, this.#assertion).place(record, territory, false);
        need(this.#hooks.generate)(this.#state, region | 0); this.#population.populate(region | 0); need(this.#hooks.graph)(false); need(this.#hooks.territory)(this.#state.owner); return region;
    }
    // 원문 CanPlace 성공 뒤 flags&fd와 기본 SetMap(1,1,15,15)/owner1을 쓰며 현재 count를 그대로 Add에 넘긴다.
    tryDrop(preview, record) {
        if (!canPlaceIsland(preview, this.#frames, this.#piece, this.#state, record, this.#assertion)) return false;
        record[1] &= 0xfd; this.#state.bounds = { left: 1, top: 1, right: 15, bottom: 15 }; this.#state.owner = 1;
        this.add(record, this.#islands.count); return true;
    }
}
