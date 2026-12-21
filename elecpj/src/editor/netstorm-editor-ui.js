// 실제 앱의 입력·커서·팔레트·HUD를 정상 checkpoint/State 공개 부모에 연결한다. 미션 Login/Guide Ready를 합성하지 않는다.
import { bindCampaignUserInputServices } from '../../../webpj/www/core/campaign-user-input-services.js';
import { CampaignUserInput } from '../../../webpj/www/core/campaign-user-input.js';
import { makeCampaignCursorClientEffects } from '../../../webpj/www/core/campaign-cursor-client-effects.js';
import { traceClientObject } from '../../../webpj/www/core/client-diagnostics.js';
import { makeSessionEditorInstallUi } from './session-editor-install-ui.js';
import { withSessionEditorPrefixUi } from './session-editor-prefix-ui.js';
import { followSessionObjectOwner } from './session-object-owner.js';
import { takeSessionEditorObject } from './session-cursor-object-pickup.js';
import { makeNetstormFortMusic } from './netstorm-fort-music.js';

// 같은 실제 편집 World/HUD에서 일반 플레이와 같은 사제·Factory·공통 메뉴 분배를 사용한다.
export function openNetstormEditorObjectMenu(app, world, sid, event) {
    if (app._campaignWorld !== world || !app._campaignProduction?.worldBound) throw new Error('편집 객체 메뉴의 같은 실제 World/HUD 수명 누락');
    const ui = app._campaignProduction.ui; // 현재 TYPE의 가상 표 판독과 명령은 기존 Session 처리기가 맡는다.
    return ui.openPriest(sid, event) || ui.openFactory(sid, event) || ui.openObject(sid, event);
}

// 같은 앱/World의 원래 선택·강조·운반 입력을 한 번 만든다. owner는 Editor 전용 경로에서만 사용한다.
export function bindNetstormWorldInput(app, world, owner) {
    if (app._campaignUserInput) throw new Error('편집 앱 입력의 새 수명 계약');
    const missing = (name) => { throw new Error('편집 입력의 선택된 실제 ' + name + ' 미연결'); };
    const selectCursor = (number) => { app._campaignCursor = number >>> 0; app._applyCursor(); };
    const client = { paused: () => app._gameClock.paused(), traceObject: (sid) => {
        if (!app._clientTrace) throw new Error('편집 선택의 실제 객체 진단 수명 미연결');
        traceClientObject({ surfaceStorage: () => app._surfaceStorage, gameplayGlobals: () => app._clientGameplay }, app._clientTrace, sid);
    }, drawNativePathMarker: () => missing('경로 진단 표시'), presentNativeCursorClear: () => missing('커서 즉시 출력') };
    bindCampaignUserInputServices(client, world, selectCursor, (section) => app._openTell(section));
    app._campaignUserInput = new CampaignUserInput(world, app._gameData, { paused: () => app._gameClock.paused(), queue: app._clientInputQueue, cameraKey: (dx, dy) => app._campaignCameraDevice().requestKeyDelta(dx, dy),
        editorObjectMenu: (sid, event) => {
            if (app._campaignWorld !== world) throw new Error('편집 우클릭의 같은 실제 World 수명 누락');
            // cpppj PrepareEditorObjectMenu와 같이 이동 강조 없이 선택하고 선택 결과와 무관하게 원래 클릭 SID의 소유자를 따른다.
            world.select(sid, 0); if (world.session().editor()) followSessionObjectOwner(owner, sid);
            return openNetstormEditorObjectMenu(app, world, sid, event);
        }, editorTakeObject: (event) => {
            if (app._campaignWorld !== world) throw new Error('편집 객체 취득의 같은 실제 World 수명 누락');
            const picked = world.pick(event.x, event.y, 0); // 원문 모드1은 Control/특수 선택과 무관하게 force0으로 판독한다.
            if (picked) {
                takeSessionEditorObject(owner, picked, 0);
                if (app._clientSoundPlayer) app._clientSoundPlayer.play(app._clientSoundNames.lookup('selectTab.wav'), 0, 0, 0, 0, 0);
            }
            world.highlight(0); // 빈 위치도 강조를 해제하며 기존 선택을 새 Select로 바꾸지 않는다.
        } });
}

