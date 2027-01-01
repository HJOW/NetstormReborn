// 21차 캠페인 "Twisted Tide" 의 스테이지를 실제 세션 월드에 놓고 적·피해·수입·승패를 처리하는 모듈이다.
// 사용: o.keepIsland = new KeepIslandWorld(o, plan); o.keepIsland.build(); 프레임마다 o.keepIsland.frame(게임 초) 를 부른다. o 는 RawCampaignSession 의 장기 소유자이고,
//       plan 은 { data, stage, difficulty(0~4), status(status), record(웨이브 번호) } 이다. status 는 화면 표시 값이 바뀔 때, record 는 무한 모드에서 웨이브가 시작될 때 부른다. 승패가 나면 대본의 Succeeded/Failed 안내를 한 번 연다.
// 월드의 다른 부분은 isEnemy(적인가)·protects(피해를 막는가)·hidesPlacement(놓을 수 없는가)만 물어 본다. 다른 미션에는 이 객체가 없다. 이 모듈은 DOM 을 쓰지 않는다.
// (2026-12-29 E3056: AGENTS.md 21차 캠페인 추가, E3061: 간헐천 받침 바위 추가)
import { KeepIslandUpgrades } from './keep-island-upgrades.js';
import { KeepIslandWaves, keepIslandStageHp } from './keep-island-waves.js';
import { orientationLetter } from '../assets/terrain-mask.js';
import { RawSquidNeighbors } from './raw-squid-neighbors.js';
import { setRawSquidHitPoints } from './raw-squid-word.js';

// 플레이어와 적의 소유자 번호이다.
const PLAYER = 1;
const ENEMY = 2;
// 공용 TYPE 번호이다: 다리, 레인 신전, 간헐천.
const BRIDGE = 82;
const TEMPLE = 124;
const GEYSER = 122;
// 프레임 코드의 강화 표시이다. 최상위 다리는 이 표시가 있는 조각을 쓴다.
const HARD_FRAME = 0x40;
// 지상 적의 이동 종류와 공중 적 중 벌룬 이동을 쓰는 이름이다. 훨리기그·맨 오 워는 원본 이동이 둥지를 요구해 이 모듈이 직접 옮긴다.
const GROUND_KINDS = Object.freeze({ sunWalker: { worm: true }, windWalker: { walker: true }, rainWalker: { walker: true }, bulf: { bulf: true } });
const BALLOONS = Object.freeze(['sunBalloon', 'windBalloon', 'rainBalloon']);
// 벌룬 이동의 순항 고도, 신전에 닿은 적이 타다 사라지는 시간, 얼림 사건 번호, 비행체 프레임 간격, 재등록 표시이다.
const CRUISE_HEIGHT = 44;
const BURN_SECONDS = 0.6;
const FROZEN_EVENT = 0x5105;
const FLYER_FRAME_SECONDS = 0.08;
const MOVE_POP_FLAGS = 0x40;
// 가려진 구역의 몇 칸 위에서 공중 적이 나오는지이다.
const AIR_SPAWN_ROWS = 8;
// 슬롯의 TYPE·상태·수량·좌표·고도·프레임 위치와 사라진 상태 비트이다.
const TYPE_AT = 10, STATE_AT = 11, QUANTITY_AT = 12, X_AT = 14, Y_AT = 18, HEIGHT_AT = 30, OWNER_AT = 34, FRAME_AT = 36;
const GONE = 3;
// 폭발과 충돌 그림인 객체의 TYPE 번호이다. 한 프레임에 한 장씩만 넘어가므로 화면이 느리면 늦게 사라진다. (2027-01-01 E3094)
const EXPLOSION = 160;
// 패배 연출의 시간(게임 초)이다: 신전이 무너진 뒤 첫 유닛까지, 유닛 사이의 최대 간격, 모든 유닛을 부수는 전체 시간, 마지막 폭발이 사라질 때까지(실측 0.85초), 그래도 끝나지 않을 때 결과를 알리는 한도. (2027-01-01 E3093)
const COLLAPSE = Object.freeze({ delay: 0.6, gap: 0.15, span: 3, settle: 1.2, limit: 8 });
// 폭발과 함께 지우는 삭제 표시와, 어떤 유닛의 HP 보다도 큰 피해이다.
const EXPLODE_DELETE = 0x100000, FATAL_DAMAGE = 0x7fffffff;
// 건물에서 나와 돌아다니는 사람의 TYPE 번호이다. 배경 인물이라 패배 연출에서 부수지 않는다.
const DUDE = 70;

