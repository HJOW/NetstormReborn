// 21차 캠페인 "Twisted Tide" 의 유닛 업그레이드 규칙이다. 플레이어가 지은 공격 시설과 제네레이터를 레벨 10까지 올린다.
// 사용: const upgrades = new KeepIslandUpgrades(o, data.rules.upgrade, { eligible(sid) }); upgrades.bind(); 프레임마다 upgrades.frame(게임 초); 삭제 전에 upgrades.removed(sid); 떠날 때 upgrades.dispose().
//       메뉴는 state(sid) 로 문구와 선택 가능 여부를 정하고 request(sid) 로 시작한다. o 는 RawCampaignSession 의 장기 소유자이다.
// 공격력·사정거리·에너지 범위는 원래 유닛 종류마다 한 값이다. 여기서는 읽는 본문의 선택 장치에 그 유닛의 힘 배율(HP·공격력, 레벨마다 복리)과 사거리 배율(사정거리·공급 범위, 3레벨까지만 더함)을 따로 알려 준다. 다른 미션에는 장치가 없어 원래 계산 그대로다.
// 진행 중에는 원본의 마비 비트(extra 0x20)로 멈추고, 워크샾 업그레이드와 같은 예측 그림(추상 객체)과 건설 효과를 겹쳐 어두워졌다가 아래부터 밝아지게 한다. 이 모듈은 DOM 을 쓰지 않는다.
// (2026-12-29 E3066: AGENTS.md 21차 유닛 업그레이드 추가, 2026-12-30 E3076: 10레벨과 복리 가격으로 정책 변경, 2026-12-30 E3080: 아크 스파이어와 회수 금액)
import { AiTargetKind, classifyAiTarget } from './ai-improved-strategy.js';
import { setRawSquidHitPoints } from './raw-squid-word.js';

// 플레이어의 소유자 번호, 슬롯의 TYPE·상태·프레임·추가 상태 위치이다.
const PLAYER = 1, TYPE_AT = 10, STATE_AT = 11, OWNER_AT = 34, FRAME_AT = 36, EXTRA_AT = 40;
// 추가 상태 비트이다: 추상(짓는 중) 1, 예측 그림 8, 마비 0x20. 상태 비트 7 은 반납·죽음·지도 밖이다.
const ABSTRACT = 1, PICTURE = 8, PARALYZED = 0x20, OFF_MAP = 7;
// 비행 유닛의 TYPE 부류이다. 비행 유닛은 자기를 내보낸 시설의 레벨을 쓴다.
const FLYER = 0x100000;
// 같은 자리의 그림이 본체 앞에 그려지게 하는 원본의 세로 오프셋이다.
const PICTURE_OFFSET = Math.fround(0.0010000000474974513);

// 레벨마다 percent % 씩 복리로 커지는 배율이다. 1레벨 1, 2레벨 1.2, 3레벨 1.44 … 10레벨 약 5.16 이다. HP·공격력과 가격에 쓴다. 네 판본의 값이 같도록 거듭제곱 함수 대신 차례로 곱한다. (2026-12-30 E3076)
export function keepIslandPowerScale(level, percent) { let scale = 1; for (let step = 1; step < level; step += 1) scale *= (100 + percent) / 100; return scale; }
// 원래 값의 percent % 를 레벨마다 더하되 maxLevel 까지만 커지는 배율이다. 10 %, 3레벨이면 1, 1.1, 1.2 뒤로 계속 1.2 이다. 사정거리와 공급 범위에 쓴다. (2026-12-30 E3076)
export function keepIslandRangeScale(level, percent, maxLevel) { return (100 + (Math.min(level, maxLevel) - 1) * percent) / 100; }

// 원래 값의 percent % 를 레벨마다 더하는 배율이다(복리 아님). 5 %면 1, 1.05 … 10레벨 1.45 이다. 아크 스파이어의 공격력에 쓴다. (2026-12-30 E3080)
export function keepIslandLinearScale(level, percent) { return (100 + (level - 1) * percent) / 100; }

// 스테이지 하나의 업그레이드 상태이다.
export class KeepIslandUpgrades {
    // 세션 소유자, 자료의 규칙({ maxLevel, percent, costPercent, rangePercent, rangeMaxLevel, seconds, excluded, linearDamage }), 월드의 판정, 레벨(SID → 2 이상), 진행 중(SID → { until, picture }), 제외 TYPE, 공격력을 복리가 아니라 더해서 올리는 TYPE → 비율(%) 이다.
    #owner; #rules; #hooks; #levels = new Map(); #running = new Map(); #excluded; #linear; #bound = false;

    // 소유자와 업그레이드 규칙·연결 장치를 받고 업그레이드할 수 없는 유닛 TYPE 집합을 만든다.
    constructor(owner, rules, hooks) {
        this.#owner = owner; this.#rules = rules; this.#hooks = hooks;
        const find = (name) => owner.assets.game.typeTable.find(name); this.#linear = new Map(Object.entries(rules.linearDamage).map(([name, percent]) => [find(name), percent]));
        this.#excluded = new Set(rules.excluded.map(find).filter((type) => !this.#linear.has(type))); // excluded 의 아크 스파이어는 아직 이 규칙을 모르는 판본을 위해 남은 값이다.
    }

