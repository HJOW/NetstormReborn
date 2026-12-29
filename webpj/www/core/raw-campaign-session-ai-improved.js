// 20차 개선 AI의 Session 결선이다(cpppj `client/RawCampaignSession.cpp` 의 AiPolicyFor·AiImprovedSnapshot·AiImprovedAfterDrops·AiImprovedDirectorHooks 연결·AiImprovedObservation, CP-AI20).
// 같은 Session owner 의 실제 AI 본체·풀·Player·동맹·TYPE 를 읽어 전략 판본을 정하고, 읽기 전용 월드 스냅샷을 만들고, 기존 다리 진행을 거점용으로 빌린다.
// 사용: raw-campaign-session-ai.js 의 bindBrains 가 createAiImprovedDirector 로 o.aiImproved 를 만들고 생성 직후 등록·소멸 직전 삭제를 연결하며,
//       raw-campaign-session-motion-runtime.js 가 준비 뒤 update·배치 뒤 aiImprovedAfterDrops·다리 단계 bridges·배치 점수 adjust·반복 허용 allowRepeat 를 연결한다.
// cpppj 와의 차이(가장 가까운 대응): ① 설치 모드 열거(CampaignInstallMode) 대신 웹/Electron 의 실제 구분값을 쓴다 — 편집은 globals.editor, LAN/메타는 미션 장부(globals.missionPost)가 꺼져 있거나
//   메타맵(ownerMode.challenge)이 켜져 있거나 설치 모드가 campaign 이 아닌 경우다. ② 테스트 자동 플레이 설정(ConfiguredCampaignTestPlay)은 프로세스 전역 대신 선택 서비스 services.ai.testPlay() 로 받는다
//   (e2e/ally-ai-test-control.js 만 공급하며 일반 실행에는 없다). ③ 풀 순회는 슬롯 사본을 만들지 않는 물리 대여(pool.physical)를 읽기 전용으로만 쓴다.
// 이 모듈은 DOM 을 쓰지 않는다. (2026-12-24 E3011: cpppj CP-AI20 이식으로 추가)
import { AiPolicy, AiCell, AiTargetKind, aiPolicyName, aiUnitDps, classifyAiTarget, createAiImprovedUnit, createAiImprovedWorld, createAiPolicyQuery, describeAiImprovedPlan, selectAiPolicy } from './ai-improved-strategy.js';
import { AiImprovedDirector } from './ai-improved-director.js';
import { AiGunArc } from './ai-priest-safety.js';
import { aiDifficultyFromValue } from './ai-difficulty.js';
import { isAiEnemyOfLocal } from './ai-alliance-side.js';
import { countContained } from './raw-contained-finder.js';
import { findContainedGenus } from './raw-ai-carrier-actions.js';

// 원본 목표 변경 초기화가 다리 시작점에 쓰는 무효 좌표(−10000.0f) 비트다. (2026-12-24 E3011)
const UNSET_BITS = 0xc61c4000;
// Player 기록 한 개의 크기와 그 안의 동맹 마스크(+54)·첫 지역(+78) 위치다. (2026-12-24 E3011)
const PLAYER_BYTES = 180, PLAYER_ALLIES = 0x54, PLAYER_REGION = 0x78;
// 공중만 공격하는 밴더 타워(thunderArcher)의 TYPE 번호다. (2026-12-29 E3064)
const AIR_ONLY_ARCHER = 148;
// 점유 지도 한 변의 칸 수다(spot/표면 지도의 행 stride). (2026-12-24 E3011)
const MAP_SIDE = 256;

// 같은 바이트 배열의 현재 내용을 호스트 정렬과 무관하게 읽는 보기다. (2026-12-24 E3011)
function viewOf(bytes) { return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); }

// 테스트 비교용 전략 판본 이름을 해석한다(cpppj CampaignTestPlay 의 ParsePolicy). legacy(기존)와 improved(개선)만 받으며 대소문자는 구분하지 않는다.
// null/undefined 는 "지정 없음"으로 null 을 돌려주고, 다른 값은 거부한다. (2026-12-24 E3011)
export function parseAiPolicyName(option, text) {
    if (text === null || text === undefined) return null;
    const lower = String(text).toLowerCase();
    if (lower === 'legacy') return AiPolicy.Legacy1078;
    if (lower === 'improved') return AiPolicy.Improved20;
    throw new RangeError(`${option} 값은 legacy/improved여야 합니다: ${text}`);
}