// 이웃 연결 비트(1 북·2 동·4 남·8 서)에 맞는 강화된 다리 조각의 프레임 번호이다. codes 는 다리 TYPE 의 프레임 코드이다.
// 원본과 같은 방향 글자 표로 고르고, 강화 조각이 없는 글자(이웃이 하나도 없는 P)는 같은 글자의 첫 조각을 쓴다.
// 숫자 표를 손으로 옮겨 적었을 때 막다른 끝과 세 갈래 조각이 뒤바뀌어 다리가 붙어만 있는 것처럼 보였다. (2026-12-30 E3077 사용자 제보로 바꿈)
export function keepIslandBridgeFrame(codes, mask) {
    const side = orientationLetter(mask).charCodeAt(0), hard = codes.findIndex((code) => code.side === side && (code.flags & HARD_FRAME));
    return hard >= 0 ? hard : codes.findIndex((code) => code.side === side);
}

// 갈래마다 따로 세는 순번 index(0부터)로 공중 적의 시작 위치를 가로로 옮기는 칸 수(-spread~spread)이다. 황금비 순서라 앞뒤 적이 멀리 떨어지고 한쪽에 몰리지 않는다.
// 난수를 쓰지 않아 네 판본과 다시 하기에서 같은 자리에 나온다. (2026-12-30 E3078 사용자 요청: 한 줄로만 내려오던 것을 퍼뜨림)
export function keepIslandAirOffset(index, spread) { return Math.floor(((0.5 + index * 0.618033988749895) % 1) * (2 * spread + 1)) - spread; }

// 자료의 경로점을 이동용 점과 방향으로 편다. 꺾이는 곳은 같은 점을 새 방향으로 한 번 더 넣어 제자리에서 돈다. (방향 0 북·2 동·4 남·6 서)
export function keepIslandRoute(points) {
    const route = { points: [], directions: [] };
    // 이어지는 두 점마다 그 구간의 시작과 끝을 같은 방향으로 넣는다.
    for (let index = 1; index < points.length; index += 1) {
        const [fromX, fromY] = points[index - 1], [toX, toY] = points[index], direction = RawSquidNeighbors.direction(fromX, fromY, toX, toY);
        route.points.push({ x: fromX, y: fromY }, { x: toX, y: toY }); route.directions.push(direction, direction);
    }
    return route;
}

// 모든 경로가 지나는 칸을 'x,y' 집합으로 돌려준다(갈래가 합쳐지는 칸은 한 번만 든다).
export function keepIslandCells(paths) {
    const cells = new Set();
    // 각 경로의 꺾임점 사이를 한 칸씩 따라가며 지나는 칸 좌표를 모두 모은다.
    for (const points of paths) for (let index = 1; index < points.length; index += 1) {
        const [fromX, fromY] = points[index - 1], [toX, toY] = points[index], stepX = Math.sign(toX - fromX), stepY = Math.sign(toY - fromY);
        // 구간의 시작 칸부터 끝 칸까지 한 칸씩 넣는다.
        for (let x = fromX, y = fromY; ; x += stepX, y += stepY) { cells.add(`${x},${y}`); if (x === toX && y === toY) break; }
    }
    return cells;
}

