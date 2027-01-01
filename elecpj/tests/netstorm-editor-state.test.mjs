// 실제 앱/보호 파일의 State1/4 분배와 같은 World 전체 설치/교체를 검사한다. 창/프레임 루프를 시작하지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { editorFileIpcScene } from './editor-files-ipc-support.mjs';
import { NetstormEditorState } from '../src/editor/netstorm-editor-state.js';
import { createEditorExtensions, SET_ALL_BRIDGE, SET_BRIDGE_CRACKED, SET_BRIDGE_NORMAL, SET_BRIDGE_HARD } from '../src/platform/editor-runtime.js';
import { SAVE_GO_MAIN } from '../../webpj/www/editor/editor-save-go-main.js';
import { DELETE_SAVED_STATE } from '../../webpj/www/editor/saved-state-delete-command.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { createGamePlatform } from '../../webpj/www/platform/game-platform.js';
import { createElectronPlatform } from '../src/platform/game-platform.js'; // 실제 네트워크/편집 Poll 합성 경로를 함께 검사한다.
import { savedStateImage } from './saved-state-read-support.mjs';
import { SET_OBJECT_OWNER_COMMAND } from '../../webpj/www/core/object-owner-commands.js';
import { TYPE_LOAD_ORDER } from '../../webpj/www/assets/type-table.js';
import { MemoryColorMapFiles } from '../../webpj/www/core/color-map-files.js';
import { openNetstormEditorObjectMenu } from '../../webpj/www/editor/netstorm-editor-ui.js';
import { ADD_ISLAND_COMMAND } from '../../webpj/www/editor/editor-island-dialog.js';
import { EditorIslandWindowNode } from '../../webpj/www/editor/client-editor-island-window.js';
import { EDITOR_TEST_BATTLE } from '../../webpj/www/editor/editor-test-battle.js';

// 고정 사용자 파일은 실제 main 장치를 사용한다. 이 모듈은 Electron 창을 열지 않는다.
const { SavedStateFile } = createRequire(import.meta.url)('../main/saved-state-file.js');

// 실제 메뉴 버튼의 외부 DOM 부착/반납만 제공한다. Gump/World/게임 입력은 앱 본문을 사용한다.
function scene(t, makePlatform = null) {
    const io = editorFileIpcScene(t), savedState = new SavedStateFile(io.metadataRoot); t.after(() => savedState.dispose());
    const platform = makePlatform?.(io, savedState), native = netstormEditorClientScene(t, platform ? { platform } : {}), { app } = native, buttons = [];
    Object.assign(app._layout, { left: 0, top: 0, cssWidth: 1280, cssHeight: 720 }); app._root.clientWidth = 1280;
    app._root.ownerDocument.createElement = (tag) => {
        assert.equal(tag, 'button'); const button = { style: {}, setAttribute: () => {}, addEventListener: () => {}, removeEventListener: () => {}, getBoundingClientRect: () => ({ width: 70 }), remove: () => { const at = buttons.indexOf(button); if (at >= 0) buttons.splice(at, 1); } }; return button;
    };
    app._root.appendChild = (button) => buttons.push(button);
    app._gameData.set('startupStateCheck', 0); app._gameData.set('registeredSubId', 12345); app._gameData.set('newFort', 'Default'); app._clientLocal.state().phase[0] = 3;
    const state = new NetstormEditorState(app, io.files, savedState);
    return { ...io, ...native, buttons, savedState, state, platform };
}

test('실제 Electron 합성은 비활성 네트워크가 편집 Poll을 덮지 않고 같은 파일/Client에 World를 설치한다',(t)=>{
    // 이 검사에서 선택하지 않은 네트워크/OS 장치는 빈 성공을 반환하지 않는다.
    const unused=()=>{throw new Error('선택하지 않은 합성 호스트 장치');};
    // Client 전역은 제품처럼 플랫폼 확장을 설치한 뒤 초기화한다.
    const s=scene(t,(io,savedState)=>({...createElectronPlatform({...io.host,screenMode:undefined,savedState,storage:{getItem:unused,setItem:unused,removeItem:unused},resetAll:unused,quit:unused,display:{read:()=>({width:1280,height:720}),apply:unused},lan:{open:unused},rootServers:{load:unused,save:unused},packetRecord:{open:unused,write:unused,close:unused}}),createColorMapFiles:()=>new MemoryColorMapFiles()})),app=s.app,connections=app._clientConnections,platform=s.platform;
    try {
        platform.extensions['editor.command'](app,{name:'ReadFort',argument:'TEST01'});
        assert.equal(platform.extensions['state.poll'](app),true);assert.equal(platform.extensions['state.poll'](app),true);
        assert.equal(app._campaignWorld.session().loaded,true);assert.equal(app._clientConnections,connections);assert.equal(app._clientLocal.state().phase[0],4);
    }finally{platform.extensions['client.dispose'](app);}
});

