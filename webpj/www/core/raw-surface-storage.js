// Client 의 실제 배열을 Session 보다 오래 보관하고 같은 물리를 두 월드에 중복 설치하지 않는 장기 저장소이다(cpppj `client/RawSurfaceStorage.cpp` + `RawSurfaceWorld.h` 의 RawSurfaceStorage 선언, 10.78 전용).
// 사용: const storage = new RawSurfaceStorage(types, frames, shapes, { source, authority, gameAux }); const lease = storage.acquire(); … lease.release();
//   - 물리: SID 풀(32,768)·공간 해시·spot 65,536BYTE·Graph 기록/스택·집계 3표·섬 3,204BYTE·청크 지도·State SID 목록·사제 owner 9 DWORD·TYPE/프레임/셰이프/코드 배열은 대여마다 교체되지 않는 같은 객체이다.
//   - acquire(): 중복 대여를 먼저 거부한 뒤 일반 설치의 fresh 입력만 호환한다(GameAux 일반 월드 재설정·BoardTarget 실패점·권한 true/true·풀/해시/spot 재초기화(두 번째 세대부터)·사제 owner 0·Graph 전체 0 후 작은 reset·State SID 목록·집계 3표·섬/청크의 fresh 입력).
//     acquirePrepared(): 앞선 명시 정리가 끝난 물리를 초기화 없이 대여하고 같은 관문에서 중복을 거부한다. 반환 `Use.release()` 는 대여만 풀고(C++ ~Use) 물리는 그대로 둔다.
//   - 장기 장치(Client 수명): 표시 진단·상세 owner, 할당 소진 진단, Graph 시계/추적, checking 뷰는 첫 World 전에 한 번 연결하며 World 마다 교체하지 않는다. 주변 바람은 Client 난수를 직접 소비한다.
// C++ 의 `shared_ptr`/주소 동일성은 웹에서 객체 동일성이며, 대여가 "새 값 대입"인 곳은 같은 객체를 제자리에서 초기화해 참조를 유지한다. 웹에는 소멸자가 없으므로 `Use.release()` 와 `dispose()` 가 명시 반납이다.
// E593의 Factory/표시/Unpop·건물·기본 종속 분리, E1813의 Graph/이웃, E1818의 Pop/후처리, E1819의 자산 삭제/통지를 장기 보유한다. Form/Regular/현재 World의 소유권 전환은 남았다.
// E568의 실제 Path 검색기가 장기 거리표/큐도 빌린다. SID 소진의 진단/현재 World 다리 회수는 같은 장기 Pool에 연결한다. 실제 자산의 MakeRawSurfaceStorage는 Client 자산 단위다.
// CD(10.72)의 시작 값/분기는 옮기지 않았다. 이 모듈은 DOM 을 쓰지 않는다. (2026-11-11 WB04-E298: 4-B RawSurfaceStorage 이식)
import { releaseRuntimePin } from './runtime-pin.js';
import { contentDeletionFlags } from './content-deletion-replication.js'; // Native 기본 Form 삭제의 선지급 억제를 같은 패킷에 보존한다.
import { ChunkMap } from '../assets/territory.js';
import { GameAssets } from '../assets/game-assets.js';
import { PriestPlacementAssets } from './priest-placement-assets.js';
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
import { GameRandom } from './random.js';
import { RegularProcess } from './squid-process.js';
import { SquidHash } from './squid-hash.js';
import { SquidOwner, SquidOwnerMode } from './squid-owner.js';
import { SquidDisplay, buildSquidFrameAssertionDetail } from './squid-display.js';
import { SquidPostPop } from './squid-postpop.js';
import { SquidPop } from './squid-pop.js';
import { RAW_POP_RESULT } from './raw-squid-pop-parent.js';
import { SquidFrame } from './squid-frame.js';
import { makeSquidFrameHooks } from './squid-frame-binding.js';
import { SquidFactory } from './squid-factory.js';
import { SquidUnpop } from './squid-unpop.js';
import { RawSquidDestroy, SQUID_DESTROY_EFFECT } from './squid-destroy.js';
import { RawSquidDestroyDispatch } from './raw-squid-destroy-dispatch.js';
import { SquidFormDispatch } from './squid-form-dispatch.js';
import { DependFormHost } from './depend-form-host.js';
import { GumpFormHost } from './gump-form-host.js';
import { ContentFormHost } from './content-form-host.js';
import { SQUID_FORM_VTABLES } from './squid-vtables.js';
import { SquidReward, SquidRewardState } from './squid-reward.js';
import { NativeFortSaveVirtual } from './raw-fort-save-virtual.js';
import { makeAssetOwnerDispatch } from './raw-asset-owner.js';
import { RawBridgeConnect } from './raw-bridge-connect.js';
import { RawIslandPostPop } from './raw-island-post-pop.js';
import { CarrierPostPopState, RawCarrierPostPop, makeCarrierPostPopHooks } from './raw-carrier-post-pop.js';
import { AssetPostPopState } from './raw-asset-post-pop-state.js';
import { RawAssetPostPop, makeAssetPostPopFinder } from './raw-asset-post-pop.js';
import { RawForcefieldPostPop } from './raw-forcefield-lifecycle.js';
import { RawBombPostPop } from './raw-bomb-post-pop.js';
import { RawNuggetPostPop } from './raw-nugget-post-pop.js';
import { RawBuriedPostPop } from './raw-buried-post-pop.js';
import { createDudeSpawnState, RawDudePostPop, makeDudePostPopHooks } from './raw-dude-spawn.js';
import { RawIceTower } from './raw-ice-tower.js';
import { FactoryPostPopTypes, RawFactoryPostPop } from './raw-factory-post-pop.js';
import { ContentLifetimeState, ContentFormLifetime } from './content-form-lifetime.js';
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
import { BombEffectTimerProcess } from './raw-bomb-effect-timer.js';
import { RawPathProcess } from './raw-path-process.js';
import { RawPathData } from './raw-path-data.js';
import { GunAnimationProcess, gunAnimationUsesFirePacket, writeGunAnimationProcessData } from './raw-gun-animation.js';
import { CannonFireProcess } from './raw-cannon-fire.js';
import { ArcherAnimationProcess } from './raw-archer-animation.js';
import { CrossbowAnimationProcess } from './raw-crossbow-animation.js';
import { IceCannonFireProcess } from './raw-ice-cannon-fire.js';
import { DamageablePreDestroyState, RawDamageablePreDestroy, DAMAGEABLE_SOUND } from './raw-damageable-pre-destroy.js';
import { DamageableReleaseState, RawDamageableRelease } from './raw-damageable-release.js';
import { DamageablePostDestroyState, RawDamageablePostDestroy } from './raw-damageable-post-destroy.js';
import { RawCarrierPreDestroy } from './raw-carrier-pre-destroy.js';
import { RawBombPreDestroy } from './raw-bomb-pre-destroy.js';
import { RawFlyerPreDestroy } from './raw-flyer-pre-destroy.js';
import { RawBalloonBody } from './raw-balloon-body.js';
import { RawGeyserLifetime } from './raw-geyser-lifetime.js';
import { RawFenceNeighbors } from './raw-fence-neighbors.js';
import { RawFenceLine } from './raw-fence-line.js';
import { RawFenceMarkerCreate, RawFenceShieldCreate } from './raw-fence-create.js';
import { RawFenceMarkerClear } from './raw-fence-marker-clear.js';
import { RawFenceRebuild } from './raw-fence-rebuild.js';
import { RawFencePostPop } from './raw-fence-post-pop.js';
import { RawFenceLifetime } from './raw-fence-lifetime.js';
import { RawDaisDeletion } from './raw-dais-deletion.js';
import { RawDaisRegular } from './raw-dais-regular.js';
import { RawContainedLookup } from './raw-contained-lookup.js';
import { runSpriteRegular } from './raw-sprite-regular.js';
import { handleHealBurstRegular, handleGravityBurstRegular } from './raw-bomb-heal.js';
import { runNativeGeyserRegular } from './raw-asset-regular.js';
import { RawNuggetRegular } from './raw-nugget-regular.js';
import { RawBuriedRegular } from './raw-buried-regular.js';
import { RawFlare } from './raw-flare.js';
import { RawGunImpact } from './raw-gun-impact.js';
import { RawDiscRegular } from './raw-disc-regular.js';
import { runDecorationRegular } from './raw-decoration-regular.js';
import { RawCarrierRegular } from './raw-carrier-regular.js';
import { RawBombRegular } from './raw-bomb-regular.js';
import { RawCarrierFalling } from './raw-carrier-falling.js';
import { runPriestRegular } from './raw-priest-regular.js';
import { ContentPreviewFields, ContentPreviewProcess, RawContentPreviewProcess } from './raw-content-preview-process.js';
import { RawFrameAdvance } from './raw-frame-advance.js';
import { ManaBoltArrivalState, RawManaBoltArrival } from './raw-mana-bolt-arrival.js';
import { ManaBoltRegularState, RawManaBoltRegular } from './raw-mana-bolt-regular.js';
import { removeAttachedProcesses } from './raw-process-removal.js';
import { readRiftShapeFrame } from './raw-rift-shape-access.js';
import { RawCursorPosition } from './raw-cursor-position.js';
import { RawPriestForcefield } from './raw-priest-forcefield.js';
import { RawPriestPreDestroy } from './raw-priest-pre-destroy.js';
import { RawPriestParticipation } from './raw-priest-participation.js';
import { RawPriestWorldState } from './raw-priest-world-bindings.js';
import { RawSurfaceLifecycle } from './raw-surface-lifecycle.js';
import { RawOutpostLifecycle } from './raw-outpost-lifecycle.js';
import { RawPlayerWorld } from './raw-player-world.js';
import { RawDudeBehavior } from './raw-dude-behavior.js';
import { RawDudeRegular } from './raw-dude-regular.js';
import { RawDudeTask, makeDudeTaskHostHooks } from './raw-dude-task.js';
import { RawWindFlyer } from './raw-wind-flyer.js';
import { typeNumber, typeString } from '../assets/type-table.js';
import { RawSunAviaryProcess, SunAviaryProcess } from './raw-sun-aviary-process.js';
import { RawRainAviaryProcess, RainAviaryProcess } from './raw-rain-aviary-process.js';
import { RawWindAviaryProcess, WindAviaryProcess, findAttachedProcess } from './raw-wind-aviary-process.js';
import { RawForcefieldRegular, ForcefieldRegularState } from './raw-forcefield-lifecycle.js';
import { runRuneRegular, runDaisHandle, runAltarRegular, AltarSacrificeState } from './raw-ritual-regular.js';
import { runVortexRegular, AssetRegularState } from './raw-asset-regular.js';
import { runResidenceRegular, runResidenceDudeSpawn } from './raw-residence-regular.js';
import { runFactoryRegular } from './raw-factory-regular.js';
import { rawPathSurfaceAt } from './raw-path-surface.js';
import { RawBridgeEvents, makeBridgeNeighborHooks } from './raw-bridge-events.js';
import { RawArcSpire } from './raw-arc-spire.js';
import { RawAcidFence, createAcidFenceTypeRoles } from './raw-acid-fence.js';
import { RawAcidZap } from './raw-acid-zap.js';
import { RawFenceRegular } from './raw-fence-regular.js';
import { RawTempleRitual } from './raw-temple-ritual.js';
import { RawSquidFinder } from './raw-squid-finder.js';
import { hasScheduledBridgeFall } from './squid-process.js';
import { scheduleBridgeFallChecked } from './raw-bridge-fall-parent.js';
import { removeStateSidList } from './raw-state-sid-lists.js';

// 아이스 타워 표면 조회용 CRT 정수 변환이다(비유한/signed64 범위 밖은 0). (2026-12-07 WB04-E1818)
function iceCell(value) {
    const wide = Math.fround(value);
    if (!Number.isFinite(wide) || wide < -9223372036854775808 || wide >= 9223372036854775808) return 0;
    return Number(BigInt.asIntN(32, BigInt(Math.trunc(wide))));
}

// 정렬되지 않은 슬롯의 단정도 float 좌표를 읽는다. (2026-12-07 WB04-E1818)
function floatAt(raw, offset) {
    return new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getFloat32(offset, true);
}

// 신전(Vortex) 가상 소유자 재정의 대상인 네 가상 표 주소인지 확인한다. (2026-12-07 WB04-E1818)
function handlesVortexOwnerVtable(raw) {
    const table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
    return table === 0x5196f0 || table === 0x519860 || table === 0x5197a8 || table === 0x519918;
}

// 기존 실제 월드의 SID 풀 크기(다음 대여에서 재확보하지 않음)와 원본 256×256 spot 배열의 바이트 수, 사제 owner 상태 DWORD 수(플레이어 8 + 1)이다. (2026-11-11 WB04-E298)
const POOL_CAPACITY = 32768;
const SPOT_CELLS = 65536;
const PRIEST_OWNER_COUNT = 9;

// 현재 VT의 +5c가 실제 공통 496e70인 16개 표만 payload를 그대로 반환한다. TYPE/장르로 대체하지 않는다. (2026-12-07 WB04-E1824)
const BASE_REGULAR_VTABLES = new Set([0x501dd0, 0x503360, 0x506d98, 0x506e50, 0x506f08, 0x5070c0, 0x5092d0, 0x509388, 0x509b98, 0x50c3b0, 0x50c9f0, 0x50db78, 0x50eb98, 0x512098, 0x512110, 0x512188]);
// 현재 VT의 +5c가 실제 Damageable 44b900인 14개 표다. 파생 전용 본문은 이 부모의 성공 반환으로 가리지 않는다. (2026-12-07 WB04-E1824)
const DAMAGEABLE_REGULAR_VTABLES = new Set([0x501ea0, 0x509930, 0x5099e8, 0x509aa0, 0x50a1e8, 0x50a388, 0x50b6e8, 0x50b7c0, 0x50b888, 0x50b9b8, 0x50bad0, 0x50e940, 0x50ea08, 0x50ead0]);
// 보호 PE 의 실제 +5c=42a750 인 Carrier 직접 6VT(골렘·벌룬 등)이다. 클라우드 플로터(0x504198)와 사제(0x50f210)는 각자 전용 정기를 거쳐 같은 Carrier 부모로 들어간다. (2026-12-08 WB04-E1827)
const CARRIER_REGULAR_VTABLES = new Set([0x503d80, 0x503e50, 0x503f20, 0x503ff0, 0x5040c0, 0x50e568]);
// 보호 PE 의 실제 +5c=41e6a0 인 주문(Bomb) 16VT 이다. 각각의 자격/효과가 연결된 표만 장기 Bomb 정기로 분배한다. (2026-12-08 WB04-E1828)
const BOMB_REGULAR_VTABLES = new Set([0x503188, 0x5026a0, 0x502778, 0x502840, 0x502908, 0x502b70, 0x5029d0, 0x502aa8, 0x5030c0, 0x502448, 0x502370, 0x502510, 0x5025d8, 0x502e68, 0x502f30, 0x502ff8]);
// 보호 PE 의 실제 의식 4VT(룬·제단·보호막·다이스)이다. 같은 장기 의식 부모로 분배한다. (2026-12-08 WB04-E1830)
// 보호 PE 의 실제 거주 구역(Residence) 1VT이다. 같은 장기 거주 부모로 분배한다. (2026-12-08 WB04-E1831)
const RESIDENCE_REGULAR_VTABLES = new Set([0x50f540]);
// 보호 PE 의 실제 Factory 2VT(워크샾·아웃포스트)이다. 같은 장기 Factory 부모로 분배한다. (2026-12-08 WB04-E1831)
const FACTORY_REGULAR_VTABLES = new Set([0x509148, 0x509210]);
// 보호 PE 의 실제 Player 1VT다. 같은 장기 Player 전역/Host로 분배한다. (2026-12-08 WB04-E1831)
const PLAYER_REGULAR_VTABLES = new Set([0x50ee08]);
// 보호 PE 의 실제 다리 1VT다. 같은 장기 다리 본문으로 분배한다. (2026-12-08 WB04-E1832)
const BRIDGE_REGULAR_VTABLES = new Set([0x5034c8]);
// 보호 PE 의 실제 아크 1VT다. 같은 장기 아크 본문으로 분배한다. (2026-12-08 WB04-E1832)
const ARC_REGULAR_VTABLES = new Set([0x50e668]);
// 보호 PE 의 실제 애시드 1VT다. 같은 장기 애시드 본문으로 분배한다. (2026-12-08 WB04-E1832)
const ACID_REGULAR_VTABLES = new Set([0x50e738]);
// 보호 PE 의 실제 아이스 1VT다. 같은 장기 아이스 본문으로 분배한다. (2026-12-08 WB04-E1832)
const ICE_REGULAR_VTABLES = new Set([0x50e888]);
// 보호 PE 의 실제 펜스 1VT다. 같은 장기 펜스 본문으로 분배한다. (2026-12-08 WB04-E1832)
const FENCE_REGULAR_VTABLES = new Set([0x509470]);
const RITUAL_REGULAR_VTABLES = new Set([0x5075d8, 0x5076b8, 0x507770, 0x507950]);
// 보호 PE 의 실제 신전 4VT이다. 공통 4dc220/thunk 를 같은 장기 현재 본문에 분배한다. (2026-12-08 WB04-E1830)
const VORTEX_REGULAR_VTABLES = new Set([0x5196f0, 0x5197a8, 0x519860, 0x519918]);
// C++ Native Session이 현재 World에서도 장기 본문으로 직접 보내는 21개 가상 표다. 나머지 정기는 기존 Session 분배를 사용한다.
const NATIVE_SESSION_REGULAR_VTABLES = new Set([...VORTEX_REGULAR_VTABLES, ...RITUAL_REGULAR_VTABLES, ...RESIDENCE_REGULAR_VTABLES, ...FACTORY_REGULAR_VTABLES, ...PLAYER_REGULAR_VTABLES,
    0x50a050, 0x50e668, 0x50e738, 0x50f210, 0x508cc8, 0x509758, 0x50b570, 0x50a820, 0x50a8e8]);

// 증빙 객체를 이 모듈 밖에서 만들지 못하게 하는 비공개 표식이다(C++ 의 private Use 생성자). (2026-11-11 WB04-E298)
const TOKEN = Symbol('RawSurfaceStorage lease');

// 대여 중에는 두 번째 월드가 같은 풀을 초기화하지 못하게 한다. 반납(release)은 월드의 모든 모듈을 반납한 뒤 대여만 해제하며 Kernel 을 정리하지 않는다(멱등). (2026-11-11 WB04-E298)
export class SurfaceUse {
    // 반납하면 null 이 되는 대여 소유 저장소이다.
    #storage;

    // 발급 토큰을 확인하고 대여 대상 저장소를 보관한다.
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
    // 같은 Process Host와 공통/다리 가상 삭제를 묶는 장기 Form 분배기이며 첫 사용에 한 번만 만든다. (2026-12-07 WB04-E1820)
    #processForms = null;
    // 같은 Pool/공장/가상 삭제를 World 밖에서도 쓰는 장기 감시 본체이며 첫 사용에 한 번만 만든다. (2026-12-07 WB04-E1821)
    #dependForms = null;
    // 같은 공장/현재 Gump TYPE/가상 삭제와 실제 UI 등록표를 쓰는 장기 UI 본체이며 첫 사용에 한 번만 만든다. (2026-12-07 WB04-E1822)
    #gumpForms = null;
    // 같은 공장/현재 TYPE/공통 깊이와 현재 가상50을 쓰는 장기 내용물 정렬 본체와 삭제 수명이며 첫 사용에 한 번만 만든다. (2026-12-07 WB04-E1823)
    #contentForms = null;
    #contentLifetime = null;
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
    // 같은 Native Source에서 한 번 구성하는 장기 배치 자산이며 World 대여와 무관하게 유지한다.
    #placementAssets = null;
    #lease = null;
    #generation = 0;
    // 같은 물리에서 지연 생성하는 장기 공장·표시·공간/종속 해제·건물·소유자·프레임·Pop·연결·표면 실행기다. (2026-12-07 WB04-E1818: 전용 Pop/Frame/Owner/연결/표면 및 자원 후처리 소유 추가)
    #factory = null;
    #display = null;
    #unpop = null;
    #pop = null;
    #frame = null;
    #owner = null;
    #connections = null;
    #surface = null;
    #containedUnpop = null;
    #building = null;
    // 장기 자원 후처리의 실제 Client 장치와 파생 상태/본문이다. (2026-12-07 WB04-E1818)
    #resourceDevices = null;
    #resourceCarrierState = new CarrierPostPopState();
    #resourceCarrier = null;
    #resourceAssetState = new AssetPostPopState();
    #dudePostPopState = null;
    #dudePostPop = null;
    #bombPostPop = null;
    #resourceFactoryPostPop = null;
    #resourceGeyser = null;
    #resourceForcefield = null;
    #resourceNugget = null;
    #resourceRegular = null;
    #buriedRandom = null;
    #buriedChoose = null;
    #buriedPostPop = null;
    #buriedRegular = null;
    // 장기 너겟 Regular 본체이며 PostPop 의 `#resourceNugget` 과 별개로 첫 사건에서 구성한다. (2026-12-08 WB04-E1825)
    #resourceNuggetRegular = null;
    // 장기 시각 효과(플레어·마나 볼트)의 현재 Client 장치와 본문, 미부착 Regular 확보 메모리이다. (2026-12-08 WB04-E1826)
    #flareDevices = null;
    #flare = null;
    #flareReservation = null;
    #manaDevices = null;
    #manaState = new ManaBoltRegularState();
    #manaArrivalState = new ManaBoltArrivalState();
    #manaArrival = null;
    #manaRegular = null;
    #manaReservation = null;
    #iceTowerTypes = null;
    #iceTower = null;
    #regionChanged = null;
    #vortexOwner = null;
    // 장기 자산 삭제/수명/통지의 실제 Client 장치와 파생 본문이다. (2026-12-07 WB04-E1819)
    #vortexPre = null;
    // 현재 finder/허용 genus 소유자와 Client 삭제 효과 함수들이다.
    #damageableDevices = null;
    // 같은 현재 물리의 종속 해방·전처리·후처리 실행기다.
    #damageableRelease = null;
    #damageablePre = null;
    #damageablePost = null;
    // Carrier 내용물 발견 뒤 호출하는 실제 보충 장치다.
    #carrierReplenishment = null;
    // Carrier·Bomb·Flyer·간헐천·벌룬의 고유 삭제 본문이다.
    #carrierPre = null;
    #bombPre = null;
    #flyerPre = null;
    #geyserLifetime = null;
    #balloonBody = null;
    // Carrier 정기(42a750)·시전 시간 표·내용물 미리보기 타이머의 장기 본문과 미부착 확보 객체다. (2026-12-08 WB04-E1827)
    #carrierRegular = null;
    #bombCastTimes = null;
    // Dude 장기 정기/부모/작업 본문과 현재 이동 Runtime 대여이다. 순수 지면/task는 장기 저장소를 공유하고 큰 이동만 현재 Runtime을 빌린다. (2026-12-08 WB04-E1829)
    #dudeRegular = null;
    #dudeBehavior = null;
    #dudeTask = null;
    // 더스트 데빌(Wind) 장기 정기 본문과 현재 음향 장부·큰 공격 후단 대여이다. (2026-12-08 WB04-E1829)
    #windFlyer = null;
    #soundTypeFrames = null;
    #soundFrame = 0;
    #activeSounds = null;
    #attackSoundNames = null;
    #attackSound = null;
    // 의식(룬·다이스·제단·보호막) 장기 정기 본문과 현재 의식 Runtime 대여·공유 예약·제단 상태이다. (2026-12-08 WB04-E1830)
    #ritualReservation = null;
    #altarState = null;
    #forcefieldRegular = null;
    // 신전(Vortex) 장기 정기 상태와 현재 신전 장치/Runtime 대여이다. (2026-12-08 WB04-E1830)
    #vortexState = null;
    #vortexDevices = null;
    // 거주 구역(Residence) 장기 정기 본문의 현재 지형/테마 장치와 장식 조사 최대 횟수이다. (2026-12-08 WB04-E1831)
    #residenceTerrain = null;
    #residenceTheme = null;
    #residenceMaximumScan = 0;
    // Player 장기 정기 본문의 현재 전역과 실제 Regular 확보 메모리이다. (2026-12-08 WB04-E1831)
    #playerRegularState = null;
    #playerRegularReservation = null;
    // 다리·아크·애시드·펜스 장기 정기 본문과 공격 정기 확보 메모리이다. (2026-12-08 WB04-E1832)
    #bridgeEvents = null;
    #arcSpire = null;
    arcLink = null; // 이어진 두 아크 스파이어의 { range, damage } 배율 함수이다. 실제 게임의 전류는 이 저장소의 정기가 내므로 21차 캠페인이 세션과 함께 여기에도 연결하고, 떠날 때 null 로 되돌린다. (2026-12-30 E3080)
    #acidFence = null;
    #attackReservation = null;
    #fenceRegular = null;
    // Bomb 정기(41e6a0)의 장기 본문, 현재 권한/소유자/패킷 헤더 상태, 확보한 400바이트 검색 배열 더미다. (2026-12-08 WB04-E1828)
    #bombRegular = null;
    #bombState = null;
    #bombSearchMemory = [];
    #bombSpawns = null;
    #bombSpawnsLoaded = false;
    // 현재 TYPE의 spawns를 최초 로드 뒤 같은 저장소에 유지하여 Session별 속성 사본을 만들지 않는다. (2026-12-09 WB04-E1837)
    #contentPreviewLogic = null;
    #pendingContentPreview = null;
    // 현재 동맹 조회와 같은 펜스 공간/표식/차폐막/재생성/수명 실행기다.
    #fenceAlliances = null;
    #fenceNeighbors = null;
    #fenceLine = null;
    #fenceMarkerCreate = null;
    #fenceShieldCreate = null;
    #fenceMarkerClear = null;
    #fenceRebuild = null;
    #fencePostPop = null;
    #fenceLifetime = null;
    // 실제 희생 완료 함수와 제단/다이스 삭제 본문이다.
    #daisFinish = null;
    #daisDeletion = null;
    // 사제 목록/소유자 상태와 보호막·참여·삭제 본문이다.
    #priestState = null;
    #priestForcefield = null;
    #priestParticipation = null;
    #priestPre = null;
    // 현재 Player 기록 접근자와 최초 결합 여부, 제단 자동 해방이 읽는 장기 동맹 81DWORD 표이다. (2026-12-08 WB04-E1830: 동맹 표 추가)
    #playerRecordsRead = null;
    #playerRecordsBound = false;
    #playerAllianceTable = null;
    // 현재 표면 효과 Runtime의 약한 대여와 장기 수명 본문이다.
    #surfaceLifetimeRuntime = null;
    #surfaceLifetime = null;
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
        // 독립 기존 깊이만 fallback 으로 보존하고 실제 Client 는 공유 깊이/저장 게임 owner 를 읽는다. (2026-12-07 WB04-E1818)
        const islandState = {
            loadingDepthValue: 1,
            ownerPropagationSuppressed: false,
            sharedSavedGame: null,
            sharedLoadingDepth: null,
            get loadingDepth() { return islandState.sharedLoadingDepth ? (islandState.sharedLoadingDepth.value >>> 0) : (islandState.loadingDepthValue >>> 0); },
            set loadingDepth(value) { islandState.loadingDepthValue = value >>> 0; },
            savedGame() { return Boolean(islandState.sharedSavedGame ? islandState.sharedSavedGame.value : islandState.ownerPropagationSuppressed); },
        };
        this.islandPostPopState = islandState;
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

