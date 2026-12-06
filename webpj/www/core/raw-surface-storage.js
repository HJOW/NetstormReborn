// Client 의 실제 배열을 Session 보다 오래 보관하고 같은 물리를 두 월드에 중복 설치하지 않는 장기 저장소이다(cpppj `client/RawSurfaceStorage.cpp` + `RawSurfaceWorld.h` 의 RawSurfaceStorage 선언, 10.78 전용).
// 사용: const storage = new RawSurfaceStorage(types, frames, shapes, { source, authority, gameAux }); const lease = storage.acquire(); … lease.release();
//   - 물리: SID 풀(32,768)·공간 해시·spot 65,536BYTE·Graph 기록/스택·집계 3표·섬 3,204BYTE·청크 지도·State SID 목록·사제 owner 9 DWORD·TYPE/프레임/셰이프/코드 배열은 대여마다 교체되지 않는 같은 객체이다.
//   - acquire(): 중복 대여를 먼저 거부한 뒤 일반 설치의 fresh 입력만 호환한다(GameAux 일반 월드 재설정·BoardTarget 실패점·권한 true/true·풀/해시/spot 재초기화(두 번째 세대부터)·사제 owner 0·Graph 전체 0 후 작은 reset·State SID 목록·집계 3표·섬/청크의 fresh 입력).
//     acquirePrepared(): 앞선 명시 정리가 끝난 물리를 초기화 없이 대여하고 같은 관문에서 중복을 거부한다. 반환 `Use.release()` 는 대여만 풀고(C++ ~Use) 물리는 그대로 둔다.
//   - 장기 장치(Client 수명): 표시 진단·상세 owner, 할당 소진 진단, Graph 시계/추적, checking 뷰는 첫 World 전에 한 번 연결하며 World 마다 교체하지 않는다. 주변 바람은 Client 난수를 직접 소비한다.
// C++ 의 `shared_ptr`/주소 동일성은 웹에서 객체 동일성이며, 대여가 "새 값 대입"인 곳은 같은 객체를 제자리에서 초기화해 참조를 유지한다. 웹에는 소멸자가 없으므로 `Use.release()` 와 `dispose()` 가 명시 반납이다.
// E593의 Factory/표시/Unpop·건물·기본 종속 분리와 공통 후처리 상태, E1813의 실제 Graph/이웃 실행기·공통 삭제 상태를 Storage가 보유한다. Pop/후처리 등 나머지 실행기의 소유권 전환은 남았다.
// E568의 실제 Path 검색기가 장기 거리표/큐도 빌린다. SID 소진의 진단/현재 World 다리 회수는 같은 장기 Pool에 연결한다. 실제 자산의 MakeRawSurfaceStorage는 Client 자산 단위다.
// CD(10.72)의 시작 값/분기는 옮기지 않았다. 이 모듈은 DOM 을 쓰지 않는다. (2026-11-11 WB04-E298: 4-B RawSurfaceStorage 이식)
import { releaseRuntimePin } from './runtime-pin.js';
import { ChunkMap } from '../assets/territory.js';
import { GameAssets } from '../assets/game-assets.js';
import { FrameCodeTable } from '../assets/terrain-tiles.js';
import { BoardTargetState } from './raw-board-target.js';
import { BridgeConnectState } from './raw-bridge-connect.js';
import { createAmbientWindState, stepAmbientWind } from './raw-ambient-wind.js';
import { GameAuxState } from './game-aux-state.js';
import { RawPathSearchStorage } from './raw-path-search.js';
import { RawAuthorityState } from './raw-authority-state.js';
import { RawGraph, RawGraphStorage, resetRawGraphTable } from './raw-graph.js';
import { GRAPH_RECOVERY } from './graph.js';
import { RawSquidNeighbors } from './raw-squid-neighbors.js';
import { SquidDeletionState, SquidDestroyLifecycle, SQUID_DELETION_EFFECT } from './squid-destroy-lifecycle.js';
import { nativeAssetDeletionEntry } from './raw-asset-deletion-vtables.js';
import { FortSerializationGlobals } from './fort-serialization-globals.js';
import { createRawIslandStorage, resetRawIslandRecords } from './raw-island-runtime.js';
import { RawProcessHostStorage } from './raw-process-host-storage.js';
import { RawStateSidLists } from './raw-state-sid-lists.js';
import { SidPool } from './sid-pool.js';
import { RawTotalMadeStorage, SquidPostPopState, SquidPostPopList } from './squid-postpop-state.js';
import { SquidHash } from './squid-hash.js';
import { SquidOwnerMode } from './squid-owner.js';
import { SquidDisplay, buildSquidFrameAssertionDetail } from './squid-display.js';
import { SquidFactory } from './squid-factory.js';
import { SquidUnpop } from './squid-unpop.js';
import { RawSquidDestroy, SQUID_DESTROY_EFFECT } from './squid-destroy.js';
import { RawSquidDestroyDispatch } from './raw-squid-destroy-dispatch.js';
import { SquidReward, SquidRewardState } from './squid-reward.js';
import { NativeFortSaveVirtual } from './raw-fort-save-virtual.js';
import { ContentLifetimeState } from './content-form-lifetime.js';
import { ScrambledSpStore } from './sp-store.js';
import { RawBuildingSpace } from './squid-space.js';
import { RawSquidContainedUnpop, commonContainedParent, commonContainedPrevious, commonContainedSetPrevious } from './squid-contained-unpop.js';
import { RawContentParentNotice } from './content-parent-notice.js';
import { RawSquidTransmission } from './raw-squid-transmission.js';
import { finishSquidPoolReset } from './raw-squid-pool-reset.js';
import { DaisProcess } from './raw-dais-process-data.js';
import { ConstructionProcess } from './raw-construction-process.js';
import { writeConstructionProcessData } from './raw-construction-data.js';
import { GunProcess } from './raw-gun-process.js';
import { FlyerProcess } from './raw-flyer-process.js';
import { SunAviaryProcess } from './raw-sun-aviary-process.js';
import { WindAviaryProcess } from './raw-wind-aviary-process.js';
import { RainAviaryProcess } from './raw-rain-aviary-process.js';
import { BombEffectTimerProcess } from './raw-bomb-effect-timer.js';
import { RawPathProcess } from './raw-path-process.js';
import { RawPathData } from './raw-path-data.js';
import { GunAnimationProcess, gunAnimationUsesFirePacket, writeGunAnimationProcessData } from './raw-gun-animation.js';
import { CannonFireProcess } from './raw-cannon-fire.js';
import { ArcherAnimationProcess } from './raw-archer-animation.js';
import { CrossbowAnimationProcess } from './raw-crossbow-animation.js';
import { IceCannonFireProcess } from './raw-ice-cannon-fire.js';

// 기존 실제 월드의 SID 풀 크기(다음 대여에서 재확보하지 않음)와 원본 256×256 spot 배열의 바이트 수, 사제 owner 상태 DWORD 수(플레이어 8 + 1)이다. (2026-11-11 WB04-E298)
const POOL_CAPACITY = 32768;
const SPOT_CELLS = 65536;
const PRIEST_OWNER_COUNT = 9;

// 증빙 객체를 이 모듈 밖에서 만들지 못하게 하는 비공개 표식이다(C++ 의 private Use 생성자). (2026-11-11 WB04-E298)
const TOKEN = Symbol('RawSurfaceStorage lease');

// 대여 중에는 두 번째 월드가 같은 풀을 초기화하지 못하게 한다. 반납(release)은 월드의 모든 모듈을 반납한 뒤 대여만 해제하며 Kernel 을 정리하지 않는다(멱등). (2026-11-11 WB04-E298)
export class SurfaceUse {
    // 반납하면 null 이 되는 대여 소유 저장소이다.
    #storage;

    constructor(token, storage) {
        if (token !== TOKEN) throw new TypeError('대여는 RawSurfaceStorage.acquire 만 발급합니다.');
        this.#storage = storage;
    }

