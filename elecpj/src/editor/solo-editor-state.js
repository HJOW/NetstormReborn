// 실제 앱의 편집 State1/2 설치와 다음 Poll4를 같은 Native 분배기/Client 수명에 연결한다. 프레임 호출 위치는 플랫폼이 제공한다.
// 단독 편집(맵 열기·편집·저장·시나리오·Test Battle·메인 메뉴 복귀)만 맡으며 LAN 모듈을 import하지 않는다.
// 사용: new SoloEditorState(app, files, savedState, controls). 일반 요새·LAN·메타까지 쓰는 호스트는 netstorm-editor-state.js의 확장 클래스를 쓴다.
// 웹 판에서도 쓸 수 있게 NetstormEditorState에서 나눴다. 실행 순서는 나누기 전과 같다. (2027-01-01 E3088 WB-CMAP-1)
import { CampaignGameWorld } from '../../../webpj/www/core/campaign-game-world.js';
import { RawLocalMissionState, LocalMissionParentResult } from '../../../webpj/www/core/raw-local-mission-state.js';
import { cleanupNetstormStateWorld } from '../../../webpj/www/core/netstorm-state-world.js';
import { makeNetstormEditorClient } from './netstorm-editor-client.js';
import { makeNetstormEditorServices, makeNetstormEditorCheckpoint } from './netstorm-editor-install.js';
import { makeNetstormEditorUi } from './netstorm-editor-ui.js';
import { prepareNativeFortState } from './native-fort-state.js';
import { requestFortEdit, setPendingFortName } from './fort-selection.js';
import { NetstormEditorMaps } from './netstorm-editor-maps.js'; // 편집 맵을 nsmap으로 읽고 저장하는 저장소다. (2026-12-31 EL-NSMAP-2)
import { installNetstormEditorMainMenu, installNetstormEditorIntro, reinstallNetstormEditorPlayers } from './netstorm-editor-main-menu.js';
import { dispatchEditorSaveGoMain, snapshotCurrentMap } from './editor-save-go-main.js';
import { RawFileName } from '../../../webpj/www/core/raw-file-name.js';
import { deleteClientSavedState } from './client-saved-state-delete.js';
import { makeNetstormStartupUi } from './netstorm-startup-ui.js';
import { makeSessionBridgeEditor } from './session-bridge-editor.js';
import { finishNetstormEditorPrimarySelection } from './netstorm-editor-primary-selection.js';
import { setSessionObjectOwner, followSessionObjectOwner } from './session-object-owner.js';
import { ClientEditorIslandWindow } from './client-editor-island-window.js';
import { makeSessionEditorIslands } from './session-editor-islands.js';
import { dispatchEditorTestBattle } from './editor-test-battle.js';
import { makeNetstormEditorTestGuide, runNetstormEditorTestBattleStarting } from './netstorm-editor-test-battle.js';
import { runCampaignRequestFrame } from '../../../webpj/www/core/campaign-request-frame.js';
import { makeEditorBattleReturnSelection } from './editor-battle-return.js';
import { NetstormEditorScenarioUi } from './netstorm-editor-scenario-ui.js';
import { isExistingFortEntry } from './existing-fort-entry.js';
import { canOpenEditorFort } from './fort-edit-guard.js';
import { requestNetstormGuideFort, runNetstormPreparedGuideFortStarting } from './netstorm-guide-fort-request.js';
import { netstormNativeTitle } from './netstorm-native-title.js';
import { assertClientConnectionIdle } from './client-disposal-guard.js';

// 맵을 저장하지 못했을 때 화면을 바꾸지 않고 안내로 바꾸는 전용 오류다. message는 화면 언어의 설명이고 원래 원인은 cause로 보존한다.
class EditorScenarioPrepareError extends Error {}