// 생성 직전의 설정으로 이 AI의 전략 판본을 정한다(cpppj AiPolicyFor). 데모·편집·LAN/메타는 기존 전략이고, 테스트 자동 플레이의 로컬/동맹 AI는 개선,
// 그 밖에는 적 AI의 유효 난이도가 어려움/아주 어려움일 때만 개선이다. 테스트 명시 지정(allyPolicy/enemyPolicy)이 있으면 그 값이 우선한다.
// o 는 Session owner, settings 는 생성자에 넘기는 600BYTE 설정(동맹 목록 +23c 포함)이다. known `{ demo, value }` 는 같은 생성 호출의 난이도 조회가 이미 읽은 데모 여부와 난이도 저장값이며(없으면 null),
// 있으면 서비스를 다시 부르지 않는다(cpppj 는 다시 조회하지만 값은 같다). 난이도·테스트 서비스가 둘 다 없으면 개선이 될 수 없으므로 데모 서비스도 읽지 않는다. (2026-12-24 E3011)
export function aiPolicyFor(o, owner, settings, known = null) {
    const query = createAiPolicyQuery();
    query.editor = Boolean(o.globals.editor);
    query.multiplayer = (o.services.installMode !== undefined && o.services.installMode !== 'campaign') || !o.globals.missionPost || Boolean(o.core.ownerMode.challenge);
    // Test Battle은 편집 플래그를 내린 새 월드이므로 Guide의 현재 전투 모드도 난이도·강제 전략보다 먼저 제외한다.
    if (query.editor || query.multiplayer || o.services.ai.testBattle?.()) return AiPolicy.Legacy1078; // 편집·LAN·메타는 미션 서비스(데모/난이도)를 읽지 않고 기존 전략으로 둔다.
    const difficulty = o.services.ai.difficulty, testPlay = o.services.ai.testPlay;
    if (typeof difficulty !== 'function' && typeof testPlay !== 'function') return AiPolicy.Legacy1078; // 난이도도 테스트 설정도 없으면 항상 기존 전략이다.
    const local = o.playerState.battleOwner;
    if (owner < 1 || owner >= 9 || local < 1 || local >= 9) return AiPolicy.Legacy1078; // 범위 밖 소유자는 동맹표를 읽지 않고 기존 전략으로 둔다.
    query.demo = known ? known.demo : o.services.missionOutcome.demo() !== 0;
    query.enemyOfLocal = isAiEnemyOfLocal(owner, local, viewOf(o.players).getUint32(local * PLAYER_BYTES + PLAYER_ALLIES, true), settings);
    // 동맹 AI의 난이도는 따로 묻는다(difficulty 는 동맹에게 보통을 준다). (2026-12-27 E3038)
    const friendly = o.services.ai.friendlyDifficulty;
    if (!query.enemyOfLocal) query.level = aiDifficultyFromValue(typeof friendly === 'function' && !query.demo ? friendly() : 0);
    else query.level = aiDifficultyFromValue(known ? known.value : typeof difficulty === 'function' && !query.demo ? difficulty(owner, query.enemyOfLocal) : 0);
    const test = typeof testPlay === 'function' ? testPlay() : null;
    const testActive = Boolean(test) && !query.demo && !query.editor && !query.multiplayer; // 테스트 설정은 캠페인/일반 미션과 스커미시에만 적용한다.
    if (testActive) {
        query.testAlly = Boolean(test.allyAi) && !query.enemyOfLocal;
        query.forced = query.enemyOfLocal ? parseAiPolicyName('enemyPolicy', test.enemyPolicy) : parseAiPolicyName('allyPolicy', test.allyPolicy);
    }
    return selectAiPolicy(query);
}