    // 월드의 모든 모듈을 반납한 뒤 대여만 해제한다(C++ ~Use). 다른 대여가 이미 있으면 영향을 주지 않는다. (2026-11-11 WB04-E298)
    release() {
        if (this.#storage && this.#storage._lease() === this) this.#storage._setLease(null);
        this.#storage = null;
    }
}

// 같은 물리를 Session 보다 오래 보관하는 장기 저장소이다. (2026-11-11 WB04-E298)
export class RawSurfaceStorage {
    // 권한(서버/보스)과 게임 보조(TYPE 전역) 장기 owner 이다(주면 그 객체, 없으면 새로 만듦).
    #authority;
    #gameAux;
    // 대여/World 반납 뒤에도 같은 현재 Client 진단 DWORD 를 읽는 checking 뷰(기본 0), 표시 진단 상세 owner(`{ value: string|null }`)와 현재 표시 진단 장치이다.
    #checking = () => 0;
    #displayDetail = null;
    #displayAssertion = null;
    // 실제 앱만 원본 PATCH 삭제의 진단 정상 복귀 경로를 켠다. 독립 typed 장면은 기본 꺼짐이다.
    #patchDestroyDiagnostics = false;
    // Client 수명 동안 현재 게임 시각을 읽는 장치, 현재 로그 장치, CD 소진 전용 객체 덤프/Tell 장치(웹 풀에는 연결이 없어 보관만 한다)이다.
    #graphClock = null;
    #graphTrace = null;
    #allocationDump = null;
    #allocationTell = null;
    // 장기 process owner(첫 사용에 지연 생성), 최초 자산 정체성, 단일 대여와 호스트 관측 세대 번호이다.
    #processes = null;
    // 첫 Host/공통 삭제기 전에 보관한 실제 장기 선택/해제 함수와 지연 공통 삭제기다.
    #processDevices = null;
    #baseDestroy = null;
    // 실제 최초 Client 후처리/삭제 장치와 같은 장기 공통 부모다. 전용 PostPop getter 소비는 별도 이식 단위다.
    #postPopDevices = null;
    #postPop = null;
    #deletionDevices = null;
    #commonDeletion = null;
    // 실제 현재 boss/editor를 빌리는 장기 가상 삭제기와 기본 다리 모드다. Source의 debugKeep 기본false는 대여로 바꾸지 않는다.
    #virtualDestroy = null;
    #nativeDestroyMode = { server: true, authority: true, editor: false, debugRedraw: false, debugKeep: false };
    // 현재 파생 owner는 약하게 빌리며 선택 호출이 임시 보유한 동안의 만료를 지연한다.
    #deletionRuntime = null;
    // 실제 최초 비용 span의 지연 읽기 view다. 독립 JS 자산의 검증을 실제 비용 소비보다 앞당기지 않는다.
    #loadedDestroyCosts = null;
    // 같은 실제 Graph 물리·현재 TYPE/프레임을 빌리는 장기 실행기 두 개다. World 대여가 객체를 바꾸지 않는다.
    #graphRuntime = null;
    #neighbors = null;
    // 실제 Client SP/editor/표시/지갑 장치와 같은 장기 보상 상태/실행기, 현재 물리의 순수 가상 조회기다.
    #rewardDevices = null;
    #rewardState = new SquidRewardState();
    #reward = null;
    #fortSaveVirtual = null;
    // Depend/Gump World·Gump UI·Content 통지는 외곽 owner의 수명만 약하게 빌린다. 명시 반납은 이전 대여가 새 대여를 지우지 않는다.
    #formRuntimes = new Map();
    // 실제 Client의 최초 내용물 전역/효과 장치와 같은 장기 수명 상태다. 등록 자체는 전역값/효과를 선택하지 않는다.
    #contentDevices = null;
    #contentState = new ContentLifetimeState({ notice: 0x020000b4 }); // Client005429c4의 최초 수입 명령이며 World 대여로 덮어쓰지 않는다.
    // 같은 Template/Core의 직렬화 전역 owner이며 독립 입력만 loadingDepth 초기1을 사용한다.
    #serializationGlobals = null;
    #localLoadingDepth = 1;
    #source;
    #lease = null;
    #generation = 0;
    // 같은 물리에서 지연 생성하는 장기 공장·표시·공간/종속 해제와 건물 실행기다.
    #factory = null;
    #display = null;
    #unpop = null;
    #containedUnpop = null;
    #building = null;
    // 현재 World/Session은 약하게 빌리고 실제 Client 표시/입력 장치만 장기 보관한다.
    #displayRuntime = null;
    #displayDevices = {};
    #currentContainedUnpop = null;
    #contentCommand = null;
    // 같은 GameAux 공통 예약을 쓰는 장기 송신기와 현재 typed World의 짧은 송신 대여다.
    #transmission = null;
    #popRuntime = null;
    // 첫 Factory/Host/World 앞에 실제로 결합한 장기 Native 방송/연결/대상 송신 장치다.
    #transmissionDevices = null;

    // types/frames/shapes 는 같은 길이의 입력 표이며 복사해 보관한다. authority/gameAux 는 Client 와 공유하는 장기 owner 이다. (2026-11-11 WB04-E298)
    constructor(types, frames, shapes, { source = null, authority = null, gameAux = null } = {}) {
        if (!Array.isArray(types) || !Array.isArray(frames) || !Array.isArray(shapes) || frames.length !== types.length || shapes.length !== types.length) {
            throw new TypeError('실제 월드 저장소의 자산 배열 크기 불일치');
        }
        this.#authority = authority ?? new RawAuthorityState();
        this.#gameAux = gameAux ?? new GameAuxState();
        this.#source = source;
        this.types = types.map((type) => ({ ...type }));
        this.frames = frames.map(table => new FrameCodeTable(table.codes));
        this.shapes = shapes.slice();
        // 같은 타입의 실제 프레임 코드만 최초 보관한다.
        this.codes = this.frames.map((table) => table.codes.map(code => ({ ...code })));
        const authorityRef = this.#authority;
        const serverOwner = { get value() { return authorityRef.server; }, set value(next) { authorityRef.server = next; } };
        this.pool = new SidPool(POOL_CAPACITY, { server: true, serverOwner });
        this.hash = new SquidHash();
        this.spots = new Uint8Array(SPOT_CELLS);
        // 005c8458 의 최초 BSS 0 이며 모든 World 가 같은 금지 DWORD 를 빌린다.
        this.disallowSquidAllocation = { value: 0 };
        // 545370/545374 실패점을 Pool 과 같은 장기 수명에 두고 Board/AI 가 직접 빌린다.
        this.boardTargetState = new BoardTargetState();
        // 기록 255행과 flood 4096 DWORD 만 장기 보유한다. 실행기/TYPE snapshot/복구 정책은 World 지역이다.
        this.graph = new RawGraphStorage();
        // 실제 BFS 거리표/큐와 초기화 표식은 World 재대여 때 초기화하지 않는다. (2026-11-16 WB04-E568)
        this.pathSearchWork = new RawPathSearchStorage();
        // 실제 정적 SID 8목록/count 와 등록 20칸을 World/Session 전후에 보존한다.
        this.sidLists = new RawStateSidLists();
        // 최근 간헐천5DWORD/count와 PE0053181c의 현재 방향9DWORD다. 전체 간헐천 목록과 분리한다(WB04-E603).
        this.recentGeysers = new SquidPostPopList(); this.recentGeysers.entries = new Array(5).fill(0);
        this.geyserPlayerDirections = new Uint32Array([16448, 4, 0, 6, 2, 7, 3, 5, 1]);
        // 현재 로컬/누적 로컬/전역 256 DWORD와 아래 공통 후처리 상태를 같은 장기 수명으로 보유한다.
        this.totalMade = new RawTotalMadeStorage();
        // 공장·후처리·소유자가 World 반납 뒤에도 같은 깊이/생산 장부 주소를 사용한다.
        this.postPopState = new SquidPostPopState();
        this.postPopState.bindTotalMade(this.totalMade);
        // Graph 분할/공통 삭제가 함께 빌리는 실제 장기 선택·분할·손실 상태다.
        this.deletionState = new SquidDeletionState();
        const aux = this.#gameAux;
        this.deletionState.sharedLostX = { get value() { return aux.lostX; }, set value(value) { aux.lostX = value; } };
        this.deletionState.sharedLostY = { get value() { return aux.lostY; }, set value(value) { aux.lostY = value; } };
        this.postPopState.bindTotalCost({ get value() { return aux.totalCost; }, set value(value) { aux.totalCost = value; } });
        this.postPopState.bindProviders(this.sidLists.providers);
        this.postPopState.bindFactories(this.sidLists.factories);
        const book = this.postPopState;
        this.postPopDepth = { get value() { return book.depth; }, set value(value) { book.depth = value >>> 0; } };
        // 독립 World의 기존 terrain/다리 입력과 현재 진단만 보유한다. 실제 Client의 isle TYPE 연결은 별도 Native 장치 단계다.
        this.buildingSpaceState = { islandType: 0, bridgeType: 0, checking: () => this.checking() };
        // 직렬화 전역을 빌리지 않는 독립 경로의 실제 공통 Form 초기값이다.
        this.containedType = 6;
        this.containedGumpType = 3;
        this.containedUiEvent = 0x02000039;
        // 같은 3,204BYTE 섬과 mode/크기/256 청크를 Session 전후에도 유지한다. 실행기/효과는 포함하지 않는다.
        this.islands = createRawIslandStorage();
        this.chunks = new ChunkMap();
        // 00595428..00595448 의 9 DWORD 최초 BSS 0 이다. 실제 사제 SID 목록/count 는 sidLists 에 있고 지갑은 포함하지 않는다.
        this.priestOwnerState = new Uint32Array(PRIEST_OWNER_COUNT);
        // 미니맵과 현재 월드가 같은 실제 세 모드 값을 읽는다.
        this.ownerMode = new SquidOwnerMode();
        // 생산 UI 와 현재 월드가 같은 실제 표면 종류 전역을 읽는다.
        this.links = new BridgeConnectState();
        // 0052f96c/970·005453a8/b8 의 같은 현재 스캔 범위·커서·기한을 World 반납 뒤에도 유지한다: PATCH 의 초기 first/last 는 실제 PE DWORD -1 이며 cursor/기한만 BSS 0 이다.
        this.bridgeDecayScan = { first: -1, last: -1, cursor: 0, next: 0 };
        // 0052f968 의 원문 최초 float 10 이며 Native 정리는 이 현재 값을 읽고 덮어쓰지 않는다.
        this.bridgeDecayPeriod = 10;
        // 실제 PE 최초 0/1/0 이며 World acquire/반납에서 재초기화하지 않는 Client 수명이다.
        this.wind = createAmbientWindState();
        // Pool 생성자가 이미 실행한 하위 Reset 뒤 원문 시작의 기록 80 DWORD·Y/X 꼬리를 한 번 잇는다.
        finishSquidPoolReset(this.pool, this.boardTargetState.invalid);
        // 기존 10.78 표면/초기 생산 경계의 실제 종류이다. 월드 설치는 자기 판본의 실제 값을 직접 쓴다.
        this.links.bridgeType = 82;
        this.links.islandType = 94;
        this.links.stalagType = 95;
        this.links.connectorType = 155;
        this.links.noIslandType = 157;
        // 같은 Client 전역을 빌리고 소진 때만 현재 World의 실제 가상 삭제를 선택한다.
        this.pool.bindAllocation({
            disallow: () => this.disallowSquidAllocation.value, boss: () => this.#authority.boss,
            bridgeType: () => this.links.bridgeType,
            assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
            reclaim: (sid) => this.processes.reclaimForAllocation(sid),
        });
    }