test('제품 Test Battle은 같은 편집 snapshot 뒤 사용자 Guide를 만들고 다음 State7에서만 World를 교체한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const previous = app._campaignWorld, queue = app._clientInputQueue;
        assert.equal(app._clientGuide.current(), null);
        queue.push((EDITOR_TEST_BATTLE | InputCode.release) >>> 0, 0, 0); app._runCampaignInputFrame(); assert.equal(app._clientGuide.current(), null); assert.equal(app._campaignWorld, previous);
        queue.pushCommand(EDITOR_TEST_BATTLE, 0, 0); app._runCampaignInputFrame();
        const current = app._clientGuide.current(); assert.ok(current); assert.equal(current.runtime.mode64, 1); assert.equal(current.script.name, 'TEST01'); assert.equal(current.script.missionType(), 'Tutorial'); assert.ok(current.script.fileSource()); assert.equal(app._campaignWorld, previous); assert.equal(previous.session().loaded, true); assert.equal(extensions['input.frame'](app), true);
        app._clientGuide.run(); assert.equal(app._clientLocal.state().next[0], 0); // 원문 First는 단계0의 advance 표식만 쓰고 다음 프레임에 Init한다.
        app._clientGuide.run(); assert.equal(app._clientLocal.state().next[0], 7); assert.equal(app._campaignWorld, previous); assert.ok(app._clientGuide.pending().pending());
        assert.equal(extensions['state.poll'](app), true); assert.notEqual(app._campaignWorld, previous); assert.equal(app._clientGuide.current().runtime, current.runtime); assert.equal(app._clientGuide.current().script, current.script); assert.equal(app._clientGameplay.world.editor, 0); assert.equal(app._campaignWorld.connecting, true); assert.equal(app._clientGuide.fortRequest().consumed, true);
    } finally { app._clientGuide.close(); app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 Test Battle 복귀는 현재 Fort를 재읽고 Guide 반납·next1 뒤 같은 맵의 새 Editor를 설치한다', async (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        app._clientInputQueue.pushCommand(EDITOR_TEST_BATTLE, 0, 0); app._runCampaignInputFrame(); app._clientGuide.run(); app._clientGuide.run(); extensions['state.poll'](app);
        const battle = app._campaignWorld, session = battle.session();
        for (let frame = 0; frame < 128 && !session.localConnectionReady(); frame++) { // 실제 시계/로컬 로그인/패킷/State만 진행하며 완료 표식은 주입하지 않는다.
            app._gameClock.captureFrame(); session.pollLocalConnectionState(); session.pumpLocalConnection(); await new Promise((resolve) => setTimeout(resolve, 4));
        }
        assert.equal(session.localConnectionReady(), true); assert.equal(session.loaded, true); assert.equal(app._clientLocal.state().phase[0], 14);
        app._prepareCampaignMissionStart(); app._prepareCampaignUserInput(); app._prepareCampaignCursor(); app._prepareCampaignTutorial(); battle.completeLocalConnection(); app._prepareCampaignProduction(); app._prepareCampaignProductionUi();
        const stored = s.files.peek('d/TEST01.nsmap'), action = extensions['input.command'](app, { code: EDITOR_TEST_BATTLE, x: 0, y: 1 }); assert.equal(typeof action, 'function'); action();
        assert.equal(app._clientGuide.current(), null); assert.equal(app._clientFort.pending(), 'TEST01'); assert.equal(app._clientLocal.state().next[0], 1); assert.equal(app._campaignWorld, battle);
        assert.equal(extensions['state.poll'](app), true); assert.notEqual(app._campaignWorld, battle); assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._clientGameplay.world.editor, 1); assert.equal(app._clientFort.current(), 'TEST01'); assert.equal(extensions['state.poll'](app), true); assert.equal(app._clientLocal.state().phase[0], 4); assert.ok(stored); assert.deepEqual(s.files.peek('d/TEST01.nsmap'), stored); // Test Battle을 시작할 때 저장한 파일이 돌아온 뒤에도 그대로다.
    } finally {
        app._clientGuide.close();
        if (app._campaignWorld && !app._campaignUserInput) { app._campaignWorld.dispose(); app._campaignWorld = null; } // 연결 준비 중 실패도 미설치 입력 장치로 원래 오류를 덮지 않고 실제 Session을 반납한다.
        else app._releaseCampaignWorld();
        s.state.dispose();
    }
});

// 같은 고정 사용자 장치가 정한 시험 checkpoint만 작성한다. 설치 자료나 실제 사용자의 Saves는 건드리지 않는다.
function writeCheckpoint(s, text = '시험 checkpoint') { const file = s.savedState.path(); fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, text); return file; }

// 같은 실제 시계의90초 전 기록을 시험 전용 사용자 파일에 작성한다. Native 상태나 reader 결과를 대체하지 않는다.
function writeRecentCheckpoint(s) { return writeCheckpoint(s, savedStateImage(0, 2, 0, ((Math.floor(s.app._gameClock.wallSeconds()) - 90) | 0) || 1)); }