// token 의 AI 시점에서 현재 월드를 요약한다(cpppj AiImprovedSnapshot). 풀·Player·동맹·TYPE 를 읽기만 하며 게임 상태·난수·AI 목록을 바꾸지 않는다.
// 반환: ai-improved-strategy.js 의 월드 스냅샷(객체는 번호 오름차순, float 필드는 단정도 값). (2026-12-24 E3011)
export function aiImprovedSnapshot(o, token) {
    const c = o.core, pool = c.pool, types = c.types;
    const raw = viewOf(o.aiMemory.bytes(token)), result = createAiImprovedWorld();
    result.owner = raw.getUint32(0x260, true); result.enemy = raw.getUint32(0x264, true);
    if (result.owner < 1 || result.owner >= 9 || result.enemy >= 9) throw new RangeError('개선 AI 스냅샷의 현재 owner/적 범위');
    const players = viewOf(o.players);
    // 소유자 1..8의 적대 여부(방향별 동맹표의 자기 행)와 신전 생존을 읽는다.
    for (let other = 1; other < 9; other += 1) {
        result.hostile[other] = other !== result.owner && o.alliances[result.owner * 9 + other] === 0;
        const region = players.getInt32(other * PLAYER_BYTES + PLAYER_REGION, true);
        result.templeAlive[other] = region !== o.noRegion && o.islands.temple(region) !== 0;
    }
    result.homeX = raw.getFloat32(0x268, true); result.homeY = raw.getFloat32(0x26c, true); // 신전이 없을 때의 자기 지역 중심이다.
    const temple = raw.getUint32(0x294, true);
    if (temple && temple < pool.capacity && temple <= 65535) { const center = c.neighbors.center(temple); result.homeX = Math.fround(center[0]); result.homeY = Math.fround(center[1]); }
    result.bridgePeriod = raw.getFloat32(0x220, true); result.bridgeStock = raw.getInt32(0x238, true); result.mapLimit = o.cursorManaGlobals.mapLimit; result.now = c.processState.now;
    // 기존 다리 탐색과 같은 점유 지도(spot)와 지면 지도(hash0)다. 지도 밖과 남의 지면은 Foreign, 자기 지면과 지면 없는 점유 칸(다리 옆 시설)은 Own이다.
    const spots = c.spots, surfaces = c.hash.view(0), self = result.owner;
    result.cell = (x, y) => {
        if (x < 0 || y < 0 || x >= MAP_SIDE || y >= MAP_SIDE) return AiCell.Foreign;
        const at = y * MAP_SIDE + x;
        if (!spots[at]) return AiCell.Open;
        const surface = surfaces[at];
        if (!surface) return AiCell.Own;
        return pool.physical(surface)[34] === self ? AiCell.Own : AiCell.Foreign;
    };
    const abilities = raw.getUint32(0x248, true);
    result.mayAdvance = (abilities & 0x1000) !== 0 && (abilities & 0x24) !== 0; // BUILD_BRIDGES와 (ATTACH_TO_ENEMY_ISLAND 또는 ENCIRCLE_ENEMY_ISLAND)다.
    result.wallet = raw.getInt32(0x2d8, true); result.baseCost = raw.getInt32(0x290, true);
    result.resourcesReady = raw.getUint32(0x2d0, true) !== 0; result.geyserIdle = raw.getUint32(0x2d4, true) === 2 && raw.getUint32(0x3cc, true) === 0;
    result.priestCaptured = Boolean(o.outcome) && Boolean(o.outcome.priestCaptured(result.owner));
    // 마무리용 연결 표적: 원본 준비가 적어 둔 주 적의 신전(+2a8), 신전이 없고 CAPTURE_ENEMY_PRIEST(0x100)가 있으면 주 적의 사제(+2a0)다. 지도 위에 있을 때만 쓴다. (2026-12-24 E3012: cpppj 연결 거점)
    const enemyTemple = raw.getUint32(0x2a8, true), enemyPriest = raw.getUint32(0x2a0, true), ownGraph = raw.getUint32(0x298, true);
    const linkNumber = enemyTemple ? enemyTemple : (abilities & 0x100) ? enemyPriest : 0;
    if (linkNumber && linkNumber < pool.capacity && linkNumber <= 65535 && !(pool.physical(linkNumber)[11] & 0x0f)) {
        const center = c.neighbors.center(linkNumber);
        result.linkTarget = linkNumber; result.linkX = Math.fround(Math.floor(center[0])); result.linkY = Math.fround(Math.floor(center[1]));
        if (enemyTemple) result.linked = raw.getUint32(0x2ac, true) === ownGraph; // 원본이 같은 프레임에 읽어 둔 적 신전 그래프다.
        else { // 사제는 발밑 지면의 그래프로 본다.
            const cx = Math.trunc(result.linkX), cy = Math.trunc(result.linkY);
            const surface = cx >= 0 && cy >= 0 && cx < MAP_SIDE && cy < MAP_SIDE ? surfaces[cy * MAP_SIDE + cx] : 0;
            result.linked = surface !== 0 && (o.anchor.graphFor(surface) >>> 0) === ownGraph;
        }
    }
    const technologyParent = o.player.technology(result.owner | 0);
    if (technologyParent && technologyParent < pool.capacity && technologyParent <= 65535) {
        const count = countContained(pool, o.priestState.contained, technologyParent, 8, 0);
        // 지금 생산할 수 있는 품목(mask 8) 가운데 아처·캐논·새집의 가장 긴 사거리를 대표 사거리로 쓴다.
        for (let index = 0; index < count; index += 1) {
            const product = o.priests.carrier.findContained(technologyParent, 8, 0, index);
            if (!product) continue;
            const slot = pool.physical(product), type = slot[18] | (slot[19] << 8);
            if (type < types.length && (types[type].group === 0 || types[type].group === 1 || types[type].group === 3) && types[type].range > result.reach) result.reach = Math.fround(types[type].range); // 아처·캐논·새집이다.
        }
    }
    const capacity = pool.capacity;
    // 지도 위에 실제로 놓인(free·dead·void·contained가 아닌) 자산 객체만 번호 순서로 읽는다.
    for (let number = 2; number < capacity && number <= 65535; number += 1) {
        const slot = pool.physical(number);
        if ((slot[11] & 0x0f) || slot[10] < 70 || slot[10] >= types.length) continue;
        const type = types[slot[10]], owner = slot[34];
        const center = c.neighbors.center(number), x = Math.fround(center[0]), y = Math.fround(center[1]); // 원본 배치·사격이 쓰는 발자국 중심(004adea0)이다. 슬롯 좌표는 발자국의 먼 쪽 모서리라 그대로 쓰면 큰 건물이 어긋난다.
        if (owner === result.owner && slot[10] === o.contentBridgeType) { result.anchors.push([x, y]); continue; } // 자기 다리는 다리 출발점의 표본이다.
        const kind = classifyAiTarget(type.flags2, type.group);
        if (kind === AiTargetKind.Ignored || owner < 1 || owner >= 9) continue;
        const own = owner === result.owner;
        if (own && kind === AiTargetKind.Workshop) result.ownWorkshops += 1;
        if (!(own && kind === AiTargetKind.Gun) && !result.hostile[owner]) continue; // 자기 사격 시설과 적 표적만 전략 계산에 쓴다.
        const unit = createAiImprovedUnit();
        unit.sid = number; unit.owner = owner; unit.x = x; unit.y = y; unit.hp = viewOf(slot).getInt32(26, true); unit.maxHp = type.maxHitPoints | 0;
        unit.dps = Math.fround(aiUnitDps(type.group, type.damagePerSecond)); unit.range = Math.fround(type.range); unit.kind = kind;
        if (!own && kind === AiTargetKind.Gun) {
            // 사제 안전 판단이 쓰는 사격 방향이다. 레인·썬더 캐논은 놓인 방향, 윈드 아처는 보는 방향으로만 쏜다. (2026-12-29 E3064)
            unit.arc = type.group === 1 ? (type.theme === 1 || type.theme === 2 ? AiGunArc.Line : AiGunArc.Cross) : slot[10] === o.state.gunState.readWindArcherType() ? AiGunArc.Cone : AiGunArc.Any;
            unit.hitsGround = type.group !== 6 && slot[10] !== AIR_ONLY_ARCHER; // 밴더 타워는 공중만 쏘고, 펜스(그룹 6)는 짝을 이룬 시설 사이에만 작용한다.
            if (unit.arc === AiGunArc.Line || unit.arc === AiGunArc.Cone) unit.facing = o.gunMode.get(number) & 7;
        }
        if (!own && result.priestCaptured) {
            // 자기 사제의 실제 내용물/원래 소유자(WORD 하위 7비트)로 포획 운반체와 억류 제단을 식별한다. 다른 사제를 실은 운반체와 빈 제단은 해당하지 않는다.
            if (kind === AiTargetKind.Carrier) { const captive = findContainedGenus(pool, o.priestState.contained, types, number, 0x20, 0x200000, 0); unit.holdsOwnPriest = Boolean(captive) && (pool.physical(captive)[12] & 0x7f) === result.owner; }
            else if (kind === AiTargetKind.Altar) { const word = slot[12] | (slot[13] << 8); unit.holdsOwnPriest = word !== 0 && (word & 0x7f) === result.owner; }
        }
        result.units.push(unit);
    }
    return result;
}