    // 대여 소유권을 읽고 쓰는 내부 접근이다(SurfaceUse 만 호출). (2026-11-11 WB04-E298)
    _lease() {
        return this.#lease;
    }

    _setLease(value) {
        this.#lease = value;
    }

    // Client 전역/Session 과 같은 실제 서버·권한 소유자의 정체성이다. (2026-11-11 WB04-E298)
    get authority() {
        return this.#authority;
    }

    // 같은 Gameplay/Host 가 pin 하는 실제 게임 보조 owner 이다. (2026-11-11 WB04-E298)
    get gameAux() {
        return this.#gameAux;
    }

    // 모든 실제 타입 소비자의 현재 DWORD(gameAux.geyserType)이다. 대여/반납으로 타입 주소를 교체하지 않는다. (2026-11-11 WB04-E298)
    get geyserType() {
        return this.#gameAux.geyserType;
    }

    set geyserType(value) {
        this.#gameAux.geyserType = value;
    }

    // Client 자산 정체성이다(독립 raw 검사에서는 null). (2026-11-11 WB04-E298)
    get source() {
        return this.#source;
    }

    // 첫 대여 전에 같은 실제 Template/Core owner만 결합한다. 재등록은 같은 객체만 허용하며 값/권한을 읽거나 초기화하지 않는다.
    bindSerializationGlobals(globals) {
        if (!(globals instanceof FortSerializationGlobals) || (this.#serializationGlobals && this.#serializationGlobals !== globals) || (this.#lease && !this.#serializationGlobals)) throw new TypeError('표면/Template의동일로딩깊이owner대여계약');
        this.#serializationGlobals = globals;
    }

    // 같은 현재005c89b8 DWORD다. owner가 없는 독립 입력만 장기 지역 초기1을 읽는다.
    get loadingDepth() { return this.#serializationGlobals ? this.#serializationGlobals.loadingDepth : this.#localLoadingDepth; }
    // CPP 참조 대입처럼 현재 owner의 실제 칸만 쓰며 다른 직렬화 전역은 변경하지 않는다.
    set loadingDepth(value) { if (this.#serializationGlobals) this.#serializationGlobals.loadingDepth = value >>> 0; else this.#localLoadingDepth = value >>> 0; }

    // 같은 255행/4096DWORD·Pool/Hash/spot과 현재 TYPE·전역을 빌리는 한 Graph 실행기다. 최초 조회는 물리를 초기화하지 않는다.
    get graphRuntime() {
        if (!this.#graphRuntime) {
            const graph = new RawGraph(this.pool, this.hash, this.spots, this.types, this.codes, { storage: this.graph, recovery: GRAPH_RECOVERY.fullPool });
            graph.bindCurrentTypes(this.types);
            graph.bindDiagnostics({ checking: () => this.checking(), assertion: (expression, file, line) => this.assertDisplay(expression, file, line) });
            graph.bindTrace((level, text) => this.traceGraph(level, text));
            graph.bindDetachState(() => this.postPopState.graphsEnabled, () => this.deletionState.rebuildGraph);
            graph.bindClock(() => this.readGraphClock());
            this.#graphRuntime = graph;
        }
        return this.#graphRuntime;
    }

    // 현재 프레임은 최초 조회 때 값으로 보관하고 현재 TYPE 발자국만 같은 장기 배열에서 읽는다.
    get neighbors() {
        if (!this.#neighbors) {
            const frames = this.frames.map(table => table.codes.map(code => ({ ...code })));
            const neighbors = new RawSquidNeighbors(this.pool, this.hash, this.spots, this.types, frames);
            neighbors.bindCurrentTypes(this.types);
            this.#neighbors = neighbors;
        }
        return this.#neighbors;
    }

    // 최초 실제 Client 장치만 보관한다. Native 송신 유무를 등록 관문에 더하지 않으며 재결합은 함수 값만 교체한다.
    bindPostPopDevices(devices) {
        if (this.pool.edition !== 'patch1078' || typeof devices?.aiNotice !== 'function' || typeof devices.localOwner !== 'function' || typeof devices.recheckSelection !== 'function') throw new TypeError('장기공통후처리의실제Client장치누락');
        const first = !this.#postPopDevices?.aiNotice;
        if (first && (this.#lease || this.#postPop)) throw new Error('Native공통후처리장치는첫World/실행기전에필요');
        this.#postPopDevices = { aiNotice: devices.aiNotice, localOwner: devices.localOwner, recheckSelection: devices.recheckSelection };
        if (first) { this.postPopState.graphsEnabled = true; this.postPopState.sharedSuppressed = () => this.ownerMode.challenge; }
        if (this.#postPop) this.#postPop.bindDefaultPatchDevices(this.#postPopDevices);
    }

    // 실제 Client 장치의 결합 여부만 조회하며 게임값/효과를 만들지 않는다.
    usesNativePostPopDevices() { return Boolean(this.#postPopDevices?.aiNotice); }

    // 같은 실제 SP와 Native 장치가 먼저 있어야 하며 공통 부모/World 앞에 함수 값을 한 번만 설치한다.
    bindDeletionDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || !this.#rewardDevices?.sp || this.#lease || this.#commonDeletion || this.#deletionDevices?.unitLost || typeof devices?.unitLost !== 'function' || typeof devices.rememberPlacement !== 'function') throw new TypeError('장기 공통 삭제의 실제 Native 최초 장치 계약');
        this.#deletionDevices = { unitLost: devices.unitLost, rememberPlacement: devices.rememberPlacement };
    }

    // 실제 현재 Template/모드/TYPE owner를 다시 결합한다. 현재값은 쓰거나 초기화하지 않는다.
    #restoreDeletionGlobals() {
        if (!this.#serializationGlobals) throw new Error('공통 삭제의 실제 현재 로딩 깊이 owner 미연결');
        const storage = this;
        this.deletionState.sharedLoadingDepth = { get value() { return storage.loadingDepth; } };
        this.deletionState.sharedFortMode = { get value() { return storage.ownerMode.fort; } };
        this.deletionState.sharedSilentType = { get value() { return storage.#gameAux.rainBlockerType; } };
        this.deletionState.sharedSpecialSurfaceType = { get value() { return storage.links.noIslandType; } };
        this.deletionState.sharedReplacementSurfaceType = { get value() { return storage.#gameAux.fakeSurfaceType; } };
        this.deletionState.sharedLargeSurfaceType = { get value() { return storage.#gameAux.fakeSurfaceType; } };
    }

    // 명시 반납은 외부 owner의 소멸 대응이다. 선택 중인 현재 binding의 임시 강한 보유가 끝나기 전에는 새 등록을 허용하지 않는다.
    #currentDeletionRuntime() {
        const record = this.#deletionRuntime;
        return record && (!record.released || record.active) ? record.reference.deref() : null;
    }

    // 파생 forward를 소유한 같은 현재 외곽만 약하게 등록한다. pin은 실제 선택 위치에서 요구한다.
    bindDeletionRuntime(runtime) {
        if (!runtime || typeof runtime !== 'object' || typeof runtime.hooks?.forward !== 'function' || this.#currentDeletionRuntime()) throw new TypeError('현재 공통 삭제 파생 대여의 중복/실제 종단 누락');
        const record = { reference: new WeakRef(runtime), released: false, active: 0 };
        this.#deletionRuntime = record;
        return { release: () => { record.released = true; if (!record.active && this.#deletionRuntime === record) this.#deletionRuntime = null; } };
    }

    // 기본 실제 선택/공장/전송과 현재 자산 가상 효과를 같은 Storage로 연결한다.
    #defaultProcessAssetHooks() {
        return { selectedRaw: () => this.currentProcessSelection(), unpopForm: sid => this.factory.unpopForm(sid), emit: event => {
            if (event.effect === SQUID_DESTROY_EFFECT.transmit) { this.transmission.transmit(event.sid, -1, -2, 0, event.flags); return; }
            if (event.effect === SQUID_DESTROY_EFFECT.clearSelection) { const clear = this.#processDevices?.clearSelection; if (typeof clear !== 'function') throw new Error('장기Process삭제의실제선택정리미연결'); clear(); return; }
            this.#emitDefaultAssetEffect(event);
        } };
    }

    // 현재 VT만 읽고 실제 빈 ret8/공통 부모를 선택한다. 큰 전용 몸체/통지는 d2의 미완료 경계에서 명시 중단한다.
    #emitDefaultAssetEffect(event) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 자산 가상 효과의 Native 판본 계약');
        const raw = this.pool.slot(event.sid), table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0, entry = nativeAssetDeletionEntry(table);
        if (!entry) throw new Error('장기 자산 삭제의 미지 VT: ' + table);
        if (event.effect === SQUID_DESTROY_EFFECT.releaseDependent) {
            if (entry.notice === 0x0041c100) return;
            throw new Error('장기 자산의 전용 부모 삭제 통지 미연결: ' + entry.notice);
        }
        const pre = event.effect === SQUID_DESTROY_EFFECT.preDestroy;
        if (!pre && event.effect !== SQUID_DESTROY_EFFECT.postDestroy) throw new Error('장기 자산의 가상 삭제 효과 종류 오류');
        const method = pre ? entry.pre : entry.post;
        if (method === 0x0041f910 || method === 0x004b0950) { this.commonDeletion.preDestroy(event.sid, event.flags); return; }
        if (method === 0x004b0840) { this.commonDeletion.postDestroy(event.sid, event.flags); return; }
        throw new Error('장기 자산의 전용 삭제 몸체 미연결: ' + method);
    }

    // 같은 실제 Pool/Graph/이웃과 현재 Native boss/editor의 가상10을 첫 사용에 한 번 결합한다.
    get virtualDestroy() {
        if (!this.usesNativeTransmissionDevices() || !this.#rewardDevices?.editor) throw new Error('장기 가상 삭제의 현재 Native editor owner 미연결');
        if (!this.#virtualDestroy) {
            // 공개 CPP getter의 현재 생성 순서는 Graph→Neighbors→BaseDestroy다. 기존 물리/모드를 초기화하지 않는다.
            const graph = this.graphRuntime, neighbors = this.neighbors, destroy = this.baseDestroy;
            const body = new RawSquidDestroyDispatch(destroy, neighbors, this.#nativeDestroyMode, graph);
            body.bindCurrentModes(this.#authority, () => this.#rewardDevices.editor.value);
            this.#virtualDestroy = body;
        }
        return this.#virtualDestroy;
    }

    // 실제 같은 Reward/Graph/장부의 공통 부모다. 파생 forward만 현재 owner를 선택 호출 동안 보유한다.
    get commonDeletion() {
        if (!this.usesNativeTransmissionDevices() || !this.#deletionDevices?.unitLost || !this.#postPopDevices?.aiNotice || !this.#postPopDevices?.localOwner) throw new Error('장기 공통 삭제의 실제 Client 장치 미연결');
        this.#restoreDeletionGlobals();
        if (!this.#commonDeletion) {
            const hooks = { selectedRaw: () => this.currentProcessSelection(), localOwner: () => { const owner = this.#postPopDevices.localOwner; return owner(); }, rememberPlacement: (x, y, type) => { const remember = this.#deletionDevices.rememberPlacement; remember(x, y, type); }, emit: event => {
                if (event.effect === SQUID_DELETION_EFFECT.clearSelection) { this.#defaultProcessAssetHooks().emit({ effect: SQUID_DESTROY_EFFECT.clearSelection, sid: event.sid, parent: 0, flags: 0 }); return; }
                if (event.effect === SQUID_DELETION_EFFECT.unitLostSound) { const sound = this.#deletionDevices.unitLost; sound(event.sid); return; }
                throw new Error('장기 공통 삭제 Refund는 같은 실제 HP/보상만 사용합니다');
            }, forward: event => {
                const current = this.#currentDeletionRuntime(), record = this.#deletionRuntime;
                if (!current) { this.#defaultProcessAssetHooks().emit(event); return; }
                record.active += 1;
                let hold = null;
                try {
                    const pin = current.pin; if (typeof pin !== 'function') throw new Error('공통 삭제 파생 전달의 실제 전체 Runtime pin 미연결');
                    hold = pin(); if (!hold) throw new Error('공통 삭제 파생 전달의 실제 전체 Runtime owner 반납');
                    const forward = current.hooks.forward; if (typeof forward !== 'function') throw new Error('공통 삭제의 선택된 실제 파생 전달 미연결');
                    forward(event);
                } finally {
                    releaseRuntimePin(hold); record.active -= 1;
                    if (record.released && !record.active && this.#deletionRuntime === record) this.#deletionRuntime = null;
                }
            } };
            // 실제 MSVC 공개 getter 관측의 Reward→Graph→BaseDestroy 순서를 보존해 실패/표시 조회를 앞당기지 않는다.
            const reward = this.reward, graph = this.graphRuntime, destroy = this.baseDestroy;
            const common = new SquidDestroyLifecycle(this.pool, this.types, this.postPopState, this.deletionState, destroy, hooks, graph, reward);
            common.bindPatchAiNotice((owner, sid, added) => { const notice = this.#postPopDevices.aiNotice; notice(owner, sid, added); });
            this.#commonDeletion = common;
        }
        return this.#commonDeletion;
    }

    // 사용: bindProcessDevices({ selected, clearSelection }). 최초 Native 장치만 값으로 보관하고 선택·삭제를 실행하지 않는다.
    bindProcessDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || this.#lease || this.#processes || this.#baseDestroy || this.#processDevices?.selected || typeof devices?.selected !== 'function' || typeof devices?.clearSelection !== 'function') throw new TypeError('장기Process기본선택장치의최초Native계약');
        this.#processDevices = { selected: devices.selected, clearSelection: devices.clearSelection };
    }

    // 현재 Client의 실제 선택 DWORD를 호출 위치에서 읽는다. 등록 때의 값 사본이나 SID 축소값을 사용하지 않는다.
    currentProcessSelection() {
        const selected = this.#processDevices?.selected; if (typeof selected !== 'function') throw new Error('장기Process삭제의현재선택조회미연결'); return selected() >>> 0;
    }

    // 같은 장기 Pool/Unpop/TYPE의 실제 공통 삭제기를 첫 사용에 한 번만 만든다. 진단 장치도 이 최초 생성 시점에 결합한다.
    get baseDestroy() {
        if (!this.#baseDestroy) { const destroy = new RawSquidDestroy(this.pool, this.unpop, this.types); const diagnostics = this.destroyDiagnostics(); if (diagnostics) destroy.bindPatchDiagnostics(diagnostics); this.#baseDestroy = destroy; }
        return this.#baseDestroy;
    }

    // 사용: bindRewardDevices({ sp, editor: { value }, refreshSp, creditWallet }). 실제 owner와 함수만 보관하며 SP/난수·현재 게임값을 읽거나 쓰지 않는다.
    bindRewardDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || !(devices?.sp instanceof ScrambledSpStore) || !devices.editor || typeof devices.editor !== 'object' || !('value' in devices.editor) || typeof devices.refreshSp !== 'function' || typeof devices.creditWallet !== 'function' || this.#rewardDevices?.sp || this.#reward || this.#lease) throw new TypeError('장기 HP/보상의 실제 Native 최초 장치 계약');
        this.#rewardDevices = { sp: devices.sp, editor: devices.editor, refreshSp: devices.refreshSp, creditWallet: devices.creditWallet };
        this.#rewardState.bindGameAux(this.#gameAux);
        this.#rewardState.share('fixedSpA', this.ownerMode, 'fort');
        this.#rewardState.share('fixedSpB', this.#rewardDevices.editor, 'value');
        this.#rewardState.share('halfHealthMode', this.ownerMode, 'battle');
        this.#rewardState.debugAsserts = () => this.checking();
    }

    // 같은 장기 보상 전역 뷰다. 실제 SP owner가 결합되기 전에는 초기 상태 사본을 공개하지 않는다.
    get rewardState() {
        if (!this.#rewardDevices?.sp) throw new Error('장기 HP/보상의 실제 SP owner 미연결');
        return this.#rewardState;
    }

    // 현재 Pool/TYPE/Hash/프레임과 같은 GameAux만 빌린다. 조회기 생성은 World/Runtime이나 전역 초기화를 요구하지 않는다.
    get fortSaveVirtual() {
        if (!this.#fortSaveVirtual) this.#fortSaveVirtual = new NativeFortSaveVirtual(this, this.#gameAux);
        return this.#fortSaveVirtual;
    }

    // 실제 최초 GameAssets 비용과 현재 TYPE·장부/SP의 보상 본체를 한 번 결합한다. Source 검사는 SP owner보다 먼저다.
    get reward() {
        if (!this.#reward) {
            if (!this.#source) throw new Error('장기 HP/보상의 실제 최초 로딩 자산 미연결');
            if (!(this.#source instanceof GameAssets)) throw new TypeError('장기 HP/보상의 실제 GameAssets 계약');
            // 실제 SP owner를 먼저 요구한다. JS의 조회 전용/잘못된 자산 표는 검증 완료 전 실행기를 게시하지 않는다.
            const state = this.rewardState, loaded = this.#source.loadedTypeRecords;
            this.#reward = new SquidReward(this.pool, this.types, this.postPopState, state, this.#rewardDevices.sp, { virtualCount: sid => this.fortSaveVirtual.level(sid) | 0, refreshSp: this.#rewardDevices.refreshSp });
            this.#reward.bindCurrentTypes(this.types);
            this.#reward.bindLoadedCosts(loaded);
            this.#reward.bindHitPointDiagnostics((expression, file, line) => this.assertDisplay(expression, file, line));
            this.#reward.bindPatchWallet(this.#rewardDevices.creditWallet);
        }
        return this.#reward;
    }

    // 네 Form 통지의 동일/다른 owner 재등록을 모두 거부한다. UI만 최초 등록 때 실제 통지/pin을 요구한다.
    #bindFormRuntime(kind, runtime, message, ui = false) {
        if (!this.usesNativeTransmissionDevices() || !runtime || typeof runtime !== 'object' || this.#formRuntimes.get(kind)?.deref() || (ui && (typeof runtime.notice !== 'function' || typeof runtime.pin !== 'function'))) throw new TypeError(message);
        const reference = new WeakRef(runtime);
        this.#formRuntimes.set(kind, reference);
        return { release: () => { if (this.#formRuntimes.get(kind) === reference) this.#formRuntimes.delete(kind); } };
    }

    // 현재 World의 감시 통지를 약하게 등록한다. 빈 통지는 실제 장기 VT 경로를 선택하므로 등록 때 pin을 요구하지 않는다.
    bindDependRuntime(runtime) { return this.#bindFormRuntime('depend', runtime, '현재 Depend 알림 대여의 중복/누락'); }

    // 현재 World의 UI 통지 대여다. 실제 함수/pin 선택은 통지 호출 위치의 후속 장기 부모가 담당한다.
    bindGumpRuntime(runtime) { return this.#bindFormRuntime('gump', runtime, '현재 Gump World 통지 대여 중복/누락'); }

    // World보다 오래 사는 실제 UI 등록표는 최초 통지와 수명 장치를 모두 요구한다.
    bindGumpUiRuntime(runtime) { return this.#bindFormRuntime('gumpUi', runtime, '현재 Gump UI 등록표/수명 대여 중복/누락', true); }

    // 큰 파생 부모/포획 통지는 약하게 등록하고 빈 함수/pin의 오류는 실제 선택 위치에 남긴다.
    bindContentRuntime(runtime) { return this.#bindFormRuntime('content', runtime, '현재 Content 파생 통지 대여 중복/누락'); }

    // 사용: bindContentDevices({ cursor, localOwner, contentType, effects }). 세 DWORD owner와 효과 함수를 값으로 보관하고 최초 한 번만 결합한다.
    bindContentDevices(devices) {
        // 현재 값을 읽지 않고 실제 DWORD 참조 계약만 확인한다.
        const owner = value => value && typeof value === 'object' && 'value' in value;
        const effects = devices?.effects;
        if (!this.usesNativeTransmissionDevices() || this.#contentDevices?.cursor || this.#containedUnpop || this.#lease || !owner(devices?.cursor) || !owner(devices?.localOwner) || !owner(devices?.contentType) || typeof effects?.cancelCursor !== 'function' || typeof effects.localNotice !== 'function' || typeof effects.remoteNotice !== 'function' || typeof effects.sound !== 'function') throw new TypeError('장기 Content의 실제 최초 현재 전역/장치 계약');
        this.#contentDevices = { cursor: devices.cursor, localOwner: devices.localOwner, contentType: devices.contentType, effects: { ...effects } };
        this.#contentState.currentLocalOwner = () => this.#contentDevices.localOwner.value;
    }

    // 실제 finder의 현재 전체 DWORD이며 독립 저장소의 기존 containedType 입력도 유지한다.
    get contentType() { return (this.#contentDevices?.contentType ? this.#contentDevices.contentType.value : this.containedType) >>> 0; }

    // 같은 커서/권한/너겟 상태를 빌린다. 커서 owner 누락은 해당 조회 위치에서만 오류이며 상태 생성/조회로 장치를 초기화하지 않는다.
    get contentState() {
        this.#contentState.currentBoss = () => this.#authority.boss;
        this.#contentState.currentNuggetType = () => this.#gameAux.nuggetType;
        if (!this.#contentState.currentCursor) this.#contentState.currentCursor = () => { const cursor = this.#contentDevices?.cursor; if (!cursor) throw new Error('장기 Content의 실제 현재 cursor owner 미연결'); return cursor.value; };
        return this.#contentState;
    }

    // 같은 Storage 의 장기 Host/상태와 현재 World 대여를 제공한다(첫 사용에 만들고 이후 같은 객체). (2026-11-11 WB04-E298)
    get processes() {
        if (!this.#processes) this.#processes = new RawProcessHostStorage(this.pool, this.types, this.#authority, this.#gameAux);
        return this.#processes;
    }

    // 현재 Client 표시 장치를 값 복사로 연결한다. 설치만으로 카메라/dirty/화면을 진행하지 않는다.
    bindDisplayDevices(devices) {
        if (typeof devices?.view !== 'function' || typeof devices.suppressed !== 'function' || typeof devices.invalidate !== 'function') throw new TypeError('표면 표시의 현재 Client 장치 누락');
        this.#displayDevices = { ...devices };
    }

    // 같은 현재 World 표시 대여만 허용한다. 반환 release는 C++ weak_ptr 만료의 웹 명시 대응이다.
    bindDisplayRuntime(runtime) {
        const current = this.#displayRuntime?.deref();
        if (!runtime || (current && current !== runtime) || typeof runtime.view !== 'function' || typeof runtime.suppressed !== 'function' || typeof runtime.invalidate !== 'function') throw new TypeError('표면 표시의 같은 World 대여 필요');
        const reference = new WeakRef(runtime);
        this.#displayRuntime = reference;
        return { release: () => { if (this.#displayRuntime === reference) this.#displayRuntime = null; } };
    }

    // 각 표시 호출은 선택한 대여를 pin한다. 메타 갱신만 현재 함수가 없으면 장기 Client 장치를 선택한다.
    #callDisplay(name, ...args) {
        const current = this.#displayRuntime?.deref();
        const selected = name === 'metaRefresh' ? (current?.metaRefresh ? current : null) : current;
        const hold = selected?.pin ? selected.pin() : null;
        try {
            const call = selected ? selected[name] : this.#displayDevices[name];
            if (typeof call !== 'function') throw new Error(`표면 표시의 선택된 실제 ${name} 장치 미연결`);
            const result = call(...args);
            return name === 'view' ? { ...result, viewport: { ...result.viewport } } : result;
        } finally { releaseRuntimePin(hold); }
    }

    // 원문 값형 view를 같은 현재 카메라에서 얻는다. 호출자가 반환 viewport를 바꿔도 원래 owner는 바뀌지 않는다.
    currentDisplayView() {
        return this.#callDisplay('view');
    }

    // 현재 World의 논리 변경 표시만 알린다. 대여가 없으면 큰 Client/Native 효과를 대신 실행하지 않는다.
    noteChanged() {
        const current = this.#displayRuntime?.deref();
        if (current?.changed) {
            const hold = current.pin ? current.pin() : null;
            try { current.changed(); } finally { releaseRuntimePin(hold); }
        }
    }

    // 같은 TYPE/SHP와 현재 Client/World 표시 sink를 빌리는 한 표시기다. 첫 구성은 현재 view를 요구한다.
    get display() {
        if (!this.#display) {
            const display = new SquidDisplay(this.types, this.shapes, {
                suppressed: () => this.#callDisplay('suppressed'), invalidate: (rect, flags) => this.#callDisplay('invalidate', rect, flags),
                metaRefresh: (raw) => this.#callDisplay('metaRefresh', raw), checking: () => this.checking(),
                frameError: (type, frame, abstract) => this.recordDisplayFrameError(type, frame, abstract), assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
            }, this.currentDisplayView());
            display.bindView(() => this.currentDisplayView());
            this.#display = display;
        }
        return this.#display;
    }

    // 입력 큐는 실제 종속 UI 통지에 도달한 위치에서만 요구한다.
    bindContentCommand(command) {
        if (typeof command !== 'function') throw new TypeError('공통 종속의 실제 입력 장치 누락');
        this.#contentCommand = command;
    }

    // 현재 Session 종속 분리만 약하게 보관하며 다른 Pool을 거부한다. 지난 반납은 새 대여를 지우지 않는다.
    bindContainedUnpop(binding) {
        if (binding && binding.pool !== this.pool) throw new TypeError('종속 Unpop의 같은 Pool 필요');
        const reference = binding ? new WeakRef(binding) : null;
        this.#currentContainedUnpop = reference;
        return { release: () => { if (this.#currentContainedUnpop === reference) this.#currentContainedUnpop = null; } };
    }

    // 독립 기본 종속 부모도 같은 Pool/현재 종류·진단·모드·권한을 읽는다. Native 내용물 통지는 그 장치 연결 단계에 남는다.
    get containedUnpop() {
        if (!this.#containedUnpop) this.#containedUnpop = new RawSquidContainedUnpop(this.pool, {
            contentFormType: () => this.contentType, gumpFormType: () => this.containedGumpType, uiEvent: () => this.containedUiEvent,
            checking: () => this.checking(), inMetamapMode: () => this.ownerMode.challenge, boss: () => this.#authority.boss,
        }, {
            parent: (sid) => commonContainedParent(this.pool, sid), previous: (sid) => commonContainedPrevious(this.pool, sid),
            setPrevious: (sid, previous) => commonContainedSetPrevious(this.pool, sid, previous),
            parentNotice: (parent, form, reason) => new RawContentParentNotice(this.pool).notice(parent, form, reason),
            command: (code, x, y) => { const command = this.#contentCommand; if (!command) throw new Error('공통 종속의 실제 입력 장치 미연결'); command(code, x, y); },
            assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
        });
        return this.#containedUnpop;
    }

    // 같은 실제 건물 공간 부모를 지연 구성하며 현재 다리 종류와 진단을 매번 읽는다.
    get building() {
        if (!this.#building) {
            const building = new RawBuildingSpace(this.pool, this.hash, this.types, this.buildingSpaceState);
            building.bindCurrentBridgeType(() => this.links.bridgeType);
            building.bindNotifyDiagnostics(() => this.checking(), (expression, file, line) => this.assertDisplay(expression, file, line));
            this.#building = building;
        }
        return this.#building;
    }

    // 기본 Take/공통 해제도 같은 장기 표시·건물·현재 Session 종속 분리를 사용한다.
    get unpop() {
        if (!this.#unpop) {
            const unpop = new SquidUnpop(this.pool, this.hash, this.spots, this.display);
            unpop.bindDiagnostics({ checking: () => this.checking(), types: this.types, assertion: (expression, file, line) => this.assertDisplay(expression, file, line) });
            unpop.bindContainedUnpop((sid) => { const current = this.#currentContainedUnpop?.deref(); (current ?? this.containedUnpop).unpop(sid); });
            unpop.setBuildingSpace(this.building);
            this.#unpop = unpop;
        }
        return this.#unpop;
    }

    // Client 수명의 한 실제 공장이다. 생성만으로 World/Unpop을 만들지 않으며 HP/깊이/종류/진단은 현재 장기 owner를 읽는다.
    get factory() {
        if (!this.#factory) {
            const factory = new SquidFactory(this.pool, this.types);
            factory.bindDiagnostics({ types: this.types, checking: () => this.checking(), assertion: (expression, file, line) => this.assertDisplay(expression, file, line), detail: (text) => this.recordAssertionDetail(text) });
            factory.bindUnpop(() => this.unpop);
            factory.bindFormDetach((sid) => { const current = this.#currentContainedUnpop?.deref(); (current ?? this.containedUnpop).detach(sid); });
            factory.bindFormPopDepth(this.postPopDepth);
            factory.bindGameAux(this.#gameAux);
            this.#factory = factory;
        }
        return this.#factory;
    }

    // 실제 현재 Pop writer만 약하게 빌린다. 등록은 생성/송신/ACK를 실행하지 않으며 이전 release가 새 대여를 지우지 않는다.
    bindPopRuntime(runtime) {
        const current = this.#popRuntime?.deref();
        if (!runtime || (current && current !== runtime) || typeof runtime.transmit !== 'function') throw new TypeError('동일 실제 Pop writer 대여 필요');
        const reference = new WeakRef(runtime);
        this.#popRuntime = reference;
        return { release: () => { if (this.#popRuntime === reference) this.#popRuntime = null; } };
    }

    // 선택된 현재 송신 장치를 호출 전체 동안 pin한다. 장치 누락은 그 경로에 도달한 위치에서 거부한다.
    #callPop(runtime, name, ...args) {
        if (!runtime || typeof runtime[name] !== 'function') throw new Error(`독립 Squid의 선택된 실제 ${name} 장치 미연결`);
        const hold = runtime.pin ? runtime.pin() : null;
        try { const call = runtime[name]; return call(...args); } finally { releaseRuntimePin(hold); }
    }

    // 현재 물리 TYPE만 조회한다. JS 음수 .at 인덱스나 대체 레코드로 범위 오류를 숨기지 않는다.
    #transmissionType(number) {
        if (!Number.isInteger(number) || number < 0 || number >= this.types.length) throw new RangeError('Squid 송신의 현재 TYPE 범위');
        return this.types[number];
    }

    // 사용: bindTransmissionDevices({ broadcast(buffer), connected(target), send(target, buffer) }). 첫 writer/Factory/Host/World 전의 실제 장치만 값으로 보관하며 선택 효과는 실행하지 않는다.
    bindTransmissionDevices(devices) {
        if (this.pool.edition !== 'patch1078' || this.#lease || this.#factory || this.#processes || this.#transmission || typeof devices?.broadcast !== 'function' || typeof devices?.connected !== 'function' || typeof devices?.send !== 'function') throw new TypeError('장기Squid전송의실제Client장치계약');
        this.#transmissionDevices = { broadcast: devices.broadcast, connected: devices.connected, send: devices.send }; // CPP의 값형 callable 세 칸처럼 호출자 그릇의 후속 변경을 보유하지 않는다.
    }

    // 실제 결합된 방송 callable의 유무만 읽는다. 현재 World/상태/전달 성공으로 Native 모드를 추정하지 않는다.
    usesNativeTransmissionDevices() { return Boolean(this.#transmissionDevices?.broadcast); }

    // 실제 writer의 양수 반환 뒤 같은 전체2048BYTE를 Native 장치에 전달한다. 범위→장치→양수 관문 순서와 첫 예외를 보존한다.
    broadcastProcessForm(length) {
        const size = length | 0, buffer = this.#gameAux.squidTransmission.buffer;
        if (size < 0 || size > buffer.length) throw new RangeError('현재ProcessForm의공통송신예약범위');
        const send = this.#transmissionDevices?.broadcast; if (typeof send !== 'function') throw new Error('현재ProcessForm의실제Native방송장치미연결');
        if (size > 0) send(buffer);
    }

    // 실제 현재 파생만 같은 caller 예약/장기 헤더로 직렬화한다. 송신/부착/Frame을 실행하거나 미지 파생의 성공값을 만들지 않는다.
    serializeProcessForm(process, buffer, parentChanged, force) {
        const aux = this.#gameAux, full = (force >>> 0) !== 0;
        if (process instanceof DaisProcess) { const header = aux.daisProcessHeader; return process.writePacket(buffer, parentChanged, full, header[1], header[0]); }
        if (process instanceof ConstructionProcess) { const header = aux.constructionHeader; return writeConstructionProcessData(process, buffer, parentChanged, full, { protocol: header[1], message: header[0] }); }
        if (process instanceof GunProcess) { const header = aux.gunProcessHeader; return process.writePacket(buffer, parentChanged, full, header[1], header[0]); }
        if (process instanceof WindAviaryProcess) { const header = aux.windAviaryHeader; return process.writePacket(buffer, parentChanged, full, header[1], header[0]); }
        if (process instanceof RainAviaryProcess) { const header = aux.rainAviaryHeader; return process.writePacket(buffer, parentChanged, full, header[1], header[0]); }
        if (process instanceof SunAviaryProcess) { const header = aux.sunAviaryHeader; return process.writePacket(buffer, parentChanged, full, header[1], header[0]); }
        if (process instanceof FlyerProcess) { const header = aux.flyerProcessHeader; return process.writePacket(buffer, parentChanged, full, header[1], header[0]); }
        if (process instanceof BombEffectTimerProcess) { const header = aux.bombTimerHeader; return process.writePacket(buffer, aux.bombTimerInitialLength, header[1], header[0]) | 0; }
        if (process instanceof RawPathProcess) {
            if (process.pool !== this.pool) throw new TypeError('장기Path writer의실제Pool정체성불일치');
            return new RawPathData().writeCurrent(process.runtime, process.form, process.parent, aux.pathPacketHeader, buffer, {
                parentGenus: parent => this.#transmissionType(this.pool.slot(parent)[10]).flags2,
                assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
                trace: text => this.traceGraph(aux.pathTraceLevel, text),
            }); // 고정 머리 뒤 현재 부모/TYPE와 각 로그 시점의 현재 장기 수준을 조회한다.
        }
        let animation = null; // 같은 outer 접두를 실제로 소유한 다섯 클래스만 현재 필드 이미지를 빌린다.
        if (process instanceof GunAnimationProcess || process instanceof CannonFireProcess || process instanceof ArcherAnimationProcess || process instanceof CrossbowAnimationProcess) animation = process.fields.bytes;
        else if (process instanceof IceCannonFireProcess) animation = process.fields.common.bytes;
        if (animation?.length) { process.onAttached(); const header = gunAnimationUsesFirePacket(animation) ? aux.fireAnimationHeader : aux.rotateAnimationHeader; return writeGunAnimationProcessData(animation, buffer, parentChanged, full, header[0], header[1]); } // OnAttached는 현재 Form/Parent 동기화만 수행하며 Frame을 앞당기지 않는다.
        throw new Error('선택된ProcessForm의실제파생writer미연결');
    }

    // 같은 Factory/HP·TYPE·진단·2048BYTE 예약의 한 송신기다. Native mutable 장치/기본 Form writer 설치는 상위 Client 결선에 남는다.
    get transmission() {
        if (!this.#transmission) this.#transmission = new RawSquidTransmission(this.pool, this.#gameAux.squidTransmission, {
            type: (number) => this.#transmissionType(number), defaultType: () => this.links.bridgeType,
            maxHp: (number) => this.factory.readSelectedHitPoints(this.#transmissionType(number), this.types),
            trace: (level, text) => this.traceGraph(level, text), assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
            connected: (target) => this.#transmissionDevices?.connected ? this.#transmissionDevices.connected(target) : this.#callPop(this.#popRuntime?.deref(), 'connected', target),
            // Native는 같은 전체 예약의 mutable 장치만 선택하고 독립 typed는 기존 World의 읽기전용 대여를 사용한다.
            ...(this.usesNativeTransmissionDevices() ? { broadcastMutable: this.#transmissionDevices.broadcast, sendMutable: this.#transmissionDevices.send } : {
                broadcast: (packet) => this.#callPop(this.#popRuntime?.deref(), 'broadcast', packet),
                send: (target, packet) => this.#callPop(this.#popRuntime?.deref(), 'send', target, packet),
            }),
            processPacket: (form, packet, argument) => {
                const current = this.#popRuntime?.deref();
                if (current?.processPacket) return this.#callPop(current, 'processPacket', form, packet, argument);
                return this.processes.host.writeFormPacket(form, argument, packet, this.#gameAux.squidTransmission);
            },
        });
        return this.#transmission;
    }

    // 실제 공간/장부 처리 뒤 같은 현재 writer로 전송한다. 대여가 없으면 장기 송신 본문을 직접 선택한다.
    transmitPop(sid, flags) {
        const current = this.#popRuntime?.deref();
        if (current?.transmit) this.#callPop(current, 'transmit', sid, flags);
        else this.transmission.pop(sid, flags);
    }

    // 현재 실제 월드가 물리를 빌렸는지 읽는다. (2026-11-11 WB04-E298)
    get borrowed() {
        return this.#lease !== null;
    }

    // 성공한 월드 대여 횟수이며 원본 게임 값으로 쓰지 않는다(호스트 관측용). (2026-11-11 WB04-E298)
    get generation() {
        return this.#generation;
    }

    // 비소유 현재 뷰(함수)를 보관한다: 호출 위치에서 현재 owner 의 DWORD 를 읽게 한다. 독립 저장소 기본값은 0 이다. (2026-11-11 WB04-E298)
    bindChecking(checking) {
        if (typeof checking !== 'function') throw new TypeError('checking 은 현재 DWORD 를 읽는 함수여야 합니다.');
        this.#checking = checking;
        // 실제 CPP RefreshChecking처럼 기존 공개 Graph의 외부 진단 교체도 기본 Client 장치로 다시 결합한다.
        if (this.#graphRuntime) this.#graphRuntime.bindDiagnostics({ checking: () => this.checking(), assertion: (expression, file, line) => this.assertDisplay(expression, file, line) });
    }

    // 호출 위치에서 현재 owner 를 읽을 수 있는 같은 뷰이다. (2026-11-11 WB04-E298)
    checking() {
        return this.#checking();
    }

    // 첫 World 이전에 같은 Client 상세 owner(`{ value }`)와 표시 진단 장치를 연결한다. 짧은 World/Session 포인터는 보관하지 않는다. (2026-11-11 WB04-E298)
    bindDisplayDiagnostics(detail, assertion) {
        if (!detail || typeof assertion !== 'function') throw new TypeError('표시 진단은 상세 owner 와 진단 함수가 필요합니다.');
        this.#displayDetail = detail;
        this.#displayAssertion = assertion;
    }

    // 00436d20 의 문구 복사를 같은 Client 상세 owner 에 연결한다. 장치가 없는 독립 저장소는 선택 시 명시 실패한다. (2026-11-11 WB04-E298)
    recordAssertionDetail(text) {
        if (!this.#displayDetail) throw new Error('오류 상세 Client owner 미연결');
        this.#displayDetail.value = String(text);
    }

    // 43d40 의 현재 타입/shape 와 세 인자를 같은 Client 상세 owner 에 기록한다. (2026-11-11 WB04-E298)
    recordDisplayFrameError(type, frame, abstract) {
        if (!this.#displayDetail) throw new Error('표시 오류 상세 Client owner 미연결');
        this.#displayDetail.value = buildSquidFrameAssertionDetail(this.types, this.shapes, type, frame, abstract);
    }

    // 진단을 선택한 지점만 장치를 요구하며 복귀 뒤 다음 TYPE 조회를 막지 않는다. (2026-11-11 WB04-E298)
    assertDisplay(expression, file, line) {
        if (!this.#displayAssertion) throw new Error('표시 원문 진단 장치 미연결');
        this.#displayAssertion(expression, file, line);
    }

    // 첫 World 설치 전에 원본 공통 삭제 경로를 선택한다. 현재 Client의 진단/로그 함수는 실행 순간에 다시 읽는다.
    enablePatchDestroyDiagnostics() { this.#patchDestroyDiagnostics = true; }
    // 같은 장기 Client owner를 빌리는 삭제 진단 묶음이다. 독립 저장소는 null로 기존 typed 경로를 유지한다.
    destroyDiagnostics() {
        if (!this.#patchDestroyDiagnostics) return null;
        if (this.#source && !this.#loadedDestroyCosts) {
            const source = this.#source;
            // 초기188칸 span 형태는 고정하고 실제 레코드만 선택된 비용 읽기에서 조회한다. 부분 JS 자산의 기존 검증 시점을 보존한다.
            this.#loadedDestroyCosts = new Proxy(new Array(188).fill(undefined), { get: (target, key) => typeof key === 'string' && /^(0|[1-9]\d*)$/u.test(key) ? source.loadedTypeRecords[Number(key)] : Reflect.get(target, key), set: () => { throw new TypeError('최초 로딩 비용 view는 읽기 전용입니다'); } });
        }
        return { assertion: (expression, file, line) => this.assertDisplay(expression, file, line), trace: (level, text) => this.traceGraph(level, text), loadedCostTypes: this.#loadedDestroyCosts };
    }

    // 장기 물리는 현재 Client 장치만 보관하며 실제 소진 전에는 덤프/대화상자를 실행하지 않는다. (2026-11-11 WB04-E298)
    bindAllocationDiagnostics(dump, tell) {
        if (typeof dump !== 'function' || typeof tell !== 'function') throw new TypeError('할당 진단은 덤프와 Tell 함수가 필요합니다.');
        this.#allocationDump = dump;
        this.#allocationTell = tell;
    }

    // 보관된 할당 덤프/Tell 장치를 읽는다. PATCH 회복은 같은 Pool의 원문 진단/현재 World 가상 삭제를 사용한다. (2026-11-11 WB04-E298)
    get allocationDiagnostics() {
        return { dump: this.#allocationDump, tell: this.#allocationTell };
    }

    // Client 의 현재 로그 서비스를 장기 owner 에 보관한다. World 대여마다 다른 Session 포인터로 교체하지 않는다. (2026-11-11 WB04-E298)
    bindGraphTrace(trace) {
        if (typeof trace !== 'function') throw new TypeError('Graph 추적은 함수여야 합니다.');
        this.#graphTrace = trace;
    }

    // 독립 저장소는 기존 무출력 계약을 유지하고 실제 Client 는 필터/FILE writer 의 원문 계약을 적용한다. (2026-11-11 WB04-E298)
    traceGraph(level, text) {
        if (this.#graphTrace) this.#graphTrace(level, text);
    }

    // 삭제 Graph 의 두 시각 조회가 실제 현재 Client 시계를 읽게 한다. (2026-11-11 WB04-E298)
    bindGraphClock(clock) {
        if (typeof clock !== 'function') throw new TypeError('Graph 시계는 함수여야 합니다.');
        this.#graphClock = clock;
    }

    // 독립 저장소에는 외부 시계 효과가 없다(0). 실제 Client 는 GameSeconds 를 호출한다. (2026-11-11 WB04-E298)
    readGraphClock() {
        return this.#graphClock ? this.#graphClock() : 0;
    }

    // 각도 부모는 같은 현재 checking 과 같은 실제 Client 원문 진단 장치를 값 뷰로 보관한다. (2026-11-11 WB04-E298)
    angleDiagnostics() {
        return { checking: () => this.#checking(), assertion: (expression, file, line) => this.assertDisplay(expression, file, line) };
    }

    // 매 프레임 동일 게임 난수를 직접 소비하며 Session 또는 별도 난수 사본을 만들지 않는다. (2026-11-11 WB04-E298)
    updateAmbientWind(random) {
        stepAmbientWind(this.wind, random, this.angleDiagnostics());
    }

    // 일반 설치의 fresh 입력을 같은 객체 위에서 호환한다(C++ 의 값 대입). 대여 거부 관문 뒤에만 호출한다. (2026-11-11 WB04-E298)
    #freshGeneralInputs() {
        this.#gameAux.resetForGeneralWorld();
        // 일반 새 World 의 기존 실패점 기본값만 같은 객체에서 호환한다(prepared/반납에는 이 쓰기가 없다).
        this.boardTargetState.invalid.x = -10000;
        this.boardTargetState.invalid.y = -10000;
        // 일반 설치의 기존 fresh 상태이다.
        this.#authority.server = true;
        this.#authority.boss = true;
        // 두 번째 세대부터 풀·해시·spot 을 같은 배열에서 다시 초기화한다.
        if (this.#generation) {
            this.pool.reset(0);
            this.hash.reset();
            this.spots.fill(0);
        }
        // 기존 일반 Session 지역 9 DWORD 의 fresh 0 호환만 유지한다(Native 00492240 의 지정 1..8 쓰기와 다른 부모).
        this.priestOwnerState.fill(0);
        // 기존 일반 World 의 fresh 지역 Graph 의미를 같은 객체에서 유지한다(전체 0 뒤 작은 reset; Native 시작 00462eb0/부분 cleanup 의 실행으로 세지 않음).
        for (const record of this.graph.records) {
            record.surfaces = 0;
            record.inUse = 0;
            record.reserved = 0;
        }
        this.graph.stack.fill(0);
        resetRawGraphTable(this.graph);
        // 일반 fresh 대여만 최근5칸/count를0으로 쓰며 준비 대여/반납·방향표는 보존한다(WB04-E603).
        this.recentGeysers.entries.fill(0); this.recentGeysers.count = 0;
        // 일반 설치만 기존 새 목록 의미를 유지한다.
        this.sidLists.prepareGeneralWorld();
        // 일반 대여의 새 값 대입만 호환한다. 준비 대여/반납은 현재 공장 깊이·owner 목록을 보존한다.
        this.postPopState.resetForGeneralWorld();
        this.postPopState.sharedSuppressed = this.#postPopDevices?.aiNotice ? () => this.ownerMode.challenge : null;
        // CPP의 같은 주소에 대한 fresh 값 대입만 복원한다. 현재 손실 좌표의 GameAux owner는 그대로 빌린다.
        const aux = this.#gameAux;
        Object.assign(this.deletionState, new SquidDeletionState(), {
            sharedLostX: { get value() { return aux.lostX; }, set value(value) { aux.lostX = value; } },
            sharedLostY: { get value() { return aux.lostY; }, set value(value) { aux.lostY = value; } },
        });
        if (this.#deletionDevices?.unitLost) this.#restoreDeletionGlobals();
        // 기존 일반 World 의 새 장부 3×256 전체 0 의미만 유지한다(Native 의 각 255칸 부분 reset 과 구별).
        this.totalMade.localCounts.fill(0);
        this.totalMade.localSecondaryCounts.fill(0);
        this.totalMade.globalCounts.fill(0);
        // 기존 일반 Session 의 fresh 입력/Reset/기본 청크 의미를 같은 객체에서 유지한다.
        this.islands.fill(0);
        resetRawIslandRecords(this.islands);
        const fresh = new ChunkMap();
        this.chunks.xLength = fresh.xLength;
        this.chunks.yLength = fresh.yLength;
        this.chunks.mode = 1;
        for (let index = 0; index < this.chunks.entries.length; index += 1) {
            const entry = this.chunks.entries[index];
            const blank = fresh.entries[index];
            entry.island = blank.island;
            entry.side = blank.side;
            entry.record.fill(0);
            entry.ordinal = blank.ordinal;
        }
    }

    // 동시 설치를 거부한 뒤에만 이전 물리를 초기화한다. TYPE/삭제 기록과 배열 주소는 유지한다. (2026-11-11 WB04-E298)
    acquire() {
        if (this.#lease) throw new Error('실제 월드 저장소 중복 대여');
        const use = new SurfaceUse(TOKEN, this);
        this.#freshGeneralInputs();
        this.#lease = use;
        this.#generation += 1;
        return use;
    }

    // 앞선 명시 정리가 끝난 실제 배열을 초기화 없이 대여하며 동시 사용은 같은 관문에서 거부한다. (2026-11-11 WB04-E298)
    acquirePrepared() {
        if (this.#lease) throw new Error('준비된 실제 월드 저장소 중복 대여');
        const use = new SurfaceUse(TOKEN, this);
        this.#lease = use;
        this.#generation += 1;
        return use;
    }

    // 최종 소멸: 장기 process owner 가 있으면 실제 Pool/TYPE 가 살아 있는 동안 최종 소유권을 반납한다. (2026-11-11 WB04-E298)
    dispose() {
        if (this.#processes) this.#processes.dispose();
        this.#processes = null;
        this.#lease = null;
    }
}