test('실제 Add Island 명령은 같은 Session의 지도와21개 후보·일곱 자식을 열고 Done 뒤 반납한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, root = app._clientGump, count = root.createState().count, pool = world.session().core().pool.bytes(), saved = s.files.work.read('d/TEST01.fort');
        app._clientInputQueue.push((ADD_ISLAND_COMMAND | InputCode.release) >>> 0, 0, 0); app._runCampaignInputFrame(); assert.equal(root.createState().count, count);
        // 실제 입력 루프가 부모 명령을 처리하며 창의 첫 Idle이 실제 지도/후보를 생성한다.
        app._clientInputQueue.pushCommand(ADD_ISLAND_COMMAND, 0, 0); app._runCampaignInputFrame(); root.idle();
        const token = root.lifetimeState().currentDialog, node = root.node(token), list = root.node(node.layout.list); assert.ok(node instanceof EditorIslandWindowNode); assert.equal(list.count, 21); assert.deepEqual(Array.from(list.ids), Array.from({ length: 21 }, (_, index) => index));
        assert.equal(node.currentImage.width(), 224); assert.equal(node.currentImage.height(), 224); assert.equal(node.ready, 1); assert.equal(node.interaction.dirty, 0); assert.equal(node.preview.xLength, 14);
        assert.ok(node.currentImage.shape().length > 40); assert.ok(Array.from(list.images).every((child) => root.node(child).image.shape().length > 40));
        assert.equal(Object.values(node.layout).filter((value) => typeof value === 'number' && value).length, 7); assert.equal(root.node(node.layout.map).parent, node.layout.background);
        assert.equal(app._campaignWorld, world); assert.deepEqual(world.session().core().pool.bytes(), pool); assert.deepEqual(s.files.work.read('d/TEST01.fort'), saved);
        const seed = app._clientRandom.game.state; root.idle(); assert.equal(app._clientRandom.game.state, seed);
        root.handle(token, 0x0200002c, root.node(node.layout.done).serial, 0); root.lifetime().cleanup(); assert.equal(root.node(token), null); assert.equal(root.lifetimeState().currentDialog, 0); assert.equal(root.createState().count, count);
        app._clientInputQueue.pushCommand(ADD_ISLAND_COMMAND, 0, 0); app._runCampaignInputFrame(); root.idle(); assert.ok(root.node(root.lifetimeState().currentDialog) instanceof EditorIslandWindowNode);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 F8과 모드1 좌클릭은 빈 위치/뗌을 보존하고 같은 Session의 실제 객체를 커서로 취득한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, core = world.session().core(), view = world.mapView(), saved = s.files.work.read('d/TEST01.fort'); let point = null; // 실제 지도 hit에서 선택/취득할 자기 다리를 찾는다.
        scan: for (let y = view.top + 8; y < Math.min(view.bottom - 8, 550); y += 7) {
            // 메뉴/생산 패널 바깥의 실제 픽셀만 판독한다.
            for (let x = view.left + 8; x < Math.min(view.right - 8, 750); x += 7) { const sid = world.pick(x, y, 0); if (sid && core.pool.physical(sid)[10] === core.bridgeState.bridgeType && core.pool.physical(sid)[34] === 1) { point = { sid, x, y }; break scan; } }
        }
        assert.ok(point); app._clientInputQueue.push(InputCode.leftButton, point.x, point.y); app._runCampaignInputFrame(); assert.equal(app._clientGameplay.selection.selected, point.sid);
        app._clientInputQueue.push(0x770000, 0, 0); app._runCampaignInputFrame(); assert.equal(world.inputMode(), 1); // 실제 F8 분배기가 원문 Highlight1을 실행한다.
        app._clientInputQueue.push(InputCode.leftButton, -5, -5); app._runCampaignInputFrame(); assert.equal(world.inputMode(), 0); assert.equal(app._clientGameplay.selection.selected, point.sid); assert.equal(world.session().cursorDropSettings().preview, 0);
        app._clientInputQueue.push(0x770000, 0, 0); app._runCampaignInputFrame(); assert.equal(world.inputMode(), 1);
        app._clientInputQueue.push((InputCode.leftButton | InputCode.release) >>> 0, point.x, point.y); app._runCampaignInputFrame(); assert.equal(world.inputMode(), 1); assert.equal(world.session().cursorDropSettings().lockDepth, 1);
        app._clientInputQueue.push(InputCode.leftButton, point.x, point.y); app._runCampaignInputFrame(); const drop = world.session().cursorDropSettings(); // 모드1은 같은 실제 취득/소리/강조0 부모로 끝난다.
        assert.ok(drop.preview); assert.equal(drop.type, core.bridgeState.bridgeType); assert.equal(drop.lockDepth, 0); assert.ok(drop.costFlags & 0x100); assert.equal(world.inputMode(), 0); assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.equal(app._clientLocal.state().phase[0], 4); assert.deepEqual(s.files.work.read('d/TEST01.fort'), saved);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 편집 Destroy는 기존 공통 명령으로 Hard 다리를 삭제하며 뗌·같은 World·파일을 보존한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, core = world.session().core(), pool = core.pool, bridge = core.bridgeState.bridgeType, saved = s.files.work.read('d/TEST01.fort'); let sid = 0, beforeCount = 0;
        // 실제 활성 다리 수와 자기 다리 하나를 관측한다. 할당/사망/Editor 플래그는 바꾸지 않는다.
        for (let current = 2; current < pool.capacity; current++) { const raw = pool.physical(current); if (!(raw[11] & 3) && raw[10] === bridge) { beforeCount++; if (!sid && raw[34] === 1) sid = current; } }
        assert.ok(sid); app._clientInputQueue.pushCommand(SET_BRIDGE_HARD, 0, sid); app._runCampaignInputFrame();
        const raw = pool.physical(sid), frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); assert.ok(core.frames[bridge].codes[frame].flags & 0x40);
        world.selectFromPointer(sid, 0, false, { code: InputCode.leftButton, x: 100, y: 100 }); assert.equal(app._campaignProduction.ui.openObject(sid, { x: 100, y: 100 }), 1);
        const root = app._clientGump, token = Array.from(root.createState().entries).find((current) => current && root.node(current)?.items?.some((item) => item.command === 0x03000015 && item.parameter === sid)); assert.ok(token);
        const item = root.node(token).items.find((item) => item.command === 0x03000015), command = item.command, target = item.parameter; assert.equal(target, sid); assert.equal(item.flags & 0x200, 0); app._closeCampaignPopups();
        app._clientInputQueue.push((command | InputCode.release) >>> 0, 0, sid); app._runCampaignInputFrame(); assert.equal(pool.physical(sid)[11] & 2, 0);
        app._clientInputQueue.pushCommand(command, 0, target); app._runCampaignInputFrame(); assert.ok(pool.physical(sid)[11] & 2);
        let afterCount = 0; // 삭제 뒤 현재 실제 활성 다리를 다시 센다. Link/파편 객체는 다리로 세지 않는다.
        // SID 2부터 객체 슬롯을 훑어 삭제 뒤 남은 활성 다리 수를 센다.
        for (let current = 2; current < pool.capacity; current++) { const currentRaw = pool.physical(current); if (!(currentRaw[11] & 3) && currentRaw[10] === bridge) afterCount++; }
        assert.equal(afterCount, beforeCount - 1); assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.equal(app._clientLocal.state().phase[0], 4); assert.deepEqual(s.files.work.read('d/TEST01.fort'), saved);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 편집 메뉴 분배는 TEST01의 사제·Factory·다리 외 TYPE의 가상 메뉴와 공통 명령을 연다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, points = new Map(), saved = s.files.work.read('d/TEST01.fort'), wanted = new Set(['edgeFarm', 'windBattery', 'windFactory', 'windWalker', 'residence', 'thunderFactory', 'rainBattery', 'rainBalloon', 'rainFactory', 'thunderVortex', 'priest', 'geyser'].map((name) => 70 + TYPE_LOAD_ORDER.indexOf(name))); // 실제 창의 열두 hit TYPE와 같은 메뉴 분배를 검사한다.
        // 생성된 TEST01 자산을 그대로 조회하며 TYPE/선택/가상 표를 주입하지 않는다.
        for (const { sid, object } of world.session().world().objects()) if (wanted.has(object.type) && !points.has(object.type)) points.set(object.type, { sid, x: 100, y: 100 });
        assert.equal(points.size, 12); // 사제·Factory·신전은 서로 다른 가상 열기 몸체가 실제로 선택되어야 한다.
        // Factory, Vortex, 사제 타입이 실제 월드의 선택 대상에 들어 있는지 확인한다.
        for (const name of ['windFactory', 'thunderVortex', 'priest']) assert.ok(points.has(70 + TYPE_LOAD_ORDER.indexOf(name)), name);
        // 각 명령은 같은 편집 우클릭 서비스로 실제 Gump를 만들며 공통 SID와 도움말 TYPE 인자를 보존한다.
        for (const [type, point] of points) {
            app._closeCampaignPopups();
            assert.ok(openNetstormEditorObjectMenu(app, world, point.sid, { code: InputCode.rightButton, x: point.x, y: point.y }));
            const root = app._clientGump, menus = Array.from(root.createState().entries).filter((token) => token && (root.node(token)?.flags & 1) && root.node(token)?.items), items = menus.flatMap((token) => root.node(token).items.slice(0, root.node(token).itemCount));
            assert.ok(items.some((item) => item.command === 0x02000017 && item.parameter === type), '도움말 TYPE ' + type);
            if (type !== 121) assert.ok(items.some((item) => item.command === 0x03000015 && item.parameter === point.sid), 'Destroy SID ' + type);
            assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true);
        }
        assert.deepEqual(s.files.work.read('d/TEST01.fort'), saved);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 SetOwner의 뗌/미허용 모드/선택0은 파일 World owner 없이 같은 큐와 재그리기 관문만 사용한다', (t) => {
    const s = scene(t), { app } = s, dormant = createEditorExtensions({ editorFiles: { root: () => assert.fail('미선택 파일 owner 생성') }, savedState: { path: () => assert.fail('미선택 사용자 파일 경로') } }); app.platform = createGamePlatform({ extensions: dormant, capabilities: { hasEditor: true } });
    const queue = app._clientInputQueue, mode = app._clientGameplay.world, original = mode.missionPost, redraw = app._clientKencloud.worldRedraw(), before = redraw.value, blocks = app._clientLocal.state(), state = Object.fromEntries(Object.entries(blocks).map(([key, bytes]) => [key, bytes.slice()]));
    try {
        queue.push((SET_OBJECT_OWNER_COMMAND | InputCode.release) >>> 0, 0, 8); assert.equal(dormant['input.frame'](app), true); assert.equal(redraw.value, before);
        assert.equal(mode.missionPost, true); app._runDialogCommand({ name: 'SetOwner', argument: '2' }); assert.equal(queue.peek().code, SET_OBJECT_OWNER_COMMAND); assert.equal(queue.peek().y, 2); assert.equal(dormant['input.frame'](app), true); assert.equal(redraw.value, (before + 1) >>> 0);
        mode.missionPost = 0; // 미허용 모드 자체도 별도 명시 단위 입력으로 검사한다. 제품의 기본 참 값을 변경하지 않는다.
        app._runDialogCommand({ name: 'SetOwner', argument: '8' }); assert.equal(dormant['input.frame'](app), true); assert.equal(redraw.value, (before + 1) >>> 0);
        mode.missionPost = 1; // 원문 전역 부모의 명시 단위 입력이다. 실제 창/설치 완료로 합산하지 않는다.
        app._runDialogCommand({ name: 'SetOwner', argument: '8' }); assert.equal(dormant['input.frame'](app), true); assert.equal(redraw.value, (before + 2) >>> 0); assert.equal(app._campaignWorld, null); assert.equal(app._surfaceStorage.borrowed, false); assert.deepEqual(blocks, state);
    } finally { mode.missionPost = original; s.state.dispose(); }
});

