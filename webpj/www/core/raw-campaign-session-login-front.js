// Session Login의 옵션·내부 전송·InstallZone과 서버/클라이언트 패킷을 실제 Session 저장소에 연결한다.
// TheWarBegins(캠페인 1-1)의 내부 Ready 왕복은 확인했으며 앱 Client 수명 연결은 후속이다. 이 객체 생성만으로 접속하지 않는다.
import { aiDifficultyFromValue, difficultyGeyserCapacity } from './ai-difficulty.js';
import { availableDifficulty, readDifficultyUnlocks } from './difficulty-option.js';
import { bindInternalCampaignTransport } from './campaign-transport-services.js';
import { createCampaignLoginServices, requireLoginService } from './campaign-login-services.js';
import { installLocalMissionZone, LocalMissionTransport, makeLocalMissionLogin, makeLocalMissionZone } from './local-mission-transport.js';
import { RawMissionBattleOptions, resetMissionBattleOptions } from './raw-mission-battle-options.js';
import { RawMissionClientPackets, registerMissionClientPackets, sanitizeMissionPlayerName } from './raw-mission-client-packets.js';
import { RawMissionLoginPackets } from './raw-mission-login-packets.js';
import { RawMissionServerPackets, registerMissionMetadata } from './raw-mission-server-packets.js';
import { RawMissionSettingsPacket, registerMissionSettingsPacket } from './raw-mission-settings-packet.js';
import { makeClientClockSynchronization } from './raw-clock-synchronization.js';
import { resetClockSynchronization } from './raw-clock-sync-reset.js'; // CPP TakeServer 의 시계 3DWORD 초기화 (2026-12-09 WB04-E1874 EL-9e3c1a)
import { LocalMissionProgress, RawLocalMissionState } from './raw-local-mission-state.js';
import { pollSavedStateWrite } from './raw-saved-state-write.js'; // CPP 004b6730의 전투 주기 재접속 저장 부모다. (2026-12-09 WB04-E1857)
import { ClientHelpWord } from './client-help-word.js';
import { RawFortImage } from './raw-fort-image.js';
import { MissionLoginPlayerCounts, RawMissionLoginTimer } from './raw-mission-login-timer.js';
import { RawMissionLogin, registerMissionLogin } from './raw-mission-login.js';
import { setPlayerSpAmount } from './raw-fort-money-load.js';
import { registerDeveloperCommandPacket } from './raw-developer-command-packet.js';
import { registerStateMetaBattleDescription } from './raw-state-meta-battle-description.js';
import { registerConnectionActivity } from './raw-connection-activity.js';
import { registerChatPacket } from '../ui/raw-chat-relay.js';
import { registerBattleLeavePacket } from './raw-battle-leave.js';
import { resetAmbientSoundDeadline } from './raw-ambient-sound.js';
import { receiveFixedAlliancePacket } from './raw-fixed-alliance-receive.js'; // 같은 typed/Native 동맹 수신 본문이다.

// 004477d0의 Editor 정책이 현재 로컬 SP에 쓰는 원본float 금액이다. 웹Editor UI를 활성화하는 설정이 아니다.
const RECONNECT_EDITOR_SP = 194162;

// 현재 Session을 빌려 원본 Login의 전송 앞단과 Zone 설치만 소유한다.
export class RawCampaignSessionLoginFront {
    // 실제 부모·장치와 내부 전송 수명, 반납 관문이다.
    #owner; #effects; #internal = null; #internalLease = null; #disposed = false; #registered = false; #wall = 0; #localTitle = 0; #timeout = 0; #localRequestPhase = 0; #beginSeed = 0; #battleSeed = 0;
    #takeoverGuard = null; // OS 서버 인수 동안 같은 Session/Client를 검사하는 현재 호출자의 수명 관문이다.
    // 원문의 독립 초기 지역 입력과 현재 수신 종류 기록이다.
    pendingStamp = 0; overrideFlags = 0; wireTypes = [];
    // 현재 연결표와 패킷 분배기 및 같은 옵션/패킷/시계 처리기를 소유자와 함께 공개한다.
    transport; options; metadata; forts; settings; clockSynchronization; state; timer;
    // 실제 참여 소유자 준비 뒤 생성하는 로그인 서버와 후속 클라이언트다.
    server = null; client = null;
    // 원문 독립 fixture의 현재 UI 및 입력 모드 값이다.
    uiMode = 0; inputMode = 0;

