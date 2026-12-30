// 실제 Client/글꼴/Gump를 사용해 접속 창의 serial·부품·입력·수명과 픽셀 출력을 검사한다. 별도 창은 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { ClientLoginWindow, clientHtmlScriptCode } from '../src/network/client-login-window.js';
import { makeNetstormReconnectDevices } from '../src/network/netstorm-reconnect-devices.js';
import { HtmlWindowGumpNode } from '../../webpj/www/ui/html-window-gump.js';
import { displayTextCodec } from '../../webpj/www/assets/display-text.js';
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../../webpj/www/render/gump-draw.js';
import { ProductionMaintenancePanel } from '../../webpj/www/core/raw-production-maintenance.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
// 같은 Client의 현재 등록표/장기 전역을 사용한다. 조립 전후 count는 실제 Root가 발급한다.
function scene(t) { const cleanups = [], s = netstormEditorClientScene({ after: callback => cleanups.push(callback) }); s.app._campaignProduction = { session: null, panel: new ProductionMaintenancePanel(), maintenance: null, ui: null, worldBound: false }; s.app._createCampaignProductionHud(s.app._campaignProduction); const owner = new ClientLoginWindow(s.app); t.after(() => { owner.dispose(); s.app._campaignProduction.ui.close(); s.app._campaignProduction.hud.close(); for (const cleanup of cleanups) cleanup(); }); return { ...s, owner, root: s.app._clientGump }; }
// 기존 입력 큐의 순서와 DWORD를 그대로 읽는다.
function events(queue) { const result = []; while (!queue.empty) result.push(queue.pop(false)); return result; }

test('일반 HTML의 실제 Native 버튼은 두 독립 기한을 예약하고 뗌 뒤 같은 Connect 명령만 큐에 남긴다', t => {
    const { app, owner, root } = scene(t), wall = app._gameClock.wallSeconds.bind(app._gameClock), calls = []; events(app._clientInputQueue);
    app._gameClock.wallSeconds = () => { const value = wall(); calls.push(value); return value; }; // 실제 OS 시계 반환을 그대로 관측하며 값을 대체하지 않는다.
    const serial = owner.showHtml('<h2>Local TCP/IP Battle</h2>\n$Button=Host Local Battle,Connect,2\n$Button=Cancel,Connect,6\n', 440, 0), token = owner.reference(serial), node = root.node(token), presenter = app._mainMenu.dialog;
    assert.equal(node.requestedWidth, 440); assert.equal(node.requestedHeight, 0); assert.equal(node.controlCount, 2); assert.equal(app._clientHtml.window.transientSerial, 0);
    const button = root.node(node.controls[0].child), point = presenter.controlPoint('Host Local Battle'); assert.ok(point); assert.equal(button.buttonFlags & 4, 0);
    Object.assign(app._input.pointer, { x: point.x, y: point.y, inside: true, buttons: 0 }); calls.length = 0;
    presenter.pointerDown(point.x, point.y); assert.equal(calls.length, 0); owner.inputFrame(0, () => null);
    assert.equal(calls.length, 2); assert.equal(button.firstDeadline, calls[0] + 0.4); assert.equal(button.repeatDeadline, calls[1] + 0.05); assert.equal(button.pressed, 1); assert.equal(app._clientInputQueue.empty, true);
    presenter.pointerUp(point.x, point.y); owner.inputFrame(0, () => null);
    assert.equal(owner.reference(serial), 0); assert.deepEqual(events(app._clientInputQueue), [{ code: 0x020000c4, x: 2, y: 2 }]);
    root.lifetime().cleanup(); assert.equal(app._clientHtml.window.instances, 0); assert.equal(root.lifetimeState().currentDialog, 0);
});