test('제품 원문 SetOwner Html의 실제 메뉴/단추는 현재 선택의 가상 owner와 Core를 변경하고 owner0·취소를 보존한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, core = world.session().core(), pool = core.pool, saved = s.files.work.read('d/TEST01.fort'); let sid = 0;
        // 같은 실제 자기 다리를 일반 선택해 원문 SetOwner의 현재 선택 입력을 준비한다.
        for (let current = 2; current < pool.capacity; current++) if (!(pool.physical(current)[11] & 1) && pool.physical(current)[10] === core.bridgeState.bridgeType && pool.physical(current)[34] === 1) { sid = current; break; }
        assert.ok(sid); world.selectFromPointer(sid, 0, false, { code: InputCode.leftButton, x: 100, y: 100 }); const initial = pool.physical(sid).slice();
        // 실제 같은 Html 창의 메뉴/돌 단추를 누르고 다음 실제 입력 큐가 owner를 적용한다.
        for (const [label, target, current] of [['Computer #1', 2, 2], ['Human Player', 1, 1], ['No Owner', 0, 1]]) {
            app._openTell('SetOwner'); const dialog = app._mainMenu.dialog; assert.equal(dialog.menu.items.length, 8); const point = dialog.controlPoint(label); assert.ok(point, label);
            dialog.pointerDown(point.x, point.y); dialog.pointerUp(point.x, point.y); assert.equal(app._mainMenu.dialog, null); assert.equal(app._clientInputQueue.peek().code, SET_OBJECT_OWNER_COMMAND); assert.equal(app._clientInputQueue.peek().y, target);
            app._runCampaignInputFrame(); assert.equal(pool.physical(sid)[34], target); assert.equal(app._clientGameplay.player.battleOwner, current); assert.equal(app._clientGameplay.player.templateOwner, 1); assert.equal(app._clientGameplay.selection.selected, sid); assert.deepEqual(pool.physical(sid).subarray(36, 40), initial.subarray(36, 40));
        }
        app._openTell('SetOwner'); const cancel = app._mainMenu.dialog, point = cancel.controlPoint('Cancel'); cancel.pointerDown(point.x, point.y); cancel.pointerUp(point.x, point.y); assert.equal(app._clientInputQueue.empty, true); assert.equal(pool.physical(sid)[34], 0);
        app._clientInputQueue.push((SET_OBJECT_OWNER_COMMAND | InputCode.release) >>> 0, 0, 2); app._runCampaignInputFrame(); assert.equal(pool.physical(sid)[34], 0);
        assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.equal(app._clientLocal.state().phase[0], 4); assert.deepEqual(s.files.work.read('d/TEST01.fort'), saved);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 다리 우클릭은 실제 세 품질/보관 SID 메뉴를 만들고 개별 명령이 선택 없이 그 다리만 바꾼다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, core = world.session().core(), pool = core.pool, view = world.mapView(), beforeFile = s.files.work.read('d/TEST01.fort'); let point = null;
        // 실제 지도 픽셀 hit이 반환하는 자기 다리를 찾는다. 선택/TYPE/모드나 hit 결과를 주입하지 않는다.
        scan: for (let y = view.top + 8; y < Math.min(view.bottom - 8, 550); y += 7) {
            // 현재 지도 영역 안의 점만 검사한다.
            for (let x = view.left + 8; x < Math.min(view.right - 8, 750); x += 7) { const sid = world.pick(x, y, 0); if (sid && pool.physical(sid)[10] === core.bridgeState.bridgeType && pool.physical(sid)[34] === app._clientGameplay.player.battleOwner) { point = { sid, x, y }; break scan; } }
        }
        assert.ok(point); assert.equal(app._campaignUserInput.event({ code: InputCode.rightButton, x: point.x, y: point.y }), null);
        const root = app._clientGump, token = Array.from(root.createState().entries).find((current) => current && root.node(current)?.items?.some((item) => item.command === SET_BRIDGE_HARD)); assert.ok(token);
        const menu = root.node(token), items = menu.items.slice(0, menu.itemCount).filter((item) => item.command >= SET_BRIDGE_CRACKED && item.command <= SET_BRIDGE_HARD);
        assert.deepEqual(items.map((item) => [item.command, item.parameter, Boolean(item.flags & 0x200)]), [[SET_BRIDGE_CRACKED, point.sid, false], [SET_BRIDGE_NORMAL, point.sid, false], [SET_BRIDGE_HARD, point.sid, false]]);
        app._closeCampaignPopups(); world.resetSelection(); assert.equal(app._clientGameplay.selection.selected, 0);
        const read = (sid) => { const raw = pool.physical(sid); return new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); }, other = new Map();
        // 개별 변경의 비대상 실제 다리 프레임을 모두 보관한다.
        for (let sid = 2; sid < pool.capacity; sid++) if (sid !== point.sid && !(pool.physical(sid)[11] & 1) && pool.physical(sid)[10] === core.bridgeState.bridgeType) other.set(sid, read(sid));
        const initial = read(point.sid); app._clientInputQueue.push((SET_BRIDGE_HARD | InputCode.release) >>> 0, 0, point.sid); app._runCampaignInputFrame(); assert.equal(read(point.sid), initial);
        // 메뉴가 반납된 뒤에도 사건 y의 같은 SID와 고정 품질을 실제 입력 루프에서 처리한다.
        for (const [code, expected] of [[SET_BRIDGE_HARD, 0x40], [SET_BRIDGE_CRACKED, 0x20], [SET_BRIDGE_NORMAL, 0]]) {
            app._clientInputQueue.pushCommand(code, 0, point.sid); app._runCampaignInputFrame(); assert.equal(core.frames[core.bridgeState.bridgeType].codes[read(point.sid)].flags & 0x60, expected); assert.equal(app._clientGameplay.selection.selected, 0);
            // 원본 개별 명령은 다른 다리의 프레임을 바꾸지 않는다.
            for (const [sid, frame] of other) assert.equal(read(sid), frame);
        }
        assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.equal(app._clientLocal.state().phase[0], 4); assert.deepEqual(s.files.work.read('d/TEST01.fort'), beforeFile);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 편집 좌클릭은 같은 실제 선택/Core를 따르고 Ctrl 자기 다리는 Hard·Cracked·Normal로 순환한다', (t) => {
    const s = scene(t), { app } = s;
    try {
        s.state.request('TEST01'); s.state.poll(); s.state.poll(); app._runCampaignInputFrame();
        const world = app._campaignWorld, core = world.session().core(), pool = core.pool, player = app._clientGameplay.player, redraw = app._clientKencloud.worldRedraw(), beforeFile = s.files.work.read('d/TEST01.fort'); let sid = 0;
        // 실제 자기 다리 중 보통 프레임을 고른다. 픽셀 hit은 별도 실제 창 시험에서 수행한다.
        for (let current = 2; current < pool.capacity; current++) { const raw = pool.physical(current); if (!(raw[11] & 1) && raw[10] === core.bridgeState.bridgeType && raw[34] === player.battleOwner) { const frame = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); if (!(core.frames[raw[10]].codes[frame].flags & 0x60)) { sid = current; break; } } }
        assert.ok(sid, 'TEST01 실제 자기 보통 다리'); const frame = () => { const raw = pool.physical(sid); return new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); }, flags = () => core.frames[core.bridgeState.bridgeType].codes[frame()].flags;
        const previous = redraw.value, originalFrame = frame(), owner = pool.physical(sid)[34];
        world.selectFromPointer(sid, 0, false, { code: InputCode.leftButton, x: 100, y: 100 }); assert.equal(app._clientGameplay.selection.selected, sid); assert.equal(player.battleOwner, owner); assert.equal(player.templateOwner, 1); assert.equal(frame(), originalFrame); assert.equal(redraw.value, (previous + 1) >>> 0);
        // 원문 일반 Select 뒤 실제 callback이 같은 선택을 읽어 품질을 순환하며 매번 Core/재그리기 후처리를 수행한다.
        for (const expected of [0x40, 0x20, 0]) { world.selectFromPointer(sid, 0, true, { code: InputCode.leftButton | InputCode.control, x: 100, y: 100 }); assert.equal(flags() & 0x60, expected); assert.equal(app._clientGameplay.selection.selected, sid); assert.equal(pool.physical(sid)[34], owner); }
        core.owner.set(sid, 2); const foreignFrame = frame(); // 실제 공통 owner API로 상대 다리 입력 장면을 준비한다. 선택 후처리나 판정 결과를 대체하지 않는다.
        world.selectFromPointer(sid, 0, true, { code: InputCode.leftButton | InputCode.control, x: 100, y: 100 }); assert.equal(pool.physical(sid)[34], owner); assert.equal(frame(), foreignFrame); assert.equal(player.battleOwner, owner);
        core.owner.set(sid, 2); world.selectFromPointer(sid, 0, false, { code: InputCode.leftButton, x: 100, y: 100 }); assert.equal(player.battleOwner, 2); assert.equal(pool.physical(sid)[34], 2); assert.equal(frame(), foreignFrame); assert.equal(player.templateOwner, 1);
        assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.equal(app._clientLocal.state().phase[0], 4); assert.deepEqual(s.files.work.read('d/TEST01.fort'), beforeFile);
    } finally { s.state.dispose(); }
});