// 같은 장기 앱과 workspace를 빌린다. 생성 시 파일/World/상태 요청을 만들지 않는다.
export class SoloEditorState {
    // 아래 필드는 확장 클래스(NetstormEditorState)가 함께 쓴다. 다른 코드는 공개 메서드만 쓴다. (2027-01-01 E3088 WB-CMAP-1)
    // 실제 앱·보호 파일·고정 사용자 reader·선택된 외부 UI/Guide 장치다.
    _app; _files; _savedState; _controls;
    // 다음 편집 설치에도 유지하는 전송/변환표/이름 고리와 같은 실제 Client 묶음이다.
    _editor = {}; _context; _devices; _state; _maps;
    // 현재 한 번의 checkpoint/UI·World 수명과 재진입/반납 관문이다.
    _active = null; _polling = false; _disposed = false;
    // 월드 없는 State3 후반이 직접 예약한 다음4만 같은 분배기가 확정한다.
    _mainMenuPending = false;
    // 원문의 현재 Fort 선택 모드이며 Test Battle 복귀 부모가2를 기록한다.
    _selection = { mode: 2 };

    // 앱 초기화 뒤 생성한다. 실제 State1/2·4에 필요한 현재 메타 Poll 필드만 같은 owner에서 조회한다.
    constructor(app, files, savedState, controls = {}) {
        this._app = app; this._maps = controls.maps ?? new NetstormEditorMaps(app, files); this._files = this._maps.files; this._savedState = savedState; // controls.maps는 이름 창·사용자 캠페인과 함께 쓰는 저장소다.
        this._controls = { ...controls, startup: { ...makeNetstormStartupUi(app), ...controls.startup } }; // 두 Native 부모가 같은 실제 번역/Html 장치를 빌리며 명시 주입은 보존한다.
        const { context, devices } = makeNetstormEditorClient(app, this._editor); this._context = context; this._devices = devices;
        const local = context.local, storage = context.storage;
        const globals = { player: context.gameplay.player, get metamap() { return storage.ownerMode.challenge; }, get metaRebuild() { return local.metaRebuild().value; }, get metaRefresh() { return local.metaRefresh().value; } };
        this._state = new RawLocalMissionState(local.state(), globals, { logState: (value) => console.info('State ' + value),
            parentState: (selected) => this._install(selected), invalidState: (value) => { throw new Error('편집 앱의 선택된 다른 Native State 미연결:' + value); } });
    }

    // 반납 뒤 같은 앱/Client를 다음 세대의 편집 owner로 사용하지 못하게 한다.
    _live() { if (this._disposed) throw new Error('반납한 앱 편집 State'); if(this._app._clientLocal!==this._context.local)throw new Error('교체한 앱 편집 State'); return this._app; }

    // 원문 pending/next 예약만 수행한다. 실제 파일 읽기/World 교체는 후속 Poll까지 지연한다.
    request(name) {
        const app = this._live(), encoded = new TextEncoder().encode(String(name) + '\0'), pending = app._clientFort.pendingBytes();
        // 기존 물리 이름 검사를 임시 버퍼에서 먼저 끝내고 거부 시 현재 pending/State를 보존한다.
        const checked = new Uint8Array(pending.length); setPendingFortName(checked, encoded, () => { throw new Error('편집 이름에 확장자를 넣을 수 없습니다'); });
        const value = new TextDecoder().decode(checked.subarray(0, checked.indexOf(0)));
        if (value && !this._maps.check(value)) return false; // 상태를 바꾸기 전에 nsmap을 열 수 있는지 본다. 손상되면 기존 맵을 대신 열지 않는다. (2026-12-31 EL-NSMAP-2)
        if (value && !canOpenEditorFort(value, { pathSpec: (selected) => app._gameData.pathSpec('SOLOSpec', selected), readFile: (file) => this._files.readMap(file), typeCount: app._surfaceStorage.types.length, mayEditMissions: app._gameData.getInt('mayEditMissions') })) {
            app._runScriptCommand({ name: 'Warning', argument: 'This fortress cannot be opened in the map editor.' }); return false;
        }
        app._clientFort.selectionMode().value=2; setPendingFortName(pending, encoded, () => { throw new Error('편집 이름에 확장자를 넣을 수 없습니다'); });
        this._requestEdit();
        return true;
    }