    // Player 초기화 뒤 옵션 기본값과 현재 전송을 순서대로 준비한다.
    constructor(owner, effects = {}, sessionOwner = null) {
        if (!owner?.playersReady) throw new TypeError('Login의 실제 Player 초기화 누락');
        this.#owner = owner; this.#effects = createCampaignLoginServices(effects);
        if (!owner.services.missionOptions) resetMissionBattleOptions(owner.battleOptions);
        if (this.#effects.transport) {
            const transport = { ...this.#effects.transport };
            if (!transport.lifetime || !transport.registry || !transport.dispatch || typeof transport.detachSession !== 'function' || typeof transport.callbacksActive !== 'function') throw new Error('외부 Login 전송의 실제 수명/등록표/반납 관문 누락');
            if (owner.services.connectionRegistry && owner.services.connectionRegistry !== transport.registry) throw new Error('Login과 Client State의 현재 연결표 불일치');
            owner.services.connectionRegistry = transport.registry; this.transport = transport;
        } else {
            this.#internal = new LocalMissionTransport(owner.players, () => owner.core.processState.server, this.#device(), owner.services.connectionRegistry ?? null);
            this.transport = bindInternalCampaignTransport(this.#internal);
            // 실제 Session은 내부 분배기의 등록 세대에 자기 전체 수명을 대여한다. 독립 장치 검사는 대여 없이 유지한다.
            if (sessionOwner) this.#internalLease = this.transport.dispatch.registrations.bindSession(sessionOwner);
            this.transport.callbacksActive = () => this.transport.dispatch.registrations.connectionCallbackActive();
        }
        try {
            const aux = owner.gameplayGlobals.gameAux(), ranges = owner.gameplayGlobals.manaRanges(), energy = owner.energyState;
            this.options = new RawMissionBattleOptions({
                options: owner.battleOptions, types: owner.core.types, typeUse: aux.typeUse(),
                rangeTable: new Uint32Array(ranges.buffer, ranges.byteOffset, ranges.length), selectedType: () => owner.geyserType,
                range: owner.gameplayGlobals.manaRadius(),
                rangeSquared: { get bits() { return energy.radiusSquaredBits; }, set bits(value) { energy.radiusSquaredBits = value; } },
                value: { get value() { return aux.refundPercent; }, set value(value) { aux.refundPercent = value; } },
            });
            const local = owner.localStateGlobals;
            this.metadata = new RawMissionServerPackets(owner.players, {
                get server() { return owner.core.processState.server; }, get metamap() { return owner.core.ownerMode.challenge; },
                get localOwner() { return owner.playerState.battleOwner; }, get centralCreated() { return local.centralCreated().value; },
                get archipelago() { return aux.archipelagoPercent; }, zoneAddress: local.zone(),
            }, {
                send: (target, packet) => this.#send(target, packet, true),
                peerAddress: (ownerId) => this.#transport('peerAddress')(ownerId | 0), log: this.#effects.log,
                assertion: (expression) => this.#assertion(expression), creatingIslands: this.#effects.creatingIslands,
                setArchipelago: (value) => { aux.archipelagoPercent = value; }, setCentralCreated: (value) => { local.centralCreated().value = value; },
                layout: () => owner.battleOptions[5], predictableCount: () => owner.core.pool.predictableCursor,
                ...this.centralIslandDevices(),
            });
            this.forts = new RawMissionLoginPackets(owner.players, {
                current: (slot) => {
                    this.#live(); if (slot >= 9) return null;
                    const headers = owner.headers, pointer = new DataView(headers.buffer, headers.byteOffset, headers.byteLength).getUint32(slot * 20, true);
                    return pointer ? owner.templateStorage.template(slot) : null;
                }, initialLength: () => 4,
            }, { typeCount: () => owner.core.types.length }, {
                log: () => this.#need('log', 'Fort 송신')('로컬 Fort 전송\n'),
                send: (target, packet) => this.#send(target, packet, true),
            });
            const values = aux.missionSettings();
            this.settings = new RawMissionSettingsPacket({ current: (field) => values[field], setCurrent: (field, value) => { values[field] = value; }, send: (target, packet) => this.#send(target, packet, false) });
            const registry = this.transport.registry;
            this.clockSynchronization = makeClientClockSynchronization(local, registry, { gameSeconds: this.#effects.gameSeconds, wallSeconds: this.#effects.wallSeconds }, this.#effects.frameLoginTimer); // 검토된 장기 Client 서비스와 Registry만 고정 F에 남긴다.
            this.state = new RawLocalMissionState(local.state(), this.#stateGlobals(), this.#stateHooks());
            this.timer = new RawMissionLoginTimer(this.#timerState(), new MissionLoginPlayerCounts(owner.players), {
                savedGame: () => local.savedGame().value, server: () => owner.core.processState.server,
                mission: () => owner.objectState.mission, missionPost: () => owner.globals.missionPost,
                initialGeysers: () => owner.state.assetState.readBoss(), checkingAssertions: () => Boolean(owner.state.gunState.checking),
            }, this.#timerHooks());
        } catch (error) {
            if (this.#effects.transport) this.transport.detachSession(); else { this.#internalLease?.detach(); this.#internal.dispose(); }
            this.#disposed = true; throw error;
        }
    }

    // 선택 위치에 도달한 실제 장치만 요구한다.
    #need(name, where) { return requireLoginService(this.#effects, name, where); }
    // 반납 뒤 낡은 전송과 현재 Session을 다시 쓰지 않는다.
    #live() { if (this.#disposed) throw new Error('반납한 Session Login 앞단'); return this.#owner; }
    // 호출 시 선택된 현재 전송 장치만 요구한다.
    #transport(name) { this.#live(); const device = this.transport[name]; if (typeof device !== 'function') throw new Error(`Login 전송 ${name} 미연결`); return device; }
    // Native 로그인은 현재 Player/Registry/Source 장치에 호출별 mutable 사본을 보낸다. 독립 typed 표의 기존 선택은 보존한다.
    #broadcast(packet) {
        const o = this.#live(), storage = o.world.storage;
        if (storage.usesNativeTransmissionDevices()) storage.broadcastAssetPacket(Uint8Array.from(packet));
        else o.tables.broadcast.send(packet);
    }
    // 현재 실제 Session 진단을 호출한다.
    #assertion(expression) { const o = this.#live(); if (typeof o.services.ai?.assertion !== 'function') throw new Error('Login 진단 장치 누락'); o.services.ai.assertion(expression); }
    // 현재 Login이 보관한 실제 MessageBoard 장치에 안내를 전달한다.
    showStatus(kind, owner, value) { this.#live(); this.#need('status', '동맹 안내')(kind, owner, value); }
    // State13의 재접속 표식이 선택한 현재 금액을 같은 분산SP에 쓴다. Editor/known/owner는 호출 순간에 읽고HUD는 항상 갱신한다.
    setReconnectSp(amount) {
        const o = this.#live(), value = o.globals.editor ? RECONNECT_EDITOR_SP : amount;
        if (o.playerState.playerKnown) {
            const raw = new DataView(new ArrayBuffer(4)); raw.setFloat32(0, value, true);
            o.sp.set(o.playerState.battleOwner, raw.getUint32(0, true));
        }
        this.#need('refresh', '재접속 SP 표시')();
    }
    // 같은 장기 State/권한/Player 및 현재 게임·벽시각의 실제 속성을 빌린다.
    #stateGlobals() {
        const o = this.#live(), self = this, local = o.localStateGlobals;
        const title = o.services.htmlWindowGlobals ? o.services.htmlWindowGlobals.text.background : null;
        return {
            get server() { return o.core.processState.server; }, set server(value) { o.core.processState.server = value; },
            get boss() { return o.state.assetState.readBoss(); }, set boss(value) { o.state.assetState.writeBoss(value); },
            get inBattle() { return o.state.assetState.inBattle; }, set inBattle(value) { o.state.assetState.inBattle = Boolean(value); },
            get missionPost() { return o.globals.missionPost; }, get missionWorld() { return o.objectState.mission; },
            get savedGame() { return local.savedGame().value; }, set savedGame(value) { local.savedGame().value = value; },
            get simulconnect() { return local.simulconnect().value; }, get metamap() { return o.core.ownerMode.challenge; }, player: o.playerState,
            get zonePending() { return local.zonePending().value; }, set zonePending(value) { local.zonePending().value = value; },
            get gameTicks() { return local.gameTicks().value; }, set gameTicks(value) { local.gameTicks().value = value; },
            get sourceType() { return local.sourceType().value; }, set sourceType(value) { local.sourceType().value = value; },
            get cdPresent() { return local.cdPresent().value; }, set cdPresent(value) { local.cdPresent().value = value; },
            get metaRefresh() { return local.metaRefresh().value; }, set metaRefresh(value) { local.metaRefresh().value = value; },
            get metaRebuild() { return local.metaRebuild().value; }, set metaRebuild(value) { local.metaRebuild().value = value; },
            get titleInitial() { return title ? title[0] : self.#localTitle; }, set titleInitial(value) { if (title) title[0] = value; else self.#localTitle = value & 0xff; },
            get battleByte() { return local.battleByte().value; },
            get connectEnd() { return local.connectEnd().value; }, set connectEnd(value) { local.connectEnd().value = value; },
            get activityEnd() { return local.activityEnd().value; }, set activityEnd(value) { local.activityEnd().value = value; },
            get gameSeconds() { return o.core.processState.now; }, get wallCached() { return self.#wall; },
        };
    }
    // 현재 UI 장치가 선택된 위치에서만 실제 전환을 요청한다.
    #setUiMode(mode) {
        const o = this.#live(); this.uiMode = mode;
        if (o.services.adoptInitializedPlayers || this.#effects.uiMode || this.#effects.battlePalette || this.#effects.startingProgress) this.#need('uiMode', 'Login UI 모드')(mode);
        else this.#need('refresh', 'Login UI 갱신')();
    }
    // 실제 선택기는 경로와 지연 읽기를 함께 반환하며 독립 입력만 기존 파일 이름을 사용한다.
    #selectFortFile() {
        const o = this.#live();
        if (o.services.missionFortFileSelect) return o.services.missionFortFileSelect(o.missionFortName);
        const name = o.services.missionFortFileName || o.missionFortName;
        return { fileName: name, read: () => o.services.missionFortRead ? o.services.missionFortRead(name) : o.assets.files.read(`d/${name}.fort`) };
    }
    // 선택된 경로의 읽기와 현재 TYPE/owner/제목을 같은 Template 부모에 빌린다.
    fortFileHooks(selected) {
        const o = this.#live(), hooks = { ...o.services.missionFortLoad };
        hooks.read = () => { if (typeof selected?.read !== 'function') throw new Error('선택된 미션 파일 읽기 미연결'); return selected.read(); };
        hooks.sameName = (first, second) => ClientHelpWord.equalsIgnoreCase(String(first).split('\0', 1)[0], String(second).split('\0', 1)[0]);
        if (!hooks.wrongName) hooks.wrongName = () => this.#need('log', 'Template 이름 진단')('Template.cpp 진단 386: 기존 manager 파일 이름 불일치\n');
        hooks.typeCount = () => o.core.types.length; hooks.currentSlot = () => o.playerState.templateOwner;
        hooks.refreshTitle = o.services.install.refreshWindowTitle; return hooks;
    }
    // 기존 manager의 이름 비교와 읽기 순서를 실제 Template 파일 부모에 위임한다.
    #reloadFort(owner) {
        const o = this.#live(); if ((owner >>> 0) >= 9) throw new RangeError('현재 미션 Template의 실제9슬롯 범위');
        const selected = this.#selectFortFile(); if (!selected?.fileName) throw new Error('미션 파일 선택기의 실제 파일 이름 누락');
        o.templateStorage.loadFile(owner, {}, selected.fileName, this.fortFileHooks(selected));
    }
    // 호스트별 로그인 부모가 같은 실제 파일 선택/manager 읽기를 빌린다. 파일 정책과 소유 검사는 공통 경로를 따른다.
    reloadFortForLogin(owner) { return this.#reloadFort(owner); }
    // 실제 선택 파일은 지역 Template를 읽어 다섯 섹션만 송신하며 독립 입력은 현재 manager 이미지를 사용한다.
    #sendLogin() {
        const o = this.#live(); let image;
        if (o.services.missionFortFileSelect) {
            const selected = this.#selectFortFile();
            image = o.templateStorage.readLoginImage(selected.fileName, this.fortFileHooks(selected), o.localStateGlobals.battleTerritory().value);
        } else image = new RawFortImage('patch1078', o.templateStorage.template(o.playerState.templateOwner), { typeCount: () => o.core.types.length }).save();
        const packet = makeLocalMissionLogin(o.globals.mySubscriber, o.handle, image.bytes()); this.#send(9, packet.bytes(), false);
    }
    // 실제 Client의 진행 창은 별도 수명이며 독립 부분 장치에서만 갱신으로 닫는다.
    #closeProgress() {
        const o = this.#live();
        if (o.services.adoptInitializedPlayers || this.#effects.uiMode || this.#effects.battlePalette || this.#effects.closeProgress || this.#effects.startingProgress) this.#need('closeProgress', '로그인 진행 창 닫기')();
        else this.#need('refresh', '로그인 진행 갱신')();
    }
    // 로그인 타이머가 같은 장기 기한·Begin·스크립트·Client 시계를 직접 빌린다.
    #timerState() {
        const o = this.#live(), self = this, local = o.localStateGlobals, request = this.#effects.requestPhase;
        return {
            get end() { return local.loginEnd().value; }, set end(value) { local.loginEnd().value = value; },
            get timeout() { return self.#timeout; }, set timeout(value) { self.#timeout = value | 0; },
            get begin() { return local.begin().value; }, set begin(value) { local.begin().value = value; },
            get scriptBreak() { return local.scriptBreak().value; }, set scriptBreak(value) { local.scriptBreak().value = value; },
            get requestPhase() { return request ? request.value : self.#localRequestPhase; },
            set requestPhase(value) { if (request) request.value = value >>> 0; else self.#localRequestPhase = value >>> 0; },
            get clock() { return o.gameplayGlobals.battleClockOrigin().value; }, set clock(value) { o.gameplayGlobals.battleClockOrigin().value = value; },
        };
    }
    // 미션 또는 현재 Player 미확정이면 원문 재접속 저장은 파일 접근 전에 자연 반환한다.
    #saveReconnect() {
        const o = this.#live(); if (o.globals.missionPost || !o.playerState.playerKnown) return;
        throw new Error('비미션 재접속 저장은 웹 후속 단계');
    }
    // 일반 재접속의 실제 객체 정리는 호스트 Front에서 제공한다. 웹의 기존 미지원 경계는 유지한다.
    cleanupReconnectClients() { throw new Error('비미션 재접속 정리는 후속 단계'); }
    // 일반 파일 저장은 호스트 Front가 같은 Session의 실제 writer를 선택하며 기본 미션의 자연 관문/기존 오류는 유지한다.
    reconnectSaveDevices() { return { saveReconnect: () => this.#saveReconnect() }; }
    // 타이머 완료의 저장 장치다. 기본 미션은 기존 저장 관문을 유지하고 호스트만 실제 완료 표식을 연결한다.
    reconnectTimerSaveDevices() { return this.reconnectSaveDevices(); }
    // CPP 004b6730의 전투 주기 재접속 저장이다. 전투에서만 실제 wall로 만료를 검사하고 Login의 실제 재접속 저장을 예약한다. (2026-12-09 WB04-E1857)
    pollReconnectSave() {
        const o = this.#live();
        pollSavedStateWrite(() => o.core.ownerMode.battle, o.localStateGlobals.reconnectSaveEnd(), this.#effects.wallSeconds, () => this.reconnectSaveDevices().saveReconnect());
    }
    // 현재 Player/연결·사제/시계와 선택된 UI 효과를 실제 타이머에 연결한다.
    #timerHooks() {
        const o = this.#live(), effects = this.#effects, local = o.localStateGlobals;
        return {
            configInt: (key) => this.#need('configInt', '로그인 타이머 설정')(key, 30), wallSeconds: effects.wallSeconds, clock: effects.clock,
            broadcast: (packet) => { if (effects.observePacket) this.#need('log', '타이머 방송')(`Timer broadcast local${o.state.assetState.localOwner}\n`); this.#broadcast(packet); },
            priestRefresh: (owner) => o.priestParticipation.refresh(owner), connection: (id) => id === 9 && this.#transport('exists')(9),
            remoteStatus: (id) => o.state.connectionActivity.receive(id), ...this.reconnectTimerSaveDevices(),
            closeProgress: () => { if (effects.closeTimerProgress) effects.closeTimerProgress(); else this.#closeProgress(); },
            log: (_kind, text) => this.#need('log', '로그인 타이머 기록')(text), abortBattle: effects.abortBattle,
            progress: () => { const body = this.timer.progressText(this.#need('frameWallSeconds', '로그인 진행 시각')(), this.#need('translate', '로그인 진행 번역')); local.loginProgressSerial().value = this.#need('showTimerProgress', '로그인 진행 창')(body); },
            ...this.generalStartDevices(),
            createInitialGeysers: o.createWorldGeysers ?? undefined, resetCamera: o.services.install.resetCamera,
            serverAssertion: () => this.#assertion('server'),
        };
    }
    // 일반 Login 완료의 호스트 확장점이다. 웹의 기존 미지원 오류는 같은 선택 위치에 남긴다.
    generalStartDevices() {
        return { initializeGeneral: () => { throw new Error('스커미시 일반 전투 초기화는 후속 단계'); } };
    }
    // 호스트별 서버의 원격 이미지/참가자 섬 장치를 선택한다. 기본 미션은 기존 범위 경계를 유지한다.
    serverFortDevices() {
        this.#live();
        return {
            loadFortImage: () => { throw new Error('원격 Fort는 웹 일반 멀티플레이 범위 밖'); },
            makeBattleIsland: () => { throw new Error('스커미시 전투섬 생성은 후속 단계'); },
        };
    }
    // 서버 로그인은 같은 Player·Core·권한·시계와 장기 타입/디버그 전역을 읽고 쓴다.
    #serverGlobals() {
        const o = this.#live(), self = this, local = o.localStateGlobals, aux = o.gameplayGlobals.gameAux(), core = o.coreDataGlobals;
        return {
            get server() { return o.core.processState.server; }, get boss() { return o.state.assetState.readBoss(); },
            get simulconnect() { return local.simulconnect().value; }, get missionWorld() { return o.objectState.mission; },
            get missionPost() { return o.globals.missionPost; }, get metamap() { return o.core.ownerMode.challenge; }, player: o.playerState,
            get mySubscriber() { return o.globals.mySubscriber; },
            get fortCount() { return o.playerRecords.fortCount().value; }, set fortCount(value) { o.playerRecords.fortCount().value = value; },
            get lastLoginPlayer() { return o.playerRecords.lastLoginPlayer().value; }, set lastLoginPlayer(value) { o.playerRecords.lastLoginPlayer().value = value; },
            get predictableCount() { return o.core.pool.predictableCursor; },
            get begin() { return local.begin().value; }, set begin(value) { local.begin().value = value; },
            get beginSeed() { return self.#beginSeed; }, set beginSeed(value) { self.#beginSeed = value >>> 0; },
            get battleSeed() { return self.#battleSeed; }, set battleSeed(value) { self.#battleSeed = value >>> 0; },
            sharedBattleSeed: { get value() { return aux.resourcePoolBits; }, set value(value) { aux.storeResourcePoolBits(value >>> 0); } },
            get debugBurst() { return local.debugBurst().value; }, get debugPacketHeader() { return aux.packet0cHeader(); },
            get debugPacketInitialLength() { return aux.packet0cInitialLength; },
            get clockStamp() { return o.gameplayGlobals.battleClockStamp().value; }, set clockStamp(value) { o.gameplayGlobals.battleClockStamp().value = value; },
            get baseClock() { return o.gameplayGlobals.battleClockOrigin().value; }, set baseClock(value) { o.gameplayGlobals.battleClockOrigin().value = value; },
            get captureEnd() { return local.captureEnd().value; }, set captureEnd(value) { local.captureEnd().value = value; },
            get currentCoreData() { return core.current; }, set currentCoreData(value) { core.current = value; },
            cachedCoreData: core.cached(), zoneAddress: local.zone(), battleOptions: o.battleOptions,
            get savedGame() { return local.savedGame().value; }, get inBattle() { return o.state.assetState.inBattle; },
        };
    }
    // 일반 LAN 구현이 선택하는 중앙섬 부모 확장점이다. 웹의 기존 미지원 경계는 유지한다.
    centralIslandDevices() {
        return {
            randomCentral: () => { throw new Error('스커미시 중앙섬 생성은 후속 단계'); },
            surroundedCentral: () => { throw new Error('스커미시 특수 중앙섬 생성은 후속 단계'); },
        };
    }
    // 실제 장기 Core 복원과 선택된 Chat 재초기화를 같은 Player에 적용한다.
    #restoreCoreData(owner) {
        const o = this.#live(), local = o.localStateGlobals;
        o.coreDataGlobals.restore(o.playerState, () => Number(o.core.ownerMode.challenge), {
            missionPost: () => Number(o.globals.missionPost), savedGame: () => Number(local.savedGame().value), checking: () => Number(o.state.gunState.checking),
        }, owner, { assertion: (expression) => this.#assertion(expression), initializeChat: this.#effects.initializeChat });
    }
    // 실제 참여 부모가 준비된 다음 서버 패킷 몸체를 한 번 생성한다. 수신기 등록과 월드 설치는 후속이다.
    bindServer(install = null) {
        const o = this.#live(); if (this.server || !o.participation || (install !== null && typeof install !== 'function')) throw new Error('서버 Login의 실제 참여/설치 또는 중복 결선 오류');
        const effects = this.#effects;
        this.server = new RawMissionLogin(o.players, o.participation, this.#serverGlobals(), {
            disconnect: (id) => this.#transport('close')(id),
            pendingReply: (connection, packet) => {
                const id = connection.sender | 0; if (this.#transport('connection')(id) !== connection) throw new Error('거부 응답의 현재 연결 정체성 불일치');
                this.#send(id, packet, false);
            },
            peerAddress: (owner) => this.#transport('peerAddress')(owner | 0),
            send: (target, packet) => this.#send(target, packet, true), broadcast: (packet) => this.#broadcast(packet),
            flush: () => this.#transport('flush')(), wallSeconds: effects.wallSeconds, clock: effects.clock, spBits: (owner) => o.sp.get(owner),
            applyOptions: (packet) => { if (!this.client) throw new Error('현재 Login 클라이언트 옵션 수신기 미연결'); this.client.options(0, packet); },
            clearTypes: () => this.options.clearTypes(), sendPlayer: (owner, target) => this.metadata.sendPlayer(owner, target),
            sendFortMetadata: (target) => this.metadata.sendMetadata(target), loadCurrentFort: (owner) => this.#reloadFort(owner),
            sendFort: (owner, target, count) => this.forts.sendFort(owner, target, count),
            loadWorld: () => { if (!install) throw new Error('현재 Session Load 설치 미연결'); install(); },
            sendSettings: (target) => this.settings.send(target), restoreCoreData: (owner) => this.#restoreCoreData(owner),
            ...this.serverFortDevices(),
            synchronizePeer: (owner) => o.world.synchronizePeer(owner),
            assertion: (expression) => this.#assertion(expression),
            setSp: (owner, amount) => setPlayerSpAmount(owner | 0, amount | 0, o.sp, { clientActive: () => o.playerState.playerKnown, localOwner: () => o.playerState.battleOwner, editor: () => o.globals.editor }, () => this.#need('refresh', '현재 SP 갱신')()),
            cleanupReconnectClients: () => this.cleanupReconnectClients(), checkingAssertions: () => o.state.gunState.checking, log: effects.log,
        });
        return this.server;
    }
    // 클라이언트 수신기와 서버가 같은 Player·Core·seed·상태 블록을 직접 공유한다.
    #clientGlobals() {
        const o = this.#live(), self = this, local = o.localStateGlobals, blocks = local.state(), aux = o.gameplayGlobals.gameAux(), core = o.coreDataGlobals;
        return {
            get server() { return o.core.processState.server; }, get boss() { return o.state.assetState.readBoss(); },
            get missionPost() { return o.globals.missionPost; }, get savedGame() { return local.savedGame().value; },
            get metamap() { return o.core.ownerMode.challenge; }, get inBattle() { return o.state.assetState.inBattle; }, get editor() { return o.globals.editor; },
            get outpost() { if (o.services.challengeGlobals) throw new Error('메타 CS 상태는 웹 범위 밖'); return 0; }, player: o.playerState,
            get beginSeed() { return self.#beginSeed; }, set beginSeed(value) { self.#beginSeed = value >>> 0; },
            get battleSeed() { return self.#battleSeed; }, set battleSeed(value) { self.#battleSeed = value >>> 0; },
            sharedBattleSeed: { get value() { return aux.resourcePoolBits; }, set value(value) { aux.storeResourcePoolBits(value >>> 0); } },
            get revision() { return o.revision; }, set revision(value) { o.revision = value; },
            get optionValue() { return aux.refundPercent; }, set optionValue(value) { aux.refundPercent = value; },
            get begin() { return local.begin().value; }, set begin(value) { local.begin().value = value; },
            get clockStamp() { return o.gameplayGlobals.battleClockStamp().value; }, set clockStamp(value) { o.gameplayGlobals.battleClockStamp().value = value; },
            get baseClock() { return o.gameplayGlobals.battleClockOrigin().value; }, set baseClock(value) { o.gameplayGlobals.battleClockOrigin().value = value; },
            get phase() { return blocks.phase[0]; }, get currentState() { return blocks.current[0]; }, set currentState(value) { blocks.current[0] = value; },
            get currentAux() { return blocks.current[14]; }, set currentAux(value) { blocks.current[14] = value; },
            get pendingState() { return blocks.next[0]; }, set pendingState(value) { blocks.next[0] = value; },
            get sourceTicks() { return local.sourceType().value; }, set sourceTicks(value) { local.sourceType().value = value; },
            get coreDataActive() { return core.active; }, set coreDataActive(value) { core.active = value; },
            get captureEnd() { return local.captureEnd().value; }, set captureEnd(value) { local.captureEnd().value = value; },
            get loginEnd() { return local.loginEnd().value; },
            get currentCoreData() { return core.current; }, set currentCoreData(value) { core.current = value; },
            cachedCoreData: core.cached(), zoneAddress: local.zone(), battleOptions: o.battleOptions, currentHandle: o.handle, hidden: o.hiddenPlayers,
        };
    }
    // 호스트별 일반 Fort 장치를 선택한다. 기본 미션 부모는 기존 범위 오류를 그대로 유지한다.
    clientFortDevices() {
        this.#live();
        return {
            localFort: () => { throw new Error('일반 전투 Fort는 웹 후속 스커미시 단계'); },
            openFortImage: () => { throw new Error('원격 Fort는 웹 일반 멀티플레이 범위 밖'); },
            readFortImage: () => { throw new Error('원격 Fort는 웹 일반 멀티플레이 범위 밖'); },
            buildFort: () => { throw new Error('스커미시 전투섬 생성은 후속 단계'); },
        };
    }
    // 서버 준비 뒤 클라이언트의 실제 패킷 몸체를 같은 현재 owner에 연결한다. 수신기 등록은 후속이다.
    bindClient() {
        const o = this.#live(), effects = this.#effects;
        if (!this.server || this.client) throw new Error('클라이언트 Login의 실제 서버 전제 또는 중복 결선 오류');
        this.client = new RawMissionClientPackets(o.players, o.participation, o.sp, this.#clientGlobals(), {
            // 실제 앱은 Session 서비스로 SP 전용 재부착을 제공한다. 기존 독립 Login 공급자의 공통 refresh 계약은 계속 지원한다. (WB04-E1325)
            clock: effects.clock, wallSeconds: effects.wallSeconds, runState: () => this.state.run(), resetCamera: o.services.install.resetCamera, refreshSp: o.services.refreshSp ?? effects.refresh,
            observerAssertion: (expression, file, line) => o.world.storage.assertDisplay(expression, file, line),
            outpostOptions: effects.metaBattleOptions, reconnectUi: effects.reconnectUi,
            ...this.clientFortDevices(),
            updateRange: () => this.options.updateRange(), requiredEnergy: () => {
                const get = (key) => effects.configInt ? effects.configInt(key, 0) : 0; // 로그인과 같은 현재 설정 getter다.
                const level = availableDifficulty(aiDifficultyFromValue(get('difficulty')), readDifficultyUnlocks(get)); // 잠긴 저장 선택을 배제한다.
                const original = this.options.typeCost(); // 조정하지 않는 기본 단계/명시 옵션은 기존 소비 경계를 보존한다.
                if (original !== 3000 || level === 1 || level === 2) return original;
                const mission = (o.services.installMode === undefined || o.services.installMode === 'campaign') && o.globals.missionPost && !o.globals.editor && (!o.services.missionOutcome.demo || !o.services.missionOutcome.demo()); // LAN·편집·데모는 기존 전투 옵션을 보존한다.
                return difficultyGeyserCapacity(original, level, mission);
            },
            setEnergyType: (value) => this.options.setSelectedTypeCost(value), readOptionValue: () => this.options.currentValue(),
            addChat: o.services.ai.participation.addChat, playerUiBusy: effects.playerUiBusy, playerNotice: effects.playerNotice,
            removeChat: effects.removeChat, // 미션에서도 선택되는2bh 비활성 Player의 채널 해제를 실제 Client 장치에 연결한다.
            peerAddress: (ownerId) => this.#transport('peerAddress')(ownerId | 0), // '*' 주소는 현재 sender 연결의 실제 주소 문자열로 바꾼다. (2026-12-09 WB04-E1842)
            send: (target, packet) => this.#send(target, packet, false), sendReady: (target) => this.server.sendReady(target),
            restoreCoreData: (owner) => this.#restoreCoreData(owner),
        });
        return this.client;
    }
    // 서버·클라이언트 준비 뒤 원본 순서의 로그인 수신기와 관찰기를 같은 전송에 등록한다.
    registerReceivers() {
        const o = this.#live(); if (!this.server || !this.client || this.#registered) throw new Error('Login 수신기의 서버/클라이언트 전제 또는 중복 등록 오류');
        this.#registered = true; const dispatch = this.transport.dispatch, storage = o.world.storage;
        // 원문처럼 Native 장기 장치가 없는 저장소의 Session에는 Native 고정 F를 대여하지 않고 typed 수신기를 등록한다. (2026-12-09 WB04-E1840)
        const native = storage.usesNativeTransmissionDevices?.() ?? false;
        try {
            if (native && typeof this.transport.bindGameplayPacketReceiver === 'function') this.transport.bindGameplayPacketReceiver(0x31);
            else {
                registerDeveloperCommandPacket(dispatch, (text) => {
                    this.#live(); if (typeof o.executeDeveloperCommand !== 'function') throw new Error('실제 개발자 명령 해석기 미연결'); o.executeDeveloperCommand(text);
                }, (expression, file, line) => storage.assertDisplay(expression, file, line));
            }
            const bind = native && typeof this.transport.bindLoginPacketReceiver === 'function' ? this.transport.bindLoginPacketReceiver : null;
            if (bind) {
                // 실제 공장의 Native Login/Client/metadata 등록 순서에서 같은 F만 대여한다.
                for (const type of [0x27, 0x63, 0x29, 0x67, 0x2b, 0x2a, 0x28, 0x81, 0x84, 0x6e, 0x72]) bind(type);
            } else { registerMissionLogin(dispatch, this.server); registerMissionClientPackets(dispatch, this.client); registerMissionMetadata(dispatch, this.metadata); }
            registerMissionSettingsPacket(dispatch, this.settings);
            registerStateMetaBattleDescription(dispatch, () => this.client.state.outpost, this.#effects.metaBattleDescription,
                (expression) => storage.assertDisplay(expression, '\\Ns\\O\\_p_packets.cpp', 0xae3));
            registerConnectionActivity(dispatch, o.state.connectionActivity);
            const mask = { get value() { return o.chatGlobals.receivedMask; }, set value(value) { o.chatGlobals.receivedMask = value >>> 0; } };
            registerChatPacket(dispatch, mask, {
                address: (sender) => this.transport.registry.address(sender | 0),
                read: (address) => {
                    this.#live();
                    if (address === 0x594fbc) return Number(o.core.ownerMode.battle);
                    if (address === 0x540bc0) return Number(o.core.processState.server);
                    if (address === 0x540c74) return o.globals.mySubscriber;
                    throw new RangeError('Chat 중계의 실제 Session 전역 없음');
                },
                receive: (packet) => { this.#live(); if (typeof o.services.chatReceive !== 'function') throw new Error('Chat 중계의 실제 UI 수신 미연결'); o.services.chatReceive(packet); },
                // 서버가 다른 참가자 몫의 채팅을 중계하는 장치다. cpppj RawCampaignSession::Impl::ChatDevices의 player/channel/connected/send와 같다.
                // 2026-12-23 E2955에서 추가: 전에는 없어서 서버가 수신자 목록에 다른 참가자가 든 채팅(DN 참가자의 전체 채팅 등)을 받으면 '웹 제외'로 종료했다.
                player: (subscriber) => {
                    this.#live(); if (!subscriber) console.error('Chat 중계 Player 원본 진단: subId != INVALID_SUBSCRIBER_ID');
                    const view = new DataView(o.players.buffer, o.players.byteOffset, o.players.byteLength);
                    // 원문0048f430처럼 Player1..8의 같은 subscriber만 찾는다.
                    for (let owner = 1; owner < 9; owner += 1) if (view.getUint32(owner * 180 + 44, true) === (subscriber >>> 0)) return owner;
                    return 0;
                },
                channel: (player) => { this.#live(); if (o.core.ownerMode.challenge) console.error('Chat 중계 Player 원본 진단: !inMetamapMode'); if (player < 1 || player >= 9) throw new RangeError('Chat 중계 Player 토큰의 실제 물리 범위'); return player | 0; },
                connected: (channel) => {
                    this.#live(); const registry = this.transport.registry, transceivers = registry.cleanup().transceivers;
                    if (channel < 0 || channel >= transceivers.length) throw new RangeError('Chat 중계의 현재 원격 번호 범위');
                    const token = transceivers[channel]; return Boolean(token) && !(registry.node(token).flags & 0x40);
                },
                send: (target, packet) => { this.#live(); this.sendMutable(target, packet); },
                assertion: (line) => console.error(`Chat 패킷 원본 진단: ${line}`),
            });
            registerBattleLeavePacket(dispatch, o.players);
            if (typeof bind === 'function') { bind(0x3d); bind(0x78); }
            else {
                dispatch.observe(0x3d, () => {}); dispatch.version(0x3d, 1, 0);
                dispatch.register(0x3d, (_sender, _connection, packet) => { this.#live(); receiveFixedAlliancePacket(o, 0x00491220, packet); });
                dispatch.observe(0x78, null); dispatch.version(0x78, 1, 0); dispatch.requireLength(0x78, 6);
                dispatch.register(0x78, (_sender, _connection, packet) => {
                    this.#live(); receiveFixedAlliancePacket(o, 0x0048f880, packet, (kind, owner, value) => this.statusForNative(kind, owner, value));
                });
            }
        } catch (error) { this.dispose(); throw error; }
    }
    // Native 수신의 현재 Login 효과를 같은 선택 위치에서만 읽는다. 설치 때 UI를 요구하지 않는다.
    statusForNative(kind, owner, value) { this.#live(); return this.#need('status', '동맹 통지')(kind, owner, value); }
    // 실제 고정 진입값으로 선택한 현재 Login 하위만 호출한다. packet 종류나 현재 등록 표를 다시 읽지 않는다.
    receiveFixedLoginPacket(entry, sender, connection, packet) {
        this.#live();
        switch (entry) {
        case 0x004a7800: return this.server.receiveDirect(sender | 0, connection, packet);
        case 0x004a7510: return this.server.receiveReconnect(sender | 0, packet);
        case 0x004b3b40: case 0x004912d0: case 0x004b3d30: case 0x004b8940: case 0x004b3e90: case 0x004a6f30: case 0x004a7050: return this.client.receiveFixed(entry, sender, packet);
        case 0x004b3bc0: return this.metadata.receiveMetadata(packet);
        default: throw new RangeError('알 수 없는 고정 Login 수신 본문');
        }
    }
    // 등록을 마친 같은 Login 장치/owner와 연결 앞단을 준비한다. 명시 설치도 같은 실제 효과 묶음만 빌린다.
    prepareBegin() {
        const o = this.#live(), local = o.localStateGlobals;
        if (!this.#registered) throw new Error('Login 시작의 실제 수신 등록 전제 누락');
        if (!o.services.subscriberGlobals) { o.globals.loginSubscriber = o.services.missionSubscriber ?? 1; o.globals.mySubscriber = o.globals.loginSubscriber; }
        o.connectionAssign = (pending, owner) => {
            this.#transport('assign')(pending, owner);
            if (!Number.isInteger(owner) || owner < 0 || owner >= o.services.battlePeers.length) throw new RangeError('Login 재배치의 실제 peer 범위');
            o.services.battlePeers[owner] = this.#transport('peer')(owner);
        };
        o.connectionAlliance = (target, owner, mask) => {
            const packet = Uint8Array.of(1, 0x3d, 9, 0, owner & 0xff, 0, 0, 0, 0);
            new DataView(packet.buffer).setUint32(5, mask >>> 0, true); this.#send(target, packet, false);
        };
        o.services.ai.localTransport = () => { this.#live(); return local.simulconnect().value; };
        o.services.carrierRequest = (target, packet) => this.#send(target, packet, false);
        return { owner: o, effects: this.#effects };
    }
    // 원본 Begin의 미션 Zone을 설치하고 준비된 State7 또는 독립 State8을 실행한다.
    begin(parentRunning = false) {
        const { owner: o, effects } = this.prepareBegin(), local = o.localStateGlobals, blocks = local.state();
        const request = o.services.missionFortRequest;
        if (o.services.adoptInitializedPlayers && !request) throw new Error('실제 Client 미션의 State7 요청 누락');
        if (request) {
            if (request.consumed || request.next?.length !== 36 || request.next[0] !== 7 || request.next[32] !== 1 || !(request.zone instanceof Uint8Array) || request.zone.length !== 86) throw new Error('현재 Init Fort 요청/이미지 계약 위반');
            if (request.starting) { if (blocks.current[0] !== 7 || blocks.current[32] !== 1) throw new Error('정리 뒤 실제 현재 State7/Zone 계약 위반'); }
            else blocks.current.set(request.next);
        }
        const startingTail = Boolean(o.services.adoptInitializedPlayers || effects.uiMode || effects.battlePalette || effects.startingProgress);
        if (parentRunning && (!startingTail || !request || !request.starting || blocks.current[0] !== 7)) throw new Error('외부 State7 부모의 준비된 실제 앞단 누락');
        if (startingTail && !request) blocks.current[0] = 7;
        // 제목 화면 값을 정리하고 InstallZone 과 서버 시계 동기화로 로그인 시작 처리를 한다.
        const starting = () => {
            if (!request || !request.starting) this.#stateGlobals().titleInitial = 0;
            this.installZone(request ? request.zone : makeLocalMissionZone().bytes());
            if (request) { request.zone = new Uint8Array(0); request.consumed = true; blocks.current[32] = 0; blocks.next[32] = 0; }
            this.clockSynchronization.initializeServer(this.transport.dispatch);
            if (o.services.adoptInitializedPlayers || effects.initializeRenderer) this.#need('initializeRenderer', 'State7 Renderer')();
            o.playerState.playerKnown = 0;
            if (startingTail) {
                this.#setUiMode(2);
                resetAmbientSoundDeadline({ set deadline(value) { local.activityEnd().value = value; } }, effects.wallSeconds);
                blocks.immediate[1] = 20; this.state.request(8); this.#need('startingProgress', 'State7 진행 창')(); this.#need('battlePalette', 'State7 팔레트')();
            }
        };
        if (parentRunning) starting();
        else if (startingTail) this.state.runStarting(starting);
        else { starting(); blocks.current[0] = 8; this.state.run(); }
    }
    // 같은 내부 전송에 읽기 전용 원본 패킷을 넣고 수신은 후속 Pump에 맡긴다.
    send(target, packet) { this.#send(target, packet, false); }
    // 선택된 연결의 송신 관찰기가 같은 버퍼의 길이를 확정한 뒤 큐에 복사한다.
    sendMutable(target, packet) { this.#send(target, packet, true); }
    // 실제 상태8의 주소·포트를 기존 연결 장치에 그대로 전달한다.
    connectForState(address, port) { return this.#connect(address, port); }
    // 문자열 주소는 실제 호스트 전송이 제공할 때만 연결한다. 기본 웹의 LAN/저장 복구 미지원 경계는 유지한다.
    connectTextForState(text, port) { this.#live(); throw new Error('일반 또는 저장 재접속 주소 처리는 후속 단계'); }
    // CPP RawCampaignSessionLogin::TakeServer(State15 몸체)의 제품 상당이다. 재접속 부모가 같은 State15로 부르며 실제 OS 준비만 기다린다.
    // 순서: 수신 callback 중 거부 → 저장 표식 → 레지스트리 전체 닫기 → 서버 역할·Boss·상태 정리 → serve(gameServerPort)
    // → 내부 client9를 zlocal 주소로 연결 → 현재 지역 63h 송신 → 미로그인 참여자의 단절 표식 → 서버 풀 재구성
    // → 로그인 타이머 즉시 실행 → 시계 3DWORD 초기화와 Revision 증가 → 즉시 16 요청 → GameTicks 복구.
    // 상태 기계 Run 안에서만 불리며, 반납된 Login이나 callback 중에는 상태를 쓰지 않는다.
    // (2026-12-09 WB04-E1874 EL-9e3c1a: 웹에 없던 State15 서버 인수 본문을 제품 Session 경로에 연결)
    // 같은 상태 실행기를 사용하되 실제 OS 준비가 끝난 뒤에만 State15/16을 확정한다.
    runTakeServer(assertCurrent) {
        if (this.#takeoverGuard) throw new Error('서버 인수의 중복 상태 실행');
        this.#takeoverGuard = assertCurrent;
        let pending; // 실행기 진입의 동기 거절에서도 대여한 검사기를 반납한다.
        try { pending = this.state.runAsync(assertCurrent); } catch (error) { this.#takeoverGuard = null; throw error; }
        return pending.finally(() => { this.#takeoverGuard = null; });
    }
    // 수신 콜백 밖에서 서버 인수(Takeover) 절차를 실행한다.
    takeServer() {
        const o = this.#live(), local = o.localStateGlobals;
        if (this.transport.callbacksActive()) throw new Error('수신 callback 복귀 전 State15 실행 거부'); // 실제 전송 역할 교체는 외부 입력/Poll 위치에서만 실행한다.
        this.#need('log', '서버 인수 진단')('Server takeover\n');
        local.savedGame().value = true;
        this.transport.registry.closeAll();
        o.core.processState.server = true;
        o.state.assetState.writeBoss(true);
        this.#need('clearStatus', '서버 인수 상태 정리')(1, 0, 0);
        const port = this.#need('configInt', '서버 인수 포트')('gameServerPort', 6799) >>> 0;
        const guard = this.#takeoverGuard ?? (() => { if (this.#live() !== o) throw new Error('서버 인수 Session 교체'); }); // 동기 내부 전송도 같은 실제 수명을 검사한다.
        // 실제 Promise를 만난 경우에만 양보하여 내부 전송의 기존 동기 효과는 유지한다.
        const continueAfter = (value, next) => value?.then ? Promise.resolve(value).then(() => { guard(); return next(); }) : next();
        guard();
        return continueAfter(this.#transport('serve')(port), () => {
            guard();
            const address = new Uint8Array(20); // zlocal 주소는 listener 완료 뒤 같은 backend의 내부 접속으로 해석한다.
            address.set([...'zlocal,*'].map((ch) => ch.charCodeAt(0)));
            return continueAfter(this.#transport('connect')(address, port), () => {
                guard();
                // 40adc0의 실제 63h/1/8 헤더 뒤 현재 subscriber DWORD를 같은 동기 송신 큐에 넣는다.
                const packet = new Uint8Array(8);
                packet.set([1, 0x63, 8, 0]);
                new DataView(packet.buffer).setUint32(4, o.globals.mySubscriber >>> 0, true);
                this.send(9, packet);
                // 각 실제 1..8 기록에서 로그인 기록이 있는 참여자의 미로그인 표식(0x2/0x1)을 0x100으로 바꾸고, 모든 flags는 0x702만 남긴다.
                const view = new DataView(o.players.buffer, o.players.byteOffset, o.players.byteLength);
                // 플레이어 1~8 의 로그인 플래그를 서버 인수에 맞게 고쳐 미로그인 표식을 바꾼다.
                for (let owner = 1; owner < 9; owner += 1) {
                    const at = owner * 0xb4;
                    if (view.getUint32(at + 0x2c, true)) {
                        const flags = view.getUint32(at + 0x50, true);
                        if ((flags & 2) && !(flags & 1)) view.setUint32(at + 0x50, (flags | 0x102) >>> 0, true);
                    }
                    view.setUint32(at + 0x50, (view.getUint32(at + 0x50, true) & 0x702) >>> 0, true);
                }
                // 원문의 "if (!processState.Server) assertion(server)"는 위에서 서버 역할을 이미 켰으므로 실행되지 않는 방어 경로라 생략한다.
                o.core.pool.rebuildServer();
                this.timer.run(true);
                // 원문은 GameTicks 참조를 빌려 시계 3DWORD를 지운 뒤, 즉시 16 요청 사이에서도 같은 GameTicks 값을 되돌린다.
                const clock = local.clockSynchronization(), savedTicks = clock.gameTicks;
                resetClockSynchronization(clock);
                o.revision = (o.revision + 1) >>> 0;
                this.state.request(16);
                clock.gameTicks = savedTicks;
            });
        });
    }
    // 현재 수신의 원문 종류를 기록하고 선택된 관찰 장치에 같은 패킷을 전달한다.
    record(connection, packet) {
        const o = this.#live(); if (packet.length < 4) throw new RangeError('현재 수신 기록의 실제 헤더 부족');
        this.wireTypes.push(packet[1]);
        if (this.#effects.observePacket) this.#effects.observePacket(connection.sender, o.state.assetState.readBoss(), o.state.assetState.localOwner, packet);
    }
    // 현재 벽시각을 기록하고 송신·시계·수신과 독립 타이머를 원본 순서대로 처리한다.
    pump() {
        const o = this.#live(); this.#wall = this.#need('wallSeconds', 'Login Pump')();
        this.#transport('flush')(); this.clockSynchronization.poll(); this.#transport('poll')();
        if (!this.#effects.frameLoginTimer && o.localStateGlobals.loginEnd().value !== 0) this.timer.run(false);
    }
    // 원문 상태8은 현재 블록과 내부 주소를 확인하고 실제 전송에 접속을 맡긴다.
    #connect(address, port) {
        const o = this.#live(), current = o.localStateGlobals.state().current;
        if (!(address instanceof Uint8Array) || address.length !== 20 || current[0] !== 8) throw new Error('현재 State8/주소20BYTE 접속 계약 오류');
        if (o.services.generalBattleStart?.textAddress || current[33]) {
            // 원문 current+54의40BYTE이며 State8의 typed20BYTE 인자와 구별한다.
            const field = new Uint8Array(current.buffer, current.byteOffset + 0x54, 40), general = Boolean(o.services.generalBattleStart?.textAddress);
            // 저장 복구만 NUL을 먼저 검사한다. Native 일반 주소는 실제 backend의 기존9 조회가 먼저다.
            const end = field.indexOf(0);
            if (!general && end < 0) throw new RangeError('저장 재접속 주소40BYTE의NUL 누락');
            return this.connectTextForState(String.fromCharCode(...(general ? field : field.subarray(0, end))), port);
        }
        return this.#transport('connect')(address, port);
    }
    // 원문 StateHooks 중 실제 장기 owner와 연결된 앞단이다. 시작 공통 부모는 후속이다.
    #stateHooks() {
        const o = this.#live(), local = o.localStateGlobals;
        return {
            reconnectResult: accepted => { if (typeof o.services.player.log !== 'function') throw new Error('재접속 결과의 현재 수준1d 로그 미연결'); o.services.player.log(0x1d, accepted ? 'Reconnection accepted\n' : 'Reconnection denied\n'); }, // 같은 장기 로그 장치와 원문 수준/문자열이다.
            logState: (phase) => this.#need('log', 'State 로그')(`로컬 미션 상태 ${phase >>> 0}\n`), wallSeconds: this.#effects.wallSeconds,
            initializeRenderer: this.#effects.initializeRenderer, progress: this.#effects.progress,
            connectServer: (address, port) => this.#connect(address, port), takeServer: () => this.takeServer(), // State15 실제 서버 인수 (2026-12-09 WB04-E1874 EL-9e3c1a)
            connectionStatus: (id) => this.#transport('status')(id), connectionOpen: (id) => this.#transport('isOpen')(id),
            closeConnection: (id) => this.#transport('close')(id), renameConnection: (pending, owner) => this.#transport('assign')(pending, owner),
            logConnection: (line, value) => this.#need('log', '연결 진단')(`연결 진단 ${line}:${value}\n`),
            serverConnection: () => this.transport.registry.cleanup().transceivers[9],
            attachCommander: this.#effects.attachCommander ?? ((token) => this.clockSynchronization.attach(this.transport.dispatch, token)),
            installMapHandlers: () => this.clockSynchronization.initializeServer(this.transport.dispatch),
            sendLogin: () => this.#sendLogin(), closeProgress: () => this.#closeProgress(),
            connectedProgress: () => {
                if (this.#effects.progress) this.#effects.progress(o.globals.missionPost ? LocalMissionProgress.MissionTransferring : local.savedGame().value ? LocalMissionProgress.ReconnectTransferring : LocalMissionProgress.Transferring, 0);
                else this.#need('refresh', '로그인 전송 안내')();
            },
            fortAvailable: (owner) => (owner >>> 0) < 9 && new DataView(o.headers.buffer, o.headers.byteOffset, o.headers.byteLength).getUint32((owner >>> 0) * 20, true) !== 0,
            loadCurrentFort: () => this.#reloadFort(o.playerState.templateOwner),
            fortCore: (owner) => o.templateState.get(owner), touchFort: (owner) => o.templateState.changed(owner),
            localAddress: () => this.#transport('address')(9), uiMode: (mode) => this.#setUiMode(mode), loginTimer: (start) => this.timer.run(start),
            setReconnectSp: (amount) => this.setReconnectSp(amount),
            refreshFort: o.services.install.refreshWindowTitle,
            inputMode: (mode) => { this.inputMode = Number(mode); this.#need('refresh', '입력 모드')(); },
        };
    }
    // 현재 6eh 관찰 로그 뒤 원문의 mutable 또는 읽기 전용 송신을 선택한다.
    #send(target, packet, mutable) {
        this.#live();
        if (this.#effects.observePacket && packet[1] === 0x6e) {
            if (packet.length < 8) throw new RangeError('Ready 송신 마스크 물리 부족');
            const mask = new DataView(packet.buffer, packet.byteOffset, packet.byteLength).getUint32(4, true);
            this.#need('log', 'Ready 송신')(`Ready 송신 target${target | 0} mask${mask}\n`);
        }
        this.#transport(mutable ? 'sendMutable' : 'send')(target | 0, packet);
    }
    // 내부 패킷 분배기가 실제 시계·수신 기록·연결 반납을 사용한다.
    #device() {
        return {
            now: () => this.#need('wallSeconds', '패킷 분배')() >>> 0,
            record: (connection, packet) => this.record(connection, packet),
            terminate: (connection) => { connection.flags |= 0x40; this.#need('log', '연결 종료')('로컬 미션 연결 종료\n'); },
            close: () => { this.#need('log', '연결 닫기')('로컬 연결 큐/소켓 종료\n'); },
            release: () => { this.#need('log', '연결 반납')('로컬 연결 반납\n'); },
        };
    }

    // 실제 공유 Player·Core·권한·Zone에 원본 가변 Zone을 설치한다.
    installZone(zone) {
        const o = this.#live(), self = this, local = o.localStateGlobals, active = o.connectionActivityGlobals, aux = o.gameplayGlobals.gameAux();
        const globals = {
            get server() { return o.core.processState.server; }, set server(value) { o.core.processState.server = value; },
            get boss() { return o.state.assetState.readBoss(); }, set boss(value) { o.state.assetState.writeBoss(value); },
            get mySubscriber() { return o.globals.mySubscriber; }, get pendingStamp() { return self.pendingStamp; },
            get activeStamp() { return active.activeStamp().value; }, set activeStamp(value) { active.activeStamp().value = value; },
            get activeZoneWord() { return active.activeZoneWord().value; }, set activeZoneWord(value) { active.activeZoneWord().value = value; },
            get zoneFlags() { return local.zoneWords()[0]; }, set zoneFlags(value) { local.zoneWords()[0] = value; },
            get earlyCaptureEnd() { return local.captureEnd().value; }, set earlyCaptureEnd(value) { local.captureEnd().value = value; },
            get adjustZoneFlags() { return aux.terrainEnabled; }, get missionWorld() { return o.objectState.mission; },
            get zoneFlagOverride() { return self.overrideFlags; }, get metamap() { return o.core.ownerMode.challenge; },
            get currentCoreData() { return o.coreDataGlobals.current; }, set currentCoreData(value) { o.coreDataGlobals.current = value; },
            get cachedCoreData() { return o.coreDataGlobals.cached(); },
        };
        let completion; // 마지막 Serve 장치의 실제 완료를 외부 부모에게 그대로 돌려준다.
        const hooks = {
            loginTimeout: () => this.#need('configInt', 'Zone 로그인 제한')('loginTimeout', 30),
            seconds: () => this.#need('wallSeconds', 'Zone 벽시각')(),
            storeName: (subscriber, name, storage) => sanitizeMissionPlayerName(subscriber, storage.subarray(0, name.length + 1)), // C++ string_view의 길이와 NUL 한 칸만 빌린다.
            serve: (port) => { if (typeof this.transport.serve !== 'function') throw new Error('Zone 서버 전송 장치 누락'); completion = this.transport.serve(port); },
            assertion: (expression) => { if (typeof o.services.ai?.assertion !== 'function') throw new Error('Zone 진단 장치 누락'); o.services.ai.assertion(expression); },
        };
        installLocalMissionZone(zone, o.players, o.playerState, globals, hooks, this.#need('configInt', 'Zone 서버 포트')('gameServerPort', 6799) >>> 0);
        return completion;
    }

    // 외부 등록 대여 또는 내부 두 끝을 실제 소유 방식에 따라 반납한다.
    dispose() {
        if (this.#disposed) return;
        if (this.#effects.transport) this.transport.detachSession(); else { this.#internalLease?.detach(); this.#internal.dispose(); }
        this.#disposed = true;
    }
}
