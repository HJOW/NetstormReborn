// RawCampaignSession 외곽 생성자4318..4330과 소멸자 앞단의 typed 조립이다(225553df, WB04-E638).
// 사용: new RawCampaignSession(game, files, fort, mission, services) → 후속 Load → dispose.
// 생성 자체는 미션을 시작하거나 loaded를 켜지 않는다. Login/State 반납 증빙은 후속이다.
import { isAiEnemyOfLocal } from './ai-alliance-side.js';
import { restoreContentDeletionPaid } from './content-deletion-replication.js'; // Native 삭제 수신의 실제 수명 호출 전에 서버의 지급 억제 상태를 복원한다.
import { RawCampaignSessionOwners } from './raw-campaign-session-owners.js';
import { campaignUiInstallationAllowed, campaignProductionInstallationAllowed } from './raw-campaign-ui-installation.js';
import { bindCampaignPacketTransport, campaignInstallingPacketRegistrationAllowed } from './raw-campaign-packet-transport.js';
import { RawBattleCompletion } from './raw-battle-completion.js';
import { advanceLocalRank } from './raw-dais-multiplayer.js'; // LAN 희생 noIsland 랭크 상승(0044fa00, 2026-12-24 WB E3010)
import { RawContainedFinder } from './raw-contained-finder.js'; // 랭크 상승의 기술 부모 내용물 순회(2026-12-24 WB E3010)
import { learnCampaignNewTechnology, runCampaignBattleResources, notifyCampaignPlayerResults } from './raw-campaign-callbacks.js';
import { refreshLocalRitualData } from './raw-ritual-refresh.js';
import { createCampaignAi, crankCampaignAiMoney, setCampaignAiParameter, prepareCampaignAi, initializeCampaignAi, makeCampaignAi } from './raw-campaign-session-ai-public.js';
import { aiImprovedObservation } from './raw-campaign-session-ai-improved.js';
import { aiPriestObservation, aiPriestRoute, refreshAiPriestSafety } from './raw-campaign-session-ai-priest-safety.js';
import { RawCampaignSessionAiActions } from './raw-campaign-session-ai-actions.js';
import { RawCampaignSessionLoginFront } from './raw-campaign-session-login-front.js';
import { receiveFixedAlliancePacket } from './raw-fixed-alliance-receive.js'; // Editor의 Login 없는 실제 동맹 수신도 같은 본문을 사용한다.
import { registerFactoryResearchCommand } from './raw-factory-research.js';
import { RawProductionMaintenance } from './raw-production-maintenance.js';
import { ProductionControlContext } from './production-control-context.js';
import { canonTypeRotates, selectBridgePattern } from './raw-canon-type.js';
import { registerConstructionData } from './raw-packet-dispatch.js';
import { receiveConstructionReject } from './raw-construction-failure-packets.js';
import { battleIncomeAmount, battleIncomePeriod } from './raw-battle-option-slots.js';
import { decodeOriginalText } from '../assets/text-encoding.js';
import { registerDeveloperCommandPacket, receiveDeveloperCommandPacket } from './raw-developer-command-packet.js';
import { registerMissionSettingsPacket } from './raw-mission-settings-packet.js';
import { observePathData } from './raw-path-data.js';
import { DaisProcess, readDaisProcessData } from './raw-dais-process-data.js';
import { receiveSessionSquid } from './raw-campaign-session-squid.js';
import { decodeCompressedSquid, observeCompressedSquid } from './raw-squid-compressed-receive.js';
import { registerGeyserMined } from './raw-geyser-mined.js';
import { registerRemoteTellPacket, receiveRemoteTellPacket } from './raw-remote-tell-packet.js';
import { receiveRitualChoice } from './raw-ritual-choice.js';
import { appendSacrificeTechnology, dispatchSacrificeChoice } from './raw-campaign-session-sacrifice.js';
import { executeDeveloperSettings } from './raw-campaign-developer-settings.js';
import { executeDeveloperPlayers } from './raw-campaign-developer-players.js';
import { executeDeveloperReports } from './raw-campaign-developer-reports.js';
import { RawCampaignSessionSkirmish } from './raw-campaign-session-skirmish.js';
import { KeepIslandWorld } from './keep-island-world.js';
import { executeDeveloperObjects } from './raw-campaign-developer-objects.js';
import { executeDeveloperBridge } from './raw-campaign-developer-bridge.js';
import { executeDeveloperSubscriber } from './raw-campaign-developer-subscriber.js';
import { executeDeveloperDevices } from './raw-campaign-developer-devices.js';
import { RawPriestMenu, bindPriestMenuWorld, createPriestMenuState } from './raw-priest-menu.js';
import { RawPlayerMenu, createPlayerMenuState } from './raw-player-menu.js';
import { RawObjectMenu, createObjectMenuState } from './raw-object-menu.js';
import { RawObjectMenuVariants, objectMenuVariantCommandValue } from './raw-object-menu-variants.js';
import { RawCarrierMenu } from './raw-carrier-menu.js';
import { RawFactoryMenu, createFactoryMenuState } from './raw-factory-menu.js';
import { KnowledgeMenuKind, showKnowledgeMenu, showKnowledgeSideMenu, showWorldKnowledgeMenu } from './raw-knowledge-menu.js';
import { RawObjectMenuInfo, createObjectMenuInfoState } from './raw-object-menu-info.js';
import { GunProcess, GunProcessFields } from './raw-gun-process.js';
import { FlyerProcess, FlyerProcessFields, RawFlyerProcess } from './raw-flyer-process.js';
import { findAttachedProcess, WindAviaryProcess } from './raw-wind-aviary-process.js';
import { WindAviaryProcessFields, RawWindAviaryState } from './raw-wind-aviary-state.js';
import { SunAviaryProcess, SunAviaryProcessFields } from './raw-sun-aviary-process.js';
import { RainAviaryProcess, RainAviaryProcessFields } from './raw-rain-aviary-process.js';
import { readAviaryProcessData } from './raw-aviary-process-data.js';
import { receiveRemoteDeletedSquid, receiveRemoteDeletedSquids, observeRemoteDeletedSquids, receiveContentSquid, receiveDependencySquid, receiveDeletedSquid } from './raw-squid-remote-deletion.js';
import { setRawSquidWord } from './raw-squid-word.js';
import { SquidFactory } from './squid-factory.js';
import { isFormConstructorVtable } from './squid-forms.js';
import { SQUID_FORM_VTABLES } from './squid-vtables.js';
import { beginSquidVerification, receiveFreeSquidVerification } from './raw-squid-verification.js';
import { RawUserSelection } from './raw-user-selection.js';
import { RawCampaignSessionCarrierInput } from './raw-campaign-session-carrier-input.js';
import { RawMissionServerPackets } from './raw-mission-server-packets.js';
import { campaignPeerAddressText, bindCompositeCampaignTransport } from './campaign-transport-services.js';
import { RawSquidSelection, selectionUsesRange, startSelectionContentPreview } from './raw-squid-selection.js';
import { createCursorManaProcess } from './raw-cursor-mana.js';
import { createCursorRangeProcess } from './raw-cursor-range.js';
import { CameraHome } from './camera-home.js';
import { RawTutorialOne } from './raw-tutorial-one.js';
import { RawTutorialTwo } from './raw-tutorial-two.js';
import { RawTutorialLater } from './raw-tutorial-later.js';
import { RawPriestLookup } from './raw-priest-lookup.js';
import { drawCampaignTempleFrames } from './raw-campaign-session-building.js';
import { drawRainVortex } from './raw-rain-vortex-draw.js';
import { RawObjectConversion, makeObjectConversionHooks, objectConversionBody } from './raw-object-conversion.js';
import { withdrawGameplayForState } from './client-gameplay-globals.js';
import { bindAiTypeRequiredEnergy } from './raw-type-required-energy.js';
import { typeString } from '../assets/type-table.js';

// 분산 SP DWORD를 원본 단정도로 읽고 같은 비트 표현으로 쓴다.
function spFloat(bits) { const data = new DataView(new ArrayBuffer(4)); data.setUint32(0, bits, true); return data.getFloat32(0, true); }
// 현재 단정도를 분산 SP 저장소의 DWORD로 바꾼다.
function spBits(value) { const data = new DataView(new ArrayBuffer(4)); data.setFloat32(0, value, true); return data.getUint32(0, true); }

// Impl990..1865의 이미 이식한 생성 순서다. 각 단계는 같은 owner의 실제 하위 모듈을 한 번 만든다.
const CONSTRUCTOR_STEPS = Object.freeze([
    'PlayerTablesAndPackets', 'IslandsAndPriests', 'PlayersAndOwnership', 'BodiesAndTypeTables', 'GunAndCursorViews',
    'HitBodies', 'GunBodies', 'Particles', 'Teleport', 'Combat', 'Vortex', 'Assets', 'WorldRuntimeHooks',
    'ContentNotices', 'ContentLifetime', 'Production', 'Factories', 'Flare', 'Construction', 'Damageable', 'IceTower',
    'CarrierSteal', 'BombPostPop', 'AcidZap', 'AcidFence', 'CarrierRegular', 'SunAviary', 'WindAviary', 'RainAviary',
    'ArcSpire', 'Flyer', 'Fence', 'GemReward', 'WorldDeletion', 'WorldRegular', 'WorldTransmission', 'Terrain',
]);
// 선택이 살아 있는 동안 현재 Session의 약한 링크도 함께 유지하는 내부 키다.
const SELECTION_LIFETIME = Symbol('selectionLifetime');

// 외곽 주소를 게시하고 같은 Impl만 소유한다. Client 앱 수명 연결은4D-6·4D-7에서 수행한다.
export class RawCampaignSession {
    // 실제 Impl 소유자와 외곽 반납 관문이다. 외부에는 원시 owner를 공개하지 않는다.
    #owner = null; #login = null; #disposed = false;
    // 사제 메뉴는 여러 번 생성돼도 같은 현재 원본 설정을 공유한다.
    #priestMenuState = createPriestMenuState();
    // Player 메뉴의 두 정적 문자열과 명령은 같은 Session에서 공유한다.
    #playerMenuState = createPlayerMenuState();
    // Factory 메뉴의 현재 원본 타입·명령 목록이다.
    #factoryMenuState = createFactoryMenuState();
    // 같은 Session의 운반체 입력 전역과 음향 장부다.
    #carrierInput = new RawCampaignSessionCarrierInput(() => this.#live());

    // 모든 Impl 모듈이 구성된 뒤 외곽 callback을 연결하고 마지막에 현재 Session을 게시한다.
    constructor(game, files, fort, mission, services = {}) {
        try {
            const login = services.localLogin; // C++ optional 함수 표의 값형 사본이며 공유 transport owner 자체는 유지한다.
            const input = { ...services, localLogin: login && typeof login === 'object' ? { ...login, transport: login.transport ? { ...login.transport } : login.transport } : login };
            const o = new RawCampaignSessionOwners(game, files, mission, input); this.#owner = o;
            o.initializePlayersAndSp();
            o.packetTransport = bindCampaignPacketTransport(o, this);
            // source 생성자의 실제 조립 순서를 유지하며 초기화 누락을 성공으로 넘기지 않는다.
            for (const name of CONSTRUCTOR_STEPS) o[`connect${name}`]();
            o.connectWorldInstall(fort, input.worldInstall ?? null); o.connectOutcome(); o.connectAiBrains(); o.connectAiWorld(); o.connectAiProduction();
            o.learnNewTechnology = (type) => this.learnNewTechnology(type);
            // LAN 희생의 Dais 훅이 현재 Session의 TeamFinished와 랭크 상승을 빌린다(cpppj CP1564, 2026-12-24 WB E3010).
            o.ritualTeamFinished = () => this.battleTeamFinished();
            o.advanceLocalRank = (argument) => this.advanceLocalRank(argument);
            o.vortexSnapshot = () => this.#snapshotCurrent();
            o.writeCurrentFortCore = (slot) => this.#live().writeFortCoreDataBody(slot);
            o.createWorldGeysers = () => this.generateWorldGeysers();
            o.placeBattleNuggets = (rectangle, quantity) => this.placeBattleNuggets(rectangle, quantity);
            // 31h는 같은 장기 설정을 사용하며 지원하지 않는 명령은 명시적으로 중단한다. (2026-11-18 WB04-E740)
            o.executeDeveloperCommand = (text) => {
                const current = this.#live();
                const trace = (level, message) => current.world.storage.traceGraph(level, message);
                if (!executeDeveloperBridge(text, current.world.storage, trace) && !executeDeveloperSubscriber(text, current, trace) && !executeDeveloperSettings(text, current.gameplayGlobals.gameAux(), trace, current.services) && !executeDeveloperPlayers(text, current.players, trace, (owner, target) => current.participation.addAlly(owner, target)) && !executeDeveloperReports(text, current.core, current.world.storage.graph, trace, current.world.storage) && !executeDeveloperObjects(text, current, trace) && !executeDeveloperDevices(text, current.gameplayGlobals.cursor, current.services, trace)) throw new Error('개발자 명령의 나머지 해석기 미연결');
            };
            o.refreshLocalRitual = () => {
                const current = this.#live();
                refreshLocalRitualData({ // 현재 Core/owner/CoreData와 두 독립 snapshot을 같은 외곽에 연결한다.
                    core: () => current.refreshCurrentPlayerCore(), templateOwner: () => current.playerState.templateOwner,
                    coreData: (slot) => current.writeFortCoreDataBody(slot), snapshot: () => this.#snapshotCurrent(),
                });
            };
            o.gameplayUse.publish(this);
        } catch (error) {
            this.#disposed = true; this.#owner?.dispose(); throw error;
        }
    }