    // pending 기록 뒤 현재 Battle/State14 분기에서만 실제 파일을 다시 읽고 원문 State 비트/시각을 보존한다.
    _requestEdit() {
        const app = this._live(), context = this._context, state = context.local.state();
        let devices = null; // 원문 next1 기록 뒤 선택된 첫 하위에서만 실제 Battle/파일 장치를 검사한다.
        const selected = () => (devices ??= makeEditorBattleReturnSelection(app, this._files, this._editor.paths));
        const selection = this._controls.battleSelection ?? { currentFortPath: () => selected().currentFortPath(), loadFort: (...args) => selected().loadFort(...args), core: (slot) => selected().core(slot), gameSeconds: () => selected().gameSeconds(), ownedIslands: (owner) => selected().ownedIslands(owner), notify: (slot) => selected().notify(slot) };
        requestFortEdit({ set nextState(value) { state.next[0] = value; }, get inBattle() { return context.storage.ownerMode.battle; }, get currentState() { return state.phase[0]; },
            get owner() { return context.gameplay.player.battleOwner; }, get templateOwner() { return context.gameplay.player.templateOwner; } }, selection);
    }

    // 실제 State 부모가 Native 정리→같은 World→파일 전 HUD→checkpoint→후반 UI를 실행한다. 공통 State 확정은 분배기만 수행한다.
    _install(selected) {
        const app = this._live();
        if (selected !== 4) this._closeInputs(); // 같은 World보다 먼저 확장 쪽의 보류 입력/창 참조를 반납한다.
        if (selected !== 4) this._active?.islandUi?.close(); // 같은 Session을 반납하기 전에 창의 비소유 지도/이미지 참조를 정리한다.
        if (selected !== 4) this._active?.scenarioUi?.dispose(); // Scenario의 보류 문서/모달도 같은 World보다 먼저 반납한다.
        if (selected >= 39 && selected <= 42 && this._polling) {
            try { return installNetstormEditorIntro(app, this._context, this._devices, this._state, this._controls); }
            finally { if (this._active?.world !== app._campaignWorld) this._active = null; }
        }
        if (selected === 3 && this._polling) {
            const active = this._active; active?.install.dispose(); this._mainMenuPending = false;
            try {
                const result = installNetstormEditorMainMenu(app, this._context, this._devices, this._state, this._savedState, { ...this._controls,
                    installPreparedFort: () => this._installPreparedFort(false), editorPlayers: () => reinstallNetstormEditorPlayers(app, this._active) });
                this._mainMenuPending = this._context.local.state().next[0] === 4;
                return result;
            } finally { if (this._active?.world !== app._campaignWorld) this._active = null; this._maps.store.close(); } // 메인 메뉴에서는 열어 둔 편집 맵이 없다.
        }
        const other = this._installOther(selected); if (other) return other.result; // 일반 Fort(State6) 등 확장이 맡은 상태다.
        if ((selected !== 1 && selected !== 2) || !this._polling) throw new Error('편집 앱의 실제 State1/2 Poll 부모 계약');
        this._active?.install.dispose(); this._active = null; this._mainMenuPending = false;
        prepareNativeFortState(true, this._context, this._devices);
        return this._installPreparedFort(true);
    }

    // 이미 실행한 Native prefix/HUD를 반복하지 않고 같은 준비 Client의 파일·World·UI 꼬리만 설치한다.
    _installPreparedFort(prefixHud, battleOver = null) {
        const app = this._live(), selected = this._context.local.state().current[0], ordinary = !prefixHud || selected === 6;
        if (!this._polling || app._campaignWorld || !isExistingFortEntry(selected, ordinary)) throw new Error('준비된 Fort 설치의 실제 State1/2/6·빈 World 계약');
        this._active = null; if (ordinary) this._maps.store.close(); // 메인 메뉴와 멀티플레이 요새는 기존 `.fort`를 그대로 쓴다.
        const services = makeNetstormEditorServices(app, this._context, ordinary), configure = services.worldInstall.configureOwner; let owner;
        services.worldInstall.configureOwner = (current) => { configure(current); owner = current; };
        services.editorPrimarySelection = (control) => finishNetstormEditorPrimarySelection(app, owner, control); // 실제 설치된 같은 owner만 후속 포인터 입력 시 빌린다.
        const world = new CampaignGameWorld(app._gameAssets, app._gameData.files, { sections: [] }, app._clientFort.pending(), services, { x: app._layout.logicalWidth, y: app._layout.logicalHeight });
        app._campaignWorld = world; app._campaignWorldMissionToken = 0; this._context.gameplay.bindRuntimeOwner(world.session(), world); this._worldBound(world, owner);
        const install = makeNetstormEditorCheckpoint(app, owner, services.worldInstall.state, this._files, { ...this._controls, editor: this._editor, savedState: this._savedState,
            openMap: () => { if (app._clientGameplay.world.editor) this._maps.store.open(app._clientFort.current()); }, // 설치 중인 이름의 nsmap이나 기존 맵을 연다. 파일은 만들지 않는다.
            requestMission: this._controls.requestMission ?? ((session) => requestNetstormGuideFort(app, this._active, session)) });
        const ui = makeNetstormEditorUi(app, owner, install.checkpoint); this._active = { world, owner, install, ui };
        if (prefixHud) ui.preparePrefix();
        if (!install.install()) return LocalMissionParentResult.ReturnWithoutCommit;
        if (app._clientGameplay.world.editor) {
            try { this._maps.store.finishOpening(); } // 새 맵만 이때 파일이 생긴다. 기존 맵은 저장할 때까지 파일을 만들지 않는다.
            catch (error) { this._maps.show(this._maps.errorText(this._maps.store.name, error)); }
        }
        ui.prepare(() => {}, battleOver); return LocalMissionParentResult.Commit;
    }

