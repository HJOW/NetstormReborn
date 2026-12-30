// 장기 건설 본체가 빌리는 Client 게임·SP·Player·옵션 owner의 정체성을 보관한다.
// 사용: const backing = new ClientConstructionBacking(gameplay); backing.bind(sp, players, gameplay.battleOptionsOwner()); backing.owners().
import { BRIDGE_CRACK_LIFE } from './bridge-decay.js';
import { ClientBuildReplayGlobals, currentBuildReplayIsLabel, notifyCurrentBuildReplay } from './client-build-replay.js';
import { ClientGameplayGlobals } from './client-gameplay-globals.js';
import { ClientKencloudGlobals } from './client-kencloud-globals.js';
import { ClientPlayerRecords } from './client-player-records.js';
import { ClientSpGlobals } from './client-sp-globals.js';
import { createFortFinishOwnerState, RawIslandRuntime, rawIslandBounds, rawIslandExists, rawIslandOwner } from './raw-island-runtime.js';
import { createCanonPlacementPipelineState, RawCanonPlacementPipeline } from './raw-canon-placement-pipeline.js';
import { createCanonPlacementTerrainState, RawCanonPlacementTerrain } from './raw-canon-placement-terrain.js';
import { FortRandomPlacementState, RawFortRandomPlacement } from './raw-fort-random-placement.js';
import { RawFortFinishOwner } from './raw-fort-finish-owner.js';
import { GemRewardState, RawGemReward } from './raw-gem-reward.js';
import { PlayerPlacementAnchorState } from './raw-player-placement-anchor.js';
import { RawSurfaceStorage } from './raw-surface-storage.js';
import { makeTerrainRegionOwnershipHooks, RawRegionOwnership, RegionOwnershipState } from './raw-region-ownership.js';
import { RawRegionPaint, RegionPaintState } from './raw-region-paint.js';
import { RawVortexOwner } from './raw-vortex-owner.js';
import { reportVortexOwnerMissingIsland } from './raw-vortex-owner-diagnostic.js';
import { RawVortexPreDestroy } from './raw-vortex-pre-destroy.js';
import { RawVortexAscend } from './raw-vortex-ascend.js';
import { RawNuggetReplenish } from './raw-nugget-replenish.js';
import { ClientRandomGlobals } from './random.js';
import { releaseRuntimePin } from './runtime-pin.js';
import { placeBattleNuggets } from './raw-battle-nugget-placement.js';
import { RawCampaignConstructionBindings, RawCampaignConstructionState, bindConstructionRuntime, makePlayerGeyserBoundsState } from './raw-campaign-construction-bindings.js';
import { SquidPostPopList } from './squid-postpop-state.js';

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

// 건설 상태마다 실제 장기 물리·게임 owner의 재결합을 확인한다.
const CONSTRUCTION_PATTERN_BINDINGS = new WeakMap();
// 같은 건설 상태가 최초에 결합한 실제 기록기 owner 또는 명시 null이다.
const CONSTRUCTION_REPLAY_BINDINGS = new WeakMap();
// Deck 항목 추가 진단의 원문 식과 행 번호다.
const GEM_DECK_ASSERTIONS = Object.freeze([
    ['entry[i].type != type', 0x64], ['totalEntries < MAX_ENTRIES', 0x66], ['type==_type', 0x2d],
    ['chance==_chance', 0x2e], ['power==_power', 0x2f], ['numRemaining==_numRemaining', 0x30],
]);

// 같은 Native Client 전역을 건설 패턴·요청·정리 상태에 결합한다. World와 Player는 만들거나 조회하지 않는다.
export function bindClientConstructionPatterns(storage, gameplay, state) {
    if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices() || !(gameplay instanceof ClientGameplayGlobals)
        || storage.authority !== gameplay.authority() || storage.gameAux !== gameplay.gameAux() || !(state instanceof RawCampaignConstructionState)) {
        throw new TypeError('장기 건설 패턴의 같은 실제 Client owner 필요');
    }
    const previous = CONSTRUCTION_PATTERN_BINDINGS.get(state);
    if (previous && (previous.storage !== storage || previous.gameplay !== gameplay)) throw new Error('장기 건설 패턴의 다른 owner 재결합 금지');
    const aux = storage.gameAux;
    // decoder마다 같은 현재 장기 DWORD 여덟 개를 고른다. 기존 배열 사본이나 Session을 보관하지 않는다.
    const patterns = () => [aux.puzzlePieceType, storage.links.bridgeType, storage.links.islandType, storage.links.noIslandType,
        aux.thunderCannonType, aux.rainCannonType, aux.windArcherType, aux.windBlockerType];
    state.place.patternTypesRead = patterns; state.confirm.patternTypesRead = patterns; state.clear.patternTypesRead = patterns; state.request.patternTypesRead = patterns;
    state.clear.sharedBridgeType = () => storage.links.bridgeType;
    state.request.sharedEditor = () => storage.ownerMode.fort; state.request.sharedLocalPlayer = () => gameplay.player.battleOwner;
    state.request.sharedDisplaceGenus = () => aux.constructionDisplaceGenus;
    state.request.sharedIslandType = () => storage.links.islandType; state.request.sharedNoIslandType = () => storage.links.noIslandType;
    CONSTRUCTION_PATTERN_BINDINGS.set(state, { storage, gameplay });
}