test('제품 SetAllBridge는 같은 실제 편집 풀/난수/표시를 사용하고 뗌·미지원 품질·파일/상태를 보존한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, pool = world.session().core().pool, bridge = world.session().core().bridgeState.bridgeType, frames = world.session().core().frames[bridge].codes;
        const source = s.files.work.read('d/TEST01.fort'), before = pool.bytes(), random = app._clientRandom.game.state, blocks = app._clientLocal.state(), state = Object.fromEntries(Object.entries(blocks).map(([key, bytes]) => [key, bytes.slice()])), free = pool.freeCount;
        const bridges = []; // 실제 iterator가 방문하는 현재 비free 다리만 관측한다. 제품 계산은 시험에서 실행하지 않는다.
        // 비어 있지 않은 SID 가운데 다리 타입인 것의 번호를 모은다.
        for (let sid = 2; sid < pool.capacity; sid++) if (!(pool.physical(sid)[11] & 1) && pool.physical(sid)[10] === bridge) bridges.push(sid);
        assert.ok(bridges.length > 0);
        app._clientInputQueue.push((SET_ALL_BRIDGE | InputCode.release) >>> 0, 0, 2); app._runCampaignInputFrame(); assert.deepEqual(pool.bytes(), before); assert.equal(app._clientRandom.game.state, random);
        app._runDialogCommand({ name: 'SetAllBridge', argument: '4294967295' }); assert.equal(app._clientInputQueue.peek().code, SET_ALL_BRIDGE); app._runCampaignInputFrame(); assert.deepEqual(pool.bytes(), before);
        app._runDialogCommand({ name: 'SetAllBridge', argument: '2' }); assert.deepEqual(pool.bytes(), before); app._runCampaignInputFrame(); assert.notDeepEqual(pool.bytes(), before); assert.notEqual(app._clientRandom.game.state, random);
        // 실제 자산의 각 방향 Hard 후보가 있는 다리는 같은 방향의 Hard로 바뀌며 수명 비트를 지운다.
        for (const sid of bridges) { const raw = pool.physical(sid), value = new DataView(raw.buffer, raw.byteOffset + 36, 4).getUint32(0, true); assert.equal(raw[12] & 0x78, 0); assert.equal(frames[value].flags & 0x40, 0x40); }
        assert.equal(pool.freeCount, free); assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.deepEqual(blocks, state); assert.deepEqual(s.files.work.read('d/TEST01.fort'), source);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 State1의 기존/신규 설치는 최근 저장 질문을 자동 표시하고 완료·Poll4 뒤에도 유지한다', (t) => {
    // 기존 Fort와 실제 신규 생성이 같은 질문/파일/설치 완료 경로를 통과한다.
    for (const name of ['TEST01', 'StartupFresh']) {
        const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
        app._gameData.set('startupStateCheck', 1); const file = writeRecentCheckpoint(s), paused = app._gameClock.paused();
        try {
            app._openTell('Credits'); const old = app._mainMenu.dialog;
            extensions['editor.command'](app, { name: 'ReadFort', argument: name }); extensions['state.poll'](app);
            const world = app._campaignWorld, dialog = app._mainMenu.dialog;
            assert.ok(dialog); assert.notEqual(dialog, old); assert.equal(dialog, app._tellDialog); assert.equal(world.session().loaded, true); assert.equal(app._campaignProduction.worldBound, true);
            assert.equal(app._clientLocal.state().phase[0], 1); assert.equal(app._gameClock.paused(), paused); assert.equal(fs.existsSync(file), true);
            extensions['state.poll'](app); assert.equal(app._clientLocal.state().phase[0], 4); assert.equal(app._mainMenu.dialog, dialog);
            assert.equal(dialog.buttons[0].command.name, 'StateReconnect'); const blocks = app._clientLocal.state(), before = Object.fromEntries(Object.entries(blocks).map(([key, bytes]) => [key, bytes.slice()]));
            const no = dialog.controlPoint('No'); dialog.pointerDown(no.x, no.y); dialog.pointerUp(no.x, no.y);
            assert.equal(app._mainMenu.dialog, null); assert.equal(fs.existsSync(file), true); app._runCampaignInputFrame();
            assert.equal(fs.existsSync(file), false); assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.deepEqual(blocks, before);
        } finally { app._releaseCampaignWorld(); s.state.dispose(); }
    }
});