test('로그인 표시기의 직접 큐 사건은 길게 누르기로 보류하거나 변환하지 않는다', t => {
    const { app, owner } = scene(t); events(app._clientInputQueue); app._resetLongPressInput();
    app._clientNativeInputEnabled = false; owner.show('Waiting.'); const presenter = app._mainMenu.dialog;
    assert.equal(presenter.pointerDown(120, 140), true);
    assert.deepEqual(events(app._clientInputQueue), [{ code: InputCode.leftButton, x: 120, y: 140 }]);
    assert.equal(app._longPress.pending(), false); assert.deepEqual(app._longPress.tick(100000), []);
    assert.equal(presenter.pointerUp(121, 141), true);
    assert.deepEqual(events(app._clientInputQueue), [{ code: (InputCode.leftButton | InputCode.release) >>> 0, x: 121, y: 141 }]);
    assert.equal(app._longPress.active(), false);
    // 실제 Ctrl만 누른 경우에는 다른 수정 키 없이 그 비트만 전달한다.
    app._input.keys.add('ControlLeft'); presenter.pointerDown(122, 142); presenter.pointerUp(123, 143);
    assert.deepEqual(events(app._clientInputQueue), [{ code: InputCode.leftButton | InputCode.control, x: 122, y: 142 }, { code: (InputCode.leftButton | InputCode.control | InputCode.release) >>> 0, x: 123, y: 143 }]);
    app._input.keys.delete('ControlLeft');
    // Native DOM 입력이 이미 예약된 경우 표시기는 같은 큐 사건을 다시 넣지 않는다.
    app._clientNativeInputEnabled = true; presenter.pointerDown(120, 140); presenter.pointerUp(121, 141);
    assert.deepEqual(events(app._clientInputQueue), []); assert.equal(app._longPress.active(), false);
});

test('실제 HTML 대기 창은 Native serial·돌 버튼·본문·모달을 만들고 같은 serial을 재사용한다', t => {
    const { app, owner, root } = scene(t), before = root.createState().count, state = app._clientHtml.window;
    assert.equal(state.instances, 0); const serial = owner.show('Connecting to Game Server.'), token = owner.reference(serial), node = root.node(token);
    assert.ok(node instanceof HtmlWindowGumpNode); assert.ok(serial > 0); assert.equal(state.createdSerial, serial); assert.equal(state.transientSerial, serial); assert.equal(state.instances, 1);
    assert.equal(node.requestedWidth, 400); assert.equal(node.requestedHeight, 30); assert.equal(node.controlCount, 1); assert.equal(node.controls[0].command, 0x020000c5); assert.equal(clientHtmlScriptCode('LeaveBattle'), 0x020000c5); assert.equal(node.controls[0].parameter, 3); assert.ok(root.node(node.controls[0].child).buttonFlags & 4); assert.equal(node.updateDepth, 0); assert.equal(root.lifetimeState().currentDialog, token);
    const oldBody = node.body, oldButton = node.controls[0].child;
    assert.equal(owner.show('Waiting for players.'), serial); assert.equal(node.updateDepth, 0); assert.notEqual(node.body, oldBody); assert.notEqual(node.controls[0].child, oldButton); assert.ok(root.node(oldBody).flags & 0x10000); root.lifetime().cleanup(); assert.equal(root.node(oldBody), null); assert.equal(root.node(oldButton), null); assert.equal(state.instances, 1);
    owner.close(); assert.equal(owner.reference(serial), 0); assert.equal(state.instances, 1); root.lifetime().cleanup(); assert.equal(state.instances, 0); assert.equal(root.createState().count, before); assert.equal(root.lifetimeState().currentDialog, 0);
    const next = owner.show('Connected.'); assert.notEqual(next, serial); assert.equal(owner.reference(serial), 0); assert.equal(state.instances, 1);
});

test('실제 단추와 Timeout/OnExit는 같은 원문 입력 큐에 두 signed 인자를 예약한다', t => {
    const { app, owner, root } = scene(t); events(app._clientInputQueue);
    const serial = owner.show('Waiting.\n$ButtonInstant=Start,ServerForceBattleStart,1\n$OnExit=0,Config,windowClosed=1'), token = owner.reference(serial), node = root.node(token);
    assert.equal(node.controlCount, 1); assert.equal(node.controls[0].command, 0x020000f5); root.handle(token, 0x0200002c, root.node(node.controls[0].child).serial, 0); assert.equal(owner.reference(serial), 0);
    let result = events(app._clientInputQueue); assert.equal(result.length, 1); assert.equal(result[0].code, 0x020000f5); assert.equal(result[0].x, 1); assert.equal(result[0].y, 1);
    root.lifetime().cleanup(); result = events(app._clientInputQueue); assert.equal(result.length, 1); assert.equal(result[0].code, clientHtmlScriptCode('Config')); assert.equal(app._clientChatWindows.strings.get(result[0].y), 'windowClosed=1\n');
    const timed = owner.show('Waiting.\n$Timeout=0,LeaveBattle,3'), parent = owner.reference(timed); app._gameClock.captureFrame(); root.idle(parent); result = events(app._clientInputQueue); assert.equal(result[0].code, clientHtmlScriptCode('LeaveBattle')); assert.equal(result[0].y, 3); root.lifetime().cleanup(); assert.equal(app._clientHtml.window.instances, 0);
});