    // 반납한 외곽 주소가 낡은 Impl이나 다음 세대의 전역을 다시 사용하지 못하게 한다.
    #live() { if (this.#disposed || !this.#owner) throw new Error('반납한 외곽 Session'); return this.#owner; }
    // 호출 시 살아 있는 같은 owner로 AI 행동 전달기를 구성한다.
    #aiActions() { return new RawCampaignSessionAiActions(this.#live()); }
    // 두 독립 if마다 현재 모드/owner를 다시 읽는다. manager 부재의 선행 생략을 추가하지 않는다.
    #snapshotCurrent() {
        const o = this.#live();
        if (o.core.ownerMode.battle) this.snapshotBattle(o.playerState.templateOwner);
        if (o.core.ownerMode.fort) this.snapshotFort(o.playerState.templateOwner);
    }

    // 같은 실제 World/Core를 빌리는 최소 공개 조회다. 나머지 공개 API는4D-6c에서 옮긴다.
    world() { return this.#live().world; }
    // 같은 Session의 Dude 반응·공유 난수·지면 효과를 실행한다.
    groundImpact(x, y) { const owner = this.#live(); if (!owner.hits?.impact) throw new Error('Session 지면 효과 owner 미설치'); return owner.hits.impact.ground(x, y); }
    // 이 Session이 내용물 UI 해제에 쓰는 현재 사건 DWORD를 표면 전역과 구별해 조회한다.
    contentUnpopEvent() { return this.#live().contentUnpopEvent; }
    // C++ Core의 값형 aggregate를 돌려주되 Pool/권한/장부의 실제 참조는 그대로 빌린다(6382).
    core() { return { ...this.#live().core }; }
    // 현재 Session이 빌린 같은 Player 물리이며 복사하지 않는다.
    playerRecords() { return this.#live().players; }
    // 원문 고정 TYPE 주소의 현재 매핑을 공통 상태/생산 소비자에 빌린다. 잘못된 주소와 반납한 Session은 거절한다.
    stateType(address) { const types = this.#live().tutorialTypes, key = address >>> 0; if (!types.has(key)) throw new RangeError('Session의 현재 TYPE 주소 범위'); return types.get(key); }
    // 메타 제외 메뉴의 TYPE 별칭을 현재 Session과 장기 전역에서 사용 시점에 읽는다.
    metaMenuType(address) {
        const owner=this.#live(),game=owner.gameplayGlobals,aux=game.gameAux();
        switch(address>>>0){
        case 0x5412d0:return owner.priestState.movement.priest;case 0x54126c:return owner.templeProduct;
        case 0x5411e8:return aux.worldDecorationTypes[0];case 0x5411ec:return aux.worldDecorationTypes[2];case 0x5411f0:return game.terrainBitmaps().fringeType;
        case 0x5411a8:return owner.state.geyserMinedState.emptyGeyserType;case 0x541240:return aux.geyserType;case 0x54123c:return aux.edgeFarmType;
        case 0x541280:return owner.windFlyerType;case 0x541298:return owner.rainFlyerType;case 0x5412b0:return aux.growingRainBlockerType;case 0x54117c:return owner.sunFlyerType;
        case 0x541214:return aux.sunBalloonType;case 0x54128c:return aux.windBalloonType;case 0x5412a0:return aux.rainBalloonType;case 0x5412f8:return owner.state.carrierPickupState.silentType;
        default:throw new RangeError('메타 제외 메뉴의 현재 TYPE 주소 범위');
        }
    }
    // 덤프와 실제 미션이 같은 SP 저장소를 조회한다. 조회만으로 초기화하지 않는다. (2026-11-19 WB04-E867)
    spStorage() { return this.#live().sp; }
    // 덤프가 다른 Client의 난수 소유자를 섞지 않도록 같은 장기 난수 전역을 빌린다. (2026-11-19 WB04-E867)
    randomGlobals() { return this.#live().randomGlobals; }
    // Runtime 배송 또는 내부·외부 전송 콜백 중에는 공유 State를 정리하지 않는다.
    connectionCallbackActive() {
        const o = this.#live(); if (o.gameplayGlobals.runtimeCallActive(this)) return true;
        return Boolean(this.#login?.transport.callbacksActive?.() || o.services.localLogin?.transport?.callbacksActive?.() || o.packetTransport?.callbacksActive());
    }
    // 같은 현재 Session의 회수 요청을 원본 송신 처리기에 전달한다.
    requestSalvage(sid) { const owner = this.#live(); if (!owner.loaded || !owner.salvageCommand) throw new Error('미설치 Session의 실제 회수 요청'); owner.salvageCommand.request(sid); }
    // 전용 도움말은 현재 TYPE·무기·피해 표와 같은 AST 요구 에너지를 조회한다.
    helpTypeInfo(type) {
        const owner = this.#live(), types = owner.core.types;
        if (!owner.loaded || !Number.isInteger(type) || type < 0 || type >= types.length) throw new RangeError('전용 도움말의 설치·현재 TYPE 범위');
        const current = types[type], asset = type >= 70 && type - 70 < owner.assets.game.types().length ? owner.assets.game.types()[type - 70] : null;
        const classification = asset ? (typeString(asset.definition, 'class') ?? '').split('\0', 1)[0] : '';
        if (classification.length > 23) throw new RangeError('전용 도움말 TYPE class 23바이트 초과');
        return { theme: current.theme, flags1: current.flags1, flags2: current.flags2, cost: current.cost,
            range: owner.gunTypes[type].range, damage: owner.hitTypes[type].damagePerSecond, classification,
            mana: bindAiTypeRequiredEnergy(owner.assets.game.typeTable.definitions, types)(type) };
    }
    // 같은 실제 풀의 HP 판정과 최대 HP 처리기를 빌린다.
    hitPoints() { return this.#live().hp; }
    // State 종료 위치에서 같은 실제 Process Host를 정리하고 정상 복귀 증빙을 발급한다.
    clearProcessesForState() { return this.#live().world.clearProcessesForState(); }
    // 현재 Host의 증빙을 소비한 뒤에만 Native 건설 장치 대여를 반납한다.
    returnProcessBindingsForState(pass) {
        const o = this.#live(); o.world.returnProcessBindingsForState(pass);
        if (o.constructionRuntime) { o.constructionModules.releaseNativeRuntime(); o.constructionRuntime = null; o.construction = null; }
    }
    // 같은 현재 시각과 Player를 준비한 뒤 실제 건설 표시·진행 프로세스를 시작한다.
    startConstruction(parent, duration) {
        const o = this.#live(); if (!o.loaded || !o.building) throw new Error('미설치 Session의 실제 건설 시작');
        o.assetModules.prepareBuilding(o.core.processState.now); o.building.start(parent, Math.fround(duration));
    }
    // 실제 직접 Carrier 후처리를 같은 가상 확인 종단으로 실행한다(CheckCarrierPostPop 대응). (2026-12-09 WB04-E1844)
    checkCarrierPostPop(sid) { const o = this.#live(); if (!o.priests) throw new Error('미설치 Session의 직접 Carrier 확인'); o.priests.checkCarrier(sid | 0); }
    // 실제 AI 간헐천 목록 본체에 등록/제거를 통지한다(NotifyGeyserAi 대응). AI 월드 미결선에서는 거부한다. (2026-12-09 WB04-E1844)
    notifyResourceGeyser(token, sid, operation) { const o = this.#live(), world = o.aiWorld; if (!world) throw new Error('자원 간헐천 통지의 실제 AI 월드 미결선'); world.geyser(token | 0, sid | 0, operation | 0); }
    // 실제 피해 지면/HP 종단에 현재 사건을 전달한다(HandleDamageableResourceRegular 대응). (2026-12-09 WB04-E1844)
    handleResourceDamageable(sid, event, count, payload) { const o = this.#live(), regular = o.assetBindings?.regular; if (!regular) throw new Error('자원 피해 정기의 실제 자산 정기 미결선'); return regular.damageableHandle(sid | 0, event, count, payload); }
    // 선택된 가상 삭제의 실제 bool과 부분 효과를 돌려준다(DestroyResourceObject 대응). (2026-12-09 WB04-E1844)
    destroyResourceObject(sid, flags) { return this.#live().world.destroy(sid | 0, flags | 0); }
    // 실제 Carrier 본체 정기를 실행한다(HandleCarrierResourceRegular 대응). 미설치에서는 거부한다. (2026-12-09 WB04-E1844)
    handleCarrierResource(sid, event, count, payload) { const o = this.#live(), regular = o.carrierRegular; if (!regular) throw new Error('실제 Carrier Regular 설치 전 호출'); return regular.handle(sid | 0, event, count, payload); }
    // 실제 너겟 보충 부모를 실행한다(건설 ReplenishNuggets 대응). (2026-12-09 WB04-E1844)
    replenishCarrierNuggets() { const o = this.#live(), priests = o.priestModules; if (!priests) throw new Error('운반 보충의 실제 사제 모듈 미설치'); priests.replenishNuggets(); }
    // 실제 붕괴 효과를 같은 현재 Runtime을 보유한 채 실행한다(EmitDamageableCollapse 대응). (2026-12-09 WB04-E1845)
    emitDamageableCollapse(sid) { const o = this.#live(), effect = o.collapseEffect; if (!effect) throw new Error('실제 붕괴 효과 미연결'); effect(sid | 0); }
    // 실제 폭발 효과를 같은 현재 Runtime을 보유한 채 실행한다(EmitDamageableExplosion 대응). (2026-12-09 WB04-E1845)
    emitDamageableExplosion(sid) { const o = this.#live(), explosion = o.ritualExplosion; if (!explosion) throw new Error('실제 폭발 효과 미연결'); explosion(sid | 0); }
    // 해방 사제를 같은 권한/공간/원문 WORD로 생성한다(SpawnReleasedPriest 대응). (2026-12-09 WB04-E1845)
    spawnReleasedPriest(x, y, type, word) { const o = this.#live(), priests = o.priests; if (!priests) throw new Error('해방 사제의 실제 사제 모듈 미설치'); priests.spawn.spawn(Math.fround(x), Math.fround(y), type | 0, word | 0); }
    // 같은 실제 생성/작업/통지 목록을 사용해 운반자를 하차시킨다(DropDamageableDude 대응). (2026-12-09 WB04-E1845)
    dropDamageableDude(sid, index, random) { const o = this.#live(), drop = o.dudeDrop; if (!drop) throw new Error('운반 하차의 실제 Dude 하차 미설치'); drop.drop(sid | 0, index | 0, Boolean(random)); }
    // 실제 받침 정리 모듈로 섬을 하차시킨다(DropDamageableIsland 대응). (2026-12-09 WB04-E1845)
    dropDamageableIsland(x, y, flags, owner) { const o = this.#live(), body = o.buildingEffects; if (!body) throw new Error('실제 받침 정리 모듈 미연결'); o.assetModules.prepareBuilding(o.core.processState.now); body.dropIsland(Math.fround(x), Math.fround(y), flags >>> 0, owner | 0); }
    // 실제 제단24 희생 완료를 같은 의식 준비 뒤에 실행한다(FinishDaisSacrificeForDeletion 대응). (2026-12-09 WB04-E1845)
    finishDaisSacrifice(sid) { const o = this.#live(), dais = o.daisRegular; if (!dais) throw new Error('다이스 삭제의 실제 희생 완료 설치 전 호출'); o.runtimeModules.prepareRitual(); dais.finishSacrifice(sid | 0); }
    // 실제 AI 지갑에 소유자 금액을 가산한다(creditWallet 대응). (2026-12-09 WB04-E1846)
    creditAiWallet(owner, amount) { const o = this.#live(), wallet = o.aiWallet; if (!wallet) throw new Error('AI 지갑의 실제 본체 미설치'); wallet.credit(owner | 0, amount | 0); }
    // 실제 묻힌 보상을 현재 TYPE 표에서 추첨한다(매몰 선택 대응). (2026-12-09 WB04-E1846)
    chooseBuriedReward(value) { const o = this.#live(), reward = o.gemReward; if (!reward) throw new Error('매몰 보상의 실제 Gem 본체 미설치'); return reward.choose(value | 0); }
    // 현재 ContentForm 커서를 취소한다(내용물 커서 취소 대응). (2026-12-09 WB04-E1846)
    cancelContentCursor() { const o = this.#live(), cursor = o.cursor; if (!cursor) throw new Error('현재 ContentForm 커서 수명 미설치'); cursor.cancel(); }
    // 같은 장기 신전을 상승시킨다(신전 상승 대응). (2026-12-09 WB04-E1846)
    ascendVortexTemple(sid, count) { const o = this.#live(), ascend = o.vortexAscend; if (!ascend) throw new Error('신전 상승의 실제 본체 미설치'); return ascend.tick(sid | 0, count | 0); }
    // 소유자가 0도 자신도 아닌 섬의 수를 센다(타섬 조회 대응). (2026-12-09 WB04-E1846)
    countForeignVortexIslands(owner) { const o = this.#live(), islands = o.islands, me = owner | 0; let count = 0; const total = islands.count | 0; for (let island = 0; island < total; island += 1) { if (!islands.exists(island)) continue; const current = islands.owner(island) | 0; if (current !== 0 && current !== me) count += 1; } return count; }
    // 현재 float 좌표의 지역 번호를 조회한다(신전 지역 조회 대응). (2026-12-09 WB04-E1846)
    findVortexIsland(x, y) { return this.#live().ownership.islandNumber(Math.fround(x), Math.fround(y)); }
    // 신전 소유자를 같은 가상 소유권 분배로 바꾼다(신전 소유자 대응). (2026-12-09 WB04-E1846)
    setVortexOwner(sid, player) { this.#live().ownership.setOwner(sid | 0, player | 0); }
    // 장기 신전을 삭제 전처리한다(신전 삭제 대응). (2026-12-09 WB04-E1846)
    preDestroyVortex(sid, flags) { const o = this.#live(), pre = o.vortexPre; if (!pre) throw new Error('신전 삭제의 실제 본체 미설치'); pre.preDestroy(sid | 0, flags | 0); }
    // 같은 지역 투표를 Native 진입으로 갱신한다(영역 갱신 대응). (2026-12-09 WB04-E1846)
    updateNativeRegion(x, y) { this.#live().ownership.updateRegionNative(Math.fround(x), Math.fround(y)); }
    // 같은 실제 경로·Kernel을 사용하는 건설 운반 이동을 시작한다.
    startConstructionMovement(request) {
        const o = this.#live(); if (!o.loaded || !o.motion) throw new Error('미설치 Session의 건설 이동');
        return o.motion.paths.startConstruction(request);
    }
    // 같은 Session의 실제 운반체와 경로·Kernel을 사용해 이동을 시작한다.
    startCarrierMovement(request) {
        const o = this.#live(); if (!o.loaded || !o.motion) throw new Error('미설치 Session의 Carrier 이동');
        return o.motion.paths.startCarrier(request);
    }
    // 같은 Session의 실제 Dude 부모 효과와 경로·Kernel을 사용해 이동을 시작한다.
    startDudeMovement(request) {
        const o = this.#live(); if (!o.loaded || !o.motion) throw new Error('미설치 Session의 Dude 이동');
        return o.motion.paths.startDude(request);
    }
    // 현재 월드의 Dude 생성·이동·삭제가 공유하는 부모 행동을 빌린다.
    dudeBehavior() {
        const o = this.#live(); if (!o.loaded || !o.dudeBehavior) throw new Error('미설치 Session의 Dude 부모 조회');
        return o.dudeBehavior;
    }
    // 현재 월드의 피격·이동이 공유하는 Dude 통지 처리기를 빌린다.
    dudes() {
        const o = this.#live(); if (!o.loaded || !o.hits) throw new Error('미설치 Session의 Dude 통지 조회');
        return o.hits.dudes;
    }
    // 현재 Player의 실제 기술 부모에 kind를 표시하며 중복 여부는 생산 본체가 판정한다.
    indicateTechnology(type) { const o = this.#live(); if (!o.production) throw new Error('현재 기술표시의 실제 생산/Player 부모 미설치'); o.production.indicateTechnology(type); }
    // 서버 표식이 있는 Player의 연결 비트부터 정리하고 미션/미확정 Player는 저장 장치 없이 반환한다.
    // CPP 004b6560의 고정8행 뒤 실제 Login 재접속 저장을 실행한다. 메타 지도는 저장을 미루고, 그 밖에 Login이 없으면 명시 오류다. (2026-12-09 WB04-E1859, 2026-12-28 E3043)
    saveServerFailure() {
        const o = this.#live(), view = new DataView(o.players.buffer, o.players.byteOffset, o.players.byteLength);
        // 원본의 고정 Player 1..8을 순서대로 갱신한다.
        for (let owner = 1; owner < 9; owner += 1) {
            const at = owner * 180 + 0x50, flags = view.getUint32(at, true);
            if (flags & 8) view.setUint32(at, ((flags & 0xffffffbe) | 0x100) >>> 0, true);
        }
        if (o.globals.missionPost || !o.playerState.playerKnown) return;
        if (this.#login) { this.#login.reconnectSaveDevices().saveReconnect(); return; }
        // 메타 지도에는 Login이 없다. CPP WriteReconnect처럼 전투가 시작되기 전의 저장은 기록만 남기고 미룬다. (2026-12-28 WB E3043)
        if (o.core.ownerMode.challenge) { o.services.player?.log?.(0x1d, 'Reconnect checkpoint deferred until battle start completes\n'); return; }
        throw new Error('서버 장애 저장의 실제 Login 없음');
    }
    // 현재 Player와 연결표를 사용해 접속 중인 각 대상에게 실제 2bh 상태를 보낸다.
    broadcastConnectionPlayer(owner) {
        const o = this.#live(), c = o.core;
        if (!c.processState.server) o.world.storage.assertDisplay('server', '\\Ns\\O\\Player.cpp', 0x1ec);
        const registry = o.services.connectionRegistry;
        if (!registry) throw new Error('Player 상태 방송의 실제 Registry 없음');
        const packets = new RawMissionServerPackets(o.players, {
            get server() { return c.processState.server; }, get metamap() { return c.ownerMode.challenge; },
            get localOwner() { return o.playerState.battleOwner; }, get centralCreated() { return o.localStateGlobals.centralCreated().value; },
            get archipelago() { return o.gameplayGlobals.gameAux().archipelagoPercent; }, zoneAddress: o.localStateGlobals.zone(),
        }, {
            assertion: (expression) => { if (typeof o.services.ai.assertion !== 'function') throw new Error('Player 상태 writer 진단 미연결'); o.services.ai.assertion(expression); },
            peerAddress: (target) => campaignPeerAddressText(registry.address(target | 0)),
            send: (target, packet) => registry.sendMutable(target, packet, o.players),
        });
        // 각 송신 뒤 다음 대상의 현재 flags를 다시 읽는다.
        for (let target = 1; target < 9; target += 1) if (o.players[target * 180 + 0x50] & 1) packets.sendPlayer(owner, target);
    }
    // 설치된 같은 Pool과 UI 상태를 사용하는 선택을 만들고 이동·낙하가 현재 선택을 약하게 빌리게 한다.
    makeUserSelection(state, input = {}) {
        const o = this.#live(), c = o.core;
        // Electron 메타 World는 원문처럼 Session을 적재하지 않은 채 객체를 선택한다(웹의 metamap은 항상 거짓). (2026-12-18 E2770)
        if (!o.loaded && !campaignUiInstallationAllowed(o) && !o.core.ownerMode.challenge) throw new Error('설치 전 실제 Session 선택 요청');
        const live = () => this.#live(), refresh = (sid) => { live(); c.display.update(c.pool.physical(sid)); }; // 선택 표시 가상 호출은 현재 같은 슬롯을 빌린다.
        const marks = new RawSquidSelection(c.pool, refresh), previewAssertion = input.previewAssertion;
        const hooks = {
            ...input,
            blocked: () => { live(); if (!o.services.missionOutcome.demo) throw new Error('선택의 현재 Guide demo 조회 미연결'); return o.services.missionOutcome.demo() !== 0 ? 1 : 0; },
            localOwner: () => { live(); return o.playerState.battleOwner; }, editor: () => { live(); return o.globals.editor; },
            dais: () => { live(); return o.state.runeState.readDaisType(); }, manaProcess: () => { live(); return o.cursorManaGlobals.processType; }, rangeProcess: () => { live(); return o.cursorRangeGlobals.processType; },
            refresh, selectNotice: (sid, on) => { live(); marks.mark(sid, on); },
            processNotice: (form, event, info, value) => { live(); const process = c.processes.fromForm(form); if (!process) throw new Error('선택의 실제 ProcessForm/Kernel 미일치'); process.notify(event, info, value); },
            showMana: (parent, form) => { live(); if (form > 65535) throw new RangeError('선택 마나 Form WORD 오류'); createCursorManaProcess(c.processes, o.cursorMana, parent, form); },
            showRange: (parent, form) => { live(); if (form > 65535) throw new RangeError('선택 사정거리 Form WORD 오류'); createCursorRangeProcess(c.processes, o.cursorRange, parent, form); },
            rangeType: (type) => { live(); if (type >= c.types.length) throw new RangeError('선택 사정거리 TYPE 오류'); return selectionUsesRange(c.types[type]) ? 1 : 0; },
            content: (parent) => { live(); return o.priests.carrier.findContained(parent, 1, 0, 0); },
            altar: (parent) => { live(); const raw = c.pool.slot(parent), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength); return o.world.find(view.getFloat32(14, true), view.getFloat32(18, true), o.state.runeState.readAltarType()); },
            moving: (parent) => { live(); return c.processes.findEvent(parent, 0x493) ? 1 : 0; },
            movementPreview: (parent) => { live(); startSelectionContentPreview(c.pool, parent, o.objectState.loadingDepth, (sid, event, payload) => { live(); c.processes.addRegular(sid, event, payload); }, previewAssertion); },
            sound: (x, y, name, flags) => { live(); if (!o.services.sound.playOnceAt) throw new Error('선택 실제 위치 소리 미연결'); o.services.sound.playOnceAt(spFloat(x), spFloat(y), o.soundNames.lookup(name), flags, 0); },
        };
        const selection = new RawUserSelection(c.pool, c.types, state, hooks), link = { selection };
        Object.defineProperty(selection, SELECTION_LIFETIME, { value: link });
        o.activeSelection = new WeakRef(link); return selection;
    }
    // 같은 Session의 실제 운반체 입력을 만들며 UI 효과는 호출자가 제공한다.
    makeCarrierInput(input = {}) { return this.#carrierInput.make(input); }
    // 원문의 설치 순서로 같은 실제 월드와 모든 모듈을 연결한다. 오류 시 앞선 효과를 되돌리지 않는다.
    load() {
        const o = this.#live();
        o.connectBuilding(); o.connectMotion(); o.runtime.load();
        o.connectDevastation(); o.connectCarrierDrop(); o.connectPriestPrayer(); o.connectBuilder();
        o.connectGameplayPlacement(); o.connectCursor(); o.loaded = true;
    }
    // 생성과 실제 설치 완료를 구별한다.
    get loaded() { return this.#live().loaded; }
    // 실제 World 생성 뒤 Login/Load 앞에서 같은 복합 전송을 대여하고 전체 runtime owner를 약하게 공개한다.
    bindConnectionTransport(transport,runtimeOwner) {
        const o=this.#live();
        if(o.loaded||this.#login||o.packetTransport||!o.services.localLogin||o.services.localLogin.transport)throw new Error('현재 Session의 초기 전송 대여 시점/중복 오류');
        if(!transport||o.services.connectionRegistry&&o.services.connectionRegistry!==transport.registry)throw new Error('현재 Session과 복합 전송의 실제 owner/Registry 불일치');
        const devices=bindCompositeCampaignTransport(transport,runtimeOwner);o.services.connectionRegistry=devices.registry;o.services.localLogin.transport=devices;
        o.gameplayGlobals.bindRuntimeOwner(this,runtimeOwner);
    }
    // 같은 현재 coordinator를 다음 State7에 인계하며 새 전송/연결을 만들지 않는다.
    sharedConnectionTransport() { return this.#live().services.localLogin?.transport?.composite??null; }
    // 실제 Login 소유자를 만들고 27h 수신 시 같은 Session의 Load·게임 수신 등록을 원본 순서로 실행한다.
    #beginLocalConnection(parentRunning) {
        const o = this.#live();
        if (o.loaded || this.#login || !o.services.localLogin) throw new Error('실제 로컬 Login의 새 수명/장치 계약 오류');
        const create = o.services.worldInstall?.createLogin; // 명시 설치가 소유한 로그인 생성 경계이며 기본 미션은 기존 공장을 그대로 쓴다.
        if (create !== undefined && typeof create !== 'function') throw new TypeError('명시 World 설치의 로그인 공장 누락');
        const prepare=o.services.worldInstall?.prepareLogin; // 일반 분기의 실제 게임 모듈 준비이며 기본 미션은 기존 Load를 유지한다.
        if(prepare!==undefined){if(typeof prepare!=='function')throw new TypeError('명시 World 설치의 로그인 준비 장치 누락');prepare(o,this);}
        const login = create ? create(o, o.services.localLogin, this) : new RawCampaignSessionLoginFront(o, o.services.localLogin, this);
        try {
            if (!login || ['bindServer', 'bindClient', 'registerReceivers', 'begin', 'dispose'].some((name) => typeof login[name] !== 'function')) throw new TypeError('명시 World 설치의 실제 로그인 수명 계약');
            login.bindServer(() => {
                this.load();
                this.registerCarrierCommandPrefix(login.transport.dispatch);
                this.registerConstructionCommands(login.transport.dispatch);
                this.registerFactoryResearchCommands(login.transport.dispatch);
            });
            login.bindClient(); login.registerReceivers();
        } catch (error) { if (typeof login?.dispose === 'function') login.dispose(); throw error; }
        this.#login = login; o.login = login;
        if(prepare){this.registerCarrierCommandPrefix(login.transport.dispatch);this.registerConstructionCommands(login.transport.dispatch);this.registerFactoryResearchCommands(login.transport.dispatch);} // 실제 일반 모듈/Front 뒤 같은 수신 표를 준비하고 나서 Begin을 시작한다.
        return login.begin(parentRunning);
    }
    // 독립 미션의 같은 상태8 시작을 실행한다.
    startLocalConnection() { return this.#beginLocalConnection(false); }
    // 독립 접합의 원문 편의 진입이다. 같은 상태 Poll과 Pump를 한 번씩 실행하고 실제 준비를 확인한다.
    loadLocalConnection() {
        this.startLocalConnection(); this.#login.state.poll(); this.#login.pump();
        if (!this.localConnectionReady()) throw new Error('실제 로컬 미션 로그인 미완료');
    }
    // 외부 State7 부모의 공통 확정을 중첩하지 않고 실제 후반만 준비한다.
    prepareLocalConnectionForState() { return this.#beginLocalConnection(true); }
    // 외부 상태8이 전달한 주소와 포트를 현재 Login의 실제 연결에 넘긴다.
    connectLocalConnectionForState(address, port) {
        this.#live(); if (!this.#login) throw new Error('실제 로그인 없는 부모 상태8 접속');
        return this.#login.connectForState(address, port);
    }
    // CPP RawCampaignSession::TakeServerForState 의 상당이다. 재접속 부모의 State15 진입을 같은 실제 Login 상태 기계로 실행하고 OS 완료를 반환한다.
    // 설치 전·Login 없음·외부 callback 중이면 거부하며, 반납 뒤에는 #live()가 거부한다. (2026-12-09 WB04-E1874 EL-9e3c1a: 주입 대신 Session 경로)
    takeServerForState(assertCurrent = () => {}) {
        const o = this.#live();
        if (!o.loaded || !this.#login || this.#login.transport.callbacksActive?.()) throw new Error('실제 Login/외부 Poll 없는 서버 인수 요청');
        o.localStateGlobals.state().current[0] = 15; // 원문 blocks[3][0]=15 와 같다. 몸체 실행은 Login 상태 기계의 State15 갈래가 맡는다.
        const login = this.#login, local = o.localStateGlobals; // 같은 실제 설치본만 OS 완료 뒤 계속 실행한다.
        const current = () => { assertCurrent(); if (this.#live() !== o || this.#login !== login || o.localStateGlobals !== local) throw new Error('서버 인수 대기 중 Session/Login 교체'); };
        return login.runTakeServer(current);
    }
    // 장기 전송이 현재 Session을 찾았을 때만 같은 Login의 수신 관찰기를 실행한다.
    recordConnectionPacket(connection, packet) { this.#live(); if (this.#login) this.#login.record(connection, packet); }
    // 배송 시점의 실제 Login만 정상/예외 복귀까지 보유한다. 두 동맹 수신은 Login 없는 Editor도 같은 본문을 사용한다.
    receiveFixedLoginPacket(entry, sender, connection, packet) {
        const owner = this.#live(), login = this.#login;
        if (entry === 0x00491220 || entry === 0x0048f880) return receiveFixedAlliancePacket(owner, entry, packet, (kind, player, value) => {
            if (login) return login.statusForNative(kind, player, value);
            const status = owner.services.localLogin?.status; if (typeof status !== 'function') throw new Error('동맹 통지의 실제 MessageBoard 미연결'); return status(kind, player, value);
        });
        if (!login) throw new Error('고정 Login 수신의 실제 현재 Login 미연결');
        return login.receiveFixedLoginPacket(entry, sender, connection, packet);
    }
    // 원본의 로컬 로그인 상태만 Poll하고 큰 부모 상태는 호출자에게 남긴다.
    pollLocalConnectionState() {
        const o = this.#live(); if (!this.#login) return false;
        if (![8, 9, 10, 13, 14].includes(o.localStateGlobals.state().next[0])) return false;
        this.#login.state.poll(); return true;
    }
    // Electron의 실제 State9→즉시8 재접속도 같은 공통 Poll에서 OS 완료 뒤 확정한다. 기본 웹의 동기 호출은 유지한다.
    pollLocalConnectionStateAsync() {
        const o = this.#live(), login = this.#login, local = o.localStateGlobals;
        if (!login || ![8, 9, 10, 13, 14].includes(local.state().next[0])) return false;
        const current = () => { if (this.#live() !== o || this.#login !== login || o.localStateGlobals !== local) throw new Error('비동기 로그인 Poll의 현재 Session/Client 교체'); }; // 기다림 전후 같은 실제 owner/Front만 사용한다.
        return login.state.pollAsync(current).then(() => true);
    }
    // 현재 Login 또는 명시 전송의 실제 큐만 진행한다. 비로그인 경로에는 Login State/timer를 추가하지 않는다.
    pumpLocalConnection() { const o = this.#live(); if (this.#login) this.#login.pump(); else if (o.packetTransport) o.packetTransport.poll(); }
    // 실제 Login과 현재 Player 연결을 사용해 5바이트 활동 패킷을 송신한다.
    sendConnectionHeartbeat(broadcast) {
        const o = this.#live(); if (!this.#login) throw new Error('활동 송신의 실제 Login 없음');
        const packet = Uint8Array.of(1, 0x64, 5, 0, 0);
        if (broadcast) {
            if (o.world.storage.usesNativeTransmissionDevices()) o.world.storage.broadcastAssetPacket(packet);
            else o.tables.broadcast.send(packet);
        } else this.#login.send(9, packet);
    }
    // Client 프레임은 같은 Login 타이머를 실행하며 기한 0은 타이머 본체가 처리한다.
    runConnectionLoginTimer() { this.#live(); if (this.#login) this.#login.timer.run(false); }
    // CPP RawCampaignSession::PollReconnectSave의 전투 관문이다. 전투에서만 실제 Login을 요구하고 주기 저장은 Front에 맡긴다. (2026-12-09 WB04-E1857)
    pollReconnectSave() { const o = this.#live(); if (!o.core.ownerMode.battle) return; if (!this.#login) throw new Error('전투 주기 저장의 실제 Login 미설치'); this.#login.pollReconnectSave(); }
    // 설치된 같은 로컬 Login에 원본 패킷을 넣고 후속 Pump에서 수신한다.
    sendLocalPacket(target, packet) {
        const o = this.#live(); if (!o.loaded) throw new Error('실제 설치 전 원본 패킷 송신');
        if (this.#login) this.#login.send(target, packet);
        else if (o.packetTransport) o.packetTransport.send(target, packet);
        else throw new Error('실제 로컬 Login 전송 없는 원본 패킷 송신');
    }
    // 송금 입력(고정 300/700/1000·All·X 확인)이 같은 현재 SP·Player·AI 지갑·로컬 송신을 빌리는 장치 묶음이다(원본 `RawCampaignSession::MoneyInputHooks`).
    // 로컬 SP 는 암호화 저장소의 float 이고, 연결 Player(플래그 1)에게는 11바이트 송금 packet 을, AI(플래그 0x20)에게는 지갑 가산을 한다. 편집 모드는 잔액 검사를 건너뛴다.
    // 호출 앞에 미션이 설치돼 있어야 하며 numberDialog·askAll 은 호출자(앱)가 더한다. (2026-11-20 WB04-E1126)
    moneyInputHooks() {
        const o = this.#live(); if (!o.loaded) throw new Error('송금의 현재 세션 미설치');
        const view = new DataView(new ArrayBuffer(4)), floatOf = (bits) => { view.setUint32(0, bits >>> 0, true); return view.getFloat32(0, true); };
        const local = () => o.playerState.battleOwner, stored = () => floatOf(o.sp.get(local()));
        const addOwner = (owner, amount) => this.#addMoney(owner, amount);
        return {
            local, known: () => o.playerState.playerKnown, editor: () => o.globals.editor, mission: () => o.globals.missionPost,
            checking: () => o.gameplayGlobals.aiDebug().checking().value,
            money: () => (o.playerState.playerKnown ? stored() : 0), canAfford: (amount) => Boolean(o.globals.editor) || amount <= stored(),
            flags: (owner) => { if (owner >= 9) throw new RangeError('송금 대상 Player 범위'); const at = owner * 180 + 0x50; return (o.players[at] | (o.players[at + 1] << 8) | (o.players[at + 2] << 16) | (o.players[at + 3] << 24)) >>> 0; },
            addOwner, addLocal: (amount) => addOwner(local(), amount), wallet: (owner, amount) => { o.hp.creditWallet(owner, amount); },
            send: (packet) => this.sendLocalPacket(9, packet),
            assertionAt: (expression, file, line) => { const report = o.services.ai?.assertion; if (!report) throw new Error(`송금 현재 원문 진단 장치 미연결: ${file}:${line}`); report(expression); },
        };
    }
    // 같은 현재 Login의 mutable 관찰기와 송신 큐를 UI에 제공한다.
    sendMutableLocalPacket(target, packet) { this.#live().constructionModules.sendChatMutable(target, packet); }
    // 단일 또는 자기 제외 대상에게 같은 실제 원격 Tell 패킷을 전달한다.
    sendPlayerTell(owner, section, others = false) { this.#live().constructionModules.sendRemoteTell(owner, section, others); }
    // 원문(RawCampaignSession::ShowSacrificeMenu): 미션에서는 레벨/문자열/UI 를 조회하지 않고 바로 돌아오며, 비미션에서만 대상의 현재 레벨과 업그레이드 가능 여부로 `SacrificeMenu(대상,레벨,업그레이드)` Tell 을 연다.
    // 이전에는 이 메서드가 없어 단독 미션에서 사제를 제단에 보내면 '희생의 실제 메뉴 부모 미연결' 오류로 중단됐다. (2026-11-22 WB04-E1223)
    showSacrificeMenu(target, tell) {
        const o = this.#live(); if (!o.loaded) throw new Error('설치 전 의식 선택 창 요청');
        if (o.globals.missionPost) return;
        if (!target || target > 65535 || target >= o.core.pool.capacity) throw new RangeError('의식 선택 창의 실제 대상 SID 범위');
        const level = o.rewardCount(target) | 0; const canUpgrade = level < 3 ? 1 : 0; const text = `SacrificeMenu(${target | 0},${level},${canUpgrade})`;
        if (text.length >= 256) throw new RangeError('원문 의식 선택 창256BYTE 서식 범위');
        if (typeof tell !== 'function') throw new Error('의식 선택의 같은 실제 Tell 미연결');
        tell(text);
    }
    // 희생 보상 창의 기술 목록을 채운다. theme가 null이면 전체, 아니면 그 원소만이다. (2026-12-25 E3018)
    appendSacrificeTechnology(target, theme, ui) { appendSacrificeTechnology(() => this.#live(), target, theme, ui); }
    // 보상 창에서 고른 기술·업그레이드·스톰 파워를 서버에 요청한다. 보상 명령이 아니면 false다. (2026-12-25 E3018)
    dispatchRitualChoice(event) { return dispatchSacrificeChoice(() => this.#live(), event, () => this.#carrierInput.dais(), (target, packet) => this.sendLocalPacket(target, packet)); }
    // 원본처럼 설치·상태14·현재 Player와 연결 비트를 모두 확인한다.
    localConnectionReady() {
        const o = this.#live(); if (!this.#login || !o.loaded || o.localStateGlobals.state().phase[0] !== 14 || !o.playerState.playerKnown) return false;
        const owner = o.playerState.battleOwner; return owner < 9 && (o.players[owner * 180 + 0x50] & 1) !== 0;
    }
    // 현재 확정된 원본 상태와 실제 수신 기록을 조회한다.
    localConnectionPhase() { const o = this.#live(); return this.#login ? o.localStateGlobals.state().phase[0] : 0; }
    // 기록은 호출자에게 복사본으로 돌려 같은 실제 목록의 임의 변경을 막는다.
    localConnectionPackets() { this.#live(); return this.#login ? this.#login.wireTypes.slice() : []; }
    // 설치된 같은 Session의 연구 본체를 현재 분배기에 등록한다.
    registerFactoryResearchCommands(dispatch) {
        const o = this.#live(); if ((!o.loaded && !campaignInstallingPacketRegistrationAllowed(o, dispatch)) || !o.factoryResearch) throw new Error('미설치 Session의 연구 수신 등록');
        const bind = this.#constructionPacketBinder(o, dispatch); // Native 연구는 실제 장기 기본 F를 같은 등록 위치에서 대여한다.
        if (bind) bind(0x58); else registerFactoryResearchCommand(dispatch, o.factoryResearch);
    }
    // 공통 객체 명령(원본 가상 6c 입력)이다(cpppj RawCampaignSession::CommandObject). 순서: 네 신전 VT 의 4dbac0(WipeOut·Ascend·Descend)을 공통 부모보다 먼저, 제네레이터(VT 501ea0)의
    // Meltdown(0x030000f8) 요청, 비석/주문 객체 전환(0x030000ce), 그 밖은 공통 객체 명령(소유자·피해·삭제·진단)이다. 처리 1/미처리 0 을 돌려준다. 메뉴의 Detonate!·Meltdown!·Ascend 같은 항목이
    // 입력 큐에서 이 함수로 이어진다. 연결 전에는 이런 명령이 큐 머리에서 소비되지 않아 이후 모든 입력이 막혔다. (2026-11-21 WB04-E1150)
    commandObject(parent, command, parameter = 0) {
        const o = this.#live(); if (!o.loaded || !o.objectCommand) throw new Error('설치 전 공통 객체 명령');
        const raw = o.core.pool.slot(parent), table = new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true);
        // 네 신전 VT(rain/sun/wind/thunder)의 4dbac0 은 공통 객체 부모보다 먼저 실행한다.
        if (table === 0x5196f0 || table === 0x5197a8 || table === 0x519860 || table === 0x519918) {
            if (!o.vortexModules) throw new Error('신전 명령의 실제 Vortex 미설치'); return o.vortexModules.command(parent, command, parameter);
        }
        // 제네레이터 Meltdown: 41c290 은 void 이며 요청을 보낸 뒤 공통 부모를 부르고 UI 에는 1 을 돌려준다.
        if (table === 0x501ea0 && ((command & 0x03ffffff) >>> 0) === 0x030000f8) {
            if (!o.meltdown) throw new Error('실제 제네레이터 Meltdown 미설치'); o.meltdown.command(parent, command, (sid, code) => { o.objectCommand.command(sid, code); }); return 1;
        }
        const body = objectConversionBody(table);
        if (!body) return o.objectCommand.command(parent, command);
        // 비석/주문 객체 전환은 같은 SID 를 재사용한다.
        const definitions = o.assets.game.types();
        const floatBits = (value) => { const view = new DataView(new ArrayBuffer(4)); view.setFloat32(0, value, true); return view.getUint32(0, true); };
        const hooks = makeObjectConversionHooks(o.core.pool, o.core.factory, {
            unpop: (sid, flags) => o.world.unpop(sid, flags), repop: (sid, flags) => o.world.repop(sid, flags),
            defaultFrame: (type) => { if (type < 70 || type - 70 >= definitions.length) throw new RangeError('전환 뒤 현재 기본 프레임 TYPE 범위'); return floatBits(definitions[type - 70].definition.defaultFrame); },
            base: (sid, code) => o.objectCommand.command(sid, code),
        }, (expression) => { if (typeof o.services.ai?.assertion !== 'function') throw new Error('객체 전환 현재 타입 변경 진단 장치 미연결'); o.services.ai.assertion(expression); });
        return new RawObjectConversion(o.core.pool, () => o.gemRewardState.buriedType, hooks).command(parent, command, body);
    }
    // 현재 Factory 가상 표를 확인하고 같은 입력 본체에 원문 명령과 인자를 전달한다.
    commandFactory(parent, code, parameter) {
        const o = this.#live();
        if (!o.loaded || !o.factoryResearch?.handlesNotice(parent) || !o.factoryInput) throw new Error('실제 Factory 입력의 미설치/가상 표 오류');
        return o.factoryInput.input(parent, code, parameter);
    }
    // 운반체 메뉴의 Cast/Drop 명령(원문 RawCampaignSession::CommandCarrierDrop)이다. 설치 뒤에만 허용하고, 운반 투하 상태(권한·지도)를 먼저 준비한 다음
    // 같은 부모·명령·내용물 검색 부모로 실제 Cast/Drop 본체에 전달한다. 0x0300011a(Cast)·0x03000076(Drop)이 입력 큐 머리에서 소비되지 않아 3초 뒤 버려지던 것을 연결한다. (2026-11-22 WB04-E1225)
    commandCarrierDrop(parent, command, listParent) {
        const o = this.#live(); if (!o.loaded) throw new Error('설치 전 Cast/Drop 메뉴');
        o.prepareCarrierDrop(); return o.carrierDrop.command(parent, command, listParent);
    }
    // 사제 기도 명령(원문 RawCampaignSession::CommandPriest)이다. 설치된 기도 본체와 현재 사제(TYPE 158·사제 가상 표 0x50f210)만 허용하고 packed 인자를 그대로 전달한다.
    // 0x030000de(Pray)가 입력 큐에서 소비되지 않던 것을 연결한다. (2026-11-22 WB04-E1225)
    commandPriest(parent, command, parameter) {
        const o = this.#live();
        if (!o.loaded || !o.priestPrayer) throw new Error('기도명령의 현재 사제/설치 계약 오류');
        const raw = o.core.pool.slot(parent), table = new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true);
        if (raw[10] !== 158 || table !== 0x50f210) throw new Error('기도명령의 현재 사제/설치 계약 오류');
        return o.priestPrayer.command(parent, command, parameter);
    }
    // 지식 메뉴의 선택은 같은 Factory 입력 경로를 사용한다.
    selectFactoryKnowledge(parent, code, parameter) { return this.commandFactory(parent, code, parameter); }
    // 설치된 현재 기술 부모의 실제 SID를 반환한다.
    currentTechnologyParent() { return this.#live().player.currentTechnology(); }
    // 실제 생산 dirty 관문을 통과하면 같은 Deck을 갱신하고 기술 내용물을 동기화한다.
    updateProductionContents() {
        const o = this.#live(), mode = o.core.ownerMode;
        if (!o.loaded || (!mode.fort && !mode.battle && !mode.challenge)) return false;
        if (mode.challenge || !o.player.currentTechnology() || !o.core.bookkeeping.productionDirty) return false;
        o.core.bookkeeping.productionDirty = 0;
        o.production.refresh(o.playerState.templateOwner); o.productionSync.synchronize();
        return true;
    }
    // 현재 Session의 실제 GumpForm 호스트를 같은 Client 수명에 빌려준다.
    gumpFormHost() { const o = this.#live(); if (!o.gumpForms) throw new Error('Session의 실제 GumpForm 미설치'); return o.gumpForms; }
    // 현재 Session의 같은 Deck과 내용물 동기화를 설치 관문 뒤 직접 실행한다.
    synchronizeProductionContents() {
        const o = this.#live(); if ((!o.loaded && !campaignUiInstallationAllowed(o) && !campaignProductionInstallationAllowed(o)) || !o.productionSync) throw new Error('설치 전 생산 패널 갱신'); o.productionSync.synchronize();
    }
    // 실제 내용물을 같은 Session의 생성·부착 경로로 만든다.
    createContained(parent, type, argument, flags, attachFlags, quality) {
        const o = this.#live(); if (!o.loaded || !o.contained) throw new Error('설치 전 실제 내용물 생성 요청');
        return o.contained.create(parent, type, argument, flags, attachFlags, quality);
    }
    // 생산 UI가 같은 장기 물리·Player·전투 옵션과 선택적 SP/색표를 참조한다.
    productionContext() {
        const o = this.#live(); return new ProductionControlContext(o.world.storage, o.gameplayGlobals, o.playerRecords, o.battleOptions, o.services.spGlobals ?? null, o.services.ownerColorTables ?? null);
    }
    // 생산 패널과 같은 현재 내용물 검색 전역을 반환한다.
    productionFinder() { return this.#live().contentFinder; }
    // 실제 Session의 현재 기술·설정·시계·생성 장치를 생산 패널 유지 본체에 빌려준다.
    makeProductionMaintenance(globals, panel, wallSeconds, refresh) {
        const o = this.#live();
        // 모든 콜백은 Session 반납 뒤의 저장소 접근을 거부한다.
        const live = () => this.#live();
        // 플레이어 기록의 offset 위치 DWORD 를 범위 확인 뒤 읽는다.
        const readPlayer = (owner, offset) => {
            const current = live(); if (!Number.isInteger(owner) || owner < 0 || owner >= 9) throw new RangeError('생산 유지 현재 Player 범위');
            return new DataView(current.players.buffer, current.players.byteOffset + owner * 0xb4 + offset, 4).getUint32(0, true);
        };
        const reads = {
            active: () => { const current = live(), mode = current.core.ownerMode; return current.loaded && (mode.fort || mode.battle) && !mode.challenge; },
            technology: () => live().player.currentTechnology(), templateTechnology: () => { const current = live(); return current.player.technology(current.playerState.templateOwner); },
            temple: () => { const current = live(); return readPlayer(current.playerState.templateOwner, 0x7c); }, editor: () => live().globals.editor,
            generatorTimer: () => live().gameplayGlobals.gameAux().missionSettings()[0], stockRate: () => live().battleOptions[2],
            artificial: (parent) => { const current = live(), owner = current.core.pool.slot(parent)[34]; return owner !== 0 && readPlayer(owner, 0xb0) !== 0; },
        };
        const hooks = {
            wallSeconds, gameSeconds: () => live().core.processState.now, money: () => { const current = live(); return current.playerState.playerKnown ? spFloat(current.sp.get(current.playerState.battleOwner)) : 0; },
            touchDeck: () => { const current = live(); current.productionDeck.get(current.playerState.templateOwner); },
            pattern: () => selectBridgePattern(live().random.next(10000) | 0),
            create: (...args) => { live().contained.create(...args); }, destroy: (sid) => { live().world.destroy(sid, 0); },
            allowed: (type) => live().production.allowed(type), cost: (type) => live().hp.typeCostUnits(type), refresh,
        };
        return new RawProductionMaintenance(o.core.pool, o.core.types.length, o.contentFinder, globals, panel, reads, hooks);
    }
    // 현재 분산 SP의 실수값을 읽고 설정할 때 같은 비트 표현을 사용한다.
    sp(owner) { return spFloat(this.#live().sp.get(owner)); }
    // 현재 분산 SP에 같은 단정도 값을 기록한다.
    setSp(owner, value) { this.#live().sp.set(owner, spBits(value)); }
    // requestCarrierMove(parent SID, { x, y }, sacrifice=0): 설치된 Session의 현재 선택·연결·내부 전송에 실제 이동 요청을 전달한다.
    requestCarrierMove(parent, destination, sacrifice = 0) {
        const o = this.#live();
        if (!o.loaded || !o.carrierMove) throw new Error('미설치 Session의 이동 명령');
        const point = { x: Math.fround(destination.x), y: Math.fround(destination.y) };
        o.carrierMove.request(parent, point, sacrifice);
    }
    // 현재 시각을 같은 건설·에셋·전투·입자·음향·AI·월드에 원본 순서로 공급한다.
    prepareFrame(time, paused) {
        const o = this.#live(), current = { ...time };
        o.flyerPaused = paused;
        if (o.world.storage.processes.hasDevices()) current.game = o.core.processState.now;
        else o.core.processState.now = current.game;
        o.assetModules.prepareBuilding(current.game); o.assetBindings.prepareFrame(current.game);
        o.combat.prepareFrame(current); o.particles.prepareFrame(current.game, current.number >>> 0);
        o.state.soundState.frame = current.number >>> 0;
        if (!paused) { if (!o.aiRuntime) throw new Error('실제 Session 자동 AI 프레임 설치 전 호출'); o.aiRuntime.frame(); }
        o.world.prepareFrame(current);
        if (!paused) o.keepIsland?.frame(current.game); // 21차 캠페인의 적과 웨이브를 Kernel 앞에서 진행한다. (2026-12-29 E3056)
    }
    // Client 공통 프레임이 Kernel 앞에서 부르는 다리 붕괴 검사이다(원본 ClientMain 의 RunClientBridgeDecay, 00422bc0). 같은 스캔 커서·기한으로 한 프레임에 칸 하나를 골라 붕괴 몸체에 넘긴다.
    // 앱은 Session.runFrame 대신 Client 단일 Kernel 을 쓰므로 이 호출이 없으면 다리에 금이 가거나 무너지지 않았다. (2026-11-22 WB04-E1230)
    scanBridgeDecay(time, paused) { this.#live().world.scanBridgeDecay(time, paused); }
    // 다리 붕괴 검사와 준비를 수행한 뒤 정지하지 않은 Kernel만 한 번 실행한다.
    runFrame(time, paused) {
        const o = this.#live(); o.world.scanBridgeDecay(time, paused); this.prepareFrame(time, paused);
        if (!paused) o.core.kernel.runFrame();
    }
    // 현재 모드와 같은 보상 본체를 사용해 지정 Player에 SP를 가산한다.
    #addMoney(owner, amount) {
        const o = this.#live(); o.rewardState.fixedSpA = o.core.ownerMode.fort; o.rewardState.fixedSpB = Boolean(o.globals.editor);
        o.rewardState.aiMirrorDisabled = o.core.ownerMode.challenge; o.hp.addSp(owner, Math.fround(amount));
    }
    // 6ch 수신은 잔액 관문·가산·안내·서버 방송을 원본 순서대로 처리한다.
    #receiveConstructionMoney(packet) {
        const o = this.#live(); if (!(packet instanceof Uint8Array) || packet.length < 11) throw new RangeError('SP 통지의 실제 11BYTE 부족');
        const amount = () => new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getInt32(7, true);
        // SP 통지를 MessageBoard 상태 표시 장치에 kind·플레이어·값으로 전달한다.
        const notice = (kind, player, value) => {
            const status = o.services.localLogin?.status; if (typeof status !== 'function') throw new Error('SP 통지의 실제 MessageBoard 장치 미연결');
            status(kind, player, value >>> 0);
        };
        if (!packet[6]) {
            if (o.core.processState.server && packet[5] !== o.playerState.battleOwner) {
                const source = packet[5], available = source > 0 && source < 9 ? this.sp(source) : 0;
                if (available < amount()) { o.assetModules.prepareConstruction(); o.construction.chargeShortfall(0, packet[5], -10000, -10000, 0, 0); return; }
            }
            if (packet[5] !== o.playerState.battleOwner) this.#addMoney(packet[5], (-amount()) | 0);
        }
        if (packet[6] === 2) {
            if (!battleIncomePeriod(o.battleOptions)) return; const current = amount();
            if (current !== battleIncomeAmount(o.battleOptions)) return; notice(18, packet[5], current);
        }
        this.#addMoney(packet[4], amount());
        if (packet[4] === o.playerState.battleOwner && !packet[6]) notice(4, packet[5], amount());
        if (o.core.processState.server) o.tables.broadcast.send(packet);
    }
    // 외부 전송이 없는 단독 Login의 실제 내부 분배기만 typed 수신에 사용한다.
    #internalLoginDispatch(o, dispatch) {
        return Boolean(o.services.localLogin && !o.services.localLogin.transport && !o.packetTransport && this.#login?.transport?.dispatch === dispatch);
    }
    // Native 전송은 고정 건설 F를 요구하고 실제 내부 Login은 기존 typed 수신을 유지한다.
    #constructionPacketBinder(o, dispatch) {
        if (!o.world.storage.usesNativeTransmissionDevices()) return null;
        if (this.#internalLoginDispatch(o, dispatch)) return null;
        const source = o.services.localLogin?.transport ?? o.packetTransport; // 실제 Login 또는 설치가 선택한 같은 독립 Fort 전송만 빌린다.
        const bind = typeof source?.bindConstructionPacketReceiver === 'function' ? type => source.bindConstructionPacketReceiver(type) : undefined;
        if (typeof bind !== 'function') throw new Error('Native 건설/연구의 실제 Client 기본 수신기 미설치');
        return bind;
    }
    // 고정 Native 진입값으로 기존 실제 본문을 선택한다. packet[1]이나 현재 등록표로 재분배하지 않는다.
    receiveFixedConstructionPacket(entry, sender, packet) {
        const o = this.#live();
        switch (entry) {
        case 0x00444af0: o.assetModules.prepareConstruction(); return o.construction.receiveCommandPacket(sender, packet);
        case 0x004441b0: o.assetModules.prepareConstruction(); return o.construction.receiveNotice(packet);
        case 0x004427b0: if (!o.buildingData) throw new Error('Native37h의 실제 현재 건설 데이터 본문 미연결'); return o.buildingData.receive(packet);
        case 0x00453d70: if (!o.factoryResearch) throw new Error('Native58h의 실제 현재 연구 본문 미연결'); return o.factoryResearch.receive(sender, packet);
        case 0x004436f0: return o.salvageCommand.receive(sender, packet);
        case 0x004dc050: return o.vortexDeparture.receive(sender | 0, packet);
        case 0x004332c0: {
            o.assetModules.prepareConstruction(); const c = o.core; // 같은 실제 지형/TYPE/진단으로 원문 취소 본문을 호출한다.
            return receiveConstructionReject(packet, { pool: c.pool, hash: c.hash, types: c.types, frames: o.metadata.frames,
                patternTypes: o.state.constructionState.clear.patternTypes, get noIslandType() { return c.bridgeState.noIslandType; }, diagnostics: o.metadata.geometry.decoderDiagnostics },
            (sid, flags) => o.world.destroy(sid, flags));
        }
        case 0x004d56f0: return this.#receiveConstructionMoney(packet);
        default: throw new RangeError('건설/연구의 알 수 없는 Native F 코드값');
        }
    }
    // 설치된 건설·회수·승천·취소·SP 수신을 같은 실제 Session 분배 표에 원래 순서로 등록한다.
    registerConstructionCommands(dispatch) {
        const o = this.#live(); if (!o.loaded && !campaignInstallingPacketRegistrationAllowed(o, dispatch)) throw new Error('미설치 Session의 건설 수신 등록');
        const bind = this.#constructionPacketBinder(o, dispatch); // 외부 Native는 실제 F가 없으면 일반 closure로 지연 수신을 우회하지 않는다.
        if (bind) { bind(0x3e); bind(0x3f); } else o.construction.register(dispatch, () => o.assetModules.prepareConstruction());
        if (!o.buildingData) throw new Error('실제 건설 상태 수신 본체 미설치');
        if (bind) bind(0x37); else { dispatch.requireLength(0x37, 0xffff); registerConstructionData(dispatch, o.buildingData); }
        if (bind) { for (const type of [0x54, 0x51, 0x2f, 0x6c]) bind(type); return; } // 각 caller의 기존 한 행 순서를 유지한다.
        // typed 등록은 같은 기존 본문/NULL observer·길이 정책을 유지한다.
        for (const [type, entry, length] of [[0x54,0x004436f0,8],[0x51,0x004dc050,8],[0x2f,0x004332c0,15],[0x6c,0x004d56f0,11]]) {
            dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
            dispatch.register(type, (sender, _connection, packet) => { this.receiveFixedConstructionPacket(entry, sender, packet); });
        }
    }
    // 각 수신 시 현재 Session의 무시 목록·Tell·안내·방송과 게임 시계를 빌린다.
    #allianceDevices() {
        const o = this.#live(), tell = o.services.factoryTell;
        return {
            boss: () => o.state.assetState.readBoss(), ignoredSubscriber: (subscriber) => o.chatGlobals.ignored.includes(subscriber),
            tell: (text) => { if (typeof tell !== 'function') throw new Error('동맹 협상의 실제 Tell 미연결'); tell(decodeOriginalText(Uint8Array.from(text, (letter) => letter.charCodeAt(0)))); },
            status: (kind, owner, value) => {
                if (this.#login) this.#login.showStatus(kind, owner, value);
                else { const status = o.services.localLogin?.status; if (typeof status !== 'function') throw new Error('동맹 협상의 실제 MessageBoard 미연결'); status(kind, owner, value); }
            },
            broadcast: (packet) => o.tables.broadcast.send(packet), gameSeconds: () => o.core.processState.now,
        };
    }
    // 현재 Player의 6fh 거절을 먼저 처리한 뒤 같은 패킷을 기존 방송으로 보낸다.
    rejectDraw() {
        const o = this.#live(), aux = o.gameplayGlobals.gameAux(), packet = Uint8Array.of(1, 0x6f, 6, 0, 0, 0);
        o.participation.receiveDraw(packet, { get value() { return aux.scheduledDrawDeadline; }, set value(value) { aux.scheduledDrawDeadline = value; } }, this.#allianceDevices());
        o.tables.broadcast.send(packet);
    }
    // Carrier 등록의 첫 77h·79h·6fh를 같은 Player와 현재 협상 장치에 연결한다.
    registerAllianceNegotiationCommands(dispatch) {
        const o = this.#live(); if (!o.loaded && !campaignInstallingPacketRegistrationAllowed(o, dispatch)) throw new Error('미설치 Session의 동맹 수신 등록');
        const bind = this.#carrierPacketBinder(o, dispatch);
        if (bind) { for (const type of [0x77, 0x79, 0x6f]) bind(type); return; } // Native는 같은 세 고정 F만 순서대로 대여한다.
        // 원문 순서대로 동일한 6BYTE 직접 수신 metadata와 본문을 등록한다.
        for (const [type, entry] of [[0x77, 0x0048f7f0], [0x79, 0x0048f8f0], [0x6f, 0x004900e0]]) {
            dispatch.observe(type, () => {}); dispatch.version(type, 1, 0); dispatch.requireLength(type, 6);
            dispatch.registerDirect(type, (sender, _connection, packet) => { this.#receiveFixedCarrierPacket(entry, sender, packet); });
        }
    }
    // 33h의 서버 SID만 현재 World에서 Unpop·원문 frame 저장·Pop한다.
    #receivePosition(packet) {
        const o = this.#live(); if (packet.length < 6) throw new RangeError('위치 수신의 WORD SID 부족');
        const sid = packet[4] | (packet[5] << 8), c = o.core;
        if (sid >= 5 && sid < 15000) return;
        if (c.pool.slot(sid)[11] & 7) return;
        o.world.unpop(sid, 0); const raw = c.pool.allocated(sid), data = new DataView(packet.buffer, packet.byteOffset, packet.byteLength);
        new DataView(raw.buffer, raw.byteOffset, raw.byteLength).setUint32(36, data.getUint32(14, true), true);
        const x = Math.fround(data.getInt32(6, true) / 65536), y = Math.fround(data.getInt32(10, true) / 65536);
        o.world.pop(sid, x, y, 0);
    }
    // 34h는 현재 화면 크기와 같은 Client 카메라 목표·갱신 전역에만 요청한다.
    #receiveCamera(packet) {
        const o = this.#live(), data = new DataView(packet.buffer, packet.byteOffset, packet.byteLength);
        const y = data.getFloat32(8, true), x = data.getFloat32(4, true);
        if (typeof o.services.cameraScreenSize !== 'function') throw new Error('카메라 수신의 현재 논리 화면 크기 장치 미연결');
        const size = o.services.cameraScreenSize(); this.requestCameraCenter(x, y, size.x, size.y);
    }
    // 35h는 현재 게임 시각으로 건설 효과를 준비한 뒤 실제 섬 정리를 호출한다.
    #receiveDropIsland(packet) {
        const o = this.#live(), data = new DataView(packet.buffer, packet.byteOffset, packet.byteLength);
        const x = Math.fround(data.getInt32(4, true) / 65536), owner = data.getUint32(16, true), flags = data.getUint32(12, true);
        const y = Math.fround(data.getInt32(8, true) / 65536);
        if (!o.buildingEffects) throw new Error('섬 정리 수신의 실제 건설 효과 미설치');
        o.assetModules.prepareBuilding(o.core.processState.now); o.buildingEffects.dropIsland(x, y, flags, owner);
    }
    // 6ah는 신규 Form에만 같은 DaisProcess를 부착하고 기존 Form의 현재 PID 필드만 갱신한다.
    #receiveDaisPacket(packet) {
        const o = this.#live(), c = o.core; if (c.pool.edition !== 'patch1078') throw new TypeError('Dais 수신의 PATCH 판본 불일치');
        if (packet.length < 8) throw new RangeError('Dais 수신의 Form DWORD 물리 부족');
        const form = new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint32(4, true);
        if (form > 65535 || form >= c.pool.capacity) throw new RangeError('Dais 수신의 Form DWORD 물리 범위');
        const free = (c.pool.slot(form)[11] & 1) !== 0;
        if (packet.length < 9) throw new RangeError('Dais 수신의 현재 mask BYTE 물리 부족');
        const mask = packet[8], assertion = (expression, line) => o.world.storage.assertDisplay(expression, '..\\o\\_p_daisprocessdata.cpp', line);
        if (free) {
            if (mask !== 0xff) assertion('*(( char *)((char *)zacket+8) ) == (char)0xFFFFFFFF', 0x36);
            const pending = new DaisProcess();
            try {
                const parent = readDaisProcessData(pending.fields, packet, true), type = o.gameplayGlobals.gameAux().daisProcessType;
                if (parent > 65535 || parent >= c.pool.capacity) throw new RangeError('Dais 수신의 parent DWORD 물리 범위');
                c.processes.attach(pending, type, parent, 0x10, form);
            } finally { if (!c.kernel.find(pending)) pending.destroy(); }
            return;
        }
        if (mask & 1) assertion('(*(char *)(( (char *)zacket+8) ) & 1) == 0', 0x3e);
        const current = c.processes.fromForm(form); readDaisProcessData(current instanceof DaisProcess ? current.fields : null, packet, false);
    }
    // 3ah는 새 총 Process만 명시 Form에 부착하고 기존 PID의 부모와 예약을 보존한다.
    #receiveGunPacket(packet) {
        const o = this.#live(), c = o.core;
        if (packet.length < 9) throw new RangeError('총 수신의 실제9BYTE 머리 부족');
        const number = new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint32(4, true);
        if (!number || number > 65535 || number >= c.pool.capacity) throw new RangeError('총 수신의 명시 Form SID 물리 범위');
        const assertion = (expression, line) => o.world.storage.assertDisplay(expression, 'c:\\ns\\o\\_p_gunprocessdata.cpp', line);
        if (c.pool.slot(number)[11] & 1) {
            if (packet[8] !== 0xff) assertion('*(( char *)((char *)zacket+8) ) == (char)0xFFFFFFFF', 0x4e);
            o.assetBindings.prepareFrame(c.processState.now); const logic = o.assetBindings.gun, fields = new GunProcessFields(), pending = new GunProcess(logic, fields);
            try {
                logic.initializeReceived(fields); const parent = { value: 0 }; logic.readData(fields, packet, parent);
                if (parent.value > 65535 || parent.value >= c.pool.capacity) throw new RangeError('총 수신의 DWORD 부모 SID 물리 범위');
                c.processes.attach(pending, o.gameplayGlobals.gameAux().gunProcessType, parent.value, 0x10, number);
            } finally { if (!c.kernel.find(pending)) pending.destroy(); }
            return;
        }
        if (packet[8] & 1) assertion('(*(char *)(( (char *)zacket+8) ) & 1) == 0', 0x56);
        const current = c.processes.fromForm(number); if (!(current instanceof GunProcess)) throw new Error('총 수신의 현재 PID/outer 객체 미발견');
        o.assetBindings.prepareFrame(c.processState.now); o.assetBindings.gun.readData(current.fields, packet, { value: 0 });
    }

    // 39h는 임시 객체로 부모 테마를 선택한 뒤 같은 Host의 명시 Form에 실제 객체를 부착한다.
    #receiveFlyerPacket(packet) {
        const o = this.#live(), c = o.core;
        if (packet.length < 9) throw new RangeError('비행 수신의 실제9BYTE 머리 부족');
        const number = new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint32(4, true);
        if (!number || number > 65535 || number >= c.pool.capacity) throw new RangeError('비행 수신의 명시 Form SID 물리 범위');
        const assertion = (expression, line) => o.world.storage.assertDisplay(expression, 'c:\\ns\\o\\_p_baseflyerprocessdata.cpp', line);
        const parentSid = (value) => { if (value > 65535 || value >= c.pool.capacity) throw new RangeError('비행 수신의 DWORD 부모 SID 물리 범위'); return value; };
        if (c.pool.slot(number)[11] & 1) {
            if (packet[8] !== 0xff) assertion('*(( char *)((char *)zacket+8) ) == (char)0xFFFFFFFF', 0x60);
            if (!o.flyer) throw new Error('비행 수신의 실제 비행 본체 미연결');
            const probeFields = new FlyerProcessFields(); let probe = new FlyerProcess(o.flyer, probeFields), pending = null;
            try {
                RawFlyerProcess.initializeReceived(probeFields, 2);
                const firstParent = parentSid(RawFlyerProcess.readData(probeFields, packet)), type = c.pool.slot(firstParent)[10];
                if (type >= c.types.length) throw new RangeError('비행 수신의 현재 부모 TYPE 물리 범위');
                const fields = new FlyerProcessFields(); pending = new FlyerProcess(o.flyer, fields); RawFlyerProcess.initializeReceived(fields, c.types[type].theme);
                RawFlyerProcess.destructFields(probeFields); probe.destroy(); probe = null;
                const parent = parentSid(RawFlyerProcess.readData(fields, packet));
                c.processes.attach(pending, o.gameplayGlobals.gameAux().flyerProcessType, parent, 0x10, number);
            } finally {
                if (probe) { RawFlyerProcess.destructFields(probeFields); probe.destroy(); }
                if (pending && !c.kernel.find(pending)) { RawFlyerProcess.destructFields(pending.fields); pending.destroy(); }
            }
            return;
        }
        if (packet[8] & 1) assertion('(*(char *)(( (char *)zacket+8) ) & 1) == 0', 0x76);
        const current = c.processes.fromForm(number); if (!(current instanceof FlyerProcess)) throw new Error('비행 수신의 현재 PID/outer 미발견');
        RawFlyerProcess.readData(current.fields, packet);
    }

    // 86h는 선택된 세 명령만 현재 부모의 첫 비행 Form/PID에 전달한다.
    #receiveFlyerCommand(packet) {
        const o = this.#live(), c = o.core, data = new DataView(packet.buffer, packet.byteOffset, packet.byteLength), command = data.getUint32(12, true);
        const line = command === 1 ? 0xda : command === 2 ? 0xe4 : command === 3 ? 0xee : 0;
        if (!line) return;
        const type = o.gameplayGlobals.gameAux().flyerProcessType, parent = data.getUint32(4, true);
        if (parent > 65535 || parent >= c.pool.capacity) throw new RangeError('비행명령의 실제 DWORD 부모 SID 물리 범위');
        const form = findAttachedProcess(c.pool, parent, type);
        if (!form) o.world.storage.assertDisplay('processSid', '\\Ns\\O\\Flyer.cpp', line);
        const current = c.processes.fromForm(form); if (!(current instanceof FlyerProcess)) throw new Error('비행명령의 현재 Form PID에 대한 실제 Flyer outer 미연결');
        if (!o.flyer) throw new Error('86h 명령의 현재 Flyer 기한 본체 미연결'); o.flyer.command(current.fields, command);
    }

    // 아비어리 데이터는 새 Form만 부착하고 기존 Form은 현재 PID의 필드만 갱신한다.
    #receiveAviaryPacket(message, packet) {
        const o = this.#live(), c = o.core;
        if (![0x38, 0x73, 0x74].includes(message)) throw new RangeError('미지원 아비어리 수신 종류');
        if (packet.length < 9) throw new RangeError('아비어리 수신의 실제9BYTE 머리 부족');
        const number = new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint32(4, true);
        if (!number || number > 65535 || number >= c.pool.capacity) throw new RangeError('아비어리 수신의 명시 Form SID 물리 범위');
        const file = message === 0x38 ? 'c:\\ns\\o\\_p_sunaviaryprocessdata.cpp' : message === 0x73 ? 'c:\\ns\\o\\_p_rainaviaryprocessdata.cpp' : 'c:\\ns\\o\\_p_windaviaryprocessdata.cpp';
        const assertion = (expression, line) => o.world.storage.assertDisplay(expression, file, line);
        const parentSid = (value) => { if (value > 65535 || value >= c.pool.capacity) throw new RangeError('아비어리 수신의 DWORD 부모 SID 물리 범위'); return value; };
        if (c.pool.slot(number)[11] & 1) {
            if (packet[8] !== 0xff) assertion('*(( char *)((char *)zacket+8) ) == (char)0xFFFFFFFF', message === 0x74 ? 0x4e : 0x3c);
            const logic = message === 0x38 ? o.sunAviary : message === 0x73 ? o.rainAviary : o.windAviary;
            if (!logic) throw new Error('아비어리의 실제 생성 본체 미연결');
            const fields = message === 0x38 ? new SunAviaryProcessFields() : message === 0x73 ? new RainAviaryProcessFields() : new WindAviaryProcessFields();
            const pending = message === 0x38 ? new SunAviaryProcess(logic, fields) : message === 0x73 ? new RainAviaryProcess(logic, fields) : new WindAviaryProcess(logic, fields);
            try {
                if (message === 0x74) RawWindAviaryState.initialize(fields, c.processState.server, c.processState.now); else logic.initialize(fields);
                const parent = message === 0x74 ? RawWindAviaryState.readProcess(fields, packet) : readAviaryProcessData(fields.bytes, packet);
                const type = message === 0x38 ? o.sunAviaryType : message === 0x73 ? o.rainAviaryType : o.windAviaryType;
                c.processes.attach(pending, type, parentSid(parent), 0x10, number);
            } finally { if (!c.kernel.find(pending)) pending.destroy(); }
            return;
        }
        if (packet[8] & 1) assertion('(*(char *)(( (char *)zacket+8) ) & 1) == 0', message === 0x74 ? 0x56 : 0x44);
        const current = c.processes.fromForm(number);
        if (message === 0x74) RawWindAviaryState.readProcess(current instanceof WindAviaryProcess ? current.fields : new Uint8Array(0), packet);
        else readAviaryProcessData(current instanceof SunAviaryProcess || current instanceof RainAviaryProcess ? current.fields.bytes : new Uint8Array(0), packet);
    }

    // 4ah/4bh는 같은 Client의 검증 DWORD와 현재 TYPE·로그를 공유한다.
    #receiveVerification(packet, freePacket) {
        const o = this.#live(), c = o.core, aux = o.gameplayGlobals.gameAux();
        const state = {
            get sid() { return aux.verifySid; }, set sid(value) { aux.verifySid = value; },
            get previous() { return aux.previousVerifySid; }, set previous(value) { aux.previousVerifySid = value; },
        };
        const hooks = {
            assertion: (expression, file, line) => o.world.storage.assertDisplay(expression, file, line),
            typeName: (sid) => { const type = c.pool.slot(sid)[10]; if (type >= c.types.length) throw new RangeError('검증 간격의 현재 TYPE 물리 범위'); return c.types[type].name.split('\0', 1)[0]; },
            log: o.services.player.log,
        };
        if (freePacket) receiveFreeSquidVerification(c.pool, packet, state, hooks); else beginSquidVerification(c.pool, packet, state, hooks);
    }

    // 2dh는 현재 내용물 TYPE과 실제 Form 가상 표에 맞는 부착 본체를 고른다. (2026-11-18 WB04-E731)
    #receiveContent(packet) {
        const o = this.#live(), c = o.core;
        // 현재 슬롯의 가상 표를 선택할 때마다 다시 읽는다.
        const table = (sid) => {
            const raw = c.pool.slot(sid);
            return new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true);
        };
        receiveContentSquid(c.pool, packet, {
            // 현재 파인더의 내용물 타입으로 같은 공장의 슬롯을 가져온다.
            contentType: () => o.contentFinder.containedType,
            take: (type, sid) => c.factory.take(type, sid),
            // 공용 WORD 설정기가 선택한 경우에만 지면 변경을 알린다.
            word: (sid, value) => setRawSquidWord(c.pool, sid, value, c.bridgeState.bridgeType, (current) => c.building.notifySurface(current)),
            // Form은 기본 플래그 1을 반환하고 자산은 현재 슬롯의 추가 상태를 읽는다.
            firstPop: (sid) => {
                const current = table(sid);
                if (isFormConstructorVtable(current)) return 1;
                if (!SquidFactory.supportsConstructedVtable(current)) throw new Error('내용물 수신의 현재 가상30 미연결');
                return c.factory.firstPopFlags(sid);
            },
            // 첫 Pop 처리 뒤 현재 가상 표에 맞는 부착 함수를 고른다.
            attach: (sid, parent, flags) => {
                const current = table(sid);
                if (current === SQUID_FORM_VTABLES.content) {
                    o.contentForms.attach(sid, parent, flags);
                    return;
                }
                if (isFormConstructorVtable(current)) {
                    c.factory.attachForm(sid, parent, flags);
                    return;
                }
                if (!SquidFactory.supportsConstructedVtable(current)) throw new Error('내용물 수신의 현재 가상50 미연결');
                o.world.attachBaseAsset(sid, parent, flags);
            },
        });
    }

    // 현재 삭제 수신의 공유 Pool/SP 추적·환불/삭제 본문이다.
    #receiveDeletedPacket(packet) {
        const current = this.#live(), core = current.core, patch = current.priestState.regen.patch, sp = current.sp;
        receiveDeletedSquid(core.pool, packet, {
            boss: () => core.processState.boss,
            assertion: (expression, file, line) => current.world.storage.assertDisplay(expression, file, line),
            typeName: (sid) => { const type = core.pool.slot(sid)[10]; if (type >= core.types.length) throw new RangeError('삭제 수신의 현재 TYPE 물리 범위'); return core.types[type].name.split('\0', 1)[0]; },
            log: current.services.player.log,
            dependType: () => current.gameplayGlobals.gameAux().dependFormType,
            refund: (sid, owner) => current.hp.refund(sid, owner, true),
            destroy: (sid, flags) => {
                if (current.world.storage.usesNativeTransmissionDevices()) restoreContentDeletionPaid(core.pool, sid, flags);
                return current.world.destroy(sid, flags);
            },
            auditSp: () => {
                let sample = patch.readSample();
                if ((sp.offset >>> 0) !== (sp.trackingOffset >>> 0)) patch.writeChangedSample(sample);
                if (patch.remaining) {
                    if (current.playerState.playerKnown) {
                        const money = spFloat(sp.get(current.playerState.battleOwner));
                        sample = patch.readSample();
                        if (money > 7000) patch.writeChangedSample(sample);
                    }
                    patch.remaining = (patch.remaining - 1) >>> 0;
                }
                if (!sp.firstPoolReady) patch.writeChangedSample(sample);
                if (sp.permutation()[0] === -1) patch.writeChangedSample(sample);
            },
        });
    }

    // 현재 감시 Form의 실제 타입/가상 표와 부착 본문이다.
    #receiveDependencyPacket(packet) {
        const current = this.#live(), core = current.core;
        receiveDependencySquid(core.pool, packet, {
            dependType: () => current.gameplayGlobals.gameAux().dependFormType,
            take: (type, sid) => core.factory.take(type, sid),
            dependencyAttach: (sid, parent, flags) => {
                const raw = core.pool.slot(sid);
                if (new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true) !== SQUID_FORM_VTABLES.depend) throw new Error('감시 수신의 현재 가상74 미연결');
                core.factory.attachForm(sid, parent, flags);
            },
        });
    }

    // 같은 장기 압축 캐시/TYPE로 해독하고 객체 본문에 직접 전달한다.
    #receiveCompressedPacket(packet) {
        const current = this.#live(), core = current.core;
        const image = decodeCompressedSquid(packet, current.gameplayGlobals.gameAux().squidTransmission, {
            assertion: (expression, file, line) => current.world.storage.assertDisplay(expression, file, line),
            defaultType: () => core.bridgeState.bridgeType,
            type: (type) => { if (type >= core.types.length) throw new RangeError('압축 객체의 현재 TYPE 물리 범위'); return core.types[type]; },
            maximumHp: (selected) => core.factory.readSelectedHitPoints(selected, core.types),
        });
        receiveSessionSquid(current, image);
    }

    // Native의 불변 코드값으로 현재 같은 gameplay 본문만 선택한다. 패킷 kind/현재 분배 표로 G를 다시 조회하지 않는다.
    receiveFixedGameplayPacket(entry, packet) {
        const o = this.#live();
        switch (entry) {
        case 0x004a71c0: return this.#receivePosition(packet);
        case 0x004333f0: return this.#receiveCamera(packet);
        case 0x0046e940: return this.#receiveDropIsland(packet);
        case 0x00489ee0: if (!o.motion?.paths) throw new Error('Path 수신의 실제 이동 본체 미연결'); return o.motion.paths.receivePacket(packet);
        case 0x0044a280: return this.#receiveDaisPacket(packet);
        case 0x00433c30: return receiveSessionSquid(o, packet);
        case 0x0046a0c0: return this.#receiveGunPacket(packet);
        case 0x0045e2b0: return this.#receiveFlyerPacket(packet);
        case 0x00497030: return o.core.processes.receiveSharedRegular(packet);
        case 0x00426490: return this.#receiveFlyerCommand(packet);
        case 0x004436b0: return receiveRemoteDeletedSquid(o.core.pool, packet, (sid, flags) => o.world.destroy(sid, flags));
        case 0x00433120: return receiveRemoteDeletedSquids(o.core.pool, packet, (sid, flags) => o.world.destroy(sid, flags));
        case 0x00434080: return this.#receiveCompressedPacket(packet);
        case 0x00466d30: case 0x00466b60:
            if (!o.combat) throw new Error('애니메이션 수신의 실제 전투 본체 미연결');
            return o.combat.receiveAnimationPacket(entry === 0x00466d30 ? 0x3b : 0x3c, packet);
        case 0x0045e410: case 0x0045e5d0: case 0x0045e4f0: return this.#receiveAviaryPacket(entry === 0x0045e410 ? 0x38 : entry === 0x0045e5d0 ? 0x73 : 0x74, packet);
        case 0x00432710: case 0x004326e0: return this.#receiveVerification(packet, entry === 0x00432710);
        case 0x004327b0: return this.#receiveContent(packet);
        case 0x00433170: return this.#receiveDeletedPacket(packet);
        case 0x00432850: return this.#receiveDependencyPacket(packet);
        case 0x0044dba0: return receiveDeveloperCommandPacket(packet, text => { if (typeof o.executeDeveloperCommand !== 'function') throw new Error('실제 개발자 명령 해석기 미연결'); o.executeDeveloperCommand(text); });
        case 0x004cf980: return receiveRemoteTellPacket(packet, text => { if (typeof o.services.factoryTell !== 'function') throw new Error('원격 Tell의 실제 현재 cf730 미연결'); o.services.factoryTell(decodeOriginalText(Uint8Array.from(text, letter => letter.charCodeAt(0)))); });
        case 0x004266c0: return o.buildingModules.receiveGeyserMined(packet);
        default: throw new RangeError('알 수 없는 고정 gameplay 수신 본문');
        }
    }

    // Native 장치가 없는 독립 전송의 기존 gameplay 등록 본문이다. 원래 observer/등록 순서를 그대로 유지한다.
    #registerTypedGameplayPackets(dispatch) {
        const o = this.#live();
        registerDeveloperCommandPacket(dispatch, (text) => {
            this.#live(); if (typeof o.executeDeveloperCommand !== 'function') throw new Error('실제 개발자 명령 해석기 미연결'); o.executeDeveloperCommand(text);
        }, (expression, file, line) => o.world.storage.assertDisplay(expression, file, line));
        registerMissionSettingsPacket(dispatch, o.gameplayGlobals.gameAux().missionSettings());
        // 원본 세 고정 길이의 현재 등록 metadata를 순서대로 설정한다.
        for (const [type, length] of [[0x33, 18], [0x34, 12], [0x35, 20]]) { dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, length); }
        dispatch.register(0x33, (_sender, _connection, packet) => this.#receivePosition(packet));
        dispatch.register(0x34, (_sender, _connection, packet) => this.#receiveCamera(packet));
        dispatch.register(0x35, (_sender, _connection, packet) => this.#receiveDropIsland(packet));
        const storage = o.world.storage;
        dispatch.observePacket(0x30, (packet, sending) => observePathData(packet, sending, (expression, file, line) => storage.assertDisplay(expression, file, line)));
        dispatch.version(0x30, 1, 0); dispatch.requireLength(0x30, 0xffff);
        dispatch.register(0x30, (_sender, _connection, packet) => { this.#live(); if (!o.motion?.paths) throw new Error('Path 수신의 실제 이동 본체 미연결'); o.motion.paths.receivePacket(packet); });
        dispatch.observe(0x6a, null); dispatch.version(0x6a, 1, 0); dispatch.requireLength(0x6a, 0xffff);
        dispatch.register(0x6a, (_sender, _connection, packet) => this.#receiveDaisPacket(packet));
        // 공통 객체 수신은 현재 Session의 같은 Pool과 장기 전역을 사용한다.
        dispatch.observe(0x2c, null); dispatch.version(0x2c, 1, 0); dispatch.requireLength(0x2c, 35);
        dispatch.register(0x2c, (_sender, _connection, packet) => receiveSessionSquid(this.#live(), packet));
        // 총 Process 전체 수신은 같은 Host의 명시 Form과 현재 PID를 쓴다.
        dispatch.observe(0x3a, null); dispatch.version(0x3a, 1, 0); dispatch.requireLength(0x3a, 0xffff);
        dispatch.register(0x3a, (_sender, _connection, packet) => this.#receiveGunPacket(packet));
        // 비행 데이터와 직접 명령은 같은 현재 Process Host를 사용한다.
        dispatch.observe(0x39, null); dispatch.version(0x39, 1, 0); dispatch.requireLength(0x39, 0xffff);
        dispatch.register(0x39, (_sender, _connection, packet) => this.#receiveFlyerPacket(packet));
        dispatch.observe(0x86, () => {}); dispatch.version(0x86, 1, 0); dispatch.requireLength(0x86, 20);
        dispatch.registerDirect(0x86, (_sender, _connection, packet) => this.#receiveFlyerCommand(packet));
        // 발사·회전 데이터는 같은 실제 전투 바인딩의 현재 Host 수신기로 전달한다.
        for (const type of [0x3b, 0x3c]) {
            dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, 0xffff);
            dispatch.register(type, (_sender, _connection, packet) => { this.#live(); if (!o.combat) throw new Error('애니메이션 수신의 실제 전투 본체 미연결'); o.combat.receiveAnimationPacket(type, packet); });
        }
        // 세 아비어리 데이터도 각각 같은 현재 Session의 Host에 전달한다.
        for (const type of [0x38, 0x73, 0x74]) {
            dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, 0xffff);
            dispatch.register(type, (_sender, _connection, packet) => this.#receiveAviaryPacket(type, packet));
        }
        // 원격 삭제는 현재 Pool과 World의 실제 flags 0 삭제를 사용한다.
        dispatch.observe(0x53, () => {}); dispatch.version(0x53, 1, 0); dispatch.requireLength(0x53, 6);
        dispatch.register(0x53, (_sender, _connection, packet) => { this.#live(); receiveRemoteDeletedSquid(o.core.pool, packet, (sid, flags) => o.world.destroy(sid, flags)); });
        dispatch.observePacket(0x62, (packet, sending) => observeRemoteDeletedSquids(packet, sending, (expression, file, line) => o.world.storage.assertDisplay(expression, file, line)));
        dispatch.version(0x62, 1, 0); dispatch.requireLength(0x62, 0xffff);
        dispatch.register(0x62, (_sender, _connection, packet) => { this.#live(); receiveRemoteDeletedSquids(o.core.pool, packet, (sid, flags) => o.world.destroy(sid, flags)); });
        // free 검증과 검증 시작은 같은 장기 두 DWORD를 사용한다.
        for (const [type, length] of [[0x4a, 7], [0x4b, 6]]) {
            dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
            dispatch.register(type, (_sender, _connection, packet) => this.#receiveVerification(packet, type === 0x4a));
        }
        // 내용물 데이터는 현재 Form 가상 표에 따라 실제 부착을 선택한다. (2026-11-18 WB04-E731)
        dispatch.observe(0x2d, null); dispatch.version(0x2d, 1, 0); dispatch.requireLength(0x2d, 18);
        dispatch.register(0x2d, (_sender, _connection, packet) => this.#receiveContent(packet));
        // 삭제 통지는 같은 월드와 공유 SP 추적 상태를 사용한다. (2026-11-18 WB04-E733)
        dispatch.observe(0x2e, null); dispatch.version(0x2e, 1, 0); dispatch.requireLength(0x2e, 8);
        dispatch.register(0x2e, (_sender, _connection, packet) => this.#receiveDeletedPacket(packet));
        // 감시 Form은 현재 타입과 가상 표를 확인해 같은 공장에 부착한다. (2026-11-18 WB04-E732)
        dispatch.observe(0x65, null); dispatch.version(0x65, 1, 0); dispatch.requireLength(0x65, 13);
        dispatch.register(0x65, (_sender, _connection, packet) => this.#receiveDependencyPacket(packet));
        // 공유 예약은 현재 Process Host에 패킷의 시각과 횟수를 그대로 전달한다. (2026-11-18 WB04-E734)
        dispatch.observe(0x7e, null); dispatch.version(0x7e, 1, 0); dispatch.requireLength(0x7e, 28);
        dispatch.register(0x7e, (_sender, _connection, packet) => this.#live().core.processes.receiveSharedRegular(packet));
        // 압축 객체는 같은 전송 캐시와 TYPE에서 풀어 공통 객체 수신기로 전달한다. (2026-11-18 WB04-E735)
        dispatch.observePacket(0x7a, (packet, sending) => observeCompressedSquid(packet, sending, (expression, file, line) => storage.assertDisplay(expression, file, line)));
        dispatch.version(0x7a, 1, 0); dispatch.requireLength(0x7a, 0xffff);
        dispatch.register(0x7a, (_sender, _connection, packet) => this.#receiveCompressedPacket(packet));
        // 기존 채집 등록의 metadata를 설정한 뒤 같은 Session의 현재 확인 상태를 사용하는 수신기로 교체한다. (2026-11-18 WB04-E736)
        registerGeyserMined(dispatch, o.geyserMined);
        // 원격 Tell의 원본 바이트는 실제 화면 소비자의 문자열 경계에서 해독한다.
        registerRemoteTellPacket(dispatch, (text) => {
            const current = this.#live();
            if (typeof current.services.factoryTell !== 'function') throw new Error('원격 Tell의 실제 현재 cf730 미연결');
            current.services.factoryTell(decodeOriginalText(Uint8Array.from(text, (letter) => letter.charCodeAt(0))));
        }, (expression, file, line) => storage.assertDisplay(expression, file, line));
        dispatch.register(0x5b, (_sender, _connection, packet) => this.#live().buildingModules.receiveGeyserMined(packet));
    }

    // Native 고정 F에서 원본 진입값에 해당하는 같은 실제 본문을 호출한다.
    receiveFixedCarrierPacket(entry, sender, packet) { return this.#receiveFixedCarrierPacket(entry, sender, packet); }

    // typed 등록도 같은 본문을 사용하되 외부 공개 함수의 교체에 영향받지 않는다.
    #receiveFixedCarrierPacket(entry, sender, packet) {
        const o = this.#live();
        switch (entry) {
        case 0x0048f7f0:
        case 0x0048f8f0:
        case 0x004900e0: {
            const hooks = this.#allianceDevices();
            if (entry === 0x0048f7f0) return o.participation.receiveAllianceRequest(packet, hooks);
            if (entry === 0x0048f8f0) return o.participation.receiveBrokenAlliance(packet, hooks);
            const aux = o.gameplayGlobals.gameAux();
            return o.participation.receiveDraw(packet, { get value() { return aux.scheduledDrawDeadline; }, set value(value) { aux.scheduledDrawDeadline = value; } }, hooks);
        }
        case 0x00428570: return o.carrierMove.receive(sender, packet);
        case 0x00426520: return o.carrierPickup.receive(sender, 0, packet);
        case 0x00444bc0: return o.receiveCarrierDrop(sender, packet);
        case 0x004267c0: return o.carrierSteal.receive(sender, 0, packet);
        case 0x0048bfe0: return o.acidZap.receive(sender, 0, packet);
        case 0x0041e860: return o.runtimeModules.receiveDevastationActivation(packet);
        case 0x00420bf0: return o.runtimeModules.receiveDevastationEffect(packet);
        case 0x0041e320: return o.receiveBombTimer(packet);
        case 0x00448e90: return receiveRitualChoice(o.core.pool, o.contentFinder, o.contained, packet, (form, flags) => o.world.destroy(form, flags));
        case 0x00493f80: return o.receivePriestPrayer(packet);
        case 0x004205f0: return o.meltdown.receiveEffect(packet);
        case 0x004207a0: return o.meltdown.receiveRequest(packet);
        default: throw new RangeError('Carrier의 알 수 없는 Native F 코드값');
        }
    }

    // Carrier 등록의 전체 typed 수신기를 원본 순서대로 등록한다. 기존 공개 이름은 호출자 호환을 위해 유지한다.
    registerCarrierCommandPrefix(dispatch) {
        const o = this.#live(); if (!o.loaded && !campaignInstallingPacketRegistrationAllowed(o, dispatch)) throw new Error('미설치 Session의 Carrier 수신 등록');
        this.registerAllianceNegotiationCommands(dispatch);
        const bindCarrier = this.#carrierPacketBinder(o, dispatch);
        // 원문처럼 Native 장기 장치가 없는 저장소의 Session에는 Native 고정 F를 대여하지 않고 typed 수신기를 등록한다. (2026-12-09 WB04-E1840)
        const nativeCarrier = o.world.storage.usesNativeTransmissionDevices?.() ?? false;
        const bindGameplay = nativeCarrier ? o.services.localLogin?.transport?.bindGameplayPacketReceiver : undefined;
        if (typeof bindGameplay === 'function') {
            bindGameplay(0x31); registerMissionSettingsPacket(dispatch, o.gameplayGlobals.gameAux().missionSettings());
            // 원래 gameplay caller 순서에서 같은 Native F만 대여한다. typed observer나 단기 closure를 덧씌우지 않는다.
            for (const type of [0x33, 0x34, 0x35, 0x30, 0x6a, 0x2c, 0x3a, 0x39, 0x86, 0x3b, 0x3c, 0x38, 0x73, 0x74, 0x53, 0x62, 0x4a, 0x4b, 0x2d, 0x2e, 0x65, 0x7e, 0x7a, 0x70, 0x5b]) bindGameplay(type);
        } else this.#registerTypedGameplayPackets(dispatch);
        if (bindCarrier) {
            // 기존 caller 순서대로 나머지 열두 고정 F만 대여하고 typed 등록을 덮지 않는다.
            for (const type of [0x40, 0x4f, 0x50, 0x60, 0x61, 0x5c, 0x5f, 0x7d, 0x6b, 0x6d, 0x75, 0x76]) bindCarrier(type);
            return;
        }
        // 운반 명령 네 종류는 현재 Session의 해당 본체와 원본 패킷 길이를 사용한다. (2026-11-18 WB04-E737)
        for (const [type, length] of [[0x40, 18], [0x4f, 9], [0x50, 9], [0x60, 10]]) {
            dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
        }
        dispatch.register(0x40, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x00428570, sender, packet));
        dispatch.register(0x4f, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x00426520, sender, packet));
        dispatch.register(0x50, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x00444bc0, sender, packet));
        dispatch.register(0x60, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x004267c0, sender, packet));
        // AcidZap과 주문 수신은 같은 Session의 현재 주문 상태와 Host를 사용한다. (2026-11-18 WB04-E738)
        for (const [type, length] of [[0x61, 11], [0x5c, 6], [0x5f, 0xffff], [0x7d, 0xffff]]) {
            dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
        }
        dispatch.register(0x61, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x0048bfe0, sender, packet));
        dispatch.register(0x5c, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x0041e860, sender, packet));
        dispatch.register(0x5f, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x00420bf0, sender, packet));
        dispatch.register(0x7d, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x0041e320, sender, packet));
        // 의식 선택·기도·Meltdown 수신은 현재 Session의 동일한 풀과 처리기를 사용한다. (2026-11-18 WB04-E739)
        for (const [type, length] of [[0x6b, 10], [0x6d, 8], [0x75, 0xffff], [0x76, 6]]) {
            dispatch.observe(type, null); dispatch.version(type, 1, 0); dispatch.requireLength(type, length);
        }
        dispatch.register(0x6b, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x00448e90, sender, packet));
        dispatch.register(0x6d, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x00493f80, sender, packet));
        dispatch.register(0x75, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x004205f0, sender, packet));
        dispatch.register(0x76, (sender, _connection, packet) => this.#receiveFixedCarrierPacket(0x004207a0, sender, packet));
    }
    // Native Session은 실제 선택된 전송의 Carrier 고정 수신기만 대여한다.
    #carrierPacketBinder(o, dispatch) {
        if (!o.world.storage.usesNativeTransmissionDevices()) return null;
        if (this.#internalLoginDispatch(o, dispatch)) return null;
        const source = o.services.localLogin?.transport ?? o.packetTransport;
        if (typeof source?.bindCarrierPacketReceiver !== 'function') throw new Error('Native Carrier의 실제 Client 기본 수신기 미설치');
        if (source.dispatch !== dispatch) throw new Error('Native Carrier의 같은 Client 전송/등록표 불일치');
        return type => source.bindCarrierPacketReceiver(type);
    }

    // 현재 방향별 동맹 DWORD를 복사하지 않고 빌린다.
    alliances() { return this.#live().alliances; }
    // 현재 Player 참여와 AI 소유자 수명을 빌린다.
    participation() { return this.#live().participation; }
    // 현재 Session의 실제 생산 판정과 Deck 소유자를 빌린다.
    production() { return this.#live().production; }
    // 현재 Player 링크를 원본 순서로 정리하며 선택된 Deck만 같은 소유자에 반납한다.
    releasePlayerLinks() { this.#live().releasePlayerLinks(); }
    // 실제 Player 링크 정리의 정상 복귀 뒤 같은 Deck 소유자의 State 증빙을 발급한다.
    clearPlayerLinksForState() {
        const o = this.#live(); if (!o.productionDeck) throw new Error('State Player 링크의 실제 Deck 모듈 누락');
        return o.productionDeck.cleanupPlayerLinksForState(() => this.#live().playerRecords.records());
    }
    // 같은 Deck이 발급한 Player 링크 정리 증빙을 한 번 소비한다.
    returnPlayerLinksForState(pass) {
        const o = this.#live(); if (!o.productionDeck) throw new Error('State Player 링크의 실제 Deck 모듈 누락');
        o.productionDeck.returnPlayerLinksForState(pass);
    }
    // State 종료가 지정한 실제 Player AI를 정리하고 해당 소유자의 정상 복귀 증빙을 발급한다.
    resetAiForState(owner) {
        const o = this.#live(); if (!o.participation) throw new Error('State resetAi의 실제 참여 모듈 누락');
        return o.participation.removeBrainForState(owner);
    }
    // 같은 참여 모듈에서 발급한 AI 정리 증빙만 한 번 소비한다.
    returnAiForState(pass) {
        const o = this.#live(); if (!o.participation) throw new Error('State AI 반납의 실제 참여 모듈 누락');
        o.participation.returnBrainForState(pass);
    }
    // 현재 Session의 사제 처리기와 같은 공유 목록을 빌린다.
    priests() { return this.#live().priests; }
    // 공통 미션 프레임이 현재 세션의 실제 승패 판정기를 호출한다.
    // 21차 캠페인은 사제가 없으므로 원래 승패 조건을 쓰지 않는다. 승패는 KeepIslandWorld 가 정한다. (2026-12-29 E3056)
    checkMissionOutcome() { const o = this.#live(); if (!o.keepIsland) o.outcome.check(); }
    // 안내 표시가 현재 Player의 사제 생존 상태를 같은 판정기에서 조회한다.
    missionPriestDead(owner) { return this.#live().outcome.priestDead(owner); }
    // 원문 00448fd0(TeamFinished)의 현재 Player·동맹·사제·서버 판정이다. LAN 희생 사망 안내의 상태 값으로 쓴다(cpppj CP1564, 2026-12-24 WB E3010).
    battleTeamFinished() { return this.#battleCompletion().teamFinished(); }
    // 같은 Session의 현재 Player·동맹·로그인·사제로 일반 전투 종료 여부만 계산한다.
    battleFinished() { return this.#battleCompletion().finished(); }
    // 두 판정이 같은 현재 전역·장치로 RawBattleCompletion을 만든다. 2026-12-24 WB E3010에서 battleFinished 본체를 나눴다.
    #battleCompletion() {
        const o = this.#live(), local = o.localStateGlobals;
        const globals = {
            players: o.players, options: o.battleOptions, alliances: o.alliances,
            get battle() { return o.core.ownerMode.battle; }, get missionPost() { return o.globals.missionPost; },
            get boss() { return o.state.assetState.readBoss(); }, get scriptBreak() { return local.scriptBreak().value; }, get loginEnd() { return local.loginEnd().value; },
        };
        const hooks = {
            currentPlayers: () => o.players,
            serverConnection: () => { if (!o.login || typeof o.login.transport.exists !== 'function') throw new Error('종료 관문의 실제 서버 연결 조회 미연결'); return o.login.transport.exists(9); },
            priestDead: (owner) => o.outcome.priestDead(owner),
        };
        return new RawBattleCompletion(globals, hooks);
    }
    // noIsland 보상(원문 0044fa00)이다. Core rank·Chat 접두와, 인수 0이면 기술 재구성·NewRank 안내·snapshot·복구 저장까지 원문 순서로 실행한다.
    // 근거: cpppj RawCampaignSession::AdvanceLocalRank(CP1564). 장치는 Fort 사제 준비(raw-campaign-session-install.js)의 기본/테마 기술 규칙과 같다. 2026-12-24 WB E3010에서 추가했다.
    advanceLocalRank(argument) {
        const o = this.#live(), c = o.core; if (!o.loaded) throw new Error('설치 전 로컬 랭크 상승');
        const sid = (value) => { if (value > 65535 || value >= c.pool.capacity) throw new RangeError('랭크 상승의 현재 기술 부모 SID 범위'); return value; };
        const role = (address) => { if (!o.tutorialTypes.has(address)) throw new RangeError('랭크 상승의 현재 TYPE 전역 미연결'); return o.tutorialTypes.get(address); };
        // 004923a0: 현재 부모를 한 번 읽고 같은 부모의 종류 WORD가 없을 때만 기존 contained 생성자를 부른다.
        const ensure = (type) => { const parent = sid(o.player.currentTechnology()), found = o.priests.carrier.findContained(parent, 4, type, 0), kind = found ? c.pool.slot(found)[18] | (c.pool.slot(found)[19] << 8) : 0; if (!kind) o.contained.create(parent, type, 0, 4, 0x10, 0); };
        advanceLocalRank(argument >>> 0, {
            core: () => o.coreDataGlobals.read(o.playerState, Number(Boolean(c.ownerMode.challenge)), { assertion: (line) => o.world.storage.assertDisplay('_myCoreData == &lastKnownCoreData', '\\Ns\\O\\Player.cpp', line) }),
            maximumRank: () => { const type = o.daisState?.noIslandType; if (!Number.isInteger(type) || type >= c.frames.length) throw new RangeError('랭크 상승 icon TYPE 물리 범위'); return (Math.imul(c.frames[type].run('B').count, c.frames[type].run('C').count) - 1) | 0; },
            refreshRank: () => { if (typeof o.services.fortTechnologyUi !== 'function') throw new Error('랭크 접두 갱신의 실제 UI 미연결'); o.services.fortTechnologyUi(); },
            // 현재 기술 객체의 내용물 중 플래그 0x14 가 있는 것을 모두 삭제한다.
            clearTechnology: () => { const finder = new RawContainedFinder(c.pool, o.contentFinder); for (let current = finder.begin(sid(o.player.currentTechnology())); current; current = finder.next()) if (c.pool.slot(current)[20] & 0x14) o.world.destroy(current, 0); },
            ensureBaseTechnology: (index) => ensure(index === 0 ? o.templeProduct : index === 1 ? o.tutorialArcherType : role(0x541258)),
            subscriber: () => o.globals.mySubscriber, ensureThemeTechnology: (theme) => ensure(role(0x541184 + theme * 4)),
            tell: (name) => { if (!o.services.priest.shield.tell) throw new Error('NewRank 안내의 실제 Tell 소비자 미연결'); o.services.priest.shield.tell(name); },
            snapshot: () => { if (c.ownerMode.battle) o.snapshotBattle(o.playerState.templateOwner); if (c.ownerMode.fort) o.snapshotFort(o.playerState.templateOwner); },
            saveReconnect: () => { if (!o.login) throw new Error('랭크 상승의 현재 Login 재접속 저장 미연결'); o.login.reconnectSaveDevices().saveReconnect(); },
        });
    }
    // 같은 현재 신전 슬롯과 프레임·위치 없는 상승 소리 장치로 레인 신전을 그린다.
    drawRainTemple(sid, frame) {
        const o = this.#live(), raw = o.core.pool.physical(sid);
        drawRainVortex(raw, o.core.frames[raw[10]], { frame, ascendSound: () => {
            const current = this.#live(), play = current.services.sound.play;
            if (typeof play !== 'function') throw new Error('레인 신전 상승음 실제 재생 미연결');
            play(current.soundNames.lookup('templeAscend.wav'), 0, 0, 0, 0, 0);
        } });
    }
    // 현재 세션의 공통 신전 가상 그림을 선택한다.
    drawTemple(sid, frame) { drawCampaignTempleFrames(this.#live(), sid, frame); }
    // 현재 다리의 추가 그림 경계와 같은 수명 숫자 표시 상태를 사용한다.
    drawBridgeAdditional(sid, x, y) { this.#live().bridgeDraw.additional(sid, x, y); }
    // 튜토리얼 1의 단계 판정을 현재 장부·Player·SP·간헐천과 같은 게이트에 연결한다.
    makeTutorialOne(gate) {
        const o = this.#live(); if (!o.loaded) throw new Error('설치 전 Early1 실제 판정 연결');
        const live = () => this.#live();
        const state = {
            get stage() { return gate.state.stage; }, get localPlayer() { return live().playerState.battleOwner; },
            get battleShown() { return live().playerState.playerKnown; }, get homeCommand() { return live().tutorialHomeCommand; },
            get reclaimCommand() { return live().tutorialReclaimCommand; },
        };
        return new RawTutorialOne(state, o.players, o.world.storage.recentGeysers, {
            builtForGenus: (genus) => live().totalMade.builtForGenus(genus), graphFor: (sid) => live().anchor.graphFor(sid),
            money: (owner) => this.sp(owner), advance: () => gate.advance(), spawnGeysers: () => this.generateLocalGeysers(),
        });
    }
    // 튜토리얼 2의 옵션·제작·생산 판정을 로그인된 같은 Session에 연결한다.
    makeTutorialTwo(gate, hooks) {
        const o = this.#live(); if (!o.loaded || !o.login?.options) throw new Error('로그인 설치 전 Early2 실제 판정 연결');
        const live = () => this.#live();
        const state = {
            battleOptions: o.battleOptions,
            get denySalvage() { return live().gameplayGlobals.denySalvage().value >>> 0; },
            set denySalvage(value) { live().gameplayGlobals.denySalvage().value = value | 0; },
            get workshopType() { return live().tutorialWorkshopType; }, get archerType() { return live().tutorialArcherType; },
            get salvageCommand() { return live().tutorialSalvageCommand; },
        };
        return new RawTutorialTwo(o.core.pool, o.core.types, o.totalMade, gate, state, {
            ...hooks, refreshEnergyRange: () => live().login.options.updateRange(),
            productionContains: (type) => live().production.contains(type),
        });
    }
    // 튜토리얼 3~6의 판정을 현재 월드·생산·Player와 공유 미션 게이트에 연결한다.
    makeTutorialLater(gate, mission, hooks) {
        const o = this.#live(); if (!o.loaded || !o.login?.options) throw new Error('로그인 설치 전 Early3~6 실제 판정 연결');
        const live = () => this.#live(), state = {
            battleOptions: o.battleOptions, get localOwner() { return live().playerState.battleOwner; },
            type: (address) => {
                const current = live();
                if (address === 0x541174) return current.tutorialArcherType;
                if (address === 0x5411ac) return current.tutorialWorkshopType;
                if (!current.tutorialTypes.has(address)) throw new RangeError('튜토리얼 현재 TYPE 주소 범위');
                return current.tutorialTypes.get(address);
            },
            get rangeCommand() { return live().state.contentLifetimeState.notice; }, get placedCommand() { return live().archerCommand; },
            get containedCommand() { return live().tutorialContainedCommand; }, get technologyCommand() { return live().tutorialTechnologyCommand; },
            get captureCommand() { return live().tutorialCaptureCommand; }, get ascendCommand() { return live().tutorialAscendCommand; },
        };
        return new RawTutorialLater(o.core.pool, o.core.types, o.players, o.totalMade, gate, mission, state, {
            ...hooks, findPriest: (owner) => { const current = live(); return new RawPriestLookup(current.core.pool, current.priestState.priests).find(owner); },
            graphFor: (sid) => live().anchor.graphFor(sid), productionContains: (type) => live().production.contains(type),
            indicateTechnology: (type) => live().production.indicateTechnology(type), regionFor: (x, y) => live().ownership.islandNumber(x, y),
            nearby: (x, y, genus) => live().damageablePost.genusAt(x, y, genus),
            priestCaptured: (sid) => {
                const current = live(), core = current.core;
                if (!Number.isInteger(sid) || sid < 0 || sid > 65535 || sid >= core.pool.capacity) throw new RangeError('Early3 현재 사제 HP 조회 SID 범위');
                const raw = core.pool.slot(sid), type = core.types[raw[10]];
                if (!type || !(type.flags2 & 0x200000)) throw new Error('원본 Priest.cpp:1939의 사제 부류 진단');
                return new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getInt32(26, true) < Math.trunc(current.hp.maxHitPoints(sid) / 2);
            },
        });
    }
    // 현재 Client가 소유한 같은 카메라 전역을 빌린다.
    cameraGlobals() { return this.#live().gameplayGlobals.camera(); }
    // 원본 497f20처럼 목표와 재구성 번호만 갱신하고 현재 화면은 적용하지 않는다.
    requestCameraCenter(x, y, width, height) {
        const o = this.#live(); o.gameplayGlobals.camera().requestCenter(x, y, width, height, o.localStateGlobals.metaRebuild());
    }
    // 원본 497960의 화면·커서 장치를 실제 호출자에게 위임한다.
    commitRequestedCamera(width, height) {
        const o = this.#live();
        if (typeof o.services.cameraCommit !== 'function') throw new Error('Session의 실제 즉시 카메라 적용 장치 미연결');
        o.services.cameraCommit({ camera: o.gameplayGlobals.camera(), worldRedraw: o.worldRedraw, width, height });
    }
    // 초기 카메라가 같은 현재 소유자·모드·로딩 깊이와 화면 장치를 사용하도록 조립한다.
    #cameraHome(state, apply) {
        const o = this.#live(), core = o.core;
        state.localPlayer = o.playerState.battleOwner; state.fort = core.ownerMode.fort;
        state.battle = core.ownerMode.battle; state.challenge = core.ownerMode.challenge; state.suppressionDepth = o.objectState.loadingDepth;
        return new CameraHome(core.pool, core.types, state, (x, y) => {
            const current = this.#live(), camera = current.gameplayGlobals.camera();
            camera.centerImmediately(x, y, state.width, state.height, current.worldRedraw, current.localStateGlobals.metaRebuild(), () => {
                if (typeof apply !== 'function') throw new Error('중심 이동의 명시497960 소비자 미연결');
                apply(camera.target().pixels[0], camera.target().pixels[1]);
            });
        }, {
            suppressionDepth: () => this.#live().objectState.loadingDepth,
            setSuppressionDepth: (depth) => this.#live().world.setLoadingDepth(depth),
            contentPreview: (parent) => {
                const current = this.#live();
                startSelectionContentPreview(current.core.pool, parent, current.objectState.loadingDepth,
                    (sid, event, payload) => this.#live().core.processes.addRegular(sid, event, payload), undefined);
            },
        });
    }
    // 현재 세션 사제와 모드를 사용해 초기 시야를 선택한다.
    resetCamera(state, apply) { this.#cameraHome(state, apply).reset(); }
    // 명시 SID의 현재 좌표와 TYPE 발자국으로 카메라를 즉시 이동한다.
    centerCameraOn(sid, state, apply) {
        const o = this.#live(); if (!sid) return;
        if (!Number.isInteger(sid) || sid < 0 || sid > 65535 || sid >= o.core.pool.capacity) throw new RangeError('카메라 중심 이동의 현재 SID 범위');
        this.#cameraHome(state, apply).centerOn(sid);
    }
    // 현재 Player의 첫 Home SID를 우선하며 0일 때만 두 번째 SID를 사용한다.
    viewHome(state, apply) {
        const o = this.#live(), owner = o.playerState.battleOwner;
        if (owner >= 9) throw new RangeError('ViewHome의 현재 로컬 Player 범위');
        const players = o.players, data = new DataView(players.buffer, players.byteOffset, players.byteLength);
        const first = data.getUint32(owner * 180 + 0x7c, true), sid = first || data.getUint32(owner * 180 + 0x84, true);
        if (sid) this.centerCameraOn(sid, state, apply);
    }
    // 현재 Player의 실제 사제 또는 대체 참여 대상 SID를 조회한다.
    findPriestParticipation(owner) { return this.#live().priestParticipation.find(owner); }
    // 게임 메뉴 Players 가 각 Player 행을 만들기 전에 사제 참여 기록을 갱신한다(원본 `priestParticipation->Refresh`). (2026-11-20 WB04-E1084)
    refreshPriestParticipation(owner) { return this.#live().priestParticipation.refresh(owner); }
    // 현재 참여 조회가 고른 사제 또는 대체 대상의 위치로 이동한다.
    viewYourPriest(owner, state, apply) {
        const sid = this.#live().priestParticipation.find(owner);
        if (sid) this.centerCameraOn(sid, state, apply);
    }
    // 현재 화면 영역과 dirty 장치를 입자·커서에 전달하고 요청된 경우 같은 카메라 픽셀을 적용한다.
    setParticleView(view, display, updateCamera = true) {
        const o = this.#live();
        if (updateCamera) {
            const camera = o.gameplayGlobals.camera(); camera.requestPixels(view.cameraX, view.cameraY);
            camera.applyPixelsToRendererAndSnapshot(view.cameraX, view.cameraY);
        }
        o.cursorViewport = { cameraX: 0, cameraY: 0, left: view.left, top: view.top, right: view.right, bottom: view.bottom };
        if (o.cursor) o.cursor.setView(view);
        o.particles.setView(view, display);
    }
    // 같은 입자 표시 목록에서 지정 영역의 정렬 항목을 수집한다.
    particleSprites(clip) { return this.#live().particles.sprites(clip); }
    // 별도 모형을 만들지 않고 실제 입자 소유자를 빌린다.
    particles() { return this.#live().particles; }
    // 미션 시작이 현재 로컬 Player와 알려진 상태를 매번 읽는다.
    localOwner() { return this.#live().playerState.battleOwner; }
    // 로컬 Player의 확정 여부를 같은 현재 저장소에서 읽는다.
    playerKnown() { return this.#live().playerState.playerKnown; }
    // 현재 편집 모드를 같은 전역에서 읽는다.
    editor() { return this.#live().globals.editor; }
    // 미션 시작과 AI 설정이 쓰는 같은 장기 상태를 각각 빌린다.
    missionStartSettings() { return this.#live().state.missionStart; }
    // 미션 AI 생성이 쓰는 현재 설정 전역을 빌린다.
    missionAiSettings() { return this.#live().state.missionAiSettings; }
    // 같은 Player 기술 부모의 내용물을 원본 삭제 경로로 비운다.
    clearTechnology(owner) { this.#live().technology.clear(owner); }
    // 원본 이름 목록을 해석해 같은 Player 기술 부모에 추가한다.
    addTechnology(owner, list) { this.#live().technology.addList(owner, list); }
    // 현재 Player의 기술 내용을 같은 실제 부모에서 찾는다.
    findTechnology(owner, type) { return this.#live().technology.find(owner, type); }
    // 전체 설치 성공과 구분하여 같은 실제 커서 몸체 존재만 확인한다.
    hasCursorRuntimeForState() { return Boolean(this.#live().cursor); }
    // 설치 중인 실제 커서도 같은 State 전용 취소를 사용하며 Prepare를 추가하지 않는다.
    cancelCursorForState() { const cursor = this.#live().cursor; if (!cursor) throw new Error('State 취소의 실제 커서 실행기 미설치'); cursor.cancelForState(); }
    // cursor()가 예외 없이 커서를 돌려줄 수 있는지(커서 몸체가 있고 설치 완료 또는 설치 중) 읽기만 한다.
    // 사용: 입력이 게임 커서를 쓰기 전에 확인한다. (2026-12-23 E2968: 로그인 중 메타 World에 남은 누름 사건이 cursor() 예외를 내던 경우를 가르기 위해 추가)
    cursorReady() { const o = this.#live(); return Boolean(o.cursor) && (o.loaded || campaignUiInstallationAllowed(o)); }
    // 설치된 Session의 실제 커서와 현재 배치 상태를 빌린다.
    cursor() { const o = this.#live(); if ((!o.loaded && !campaignUiInstallationAllowed(o)) || !o.cursor) throw new Error('설치 전 실제 커서 요청'); return o.cursor; }
    // 커서 수명과 배치 명령이 함께 쓰는 현재 저장소다.
    cursorDropSettings() { return this.#live().cursorDrop; }
    // 커서에 집은 다리·유닛이 있고 회전으로 모양이 바뀌는 타입인지 알려 준다. 터치용 회전 버튼이 매 프레임 읽는다. (2026-12-22 E2933)
    heldPieceRotates() {
        const o = this.#live(), drop = o.cursorDrop;
        if (!drop || drop.lockDepth !== 0 || !drop.preview) return false;
        const confirm = o.state.constructionState.confirm;
        return canonTypeRotates(drop.type >>> 0, confirm.patternTypesRead ? confirm.patternTypesRead() : confirm.patternTypes);
    }
    // 같은 Session의 현재 에너지 공급 판정을 빌린다.
    energySupply() { return this.#live().energySupply; }
    // 현재 건설 설정을 준비한 뒤 실제 전체 게임 배치 판정을 실행한다.
    mayPlaceConstruction(query) { const o = this.#live(); o.assetModules.prepareConstruction(); return o.constructionModules.mayPlace(query); }
    // 설치된 실제 Session의 현재 noIsland TYPE으로 Player0 받침을 확정한다. 원문 ConfirmSupport와 같은 요청이며 자동 생성은 하지 않는다.
    confirmSupport(x, y) {
        const o = this.#live(); if (!o.loaded) throw new Error('실제 Session 설치 전 받침 확정 요청');
        o.assetModules.prepareConstruction();
        return o.construction.confirmSupport({ type: o.core.bridgeState.noIslandType, x: Math.fround(x), y: Math.fround(y), player: 0, argument: 0, direction: 0, flags: 0, timeLow: 0, timeHigh: 0, quality: 0 });
    }
    // 같은 Session 건설 처리기의 확정 패킷과 배치 상태를 빌린다. 사용자는 Session보다 오래 보관하지 않는다.
    construction() { return this.#live().construction; }
    // GUI 효과는 호출자에게 남기고 사제 메뉴의 월드·기술·자금·커서를 같은 Session에 연결한다.
    makePriestMenu(input = {}) {
        const o = this.#live(); if (!o.loaded) throw new Error('설치 전 실제 Session 사제 메뉴 요청');
        const state = this.#priestMenuState, hooks = { ...input }, c = o.core;
        state.localOwnerRead = () => this.#live().playerState.battleOwner;
        state.workshopModeRead = () => this.#live().core.ownerMode.battle;
        state.editorRead = () => this.#live().globals.editor !== 0;
        state.chargeBlockedRead = () => this.#live().globals.missionPost;
        bindPriestMenuWorld(hooks, c.pool, o.priests.priestState, c.processes, o.player, o.priests.carrier, o.hp, o.contained);
        if (!hooks.takePreview) this.cursor().bind(hooks);
        hooks.allowed = (type) => this.#live().totalMade.allowed(type);
        hooks.money = (owner) => this.sp(owner);
        return new RawPriestMenu(c.pool, c.types, c.frames, o.players, o.constructionExcludedTypes, o.contentFinder, state, hooks);
    }
    // 같은 실제 Player·동맹·사제 상태와 미션·SP를 빌리며 지정된 장기 메뉴 상태도 허용한다.
    makePlayerMenu(identity, input = {}, state = this.#playerMenuState) {
        const o = this.#live(); if (!o.loaded || identity?.playerRecords !== o.players) throw new Error('실제 Session Player 메뉴의 기록 수명 불일치');
        if (!state || typeof state !== 'object') throw new TypeError('Player 메뉴의 실제 상태 필요');
        const hooks = { ...input, mission: () => this.#live().globals.missionPost,
            fort: () => this.#live().core.bridgeState.mission, money: (owner) => this.sp(owner) };
        return new RawPlayerMenu(identity, o.alliances, o.hiddenPlayers, o.priestState.priests.currentOwnerState(), state, hooks);
    }
    // 공통 객체 메뉴가 실제 현재 SID·체력·가상 개수·동일 Player 메뉴를 조회한다.
    makeObjectMenu(identity, players, input = {}) {
        const o = this.#live(); if (!o.loaded || identity?.playerRecords !== o.players || typeof players?.open !== 'function') throw new Error('실제 Session 객체 메뉴의 Player 수명 불일치');
        const state = createObjectMenuState({ localOwnerRead: () => this.#live().playerState.battleOwner, editorRead: () => this.#live().globals.editor !== 0,
            specialRead: () => Boolean(this.#live().globals.editor && this.#live().playerState.special), chargeBlockedRead: () => this.#live().globals.missionPost,
            denySalvageRead: () => this.#live().gameplayGlobals.denySalvage().value, helpWordRead: input.helpWord });
        const hooks = { ...input, hasHitPoints: (sid) => this.#live().hp.hasHitPoints(sid), count: (sid) => this.#live().assetModules.virtualCount(sid),
            salvageRefund: (sid, type, count) => this.#live().hp.salvageRefund(sid, type, count | 0),
            ownerSubscriber: (owner) => identity.subscriberForOwner(owner), playerMenu: (subscriber) => players.open(subscriber) };
        return new RawObjectMenu(o.core.pool, o.core.types, state, hooks);
    }
    // 신전(AI 메뉴 4dcca0)·배터리(Meltdown 41c210)·발전기(Storm Power 485600)·상태 변경(422000)·도움말(462550)·회수 개수(48eca0) 같은 파생 객체 메뉴 본체를 만든다(원본 `RawObjectMenuVariants`).
    // 이 연결이 없으면 해당 객체를 우클릭해도 메뉴가 열리지 않았다. 게임 값은 현재 Session 에서 읽고, 항목·머리말·공통 메뉴 작성(object/damageable/salvage)은 호출자의 UI 가 공급한다. (2026-11-20 WB04-E1127)
    makeObjectMenuVariants(input = {}) {
        const o = this.#live(); if (!o.loaded) throw new Error('실제 Session 파생 객체 메뉴의 설치 수명 누락');
        const live = () => this.#live(), item = input.item;
        const hooks = { ...input,
            // CHEAT Dig Up 은 편집 밖에서 숨기고 편집 안의 원문 조건은 그대로 전달한다.
            item: (label, command, parameter, include, enabled) => {
                if (typeof item !== 'function') throw new Error('파생 객체 메뉴의 실제 항목 작성기 없음');
                item(label, command, parameter, !live().globals.editor && command === objectMenuVariantCommandValue(0x5427ac) ? 0 : include, enabled);
            },
            global: (address) => {
                const code = objectMenuVariantCommandValue(address); if (code !== null) return code;
                const state = live();
                switch (address) { case 0x594fa4: return state.globals.missionPost ? 1 : 0; case 0x5c85a4: return state.globals.editor ? 1 : 0; case 0x55a480: return state.playerState.special ? 1 : 0; case 0x540c70: return state.playerState.battleOwner; default: throw new Error('파생 객체 메뉴 현재 전역 미연결'); }
            },
            localOwner: () => live().playerState.battleOwner, maximumHp: (sid) => live().hp.maxHitPoints(sid),
            eventZero: (sid) => live().core.processes.findEvent(sid, 0) !== null,
            hasBrain: (sid) => { const state = live(), owner = state.core.pool.slot(sid)[34]; if (owner >= 9) throw new RangeError('신전 메뉴 Player 범위'); const at = owner * 180 + 0xb0; return owner !== 0 && (state.players[at] | state.players[at + 1] | state.players[at + 2] | state.players[at + 3]) !== 0; },
            // AI 디버그 메뉴는 checking 진단이 켜진 때만 열리는 개발자 기능이다. 꺼져 있으면 효과 없이 돌아가고 켜져 있으면 미연결을 알린다.
            aiMenu: () => { if (live().gameplayGlobals.aiDebug().checking().value !== 0) throw new Error('AI 디버그 객체 메뉴 미연결'); },
            count: (sid) => live().assetModules.virtualCount(sid) };
        return new RawObjectMenuVariants(o.core.pool, hooks);
    }
    // 실제 운반물 내용·프로세스·위치·자금과 기본 객체 메뉴를 같은 Session에서 조회한다.
    makeCarrierMenu(input = {}) {
        const o = this.#live(); if (!o.loaded || !o.carrierDropPoint) throw new Error('실제 Session 운반 메뉴의 설치 수명 누락');
        const live = () => this.#live();
        const state = { localOwnerRead: () => live().playerState.battleOwner, editorRead: () => live().globals.editor !== 0,
            get mapSize() { return live().cursorManaGlobals.mapLimit | 0; }, helpCommand: 0x02000017 };
        const hooks = { ...input, groundImmobile: (sid) => live().priests.priestState.groundImmobile(sid),
            movementType: (type) => live().priests.movementProcessType(type), findPath: (sid, type) => findAttachedProcess(live().core.pool, sid, type),
            pathActive: (sid) => Boolean(live().core.processes.fromForm(sid)), dropPoint: (sid, type) => { const current = live(); current.prepareCarrierDrop(); return current.carrierDropPoint.find(sid, type); },
            patchCost: (type) => live().hp.typeCostUnits(type), money: (owner) => this.sp(owner), hasEvent: (sid, event) => live().core.processes.findEvent(sid, event) !== null };
        return new RawCarrierMenu(o.core.pool, o.core.types, o.contentFinder, state, hooks);
    }
    // 현재 TYPE 정의·Player·동맹·체력 상태로 객체 메뉴의 실제 제목과 정보를 만든다.
    makeObjectMenuInfo(game, identity, input = {}) {
        const o = this.#live(); if (!o.loaded || !game || identity?.playerRecords !== o.players) throw new Error('실제 Session 객체 정보의 자산·Player 수명 불일치');
        const live = () => this.#live(), classes = new Array(o.core.types.length).fill('');
        // 원본 TYPE 정의에서 분류를 한 번 읽되 각 게임 필드는 현재 Session에서 재조회한다.
        for (const asset of game.types()) { const value = typeString(asset.definition, 'class'); if (value !== null) { const name = value.split('\0', 1)[0]; if (name.length > 23) throw new RangeError('객체 정보 TYPE class 길이 초과'); classes[asset.block + 70] = name; } }
        const state = createObjectMenuInfoState({ localOwner: () => live().playerState.battleOwner, editor: () => live().globals.editor, missionPost: () => live().globals.missionPost });
        // 제단과 크리스탈 종류는 다른 시스템과 같은 현재 공유 전역이다.
        Object.defineProperties(state, { altar: { get: () => live().world.storage.gameAux.altarType }, nugget: { get: () => live().world.storage.gameAux.nuggetType } });
        const hooks = { ...input, // 21차 캠페인에서 업그레이드할 수 있는 유닛은 제목에 그 레벨을 적는다. 제목의 번호는 0 이 I 이다. (2026-12-29 E3067)
            count: (sid) => { const upgrade = live().keepIsland?.upgrades?.state(sid); return upgrade ? upgrade.level - 1 : live().assetModules.virtualCount(sid); }, upgrading: (sid) => live().keepIsland?.upgrades?.busy(sid) === true,
            alliance: (owner, local) => { if (owner >= 9 || local >= 9) throw new RangeError('객체 정보 동맹 범위 오류'); return live().alliances[owner * 9 + local]; },
            groundImmobile: (sid) => live().priests.priestState.groundImmobile(sid), ownerStatus: (owner) => { if (owner >= 9) throw new RangeError('객체 정보 Player 범위 오류'); return live().players[owner * 180 + 0x50]; } };
        return new RawObjectMenuInfo(o.core.pool, o.core.types, classes, state, hooks);
    }
    // 현재 생산 Deck·기술·비용과 TYPE 에너지를 실제 Factory 메뉴에 결합한다.
    makeFactoryMenu(input = {}) {
        const o = this.#live(); if (!o.loaded || !o.production) throw new Error('실제 Session Factory 메뉴의 설치 수명 누락');
        const live = () => this.#live(), mana = bindAiTypeRequiredEnergy(o.assets.game.typeTable.definitions, o.core.types);
        const hooks = { ...input, localOwner: () => live().playerState.battleOwner, editor: () => live().globals.editor !== 0,
            capacity: (sid) => live().production.factoryCapacity(sid), level: (sid) => live().assetModules.virtualCount(sid),
            currentTechnology: () => live().player.currentTechnology(), technologyType: (parent, index) => {
                const current = live(), sid = current.priests.carrier.findContained(parent, 4, 0, index); if (!sid) return 0;
                const raw = current.core.pool.slot(sid); return raw[18] | (raw[19] << 8);
            }, allowed: (type) => live().production.allowed(type), inProduction: (type) => live().production.contains(type),
            cost: (type) => live().hp.typeCostUnits(type), money: (owner) => this.sp(owner), mana: (type) => { live(); return mana(type); } };
        return new RawFactoryMenu(o.core.pool, o.core.types, o.contentFinder, o.constructionExcludedTypes, this.#factoryMenuState, hooks);
    }
    // 현재 Player가 알려져 있고 메타맵이 아닐 때만 지식 창(F6 View Netstorm Knowledge)을 열 수 있는지 알려 준다. 원본 `UserInput` 의 PlayerKnown·challenge 관문이다. (2026-11-20 WB04-E1088)
    knowledgeAvailable() { const o = this.#live(); return Boolean(o.loaded && o.playerState.playerKnown && !o.core.ownerMode.challenge); }
    // 원본 ShowTechnology(Storm 카드)·World 카드·선택 메뉴를 현재 Session의 기술·마나·생산·제외 목록에 결합해 연다(cpppj `RawCampaignSession::ShowKnowledge`). hooks 에는 실제 UI 작성 장치(translate·begin·node·title·separator·item·attach·push·pop·width·height·position·mark)를 담고, 게임 조회(blocked·cancel·currentTechnology·owns·mana·inProduction·excluded)는 여기서 채운다. 만든 메뉴 토큰 배열을 돌려준다. (2026-11-20 WB04-E1088)
    showKnowledge(state, input = {}, kind = KnowledgeMenuKind.Storm) {
        const o = this.#live(); if (!o.loaded) throw new Error('설치 전 실제 지식 창 요청');
        const live = () => this.#live(), mana = bindAiTypeRequiredEnergy(o.assets.game.typeTable.definitions, o.core.types);
        state.templeProduct = o.templeProduct;
        const hooks = { ...input, blocked: () => Boolean(live().core.ownerMode.challenge), cancel: () => this.cursor().cancel(),
            currentTechnology: () => live().player.currentTechnology(),
            owns: (parent, type) => { if (parent > 65535) throw new RangeError('지식 창 기술 부모 SID 범위'); return Boolean(live().priests.carrier.findContained(parent, 4, type, 0)); },
            mana: (type) => { live(); return mana(type); }, inProduction: (type) => live().production.contains(type),
            excluded: (type) => live().constructionExcludedTypes.items().includes(type) };
        if (kind === KnowledgeMenuKind.Side) return showKnowledgeSideMenu(state, hooks);
        if (kind === KnowledgeMenuKind.World) return showWorldKnowledgeMenu(o.core.types, state, hooks);
        return showKnowledgeMenu(o.core.types, state, hooks);
    }
    // 같은 옵션 저장소의 숨김 Player 바이트를 빌린다.
    hiddenPlayers() { return this.#live().hiddenPlayers; }
    // 현재 87바이트 옵션의 유효한 위치를 조회한다.
    battleOption(offset) { const options = this.#live().battleOptions; if (!Number.isInteger(offset) || offset < 0 || offset >= options.length) throw new RangeError('Session 전투 옵션 범위'); return options[offset]; }
    // 설치된 미션의 Player에 실제 AI를 생성한다.
    createAi(owner, settings) { return createCampaignAi(this.#live(), owner, settings); }
    // 20차 개선 AI: owner AI의 전략 판본·결론·거점·횟수를 탭으로 구분한 한 줄로 돌려준다(describeAiImprovedPlan 형식). 계획이 없으면 빈 문자열이다.
    // 사용: 상태 덤프의 `aiplan` 행과 시험이 쓴다. 읽기 전용이며 AI를 실행하지 않는다. (2026-12-24 E3011)
    aiImprovedObservation(owner) { return aiImprovedObservation(this.#live(), owner); }
    // owner AI의 사제 안전 횟수 한 줄이다. 기존 전략이거나 없으면 빈 문자열이다. (2026-12-29 E3064)
    aiPriestObservation(owner) { return aiPriestObservation(this.#live(), owner); }
    // 평가 주기를 기다리지 않고 사제가 피할 시설을 다시 읽는다(시험용, cpppj RefreshAiSafety). AI가 없거나 기존 전략이면 거짓이다. (2026-12-29 E3064)
    refreshAiSafety(owner) { return refreshAiPriestSafety(this.#live(), owner); }
    // 사제가 지금 가고 있는 곳 `{ x, y }`다. 멈춰 있으면 null이다(시험용, cpppj AiPriestDestination). (2026-12-29 E3064)
    aiPriestDestination(sid) { const route = aiPriestRoute(this.#live(), sid); return route.length === 0 ? null : { x: route.at(-1).x, y: route.at(-1).y }; }
    // 미션 시작의 자원 가산용 적 판정이다. 동맹·데모·편집·알 수 없는 로컬 소유자는 제외한다.
    enemyMissionAiDifficulty(owner, settings) {
        const o = this.#live(), local = o.playerState.battleOwner; // 같은 현재 Player와 생성 전 동맹 설정을 사용한다.
        if (!o.loaded || !o.services.ai.difficulty || o.services.missionOutcome.demo() !== 0 || o.globals.editor || owner < 1 || owner >= 9 || local < 1 || local >= 9) return 0;
        const mask = new DataView(o.players.buffer, o.players.byteOffset, o.players.byteLength).getUint32(local * 180 + 0x54, true); // 현재 로컬 동맹 마스크다.
        return isAiEnemyOfLocal(owner, local, mask, settings) ? o.services.ai.difficulty(owner, true) : 0;
    }
    // 로컬 플레이어나 동맹 AI에 적용할 난이도 저장값이다. settings 는 생성 직전의 동맹 AI 설정이며 로컬 자신이면 주지 않는다.
    // 데모·편집·LAN/메타·Test Battle·적이면 0(보통)이다. (2026-12-27 E3038: AGENTS.md 11차의 플레이어·동맹 시작 자금)
    friendlyMissionDifficulty(owner, settings = null) {
        const o = this.#live(), local = o.playerState.battleOwner; // 같은 현재 Player와 생성 전 동맹 설정을 사용한다.
        if (!o.loaded || typeof o.services.ai.friendlyDifficulty !== 'function' || (o.services.installMode !== undefined && o.services.installMode !== 'campaign') || !o.globals.missionPost
            || o.globals.editor || o.services.missionOutcome.demo() !== 0 || owner < 1 || owner >= 9 || local < 1 || local >= 9) return 0;
        if (owner !== local) {
            const mask = new DataView(o.players.buffer, o.players.byteOffset, o.players.byteLength).getUint32(local * 180 + 0x54, true); // 현재 로컬 동맹 마스크다.
            if (!settings || isAiEnemyOfLocal(owner, local, mask, settings)) return 0;
        }
        return o.services.ai.friendlyDifficulty();
    }
    // 일반 AI 설정과 객체 이전을 현재 Session에서 실행한다.
    makeAi(owner) { makeCampaignAi(this.#live(), owner); }
    // 현재 생존 AI 지갑에 원본 직접 명령을 실행한다.
    crankAiMoney() { crankCampaignAiMoney(this.#live()); }
    // packed 입력의 선택된 AI 필드에 원본 직접 명령을 실행한다.
    setAiParameter(packed) { setCampaignAiParameter(this.#live(), packed); }
    // 현재 Player의 AI 준비 행동을 한 번 진행한다.
    prepareAi(owner) { return prepareCampaignAi(this.#live(), owner); }
    // 현재 Player의 초기 전략이 준비되었는지 확인한다.
    initializeAi(owner) { return initializeCampaignAi(this.#live(), owner); }
    // 현재 기술 부모의 AI 다리 재고를 보충한다.
    refreshAiBridges(owner) { return this.#aiActions().refreshBridges(owner); }
    // 호출자 scratch로 AI 다리 경로를 한 번 진행한다.
    advanceAiBridge(owner, target, scratch) { return this.#aiActions().advanceBridge(owner, target, scratch); }
    // 같은 본체의 AI 경제 정리를 진행한다.
    reconcileAiEconomy(owner) { return this.#aiActions().reconcileEconomy(owner); }
    // 선택된 생산물을 현재 월드에 배치한다.
    deployAi(owner, type, x, y, argument, direction) { return this.#aiActions().deploy(owner, type, x, y, argument, direction); }
    // 같은 본체의 수집자 확보 행동을 진행한다.
    ensureAiCollectors(owner) { return this.#aiActions().ensureCollectors(owner); }
    // 같은 본체의 시설 생산 행동을 진행한다.
    manageAiFactories(owner) { return this.#aiActions().manageFactories(owner); }
    // 현재 부족 좌표 목록에 배치 후보를 기록한다.
    recordAiDrySpot(owner, x, y, type) { return this.#aiActions().recordDrySpot(owner, x, y, type); }
    // 부족 좌표 목록 한 항목을 재검사한다.
    recheckAiDrySpots(owner) { return this.#aiActions().recheckDrySpots(owner); }
    // 같은 난수로 부족 좌표 후보를 선택한다.
    seedAiDrySpot(owner) { return this.#aiActions().seedDrySpot(owner); }
    // 실제 표면과 경계에서 가짜 부족 좌표를 계산한다.
    computeAiDryCandidate(source, target) { return this.#aiActions().computeDryCandidate(source, target); }
    // 같은 AI 본체의 가짜 부족 좌표를 갱신한다.
    extendAiFakeDrySpots(owner) { return this.#aiActions().extendFakeDrySpots(owner); }
    // 현재 이동체의 실제 경로 Form을 조회한다.
    aiMovementForm(actor) { return this.#aiActions().movementForm(actor); }
    // 현재 이동체의 실제 경로를 중단한다.
    stopAiMovement(actor) { this.#aiActions().stopMovement(actor); }
    // 현재 AI의 대상 이동 명령을 실행한다.
    moveAiToObject(owner, actor, target, sacrifice) { return this.#aiActions().moveToObject(owner, actor, target, sacrifice); }
    // 현재 AI의 좌표 이동 명령을 실행한다.
    moveAiToPoint(owner, actor, point, sacrifice) { return this.#aiActions().moveToPoint(owner, actor, point, sacrifice); }
    // 현재 AI 이동체의 신전 복귀를 실행한다.
    returnAiHome(owner, actor) { return this.#aiActions().returnHome(owner, actor); }
    // 현재 운반자의 수집 또는 귀환을 판단한다.
    collectAiOrReturnHome(owner, actor) { return this.#aiActions().collectOrHome(owner, actor); }
    // 끊어진 AI 간헐천 목록을 재분류한다.
    recheckAiGeysers(owner) { return this.#aiActions().recheckGeysers(owner); }
    // 현재 AI의 전체 운반 행동을 실행한다.
    manageAiCarriers(owner) { return this.#aiActions().manageCarriers(owner); }
    // 현재 AI 본체의 경계와 회피 좌표로 건설 탐색을 시작한다.
    startAiBuildSearch(owner, type) { return this.#aiActions().startBuildSearch(owner, type); }
    // 현재 AI 건설 탐색을 진행한다.
    advanceAiBuildSearch(owner, budgeted) { return this.#aiActions().advanceBuildSearch(owner, budgeted); }
    // 현재 AI의 다음 건설 TYPE을 조회한다.
    selectAiBuildType(owner) { return this.#aiActions().selectBuildType(owner); }
    // 현재 AI 적의 자금 부족 조건을 조회한다.
    aiEnemyLowFunds(owner) { return this.#aiActions().enemyLowFunds(owner); }
    // 현재 AI 사제의 전체 행동을 실행한다.
    manageAiPriest(owner, priest) { return this.#aiActions().managePriest(owner, priest); }
    // 현재 AI 표적 점수를 조회한다.
    scoreAiTarget(owner, target) { return this.#aiActions().scoreTarget(owner, target); }
    // 실제 총기 표적 점수와 대상 출력을 조회한다.
    scoreAiGun(owner, type, x, y, direction, result) { return this.#aiActions().scoreGun(owner, type, x, y, direction, result); }
    // 실제 장애물 점수와 대상 출력을 조회한다.
    scoreAiBlockers(owner, type, x, y, direction, result) { return this.#aiActions().scoreBlockers(owner, type, x, y, direction, result); }
    // 현재 배치 점수와 대상 출력을 조회한다.
    scoreAiDrop(owner, type, x, y, direction, target) { return this.#aiActions().scoreDrop(owner, type, x, y, direction, target); }
    // 최고 배치 후보를 호출자의 상자에 반영한다.
    considerAiDrop(owner, type, x, y, direction, bestPoint, bestScore, target) { return this.#aiActions().considerDrop(owner, type, x, y, direction, bestPoint, bestScore, target); }
    // 현재 배치 후보 스캔을 진행한다.
    advanceAiDropScan(owner, type, direction) { return this.#aiActions().advanceDropScan(owner, type, direction); }
    // 선택한 AI 배치 후보를 제거한다.
    removeAiDropChoice(owner, index) { return this.#aiActions().removeDropChoice(owner, index); }
    // 현재 AI 배치 TYPE을 선택한다.
    selectAiDropType(owner) { return this.#aiActions().selectDropType(owner); }
    // 현재 AI 배치 행동을 실행한다.
    manageAiDrops(owner) { return this.#aiActions().manageDrops(owner); }
    // 현재 실제 객체 이름을 조회한다.
    objectName(parent) { return this.#aiActions().objectName(parent); }
    // 설치된 이름 장치에서 기본 이름을 조회한다.
    objectBaseName(parent) { return this.#aiActions().objectBaseName(parent); }
    // 현재 Player의 AI 본체를 명시 해제한다.
    removeAi(owner) { this.#aiActions().remove(owner); }
    // 현재 Session의 AI 메모리 소유자를 빌린다.
    aiMemory() { return this.#aiActions().memory(); }
    // 실제 AI 객체 생성/삭제 통지를 같은 장기 AI 본체에 전달한다(원문 NotifyAiObject, 004166e0 선택). AI 미설치 Session에서는 거부한다. (2026-12-09 WB04-E1843)
    notifyAiObject(owner, sid, added) { return this.#aiActions().notifyAiObject(owner, sid, added); }
    // 같은 현재 UI 선택의 원문 재확인(da650)이다. 선택된 살아있는 몸체가 없으면 명시 실패한다. (2026-12-09 WB04-E1843)
    recheckCurrentSelection() { return this.#aiActions().recheckSelection(); }
    // 외곽 callback이 같은 현재 기술 부모/안내 본문을 선택한다.
    learnNewTechnology(type) { learnCampaignNewTechnology(this.#live(), type); }
    // 설치된 Session의 실제 owner로 대본 명령 몸체 하나를 실행한다(사용자 제작 미션의 AddRandom·DestroyAt·DigUp 등). 몸체는 호스트가 준다. 사용: session.runScriptBody((owner) => owner.gemReward.reveal(sid)). (2026-12-25 E3020)
    runScriptBody(body) { const o = this.#live(); if (!o.loaded) throw new Error('설치 전 대본 명령'); return body(o); }
    // 프레임 끝 Player 결과 알림(원문 NotifyPlayerResults, 00490da0)이다: 알림 본체가 known·battle 관문을 다시 확인한다. (2026-11-22 WB04-E1233)
    notifyPlayerResults() { notifyCampaignPlayerResults(this.#live()); }
    // 전투 자원 프레임(원문 RunBattleResources, 00486bc0)이다: 간헐천 보충·스펠 소비·SP 주기 지급을 현재 전역과 실제 장치로 실행한다. Client 프레임이 Kernel 뒤에서 부른다. (2026-11-22 WB04-E1232)
    runBattleResources() { const o = this.#live(); runCampaignBattleResources(o, (packet) => this.sendLocalPacket(9, packet)); }
    // 전체 저장의 설치 관문도 기존 실제 owner가 유지한다.
    snapshotFort(slot) { this.#live().snapshotFort(slot); }
    // Battle은 Fort 전용 자식을 덧붙이지 않는 기존 본문에 연결한다.
    snapshotBattle(slot) { this.#live().snapshotBattle(slot); }
    // 현재 이름 변경이 선택한 저장·통지·State를 같은 Session 수명에 연결한다.
    bindFortCurrentName(hooks = {}) {
        return { ...hooks,
            // 설치 전에는 모드가 모두 꺼져 있어도 이름 변경의 저장 요청을 거부한다.
            snapshot: () => { const owner = this.#live(); if (!owner.loaded) throw new Error('현재 이름 snapshot의 실제 설치 외곽 수명 위반'); this.#snapshotCurrent(); },
            // 통지는 현재 선택 슬롯의 같은 Player Template 수명에 전달한다.
            notify: (slot) => { const owner = this.#live(); if (!owner.loaded) throw new Error('현재 이름 Notify의 실제 설치 외곽 수명 위반'); owner.templateState.changed(slot); },
            // State는 동기 호출 중 현재 저장소의 실제 바이트를 빌린다.
            state: (slot) => this.#live().templateState.get(slot),
        };
    }
    // 현재 요청 상태를 먼저 준비하는 실제 로컬 간헐천이다.
    generateLocalGeysers() { this.#live().generateLocalGeysers(); }
    // 현재 장기 옵션/공간을 빌리는 실제 세계 간헐천이다.
    generateWorldGeysers() { this.#live().generateWorldGeysers(); }
    // 12차 스커미시: 미션 Start 직전에 MP 시작 규칙으로 월드(중앙섬·참가자별 시작 섬)를 만든다. 계획(services.ai.skirmishWorld)이 없는 일반 미션은 아무 일도 하지 않는다. (2026-11-20 WB04-E1105)
    buildSkirmishWorld() { new RawCampaignSessionSkirmish(this.#live()).buildSkirmishWorld(); }
    // 21차 캠페인: 미션 Start 직전에 스테이지 배치를 놓는다. 계획(services.ai.keepIsland)이 없는 다른 미션은 아무 일도 하지 않는다. (2026-12-29 E3056)
    buildKeepIslandWorld() {
        const o = this.#live(), plan = o.services.ai.keepIsland?.() ?? null; if (!plan) return;
        if (!o.loaded || o.keepIsland) throw new Error('실제 Session 설치 전 또는 중복 Twisted Tide 배치');
        o.assetModules.prepareConstruction(); o.keepIsland = new KeepIslandWorld(o, plan); o.keepIsland.build(); o.gameplayGlobals.camera().setHiddenRows(plan.stage.hiddenRows);
    }
    // 현재 스테이지 처리이다. 21차 캠페인이 아니면 null 이다. (2026-12-29 E3056)
    keepIsland() { return this.#live().keepIsland; }
    // Impl callback 슬롯과 실제 typed 배치 본문을 구별한다.
    placeBattleNuggets(rectangle, quantity) { this.#live().placeBattleNuggetsBody(rectangle, quantity); }

    // 실제 Session의 건설 효과를 같은 장기 Client owner에 명시적으로 대여한다. 제품 기본 결선은 별도 단계다.
    bindNativeConstructionRuntime(owner) { this.#live().constructionModules.bindNativeRuntime(owner); }

    // 4822: 같은 World/건설 장치의 외곽 pin을 먼저 연결하고 장기 칸에도 보관한다.
    bindRuntimePin(pin = null) {
        const o = this.#live(); o.world.bindRuntimePin(pin); o.constructionRuntimePin = pin;
        if (o.constructionRuntime) o.constructionRuntime.pin = o.constructionRuntimePin;
    }
    // 현재 Native 저장 lease의 게시 권한을 닫는다. 반복 호출은 같은 lease에서 무해하며 파일은 삭제하지 않는다.
    retireRecovery() { this.#live().services.recoverySession?.retire(); }
    // 아직 Login이 없어도 같은 services가 보관한 현재 전송 등록 대여를 반납한다.
    detachConnectionTransport() {
        const o = this.#live(), transport = o.services.localLogin?.transport;
        o.packetTransport?.detach();
        if (transport) {
            if (typeof transport.detachSession !== 'function') throw new Error('외곽 Session의 실제 전송 반납 장치 미연결');
            transport.detachSession();
        }
    }
    // 실제 Process·Player 링크와 여덟 AI가 각각 같은 소유자에게 반납됐는지 확인한다.
    #stateChildrenReturned() {
        const o = this.#live();
        if (!o.participation || !o.productionDeck || !o.productionDeck.playerLinksReturnedForState() || !o.world.processBindingsReturned) return false;
        // 중립 0을 제외한 여덟 Player가 모두 독립 증빙을 보유해야 한다.
        for (let owner = 1; owner < 9; owner += 1) if (!o.participation.brainReturnedForState(owner)) return false;
        return true;
    }
    // 자식 State 증빙이 모두 있으면 공유 상태를 보존하고, 그 외에는 일반 수명으로 반납한다.
    dispose() {
        if (this.#disposed) return;
        const o = this.#live();
        if (o.gameplayGlobals.runtimeCallActive(this)) throw new Error('실제 Runtime 배송 종료 전 외곽 Session 반납');
        if (o.keepIsland) { o.keepIsland.dispose(); o.gameplayGlobals.camera().setHiddenRows(0); } // 21차 캠페인의 관문과 카메라 제한을 먼저 푼다. (2026-12-29 E3056)
        this.retireRecovery(); // 자식·전송 반납에서 발생하는 늦은 저장도 먼저 차단한다(CPP 소멸자 순서).
        try {
            this.bindRuntimePin(null); this.detachConnectionTransport();
            let stateReturned = false;
            try { stateReturned = this.#stateChildrenReturned(); }
            catch (error) { console.error('실제 Session State 반납 증빙 오류:', error); }
            if (stateReturned) withdrawGameplayForState(o.gameplayUse, this);
            else o.gameplayUse.withdraw(this);
        }
        finally { try { this.#login?.dispose(); } finally { o.login = null; this.#disposed = true; o.dispose(); } }
    }
}