    // 저장소의 현재 대여(lease) 값을 설정한다.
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

    // Client 공유 전역의 간헐천 TYPE 번호를 설정한다.
    set geyserType(value) {
        this.#gameAux.geyserType = value;
    }

    // Client 자산 정체성이다(독립 raw 검사에서는 null). (2026-11-11 WB04-E298)
    get source() {
        return this.#source;
    }

    // 실제 Native Source의 프레임·핫스폿·기하를 빌린다. 실패한 구성은 보관하지 않으며 World/대여/난수를 건드리지 않는다.
    get placementAssets() {
        if (!this.usesNativeTransmissionDevices() || !(this.#source instanceof GameAssets)) throw new TypeError('Native 배치 자산의 실제 장기 Source 누락');
        if (!this.#placementAssets) {
            const assets = new PriestPlacementAssets(this.#source.typeTable, this.#source.shapes, this.#source.loadedTypeRecords);
            assets.geometry.decoderDiagnostics = { checking: () => this.checking(), assertion: (expression, file, line) => this.assertDisplay(expression, file, line) };
            this.#placementAssets = assets;
        }
        return this.#placementAssets;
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

    // 실제 Client의 현재 005c85d4 { value } owner를 첫 World 전부터 빌리며 게임 값은 쓰지 않는다. (2026-12-07 WB04-E1818)
    bindSavedGame(savedGame) {
        if (!savedGame || typeof savedGame !== 'object' || !('value' in savedGame)) {
            throw new TypeError('표면 저장 게임 상태는 { value } owner 여야 합니다.');
        }
        this.islandPostPopState.sharedSavedGame = savedGame;
    }

    // 공통 장부와 실제 표면/섬 접두·장기 자원 후처리를 결합한 장기 PostPop 실행기다. (2026-12-07 WB04-E1818)
    get postPop() {
        if (!this.#postPop) {
            const post = new SquidPostPop(this.pool, this.types, this.postPopState, this.graphRuntime, (sid) => this.connections.connect(sid));
            if (this.pool.edition === 'patch1078') {
                post.bindCurrentTypes(this.types);
                if (this.#source) post.bindLoadedCosts(this.#loadedCostView());
            }
            if (this.#postPopDevices?.aiNotice && this.pool.edition === 'patch1078') {
                post.bindDefaultPatchDevices(this.#postPopDevices);
                post.bindDefaultResourcePostPop((sid, flags) => this.#defaultResourcePostPop(sid, flags));
            }
            post.bindManaDiagnostics({ checking: () => this.checking(), assertion: (expression, file, line) => this.assertDisplay(expression, file, line) });
            post.setIslandPrefix((sid, flags) => this.connections.islandPostPopPrefix(sid, flags));
            post.setSurfacePrefix((sid, flags) => this.surface.prefix(sid, flags));
            this.#postPop = post;
        }
        return this.#postPop;
    }

    // 첫 자원 파생 앞에 실제 장기 Client 장치만 값으로 보관하며 난수/생성/대여는 실행하지 않는다. (2026-12-07 WB04-E1818)
    bindResourceDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || this.#resourceDevices?.random || this.#resourceCarrier ||
            typeof devices?.random !== 'function' || typeof devices.carrierCheck !== 'function' ||
            typeof devices.geyserRegistration !== 'function' || typeof devices.damageableRegular !== 'function' ||
            typeof devices.startConstruction !== 'function' || typeof devices.destroy !== 'function') {
            throw new TypeError('장기자원PostPop의실제최초Client장치계약');
        }
        this.#resourceDevices = {
            random: devices.random,
            carrierCheck: devices.carrierCheck,
            geyserRegistration: devices.geyserRegistration,
            damageableRegular: devices.damageableRegular,
            startConstruction: devices.startConstruction,
            destroy: devices.destroy,
            carrierRegular: typeof devices.carrierRegular === 'function' ? devices.carrierRegular : null,
        };
    }

    // 같은 물리/현재 전역의 장기 직접 Carrier/Damageable 후처리 부모다. (2026-12-07 WB04-E1818)
    get resourceCarrierPostPop() {
        if (!this.#resourceCarrier) {
            if (!this.#serializationGlobals) throw new Error('장기자원후처리의실제Template로딩owner미연결');
            this.#resourceCarrierState.sharedBoss = () => this.#authority.boss;
            this.#resourceCarrierState.sharedLoadingDepth = () => this.loadingDepth;
            this.#resourceCarrierState.sharedGeyserType = () => this.#gameAux.geyserType;
            const hooks = makeCarrierPostPopHooks(
                this.pool,
                this.postPop,
                (sid) => {
                    const check = this.#resourceDevices?.carrierCheck;
                    if (typeof check !== 'function') throw new Error('장기Carrier의현재가상확인미연결');
                    check(sid);
                },
                (x, y, owner) => this.surface.setSupportOwner(x, y, owner),
            );
            const carrier = new RawCarrierPostPop(this.pool, this.types, this.#resourceCarrierState, hooks);
            carrier.bindCurrentTypes(this.types);
            this.#resourceCarrier = carrier;
        }
        return this.#resourceCarrier;
    }

    // 오벨리스크의 같은 게임 난수/보상 선택 owner 를 처음 한 번만 결합한다. (2026-12-07 WB04-E1818)
    bindBuriedResource(random, choose) {
        if (!this.usesNativeTransmissionDevices() || !(random instanceof GameRandom) || typeof choose !== 'function' ||
            this.#buriedRandom || this.#buriedPostPop || this.#buriedRegular) {
            throw new TypeError('장기 오벨리스크의 실제 최초 난수/보상 owner 필요');
        }
        this.#buriedRandom = random;
        this.#buriedChoose = choose;
    }

    // 장기 현재 boss/로딩/Bridge TYPE 및 예약과 연결한 오벨리스크 후처리다. (2026-12-07 WB04-E1818)
    get buriedPostPop() {
        if (!this.#serializationGlobals) throw new Error('오벨리스크의 실제 장기 로딩 owner 미결합');
        if (!this.#buriedPostPop) {
            this.#buriedPostPop = new RawBuriedPostPop(
                this.pool,
                () => this.#authority.boss,
                () => this.loadingDepth,
                {
                    chooseType: (value) => {
                        const choose = this.#buriedChoose;
                        if (typeof choose !== 'function') throw new Error('오벨리스크의 실제 현재 보상 선택 미결합');
                        return choose(value);
                    },
                    reserveRegular: () => this.#allocateResourceRegular(),
                    addRegular: (sid, event, payload) => this.#constructResourceRegular(sid, event, payload),
                    validateBase: (sid, flags, projected) => this.postPop.validateBase(sid, flags, projected),
                    base: (sid, flags) => this.postPop.postPopBase(sid, flags),
                    notifySurface: (sid) => this.building.notifySurface(sid),
                },
                () => this.links.bridgeType,
            );
        }
        return this.#buriedPostPop;
    }

    // 장기 Regular 부착 앞단의 단일 예약 슬롯 확보와 생성이다. (2026-12-07 WB04-E1818)
    #allocateResourceRegular() {
        if (this.#resourceRegular) throw new Error('장기자원Regular의확보메모리중복');
        this.#resourceRegular = new RegularProcess(0, 0);
        return true;
    }

    // 미리 확보해 둔 자원 Regular 객체를 꺼내 사건과 값으로 초기화한다.
    #constructResourceRegular(sid, event, payload) {
        if (!this.#resourceRegular) throw new Error('장기자원Regular의실제확보메모리누락');
        const reserved = this.#resourceRegular;
        this.#resourceRegular = null;
        reserved.initializeDetached(event, payload);
        const attached = this.processes.host.attachRegular(reserved, sid);
        if (attached) attached.resetTask(event, this.processes.state.now);
    }

    // 장기 Geyser·Generator·장식 Gun·Arc·Acid 가 공유하는 자산 전용 후처리다. (2026-12-07 WB04-E1818)
    get resourceAssetPostPop() {
        if (!this.#resourceGeyser) {
            this.#resourceAssetState.sharedGeysers = this.sidLists.geysers;
            this.#resourceAssetState.currentBridgeType = () => this.links.bridgeType;
            this.#resourceAssetState.currentIslandType = () => this.links.islandType;
            this.#resourceAssetState.currentStalagType = () => this.links.stalagType;
            this.#resourceGeyser = new RawAssetPostPop(
                this.pool,
                this.types,
                this.postPop,
                this.resourceCarrierPostPop,
                this.#resourceAssetState,
                {
                    reserveRegular: () => this.#allocateResourceRegular(),
                    addRegular: (parent, event, payload) => this.#constructResourceRegular(parent, event, payload),
                    geyserRegistration: (parent, operation) => {
                        const registration = this.#resourceDevices?.geyserRegistration;
                        if (typeof registration !== 'function') throw new Error('장기간헐천의현재PlayerAI등록미연결');
                        registration(parent, operation);
                    },
                    notifySurface: (parent) => this.building.notifySurface(parent),
                    unpop: (parent, value) => this.unpopAsset(parent, value),
                    repop: (parent, value) => this.repopAsset(parent, value),
                    visitAtPosition: makeAssetPostPopFinder(this.pool, this.hash, this.types, true),
                },
            );
        }
        return this.#resourceGeyser;
    }

    // 보호막의 두 독립 예약을 장기 Host 로 연결하는 접두다. (2026-12-07 WB04-E1818)
    get forcefieldPostPop() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') {
            throw new Error('보호막 최초 후처리의 실제 PATCH 장치 미연결');
        }
        if (!this.#resourceForcefield) {
            this.#resourceForcefield = new RawForcefieldPostPop(this.pool, {
                reserveRegular: () => this.#allocateResourceRegular(),
                addRegular: (sid, event, payload) => this.#constructResourceRegular(sid, event, payload),
            });
        }
        return this.#resourceForcefield;
    }

    // 세 주문 효과의 중복 검사·난수 소비·예약 접두다. (2026-12-07 WB04-E1818)
    get bombPostPop() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') {
            throw new Error('주문 최초 후처리의 실제 PATCH 장치 미연결');
        }
        if (!this.#bombPostPop) {
            const random = this.#resourceDevices?.random;
            if (typeof random !== 'function') throw new Error('주문 최초 후처리의 같은 게임 난수 미연결');
            this.#bombPostPop = new RawBombPostPop(this.pool, random(), {
                hasRegular: (parent, event) => this.processes.host.findEvent(parent, event) !== null,
                reserveRegular: () => this.#allocateResourceRegular(),
                addRegular: (parent, event, delay) => this.#constructResourceRegular(parent, event, delay),
            });
        }
        return this.#bombPostPop;
    }

    // Dude 최초 QA/population/I 프레임과 공통 후처리를 Session 없이 제공한다. (2026-12-07 WB04-E1818)
    get dudePostPop() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') {
            throw new Error('Dude 최초 후처리의 실제 PATCH 장치 미연결');
        }
        if (!this.#dudePostPop) {
            if (!this.#dudePostPopState) this.#dudePostPopState = createDudeSpawnState(this.sidLists.dudes);
            const hooks = makeDudePostPopHooks(this.pool, this.frame, this.postPop);
            hooks.notifySurface = (parent) => this.building.notifySurface(parent);
            this.#dudePostPop = new RawDudePostPop(this.pool, this.frames, this.#dudePostPopState, hooks, () => this.links.bridgeType);
        }
        return this.#dudePostPop;
    }

    // 현재 완성형/성장형/noIsland TYPE 주소를 초기화 없이 빌리는 view 다. (2026-12-07 WB04-E1818)
    iceTowerGlobals() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 아이스의 실제 Native 전역 미결합');
        if (!this.#iceTowerTypes) {
            const aux = this.#gameAux;
            const links = this.links;
            this.#iceTowerTypes = {
                get ice() { return aux.rainBlockerType; },
                get growing() { return aux.growingRainBlockerType; },
                get noIsland() { return links.noIslandType; },
            };
        }
        return this.#iceTowerTypes;
    }

    // 성장형 아이스 타워의 최초 예약·후처리를 장기 Host/공통 부모에 연결한다. (2026-12-07 WB04-E1818)
    get iceTower() {
        if (!this.#iceTower) {
            const hooks = {
                reserveRegular: () => this.#allocateResourceRegular(),
                regular: (parent, event, period) => this.#constructResourceRegular(parent, event, period),
                basePop: (parent, flags) => this.postPop.postPopBase(parent, flags),
                grid: (x, y) => {
                    const cx = iceCell(x);
                    const cy = iceCell(y);
                    return cx < 0 || cy < 0 || cx > 255 || cy > 255 ? 0 : this.hash.cell(0, cx, cy);
                },
                genusAt: (x, y, genus) => this.damageablePost.genusAt(x, y, genus),
                create: (type, flags) => this.createAsset(type, flags),
                unpop: (parent, flags) => this.unpopAsset(parent, flags),
                word: (parent, value) => {
                    const raw = this.pool.allocated(parent);
                    raw[12] = value & 0xff;
                    raw[13] = (value >>> 8) & 0xff;
                    if (raw[10] === this.links.bridgeType) this.building.notifySurface(parent);
                },
                owner: (parent, owner) => this.setAssetOwner(parent, owner),
                pop: (parent, x, y, flags) => { this.popAsset(parent, x, y, flags); },
                destroy: (parent, flags) => { this.destroyAsset(parent, flags); },
                dropIsland: (x, y, flags, owner) => {
                    if (!this.#damageableDevices?.finder) throw new Error('아이스 타워 장기 Damageable 장치 미연결');
                    this.#damageableDevices.dropIsland(x, y, flags, owner);
                },
                damageablePost: (sid, flags) => { this.damageablePost.postDestroy(sid, flags); },
                basePost: (parent, flags) => this.commonDeletion.postDestroy(parent, flags),
                setFrame: (parent, frame, flags) => this.frame.set(parent, frame, flags),
            };
            this.#iceTower = new RawIceTower(
                this.pool,
                this.frames,
                this.iceTowerGlobals(),
                () => this.#authority.server,
                () => this.#authority.boss,
                () => this.loadingDepth,
                hooks,
            );
        }
        return this.#iceTower;
    }

    // 현재 목록/TYPE/역할과 장기 예약·공통 후처리를 공유하는 Factory/아웃포스트 본체다. (2026-12-07 WB04-E1818)
    get factoryPostPop() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Factory 후처리의 실제 Native 장치 미연결');
        if (!this.#resourceFactoryPostPop) {
            this.#resourceAssetState.sharedAuthority = this.#authority;
            this.#resourceAssetState.sharedResidences = this.sidLists.residences;
            this.#resourceAssetState.sharedOutposts = this.sidLists.outposts;
            const roles = new FactoryPostPopTypes();
            roles.currentFirstTimer = () => this.#gameAux.firstTimerFactoryType;
            roles.currentSecondTimer = () => this.#gameAux.secondTimerFactoryType;
            roles.currentFixedFrame = () => this.#gameAux.outpostType;
            const hooks = {
                reserveRegular: () => this.#allocateResourceRegular(),
                addRegular: (parent, event, payload) => this.#constructResourceRegular(parent, event, payload),
                setFrame: (parent, value, flags) => this.frame.set(parent, value, flags),
                virtualCount: (parent) => this.fortSaveVirtual.level(parent),
                updateState: (parent) => this.display.update(this.pool.slot(parent)),
                regionOwnership: (x, y) => {
                    const current = this.#regionChanged;
                    if (typeof current !== 'function') throw new Error('Factory 후처리의 같은 실제 영역 owner 미연결');
                    current(x, y);
                },
                warnDuplicate: (_sid, x, y) => this.traceGraph(4, `WARNING!  Extra workshop destroyed at (${x | 0},${y | 0})\n`),
                destroy: (parent, flags) => this.destroyAsset(parent, flags),
            };
            this.#resourceFactoryPostPop = new RawFactoryPostPop(
                this.pool,
                this.hash,
                this.types,
                this.frames,
                this.postPop,
                this.resourceCarrierPostPop,
                this.#resourceAssetState,
                hooks,
                roles,
            );
        }
        return this.#resourceFactoryPostPop;
    }

    // 같은 Host/난수/확보 메모리의 장기 너겟 후처리다. (2026-12-07 WB04-E1818)
    #getResourceNugget() {
        if (!this.#resourceNugget) {
            this.#resourceNugget = new RawNuggetPostPop(this.pool, {
                hasRegular: (parent, event) => this.processes.host.findEvent(parent, event) !== null,
                allocate: () => this.#allocateResourceRegular(),
                random: (low, high) => {
                    const read = this.#resourceDevices?.random;
                    if (typeof read !== 'function') throw new Error('장기너겟의실제게임난수미연결');
                    return Math.fround(read().next(65536) * (1.0 / 65536.0) * Math.abs(Math.fround(high) - Math.fround(low)) + Math.fround(low));
                },
                construct: (parent, event, payload) => this.#constructResourceRegular(parent, event, payload),
                damageable: (parent, value) => this.resourceCarrierPostPop.damageablePostPop(parent, value),
            });
        }
        return this.#resourceNugget;
    }

    // 보호 PE 의 실제 현재 +20 VT 만 선택하고 미복원 전용 몸체를 base 성공으로 넘기지 않는다. (2026-12-07 WB04-E1818)
    #defaultResourcePostPop(sid, flags) {
        const raw = this.pool.slot(sid);
        const table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
        if (table === 0x509148 || table === 0x509210) { this.factoryPostPop.postPop(sid, flags); return; }
        if (table === 0x503d80 || table === 0x503e50 || table === 0x50e568) { this.resourceCarrierPostPop.postPop(sid, flags); return; }
        if (table === 0x5040c0 || table === 0x504198) { this.balloonBody.postPop(sid, flags); return; }
        if (table === 0x50a820 || table === 0x50a8e8) { this.resourceCarrierPostPop.damageablePostPop(sid, flags); return; }
        if (table === 0x50a748) { this.buriedPostPop.postPop(sid, flags); return; }
        if (table === 0x50e888) { this.iceTower.postPop(sid, flags); return; }
        if (table === 0x509470) { this.fencePostPop.postPop(sid, flags); return; }
        if (table === 0x50dc30) { this.#getResourceNugget().postPop(sid, flags); return; }
        if (table === 0x508cc8) { this.dudePostPop.postPop(sid, flags); return; }
        if (table === 0x502c38 || table === 0x502cf0 || table === 0x502db0) { this.bombPostPop.prefix(sid, flags); this.postPop.postPopBase(sid, flags); return; }
        if (table === 0x50f540 && !(flags & 1)) { this.postPop.postPopBase(sid, flags); return; }
        if (table === 0x50da88) { this.resourceAssetPostPop.geyserPostPop(sid, flags); return; }
        if (table === 0x501ea0 || table === 0x50b570 || table === 0x50e668 || table === 0x50e738) { this.resourceAssetPostPop.postPop(sid, flags); return; }
        if (table === 0x507770) { this.forcefieldPostPop.prefix(sid, flags); this.postPop.postPopBase(sid, flags); return; }
        throw new Error('World없는현재VT의전용자원PostPop몸체미설치');
    }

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

    // 첫 메뉴 전에 같은 장기 신전/영역 장치를 결합한다(소유권 74·신전 삭제·지역 투표). (2026-12-07 WB04-E1819)
    bindRegionLifecycle(vortexOwner, vortexPre, regionChanged) {
        if (!this.usesNativeTransmissionDevices() || this.#lease || this.#vortexOwner || this.#vortexPre || this.#regionChanged ||
            typeof vortexOwner !== 'function' || typeof vortexPre !== 'function' || typeof regionChanged !== 'function') {
            throw new TypeError('장기 영역/신전 삭제의 실제 Native 최초 장치 계약');
        }
        this.#vortexOwner = vortexOwner;
        this.#vortexPre = vortexPre;
        this.#regionChanged = regionChanged;
    }

    // 첫 메뉴/객체 전에 실제 Damageable 해방/전/후처리 장치를 결합한다. (2026-12-07 WB04-E1819)
    bindDamageableDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || !this.#deletionDevices?.unitLost || this.#lease || this.#damageableDevices?.finder ||
            this.#damageableRelease || this.#damageablePre || this.#damageablePost || this.#carrierPre || this.#bombPre ||
            !(devices?.finder instanceof Object) || !('currentBoss' in devices.finder) ||
            !devices?.allowedGenus || typeof devices.allowedGenus !== 'object' || !('value' in devices.allowedGenus) ||
            ['collapse', 'explosion', 'sound', 'spawnPriest', 'dropDude', 'dropIsland'].some(name => typeof devices[name] !== 'function')) {
            throw new TypeError('장기 Damageable의 실제 Native 최초 Client 장치 계약');
        }
        this.#damageableDevices = {
            finder: devices.finder,
            allowedGenus: devices.allowedGenus,
            collapse: devices.collapse,
            explosion: devices.explosion,
            sound: devices.sound,
            spawnPriest: devices.spawnPriest,
            dropDude: devices.dropDude,
            dropIsland: devices.dropIsland,
        };
    }

    // 실제 Carrier 내용물 발견 시 보충 콜백만 한 번 결합한다. (2026-12-07 WB04-E1819)
    bindCarrierReplenishment(replenish) {
        if (!this.usesNativeTransmissionDevices() || this.#lease || this.#carrierPre || this.#carrierReplenishment || typeof replenish !== 'function') {
            throw new TypeError('장기 Carrier 보충의 실제 Native 최초 장치 계약');
        }
        this.#carrierReplenishment = replenish;
    }

    // 첫 메뉴/펜스 전에 현재 동맹 행렬 읽기 함수를 결합한다. (2026-12-07 WB04-E1819)
    bindFenceAlliances(read) {
        if (!this.usesNativeTransmissionDevices() || this.#lease || this.#fenceAlliances || typeof read !== 'function') {
            throw new TypeError('장기 펜스 동맹의 실제 Native 최초 장치 계약');
        }
        this.#fenceAlliances = read;
    }

    // 첫 다이스24 완료 전의 실제 Client 완료 장치를 결합한다. (2026-12-07 WB04-E1819)
    bindDaisFinish(finish) {
        if (!this.usesNativeTransmissionDevices() || this.#lease || this.#daisFinish || typeof finish !== 'function') {
            throw new TypeError('장기 다이스 희생 완료의 실제 Native 최초 장치 계약');
        }
        this.#daisFinish = finish;
    }

    // 실제 Player 9기록(9×0xb4) 소유자/읽기 함수를 첫 소비 전에 결합한다. 동맹 81DWORD 표를 함께 주면 제단 자동 해방의 현재 동맹 조회에 쓴다. (2026-12-07 WB04-E1819, 2026-12-08 WB04-E1830: 동맹 표 확장)
    bindPlayerRecords(records, alliances = null) {
        if (!this.usesNativeTransmissionDevices() || this.#lease || this.#playerRecordsBound) {
            throw new TypeError('장기 Player 기록의 실제 Native 최초 장치 계약');
        }
        if (records instanceof Uint8Array) {
            if (records.length !== 9 * 0xb4) throw new RangeError('장기 Player 9기록 크기 오류');
            this.#playerRecordsRead = () => ({ records });
        } else if (typeof records === 'function') {
            this.#playerRecordsRead = () => {
                const value = records();
                return value instanceof Uint8Array ? { records: value } : value;
            };
        } else if (records && typeof records.records === 'function') {
            this.#playerRecordsRead = () => ({ records: records.records() });
        } else {
            throw new TypeError('장기 Player 기록의 실제 Native 최초 장치 계약');
        }
        if (alliances !== null) {
            if (!(alliances instanceof Uint32Array) || alliances.length !== 81) throw new TypeError('장기 Player 동맹 81DWORD 계약');
            this.#playerAllianceTable = alliances;
        }
        this.#playerRecordsBound = true;
    }

    // 현재 Player 9기록의 실제 보기를 호출 위치에서 얻는다. (2026-12-07 WB04-E1819)
    #readPlayerRecords() {
        if (!this.#playerRecordsRead) throw new Error('장기 Player 기록의 실제 Client 장치 미연결');
        const access = this.#playerRecordsRead();
        if (!(access?.records instanceof Uint8Array) || access.records.length !== 9 * 0xb4) {
            throw new RangeError('장기 Player 현재 9기록 범위 오류');
        }
        return access;
    }

    // 현재 World 의 표면 수명(walker 낙하·다리 파편/소리) 파생 종단만 약하게 빌린다. (2026-12-07 WB04-E1819)
    #currentSurfaceLifetimeRuntime() {
        const record = this.#surfaceLifetimeRuntime;
        return record && (!record.released || record.active) ? record.reference.deref() : null;
    }

    // 현재 표면 효과를 약하게 등록하고 release로 해당 대여만 반납한다.
    bindSurfaceLifetimeRuntime(runtime) {
        if (!this.usesNativeTransmissionDevices() || !runtime || typeof runtime !== 'object' ||
            typeof runtime.fallWalker !== 'function' || typeof runtime.bridgeEffect !== 'function' ||
            this.#currentSurfaceLifetimeRuntime()) {
            throw new TypeError('장기 표면 수명의 실제 파생 대여 중복/누락');
        }
        const record = { reference: new WeakRef(runtime), released: false, active: 0 };
        this.#surfaceLifetimeRuntime = record;
        return { release: () => { record.released = true; if (!record.active && this.#surfaceLifetimeRuntime === record) this.#surfaceLifetimeRuntime = null; } };
    }

    // 실제 전체 Runtime을 pin한 뒤 현재 효과를 호출하고 정상/예외 모두 pin을 반납한다.
    #callSurfaceLifetime(name, argument) {
        const current = this.#currentSurfaceLifetimeRuntime(), record = this.#surfaceLifetimeRuntime;
        if (!current) throw new Error('장기 표면 수명의 실제 파생 Runtime 미연결');
        record.active += 1;
        let hold = null;
        try {
            const pin = current.pin;
            if (typeof pin !== 'function') throw new Error('표면 수명 파생 효과의 실제 전체 Runtime pin 미연결');
            hold = pin();
            if (!hold) throw new Error('표면 수명 파생 효과의 실제 전체 Runtime owner 반납');
            const call = current[name];
            if (typeof call !== 'function') throw new Error('표면 수명의 선택된 실제 큰 효과 미연결');
            return call(argument);
        } finally {
            releaseRuntimePin(hold);
            record.active -= 1;
            if (record.released && !record.active && this.#surfaceLifetimeRuntime === record) this.#surfaceLifetimeRuntime = null;
        }
    }

    // 같은 현재 권한/TYPE/공간의 장기 Damageable 종속 해방 본문이다. (2026-12-07 WB04-E1819)
    get damageableRelease() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 Damageable 해방의 실제 Client 장치 미연결');
        }
        if (!this.#damageableRelease) {
            const state = new DamageableReleaseState();
            state.bindAllowedGenus(this.#damageableDevices.allowedGenus);
            this.#damageableRelease = new RawDamageableRelease(this.pool, this.types, this.spots, this.#damageableDevices.finder, state, {
                spawnPriest: (x, y, type, word) => this.#damageableDevices.spawnPriest(x, y, type, word),
                create: (type, flags) => this.createAsset(type, flags),
                setOwner: (sid, owner) => this.setAssetOwner(sid, owner),
                pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
                notifySurface: sid => this.building.notifySurface(sid),
            });
        }
        return this.#damageableRelease;
    }

    // 같은 현재 사제 TYPE/공간/소리·붕괴·폭발의 장기 Damageable 전처리이다. (2026-12-07 WB04-E1819)
    get damageablePre() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 Damageable 전처리의 실제 Client 장치 미연결');
        }
        if (!this.#damageablePre) {
            const aux = this.#gameAux;
            const state = new DamageablePreDestroyState();
            state.bindPriestType({ get value() { return aux.priestType; } });
            const pre = new RawDamageablePreDestroy(this.pool, this.spots, this.#damageableDevices.finder, state, {
                collapse: sid => this.#damageableDevices.collapse(sid),
                explosion: sid => this.#damageableDevices.explosion(sid),
                sound: event => this.#damageableDevices.sound(event),
                releaseContained: sid => this.damageableRelease.releaseNative(sid, () => this.ownerMode.battle, () => this.links.bridgeType),
                validateBase: (sid, flags) => this.commonDeletion.validatePre(sid, flags),
                base: (sid, flags) => this.commonDeletion.preDestroy(sid, flags),
            });
            pre.enableNativeBody();
            this.#damageablePre = pre;
        }
        return this.#damageablePre;
    }

    // 같은 HP/해시/목록/Host 와 현재 TYPE/권한의 장기 Damageable 후처리이다. (2026-12-07 WB04-E1819)
    get damageablePost() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 Damageable 후처리의 실제 Client 장치 미연결');
        }
        if (!this.#damageablePost) {
            const authority = this.#authority;
            const aux = this.#gameAux;
            const ownerMode = this.ownerMode;
            const state = new DamageablePostDestroyState();
            state.bindBoss({ get value() { return authority.boss; } });
            state.bindBattle({ get value() { return ownerMode.battle; } });
            state.bindDudePopulation(this.sidLists.dudes);
            state.bindSilentSurfaceType({ get value() { return aux.rainBlockerType; } });
            state.bindDamageEvent({ get value() { return aux.damageRegularEvent; } });
            state.bindExcludedDropType(0, { get value() { return aux.templeProductType; } });
            state.bindExcludedDropType(1, { get value() { return aux.rainWalkerType; } });
            state.bindExcludedDropType(2, { get value() { return aux.rainFlyerType; } });
            state.bindExcludedDropType(3, { get value() { return aux.windFlyerType; } });
            state.bindExcludedDropType(4, { get value() { return aux.emptyCarrierType; } });
            state.bindSpecialDropType({ get value() { return aux.bulfType; } });
            this.#damageablePost = new RawDamageablePostDestroy(this.pool, this.hash, this.types, this.codes, this.reward, this.neighbors, state, {
                dropDude: (sid, index, random) => this.#damageableDevices.dropDude(sid, index, random),
                dropIsland: (x, y, flags, owner) => this.#damageableDevices.dropIsland(x, y, flags, owner),
                regular: (sid, event, payload, count) => {
                    const process = this.processes.host.addRegular(sid, event, payload);
                    if (!process) throw new Error('장기 DamageablePost 피해 Regular 확보 실패');
                    process.setInitialCount(count);
                },
                hasBridgeFall: sid => hasScheduledBridgeFall(this.processes.host, sid),
                notifySurface: sid => this.building.notifySurface(sid),
                displayUpdate: sid => { this.display.update(this.pool.physical(sid)); },
                destroy: (sid, flags) => { this.destroyAsset(sid, flags); },
                base: (sid, flags) => { this.commonDeletion.postDestroy(sid, flags); },
            });
        }
        return this.#damageablePost;
    }

    // 같은 장기 내용물 finder 와 보충/Damageable 경계의 Carrier 전처리이다. (2026-12-07 WB04-E1819)
    get carrierPre() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 Carrier 전처리의 실제 Client 장치 미연결');
        }
        if (!this.#carrierPre) {
            const carrier = new RawCarrierPreDestroy(this.pool, this.#damageableDevices.finder, {
                validateDamageable: (sid, flags) => this.damageablePre.validate(sid, flags),
                damageablePre: (sid, flags) => this.damageablePre.preDestroy(sid, flags),
                dependentFound: () => {
                    const replenish = this.#carrierReplenishment;
                    if (typeof replenish !== 'function') throw new Error('장기 Carrier 내용물 보충의 실제 Client 장치 미연결');
                    replenish();
                },
            });
            carrier.enableNativeBody();
            this.#carrierPre = carrier;
        }
        return this.#carrierPre;
    }

    // Point Blast 계열 Bomb(0x502370)의 장기 고유 전처리이다. (2026-12-07 WB04-E1819)
    get bombPre() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 Bomb 전처리의 실제 Client 장치 미연결');
        }
        if (!this.#bombPre) {
            this.#bombPre = new RawBombPreDestroy(this.pool, {
                explosion: sid => this.#damageableDevices.explosion(sid),
                sound: (x, y) => this.#damageableDevices.sound({ sound: DAMAGEABLE_SOUND.explosion, x, y }),
                base: (sid, flags) => this.commonDeletion.preDestroy(sid, flags),
            });
        }
        return this.#bombPre;
    }

    // 플라이어 세 VT 의 +8 WORD 대상 정리와 Damageable 전처리이다. (2026-12-07 WB04-E1819)
    get flyerPre() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 Flyer 전처리의 실제 Client 장치 미연결');
        }
        if (!this.#flyerPre) {
            this.#flyerPre = new RawFlyerPreDestroy(this.pool, {
                destroy: (sid, flags) => { this.destroyAsset(sid, flags); },
                damageable: (sid, flags) => { this.damageablePre.preDestroy(sid, flags); },
            });
        }
        return this.#flyerPre;
    }

    // 같은 목록/편집 모드와 AI 제거·섬 정리를 잇는 간헐천 고유 수명 본체이다. (2026-12-07 WB04-E1819)
    get geyserLifetime() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder || !this.#rewardDevices?.editor) {
            throw new Error('장기 간헐천 수명의 실제 Client 장치 미연결');
        }
        if (!this.#geyserLifetime) {
            this.#geyserLifetime = new RawGeyserLifetime(this.pool, this.sidLists.geysers, () => this.#rewardDevices.editor.value, {
                defaultFrame: sid => {
                    const type = this.pool.slot(sid)[10];
                    if (type >= this.types.length) throw new RangeError('간헐천 장기 기본 프레임 TYPE 오류');
                    return this.types[type].defaultFrame >>> 0;
                },
                update: sid => { this.display.update(this.pool.physical(sid)); },
                registerAi: (sid, operation) => {
                    const registration = this.#resourceDevices?.geyserRegistration;
                    if (typeof registration !== 'function') throw new Error('장기 간헐천 수명의 현재 Player AI 등록 미연결');
                    registration(sid, operation);
                },
                damageablePre: (sid, flags) => { this.damageablePre.preDestroy(sid, flags); },
                damageablePost: (sid, flags) => { this.damageablePost.postDestroy(sid, flags); },
                dropIsland: (x, y, flags, owner) => { this.#damageableDevices.dropIsland(x, y, flags, owner); },
            });
            this.#geyserLifetime.enableNativeBody();
        }
        return this.#geyserLifetime;
    }

    // 벌룬/에어십/클라우드 플로터(0x5040c0/0x504198)의 그림자 후처리와 우선 삭제 본체이다. (2026-12-07 WB04-E1819)
    get balloonBody() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 벌룬 수명의 실제 Client 장치 미연결');
        }
        if (!this.#balloonBody) {
            this.#balloonBody = new RawBalloonBody(this.pool, this.types, this.spots, () => this.#authority.boss, this.resourceCarrierPostPop, this.carrierPre, {
                frames: type => this.frames[type].codes.length,
                create: (type, flags) => this.createAsset(type, flags),
                pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
                unpop: (sid, flags) => { this.unpopAsset(sid, flags); },
                destroy: (sid, flags) => { this.destroyAsset(sid, flags); },
                check: sid => {
                    const check = this.#resourceDevices?.carrierCheck;
                    if (typeof check !== 'function') throw new Error('벌룬 check 의 실제 Carrier 장치 미연결');
                    check(sid);
                },
                allocateRegular: () => this.#allocateResourceRegular(),
                constructRegular: (sid, event, delay) => { this.#constructResourceRegular(sid, event, delay); },
            });
        }
        return this.#balloonBody;
    }

    // 현재 TYPE 사거리와 동맹 행렬을 실시간 조회하는 썬 바리케이드 최근접 검색기이다. (2026-12-07 WB04-E1819)
    fenceNeighbors() {
        if (!this.usesNativeTransmissionDevices()) {
            throw new Error('장기 펜스의 실제 Native 장치 계약');
        }
        if (!this.#fenceNeighbors) {
            const storage = this;
            const ranges = { length: this.types.length };
            // 사거리 값 사본 대신 각 현재 TYPE 칸을 그대로 조회한다.
            for (let type = 0; type < this.types.length; type += 1) {
                Object.defineProperty(ranges, type, { enumerable: true, get: () => storage.types[type].range });
            }
            const alliances = { length: 81 };
            // 원문9×9 동맹을 실제 선택 위치에서만 읽게 연결한다.
            for (let index = 0; index < 81; index += 1) {
                const row = Math.floor(index / 9), column = index % 9;
                Object.defineProperty(alliances, index, {
                    enumerable: true,
                    get: () => {
                        const read = storage.#fenceAlliances;
                        if (typeof read !== 'function') throw new Error('장기 펜스의 선택된 실제 Player 동맹 미결합');
                        return read(row, column);
                    },
                });
            }
            this.#fenceNeighbors = new RawFenceNeighbors(this.pool, this.hash, this.types, ranges, alliances);
        }
        return this.#fenceNeighbors;
    }

    // 현재 차폐막 TYPE/프레임과 실제 가상 삭제를 연결선 정리에 사용한다.
    fenceLine() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 펜스 연결선의 실제 Native 장치 계약');
        if (!this.#fenceLine) {
            this.#fenceLine = new RawFenceLine(this.pool, this.hash, this.types, this.frames, () => this.#gameAux.fenceShieldType, (sid, flags) => { this.destroyAsset(sid, flags); });
        }
        return this.#fenceLine;
    }

    // 같은 장기 공장/소유자/Pop으로 연결 표식을 만든다.
    fenceMarkers() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 펜스 표식 생성의 실제 Native 장치 계약');
        if (!this.#fenceMarkerCreate) {
            this.#fenceMarkerCreate = new RawFenceMarkerCreate(this.pool, this.neighbors, () => this.#gameAux.fenceMarkerType, {
                create: (type, flags) => this.createAsset(type, flags),
                notifySurface: sid => this.building.notifySurface(sid),
                setOwner: (sid, owner) => this.setAssetOwner(sid, owner),
                pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
            });
        }
        return this.#fenceMarkerCreate;
    }

    // 같은 장기 프레임과 현재 차폐막 TYPE로 방어선을 만든다.
    fenceShields() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 펜스 포스 필드 생성의 실제 Native 장치 계약');
        if (!this.#fenceShieldCreate) {
            this.#fenceShieldCreate = new RawFenceShieldCreate(this.pool, this.frames, () => this.#gameAux.fenceShieldType, {
                create: (type, flags) => this.createAsset(type, flags),
                notifySurface: sid => this.building.notifySurface(sid),
                setOwner: (sid, owner) => this.setAssetOwner(sid, owner),
                pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
            });
        }
        return this.#fenceShieldCreate;
    }

    // 현재 표식 태그와 중심을 읽어 실제 표식만 가상 삭제한다.
    fenceMarkerClear() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 펜스 표식 정리의 실제 Native 장치 계약');
        if (!this.#fenceMarkerClear) {
            this.#fenceMarkerClear = new RawFenceMarkerClear(this.pool, this.hash, this.types, this.neighbors, () => this.#gameAux.fenceMarkerType, (sid, flags) => { this.destroyAsset(sid, flags); });
        }
        return this.#fenceMarkerClear;
    }

    // 현재 동맹/사거리 검사 뒤 두 실제 생성기를 재사용한다.
    fenceRebuild() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 펜스 재생성의 실제 Native 장치 계약');
        if (!this.#fenceRebuild) {
            this.#fenceRebuild = new RawFenceRebuild(this.pool, {
                neighbor: (sid, direction) => this.fenceNeighbors().neighbor(sid, direction, true),
                withinRange: (sid, points) => this.fenceNeighbors().withinRange(sid, points),
                markers: (sid, other) => this.fenceMarkers().create(sid, other),
                shields: (points, firstOwner, secondOwner, firstId, secondId) => this.fenceShields().create(points, firstOwner, secondOwner, firstId, secondId),
            });
        }
        return this.#fenceRebuild;
    }

    // 현재 펜스 후처리의 Regular 예약과 Damageable 장부를 공유한다.
    get fencePostPop() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 펜스 후처리의 실제 Native 장치 계약');
        if (!this.#fencePostPop) {
            this.#fencePostPop = new RawFencePostPop(this.pool, {
                theme: sid => this.types[this.pool.slot(sid)[10]].theme >>> 0,
                neighbor: (sid, direction) => this.fenceNeighbors().neighbor(sid, direction),
                reserveRegular: () => this.#allocateResourceRegular(),
                addRegular: (sid, event, payload) => { this.#constructResourceRegular(sid, event, payload); },
                clearLine: points => this.fenceLine().clear(points),
                connections: sid => this.fenceNeighbors().connections(sid),
                validateBase: (sid, flags, projected) => this.postPop.validateBase(sid, flags, projected),
                damageable: (sid, flags) => this.resourceCarrierPostPop.damageablePostPop(sid, flags),
            });
        }
        return this.#fencePostPop;
    }

    // 실제 이웃/표식 정리와 재생성 뒤 Damageable 전처리로 전달한다.
    get fenceLifetime() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 펜스 수명의 실제 Native 장치 계약');
        if (!this.#fenceLifetime) {
            this.#fenceLifetime = new RawFenceLifetime(this.pool, {
                neighbor: (sid, direction, allied) => this.fenceNeighbors().neighbor(sid, direction, allied),
                clearMarkers: (sid, other) => this.fenceMarkerClear().clear(sid, other),
                clearLine: points => this.fenceLine().clear(points),
                unpop: (sid, flags) => { this.unpopAsset(sid, flags); },
                repop: (sid, flags) => { this.repopAsset(sid, flags); },
                rebuild: sid => this.fenceRebuild().rebuild(sid),
                reserveRegular: () => this.#allocateResourceRegular(),
                addRegular: (sid, event, payload) => { this.#constructResourceRegular(sid, event, payload); },
                damageable: (sid, flags) => this.damageablePre.preDestroy(sid, flags),
            });
        }
        return this.#fenceLifetime;
    }

    // 사제 목록/소유자 상태와 이동 역할을 장기 보유한다. (2026-12-07 WB04-E1819)
    get priestState() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 사제 상태의 실제 Native 장치 계약');
        if (!this.#priestState) {
            const state = new RawPriestWorldState({ priest: this.#gameAux, roles: this.#gameAux });
            state.priests.sharedPriests = this.sidLists.priests;
            state.priests.sharedOwnerState = this.priestOwnerState;
            this.#priestState = state;
        }
        return this.#priestState;
    }

    // 현재 사제 보호막 TYPE과 같은 공간에서 기존 보호막을 찾는다.
    get priestForcefield() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 사제 보호막 조회의 실제 Native 장치 계약');
        if (!this.#priestForcefield) {
            const aux = this.#gameAux;
            this.#priestForcefield = new RawPriestForcefield(this.pool, this.hash, this.types, { get type() { return aux.priestForcefieldType; } });
        }
        return this.#priestForcefield;
    }

    // 현재 사제/제단/다이스 TYPE로 소유자의 참여 상태를 갱신한다.
    get priestParticipation() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 사제 참여 갱신의 실제 Client 장치 미연결');
        }
        if (!this.#priestParticipation) {
            const aux = this.#gameAux;
            this.#priestParticipation = new RawPriestParticipation(this.pool, this.hash, this.types, this.priestState.priests, this.carrierPre, {
                get priestType() { return aux.priestType; },
                get altarType() { return aux.altarType; },
                get daisType() { return aux.daisType; },
            });
        }
        return this.#priestParticipation;
    }

    // 사제 목록/보호막 정리 뒤 같은 Carrier 부모를 호출한다.
    get priestPre() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 사제 전처리의 실제 Client 장치 미연결');
        }
        if (!this.#priestPre) {
            this.#priestPre = new RawPriestPreDestroy(this.pool, this.priestState.priests, {
                findForcefield: sid => this.priestForcefield.find(sid),
                destroyForcefield: (sid, flags) => { this.destroyAsset(sid, flags); },
                validateCarrier: (sid, flags) => this.carrierPre.validate(sid, flags),
                carrierPre: (sid, flags) => this.carrierPre.preDestroy(sid, flags),
            });
        }
        return this.#priestPre;
    }

    // 다이스/제단의 고유 삭제 순서를 같은 현재 물리와 Client 완료 장치에 연결한다. (2026-12-07 WB04-E1819)
    get daisDeletion() {
        if (!this.usesNativeTransmissionDevices() || !this.#damageableDevices?.finder) {
            throw new Error('장기 다이스 삭제의 실제 Client 장치 미연결');
        }
        if (!this.#daisDeletion) {
            const aux = this.#gameAux;
            this.#daisDeletion = new RawDaisDeletion(this.pool, this.hash, this.types, this.neighbors, () => aux.altarType, () => aux.runeType, {
                findDais: sid => RawDaisDeletion.findTypeAt(this.pool, this.hash, this.types, sid, aux.daisType),
                findAltar: sid => RawDaisDeletion.findTypeAt(this.pool, this.hash, this.types, sid, aux.altarType),
                findPriest: sid => RawDaisDeletion.findTypeAt(this.pool, this.hash, this.types, sid, aux.priestType),
                finishForms: (dais, altar) => RawDaisDeletion.finishForms(this.pool, this.processes.host, dais, altar, () => aux.regularProcessType, () => aux.sharedRegularProcessType, sid => {
                    if (typeof this.#daisFinish !== 'function') throw new Error('장기 다이스 희생 완료의 실제 Client 장치 미연결');
                    this.#daisFinish(sid);
                }),
                stopPriest: priest => RawDaisRegular.stopPriestRitualIn(this.pool, this.frames, this.processes.host, priest, (sid, frame, flags) => this.frame.set(sid, frame, flags)),
                refreshOwner: owner => this.priestParticipation.refresh(owner),
                boss: () => this.#authority.boss,
                destroy: (sid, flags) => { this.destroyAsset(sid, flags); },
                pre: (sid, flags) => this.damageablePre.preDestroy(sid, flags),
                post: (sid, flags) => this.damageablePost.postDestroy(sid, flags),
                players: () => ({ records: this.#readPlayerRecords().records }),
            });
        }
        return this.#daisDeletion;
    }

    // 공통 Pre 앞뒤로 현재 Player 기록/소유자를 다시 읽는다.
    #playerPreDestroy(sid, flags) {
        RawPlayerWorld.preDestroyNative(this.pool, sid, flags, {
            current: () => this.#readPlayerRecords().records,
            base: (target, mode) => this.commonDeletion.preDestroy(target, mode),
        });
    }

    // 현재 extra9 관문 뒤 거주 구역 목록을 제거하고 공통 Post로 전달한다.
    #residencePostDestroy(sid, flags) {
        if (!(this.pool.slot(sid)[40] & 9)) removeStateSidList(this.sidLists.residences, sid);
        this.commonDeletion.postDestroy(sid, flags);
    }

    // 인간형 목록의 signed 압축과 공통 Post를 같은 물리로 실행한다.
    #dudePostDestroy(sid, flags) {
        RawDudeBehavior.postDestroyNative(this.pool, this.sidLists.dudes, sid, flags, (target, mode) => this.commonDeletion.postDestroy(target, mode));
    }

    // 섬/다리/noIsland 파생 수명을 공통 기본 훅과 약한 Runtime 종단에 연결한다. (2026-12-07 WB04-E1819)
    get surfaceLifetime() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 표면 수명의 실제 Native 장치 계약');
        if (!this.#surfaceLifetime) {
            this.#surfaceLifetime = new RawSurfaceLifecycle(this.pool, this.neighbors, this.links.connectorType, this.commonDeletion.hooks(), {
                scheduleFall: (sid, x, y) => { scheduleBridgeFallChecked(this.processes.host, this.pool, this.types, sid, x, y, () => this.checking(), (expression, file, line) => this.assertDisplay(expression, file, line)); },
                destroy: (sid, flags) => { this.destroyAsset(sid, flags); },
                fallWalker: sid => this.#callSurfaceLifetime('fallWalker', sid),
                bridgeEffect: event => this.#callSurfaceLifetime('bridgeEffect', event),
            });
            this.#surfaceLifetime.bindCurrentConnectorType(() => this.links.connectorType);
        }
        return this.#surfaceLifetime;
    }

    // 서버만 현재 부착 Form/필드를 읽고 각 홈의 고유 통지·Host 갱신을 실행한다.
    #notifyAviaryHome(home, notice) {
        if (!this.#authority.server) return;
        const host = this.processes.host;
        if (notice === 0x0045b4a0) {
            const form = findAttachedProcess(this.pool, home, this.#gameAux.sunAviaryProcessType);
            const process = form ? host.fromForm(form) : null;
            RawSunAviaryProcess.flyerDiedIn(this.pool, process instanceof SunAviaryProcess ? process.fields : null, home,
                (sid, flags) => { this.unpopAsset(sid, flags); },
                (sid, flags) => { this.repopAsset(sid, flags); },
                (fields) => {
                    const current = host.fromForm(fields.form);
                    if (!(current instanceof SunAviaryProcess) || current.fields !== fields) throw new Error('훨리베이스 홈 통지의 Host/raw 이미지 불일치');
                    host.refreshForm(current);
                }, true);
            return;
        }
        if (notice === 0x0045b5b0) {
            const form = findAttachedProcess(this.pool, home, this.#gameAux.rainAviaryProcessType);
            const process = form ? host.fromForm(form) : null;
            if (!(process instanceof RainAviaryProcess)) throw new Error('맨 오 워 홈 통지의 현재 프로세스 NULL 원본 경계');
            RawRainAviaryProcess.flyerDiedIn(process.fields, () => this.processes.state.now, () => {
                const random = this.#resourceDevices?.random;
                if (typeof random !== 'function') throw new Error('맨 오 워 홈 통지의 게임 난수 미연결');
                return random();
            }, (fields) => {
                const current = host.fromForm(fields.form);
                if (!(current instanceof RainAviaryProcess) || current.fields !== fields) throw new Error('맨 오 워 홈 통지의 Host/raw 이미지 불일치');
                host.refreshForm(current);
            });
            return;
        }
        if (notice === 0x0045b680) {
            const form = findAttachedProcess(this.pool, home, this.#gameAux.windAviaryProcessType);
            const process = form ? host.fromForm(form) : null;
            if (!(process instanceof WindAviaryProcess)) throw new Error('데빌메이커 홈 통지의 현재 프로세스 NULL 원본 경계');
            RawWindAviaryProcess.flyerDiedIn(process.fields, (fields) => {
                const current = host.fromForm(fields.bytes[60] | (fields.bytes[61] << 8));
                if (!(current instanceof WindAviaryProcess) || current.fields !== fields) throw new Error('데빌메이커 홈 통지의 Host/raw 이미지 불일치');
                host.refreshForm(current);
            });
            return;
        }
        throw new Error('장기 자산의 미지 플라이어 홈 통지: ' + notice);
    }

    // 기본 실제 선택/공장/전송과 현재 자산 가상 효과를 같은 Storage로 연결한다.
    #defaultProcessAssetHooks() {
        return { selectedRaw: () => this.currentProcessSelection(), unpopForm: sid => this.factory.unpopForm(sid), emit: event => {
            if (event.effect === SQUID_DESTROY_EFFECT.transmit) { this.transmission.transmit(event.sid, -1, -2, 0, contentDeletionFlags(this.pool, event.sid, event.flags)); return; }
            if (event.effect === SQUID_DESTROY_EFFECT.clearSelection) { const clear = this.#processDevices?.clearSelection; if (typeof clear !== 'function') throw new Error('장기Process삭제의실제선택정리미연결'); clear(); return; }
            this.#emitDefaultAssetEffect(event);
        } };
    }

    // 현재 VT만 읽고 실제 83자산 Pre/Post/Notice 장기 본문을 직접 실행한다. (2026-12-07 WB04-E1819)
    #emitDefaultAssetEffect(event) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 자산 가상 효과의 Native 판본 계약');
        const raw = this.pool.slot(event.sid), table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0, entry = nativeAssetDeletionEntry(table);
        if (!entry) throw new Error('장기 자산 삭제의 미지 VT: ' + table);
        if (event.effect === SQUID_DESTROY_EFFECT.releaseDependent) {
            if (entry.notice === 0x0041c100) return;
            if (entry.notice === 0x0048f0a0) { this.destroyAsset(event.sid, 0); return; }
            if (entry.notice === 0x0045b4a0 || entry.notice === 0x0045b5b0 || entry.notice === 0x0045b680) { this.#notifyAviaryHome(event.sid, entry.notice); return; }
            throw new Error('장기 자산의 전용 부모 삭제 통지 미연결: ' + entry.notice);
        }
        const pre = event.effect === SQUID_DESTROY_EFFECT.preDestroy;
        if (!pre && event.effect !== SQUID_DESTROY_EFFECT.postDestroy) throw new Error('장기 자산의 가상 삭제 효과 종류 오류');
        const method = pre ? entry.pre : entry.post;
        switch (method) {
        case 0x0041f910:
        case 0x004b0950: this.commonDeletion.preDestroy(event.sid, event.flags); return;
        case 0x004b0840: this.commonDeletion.postDestroy(event.sid, event.flags); return;
        case 0x004221b0:
        case 0x00422300:
        case 0x00442240:
        case 0x00442640: this.surfaceLifetime.hooks().emit(event); return;
        case 0x0044b4b0:
        case 0x00484f80: this.damageablePre.preDestroy(event.sid, event.flags); return;
        case 0x0044b9e0:
        case 0x00448b60: this.damageablePost.postDestroy(event.sid, event.flags); return;
        case 0x00426890: this.carrierPre.preDestroy(event.sid, event.flags); return;
        case 0x0042ae80: this.balloonBody.preDestroy(event.sid, event.flags); return;
        case 0x00455840:
            RawOutpostLifecycle.preDestroyNative(this.pool, this.sidLists.outposts, this.sidLists.residences, event.sid, event.flags, {
                regionChanged: (x, y) => {
                    if (!this.#regionChanged) throw new Error('장기 Outpost 영역의 실제 Client 장치 미연결');
                    this.#regionChanged(x, y);
                },
                damageablePre: (sid, flags) => this.damageablePre.preDestroy(sid, flags),
            });
            return;
        case 0x00457990: this.fenceLifetime.preDestroy(event.sid, event.flags); return;
        case 0x0044a4d0: this.daisDeletion.altarPre(event.sid, event.flags); return;
        case 0x0044afd0: this.daisDeletion.daisPre(event.sid, event.flags); return;
        case 0x00449580: this.daisDeletion.daisPost(event.sid, event.flags); return;
        case 0x004919b0: this.priestPre.preDestroy(event.sid, event.flags); return;
        case 0x004906c0: this.#playerPreDestroy(event.sid, event.flags); return;
        case 0x0049a4a0: this.#residencePostDestroy(event.sid, event.flags); return;
        case 0x00450920: this.#dudePostDestroy(event.sid, event.flags); return;
        case 0x0045e7e0: this.flyerPre.preDestroy(event.sid, event.flags); return;
        case 0x0041e960: this.bombPre.preDestroy(event.sid, event.flags); return;
        case 0x00485580: this.geyserLifetime.preDestroy(event.sid, event.flags); return;
        case 0x00485540: this.geyserLifetime.postDestroy(event.sid, event.flags); return;
        case 0x0048eb80: this.iceTower.growingPostDestroy(event.sid, event.flags); return;
        case 0x0048edf0: this.iceTower.postDestroy(event.sid, event.flags); return;
        case 0x004dca50:
            if (!this.#vortexPre) throw new Error('장기 신전 삭제의 실제 Client 장치 미연결');
            this.#vortexPre(event.sid, event.flags);
            return;
        default:
            throw new Error('장기 자산의 전용 삭제 몸체 미연결: ' + method);
        }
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

    // 같은 Storage 의 장기 Host/상태와 현재 World 대여를 제공한다(첫 사용에 만들고 이후 같은 객체). (2026-11-11 WB04-E298, 2026-12-07 WB04-E1818: Native 장기 공장·공통 깊이 기본 결선, 2026-12-09 WB04-E1835: Native 기본 writer 결선)
    get processes() {
        if (!this.#processes) {
            const processes = new RawProcessHostStorage(this.pool, this.types, this.#authority, this.#gameAux);
            if (this.usesNativeTransmissionDevices()) {
                processes.bindFormTransmissionDefaults({
                    writeData: (process, changed) => this.writeDefaultForm(process, changed, 0),
                    writeFullData: (process, force) => this.writeDefaultForm(process, false, force),
                    packet: (length) => {
                        const buffer = this.#gameAux.squidTransmission.buffer;
                        const size = length | 0;
                        if (size < 0 || size > buffer.length) throw new RangeError('장기Form의실제작성크기범위');
                        return buffer.subarray(0, size);
                    },
                    transmit: (length) => this.broadcastProcessForm(length),
                }, (expression, name, line) => this.assertDisplay(expression, name, line));
                processes.bindFormFactoryDefaults(() => this.factory, () => this.postPopState.depth);
                // 현재 World가 없으면 같은 장기 부모의 실제 현재 VT로 Regular를 분배한다. 미이식 파생은 해당 위치의 명시 오류를 유지한다.
                processes.bindLifecycleDefaults(() => this.baseDestroy, (sid, event, count, payload) => this.#handleDefaultRegular(sid, event, count, payload), () => this.processFormDispatch.hooks());
            }
            this.#processes = processes;
        }
        return this.#processes;
    }

    // World 없는 현재 Host도 같은 2048BYTE와 실제 공통 분배를 쓰는 private 기본 writer다. (2026-12-09 WB04-E1835)
    writeDefaultForm(process, changed, force) {
        return this.serializeProcessForm(process, this.#gameAux.squidTransmission.buffer, changed, force);
    }

    // World 없는 Host의 현재 VT를 조회해 실제 장기 본문을 고른다. 공통·Damageable·Sprite·Content 32개 VT(E1824)와 힐/미티어·그라비테이션·간헐천·너겟·오벨리스크 6개 VT(E1825)를 연결했고 시각 6개 VT(E1826: 플레어·마나·충돌·썬 디스크·장식/가장자리 팜 2종)와 운반 8개 VT(E1827: Carrier 6종·클라우드 플로터·사제)와 주문 16개 VT(E1828)와 Dude·Wind 2VT(E1829)와 의식·신전 8VT(E1830: 의식 4종·신전 4종)와 거주·Factory·Player 4VT(E1831: 거주 1종·Factory 2종·Player 1종)와 다리·방어 5VT(E1832: 다리·아크·애시드·아이스·펜스)를 더해 87VT를 모두 연결했다. (2026-12-07 WB04-E1824, 2026-12-08 WB04-E1825·E1826·E1827·E1828·E1829·E1830·E1831·E1832)
    #handleDefaultRegular(sid, event, count, payload) {
        const raw = this.pool.slot(sid);
        const table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
        if (table === 0x50cc08) return runSpriteRegular(this.pool, this.types, this.frame, sid, payload);
        // 힐/미티어(41f9d0)와 그라비테이션(41f760)은 같은 장기 Pool·Frame·Host 와 현재 표시/삭제를 사용한다. (2026-12-08 WB04-E1825)
        if (table === 0x502cf0 || table === 0x502db0) return handleHealBurstRegular(this.pool, this.frames, this.frame, this.processes.host, (object) => this.display.update(this.pool.slot(object), 0), (object, flags) => this.destroyAsset(object, flags), sid, count, payload);
        if (table === 0x502c38) return handleGravityBurstRegular(this.pool, this.frames, this.frame, this.processes.host, (object) => this.display.update(this.pool.slot(object), 0), (object, flags) => this.destroyAsset(object, flags), sid, count, payload);
        // Dude(450fa0)는 같은 장기 Dude 상태/현재 이동·음향·난수 장부와 현재 World 대여를 사용한다. (2026-12-08 WB04-E1829)
        if (table === 0x508cc8) return this.#getDudeRegular().handle(sid, event, count, payload);
        // 간헐천(485640)·너겟(485230)·오벨리스크(4622f0)는 같은 장기 현재 장치/난수/Damageable 부모를 사용한다. (2026-12-08 WB04-E1825)
        if (table === 0x50da88) return runNativeGeyserRegular(this.pool, this.types, sid, event, count, payload, (object, flags) => this.display.update(this.pool.slot(object), flags), (object, code, times, value) => this.#resourceDamageableRegular(object, code, times, value));
        if (table === 0x50dc30) return this.#getResourceNuggetRegular().handle(sid, event, count, payload);
        if (table === 0x50a748) return this.#getBuriedRegular().handle(sid, event, count, payload);
        // 플레어(45a250)·마나 볼트(45a8e0)·충돌(45a6e0)·썬 디스크(469540)·장식/가장자리 팜(462420)은 같은 장기 현재 장치/Pool/Frame/Host 를 사용한다. (2026-12-08 WB04-E1826)
        if (table === 0x5096a0) return this.flare.handle(sid, event, count, payload);
        if (table === 0x509810) return this.manaRegular.run(sid, event, count);
        // 의식 4VT(룬·제단·보호막·다이스)는 같은 장기 의식 부모·현재 장치와 현재 World 대여를 사용한다. (2026-12-08 WB04-E1830)
        if (RITUAL_REGULAR_VTABLES.has(table)) return this.#ritualRegular(sid, event, count, payload);
        // 거주 구역(Residence) 1VT·Factory 2VT는 같은 장기 거주/Factory 부모·현재 장치와 현재 World 대여를 사용한다. (2026-12-08 WB04-E1831)
        if (RESIDENCE_REGULAR_VTABLES.has(table)) return this.#residenceRegular(sid, event, count, payload);
        if (FACTORY_REGULAR_VTABLES.has(table)) return this.#factoryRegular(sid, event, count, payload);
        if (table === 0x509758) return this.#impactRegular(sid, event, count, payload);
        if (table === 0x50b570) return this.#discRegular(sid, payload);
        if (table === 0x50a820 || table === 0x50a8e8) return this.#decorationRegular(sid, event, count, payload);
        // 신전 4VT는 같은 장기 신전 상태·현재 장치와 현재 World 대여를 사용한다. (2026-12-08 WB04-E1830)
        if (VORTEX_REGULAR_VTABLES.has(table)) return this.#vortexRegular(sid, event, count, payload);
        // 사제(494580)와 Carrier 직접 6VT(42a750)·클라우드 플로터(42af60)는 같은 장기 Carrier 부모를 공유한다. 큰 이동/낙하/고유 후단만 현재 World 대여가 필요하다. (2026-12-08 WB04-E1827)
        if (table === 0x50f210) return this.#priestRegular(sid, event, count, payload);
        // Player 1VT는 같은 장기 Player 전역·Host와 선택된 현재 Template 대여를 사용한다. (2026-12-08 WB04-E1831)
        if (PLAYER_REGULAR_VTABLES.has(table)) return this.#playerRegular(sid, event, count, payload);
        if (CARRIER_REGULAR_VTABLES.has(table)) return this.#getCarrierRegular().handle(sid, event, count, payload);
        if (table === 0x504198) return this.#balloonRegular(sid, event, count, payload);
        if (BOMB_REGULAR_VTABLES.has(table)) return this.#getBombRegular().handle(sid, event, count, payload);
        // 더스트 데빌(45e8b0)은 같은 장기 풀·시각·권한·음향 장부와 현재 큰 후단을 사용한다. (2026-12-08 WB04-E1829)
        if (table === 0x50a050) return this.#getWindFlyer().handle(sid, event, count, payload);
        // 아크(48c6e0)·애시드(48ea30)는 같은 장기 현재 정기/검색과 선택된 현재 큰 후단을 사용한다. (2026-12-08 WB04-E1832)
        if (ARC_REGULAR_VTABLES.has(table)) return this.#getArcSpire().handle(sid, event, count, payload);
        if (ACID_REGULAR_VTABLES.has(table)) return this.#getAcidFence().handle(sid, event, count, payload);
        // 다리(422740)는 같은 장기 다리 본문/현재 전역을 사용한다. (2026-12-08 WB04-E1832)
        if (BRIDGE_REGULAR_VTABLES.has(table)) return this.#getBridgeEvents().handle(sid, event, count, payload);
        // 아이스(48ebe0)·펜스(457a50)는 같은 장기 Host/현재 부모를 사용한다. (2026-12-08 WB04-E1832)
        if (ICE_REGULAR_VTABLES.has(table)) return this.iceTower.handle(sid, event, count, payload);
        if (FENCE_REGULAR_VTABLES.has(table)) return this.#getFenceRegular().handle(sid, event, count, payload);
        if (table === 0x512208) return this.contentForms.damage(sid, count | 0, payload);
        if (DAMAGEABLE_REGULAR_VTABLES.has(table)) return this.#resourceDamageableRegular(sid, event, count, payload);
        if (BASE_REGULAR_VTABLES.has(table)) return payload;
        throw new Error('World없는현재VT의전용Regular몸체미설치');
    }

    // 너겟 왕복/낙하 본문을 처음 한 번만 구성한다. 같은 현재 게임 난수·프레임·공간과 PostPop 의 확보 메모리를 공유하며 Session 대여를 요구하지 않는다. (2026-12-08 WB04-E1825)
    #getResourceNuggetRegular() {
        if (!this.#resourceNuggetRegular) {
            // 현재 A 구간 프레임 수를 TYPE 번호별로 원문 순서대로 모은다. 프레임 표는 저장소 수명 동안 바뀌지 않는다.
            const aFrameCounts = new Int32Array(this.frames.length);
            // TYPE 번호마다 A 구간 프레임 수를 모아 둔다.
            for (let type = 0; type < aFrameCounts.length; type += 1) aFrameCounts[type] = this.frames[type].run('A').count;
            this.#resourceNuggetRegular = new RawNuggetRegular(this.pool, aFrameCounts, this.spots, () => this.#authority.boss, {
                setFrame: (sid, frame, flags) => this.frame.set(sid, frame, flags),
                refresh: (sid) => this.display.update(this.pool.slot(sid)),
                allocate: () => this.#allocateResourceRegular(),
                randomInteger: (low, high) => {
                    const read = this.#resourceDevices?.random;
                    if (typeof read !== 'function') throw new Error('장기너겟왕복의실제난수미연결');
                    return ((low >>> 0) + read().next(((high >>> 0) - (low >>> 0)) >>> 0)) | 0;
                },
                construct: (sid, event, payload) => this.#constructResourceRegular(sid, event, payload),
                destroy: (sid, flags) => this.destroyAsset(sid, flags),
                unpop: (sid, flags) => this.unpopAsset(sid, flags),
                pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
                damageable: (sid, event, count, payload) => this.#resourceDamageableRegular(sid, event, count, payload),
            });
        }
        return this.#resourceNuggetRegular;
    }

    // 오벨리스크 다음 사건 본문이다. 최초 결합한 같은 게임 난수와 현재 TYPE/프레임을 읽고 Session 대여를 요구하지 않는다. (2026-12-08 WB04-E1825)
    #getBuriedRegular() {
        if (!this.#buriedRandom) throw new Error('오벨리스크의 실제 장기 난수 owner 미결합');
        if (!this.#buriedRegular) this.#buriedRegular = new RawBuriedRegular(this.pool, this.frames, this.frame, this.#buriedRandom);
        return this.#buriedRegular;
    }

    // 최초 자산 로딩의 TYPE+1b8(casttime) 188칸이다. 번호 70부터 자산 block 순서로 한 번만 채우고 Session/World 교체에서는 같은 현재 값을 공유한다. Bomb 정기도 같은 표를 쓴다. (2026-12-08 WB04-E1827)
    #getBombCastTimes() {
        if (!this.usesNativeTransmissionDevices() || !this.#source || typeof this.#source.types !== 'function') throw new Error('장기 Bomb의 같은 실제 TYPE 자산 owner 미연결');
        if (!this.#bombCastTimes) {
            const times = new Int32Array(this.types.length);
            // 자산 정의의 casttime 을 검사해 TYPE별 시전 시간 표에 담는다.
            for (const asset of this.#source.types()) {
                const cast = typeNumber(asset.definition, 'casttime') ?? 0;
                const type = asset.block + 70;
                if (type >= times.length || !Number.isFinite(cast) || cast < -2147483648 || cast > 2147483647) throw new RangeError('장기 Bomb 현재 casttime TYPE/정수 범위');
                times[type] = Math.trunc(cast);
            }
            this.#bombCastTimes = times;
        }
        return this.#bombCastTimes;
    }

    // 현재 World의 큰 Carrier 후단(회피/낙하/이동 종류/경로/전용 소유자)을 약하게 빌린다. 두 번째 대여는 앞의 것이 살아 있는 한 거부하며 반환 release 는 자기 대여만 푼다. (2026-12-08 WB04-E1827)
    bindCarrierRuntime(runtime) {
        return this.#bindFormRuntime('carrier', runtime, 'Carrier 실제 후단 대여 중복/누락');
    }

    // 현재 World의 사제 고유 정기(602~605)를 약하게 빌린다. 의미는 bindCarrierRuntime 과 같다. (2026-12-08 WB04-E1827)
    bindPriestRuntime(runtime) {
        return this.#bindFormRuntime('priest', runtime, '사제 실제 현재 후단 대여 중복/누락');
    }

    // 선택된 큰 후단을 살아 있는 대여에서 꺼내 실제 전체 owner pin 을 호출 동안 보유한 채 함수 사본으로 호출한다. 문구는 원문 CarrierCall 과 같다. (2026-12-08 WB04-E1827)
    #carrierCall(name, ...args) {
        const current = this.#formRuntimes.get('carrier')?.deref();
        if (!current) throw new Error('Carrier의 현재 실제 큰 Runtime 미연결');
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('선택된 큰 후단의 실제 전체 Runtime pin 미연결');
        const owner = pin();
        if (!owner) throw new Error('선택된 큰 후단의 실제 전체 Runtime owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error('Carrier의 선택된 실제 큰 본문 미연결');
            return call(...args);
        } finally { releaseRuntimePin(owner); } // 운반·낙하 후단도 선택 실패와 예외를 포함해 발급 보유를 반납한다.
    }

    // Carrier 직접 6VT 의 장기 Regular(42a750)를 처음 한 번 구성한다. 현재 TYPE/권한/내용물 조회·공장·공간·표시·Damageable 부모와 같은 Host 의 미리보기 타이머를 그대로 쓰고, 큰 이동/낙하만 현재 World 대여를 요구한다. (2026-12-08 WB04-E1827)
    #getCarrierRegular() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') throw new Error('Carrier 실제 PATCH Client 장치 미연결');
        if (!this.#carrierRegular) {
            const table = (raw) => (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
            const owner = this;
            // 현재 TYPE 의 기본 프레임과 공유 casttime 을 번호별로 살아 있게 읽는 188칸 상세 표이다.
            const details = Array.from(this.types, (_, number) => ({
                get defaultFrame() { return owner.types[number].defaultFrame; },
                get castTime() { return owner.#getBombCastTimes()[number]; },
            }));
            this.#carrierRegular = new RawCarrierRegular(this.pool, this.types, details, () => this.#authority.boss, {
                find: (parent, mask, kind, index) => this.carrierPre.findContained(parent, mask, kind, index),
                create: (type, flags) => this.factory.create(type, flags),
                setWord: (sid, value) => {
                    const raw = this.pool.allocated(sid);
                    raw[12] = value & 255; raw[13] = (value >>> 8) & 255;
                    if (raw[10] === this.links.bridgeType) this.building.notifySurface(sid);
                },
                setOwner: (sid, ownerNumber) => {
                    const current = table(this.pool.slot(sid));
                    // 사제/메타(신전) 네 VT 의 전용 가상74만 현재 전체 분배기로 보낸다.
                    if (current === 0x50f210 || current === 0x5196f0 || current === 0x5197a8 || current === 0x519860 || current === 0x519918) { this.#carrierCall('setOwner', sid, ownerNumber); return; }
                    this.setAssetOwner(sid, ownerNumber);
                },
                pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
                refresh: (sid) => this.display.update(this.pool.slot(sid)),
                needsEscape: (x, y) => RawCarrierFalling.needsEscapeIn(this.pool, this.types, this.frames, this.hash.view(0), x, y) !== 0,
                movementType: (type) => this.#carrierCall('movementType', type),
                hasPath: (sid, type) => this.#carrierCall('hasPath', sid, type),
                escape: (sid, delay, event) => { this.#carrierCall('escape', sid, delay, event); },
                falling: (sid, count) => this.#carrierCall('falling', sid, count),
                damageable: (sid, event, count, payload) => this.#resourceDamageableRegular(sid, event, count, payload),
                allocateTimer: () => this.#allocateContentPreview(),
                constructTimer: (parent, duration) => {
                    if (!this.#pendingContentPreview || !this.#contentPreviewLogic) throw new Error('장기 내용물 타이머 생성 전 확보 메모리 누락');
                    this.#contentPreviewLogic.construct(this.#pendingContentPreview.fields, parent, duration);
                },
            });
        }
        return this.#carrierRegular;
    }

    // Dude의 큰 이동(진입점·이동·이동 종류)만 현재 Runtime으로 빌린다. 순수 정기/지면/task는 장기 저장소를 공유한다. (2026-12-08 WB04-E1829)
    bindDudeRuntime(runtime) {
        return this.#bindFormRuntime('dude', runtime, 'Dude 실제 현재 이동 Runtime 대여 계약');
    }

    // 선택된 Dude 큰 이동을 실제 전체 owner pin 동안 함수 사본으로 호출한다. 문구는 원문 DudeCall과 같다. (2026-12-08 WB04-E1829)
    #dudeCall(name, ...args) {
        const current = this.#formRuntimes.get('dude')?.deref();
        if (!current) throw new Error('Dude의 실제 현재 이동 Runtime 미연결');
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('Dude의 실제 전체 pin 미연결');
        const hold = pin();
        if (!hold) throw new Error('Dude의 실제 전체 owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error('Dude의 선택된 실제 이동 본문 미연결');
            return call(...args);
        } finally { releaseRuntimePin(hold); } // 선택 실패·본문 예외도 발급된 보유만 반납한다.
    }

    // 원문 DudeAssert와 같은 식/파일/행으로 장기 공통 진단에 보고한다. (2026-12-08 WB04-E1829)
    #dudeAssert(line) {
        const expression = line === 0xde ? '!s.isDead() && !s.isFree()' : line === 0x127 ? 'walkSid' : line === 0x9c ? 'task == taskFALL' : '0';
        this.assertDisplay(expression, '.\\Dude.cpp', line);
    }

    // Native 4ac220의 실제 WORD 저장 뒤 현재 다리면 표면 통지를 한다. 물리 live 뷰에 직접 쓴다. (2026-12-08 WB04-E1829)
    #setDudeWord(sid, value) {
        const raw = this.pool.physical(sid);
        raw[12] = (value >>> 0) & 0xff;
        raw[13] = ((value >>> 0) >>> 8) & 0xff;
        if (this.pool.physical(sid)[10] === this.links.bridgeType) this.building.notifySurface(sid);
    }

    // 같은 Host의 masked Regular/현재 시각/WORD를 장기로 제공하는 Dude 작업 예약기이다. (2026-12-08 WB04-E1829)
    #getDudeTask() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Dude task의 실제 Native 장치 미연결');
        if (!this.#dudeTask) {
            const hooks = makeDudeTaskHostHooks(this.pool, this.processes.host, {
                notifySurface: (sid) => this.building.notifySurface(sid),
                assertion: () => this.#dudeAssert(0x9c),
            });
            this.#dudeTask = new RawDudeTask(this.pool, { clock: this.processes.state, bridgeType: this.links.bridgeType }, hooks);
        }
        return this.#dudeTask;
    }

    // 같은 지도/작업/종속을 기존 실제 부모에 연결하는 Dude 부모이다. (2026-12-08 WB04-E1829)
    #getDudeBehavior() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Dude 부모의 실제 Native 장치 미연결');
        if (!this.#dudeBehavior) {
            this.#dudeBehavior = new RawDudeBehavior(this.pool, this.spots, { checking: () => this.checking(), population: this.sidLists.dudes }, {
                task: (sid, event, delay) => this.#getDudeTask().set(sid, event, delay),
                movementType: (type) => this.#dudeCall('movementType', type),
                find: (sid, type, index, remove) => new RawContainedLookup(this.pool, (target, flags) => this.destroyAsset(target, flags)).find(sid, type, index, remove),
                destroy: (sid, flags) => this.destroyAsset(sid, flags),
                basePostDestroy: (sid, flags) => this.commonDeletion.postDestroy(sid, flags),
                assertion: (line) => this.#dudeAssert(line),
            });
        }
        return this.#dudeBehavior;
    }

    // 원문 450fa0과 각 순수 하위가 같은 현재 TYPE/난수/공급원/순환 값을 사용하는 장기 Dude 정기이다. (2026-12-08 WB04-E1829)
    #getDudeRegular() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Dude 정기의 실제 Native 장치 미연결');
        if (!this.#dudeRegular) {
            const state = {};
            Object.defineProperty(state, 'checking', { get: () => this.checking() });
            Object.defineProperty(state, 'providers', { get: () => this.sidLists.providers });
            Object.defineProperty(state, 'providerIndex', { get: () => this.#gameAux.dudeProviderIndex, set: (value) => { this.#gameAux.dudeProviderIndex = value | 0; } });
            state.native = true;
            state.sharedPollEvent = { get value() { return 0; } };
            // 장기 Native는 같은 GameAux 주소를 매 호출 읽는다. 값 객체가 아니라 getter로 공유한다.
            Object.defineProperty(state.sharedPollEvent, 'value', { get: () => this.#gameAux.damageRegularEvent });
            state.sharedPathType = { get value() { return 0; } };
            Object.defineProperty(state.sharedPathType, 'value', { get: () => this.#gameAux.dudePathType });
            this.#dudeRegular = new RawDudeRegular(this.pool, this.frames, () => {
                const read = this.#resourceDevices?.random;
                if (typeof read !== 'function') throw new Error('Dude의 같은 현재 게임 난수 미연결');
                return read();
            }, state, {
                checkSpace: (sid) => this.#getDudeBehavior().checkSpace(sid),
                findPath: (sid, type) => new RawContainedLookup(this.pool, (target, flags) => this.destroyAsset(target, flags)).find(sid, type, 0, false),
                task: (sid, event, delay) => this.#getDudeTask().set(sid, event, delay),
                nearestResidence: (sid) => {
                    const raw = this.pool.slot(sid);
                    const owner = raw[34];
                    const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
                    const x = view.getFloat32(14, true);
                    const y = view.getFloat32(18, true);
                    let best = Math.fround(9999);
                    let result = 0;
                    // 소유자의 거주 구역 목록을 훑어 가장 가까운 곳을 고른다.
                    for (const number of this.sidLists.residences.items()) {
                        if (!number || number >= this.pool.capacity) throw new RangeError('Dude notice 거주 구역 SID 오류');
                        const candidate = this.pool.slot(number);
                        if (candidate[34] !== owner) continue;
                        const cview = new DataView(candidate.buffer, candidate.byteOffset, candidate.byteLength);
                        const dx = x - cview.getFloat32(14, true);
                        const dy = y - cview.getFloat32(18, true);
                        const distance = Math.sqrt(dx * dx + dy * dy);
                        if (distance < best) {
                            best = Math.fround(distance);
                            result = number;
                        }
                    }
                    return result;
                },
                entrance: (target) => this.#dudeCall('entrance', target),
                move: (sid, point, quickly) => this.#dudeCall('move', sid, point, quickly),
                setFrame: (sid, frame, flags) => this.frame.set(sid, frame, flags),
                unpop: (sid, flags) => this.unpopAsset(sid, flags),
                pop: (sid, point, flags) => this.popAsset(sid, point.x, point.y, flags),
                destroy: (sid, flags) => this.destroyAsset(sid, flags),
                assertion: (line) => this.#dudeAssert(line),
                setWord: (sid, word) => this.#setDudeWord(sid, word),
            });
        }
        return this.#dudeRegular;
    }

    // 현재 큰 공격 효과만 약하게 빌린다. 순수 장기 상태/본문은 초기화하지 않는다. (2026-12-08 WB04-E1829)
    bindAttackRuntime(runtime) {
        return this.#bindFormRuntime('attack', runtime, '아크/애시드 실제 후단 대여 중복/누락');
    }

    // 선택된 큰 공격 효과를 실제 전체 owner pin 동안 함수 사본으로 호출한다. 문구는 원문 AttackCall과 같다. (2026-12-08 WB04-E1829)
    #attackCall(name, ...args) {
        const current = this.#formRuntimes.get('attack')?.deref();
        if (!current) throw new Error('아크/애시드의 실제 현재 Runtime 미연결');
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('아크/애시드의 실제 전체 pin 미연결');
        const hold = pin();
        if (!hold) throw new Error('아크/애시드의 실제 전체 owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error('아크/애시드의 선택된 큰 본문 미연결');
            return call(...args);
        } finally { releaseRuntimePin(hold); } // 현재 공격 후단의 성공·실패가 같은 보유 범위를 닫는다.
    }

    // 첫 Session 전에 같은 실제 이름표 정체성과 위치 소리 장치만 결합한다. 현재 TYPE 토큰은 최초 한 번만 적재한다. (2026-12-08 WB04-E1829)
    bindAttackSound(names, sound) {
        if (!this.usesNativeTransmissionDevices() || !this.#source || typeof this.#source.types !== 'function' || typeof sound !== 'function' || !names || typeof names.lookup !== 'function' || (this.#attackSoundNames && this.#attackSoundNames !== names)) throw new TypeError('장기 공격 소리의 실제 이름표/장치 불일치');
        if (!this.#attackSoundNames) {
            const tokens = new Uint32Array(this.types.length);
            // 자산 정의의 activeSound 이름을 TYPE별 소리 토큰으로 바꿔 담는다.
            for (const asset of this.#source.types()) {
                const name = typeString(asset.definition, 'activeSound');
                tokens[asset.block + 70] = name ? names.lookup(name) : 0;
            }
            this.#activeSounds = tokens;
            this.#attackSoundNames = names;
        }
        this.#attackSound = sound;
    }

    // 원문 TYPE+6c의 현재 토큰을 같은 장기 Wind 본문에 즉시 반영한다. (2026-12-08 WB04-E1829)
    #getActiveSounds() {
        if (!this.#attackSoundNames || !this.#activeSounds || this.#activeSounds.length !== this.types.length) throw new Error('장기 공격 소리의 실제 TYPE 토큰 미연결');
        return this.#activeSounds;
    }

    // 실제 4d4d40은 현재 source TYPE를 선택된 반환 지점에서 다시 읽는다. (2026-12-08 WB04-E1829)
    #attackDamageRate(source, target) {
        const sourceType = this.pool.slot(source)[10];
        const targetType = this.pool.slot(target)[10];
        const sourceRecord = this.types[sourceType];
        const targetRecord = this.types[targetType];
        if (sourceRecord.useAirDamage && (targetRecord.flags2 & 0x120000)) return sourceRecord.airDamagePerSecond;
        return sourceRecord.damagePerSecond;
    }

    // 장기 소리 장부의 같은 TYPE+1f0/현재 프레임 주소를 World 대여와 관계없이 유지한다. (2026-12-08 WB04-E1829)
    #getSoundTypeFrames() {
        if (!this.#soundTypeFrames || this.#soundTypeFrames.length !== this.types.length) this.#soundTypeFrames = new Uint32Array(this.types.length);
        return this.#soundTypeFrames;
    }

    // 같은 풀·시각·권한·음향 장부를 사용하는 장기 더스트 데빌 정기이다. (2026-12-08 WB04-E1829)
    #getWindFlyer() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('더스트 데빌의 장기 Native 장치 미연결');
        if (!this.#windFlyer) {
            const readWord = (raw, at) => (raw[at] | (raw[at + 1] << 8) | (raw[at + 2] << 16) | (raw[at + 3] << 24)) >>> 0;
            this.#windFlyer = new RawWindFlyer(this.pool, this.hash, this.types, this.#getSoundTypeFrames(), this.#getActiveSounds(), { now: () => this.processes.state.now, boss: () => this.#authority.boss, frame: () => this.#soundFrame }, {
                runCount: (sid) => {
                    const raw = this.pool.slot(sid);
                    const current = readWord(raw, 36) | 0;
                    const table = this.frames[raw[10]];
                    if (current < 0 || current >= table.codes.length) throw new RangeError('더스트 데빌 현재 글자 프레임 범위');
                    return table.run(String.fromCharCode(table.codes[current].side)).count;
                },
                assertion: (line) => {
                    if (line !== 0xa4 && line !== 0x19e) throw new Error(`더스트 데빌 다른 원문 진단 ${line}`);
                    this.assertDisplay(line === 0xa4 ? 'parent->getHead() != 0' : 'period == WIND_FLYER_ATTACK_TIME', line === 0xa4 ? '\\Ns\\O\\Baseprocess.cpp' : '\\Ns\\O\\Flyer.cpp', line);
                },
                damageable: (sid, event, count, payload) => this.#resourceDamageableRegular(sid, event, count, payload),
                destroy: (sid, flags) => this.destroyAsset(sid, flags),
                sound: (x, y, token) => {
                    const play = this.#attackSound;
                    if (typeof play !== 'function') throw new Error('더스트 데빌 실제 위치 소리 미연결');
                    play(x, y, token);
                },
                mayTarget: (source, target) => this.#attackCall('mayTarget', source, target),
                damageRate: (source, target) => this.#attackDamageRate(source, target),
                damage: (target, amount, owner, source) => this.#attackCall('damage', target, amount, owner, source),
                weaken: (sid) => this.damageablePost.weaken(sid),
            });
        }
        return this.#windFlyer;
    }

    // 선택된 큰 의식을 실제 전체 owner pin 동안 함수 사본으로 호출한다. 문구는 원문 RitualCall과 같다. (2026-12-08 WB04-E1830)
    #ritualCall(name, ...args) {
        const current = this.#formRuntimes.get('ritual')?.deref();
        if (!current) throw new Error('의식의 실제 현재 큰 Runtime 미연결');
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('의식의 실제 전체 Runtime pin 미연결');
        const hold = pin();
        if (!hold) throw new Error('의식의 실제 전체 Runtime owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error('의식의 선택된 실제 큰 본문 미연결');
            return call(...args);
        } finally { releaseRuntimePin(hold); } // 의식 후단 누락·예외도 실제 발급 보유를 남기지 않는다.
    }

    // 현재 큰 의식 후단만 약하게 빌린다. 순수 장기 분기 본문은 초기화하지 않는다. (2026-12-08 WB04-E1830)
    bindRitualRuntime(runtime) {
        return this.#bindFormRuntime('ritual', runtime, '의식 현재 큰 후단 대여 중복/누락');
    }

    // 제단 저항의 다음 주기 덧셈 값과 탈출 확률 정수를 장기 owner에 한 번만 둔다. (2026-12-08 WB04-E1830)
    #getAltarState() {
        if (!this.#altarState) this.#altarState = new AltarSacrificeState();
        return this.#altarState;
    }

    // 같은 현재 사제 TYPE·진단과 실제 검색/프레임 장치를 쓰는 장기 보호막 정기이다. (2026-12-08 WB04-E1830)
    #getForcefieldRegular() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('보호막의 실제 Native 장치 미연결');
        if (!this.#forcefieldRegular) {
            const state = new ForcefieldRegularState();
            state.sharedPriestType = () => this.#gameAux.priestType;
            state.checking = () => this.checking();
            this.#forcefieldRegular = new RawForcefieldRegular(this.pool, this.hash, this.types, state, {
                advance: (sid, delta, flags) => { new RawFrameAdvance(this.pool, this.frames, this.frame).advance(sid, delta, flags); },
                destroy: (sid, flags) => this.destroyAsset(sid, flags),
                assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
                findTypeAt: (x, y, type) => RawDaisDeletion.findTypeAtPoint(this.pool, this.hash, this.types, x, y, type),
            });
        }
        return this.#forcefieldRegular;
    }

    // 반경 1의 일반 finder로 같은 소유자의 첫 Dais를 읽는다. 원문 FindOwnedDaisIn과 같은 순서이다. (2026-12-08 WB04-E1830)
    #findOwnedDais(rune) {
        const raw = this.pool.slot(rune);
        const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength);
        const px = view.getFloat32(14, true);
        const py = view.getFloat32(18, true);
        const bias = Math.fround(0.9999899864196777);
        const cx = px + bias;
        const cy = py + bias;
        if (!Number.isFinite(cx) || !Number.isFinite(cy) || cx < -2147483648 || cx >= 2147483648 || cy < -2147483648 || cy >= 2147483648) throw new RangeError('Rune 후처리 절삭 좌표 범위');
        const x = Math.trunc(cx);
        const y = Math.trunc(cy);
        const finder = new RawSquidFinder(this.pool, this.hash, this.types);
        const daisType = this.#gameAux.daisType >>> 0;
        const owner = raw[34];
        // 주변 3×3 영역에서 같은 소유자의 다이스를 찾아 SID 를 돌려준다.
        for (let sid = finder.begin({ left: x - 1, top: y - 1, right: x + 1, bottom: y + 1 }); sid !== 0; sid = finder.next()) {
            const candidate = this.pool.slot(sid);
            if (candidate[10] === daisType && candidate[34] === owner) return sid;
        }
        return 0;
    }

    // Rune·다이스·제단·보호막 네 가상 표의 서로 다른 원문 정기를 같은 장기 부모로 분배한다. (2026-12-08 WB04-E1830)
    #ritualRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('의식 정기의 실제 Native 장치 미연결');
        const raw = this.pool.slot(sid);
        const table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
        if (table === 0x507770) return this.#getForcefieldRegular().handle(sid, event, count, payload);
        if (table === 0x5075d8) return runRuneRegular(this.pool, sid, event, payload, {
            findDais: (parent) => this.#findOwnedDais(parent),
            progress: (parent) => this.#ritualCall('progress', parent),
            destroy: (parent, flags) => this.destroyAsset(parent, flags),
        });
        if (table === 0x507950) return runDaisHandle(this.pool, sid, event, count, payload, {
            stage: (parent, frame) => RawTempleRitual.stageFromCount(frame, this.fortSaveVirtual.level(parent)),
            frame: (parent, value, flags) => this.frame.set(parent, value, flags),
            sacrificeAdvance: (parent) => this.#ritualCall('sacrificeAdvance', parent),
            ritual: (parent) => this.#ritualCall('ritual', parent),
            damageable: (parent, code, number, value) => this.#resourceDamageableRegular(parent, code, number, value),
        });
        if (table !== 0x5076b8) throw new Error('다른 의식 정기 가상 표');
        const altarHooks = {
            dais: (parent) => RawDaisDeletion.findTypeAt(this.pool, this.hash, this.types, parent, this.#gameAux.daisType),
            priest: (parent) => {
                const type = this.#gameAux.priestType;
                if (!type) throw new Error('제단 specialized kind0은 일반 Carrier wildcard와 다르다');
                return this.carrierPre.findContained(parent, 0, type, 0, false);
            },
            boss: () => this.#authority.boss,
            alliance: (original, owner) => {
                if (original > 8 || owner > 8) throw new RangeError('제단 자동 해방 동맹 인덱스');
                const table = this.#playerAllianceTable;
                if (!table) throw new Error('제단 정기의 현재 Player owner 미연결');
                return table[(original + owner * 9) | 0] | 0;
            },
            release: (parent) => this.#ritualCall('release', parent),
            removeAnimation: (parent) => this.#ritualCall('removeAnimation', parent),
            escapeFrame: (parent, number) => this.#ritualCall('escapeFrame', parent, number),
            advance: (parent, delta, flags) => new RawFrameAdvance(this.pool, this.frames, this.frame).advance(parent, delta, flags),
            frame: (parent, value, flags) => this.frame.set(parent, value, flags),
            destroy: (parent, flags) => this.destroyAsset(parent, flags),
            reserveShared: () => {
                if (this.#ritualReservation) throw new Error('제단 SharedRegular 실제 확보 중첩');
                this.#ritualReservation = new RegularProcess(0, 0);
                return true;
            },
            addShared: (parent, code, value) => {
                if (!this.#ritualReservation) throw new Error('제단 SharedRegular 실제 확보 누락');
                this.#ritualReservation = null;
                this.processes.host.addSharedRegular(parent, code, value);
            },
            randomInt: (low, high) => {
                const get = this.#resourceDevices?.random;
                if (typeof get !== 'function') throw new Error('제단의 같은 현재 게임 난수 미연결');
                if (high <= low) throw new Error('제단 실제 정수 난수 범위');
                return ((get().next((high - low) >>> 0) | 0) + low) | 0;
            },
            randomFloat: (low, high) => {
                const get = this.#resourceDevices?.random;
                if (typeof get !== 'function') throw new Error('제단의 같은 현재 게임 난수 미연결');
                return Math.fround(get().next(65536) * (Math.abs(high - low) / 65536) + low);
            },
            sound: (x, y, name, flags) => {
                const play = this.#flareDevices?.sound;
                if (typeof play !== 'function') throw new Error('제단의 현재 위치 음향 미연결');
                play(x, y, name, flags);
            },
            damageable: (parent, code, number, value) => this.#resourceDamageableRegular(parent, code, number, value),
        };
        return runAltarRegular(this.pool, this.frames, sid, event, count, payload, this.#getAltarState(), altarHooks);
    }

    // 신전(Vortex) 장기 정기 상태이다. 현재 Fort 모드·권한·진단의 같은 장기 주소를 빌리며 값 사본을 만들지 않는다. (2026-12-08 WB04-E1830)
    #getVortexState() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('신전의 실제 Native 장치 미연결');
        if (!this.#vortexState) {
            const state = new AssetRegularState();
            state.sharedFortMode = () => this.ownerMode.fort;
            state.sharedAuthority = this.#authority;
            state.checkingForms = () => this.checking();
            this.#vortexState = state;
        }
        return this.#vortexState;
    }

    // 실제 현재 Construction 장치(상승·섬 순회·지역 조회)만 결합한다. 게임 상태·난수는 초기화하지 않는다. (2026-12-08 WB04-E1830)
    bindVortexDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || !devices || typeof devices.ascend !== 'function' || typeof devices.foreignIslands !== 'function' || typeof devices.islandNumber !== 'function' || this.#vortexDevices) throw new TypeError('장기 신전의 실제 Construction 장치 미연결');
        this.#vortexDevices = { ascend: devices.ascend, foreignIslands: devices.foreignIslands, islandNumber: devices.islandNumber };
    }

    // 현재 World의 큰 신전 후단만 약하게 빌린다. 순수 장기 상태·물리는 초기화하지 않는다. (2026-12-08 WB04-E1830)
    bindVortexRuntime(runtime) {
        return this.#bindFormRuntime('vortex', runtime, '신전 실제 큰 Runtime 대여 중복/누락');
    }

    // 선택된 큰 신전 후단을 실제 전체 owner pin 동안 함수 사본으로 호출한다. 문구는 원문 VortexCall과 같다. (2026-12-08 WB04-E1830)
    #vortexCall(name, ...args) {
        const current = this.#formRuntimes.get('vortex')?.deref();
        if (!current) throw new Error('신전의 실제 현재 큰 Runtime 미연결');
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('신전의 실제 전체 pin 미연결');
        const hold = pin();
        if (!hold) throw new Error('신전의 실제 전체 owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error('신전의 선택된 큰 후단 미연결');
            return call(...args);
        } finally { releaseRuntimePin(hold); } // 신전 후단의 함수 선택부터 복귀까지 보유한다.
    }

    // 신전 네 VT의 공통 4dc220/thunk 를 같은 장기 현재 본문에 분배한다. (2026-12-08 WB04-E1830)
    #vortexRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('신전의 실제 Native 장치 미연결');
        const state = this.#getVortexState();
        const devices = {
            frame: (parent, frame, flags) => this.frame.set(parent, frame, flags),
            advance: (parent, delta, flags) => { new RawFrameAdvance(this.pool, this.frames, this.frame).advance(parent, delta, flags); },
            random: (limit) => {
                const get = this.#resourceDevices?.random;
                if (typeof get !== 'function') throw new Error('신전의 같은 실제 게임 난수 미연결');
                return get().next(limit);
            },
        };
        const hooks = {
            ascendTick: (parent, times) => {
                const call = this.#vortexDevices?.ascend;
                if (typeof call !== 'function') throw new Error('신전의 같은 장기 상승 본문 미연결');
                return call(parent, times);
            },
            countForeignOwnedIslands: (owner) => {
                const call = this.#vortexDevices?.foreignIslands;
                if (typeof call !== 'function') throw new Error('신전의 실제 현재 섬 순회 미연결');
                return call(owner);
            },
            playerLeavingNotice: (owner) => this.#vortexCall('leavingNotice', owner),
            state: (parent, word) => {
                const raw = this.pool.allocated(parent);
                raw[12] = word & 255;
                raw[13] = (word >>> 8) & 255;
                if (this.pool.slot(parent)[10] === this.#gameAux.stateNotifyType) this.building.notifySurface(parent);
            },
            suppressLeaveRequest: () => this.links.mission,
            islandNumber: (x, y) => {
                const call = this.#vortexDevices?.islandNumber;
                if (typeof call !== 'function') throw new Error('신전의 실제 현재 지역 getter 미연결');
                return call(x, y);
            },
            requestLeave: (parent, island) => this.#vortexCall('leave', parent, island),
            descend: (x, y) => this.#vortexCall('descend', x, y),
        };
        return runVortexRegular(this.pool, this.frames, state, hooks, devices, (parent, code, times, value) => this.#resourceDamageableRegular(parent, code, times, value), sid, event, count, payload);
    }

    // 거주 구역의 장기 조사 최대값을 변경이나 새 조사 없이 읽는다.
    get residenceMaximumScan() { return this.#residenceMaximumScan; }

    // Native Session도 World 없는 Host와 같은 장기 거주 구역 본문을 실행한다.
    residenceRegular(sid, event, count, payload) { return this.#residenceRegular(sid, event, count, payload); }

    // Native Session이 장기 본문으로 보낼 현재 가상 표인지 확인한다. 미지 가상 표와 힐 등 별도 Session 사건은 포함하지 않는다.
    handlesNativeSessionRegular(table) { return NATIVE_SESSION_REGULAR_VTABLES.has(table >>> 0); }

    // Native Session의 지정 사건만 World 없는 Host와 같은 장기 처리기로 보낸다. 사용: 현재 SID와 원래 사건·횟수·payload를 전달한다.
    nativeSessionRegular(sid, event, count, payload) {
        const raw = this.pool.slot(sid), table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
        if (!this.usesNativeTransmissionDevices() || !this.handlesNativeSessionRegular(table)) throw new Error('Native Session의 장기 Regular 가상 표 계약 불일치');
        return this.#handleDefaultRegular(sid, event, count, payload);
    }

    // 첫 메뉴 전 실제 현재 지형/테마 장치만 결합한다. 게임 상태·난수는 초기화하지 않는다. (2026-12-08 WB04-E1831)
    bindResidenceDevices(terrain, theme) {
        if (!this.usesNativeTransmissionDevices() || !terrain || typeof terrain !== 'object' || typeof theme !== 'function' || this.#residenceTerrain || this.#residenceTheme) throw new TypeError('거주 구역의 실제 최초 장치 계약');
        this.#residenceTerrain = terrain;
        this.#residenceTheme = theme;
    }

    // Fort 전용 Dude 생성 효과만 현재 World 수명으로 빌린다. 장기 상태·장식 본문은 초기화하지 않는다. (2026-12-08 WB04-E1831)
    bindResidenceRuntime(runtime) {
        return this.#bindFormRuntime('residence', runtime, '거주 구역 현재 Runtime 대여 계약');
    }

    // 선택된 Dude 생성 효과를 실제 전체 owner pin 동안 함수 사본으로 호출한다. 문구는 원문 ResidenceCall과 같다. (2026-12-08 WB04-E1831)
    #residenceCall(name, ...args) {
        const current = this.#formRuntimes.get('residence')?.deref();
        if (!current) throw new Error('거주 구역 Dude의 실제 현재 Runtime 미연결');
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('거주 구역 Dude의 실제 전체 pin 미연결');
        const hold = pin();
        if (!hold) throw new Error('거주 구역 Dude의 실제 전체 owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error('거주 구역 Dude의 선택된 실제 본문 미연결');
            return call(...args);
        } finally { releaseRuntimePin(hold); } // 주민 생성·이동 후단의 예외에서도 같은 보유를 반납한다.
    }

    // 거주 구역(Residence) 1VT의 같은 장기 본문을 현재 주민/장식/지면 장치와 Fort 전용 Dude 부모에 연결한다. (2026-12-08 WB04-E1831)
    #residenceRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('거주 구역의 실제 Native 장치 미연결');
        const hooks = {
            random: () => {
                const get = this.#resourceDevices?.random;
                if (typeof get !== 'function') throw new Error('거주 구역 같은 현재 난수 미연결');
                return get();
            },
            notify: (parent) => { this.building.notifySurface(parent); },
            frame: (parent, value, flags) => this.frame.set(parent, value, flags),
            surface: (x, y) => rawPathSurfaceAt(this.hash, x, y),
            owner: (parent, owner) => { this.setAssetOwner(parent, owner); },
            element: (temple) => this.types[this.pool.slot(temple)[10]].theme,
            themeMode: () => {
                const get = this.#residenceTheme;
                if (typeof get !== 'function') throw new Error('거주 구역 현재 테마 장치 미연결');
                return get();
            },
            decorationType: () => {
                const terrain = this.#residenceTerrain;
                if (!terrain) throw new Error('거주 구역 현재 지형 TYPE owner 미연결');
                return terrain.fringeType;
            },
            recordScan: (scanned) => { if (this.#residenceMaximumScan <= scanned) this.#residenceMaximumScan = scanned; },
            dude: (parent) => {
                const effects = {
                    entrance: (source) => this.#residenceCall('entrance', source),
                    spawn: (x, y, owner) => this.#residenceCall('spawn', x, y, owner),
                    task: (born, code, delay) => { this.#residenceCall('task', born, code, delay); },
                    assertion: () => { this.assertDisplay('srcSid', '.\\Dude.cpp', 0x1b5); },
                };
                runResidenceDudeSpawn(this.pool, this.ownerMode.fort, this.sidLists.dudes, this.sidLists.providers, parent, effects);
            },
        };
        return runResidenceRegular(this.pool, this.hash, this.types, this.frames, this.sidLists.temples, sid, event, count, payload, hooks);
    }

    // 현재 World의 큰 Factory 후단(업그레이드 그림 begin·완료 finish·상위 플레어 flare)만 약하게 빌린다. 난수/프레임/권한은 재설정하지 않는다. (2026-12-08 WB04-E1831)
    bindFactoryRegularRuntime(runtime) {
        return this.#bindFormRuntime('factory', runtime, 'Factory 현재 큰 후단 대여 중복/누락');
    }

    // 선택된 큰 Factory 후단을 실제 전체 owner pin 동안 함수 사본으로 호출한다. 문구는 원문 FactoryCall과 같다. (2026-12-08 WB04-E1831)
    #factoryCall(name, ...args) {
        const current = this.#formRuntimes.get('factory')?.deref();
        if (!current) throw new Error('Factory의 실제 현재 큰 Runtime 미연결');
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('Factory의 실제 전체 pin 미연결');
        const hold = pin();
        if (!hold) throw new Error('Factory의 실제 전체 owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error('Factory의 선택된 실제 큰 본문 미연결');
            return call(...args);
        } finally { releaseRuntimePin(hold); } // 업그레이드 후단의 정상·예외 복귀를 같은 범위로 닫는다.
    }

    // 현재 레벨의 글자 구간(TYPE+130/+170)을 읽는다. 범위를 벗어난 레벨은 원문과 같은 문구로 거부한다. (2026-12-08 WB04-E1831)
    #factoryLetterRun(parent, level) {
        if (level < 0 || level >= 16) throw new RangeError('Factory의 현재 상태 프레임 물리 범위');
        return this.frames[this.pool.slot(parent)[10]].run(String.fromCharCode(65 + level));
    }

    // Factory 2VT의 같은 장기 본문을 현재 레벨/프레임/난수와 선택된 큰 업그레이드 효과에 연결한다. (2026-12-08 WB04-E1831)
    #factoryRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Factory의 실제 Native 장치 미연결');
        const hooks = {
            level: (parent) => this.fortSaveVirtual.level(parent) | 0,
            firstFrame: (parent, level) => this.#factoryLetterRun(parent, level).first,
            frameCount: (parent, level) => this.#factoryLetterRun(parent, level).count,
            random: (limit) => {
                const get = this.#resourceDevices?.random;
                if (typeof get !== 'function') throw new Error('Factory의 실제 같은 게임 난수 미연결');
                const random = get();
                if (!limit) { random.next(1); throw new Error('Factory 원문 난수0범위 나눗셈'); }
                return random.next(limit >>> 0);
            },
            frame: (parent, value, flags) => this.frame.set(parent, value, flags),
            advance: (parent, delta, flags) => { new RawFrameAdvance(this.pool, this.frames, this.frame).advance(parent, delta, flags); },
            begin: (parent, value) => { this.#factoryCall('begin', parent, value); },
            finish: (parent) => this.#factoryCall('finish', parent),
            flare: (parent, number, code) => { this.#factoryCall('flare', parent, number, code); },
            damageable: (parent, code, times, value) => this.#resourceDamageableRegular(parent, code, times, value),
        };
        return runFactoryRegular(this.pool, sid, event, count, payload, hooks);
    }

    // 첫 메뉴 전 같은 Client의 현재 Player 두 owner 주소만 결합한다. 값·모드는 초기화하지 않는다. (2026-12-08 WB04-E1831)
    bindPlayerRegularState(state) {
        if (!this.usesNativeTransmissionDevices() || !state || typeof state !== 'object' || this.#playerRegularState) throw new TypeError('Player 정기의 실제 최초 현재 전역 계약');
        this.#playerRegularState = state;
    }

    // 같은 현재 Template 후단 대여만 갱신한다. 장기 정기를 재생성하지 않는다. (2026-12-08 WB04-E1831)
    bindPlayerRegularRuntime(runtime) {
        return this.#bindFormRuntime('player', runtime, 'Player 정기의 실제 Template 대여 중복/누락');
    }

    // 원문 new28 한 개의 실제 확보 실패를 보존한다. 성공 상수를 쓰지 않는다. (2026-12-08 WB04-E1831)
    #reservePlayerRegular() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Player 예약의 Native 장치 미연결');
        if (this.#playerRegularReservation) throw new Error('Player 실제 Regular 확보 중첩');
        this.#playerRegularReservation = new RegularProcess(0, 0);
        return true;
    }

    // 같은 확보 메모리에 Regular를 구성하고 현재 Host에 부착한다. 부착 뒤 현재 시각은 Host가 쓴다. (2026-12-08 WB04-E1831)
    #constructPlayerRegular(sid, event, payload) {
        if (!this.#playerRegularReservation) throw new Error('Player 실제 Regular 생성 전 확보 누락');
        const process = this.#playerRegularReservation;
        this.#playerRegularReservation = null;
        process.initializeDetached(event, payload);
        const attached = this.processes.host.attachRegular(process, sid);
        if (!attached) throw new Error('Player 실제 Regular 부착 실패');
    }

    // Player 1VT의 같은 장기 본문을 현재 두 owner·전투 모드와 실제 로그/예약/Template 장치에 연결한다. (2026-12-08 WB04-E1831)
    #playerRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices() || !this.#playerRegularState) throw new Error('Player 정기의 실제 현재 전역 미연결');
        const raw = this.pool.slot(sid);
        const table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
        if (table !== 0x50ee08) throw new Error('다른 Player 정기 가상 표');
        const state = this.#playerRegularState;
        if (raw[34] !== state.battleOwner || !count) return payload;
        if (event === 1) {
            this.traceGraph(29, 'SORE LOSER TEST: ');
            if (this.ownerMode.battle) {
                this.traceGraph(29, 'STARTING.\n');
                if (this.#reservePlayerRegular()) this.#constructPlayerRegular(sid, 2, 60.0);
                return 0.0;
            }
            this.traceGraph(29, 'NOT STARTING YET.\n');
            return payload;
        }
        if (event === 2) {
            if (this.ownerMode.battle) {
                const current = this.#formRuntimes.get('player')?.deref();
                if (!current) throw new Error('Player 정기의 실제 현재 Template Runtime 미연결');
                const pin = current.pin;
                if (typeof pin !== 'function') throw new Error('Player Template의 실제 전체 Runtime pin 미연결');
                const hold = pin();
                if (!hold) throw new Error('Player Template의 실제 전체 Runtime owner 반납');
                try {
                    const read = current.state;
                    if (typeof read !== 'function') throw new Error('Player 정기의 실제 현재 State getter 미연결');
                    const bytes = read(state.templateOwner);
                    if (!bytes || bytes.length === 0) throw new RangeError('Player 실제Template State BYTE 누락');
                    bytes[0] |= 4;
                    const changed = current.changed;
                    if (typeof changed !== 'function') throw new Error('Player 정기의 실제 현재 Template Notify 미연결');
                    changed(state.templateOwner);
                } finally { releaseRuntimePin(hold); } // State 읽기와 통지가 끝날 때까지 하나의 실제 보유를 유지한다.
            }
            return 0.0;
        }
        this.assertDisplay('0', '\\Ns\\O\\Player.cpp', 0x41d);
        return payload;
    }

    // 끝 칸 변환의 기존 본문과 현재 공통 장치를 사용하며 실제 World 대여를 만들지 않는다. (2026-12-08 WB04-E1832)
    #getBridgeEvents() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 다리 Regular의 Native 판본 계약');
        if (!this.#bridgeEvents) {
            const objects = this.#surfaceObjects();
            const hooks = makeBridgeNeighborHooks(this.neighbors, {
                notifySurface: objects.notifySurface,
                create: (type) => this.createAsset(type, 0),
                destroy: (sid, flags) => { this.destroyAsset(sid, flags); },
                setOwner: (sid, owner) => { this.setAssetOwner(sid, owner); },
                pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
            });
            const storage = this;
            const state = {
                get authority() { return storage.#authority.boss; },
                get debugKeep() { return storage.#nativeDestroyMode.debugKeep; },
                get bridgeType() { return storage.links.bridgeType; },
            };
            this.#bridgeEvents = new RawBridgeEvents(this.pool, state, hooks);
        }
        return this.#bridgeEvents;
    }

    // 현재 TYPE+44/+48과 같은 고정 81DWORD 동맹/편집/지도·부모를 사용하는 정기다. (2026-12-08 WB04-E1832)
    #getArcSpire() {
        if (!this.usesNativeTransmissionDevices() || !this.#rewardDevices?.editor) throw new Error('아크의 실제 현재 편집 장치 미연결');
        if (!this.#arcSpire) {
            const alliances = this.#playerAllianceTable;
            if (!alliances) throw new Error('아크의 실제 고정 동맹 owner 미연결');
            const hooks = {
                range: (parent) => this.types[this.pool.slot(parent)[10]].range,
                damageRate: (parent) => this.types[this.pool.slot(parent)[10]].damagePerSecond,
                link: (parent, other) => this.arcLink?.(parent, other) ?? null,
                // 좌표 검색은 SID 기준 findTypeAt이 아니라 점 기준 findTypeAtPoint를 쓴다(y 좌표를 TYPE으로 읽던 결함, 2026-12-22 E2931).
                find: (x, y, type) => RawDaisDeletion.findTypeAtPoint(this.pool, this.hash, this.types, x, y, type),
                // 영역 안 객체를 finder 로 순회하며 consume 함수에 넘긴다.
                iterate: (area, consume) => { const finder = new RawSquidFinder(this.pool, this.hash, this.types); for (let current = finder.begin(area, 1); current; current = finder.next()) consume(current); },
                beam: (source, target) => { this.#attackCall('beam', source, target); },
                damage: (target, amount, owner, source) => { this.#attackCall('damage', target, amount, owner, source); },
                setFrame: (parent, frame, flags) => this.frame.set(parent, frame, flags),
                damageable: (parent, event, count, payload) => this.#resourceDamageableRegular(parent, event, count, payload),
            };
            const storage = this;
            const state = { get editor() { const editor = storage.#rewardDevices?.editor; return editor ? editor.value : 0; } };
            this.#arcSpire = new RawArcSpire(this.pool, this.types, this.frames, this.spots, alliances, state, hooks);
        }
        return this.#arcSpire;
    }

    // 원문 new28 한 개의 실제 확보 실패를 보존하며 성공 상수를 쓰지 않는다. (2026-12-08 WB04-E1832)
    #reserveAttackRegular() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('공격 정기 예약의 Native 장치 미연결');
        if (this.#attackReservation) throw new Error('공격 정기 실제 확보 중첩');
        this.#attackReservation = new RegularProcess(0, 0);
        return true;
    }

    // 확보했던 같은 주소의 생성/현재 역할/시각은 실제 Host에 한 번 맡긴다. (2026-12-08 WB04-E1832)
    #constructAttackRegular(sid, event, payload) {
        if (!this.#attackReservation) throw new Error('공격 정기 생성 전 실제 확보 누락');
        const process = this.#attackReservation;
        this.#attackReservation = null;
        process.initializeDetached(event, payload);
        const attached = this.processes.host.attachRegular(process, sid);
        if (!attached) throw new Error('공격 정기 실제 부착 실패');
    }

    // 같은 현재 친군사격/권한/역할과 실제 검색·예약·송신·수신을 공유한다. (2026-12-08 WB04-E1832)
    #getAcidFence() {
        if (!this.usesNativeTransmissionDevices() || !this.#rewardDevices?.editor || !this.#playerRegularState) throw new Error('애시드 실제 현재 편집/로컬 owner 미연결');
        if (!this.#acidFence) {
            const alliances = this.#playerAllianceTable;
            if (!alliances) throw new Error('애시드 실제 고정 동맹 owner 미연결');
            const aux = this.#gameAux;
            const special = createAcidFenceTypeRoles(aux); // 실제 공격과 원본 관측 검사가 같은 장기 TYPE 뷰를 사용한다.
            const zapState = {
                get altar() { return aux.altarType; },
                get growingIceTower() { return aux.growingRainBlockerType; },
            };
            const zap = new RawAcidZap(this.pool, this.types, zapState, { message: 0x61, protocol: 1, length: 11 }, {
                sound: (x, y, name, loop) => {
                    if (loop) throw new Error('애시드 실제 단발 위치 소리의 loop 불일치');
                    const play = this.#flareDevices?.sound;
                    if (typeof play !== 'function') throw new Error('애시드 실제 위치 소리 미연결');
                    play(x, y, name, 0);
                },
                dissolve: (target, first, second, orientation) => { this.#attackCall('dissolve', target, first, second, orientation); },
                destroy: (target, flags) => { this.destroyAsset(target, flags); },
            });
            const hooks = {
                range: (parent) => this.types[this.pool.slot(parent)[10]].range,
                // 좌표 검색은 SID 기준 findTypeAt이 아니라 점 기준 findTypeAtPoint를 쓴다(y 좌표를 TYPE으로 읽던 결함, 2026-12-22 E2931).
                find: (x, y, type) => RawDaisDeletion.findTypeAtPoint(this.pool, this.hash, this.types, x, y, type),
                // 영역 안 객체를 finder 로 순회하며 consume 함수에 넘긴다.
                iterate: (area, consume) => { const finder = new RawSquidFinder(this.pool, this.hash, this.types); for (let current = finder.begin(area, 1); current; current = finder.next()) consume(current); },
                reserveRegular: () => this.#reserveAttackRegular(),
                regular: (parent, event, payload) => { this.#constructAttackRegular(parent, event, payload); },
                damage: (target, amount, owner, source) => { this.#attackCall('damage', target, amount, owner, source); },
                broadcast: (packet) => {
                    const send = this.#transmissionDevices?.broadcast;
                    if (typeof send !== 'function') throw new Error('애시드 현재 실제 방송 장치 미연결');
                    send(packet);
                },
                assertion: (line) => {
                    const expressions = { 0x2fa: 'zd.victimSid == s.getSid()', 0x2fb: 'zd.aSid == getSid()', 0x2fc: 'zd.bSid == otherPole.getSid()', 0x2fd: 'zd.xOriented == xOriented' };
                    const expression = expressions[line];
                    if (!expression) throw new Error('애시드 다른 송신 후 진단');
                    this.assertDisplay(expression, '\\Ns\\O\\Periodicharmer.cpp', line);
                },
                setFrame: (parent, frame, flags) => this.frame.set(parent, frame, flags),
            };
            const storage = this;
            const playerState = this.#playerRegularState;
            const state = {
                get boss() { return storage.#authority.boss; },
                get editor() { const editor = storage.#rewardDevices?.editor; return editor ? editor.value : 0; },
                get localOwner() { return playerState.battleOwner; },
            };
            const friendlyFire = () => this.#gameAux.missionSettings()[3];
            this.#acidFence = new RawAcidFence(this.pool, this.types, this.frames, this.spots, alliances, state, friendlyFire, special, zap, hooks);
        }
        return this.#acidFence;
    }

    // Host 재진입도 현재 Frame/역할/동맹과 같은 전처리/재생성을 사용한다. (2026-12-08 WB04-E1832)
    #getFenceRegular() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('썬 바리케이드 장기 정기 장치 미연결');
        if (!this.#fenceRegular) {
            const hooks = {
                neighbor: (sid, direction) => this.fenceNeighbors().neighbor(sid, direction),
                clearMarkers: (sid, other) => { this.fenceMarkerClear().clear(sid, other); },
                clearLine: (points) => { this.fenceLine().clear(points); },
                connections: (sid) => this.fenceNeighbors().connections(sid),
                reserveRegular: () => this.#allocateResourceRegular(),
                addRegular: (sid, event, payload) => { this.#constructResourceRegular(sid, event, payload); },
                refreshNeighbors: (sid) => { this.fenceLifetime.refresh(sid); },
                rebuild: (sid) => { this.fenceRebuild().rebuild(sid); },
                damageable: (sid, event, count, payload) => this.#resourceDamageableRegular(sid, event, count, payload),
            };
            this.#fenceRegular = new RawFenceRegular(this.pool, this.frames, this.frame, hooks);
        }
        return this.#fenceRegular;
    }

    // 내용물 미리보기 타이머의 미부착 24바이트를 한 개만 확보한다. 첫 사용에 본문(현재 시각/소리 TYPE/부착/만료 삭제/머리 Form 진단)을 만들며 부착은 같은 확보 객체에 대해서만 허용한다. (2026-12-08 WB04-E1827)
    #allocateContentPreview() {
        if (this.#pendingContentPreview) throw new Error('장기 내용물 타이머 확보 메모리 중복');
        if (!this.#contentPreviewLogic) {
            this.#contentPreviewLogic = new RawContentPreviewProcess(this.pool, { now: () => this.processes.state.now, processType: () => this.#gameAux.soundProcessType }, {
                attach: (fields, parent, type, flags) => {
                    const pending = this.#pendingContentPreview;
                    if (!pending || pending.fields !== fields) throw new Error('장기 내용물 타이머 실제 확보 메모리 불일치');
                    this.#pendingContentPreview = null;
                    this.processes.host.attach(pending, type, parent, flags);
                },
                destroy: (parent, flags) => { this.destroyAsset(parent, flags); },
                assertion: () => { this.assertDisplay('parent->getHead() != 0', '\\Ns\\O\\Baseprocess.cpp', 0xa4); },
            });
        }
        this.#pendingContentPreview = new ContentPreviewProcess(this.#contentPreviewLogic, new ContentPreviewFields());
        return true;
    }

    // 현재 World의 큰 주문 후단(시전 플레어 notice·전체 대상 검색 targets·전체 효과 수신 receive)을 약하게 빌린다. 두 번째 대여는 앞의 것이 살아 있는 한 거부하며 반환 release 는 자기 대여만 푼다. (2026-12-08 WB04-E1828)
    bindBombRuntime(runtime) {
        return this.#bindFormRuntime('bomb', runtime, '현재 Bomb 후단 대여 중복/누락');
    }

    // 선택된 큰 주문 후단을 살아 있는 대여에서 꺼내 실제 전체 owner pin 을 호출 동안 보유한 채 함수 사본으로 호출한다. 후단별 미연결 문구는 원문 연결과 같다. (2026-12-08 WB04-E1828)
    #bombCall(name, missing, ...args) {
        const current = this.#formRuntimes.get('bomb')?.deref();
        if (!current) throw new Error(missing.runtime);
        const pin = current.pin;
        if (typeof pin !== 'function') throw new Error('선택된 큰 후단의 실제 전체 Runtime pin 미연결');
        const owner = pin();
        if (!owner) throw new Error('선택된 큰 후단의 실제 전체 Runtime owner 반납');
        try {
            const call = current[name];
            if (typeof call !== 'function') throw new Error(missing.body);
            return call(...args);
        } finally { releaseRuntimePin(owner); } // 선택된 후단의 성공·예외와 본문 누락 모두 같은 대여를 반납한다.
    }

    // 주문 정기(41e6a0) 16VT 의 장기 본문을 처음 한 번 구성한다. 현재 권한은 같은 장기 권한, 로컬 소유자는 실제 PostPop 장치, TYPE 별 첫 프레임/시전 시간은 호출 시점의 현재 값이며,
    // 검색 배열 400바이트는 확보 더미로 추적하고 시전 플레어/대상 검색/효과 수신만 현재 World 대여를 요구한다. (2026-12-08 WB04-E1828)
    #getBombRegular() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') throw new Error('장기 Bomb의 실제 PATCH Client 장치 미연결');
        if (!this.#bombRegular) {
            this.#getBombCastTimes();
            const owner = this;
            if (!this.#bombState) {
                // 보호 PE 의 헤더 5f01 과 00544c6c 의 최초 BSS WORD 0(패킷 작성 때 최소 4 로 올림)을 유지한다.
                const state = { effect: { message: 0x5f, protocol: 1, length: 0 } };
                // 권한과 로컬 소유자는 복사하지 않고 읽는 위치마다 현재 값을 가져온다.
                Object.defineProperty(state, 'boss', { get: () => this.#authority.boss });
                Object.defineProperty(state, 'localOwner', { get: () => { const read = this.#postPopDevices?.localOwner; if (typeof read !== 'function') throw new Error('장기 Bomb의 실제 현재 Player getter 미연결'); return read(); } });
                this.#bombState = state;
            }
            // 현재 TYPE 의 A 글자 구간 첫 프레임과 공유 시전 시간을 번호별로 살아 있게 읽는 188칸 표이다.
            const types = Array.from(this.types, (_, number) => ({
                get firstFrame() { if (number >= owner.frames.length) throw new RangeError('장기 Bomb의 현재 TYPE 물리 범위'); return owner.frames[number].run('A').first; },
                get castTime() { return owner.#getBombCastTimes()[number]; },
            }));
            this.#bombRegular = new RawBombRegular(this.pool, types, this.#bombState, {
                notice: (parent, count, event) => { this.#bombCall('notice', { runtime: '장기 Bomb의 실제 현재 시전 플레어 Runtime 미연결', body: '장기 Bomb의 실제 시전 플레어 본문 미연결' }, parent, count, event); },
                frame: (sid, frame, flags) => { this.frame.set(sid, frame | 0, flags); },
                animate: (sid, delta, flags) => { new RawFrameAdvance(this.pool, this.frames, this.frame).advance(sid, delta | 0, flags); },
                allocate: (bytes) => {
                    if (bytes !== 400) throw new Error('장기 Bomb의 원문 검색 할당 크기 불일치');
                    this.#bombSearchMemory.push(new Uint32Array(100));
                    return true;
                },
                targets: (parent, output) => this.#bombCall('targets', { runtime: '장기 Bomb의 실제 현재 대상 Runtime 미연결', body: '장기 Bomb의 실제 전체 대상 검색 미연결' }, parent, output),
                broadcast: (packet) => {
                    const send = this.#transmissionDevices?.broadcast;
                    if (typeof send !== 'function') throw new Error('장기 건설의 실제 Native mutable 방송 미연결');
                    send(packet);
                },
                receive: (player, connection, packet) => { this.#bombCall('receive', { runtime: '장기 Bomb의 실제 현재 효과 Runtime 미연결', body: '장기 Bomb의 실제 전체 효과 수신 미연결' }, player, connection, packet); },
                release: (bytes) => {
                    if (bytes !== 400 || this.#bombSearchMemory.length === 0) throw new Error('장기 Bomb의 실제 검색 메모리 해제 순서 오류');
                    this.#bombSearchMemory.pop();
                },
            });
        }
        return this.#bombRegular;
    }

    // 확보한 400바이트 검색 배열의 현재 개수이다. 누락 후단/예외 뒤 해제 여부를 진단한다. (2026-12-08 WB04-E1828)
    get bombSearchReservations() { return this.#bombSearchMemory.length; }

    // 현재 TYPE의 spawns를 최초 로드 뒤 같은 저장소에 유지하여 Session별 속성 사본을 만들지 않는다. (2026-12-09 WB04-E1837)
    bombSpawns() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078' || !this.#source || this.types.length !== 188) throw new Error('장기 Bomb의 같은 실제 spawns TYPE owner 미연결');
        if (!this.#bombSpawns) this.#bombSpawns = new Int32Array(this.types.length);
        if (!this.#bombSpawnsLoaded) {
            // 자산 정의의 spawns 수를 검사해 TYPE별 표에 담는다.
            for (const asset of this.#source.types()) {
                const count = typeNumber(asset.definition, 'spawns') ?? 0;
                const type = asset.block + 70;
                if (type >= this.#bombSpawns.length || !Number.isFinite(count) || count < -2147483648 || count > 2147483647) throw new RangeError('장기 Bomb 현재 spawns TYPE/정수 범위');
                this.#bombSpawns[type] = Math.trunc(count);
            }
            this.#bombSpawnsLoaded = true;
        }
        return this.#bombSpawns;
    }

    // Native Session이 같은 장기 주문 본문을 빌린다. typed Session은 지역 본문을 소유한다. (2026-12-09 WB04-E1837)
    get bombRegular() { return this.#getBombRegular(); }

    // 같은 호출별 mutable 버퍼를 현재 Native Player/Source 방송 장치에 직접 전달한다. (2026-12-09 WB04-E1837)
    broadcastAssetPacket(packet) {
        const send = this.#transmissionDevices?.broadcast;
        if (typeof send !== 'function') throw new Error('장기 건설의 실제 Native mutable 방송 미연결');
        send(packet);
    }

    // 사제(494580)의 사건 선택이다. 601 삭제와 그 밖의 Carrier 부모는 같은 장기 본문이고 602~605 고유 후단만 현재 World 의 실제 owner 를 pin 한 채 함수 사본으로 호출한다. (2026-12-08 WB04-E1827)
    #priestRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('사제 정기의 Native 장치 미연결');
        return runPriestRegular(sid, event, count, payload, {
            destroy: (parent, flags) => { this.destroyAsset(parent, flags); },
            carrier: (parent, code, number, value) => this.#getCarrierRegular().handle(parent, code, number, value),
            unique: (parent, code, number, value) => {
                const current = this.#formRuntimes.get('priest')?.deref();
                if (!current) throw new Error('사제 고유 정기의 실제 Runtime 미연결');
                const pin = current.pin;
                if (typeof pin !== 'function') throw new Error('사제 고유 정기의 실제 pin 미연결');
                const hold = pin();
                if (!hold) throw new Error('사제 고유 정기의 실제 owner 반납');
                try {
                    const call = current.unique;
                    if (typeof call !== 'function') throw new Error('사제 고유 정기의 실제 본문 미연결');
                    return call(parent, code, number, value);
                } finally { releaseRuntimePin(hold); } // 602~605의 정상·선택 실패·예외 뒤 callback 활성 수를 반납한다.
            },
        });
    }

    // 클라우드 플로터(42af60)의 정기이다. 사건 3은 현재 프레임만 진행하고 다른 사건은 같은 장기 Carrier 부모로 전달한다. (2026-12-08 WB04-E1827)
    #balloonRegular(sid, event, count, payload) {
        return this.balloonBody.cloudRegular(sid, event, count, payload,
            (parent, delta, flags) => { new RawFrameAdvance(this.pool, this.frames, this.frame).advance(parent, delta, flags); },
            (parent, code, times, value) => this.#getCarrierRegular().handle(parent, code, times, value));
    }

    // 충돌 효과(45a6e0)의 프레임 구간 지정/종료이며 같은 장기 Pool·TYPE 프레임·현재 가상 삭제를 쓴다. 난수/카메라/Session 대여는 만들지 않는다. (2026-12-08 WB04-E1826)
    #impactRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 충돌 Regular의 Native 판본 계약');
        return RawGunImpact.handleIn(this.pool, this.frames, this.frame, (object, flags) => this.destroyAsset(object, flags), sid, event, count, payload);
    }

    // 썬 디스크(469540)의 방향별 반복 프레임이다. event/count 는 원문도 읽지 않으며 현재 TYPE 의 프레임 수/방향 수를 같은 레코드에서 읽는다. (2026-12-08 WB04-E1826)
    #discRegular(sid, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 Disc Regular의 Native 판본 계약');
        return RawDiscRegular.handleIn(this.pool, this.frame, (type) => {
            if (type >= this.types.length) throw new RangeError('장기 Disc 현재 TYPE 범위');
            return { frameCount: this.types[type].frameCount, directions: this.types[type].directions };
        }, sid, payload, true);
    }

    // 현재 큰 가상98(피격) 분배를 World 수명 동안만 약하게 빌린다. 두 번째 대여는 앞의 것이 살아 있는 한 거부하며 반환 release 는 자기 대여만 푼다. (2026-12-08 WB04-E1826)
    bindDamageableRuntime(runtime) {
        return this.#bindFormRuntime('damageable', runtime, '현재 가상98 후단 대여 중복/누락');
    }

    // 장식/가장자리 팜(462420)의 수명 감소이다. 최대 HP 는 실제 Reward, 선택된 가상98 은 실제 전체 owner 를 보유한 채 함수 사본으로 호출하며 서버 권한은 호출 시점의 현재 값이다. (2026-12-08 WB04-E1826)
    #decorationRegular(sid, event, count, payload) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장식 Regular의 실제 Native 장치 미연결');
        return runDecorationRegular(this.pool, () => this.#authority.boss, sid, event, count, payload, {
            maxHitPoints: (parent) => this.reward.maxHitPoints(parent),
            hitPoints: (parent, amount, owner, attacker) => {
                const current = this.#formRuntimes.get('damageable')?.deref();
                if (!current) throw new Error('장식의 실제 현재 가상98 Runtime 미연결');
                if (typeof current.pin !== 'function') throw new Error('장식의 실제 전체 pin 미연결');
                const hold = current.pin();
                if (!hold) throw new Error('장식의 실제 전체 owner 반납');
                try {
                    const call = current.hitPoints;
                    if (typeof call !== 'function') throw new Error('장식의 선택된 실제 현재 가상98 본문 미연결');
                    call(parent, amount >>> 0, owner | 0, attacker);
                } finally { releaseRuntimePin(hold); }
            },
            destroy: (parent, flags) => this.destroyAsset(parent, flags),
            damageable: (parent, code, times, value) => this.#resourceDamageableRegular(parent, code, times, value),
        });
    }

    // 플레어의 같은 억제 시각(`{ value }` 현재 double)과 실제 위치 음향 장치를 첫 효과 전에 한 번 연결한다. 값 초기화/재생은 하지 않는다. (2026-12-08 WB04-E1826)
    bindFlareDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || this.#flareDevices || !devices?.suppression || typeof devices.suppression !== 'object' || !('value' in devices.suppression) || typeof devices.sound !== 'function') {
            throw new TypeError('플레어의 실제 최초 Client 장치 계약');
        }
        this.#flareDevices = { suppression: devices.suppression, sound: devices.sound };
    }

    // 플레어 본체를 처음 한 번만 구성한다. 구성은 장치/난수를 소비하지 않고 선택한 효과만 현재 값으로 읽는다. 난수는 자원 장치의 같은 현재 게임 난수다. (2026-12-08 WB04-E1826)
    get flare() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('플레어의 실제 Native 장치 미연결');
        if (!this.#flare) {
            const hooks = {
                processCount: () => this.processes.kernel.size | 0,
                create: (type, flags) => this.createAsset(type, flags),
                sourceHotspot: (parent) => {
                    const raw = this.pool.slot(parent);
                    const frame = (raw[36] | (raw[37] << 8) | (raw[38] << 16) | (raw[39] << 24)) | 0;
                    if (raw[10] >= this.shapes.length || frame < 0 || frame >= this.shapes[raw[10]].frames.length) throw new RangeError('플레어의 현재 SHP 기준점 물리 범위');
                    const header = this.shapes[raw[10]].frames[frame];
                    return [header.hotspotX, header.hotspotY];
                },
                owner: (parent, owner) => this.owner.set(parent, owner),
                pop: (parent, x, y, flags) => { this.popAsset(parent, x, y, flags); },
                reserveRegular: () => {
                    if (this.#flareReservation) throw new Error('플레어 Regular 실제 확보 중첩');
                    this.#flareReservation = new RegularProcess(0, 0);
                    return true;
                },
                addRegular: (parent, event, payload) => {
                    if (!this.#flareReservation) throw new Error('플레어 Regular 실제 확보 메모리 누락');
                    const process = this.#flareReservation;
                    this.#flareReservation = null;
                    process.initializeDetached(event, payload);
                    const attached = this.processes.host.attachRegular(process, parent);
                    if (!attached) throw new Error('플레어 Regular 실제 부착 실패');
                    attached.setNextTime(this.processes.state.now);
                },
                frame: (parent, frame, flags) => this.frame.set(parent, frame, flags),
                update: (parent) => this.display.update(this.pool.slot(parent)),
                destroy: (parent, flags) => this.destroyAsset(parent, flags),
                sound: (x, y, name, flags) => {
                    const play = this.#flareDevices?.sound;
                    if (typeof play !== 'function') throw new Error('플레어의 현재 위치 음향 미연결');
                    play(x, y, name, flags);
                },
            };
            const storage = this;
            const state = {
                get suppressedTime() {
                    const current = storage.#flareDevices?.suppression;
                    if (!current) throw new Error('플레어의 같은 현재 억제 시각 미연결');
                    return current.value;
                },
                get loadingDepth() { return storage.loadingDepth; },
                get type() { return storage.#gameAux.bombFlareType; },
            };
            // 같은 현재 게임 난수를 선택 위치마다 자원 장치에서 읽는다.
            const random = { next: (limit) => {
                const read = this.#resourceDevices?.random;
                if (typeof read !== 'function') throw new Error('플레어의 같은 현재 게임 난수 미연결');
                return read().next(limit);
            } };
            this.#flare = new RawFlare(this.pool, this.types, this.frames, random, state, hooks);
        }
        return this.#flare;
    }

    // 마나 볼트(Fountain)의 같은 현재 카메라(`CameraView`)와 위치 음향 장치를 첫 효과 전에 한 번 연결한다. (2026-12-08 WB04-E1826)
    bindManaDevices(devices) {
        if (!this.usesNativeTransmissionDevices() || this.#manaDevices || !devices?.camera || typeof devices.camera.project !== 'function' || typeof devices.sound !== 'function') {
            throw new TypeError('Fountain의 실제 최초 카메라/음향 계약');
        }
        this.#manaDevices = { camera: devices.camera, sound: devices.sound };
    }

    // 마나 볼트의 현재 간격/spacing 상태이며 같은 주소를 도착/주기 본문이 공유한다. (2026-12-08 WB04-E1826)
    get manaState() { return this.#manaState; }

    // 마나 볼트의 실제 현재 대상 검색·도착이다. 구성 중 장치를 호출하지 않으며 Host 예약은 선택한 효과에서만 만든다. (2026-12-08 WB04-E1826)
    get manaArrival() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Fountain의 실제 Native 도착 장치 미연결');
        if (!this.#manaArrival) {
            const state = this.#manaArrivalState;
            state.currentRegularType = () => this.#gameAux.regularProcessType;
            state.currentSharedRegularType = () => this.#gameAux.sharedRegularProcessType;
            state.currentDelay = () => this.#manaState.interval;
            this.#manaArrival = new RawManaBoltArrival(this.pool, this.hash, this.types, state, {
                sound: (x, y, name) => {
                    const play = this.#manaDevices?.sound;
                    if (typeof play !== 'function') throw new Error('Fountain의 실제 위치 음향 미연결');
                    play(x, y, name);
                },
                removeProcesses: (parent, type) => removeAttachedProcesses(this.processes, parent, type),
                reserveRegular: () => {
                    if (this.#manaReservation) throw new Error('Fountain의 실제 Regular 확보 중첩');
                    this.#manaReservation = new RegularProcess(0, 0);
                    return true;
                },
                addRegular: (parent, event, payload) => {
                    if (!this.#manaReservation) throw new Error('Fountain의 실제 Regular 확보 누락');
                    const process = this.#manaReservation;
                    this.#manaReservation = null;
                    process.initializeDetached(event, payload);
                    const attached = this.processes.host.attachRegular(process, parent);
                    if (!attached) throw new Error('Fountain의 실제 Regular 부착 실패');
                    attached.setNextTime(this.processes.state.now);
                },
                destroy: (parent, flags) => this.destroyAsset(parent, flags),
            });
        }
        return this.#manaArrival;
    }

    // 마나 볼트 주기 본문이다. 같은 장기 대상 검색·Frame·가상 공간과 현재 카메라를 선택 위치에서 읽는다. (2026-12-08 WB04-E1826)
    get manaRegular() {
        if (!this.usesNativeTransmissionDevices()) throw new Error('Fountain의 실제 Native 정기 장치 미연결');
        if (!this.#manaRegular) {
            // 분수(Fountain) 처리에 필요한 현재 카메라 투영을 확인해 돌려준다.
            const camera = () => {
                const current = this.#manaDevices?.camera;
                if (!current) throw new Error('Fountain의 현재 카메라 투영 미연결');
                return current;
            };
            this.#manaRegular = new RawManaBoltRegular(this.pool, this.types, this.frames, this.shapes, this.manaArrival, this.#manaState, {
                setFrame: (parent, value, flags) => this.frame.set(parent, value, flags),
                sound: (x, y, name) => {
                    const play = this.#manaDevices?.sound;
                    if (typeof play !== 'function') throw new Error('Fountain의 실제 위치 음향 미연결');
                    play(x, y, name);
                },
                project: (x, y) => { const point = camera().project(x, y); return [point.x, point.y]; },
                inverse: (x, y) => RawCursorPosition.screenToWorld(x, y, [camera().data.getUint32(0, true), camera().data.getUint32(4, true)]),
                unpop: (parent, flags) => this.unpopAsset(parent, flags),
                pop: (parent, x, y, flags) => { this.popAsset(parent, x, y, flags); },
                destroy: (parent, flags) => this.destroyAsset(parent, flags),
                // 저장한 TYPE 의 프레임 0 SHP 를 Rift SHP 접근(00419850)으로 읽는다. 범위 밖·미적재·해제 표식은 진단 뒤 현재 SHP 의 프레임 0 을 계속 쓰고, 그 SHP 가 없을 때만 오류이다.
                frameZero: (type) => {
                    const shape = this.shapes[type];
                    const record = this.types[type];
                    readRiftShapeFrame({ token: type, flags1: record.flags1, frameCount: shape.frameCount, loaded: shape.loaded, header: record.maxHitPoints }, 0, 0, {
                        typeNumber: (view) => view.token,
                        frameError: (number, frame, abstract) => this.recordDisplayFrameError(number, frame, abstract),
                        assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
                        shape: (selected, frame) => {
                            const current = this.shapes[selected];
                            if (!current.loaded || frame < 0 || frame >= (current.frames?.length ?? 0)) throw new RangeError('Fountain 진단 복귀 뒤 실제 SHP 범위');
                            return [0, 0];
                        },
                    });
                    const header = this.shapes[type].frames?.[0];
                    if (!header) throw new RangeError('Fountain 진단 복귀 뒤 실제 SHP 프레임 0 없음');
                    return header;
                },
            });
        }
        return this.#manaRegular;
    }

    // 피해는 현재 Client 효과, 건설 재시도는 실제 contained 조회와 같은 현재 전역을 사용한다. 다른 사건은 원문 공통 payload 반환이다. (2026-12-07 WB04-E1824)
    #resourceDamageableRegular(sid, event, count, payload) {
        if (event === this.#gameAux.damageRegularEvent) {
            const hit = this.#resourceDevices?.damageableRegular;
            if (typeof hit !== 'function') throw new Error('장기Damageable의실제피해사건미연결');
            return hit(sid, event, count, payload);
        }
        if (event === this.#gameAux.constructionRegularEvent) {
            if (this.pool.slot(sid)[40] & 1) {
                const lookup = new RawContainedLookup(this.pool, (object, flags) => {
                    const destroy = this.#resourceDevices?.destroy;
                    if (typeof destroy !== 'function') throw new Error('장기Form의현재가상삭제미연결');
                    destroy(object, flags);
                });
                if (!lookup.find(sid, this.#gameAux.constructionProcessType)) {
                    const start = this.#resourceDevices?.startConstruction;
                    if (typeof start !== 'function') throw new Error('장기Damageable의실제건설재시도미연결');
                    start(sid);
                }
            }
            return 0;
        }
        return payload;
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
            parentNotice: (parent, form, reason) => { if (this.usesNativeTransmissionDevices()) this.noticeContent(parent, form, reason); else new RawContentParentNotice(this.pool).notice(parent, form, reason); },
            command: (code, x, y) => { const command = this.#contentCommand; if (!command) throw new Error('공통 종속의 실제 입력 장치 미연결'); command(code, x, y); },
            assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
        });
        return this.#containedUnpop;
    }

    // 같은 실제 건물 공간 부모를 지연 구성하며 현재 다리·섬 종류와 진단을 매번 읽는다. (2026-12-07 WB04-E1818: Native 현재 섬 TYPE 결합 추가)
    get building() {
        if (!this.#building) {
            const building = new RawBuildingSpace(this.pool, this.hash, this.types, this.buildingSpaceState);
            if (this.usesNativePostPopDevices()) building.bindCurrentIslandType(() => this.#gameAux.terrainType);
            building.bindCurrentBridgeType(() => this.links.bridgeType);
            building.bindNotifyDiagnostics(() => this.checking(), (expression, file, line) => this.assertDisplay(expression, file, line));
            this.#building = building;
        }
        return this.#building;
    }

    // 공통 소유자 변경은 같은 장부와 모드를 공유한다. (2026-12-07 WB04-E1818)
    get owner() {
        if (!this.#owner) {
            const owner = new SquidOwner(this.pool, this.types, this.postPopState, this.ownerMode);
            owner.bindDiagnostics({ types: this.types, assertion: (expression, file, line) => this.assertDisplay(expression, file, line) });
            this.#owner = owner;
        }
        return this.#owner;
    }

    // 같은 공간/장부/표시와 현재 전송 경계를 사용하는 실제 Pop 부모다. (2026-12-07 WB04-E1818)
    get pop() {
        if (!this.#pop) {
            const pop = new SquidPop(this.pool, this.hash, this.spots, { display: this.display, postPop: this.postPop });
            pop.bindDiagnostics({
                checking: () => this.checking(),
                types: this.types,
                metamap: () => this.ownerMode.challenge,
                trace: (level, text) => this.traceGraph(level, text),
                assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
            });
            pop.setBuildingSpace(this.building);
            if (this.pool.edition === 'patch1078') pop.bindTransmission((sid, flags) => this.transmitPop(sid, flags));
            this.#pop = pop;
        }
        return this.#pop;
    }

    // 장기 Pop/Unpop/표시와 현재 TYPE 표를 빌리는 프레임 변경기다. (2026-12-07 WB04-E1818)
    get frame() {
        if (!this.#frame) {
            const frame = new SquidFrame(this.pool, this.types, makeSquidFrameHooks(this.pool, this.types, this.display, this.unpop, this.pop));
            if (this.pool.edition === 'patch1078') frame.bindCurrentTypes(this.types);
            this.#frame = frame;
        }
        return this.#frame;
    }

    // 장기 물리 조회 뒤 기존 World 와 동일한 공통 Unpop 을 수행한다. (2026-12-07 WB04-E1818)
    unpopAsset(sid, flags = 0) {
        const number = this.pool.slot(sid)[10];
        if (number >= this.types.length) throw new RangeError('장기 Unpop 현재 TYPE 물리 범위 오류');
        this.unpop.unpop(sid, this.types[number], flags);
        this.noteChanged();
    }

    // 기존 World 와 같은 가상 소유자 분배를 공유해 생산 dirty·섬 받침·신전 접두를 보존한다. (2026-12-07 WB04-E1818)
    setAssetOwner(sid, owner) {
        const book = this.postPopState;
        const dirtyBox = { get value() { return book.productionDirty; }, set value(value) { book.productionDirty = value >>> 0; } };
        const set = makeAssetOwnerDispatch(this.pool, this.links, dirtyBox, (object, player) => {
            if (this.usesNativeTransmissionDevices() && handlesVortexOwnerVtable(this.pool.slot(object))) {
                const body = this.#vortexOwner;
                if (typeof body !== 'function') throw new Error('장기 신전의 실제 가상 소유자 미결합');
                body(object, player);
            } else {
                this.owner.set(object, player);
            }
        });
        set(sid, owner);
        this.noteChanged();
    }

    // 현재 슬롯의 SHP 크기·좌표로 공간과 후처리를 등록한다. (2026-12-07 WB04-E1818)
    popAsset(sid, x, y, flags = 0) {
        const result = this.pop.popCurrent(sid, x, y, flags);
        if (result !== RAW_POP_RESULT.unchanged) this.noteChanged();
        return result;
    }

    // 현재 슬롯의 정확한 두 float 좌표로 다시 등록한다. (2026-12-07 WB04-E1818)
    repopAsset(sid, flags = 0) {
        const raw = this.pool.slot(sid);
        return this.popAsset(sid, floatAt(raw, 14), floatAt(raw, 18), flags);
    }

    // 현재 표시 대여에만 논리 변경을 알리고 장기 Factory 로 생성한다. (2026-12-07 WB04-E1818)
    createAsset(type, flags = 0) {
        this.noteChanged();
        return this.factory.create(type, flags);
    }

    // 현재 World가 없어도 같은 실제 Process Host와 공통/다리의 가상10을 결합하는 장기 Form 분배기다. 첫 사용에 한 번 만들며
    // Native 판본은 Depend/Gump/Content 호스트도 같은 분배기에 함께 등록한다(장기 Form 부모는 E1821~E1823에서 연결). (2026-12-07 WB04-E1820, 2026-12-08 WB04-E1825: E1820 당시 '미등록 오류' 설명을 현행화)
    get processFormDispatch() {
        if (!this.#processForms) {
            const forms = new SquidFormDispatch(this.pool, this.baseDestroy, this.#defaultProcessAssetHooks(), (sid, flags, hooks) => this.virtualDestroy.destroy(sid, flags, hooks));
            forms.bind(this.processes.host);
            // Native 판본은 감시/UI/내용물 본체도 같은 분배기에 등록한다.
            if (this.usesNativeTransmissionDevices()) { forms.bind(this.dependForms); forms.bind(this.gumpForms); forms.bind(this.contentLifetime); }
            this.#processForms = forms;
        }
        return this.#processForms;
    }

    // Native PATCH Session과 World 없는 경로가 같은 주소로 쓰는 장기 감시 본체다. 공장·TYPE·가상 삭제는 호출 위치에서 현재 장치를 읽는다. (2026-12-07 WB04-E1821)
    get dependForms() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') throw new Error('장기 Depend의 실제 PATCH Client 장치 미연결');
        if (!this.#dependForms) {
            // Form 전송은 같은 공장의 현재 Runtime/장기 기본 경계를 그대로 선택하므로 transmit을 따로 주지 않는다.
            const body = new DependFormHost(this.pool, this.baseDestroy, { notice: (watcher, watched, form) => this.#deliverDependNotice(watcher, watched, form), fallback: this.#defaultProcessAssetHooks() });
            body.bindCreation(this.factory, () => this.#gameAux.dependFormType, (expression, file, line) => this.assertDisplay(expression, file, line));
            body.bindUnpop(sid => this.factory.unpopForm(sid));
            body.bindVirtualDestroy((sid, flags) => { this.destroyAsset(sid, flags); }, parent => {
                if (this.checking() && !this.ownerMode.challenge && (this.pool.slot(parent)[11] & 2) && !this.#authority.boss) this.assertDisplay('inMetamapMode || !cont.isDead() || boss || yesIKnowThatIShouldntLookInsideMyselfDuringADestroy', '\\Ns\\O\\Squidfinder.cpp', 0x158);
            });
            this.#dependForms = body;
        }
        return this.#dependForms;
    }

    // Native PATCH Session과 World 없는 경로가 같은 주소로 쓰는 장기 UI 본체다. getter는 객체/TYPE/장치를 초기화하지 않고 같은 공장과 현재 Gump DWORD를 빌린다. (2026-12-07 WB04-E1822)
    get gumpForms() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') throw new Error('장기 Gump의 실제 PATCH Client 장치 미연결');
        if (!this.#gumpForms) {
            const body = new GumpFormHost(this.pool, this.factory, this.types, this.baseDestroy, { notice: (owner, parent) => this.#deliverGumpNotice(owner, parent), fallback: this.#defaultProcessAssetHooks() });
            body.bindCurrent(() => this.containedGumpType, (sid, flags) => { this.destroyAsset(sid, flags); });
            this.#gumpForms = body;
        }
        return this.#gumpForms;
    }

    // 각 통지에서 현재 World 대여와 실제 UI 등록표를 고른다. World 통지가 있으면 그 pin을, UI 등록표가 있으면 항상 그 pin을 호출 종료까지 보유하고(빈 pin 함수는 건너뛴다), 통지가 하나도 없으면 오류다. (2026-12-07 WB04-E1822)
    #deliverGumpNotice(owner, parent) {
        const current = this.#formRuntimes.get('gump')?.deref(), ui = this.#formRuntimes.get('gumpUi')?.deref();
        const runtimePin = current?.notice ? current.pin : null;
        let runtimeOwner = null, uiOwner = null;
        try {
            if (typeof runtimePin === 'function') runtimeOwner = runtimePin();
            const uiPin = ui?.pin;
            if (typeof uiPin === 'function') uiOwner = uiPin();
            const notice = current?.notice ? current.notice : ui?.notice;
            if (typeof notice !== 'function') throw new Error('현재 Gump 실제 UI 등록표/가상 통지 미연결');
            notice(owner, parent);
        } finally {
            releaseRuntimePin(uiOwner); releaseRuntimePin(runtimeOwner);
        }
    }

    // 같은 실제 공장/현재 TYPE/공통 깊이와 현재 가상50을 정렬 본체에 한 번 연결한다. 포획 안내는 약한 World 대여를 선택 위치에서 읽는다. (2026-12-07 WB04-E1823)
    get contentForms() {
        if (!this.usesNativeTransmissionDevices() || this.pool.edition !== 'patch1078') throw new Error('장기 Content의 실제 PATCH Client 장치 미연결');
        if (!this.#contentForms) {
            const state = { inBattle: () => this.ownerMode.battle, checkingLinks: () => this.checking(), contentType: () => this.contentType, assertion: (expression, file, line) => this.assertDisplay(expression, file, line) };
            const body = new ContentFormHost(this.pool, this.types, (parent, form, reason) => this.noticeContent(parent, form, reason), { state, captured: (parent, previous) => {
                const current = this.#formRuntimes.get('content')?.deref();
                if (!current) throw new Error('Content의 실제 현재 포획 안내 Runtime 미연결');
                const pin = current.pin;
                if (typeof pin !== 'function') throw new Error('선택된 큰 후단의 실제 전체 Runtime pin 미연결');
                const hold = pin();
                if (!hold) throw new Error('선택된 큰 후단의 실제 전체 Runtime owner 반납');
                try {
                    const captured = current.captured;
                    if (typeof captured !== 'function') throw new Error('Content의 실제 현재 포획 안내 장치 미연결');
                    captured(parent, previous);
                } finally { releaseRuntimePin(hold); }
            } });
            body.bindCurrentTypes(this.types);
            body.bindPop((sid, flags) => this.factory.popForm(sid, flags));
            body.bindUnpop(sid => this.factory.unpopForm(sid));
            body.bindReattach((sid, parent, flags) => {
                const raw = this.pool.slot(sid), table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
                if (table === SQUID_FORM_VTABLES.content) { this.contentForms.attach(sid, parent, flags); return; }
                // 현재 네 내장 Form의 실제 가상50만 선택한다.
                if (table === SQUID_FORM_VTABLES.depend || table === SQUID_FORM_VTABLES.process || table === SQUID_FORM_VTABLES.gump) { this.factory.attachForm(sid, parent, flags); return; }
                throw new Error('Content Regular의 현재 가상50 미연결');
            });
            this.#contentForms = body;
        }
        return this.#contentForms;
    }

    // 같은 장기 Reward가 실제 지갑/SP를 처리하고 다른 효과는 현재 Client 장치를 소비 위치에서 선택한다. (2026-12-07 WB04-E1823)
    get contentLifetime() {
        if (!this.#contentLifetime) {
            const device = (name, message) => (...args) => { const call = this.#contentDevices?.effects?.[name]; if (typeof call !== 'function') throw new Error(message); call(...args); };
            const effects = {
                cancelCursor: device('cancelCursor', 'Content의 실제 커서 취소 미연결'), localNotice: device('localNotice', 'Content의 실제 로컬 수입 큐 미연결'),
                remoteNotice: device('remoteNotice', 'Content의 실제 원격 수입 송신 미연결'), sound: device('sound', 'Content의 실제 위치 소리 미연결'),
            };
            this.#contentLifetime = new ContentFormLifetime(this.pool, this.types, this.contentForms, this.baseDestroy, this.contentState, effects, this.#defaultProcessAssetHooks(), this.reward);
        }
        return this.#contentLifetime;
    }

    // 원문의 빈 가상24는 인수를 더 읽지 않으며 파생 호출만 약한 World 대여의 실제 전체 Runtime pin을 보유한다. (2026-12-07 WB04-E1823)
    noticeContent(parent, form, reason) {
        new RawContentParentNotice(this.pool, (selectedParent, selectedForm, selectedReason) => {
            const current = this.#formRuntimes.get('content')?.deref();
            if (!current) throw new Error('Content의 실제 현재 파생 부모 Runtime 미연결');
            const pin = current.pin;
            if (typeof pin !== 'function') throw new Error('선택된 큰 후단의 실제 전체 Runtime pin 미연결');
            const hold = pin();
            if (!hold) throw new Error('선택된 큰 후단의 실제 전체 Runtime owner 반납');
            try {
                const call = current.notice;
                if (typeof call !== 'function') throw new Error('Content의 실제 현재 파생 부모 가상24 미연결');
                call(selectedParent, selectedForm, selectedReason);
            } finally { releaseRuntimePin(hold); }
        }).notice(parent, form, reason);
    }

    // 현재 83자산의 실제 +34만 소비하고 다른 Form 클래스는 false로 남긴다. TYPE/owner/상태는 읽지 않는다. (2026-12-07 WB04-E1821)
    notifyAssetDependency(receiver, parent, value) {
        if (!this.usesNativeTransmissionDevices()) throw new Error('장기 자산 통지의 Native 판본 계약');
        const raw = this.pool.slot(receiver), table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
        if (!nativeAssetDeletionEntry(table)) return false;
        this.#emitDefaultAssetEffect({ effect: SQUID_DESTROY_EFFECT.releaseDependent, sid: receiver, parent, flags: value });
        return true;
    }

    // 현재 자산 83개와 내장 Form 네 클래스의 실제 +34를 직접 선택한다. 세 Form 표는 빈 통지, Process는 서버 관문과 현재 PID 통지다. (2026-12-07 WB04-E1821)
    notifyDependency(watcher, watched, form) {
        if (this.notifyAssetDependency(watcher, watched, form)) return;
        const raw = this.pool.slot(watcher), table = (raw[0] | (raw[1] << 8) | (raw[2] << 16) | (raw[3] << 24)) >>> 0;
        if (table === SQUID_FORM_VTABLES.depend || table === SQUID_FORM_VTABLES.gump || table === SQUID_FORM_VTABLES.content) return;
        if (table === SQUID_FORM_VTABLES.process) { this.processes.host.notifyDependency(watcher, watched, form); return; }
        throw new Error('현재 Depend 수신자의 실제 가상34 미연결');
    }

    // 약한 World 대여가 있으면 그 통지를 실제 전체 Runtime pin 아래서 호출하고, 없거나 빈 통지이면 장기 VT 분배를 쓴다. (2026-12-07 WB04-E1821)
    #deliverDependNotice(watcher, watched, form) {
        const current = this.#formRuntimes.get('depend')?.deref();
        if (current?.notice) {
            const pin = current.pin;
            if (typeof pin !== 'function') throw new Error('Depend 통지의 실제 전체 Runtime pin 미연결');
            const hold = pin();
            if (!hold) throw new Error('Depend 통지의 실제 전체 Runtime owner 반납');
            try { current.notice(watcher, watched, form); } finally { releaseRuntimePin(hold); }
            return;
        }
        this.notifyDependency(watcher, watched, form);
    }

    // 현재 삭제 대여가 없을 때 현재 VT가 고른 자산/Process Form의 장기 가상 삭제를 실행한다. (2026-12-07 WB04-E1819, E1820: 자산 외 Form을 실제 분배기로 확장)
    destroyAsset(sid, flags = 0) {
        if (this.usesNativeTransmissionDevices() && this.#patchDestroyDiagnostics && !this.#currentDeletionRuntime()) {
            const result = this.processFormDispatch.destroy(sid, flags);
            if (result) this.noteChanged();
            return result;
        }
        const destroy = this.#resourceDevices?.destroy;
        if (typeof destroy !== 'function') throw new Error('장기 자산의 현재 가상 삭제 장치 미연결');
        return destroy(sid, flags);
    }

    // 연결/받침이 공유하는 같은 실제 Factory/Owner/Pop/Frame/통지다. (2026-12-07 WB04-E1818)
    #surfaceObjects() {
        const book = this.postPopState;
        const dirtyBox = { get value() { return book.productionDirty; }, set value(value) { book.productionDirty = value >>> 0; } };
        const setOwner = makeAssetOwnerDispatch(this.pool, this.links, dirtyBox, (sid, owner) => this.owner.set(sid, owner));
        return {
            create: (type, flags) => { this.noteChanged(); return this.factory.create(type, flags); },
            setOwner: (sid, owner) => { setOwner(sid, owner); this.noteChanged(); },
            pop: (sid, x, y, flags) => { this.popAsset(sid, x, y, flags); },
            setFrame: (sid, frame, flags) => { this.frame.set(sid, frame, flags); this.noteChanged(); },
            notifySurface: (sid) => this.building.notifySurface(sid),
        };
    }

    // 현재 표면 연결 생성/색/소유자 전파의 장기 몸체다. (2026-12-07 WB04-E1818)
    get connections() {
        if (!this.#connections) this.#connections = new RawBridgeConnect(this.pool, this.neighbors, this.links, this.#surfaceObjects());
        return this.#connections;
    }

    // 현재 noIsland 의 실제 프레임/받침/소유자 전파 접두다. (2026-12-07 WB04-E1818)
    get surface() {
        if (!this.#surface) {
            this.#surface = new RawIslandPostPop(this.pool, this.hash.view(0), this.types, this.codes, this.links, this.islandPostPopState, {
                objects: this.#surfaceObjects(),
                connect: (sid) => this.connections.connect(sid),
                findTypeAt: (x, y, type) => this.connections.findTypeAt(x, y, type),
                updateDisplay: (sid) => this.display.update(this.pool.slot(sid)),
                incompleteSupport: () => { throw new Error('현재표면의불완전한받침묶음'); },
                assertion: (expression, file, line) => this.assertDisplay(expression, file, line),
                detail: (text) => this.recordAssertionDetail(text),
                typeWas: () => this.#gameAux.supportTypeWas,
            });
        }
        return this.#surface;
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
            // Native Form도 같은 현재 깊이/내용물 번호와 장기 Pop 전송을 사용한다(C++ Factory의 BindFormAttach). (2026-12-07 WB04-E1821)
            if (this.usesNativeTransmissionDevices()) factory.bindFormAttach(() => { const current = this.#currentContainedUnpop?.deref(); return (current ?? this.containedUnpop).contentFormType; }, (form, flags) => this.transmitPop(form, flags));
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
        this.#refreshChecking();
    }

    // 이미 구성한 장기 실행기들이 바뀐 현재 checking/진단을 다시 읽게 한다. (2026-12-07 WB04-E1818)
    #refreshChecking() {
        this.#rewardState.debugAsserts = () => this.checking();
        const assertion = (expression, file, line) => this.assertDisplay(expression, file, line);
        if (this.#graphRuntime) this.#graphRuntime.bindDiagnostics({ checking: () => this.checking(), assertion });
        if (this.#building) this.#building.bindNotifyDiagnostics(() => this.checking(), assertion);
        if (this.#factory) this.#factory.bindDiagnostics({ types: this.types, assertion, detail: (text) => this.recordAssertionDetail(text), checking: () => this.checking() });
        if (this.#postPop) this.#postPop.bindManaDiagnostics({ checking: () => this.checking(), assertion });
        if (this.#unpop) this.#unpop.bindDiagnostics({ checking: () => this.checking(), types: this.types, assertion });
        if (this.#pop) this.#pop.bindDiagnostics({ checking: () => this.checking(), types: this.types, metamap: () => this.ownerMode.challenge, trace: (level, text) => this.traceGraph(level, text), assertion });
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

    // 실제 Source 최초 비용표의 188칸 지연 읽기 전용 view 를 돌려준다. (2026-12-07 WB04-E1818: PostPop/삭제 공용 추출)
    #loadedCostView() {
        if (!this.#source) return null;
        if (!this.#loadedDestroyCosts) {
            const source = this.#source;
            // 초기188칸 span 형태는 고정하고 실제 레코드만 선택된 비용 읽기에서 조회한다. 부분 JS 자산의 기존 검증 시점을 보존한다.
            this.#loadedDestroyCosts = new Proxy(new Array(188).fill(undefined), { get: (target, key) => typeof key === 'string' && /^(0|[1-9]\d*)$/u.test(key) ? source.loadedTypeRecords[Number(key)] : Reflect.get(target, key), set: () => { throw new TypeError('최초 로딩 비용 view는 읽기 전용입니다'); } });
        }
        return this.#loadedDestroyCosts;
    }

    // 첫 World 설치 전에 원본 공통 삭제 경로를 선택한다. 현재 Client의 진단/로그 함수는 실행 순간에 다시 읽는다.
    enablePatchDestroyDiagnostics() { this.#patchDestroyDiagnostics = true; }
    // 같은 장기 Client owner를 빌리는 삭제 진단 묶음이다. 독립 저장소는 null로 기존 typed 경로를 유지한다.
    destroyDiagnostics() {
        if (!this.#patchDestroyDiagnostics) return null;
        return { assertion: (expression, file, line) => this.assertDisplay(expression, file, line), trace: (level, text) => this.traceGraph(level, text), loadedCostTypes: this.#loadedCostView() };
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
        this.islandPostPopState.loadingDepthValue = 1;
        this.islandPostPopState.ownerPropagationSuppressed = false;
        this.islandPostPopState.sharedSavedGame = null;
        this.islandPostPopState.sharedLoadingDepth = null;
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
        // 새로 만든 chunk 값을 기존 chunk 항목에 하나씩 복사한다.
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