test('한국어 표시 BYTE와 긴 본문 가상 Fit은 실제 글꼴·줄바꿈·픽셀 출력까지 연결된다', t => {
    const { app, owner, root } = scene(t), value = '접속을 기다리는 중입니다. '.repeat(10), raw = Array.from(displayTextCodec.encode(value), byte => String.fromCharCode(byte)).join('');
    const serial = owner.showRaw(raw), token = owner.reference(serial), node = root.node(token), body = root.node(node.body); assert.equal(node.updateDepth, 0); assert.ok(body.baseHeight > 0); assert.ok(body.baseWidth > 0); assert.ok(node.width <= app._layout.logicalWidth);
    const pixels = new Uint8Array(app._layout.logicalWidth * app._layout.logicalHeight).fill(90), state = new GumpDrawState(), target = new GumpPixelTarget(pixels, app._layout.logicalWidth, app._layout.logicalHeight, state); setGumpDrawClip(state, { left: 0, top: 0, right: app._layout.logicalWidth, bottom: app._layout.logicalHeight });
    // 같은 창 아래 보이는 실제 노드만 깊이 순서로 출력한다.
    const visible = child => { for (let current = child; current; current = root.node(current).parent) { const entry = root.node(current); if (!(entry.flags & 1) || entry.flags & 0x10000) return false; if (current === token) return true; } return false; };
    // 보이는 Gump 노드를 깊이 순서로 그려 픽셀이 바뀌는지 확인한다.
    const tokens = root.createState().entries.filter(child => child && visible(child)).sort((a, b) => root.node(b).depth - root.node(a).depth); for (const child of tokens) root.draw(child, state, target); assert.ok(pixels.some(byte => byte !== 90)); owner.dispose(); assert.equal(app._clientHtml.window.instances, 0); assert.throws(() => owner.show('After dispose'), /반납/u);
});

// 생성 뒤 미연결 목록 선택이 실패해도 앞선 실제 HTML 생성 효과와 최종 반납은 보존한다.
test('선택된 미연결 메타의 부분 창은 성공으로 바꾸지 않고 최종 반납에서 실제 자식/count를 정리한다', t => {
    const { app, owner, root } = scene(t), before = root.createState().count;
    assert.throws(() => owner.show('Waiting.\n$Menu=*TECHLIST*,DoNothing,0'), /실제 장치 미연결/u); assert.equal(app._clientHtml.window.instances, 1);
    owner.dispose(); assert.equal(app._clientHtml.window.instances, 0); assert.equal(root.createState().count, before); assert.equal(root.lifetimeState().currentDialog, 0);
});

// 실제 서비스의 프레임 캐시·현재 serial과 표시 번역 경계를 사용한다. Ready/known은 쓰지 않는다.
test('일반 Login 서비스는 실제 창 serial/프레임 벽시각을 쓰고 타이머 지정 창만 Kill한다', t => {
    const { app, owner, root } = scene(t), services = owner.services(); app._gameClock.captureFrame();
    assert.equal(services.frameWallSeconds(), app._gameClock.time().wall); const raw = Array.from(displayTextCodec.encode('접속 대기'), byte => String.fromCharCode(byte)).join(''); assert.equal(services.translate(raw), raw);
    const serial = services.showTimerProgress(raw), token = owner.reference(serial); app._clientLocal.loginProgressSerial().value = serial; services.closeTimerProgress(); assert.ok(root.node(token).flags & 0x10000); assert.equal(owner.reference(serial), 0); assert.equal(app._clientLocal.loginProgressSerial().value, 0); assert.equal(app._clientHtml.window.transientSerial, serial); assert.equal(app._mainMenu.dialog, null); root.lifetime().cleanup();
    services.creatingIslands(); assert.equal(app._clientHtml.window.instances, 1); services.closeProgress(); assert.equal(app._clientHtml.window.transientSerial, 0); assert.equal(app._mainMenu.dialog, null); root.lifetime().cleanup(); assert.equal(app._clientHtml.window.instances, 0);
});

