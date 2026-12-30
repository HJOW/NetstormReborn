// 21차 캠페인 "Twisted Tide" 의 웨이브 진행(카운트다운·출현 순서·승패·집계)만 계산하는 모듈이다. 월드와 화면은 모른다.
// 사용: const waves = new KeepIslandWaves(stage, rules, { spawn: (enemy) => {...} }); 프레임마다 waves.advance(게임 시간 차이);
//       적이 전투로 사라지면 waves.enemyKilled(), 신전에 닿아 사라지면 waves.enemyArrived(), 신전이 파괴되면 waves.templeLost() 를 부른다.
// phase 는 'countdown'(다음 웨이브 대기) → 'wave'(출현·전투) → … → 'won' 또는 'lost' 이다. 게임 시간만 받으므로 일시 정지하면 같이 멈춘다.
// (2026-12-29 E3055: AGENTS.md 21차 캠페인 추가)

// 한 웨이브의 묶음 목록을 출현 시각 순서의 적 목록으로 편다. 같은 시각이면 자료의 순서를 지킨다.
// pace 는 공통 규칙의 spawn 이다. 자료의 시각을 pace 배로 늘리고, 같은 갈래의 적은 minGap 초 이상 띄우고, restEvery 마리가 나올 때마다 restSeconds 초를 더 쉰다.
// 뒤로 민 시간은 그 뒤의 적 모두에 더하므로 순서와 쉬는 시간이 유지된다. (간격 규칙은 2026-12-30 E3070)
export function keepIslandSpawnList(groups, pace) {
    const list = [];
    // 묶음마다 첫 적은 delay 초에, 다음 적은 gap 초 간격으로 나온다.
    for (const group of groups) for (let index = 0; index < group.count; index += 1) list.push({ at: group.delay + index * group.gap, unit: group.unit, tier: group.tier, path: group.path });
    list.sort((first, second) => first.at - second.at);
    // 지금까지 뒤로 민 시간과, 갈래마다 마지막 적이 나온 시각이다.
    let shift = 0; const last = new Map();
    // 나오는 순서대로 실제 시각을 정한다.
    list.forEach((entry, index) => {
        if (index && index % pace.restEvery === 0) shift += pace.restSeconds;
        const wanted = entry.at * pace.pace + shift, at = Math.max(wanted, last.has(entry.path) ? last.get(entry.path) + pace.minGap : 0);
        shift += at - wanted; entry.at = at; last.set(entry.path, at);
    });
    return list;
}

// 0 부터 센 웨이브에 나오는 적의 HP 배율이다. 첫 웨이브가 1 이고 웨이브마다 rules.hpPerWave % 를 더한다. rules.hpPerWaveLate.after 번째 웨이브를 지나면 그 값 대신 percent % 를 더한다. 뒤로 갈수록 자금이 쌓여 쉬워지던 것을 막는다. (2026-12-29 E3068, 2026-12-30 E3080: 6번째 웨이브부터 더 많이 더함)
export function keepIslandWaveHp(wave, rules) {
    const late = rules.hpPerWaveLate; return (100 + wave * rules.hpPerWave + Math.max(0, wave + 1 - late.after) * (late.percent - rules.hpPerWave)) / 100;
}

// 남은 초를 'M:SS' 로 바꾼다. 0 초가 되기 전에는 1 초로 올려 보인다.
export function keepIslandClock(seconds) {
    const whole = Math.max(0, Math.ceil(seconds));
    return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, '0')}`;
}

// 스테이지 하나의 웨이브 진행 상태이다.
export class KeepIslandWaves {
    // 자료, 외부 효과와 출현 대기 목록이다.
    #stage; #rules; #hooks; #queue = [];
    // 현재 단계, 다음/현재 웨이브 번호(0부터), 남은 카운트다운, 웨이브 시작 뒤 지난 시간이다.
    phase = 'countdown'; wave = 0; countdown = 0; waveTime = 0;
    // 일시 정지를 뺀 플레이 시간, 전투로 파괴한 적 수, 지금 살아 있는 적 수이다.
    elapsed = 0; kills = 0; alive = 0;

    // hooks.spawn(enemy) 은 적 하나를 월드에 내보낸다. enemy 는 { unit, tier, path } 이다.
    constructor(stage, rules, hooks) {
        if (typeof hooks?.spawn !== 'function') throw new TypeError('웨이브 진행의 출현 장치 누락');
        this.#stage = stage; this.#rules = rules; this.#hooks = hooks; this.countdown = rules.firstCountdown;
    }

    // 전체 웨이브 수이다.
    get waveCount() { return this.#stage.waves.length; }
    // 승패가 정해졌는지이다.
    get finished() { return this.phase === 'won' || this.phase === 'lost'; }
    // 아직 나오지 않은 적과 살아 있는 적의 합이다.
    get remaining() { return this.#queue.length + this.alive; }

    // 카운트다운 중이면 다음 웨이브를 곧바로 시작하고 true 이다(첫 카운트다운에도 쓸 수 있고 보너스는 없다).
    startNow() {
        if (this.phase !== 'countdown') return false;
        this.countdown = 0; this.#begin(); return true;
    }

    // 게임 시간 차이만큼 진행한다. 한 번에 긴 시간이 들어와도 카운트다운과 출현 순서를 건너뛰지 않는다.
    advance(seconds) {
        if (!(seconds >= 0)) throw new RangeError('웨이브 진행 시간 오류');
        if (this.finished) return;
        this.elapsed += seconds; let left = seconds;
        if (this.phase === 'countdown') {
            if (left < this.countdown) { this.countdown -= left; return; }
            left -= this.countdown; this.countdown = 0; this.#begin();
        }
        this.waveTime += left;
        // 시각이 된 적을 순서대로 내보낸다. 내보내는 중에 승패가 정해지면 멈춘다.
        while (!this.finished && this.#queue.length && this.#queue[0].at <= this.waveTime) { const enemy = this.#queue.shift(); this.alive += 1; this.#hooks.spawn(enemy); }
        this.#settle();
    }

    // 살아 있는 적 하나가 전투로 파괴되었다.
    enemyKilled() { if (this.alive > 0) this.alive -= 1; if (!this.finished) this.kills += 1; }
    // 살아 있는 적 하나가 신전에 닿아 사라졌다(파괴 수에 세지 않는다).
    enemyArrived() { if (this.alive > 0) this.alive -= 1; }
    // 신전이 파괴되었다. 이미 이긴 뒤에는 바뀌지 않는다.
    templeLost() { if (!this.finished) { this.phase = 'lost'; this.#queue = []; } }

    // 현재 번호의 웨이브를 시작한다.
    #begin() { this.phase = 'wave'; this.waveTime = 0; this.#queue = keepIslandSpawnList(this.#stage.waves[this.wave], this.#rules.spawn); }
    // 나올 적과 살아 있는 적이 모두 없으면 다음 카운트다운 또는 승리로 넘어간다.
    #settle() {
        if (this.phase !== 'wave' || this.remaining) return;
        if (this.wave + 1 >= this.waveCount) { this.phase = 'won'; return; }
        this.wave += 1; this.phase = 'countdown'; this.countdown = this.#rules.nextCountdown;
    }
}