// 스테이지 하나의 월드 처리이다.
export class KeepIslandWorld {
    // 세션 소유자, 시작 계획, 웨이브 진행, 살아 있는 적(SID → 기록), 강화 다리 SID, 신전 SID, 지난 프레임 시각이다.
    #owner; #plan; #waves; #enemies = new Map(); #bridges = new Set(); #temple = 0; #last = null;
    // 아직 월드에 나오기 전(생성 중)인 비행 적, 결과 통지 여부, 월드를 정리하는 중인지, 마지막 표시 값이다.
    #airborne = new Map(); // 갈래마다 다음 공중 적의 순번이다. 가로로 퍼진 시작 위치를 고른다. 갈래끼리 좌우로 똑같이 움직이지 않게 갈래 번호의 두 배에서 시작한다. (2026-12-30 E3078)
    #creating = 0; #reported = false; #shown = { result: 0 }; #closed = false; #status = ''; #upgrades = null; // 마지막은 유닛 업그레이드(E3066)다.
    // 이 판에서만 바꾼 TYPE 기록과 원래 가격이다. 떠날 때 되돌린다. (2026-12-30 E3070)
    #costs = [];
    // 패배 연출의 진행이다: { begin(신전이 무너진 시각), queue(부술 SID, 신전에서 가까운 순서), gap, next(다음 파괴 시각), last(마지막 파괴 시각), done }. 패배 전에는 null 이다. (2027-01-01 E3093)
    #collapse = null;

    // 세션 소유자와 배치 계획을 받아 보관하고 적 생성 통지를 연결한 웨이브 진행기를 만든다.
    constructor(owner, plan) {
        this.#owner = owner; this.#plan = plan;
        this.#waves = new KeepIslandWaves(plan.stage, plan.data.rules, { spawn: (enemy) => { this.#spawn(enemy); } });
    }