    // 값을 읽는 본문들에 배율 장치를 연결한다.
    bind() {
        const o = this.#owner, power = (sid) => this.scale(sid), range = (sid) => this.rangeScale(sid); this.#bound = true;
        o.hp.bindHitPointScale(power); o.gunHit.scale = power; o.state.missileState.damageScale = power; o.unitScale = power;
        o.state.gunTargetState.scale = range; o.state.missileState.scale = range; o.projectileGeometry.scale = range; o.unitRange = range;
        const link = (parent, other) => this.#arcLink(parent, other); o.arcLink = link; o.world.storage.arcLink = link; o.hp.bindInvested((sid) => this.invested(sid));
        o.energyState.reach = (sid) => (this.#running.has(sid) ? 0 : this.rangeScale(sid)); // 진행 중인 제네레이터는 공급하지 않는다.
        // 아처와 캐논을 찾는 검색 반경은 종류별 최대 사거리로 미리 정해져 있어, 가장 높은 레벨까지 닿게 넓힌다.
        const blocker = o.state.gunBlockerState, top = this.#range(this.#rules.maxLevel);
        this.#radius = [blocker.archerRange, blocker.cannonRange]; blocker.archerRange = Math.fround(blocker.archerRange * top); blocker.cannonRange = Math.fround(blocker.cannonRange * top);
    }
    #radius = null; // bind 가 넓히기 전의 두 검색 반경이다.

    // 장치를 모두 풀고 진행 중인 그림을 지운다. 여러 번 불러도 된다.
    dispose() {
        if (!this.#bound) return; this.#bound = false;
        const o = this.#owner; o.hp?.bindHitPointScale(null); o.hp?.bindInvested(null); o.arcLink = null; if (o.world?.storage) o.world.storage.arcLink = null; o.unitScale = null; o.unitRange = null; if (o.state?.missileState) o.state.missileState.damageScale = null;
        // 사격·미사일·피격·투사체 계산에 걸어 둔 배율 조회기를 모두 해제한다.
        for (const target of [o.state?.gunTargetState, o.state?.missileState, o.gunHit, o.projectileGeometry]) if (target) target.scale = null;
        if (o.energyState) o.energyState.reach = null;
        if (o.state?.gunBlockerState && this.#radius) [o.state.gunBlockerState.archerRange, o.state.gunBlockerState.cannonRange] = this.#radius;
        this.#levels.clear(); this.#running.clear();
    }

    // 이 유닛의 레벨(1부터)이다.
    level(sid) { return this.#levels.get(sid) ?? 1; }
    // 이 유닛이 업그레이드 중인지이다.
    busy(sid) { return this.#running.has(sid); }
    // 이 유닛의 최대 HP 와 공격력에 곱할 배율이다.
    scale(sid) { return keepIslandPowerScale(this.#effective(sid), this.#rules.percent); }
    // 이 유닛의 사정거리와 공급 범위에 곱할 배율이다. (2026-12-30 E3076: 힘 배율에서 분리)
    rangeScale(sid) { return this.#range(this.#effective(sid)); }
    // 이어진 두 아크 스파이어에 쓸 배율이다. 연결 거리와 공격력 모두 둘 중 낮은 레벨을 따르므로, 한 기가 가로와 세로로 이어지면 방향마다 다를 수 있다. (2026-12-30 E3080)
    #arcLink(parent, other) {
        const level = Math.min(this.level(parent), this.level(other)), percent = this.#linear.get(this.#owner.core.pool.slot(parent)[TYPE_AT]) ?? 0;
        return { range: this.#range(level), damage: keepIslandLinearScale(level, percent) };
    }
    // 건설 뒤에 이 유닛의 업그레이드에 들어간 돈이다. 워크샾처럼 끝난 업그레이드만 세고 진행 중인 것은 넣지 않는다. (2026-12-30 E3080)
    invested(sid) {
        const type = this.#owner.core.pool.slot(sid)[TYPE_AT]; let sum = 0;
        // 1레벨부터 지금 레벨 바로 앞까지, 레벨마다 냈던 값을 더한다.
        for (let level = 1; level < this.level(sid); level += 1) sum += this.#cost(type, level);
        return sum;
    }
    // 이 레벨에서 다음 레벨로 올리는 값이다. 첫 업그레이드는 건설 가격이고 그다음부터 레벨마다 복리로 비싸진다. 소수는 반올림한다. (2026-12-30 E3076)
    #cost(type, level) { return Math.floor(this.#owner.hp.typeCostUnits(type) * keepIslandPowerScale(level, this.#rules.costPercent) + 0.5); }
    // 정해진 레벨의 사거리 배율이다.
    #range(level) { return keepIslandRangeScale(level, this.#rules.rangePercent, this.#rules.rangeMaxLevel); }
    // 배율에 쓰는 레벨이다. 비행 유닛은 자기를 내보낸 시설의 레벨을 쓴다.
    #effective(sid) {
        if (!this.#levels.size || !(sid > 0)) return 1;
        const own = this.#levels.get(sid); if (own) return own;
        const o = this.#owner, raw = o.core.pool.slot(sid);
        if (raw[OWNER_AT] !== PLAYER || !(o.core.types[raw[TYPE_AT]]?.flags2 & FLYER) || (raw[STATE_AT] & 3) || !o.flyer) return 1;
        return this.#levels.get(o.flyer.home(sid)) ?? 1;
    }

    // 메뉴에 보일 상태이다: 대상이 아니면 null, 아니면 { level, next, cost, reason } 이며 reason 은 'ready'(고를 수 있음)·'max'·'busy'·'money' 이다.
    state(sid) {
        const o = this.#owner; if (!(sid > 0) || sid >= o.core.pool.capacity) return null;
        const raw = o.core.pool.slot(sid), type = raw[TYPE_AT], record = o.core.types[type];
        if (raw[OWNER_AT] !== PLAYER || (raw[STATE_AT] & OFF_MAP) || (raw[EXTRA_AT] & (ABSTRACT | PICTURE)) || this.#excluded.has(type) || !this.#hooks.eligible(sid)) return null;
        const kind = classifyAiTarget(record.flags2, record.group); if (kind !== AiTargetKind.Gun && kind !== AiTargetKind.Supply) return null;
        const level = this.level(sid), cost = this.#cost(type, level); if (!(cost > 0)) return null;
        const reason = level >= this.#rules.maxLevel ? 'max' : this.busy(sid) ? 'busy' : this.#money() < cost ? 'money' : 'ready';
        return { level, next: Math.min(level + 1, this.#rules.maxLevel), cost, reason };
    }

    // 값을 치르고 업그레이드를 시작한다. 고를 수 없는 상태면 아무것도 바꾸지 않고 false 이다.
    request(sid) {
        const state = this.state(sid); if (state?.reason !== 'ready') return false;
        const o = this.#owner; o.hp.addSp(PLAYER, Math.fround(-state.cost)); o.core.pool.allocated(sid)[EXTRA_AT] |= PARALYZED;
        this.#running.set(sid, { until: o.core.processState.now + this.#rules.seconds, picture: this.#cover(sid) }); return true;
    }

    // 끝난 업그레이드를 마무리한다. 게임 시각을 쓰므로 일시 정지하면 함께 멈춘다.
    frame(now) { for (const [sid, work] of [...this.#running]) if (now >= work.until) this.#finish(sid, work); }

    // 유닛이 사라지기 전에 부른다. 그림과 기록을 지워 같은 번호를 받은 다음 유닛에 남지 않게 한다.
    removed(sid) {
        const work = this.#running.get(sid); this.#running.delete(sid); this.#levels.delete(sid);
        if (work) this.#uncover(work.picture);
    }

    // 플레이어의 스톰 파워이다.
    #money() { const view = new DataView(new ArrayBuffer(4)); view.setUint32(0, this.#owner.sp.get(PLAYER), true); return view.getFloat32(0, true); }

    // 레벨을 올리고 HP 를 가득 채운 뒤 다시 움직이게 한다. 그림은 바꾸지 않는다.
    #finish(sid, work) {
        const o = this.#owner; this.#running.delete(sid); this.#uncover(work.picture);
        const raw = o.core.pool.slot(sid); if (raw[STATE_AT] & 3) { this.#levels.delete(sid); return; }
        this.#levels.set(sid, this.level(sid) + 1); o.core.pool.allocated(sid)[EXTRA_AT] &= ~PARALYZED & 0xff;
        setRawSquidHitPoints(o.core.pool, sid, o.hp.maxHitPoints(sid)); o.core.display.update(o.core.pool.physical(sid));
        o.services.sound.play?.(o.soundNames.lookup('upgradeComplete.wav'), 0, 0, 0, 1, 0);
    }

    // 본체와 같은 모양의 추상 그림을 겹쳐 놓고 정해진 시간의 건설 효과를 돌린다. 그림의 SID 를 돌려준다.
    #cover(sid) {
        const o = this.#owner, pool = o.core.pool, source = pool.slot(sid), view = new DataView(source.buffer, source.byteOffset, source.byteLength);
        const x = view.getFloat32(14, true), y = Math.fround(view.getFloat32(18, true) + PICTURE_OFFSET), frame = view.getUint32(FRAME_AT, true), owner = source[OWNER_AT];
        const picture = o.core.factory.create(source[TYPE_AT], 2), raw = pool.allocated(picture);
        new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(FRAME_AT, frame, true); raw[EXTRA_AT] |= PICTURE | ABSTRACT;
        o.ownership.setOwner(picture, owner); o.world.pop(picture, x, y, 0);
        o.assetModules.prepareBuilding(o.core.processState.now); o.building.start(picture, this.#rules.seconds); return picture;
    }
    // 겹쳐 놓은 그림을 지운다.
    #uncover(picture) { if (picture && !(this.#owner.core.pool.slot(picture)[STATE_AT] & 3)) this.#owner.world.destroy(picture, 0); }
}