// 같은 실제 Gump/화면/Root 커서 효과만 연결한다. 클릭/전송 등 게임 행동은 실제 입력 시점까지 실행하지 않는다.
export function bindNetstormWorldCursor(app, world, complete = true) {
    const session = world.session(), cursor = session.cursor(), gump = app._clientGump;
    const forms = session.gumpFormHost(); // State7 표시 준비와 Ready 완료는 같은 실제 Form 호스트를 공유한다.
    if (!gump.formHost()) gump.setFormHost(forms);
    else if (gump.formHost() !== forms) throw new Error('World 커서의 다른 실제 Gump Form 호스트');
    const client = { getRenderer: () => app._clientRenderer, fonts: () => app._resources.fonts, translate: (text) => app._resources.translate(text), poll: (code) => app._clientInputPoll.poll(code),
        getCursor: () => ({ set: (number) => { app._campaignCursor = number >>> 0; app._applyCursor(); } }) };
    const node = (token) => { const current = gump.node(token); if (!current) throw new Error('편집 커서의 실제 Gump 토큰 미연결'); return current; };
    const controls = { pickGump: (point) => gump.events().pickTopLevel(point), dispatchGump: (token, ...args) => gump.events().dispatch(token, ...args), gumpParentSid: (token) => node(token).object,
        handleGump: (token, ...args) => gump.handle(token, ...args), requestClosePopups: () => app._closeCampaignPopups(), menus: () => app._campaignProduction?.ui ?? null };
    const effects = makeCampaignCursorClientEffects(client, controls);
    if (complete) { // 일반 State7의 초기 표시 결선은 게임 송신/선택을 아직 공개하지 않는다.
        effects.lifecycle.highlight = (mode) => world.highlight(mode); effects.send = (target, packet) => session.sendLocalPacket(target | 0, packet);
        effects.drop.refresh = (sid, force, move) => { if (force || move !== 1) throw new Error('편집 커서 선택 갱신 인자 오류'); world.select(sid); };
    }
    cursor.setEffects(effects); cursor.display.setExternal((token) => node(token).depth, null); cursor.display.setText(app._resources.fonts, (text) => app._resources.translate(text));
}

// 기존 Native HUD의 실제 생산 유지/World 도킹을 완료 공개 뒤 연결한다. 새 패널/Root를 중복 생성하지 않는다.
export function bindNetstormWorldProduction(app, world, { synchronize = true } = {}) {
    const session = world.session(), production = app._campaignProduction, globals = app._clientProductionGlobals;
    if (!production?.ui || !globals || production.maintenance || production.worldBound) throw new Error('편집 생산 UI의 같은 새 HUD/유지 수명 계약');
    globals.bridgeType = app._surfaceStorage.links.bridgeType; if (synchronize) session.synchronizeProductionContents(); production.session = session;
    production.maintenance = session.makeProductionMaintenance(globals, production.panel, () => app._gameClock.wallSeconds(), (mask) => { production.ui.refresh(mask); app._clientRenderer.invalidateAll(); });
    app._prepareCampaignProductionUi();
}

// 실제 checkpoint는 같은 앱의 게시 World에 속해야 한다. prepare는 Native State 부모 안에서, complete는 그 공통 ret 뒤 호출한다.
export function makeNetstormEditorUi(app, owner, checkpoint) {
    const world = app._campaignWorld, session = world?.session(), previousDialog = app._mainMenu?.dialog ?? null; // 파일 읽기 전에 존재하던 목록만 완료 시 반납한다. 새 startup 질문은 같은 창 수명을 유지한다.
    if (!world || owner.gameplayGlobals !== app._clientGameplay || session.world() !== owner.world || owner.localStateGlobals !== app._clientLocal) throw new Error('편집 앱 UI의 같은 실제 게시 World/Client 계약');
    const ui = makeSessionEditorInstallUi(owner, checkpoint);
    const music = makeNetstormFortMusic(app); // Fort UI는 전투 시작 난수를 소비하지 않는 같은 Client 메뉴 감독을 빌린다.
    app._campaignProduction.ui.routeHudModeCommands(true); // 준비된 Native HUD만 파일 전/후 명령 분배를 사용한다.
    return {
        state: ui.state,
        // 파일/Template 설치 전에 현재 명령으로 Native HUD1을 분배하고 같은 Deck의 생산 동기화만 허용한다.
        preparePrefix: () => withSessionEditorPrefixUi(owner, checkpoint, () => app._clientGump.input().route(app._clientLocal.hudModeCommand().value, 1, 0, true)),
        prepare: (additional = () => {}, battleOver = null) => ui.prepare(app._clientLocal, app._clientInputQueue, {
            hud: (command) => app._clientGump.input().route(command, 1, 0, true), wallSeconds: () => app._gameClock.wallSeconds(),
            requestMusic: (name) => { music.request(name); music.restore(); },
            fortPalette: () => app._changeClientFortPalette(app._gameData.pathSpec('fortPal')), islandCount: () => owner.islands.count, battleOver, // 일반 State6만 선택하는 실제 결과/옵션 후반이다.
        }, () => {
            bindNetstormWorldInput(app, world, owner); bindNetstormWorldCursor(app, world);
            // 원본처럼 첫 World HUD 도킹을 Fort tail의 현재 mode 명령보다 먼저 실행한다. 생산·Player UI 대여는 State 확정 뒤에 유지한다.
            const hud = app._campaignProduction?.hud; if (!hud) throw new Error('Fort 설치의 실제 HUD 누락');
            hud.dockForWorld(); world.resize(app._layout.logicalWidth, app._layout.logicalHeight); additional();
        }),
        complete: () => {
            world.completeDeferredInstallation(() => ui.commit(app._clientLocal));
            bindNetstormWorldProduction(app, world);
            if ((app._mainMenu?.dialog ?? null) === previousDialog) app._mainMenu?.setDialog(null);
            app._displayDirty = true;
        },
    };
}