test('제품 State3 복귀는 실제 최근 저장 질문을 World 없이 유지하고 No가 다음 입력에서 파일만 삭제한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    app._gameData.set('WelcomeGiven', 1);
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld; app._gameData.set('startupStateCheck', 1); const file = writeRecentCheckpoint(s);
        app._runDialogCommand({ name: 'SaveGoMain', argument: '0' }); app._runCampaignInputFrame(); extensions['state.poll'](app);
        const dialog = app._mainMenu.dialog; assert.ok(dialog?.controlPoint('No')); assert.equal(app._campaignWorld, null); assert.throws(() => world.session().loaded, /반납/);
        assert.equal(app._surfaceStorage.borrowed, false); assert.equal(app._clientLocal.state().phase[0], 3); extensions['state.poll'](app); assert.equal(app._clientLocal.state().phase[0], 4); assert.equal(app._mainMenu.dialog, dialog);
        const blocks = app._clientLocal.state(), before = Object.fromEntries(Object.entries(blocks).map(([key, bytes]) => [key, bytes.slice()])), pending = app._clientFort.pending();
        const no = dialog.controlPoint('No'); dialog.pointerDown(no.x, no.y); dialog.pointerUp(no.x, no.y); assert.equal(fs.existsSync(file), true);
        assert.equal(extensions['input.frame'](app), true); assert.equal(fs.existsSync(file), false); assert.equal(app._campaignWorld, null); assert.deepEqual(blocks, before); assert.equal(app._clientFort.pending(), pending);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('제품 DelStateFile은 World 없는 메뉴의 같은 큐에서만 삭제하고 모달/앞선 사건/뗌을 보존한다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    const queue = app._clientInputQueue, blocks = app._clientLocal.state(), before = Object.fromEntries(Object.entries(blocks).map(([name, bytes]) => [name, bytes.slice()]));
    try {
        const dormant = createEditorExtensions({ editorFiles: { root: () => assert.fail('뗌의 파일 owner 생성') }, savedState: { path: () => assert.fail('뗌의 사용자 파일 경로') } });
        queue.push((DELETE_SAVED_STATE | InputCode.release) >>> 0, 0, 0); assert.equal(dormant['input.frame'](app), true); assert.equal(queue.empty, true);
        const file = writeCheckpoint(s); app._openTell('Credits'); const dialog = app._mainMenu.dialog;
        queue.push(13, 0, 0); app._runDialogCommand({ name: 'DelStateFile', argument: '0' }); assert.equal(queue.size, 2); assert.equal(fs.existsSync(file), true);
        assert.equal(extensions['input.frame'](app), false); assert.equal(queue.peek().code, 13); queue.pop(false); // 실제 바깥 입력 소비자에게 남겨 둔 사건만 시험에서 반납한다.
        app._modPanel = {}; assert.equal(extensions['input.frame'](app), false); assert.equal(fs.existsSync(file), true); app._modPanel = null;
        assert.equal(extensions['input.frame'](app), true); assert.equal(fs.existsSync(file), false); assert.equal(queue.empty, true); assert.equal(app._mainMenu.dialog, dialog);
        writeCheckpoint(s); queue.push((DELETE_SAVED_STATE | InputCode.release) >>> 0, 77, -8); assert.equal(extensions['input.frame'](app), true); assert.equal(fs.existsSync(file), true);
        app._runDialogCommand({ name: 'DelStateFile', argument: '999' }); assert.equal(fs.existsSync(file), true); extensions['input.frame'](app); assert.equal(fs.existsSync(file), false);
        app._runDialogCommand({ name: 'DelStateFile', argument: '0' }); assert.equal(extensions['input.frame'](app), true); assert.deepEqual(blocks, before); assert.equal(app._campaignWorld, null); assert.equal(app._surfaceStorage.borrowed, false);
        writeCheckpoint(s); app._runDialogCommand({ name: 'NewFort', argument: '0' }); extensions['input.frame'](app); assert.ok(extensions['input.dialog'](app));
        app._runDialogCommand({ name: 'DelStateFile', argument: '0' }); extensions['input.frame'](app); assert.equal(fs.existsSync(file), true); // 실제 Native 이름 모달이 사건을 독점한다.
        const modal = app._mainMenu.dialog, cancel = modal.controlPoint('Cancel'); modal.pointerDown(cancel.x, cancel.y); extensions['input.frame'](app); modal.pointerUp(cancel.x, cancel.y); extensions['input.frame'](app);
        assert.equal(extensions['input.dialog'](app), 0); assert.equal(app._mainMenu.dialog, dialog); assert.equal(fs.existsSync(file), true); assert.deepEqual(blocks, before);
    } finally { app._modPanel = null; s.state.dispose(); }
});

test('제품 DelStateFile은 같은 편집 월드 입력에서 삭제하며 상태/월드/팔레트/이름을 바꾸지 않는다', (t) => {
    const s = scene(t), { app } = s, extensions = createEditorExtensions({ ...s.host, savedState: s.savedState }); app.platform = createGamePlatform({ extensions, capabilities: { hasEditor: true } });
    try {
        extensions['editor.command'](app, { name: 'ReadFort', argument: 'TEST01' }); extensions['state.poll'](app); extensions['state.poll'](app); app._runCampaignInputFrame();
        const world = app._campaignWorld, file = writeCheckpoint(s), blocks = app._clientLocal.state(), before = Object.fromEntries(Object.entries(blocks).map(([name, bytes]) => [name, bytes.slice()])), palette = app._clientPaletteScreen.palette().slice(), name = app._clientFort.current();
        app._runDialogCommand({ name: 'DelStateFile', argument: '0' }); assert.equal(app._clientInputQueue.peek().code, DELETE_SAVED_STATE); assert.equal(extensions['input.frame'](app), false); assert.equal(fs.existsSync(file), true);
        app._runCampaignInputFrame(); assert.equal(fs.existsSync(file), false); assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true); assert.deepEqual(blocks, before);
        assert.deepEqual(app._clientPaletteScreen.palette(), palette); assert.equal(app._clientFort.current(), name);
    } finally { app._releaseCampaignWorld(); s.state.dispose(); }
});