    // Save as는 지금 게시한 같은 편집 Session/정상 checkpoint만 빌린다. 다른 World의 저장 장치를 재사용하지 않는다.
    _editable() {
        const app = this._live(), active = this._active;
        if (!active || active.world !== app._campaignWorld || !app._clientGameplay.world.editor || !active.install.checkpoint.state.ready || !active.world.session().loaded) throw new Error('Save as의 같은 실제 편집 World 수명 누락');
        return active;
    }

    // 확인 시점의 실제 현재 Template owner 헤더20BYTE다. 다른 슬롯이나 manager를 합성하지 않는다.
    fortNameHeader() {
        const active = this._editable(), owner = this._app._clientGameplay.player.templateOwner, headers = active.owner.templateStorage.headers();
        if (!Number.isInteger(owner) || owner < 0 || owner >= 9 || headers.length < (owner + 1) * 20) throw new RangeError('Save as의 실제 Template 헤더 범위');
        return headers.subarray(owner * 20, (owner + 1) * 20);
    }

    // 새 이름의 nsmap을 만들고 원래 맵은 그대로 둔다. 저장하지 않은 시나리오도 함께 담는다. 실패하면 화면 언어의 설명을 던져 이름 창이 보이게 한다.
    saveAs(name) {
        const active = this._editable(), current = this._app._clientFort.current();
        const store = this._maps.store, ui = active.scenarioUi, pending = ui?.map() === current ? ui.document() : null;
        try { store.saveAs(name, pending, () => active.install.names.set(name)); } catch (error) { throw new EditorScenarioPrepareError(this._maps.errorText(name, error), { cause: error }); }
        ui?.close(true);
    }

    // 미뤄 둔 맵 저장 알림을 지금 화면에 보인다. 이름 창이 닫힌 뒤에 부른다.
    flushMapNotice() { this._live(); this._maps.flush(); }

    // 저장이 끝난 뒤에만 다음3을 예약한다. 저장하지 못하면 이유를 알리고 편집 화면에 남아 고친 내용을 잃지 않는다. 다른 알림은 메인 메뉴가 열린 뒤에 보인다.
    saveGoMain(event) {
        this._editable();
        try { return dispatchEditorSaveGoMain(event, this._context.local.state().next, () => this._saveMap()); }
        catch (error) { if (!(error instanceof EditorScenarioPrepareError)) throw error; this._maps.show(error.message); return true; }
    }

    // 지금 지도를 받아 둔 뒤 보류한 시나리오와 함께 nsmap 한 파일로 쓴다. 저장하지 못하면 EditorScenarioPrepareError를 던진다. 지도 snapshot 자체의 오류는 상위 진단에 남긴다. (2026-12-31 EL-NSMAP-2)
    _saveMap() {
        this._snapshotCurrentMap(); const store = this._maps.store, ui = this._active.scenarioUi;
        try { store.throwFailure(); if (ui?.map() === store.name && ui.dirty()) ui.save(); else store.save(); }
        catch (error) { throw new EditorScenarioPrepareError(this._maps.errorText(store.active ? store.name : '', error), { cause: error }); }
    }