test('다른 진행 serial을 닫아도 현재 일반 Tell의 표시기와 입력 슬롯을 보존한다', t => {
    const { app, owner } = scene(t), transient = owner.show('Waiting.'), tell = owner.tell('NotRestart'), presenter = app._mainMenu.dialog;
    assert.ok(owner.reference(tell)); owner.close(transient); assert.equal(app._mainMenu.dialog, presenter); assert.equal(owner.currentToken(), owner.reference(tell));
    owner.dismissTell(); assert.equal(app._mainMenu.dialog, null);
});

// NotRestart도 실제 일반 Tell 본문/단추와 원문 serial을 쓰며 진행 창 Cancel/serial을 덮어쓰지 않는다.
test('일반 Tell은 실제 serial·설정 본문·단추를 만들고 transient 진행 serial을 보존한다', t => {
    const { app, owner, root } = scene(t), transient = owner.show('Waiting.'), before = app._clientHtml.window.transientSerial;
    const serial = owner.tell('NotRestart'), token = owner.reference(serial), node = root.node(token);
    assert.ok(serial > 0); assert.notEqual(serial, transient); assert.equal(owner.currentToken(), token); assert.equal(app._clientHtml.window.transientSerial, before);
    assert.equal(node.controlCount, 1); assert.equal(node.controls[0].command, clientHtmlScriptCode('LeaveBattle')); assert.equal(node.controls[0].parameter, 1);
    owner.dismissTell(); assert.equal(owner.reference(serial), 0); assert.equal(app._clientHtml.window.transientSerial, before);
});

// 실제 장기 SP/설정/등록표를 사용하며 World 없는 playerKnown0에서 SP 저장소를 읽지 않는다.
test('재접속 제품 장치는 현재 SP float·표시 이름·살아 있는 Native serial과 교체 관문을 사용한다', t => {
    const s = scene(t), { app, owner } = s, devices = makeNetstormReconnectDevices(app, { client: () => s.context.client }, () => owner.tell('NotRestart'));
    app._clientGameplay.player.playerKnown = 0; assert.equal(devices.localSp(), 0);
    app._clientGameplay.player.playerKnown = 1; app._clientGameplay.player.battleOwner = 2;
    app._clientSp.store().set(2, new Uint32Array(new Float32Array([321.75]).buffer)[0]); assert.equal(devices.localSp(), 321.75);
    const encoded = displayTextCodec.encode('복구 사용자'); devices.setHandle(String.fromCharCode(...encoded)); assert.equal(app._gameData.get('fort.mySubHandle'), '복구 사용자');
    const serial = devices.tellNotRestart(); assert.ok(serial > 0); assert.equal(devices.serialAlive(serial), true); owner.dismissTell(); assert.equal(devices.serialAlive(serial), false);
    const previous = app._clientLocal; app._clientLocal = {};
    try { assert.throws(() => devices.localSp(), /교체한/); assert.throws(() => devices.closeAll(), /교체한/); }
    finally { app._clientLocal = previous; }
});

// CPP1551: 전투 결과 창의 Continue(`GoMultiplayer,1`)는 옵션 Connect와 같은 0x020000c4이며 대소문자를 가리지 않는다. (2026-12-24 E2993, EL-CP1551-1)
test('GoMultiplayer는 Connect와 같은 명령 번호다(CPP1551)', () => {
    // 대소문자가 다른 명령 이름이 모두 같은 번호가 되는지 확인한다.
    for (const name of ['GoMultiplayer', 'gomultiplayer', 'GOMULTIPLAYER', 'Connect']) assert.equal(clientHtmlScriptCode(name), 0x020000c4, name);
});