test('실제 앱의 기존/신규 편집 요청은 다음 Poll1에서 전체 설치하고 Poll4가 별도로 공통 확정한다', (t) => {
    // 원본 사본과 신규 파일 경로가 같은 State/IPC/전체 UI 부모를 사용한다.
    for (const name of ['TEST01', 'StateFresh']) {
        const s = scene(t), blocks = s.app._clientLocal.state();
        try {
            blocks.next[7] = 0x12345678; s.app._clientSceneMusicState.songEnd = 123.5; s.state.request(name); assert.equal(blocks.next[0], 1); assert.equal(s.app._campaignWorld, null); assert.equal(s.app._clientFort.pending(), name);
            const beforePoll = s.app._gameClock.wallSeconds(); assert.equal(s.state.poll(), true); const world = s.app._campaignWorld;
            assert.equal(world.session().loaded, true); assert.equal(world.connecting, false); assert.equal(blocks.phase[0], 1); assert.equal(blocks.phase[7], 0x12345678); assert.equal(blocks.current[0], 0); assert.equal(blocks.next[0], 4);
            // wide(565e68,0) 뒤 실제 StartScene은 출력이 없어도 메뉴 곡의180초 기한을 다시 설정한다.
            const deadline = s.app._clientSceneMusicState.songEnd, afterPoll = s.app._gameClock.wallSeconds();
            assert.ok(deadline >= beforePoll + 180 && deadline <= afterPoll + 180, '실제 Poll 중 선택된 메뉴 곡의180초 기한'); assert.equal(s.app._sceneMusic.outputDisabled, true); assert.equal(s.app._sceneMusic.selected, 'ser22.mus');
            assert.equal(s.app._campaignProduction.worldBound, true); assert.equal(s.buttons.length, 2); assert.equal(s.app._clientGameplay.requireSession(), world.session());
            const mods = s.app._mods; s.app._mods = { end: () => assert.fail('같은 World의 State4 UI 마무리에서 현재 VM을 종료하면 안 됩니다.') }; // 실제 설치된 World의 UI continuation은 종료 경계가 아니다.
            try { assert.equal(s.state.poll(), true); assert.equal(blocks.phase[0], 4); assert.equal(blocks.next[0], 0); assert.equal(s.state.poll(), false); }
            finally { s.app._mods = mods; }
            assert.equal(s.app._clientGuide.current(), null); s.app._runCampaignInputFrame();
            assert.equal(s.files.peek('d/' + name + '.nsmap') !== null, name === 'StateFresh'); assert.equal(s.files.peek('d/' + name + '.fort') !== null, name === 'TEST01'); // 새 맵은 nsmap 하나만 생기고 기존 맵은 열기만 해서는 새 파일이 생기지 않는다.
        } finally { s.state.dispose(); }
        assert.equal(s.buttons.length, 0); assert.equal(s.app._campaignWorld, null); assert.equal(s.app._surfaceStorage.borrowed, false); assert.throws(() => s.state.request('Late'), /반납한/);
    }
});

test('같은 앱의 두 번째 편집 설치는 이전 실제 World/HUD를 반납하고 보호 사본을 보존한다', (t) => {
    const s = scene(t), source = fs.readFileSync(s.sourceRoot + '/d/TEST01.fort');
    try {
        s.state.request('TEST01'); s.state.poll(); s.state.poll(); const first = s.app._campaignWorld, firstRecords = s.app._clientPlayers.records();
        s.state.request('StateSecond'); assert.equal(s.app._campaignWorld, first); s.state.poll();
        assert.notEqual(s.app._campaignWorld, first); assert.notEqual(s.app._clientPlayers.records(), firstRecords); assert.throws(() => first.session().loaded, /반납/); assert.equal(s.buttons.length, 2);
        assert.deepEqual(fs.readFileSync(s.sourceRoot + '/d/TEST01.fort'), source); assert.equal(s.app._campaignWorld.session().loaded, true);
    } finally { s.state.dispose(); }
});

test('실제 늦은 사용자 파일 실패는 State1을 확정하지 않고 부분 World를 같은 앱 부모로 반납한다', (t) => {
    const s = scene(t); s.app._gameData.set('startupStateCheck', 1); s.savedState.path = () => { throw new Error('실제 사용자 파일 경로 실패'); };
    try {
        s.state.request('StatePartial'); assert.throws(() => s.state.poll(), /실제 사용자 파일 경로 실패/);
        assert.equal(s.app._clientLocal.state().current[0], 1); assert.equal(s.app._clientLocal.state().phase[0], 3); assert.equal(s.app._campaignWorld.session().loaded, false); assert.ok(s.app._surfaceStorage.borrowed);
        assert.equal(fs.existsSync(s.files.resolve('d/StatePartial.fort')), false); assert.equal(fs.existsSync(s.files.resolve('d/StatePartial.nsmap')), false); // 다 열리지 않은 새 맵은 파일을 남기지 않는다.
    } finally { s.state.dispose(); }
    assert.equal(s.app._campaignWorld, null); assert.equal(s.buttons.length, 0);
});

test('다른 Native 상태와 빈 Poll은 기존 소비자에게 남기며 파일/World를 만들지 않는다', (t) => {
    const s = scene(t);
    try {
        assert.equal(s.state.poll(), false); s.app._clientLocal.state().next[0] = 7; assert.equal(s.state.poll(), false); assert.equal(s.app._clientLocal.state().next[0], 7); assert.equal(s.app._campaignWorld, null); assert.equal(s.buttons.length, 0);
    } finally { s.state.dispose(); }
});

test('제품 ReadFort 명령과 호스트 Poll 경계가 같은 실제 앱의 편집 World를 공개한다', (t) => {
    const s = scene(t), extensions = createEditorExtensions({ ...s.host, savedState: s.savedState });
    try {
        assert.equal(extensions['state.poll'](s.app), false); assert.equal(extensions['editor.command'](s.app, { name: 'Unwired' }), false);
        assert.equal(extensions['editor.command'](s.app, { name: 'ReadFort', argument: 'TEST01' }), true); assert.equal(s.app._campaignWorld, null);
        assert.equal(extensions['state.poll'](s.app), true); assert.equal(s.app._clientFort.current(), 'TEST01'); assert.equal(s.app._campaignWorld.session().loaded, true);
        assert.equal(extensions['state.poll'](s.app), true); assert.equal(s.app._clientLocal.state().phase[0], 4);
    } finally { s.app._releaseCampaignWorld(); s.state.dispose(); }
});