    // 웨이브 진행(화면·메뉴·시험이 읽는다)이다.
    get waves() { return this.#waves; }
    // 지금 살아 있는 적의 SID 목록이다.
    get enemies() { return [...this.#enemies.keys()]; }
    // 유닛 업그레이드(메뉴·시험이 읽는다)이다. (2026-12-29 E3066)
    get upgrades() { return this.#upgrades; }
    // 신전 SID 이다.
    get temple() { return this.#temple; }
    // 가려진 위쪽 칸 수이다.
    get hiddenRows() { return this.#plan.stage.hiddenRows; }
    // 적의 겉모습 단계 자료(기울기·색·크기)이다. 적이 지나는 최상위 다리는 검붉은 색만 갖고, 그 밖의 객체는 null 이다.
    look(sid) { return this.#enemies.get(sid)?.look ?? (this.#bridges.has(sid) ? this.#plan.data.rules.bridgeLook : null); }

    // 이 SID 가 적인지이다(생성 중인 적 포함).
    isEnemy(sid) { return sid === this.#creating || this.#enemies.has(sid); }
    // 피해와 사격을 막는 객체인지이다: 강화 다리, 가려진 구역 안의 적, 신전에 닿아 타는 적.
    protects(sid) {
        if (this.#bridges.has(sid)) return true;
        const enemy = this.#enemies.get(sid);
        return Boolean(enemy) && (enemy.burnUntil !== null || this.#view(sid).getFloat32(Y_AT, true) < this.hiddenRows);
    }
    // 가려진 구역에 걸치는 배치인지이다. 좌표는 발자국의 오른쪽 아래 칸이다. 패배 연출 중에는 어디에도 놓지 못한다.
    hidesPlacement(query) { return this.#last !== null && (this.#collapse !== null || query.y - this.#height(query.type) + 1 < this.hiddenRows); }

    // 시작 배치를 놓고 월드의 관문을 연결한다. 간헐천·신전·워크샾·강화 다리 순서이다.
    build() {
        const o = this.#owner, { stage, data } = this.#plan, rules = data.rules;
        // 간헐천마다 매장량을 자료의 값으로 바꾼다.
        for (const [x, y, power] of stage.geysers) { this.#support(x, y); const sid = this.#place(GEYSER, x, y, 0); this.#write(sid).setUint16(QUANTITY_AT, power, true); }
        this.#temple = this.#place(TEMPLE, stage.temple[0], stage.temple[1], PLAYER);
        // 자료에 레벨이 있는 워크샾은 그 레벨로 시작한다. 원본의 저장값은 0 이 레벨 I 이다. (2026-12-29 E3068)
        for (const [name, [x, y]] of Object.entries(stage.workshops)) this.#place(this.#type(name), x, y, PLAYER, null, (rules.workshopLevels[name] ?? 1) - 1);
        // 곁가지는 이어 붙인 다리 조각의 남는 팔이다. 모양일 뿐 적은 지나지 않는다. (2026-12-29 E3069)
        const cells = new Set([...keepIslandCells(stage.paths), ...stage.stubs.map(([x, y]) => `${x},${y}`)]), spots = o.world.storage.spots;
        const linked = (x, y) => cells.has(`${x},${y}`) || Boolean(spots[y * 256 + x] & 2); // 이웃 칸이 하얀 다리나 섬이면 잇는다.
        // 섬 지면이 아닌 경로 칸마다 이웃에 맞는 강화 프레임의 다리를 놓는다.
        for (const cell of cells) {
            const [x, y] = cell.split(',').map(Number); if (spots[y * 256 + x] & 2) continue;
            const mask = (linked(x, y - 1) ? 1 : 0) | (linked(x + 1, y) ? 2 : 0) | (linked(x, y + 1) ? 4 : 0) | (linked(x - 1, y) ? 8 : 0);
            this.#bridges.add(this.#place(BRIDGE, x, y, PLAYER, keepIslandBridgeFrame(o.core.frames[BRIDGE].codes, mask)));
        }
        o.core.graph.rebuild(true);
        o.hp.bindPrices(new Map(Object.entries(rules.prices).map(([name, price]) => [this.#type(name), price])));
        // 덱에서 집을 때와 놓을 때는 TYPE 기록의 가격을 직접 읽으므로 기록도 바꾼다. 메뉴에만 새 가격이 보이고 원래 가격으로 지어지던 것을 고쳤다. (2026-12-30 E3070 사용자 제보)
        for (const [name, price] of Object.entries(rules.prices)) for (const record of new Set([o.core.types[this.#type(name)], o.world.storage.types[this.#type(name)]])) { this.#costs.push([record, record.cost]); record.cost = price; }
        o.hp.bindExclusion((sid) => this.#collapse !== null || this.isEnemy(sid) || this.#bridges.has(sid)); // 강화 다리를 회수해도 돈을 주지 않는다(삭제도 거부된다). 패배 연출로 부서지는 유닛도 같다.
        o.state.gunTargetState.excluded = (sid) => this.protects(sid);
        // 건설이나 건물에서 나온 사람이 자리를 비울 때 적의 경로가 지워지지 않게 한다. 적은 경로를 한 번만 받아 그 자리에 멈췄다. (2026-12-30 E3070 사용자 제보)
        o.state.buildingEffectsState.excluded = (sid) => this.isEnemy(sid);
        o.world.bindDestroyGuard((sid) => this.#destroying(sid)); this.#harden((sid) => this.#bridges.has(sid));
        this.#upgrades = new KeepIslandUpgrades(o, rules.upgrade, { eligible: (sid) => this.#collapse === null && !this.#bridges.has(sid) && sid !== this.#temple }); this.#upgrades.bind();
        this.#last = o.core.processState.now; this.#publish();
    }

    // 게임 시각까지 진행한다. 일시 정지 중에는 시각이 그대로라 아무 일도 하지 않는다.
    frame(now) {
        if (this.#closed || this.#last === null) return;
        this.#creating = 0;
        const seconds = Math.max(0, now - this.#last); this.#last = now;
        // 진행 중 목록이 바뀌므로 사본을 돈다.
        for (const [sid, enemy] of [...this.#enemies]) this.#step(sid, enemy, now, seconds);
        this.#upgrades.frame(now); this.#waves.advance(seconds); this.#waves.settleMoney(this.#money()); this.#publish();
        if (this.#waves.phase === 'lost') this.#collapsing(now); // 패배하면 유닛이 모두 부서진 뒤에 알린다. (2027-01-01 E3093 사용자 요청)
        // 승패 안내는 다른 대화창이 열려 있으면 거부되므로 열릴 때까지 매 프레임 다시 요청한다.
        if (this.#waves.finished && !this.#reported && (this.#collapse === null || this.#collapse.done)) this.#reported = this.#owner.outcome.event(this.#shown, 'result', true, this.#waves.phase === 'won' ? 'Succeeded' : 'Failed', this.#waves.phase !== 'won'); // 이겼을 때는 게임이 계속 흐른다(2026-12-30 E3070).
    }

    // 패배 연출 한 프레임이다. 신전에서 가까운 유닛부터 간격을 두고 부수고, 마지막 폭발이 사라지면 done 으로 바꾼다. 게임 시각을 쓰므로 일시 정지하면 함께 멈춘다.
    // 부수는 동안 새로 나온 유닛(워크샾에서 막 나온 것 등)도 이어서 부순다. 다리는 그대로 둔다. (2027-01-01 E3093)
    #collapsing(now) {
        const work = this.#collapse; if (work.done) return;
        if (now >= work.begin + COLLAPSE.limit) { work.done = true; return; }
        if (now < work.next) return;
        if (!work.queue.length) {
            work.queue = this.#units(); if (!work.queue.length) { work.next = now + COLLAPSE.gap; work.done = now >= work.last + COLLAPSE.settle && !this.#exploding(); return; }
            work.gap = Math.min(COLLAPSE.gap, COLLAPSE.span / work.queue.length);
        }
        // 한 프레임에 지난 시간만큼 부순다. 이미 다른 폭발에 휩쓸려 사라진 유닛은 건너뛴다.
        while (work.queue.length && work.next <= now) { const sid = work.queue.shift(); if (!this.#standing(sid)) continue; this.#wreck(sid); work.last = now; work.next += work.gap; }
        if (!work.queue.length) work.next = now + COLLAPSE.gap; // 남은 유닛이 있는지 잠시 뒤에 다시 본다.
    }
    // 폭발 그림이 아직 남아 있는지이다. 화면이 느린 기기에서 폭발이 끝나기 전에 패배 창이 뜨던 것을 막는다. (2027-01-01 E3094)
    #exploding() {
        const pool = this.#owner.core.pool;
        // 월드의 모든 슬롯에서 폭발 객체를 찾는다.
        for (let sid = 2; sid < pool.capacity; sid += 1) { const raw = pool.slot(sid); if (raw[TYPE_AT] === EXPLOSION && !(raw[STATE_AT] & GONE)) return true; }
        return false;
    }
    // 유닛 하나를 전투에서 부서질 때와 같은 피해로 부순다. 피해를 받지 않는 상태(나타나는 중 등)면 폭발과 함께 지운다.
    #wreck(sid) { const o = this.#owner; o.developerDamage(sid, FATAL_DAMAGE, 0, 0); if (this.#standing(sid)) o.world.destroy(sid, EXPLODE_DELETE); }
    // 이 SID 가 아직 서 있는 플레이어의 건물이나 유닛인지이다. HP 가 없는 지형·효과, 배경 인물, 다리는 아니다.
    #standing(sid) {
        const raw = this.#owner.core.pool.slot(sid), type = raw[TYPE_AT];
        return !(raw[STATE_AT] & GONE) && raw[OWNER_AT] === PLAYER && type !== DUDE && type !== BRIDGE && sid !== this.#temple && this.#owner.core.types[type]?.maxHitPoints > 0;
    }
    // 남아 있는 플레이어 유닛의 SID 를 신전에서 가까운 순서로 준다. 거리가 같으면 번호가 작은 것이 먼저라 네 판본의 순서가 같다.
    #units() {
        const list = [], [templeX, templeY] = this.#plan.stage.temple, pool = this.#owner.core.pool;
        // 월드의 모든 슬롯에서 플레이어 유닛만 모은다.
        for (let sid = 2; sid < pool.capacity; sid += 1) if (this.#standing(sid)) { const at = this.#view(sid); list.push({ sid, distance: Math.hypot(at.getFloat32(X_AT, true) - templeX, at.getFloat32(Y_AT, true) - templeY) }); }
        return list.sort((first, second) => first.distance - second.distance || first.sid - second.sid).map((entry) => entry.sid);
    }
    // 플레이어의 스톰파워이다.
    #money() { const view = new DataView(new ArrayBuffer(4)); view.setUint32(0, this.#owner.sp.get(PLAYER), true); return view.getFloat32(0, true); }

    // 카운트다운을 건너뛰고 다음 웨이브를 시작한다. 카운트다운이 아니면 false 이다.
    startNow() { const started = this.#waves.startNow(); if (started) this.#publish(); return started; }

    // 월드를 떠날 때 관문을 모두 풀고 더 진행하지 않는다. 여러 번 불러도 된다.
    dispose() {
        if (this.#closed) return; this.#closed = true; this.#upgrades?.dispose();
        const o = this.#owner; this.#harden(null); o.world?.bindDestroyGuard(null); o.hp?.bindExclusion(null); o.hp?.bindPrices(null);
        if (o.state?.gunTargetState) o.state.gunTargetState.excluded = null;
        if (o.state?.buildingEffectsState) o.state.buildingEffectsState.excluded = null;
        for (const [record, cost] of this.#costs) record.cost = cost; // 다음 미션은 원래 가격이다.
        this.#costs = [];
        this.#enemies.clear(); this.#bridges.clear();
    }

    // 최상위 다리가 더스트 데빌과 주변 건물 붕괴에도 약해지지 않게 하는 판정을 연결한다. null 이면 푼다. (2026-12-29 E3068)
    #harden(guard) {
        const o = this.#owner; if (o.damageablePost) o.damageablePost.hardened = guard;
        if (o.world?.storage?.usesNativeTransmissionDevices()) o.world.storage.damageablePost.hardened = guard;
    }

    // 슬롯 읽기/쓰기 보기이다.
    #view(sid) { const raw = this.#owner.core.pool.slot(sid); return new DataView(raw.buffer, raw.byteOffset, raw.byteLength); }
    // 할당된 객체 슬롯을 고쳐 쓰기 위한 DataView 를 만들어 돌려준다.
    #write(sid) { const raw = this.#owner.core.pool.allocated(sid); return new DataView(raw.buffer, raw.byteOffset, raw.byteLength); }
    // 유닛 이름의 TYPE 번호와 발자국 높이이다.
    #type(name) { const type = this.#owner.assets.game.typeTable.find(name); if (!(type > 0)) throw new Error(`Twisted Tide 의 모르는 유닛: ${name}`); return type; }
    // TYPE 의 발자국 높이(footY)를 돌려주며 값이 없으면 1 로 본다.
    #height(type) { return this.#owner.core.types[type]?.footY ?? 1; }
    // 섬이 아닌 자리의 간헐천 밑에 받침 바위(3×3 받침과 그 아래로 늘어진 바위)를 놓는다. 일반 미션의 RawLocalGeyser.populate 와 같은 순서와 요청이다.
    // 이것이 없으면 간헐천의 아랫부분이 평평하게 잘려 보인다. (2026-12-29 E3061 사용자 제보로 추가)
    #support(x, y) {
        const o = this.#owner; if (o.world.storage.spots[y * 256 + x] & 2) return;
        o.construction.confirmSupport({ type: o.core.bridgeState.noIslandType, x: x - 2, y: y - 2, player: 0, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 });
    }
    // 객체를 만들어 소유자와 프레임을 정하고 월드에 놓는다.
    #place(type, x, y, owner, frame = null, level = 0) {
        const o = this.#owner, sid = o.world.create(type, 0);
        if (frame !== null) this.#write(sid).setUint32(FRAME_AT, frame, true);
        if (level > 0) o.assetBindings.setState(sid, level); // 저장한 요새를 읽을 때처럼 놓기 전에 정해, 놓을 때 그 레벨의 그림이 된다.
        o.ownership.setOwner(sid, owner); o.world.pop(sid, x, y, 0); return sid;
    }

    // 적 하나를 경로 시작점(지상) 또는 가려진 구역 위쪽의 좌우로 퍼진 자리(공중)에 내보내고 이동을 시작한다.
    #spawn({ unit, tier, path }) {
        const o = this.#owner, { data, stage, difficulty } = this.#plan, base = data.units[unit], step = data.tiers[tier], type = this.#type(unit), record = o.core.types[type];
        const route = keepIslandRoute(stage.paths[path]), air = base.kind === 'air', speed = base.speed * step.speed;
        const foot = air ? { x: ((record.footX ?? 1) - 1) / 2, y: ((record.footY ?? 1) - 1) / 2 } : { x: 0, y: 0 };
        const order = air ? this.#airborne.get(path) ?? path * 2 : 0; if (air) this.#airborne.set(path, order + 1);
        const start = air ? { x: stage.paths[path][0][0] + keepIslandAirOffset(order, data.rules.spawn.airSpread) + foot.x, y: Math.max(4, stage.hiddenRows - AIR_SPAWN_ROWS) } : route.points[0];
        const end = air ? { x: stage.temple[0] - 3.5 + foot.x, y: stage.temple[1] - 3.5 + foot.y } : route.points.at(-1);
        const sid = o.world.create(type, 0); this.#creating = sid;
        const enemy = { unit, air, speed, damage: Math.round(base.damage * step.damage), value: Math.floor(base.value * step.value), look: step.look, start, end, begin: o.core.processState.now, path: null, burnUntil: null };
        this.#enemies.set(sid, enemy); this.#creating = 0;
        o.ownership.setOwner(sid, ENEMY);
        if (BALLOONS.includes(unit)) this.#write(sid).setUint8(HEIGHT_AT, CRUISE_HEIGHT);
        o.world.pop(sid, start.x, start.y, 0);
        const points = Math.max(1, Math.round(base.hp * step.hp * data.rules.difficultyHp[difficulty] * keepIslandStageHp(stage, this.#waves.wave, data.rules)));
        setRawSquidHitPoints(o.core.pool, sid, stage.endless ? Math.min(points, stage.endless.hpLimit) : points); // HP 는 32비트라 무한 모드에서는 상한을 둔다.
        const kinds = GROUND_KINDS[unit] ?? (BALLOONS.includes(unit) ? { balloon: true } : null);
        if (kinds) enemy.path = o.motion.paths.startFixed({ parent: sid, kinds, points: air ? [start, end] : route.points, directions: route.directions, speed, onArrive: () => { this.#arrive(sid, enemy); } });
    }

    // 적 하나의 프레임이다: 사라진 적 정리, 타는 시간, 얼림, 직접 나는 비행체의 이동을 처리한다.
    #step(sid, enemy, now, seconds) {
        const o = this.#owner;
        if (this.#view(sid).getUint8(STATE_AT) & GONE) { this.#removed(sid, enemy); return; }
        if (enemy.burnUntil !== null) { if (now >= enemy.burnUntil) o.world.destroy(sid, 0); return; }
        if (enemy.path) { if (seconds > 0 && !enemy.air && o.core.processes.findEvent(sid, FROZEN_EVENT) !== null) enemy.path.runtime.delay(seconds); return; }
        const length = Math.hypot(enemy.end.x - enemy.start.x, enemy.end.y - enemy.start.y), ratio = Math.min(1, (now - enemy.begin) * enemy.speed / length);
        if (ratio >= 1) { this.#arrive(sid, enemy); return; }
        const slot = this.#view(sid), frame = slot.getUint32(FRAME_AT, true), codes = o.core.frames[slot.getUint8(TYPE_AT)], code = codes.codes[frame], run = codes.run(code.side);
        o.world.unpop(sid, 0);
        // 현재 방향 글자의 프레임만 차례로 돌린다.
        if (run.count > 1) this.#write(sid).setUint32(FRAME_AT, run.first + Math.floor(now / FLYER_FRAME_SECONDS) % run.count, true);
        o.world.pop(sid, enemy.start.x + (enemy.end.x - enemy.start.x) * ratio, enemy.start.y + (enemy.end.y - enemy.start.y) * ratio, MOVE_POP_FLAGS);
    }

    // 신전에 닿은 적이다. 폭발하고 불이 붙은 채 잠시 뒤 사라지고 신전에 종류별 피해를 준다. 파괴 수에는 세지 않는다.
    #arrive(sid, enemy) {
        if (enemy.burnUntil !== null || this.#closed) return;
        const o = this.#owner; enemy.burnUntil = o.core.processState.now + BURN_SECONDS;
        o.particles?.addBurning(sid, 1);
        // 건물이 터질 때와 같은 폭발·파편·소리를 낸다. (2026-12-30 E3070 사용자 요청)
        o.ritualExplosion?.(sid); const at = this.#view(sid); o.services.sound.playOnceAt?.(at.getFloat32(X_AT, true), at.getFloat32(Y_AT, true), o.soundNames.lookup('explosion.wav'), 0, 0);
        if (this.#temple && !(this.#view(this.#temple).getUint8(STATE_AT) & GONE)) o.developerDamage(this.#temple, enemy.damage, 0, 0);
    }

    // 모든 삭제 앞의 관문이다. 강화 다리는 거부하고, 적과 신전은 집계한 뒤 그대로 삭제하게 둔다.
    #destroying(sid) {
        if (this.#closed) return false;
        if (this.#bridges.has(sid)) return true;
        const enemy = this.#enemies.get(sid);
        if (enemy) this.#gone(sid, enemy);
        else if (sid === this.#temple) {
            const over = this.#waves.finished; this.#waves.templeLost(); this.#waves.settleMoney(this.#money()); // 무너지는 순간의 금액이다.
            if (!over) { const begin = this.#last ?? 0; this.#collapse = { begin, queue: [], gap: COLLAPSE.gap, next: begin + COLLAPSE.delay, last: begin, done: false }; }
        }
        else this.#upgrades?.removed(sid);
        return false;
    }
    // 관문을 거치지 않고 사라진 적도 한 번만 집계한다.
    #removed(sid, enemy) { this.#gone(sid, enemy); }
    // 적 하나를 목록에서 빼고 전투 파괴면 가치의 정해진 비율을 플레이어에게 준다.
    #gone(sid, enemy) {
        this.#creating = sid; // 이어지는 삭제 보상 판정에서도 적으로 남긴다.
        this.#enemies.delete(sid);
        if (enemy.burnUntil !== null) { this.#waves.enemyArrived(); return; }
        this.#waves.enemyKilled(); if (this.#waves.phase === 'lost') return; // 진 뒤의 처치는 수입이 없다.
        const reward = Math.floor(enemy.value * this.#plan.data.rules.killRewardPercent / 100);
        if (reward) this.#owner.hp.addSp(PLAYER, Math.fround(reward));
    }

    // 화면에 보일 값이 바뀌었을 때만 알린다.
    #publish() {
        const waves = this.#waves, status = { phase: waves.phase, wave: waves.wave + 1, waves: waves.waveCount, countdown: Math.ceil(waves.countdown), remaining: waves.remaining };
        const text = JSON.stringify(status); if (text === this.#status) return;
        this.#status = text; this.#plan.status?.(status); if (this.#plan.stage.endless && waves.phase === 'wave') this.#plan.record?.(waves.wave + 1);
    }
}