// 기존 배치 행동이 이번 호출에서 실제로 배치했으면(+3f4) 그 시설의 예정 화력을 표적(+3fc)에 예약한다(cpppj AiImprovedAfterDrops). 기존 전략 AI에는 아무 일도 하지 않는다. (2026-12-24 E3011)
export function aiImprovedAfterDrops(o, token) {
    if (o.aiImproved.policy(token) !== AiPolicy.Improved20) return;
    const raw = viewOf(o.aiMemory.bytes(token));
    if (!raw.getUint32(0x3f4, true)) return;
    const type = raw.getUint32(0x3e0, true), types = o.core.types;
    if (type >= types.length) return;
    o.aiImproved.noteDeployment(token, raw.getUint32(0x3fc, true), types[type].damagePerSecond);
}

// Session owner 의 개선 전략 연결 계층을 만든다(cpppj ConnectAi 의 AiImprovedDirectorHooks). 스냅샷은 읽기 전용이고 다리 진행은 기존 진행(RawAiBridgeStrategies.foothold)을 그대로 쓴다.
// live()는 부모가 반납된 뒤의 호출을 거부하는 검사다. 반환한 director 는 호출자가 o.aiImproved 에 둔다. (2026-12-24 E3011)
export function createAiImprovedDirector(o, live) {
    const hooks = {
        world: (token) => { live(); return aiImprovedSnapshot(o, token); },
        advance: (token, x, y) => { live(); if (!o.aiBridgeStrategies) throw new Error('개선 AI 다리 전략 미설치'); return o.aiBridgeStrategies.foothold(token, { x: Math.fround(x), y: Math.fround(y) }); },
        // 원본 목표 선택(SelectGoal)의 목표 변경 초기화와 같은 다섯 필드다.
        resetPath: (token) => { live(); const raw = viewOf(o.aiMemory.bytes(token)); raw.setUint32(0x3cc, 0, true); raw.setUint32(0x3d4, UNSET_BITS, true); raw.setUint32(0x3d0, UNSET_BITS, true); raw.setUint32(0x3d8, 1, true); raw.setUint32(0x5f0, 0, true); },
        pathPoint: (token, point) => {
            live(); const raw = viewOf(o.aiMemory.bytes(token));
            point.x = raw.getFloat32(0x3d0, true); point.y = raw.getFloat32(0x3d4, true);
            const limit = Math.fround(o.cursorManaGlobals.mapLimit);
            return point.x > 0 && point.x < limit && point.y > 0 && point.y < limit;
        },
        // 원본 AI 로그와 같은 +b00 관문·종류 29 장치를 쓴다.
        log: (token, text) => { live(); const raw = viewOf(o.aiMemory.bytes(token)); if (!raw.getUint32(0xb00, true) || !o.services.player.log) return; o.services.player.log(29, `AI${raw.getInt32(0x260, true)}: ${text}\n`); },
    };
    return new AiImprovedDirector(() => o.core.processState.now, hooks);
}