test('실제 편집 No 복귀는 같은 Client에서 월드를 반납하고 State3 다음4를 따로 확정한다', (t) => {
    const s = scene(t), { app } = s, blocks = app._clientLocal.state();
    app._gameData.set('intro', 1); app._gameData.set('WelcomeGiven', 1); app._firstMenuPending = false;
    try {
        s.state.request('TEST01'); s.state.poll(); s.state.poll(); app._runCampaignInputFrame();
        const world = app._campaignWorld, previousHud = app._campaignProduction, music = app._clientSceneMusicState, before = s.files.source.tryRead('d/TEST01.fort');
        assert.equal(s.state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 0 }), true); assert.equal(blocks.next[0], 3); assert.equal(app._campaignWorld, world);
        assert.equal(s.state.poll(), true); assert.equal(blocks.phase[0], 3); assert.equal(blocks.next[0], 4); assert.equal(app._campaignWorld, null);
        assert.throws(() => world.session().loaded, /반납/); assert.equal(app._surfaceStorage.borrowed, false); assert.equal(app._clientGameplay.world.editor, 0);
        assert.equal(app._clientFort.current(), ''); assert.equal(app._clientFort.pending(), ''); assert.equal(app._clientGuide.current(), null);
        assert.notEqual(app._campaignProduction, previousHud); assert.equal(app._campaignProduction.worldBound, false); assert.equal(app._campaignProduction.session, null);
        assert.equal(app._clientSceneMusicState, music); assert.equal(music.battle, 0); assert.equal(app._sceneMusic.outputDisabled, true); assert.equal(app._sceneMusic.selected, 'ser22.mus'); assert.equal(app._clientLocal.firstMenuPending().value, 0); assert.deepEqual(s.files.source.tryRead('d/TEST01.fort'), before);
        assert.equal(s.state.poll(), true); assert.equal(blocks.phase[0], 4); assert.equal(blocks.next[0], 0); assert.equal(s.state.poll(), false);
        s.state.request('AfterMenu'); assert.equal(s.state.poll(), true); assert.equal(app._campaignWorld.session().loaded, true); assert.equal(app._clientFort.current(), 'AfterMenu'); assert.equal(s.state.poll(), true);
    } finally { s.state.dispose(); }
});

test('실제 편집 Yes는 snapshot이 끝난 뒤에만 복귀하며 부재 저장 상태 검사도 같은 사용자 파일을 읽는다', (t) => {
    const s = scene(t), { app } = s, blocks = app._clientLocal.state();
    app._gameData.set('intro', 1); app._gameData.set('WelcomeGiven', 1);
    try {
        s.state.request('YesMenu'); s.state.poll(); s.state.poll(); app._runCampaignInputFrame();
        app._gameData.set('readOnlyForts', 0); // 원문 저장 정책을 명시한다. SaveGoMain은 Save as와 달리 이 설정을 강제로 바꾸지 않는다.
        const header = s.state.fortNameHeader(), before = s.files.work.read('d/YesMenu.nsmap'); assert.ok(before);
        assert.equal(new DataView(header.buffer, header.byteOffset, 20).getUint32(8, true), 0); // isMine이면 원문 Notify가 파일 저장 전 자연 반환하므로 실제 Editor 헤더를 보존한다.
        app._clientRandom.game.next(1010); // Money 저장은 SP가 아닌 같은 게임 난수의 현재 상태를 읽는다.
        s.state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 1 }); assert.equal(blocks.next[0], 3);
        app._gameData.set('startupStateCheck', 1); assert.equal(s.state.poll(), true); assert.equal(app._campaignWorld, null); assert.equal(blocks.next[0], 4);
        assert.notDeepEqual(s.files.work.read('d/YesMenu.nsmap'), before); assert.equal(s.savedState.exists(), 0); assert.equal(s.state.poll(), true);
    } finally { s.state.dispose(); }
});

test('실제 Yes 파일 쓰기 실패는 다음3을 예약하지 않고 같은 편집 월드에서 재시도할 수 있다', (t) => {
    const s = scene(t), { app } = s, blocks = app._clientLocal.state();
    try {
        s.state.request('FailedYes'); s.state.poll(); s.state.poll(); app._runCampaignInputFrame(); app._gameData.set('readOnlyForts', 0);
        const world = app._campaignWorld, target = s.files.resolve('d/FailedYes.nsmap'), bytes = fs.readFileSync(target);
        assert.ok(target.startsWith(s.workRoot)); fs.unlinkSync(target); fs.mkdirSync(target); // 같은 시험 workspace의 파일만 디렉터리 충돌로 바꾼다.
        app._mainMenu.setDialog(null); assert.equal(s.state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 1 }), true); assert.ok(app._mainMenu.dialog); app._mainMenu.setDialog(null); // 저장하지 못한 이유를 창으로 알리고 편집 화면에 남는다.
        assert.equal(blocks.next[0], 0); assert.equal(app._campaignWorld, world); assert.equal(world.session().loaded, true);
        fs.rmdirSync(target); fs.writeFileSync(target, bytes); s.state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 1 }); assert.equal(blocks.next[0], 3);
    } finally { s.state.dispose(); }
});

test('제품 기본 intro 미기재는 실제39·영상 부재40·41 뒤 같은 Poll에서 메인3과 다음4로 복귀한다', (t) => {
    const s = scene(t), { app } = s, blocks = app._clientLocal.state(); app._gameData.set('WelcomeGiven', 1);
    try {
        assert.equal(app._gameData.get('intro'), null); assert.equal(app._gameData.files.read(app._gameData.pathSpec('introMovie')), null);
        s.state.request('IntroExit'); s.state.poll(); s.state.poll(); app._runCampaignInputFrame(); s.state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 0 });
        assert.equal(s.state.poll(), true); assert.equal(blocks.phase[0], 3); assert.equal(blocks.old[0], 41); assert.equal(blocks.next[0], 4); assert.equal(app._campaignWorld, null); assert.equal(app._gameData.readInt('intro', 0).value, 1);
        assert.equal(s.state.poll(), true); assert.equal(blocks.phase[0], 4);
    } finally { s.state.dispose(); }
});

test('결과 State3는 실제 사용자 checkpoint만 삭제하고 음향 없는 실행에서도 정상 복귀한다', (t) => {
    const s = scene(t), { app } = s, blocks = app._clientLocal.state(); app._gameData.set('intro', 1);
    try {
        s.state.request('ResultDelete'); s.state.poll(); s.state.poll(); app._runCampaignInputFrame(); const world = app._campaignWorld;
        const target = s.savedState.path(), legacy = s.sourceRoot + '/d/!state.dat'; fs.mkdirSync(path.dirname(target), { recursive: true });
        fs.writeFileSync(target, '삭제할 시험 checkpoint'); fs.writeFileSync(legacy, '설치 자료 보존');
        app._clientSceneMusicState.resultState = 1; s.state.saveGoMain({ code: SAVE_GO_MAIN, x: 0, y: 0 }); assert.equal(s.state.poll(), true);
        assert.equal(s.savedState.exists(), 0); assert.equal(fs.readFileSync(legacy, 'utf8'), '설치 자료 보존'); assert.equal(app._campaignWorld, null); assert.throws(() => world.session().loaded, /반납/u);
        assert.equal(blocks.phase[0], 3); assert.equal(blocks.current[0], 0); assert.equal(blocks.next[0], 4); assert.equal(app._clientSceneMusicState.resultState, 0);
    } finally { s.state.dispose(); }
});