    // 저장/테스트 시작의 같은 manager 관문과 독립 Battle/Fort snapshot을 공유한다.
    _snapshotCurrentMap() {
        const active = this._editable(), context = this._context, owner = active.owner;
        return snapshotCurrentMap({ owner: () => context.gameplay.player.templateOwner,
            manager: (slot) => { const bytes = owner.templateStorage.headers(); if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('현재 맵 저장의 Template9 범위'); return new DataView(bytes.buffer, bytes.byteOffset + slot * 20, 20).getUint32(0, true); },
            battle: () => context.storage.ownerMode.battle, fort: () => context.storage.ownerMode.fort }, { battle: (slot) => owner.snapshotBattle(slot), fort: (slot) => owner.snapshotFort(slot) });
    }

    // 실제 메뉴 명령을 원문 저장→Guide 공장→mode1 순서로 수행한다. 월드 교체는 다음 State7 Poll까지 지연한다.
    testBattle(event) {
        const app = this._live();
        try { return dispatchEditorTestBattle(event, this._selection, {
            snapshot: () => this._saveMap(), // 지도와 시나리오를 저장한 뒤에만 Guide를 바꾼다.
            currentFortName: () => app._clientFort.currentBytes(), guide: makeNetstormEditorTestGuide(app, () => this._maps.store.testReader()),
            pending: (name) => setPendingFortName(app._clientFort.pendingBytes(), name, () => { throw new Error('편집 복귀 이름의 확장자 진단'); }), requestEdit: () => this._requestEdit(),
        }); } catch (error) {
            if (!(error instanceof EditorScenarioPrepareError)) throw error;
            this._maps.show(error.message); return true;
        }
    }

    // 새 Guide의 First/Init 동안에는 아직 남아 있는 Editor 입력을 보류한다. 실제 Tutorial 입력은 새 전투 설치 뒤 준비된다.
    testBattleStarting() {
        const app = this._live(), current = app._clientGuide?.current();
        return Boolean(this._active?.world === app._campaignWorld && app._clientGameplay.world.editor && current?.runtime.mode64 === 1 && !current.runtime.tutorial);
    }

    // 입력 부모가 누름을 선택한 뒤 같은 Client 고리와 고정 파일만 사용한다. Session·다음 State는 만들지 않는다.
    // 자연 Client가 있으면 Native/기록 삭제 거래로 묶고 없으면 원래 직접 삭제를 유지한다. (2026-12-09 WB04-E1870: EL-9e2c3d)
    deleteSavedState() {
        this._live(); const fileNames = this._editor.fileNames ??= new RawFileName();
        let network = null;
        try { network = this._app.platform.extensions.invoke('network.client', () => null, this._app); } catch { void 0; }
        if (network) return network.deleteSavedStateCheckpoint(fileNames, this._savedState);
        return deleteClientSavedState(fileNames, this._savedState, { retireRecovery: () => this._app._campaignWorld?.session().retireRecovery() });
    }

    // 같은 실제 편집 Session의 풀/프레임/공유 난수와 NotifySurface/+88만 빌려 전체 품질을 바꾼다. 파일 저장/재설치를 추가하지 않는다.
    setAllBridgeQuality(quality) {
        const { owner } = this._editable();
        if (!Number.isInteger(quality) || quality < 0 || quality > 0xffffffff) throw new RangeError('편집 다리 품질의 DWORD 범위');
        makeSessionBridgeEditor(owner).setAll(quality);
    }

    // 우클릭 메뉴가 보관한 y=SID와 고정 품질을 같은 실제421f20 부모에 넘긴다. 선택 SID로 바꾸거나 파일을 저장하지 않는다.
    setBridgeQuality(sid, quality) {
        const { owner } = this._editable(); makeSessionBridgeEditor(owner).setOne(owner.globals.editor, sid, quality);
    }

    // 일반 SetOwner 부모가 보관한 SID/전체 owner 인자를 같은 실제 가상 변경에 넘긴다.
    setObjectOwner(sid, target) { setSessionObjectOwner(this._editable().owner, sid, target); }

    // 가상 변경 뒤 같은 현재 객체의 실제 owner/Core만 따른다. 선택된 SID를 다시 읽어 바꾸지 않는다.
    followObjectOwner(sid) { followSessionObjectOwner(this._editable().owner, sid); }

