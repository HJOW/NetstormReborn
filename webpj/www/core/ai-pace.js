// 11차 난이도의 행동 속도를 인공지능마다 따로 보관하고 계산한다(cpppj `o/AiPace.h/.cpp`). 배율이 1(보통·어려움)이면 모든 값이 원본과 같다.
// 설정 세 값(다리·재생산·행동 간격)은 ai-difficulty.js 가 곱하고, 여기서는 원본이 상수로 둔 대기와 유닛 명령의 간격을 맡는다.
// 사용: `paceOf(memory, token).wait(20)`. memory 는 RawAiBrainMemory 이며, 속도를 모르는 저장소이면 배율 1 이다. (2027-01-02 WB04-E3097 추가)

// 인공지능 하나의 행동 속도이다.
export class AiPace {
    // 배율이다. 2면 두 배 느리고 0.5면 두 배 빠르다.
    #factor = 1;
    // 짓고 있는 신전·워크샾과 에너지 시설의 배치 시각이며 음수면 없다.
    #building = -1;
    #supply = -1;
    // 신전·워크샾을 짓고 난 휴식이 끝나는 시각이다.
    #rested = 0;
    // 유닛 번호별 이동 기록 { moving, started, seen, ready } 이다. 배율이 1 이하이면 쓰지 않는다.
    #walks = new Map();

    // 새 인공지능의 배율을 정하고 이전 기록을 지운다. 0 이하나 비유한 값은 1로 둔다.
    reset(factor) { this.#factor = Number.isFinite(factor) && factor > 0 ? factor : 1; this.#building = -1; this.#supply = -1; this.#rested = 0; this.#walks.clear(); }
    // 현재 배율이다.
    get factor() { return this.#factor; }
    // 원본의 고정 대기(초)에 배율을 곱한다.
    wait(seconds) { return seconds * this.#factor; }
    // 한 프레임에 살펴볼 칸 수를 배율로 나눈다. 최소 1이다.
    budget(cells) { return Math.max(1, Math.trunc(cells / this.#factor)); }
    // 신전·워크샾을 배치한 시각을 적는다.
    placeBuilding(now) { this.#building = now; }
    // 에너지 시설을 배치한 시각을 적는다.
    placeSupply(now) { this.#supply = now; }
    // 완공 뒤 다음 배치가 가능한 시각이다. 원본은 바로(0) 풀리고, 배율이 1보다 크면 짓는 데 걸린 시간의 (배율-1)배를 더 쉰다.
    #finish(started, now) { return this.#factor <= 1 || started < 0 || now < started ? 0 : now + (now - started) * (this.#factor - 1); }
    // 신전·워크샾이 완공된 뒤 다음 건설이 가능한 시각이다. 배치 기록은 한 번만 쓴다.
    finishBuilding(now) { const started = this.#building; this.#building = -1; this.#rested = this.#finish(started, now); return this.#rested; }
    // 신전·워크샾을 짓고 나서 쉬는 중인지 답한다. 새 워크샾의 생산 준비가 휴식과 겹치지 않게 미루는 데 쓴다. 배율이 1 이하이면 늘 거짓이다.
    resting(now) { return now < this.#rested; }
    // 에너지 시설이 완공된 뒤 다음 에너지 시설이 가능한 시각이다.
    finishSupply(now) { const started = this.#supply; this.#supply = -1; return this.#finish(started, now); }
    // 사제나 채취 유닛에 새 명령을 내려도 되는지 답한다. moving 은 지금 이동 중인지이며, 배율이 1보다 크면 이동을 마친 뒤 이동한 시간의 (배율-1)배를 쉰다.
    unitReady(unit, moving, now) {
        if (this.#factor <= 1) return true;
        let walk = this.#walks.get(unit);
        if (!walk) { walk = { moving: false, started: 0, seen: 0, ready: 0 }; this.#walks.set(unit, walk); }
        if (moving) { if (!walk.moving) walk.started = now; walk.moving = true; walk.seen = now; return true; }
        if (walk.moving) { walk.moving = false; walk.ready = walk.seen + (walk.seen - walk.started) * (this.#factor - 1); }
        return now >= walk.ready;
    }
}

// 본체의 행동 속도를 빌린다. 속도를 보관하지 않는 저장소(원문 대조 시험의 대역)에는 원본 속도를 준다.
export function paceOf(memory, token) { return typeof memory?.pace === 'function' ? memory.pace(token) : new AiPace(); }