// 값형 fallback의 쓰기는 보존하되 공유 전역을 결합한 동안에는 원문처럼 현재 owner를 읽는다.
function borrowConstructionRead(target, key, read) {
    let local = target[key];
    Object.defineProperty(target, key, { enumerable: true, configurable: true, get() { return read(); }, set(value) { local = value; } });
    return () => local;
}

// 같은 Native 장기 Client의 권한·타입·이력·진단·기록기 전역을 건설 상태에 연결한다. Runtime은 별도 결선이다.
export function bindClientConstructionGlobals(storage, gameplay, state, replay = null) {
    if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices() || !(gameplay instanceof ClientGameplayGlobals)
        || storage.authority !== gameplay.authority() || storage.gameAux !== gameplay.gameAux() || !(state instanceof RawCampaignConstructionState)
        || (replay !== null && !(replay instanceof ClientBuildReplayGlobals))) {
        throw new TypeError('장기 건설 전역의 같은 실제 Client owner 필요');
    }
    const previous = CONSTRUCTION_PATTERN_BINDINGS.get(state);
    if (previous && (previous.storage !== storage || previous.gameplay !== gameplay)) throw new Error('장기 건설 전역의 다른 owner 재결합 금지');
    if (CONSTRUCTION_REPLAY_BINDINGS.has(state) && CONSTRUCTION_REPLAY_BINDINGS.get(state) !== replay) throw new Error('장기 건설 전역의 다른 기록기 owner 재결합 금지');
    const metadata = storage.placementAssets; // 이미 로딩한 같은 Source의 진단만 선택한다.
    bindClientConstructionPatterns(storage, gameplay, state);
    const aux = storage.gameAux, authority = storage.authority;
    const boss = () => authority.boss, server = () => authority.server, localPlayer = () => gameplay.player.battleOwner;
    const bridge = () => storage.links.bridgeType, noIsland = () => storage.links.noIslandType;
    state.place.sharedAuthority = state.clear.sharedAuthority = state.notice.sharedAuthority = state.geyser.sharedBoss = boss;
    state.place.sharedServer = server; state.place.sharedLocalPlayer = state.notice.sharedLocalPlayer = localPlayer;
    state.place.sharedPlayerKnown = () => gameplay.player.playerKnown;
    state.place.sharedBridgeType = state.clear.sharedBridgeType = bridge;
    state.place.sharedNoIslandType = state.geyser.sharedNoIslandType = noIsland;
    state.place.sharedNuggetType = () => aux.nuggetType; state.place.sharedBridgeLife = () => BRIDGE_CRACK_LIFE;
    state.place.chargeBlockedRead = state.command.chargeBlockedRead = () => gameplay.world.missionPost;
    borrowConstructionRead(state.command, 'blocked', () => aux.constructionBlocked);
    borrowConstructionRead(state.command, 'localPlayer', localPlayer);
    state.confirm.sharedFullDeck = () => gameplay.fullDeck().value;
    state.confirm.sharedRecorderEnabled = replay ? () => replay.playing : null;
    state.notice.sharedDaisType = () => aux.daisType; state.notice.sharedPriestType = () => aux.priestType;
    state.notice.sharedHistory = gameplay.camera().constructionHistory();
    state.geyser.sharedFort = () => storage.ownerMode.fort; state.geyser.sharedGeyserType = () => aux.geyserType;
    state.geyser.sharedEmptyGeyserType = () => aux.emptyGeyserType; state.geyser.sharedIsleType = () => aux.terrainType;
    state.geyser.sharedFirstQuantity = () => aux.firstLocalGeyserQuantity; state.geyser.sharedLastQuantity = () => aux.lastLocalGeyserQuantity;
    // 네 decoder가 같은 장기 메타데이터의 현재 Canon 진단을 호출 때마다 빌린다.
    for (const target of [state.request, state.confirm, state.place, state.clear]) {
        Object.defineProperty(target, 'decoderDiagnostics', { configurable: true, enumerable: true, get() { return metadata.geometry.decoderDiagnostics; } });
    }
    CONSTRUCTION_REPLAY_BINDINGS.set(state, replay);
}

// 같은 Native 저장소와 실제 게임 옵션·현재 TYPE을 Player 범위의 장기 읽기 뷰로 제공한다.
export function makeClientConstructionBounds(storage, gameplay) {
    if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices() || !(gameplay instanceof ClientGameplayGlobals)
        || storage.authority !== gameplay.authority() || storage.gameAux !== gameplay.gameAux()) throw new TypeError('장기 건설 Bounds의 같은 실제 Client owner 필요');
    const options = gameplay.battleOptionsOwner(), aux = storage.gameAux, metadata = storage.placementAssets;
    return makePlayerGeyserBoundsState(storage.ownerMode, {
        get mission() { return storage.links.mission; },
        get mapSize() { return options[6]; },
        get puzzlePieceType() { return aux.puzzlePieceType; },
        get playerDirections() { return storage.geyserPlayerDirections; },
        get decoderDiagnostics() { return metadata.geometry.decoderDiagnostics; },
    });
}

// CPP ClientConstructionGlobals의 장기 Client 장치 집합이다. 현재 선택한 함수는 재결합/반납 중에도 그 호출에서 유지한다.
export class ClientConstructionDevices {
    // 동일 Native 물리와 마지막으로 성공한 장치 집합이다.
    #storage; #devices = null;