    // Add Island의 누름이 선택한 같은 설치 owner에 전용 실제 창을 지연 생성한다.
    openIslandWindow() {
        const active = this._editable(), app = this._app;
        active.islandUi ??= new ClientEditorIslandWindow(app, active.owner, { drop: (preview, record) => makeSessionEditorIslands(active.owner).drop(preview, record), camera: (x, y) => active.world.centerCamera(x, y),
            revision: () => { const revision = app._clientGameplay.mapRevision(); revision.value = (revision.value + 1) >>> 0; } });
        return active.islandUi.open();
    }

    // 포인터 폴링은 현재 열린 창의 Motion만 전달하며 새 Session이나 창을 만들지 않는다.
    moveIslandPointer(x, y) { this._active?.islandUi?.motion(x, y); }

    // 실제 Scenario 명령에서만 현재 설치 owner의 페이지/입력 수명을 지연 생성한다.
    scenarioEvent(event) {
        const active = this._editable(); active.scenarioUi ??= new NetstormEditorScenarioUi(this._app, this._maps, () => this._editable(), () => this._saveMap()); return active.scenarioUi.event(event);
    }

    // 열린 Scenario만 같은 큐를 모달 우선순위로 분배하며 닫힌 경우 원래 World 입력에 남긴다.
    scenarioFrame() { return this._active?.scenarioUi?.frame() ?? false; }

    // 실제 창 검사에 열린 시나리오 메뉴의 행 글자나 label 행의 화면 좌표를 준다. 게임 동작은 쓰지 않는다. (2026-12-31 EL-NSMAP-4)
    scenarioView(label = null) { const ui = this._active?.scenarioUi; return label === null ? ui?.labels() ?? [] : ui?.controlPoint(label) ?? null; }

    // 실제 진단/IME 경계는 같은 현재 모달의 토큰만 읽는다.
    scenarioDialog() { return this._active?.scenarioUi?.current() ?? 0; }

    // 실제 메뉴/Fort 전환이 선택됐을 때만 마지막 MOD 사건을 기다린다. 같은 World/Native 요청을 보존한 뒤 기존 Poll을 재개한다.
    _endBeforeStatePoll(next) {
        const app = this._live(), local = app._clientLocal, state = local.state(), world = app._campaignWorld, mods = app._mods;
        const names = ['old', 'phase', 'immediate', 'current', 'next'], blocks = names.map(name => state[name]), pending = mods?.end('leave');
        if (!pending) return null;
        this._polling = true;
        return Promise.resolve(pending).then(() => {
            if (this._disposed || app._clientLocal !== local || local !== this._context.local || app._campaignWorld !== world || app._mods !== mods || mods.disposed || local.state() !== state || state.next[0] !== next || names.some((name, index) => state[name] !== blocks[index])) throw new Error('MOD 이탈 완료 뒤 World/Client/State 소유자 교체');
            if (world) void world.session().loaded;
            this._polling = false; return this.poll(); // 실제 종료 작업이 없어졌으므로 다음 호출은 원래 동기 Native 부모를 실행한다.
        }).finally(() => { this._polling = false; });
    }