// 생성자가 본체를 만든 직후 이 AI의 전략 판본을 등록한다(cpppj createHooks.construct 의 등록부). policy 는 생성 전에 aiPolicyFor 로 정한 값이다.
// 개선 전략이면 콘솔에 한 줄 알린다(cpppj std::clog 와 같은 문구). token 0(생성 실패)과 연결 계층이 없는 owner 는 아무 일도 하지 않는다. (2026-12-24 E3011)
export function registerAiImproved(o, token, owner, policy) {
    if (!token || !o.aiImproved) return;
    o.aiImproved.register(token, owner, policy);
    if (policy === AiPolicy.Improved20) console.info(`개선 AI(20차): owner ${owner} 전략 ${aiPolicyName(policy)} 적용`);
}

// owner AI의 전략 판본·결론·거점·횟수를 탭으로 구분한 한 줄로 돌려준다(describeAiImprovedPlan 형식, cpppj AiImprovedObservation). 계획이 없으면 빈 문자열이다.
// 읽기 전용이며 AI를 실행하지 않는다. 상태 덤프의 `aiplan` 행과 시험이 쓴다. (2026-12-24 E3011)
export function aiImprovedObservation(o, owner) {
    if (!o.aiImproved) return '';
    const plan = o.aiImproved.planOfOwner(owner);
    return plan ? describeAiImprovedPlan(plan) : '';
}