    // 실제 Native 저장소가 먼저 결합되어야 한다.
    constructor(storage) {
        if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices()) throw new TypeError('장기 건설 장치의 실제 Native 저장소 필요');
        this.#storage = storage;
    }

    // 필수 함수가 모두 있을 때만 새 장치 집합을 공개한다. 각 함수는 선택 시점의 사본을 사용한다.
    bind(devices) {
        const names = ['configInt', 'wallSeconds', 'refresh', 'negativeQuantity', 'boundsAssertion', 'format', 'tell'];
        if (!devices || names.some(name => typeof devices[name] !== 'function')) throw new TypeError('장기 건설의 실제 Client 장치 계약 오류');
        this.#devices = Object.freeze({ ...devices });
    }

    // 반납 뒤에는 이미 선택된 호출만 계속되고 다음 선택은 실패한다.
    release() { this.#devices = null; }

    // 같은 물리와 현재 장치의 준비 여부만 확인한다.
    matches(storage) { return this.#storage === storage; }
    // 현재 장치가 연결되어 있으면 true를 돌려준다.
    ready() { return this.#devices !== null; }

    // 각 원문 선택 위치에서 현재 장치와 함수 사본을 보유하고 원래 결과/예외를 전달한다.
    #call(name, args) {
        const current = this.#devices;
        if (!current) throw new Error('장기 건설의 실제 현재 Client 장치 미연결');
        const call = current[name];
        if (typeof call !== 'function') throw new Error('장기 건설의 선택된 Client 장치 본문 누락');
        return call(...args);
    }

    // 본체는 고정된 전달기만 보유하고 실제 현재 장치는 호출 시 선택한다.
    effects() {
        return {
            configInt: (...args) => this.#call('configInt', args), wallSeconds: (...args) => this.#call('wallSeconds', args),
            refresh: (...args) => this.#call('refresh', args), negativeQuantity: (...args) => this.#call('negativeQuantity', args),
            boundsAssertion: (...args) => this.#call('boundsAssertion', args),
            allocationBytes: (...args) => this.#call('allocationBytes', args),
            themeMode: (...args) => this.#call('themeMode', args),
            refreshProduction: (...args) => this.#call('refreshProduction', args),
            presentation: { format: (...args) => this.#call('format', args), tell: (...args) => this.#call('tell', args) },
        };
    }
}

// 현재 Session 효과를 약하게 등록하고 선택된 호출만 실제 Runtime을 유지한다.
export class ClientConstructionRuntime {
    // 같은 Native 물리와 현재 약한 대여 기록이다.
    #storage; #record = null;

    // 실제 Native 저장소에 속하는 장기 owner에서만 사용한다.
    constructor(storage) {
        if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices()) throw new TypeError('장기 건설 Runtime의 실제 Native 저장소 필요');
        this.#storage = storage;
    }

    // 동일한 물리 owner인지 비교하며 새 저장소를 만들지 않는다.
    matches(storage) { return this.#storage === storage; }

    // 반납이 끝났거나 실제 객체가 사라진 대여는 현재 대상이 아니다.
    #current() {
        const record = this.#record;
        return record && (!record.released || record.active > 0) ? record.reference.deref() : null;
    }

    // 같은 현재 Runtime만 재결합한다. 다른 대여는 선택 중인 호출이 끝나기 전에도 거부한다.
    bind(runtime) {
        if (!runtime || typeof runtime !== 'object') throw new TypeError('장기 건설의 실제 현재 Runtime 필요');
        const current = this.#current();
        if (current && current !== runtime) throw new Error('장기 건설의 다른 Runtime 재결합 금지');
        if (current === runtime) return this.#record.handle;
        const record = { reference: new WeakRef(runtime), released: false, active: 0, handle: null };
        record.handle = { release: () => { record.released = true; if (!record.active && this.#record === record) this.#record = null; } };
        this.#record = record;
        return record.handle;
    }

    // 실제 호출 위치에서 현재 객체와 선택한 함수 사본을 보유하고 정상/예외 뒤 발급된 pin만 반납한다.
    forward(select) {
        if (typeof select !== 'function') throw new TypeError('장기 건설 Runtime의 실제 효과 선택기 필요');
        return (...args) => {
            const current = this.#current(), record = this.#record;
            if (!current) throw new Error('장기 건설의 선택된 현재 Runtime 효과 미연결');
            record.active += 1; let hold = null;
            try {
                const pin = current.pin; if (typeof pin === 'function') hold = pin();
                const call = select(current);
                if (typeof call !== 'function') throw new Error('장기 건설의 선택된 실제 효과 본문 누락');
                return call(...args);
            } finally {
                try { releaseRuntimePin(hold); } finally {
                    record.active -= 1;
                    if (record.released && !record.active && this.#record === record) this.#record = null;
                }
            }
        };
    }
}

// 실제 Client의 장기 배치 상태와 전체 판정기를 보관한다. World와 Player를 생성하거나 조회하지 않는다.
export class ClientConstructionPlacement {
    // 저장소와 게임 전역의 수명을 상태·판정기보다 길게 유지한다.
    #storage; #gameplay; #state; #anchor; #additional = new SquidPostPopList(); #regions; #pipeline = null;

    // 같은 Native Client의 실제 물리만 결합하고 원문의 최초 배치 전역을 한 번 설정한다.
    constructor(storage, gameplay) {
        if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices() || !(gameplay instanceof ClientGameplayGlobals)
            || storage.authority !== gameplay.authority() || storage.gameAux !== gameplay.gameAux()) throw new TypeError('장기 배치의 같은 실제 Client owner 필요');
        this.#storage = storage; this.#gameplay = gameplay;
        const state = createCanonPlacementPipelineState(), aux = storage.gameAux;
        const geometry = storage.placementAssets.geometry;
        // 배치 디코더는 메타데이터에서 교체된 현재 진단 장치를 조회한다.
        state.geometry = { ...geometry, get decoderDiagnostics() { return geometry.decoderDiagnostics; } };
        state.placement.sharedForcePlacement = () => aux.missionSettings()[1];
        borrowConstructionRead(state.collision, 'clientMode', () => storage.authority.server ? 1 : 0);
        borrowConstructionRead(state.collision, 'ignoredGenus', () => aux.constructionDisplaceGenus);
        state.permission.useAlliances = 1;
        const anchor = new PlayerPlacementAnchorState();
        anchor.graphReady = 1; anchor.fenceType = 90; anchor.windArcherType = 140;
        anchor.bindFullDeck(() => gameplay.fullDeck().value);
        anchor.graphAssertion = (expression, file, line) => storage.assertDisplay(expression, file, line);
        state.anchor.bindFullDeck(() => gameplay.fullDeck().value);
        this.#state = state; this.#anchor = anchor;
        this.#regions = Array.from({ length: 100 }, () => ({ restricted: 0, exists: 0 }));
    }

    // 커서와 요청이 공유할 같은 장기 상태를 반환한다.
    state() { return this.#state; }
    // 전체 판정의 현재 그래프·기준점 입력을 독립 장기 상태로 반환한다.
    anchor() { return this.#anchor; }
    // 기존 작업장과 구분되는 같은 추가 기준점 목록을 반환한다.
    additional() { return this.#additional; }
    // 섬 기록에서 채울 같은 지역 뷰를 반환한다.
    regions() { return this.#regions; }
    // 실제 Pool·해시·자산·장부와 현재 finder를 빌려 전체 판정기를 한 번 만든다.
    pipeline() {
        if (!this.#pipeline) {
            const s = this.#storage, metadata = s.placementAssets;
            this.#pipeline = new RawCanonPlacementPipeline(s.pool, s.hash, { types: s.types, frames: metadata.frames, shapes: s.shapes,
                hotspots: metadata.hotspots, spots: s.spots, islands: s.hash.view(0), regions: this.#regions },
            s.postPopState, this.#additional, this.#gameplay.finder, this.#state);
        }
        return this.#pipeline;
    }

    // 호출 시점의 Player·동맹·섬과 건설 TYPE을 같은 장기 판정기에 공급한다.
    mayPlace(query, players, constructionState) {
        if (!(players instanceof ClientPlayerRecords) || !(constructionState instanceof RawCampaignConstructionState)) throw new TypeError('장기 배치의 실제 Player/건설 상태 필요');
        const s = this.#storage, gameplay = this.#gameplay, state = this.#state, anchor = this.#anchor;
        state.placement.localPlayer = gameplay.player.battleOwner | 0;
        state.permission.editor = gameplay.world.editor; state.permission.graphReady = anchor.graphReady; state.permission.alliances = players.alliances();
        Object.assign(state.anchor, anchor);
        const confirm = constructionState.confirm;
        state.geometry.patternTypes = confirm.patternTypesRead ? confirm.patternTypesRead() : confirm.patternTypes;
        const bytes = s.islands, raw = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        state.relations.islandCount = raw.getUint32(0, true);
        // 100개 섬의 제한과 존재 필드를 매 호출 실제 기록에서 읽는다.
        for (let index = 0; index < this.#regions.length; index += 1) {
            this.#regions[index].restricted = raw.getUint32(4 + index * 32, true);
            this.#regions[index].exists = raw.getUint32(8 + index * 32, true);
        }
        return this.pipeline().mayPlace(query);
    }
}

// 같은 Native 물리와 backing에 건설 본체 하나를 고정한다. Bounds는 같은 물리에서 구성하고 상태·장치의 제품 수명 결선은 호출자가 제공한다.
export class ClientConstructionBodyOwner {
    // 실제 장기 owner와 같은 물리의 상태·범위·현재 장치다.
    #storage; #gameplay; #backing; #state; #bounds; #devices; #runtime; #placement; #gameplayEffects; #body = null;
    // 난수·단일 배치·섬 후처리·보상이 빌리는 Client 수명의 실제 전역이다.
    #random = null; #randomPlacement = new FortRandomPlacementState(); #finishOwner = createFortFinishOwnerState();
    #gem = new GemRewardState(); #excludedTypes = new SquidPostPopList(); #gemReward = null;
    // 같은 Client의 화면 갱신·지역 도장·투표와 실제 섬 실행기다.
    #kencloud = null; #regionPaint = new RegionPaintState(); #regionVotes = new RegionOwnershipState(); #islands = null;
    // 지역 번호 전용 getter는 배치 순회와 분리된 독립 sentinel 상태를 보관한다.
    #regionGetterState = createCanonPlacementTerrainState(); #regionTerrain = null; #regionOwnership = null; #vortexOwner = null; #vortexPre = null;
    // 신전 상승의 현재 표면 역할, 중첩 후보 버퍼와 실제 장기 본체다.
    #vortexAscendState = null; #vortexCandidateBuffers = []; #vortexAscend = null;

    // 다른 Client의 물리나 가짜 상태·범위는 받아들이지 않는다. World·Player를 조회하지 않는다.
    constructor(storage, gameplay, state, devices, gameplayEffects = {}, replay = null) {
        if (!(storage instanceof RawSurfaceStorage) || !storage.usesNativeTransmissionDevices() || !(gameplay instanceof ClientGameplayGlobals)
            || storage.authority !== gameplay.authority() || storage.gameAux !== gameplay.gameAux() || !(state instanceof RawCampaignConstructionState)
            || !(devices instanceof ClientConstructionDevices) || !devices.matches(storage)
            || !gameplayEffects || typeof gameplayEffects !== 'object' || (replay !== null && !(replay instanceof ClientBuildReplayGlobals))) {
            throw new TypeError('장기 건설 본체의 같은 실제 Client 물리/상태/장치 필요');
        }
        bindClientConstructionGlobals(storage, gameplay, state, replay);
        this.#storage = storage; this.#gameplay = gameplay; this.#backing = new ClientConstructionBacking(gameplay); this.#state = state; this.#bounds = makeClientConstructionBounds(storage, gameplay);
        this.#devices = devices; this.#runtime = new ClientConstructionRuntime(storage); this.#placement = new ClientConstructionPlacement(storage, gameplay);
        this.#randomPlacement.sharedIslandType = () => storage.gameAux.terrainType;
        this.#randomPlacement.sharedEdgeFarmType = () => storage.gameAux.edgeFarmType;
        const forward = select => this.#runtime.forward(select);
        // 큰 실제 효과는 각 호출에서 현재 Runtime을 고른다. 배치 판정은 같은 장기 owner가 수행한다.
        const notice = {};
        // 각 통지 효과를 해당 현재 Session 종단에만 연결한다.
        for (const name of ['moveBuilder', 'findPriest', 'containedType', 'removeContained', 'immobile', 'approach', 'tryMove', 'start']) {
            notice[name] = forward(current => current.gameplay?.notice?.[name]);
        }
        this.#gameplayEffects = {
            setOwner: forward(current => current.gameplay?.setOwner),
            request: { mayPlace: gameplayEffects.request?.mayPlace ?? (query => this.#placement.mayPlace(query, this.#backing.owners().players, this.#state)),
                displace: forward(current => current.gameplay?.request?.displace), cancel: forward(current => current.gameplay?.request?.cancel) },
            confirm: { findBuilder: forward(current => current.gameplay?.confirm?.findBuilder),
                recorderActive: () => currentBuildReplayIsLabel(replay), record: sid => { notifyCurrentBuildReplay(replay, sid); } },
            notice,
        };
    }

    // World·Player 기록을 조회하지 않고 같은 장기 SP·Player·옵션 owner만 결합한다.
    bindBacking(sp, players, options) {
        this.#backing.bind(sp, players, options);
    }

    // 같은 backing만 결합하고 최초 구성 성공 후에만 본체를 공개한다. 실패한 구성은 재시도할 수 있다.
    body(sp, players, options) {
        if (!this.#devices.ready()) throw new Error('장기 건설 본체의 실제 Client 장치 미연결');
        this.bindBacking(sp, players, options);
        if (this.#body) return this.#body;
        const storage = this.#storage, metadata = storage.placementAssets;
        const runtime = { ...bindConstructionRuntime(storage), players: () => players.records() };
        const effects = this.#devices.effects(), forward = select => this.#runtime.forward(select);
        // 안내 송신은 현재 Session, 섬 존재는 같은 장기 물리를 호출 때 선택한다.
        for (const name of ['sendMoney', 'sendReject', 'tellOthers', 'tellPlayer']) effects.presentation[name] = forward(current => current.effects?.presentation?.[name]);
        effects.islandExists = island => rawIslandExists(storage.islands, island) !== 0;
        const body = new RawCampaignConstructionBindings(runtime, storage.reward, sp.store(), storage.rewardState, metadata.frames, storage.chunks,
            null, null, this.#state, this.#bounds, storage.recentGeysers, storage.sidLists.geysers, effects, this.#gameplayEffects);
        this.#body = body;
        return body;
    }

    // Session의 물리·게임·옵션이 모두 같은 실제 장기 owner인지 확인한다.
    matchesClient(storage, gameplay, options) { return this.#storage === storage && this.#gameplay === gameplay && gameplay.battleOptionsOwner() === options; }
    // Session의 물리·게임·기록기가 최초 결합한 같은 장기 owner인지 확인한다.
    matchesClientSources(storage, gameplay, replay) { return this.#storage === storage && this.#gameplay === gameplay && CONSTRUCTION_REPLAY_BINDINGS.get(this.#state) === replay; }
    // Session이 같은 SP·Player·난수·redraw owner까지 빌리는지 확인한다.
    matchesBoundClient(storage, gameplay, sp, players, options, random, kencloud) {
        if (!this.matchesClient(storage, gameplay, options) || this.#random !== random || this.#kencloud !== kencloud) return false;
        const owners = this.#backing.owners(); return owners.sp === sp && owners.players === players;
    }
    // 최초 장치 설치 시 같은 장기 물리인지 확인한다.
    matchesStorage(storage) { return this.#storage === storage; }

    // 같은 Client의 장기 건설 상태를 세션에도 공유한다.
    constructionState() { return this.#state; }

    // 같은 Client의 장기 배치 상태를 반환한다.
    placement() { return this.#placement; }

    // 같은 실제 Client 난수 소유자만 결합하며 결합 과정에서는 난수를 소비하지 않는다.
    bindRandom(random) {
        if (!(random instanceof ClientRandomGlobals) || (this.#random && this.#random !== random)) throw new TypeError('장기 배치의 같은 실제 Client 난수 owner 필요');
        this.#random = random;
    }
    // 현재 결합된 실제 난수 소유자만 반환한다.
    random() { if (!this.#random) throw new Error('장기 배치의 실제 Client 난수 owner 미결합'); return this.#random; }
    // 단일 배치가 공유하는 현재 지형 TYPE·소유자 전역을 반환한다.
    randomPlacementState() { return this.#randomPlacement; }
    // 섬 후처리가 공유하는 현재 전역을 반환한다.
    finishOwnerState() { return this.#finishOwner; }
    // 보상이 공유하는 현재 오벨리스크 TYPE 전역을 반환한다.
    gemState() { return this.#gem; }
    // 건설과 보상이 공유할 현재 TYPE 제외 목록을 반환한다.
    excludedTypes() { return this.#excludedTypes; }

    // 같은 실제 화면 갱신 owner를 지역 도장과 투표에 연결한다. 재결합 때 상태를 지우지 않는다.
    bindRegionContext(kencloud) {
        if (!(kencloud instanceof ClientKencloudGlobals) || (this.#kencloud && this.#kencloud !== kencloud)) throw new TypeError('장기 영역의 같은 실제 redraw owner 필요');
        this.#kencloud = kencloud;
        this.#regionPaint.sharedWorldRedraw = this.#regionVotes.sharedWorldRedraw = kencloud.worldRedraw();
        this.#regionVotes.sharedMapRevision = this.#gameplay.mapRevision();
    }
    // 실제 화면 갱신 전역이 결합된 같은 도장 상태를 반환한다.
    regionPaintState() { if (!this.#kencloud) throw new Error('장기 영역 redraw 미결합'); return this.#regionPaint; }
    // 같은 영향 목록·화면 및 미니맵 갱신 전역을 반환한다.
    regionVoteState() { if (!this.#kencloud) throw new Error('장기 영역 redraw 미결합'); return this.#regionVotes; }
    // 실제 섬 배열과 현재 Player·거주 구역·화면 갱신 owner를 같은 실행기에 연결한다.
    islands() {
        if (!this.#kencloud) throw new Error('장기 섬의 실제 redraw owner 미결합');
        const players = this.#backing.owners().players, s = this.#storage;
        if (!this.#islands) {
            const hooks = { setResidenceOwner: (sid, owner) => s.setAssetOwner(sid, owner),
                assertionAt: (expression, line) => s.assertDisplay(expression, '\\Ns\\O\\Islandlist.cpp', line) };
            const body = new RawIslandRuntime(s.pool, s.hash, s.islands, this.#finishOwner, s.sidLists.residences,
                this.#kencloud.worldRedraw(), this.#gameplay.mapRevision(), hooks);
            body.bindCurrentPlayers(() => players.records()); this.#islands = body;
        }
        return this.#islands;
    }

    // 현재 표면과 원본 좌표 편향으로 섬 지역 번호를 구한다. 배치 후보 순회는 실행하지 않는다.
    islandNumber(x, y) {
        const s = this.#storage;
        if (!this.#regionTerrain) {
            const forbidden = () => { throw new Error('장기 영역 getter의 배치 순회 경계'); };
            this.#regionTerrain = new RawCanonPlacementTerrain(s.pool, s.types, s.placementAssets.frames, s.hash.view(0), this.#regionGetterState,
                { candidatePermission: forbidden, shapePermission: forbidden, finishRelations: forbidden });
        }
        return makeTerrainRegionOwnershipHooks(s.pool, this.#regionTerrain, {}).regionAt(x, y) | 0;
    }

    // 현재 지형 TYPE·게임 난수·같은 영역 상태로 실제 소유자 및 프레임 도장을 수행한다.
    paintRegion(request) {
        const s = this.#storage, random = this.random(), state = this.regionPaintState(), votes = this.regionVoteState(), aux = s.gameAux;
        const hooks = { setOwner: (sid, owner) => s.setAssetOwner(sid, owner),
            boundaryAt: (x, y, type) => s.connections.findTypeAt(x, y, type), regionAt: (x, y) => this.islandNumber(x, y) >>> 0 };
        new RawRegionPaint(s.pool, s.frames, s.hash.view(0), aux.terrainType, aux.edgeFarmType, random.game, state, votes, hooks).paint(request);
    }

    // 현재 전초기지·신전 목록과 지역 조회/도장을 쓰는 투표 본체를 한 번 구성한다.
    regionOwnership() {
        const s = this.#storage, state = this.regionVoteState();
        if (!this.#regionOwnership) {
            const hooks = { regionAt: (x, y) => this.islandNumber(x, y) >>> 0, paint: request => this.paintRegion(request),
                themeMode: () => this.#devices.effects().themeMode(), typeTheme: type => s.types[type].theme >>> 0 };
            this.#regionOwnership = new RawRegionOwnership(s.pool, s.sidLists.outposts, s.sidLists.temples, [], state, hooks);
        }
        return this.#regionOwnership;
    }

    // Native Session 소유권 분배기가 같은 장기 영역 투표를 빌린다.
    regions() { return this.regionOwnership(); }

    // 현재 Player와 같은 실제 섬·영역·생산 장치를 사용하는 신전 소유자 본체를 한 번 구성한다.
    vortexOwner() {
        const players = this.#backing.owners().players, s = this.#storage;
        if (!this.#vortexOwner) {
            const hooks = { islandNumber: (x, y) => this.islandNumber(x, y), islandExists: island => this.islands().exists(island) !== 0,
                setIslandOwner: (island, owner) => this.islands().setOwner(island, owner), regionOwnership: (x, y) => this.regionOwnership().updateNative(x, y),
                refreshProduction: () => this.#devices.effects().refreshProduction(),
                missingIsland: (sid, island, owner) => reportVortexOwnerMissingIsland(s.pool, sid, island, owner, this.islands().count,
                    { detail: text => s.recordAssertionDetail(text), assertion: (expression, file, line) => s.assertDisplay(expression, file, line) }) };
            this.#vortexOwner = new RawVortexOwner(s.pool, s.owner, () => players.records(), s.sidLists.outposts, this.#gameplay.mapRevision(), hooks);
        }
        return this.#vortexOwner;
    }

    // 같은 장기 목록·섬·영역·Damageable과 현재 Player를 쓰는 신전 삭제 전처리다.
    vortexPreDestroy() {
        const players = this.#backing.owners().players, s = this.#storage;
        if (!this.#vortexPre) {
            const refresh = () => this.#devices.effects().refreshProduction();
            const hooks = { islandNumber: (x, y) => this.islandNumber(x, y), islandExists: island => this.islands().exists(island) !== 0,
                islandTemple: island => this.islands().temple(island),
                clearIslandTemple: island => { if (!this.islands().exists(island)) s.assertDisplay('islandList.exists( islandId )', '\\Ns\\O\\Vortex.cpp', 0x16f); this.islands().setTemple(island, 0); refresh(); },
                islandOwner: (island, owner) => this.islands().setOwner(island, owner), regionOwnership: (x, y) => this.regionOwnership().updateNative(x, y),
                damageablePre: (sid, flags) => s.damageablePre.preDestroy(sid, flags), refreshProduction: refresh,
                assertion: line => s.assertDisplay(line === 0x2ab ? 'islandList.exists( islandId )' : 'islandList.getVortexSid( islandId ) == getSid()', '\\Ns\\O\\Vortex.cpp', line) };
            this.#vortexPre = new RawVortexPreDestroy(s.pool, () => players.records(), s.sidLists.temples, s.sidLists.residences, s.sidLists.outposts, () => s.loadingDepth, hooks);
        }
        return this.#vortexPre;
    }

    // 현재 noIsland TYPE을 장기 물리에서 읽는 상승 상태를 반환한다.
    vortexAscendState() {
        if (!this.#vortexAscendState) {
            const links = this.#storage.links;
            this.#vortexAscendState = { sharedNoIslandType: { get value() { return links.noIslandType; } } };
        }
        return this.#vortexAscendState;
    }

    // 같은 실제 섬·난수·후보 버퍼와 가상 삭제를 쓰는 신전 상승 본체를 구성한다.
    vortexAscend() {
        const random = this.random(), s = this.#storage;
        if (!this.#vortexAscend) {
            const hooks = { islandNumber: (x, y) => this.islandNumber(x, y),
                reserveCandidateBuffer: () => { let memory = null; try { memory = new Uint8Array(0x50); } catch (error) { if (!(error instanceof RangeError)) throw error; } this.#vortexCandidateBuffers.push(memory); return memory !== null; },
                releaseCandidateBuffer: () => { if (!this.#vortexCandidateBuffers.length) throw new Error('장기 신전 상승 후보 버퍼의 반납 순서 불일치'); this.#vortexCandidateBuffers.pop(); },
                destroy: (sid, flags) => { s.destroyAsset(sid, flags); } };
            this.#vortexAscend = new RawVortexAscend(s.pool, s.hash, s.spots, s.types, this.islands(), random.game, this.vortexAscendState(), hooks);
        }
        return this.#vortexAscend;
    }

    // 실제 난수·TYPE 제외 목록·현재 장치와 같은 물리의 보상 본체를 한 번 구성한다.
    gemReward() {
        const random = this.random(), s = this.#storage;
        if (!this.#gemReward) {
            const devices = this.#devices.effects();
            const display = (expression, file, line) => s.assertDisplay(expression, file, line);
            const hooks = {
                fill: devices.allocationBytes,
                assertion: line => display(line === 0xf6 ? '0' : line === 0x104 ? 'type' : 'buriedSquid.getType() == buriedType && !buriedSquid.isFree()', '\\Ns\\O\\Gem.cpp', line),
                deckAssertion: kind => {
                    if (!Number.isInteger(kind) || kind < 0 || kind >= GEM_DECK_ASSERTIONS.length) throw new RangeError('Deck 목록 추가 진단 종류 범위');
                    const [expression, line] = GEM_DECK_ASSERTIONS[kind]; display(expression, '\\Ns\\O\\Deck.cpp', line);
                },
                deck: { wallSeconds: devices.wallSeconds, assertion: line => display('isOpen()', '\\Ns\\O\\Deck.cpp', line),
                    mismatch: (stored, current) => { console.info(`[29] Deck chance mismatch. ${stored | 0}!=${current | 0}`); } },
                create: (type, flags) => s.createAsset(type, flags), pop: (sid, x, y, flags) => { s.popAsset(sid, x, y, flags); },
                destroy: (sid, flags) => { s.destroyAsset(sid, flags); },
            };
            this.#gemReward = new RawGemReward(s.pool, s.types, random.game, this.#excludedTypes, this.#gem, hooks);
        }
        return this.#gemReward;
    }

    // 실제 장기 저장소·게임 난수·배치 판정으로 단일 난수 배치를 수행한다.
    placeRandomSingle(random, request) {
        const s = this.#storage, globalRandom = this.random();
        const hooks = {
            mayPlace: query => this.#placement.mayPlace(query, this.#backing.owners().players, this.#state),
            chunkRegion: (x, y) => (s.chunks.at(x, y).island << 24) >> 24,
            regionOwner: region => rawIslandOwner(s.islands, region, () => s.assertDisplay('exists( islandId )', '\\Ns\\O\\Islandlist.cpp', 0x2fb)),
            create: (type, flags) => s.factory.create(type, flags), construct: (sid, type) => s.factory.construct(type, sid),
            hasHitPoints: sid => s.reward.hasHitPoints(sid), typeHitPoints: type => s.reward.typeHitPoints(type),
            setOwner: (sid, owner) => s.setAssetOwner(sid, owner), unpop: (sid, flags) => s.unpopAsset(sid, flags),
            repop: (sid, flags) => s.repopAsset(sid, flags), pop: (sid, x, y, flags) => { s.popAsset(sid, x, y, flags); },
        };
        const single = new RawFortRandomPlacement(s.pool, s.hash, s.spots, s.types, s.frames, globalRandom.game, this.#randomPlacement, hooks);
        return single.place(random, request);
    }

    // 전투 너겟 보충은 현재 권한·시각·지역 seed와 같은 장기 단일 배치를 사용한다.
    placeBattleNuggets(rectangle, quantity) {
        const s = this.#storage, wallSeconds = this.#devices.effects().wallSeconds;
        const finish = new RawFortFinishOwner(s.pool, s.types, s.sidLists.residences, this.#finishOwner, {
            regionBounds: region => rawIslandBounds(s.islands, region, () => s.assertDisplay('exists( islandId )', '\\Ns\\O\\Islandlist.cpp', 0x2ba)),
            wallSeconds, invalidType: () => { console.info('[29] AddRandom: Invalid Type'); },
            place: (random, request) => this.placeRandomSingle(random, request),
        });
        placeBattleNuggets(rectangle, quantity, { single: () => this.#gameplay.world.missionPost, boss: () => s.authority.boss, buriedType: () => this.#gem.buriedType }, {
            singleAssertion: () => s.assertDisplay('!inSingle', '\\Ns\\O\\Addrandom.cpp', 0xb4), wallSeconds,
            regionZero: () => this.currentBody().playerBounds.regionRecord(0),
            place: (random, area, region, count, type, force) => finish.placeRandom(random, area, region, count, type, force),
        });
    }

    // 현재 권한·모드 관문 뒤 같은 장기 Bounds와 무작위 배치로 너겟 하나를 보충한다.
    replenishNuggets() {
        const s = this.#storage, gameplay = this.#gameplay;
        const state = { get boss() { return s.authority.boss; }, get single() { return gameplay.world.missionPost; },
            get fort() { return s.ownerMode.fort; }, get editor() { return gameplay.world.editor; }, get archipelagoSpan() { return s.gameAux.worldGeyserMargin; } };
        const bounds = () => { const owners = this.#backing.owners(); return this.body(owners.sp, owners.players, owners.options).playerBounds; };
        const hooks = { assertion: line => s.assertDisplay('boss', '\\Ns\\O\\Nugget.cpp', line),
            place: (rectangle, quantity) => this.placeBattleNuggets(rectangle, quantity) };
        new RawNuggetReplenish(bounds, state, hooks).run();
    }

    // 실제 현재 Session Runtime을 약하게 대여한다. 반납 핸들은 같은 대여만 닫는다.
    bindRuntime(runtime) { return this.#runtime.bind(runtime); }

    // 명시 구성 전에는 임시 본체를 성공 대용으로 만들지 않는다.
    currentBody() {
        if (!this.#body) throw new Error('Client의 장기 건설 본체 미구성');
        return this.#body;
    }
}

// 실제 장기 owner를 약하게 빌려 신전 정기 처리와 영역 생명주기의 선택 위치에 연결한다.
// 사용: bindClientConstructionRegionDevices(storage, owner). 설치 시 World·Player·난수는 읽지 않는다.
export function bindClientConstructionRegionDevices(storage, owner) {
    if (!(owner instanceof ClientConstructionBodyOwner) || !(storage instanceof RawSurfaceStorage) || !owner.matchesStorage(storage)) throw new TypeError('장기 신전/영역의 같은 실제 Construction owner 필요');
    if (storage.borrowed) throw new Error('장기 신전/영역 장치는 World 대여 전에 설치해야 합니다.');
    const reference = new WeakRef(owner);
    // 호출 중에는 선택된 같은 owner를 강하게 보유하며 반납 뒤에는 명시 거부한다.
    const acquire = () => { const current = reference.deref(); if (!current) throw new Error('장기 신전/영역의 실제 Construction owner 반납'); return current; };
    storage.bindVortexDevices({
        ascend: (sid, count) => { const hold = acquire(); return hold.vortexAscend().tick(sid, count); },
        foreignIslands: player => { const hold = acquire(); return hold.vortexAscend().countForeignOwnedIslands(player); },
        islandNumber: (x, y) => { const hold = acquire(); return hold.islandNumber(x, y) >>> 0; },
    });
    storage.bindRegionLifecycle(
        (sid, player) => { const hold = acquire(); hold.vortexOwner().set(sid, player); },
        (sid, flags) => { const hold = acquire(); hold.vortexPreDestroy().preDestroy(sid, flags); },
        (x, y) => { const hold = acquire(); hold.regionOwnership().updateNative(x, y); },
    );
}