    // 주 루프의 State Poll 위치에서만 호출한다. 미션 Login/다른 상태와 수신 callback 재진입은 기존 소비자에게 남긴다.
    poll() {
        const app = this._live(), next = this._context.local.state().next[0];
        if (this._polling) throw new Error('앱 편집 State Poll 재진입');
        const first = this._pollBefore(next); if (first) return first.result; // 확장이 먼저 맡는 상태다.
        if (next === 7 && this._active?.world === app._campaignWorld && (this._active.guideRequest || app._clientGuide?.current()?.runtime.mode64 === 1)) {
            if (app._campaignWorld.session().connectionCallbackActive()) return false;
            this._polling = true;
            try {
                return runCampaignRequestFrame(app._clientGuide, () => {}, (request) => {
                    const active = this._active; // 부분 Fort 요청과 기존 Test Battle의 같은 이전 수명을 구별한다.
                    active.islandUi?.close(); active.scenarioUi?.dispose(); active.install.dispose();
                    try { if (active.guideRequest) runNetstormPreparedGuideFortStarting(app, request, active); else runNetstormEditorTestBattleStarting(app, request); }
                    finally { if (this._active?.world !== app._campaignWorld) this._active = null; }
                });
            } finally { this._polling = false; }
        }
        const last = this._pollAfter(next); if (last) return last.result; // Test Battle 다음에 확장이 맡는 상태다.
        if (next !== 1 && next !== 2 && !this._ownsState(next) && !(next >= 39 && next <= 42) && !(next === 3 && (this._mainMenuPending || this._active?.world === app._campaignWorld)) && !(next === 4 && (this._mainMenuPending || this._active?.world === app._campaignWorld))) return false;
        if (app._campaignWorld?.session().connectionCallbackActive()) return false;
        const ending = next === 4 ? null : this._endBeforeStatePoll(next); if (ending) return ending; // State4는 같은 World의 UI 마무리이므로 현재 VM을 종료하지 않는다.
        this._polling = true;
        try {
            this._state.poll();
            if (next === 4) { this._mainMenuPending = false; this._maps.flush(); this._menuOpened(); }
            const active = this._active; // State3 continuation이 실제 current1/2로 바뀌어 확정된 경우도 같은 UI 공개를 이어 받는다.
            if (active?.world === app._campaignWorld && active?.install.checkpoint.state.ready && active.ui.state.tailReady && !active.ui.state.committed) { active.ui.complete(); if (app._clientGameplay.world.editor) this._maps.flush(); } // Test Battle을 시작하며 저장한 맵의 알림은 편집 화면으로 돌아온 뒤에 보인다.
            return true;
        } finally { this._polling = false; }
    }

    // UI/World를 닫기 전 실제 Poll·World callback·Native 연결표 대여만 검사한다.
    assertCanDispose() {
        if(this._disposed)return;const app=this._live();
        if(this._polling||this._busy()||app._campaignWorld?.session().connectionCallbackActive())throw new Error('앱 편집 State callback 실행 중 반납');
        assertClientConnectionIdle(this._context.connections);
    }

    // 명시 종료 시 자신이 게시한 실제 World만 전체 정리하고 자체 파일 조회/전송 수명을 반납한다.
    dispose() {
        if (this._disposed) return; this.assertCanDispose(); const app = this._live();
        netstormNativeTitle(app)?.dispose(); this._disposeInputs(); // 같은 World/Root를 반납하기 전에 확장 쪽의 모달과 창을 먼저 정리한다.
        this._active?.islandUi?.close();
        this._active?.scenarioUi?.dispose();
        if (this._active?.world === app._campaignWorld) cleanupNetstormStateWorld(app, 0);
        this._disposeOtherWorld(); // 편집이 게시하지 않은 World는 확장이 정리한다.
        this._active?.install.dispose(); this._active = null; this._disposeOwners(); this._editor.transport?.closeListener(); this._disposed = true;
    }

    // ---- 아래는 확장 클래스가 바꾸는 갈고리다. 단독 편집에서는 아무 일도 하지 않는다. 부르는 자리와 순서가 계약이다. (2027-01-01 E3088 WB-CMAP-1) ----
    // State를 바꾸기 전에 확장의 보류 입력과 창을 닫는다.
    _closeInputs() {}
    // 편집이 모르는 State의 설치다. 맡으면 { result: 분배기 결과 }를, 아니면 null을 준다. 결과가 undefined여도 맡은 것이다.
    _installOther(_selected) { return null; }
    // 게시한 World와 owner를 알린다. 파일을 읽기 전이다.
    _worldBound(_world, _owner) {}
    // Poll의 처음과 Test Battle 판정 뒤에 확장이 맡을 상태다. 맡으면 { result: Poll 결과 }를, 아니면 null을 준다.
    _pollBefore(_next) { return null; }
    _pollAfter(_next) { return null; }
    // 편집 밖의 State 번호를 같은 분배기가 처리할지다.
    _ownsState(_next) { return false; }
    // 메인 메뉴를 공개하고 맵 알림을 보인 뒤다.
    _menuOpened() {}
    // 반납을 미뤄야 하는 확장 쪽 작업이 있는지다.
    _busy() { return false; }
    // 최종 반납의 세 자리다: 창과 입력, 편집이 게시하지 않은 World, 남은 소유자.
    _disposeInputs() {}
    _disposeOtherWorld() {}
    _disposeOwners() {}
}
